# Smart Time & Leave Assistant — Sprint 1 (Time module)

Surge Global · Scenario 03 · Sprint 1 scope PB-01 to PB-06.

## Technology

- Frontend: React 18 + Vite + React Router (HashRouter for GitHub Pages)
- Backend: ASP.NET Core 8 Web API
- Database: PostgreSQL with Entity Framework Core
- Authentication: JWT sessions and BCrypt password hashing

## Project structure

```text
frontend/                  React/Vite application
backend/SmartTime.Api/     ASP.NET Core API
docs/                      project decisions and test execution notes
.github/workflows/         GitHub Pages deployment workflow
docker-compose.yml         local PostgreSQL + API
```

## Demo accounts

All demo accounts use `Password@123` (the test document's required demo password).

| Email | Role |
|---|---|
| hr@smarttime.demo | HR Admin |
| it@smarttime.demo | IT Admin |
| pm@smarttime.demo | Project Manager |
| manager@smarttime.demo | Manager |
| leader@smarttime.demo | Leadership |
| employee@smarttime.demo | Employee |
| ishara@smarttime.demo | Employee |

## Run locally in VS Code

Requirements: .NET 8 SDK, Node.js 20+, Docker Desktop.

1. Open this project folder in VS Code.
2. In the project root, copy `.env.example` to `.env`.
3. Fill the three values using the separate `CREDENTIALS_AND_ENVIRONMENT.txt` document.
4. Start PostgreSQL and the API:

   ```bash
   docker compose up -d --build
   ```

5. In a second terminal:

   ```bash
   cd frontend
   cp .env.example .env.local
   npm install
   npm run dev
   ```

6. Open `http://localhost:5173`.
7. API health: `http://localhost:10000/api/health`.

If Docker is unavailable, start PostgreSQL separately, set `ConnectionStrings__Default`, `Jwt__Key`, and `FrontendUrl` in the backend environment, then run `dotnet run` from `backend/SmartTime.Api`.

## Free deployment architecture (no Render)

- GitHub Pages: React frontend.
- Koyeb Free Instance: ASP.NET Core API container (one free instance, 512 MB RAM / 0.1 vCPU; suitable for a small demo, not production).
- Neon Free: PostgreSQL (free plan quotas apply; compute can scale to zero).

Follow `DEPLOYMENT_GUIDE.md` from the project root. The GitHub Pages workflow requires the GitHub repository variable `VITE_API_BASE_URL` to be set to the public API URL before the frontend build runs.

## Important demo limitations

- Activation and reset emails are not sent through an external email provider. The development `EmailService` writes the message to API logs and a `dev-emails` file inside the API container. On a hosted ephemeral container, use the provider's runtime logs to retrieve demo activation/reset links; do not use this implementation for real employee email.
- The application currently creates the PostgreSQL schema with EF Core `EnsureCreated` on first start. It is a student demo implementation; use migrations and a production email provider before real organisational use.
- The supplied 72-case test document has draft actual-outcome notes. A status of “Pass” in that document is not evidence of a fresh independent test run. See `docs/TEST_EXECUTION_STATUS.md`.
- Do not commit `.env`, `.env.local`, database connection strings, or JWT secrets.

## Feature scope

PB-01 Login; PB-02 organisation setup; PB-03 employee records; PB-04 projects and access approval; PB-05 timesheets; PB-06 manager approval. Leave-management features are outside Sprint 1.
