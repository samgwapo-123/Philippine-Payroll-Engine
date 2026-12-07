# Data Model and Architecture Notes

## Design principles

- Separate pay inputs, statutory rules, calculation logic, and presentation.
- Treat money as decimal values with explicit rounding rules.
- Make statutory schedules versioned and effective-dated.
- Preserve immutable snapshots for finalized results.
- Keep the first release small and auditable; avoid live integrations until confirmed by the client.

## Conceptual data model

| Entity | Key fields | Purpose |
|---|---|---|
| Employer | id, legal/display name, timezone, default currency, created_at | Scope payroll runs to one employer initially. Store only details required by the product. |
| Employee | id, employer_id, employee number, display name, employment dates, employment category, pay frequency, basic salary, MBS, status | Employee inputs needed for calculation. Government IDs are excluded unless a later requirement justifies them. |
| PayPeriod | id, employer_id, period_start, period_end, pay_date, frequency, status | Defines the period and calculation date. |
| PayItem | id, employee_id, period_id, type, description, amount, tax_classification, contribution_classification, source_note | Earnings, benefits, reimbursements, and adjustments as structured lines. |
| RuleSet | id, agency, name, effective_from, effective_to, published_at, source_url, version, reviewed_by, review_status | Immutable effective-dated schedule (SSS, PhilHealth, Pag-IBIG, BIR). |
| RuleParameter | id, rule_set_id, parameter_key, value, unit, bracket_floor, bracket_ceiling, condition | Rates, caps, floors, bands, and table values. |
| PayrollCalculation | id, employee_id, period_id, status, input_snapshot, rule_set_ids, calculated_at, finalized_at | Reproducible result tied to exact inputs and rule versions. |
| CalculationLine | id, calculation_id, category, label, base_amount, rate_or_table_ref, employee_amount, employer_amount, explanation | Itemized earnings, deductions, tax, and employer costs. |
| AuditEvent | id, actor_id, entity_type, entity_id, action, timestamp, before/after reference | Tracks changes to payroll inputs, rule schedules, and finalization. |

## Relationships

- Employer has many Employees and PayPeriods.
- A PayPeriod contains calculations for multiple employees.
- A PayrollCalculation references one employee, one period, a frozen input snapshot, and one version of each required RuleSet.
- CalculationLines belong to one calculation and separately record employee deduction and employer cost.
- RuleParameters belong to a RuleSet; a calculation never reads a mutable global rate after finalization.

## Calculation service boundaries

1. **Input validation:** checks required data, dates, non-negative amounts, supported pay frequency, and category compatibility.
2. **Classification:** maps each PayItem into taxable/non-taxable and contribution bases. Any unrecognized item requires explicit operator classification.
3. **Contribution calculators:** independent SSS, PhilHealth, and Pag-IBIG modules return bases, schedule references, employee shares, employer shares, and explanations.
4. **Withholding calculator:** applies the BIR period table and designated treatment for regular, supplementary, exempt, and annualized adjustments.
5. **Result assembler:** calculates gross pay, employee deductions, net pay, and employer cost; emits an immutable result and calculation lines.
6. **Presentation/export:** renders preview, payslip-style statement, and (later, only if specified) an export. No statutory filing integration in the initial boundary.

## Suggested architecture

Use the repository's existing application framework once it is inspected during implementation. Keep a small UI/client layer, a domain calculation module with pure functions, and a persistence layer for inputs, versioned rules, and finalized calculation snapshots. For a local educational prototype, a single-user browser app with local persistence may suffice; for real employer payroll, authentication, authorization, server-side calculation, protected storage, backups, and audit history need a separate approved architecture decision.

## Privacy and security notes

Payroll data is highly sensitive. Minimize personal fields, avoid storing government identifiers by default, encrypt data in transit and at rest if persisted remotely, restrict access by role, and define retention/deletion policy before production. Do not include real employee data in test fixtures or screenshots.

## Open decisions

- Existing framework and runtime (the repository currently has no application files).
- Local-only prototype versus hosted multi-user application.
- Database and backup requirements.
- Authentication, roles, and employee access.
- Rule schedule update and approval workflow.
- Whether calculations are draft-only or can be finalized and exported.
- Data retention, privacy notice, and deletion request handling.
