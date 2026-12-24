# Watch the Local API. Unsupported edits restart without an interactive prompt.
$env:DOTNET_WATCH_RESTART_ON_RUDE_EDIT = '1'
dotnet watch --project "$PSScriptRoot/Inventory.Api" --non-interactive run --launch-profile Local
exit $LASTEXITCODE
