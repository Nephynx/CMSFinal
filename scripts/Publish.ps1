# This project has one supported publish target: the isolated Demo deployment.
# Run from any directory with: .\scripts\Publish.ps1

$projectRoot = Split-Path -Parent $PSScriptRoot
$projectFile = Join-Path $projectRoot "ChurchOrganizationSystem.csproj"
$outputDirectory = Join-Path $projectRoot "artifacts\publish\Demo"

& dotnet publish $projectFile `
    --configuration Release `
    --output $outputDirectory


if ($LASTEXITCODE -ne 0) {
    throw "Demo publish failed."
}

Write-Host "Demo publish completed: $outputDirectory"
Write-Host "Set ASPNETCORE_ENVIRONMENT=Demo and configure ConnectionStrings__DemoConnection on the demo host."
