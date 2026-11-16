[CmdletBinding()]
param([switch]$UnitOnly)
$ErrorActionPreference='Stop'
$repoRoot=Split-Path $PSScriptRoot -Parent
$verificationDirectory=Join-Path $repoRoot ('artifacts\verification\'+[Guid]::NewGuid().ToString('N'))
& (Join-Path $PSScriptRoot 'Build.ps1') -OutputDirectory $verificationDirectory
$vswhere=Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
$msbuild=& $vswhere -latest -products '*' -find 'MSBuild\**\Bin\MSBuild.exe' | Select-Object -First 1
& $msbuild (Join-Path $repoRoot 'tests\Capstone.RegressionTests.csproj') /t:Rebuild "/p:CapstoneAssembly=$(Join-Path $verificationDirectory 'CapstoneProject.exe')" /p:UseSharedCompilation=false /verbosity:minimal /nologo
if ($LASTEXITCODE -ne 0) { throw 'Test runner build failed.' }
$arguments=@($repoRoot)
if($UnitOnly) { $arguments+='--unit-only' }
else {
    $seedDirectory=Join-Path $verificationDirectory 'synthetic-schema'
    & (Join-Path $PSScriptRoot 'New-SyntheticData.ps1') -OutputDirectory $seedDirectory -SchemaOnly
    $arguments+=@('--seed-directory',$seedDirectory)
}
& (Join-Path $repoRoot 'tests\bin\Capstone.RegressionTests.exe') @arguments | Tee-Object -FilePath (Join-Path $verificationDirectory 'test-results.txt')
if ($LASTEXITCODE -ne 0) { throw 'Regression tests failed.' }
if (!$UnitOnly) {
    & (Join-Path $repoRoot 'tests\Preflight.Tests.ps1') -TestRoot (Join-Path $verificationDirectory 'preflight-tests') | Tee-Object -FilePath (Join-Path $verificationDirectory 'preflight-test-results.txt')
    & (Join-Path $repoRoot 'tests\LocalSetup.Tests.ps1') -ApplicationPath (Join-Path $verificationDirectory 'CapstoneProject.exe') -TestRoot (Join-Path $verificationDirectory 'local-setup-tests') | Tee-Object -FilePath (Join-Path $verificationDirectory 'setup-test-results.txt')
    & (Join-Path $repoRoot 'tests\DemoScripts.Tests.ps1') -ApplicationPath (Join-Path $verificationDirectory 'CapstoneProject.exe') | Tee-Object -FilePath (Join-Path $verificationDirectory 'demo-test-results.txt')
    & (Join-Path $repoRoot 'tests\DemoProfiles.Tests.ps1') -ApplicationPath (Join-Path $verificationDirectory 'CapstoneProject.exe') | Tee-Object -FilePath (Join-Path $verificationDirectory 'profile-test-results.txt')
    & (Join-Path $repoRoot 'tests\LaunchWindows.Tests.ps1') -TestRoot (Join-Path $verificationDirectory 'launch-tests') | Tee-Object -FilePath (Join-Path $verificationDirectory 'launch-test-results.txt')
    & (Join-Path $repoRoot 'tests\LocalDelivery.Tests.ps1') -TestRoot (Join-Path $verificationDirectory 'delivery-tests') | Tee-Object -FilePath (Join-Path $verificationDirectory 'delivery-test-results.txt')
}
