# Test Plan

This is a plan only; no tests or application code were run or written during this planning revision.

## Domain unit tests (xUnit)

- Basic-pay formula for a monthly salary across a semi-monthly cutoff's working days and attended/paid days; zero working days and attendance bounds.
- Approved unpaid-absence policy and documented company-policy assumption; lateness is not supported.
- Each SSS, PhilHealth, Pag-IBIG, and BIR calculator independently, using source-verified rule fixtures and boundary cases. Any value still marked `needs verification` cannot be treated as a golden expected result.
- Employee versus employer shares, caps/floors/brackets, decimal precision, approved rounding, net-pay reconciliation, and employer-summary reconciliation.
- Invalid, duplicate, negative, missing, or anomalous attendance inputs; unsupported pay components block approval.

## Worked-example fixtures

The six examples required by HANDOFF.md (minimum basis, maximum basis, exact BIR bracket edge, above-cap, and additional salary cases) are pending verified schedules and company-policy approval. Once verified, each fixture must record monthly salary, working days, attendance, pay date, rule versions, expected outputs, official source URLs, and verification date. Do not use the withdrawn generic example as an oracle.

## Lifecycle and snapshot tests

- Valid transitions: Draft → For Review → Approved → Released; correction and void paths preserve the original.
- Approval stores an immutable per-employee snapshot of salary, attendance, status, rule versions/effective dates, trace, rounding, results, approver, and timestamp.
- Editing source salary, attendance, or current rule data after approval does not mutate or silently recompute the approved/released snapshot.
- Correction creates a new linked record with reason and actor; the original remains byte-for-byte/equivalently unchanged.
- Released payslips become visible only after release; voided records remain auditable.

## Integration/security tests

- Employee A cannot access Employee B's payslip by changing an identifier, URL, or request payload; the server enforces employee ownership.
- Employee cannot change salary, role, employee mapping, run state, or approval data through mass assignment.
- Unreleased and unapproved payslips cannot be obtained by an employee account.
- Salary and attendance changes, approvals, releases, corrections, and voids produce append-only audit entries.
- PDF output contains the approved snapshot values, rule/version explanation, and the correct employee only.

## Acceptance gates

1. Official rules, source URLs, effective dates, and verification dates reviewed.
2. Client approves attendance/absence and contribution-cutoff policies.
3. Six worked examples are verified and independently reproduced before becoming golden fixtures.
4. Lifecycle, immutability, and Employee A/Employee B authorization tests pass.
5. No public demo data represents a real person.
