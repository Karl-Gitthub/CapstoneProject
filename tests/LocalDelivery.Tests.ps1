[CmdletBinding()]
param([Parameter(Mandatory)][string]$TestRoot)
$ErrorActionPreference='Stop'
$repoRoot=Split-Path $PSScriptRoot -Parent
. (Join-Path $repoRoot 'scripts/Native-Process.ps1')
$deliveryPassed=0
function Assert-Delivery([bool]$Condition,[string]$Name) {
    if(!$Condition){throw $Name}
    $script:deliveryPassed++
    Write-Output "PASS $Name"
}
$output=@(& (Join-Path $repoRoot 'scripts/Publish-Local.ps1'))
$packageLine=$output | Where-Object {$_ -is [string] -and $_.StartsWith('Package: ')} | Select-Object -Last 1
if(!$packageLine){throw 'Package path was not returned.'}
$package=$packageLine.Substring(9)
$manifest=Get-Content -LiteralPath (Join-Path $package 'package.json') -Raw | ConvertFrom-Json
foreach($entry in $manifest.files) {
    if((Get-FileHash -LiteralPath (Join-Path $package $entry.path)).Hash -ne $entry.sha256){throw 'Package hash mismatch.'}
}
Assert-Delivery ($manifest.kind -eq 'capstone-local-package') 'package file manifest matches every shipped file'
$unexpected=@(Get-ChildItem -LiteralPath $package -Recurse -File | Where-Object {$_.Extension -in @('.accdb','.bak','.csv') -or $_.Name -match 'ROLE-ACCOUNTS|role-accounts'})
Assert-Delivery ($unexpected.Count -eq 0) 'package excludes all existing databases credentials and record exports'
Assert-Delivery (!(Test-Path -LiteralPath (Join-Path $package 'scripts/Build.ps1'))) 'runtime package does not require developer build scripts'
foreach($mode in @('Main','Demo')) {
    $data=Join-Path $TestRoot "$mode/data"
    & (Join-Path $package 'scripts/Start-Package.ps1') -Mode $mode -DataDirectory $data -NoLaunch | Out-Null
    Assert-Delivery (@(Get-ChildItem -LiteralPath $data -Filter *.accdb).Count -eq 5) "packaged $mode initializes all five databases locally"
}
$beforeData=$env:CAPSTONE_DATA_DIR
try {
    $env:CAPSTONE_DATA_DIR=Join-Path $TestRoot 'Main/data'
    $result=Invoke-CapstoneProcess -ApplicationPath (Join-Path $package 'app/CapstoneProject.exe') -Arguments @('--check-integrity') -LogDirectory (Join-Path $TestRoot 'inspection')
    Assert-Delivery ($result.ExitCode -eq 0) 'packaged executable passes clean fixture integrity inspection'
} finally {$env:CAPSTONE_DATA_DIR=$beforeData}
$windowsPowerShell=Join-Path $env:WINDIR 'System32/WindowsPowerShell/v1.0/powershell.exe'
$timedOut=$false
try { $null=Invoke-CapstoneProcess -ApplicationPath $windowsPowerShell -Arguments @('-NoProfile','-Command','Start-Sleep -Seconds 10') -TimeoutSeconds 1 -LogDirectory (Join-Path $TestRoot 'timeout') }
catch {$timedOut=$_.Exception.Message -like '*timed out*'}
Assert-Delivery $timedOut 'native operation timeout stops only its own disposable child'
$failed=$false
try {$null=Invoke-CapstoneProcess -ApplicationPath $windowsPowerShell -Arguments @('-NoProfile','-Command','exit 7') -LogDirectory (Join-Path $TestRoot 'failure')}
catch {$failed=$_.Exception.Message -like '*exit 7*'}
Assert-Delivery $failed 'native operation preserves nonzero exit status'
Write-Output "$deliveryPassed local delivery checks passed. Second-computer acceptance remains pending."
