param(
    [string]$Filter = "",
    [switch]$AuditOnly
)
$ErrorActionPreference = 'Stop'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_NOLOGO = '1'
$project = Join-Path $PSScriptRoot 'Verification.csproj'
$results = Join-Path $PSScriptRoot '.artifacts/results.json'
$arguments = @('run', '--project', $project, '--configuration', 'Release', '--', '--results', $results)
if ($Filter) { $arguments += @('--filter', $Filter) }
if ($AuditOnly) { $arguments += '--audit-only' }
& dotnet @arguments
exit $LASTEXITCODE
