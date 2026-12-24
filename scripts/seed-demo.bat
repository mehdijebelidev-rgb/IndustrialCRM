@echo off
setlocal DisableDelayedExpansion
set "CRM_PROJECT=%~dp0..\IndustrialCRM.Web\IndustrialCRM.Web.csproj"

powershell.exe -NoProfile -Command ^
    "$ErrorActionPreference = 'Stop';" ^
    "function New-DemoPassword { $bytes = New-Object byte[] 4; $rng = [Security.Cryptography.RandomNumberGenerator]::Create(); try { $rng.GetBytes($bytes) } finally { $rng.Dispose() }; 'Aa9!' + [Convert]::ToBase64String($bytes).TrimEnd('=').Replace('+','X').Replace('/','Y') };" ^
    "$admin = New-DemoPassword; $customer = New-DemoPassword;" ^
    "$env:Seed__NewDemo = 'true';" ^
    "$env:Seed__Demo = 'true'; $env:Seed__Only = 'true'; $env:Seed__AdminUsername = 'local-admin';" ^
    "$env:Seed__AdminPassword = $admin; $env:Seed__DemoPassword = $customer;" ^
    "& dotnet run --project $env:CRM_PROJECT --launch-profile http; if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE };" ^
    "Write-Host ''; Write-Host 'Start the site with run-local.bat or Visual Studio, then open http://localhost:5006/Admin'; Write-Host ('local-admin / ' + $admin); Write-Host ('demo-customer or demo-company / ' + $customer); Write-Host ''; exit 0"
set "CRM_SEED_RESULT=%errorlevel%"
if /i not "%~1"=="-NoPause" pause
exit /b %CRM_SEED_RESULT%
