# R4.1 — Tax-year input and acceptance audit (2026-12-18)

Audited source: 86c17c0180c101924315b5d5d09847408fe53b17.
Rules version 2026.64, updatedAt 2026-10-20, Git blob f2be3478278862c1dc81c61234e95fbac24edea5.
This is an inventory of implemented inputs and limits, not legal certification or advice.

| Calculation | Actual source coverage | Limit / unresolved legal review |
|---|---|---|
| ENFIA | 2014–15, 2016–17, 2018, 2019–21 explicit eras; 2022 onward current-table path with year-specific conditions | Before 2014 unsupported; old code produced a warning plus a calculation, addressed in 09B. Future figures are projections beyond data coverage, not official assessments. |
| Inheritance | 17 regimes including missing sentinel before 1979-06-01; 16 computational eras through open-ended current regime | Verify flags on 1979-06-01–1984-09-06, 1995-10-02–1997-12-31, 2003–2005; other prerequisites and primary source verification remain separate. |
| Gifts/parental grants | 19 eras including missing sentinel before 1979-06-01; 18 calculation eras, separate 2021-10-01 and 2025-07-18 boundaries | Four early eras carry explicit verify flags; date-driven refusal for missing eras. |
| Transfer tax | Six dated tiers 1950-10-29–2013-12-31; current-rate path from 2014-01-01 | Unsupported earlier dates fail; stale message 14.10.1980 corrected in 09B. Auction, relief, historical input and primary source acceptance still require review. |
| First-home transfer relief | 16 dated eras starting 1980-07-14 | Earlier relief not implemented; historical eligibility not independently certified. |
| VAT | Four dated eras from 2006-01-01, suspension table through 2026-12-31 | No assumed new suspension beyond stored date; source recency and case conditions must be checked. |
| Agricultural inheritance | 11 eras 1979-06-01–2010-04-22 | Historical eligibility and omitted provisions remain open. |
| E9 | 2023+ layout; older layout explicitly not implemented | 11 research references are not complete original forms. |
| Objective values | Rule metadata validUntilYear=2026, verify=true | Historic zone dates and actual official geometry unavailable; present-day lookup requires manual review for historical tax year. |

Input routing inspected: Calculator.Calculate, InheritanceCalculator.RegimeFor/Calculate, DonationCalculator.Calculate, TransactionTaxService.Calculate/FirstHome, Rules.EraFor, E9 form table. Manual property and household inputs and current-year values do not prove historical assessed values. Existing test cases are computational fixtures, not independent legal evidence.

## Separate acceptance gates

- Software test acceptance at exact 86c17c0: Windows pinned production WPF run 50288705274 and WPF 0.7.0 candidate run 50288705299, each 971 passed, zero failed/skipped. Windows installer packaged and explicit prior-package reinstall passed.
- Missing-PDF/gap recovery exercised by LawWatchRepoTests.Check_UsesNewRepo_ScansSparseNumbering_BeyondGaps, Check_FallsBackToProbingWithGapTolerance_WhenTreeApiFails, Check_EtGrFullTextCoversRepoGaps_ForGreekIssueA, Check_DownloadsMissingFekPdf_ScansIt_AndRemembersIt; FekDownloadTests.Download_NotFoundOrNotPdf_Throws. Mocked endpoints and extraction, not live official service verification. Both exact full suites passed.
- Legal acceptance: NOT GRANTED. Official originals, tax-year human review and real assessment comparison remain unresolved. The audit does not alter a rate or validate existing rates.
- Release acceptance: NOT GRANTED. No production pin promotion, signature, release or distribution. Explicit reinstall is not automatic failed-install rollback.
- Physical visual/accessibility acceptance: NOT GRANTED. Automated screenshots and CI are separate evidence.

Scoped recovered criteria addressed: GS2-E01.2 (input inventory and gaps), GS2-E01.3 (separate software/legal review), GS2-E02.2 (exercised mocked missing-PDF and gap recovery). No credit for full legal, source provenance, editorial approval, real assessment or production gates.
