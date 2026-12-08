# Payroll Rules Specification

**Status:** Source review completed 8 Dec 2026 for the supported basic-salary scenario. Verified historical/current schedules are stored as separate effective-dated rule versions with source URL, applicability, verification date, and immutable calculation trace. PhilHealth has no verified CY2026 value in the official sources reviewed; payroll dates in 2026 remain blocked. This is a deterministic computation aid for a fictional café in Cebu, not a legally certified payroll or compliance product.

## Supported arrangement (v1)

- Monthly-paid private-sector employees paid semi-monthly for two working-day cutoffs.
- Monthly salary is the employee's agreed monthly basic salary. The café provides the number of working days in each cutoff and the employee's attendance numbers; the app does not track attendance.
- Overtime, holiday pay, leave, loans, 13th-month pay, minimum-wage validation, government employees, kasambahays, contractors, and special tax cases are out of scope.

## Rule registry and official sources

Each versioned rule record must retain agency, rule name, source URL, source publication date, effective-from/to dates, verification date, reviewer, and status. A value without a checked official source is labelled **needs verification** and must not be silently used in an approved payroll.

| ID | Rule, effective dates, and applicability | Official source / verification status |
|---|---|---|
| SSS-01 | Effective 2025-01-01, latest schedule identified by SSS on its current contribution guidance: employee 5% and employer 10% of monthly salary credit (MSC), MSC ₱5,000–₱35,000 in ₱500 steps, plus employer-paid EC of ₱10 through MSC ₱14,500 and ₱30 from MSC ₱15,000. Applies to compulsory SSS-covered private employees. In this app, monthly basic salary is the only represented compensation; additional remuneration is unsupported and requires manual review. | [SSS employed-member schedule (PDF)](https://www.sss.gov.ph/wp-content/uploads/2024/12/2025-SSS-Contribution-Table-rev.pdf), [SSS current contribution guidance](https://www.sss.gov.ph/pay-contribution/). Verified 2026-12-08; source publication date is not stated in the stored table record. Effective-to remains open because SSS still identifies the Jan 2025 schedule as its latest. |
| PHIC-2024 | Effective 2024-01-01 through 2024-12-31: 5% of monthly basic salary, floor ₱10,000, ceiling ₱100,000, split equally. Applies to formal-economy direct contributors. | [PhilHealth official UHC contribution schedule](https://www.philhealth.gov.ph/uhc/). Verified 2026-12-08 as a historical schedule; source page does not state a publication date. |
| PHIC-2025 | Effective 2025-01-01 through 2025-12-31: CY2025 rate remains 5%, floor ₱10,000 and ceiling ₱100,000, split equally. MBS excludes commission, overtime, allowances, 13th-month pay, bonuses and gratuities; absence/tardiness/undertime/leave deductions do not lower MBS. Applies to formal-economy direct contributors. | [PhilHealth Advisory 2025-0002](https://www.philhealth.gov.ph/advisories/2025/PA2025-0002.pdf), [PhilHealth UHC schedule](https://www.philhealth.gov.ph/uhc/). Verified 2026-12-08; the advisory does not state a publication date. |
| PHIC-2026 | Effective 2026-01-01; demo-only carry-forward of CY2025's 5% rate, P10,000 floor, and P100,000 ceiling. Applies only to clearly marked demonstrations for formal-economy direct contributors. **Not officially verified; real payroll approval remains blocked.** | [PhilHealth UHC schedule](https://www.philhealth.gov.ph/uhc/) and [CY2025 advisory](https://www.philhealth.gov.ph/advisories/2025/PA2025-0002.pdf) contain the prior-year source values; the official schedule reviewed lists through CY2025 only. No CY2026 rate was found in official 2026 advisories checked 2026-12-08. |
| HDMF-2024 | Effective 2024-02-01 onward: fund salary up to ₱10,000; employee share 1% at or below ₱1,500 and 2% above; employer counterpart 2%. Applies to mandatory Pag-IBIG I private employees. | [Pag-IBIG Circular 460](https://www.pagibigfund.gov.ph/documents/Circular%20No.%20%20460%20-%20Guidelines%20on%20the%20%20Pag-IBIG%20Fund's%20Implementation%20of%20Increase%20in%20the%20MFS%20Effective%20February%202024.pdf), [official circular index](https://www.pagibigfund.gov.ph/about_publication_circulars_memberservices.html). Verified 2026-12-08; the circular/index source did not state a publication date in the copy reviewed, so that field remains blank. |
| BIR-2023 | Annex E semi-monthly withholding table effective 2023-01-01 onward. Applies to regular taxable compensation paid semi-monthly after excluding mandatory contributions. The app models basic salary only; supplementary compensation, non-taxable benefit classification, previous-employer/cumulative-average cases, annualization, and special tax cases remain unsupported and must not be approved as a calculated result. | [BIR RR 11-2018 Annex E](https://bir-cdn.bir.gov.ph/local/pdf/Annex%20E%20RR%2011-2018.pdf), [RR 11-2018](https://bir-cdn.bir.gov.ph/local/pdf/RR%20No.%2011-2018.pdf), [BIR 2018 regulations index](https://www.bir.gov.ph/2018-Revenue-Regulations). RR No. 11-2018 was published 2018-03-19; Annex E says effective 2023-01-01 and onwards. Verified 2026-12-08. |

The previously considered ₱90,000 13th-month/other-benefits threshold and de minimis limits are not needed for v1 because 13th-month pay and benefits classification beyond the supported basic-pay case are excluded. Do not implement those rules for this release.

## Basic pay per cutoff

For a monthly salary `M`, cutoff working days `W`, and attended/paid working days `A`, proposed basic pay is:

`cutoff basic pay = (M ÷ 2) × (A ÷ W)`

This treats half the monthly salary as the full-pay amount for each of two semi-monthly cutoffs, then prorates that half by the cutoff's attendance. This matches the P30,000 monthly salary / P15,000 full-cutoff example below. It is a **documented company-policy assumption**, not a universal statutory formula. The client must approve whether paid absences/holidays count in `A`, and the exact attendance inputs. Validate `W > 0`, `0 ≤ A ≤ W`, and require an owner correction/override with reason for exceptional cases. Unusual changes from the previous cutoff should be flagged for review.

## Absence and lateness policy

- **Absences:** Proposed simplest defensible policy: deduct one equal working-day share of monthly basic salary for each unpaid absent day using that cutoff's working-day denominator; equivalently, pay only paid/attended working days under the formula above. This is a **company-policy assumption** and must be approved by the café owner and checked by the project's adviser before implementation. The app does not classify leave.
- **Lateness:** Excluded from v1. Do not convert minutes late into a salary deduction. The policy and legal treatment need client/adviser review before any future inclusion.

## Contributions and deduction cutoff

Contribution values are sourced per effective-dated row above. The v1 payroll policy deducts monthly employee shares for SSS, PhilHealth, and Pag-IBIG in cutoff two; employer shares appear separately in that cutoff's employer summary and are never employee deductions. This remains a payroll scheduling assumption, not a universal legal requirement. If an employee's employment dates mean only one cutoff is payable, the applicable statutory treatment needs verification rather than prorating by guess.

- **SSS:** Select the employed-member MSC band from official SSS data; calculate regular SS/MPF employee and employer shares and add employer-only EC. Do not apply a generic percentage to gross pay.
- **PhilHealth:** Apply the effective-date MBS rate to MBS after the official floor/ceiling; split the premium equally. A payroll date in 2026 currently selects a `NeedsVerification` row and cannot be approved.
- **Pag-IBIG:** Apply the Circular 460 contribution tiers and ₱10,000 MFS; keep employee and employer shares separate.

## BIR withholding method

Use the **semi-monthly Annex E table** for regular taxable compensation for each pay period. The implemented bands are: ≤₱10,417 at 0%; ₱10,417–₱16,667 at 15% over ₱10,417; ₱16,667–₱33,333 at ₱937.50 plus 20% over ₱16,667; ₱33,333–₱83,333 at ₱4,270.70 plus 25% over ₱33,333; ₱83,333–₱333,333 at ₱16,770.70 plus 30% over ₱83,333; and above ₱333,333 at ₱91,770.70 plus 35% over ₱333,333. Source values are verified against Annex E, effective 2023-01-01 onward. Apply mandatory-contribution exclusions for the actual payroll period; do not compute withholding by annual brackets divided by 24. Supplementary payments, minimum-wage-earner exemptions, non-de-minimis benefit classifications, prior-employer/cumulative-average calculations, and year-end annualization remain unsupported. Stop approval for unsupported items rather than guessing.

## Rounding and money

Use C# `decimal` for all amounts and rates. Preserve precision through intermediate calculations; the current implementation rounds each statutory contribution and withholding line to two decimal places using midpoint-to-even, then sums rounded lines for net pay and employer totals. This is an implementation convention tested at centavo boundaries; obtain adviser confirmation before production use.

## Payroll corrections and history

Never silently recompute a released payroll. Approval freezes one immutable snapshot per employee containing salary, attendance, status, pay items, rule versions and effective dates, structured formula trace, rounding, results, approver, and timestamp. A correction creates a new record linked to the original, with reason and actor; preserve the original unchanged. Voiding is an explicit state/action with an audit event, never deletion of the approved history.

## Worked examples

The source-checked test fixture uses ₱30,000 monthly basic salary, two equal cutoffs, and pay date 2025-06-30: cutoff-two gross ₱15,000; employee SSS ₱1,500, PhilHealth ₱750, Pag-IBIG ₱200; taxable compensation ₱12,550; Annex E withholding ₱319.95; net ₱12,230.05; employer contributions ₱3,980 including SSS EC. The source inputs and equations are captured in automated tests. This example is verified from the SSS schedule, PhilHealth Advisory 2025-0002, Pag-IBIG Circular 460, and BIR Annex E as checked on 2026-12-08. Remaining boundary examples are added as their tables are verified; no CY2026 PhilHealth result is asserted.

## Open questions

1. Approve the working-day proration and unpaid-absence policy, including how holidays and paid absences are represented.
2. Should employee contribution deductions always occur in cutoff two, including when an employee is paid in only one cutoff?
3. Which exact cutoff dates and pay dates does the café use?
4. Obtain and verify an official CY2026 PhilHealth contribution issuance before enabling 2026 payroll approval.
5. Which rounding mode should be used for each statutory line?
6. Should unresolved attendance anomalies block payroll approval or only require an override reason?
