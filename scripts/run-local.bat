@echo off
setlocal
set "CRM_PROJECT=%~dp0..\IndustrialCRM.Web\IndustrialCRM.Web.csproj"
set "CRM_DEMO_STATE=%~dp0.last-demo-db"

if "%~1"=="" (
    if exist "%CRM_DEMO_STATE%" (
        powershell.exe -NoProfile -Command "$db = Get-Content -LiteralPath $env:CRM_DEMO_STATE -Raw; $env:ConnectionStrings__Crm = 'Data Source=' + $db.Trim(); & dotnet run --project $env:CRM_PROJECT --launch-profile http; exit $LASTEXITCODE"
    ) else (
        dotnet run --project "%CRM_PROJECT%" --launch-profile http
    )
    exit /b
)

if /i not "%~1"=="-SeedDemo" goto usage
if not "%~2"=="" goto usage

call "%~dp0seed-demo.bat" -NoPause
if errorlevel 1 exit /b
call "%~f0"
exit /b

:usage
echo Usage: run-local.bat [-SeedDemo] 1>&2
exit /b 2
