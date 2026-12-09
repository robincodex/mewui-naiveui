# AGENTS.md

Repository guidance and engineering standards for `MewUI.NaiveUI` (a NaiveUI theme pack and extended component library for `Aprillz.MewUI`).

## Required Development Skill

Before adding, modifying, styling, animating, or debugging any component, theme, stylesheet, or Gallery showcase in this repository, you **MUST** read the contributor engineering skill:

- [`.agents/skills/mewui-naiveui-dev/SKILL.md`](.agents/skills/mewui-naiveui-dev/SKILL.md) — Core `Aprillz.MewUI` 0.22+ rendering invariants, Dark Mode retained-surface rules, VSync `AnimationClock` patterns, stylesheet/layout pitfalls, and DPI-aware visual verification workflow.

When adding or changing public `MewUI.NaiveUI` APIs or controls, keep the companion consumer usage skill synchronized as well:

- [`.agents/skills/mewui-naiveui/SKILL.md`](.agents/skills/mewui-naiveui/SKILL.md) — End-user API reference for building applications with `MewUI.NaiveUI`.

## Repository Structure

- `src/MewUI.NaiveUI/` — Core library multi-targeting `net8.0;net10.0`. Depends only on `Aprillz.MewUI.Core` (platform-agnostic) with `IsAotCompatible` and `IsTrimmable` enabled. Uses the `MewUI.NaiveUI` namespace and the `Naive*` prefix for extended components.
- `samples/MewUI.NaiveUI.Gallery/` — Interactive NaiveUI Gallery demo application (`net10.0`, references `Aprillz.MewUI`).
- `tests/MewUI.NaiveUI.Tests/` — Unit test suite (`net10.0`, xUnit).
- `.agents/skills/mewui-naiveui-dev/` — Contributor development playbook and `Aprillz.MewUI` engineering pitfalls skill (required reading before code changes).
- `.agents/skills/mewui-naiveui/` — Consumer usage skill and API reference for applications using `MewUI.NaiveUI`.
- `tools/extract_sketch_tokens.py` — Reproducible parser that extracts design tokens, component metrics, and vector icon geometries from `NaiveUI-Design-Library-zh-CN.sketch`.
- `design/naive-tokens.json` — Checked-in structured snapshot extracted from the Sketch design library (binary `.sketch` files are excluded from Git).

## C# XML Documentation Comments

All newly added or modified classes, structs, records, enums, interfaces, fields, constants, properties, events, and methods (including `private` and `internal` members) MUST include accurate, primarily English XML documentation comments.

Opening tags, body text, and closing tags for `<summary>` and `<remarks>` MUST each be placed on separate lines:

```csharp
/// <summary>
/// Describes the behavior and purpose of the member.
/// </summary>
/// <remarks>
/// Documents protocol constraints, state invariants, or failure semantics.
/// </remarks>
```

Additional documentation rules:

- Break long methods into phased inline comments that explain input validation, state mutation, external calls, commits/updates, retries/fallbacks, and cleanup.
- Comments at external boundaries (platform interop, rendering backends, theme hooks, file/JSON I/O) should explain design rationale and failure semantics rather than translating code line by line.
- Embedded shell or script comments do not substitute for C# XML documentation.
- Keep documentation comments synchronized whenever behavior changes.

## CSharpier

Always format C# code using **CSharpier**. Do not hand-format code as a substitute for the formatter, and do not switch to `dotnet format`.

From the repository root, prefer running:

```powershell
dotnet csharpier format .
```

If CSharpier is not installed, install it globally as agreed:

```powershell
dotnet tool install -g csharpier
```

**CSharpier 1.x compatibility note (verified on 1.4.0):** Global CSharpier 1.x exposes the command name `csharpier` rather than `dotnet-csharpier`. If `dotnet csharpier` is unavailable after installation, inspect `dotnet tool list -g` and invoke the actual installed command from the same formatter, noting the compatibility difference. Do not create wrapper scripts or downgrade to an older version that lacks the `format` subcommand:

```powershell
csharpier format .
csharpier check .
```

If the .NET tools directory is not on `PATH`, invoke `$env:USERPROFILE\.dotnet\tools\csharpier.exe`.

Formatting boundaries and verification:

- Preserve default `.gitignore` exclusions for build outputs, temporary fixtures, and `artifacts/`. Never pass `--include-generated` or `--include-ignored`.
- When formatting the whole repository, run `format .` from the repository root while preserving existing staged and unstaged changes; never revert user edits.
- After formatting, run `csharpier check .` along with the relevant `dotnet build` / `dotnet test` commands, report the CSharpier version and verification results, and commit the change according to the Git Commit policy below.

## Git Commits

After completing each independently verifiable feature, fix, or documentation update—and once its corresponding format, build, and test checks pass—immediately create a Git commit automatically without asking again.

- Split larger tasks into incremental commits as each logical unit completes instead of accumulating everything until the end.
- Respect explicit user instructions to hold off on committing when given.
- Before committing, inspect `git status` and diffs (including any already-staged files) and stage only the changes belonging to the current unit of work, leaving unrelated user or parallel-task edits untouched.
- Keep build outputs, temporary fixtures, and `artifacts/` ignored and out of commits.
- Write concise English commit messages summarizing the primary change. Do not add AI attribution or co-author trailers.
- Report the short commit hash and a brief summary of what was committed after each commit.
