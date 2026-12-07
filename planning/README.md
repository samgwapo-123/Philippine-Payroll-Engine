# Philippine Payroll Engine — Planning Pack

**Client:** Fictional café in Cebu, approximately 15 employees. This client and all demo data are fictional.  
**Project:** Blazor and C# school performance task and portfolio project.  
**Pitch:** Payroll you can audit. A deterministic, tested computation aid for small Philippine businesses. It is not legally certified payroll or a compliance product.

## Planning documents

- [Payroll Rules Specification](rules-spec.md)
- [Worked examples](rules-spec.md#worked-examples) — six source-verified examples are pending rule verification; do not use unverified values as test oracles
- [Client brief and user stories](client-brief-and-user-stories.md)
- [Data model and architecture notes](data-model-and-architecture.md)
- [Test plan](test-plan.md)
- [Risks and assumptions](risks.md)

## Scope summary

Monthly-paid employees, semi-monthly periods, manual attendance-number entry, explainable basic pay and statutory calculations, Owner/Admin and Employee roles, immutable approved snapshots, released payslip PDFs, employer contribution summary, and audit history. The app does not track attendance or file/pay government agencies. Overtime, holiday pay, loans, leaves, 13th month, minimum-wage validation, AI attendance extraction, and remittance reminders/rule-change previews are out of scope for v1. Fixed-template CSV attendance import is optional only after MVP stability.

## Architecture summary

`PayrollEngine.sln`: pure C# `Payroll.Domain`; Blazor Web App `Payroll.Web` using Interactive Server, ASP.NET Core Identity, EF Core, PostgreSQL, and QuestPDF; `Payroll.Tests` using xUnit. Payroll computation is server-side only, with no WebAssembly or separate API. All money uses `decimal`; each agency has its own calculator and effective-dated rule data.

## Review gates

Official rule values and the required six worked examples remain marked `needs verification` until checked against official sources for the target payroll date. Do not begin implementation until the client reviews and approves this planning pack.
