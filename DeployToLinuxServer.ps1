<#
.SYNOPSIS
Deploys an already-published CloudComBook Web or API build to a Linux server over SSH.

.DESCRIPTION
Requires Windows OpenSSH (ssh.exe/scp.exe), tar.exe, a published .NET output folder,
and a remote Linux server with systemd, sudo, and the .NET 8 ASP.NET Core runtime.
The remote service, database configuration, and reverse proxy must already exist.
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [ValidateSet('Web', 'Api')]
    [string] $Project,

    [Parameter(Mandatory = $true)]
    [string] $HostName,

    [Parameter(Mandatory = $true)]
    [string] $UserName,

    [int] $Port = 22,
    [string] $PublishDirectory = '',
    [string] $RemoteAppDirectory = '',
    [string] $ServiceName = '',
    [string] $ServiceUser = 'www-data',
    [string] $ServiceGroup = 'www-data',
    [string] $PersistentTemplatesDirectory = '/var/lib/cloudcombook/templates',
    [string] $IdentityFile = ''
)

$ErrorActionPreference = 'Stop'

function Assert-LinuxPath {
    param([Parameter(Mandatory = $true)][string] $Path, [string] $Label = 'Path')

    $parts = @($Path.Trim('/').Split('/'))
    if ($Path -notmatch '^/[A-Za-z0-9._/-]+$' -or $Path.Contains('..') -or $Path.Contains('//') -or $parts.Count -lt 3) {
        throw "$Label must be an absolute Linux path with at least three safe path components."
    }
}

function Invoke-CheckedNative {
    param(
        [Parameter(Mandatory = $true)][string] $Executable,
        [Parameter(Mandatory = $true)][string[]] $Arguments,
        [Parameter(Mandatory = $true)][string] $Description
    )

    & $Executable @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "$Description failed with exit code $LASTEXITCODE."
    }
}

if ($HostName -notmatch '^[A-Za-z0-9][A-Za-z0-9.-]*$') {
    throw 'HostName must be a DNS name or IPv4 address (IPv6 literals are not supported by this script).'
}
if ($UserName -notmatch '^[A-Za-z_][A-Za-z0-9_.-]*$') {
    throw 'UserName contains unsupported characters.'
}
if ($Port -lt 1 -or $Port -gt 65535) {
    throw 'Port must be between 1 and 65535.'
}
if ($ServiceName -and $ServiceName -notmatch '^[A-Za-z0-9_.@-]+$') {
    throw 'ServiceName contains unsupported characters.'
}
if ($ServiceUser -notmatch '^[A-Za-z_][A-Za-z0-9_.-]*$' -or $ServiceGroup -notmatch '^[A-Za-z_][A-Za-z0-9_.-]*$') {
    throw 'ServiceUser and ServiceGroup contain unsupported characters.'
}

$scriptRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
if (-not $RemoteAppDirectory) {
    if ($Project -eq 'Web') { $RemoteAppDirectory = '/var/www/myapp' }
    else { $RemoteAppDirectory = '/var/www/myapi' }
}
if (-not $ServiceName) {
    if ($Project -eq 'Web') { $ServiceName = 'myapp' }
    else { $ServiceName = 'myapi' }
}
Assert-LinuxPath -Path $RemoteAppDirectory -Label 'RemoteAppDirectory'
$RemoteAppDirectory = $RemoteAppDirectory.TrimEnd('/')
if ($Project -eq 'Api') {
    Assert-LinuxPath -Path $PersistentTemplatesDirectory -Label 'PersistentTemplatesDirectory'
    $PersistentTemplatesDirectory = $PersistentTemplatesDirectory.TrimEnd('/')
    $normalizedAppDirectory = $RemoteAppDirectory.TrimEnd('/')
    $normalizedTemplatesDirectory = $PersistentTemplatesDirectory.TrimEnd('/')
    if ($normalizedTemplatesDirectory -eq $normalizedAppDirectory -or
        $normalizedTemplatesDirectory.StartsWith($normalizedAppDirectory + '/', [StringComparison]::Ordinal) -or
        $normalizedAppDirectory.StartsWith($normalizedTemplatesDirectory + '/', [StringComparison]::Ordinal)) {
        throw 'PersistentTemplatesDirectory must be outside RemoteAppDirectory.'
    }
}

if (-not $PublishDirectory) {
    if ($Project -eq 'Web') {
        $PublishDirectory = Join-Path $scriptRoot 'CloudComBook.Web\bin\Release\net8.0\publish\UbuntuWsl'
    }
    else {
        $PublishDirectory = Join-Path $scriptRoot 'CloudComBook\bin\Release\net8.0\publish\UbuntuWslApi'
    }
}

$publishItem = Get-Item -LiteralPath $PublishDirectory -ErrorAction Stop
$PublishDirectory = $publishItem.FullName
$assemblyName = if ($Project -eq 'Web') { 'CloudComBook.Web.dll' } else { 'CloudComBook.dll' }
if (-not (Test-Path -LiteralPath (Join-Path $PublishDirectory $assemblyName) -PathType Leaf)) {
    throw "Published output does not contain ${assemblyName}: $PublishDirectory"
}

$sshCommand = Get-Command 'ssh.exe' -ErrorAction SilentlyContinue
$scpCommand = Get-Command 'scp.exe' -ErrorAction SilentlyContinue
$tarCommand = Get-Command 'tar.exe' -ErrorAction SilentlyContinue
if (-not $sshCommand -or -not $scpCommand -or -not $tarCommand) {
    throw 'This machine needs OpenSSH (ssh.exe, scp.exe) and tar.exe available in PATH.'
}
if ($IdentityFile) {
    $IdentityFile = (Resolve-Path -LiteralPath $IdentityFile -ErrorAction Stop).Path
}

$destination = "$UserName@$HostName"
$runId = [Guid]::NewGuid().ToString('N')
$archiveName = "cloudcombook-$($Project.ToLowerInvariant())-$runId.tar.gz"
$remoteScriptName = "cloudcombook-deploy-$runId.sh"
$tempDirectory = Join-Path ([System.IO.Path]::GetTempPath()) "CloudComBookDeploy_$runId"
$archivePath = Join-Path $tempDirectory $archiveName
$remoteScriptPath = Join-Path $tempDirectory $remoteScriptName
$remoteArchivePath = "/tmp/$archiveName"
$remoteScriptPathOnServer = "/tmp/$remoteScriptName"

$remoteScript = @'
#!/usr/bin/env bash
set -Eeuo pipefail

archive_path=$1
app_dir=$2
service_name=$3
project_kind=$4
service_user=$5
service_group=$6
persistent_templates_dir=$7

case "$app_dir" in
  /*) ;;
  *) echo 'Application path must be absolute.' >&2; exit 2 ;;
esac
case "$app_dir" in
  *..*|*//*|/) echo 'Unsafe application path.' >&2; exit 2 ;;
esac

stamp=$(date -u +%Y%m%d%H%M%S)_$$
backup_dir="${app_dir}_backup_${stamp}"
stage_dir="${app_dir}_stage_${stamp}"
failed_dir="${app_dir}_failed_${stamp}"
data_backup_dir=""
had_previous=0

cleanup() {
  rm -rf -- "$stage_dir"
  rm -f -- "$archive_path" "$0"
}
trap cleanup EXIT

if [ ! -f "$archive_path" ]; then
  echo 'Uploaded archive was not found.' >&2
  exit 2
fi
if ! getent passwd "$service_user" >/dev/null || ! getent group "$service_group" >/dev/null; then
  echo 'The configured service user or group does not exist.' >&2
  exit 2
fi

mkdir -p -- "$(dirname -- "$app_dir")"
if [ -d "$app_dir" ]; then
  had_previous=1
fi

if [ "$project_kind" = 'Api' ]; then
  mkdir -p -- "$persistent_templates_dir"
  if [ -d "$app_dir/DocTemplates" ]; then
    cp -an -- "$app_dir/DocTemplates/." "$persistent_templates_dir/"
  fi
  mkdir -p -- /var/backups/cloudcombook
  data_backup_dir="/var/backups/cloudcombook/templates_${stamp}"
  cp -a -- "$persistent_templates_dir" "$data_backup_dir"
  chown -R "$service_user:$service_group" "$persistent_templates_dir"
fi

mkdir -p -- "$stage_dir"
tar -xzf "$archive_path" -C "$stage_dir" --no-same-owner

# Keep server-only settings that were deliberately omitted from the release archive.
shopt -s nullglob
for config_file in "$app_dir"/appsettings*.json; do
  [ -f "$config_file" ] && cp -a -- "$config_file" "$stage_dir/"
done

chown -R "$service_user:$service_group" "$stage_dir"
if [ "$had_previous" -eq 1 ]; then
  mv -- "$app_dir" "$backup_dir"
fi
if ! mv -- "$stage_dir" "$app_dir"; then
  if [ "$had_previous" -eq 1 ] && [ -d "$backup_dir" ]; then
    mv -- "$backup_dir" "$app_dir"
  fi
  echo 'Could not activate the new release.' >&2
  exit 1
fi

if ! systemctl restart "$service_name" || ! systemctl is-active --quiet "$service_name"; then
  if [ -e "$app_dir" ]; then
    mv -- "$app_dir" "$failed_dir"
  fi
  if [ "$had_previous" -eq 1 ]; then
    mv -- "$backup_dir" "$app_dir"
    systemctl restart "$service_name" || true
    echo "Deployment failed; previous release restored. Failed files: $failed_dir" >&2
  else
    echo "First deployment failed. Failed files: $failed_dir" >&2
  fi
  exit 1
fi

if [ "$had_previous" -eq 1 ]; then
  echo "Deployment succeeded. Service: $service_name. Backup: $backup_dir"
else
  echo "First deployment succeeded. Service: $service_name."
fi
if [ -n "$data_backup_dir" ]; then
  echo "Persistent templates: $persistent_templates_dir. Backup: $data_backup_dir"
fi
'@

New-Item -ItemType Directory -Path $tempDirectory -Force | Out-Null
try {
    $encoding = New-Object System.Text.UTF8Encoding($false)
    [System.IO.File]::WriteAllText($remoteScriptPath, $remoteScript, $encoding)

    $tarArguments = @('-czf', $archivePath, '-C', $PublishDirectory, '--exclude=appsettings*.json', '.')
    Invoke-CheckedNative -Executable $tarCommand.Source -Arguments $tarArguments -Description 'Creating deployment archive'

    $scpArguments = @('-P', [string]$Port)
    if ($IdentityFile) { $scpArguments += @('-i', $IdentityFile) }
    $scpArguments += @($archivePath, "${destination}:$remoteArchivePath")
    Invoke-CheckedNative -Executable $scpCommand.Source -Arguments $scpArguments -Description 'Uploading application archive'

    $scpArguments = @('-P', [string]$Port)
    if ($IdentityFile) { $scpArguments += @('-i', $IdentityFile) }
    $scpArguments += @($remoteScriptPath, "${destination}:$remoteScriptPathOnServer")
    Invoke-CheckedNative -Executable $scpCommand.Source -Arguments $scpArguments -Description 'Uploading remote deployment script'

    $remoteArguments = @('-tt', '-p', [string]$Port)
    if ($IdentityFile) { $remoteArguments += @('-i', $IdentityFile) }
    $remoteCommand = "sudo bash $remoteScriptPathOnServer $remoteArchivePath $RemoteAppDirectory $ServiceName $Project $ServiceUser $ServiceGroup $PersistentTemplatesDirectory"
    $remoteArguments += @($destination, $remoteCommand)
    Invoke-CheckedNative -Executable $sshCommand.Source -Arguments $remoteArguments -Description 'Remote deployment'
}
finally {
    if (Test-Path -LiteralPath $tempDirectory) {
        $resolvedTemp = [System.IO.Path]::GetFullPath($tempDirectory)
        $resolvedTempRoot = [System.IO.Path]::GetFullPath([System.IO.Path]::GetTempPath())
        if ($resolvedTemp.StartsWith($resolvedTempRoot, [StringComparison]::OrdinalIgnoreCase)) {
            Remove-Item -LiteralPath $resolvedTemp -Recurse -Force
        }
    }
}
