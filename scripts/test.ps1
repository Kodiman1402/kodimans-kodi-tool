$ErrorActionPreference = 'Stop'
$env:DOTNET_CLI_HOME = Join-Path $PSScriptRoot '..\.dotnet-local'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$solution = Join-Path $PSScriptRoot '..\KodimansAllInOne.sln'
$testArtifacts = Join-Path $PSScriptRoot '..\artifacts\test-run'
dotnet build $solution --configuration Release --artifacts-path $testArtifacts -m:1
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
foreach ($testProject in @('Kodimans.LocalAccess.Tests', 'Kodimans.AppPaths.Tests', 'Kodimans.Theme.Tests', 'Kodimans.LiveRegion.Tests', 'Kodimans.App.Tests', 'Kodimans.Diagnostics.Tests', 'Kodimans.Network.Tests', 'Kodimans.Health.Tests', 'Kodimans.Addons.Tests', 'Kodimans.Backup.Tests', 'Kodimans.RemoteControl.Tests', 'Kodimans.DeviceProfiles.Tests', 'Kodimans.FireTv.Tests', 'Kodimans.Vega.Tests', 'Kodimans.Cross.Tests')) {
    $project = Join-Path $PSScriptRoot "..\tests\$testProject\$testProject.csproj"
    dotnet run --project $project --configuration Release --artifacts-path $testArtifacts --no-build
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}
exit 0

