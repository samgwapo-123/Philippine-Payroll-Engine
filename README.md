# Philippine Payroll Engine

An explainable payroll computation aid for a **fictional Cebu café** with about 15 monthly paid employees. The project demonstrates attendance based semi-monthly payroll, Philippine contribution schedules, approval history, and employee payslips. It is a classroom and portfolio project, not a real client's system.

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

The `20261208180000_EnableRowLevelSecurity` EF migration enables PostgreSQL RLS on all 14 application tables: all seven ASP.NET Core Identity tables and `Employees`, `PayPeriods`, `AttendanceRecords`, `PayrollEntries`, `StatutoryRules`, `AuditLogs`, and `PayrollApprovals`. It runs with the rest of the migrations at startup. Check status in the Supabase SQL Editor with:

```sql
select tablename, rowsecurity
from pg_tables
where schemaname = 'public'
order by tablename;
```

RLS is an additional database boundary. The server connects with its private database credential, and application authorization still enforces employee ownership and released payslip access. Do not expose this connection string to browser code or use it as a client credential.

## Run locally

Install the .NET 10 SDK, then from the repository root:

```powershell
dotnet watch --project Payroll.Web
```

Complete the Supabase connection, demo toggle, and local login secret steps above. The app starts with the fictional seed only when `DemoCafe:Enabled` is true.

## Free demo deployment: MonsterASP.NET

MonsterASP.NET Free supports modern .NET, Blazor Server/WebSockets, and per-site environment variables. Its current Free limits are 256 MB RAM, 5 GB website storage, an EU-only datacenter, no AlwaysRunning option, no daily backup, and automatic archival after six months of inactivity. The provider says Free is for hobby, development, and testing; its Terms exclude production processing of personal data and commercial use. Use this deployment only as a fictional learning/demo site. Never enter real employee, identity, payroll, or account data. See the provider's [Free/Premium comparison](https://help.monsterasp.net/getting-started/first-steps/free-vs-premium), [WebSockets and SignalR guide](https://help.monsterasp.net/websites/configuration/websockets-signalr), and [Terms of Service](https://www.monsterasp.net/Terms/).

1. Create and activate a free account at [MonsterASP.NET](https://www.monsterasp.net/), then create a **Free** website. Choose **My own application**, a free `runasp.net` or `tryasp.net` subdomain, and note that Free sites run in Europe. The plan is for a small demo; Supabase is in Asia, so expect cross-region database latency.
2. In the site's **Scripting** settings choose the modern ASP.NET Core runtime (.NET 10) and **32-bit/x86** to match the self-contained publish and QuestPDF runtime. Enable HTTPS after upload; Blazor Server needs HTTPS for browser WebSockets (`wss://`).
3. In **Scripting → Environment variables**, add the app settings below and restart the application after saving. `PAYROLL_DATABASE` is the Npgsql key-value format shown in the Supabase section, with `SSL Mode=Require`. The app stores Identity Data Protection keys in the provider's private `../private/keys` directory so sign-in cookies survive restarts.

   | Name | Value |
   | --- | --- |
   | `ASPNETCORE_ENVIRONMENT` | `Production` |
   | `PAYROLL_DATABASE` | Secret Supabase session-pooler Npgsql string; `Host=...;Port=5432;Database=postgres;Username=...;Password=...;SSL Mode=Require` |
   | `DemoCafe__Enabled` | `true` to seed 15 fictional employees, masked fake IDs, draft attendance, and five periods in different states |
   | `DataProtection__KeysPath` | `../private/keys` |
   | `Bootstrap__OwnerEmail` | Fictional Owner login email |
   | `Bootstrap__OwnerPassword` | Strong demo Owner password |
   | `DemoCafe__EmployeeEmail` | Fictional demo Employee email, linked to `CAF-001` |
   | `DemoCafe__EmployeePassword` | Strong demo Employee password |

   Set all credentials in the provider's environment-variable screen, not in files, chat, or Git. Do not enable the unverified PhilHealth 2026 carry-forward for real payroll.
4. In the site's **Deploy** page, enable **WebDeploy** and obtain the Server, Site, Login, and Password values. In GitHub **Settings → Secrets and variables → Actions**, add repository secrets `WEBSITE_NAME`, `SERVER_COMPUTER_NAME`, `SERVER_USERNAME`, and `SERVER_PASSWORD` from that card. Keep all four secret values private. The workflow publishes a self-contained `win-x86` site from a Windows runner.
5. Open **Actions → Deploy MonsterASP.NET demo → Run workflow** on `master`. The manual-only workflow restores, builds, tests, publishes, and deploys. Once HTTPS is enabled, verify `https://<your-site>.runasp.net/healthz`, then sign in with the configured fictional Owner and Employee accounts. Startup applies EF migrations through the Supabase session pooler.

This free deployment is for a fake-data demonstration only, not a live payroll service. MonsterASP.NET can stop an idle site and its Free plan is limited to 256 MB RAM; memory pressure can recycle the app and disconnect active Blazor sessions. The provider enables HTTPS on Free sites by support request after upload. Its shared-hosting website egress address is shared and may change if the site moves; if Supabase network restrictions are enabled, allow the current host egress IP and recheck it after a move. See the provider's [environment-variable guide](https://help.monsterasp.net/websites/configuration/environment-variables), [publish guide](https://help.monsterasp.net/getting-started/first-steps/publish-first-application), [GitHub Actions Web Deploy guide](https://help.monsterasp.net/websites/git-deploy/github-actions), [Data Protection keys guide](https://help.monsterasp.net/websites/configuration/data-protection-keys), and [outbound IP guide](https://help.monsterasp.net/websites/configuration/outbound-ip-address).

## Tests

```powershell
dotnet test PayrollEngine.sln
```

Tests cover deterministic domain behavior, rule verification gates and demo opt-in, immutable snapshots, report aggregates, and employee-only payslip access. SQLite is configured only inside the integration test host; normal app startup always requires the Supabase PostgreSQL connection.

## Screenshots and live demo

- Screenshots: **pending** (`docs/screenshots/`)
- Live demo: **pending MonsterASP.NET account and deployment**
