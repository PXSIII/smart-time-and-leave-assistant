# Step-by-step: VS Code → free hosting (GitHub Pages + Koyeb + Neon)

This guide deploys the Sprint 1 React frontend to GitHub Pages, the .NET 8 API to a Koyeb Free Instance, and PostgreSQL to Neon's Free plan. Render is not used.

> Free plans have quotas and provider terms can change. Before creating each resource, confirm the dashboard explicitly shows **Free / $0**. Do not select a paid instance or enable paid add-ons.

## Part A — Open and prepare the project in VS Code

1. Download and extract `SmartTime_Time_Module_Free_Hosting.zip`.
2. Open VS Code.
3. Select **File → Open Folder** and choose the extracted `smart-time-and-leave-assistant(2)` folder (the folder containing `frontend`, `backend`, `docker-compose.yml`, and `README.md`).
4. Open **Terminal → New Terminal**. Confirm the terminal is at the project root:
   ```bash
   pwd
   ls
   ```
5. Install prerequisites if they are not already installed:
   - .NET 8 SDK
   - Node.js 20 or later
   - Docker Desktop (for local Docker Compose testing)
   - Git

## Part B — Run locally before hosting

1. In the VS Code terminal, copy the environment template:
   ```bash
   cp .env.example .env
   ```
2. Open `.env` and replace the placeholders using the separate `CREDENTIALS_AND_ENVIRONMENT.txt` file. Do not commit `.env`.
3. Start PostgreSQL and the API:
   ```bash
   docker compose up -d --build
   ```
4. Confirm the API is healthy:
   ```bash
   curl http://localhost:10000/api/health
   ```
   Expected JSON: `{"status":"ok"}`.
5. Open a **second** VS Code terminal:
   ```bash
   cd frontend
   cp .env.example .env.local
   npm install
   npm run dev
   ```
6. Open `http://localhost:5173`.
7. Sign in with one of the demo accounts below. All use `Password@123`:
   - `hr@smarttime.demo`
   - `it@smarttime.demo`
   - `pm@smarttime.demo`
   - `manager@smarttime.demo`
   - `leader@smarttime.demo`
   - `employee@smarttime.demo`
   - `ishara@smarttime.demo`

If local testing fails, stop here and fix it before deploying. The backend requires .NET 8 and a reachable PostgreSQL database.

## Part C — Create the free PostgreSQL database on Neon

1. Open [Neon](https://neon.com/) and create an account.
2. Create a new project. Select the **Free** plan and a region reasonably close to the API region.
3. Create or select the database and copy its PostgreSQL connection string. Use the pooled connection string if Neon offers one for the project.
4. Keep the connection string private. It contains the database username and password.
5. Do not paste the connection string into source code, `appsettings.json`, GitHub commits, screenshots, or this guide.

Neon Free currently lists 1 GB storage per project, 100 compute-unit hours per month, and 5 GB public network transfer per project. The compute scales to zero when idle. Check the current [Neon plan limits](https://neon.com/docs/introduction/plans) before the demo.

## Part D — Deploy the ASP.NET Core API on Koyeb Free

1. Open [Koyeb](https://www.koyeb.com/) and sign in.
2. Start creating a **Web Service** from your GitHub repository. Connect the repository containing this project.
3. Choose Dockerfile deployment.
4. Set the Docker build context to the repository root and the Dockerfile path to:
   ```text
   backend/SmartTime.Api/Dockerfile
   ```
5. Choose the **Free Instance** only. The documented free instance is 512 MB RAM, 0.1 vCPU and 2 GB SSD, and scales to zero after one hour without traffic. If your account does not offer a $0 Free Instance, stop and do not select a paid plan.
6. Configure the service's exposed HTTP port as:
   ```text
   8080
   ```
7. Add these environment variables in the Koyeb service settings:

   | Variable | Value |
   |---|---|
   | `ASPNETCORE_ENVIRONMENT` | `Production` |
   | `ASPNETCORE_URLS` | `http://+:8080` |
   | `ConnectionStrings__Default` | Your Neon PostgreSQL connection string |
   | `Jwt__Key` | The generated long random JWT key from the separate credentials file |
   | `FrontendUrl` | `https://YOUR-GITHUB-USERNAME.github.io/SurgeGlobalSmartTimeAndLeaveAssistant` |
   | `Seed__DemoData` | `true` |
   | `Seed__DemoPassword` | `Password@123` |

   Replace `YOUR-GITHUB-USERNAME` with the GitHub username that owns the repository. If you renamed the repository, use that repository name in the URL.
8. Deploy the service and wait for the deployment to become healthy.
9. Copy the public HTTPS service URL, for example `https://your-service-name.koyeb.app`.
10. Test the API health endpoint in a browser:
    ```text
    https://YOUR-KOYEB-API-URL/api/health
    ```
    It should return `{"status":"ok"}`.

The API creates the schema and demo data on its first start. Do not repeatedly delete/recreate the Neon database after the demo data has been created.

### Email / activation note

The supplied application does not integrate with a real SMTP provider. Activation and password-reset messages are written to the API logs and to a `dev-emails` folder in the running container. For a demo, inspect the Koyeb runtime logs after creating an employee or requesting a reset, and copy the generated link. This is not suitable for real employee onboarding; use a real email provider before production use.

## Part E — Configure GitHub Pages for the frontend

1. Push the project to a GitHub repository. The workflow is configured to deploy from the `main` branch.
2. On GitHub, open the repository → **Settings → Pages**.
3. Under **Build and deployment**, set **Source** to **GitHub Actions**.
4. Open **Settings → Secrets and variables → Actions → Variables**.
5. Click **New repository variable**:
   - Name: `VITE_API_BASE_URL`
   - Value: the Koyeb API base URL only, e.g. `https://your-service-name.koyeb.app` (no trailing `/api`).
6. Save the variable.
7. Confirm `frontend/vite.config.js` has the correct repository base path:
   ```js
   base: '/SurgeGlobalSmartTimeAndLeaveAssistant/',
   ```
   If your repository has a different name, replace the path with `/<YOUR-REPOSITORY-NAME>/`.
8. Commit and push the changes to `main`. In VS Code:
   ```bash
   git add .
   git commit -m "Configure free hosting"
   git push origin main
   ```
9. Open the repository's **Actions** tab. Wait for **Deploy React Frontend to GitHub Pages** to complete successfully.
10. Your frontend URL will be:
    ```text
    https://YOUR-GITHUB-USERNAME.github.io/SurgeGlobalSmartTimeAndLeaveAssistant/
    ```

The project uses React Router's `HashRouter`, so page routes use `/#/login`, `/#/timesheet`, etc. This avoids GitHub Pages deep-link 404 errors.

## Part F — Final hosted smoke test

1. Open the GitHub Pages URL.
2. Log in as `hr@smarttime.demo` / `Password@123`.
3. Confirm the dashboard loads and the browser console has no CORS or mixed-content errors.
4. Test each role with its demo account.
5. Confirm the API health endpoint still returns `{"status":"ok"}`.
6. If the API has been idle, the first request may take longer while the free service wakes up.
7. Do not enter real employee or company data into this student demo.

## Part G — Updating the deployed website

After the initial setup, changes are published by pushing commits to `main`:

```bash
git add .
git commit -m "Update Sprint 1 application"
git push origin main
```

GitHub Actions rebuilds and republishes the frontend. Koyeb redeploys the backend when its Git deployment is configured for automatic deployment. The public GitHub Pages URL stays the same unless the GitHub username or repository name changes.

## Useful official documentation

- [Vite: Deploying a static site to GitHub Pages](https://vite.dev/guide/static-deploy)
- [GitHub: Deploying a website with GitHub Actions](https://docs.github.com/en/pages/getting-started-with-github-pages/using-custom-workflows-with-github-pages)
- [Koyeb: Free instances](https://www.koyeb.com/docs/reference/instances)
- [Neon: Plans and limits](https://neon.com/docs/introduction/plans)
