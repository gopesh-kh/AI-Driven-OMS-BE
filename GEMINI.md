# Gemini and Antigravity project startup

@AGENTS.md
@HANDOFF.md
@.agents/skills/dotnet-react-clean-code/SKILL.md
@PLAN.md
@AUDIT.md

## Required verification for AI-Driven-OMS

At chat startup read AGENTS.md, PLAN.md, AUDIT.md and the local handoff alongside the project skill. At workspace level read both repository handoffs. Inspect git status before editing. If private startup files are absent, report the missing context. Do not infer authorization from a historical checklist.

- Map the affected plan row to the controller, service, repository, DTO, SQL query, Bruno request, client operation, form and tests where applicable. Inspect the actual code even when a handoff claims completion.
- Require executable positive, boundary, negative and regression cases. Reproduce defects before fixing them. For persistence changes test through HTTP and isolated SQL Server, including other-warehouse denial, replay, stale versions and invariant checks after rejected writes. Keep business and identity test stores isolated.
- For UI changes exercise rendered controls and the RTK store, loading, validation, failure, retry, permission and theme states. Identify mocked HTTP explicitly. Check responsive behavior in a browser for visual work.
- Run dotnet test Inventory.slnx -c Release and npm run check in affected repositories. Verify Swagger against Bruno, including parameters, bodies, auth and responses. Inspect git diff --check and changed files for privacy and layer violations. Record actual commands, failures, skipped work and residual risks. Never replace a failed check with a claim based on inspection.
- Refresh the three plans and audit when status changes. Update local handoffs before switching agents. Only report acceptance when the full scenario passes end to end. Never stage .agents, .cursor or HANDOFF.md.

Use one local database, AiDrivenOmsDemoLocal, and one EF Core context, InventoryContext. Set ConnectionStrings:Inventory. All application tables, including ASP.NET Core Identity and both audit tables, belong in dbo. Apply migrations once using InventoryContext. Keep disposable test databases isolated from application data.
