# Portfolio (Nuxt + ASP.NET Core API)

Two applications:
- `web/`: Nuxt 4 (Vue 3, TypeScript). Public pages are rendered on the server, the admin panel runs in the browser. It forwards `/api`, `/files` and `/health` to the API.
- repository root: ASP.NET Core 9 JSON API with EF Core and SQL Server.

## Requirements
- Docker, or for local development: .NET SDK 9 and Node.js 24.

## Docker (recommended)
1) Create `.env` (not committed to git):
```bash
cp .env.example .env
```
Update at least `MSSQL_SA_PASSWORD` in `.env`.

2) Run:
```bash
docker compose up -d --build
```

Then open `http://localhost:8080/`.

Compose starts three services: `web` (the only one published, on `127.0.0.1:8080`), `portfolio` (API) and `mssql`. The API applies migrations on startup and seeds default data only when profile data is missing. SQL Server is bound to `127.0.0.1:1433`.

## Local development
Backend on `http://localhost:5017`:
```bash
dotnet run
```

Frontend on `http://localhost:3000`, in a second terminal:
```bash
cd web
npm install
npm run dev
```

Set `NUXT_API_BASE` if the API listens elsewhere.

## Database (EF Core + SQL Server + Migrations)
If `ConnectionStrings:Portfolio` is set, the app reads portfolio content from SQL Server via EF Core.

Startup flow:
- applies pending EF Core migrations (`Database.Migrate()`),
- then runs seeding (only when database is empty).

For older databases created with `EnsureCreated`, startup performs a one-time baseline:
- if portfolio tables exist but `__EFMigrationsHistory` is missing,
- the app marks the initial migration as already applied,
- then uses normal EF migrations from that point on (without data loss).

- Docker Compose sets the connection string automatically (service name `mssql`).
- For local run you can point it at your own SQL Server instance:
  - `ConnectionStrings__Portfolio="Server=localhost,1433;Database=portfolio;User Id=sa;Password=...;TrustServerCertificate=True"`

To open the database in a GUI client:
- Host: `localhost`
- Port: `1433`
- User: `sa`
- Password: value of `MSSQL_SA_PASSWORD` from your `.env`
- Database: `portfolio` (optional; can connect to `master` too)

### Creating a new migration (developer workflow)
```bash
dotnet ef migrations add <MigrationName> --project Portfolio.csproj --startup-project Portfolio.csproj --output-dir Data/Migrations
```

Applying migrations manually:
```bash
dotnet ef database update --project Portfolio.csproj --startup-project Portfolio.csproj
```

## Admin panel (internal)
The panel edits the portfolio data stored in SQL Server.

- By default it is disabled (`Admin:Enabled=false`) and returns 404.
- Enable it in `.env` with `ADMIN_ENABLED=true` and `ADMIN_PASSWORD=...` (outside Docker: `Admin__Enabled`, `Admin__Password`).
- Use the "Log in" link in the navigation bar, or open `/admin/login`.

The panel covers the profile, technologies, hobbies, education, experience, social links and work hours.

## Work hours (`/admin/hours`)
Needs SQL Server: all data is kept in the `HoursDocuments` table, with daily copies in `HoursBackups`.

Existing data from the desktop app can be imported in the Settings tab by uploading `dane2.json`. Do not commit that file.

## Fun leaderboard
- The mini-game (`/fun`) stores leaderboard entries in SQL table `PortfolioGameScores`.
- API endpoints:
  - `GET /api/fun/leaderboard?limit=10`
  - `POST /api/fun/leaderboard` with JSON body:
    - `playerName` (2-80 chars)
    - `score` (> 0)
- The submit endpoint is rate-limited per IP (`fun-leaderboard-submit` policy).

## Observability
- Health checks:
  - `GET /health`
  - `GET /health/live`
  - `GET /health/ready`
- Basic telemetry (counters + duration) for CV sending is emitted via `System.Diagnostics.Metrics` under `Portfolio` meter.

## Security
- Security headers and a Content Security Policy are set by both applications; pages allow scripts only with a per-request nonce.
- Changing requests need an antiforgery token from `GET /api/antiforgery`.
- Rate limiting covers login, CV e-mail sending and leaderboard submissions.

## Tests
```bash
dotnet test
```

```bash
cd web
npm test
npm run typecheck
```

## E-mail sending
The contact form and sending the CV to a visitor are both controlled by `EmailSettings.Enabled` (default: `false`). Without SMTP the contact buttons open the visitor's mail app.

For local secrets use user-secrets or environment variables; when enabled, Host/User/Password must be provided.

In Docker Compose, configure SMTP in `.env`:
- `EMAIL_ENABLED=true`
- `EMAIL_FROM_ADDRESS=...`
- `EMAIL_FROM_DISPLAY_NAME=...`
- `EMAIL_HOST=...`
- `EMAIL_PORT=587`
- `EMAIL_USER=...`
- `EMAIL_PASSWORD=...`
