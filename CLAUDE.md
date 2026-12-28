@AGENTS.md
@HANDOFF.md
@.agents/skills/dotnet-react-clean-code/SKILL.md
@PLAN.md
@AUDIT.md

Use one local database, AiDrivenOmsDemoLocal, and one EF Core context, InventoryContext. Set ConnectionStrings:Inventory. All application tables, including ASP.NET Core Identity and both audit tables, belong in dbo. Apply migrations once using InventoryContext. Keep disposable test databases isolated from application data.
