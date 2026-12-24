#Requires -Version 7.0

[CmdletBinding()]
param(
    [switch]$SeedDemo,

    [ValidateNotNullOrEmpty()]
    [string]$AdminUsername = 'local-admin'
)

$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot '../IndustrialCRM.Web/IndustrialCRM.Web.csproj'
$originalEnvironment = @{}

try {
    if ($SeedDemo) {
        $seedSettings = @{
            Seed__Demo = 'true'
            Seed__NewDemo = 'true'
            Seed__AdminUsername = $AdminUsername
            Seed__AdminPassword = Read-Host 'Demo administrator password' -MaskInput
            Seed__DemoPassword = Read-Host 'Demo customer password' -MaskInput
        }

        if ([string]::IsNullOrWhiteSpace($seedSettings.Seed__AdminPassword) -or
            [string]::IsNullOrWhiteSpace($seedSettings.Seed__DemoPassword)) {
            throw 'Both passwords are required when using -SeedDemo.'
        }

        foreach ($setting in $seedSettings.GetEnumerator()) {
            $originalEnvironment[$setting.Key] = [Environment]::GetEnvironmentVariable($setting.Key, 'Process')
            [Environment]::SetEnvironmentVariable($setting.Key, $setting.Value, 'Process')
        }
    }

    dotnet run --project $project --launch-profile http
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet run exited with code $LASTEXITCODE."
    }
}
finally {
    foreach ($setting in $originalEnvironment.GetEnumerator()) {
        $variable = "Env:$($setting.Key)"
        if ($null -eq $setting.Value) {
            Remove-Item -LiteralPath $variable
        }
        else {
            Set-Item -LiteralPath $variable -Value $setting.Value
        }
    }
}
