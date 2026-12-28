# Audit remediation · Current state

## Current verified baseline (20 clean commits on `dev` · `affb2b1`)

- **Logging & controllers:** Removed Serilog completely; switched to **Microsoft Logging only** (`AddSimpleConsole` + `AddFilter`). Registered common `400`/`401`/`403`/`500` `[ProducesResponseType]` attributes globally in `Startup.cs` and removed duplicate annotations across all 16 controllers. Renamed `Dtos/Operations.cs` and `Inventory.Tests/OperationsTests.cs`.
- **AI assistant & providers:** `POST /api/v1/ai/ask` supports `Local` (default rule engine + allowlisted NL-to-Query pipeline: `AiQueryPlan` → `AiQueryPlanParser` → parameterized EF Core SQL in `InsightsRepository.QueryPlan.cs` with mandatory warehouse `Scope`), `LocalLlm` (Ollama/LM Studio loopback, 90s timeout, `max_tokens: 180`, `temperature: 0.0`), and cloud adapters (`Groq`, `Grok`, `Gemini`, `OpenAI`). Added positive out-of-scope guardrails, Hindi (Devanagari) detection/responses, and direct `warehouses`/`suppliers`/`customers` intents. Fixed `TopSellers` and `ReorderStock` EF Core translation issues. Tracked `appsettings.json` is sanitized with `ENTER_YOUR_*` placeholders.
- **Database & demo data:** Single `InventoryContext` in `AiDrivenOmsDemoLocal` (`dbo` schema, `dbo.History` + `dbo.IdentityHistory`). Roles: `Admin`, `WarehouseAdmin`, `Buyer`, `Seller`, `User` (default self-registration role). Expanded `LocalDemoSeed*.cs` preserving existing `AspNetUsers` accounts and linked warehouse IDs with zero orphan balances.
- **Bruno collection:** Verified 16 controllers / 70 `.yml` requests (100% route and verb coverage); updated stale `"Auditor"` role example to `"User"`.
- **Verification:** `dotnet test Inventory.slnx -c Release` passed **120/120** (plus targeted `AiQueryPlanTests` **14/14**, `NarrativeTests` **13/13**, `OperationsTests` **3/3**, 0 warnings, 0 errors).

## Laptop setup and seeded demo

Added the template-style workspace README and refreshed both repository READMEs. Extended the Local-only demo seeder with demo.* accounts and synthetic transactions in AiDrivenOmsDemoLocal. SQL verified five role accounts, three added warehouses, six SKUs, two suppliers, two customers, four purchase orders, seven sales orders, two transfers, two counts, one pending approval, 41 movements and 167 audit entries. Existing accounts and data preserved. Release build passed with no warnings or errors. No test suites or pushes.

## Ollama answers with warehouse data

Ollama consumes the question and bounded facts from authorized warehouse queries through loopback. Top sellers uses up to ten rows and the reorder and receipt views use up to 15. The API exposes a separate optional summary and an authoritative data table. Both assistant entry points render and export it. Cloud providers still receive only the intent. Added regression cases. No tests, model inference or push.

## Local Ollama demo

Ollama 0.40.26 is installed locally. Its loopback model list confirms qwen3:4b-instruct-2507-q4_K_M. The ignored Local config selects LocalLlm at http://127.0.0.1:11434/v1. The rule engine calculates results and remains the fallback. Debug and Release builds passed. No inference, tests or push. Restart the backend with the Local profile to showcase it.

## OpenAI failure diagnostics

OpenAI failure diagnostics now emit structured HTTP status, allowlisted error code and RetryAfterMs from Retry-After. The local fallback remains immediate after a provider failure. No API key, provider message or body is logged. Added regression cases. No tests, live provider calls or pushes.

## Hindi, server paging and engineering review

Hindi UI copy now covers workspace actions, statuses, paging, form help, notices, and known validation or API errors through i18next. Stock balances, movement history, and audit history now use SQL-backed pages and response metadata. Stock preview queries the selected location and product. See CORE-INVENTORY.md and inventory-guide/06-engineering-review.md for the review and boundaries. Build and type checks only. No test suites, browser checks or pushes this increment.

## Core inventory scope

Current scope: prioritize standard stock, availability, purchasing, history and reports. See the workspace CORE-INVENTORY.md for the keep/defer decision, module walkthroughs and checks. Advanced options are outside the everyday menu. English and Hindi are available in the UI.

## Current database setup

Unified inventory and Identity under InventoryContext in AiDrivenOmsDemoLocal. The EF-generated MoveIdentityToDbo migration moves the existing account tables and renames account audit history to dbo.IdentityHistory. Inventory audit history remains dbo.History. All application tables and the single migration history use dbo. Seeded rows were preserved. No push.

## Historical Local demo database

Fresh local demo now runs on AiDrivenOmsDemoLocal. Both EF contexts use dbo.__EFMigrationsHistory and accounts use auth. Applied and verified 13 migrations in one history table. Seeded five role accounts, two warehouse hierarchies, three SKUs with opening balances and reorder targets, supplier prices and a customer order. Local setting switched after verification. Removed the former local inventory and identity catalogs after verifying the demo database. SQL Server confirmed AiDrivenOmsDemoLocal is the only AiDrivenOms catalog and contains five demo accounts. No push. See backend README for Local demo seed command. SQL verification passed. No test suite run and no push.

## Historical Current database setup · 26 December 2026

For local development, use only AiDrivenOmsDemoLocal via ConnectionStrings:Inventory. Both EF Core contexts share dbo.__EFMigrationsHistory. Account tables are in the auth schema. Apply both migration sets to that database. Keep disposable test databases isolated from application data.

Local dev only. EF Release build succeeded. Initial History table conflict resolved with EF-generated SharedDatabaseAccounts in auth. Both migration sets applied. Existing standalone accounts were not imported. Old migration files backed up outside the repositories. Tests skipped by request. No commit or push. Next step is to bootstrap a new administrator using the backend README.

## Previous checkpoints


## Day 2 release · 25 December 2026

Work targets dev. Modules 9–14 have matching local and GitHub commits in both projects. Module 15 adds a seasonal holdout comparison and shows absolute error in units. See the module checkpoints below for publication history. Older local-only notes refer to the earlier audit.

| Area | Current behavior | Remaining verification |
|---|---|---|
| Transfers and orders | Release or cancel transfers, reconcile receipts, pick, pack, ship, manage shortages and damaged stock | Physical warehouse walkthrough |
| Counts and dashboard | Balance-version checks, variance preview, warehouse totals and audit filters | Production load and assistive technology review |
| Reports | Scope and period filters, fresh downloads, CSV, XLSX and browser print to PDF | Reconcile all formats against representative business data. Age measures time since positive movement, not FIFO lot age |
| Assistant | Read-only local queries, warehouse selector, session pins and JSON export. Provider adapters receive intent only | External providers disabled. Use the selector for scope, not warehouse names in text |
| Forecasts | Up to five SKUs by shipped volume. 7, 14 or 28 days in UI. Previous 28 days held out and compared with trend and available seasonal history | Validate accuracy against operational data. Sparse history has no error score |

Notifications remain deferred. Git history is preserved. Keep private context and local authentication fixtures out of commits.

## Historical review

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

Day 2 module 14 · Read-only intent handling and scoped UI checks. Providers offline. Local dev and GitHub dev verified BE 166c110, FE 85d83fc. Targeted dotnet test and frontend precommit npm run check passed.

Day 2 module 15 · Seasonal holdout and explicit zero versus unavailable error. Release passed 88 tests. Chrome caught transient Ask button contrast during re-enable. Limited transitions to colors and reran all seven views with zero serious or critical axe findings. CSV and XLSX downloads passed. Provider tests use doubles.
