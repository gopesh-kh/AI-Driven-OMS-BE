# Inventory API (`AI-Driven-OMS-BE`)

Backend API for AI-driven multi-warehouse inventory management, built with **.NET 10**, **EF Core 10**, and **SQL Server Express LocalDB**.

---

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

# 3. Create / update both local databases
dotnet tool run dotnet-ef database update --project Inventory.Api --context InventoryContext
dotnet tool run dotnet-ef database update --project Inventory.Api --context AccountsContext

# 4. Run unit tests to verify everything works
dotnet test Inventory.slnx
```

Databases created automatically in `(localdb)\MSSQLLocalDB`:
- `AiDrivenOmsLocal` — inventory, warehouses, catalog, suppliers, rules, purchasing, operations, audit history
- `AiDrivenOmsIdentityLocal` — user accounts, roles, refresh sessions, password reset tokens

> **Note:** Outside `Local`, provide isolated connection strings and a persistent Base64 signing key via environment configuration (`appsettings.Main.json` or host secrets). Never commit credentials.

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

To bootstrap the very first `Administrator` on an **empty** identity database (PowerShell 7):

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
| Add Identity migration | `dotnet tool run dotnet-ef migrations add ChangeName --project Inventory.Api --context AccountsContext` |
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
