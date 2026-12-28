# Inventory management — AI-Driven-OMS-BE plan

## Current implemented state (`dev` · `affb2b1`, 20 clean commits)

All core modules (1–15) are implemented on a single `InventoryContext` (`AiDrivenOmsDemoLocal`, `dbo` schema) with 16 controllers, 70 Bruno `.yml` requests, Microsoft Logging only (Serilog removed), global `[ProducesResponseType]` filters, `LocalDemoSeed*.cs` demo data, and safe pluggable AI adapters (`Local` rule engine + allowlisted `AiQueryPlan` NL-to-Query pipeline, `LocalLlm`, `Groq`, `Grok`, `Gemini`, `OpenAI`) with positive out-of-scope guardrails and Hindi detection. Roles are `Admin`, `WarehouseAdmin`, `Buyer`, `Seller`, and `User` (default self-registration role). Notifications remain deferred.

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

## Implementation review · 24 December 2026

This table records the current local dev trees. The detailed sections below describe acceptance targets. See AUDIT.md for evidence and limits.

| Module | Implemented and exercised | Remaining release checks or roadmap |
|---|---|---|
| 1 Foundation | Release build, EF migrations, fresh bootstrap, real Chrome login and two viewport sizes | Additional browsers and devices |
| 2 Identity | Signup, rotation, revocation, Local and administrator-assisted recovery | Operational verification of the owner's identity before handing over a code |
| 3 Administration | Five-role SQL tests, reassignment revokes the old session, warehouse scope | Site hierarchy acceptance across real data |
| 4 Catalog | Products, duplicate SKU rejection, pricing and threshold validation | Full pricing matrix |
| 5 Inventory | Ledger conservation, reservation races, replay and rollback | Sustained load and performance baselines |
| 6 Rules | Versions, evaluation, decisions, PO threshold enforced at submission and approval | Other rule kinds remain independently evaluated |
| 7 Suppliers | Encrypted contacts, procurement access, price selection, receipt-based scorecards | Historical metrics before this change are not reconstructed |
| 8 Purchasing | Approvals, partial receipts, concurrent retries, returns and menu actions | End-user walkthrough |
| 9 Transfers | Approve, dispatch, receive and reconcile short deliveries through additional receipts | Loss write-off policy requires business review |
| 10 Orders | Backorder allocation, partial dispatch, cancellation, shipment, bounded returns, contact privacy | Accounting and refund workflows outside this audit |
| 11 Counts | Entry, approval, stale guards, stock effects and menu actions | Physical recount sign-off |
| 12 Dashboard and audit | Warehouse totals, approval isolation, protected history, desktop and mobile accessibility smoke tests | Extended keyboard and screen reader review |
| 13 Reports | 501-row valuation and totals, CSV escaping, authenticated download, browser spreadsheet and print options | Broader reporting suite below |
| 14 Assistant | Local intent routing, optional Gemini and OpenAI concept explanations, simulated responses, safe logs | No live provider calls or paid access |
| 15 Forecasts | Scoped shipment history, 28-day comparison and seven-day baseline | Seasonality, accuracy evaluation and selectable horizons |

Notifications remain deferred. No publication authorized for this audit. Keep provider calls off unless verified free access is configured.

Confirmed source — AI_Driven_Inventory_Management_System.pdf, 11 pages. Pages 1–6 define roles, modules and workflows. Pages 7–9 define reporting, rules, notifications and AI. Pages 10–11 specify the solution constraints. The future scope on pages 9–10 stays outside this release, including autonomous purchasing, anomaly detection, scanning, batch tracking, custom ML and microservices. User decisions override the brief. Use Microsoft SQL Server with EF Core and support Gemini and OpenAI through separate backend adapters. Defer the notification module and scheduled email delivery. Keep manual report exports, approval queues and on-screen stock indicators. Use local ASP.NET Core Identity in the shared `InventoryContext` (`dbo` schema) with self-registration as `User` and admin role assignment (`Admin`, `WarehouseAdmin`, `Buyer`, `Seller`, `User`).

## Engineering defaults

- Use the latest stable compatible releases within the requested stack, including the latest supported .NET 10 patch and compatible Node LTS. Verify versions, licenses and free usage limits against official sources at setup and upgrades. Pin tested versions and lock dependencies. Document compatibility exceptions. Avoid previews and unnecessary packages.
- Use only tools and features free for the intended use. Choose SQL Server Developer for local development and tests, and free shadcn/ui components. Verify deployment licensing separately. Disable paid calls and automatic billing. Enable Gemini or OpenAI only with verified no-cost access and enforced limits. Otherwise use the local rule-based or statistical fallback and label it clearly. Test adapters with fakes.
- Prefer simple feature modules and current language idioms. Separate create, update and response DTOs from persistence entities and map them explicitly. Keep TypeScript API contracts separate from form and view state. Use typed generics for repeated patterns such as paginated results and reusable tables. Keep business rules in focused services. Avoid universal CRUD abstractions and speculative base classes.
- Keep the interface modern and uncluttered. Reuse accessible inputs, dialogs and data views with consistent spacing, typography and semantic theme tokens. Support responsive layouts and one light/dark toggle. Keep screen-specific behavior local.

## Delivery agreement

Start on local dev from main. Push only when the user explicitly requests it. Use the GitHub connector exclusively for pushes. Preserve individual commits and verify the destination branch and remote result. If the connector cannot publish the requested history, stop and explain the limitation before using any alternative. Remote branch creation and merges also require explicit instruction. Each numbered increment targets one meaningful implementation commit in each repository, with related unit tests and handoff updates. Split larger changes when necessary. Keep at least ten implementation commits per repository, excluding planning and README commits. Finish and verify each paired workflow before moving on. Record commit IDs, commands, failures and next step in the handoffs. Update plan status against evidence.

Two days is the target for a working build. Run tests during development and reserve a separate full acceptance pass after Day 2. Live credentials, provider access and real database concurrency are schedule risks. Track provider tests separately from simulated responses. If time runs short, preserve stock integrity and access controls, list remaining modules and revise the estimate.

## Permissions and contract

- System administrator manages users, roles, permissions, master data, settings, rules and AI configuration, with complete oversight.
- Warehouse manager operates within assigned warehouses for receipts, transfers, counts, adjustments, dispatch and local reports.
- Procurement officer manages suppliers, prices, purchase orders, scorecards and supplier returns. Sales executive manages customers, orders, reservations and returns.
- Analyst or auditor reads inventory, ledger and audit, runs AI analysis and exports reports. No transactional writes.
- Enforce role and warehouse scope on every API, download and AI query. Deny unspecified permissions by default. Proposed PO approver is the administrator until delegated by policy.
- Paths below are relative to /api/v1 except health. Agree request and response examples in Swagger before UI integration. Use standard REST verbs, stable IDs, UTC timestamps, explicit currency and quantities, paginated lists and consistent ProblemDetails with field errors and trace ID. Handle 400 validation, 401 session, 403 scope, 404 missing and 409 state conflicts.

## Stock acceptance scenario

Available equals on-hand minus reserved. Transit cannot be sold. Start A with 10 and B with 0. Reserve 4 for sale and 5 for transfer. A has 1 available. Dispatch the transfer, then receive 5 at B. Dispatch the sale once. End with A at 1, B at 5, zero reservations and transit, and 4 sold. Repeat requests, race two buyers for A's final unit, and reconcile the ledger after rollback. Distinguish physical adjustments from releasing a reservation.

## Backend design

Use a modular ASP.NET Core 10 application. The database is Microsoft SQL Server with EF Core migrations. Use xUnit, an ASP.NET test host and an isolated real Microsoft SQL Server test database for locking and transaction tests. Pin the installed 10.x SDK via global.json because 11 is also installed.

- Api owns controllers, DTOs, HTTP mapping and Swagger. Program.cs starts the host. Startup.cs delegates service registration and middleware order to extensions. Document bearer authentication, examples, validation, response codes and error schemas for every action.
- Application owns use cases, interfaces and shared policies. Domain owns quantity invariants and legal state transitions. Infrastructure implements repositories, EF mappings and provider wrappers. Inject focused interfaces such as IOrderService and IStockRepository. Reuse typed query helpers without exposing IQueryable to controllers.
- Lock affected balance rows in stable order or use guarded atomic updates. Use unique idempotency keys per operation with payload checks. Commit balances, immutable movements, source state and audit in one transaction. Reverse mistakes through compensating entries. Test retries, rollback, deadlocks and conflicting writes.
- Centralize exception mapping and structured, redacted diagnostics. Bind appsettings.json with appsettings.Local.json or appsettings.Main.json using validated options. Keep actual secrets in ignored appsettings overrides supplied locally or at deployment. Track safe templates. Extend .gitignore for build, IDE, tests, local secrets and generated reports.
- Use bounded, permission-checked query handlers for AI. Never execute generated SQL. Mask sensitive data before provider calls and store redacted audit records. Use explicit timeouts and deterministic fallback. Compute overdue transfer status on read.

## Day 1 — 24 December 2026

### 1. Foundation

Backend — Pin .NET 10 and EF Core with Microsoft.EntityFrameworkCore.SqlServer. Verify connectivity and apply migrations to an isolated SQL Server database. Wire controllers, Swagger, options, migrations, error handling and test fixtures. GET /api/v1/health.

Frontend — Set up Vite, React, strict TS, shadcn/ui wrappers, routing, theme toggle, typed HTTP client and test harness.

Acceptance — Build both profiles. A missing required setting produces a safe diagnostic. Test theme persistence and API failure.

### 2. Identity

Backend — POST /auth/register, /auth/login, /auth/refresh, /auth/logout, /auth/forgot-password and /auth/reset-password. Keep sensitive identity data outside the application database. Use opaque identity and session references with rotation and revocation. Enforce warehouse policies and audit writes.

Frontend — Sign up, forgot password, reset password, login, session recovery, role navigation, denial and logout. Keep access tokens in memory.

Acceptance — Reject duplicate accounts, invalid reset tokens and revoked refresh tokens. Deny warehouse B data to an A-only manager even by direct URL.

### 3. Administration

Backend — Manage /users, roles, warehouse assignments, /warehouses, zones and locations. Reject invalid parents and archive referenced records.

Frontend — Admin user and warehouse screens with assignment editor, location hierarchy and archive confirmation.

Acceptance — Archived locations retain history and reject new movements. Non-admin writes fail.

### 4. Catalog

Backend — Manage /products, normalized unique SKUs, categories, units, prices and per-warehouse reorder, safety and maximum levels.

Frontend — Filterable catalog, product editor and threshold validation. Show duplicate SKU conflicts inline.

Acceptance — Race two equivalent SKUs, accept one. Reject invalid threshold ordering.

### 5. Stock ledger

Backend — POST /inventory/openings and GET /inventory and /ledger with as-of filters. Implement transactional balances, retries and movement references.

Frontend — Warehouse and location selectors, balance columns, opening form and movement drill-down with actor, time, reason and source.

Acceptance — Replay an opening without doubling it. Reconstruct historic quantities and reconcile totals.

### 6. Rule engine

Backend — Version /rules and approval decisions. Evaluate stock thresholds, credit, back-orders, PO duplication window, amount, receipt tolerance, transfer SLA and count variance.

Frontend — Admin rules editor with units and limits, approval queue and clear validation reasons.

Acceptance — Check below, equal and above each threshold. Reject unauthorized approval and stale decisions.

### 7. Suppliers

Backend — Manage /suppliers, contacts, effective price lists, lead times and delivery scorecards from receipts.

Frontend — Supplier directory, price history editor and performance breakdown.

Acceptance — Resolve effective prices by date. Show no score when delivery data is absent.

### 8. Purchasing

Backend — Create and submit /purchase-orders, approve and mark as sent, post partial receipts and supplier returns. Apply duplicate and tolerance checks.

Frontend — PO line editor, totals, approval timeline, receipt quantity and supplier return forms.

Acceptance — Receive 6 then 4 against 10. Reject excess at zero tolerance. Return 2 and reconcile 8.

## Day 2 — 25 December 2026

### 9. Transfers

Backend — Reserve on /transfers request, approve, dispatch to transit, receive at destination and record discrepancies. Release on valid cancellation.

Frontend — Source and destination picker, availability, transit timeline and discrepancy entry.

Acceptance — Reject same site. Dispatch 5 and receive 4. Keep 1 explicitly unresolved until reconciled.

### 10. Orders

Backend — Manage /customers and /orders, enforce credit and reservation, back-order shortage, pick, pack, partially ship, cancel and restock or write off returns.

Frontend — Customer editor and order cart with live stock, shortage choice, fulfilment progress, dispatch and return disposition.

Acceptance — Two orders compete for the last unit. Only one reserves it. Repeated dispatch never deducts twice.

### 11. Cycle counts

Backend — POST /counts and /adjustments with snapshot version, reason, variance and approval. Post approved deltas once.

Frontend — Physical count worksheet, damage and loss reasons, variance preview and approval status.

Acceptance — A stale count requires recount. A large variance leaves stock unchanged until approval.

### 12. Dashboard and audit

Backend — GET /dashboard and /audit with scoped aggregates, pending deliveries, transfers, orders, recent activity and filtered action history.

Frontend — Role dashboards, valuation, shortages, warehouse comparison, turnover and sales trends, audit search and detail.

Acceptance — Match totals to a seeded ledger. Verify audit visibility and redaction across roles.

### 13. Reports

Backend — Provide /reports for valuation, movement, aging, turnover, sales and supplier metrics. Export CSV, XLSX and PDF.

Frontend — Report filters, preview, accessible charts and tables, export menu.

Acceptance — Compare each export with filtered totals. Recheck warehouse scope on every download.

### 14. AI assistant

Backend — Implement IAIService with Gemini and OpenAI adapters. Map prompts to approved query intents. Scope and mask requests. Audit only safe action metadata. Never store prompt or response content.

Frontend — Assistant with suggested questions, narrative, table or chart, filters, save as report, export and dashboard pinning.

Acceptance — Ask for low stock in B and top ten quarterly sellers. Reject unauthorized scopes and mutation requests.

### 15. Forecasts and summaries

Backend — Compute product and warehouse demand from historical sales, trends and seasonality. Add report narratives and statistical or rule fallback.

Frontend — Forecast horizon, data sufficiency, insight summary and explicit fallback or unavailable state.

Acceptance — Backtest a held-out period, handle sparse history and simulate provider timeout without inventing figures.

## Completion

Day 1 ends with an approved purchase and partial receipts reconciled to the ledger. Day 2 ends with testing the complete stock scenario and comparing AI output with report totals. Run dotnet build and dotnet test, npm ci, lint, type checks, frontend tests and production build using documented scripts. After Day 2, run database integration and end-to-end journeys for five roles, two warehouses, both themes and mobile, tablet and desktop. Verify migrations, Swagger schemas, retries, disconnected sessions and provider outages. Separate simulated and live results.

After implementation finish each repository README with prerequisites, configuration templates, local startup order, URLs, test commands and troubleshooting. Backend includes migrations, seeds, Swagger and provider settings. Frontend includes dotenv, API settings, build and preview. Verify instructions from clean checkouts. Count implementation commits independently. Leave dev local.

## Mandatory inventory persistence rules

- Keep EF Core LINQ as IQueryable inside repositories. Apply permissions, warehouse scope, soft-delete exclusions and relevant filters in SQL before materialization. Project only required columns, aggregate in SQL and use stable ordering with bounded pagination. Use AsNoTracking for read-only queries. Never load whole tables to filter locally. Avoid premature ToList, AsEnumerable and client-side predicates. Batch large exports.
- Prevent N+1 queries. Avoid lazy loading, database calls in loops, repeated enumeration and unbounded Include graphs. Prefer projections, joins and set-based lookups. Check generated SQL, index use, query count and row volume against SQL Server. Test that increasing result size within a page does not increase query count per row. Cover concurrent writes, stale updates, transaction rollback and idempotent retries.
- Never physically delete persisted records. For mutable records centralize soft deletion with IsDeleted, DeletedAt (UTC) and DeletedBy (trusted actor ID). Enforce global EF query filters, translate tracked deletes to updates and prohibit cascade deletes, ExecuteDelete, purge SQL and destructive procedures. Restrict restore and history reads to authorized operations with scope checks. Test related records and uniqueness on restore. Correct immutable ledger entries by compensating entries only.
- Maintain a separate append-only AuditHistory table. Atomically record create, update, soft delete and restore with entity type, opaque ID, action, UTC time, actor ID, correlation ID and explicitly allowlisted non-sensitive changes. Cover bulk writes and stored procedures. Never audit the audit table recursively. Verify rollback leaves no partial history.
- Never persist sensitive data in business tables, audit history, job payloads or diagnostic storage. Exclude secrets, raw credentials, tokens, personal details, raw prompts, model responses and serialized request or entity snapshots. Use opaque references to external systems for sensitive information. Audit AI activity through safe metadata only. Check persistence tests with synthetic sensitive markers.

Day 2 module 9 · Cancellation releases reserved units once, status timestamps and source preview. Local dev and GitHub dev verified BE 71d5333, FE 69d07ce. Targeted dotnet test and frontend precommit npm run check passed.

Day 2 module 10 · Customer editing, optional backorders, picking, packing and write-off disposition. Local dev and GitHub dev verified BE 2a515db, FE 77c9311. Targeted dotnet test and frontend precommit npm run check passed.

Day 2 module 11 · Snapshot version checks, adjustment requests and variance preview. Local dev and GitHub dev verified BE 02be4ba, FE e791457. Targeted dotnet test and frontend precommit npm run check passed.

Day 2 module 12 · Warehouse dashboard and audit filters. Local dev and GitHub dev verified BE 3e0ae5d, FE 6fc34dc. Targeted dotnet test and frontend precommit npm run check passed.

Day 2 module 13 · Scoped valuation exports and refreshed activity and supplier exports. Chrome PDF 501 ordered rows over 21 pages. Local dev and GitHub dev verified BE f2f070e, FE 90349da. Targeted dotnet test and frontend precommit npm run check passed.

Day 2 module 14 · Read-only intent handling and scoped UI checks. Providers offline. Local dev and GitHub dev verified BE 166c110, FE 85d83fc. Targeted dotnet test and frontend precommit npm run check passed.

Day 2 module 15 · Seasonal holdout and explicit zero versus unavailable error. Release passed 88 tests. Chrome caught transient Ask button contrast during re-enable. Limited transitions to colors and reran all seven views with zero serious or critical axe findings. CSV and XLSX downloads passed. Provider tests use doubles.
