# Development setup

## Requirements

.NET 10 SDK selected by global.json, PostgreSQL 18, Git and optionally Docker Compose. Node 24/npm is needed only to regenerate committed client assets. `dotnet --info` should show the expected SDK; the workspace-local SDK is `.local/dotnet/dotnet.exe` on this Windows machine. Microsoft EF/Identity packages are pinned to 10.0.16; Npgsql EF 10.0.2 accepts EF 10.x. Do not upgrade only one Microsoft EF package without checking all references/tool versions.

## Windows helper

From the project root run `./scripts/Start-Local.ps1`. It creates an isolated cluster in `.local/postgres`, listening only on 127.0.0.1:55432, creates the development database, applies migrations/provisions the administrator and starts the web app at http://localhost:5080. Use `SAUYMT_POSTGRES_BIN` for another PostgreSQL bin directory. The generated secrets live in ignored `.local/devsettings.json`. Read them locally; never paste them into logs/issues.

Use `-SetupOnly` to avoid starting the web host, and `-SkipMigration` after schema setup when no migration is needed. Stop the host with Ctrl+C, and stop the helper database with `pg_ctl -D .local/postgres -m fast -w stop` using your PostgreSQL bin path. The helper leaves the database running across host restarts and does not modify the separately installed PostgreSQL service.

For tests in this workspace:

```powershell
$env:DOTNET_ROOT = Join-Path (Get-Location) '.local/dotnet'
$env:DOTNET_CLI_HOME = Join-Path (Get-Location) '.local/cli'
$env:PATH = "$env:DOTNET_ROOT;$env:PATH"
$env:SAUYMT_TEST_CONNECTION = (Get-Content .local/devsettings.json -Raw | ConvertFrom-Json).ConnectionString
dotnet test SAUYMT.sln --no-restore
```

## Linux / WSL and manual Windows setup

Create a PostgreSQL database and application user using your local administrative tools. Supply your own secrets via environment or user secrets. With bash:

```sh
export ASPNETCORE_ENVIRONMENT=Development
# Set ConnectionStrings__Default, Bootstrap__Email and Bootstrap__Password
# securely in your environment; see README for the key names.
dotnet restore SAUYMT.sln
dotnet tool restore
dotnet build SAUYMT.sln --no-restore
dotnet run --project src/SAUYMT.Web --no-build -- --migrate
dotnet run --project src/SAUYMT.Web --no-build --urls http://localhost:5080
```

PowerShell uses `$env:KEY = 'value'` for the same variables. Visual Studio and VS Code should use the same configuration through secrets/debug settings. No machine-specific connection string belongs in appsettings.json.

Seed data is opt-in: `Seed__Enabled=true` and environment Development are both required. Example entries contain “Örnek”; seed runs only when no academic term exists. Identity roles are provisioned by the explicit migration/setup command. Bootstrap email/password are required only when there are no accounts; there is no public registration or default account password.

## Migrations

```sh
dotnet tool restore
dotnet build SAUYMT.sln --no-restore
dotnet ef migrations add ChangeName --no-build --project src/SAUYMT.Infrastructure --startup-project src/SAUYMT.Web --output-dir Persistence/Migrations
dotnet ef migrations script --idempotent --no-build --project src/SAUYMT.Infrastructure --startup-project src/SAUYMT.Web -o migration.sql
```

Inspect the script, back up the database, apply in a maintenance/release job, then deploy the application. Use a dedicated migration account in production. Keep the runtime account's privileges limited. Never use EnsureCreated against a migration-managed database. The design-time factory accepts `ConnectionStrings__Default` but can generate migrations without a live server.

## Production

The provided Compose file is a development baseline, bound to localhost. In Production the app enforces HTTPS redirection, HSTS and secure cookies. Configure actual HTTPS endpoints/certificates or a trusted TLS reverse proxy with carefully restricted forwarded headers before exposure; the current source intentionally does not trust arbitrary proxy headers. Configure AllowedHosts to real hostnames. Do not set Production on the HTTP-only development Compose recipe and expect it to be a complete TLS deployment.

Persist App_Data for private uploads and Data Protection keys. Restrict filesystem permissions, configure appropriate key encryption/managed key protection, backup both database and files, and test restore. Local storage currently performs extension/MIME/header validation rather than malware scanning. Add a scanning/quarantine stage before opening uploads to untrusted users. Remove bootstrap secrets after initial provisioning; use a secret manager/orchestrator for real deployments. Browser/seed/test artifacts and .local/devsettings.json are local development data only.

Production deployment must pass Phase 6 hardening and operational gates from development-roadmap.md. The app does not integrate with official university systems or external email delivery in Phase 1.

## Phase 2 setup

Apply the additive SponsorshipWorkflows migration through the explicit --migrate command. Do not reset the existing database. Select one sponsorship routing committee in committee management, then assign term-scoped leaders/members. Optional fictional examples use --seed-sponsorship in Development with Seed__Enabled, Seed__SponsorshipEnabled and an externally supplied Seed__SponsorshipPassword. See README and docs/modules/sponsorship.md for details. The seeded accounts require password replacement. Company/contact/sample data and runtime files must not be promoted as real club records.

