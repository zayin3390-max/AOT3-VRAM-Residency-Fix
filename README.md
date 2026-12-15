# AOT3 VRAM Residency Fix

[简体中文](README.zh-CN.md) · [Nexus Mods #81](https://www.nexusmods.com/attackontitan3/mods/81) · [Build notes and SHA-256 hashes](Source/BUILD.txt)

**Experimental · Windows x64 · Steam build 26917873 only**

This patch targets persistent frame rate drops after loading a new area in *Attack on Titan 3*. It raises the residency priority of selected Direct3D 12 memory heaps at creation to help keep resources in local video memory.

This repository contains the source code and build instructions. It includes no compiled patcher, game executable or third-party mod files. Nexus Mods placed the original download in quarantine during automated checks. The author submitted the source and build instructions for manual review. Check the [original file page](https://www.nexusmods.com/attackontitan3/mods/81?tab=files) for the current status.

## Before you start

- You need Windows x64 with .NET Framework 4.5 or later and the C# compiler shown below.
- The patcher accepts the stock `AOT3.exe` and one recognized FGToggle variant. It preserves that fix if present. Check the [exact hashes](Source/BUILD.txt) before use. Other game builds and unknown executable edits are rejected.
- Applying the patch modifies `AOT3.exe` and invalidates its original signature. The patcher is unsigned. Online compatibility is untested. Keep the verified backup next to the game.

## Build locally

1. Download the source from **Code → Download ZIP** and extract it outside the game folder, or clone this repository.
2. Review the files in [Source](Source). Open that folder in File Explorer, type `cmd` in the address bar and press Enter.
3. Run this command in Command Prompt.

```bat
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /optimize+ /platform:x64 /codepage:65001 /target:winexe /win32manifest:App.manifest /out:AOT3-VRAM-Fix.exe App.cs Files.cs Residency.cs
```

The command creates `Source\AOT3-VRAM-Fix.exe`. It leaves the game untouched. Compiler versions, timestamps and build IDs may change the hash of a local build. The patcher still requires the exact game input and output hashes in [BUILD.txt](Source/BUILD.txt).

## Apply or restore

1. Close the game and let Steam finish updating. In Steam, choose **Manage → Browse local files**. Allow about 150 MiB of free space on the game drive.
2. Run the patcher you built. Choose **Browse** and select `AOT3.exe`. Selecting the file only checks it.
3. Check the path, apply the patch and wait for verification. Keep the resulting `.bak` beside `AOT3.exe`. Launch the game through Steam.

To undo the patch, close the game, select the same executable and choose **Restore backup**. Restoration requires a matching backup. Steam updates and file verification may overwrite local changes.

## How it works

The patch covers the initial streaming heap, matching expansion heaps and selected 256 MiB buffer and texture heaps. It leaves the streaming pool size, graphics settings and frame cap unchanged. Windows still controls residency. Giving these heaps higher priority may displace other resources.

## Review the code

| File | Purpose |
| --- | --- |
| [App.cs](Source/App.cs) and [App.manifest](Source/App.manifest) | Bilingual interface, confirmation prompts and current-user privileges |
| [Files.cs](Source/Files.cs) | Steam build checks, backup, verified replacement and restore |
| [Residency.cs](Source/Residency.cs) | Supported SHA-256 hashes and build-specific changes |
| [Priority.asm](Source/Priority.asm) | Reference implementation for the 256 MiB heap helper embedded in the C# code. No assembler is required. |

Unofficial community project by **Corona97**. Generative AI produced the patch code, interface and documentation.
