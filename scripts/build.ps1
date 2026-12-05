$ErrorActionPreference = 'Stop'
$env:DOTNET_CLI_HOME = Join-Path $PSScriptRoot '..\.dotnet-local'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
dotnet build (Join-Path $PSScriptRoot '..\KodimansAllInOne.sln') --configuration Release -m:1
exit $LASTEXITCODE

