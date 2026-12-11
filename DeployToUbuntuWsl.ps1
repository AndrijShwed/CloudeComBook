[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)] [string] $PublishDirectory,
    [Parameter(Mandatory = $true)] [string] $WslDistribution,
    [Parameter(Mandatory = $true)] [string] $RemoteAppDirectory,
    [Parameter(Mandatory = $true)] [string] $ServiceName,
    [Parameter(Mandatory = $true)] [string] $ExpectedAssembly,
    [string[]] $PreserveDirectories = @(),
    [string] $PersistentDataDirectory = '',
    [string] $MigrateFromDirectory = ''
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
$remotePathSegments = @($RemoteAppDirectory.Trim('/').Split('/'))
if (
    $RemoteAppDirectory -notmatch '^/[A-Za-z0-9._/-]+$' -or
    $RemoteAppDirectory.Contains('..') -or
    $RemoteAppDirectory.Contains('//') -or
    $remotePathSegments.Count -lt 3
) {
    throw 'RemoteAppDirectory must be a safe absolute Linux path with at least three path components.'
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
if ([string]::IsNullOrWhiteSpace($PersistentDataDirectory) -ne [string]::IsNullOrWhiteSpace($MigrateFromDirectory)) {
    throw 'PersistentDataDirectory and MigrateFromDirectory must be configured together.'
}
foreach ($directory in @($PersistentDataDirectory, $MigrateFromDirectory) | Where-Object { -not [string]::IsNullOrWhiteSpace($_) }) {
    if ($directory -notmatch '^/[A-Za-z0-9._/-]+$' -or $directory.Contains('..') -or $directory -eq '/') {
        throw "Invalid persistent data path: $directory"
    }
}
if ($PersistentDataDirectory -and $PersistentDataDirectory -eq $MigrateFromDirectory) {
    throw 'PersistentDataDirectory and MigrateFromDirectory must be different paths.'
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
$persistentSetup = ''
if ($PersistentDataDirectory) {
    $dataBackupDirectory = "/var/backups/cloudcombook/templates_$stageId"
    $persistentSetup = @"
mkdir -p -- '$PersistentDataDirectory'
if [ -d '$MigrateFromDirectory' ]; then
    rsync -a --ignore-existing '$MigrateFromDirectory/' '$PersistentDataDirectory/'
fi
mkdir -p -- '/var/backups/cloudcombook'
cp -a -- '$PersistentDataDirectory' '$dataBackupDirectory'
chown -R www-data:www-data '$PersistentDataDirectory'
"@
}
$excludedDirectories = ($PreserveDirectories | ForEach-Object {
        $normalized = $_.Trim('/')
        "--exclude='$normalized/'"
    }) -join ' '
$excludeArguments = "--exclude='appsettings*.json' $excludedDirectories".Trim()

$deployScript = @"
set -e
test -f ${publishLiteral}$ExpectedAssembly
if [ -d $appRootLiteral ]; then
    cp -a -- $appRootLiteral '$backupDirectory'
fi
mkdir -p -- $appRootLiteral
$persistentSetup
if ! rsync -a --delete $excludeArguments $publishLiteral $appLiteral; then
    if [ -d '$backupDirectory' ]; then
        rsync -a --delete $excludeArguments $backupLiteral $appLiteral
        chown -R www-data:www-data $appLiteral
    else
        rm -rf -- $appRootLiteral
    fi
    exit 1
fi
chown -R www-data:www-data $appLiteral
if ! systemctl restart $serviceLiteral || ! systemctl is-active --quiet $serviceLiteral; then
    if [ -d '$backupDirectory' ]; then
        rsync -a --delete $excludeArguments $backupLiteral $appLiteral
        chown -R www-data:www-data $appLiteral
        systemctl restart $serviceLiteral
        echo 'New release failed; previous files were restored.' >&2
    else
        rm -rf -- $appRootLiteral
        echo 'First deployment failed; partial application files were removed.' >&2
    fi
    exit 1
fi
"@

Invoke-Wsl @('-d', $WslDistribution, '-u', 'root', '--exec', 'bash', '-lc', $deployScript)
Write-Host "Deployment completed in WSL '$WslDistribution'. Service '$ServiceName' is active. Backup: $backupDirectory"
if ($PersistentDataDirectory) {
    Write-Host "Persistent templates stored in '$PersistentDataDirectory'. Backup: $dataBackupDirectory"
}
