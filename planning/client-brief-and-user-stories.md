# Client Brief and User Stories

## Fictional client

The client is a **fictional café in Cebu** with about 15 employees. The owner currently prepares semi-monthly payroll in Excel, worries about mistakes, wants every number explainable, and wants employees to see only their own released payslips. The README must clearly identify the client as fictional.

## Product brief

**Pitch:** Payroll you can audit. A deterministic, tested computation aid for small Philippine businesses. It is not legally certified payroll or a compliance product.

The owner opens a semi-monthly cutoff, manually enters attendance numbers for monthly-paid employees (the app does not track attendance), reviews basic pay, employee and employer contributions, BIR withholding, and net pay, then approves the payroll. Approved calculations are frozen as immutable per-employee snapshots. Released employees can view only their own explainable payslip PDF. The owner can view a contribution summary with employee share, employer share, and BIR withholding separated.

### Users

- **Owner/Admin:** manages employee records, enters attendance numbers, reviews and approves payroll, releases payslips, views employer contribution summaries, and records corrections.
- **Employee:** signs in and views only their own released payslips.

### Pain points and value

Excel rates can be overwritten, formula errors can go unnoticed, prior payrolls may not be reproducible, and salary data is visible to anyone with the workbook. The product's value is trust through explainable calculations, effective-dated rules, protected employee records, immutable history, and error prevention. It is intended for a small business of roughly 10–30 employees that has outgrown a shared spreadsheet but does not need enterprise payroll software.

## MVP boundary

Monthly-paid employees; semi-monthly periods; Owner/Admin and Employee roles; employee records; manual attendance input; basic pay; SSS, PhilHealth, Pag-IBIG, withholding tax, and net pay; explainable payslips; payroll lifecycle and immutable snapshots; employer contribution summary; key-change audit log; payslip PDF. Optional only after MVP stability: CSV attendance import using a fixed template.

The product does not track attendance and does not file or pay anything to government systems. It must never be described as legally certified or as guaranteeing compliance.

## User stories with acceptance criteria

1. **As an Owner/Admin, I want to manage employee records so I can prepare the café payroll.** Acceptance: required fields are validated; IDs are masked in normal views; salary changes are permission-checked and audited.
2. **As an Owner/Admin, I want to open a semi-monthly cutoff so the coverage dates and working-day basis are explicit.** Acceptance: period dates and working days are shown; invalid or duplicate periods are blocked.
3. **As an Owner/Admin, I want to enter attendance numbers manually so the app can compute basic pay without tracking attendance.** Acceptance: no negative/out-of-range numbers; each edit records actor and time; unusual changes are flagged.
4. **As an Owner/Admin, I want to see basic pay and each statutory deduction with its inputs and formula so I can explain the result.** Acceptance: each line shows source inputs, formula, rule version/effective date, result, and rounding.
5. **As an Owner/Admin, I want employee and employer contributions shown separately so net pay and employer cost are not confused.** Acceptance: employee shares reduce net pay; employer shares appear only in the employer summary.
6. **As an Owner/Admin, I want to review and approve a payroll run so results are frozen before release.** Acceptance: only valid For Review runs can be approved; approval records actor/time and immutable per-employee snapshots.
7. **As an Employee, I want to see my released payslip PDF so I can understand my pay.** Acceptance: unreleased slips are unavailable; server-side ownership prevents access to another employee's slip.
8. **As an Owner/Admin, I want to release an approved run so employees can view their payslips.** Acceptance: only approved runs can be released; release is audited and cannot change the approved snapshot.
9. **As an Owner/Admin, I want to view an employer contribution summary so I can see employee share, employer share, and BIR withholding separately.** Acceptance: totals reconcile to approved entries and show the run/rule versions.
10. **As an Owner/Admin, I want to correct a mistake without overwriting history.** Acceptance: correction links to original, includes a reason and actor, preserves original values, and proceeds through review/approval before replacement release.
11. **As an Owner/Admin, I want an audit log of key changes so I can trace who changed salary, attendance, approval, or release status.** Acceptance: log entries are append-only and include before/after reference and timestamp.
12. **As a project reviewer, I want to see clearly that the café, employees, identifiers, and amounts in a public demo are fictional.** Acceptance: README and demo fixtures explicitly state this; no real personal data is present.
