# Payroll Rules Specification

**Status:** Planning draft for review. All statutory values below are **needs verification** against the linked official issuance immediately before implementation; the official source and its effective date must be recorded in the rule registry with the verification date. This is a deterministic computation aid for a fictional café in Cebu, not a legally certified payroll or compliance product.

## Supported arrangement (v1)

- Monthly-paid private-sector employees paid semi-monthly for two working-day cutoffs.
- Monthly salary is the employee's agreed monthly basic salary. The café provides the number of working days in each cutoff and the employee's attendance numbers; the app does not track attendance.
- Overtime, holiday pay, leave, loans, 13th-month pay, minimum-wage validation, government employees, kasambahays, contractors, and special tax cases are out of scope.

## Rule registry and official sources

Each versioned rule record must retain agency, rule name, source URL, source publication date, effective-from/to dates, verification date, reviewer, and status. A value without a checked official source is labelled **needs verification** and must not be silently used in an approved payroll.

| ID | Rule and current planning value | Official source / status |
|---|---|---|
| SSS-01 | The official 2025 schedule states a 15% total contribution on applicable Monthly Salary Credit (MSC) up to ₱35,000, split 10% employer / 5% employee. The schedule includes the Mandatory Provident Fund (MPF) portion above ₱20,000; Employees' Compensation (EC) is employer-paid. Rates, bands, minimum MSC, and exact amounts are **needs verification** for the payroll date. | [SSS contribution guidance](https://www.sss.gov.ph/pay-contribution/) and [official 2025 schedule PDF](https://www.sss.gov.ph/wp-content/uploads/2024/12/2025-SSS-Contribution-Table-rev.pdf). Source is effective Jan 1, 2025; confirm no successor schedule before use. |
| PHIC-01 | PhilHealth's official CY2025 advisory states 5%, monthly salary floor ₱10,000 and ceiling ₱100,000, with employee/employer sharing. Salary basis is Monthly Basic Salary (MBS); the advisory excludes commission, overtime, allowances, 13th-month pay, bonuses and gratuities and does not reduce MBS for absence/tardiness deductions. All amounts and current-year status are **needs verification**. | [PhilHealth Advisory 2025-0002](https://www.philhealth.gov.ph/advisories/2025/PA2025-0002.pdf) (explicitly CY2025); [UHC schedule](https://www.philhealth.gov.ph/uhc/). Confirm applicable schedule for payroll date. |
| HDMF-01 | Pag-IBIG official member information says Maximum Fund Salary (MFS) is ₱10,000 and 2% of MFS is ₱200; employer and employee amounts and the member-rate bands must be checked against the governing circular. All rates, salary bands, and effective status are **needs verification**. | [Pag-IBIG Regular Savings](https://www.pagibigfund.gov.ph/Membership_RegularSavings.html); [official circular index, Circular 460](https://www.pagibigfund.gov.ph/about_publication_circulars_memberservices.html). Obtain and verify the complete circular/schedule before use. |
| BIR-01 | BIR Annex E provides withholding tables by payroll frequency, including semi-monthly. Its official table is effective Jan 1, 2023 onward. Every bracket amount and tax result is **needs verification** against Annex E before use. | [BIR RR 11-2018 Annex E](https://bir-cdn.bir.gov.ph/local/pdf/Annex%20E%20RR%2011-2018.pdf); [RR 11-2018](https://bir-cdn.bir.gov.ph/local/pdf/RR%20No.%2011-2018.pdf). |

The previously considered ₱90,000 13th-month/other-benefits threshold and de minimis limits are not needed for v1 because 13th-month pay and benefits classification beyond the supported basic-pay case are excluded. Do not implement those rules for this release.

## Basic pay per cutoff

For a monthly salary `M`, cutoff working days `W`, and attended/paid working days `A`, proposed basic pay is:

`cutoff basic pay = M × (A ÷ W)`

This prorates the monthly salary across the working days in that cutoff. This is a **documented company-policy assumption**, not a universal statutory formula. The client must approve whether paid absences/holidays count in `A`, and the exact attendance inputs. Validate `W > 0`, `0 ≤ A ≤ W`, and require an owner correction/override with reason for exceptional cases. Unusual changes from the previous cutoff should be flagged for review.

## Absence and lateness policy

- **Absences:** Proposed simplest defensible policy: deduct one equal working-day share of monthly basic salary for each unpaid absent day using that cutoff's working-day denominator; equivalently, pay only paid/attended working days under the formula above. This is a **company-policy assumption** and must be approved by the café owner and checked by the project's adviser before implementation. The app does not classify leave.
- **Lateness:** Excluded from v1. Do not convert minutes late into a salary deduction. The policy and legal treatment need client/adviser review before any future inclusion.

## Contributions and deduction cutoff

All contribution rates/bands and examples below are **needs verification** for the pay date. Suggested v1 policy: deduct the employee share for SSS, PhilHealth, and Pag-IBIG in the second semi-monthly cutoff of each month; show employer shares separately in the employer summary, never as employee deductions. This avoids splitting statutory monthly amounts across two checks and makes the monthly calculation trace clear. It is a payroll scheduling assumption; confirm against current agency rules and café practice before implementation. If an employee's employment dates mean only one cutoff is payable, the applicable statutory treatment needs verification rather than prorating by guess.

- **SSS:** Select the employed-member contribution from the official compensation-to-MSC table; use actual applicable remuneration as the schedule prescribes, including/excluding only components specified by SSS. Record MSC, regular SS and MPF amounts, employee/employer split, and employer EC. Do not use a generic percentage on gross pay. Minimum/maximum MSC and exact table values: **needs verification** from the official schedule linked above.
- **PhilHealth:** Apply the official premium rate to MBS, with current floor/ceiling and employee/employer split. MBS exclusions are listed in PHIC-01. Current values: **needs verification** for the applicable payroll year.
- **Pag-IBIG:** Use the official member/employer salary-based contribution schedule and MFS; keep both shares separate. Current rate bands, cap, and effective date: **needs verification** from the official circular linked above.

## BIR withholding method

Use the **semi-monthly Annex E table** for taxable regular compensation for each semi-monthly payroll. This is the single v1 withholding method. Apply BIR's prescribed definition of compensation and mandatory-contribution exclusions; do not compute withholding by annual brackets divided by 24. Supplementary payments, minimum-wage-earner exemptions, non-de-minimis benefit classifications, prior-employer amounts, and year-end annualization are **not supported** in v1. If any unsupported item is entered, stop approval and identify it for manual professional review rather than guessing. Current bracket values and withholding outputs: **needs verification** against the linked official BIR Annex E.

## Rounding and money

Use C# `decimal` for all amounts and rates. Preserve precision through intermediate calculations; round each statutory contribution and withholding line to two decimal places using the rounding mode confirmed by the adviser. Sum the rounded line items for net pay and employer summary. This rounding stage/mode is a **proposed policy needing verification**; document the selected mode in every computation trace and test it at centavo boundaries.

## Payroll corrections and history

Never silently recompute a released payroll. Approval freezes one immutable snapshot per employee containing salary, attendance, status, pay items, rule versions and effective dates, structured formula trace, rounding, results, approver, and timestamp. A correction creates a new record linked to the original, with reason and actor; preserve the original unchanged. Voiding is an explicit state/action with an audit event, never deletion of the approved history.

## Worked examples

The prior generic examples are withdrawn because they do not satisfy the café's semi-monthly attendance-based scope and depended on values not verified for this payroll date. The required six salary-level examples, including minimum/maximum bases, exact bracket edge, and above-cap case, are **pending official schedule verification and owner approval of working-day assumptions**. Do not treat any numeric output as an expected test result until each example is independently recalculated from the applicable official schedule and marked `verified from <source URL>` with its verification date. Inputs should include monthly salary, cutoff working days, attendance, pay date, and applicable rule versions; outputs should list basic pay, each employee/employer contribution, BIR withholding, net, and calculation trace.

## Open questions

1. Approve the working-day proration and unpaid-absence policy, including how holidays and paid absences are represented.
2. Should employee contribution deductions always occur in cutoff two, including when an employee is paid in only one cutoff?
3. Which exact cutoff dates and pay dates does the café use?
4. Can the adviser confirm the current official SSS, PhilHealth, Pag-IBIG, and BIR schedules for the target payroll year?
5. Which rounding mode should be used for each statutory line?
6. Should unresolved attendance anomalies block payroll approval or only require an override reason?
