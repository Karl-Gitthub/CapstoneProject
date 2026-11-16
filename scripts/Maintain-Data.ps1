[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidateSet('Inspect','ApplyConstraints','Backup','Restore')][string]$Action,
    [Parameter(Mandatory)][string]$ApplicationPath,
    [string]$DataDirectory,
    [string]$Destination,
    [string]$BackupDirectory
)
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'Native-Process.ps1')
$previous=$env:CAPSTONE_DATA_DIR
$previousDemo=$env:CAPSTONE_DEMO_ROOT
try {
    # The explicit data selection owns the operation; discover its own marker.
    $env:CAPSTONE_DEMO_ROOT=$null
    if($Action -ne 'Restore') {
        if(!$DataDirectory -or !(Test-Path -LiteralPath $DataDirectory -PathType Container)){throw 'Select an existing data directory.'}
        $env:CAPSTONE_DATA_DIR=[IO.Path]::GetFullPath($DataDirectory)
    }
    $arguments=switch($Action) {
        Inspect {@('--check-integrity')}
        ApplyConstraints {@('--apply-constraints')}
        Backup {if(!$Destination){throw 'Choose a new backup directory.'}; @('--backup',[IO.Path]::GetFullPath($Destination))}
        Restore {if(!$BackupDirectory -or !$Destination){throw 'Select a backup and a new restore directory.'}; @('--restore',[IO.Path]::GetFullPath($BackupDirectory),[IO.Path]::GetFullPath($Destination))}
    }
    $result=Invoke-CapstoneProcess -ApplicationPath ([IO.Path]::GetFullPath($ApplicationPath)) -Arguments $arguments
    Get-Content -LiteralPath $result.OutputLog
} finally {$env:CAPSTONE_DATA_DIR=$previous; $env:CAPSTONE_DEMO_ROOT=$previousDemo}
