# MOSS and Sandglass for MENACE

**Market01 RC2 • source edition • GaoHuan93**

Build the four managed assemblies offline from 31 C# files. The package includes nine module manifests, six template files and the tools to edit and rebuild the program. No game launch, Unity Editor, private development tree, modified loader, mod binary, original artwork or connection to a package server is required to compile. You must supply the external tools and references below. [中文指南](README.zh-CN.md)

## Prepare a Windows x64 build directory

1. Extract into a short writable directory, for example `C:\work\Moss`. Avoid commas and equal signs in the path. Keep the exact source bytes. The repository attributes preserve the mixed line endings used by the release.
2. Use [PowerShell 7.6.9](https://github.com/PowerShell/PowerShell/releases/tag/v7.6.9) x64, which provides Roslyn 5.0.0.0, and the [Microsoft .NET SDK 10.0.405](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) Windows x64 binaries. The build calls the pinned compiler directly. The target reference framework is .NET 6.
3. Put the unmodified [Jiangyu 1.5.0](https://github.com/antistrategie/jiangyu/releases/tag/v1.5.0) Windows x64 CLI ZIP and [Microsoft.NETCore.App.Ref 6.0.36](https://www.nuget.org/api/v2/package/Microsoft.NETCore.App.Ref/6.0.36) NuGet file under `local-refs` with the exact names below. The build reads only the two SDK libraries and the analyzer from the CLI. The user loader alone is insufficient.
4. From your licensed MENACE 0.8.2+24010 installation, use [MelonLoader 0.7.3](https://github.com/LavaGang/MelonLoader/releases/tag/v0.7.3) x64 and its existing generated interop assemblies for Unity 6000.0.82f1. Copy the files named in `References.json` under the indicated directories, or use `-MelonLoaderRoot`. Local proxy generation is required once if you do not yet have those files. Do not redistribute the local references.

```text
local-refs/
  jiangyu-cli-win-x64.zip
  microsoft.netcore.app.ref.6.0.36.nupkg
  MelonLoader/
    net6/                  (3 libraries)
    Il2CppAssemblies/      (10 generated proxies)
```

## Build from the directory containing Build.ps1

```powershell
pwsh -NoProfile -File .\Build.ps1 -VerifyFrozen
```

For separate reference, loader and Microsoft toolchain directories, use the following form. The SDK root contains `dotnet.exe` and `sdk\10.0.405`.

```powershell
pwsh -NoProfile -File .\Build.ps1 -References 'C:\deps' -MelonLoaderRoot 'C:\deps\MelonLoader' -DotNetRoot 'C:\tools\dotnet' -VerifyFrozen
```

- `-VerifyFrozen` requires the recorded PowerShell version, compiler files, all reference hashes, source and configuration bytes, host pins and all four expected SHA-256 outputs. Inspect `Release.json` and `References.json`. The release archive digest identifies the player ZIP including its notices. No original DLLs are used by the build.
- For edits omit `-VerifyFrozen`. The toolchain, CLI, framework and MelonLoader runtime remain pinned. A different set of generated game proxies produces warnings in this mode. Investigate version differences before using a result. All C# compiler warnings fail the build.
- Each run creates `out/<id>/Mods` with four libraries and 15 configuration files and `Build.json` with inputs, outputs and any refreshed host pins. Require exit status 0. The output directory also contains local compiler inputs in `private-references`. Keep those private. No installer runs.
- To compare against another copy of RC2, run the optional check below with the original player ZIP. It checks the 44 payload entries without extracting or loading any code. Additional files outside Mods, such as license notices, do not affect that check.

```powershell
pwsh -NoProfile -File .\tools\Check-Payload.ps1 -Archive 'C:\downloads\MENACE-MOSS-Sandglass-Market01-RC2.zip'
```

## Use a local build

For play, use the matching original player package for its 18 asset containers and seven localization files. The external dependencies for play are the game, MelonLoader and the official Jiangyu 1.5.0 user loader. Keep one loader and leave the SDK, analyzer and compiler references outside the game. With the game closed, back up the affected modules, prepare a separate copy of the matching player package and overlay only the contents of the successful build's `Mods` at the same relative paths. Use that complete tree for a private installation. Restore the backed-up modules together to revert. Build identity does not test gameplay.

## How to modify the program

| Output | Editable inputs | Build details |
| --- | --- | --- |
| YD.Fleet04.dll | src/Fleet | FleetSystem, Armory and Mobility. C# 10 release, 169 references. |
| YDPreCHost01.dll | src/Host | 24 files in explicit build order, C# 10 release, 174 references. Built after Fleet. |
| YD.K08.Data43.dll | src/Accessories | Smoke13 and Ledger43. Framework references only. |
| YD.K08.Handlers43.dll | src/Accessories | Handlers43 and Visual43. References the newly built Data43. The official Jiangyu.Sdk.Analyzers generator produces the constructors for the two JiangyuType partial classes at compile time. |

The editable source of the binding tables is checked in. Catalog.cs contains identification keys and equivalence tables. Receiver.cs describes the expected prefab layout. SubmitRules.cs selects material variants. Seam06.cs describes local transforms. Edit those declarations directly. Historical generator comments refer to earlier development tools. This build needs no captured game logs or external Catalog.json.

`tools/plan_table.py` optionally round-trips Plan.cs through tab-separated text using Python 3.9+ and its standard library. Each of the 244 rows holds asset key, relative renderer path, slot, source index, group, friendly preset, opposing preset and scope. The key is asset plus path plus slot. Preserve excluded wreck and empty-index rows. The helper creates new files and never overwrites the original. Review the generated file before replacing Plan.cs in your working copy.

```powershell
py -3 tools\plan_table.py export Plan.tsv
py -3 tools\plan_table.py generate Plan.tsv --output Plan.edited.cs
```

`config/Mods` contains the editable configuration. Preserve module IDs and dependency versions. `Entry.cs` and `FleetSystem.cs` check the host and fleet versions and the Unity version. When you edit a pinned JSON file or rebuild Fleet, development builds update those digest literals in memory and record the change in `Build.json`. The original source stays untouched. Review the remaining art pins in `Pinned.cs`, the shader bundle CRC in `ColorBank.cs` and the material inventory together if you replace assets for your own use. Any new source files must be added to the compiler input list and the input manifest.

## Licensing

Original program copyright © 2026 GaoHuan93. [GPL-3.0-only](LICENSE) applies to the original program, its build tools and program configuration as described in [COPYRIGHT.txt](COPYRIGHT.txt). The original artwork is provided separately under [artwork terms](LICENSE-ASSETS.en.md). The code license does not impose those art terms on your code. The source archive contains no art or third-party executables.

Thanks to ΔNTISTRATÉGIE (antistrategie) and the Jiangyu contributors. [Jiangyu source at the targeted revision](https://github.com/antistrategie/jiangyu/tree/d5de9497d211d038f8c7bf84d22c4bd46251ec83). See [third-party notices](THIRD-PARTY-NOTICES.txt) for upstream credits and the separate Unity and ACES terms for the player package.

## Vehicle mod compatibility

Host 0.5.13 owns two vehicle keys, 16194 and 16195. It reads 26 stock weapon tables and two custom tables. A separate vehicle or weapon template can coexist without an adapter. No automatic cross-equipment support is implied. Extra rows stay in their original table. The two custom weapons inherit only the routes for 0, 2, 6 and 7 from the long cannon. An extension already present on a custom weapon stays there.

Leave existing route objects in place when extending a table. During initial registration the host requires exclusive writes. After commit, another mod can replace the array and keep the same protected row objects in any order. Duplicating a protected key, changing its display references or replacing the row object will fail validation. A conflicting template ID or vehicle type, or early access to a pending custom route, may prevent registration. Restart after resolving a conflict.

Run `pwsh -NoProfile -File tests/Check-Coexistence.ps1` for an offline regression test. It compiles the actual inventory, registrar, catalog, ledger and observer sources against in-memory stand-ins. These tests check selection, reference ownership, transactions and audit behavior. The tests do not exercise Unity rendering, game saves or any third-party game binary. The optional baseline mode expects the original RC1 source directory. Test files are excluded from all four assemblies.
