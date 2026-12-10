# Philippine Payroll Engine

A web-based Philippine payroll computation aid for small employers. Owners can manage employees, prepare semi-monthly payroll, review explainable calculations, and release payslips. Employees can view their own released payslips.

> **Important:** This is a classroom and portfolio project, not a legally certified payroll or compliance product. The sample café and all demo employees, identifiers, and records are fictional. Do not use this application to process real payroll or enter real personal data.

## Project links

- **Source code:** [GitHub repository](https://github.com/samgwapo-123/Philippine-Payroll-Engine)
- **Live application:** [philippine-payroll-engine.onrender.com](https://philippine-payroll-engine.onrender.com)

## Features

- Owner and Employee roles with server-side authorization; employees can access only their own released payslips.
- Employee records, semi-monthly pay periods, and manual attendance entry.
- Server-side calculations for basic pay, SSS, PhilHealth, Pag-IBIG, BIR withholding, and net pay.
- Effective-dated statutory schedules with source links, verification status, and applicability details.
- Payroll review and approval workflow with immutable snapshots, audit history, and linked corrections.
- Payslips with calculation details and PDF export; owner reports separate employee and employer contributions.
- Optional fictional café demo data, disabled by default outside Development.

Version 1 supports monthly-paid employees and semi-monthly periods. Overtime, holiday pay, loans, leave, 13th month pay, government filing, and remittance are outside scope.

## Screenshots

### Public pages

| Home | Sign in | Getting started |
| --- | --- | --- |
| ![Home page](screenshots/public/01-home.png) | ![Sign in page](screenshots/public/03-login.png) | ![Getting started page](screenshots/public/02-getting-started.png) |

### Owner workspace

| Dashboard | Employees | Payroll review |
| --- | --- | --- |
| ![Owner dashboard](screenshots/owner/01-dashboard.png) | ![Employee management](screenshots/owner/02-employees.png) | ![Payroll review](screenshots/owner/05-payroll-review.png) |

### Employee workspace

| Dashboard | Payslips | Calculation details |
| --- | --- | --- |
| ![Employee dashboard](screenshots/employee/01-dashboard.png) | ![My payslips](screenshots/employee/02-my-payslips.png) | ![Payslip calculation](screenshots/employee/03-my-payslip-calculation.png) |

## Technology

- .NET 10, C#, ASP.NET Core Identity, Blazor Web App with Interactive Server components
- PostgreSQL with Entity Framework Core and EF migrations
- QuestPDF for payslip PDFs
- xUnit for domain, integration, and endpoint tests
- Docker for deployment

The solution is organized into `Payroll.Domain` (calculation models and policies), `Payroll.Web` (application, UI, persistence, and PDF generation), and `Payroll.Tests`.

## Run locally

### Requirements

- .NET 10 SDK
- A PostgreSQL database. The app expects a PostgreSQL connection string in Npgsql key-value format and requires SSL.

Set the database connection as a .NET User Secret:

```powershell
dotnet user-secrets set "PAYROLL_DATABASE" "Host=<session-pooler-host>;Port=5432;Database=postgres;Username=<database-user>;Password=<database-password>;SSL Mode=Require" --project Payroll.Web
```

For a local demo, configure an Owner account and enable the fictional seed. Use private, locally chosen credentials:

```powershell
dotnet user-secrets set "Bootstrap:OwnerEmail" "owner@example.test" --project Payroll.Web
dotnet user-secrets set "Bootstrap:OwnerPassword" "<choose-a-local-password>" --project Payroll.Web
dotnet user-secrets set "DemoCafe:Enabled" "true" --project Payroll.Web
dotnet watch --project Payroll.Web
```

The application applies database migrations at startup. If you want a demo Employee account too, configure `DemoCafe:EmployeeEmail` and `DemoCafe:EmployeePassword` in User Secrets. Never commit credentials or connection strings.

## Deploy a demo on Render

The repository includes a Dockerfile for a Render web service. Create a **Docker** web service from the `master` branch of this repository, use the repository root and `./Dockerfile`, and set the health check path to `/healthz`.

Configure the following values in Render's environment settings:

| Variable | Purpose |
| --- | --- |
| `ASPNETCORE_ENVIRONMENT` | Set to `Production`. |
| `PAYROLL_DATABASE` | Supabase Session Pooler Npgsql connection string with `SSL Mode=Require`. |
| `Bootstrap__OwnerEmail` | Demo Owner sign-in email. |
| `Bootstrap__OwnerPassword` | Strong, unique demo Owner password. |
| `DemoCafe__Enabled` | Set to `true` only to create the fictional demo records. |
| `DemoCafe__EmployeeEmail` | Optional demo Employee sign-in email. |
| `DemoCafe__EmployeePassword` | Strong, unique password for the optional demo Employee. |
| `DataProtection__UseDatabase` | Set to `true` to persist authentication keys in PostgreSQL. |

Render supplies the `PORT` value. Keep database credentials and account passwords in the hosting provider's secret settings, never in source control. The live application is available at [https://philippine-payroll-engine.onrender.com](https://philippine-payroll-engine.onrender.com). Confirm that `/healthz` returns HTTP 200 after deployment.

A free hosting service is suitable for demos only: it may sleep or restart, and must not be used with real employee or payroll data. Database-backed Data Protection keys preserve sign-in cookies across restarts; active Blazor sessions may need to reconnect after a restart.

## Statutory rules and limitations

The project records source links, effective dates, applicability, and verification status for its statutory schedules. These records do not amount to professional approval of the implementation. In particular, the project documentation records that an official PhilHealth 2026 employer premium schedule was not located during the review dated 2026-12-08. A clearly marked Development-only carry-forward option exists for demonstrations; it must not be used for real payroll.

See [planning/rules-spec.md](planning/rules-spec.md) for schedule details and assumptions, and [planning/risks.md](planning/risks.md) for project limitations. A qualified Philippine payroll professional must review applicable rules and every result before any real-world use.

## Tests

Run the solution test suite from the repository root:

```powershell
dotnet test PayrollEngine.sln
```

The tests cover payroll domain behavior, rule verification gates, workflow and snapshot behavior, database integration, and authenticated endpoint access. SQLite is used for isolated tests; normal application startup requires PostgreSQL.

## License

No license has been specified for this repository. All rights remain with the project author unless a license is added.

