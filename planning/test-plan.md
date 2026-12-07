# Test Plan

This plan tracks domain and integration acceptance. Source-verified statutory examples now exist as domain tests; integration and full browser lifecycle coverage remain open.

## Domain unit tests (xUnit)

- Basic-pay formula uses one half of monthly salary as the full-pay base for each semi-monthly cutoff, prorated by attended/paid days; zero working days and attendance bounds.
- Approved unpaid-absence policy and documented company-policy assumption; lateness is not supported.
- Each SSS, PhilHealth, Pag-IBIG, and BIR calculator independently, using source-verified rule fixtures and boundary cases. Any value still marked `needs verification` cannot be treated as a golden expected result.
- Verified semi-monthly example: ₱30,000 monthly basic salary, SSS/PhilHealth/Pag-IBIG employee shares, employer shares, Annex E withholding, net reconciliation, and cutoff-two deduction timing.
- SSS MSC mapping and employer-only EC thresholds; PhilHealth minimum/maximum bases; Pag-IBIG employee threshold and MFS ceiling; BIR semi-monthly bands.
- Rule applicability dates and source metadata; the pending PhilHealth CY2026 rule must block approval without carrying forward 2025 values.
- Employee versus employer shares, caps/floors/brackets, decimal precision, approved rounding, net-pay reconciliation, and employer-summary reconciliation.
- Invalid, duplicate, negative, missing, or anomalous attendance inputs; unsupported pay components block approval.

## Worked-example fixtures

The source-verified ₱30,000 example and contribution boundary cases are checked into `Payroll.Tests`. The remaining HANDOFF examples (minimum basis, exact BIR bracket edge, above-cap, and additional salary cases) still need to be added. Each fixture must record salary, attendance, pay date, rule versions, source URLs, and verification date. Do not use the withdrawn generic example as an oracle.

## Lifecycle and snapshot tests

- Valid transitions: Draft → For Review → Approved → Released; correction and void paths preserve the original.
- Approval stores an immutable per-employee snapshot of salary, attendance, status, rule versions/effective dates, trace, rounding, results, approver, and timestamp.
- Editing source salary, attendance, or current rule data after approval does not mutate or silently recompute the approved/released snapshot.
- Correction creates a new linked record with reason and actor; the original remains byte-for-byte/equivalently unchanged.
- Released payslips become visible only after release; voided records remain auditable.

## Integration/security tests

- Existing SQLite Development schema adds rule metadata without clearing data, and seeds verified versions while retaining the pending PhilHealth CY2026 blocker.
- Verified rule versions and approved payroll amounts/snapshots reject mutation; state-only release remains permitted.
- Report aggregation separates employee contributions, employer contributions, BIR withholding, and net, excluding voided records.
- Payslip PDF generation emits a valid PDF containing the pinned rule-version data.
- PostgreSQL provider registration discovers the initial and current EF migrations. A live PostgreSQL service migration remains a deployment acceptance check.
- Employee A cannot access Employee B's payslip by changing an identifier, URL, or request payload; the server enforces employee ownership.
- Employee cannot change salary, role, employee mapping, run state, or approval data through mass assignment.
- Unreleased and unapproved payslips cannot be obtained by an employee account.
- Salary and attendance changes, approvals, releases, corrections, and voids produce append-only audit entries.
- PDF output contains the approved snapshot values, rule/version explanation, and the correct employee only.

## Acceptance gates

1. Applicable official rules, URLs, effective dates, and verification dates reviewed; CY2026 PhilHealth remains an explicit approval blocker.
2. Client approves attendance/absence and contribution-cutoff policies.
3. The verified golden example passes; the remaining planned examples must be verified and independently reproduced before production acceptance.
4. Lifecycle, immutability, and Employee A/Employee B authorization tests pass.
5. No public demo data represents a real person.
