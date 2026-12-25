# Audit remediation · 24 December 2026

Local dev only. The implementation review in PLAN.md distinguishes evidence from additional roadmap targets.

## Findings and changes

1. Privacy and access. ASP.NET Data Protection encrypts customer names and emails and supplier contacts. Customer duplicates use a keyed lookup. Backfill verified three local suppliers with zero plaintext contact fields remaining. Administrator and role-specific contact visibility, warehouse totals, revocation after role changes, invalid claims, reset token replay and non-Local recovery are covered. Outside Local only an administrator can issue a recovery code. Secure delivery and identity verification are manual.
2. Integrity. SQL tests race reservations, dispatch, shipping, approvals, receipts and returns and verify ledger effects. Atomic stock transactions use ReadCommitted with row versions and unique references to avoid range-lock upgrade deadlocks. Signed-off purchase thresholds are linked to orders. Each accepted receipt contributes one delivery metric. Partial transfers accept outstanding units. Sales support allocation, dispatch, cancellation and returns.
3. Reporting. Valuation no longer silently truncates at 500. SQL tests verify 501 rows, totals and formula neutralization. CSV downloads use the authenticated API. XLSX cells use explicit types. Print / Save PDF uses browser printing. Large exports still require memory proportional to the report.
4. Architecture. Public query DTOs and Swagger response metadata replace untyped lists. Business failures share problem serialization. Bruno route checks follow the existing YAML conversion. Separate React views and interfaces, centralized labels, a lazy workspace and on-demand spreadsheet generation reduce the initial JavaScript bundle to about 418 kB. The generic result factory warnings were resolved.
5. Acceptance. Chrome exercised first-run login, desktop, dark mode, mobile and valuation downloads. No serious or critical axe findings on the six tested states. Local demand estimates use scoped shipments over 28 days compared with the prior 28. Gemini and OpenAI adapters were tested with fakes only. They receive intent labels only and are disabled by default. Provider billing, historical forecast accuracy, production deployment and exhaustive UI acceptance remain unverified.

## Verification

- Backend Release build succeeded. dotnet test Inventory.slnx -c Release --no-restore passed 78 with zero skipped. The EF tool generated and applied ProtectBusinessContacts, LinkPurchaseApproval and TrackSalesReturns locally.
- Frontend npm run check passed 102 across 17 files before the final print test and report header wrapping change. npm run test:browser then passed including CSV and XLSX downloads and mobile valuation. A subsequent npm run check could not start because automatic approval review reached its usage limit. The additional 501-row print test has not run.
- Both repositories passed git diff --check. Removed 190 verified disposable fixtures with user authorization. Verified zero remaining OmsTest/OmsBrowser databases after cleanup. Test suites now clean up their own generated databases. Application databases are excluded.
- Next run npm run check after approval availability returns. Manually confirm the browser PDF dialog and printer pagination. No live provider calls, no push.

Day 2 module 9 · Cancellation releases reserved units once, status timestamps and source preview. Local dev and GitHub dev verified BE 71d5333, FE 69d07ce. Targeted dotnet test and frontend precommit npm run check passed.

Day 2 module 10 · Customer editing, optional backorders, picking, packing and write-off disposition. Local dev and GitHub dev verified BE 2a515db, FE 77c9311. Targeted dotnet test and frontend precommit npm run check passed.

Day 2 module 11 · Snapshot version checks, adjustment requests and variance preview. Local dev and GitHub dev verified BE 02be4ba, FE e791457. Targeted dotnet test and frontend precommit npm run check passed.

Day 2 module 12 · Warehouse dashboard and audit filters. Local dev and GitHub dev verified BE 3e0ae5d, FE 6fc34dc. Targeted dotnet test and frontend precommit npm run check passed.

Day 2 module 13 · Scoped valuation exports and refreshed activity and supplier exports. Chrome PDF 501 ordered rows over 21 pages. Local dev and GitHub dev verified BE f2f070e, FE 90349da. Targeted dotnet test and frontend precommit npm run check passed.
