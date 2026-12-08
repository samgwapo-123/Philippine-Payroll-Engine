# Philippine Payroll Engine

An explainable Philippine payroll workspace for a business Owner and its employees. Owners manage employee records, attendance-based pay periods, review and release payroll; employees can access only their own released payslips. The included demo dataset represents a **fictional Cebu café** with about 15 monthly paid employees. The project is a classroom and portfolio demonstration, not a real client's system.

> **Computation aid, not a compliance product.** This software is not certified for legal, tax, or payroll compliance. A qualified Philippine payroll professional must review statutory coverage, rule tables, worked examples, employer policies, and each result before any real compensation is processed.

## Problem and fictional client

The demo café needs a repeatable way to enter manual attendance, calculate semi-monthly pay, review employer and employee contributions separately, and explain where each value came from. The client, employees, IDs, and payroll periods in the demo dataset are fictional. Government ID fields contain masked fake values only.

## Features

- Owner and Employee roles, employee records, masked government IDs, and employee-only released payslips.
- Semi-monthly pay periods and manual paid-day attendance with reason logging.
- Deterministic server-side gross pay, SSS, PhilHealth, Pag-IBIG, BIR withholding, employer contributions, and net pay calculations.
- Effective dated, source linked rule schedules. Unverified and missing schedules block normal approval.
- Draft → For Review → Approved → Released. Released entries can be corrected through a new linked record; the old snapshot remains preserved. Unapproved entries may be voided with a reason. Audit history is append-only.
- Immutable approval snapshots retain attendance basis, formulas, rule versions, rule source URLs, effective dates, applicability, verifier status, and approval identity/time.
- Employee payslip screen and PDF, including formulas, rule versions, source trace, and separate employee/employer component shares.
- Owner contribution summary with employee contributions, employer contributions, BIR withholding, and net pay shown in separate columns.
- Fictional café demo seed: an explicit `DemoCafe:Enabled` setting creates 15 employees, fake masked IDs, attendance for a draft cutoff, and periods in several workflow states. It does not precompute sample peso payroll records. The setting defaults off outside Development.
- PostgreSQL through Supabase's session pooler, with EF migrations applied at application startup.

## Architecture

- `Payroll.Domain`: calculation models, effective rule schedule contract, calculators, and workflow policies.
- `Payroll.Web/Components`: Blazor UI; `Models`: application and payroll models; `Services`: PDF generation; `Data`: EF Core context, migrations, and seeders.
- `Payroll.Tests`: domain, database integration, workflow, and authenticated endpoint tests.
- `PAYROLL_DATABASE` provides the PostgreSQL connection string in development and production. The application requires SSL and refuses to start without this setting. SQLite is used only by isolated automated tests.
- Payroll calculations run on the server. Approved amounts and snapshots cannot be edited; corrections create new linked payroll entries.

## Philippine rules and verification

Official source pages and documents reviewed on **2026-12-08**:

| Agency | Source and effective date recorded | Current project status |
| --- | --- | --- |
| SSS | [2025 SSS contribution table](https://www.sss.gov.ph/wp-content/uploads/2024/12/2025-SSS-Contribution-Table-rev.pdf), effective 2025-01-01; [SSS contribution page](https://www.sss.gov.ph/pay-contribution/) | Source schedule encoded; applicability and every calculation still need professional review. |
| PhilHealth | [CY2025 premium advisory](https://www.philhealth.gov.ph/advisories/2025/PA2025-0002.pdf), CY2025; [UHC rate schedule](https://www.philhealth.gov.ph/uhc/) lists through 2025 | The 2026 employer premium rate was not found in the official 2026 advisories checked on 2026-12-08. Real payroll approval for a 2026 pay date remains blocked. |
| Pag-IBIG | [Regular Savings program](https://pagibigfund.gov.ph/Membership_RegularSavings.html), member savings schedule; [official circular index](https://www.pagibigfund.gov.ph/about_publication_circulars_memberservices.html) | Source based schedule recorded; applicability and current treatment require professional review. |
| BIR withholding | [RR 11-2018 Annex E](https://bir-cdn.bir.gov.ph/local/pdf/Annex%20E%20RR%2011-2018.pdf), withholding table effective 2023-01-01 onward | Table encoded; taxability, compensation categories, and examples require professional review. |

The records preserve official source URL, effective date range, applicability, verification date, and verification status. Source presence alone does not mean that the project's treatment has been professionally approved. The planning documents in [`planning/`](planning/) contain the detailed rules and worked examples; peso examples still need qualified professional review before being treated as authoritative.

### PhilHealth 2026 limitation and demo carry-forward

PhilHealth's official materials reviewed for this project document the 2025 premium schedule: 5% of monthly basic salary, with a ₱10,000 monthly floor and ₱100,000 monthly ceiling, ordinarily shared equally by employee and employer. No 2026 employer premium rate was located in the official 2026 advisories checked on 2026-12-08. Therefore, real payroll approval for 2026 remains blocked.

For a Development demonstration only, setting `Payroll__AllowUnverifiedPhilHealth2026Demo=true` enables an explicit carry-forward of the 2025 schedule. It is off by default, cannot be enabled in Production, requires Owner acknowledgement, and is marked **“DEMO ONLY — NOT OFFICIALLY VERIFIED”** on the payroll screen, employee payslip screen, snapshot, and PDF. It must not be used for real payroll.

## Supabase PostgreSQL setup

1. Create a Supabase project and open **Connect**. Select the **Session pooler** connection mode. Use its host, port, database, and username; the session pooler supports EF migrations and PostgreSQL session behavior.
2. Store the connection in .NET User Secrets for local development. Use Npgsql's key-value format and keep the password between `Password=` and the next semicolon:

   ```powershell
   dotnet user-secrets set "PAYROLL_DATABASE" "Host=<session-pooler-host>;Port=5432;Database=postgres;Username=postgres.<project-ref>;Password=<database-password>;SSL Mode=Require" --project Payroll.Web
   ```

3. Configure the initial Owner and Development Employee credentials locally. The Development seed links the Employee to fictional record `CAF-001`:

   ```powershell
   dotnet user-secrets set "Bootstrap:OwnerEmail" "owner@example.test" --project Payroll.Web
   dotnet user-secrets set "Bootstrap:OwnerPassword" "<choose-a-local-password>" --project Payroll.Web
   dotnet user-secrets set "DemoCafe:EmployeeEmail" "employee@example.test" --project Payroll.Web
   dotnet user-secrets set "DemoCafe:EmployeePassword" "<choose-a-local-password>" --project Payroll.Web
   ```

4. Enable the fictional seed for local development and start the app. It applies EF migrations through the session pooler and creates the Owner and Employee roles. The seed defaults off unless `DemoCafe:Enabled` is true. Supply Employee email and password settings if the demo Employee account should be created and linked to `CAF-001`.

   ```powershell
   dotnet user-secrets set "DemoCafe:Enabled" "true" --project Payroll.Web
   dotnet watch --project Payroll.Web
   ```

Production reads the same Npgsql key-value string from the environment variable **`PAYROLL_DATABASE`**. Set it in the hosting provider's secret settings, not in a committed file. Format: `Host=<session-pooler-host>;Port=5432;Database=postgres;Username=postgres.<project-ref>;Password=<database-password>;SSL Mode=Require`. `SSL Mode=Require` is enforced by the application even if omitted.

### Row level security

The `20261208180000_EnableRowLevelSecurity` EF migration enables PostgreSQL RLS on all seven ASP.NET Core Identity tables and the seven payroll tables (`Employees`, `PayPeriods`, `AttendanceRecords`, `PayrollEntries`, `StatutoryRules`, `AuditLogs`, and `PayrollApprovals`). The Render deployment adds `DataProtectionKeys` in its own migration with RLS enabled as well. These migrations run at startup. Check status in the Supabase SQL Editor with:

```sql
select tablename, rowsecurity
from pg_tables
where schemaname = 'public'
order by tablename;
```

RLS is an additional database boundary. The server connects with its private database credential, and application authorization still enforces employee ownership and released payslip access. Do not expose this connection string to browser code or use it as a client credential.

## First-time account setup and payroll workflow

Use the in-app **How to use this app** guide from the navigation for the complete Owner and Employee walkthrough. Owner access is provisioned by the project administrator through the `Bootstrap__OwnerEmail` and `Bootstrap__OwnerPassword` settings; public registration does not grant Owner permissions. Employees register with their work email, then the Owner creates the employee record using that same email to link it to the account. Once linked, an Employee can view and download only their own released payslips. Owners verify source-backed rules, add employees, create pay periods and attendance, review and approve payroll, then release payslips. This demo is fictional and is not certified payroll software.

## Run locally

Install the .NET 10 SDK, then from the repository root:

```powershell
dotnet watch --project Payroll.Web
```

Complete the Supabase connection, demo toggle, and local login secret steps above. The app starts with the fictional seed only when `DemoCafe:Enabled` is true.

## Deploy a demo on Render

The app is configured for Render's Docker-based web service. Render builds the checked-in `Dockerfile` from the connected GitHub repository. The container runs ASP.NET Core 10, listens on `0.0.0.0:$PORT` (Render's default is `10000`), forwards Render's HTTPS scheme to ASP.NET Core, and exposes `/healthz` as its health check. Render supports inbound WebSockets, including Blazor Server's SignalR circuit. A free service sleeps after 15 minutes without inbound traffic and takes about a minute to wake; active WebSocket traffic counts as inbound traffic. Its filesystem is ephemeral and Render can restart it at any time. [Render Web Services](https://render.com/docs/web-services), [WebSockets](https://render.com/docs/websocket), [Free instance limits](https://render.com/docs/free), [ASP.NET Core forwarded headers](https://learn.microsoft.com/en-us/aspnet/core/breaking-changes/8/forwarded-headers-unknown-proxies).

1. Sign in to [Render](https://dashboard.render.com/) and connect the GitHub account that can access this repository. Choose **New → Web Service**, select `samgwapo-123/Philippine-Payroll-Engine`, branch `master`, and runtime **Docker**. Keep the root directory blank and Dockerfile path as `./Dockerfile`.
2. Choose a service name and region. Render's free service should be treated as a demo only. Click **Advanced** and set the health check path to `/healthz`.
3. Add these environment variables in the Render dashboard. Enter secrets directly there; never add them to GitHub files, a Docker build argument, or the repository. `PORT` is supplied by Render (default `10000`) and does not need to be entered manually.

   | Key | Value |
   | --- | --- |
   | `ASPNETCORE_ENVIRONMENT` | `Production` |
   | `PAYROLL_DATABASE` | Supabase session-pooler Npgsql string: `Host=<pooler-host>;Port=5432;Database=postgres;Username=<pooler-user>;Password=<database-password>;SSL Mode=Require` |
   | `Bootstrap__OwnerEmail` | Owner login email for this demo |
   | `Bootstrap__OwnerPassword` | A strong, unique Owner password |
   | `DemoCafe__Enabled` | `true` to seed the 15 fictional employees, masked fake IDs, attendance, and periods in multiple states |
   | `DemoCafe__EmployeeEmail` | Optional demo Employee email linked to `CAF-001` |
   | `DemoCafe__EmployeePassword` | A strong, unique demo Employee password |
   | `DataProtection__UseDatabase` | `true` |

`PAYROLL_DATABASE` must be the Npgsql key-value format, not the URI form. Use Supabase's session pooler host/user and require TLS with `SSL Mode=Require`. Use fictional account emails/passwords for this demo. The normal application keeps the demo flag off unless explicitly enabled.
4. Click **Create Web Service**. Wait for the Docker build and health check to pass. Render deploys automatically when commits reach the connected branch. Startup applies EF migrations through the Supabase session pooler before the app becomes healthy.
5. Open the Render service URL, confirm `/healthz` returns HTTP 200, sign in with the configured Owner, and test the optional Employee login. Follow the [live-site verification checklist](#live-site-verification-checklist) below.

### Data Protection keys on Render Free

Render Free has no persistent disk: files in the container are lost on deploy, restart, or spin-down. This app therefore stores ASP.NET Core Data Protection keys in a `DataProtectionKeys` table in Supabase when `DataProtection__UseDatabase=true`. A migration creates the table and enables RLS, and one stable Data Protection application name is used across deployments. Keep the database credential secret because it can access this key ring. If the key table is intentionally cleared or the application name changes, existing sign-in cookies become invalid and users must sign in again. Live Blazor circuits are in memory and cannot survive a service restart; after a wake or deploy, users may need to reload the page, but the persistent key ring keeps their login cookie usable. Paid Render web services can instead use a persistent disk, but this demo does not need one. [Render Free limits](https://render.com/docs/free), [Persistent disks](https://render.com/docs/disks), [Microsoft Data Protection EF storage](https://learn.microsoft.com/en-us/aspnet/core/security/data-protection/configuration/overview).

Free Render services are for hobby/testing use, not production payroll. They may sleep, restart, or be suspended if a free service initiates unusually high external traffic; this app connects to Supabase outside Render. Do not enter real employee identity or payroll data. Real workloads need paid hosting with persistent storage, backups, and an availability plan. [Render free-service limits](https://render.com/docs/free).

## Live-site verification checklist

- [ ] Render deploy is live and `/healthz` returns HTTP 200 after a fresh deploy and wake from idle.
- [ ] Review Render logs for startup/database/migration errors without copying secrets into a ticket or log.
- [ ] Open the home page and directly refresh `/employees`, `/periods`, `/rules`, `/payroll`, `/reports`, `/audit`, and `/my-payslips`; confirm unauthorized routes redirect to login.
- [ ] Sign in as Owner; confirm owner screens load and create/save validation and database errors are friendly.
- [ ] Sign in as Employee; confirm only that employee's released payslips are available and Owner-only routes remain blocked.
- [ ] Check a released payslip PDF, responsive layouts at phone width, and browser console/network errors.
- [ ] Leave the site idle for over 15 minutes, open it again, and verify the wake page, login cookie, database-backed key ring, and a new Blazor Server WebSocket connection.
- [ ] Redeploy once, then confirm the session cookie still works with the existing `DataProtectionKeys` table.

## Tests

```powershell
dotnet test PayrollEngine.sln
```

Tests cover deterministic domain behavior, rule verification gates and demo opt-in, immutable snapshots, report aggregates, and employee-only payslip access. SQLite is configured only inside the integration test host; normal app startup always requires the Supabase PostgreSQL connection.

## Screenshots and live demo

- Screenshots: **pending** (`docs/screenshots/`)
- Live demo: **pending Render service setup and deployment**
