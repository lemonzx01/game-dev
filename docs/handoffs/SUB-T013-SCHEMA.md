# Handoff for SUB-T013-SCHEMA

SUB-T013-SCHEMA DONE (documentation subtask only). T013 implementation remains TODO; proposed fields must be reconciled with completed gameplay tasks before coding persistence.

**2026-11-24 | Codex | SUB-T013-SCHEMA | orch/SUB-T013-SCHEMA-codex-20261124-153609-c77e32 | DONE (draft deliverable; uncommitted)**

- Files: `docs/SAVE_SCHEMA_DRAFT.md`, `TASKS.md`, `PROGRESS.md`. No `Simulation/` or test source edits. Work stayed in this isolated worktree; no commit, merge or push.
- Changes: exact proposed private DTO field order/types/limits for all five Architecture §9 checkpoint groups, staged validation/atomic replacement, current-vs-proposed implementation boundary, canonical/hash version distinction, trusted grants, partial path continuation and inline timeline-bound durable history. Includes F00 JSON shape mock, populated F01 builder outline, 12 roundtrip/boundary and 13 corruption cases; mock-only commands are explicitly excluded from production schema.
- Document verification: PowerShell `ConvertFrom-Json` plus ordered-property assertions passed for F00; five ordered §9 headings, counters/calendar/log bounds, digest syntax, N1 cap, fixture counts, Markdown fences and local links passed. Independent `System.Numerics.BigInteger` modulo-2^64 check confirmed the documented two-draw RNG state `e5ca870e9d502cc4`. Whitespace/scope checks passed (commands below).
- Baseline build/tests: final command below restored from the existing local cache, built Simulation/Headless/Simulation.Tests in Release, and passed **7/7 T002 test groups**, exit 0. Earlier attempts found inherited `MSBUILDSDKSPATH` pointing at Scoop SDK 11 and a fresh CLI home's missing reference packs; process-local SDK paths plus the existing offline package source resolved both. No global configuration or dependency changes.
- NOT RUN: proposed R00–R11/C01–C13 runtime save/load fixtures (no codec/gameplay implementation yet); benchmark not applicable to documentation. T003 N1 choice/production command registry and T004–T012 actual fields remain implementation reconciliation gates, not completed features.
- Exact next step: review `git diff -- TASKS.md PROGRESS.md` and `docs/SAVE_SCHEMA_DRAFT.md`; T013 owner later reconciles the schema with completed prerequisite systems, settles N1, versions any required additions, then implements the staged codec and fixtures. Stop here for SUB-T013-SCHEMA.

Successful baseline command (from this worktree, process-local environment; generated artifacts under ignored root `obj/`, outside `Simulation/`):

```powershell
$env:DOTNET_CLI_HOME = Join-Path (Get-Location) 'obj/schema-validation/dotnet-home'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_SKIP_FIRST_TIME_EXPERIENCE = '1'
$env:DOTNET_GENERATE_ASPNET_CERTIFICATE = 'false'
$env:DOTNET_ROOT = 'C:/Program Files/dotnet'
$env:MSBuildSDKsPath = 'C:/Program Files/dotnet/sdk/10.0.404/Sdks'
$schemaPackageCache = Join-Path (Get-Location) 'obj/schema-validation/packages'
dotnet test Tests/Simulation.Tests -c Release --artifacts-path obj/schema-validation/artifacts -m:1 '-p:RestoreSources=C:/Users/mw064/.nuget/packages' "-p:RestorePackagesPath=$schemaPackageCache" -p:NuGetAudit=false
git diff --check
git diff --no-index --check -- /dev/null docs/SAVE_SCHEMA_DRAFT.md
git diff --quiet HEAD -- Simulation
```
