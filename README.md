# Church Organization System — Demo Deployment

This project is configured for **Demo publishing only**. The application features and pages are kept in the source project; the deployment configuration uses a separate demo hosting service and a separate demo database connection.

## Demo hosting configuration

The Render service is defined in `render.yaml` and deploys the `Supabased` branch using `DockerFile`.

Set these environment variables in the demo hosting service:

- `ASPNETCORE_ENVIRONMENT` = `Demo`
- `ConnectionStrings__DemoConnection` = the connection string for the dedicated demo Supabase database

Do not put the database connection string in a committed settings file. The application requires `ConnectionStrings__DemoConnection` when running in the Demo environment and maps that value internally to the connection name used by the existing application pages. It does not fall back to a local or unrelated database connection.

## Publish locally for the demo

Run this from PowerShell in the project directory:

```powershell
.\scripts\Publish.ps1
```

The output is written to `artifacts/publish/Demo`. The demo settings file is included; development settings are excluded.

## Important

- Demo publishing is the only publish target in this project.
- Keep the demo database separate from any development or other project database.
- Configure the demo connection string only in the demo host's environment settings.
- The local `Development` launch profiles remain available for development and do not change the demo host's database connection.
