# Risks and Assumptions

| Risk or assumption | Impact | Treatment |
|---|---|---|
| Statutory schedules may change; available sources have different effective periods. | Incorrect deductions or withholding. | Store source, applicability, effective dates, and verification status per immutable rule version. PhilHealth CY2026 is explicitly pending and blocks 2026 approval; never reuse the CY2025 row silently. |
| The attendance-to-basic-pay and unpaid-absence method is a company-policy choice, not asserted as universal law. | Disputed or inconsistent pay. | Obtain owner/adviser approval; record working days, inputs, formula, and override reason in trace. |
| Cutoff-two contribution deduction may not fit employees paid in only one cutoff or agency remittance rules. | Incorrect timing or deduction. | Treat as a proposed policy; confirm with adviser and client before implementation. |
| Withholding scope excludes annualization, supplementary pay, MWE exemption, and special classifications. | Results may be wrong for unsupported cases. | Block approval for unsupported pay components/statuses; state product limitations; add scope only with sourced rules and new tests. |
| An employee could access another employee's salary or payslip. | Sensitive data disclosure. | ASP.NET Identity roles and server-side ownership filters on every query; test Employee A versus Employee B access. |
| A released payroll could change after an edit or rate update. | Loss of auditability and trust. | Immutable per-employee approval snapshots; never silently recompute; corrections are linked records; original retained. |
| Owner preparation and approval by the same account may reduce independent review. | Error can pass through. | Confirm whether separate approver is required; retain approval actor/time and anomaly flags. |
| Numeric examples depend on agency schedules and payroll timing policy. | Incorrect test expectations. | Source-verified schedules and a P30,000 semi-monthly example are covered by tests; additional boundary examples remain open and must cite current official sources. |
| Fictional-client status could be lost in public presentation. | Misrepresentation or privacy concern. | Mark the café and all demo employees, identifiers, and amounts fictional in README and fixtures. |
| Architecture could drift into client-side calculation, APIs, or unapproved integrations. | Violates project constraints and expands risk. | Follow the specified Blazor Interactive Server architecture, server-only computation, PostgreSQL, and no government filing/payment integration. |
| C# decimal rounding behavior and agency expectations may differ. | Centavo discrepancies. | Decide rounding stage/mode with adviser; include it in trace and boundary tests. |

## Assumptions awaiting review

- The café is fictional, in Cebu, with approximately 15 employees.
- MVP is limited to monthly-paid employees and semi-monthly cutoffs.
- Owner/Admin enters attendance numbers manually; the app does not track attendance.
- Basic-pay proration and cutoff-two contribution timing are policy assumptions, not verified universal legal rules.
- 2026 PhilHealth direct-contributor values were not present in the official source reviewed on 2026-12-08; the app blocks those payroll periods pending verification.
- No real employee identifiers or payroll values will be used in public demo data.
