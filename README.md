# SAÜ YMT — Club Operations Platform

Licensed under the [MIT License](LICENSE). Third-party components retain their own licenses and notices; see [third-party notices](docs/third-party-notices.md).

Phases 1–3 of a Turkish-language club workspace built with .NET 10 MVC, PostgreSQL, EF Core, Identity, Razor, Bootstrap 5, FullCalendar and SignalR. This modular monolith includes core operations, sponsorship, competition preparation and media management. SKS, finance and meetings remain roadmap modules.

## Included

- Administrator-created accounts, login/logout, mandatory first-login password change, account lockout and login rate limiting.
- Configurable board roles and committee/academic-term resource authorization enforced on the server.
- Academic terms, committee CRUD and membership/leadership assignment. Users and committees can be deactivated; historical operations are archived rather than deleted.
- Event CRUD, a dynamic checklist with responsibility/deadline/status, and preparation percentages excluding non-applicable items.
- Tasks with multiple assignees, list/paged Kanban/personal views, status history and protected document attachments.
- PostgreSQL-backed dashboard, event/task calendar, notification center, SignalR refresh and deduplicated deadline reminders.
- Responsive Turkish UI, light/dark themes and locally served client libraries.
- Company/contact management, sponsorship requests with multiple needs, assigned CRM conversations, drag-and-drop Kanban, contact history and private sponsor documents.
- Board-approved agreements, multiple support lines, bounded allocations, partial delivery records and currency-separated reporting. Event reports use their allocated share rather than copying a shared agreement's entire amount.
- Sponsor obligations reuse common tasks, including explicit assignments to media/other committees. Required needs drive the event sponsor checklist; event/need changes flag review without automatically cancelling agreements.

## Sponsorship workspace

Choose a committee's **“Sponsorluk operasyonlarını bu komite yönetsin”** option from committee management. Exactly one routing committee can be selected; names and global role labels do not identify the unit. Give its members term-scoped memberships and leadership as appropriate.

Start at **/Sponsorship**, or create an event need from **Event details → Sponsorluk**. Leaders route requests to sponsorship members; assigned members can start linked conversations. Progress the CRM, record interactions, draft support lines and allocate them to request needs. A board user approves the agreement; actual delivery is recorded afterward. Company contacts and negotiation finance remain protected from event-only members. See [sponsorship module](docs/modules/sponsorship.md) and [Phase 2 report](docs/phase-2-report.md).

Apply the new migration explicitly using the existing `--migrate` setup command. It extends the Phase 1 schema; do not reset the database.

Development-only fictional accounts/companies can be provisioned with:

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:Seed__Enabled = 'true'
$env:Seed__SponsorshipEnabled = 'true'
# Supply your own generated Seed__SponsorshipPassword and existing connection.
dotnet run --project src/SAUYMT.Web -- --seed-sponsorship
```

This explicit sample command uses the configured sponsorship committee or creates/selects the initial development committee. It provisions clearly labelled fictional source/sponsorship/media accounts, companies, contacts and research conversations. Accounts require a first-login password change. In the verified workspace, subsequent fictional account passwords are stored only in ignored `.local/phase2-passwords.json`; the initial seed password is in ignored `.local/devsettings.json`. No sample credentials are committed or used in Production.

Reminder settings: `Reminders__IntervalMinutes` (default 5), `SponsorshipReminders__Enabled` (default true) and `SponsorshipReminders__LookAheadHours` (default 24). Sponsor obligations use the common task reminder rather than producing duplicate alerts.

## Competition and media workspaces

Configure the explicit competition and media routing options in committee management, then assign leadership and members for the academic term. Start at **/Competition** and **/Media**. Competition research, evaluation, teams, recruitment, applications, stage results and preparation checklists use real persisted data. Team membership is independent of committee membership. Team tasks reuse the common task workspace; sponsorship requests retain a genuine team source.

Media requests retain a typed event/team/competition/sponsor/general source. Assign designers, reserve a version, attach private files, submit and review that exact version, and record platform publishing plans. A new version invalidates final approval. Publishing is manual on the external platform; actual date and URL are recorded here. Event checklist synchronization distinguishes approved posters/certificates from actual announcements. Sponsor media requests reuse the existing obligation task. Private event albums support photos and bounded video uploads.

See [competition](docs/modules/competition.md), [media](docs/modules/media.md), and [Phase 3 report](docs/phase-3-report.md). Apply the additive migration explicitly; normal startup does not migrate. No routing committee is inferred from its name.

Reminder settings for these modules: `Phase3Reminders__Enabled` (default true), `Phase3Reminders__LookAheadHours` (default 24) and `FileUploads__VideoMaxMegabytes` (default 64, bounded 1–100).

## Structure

```text
src/SAUYMT.Domain          Entities and business rules
src/SAUYMT.Application     Use cases, validation, access/storage contracts
src/SAUYMT.Infrastructure  EF/Identity/PostgreSQL, storage, reminders
src/SAUYMT.Web             MVC controllers, Razor, policies, SignalR
tests/SAUYMT.UnitTests
tests/SAUYMT.IntegrationTests
docs/                     Architecture, database, rules, roadmap
```

## Quick start: Windows

Requires .NET SDK 10.0.405 or later in the .NET 10 feature band and PostgreSQL 18. The project-local SDK in `.local/dotnet` can also be used in this workspace.

```powershell
# Initializes a separate PostgreSQL cluster inside .local on port 55432.
# Does not alter an existing PostgreSQL service.
.\scripts\Start-Local.ps1
```

Open **http://localhost:5080**. The helper generates unique initial credentials in ignored `.local/devsettings.json`; open that file locally to retrieve them. Change the initial administrator password on first login. The helper enables development-only sample records clearly labelled “Örnek”. Set `SAUYMT_POSTGRES_BIN` if PostgreSQL is installed elsewhere. `-SetupOnly` prepares the database without running the web app; `-SkipMigration` skips the explicit migration/provisioning step.

In this delivered workspace, the browser verification already completed the first-login change. The same ignored settings file contains a `CurrentPassword` field for that local administrator. This is development-only test state; fresh setups use `BootstrapPassword` until the user changes it.

To stop the helper's database (after stopping the web app):

```powershell
& 'C:\Program Files\PostgreSQL\18\bin\pg_ctl.exe' -D .local/postgres -m fast -w stop
```

## Docker Compose

Copy `.env.example` to `.env` and supply your own database password, bootstrap email and strong bootstrap password. Do not commit that file.

```sh
docker compose up -d db
docker compose --profile setup run --rm migrate
docker compose up -d web
```

The database has a healthcheck and persistent volume. Migrations are an explicit one-off job; ordinary web startup does not modify the schema. Compose binds the web port to localhost. The supplied Compose setup is for development; see [production requirements](docs/development-setup.md#production).

## Local SDK / Visual Studio / VS Code / Linux / WSL

Set the following environment variables using your shell, IDE launch configuration, or .NET user secrets. There are no default production credentials:

```text
ASPNETCORE_ENVIRONMENT=Development
ConnectionStrings__Default=Host=localhost;Database=sauymt;Username=YOUR_USER;Password=YOUR_SECRET
Bootstrap__Email=YOUR_ADMIN_EMAIL
Bootstrap__Password=YOUR_STRONG_INITIAL_PASSWORD
Seed__Enabled=false
```

```sh
dotnet restore SAUYMT.sln
dotnet build SAUYMT.sln --no-restore
dotnet run --project src/SAUYMT.Web -- --migrate
dotnet run --project src/SAUYMT.Web --urls http://localhost:5080
```

Visual Studio: open `SAUYMT.sln` with a version supporting .NET 10, select `SAUYMT.Web`, configure secrets and run. VS Code: use the C# tooling and its terminal/debug configuration. Linux/WSL: install .NET 10 and PostgreSQL 18 or run PostgreSQL in Docker, then use the commands above. Detailed instructions: [development setup](docs/development-setup.md).

Client files are committed under `wwwroot/lib`; Node is only needed to refresh them:

```sh
npm ci --no-audit --no-fund
npm run vendor
```

## Tests

```sh
dotnet test tests/SAUYMT.UnitTests
# Set SAUYMT_TEST_CONNECTION to an isolated PostgreSQL server connection.
# The test account needs CREATE DATABASE privileges.
dotnet test SAUYMT.sln
```

Integration tests create a randomly named `sauymt_tests_<guid>` database, apply the actual migrations, use real Identity cookies/CSRF and drop only that database afterward. They fail clearly if the connection is absent; PostgreSQL tests are never silently replaced with an in-memory provider. Never point tests at a production server.

## Delivery boundaries

See [verification](docs/verification.md) for commands actually run and limitations, [authorization](docs/authorization-matrix.md), [architecture](docs/architecture.md) and [roadmap](docs/development-roadmap.md). Invitations/email delivery, password reset delivery, member profile photos, reusable checklist templates, general document search, announcement authoring, financial transactions and external university integrations remain outside the delivered scope. Sponsor and task files use private storage; company images can be viewed through an authorized image endpoint. Export and advanced reporting are future work.
