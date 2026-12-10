[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)] [string] $PublishDirectory,
    [Parameter(Mandatory = $true)] [string] $WslDistribution,
    [Parameter(Mandatory = $true)] [string] $RemoteAppDirectory,
    [Parameter(Mandatory = $true)] [string] $ServiceName,
    [Parameter(Mandatory = $true)] [string] $ExpectedAssembly,
    [string[]] $PreserveDirectories = @()
)

$ErrorActionPreference = 'Stop'

function Invoke-Wsl {
    param([Parameter(Mandatory = $true)][string[]] $Arguments)

    & wsl.exe @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "wsl.exe failed with exit code $LASTEXITCODE."
    }
}

if ($WslDistribution -notmatch '^[A-Za-z0-9._-]+$') {
    throw 'WslDistribution contains unsupported characters.'
}
if ($RemoteAppDirectory -notmatch '^/[A-Za-z0-9._/-]+$' -or $RemoteAppDirectory.Contains('..')) {
    throw 'RemoteAppDirectory must be a safe absolute Linux path.'
}
if ($ServiceName -notmatch '^[A-Za-z0-9_.@-]+$') {
    throw 'ServiceName contains unsupported characters.'
}
if ($ExpectedAssembly -notmatch '^[A-Za-z0-9_.-]+\.dll$') {
    throw 'ExpectedAssembly must be the name of a DLL.'
}
foreach ($directory in $PreserveDirectories) {
    if ($directory -notmatch '^[A-Za-z0-9._/-]+/?$' -or $directory.Contains('..')) {
        throw "Invalid preserved directory: $directory"
    }
}

$publishPath = (Resolve-Path -LiteralPath $PublishDirectory).Path
if (-not (Test-Path -LiteralPath (Join-Path $publishPath $ExpectedAssembly))) {
    throw "Publish output does not contain ${ExpectedAssembly}: $publishPath"
}

$wslPublishPath = (& wsl.exe -d $WslDistribution --exec wslpath -a $publishPath).Trim()
if ($LASTEXITCODE -ne 0 -or $wslPublishPath -notmatch '^/[A-Za-z0-9._/-]+$' -or $wslPublishPath.Contains('..')) {
    throw 'Could not convert the Windows publish directory to a safe WSL path.'
}

$stageId = Get-Date -Format 'yyyyMMddHHmmssfff'
$backupDirectory = "${RemoteAppDirectory}_backup_$stageId"
$publishLiteral = "'$wslPublishPath/'"
$appLiteral = "'$RemoteAppDirectory/'"
$backupLiteral = "'$backupDirectory/'"
$appRootLiteral = "'$RemoteAppDirectory'"
$serviceLiteral = "'$ServiceName'"
$excludedDirectories = ($PreserveDirectories | ForEach-Object {
        $normalized = $_.Trim('/')
        "--exclude='$normalized/'"
    }) -join ' '
$excludeArguments = "--exclude='appsettings*.json' $excludedDirectories".Trim()

$deployScript = @"
set -e
test -f ${publishLiteral}$ExpectedAssembly
cp -a -- $appRootLiteral '$backupDirectory'
if ! rsync -a --delete $excludeArguments $publishLiteral $appLiteral; then
    rsync -a --delete $excludeArguments $backupLiteral $appLiteral
    chown -R www-data:www-data $appLiteral
    exit 1
fi
chown -R www-data:www-data $appLiteral
if ! systemctl restart $serviceLiteral || ! systemctl is-active --quiet $serviceLiteral; then
    rsync -a --delete $excludeArguments $backupLiteral $appLiteral
    chown -R www-data:www-data $appLiteral
    systemctl restart $serviceLiteral
    echo 'New release failed; previous files were restored.' >&2
    exit 1
fi
"@

Invoke-Wsl @('-d', $WslDistribution, '-u', 'root', '--exec', 'bash', '-lc', $deployScript)
Write-Host "Deployment completed in WSL '$WslDistribution'. Service '$ServiceName' is active. Backup: $backupDirectory"
