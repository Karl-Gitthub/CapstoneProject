[CmdletBinding()]
param([ValidatePattern('^[0-9]+\.[0-9]+\.[0-9]+(?:-[A-Za-z0-9.-]+)?$')][string]$Version='1.0.0-local')
$ErrorActionPreference='Stop'
$repoRoot=Split-Path $PSScriptRoot -Parent
$run=Join-Path $repoRoot ('artifacts/packages/'+$Version+'-'+[Guid]::NewGuid().ToString('N').Substring(0,8))
$package=Join-Path $run 'StudentRecords'
$application=Join-Path $package 'app'
[void][IO.Directory]::CreateDirectory((Join-Path $package 'scripts'))
& (Join-Path $PSScriptRoot 'Build.ps1') -Configuration Release -OutputDirectory (Join-Path $run 'build')
[void][IO.Directory]::CreateDirectory($application)
foreach($name in @('CapstoneProject.exe','CapstoneProject.exe.config')) {
    Copy-Item -LiteralPath (Join-Path $run "build/$name") -Destination (Join-Path $application $name)
}
# Explicit allowlist: no working databases, credentials, exports or developer artifacts.
foreach($name in @('Start-Package.ps1','Initialize-LocalData.ps1','New-SyntheticData.ps1','Demo-Profiles.ps1','demo-profiles.json','Preflight.ps1','Native-Process.ps1','Maintain-Data.ps1')) {
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot $name) -Destination (Join-Path $package "scripts/$name")
}
foreach($mode in @('Main','Demo')) {
    $text='@echo off'+"`r`n"+'powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\Start-Package.ps1" -Mode '+$mode+"`r`n"+'if errorlevel 1 pause'+"`r`n"
    [IO.File]::WriteAllText((Join-Path $package "Start $mode.cmd"),$text,[Text.Encoding]::ASCII)
}
$notes=@'
Student Records — local Windows demonstration

Extract the complete folder to a writable location. Run Start Demo.cmd for fictional
data, or Start Main.cmd for a separate working installation. Visual Studio and build
tools are not required by these packaged launchers. Windows x64, Windows PowerShell
5.1, .NET Framework 4.7.2 (or compatible 4.x runtime), and x64 ACE OleDb are required.
No dependencies are downloaded or installed automatically.

Data defaults to %LOCALAPPDATA%\KarlStudentRecords\Demo\data or Main\data.
First startup creates fictional samples and asks you to choose administrator
credentials. No default password, existing accounts or real records are bundled.
Staff request access; your administrator approves their role and faculty identity.

Idle locking defaults to 15 minutes (app/CapstoneProject.exe.config, 1–240 minutes).
All unsaved work is retained while locked. Re-enter your password to return.

Close every application/database user before maintenance. Use scripts/Maintain-Data.ps1
with -Action Inspect, Backup, Restore or ApplyConstraints and -ApplicationPath pointing
to app/CapstoneProject.exe. Backup requires -DataDirectory and a new -Destination.
Restore requires -BackupDirectory and a new -Destination. Existing files are never
replaced by restore. Inspect reports issues; no automatic record repair is performed.
Constraint migration is opt-in, refuses inconsistent/unsupported legacy keys and makes
a five-file backup first. DDL is not a distributed transaction; preserve that backup
if a later step fails. Restore the matching set into a new directory for review.

This is an unsigned local demonstration package, not a certified institutional release.
Staff acceptance, a clean second-computer trial and physical printing remain required.
Azure integration and official transcript templates are not included. Protect database
files and backups through Windows access controls. Local accounts cannot secure files
against a person who already has direct filesystem access.
'@
Set-Content -LiteralPath (Join-Path $package 'README.txt') -Value $notes -Encoding UTF8
$revision=(& git -C $repoRoot rev-parse --short HEAD).Trim()
$dirty=[bool](& git -C $repoRoot status --porcelain)
$files=@(Get-ChildItem -LiteralPath $package -File -Recurse | ForEach-Object {
    [ordered]@{path=$_.FullName.Substring($package.Length+1).Replace('\','/');sha256=(Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash}
})
[ordered]@{kind='capstone-local-package';version=$Version;sourceCommit=$revision;sourceHasChanges=$dirty;createdUtc=[DateTime]::UtcNow.ToString('o');files=$files} | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $package 'package.json') -Encoding UTF8
$zip=Join-Path $run ('StudentRecords-'+$Version+'.zip')
Compress-Archive -LiteralPath $package -DestinationPath $zip
Write-Output "Package: $package"
Write-Output "Archive: $zip"
Write-Output "SHA256: $((Get-FileHash -LiteralPath $zip).Hash)"
Write-Output 'Local validation is required. A second computer has not been certified by packaging.'
