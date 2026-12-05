$ErrorActionPreference = 'Stop'
$env:DOTNET_CLI_HOME = Join-Path $PSScriptRoot '..\.dotnet-local'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$project = Join-Path $PSScriptRoot '..\tests\Kodimans.LocalAccess.Tests\Kodimans.LocalAccess.Tests.csproj'
dotnet build $project --configuration Release -m:1
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
dotnet run --project $project --configuration Release --no-build
exit $LASTEXITCODE
