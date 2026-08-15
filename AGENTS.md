# AGENTS.md

## Cursor Cloud specific instructions

### What this repo is
This is the `upm` branch of **EcsRx** — a reactive ECS framework distributed as a
**Unity Package Manager (UPM)** package (`com.bckworks.ecsrx`). There is no Unity
project or application here, just the package sources:
- `Runtime/` — all C# source (core `EcsRx`, `EcsRx.Infrastructure`, `EcsRx.MicroRx`,
  and the `EcsRx.Plugins.*` modules), plus a single `bckworks.ecsrx.asmdef`.
- `package.json` / `CHANGELOG.md` — UPM package metadata.
- The published package depends on the sibling Unity package `com.bckworks.unirx`.

The code is almost entirely portable .NET (targets .NET Standard 2.0 in Unity). Only
`Runtime/EcsRx/Extensions/IEntityExtensions.cs` carries `using UnityEngine;` and
`using UniRx;`, and both are effectively unused imports.

### How to build / lint / run outside Unity
The real consumer of this package is the Unity Editor, which is not available in the
cloud VM. To compile and exercise the pure-.NET core, a dev-only harness is committed
at `Tools~/EcsRxDevHarness/` (the `~` suffix hides it from Unity's asset database, and
it is excluded from the npm `files` whitelist, so it never ships in the package).

The harness compiles every file under `Runtime/**` (adding tiny empty `UnityEngine` /
`UniRx` namespace stubs so the one Unity-flavoured helper compiles) and runs a
hello-world that boots the ECS graph, creates an entity, adds/queries/removes
components, and verifies a reactive subscription fires.

- Build (this is also the effective lint/compile check — treat warnings as issues):
  `cd Tools~/EcsRxDevHarness && dotnet build -c Release`
- Run the demo: `cd Tools~/EcsRxDevHarness && dotnet run -c Release`
  (exit code is non-zero if the core flow breaks).

Notes / gotchas:
- `dotnet` is installed at `~/.dotnet` (.NET 8 SDK) and symlinked to
  `/usr/local/bin/dotnet`, so it is on `PATH` without any profile edits.
- There is **no separate linter** and there are **no committed unit tests** on this
  branch (upstream EcsRx has an xUnit suite, but it is not part of the `upm` package).
  The compile is the primary automated safety net; extend the harness in
  `Tools~/EcsRxDevHarness/src` to cover new behaviour.
- `DefaultComponentTypeAssigner` discovers components by scanning loaded assemblies for
  `IComponent` implementers, so any component types you add to the harness assembly are
  picked up automatically (you'll see them in the "Discovered ... component type(s)" line).
- If the `Tools~/EcsRxDevHarness` folder is ever missing (e.g. these changes were not
  merged), recreate a net8.0 console project that `<Compile Include>`s `Runtime/**/*.cs`
  plus stub `namespace UnityEngine {}` / `namespace UniRx {}`, with
  `<AllowUnsafeBlocks>true</AllowUnsafeBlocks>` and `<EnableDefaultCompileItems>false</EnableDefaultCompileItems>`.
