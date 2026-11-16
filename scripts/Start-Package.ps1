[CmdletBinding()]
param([ValidateSet('Main','Demo')][string]$Mode='Demo',[string]$DataDirectory,[switch]$NoLaunch,[switch]$PassThru)
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'Preflight.ps1')
$packageRoot=Split-Path $PSScriptRoot -Parent
$application=Join-Path $packageRoot 'app/CapstoneProject.exe'
if(!(Test-Path -LiteralPath $application -PathType Leaf)){throw 'Extract the complete package before launching.'}
if(!$DataDirectory){$DataDirectory=Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) "KarlStudentRecords/$Mode/data"}
$DataDirectory=[IO.Path]::GetFullPath($DataDirectory)
Assert-DatabasePrerequisites -DataDirectory $DataDirectory
$previousData=$env:CAPSTONE_DATA_DIR
$previousDemo=$env:CAPSTONE_DEMO_ROOT
try {
    $env:CAPSTONE_DEMO_ROOT=$null
    if($Mode -eq 'Demo') {
        if((Split-Path $DataDirectory -Leaf) -ne 'data'){throw 'A packaged demo requires a dedicated session directory ending in data.'}
        $sessionRoot=Split-Path $DataDirectory -Parent
        $marker=Join-Path $sessionRoot '.demo-session'
        if(!(Test-Path -LiteralPath $marker)) {
            if((Test-Path -LiteralPath $sessionRoot) -and @(Get-ChildItem -LiteralPath $sessionRoot -Force).Count){throw 'Choose a new empty demo session. Existing files were preserved.'}
            [void][IO.Directory]::CreateDirectory($sessionRoot)
            Set-Content -LiteralPath $marker -Value 'CapstoneProject demo session v1' -Encoding UTF8
        }
        if((Get-Content -LiteralPath $marker -Raw).Trim() -ne 'CapstoneProject demo session v1'){throw 'Unrecognized demo session marker.'}
    }
    & (Join-Path $PSScriptRoot 'Initialize-LocalData.ps1') -DataDirectory $DataDirectory -ApplicationPath $application
    if($Mode -eq 'Demo'){$env:CAPSTONE_DEMO_ROOT=$sessionRoot}
    if(!$NoLaunch){Start-Process -FilePath $application -WindowStyle Normal -PassThru:$PassThru}
    Write-Output "Packaged application: $application"
    Write-Output "Data directory: $DataDirectory"
} finally {$env:CAPSTONE_DATA_DIR=$previousData; $env:CAPSTONE_DEMO_ROOT=$previousDemo}
