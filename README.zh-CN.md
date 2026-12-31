# MOSS 与 Sandglass 源码

**Market01 RC2 · GaoHuan93**

本包提供四个程序库的 31 个 C# 源文件、九个模块清单、六个模板以及编译和材质表工具。备齐外部工具和引用后即可离线编译。无需原作者工程、定制加载器、成品 DLL、美术包、Unity 编辑器或运行中的游戏。完整结构和修改说明见 [README.md](README.md)。

## 准备环境

1. 在 Windows x64 解压至简短可写目录，路径避开逗号和等号。保留文件原有编码与换行。使用 [PowerShell 7.6.9](https://github.com/PowerShell/PowerShell/releases/tag/v7.6.9) x64 和 [Microsoft .NET SDK 10.0.405](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) Windows x64 版。
2. 将 [Jiangyu 1.5.0](https://github.com/antistrategie/jiangyu/releases/tag/v1.5.0) 官方创作工具压缩包 `jiangyu-cli-win-x64.zip` 和 [Microsoft.NETCore.App.Ref 6.0.36](https://www.nuget.org/api/v2/package/Microsoft.NETCore.App.Ref/6.0.36) 原包 `microsoft.netcore.app.ref.6.0.36.nupkg` 置于 `local-refs`。保留这两个文件名。玩家版加载器不含全套编译工具。
3. 按 `References.json` 列出的相对文件名，从本人的 MENACE 0.8.2+24010 和 [MelonLoader 0.7.3](https://github.com/LavaGang/MelonLoader/releases/tag/v0.7.3) 安装环境取用 `local-refs/MelonLoader/net6` 的三个库及 `local-refs/MelonLoader/Il2CppAssemblies` 的十个互操作库。后者需要事先由 MelonLoader 为本地游戏生成。目标 Unity 版本为 6000.0.82f1。
4. 在 `Build.ps1` 所在目录运行下面命令。脚本直接使用本机编译器和离线引用，不执行联网还原。

```powershell
pwsh -NoProfile -File .\Build.ps1 -VerifyFrozen
```

工具在其他目录时可单独指定。`DotNetRoot` 应直接包含 `dotnet.exe` 和 `sdk\10.0.405`。

```powershell
pwsh -NoProfile -File .\Build.ps1 -References 'C:\deps' -MelonLoaderRoot 'C:\deps\MelonLoader' -DotNetRoot 'C:\tools\dotnet' -VerifyFrozen
```

## 结果和修改

- 冻结复编会核对工具链、外部输入、源文件和配置、宿主校验表以及四个 DLL 的 SHA-256。只有命令退出码为零且提示四件匹配 RC2 才算通过。`Release.json` 中整包摘要对应含声明的完整玩家 ZIP。
- 每次构建输出至独立 `out/<编号>`。`Mods` 含四件 DLL 和 15 件 JSON，`Build.json` 记录摘要。`private-references` 中的外部引用仅供本机构建，请勿分发。脚本不执行安装。
- 修改版去掉 `-VerifyFrozen`。框架、SDK 和加载器运行库仍会核对摘要。自动生成的游戏引用若有差异会提示，请核实游戏版本。编译器警告会导致编译失败。改动 Fleet 或受校验的 JSON 时，脚本会在内存里更新对应的宿主摘要并写入构建记录，磁盘上的源文件保持不变。
- 装配和材质表可以直接修改 C# 文件。配件模块中两个 partial 类的构造器由官方 SDK 分析器在编译时生成。`tools/plan_table.py` 可选用 Python 3.9 以上版本将 244 行材质表双向转换。生成后先比较，再更新工作副本中的 `src/Host/Source/Plan.cs`。美术发生变化时还要一并核查 `Pinned.cs`、`ColorBank.cs` 里的着色器资源 CRC 和材质清单。
- 使用修改版时，先退出游戏，备份原模块，在原玩家包的独立副本中按相对路径覆盖构建输出的 `Mods`。保留原版 18 份资源容器和七个本地化文件，再用这套完整目录进行本地测试。运行环境只需游戏、MelonLoader 和一份官方 Jiangyu 1.5.0 玩家加载器。还原时成套恢复原模块。请勿将编译 SDK 或引用复制到游戏目录。

```powershell
py -3 tools\plan_table.py export Plan.tsv
py -3 tools\plan_table.py generate Plan.tsv --output Plan.edited.cs
```

若已有玩家包，可另行只读核验 44 项内容，玩家包根目录附加的授权声明不影响检查。

```powershell
pwsh -NoProfile -File .\tools\Check-Payload.ps1 -Archive 'C:\downloads\MENACE-MOSS-Sandglass-Market01-RC2.zip'
```

## 授权

自有程序、构建工具及随附程序配置采用 [GPL 第 3 版](LICENSE)，详见 [版权声明](COPYRIGHT.txt)。[自有美术授权](LICENSE-ASSETS.zh-CN.md) 独立适用。感谢 ΔNTISTRATÉGIE（antistrategie）和 Jiangyu 贡献者。项目依赖、Unity 和 ACES 声明见 [第三方声明](THIRD-PARTY-NOTICES.txt)。

## 与其他载具模组共存

宿主 0.5.13 使用车型键 16194 和 16195。只登记原版 26 张武器表及自建 2 张表。独立车型和武器能共存，跨模组互装需要单独适配。自建炮仅从长管炮读取 0、2、6、7 四个键，其他扩展记录留在原属表中。

首次写入时要求独占，提交后支持保留原记录对象、替换容器、调整顺序和追加独立车型。占用已保护的键、复制替换受保护的记录对象、修改其显示引用、抢先读取待重建项或同名依赖冲突均可能阻止登记或触发复核失败。消除冲突后重启游戏。

使用 `pwsh -NoProfile -File tests/Check-Coexistence.ps1` 离线回归。脚本编译实际清点、登记、目录、读取复核及观察代码，原生引擎和美术调用由内存对象模拟。未涵盖实际 Unity 渲染、存档或特定第三方成品。附带的基线对照模式需要另行指定 RC1 源码路径。测试代码不进入游戏 DLL。
