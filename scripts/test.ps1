$ErrorActionPreference = 'Stop'
$env:DOTNET_CLI_HOME = Join-Path $PSScriptRoot '..\.dotnet-local'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$solution = Join-Path $PSScriptRoot '..\KodimansAllInOne.sln'
dotnet build $solution --configuration Release -m:1
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
foreach ($testProject in @('Kodimans.LocalAccess.Tests', 'Kodimans.Theme.Tests', 'Kodimans.App.Tests')) {
    $project = Join-Path $PSScriptRoot "..\tests\$testProject\$testProject.csproj"
    dotnet run --project $project --configuration Release --no-build
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}
exit 0

