# Inventory API

Use Windows, .NET 10 SDK (10.0.405 or compatible) and SQL Server Express LocalDB with MSSQLLocalDB. From the backend root in PowerShell run

```powershell
dotnet tool restore
dotnet restore --locked-mode
$env:ASPNETCORE_ENVIRONMENT = "Local"
dotnet tool run dotnet-ef database update --project Inventory.Api --context InventoryContext
dotnet tool run dotnet-ef database update --project Inventory.Api --context AccountsContext
dotnet test
.\watch.ps1
```

Open [Swagger](http://localhost:5180/swagger/index.html) and [health](http://localhost:5180/api/v1/health). Local uses Windows authentication and AiDrivenOmsLocal. The baseline contains only EF migration history. Main requires a deployment-supplied appsettings.Main.json connection string. Never commit credentials.

After model changes use `dotnet tool run dotnet-ef migrations add ChangeName --project Inventory.Api --context InventoryContext`. Review generated files. Never write migrations manually. Use `dotnet format whitespace --verify-no-changes --exclude Inventory.Api/Migrations` to check formatting. If SQL is unavailable, run `sqllocaldb start MSSQLLocalDB` as the same Windows user.

## Bruno

Open the bruno directory as a collection. Select Local for port 5180 or Proxy for the running UI on 5173. Run Health / Database status. Override baseUrl, apiVersion and expectedStatus in the environment. No authentication or payload is required for this request.

From bruno, run npm exec --yes --package=@usebruno/cli@4.4.0 -- bru run --env Local. Use --env Proxy for the UI. Compare all verbs and routes against /swagger/v1/swagger.json after every controller change.
In Visual Studio reopen Inventory.slnx, set Inventory.Api as startup project, select Local and press F5. Stop other API instances before rebuilding to avoid locking the executable.
Console logging uses Serilog and accepts Inventory.Api categories only. Match the response X-Trace-Id with Trace in warnings and errors. Set Logging:SlowRequestThreshold in appsettings.json to tune the one-second threshold. Zero disables slow request warnings.
Use one API instance at a time. For automatic restart on incompatible saves use the watch script from PowerShell. Stop the Visual Studio debug session first. If scripts are restricted, run dotnet watch --project Inventory.Api --non-interactive run --launch-profile Local. Fix compile errors and save again. Ctrl+C stops the watcher.

## Identity

Use PowerShell 7 in Local after applying both migrations. Initialize the first admin only on an empty identity database. Choose at least 12 characters with uppercase, lowercase, digits and symbols. Run the following from the backend root.

    Read-Host -MaskInput 'Admin password' | dotnet run --project Inventory.Api --launch-profile Local -- --init-admin

Sign in as admin. Sessions use a short-lived bearer token and rotating HTTP-only cookie. One active session per account. Configure a persistent base64 signing key and an isolated Accounts connection string for Main. Use HTTPS outside local development. Bruno Auth uses local secret variables alias, password, newAlias, inviteCode and newPassword. Run login before invitations.
