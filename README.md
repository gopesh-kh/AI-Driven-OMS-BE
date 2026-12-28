# Inventory API (`AI-Driven-OMS-BE`)

Backend API for AI-driven multi-warehouse inventory management, built with **.NET 10**, **EF Core 10**, and **SQL Server Express LocalDB**.

## Prerequisites

- **.NET 10 SDK** (`10.0.405` pinned in `global.json`)
- **SQL Server Express LocalDB** (`MSSQLLocalDB`)
- Optional: **Bruno** (API collection in `bruno/`) and **Ollama** (local AI summaries)

## Local Setup

1. **Create `Inventory.Api/appsettings.Local.json`** (gitignored):

```json
{
  "ConnectionStrings": {
    "Inventory": "Server=(localdb)\\MSSQLLocalDB;Database=AiDrivenOmsDemoLocal;Integrated Security=True;TrustServerCertificate=True"
  }
}
```

2. **Restore, migrate, and seed demo data:**

```powershell
sqllocaldb start MSSQLLocalDB
dotnet tool restore
dotnet restore --locked-mode

$env:ASPNETCORE_ENVIRONMENT = "Local"
$env:DOTNET_ENVIRONMENT = "Local"

dotnet tool run dotnet-ef database update --project Inventory.Api --context InventoryContext
dotnet run -c Release --project Inventory.Api --launch-profile Local -- --seed-local-demo
```

> `InventoryContext` manages all application and ASP.NET Core Identity tables in the `dbo` schema of `AiDrivenOmsDemoLocal` (`dbo.History` and `dbo.IdentityHistory` for audit logs). The seeder preserves existing accounts and linked warehouse IDs.

3. **Run the API:**

```powershell
dotnet run --project Inventory.Api --launch-profile Local
```

- **Swagger UI:** http://localhost:5180/swagger/index.html
- **Health Check:** http://localhost:5180/api/v1/health

## Seeded Demo Accounts

The sign-in form uses **username**. All five demo accounts share the local password: **`TestPassword@1234`**

| Role | Username | Email | Access |
| --- | --- | --- | --- |
| `Admin` | `demo.admin` | `demo.admin@inventory.example.test` | Full access across warehouses, users, approvals, and settings |
| `WarehouseAdmin` | `demo.warehouse` | `demo.warehouse@inventory.example.test` | Stock, transfers, counts, and receiving for assigned warehouse |
| `Buyer` | `demo.buyer` | `demo.buyer@inventory.example.test` | Suppliers, supplier prices, and purchase orders |
| `Seller` | `demo.seller` | `demo.seller@inventory.example.test` | Customers and sales orders |
| `User` | `demo.user` | `demo.user@inventory.example.test` | Read-only access to permitted inventory and reports |

Self-registration assigns the default **`User`** role. Password policy: 12+ characters with uppercase, lowercase, number, and symbol.

## AI Assistant Providers

`POST /api/v1/ai/ask` defaults to the built-in **`Local`** rule engine and allowlisted NL-to-Query pipeline (`AiQueryPlan` → `AiQueryPlanParser` → parameterized EF Core SQL with mandatory warehouse scope).

Optional providers under `Assistant:Provider` in `Inventory.Api/appsettings.Local.json`:

- **`LocalLlm`** — Loopback Ollama / LM Studio (`http://127.0.0.1:11434/v1`, e.g. `gemma3:4b` or `qwen3:4b-instruct-2507-q4_K_M`, 90s timeout).
- **`Groq`**, **`Grok`**, **`Gemini`**, **`OpenAI`** — Cloud adapters requiring `ApiKey`, `Model`, `NoCostAccessVerified: true`, and a positive `DailyLimit`.

All providers fall back safely to the local rule engine on error or timeout. Never commit API keys.

## Common Commands

| Task | Command |
| --- | --- |
| Run tests | `dotnet test Inventory.slnx -c Release` |
| Check formatting | `dotnet format whitespace --verify-no-changes --exclude Inventory.Api/Migrations` |
| Add migration | `dotnet tool run dotnet-ef migrations add ChangeName --project Inventory.Api --context InventoryContext` |
| Run Bruno CLI | `cd bruno; npm exec --yes --package=@usebruno/cli@4.4.0 -- bru run --env Local` |
| Bootstrap first admin (empty DB) | `Read-Host -MaskInput 'Admin password' \| dotnet run --project Inventory.Api --launch-profile Local -- --init-admin` |
