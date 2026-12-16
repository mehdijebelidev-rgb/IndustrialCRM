@echo off
setlocal
set "CRM_PROJECT=%~dp0..\IndustrialCRM.Web\IndustrialCRM.Web.csproj"
set "CRM_DEMO_STATE=%~dp0.last-demo-db"

powershell.exe -NoProfile -Command ^
    "$ErrorActionPreference = 'Stop';" ^
    "function New-DemoPassword { $bytes = New-Object byte[] 4; $rng = [Security.Cryptography.RandomNumberGenerator]::Create(); try { $rng.GetBytes($bytes) } finally { $rng.Dispose() }; 'Aa9!' + [Convert]::ToBase64String($bytes).TrimEnd('=').Replace('+','X').Replace('/','Y') };" ^
    "$db = Join-Path (Split-Path -Parent $env:CRM_PROJECT) ('industrialcrm-demo-' + [guid]::NewGuid().ToString('N') + '.db');" ^
    "$admin = New-DemoPassword; $customer = New-DemoPassword;" ^
    "$env:ConnectionStrings__Crm = 'Data Source=' + $db;" ^
    "$env:Seed__Demo = 'true'; $env:Seed__Only = 'true'; $env:Seed__AdminUsername = 'local-admin';" ^
    "$env:Seed__AdminPassword = $admin; $env:Seed__DemoPassword = $customer;" ^
    "& dotnet run --project $env:CRM_PROJECT --launch-profile http; if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE };" ^
    "Set-Content -LiteralPath $env:CRM_DEMO_STATE -Value $db -Encoding UTF8;" ^
    "Write-Host ''; Write-Host 'Demo login: http://localhost:5006/Login'; Write-Host ('local-admin / ' + $admin); Write-Host ('demo-customer or demo-company / ' + $customer); Write-Host ''; exit 0"
set "CRM_SEED_RESULT=%errorlevel%"
if /i not "%~1"=="-NoPause" pause
exit /b %CRM_SEED_RESULT%
