[CmdletBinding()]
param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Debug',

    [switch]$NoRestore
)

$ErrorActionPreference = 'Stop'
$solution = Join-Path $PSScriptRoot '../IndustrialCRM.slnx'
$buildArguments = @('build', $solution, '--configuration', $Configuration)

if ($NoRestore) {
    $buildArguments += '--no-restore'
}

dotnet @buildArguments
if ($LASTEXITCODE -ne 0) {
    throw "dotnet build exited with code $LASTEXITCODE."
}
