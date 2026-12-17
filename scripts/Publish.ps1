# Development-only publish. Intended for local testing, not public hosting.
# Run from any directory with: .\scripts\Publish.ps1

$projectRoot = Split-Path -Parent $PSScriptRoot
$projectFile = Join-Path $projectRoot "ChurchOrganizationSystem.csproj"
$outputDirectory = Join-Path $projectRoot "artifacts\publish\Development"

& dotnet publish $projectFile `
    --configuration Debug `
    --output $outputDirectory

if ($LASTEXITCODE -ne 0) {
    throw "Development publish failed."
}

Write-Host "Development publish completed: $outputDirectory"
Write-Host "Run with ASPNETCORE_ENVIRONMENT=Development and configure ConnectionStrings__DefaultConnection."
