# AOT3 显存驻留修复

[English](README.md) · [N 网作品 #81](https://www.nexusmods.com/attackontitan3/mods/81) · [构建说明与 SHA-256 校验值](Source/BUILD.txt)

**v8.0.0 实验版 · Windows x64 · 仅支持 Steam 构建 26917873**

这个补丁针对《进击的巨人 3》刚进入时流畅、切换场景后帧率持续偏低的现象。v8 在游戏创建特定 Direct3D 12 显存堆时就提高其驻留优先级，尽量让这些资源留在本地显存中。

本仓库提供源码和编译说明，不含预编译补丁、游戏主程序或第三方 Mod 文件。N 网自动检查曾将原下载包隔离，作者已提交源码和编译说明申请人工复核。最新状态请查看[原文件页](https://www.nexusmods.com/attackontitan3/mods/81?tab=files)。

## 使用前请确认

- 系统为 Windows x64，安装了 .NET Framework 4.5 或更高版本，并有下方命令所用的 C# 编译器。
- 仅支持原版 `AOT3.exe` 和一种已识别的 FGToggle 版本。若已安装该版本的帧生成修复，补丁会保留它。工具会拒绝其他构建和无法识别的主程序修改，具体见[校验值清单](Source/BUILD.txt)。
- 应用 v8 会修改 `AOT3.exe`，使原始签名失效。补丁工具本身未签名，联机兼容性未经测试。请保留游戏目录中的备份。

## 本地编译

1. 点击 **Code → Download ZIP**，将源码解压到游戏目录以外的文件夹，也可以用 Git 克隆仓库。
2. 阅读 [Source](Source) 目录里的文件。在资源管理器中进入该目录，在地址栏输入 `cmd` 并回车。
3. 在命令提示符中执行下面这条命令。

```bat
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /optimize+ /platform:x64 /codepage:65001 /target:winexe /win32manifest:App.manifest /out:AOT3-VRAM-Fix.exe App.cs Files.cs Residency.cs
```

编译只会生成 `Source\AOT3-VRAM-Fix.exe`，不会修改游戏。编译器版本、时间戳和构建标识可能使本地编译的工具与原发布工具的哈希不同。游戏主程序在修改前后都必须符合 [BUILD.txt](Source/BUILD.txt) 中的对应校验值。

## 应用与还原

1. 退出游戏，等 Steam 更新完成。在 Steam 库右键游戏，选择 **管理 → 浏览本地文件**。游戏所在分区需有约 150 MiB 可用空间。
2. 打开刚编译的补丁工具，点击 **浏览** 并选择 `AOT3.exe`。选择文件时只会进行检查。
3. 点击 **应用 v8**，确认路径后等待校验完成。保留与 `AOT3.exe` 同目录的 `.bak` 文件，随后通过 Steam 正常启动游戏。

需要还原时，退出游戏，在工具中选择同一个主程序，点击 **从备份恢复**。工具只接受匹配的备份。Steam 更新或验证文件完整性可能覆盖本地修改。

## 原理和测试范围

v8 提高首个流式堆、同类扩展堆和部分 256 MiB 缓冲区及纹理堆的驻留优先级。它保持原有资源池容量、画质设置和帧率上限。Windows 仍决定资源如何驻留，提高这些堆的优先级也可能使其他资源被迁走。

在一台已安装 FGToggle、关闭帧生成的 RTX 5080 电脑上，v8 的一次测试覆盖三次加载，未记录到游戏进程显存降级。此前 v7 在第二次加载后出现降级。这次短测仅比较两个补丁版本，无法据此推断相对原版的性能提升。原版主程序的应用与还原通过了离线测试，尚未单独进行实机游玩验证。

## 源码导览

| 文件 | 用途 |
| --- | --- |
| [App.cs](Source/App.cs) 和 [App.manifest](Source/App.manifest) | 双语界面、操作确认及当前用户权限声明 |
| [Files.cs](Source/Files.cs) | Steam 版本检查、备份、替换校验和还原 |
| [Residency.cs](Source/Residency.cs) | 支持的哈希值与针对该游戏构建的修改 |
| [Priority.asm](Source/Priority.asm) | 256 MiB 堆处理函数的汇编参考，已嵌入 C# 代码，编译时无需汇编器 |

本项目由 **Corona97** 发布，属于非官方社区补丁。补丁代码、界面和文档由生成式 AI 编写。
