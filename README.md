# Inventory API (`AI-Driven-OMS-BE`)

Backend API for AI-driven multi-warehouse inventory management, built with **.NET 10**, **EF Core 10**, and **SQL Server Express LocalDB**.

---

## Local demo data

Apply the InventoryContext migrations, then run the demo seeder once on a fresh Local database. Set `Identity__BootstrapEmail` to your administrator email and supply the shared demo password through standard input.

```powershell
Read-Host -MaskInput 'Demo password' | dotnet run --project Inventory.Api --launch-profile Local -- --seed-local-demo
```

The seeder creates `gopesh.admin`, `gopesh.warehouse`, `gopesh.buyer`, `gopesh.seller` and `gopesh.user`. The warehouse account is scoped to North Distribution Center. South Fulfillment Center starts below reorder thresholds. Both warehouses have stock and the catalog includes supplier prices and a sample customer order.

## 1. Prerequisites

- Windows with **.NET 10 SDK** (`10.0.405` or compatible)
- **SQL Server Express LocalDB** (`MSSQLLocalDB` instance)
- Optional: **Visual Studio 2022/2026** (to run via `Inventory.slnx`)
- Optional: **Bruno** (to test API endpoints from the `bruno/` folder)

Check that LocalDB is running:

```powershell
sqllocaldb start MSSQLLocalDB
```

---

## 2. First-Time Local Setup

Open PowerShell in the `AI-Driven-OMS-BE` folder and run:

```powershell
# 1. Restore local EF Core tools and NuGet packages
dotnet tool restore
dotnet restore --locked-mode

# 2. Set the Local environment (uses Windows Auth + LocalDB)
$env:ASPNETCORE_ENVIRONMENT = "Local"

# 3. Apply the InventoryContext migrations to the same local database
dotnet tool run dotnet-ef database update --project Inventory.Api --context InventoryContext

# 4. Run unit tests to verify everything works
dotnet test Inventory.slnx
```

InventoryContext migrates the application database in `(localdb)\MSSQLLocalDB`:
- `AiDrivenOmsDemoLocal` — inventory, warehouses, catalog, suppliers, rules, purchasing, operations, audit history
  and user accounts, roles, refresh sessions, password reset tokens under `dbo`.

Set only `ConnectionStrings:Inventory`. InventoryContext uses `dbo.__EFMigrationsHistory`. All application tables are in `dbo`. Inventory audit entries use `dbo.History` and identity events use `dbo.IdentityHistory`. The demo seeder requires a fresh Local database.

> **Note:** Outside `Local`, provide one `ConnectionStrings:Inventory` value and a persistent Base64 signing key via environment configuration (`appsettings.Main.json` or host secrets). Never commit credentials.

---

## 3. Run the API

### Option A — PowerShell (recommended for hot reload)

```powershell
.\watch.ps1
```

If PowerShell script execution is blocked:

```powershell
dotnet watch --project Inventory.Api --non-interactive run --launch-profile Local
```

### Option B — Visual Studio

1. Open `Inventory.slnx`
2. Set `Inventory.Api` as the startup project
3. Select the **Local** launch profile
4. Press **F5**

> Run only **one** API instance at a time so `Inventory.Api.exe` is not locked during rebuilds.

### Verify it is running

- **Swagger UI:** http://localhost:5180/swagger/index.html
- **Health Check:** http://localhost:5180/api/v1/health
- **AI Assistant Endpoint:** `POST http://localhost:5180/api/v1/ai/ask` (uses the free built-in local rule engine)

---

## 4. Authentication & Roles

- **Sign Up** creates a new account with the default read-only **`Auditor`** role (uses `username`, `email`, and `password`).
- **Password Policy:** 12+ characters with uppercase, lowercase, a number, and a symbol.
- **Sessions:** Short-lived Bearer JWT + rotating `HttpOnly`, `SameSite=Strict` refresh cookie (one active session per account).
- **Forgot / Reset Password:** In `Local`, the reset token is returned in the response so you can test password resets without an email server.
- **Role Management:** An **`Administrator`** can promote users to `WarehouseManager`, `ProcurementOfficer`, `SalesExecutive`, or `Administrator` and assign warehouse scope.

To bootstrap the very first `Administrator` when `dbo.AspNetUsers` has no users (PowerShell 7):

```powershell
Read-Host -MaskInput 'Admin password' | dotnet run --project Inventory.Api --launch-profile Local -- --init-admin
```

---

## 5. Common Developer Commands

| Task | Command |
| --- | --- |
| Run all tests | `dotnet test Inventory.slnx` |
| Check formatting | `dotnet format whitespace --verify-no-changes --exclude Inventory.Api/Migrations` |
| Add Inventory migration | `dotnet tool run dotnet-ef migrations add ChangeName --project Inventory.Api --context InventoryContext` |
| Add Identity migration | `dotnet tool run dotnet-ef migrations add ChangeName --project Inventory.Api --context InventoryContext` |
| Apply migrations | `dotnet tool run dotnet-ef database update --project Inventory.Api --context InventoryContext` |

Always generate EF Core migrations with `dotnet tool run dotnet-ef` — never write migration files by hand.

---

## 6. Testing Endpoints with Bruno

1. Open the `bruno/` folder as a collection in Bruno.
2. Select environment **`Local`** (port `5180`) or **`Proxy`** (UI proxy on port `5173`).
3. Run **Health → Database status** to confirm connectivity.
4. For authenticated endpoints, set local secret variables (`username`, `password`, `newPassword`) in Bruno and run **Auth → Login** first. Never commit secrets.

CLI run from inside `bruno/`:

```powershell
npm exec --yes --package=@usebruno/cli@4.4.0 -- bru run --env Local
```

---

## 7. Quick Troubleshooting

| Problem | Fix |
| --- | --- |
| SQL connection fails | Run `sqllocaldb start MSSQLLocalDB` as the same Windows user |
| `dotnet-ef` says missing connection string | Set `$env:ASPNETCORE_ENVIRONMENT = "Local"` in the current PowerShell window |
| Build says `Inventory.Api.exe` is locked | Stop the running API / Visual Studio debug session before rebuilding or migrating |
| Unexpected 4xx/5xx error | Match the response `X-Trace-Id` header with `Trace` in the Serilog console logs |

## Verification and project status

Read [the audit](AUDIT.md) for test boundaries, known issues and verification commands. The [implementation table](PLAN.md) separates working features from pending acceptance work.

Integration tests create isolated LocalDB databases and remove their own generated databases on disposal. Use synthetic data only. For Bruno operations set accessToken, siteId, destinationSiteId and productId locally. Creation requests capture transferId, customerId, orderId and countId for later steps. Run writes only on a disposable environment.

## Upgrading an existing local inventory

Stop API writers during the upgrade. Apply the InventoryContext migrations above, then run the following from the backend repository under the same Windows account and content root as the API.

```powershell
dotnet run --project Inventory.Api --launch-profile Local -- --protect-contacts
```

This resumable offline operation processes active and archived contacts in batches. It verifies the encrypted payload before clearing legacy fields. Keep the ASP.NET Core Data Protection key ring and the protected lookup key under %LOCALAPPDATA%\Inventory\Keys backed up separately from the database. Use a durable shared key ring and shared Contacts:KeyDirectory for multiple replicas. Losing keys can make contacts unrecoverable. Never downgrade by dropping the protected columns after conversion.

Administrators and procurement staff can read supplier contacts. Administrators and sales staff can read customer contacts. Supplier searches use organization names. Outside Local, verify the user's identity before using Administration → Issue recovery code. Send the code through an approved private channel, then leave the form. Never paste codes into logs or handoffs. Bootstrap uses Identity:BootstrapEmail on an empty Local store only.

## Optional assistant explanations

Assistant:Provider defaults to Local with DailyLimit zero. Gemini and OpenAI each require an approved Model, separately supplied ApiKey, NoCostAccessVerified and a positive per-process daily limit. Keep these disabled without independently enforced zero-cost access. The process counter resets on restart. Never commit a key. Only a recognized intent label leaves the API. Shipment estimates and totals stay local.

Bruno uses OpenCollection YAML. Configure recoveryEmail locally for administrator reset. Order actions use orderId. Use separate scenarios for cancellation and full shipment. Never run write sequences on shared stores.

### Day 2 verification

Run `dotnet test Inventory.slnx -c Release` with SQL Server LocalDB available. The integration suite creates a disposable database per fixture. Use the Bruno Reports requests to check valuation and CSV with the same optional warehouseId. Activity and supplier reports accept a period in days.

For a read-only forecast use the Bruno AI request with an authorized warehouseId and horizonDays from 1 through 28. The local engine compares four-week shipment windows and matching weeks 52 weeks earlier. The last 28 days are withheld when measuring error. Missing comparison history produces a null backtestErrorUnits. External explanations are optional and disabled by default.
