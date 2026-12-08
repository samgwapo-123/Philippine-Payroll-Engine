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
- Fictional café development seed: 15 employees, fake masked IDs, attendance for a draft cutoff, and periods in several workflow states. It does not precompute sample peso payroll records.
- PostgreSQL in production, SQLite fallback for local Development, and EF migrations applied at application startup.

## Architecture

- `Payroll.Domain`: calculation models, effective rule schedule contract, calculators, and workflow policies.
- `Payroll.Web`: Blazor Web App with Interactive Server rendering, ASP.NET Core Identity, authorization, EF Core persistence, PDF generation, and UI.
- `Payroll.Tests`: domain, database integration, workflow, and authenticated endpoint tests.
- PostgreSQL is selected with `ConnectionStrings:DefaultConnection` or `PAYROLL_DATABASE`. Development without a connection string uses a local SQLite database. Production refuses to start without PostgreSQL configuration.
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

## Run locally

Install the .NET 10 SDK, then from the repository root:

```powershell
dotnet watch --project Payroll.Web
```

With no database connection configured, Development uses a local SQLite file under `Payroll.Web`. The demo café seed is Development only. The demo Owner and Employee account passwords are never included in the repository; configure them locally before first startup:

```powershell
dotnet user-secrets set "Bootstrap:OwnerEmail" "owner@example.test" --project Payroll.Web
dotnet user-secrets set "Bootstrap:OwnerPassword" "<choose-a-local-demo-password>" --project Payroll.Web
dotnet user-secrets set "DemoCafe:EmployeeEmail" "employee@example.test" --project Payroll.Web
dotnet user-secrets set "DemoCafe:EmployeePassword" "<choose-a-local-demo-password>" --project Payroll.Web
```

The development seed creates the Owner when both `Bootstrap` settings are present, creates the Employee when both `DemoCafe` employee settings are present, and links the Employee account to the first fictional employee. Without those settings, application startup still works and the fictional employee data is seeded without login accounts. You can add the User Secrets later and restart; the Employee login will then be created and linked to `CAF-001`.

For PostgreSQL, set a real connection string through User Secrets or an environment variable; never commit it:

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "<postgres-connection-string>" --project Payroll.Web
```

Or set `PAYROLL_DATABASE` in the process environment. PostgreSQL migrations run at startup. Development uses the SQLite fallback only when no connection string is supplied.

## Tests

```powershell
dotnet test PayrollEngine.sln
```

Tests cover deterministic domain structure, rule verification gates and demo opt-in, immutable snapshots, report aggregates, migration/schema compatibility, and employee-only PDF endpoint access. Verified peso examples are intentionally not asserted until qualified review confirms the examples and current official rule interpretation. The package vulnerability scan must also reach NuGet's vulnerability feed to make a complete online assessment.

## Docker and free preview deployment

Build locally:

```powershell
docker build -t ph-payroll .
docker run --rm -p 8080:8080 -e PORT=8080 -e PAYROLL_DATABASE="<postgres-connection-string>" ph-payroll
```

The container runs in Production mode and will refuse to start without PostgreSQL. It applies EF migrations on startup. Set `Bootstrap__OwnerEmail` and `Bootstrap__OwnerPassword` as deployment secrets so the initial Owner account is created. Never put credentials in Docker build arguments, source files, or committed environment files.

One free preview setup, subject to provider terms and limits at deployment time:

1. Create a PostgreSQL project with [Neon's Free plan](https://neon.com/pricing). In the Neon console, copy the pooled connection string and keep it private.
2. Sign in to [Render](https://render.com/), create a Web Service from the repository, and select the repository's Dockerfile. Use a free instance for a portfolio preview.
3. In the Render service environment, set `PAYROLL_DATABASE` to the Neon connection string, `Bootstrap__OwnerEmail` and `Bootstrap__OwnerPassword` to your own values, and `PORT=8080`. Keep `ASPNETCORE_ENVIRONMENT=Production`; demo seed mode will not run.
4. Deploy and open `/healthz`. Sign in with the configured Owner account. Register an Employee account, then link that account to an employee record in the Owner employee screen.
5. Do not enter real employee, tax, or government ID data. Review backups and provider limits before relying on the demo.

Free hosting is for demonstration, not payroll operations. Render's free web services sleep after inactivity and use an ephemeral filesystem; its free PostgreSQL databases expire after 30 days. Neon currently describes its Free plan as including 1 GB of storage per project and 100 compute-hours per month. Recheck both providers' current terms before deployment. See [Render free instance limitations](https://render.com/docs/free), [Render Docker deployment](https://render.com/docs/docker), and [Render environment variables](https://render.com/docs/configure-environment-variables).

## Screenshots and live demo

- Screenshots: **pending** (`docs/screenshots/`)
- Live demo: **pending deployment**
