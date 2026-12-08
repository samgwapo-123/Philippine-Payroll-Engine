# Philippine Payroll Engine

An explainable payroll computation aid for a **fictional Cebu café** with approximately 15 monthly-paid employees. It is a classroom/demo project, not a real client's system.

> **Computation aid, not a compliance product.** Verify payroll rules, employee coverage, payroll policies, and every result with qualified Philippine payroll and tax professionals before using any values for real compensation.

## PhilHealth 2026 status

Official PhilHealth rate materials reviewed on 2026-12-08 contained the CY2025 5% rate, P10,000 monthly floor, and P100,000 monthly ceiling. No CY2026 employer premium rate was found in the official 2026 advisories checked. The application therefore keeps real payroll approval blocked for CY2026.

For demonstrations only, a Development environment can opt in to a clearly labeled carry-forward of the CY2025 5% schedule. The rule, approval record, employee payslip screen, and PDF are marked **“not officially verified.”** This option is never available in Production and must not be used for real payroll.

Set `Payroll__AllowUnverifiedPhilHealth2026Demo=true` only in Development to enable it. The default is off. The Owner must acknowledge the warning on the payroll screen before using the demo rule.

Source: [PhilHealth CY2025 premium advisory](https://www.philhealth.gov.ph/advisories/2025/PA2025-0002.pdf) and [official UHC schedule](https://www.philhealth.gov.ph/uhc/), which lists rates through 2025. No official 2026 rate value is claimed by this project.

## Rule verification

Effective-dated rule records include applicability, official source URL, effective dates, and verification status. A missing verified rate blocks real approval. See [planning/rules-spec.md](planning/rules-spec.md) for the rule tables, limitations, and worked examples.
