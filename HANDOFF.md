# Handoff: Philippine Payroll Engine (Blazor + C#), PLANNING PHASE

## 0. What I need from you right now
This handoff is for the **planning phase only**. Do NOT write application code, scaffold the solution, or generate projects yet. Produce the planning documents listed in section 11, then stop and wait for my review.

## 1. Context
School performance task (Blazor and C# required) that will also go on my portfolio. The client is **fictional**: a café in Cebu with about 15 employees. The owner does semi-monthly payroll in Excel, worries about mistakes, wants every number explainable, and wants employees to see only their own payslips. The README must state clearly that the client is fictional.

**Pitch:** payroll you can audit. A deterministic, tested computation aid for small Philippine businesses. It is NOT a legally certified payroll or compliance product and must never be described as one.

## 2. The problem
Philippine employers must withhold employee contributions and income tax from pay and remit them to SSS, PhilHealth, Pag-IBIG, and the BIR. For SSS, PhilHealth, and Pag-IBIG, the employer also pays its own share on top. Each agency has its own brackets, caps, and rules, and these change over time. Small businesses handle this in Excel, where:
- old rates get overwritten, so past payrolls can't be traced or reproduced
- there's no audit trail of who changed what
- anyone with the file sees everyone's salary
- one broken formula can silently underpay someone

## 3. The solution
A web app where the owner manages employees and enters attendance numbers. The system computes basic pay, contributions, withholding tax, and net pay, then produces explainable payslips and an employer contribution summary. Rules are stored with effective dates, sources, and verification dates. Each approved payroll is saved as an immutable snapshot, so it can be reproduced and audited later. Employees can see only their own released payslips.

## 4. Why it's needed and why not just Excel
Excel is fine for a tiny shop, and this project doesn't pretend otherwise. The target is a business of roughly 10 to 30 employees that has outgrown a spreadsheet but can't pay for enterprise payroll software. The value is **trust**: explainable numbers, versioned rules, protected salary data, an audit trail, and error prevention.

## 5. How one payroll run works (target flow)
1. Owner opens a pay period (a semi-monthly cutoff).
2. Owner enters attendance numbers per employee (manual table). The app does **not** track attendance. It only receives the numbers.
3. System validates inputs (missing government IDs, negative values, duplicates, unusual changes from last period).
4. System computes basic pay, deductions, contributions, withholding tax, and net pay, and records a structured computation trace for every line.
5. Owner reviews the results and approves.
6. The system saves an immutable snapshot, then releases payslips to employees.
7. Owner views the employer contribution summary (employee share, employer share, and BIR withholding tax shown separately).
8. If a mistake is found later, a correction creates a new linked record. The original is preserved.

## 6. Scope decisions (already made)
**In scope (MVP)**
- Monthly-paid employees, semi-monthly pay periods
- Owner/Admin and Employee roles
- Employee records
- Manual attendance entry
- Basic pay, SSS, PhilHealth, Pag-IBIG, withholding tax, net pay
- Explainable payslips (click a number to see formula, rule version, and bracket)
- Payroll lifecycle with immutable snapshots
- Employer contribution summary
- Audit log of key changes
- Payslip PDF

**Out of scope for v1 (do not plan or build)**
- Overtime and holiday pay
- Loans, leaves, 13th month pay
- AI features, including photo or handwritten attendance extraction
- Minimum wage validation
- Remittance reminders and rule-change previews
- Filing or paying anything with government systems (the app only calculates amounts)

**Optional, only after the MVP is stable:** CSV attendance import using a fixed template.

## 7. Working rules for the agent
- **Never invent or recall rates, brackets, or formulas from memory.** Every government rule (SSS, PhilHealth, Pag-IBIG, BIR withholding tax) must come from an official source. Record the source URL, the effective date, and the date you verified it.
- If a rule is ambiguous or can't be verified, stop and ask me. Don't guess.
- Mark every number as "verified from <source>" or "needs verification."
- Explain your choices briefly. I'm a student and want to understand the plan.
- Stay inside the scope above. Don't add features I didn't list.

## 8. Planned architecture (to be refined in the planning documents)
```
PayrollEngine.sln
├── Payroll.Domain   pure C#: models, rule interfaces, calculators (no EF Core, no UI)
├── Payroll.Web      Blazor Web App (Interactive Server), ASP.NET Core Identity, EF Core, QuestPDF
└── Payroll.Tests    xUnit: domain unit tests and integration tests
```
- Payroll computation happens **server-side only**. No WebAssembly and no separate API.
- Each agency has its own calculator and its own rule data. Don't force one generic percentage formula.
- Rule data is effective-dated and versioned, and stores its source and verification date.
- PostgreSQL. All money uses `decimal`.

## 9. Lifecycle, history, and security requirements (to be planned in detail)
**Payroll states:** Draft → For Review → Approved → Released → Corrected/Voided.
- Employees see a payslip only after Released.
- On approval, store an immutable snapshot per employee: inputs used (salary, attendance, status), rule versions and effective dates, structured trace (component, input, formula, result), rounding applied, results, approver, and timestamp.
- Never silently recompute a released payroll. Corrections create new linked records.

**Security essentials**
- ASP.NET Core Identity with Owner and Employee roles
- Server-enforced ownership: every payslip query filters by the authenticated employee
- Input validation and protection against mass assignment (an employee can never change salary or role through a request)
- Mask government ID numbers in normal views
- Append-only audit log of salary changes, attendance edits, and approvals
- Public demo uses **fictional** employees, ID numbers, and amounts only

## 10. Starting data model (refine during planning)
Employee (with employment dates and status), ApplicationUser (1-to-1 with Employee), PayPeriod (coverage dates and pay date), AttendanceRecord, PayrollRun, PayrollEntry (per employee), PayrollComponent/trace lines, PayrollAdjustment, ContributionRule and WithholdingTaxRule (effective-dated, with RuleSource), PayrollApproval, AuditLog.

## 11. Planning deliverables (produce these, then stop for my review)
1. **`docs/PAYROLL_RULES_SPEC.md`**, with cited official sources, defining:
   - the supported employee and pay arrangement for v1 (monthly-paid, semi-monthly, working days)
   - how a cutoff's basic pay is computed from monthly salary
   - the absence and late deduction policy (propose the simplest defensible option and label it a documented company-policy assumption; if lates are too ambiguous, leave them out of v1)
   - SSS: schedule, salary basis, minimum and maximum, employee/employer split
   - PhilHealth: premium rate, salary basis (and what it excludes), floor and ceiling, split
   - Pag-IBIG: rates, compensation ceiling, split
   - on which cutoff each contribution is deducted (propose one and justify it)
   - BIR withholding tax: one clearly defined method and payroll frequency, the tables, the assumptions, and what is NOT supported (for example, year-end annualization)
   - rounding rules (where rounding happens, using `decimal`)
   - the correction policy and how history is preserved
   - open questions for me
2. **Worked examples** for at least 6 salary levels, including boundary cases (at the minimum basis, at the maximum basis, exactly at a bracket edge, above the cap). Each has inputs, expected outputs, and a source. These become the xUnit test cases.
3. **Client brief and user stories** for the fictional café (persona, pain points, who uses the app, 8 to 12 user stories with acceptance criteria).
4. **Refined data model and architecture notes**, including the lifecycle states and snapshot design.
5. **Test plan:** unit tests per calculator, snapshot-preservation tests, and an integration test that Employee A cannot access Employee B's payslip.
6. **Risks and assumptions list.**

## 12. Definition of done for the planning phase
I have reviewed the documents, every worked example is marked verified with a source, and open questions are answered. Only then do we move on to building. Do not begin implementation until I say so.