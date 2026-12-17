# Church Management System — Development Only

This package is configured for the ASP.NET Core `Development` environment only.
It is intended for local development and testing in VS Code. Do not deploy this
configuration to a public hosting service: Development mode can expose detailed
errors and developer diagnostics.

## Run locally

1. Open this folder in VS Code (the folder containing `ChurchOrganizationSystem.csproj`).
2. Configure a development database connection using User Secrets or an environment variable.
3. In the VS Code terminal, run:

   ```powershell
   $env:ASPNETCORE_ENVIRONMENT = "Development"
   $env:ConnectionStrings__DefaultConnection = "YOUR_DEVELOPMENT_DATABASE_CONNECTION_STRING"
   dotnet restore
   dotnet run
   ```

The project uses `ConnectionStrings:DefaultConnection` in Development. It does not
read `ConnectionStrings:DemoConnection` in this package.

## Publish local Development build

Run:

```powershell
.\scripts\Publish.ps1
```

Output is written to `artifacts/publish/Development`.

## Demo login shortcuts

The existing login code enables its built-in demo-account setup in Development.
It uses `DemoAccounts:Password` from `appsettings.Development.json`. The database
must be reachable, and the existing setup flow applies when the database has no users.

All application pages and business functionality are retained. This package changes
only environment/publishing configuration; it does not migrate or reset the database.
