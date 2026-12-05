# MojaMesara

Web application that lets butcher shops sell fresh meat and processed meat products online.

## Stack

.NET 10, ASP.NET Core Minimal APIs, Foreach Conduit (CQRS), EF Core with PostgreSQL, Blazor WebAssembly, Refit, xUnit with NSubstitute and AwesomeAssertions, bUnit.

## Repository layout

| Path | Contents |
|---|---|
| `src/` | The solution (`src/MojaMesara.slnx`) |
| `project.yaml` | Single source of project facts for coding agents, validated by `project.schema.json` |
| `CLAUDE.md` | Root instructions for coding agents |
| `docs/kb-core/` | Shared engineering method (read-only, synced from upstream) |
| `docs/kb-project/` | Project knowledge base: domain, features, invariants, operations |
| `.claude/` | Agent hooks, rules, commands, agents and the `kb-curator` skill |

## Knowledge base check

```powershell
pwsh .claude/skills/kb-curator/scripts/Check-KnowledgeBase.ps1
```

Requires the `powershell-yaml` module (`Install-Module powershell-yaml -Scope CurrentUser`) or Python 3 with PyYAML.
