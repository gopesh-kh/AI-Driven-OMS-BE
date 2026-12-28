# Inventory API (`AI-Driven-OMS-BE`)

Backend API for AI-driven multi-warehouse inventory management, built with **.NET 10**, **EF Core 10**, and **SQL Server Express LocalDB**.

---

## Backend architecture

```text
REST controllers → business services → repositories → InventoryContext → SQL Server
```

- `Inventory.Api/Controllers` defines HTTP contracts, authorization and Swagger documentation.
- `Inventory.Api/Services` handles stock, purchasing, sales, access and forecasting workflows.
- `Inventory.Api/Repositories` owns EF Core queries and transactions.
- `Inventory.Api/Migrations` contains generated database migrations for the single `dbo` schema.
- `Inventory.Tests` and `bruno` contain backend verification assets.

For the full-stack walkthrough and demo credentials, see the [workspace README](../README.md).

## Local demo data

Apply the `InventoryContext` migrations, then run the demo seeder against `AiDrivenOmsDemoLocal` on SQL Server LocalDB. If an active `Admin` account already exists, the seeder reuses it and preserves all existing accounts and linked warehouse IDs (`gopesh.warehouse`, `demo.warehouse`). Enter a shared password only if no admin account exists yet.

```powershell
dotnet run -c Release --project Inventory.Api --launch-profile Local -- --seed-local-demo
```

The seeder populates realistic, non-conflicting showcase data across all tables: 3 warehouses (6 zones, 6 bins), 12 products, 5 suppliers with prices, 6 customers, 36 stock limits & balances, 67 movements, 3 rules, 8 purchase orders (all statuses + 2 pending approvals), 10 sales orders, 4 transfers, 4 cycle counts, and audit history. See the workspace README for the account table and showcase walkthrough.

## AI Assistant & Providers

`POST /api/v1/ai/ask` supports pluggable adapters under `Assistant:Provider`:

| Provider | Type | Privacy & Behavior |
| --- | --- | --- |
| `Local` *(default)* | Built-in rule engine + query planner | Zero latency, zero external calls |
| `LocalLlm` | Loopback Ollama / LM Studio (`/v1/chat/completions`, 90s timeout) | Sends scoped facts (up to 15 rows) over loopback only; supports `gemma3:4b` or `qwen3:4b-instruct-2507-q4_K_M` (`temperature = 0.0`, `max_tokens = 180`) |
| `Groq` | Cloud (`https://api.groq.com/openai/v1/chat/completions`) | Intent-only (never sends business data); requires `ApiKey` + `NoCostAccessVerified: true` |
| `Grok` | Cloud (`https://api.x.ai/v1/chat/completions`) | Intent-only (never sends business data); requires `ApiKey` + `NoCostAccessVerified: true` |
| `Gemini` | Cloud (`generativelanguage.googleapis.com`) | Intent-only (never sends business data); requires `ApiKey` + `NoCostAccessVerified: true` |
| `OpenAI` | Cloud (`https://api.openai.com/v1/responses`) | Intent-only (never sends business data); requires `ApiKey` + `NoCostAccessVerified: true` |

### Safe Natural-Language-to-Query Pipeline

Natural-language questions go through strict guardrails before hitting SQL Server (never executing raw LLM-generated SQL):

1. **Blocked-term & domain guardrail** (`AiQueryPlanParser.IsBlocked`, `AppScope`): Rejects out-of-scope questions, writes, and sensitive tables/columns (`AspNetUsers`, `IdentityHistory`, passwords, OTPs, emails, raw SQL) with a positive default response and zero DB/LLM calls.
2. **Allowlisted query plan** (`AiQueryPlan` → `AiQueryPlanParser.TryParse`): Converts questions like *"Show draft purchase orders"*, *"List top 5 most expensive products"*, *"Show in-transit transfers"*, *"Show pending stock counts"*, or *"Show customers with highest credit limit"* into validated entity, status, sort, and limit (`1..25`) parameters.
3. **Parameterized EF Core execution** (`InsightsRepository.QueryPlan.cs`): Always enforces server-side warehouse `Scope` filtering and omits contact PII.
4. **Structured intents & Hindi support** (`AiService.cs`): Direct English/Hindi responses for `warehouses`, `suppliers`, `customers`, `top-sellers`, `demand-forecast`, `purchase-deliveries`, `pending-approvals`, `stock-valuation`, `open-orders`, and an enriched `overview` snapshot.

### Ollama quick setup

Install Ollama for Windows and run the local server on port 11434. Download a compact instruct model (`gemma3:4b` or `qwen3:4b-instruct-2507-q4_K_M`):

```powershell
ollama pull gemma3:4b
ollama serve
```

In the ignored `Inventory.Api/appsettings.Local.json`, set these fields under `Assistant` and restart the backend with the Local profile:

```json
{
  "Assistant": {
    "Provider": "LocalLlm",
    "DailyLimit": 50,
    "LocalLlm": {
      "BaseUrl": "http://127.0.0.1:11434/v1",
      "Model": "gemma3:4b"
    }
  }
}
```

The backend falls back safely to `local-rule-engine` when any provider is unavailable or returns an error. Allow extra time on the first CPU request while Ollama loads the model into memory.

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

## First-time local setup

In `Inventory.Api/appsettings.Local.json`, add the local connection string. If the file already exists, keep its other settings.

```json
{
  "ConnectionStrings": {
    "Inventory": "Server=(localdb)\\MSSQLLocalDB;Database=AiDrivenOmsDemoLocal;Integrated Security=True;TrustServerCertificate=True"
  }
}
```

Open PowerShell in the `AI-Driven-OMS-BE` folder and run:

```powershell
# 1. Restore local EF Core tools and NuGet packages
dotnet tool restore
dotnet restore --locked-mode

# 2. Set the Local environment (uses Windows Auth + LocalDB)
$env:ASPNETCORE_ENVIRONMENT = "Local"
$env:DOTNET_ENVIRONMENT = "Local"
sqllocaldb start MSSQLLocalDB

# 3. Apply the InventoryContext migrations to the same local database
dotnet tool run dotnet-ef database update --project Inventory.Api --context InventoryContext
```

InventoryContext migrates the application database in `(localdb)\MSSQLLocalDB`:
- `AiDrivenOmsDemoLocal` — inventory, warehouses, catalog, suppliers, rules, purchasing, operations, audit history
  and user accounts, roles, refresh sessions, password reset tokens under `dbo`.

Set only `ConnectionStrings:Inventory`. InventoryContext uses `dbo.__EFMigrationsHistory`. All application tables are in `dbo`. Inventory audit entries use `dbo.History` and identity events use `dbo.IdentityHistory`. The demo seeder requires the LocalDB showcase catalog `AiDrivenOmsDemoLocal`.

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

- **Sign Up** creates a new account with the default read-focused **`User`** role (uses `username`, `email`, and `password`).
- **Password Policy:** 12+ characters with uppercase, lowercase, a number, and a symbol.
- **Sessions:** Short-lived Bearer JWT + rotating `HttpOnly`, `SameSite=Strict` refresh cookie (one active session per account).
- **Forgot / Reset Password:** In `Local`, the reset token is returned in the response so you can test password resets without an email server.
- **Role Management:** An **`Admin`** can assign the `WarehouseAdmin`, `Buyer`, `Seller`, `User`, or `Admin` role. Warehouse managers require a warehouse assignment.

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
| Add migration | `dotnet tool run dotnet-ef migrations add ChangeName --project Inventory.Api --context InventoryContext` |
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
| `dotnet-ef` says missing connection string | Set both environment variables to `Local` as shown in first-time setup and check `appsettings.Local.json`. |
| Build says `Inventory.Api.exe` is locked | Stop the running API / Visual Studio debug session before rebuilding or migrating |
| Unexpected 4xx/5xx error | Match the response `X-Trace-Id` header with `Trace` in the Microsoft console logs (`AddSimpleConsole`) |

## Tests and verification

Run `dotnet test Inventory.slnx -c Release` with LocalDB available. The integration suite creates isolated test databases. See the [audit](AUDIT.md) for known issues and verification details.

Integration tests create isolated LocalDB databases and remove their own generated databases on disposal. Use synthetic data only. For Bruno operations set accessToken, siteId, destinationSiteId and productId locally. Creation requests capture transferId, customerId, orderId and countId for later steps. Run writes only on a disposable environment.

## Account recovery and contact permissions

Administrators and procurement staff can read supplier contacts. Administrators and sales staff can read customer contacts. Supplier searches use organization names. Outside Local, verify the user's identity before using Administration → Issue recovery code. Send the code through an approved private channel, then leave the form. Never paste codes into logs or handoffs. Bootstrap uses Identity:BootstrapEmail on an empty Local store only.

## Optional assistant explanations

Provider failure warnings include the HTTP status, an allowlisted OpenAI error code, and the delay in milliseconds when the provider sends a valid Retry-After header. Unrecognized codes are logged as unrecognized. Missing or unreadable codes are logged as unavailable. The API returns the local answer on provider failure without logging credentials, response content or error messages.

Assistant:Provider defaults to Local with DailyLimit zero. Cloud providers (`Gemini`, `OpenAI`, `Grok`, `Groq`) each require an approved Model, separately supplied ApiKey, NoCostAccessVerified and a positive per-process daily limit. Keep these disabled without independently enforced zero-cost access. The process counter resets on restart. Never commit a key. Only a recognized intent label leaves the API for cloud providers. Shipment estimates and totals stay local. Logging uses Microsoft Logging exclusively (`AddSimpleConsole` + `AddFilter`); Serilog has been removed.

Bruno uses OpenCollection YAML. Configure recoveryEmail locally for administrator reset. Order actions use orderId. Use separate scenarios for cancellation and full shipment. Never run write sequences on shared stores.

## Report and assistant API examples

Use the Reports folder in Bruno to compare the valuation response and CSV using the same optional `warehouseId`. Stock activity and supplier fulfillment also accept a reporting period in days.

For a read-only forecast use the Bruno AI request with an authorized warehouseId and horizonDays from 1 through 28. The local engine compares four-week shipment windows and matching weeks 52 weeks earlier. The last 28 days are withheld when measuring error. Missing comparison history produces a null backtestErrorUnits. External explanations are optional and disabled by default.
