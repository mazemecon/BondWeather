# 从源码重建 BondWeather v1.11.1

本文说明如何从本仓库重新编译出与发布版**完全一致**的完整 Windows 单文件 exe。

## 目标产物

| 项目 | 值 |
| --- | --- |
| 输出文件 | `dist\BondWeather.exe` |
| 版本 | 1.11.1（FileVersion 1.11.1.0） |
| 大小 | **63,236,976 字节** |
| SHA-256 | `EF7CD34D87E959B650D2649A6711511490653A0DB7B1724780934BD0EB15F659` |
| 运行环境 | Windows 10/11 x64；自包含，目标电脑无需安装 .NET |

> 仓库不提交约 63 MB 的编译产物 exe；它由源码按固定 SDK 与固定发布参数可复现地生成。
> 发布文档里的截图和说明仍然随源码一起提交。

## 环境要求

1. **Windows x64**。
2. **.NET SDK 9.0.302（必须精确此版本）**。
   - 仓库根目录的 `global.json` 已固定 `9.0.302`，`rollForward: disable`；其他 SDK 版本会直接报错，避免细微差异。
   - 检查：`dotnet --version` 应输出 `9.0.302`，`dotnet --list-sdks` 应包含 `9.0.302`。
   - 安装包可从 Microsoft 官方 .NET 9 下载页面获取（SDK 9.0.302）。若已安装其他版本，可以安装 9.0.302 并使用 `global.json` 自动选中它。
3. **PowerShell 5.1+**（Windows 自带）执行构建脚本。
4. 首次运行测试需要 NuGet 还原 `xunit` / `Microsoft.NET.Test.Sdk` 等测试包（需要网络或本地 NuGet 缓存）。
   **发布应用本体不使用任何第三方 NuGet 包**；仅依赖 .NET SDK 内置的 WPF/运行时包。

仓库结构、种子数据和版本号都在源码内；构建过程不依赖本机 `%LOCALAPPDATA%` 的缓存。

## 一键构建（推荐）

在仓库根目录打开 PowerShell：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

脚本会依次：

1. 打印并使用由 `global.json` 固定的 SDK 9.0.302；
2. 运行 `tests\BondWeather.Core.Tests`（72 项测试）；
3. 以固定参数 `dotnet publish` 到 `dist\BondWeather.exe`；
4. 输出文件大小和 SHA-256。

如果只需要重新出 exe、跳过测试：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -SkipTests
```

> 如果系统策略禁止直接运行 `.ps1`，请保留上面的 `-ExecutionPolicy Bypass`（只对本次进程生效）。
> 发布前请关闭正在运行的 `BondWeather.exe`（包括此前用 `--screenshots` 启动的实例），否则 `dist\BondWeather.exe` 被占用会导致发布步骤报 `MSB4018`。

## 等价的逐条命令

`build.ps1` 内部执行的就是以下命令（版本、参数、输出路径不要改动）：

```powershell
dotnet test .\tests\BondWeather.Core.Tests\BondWeather.Core.Tests.csproj --nologo -v minimal

dotnet publish .\src\BondWeather.App\BondWeather.App.csproj `
  -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true `
  -p:DebugType=None -p:DebugSymbols=false `
  -p:Version=1.11.1 -p:FileVersion=1.11.1.0 `
  -o .\dist --nologo -v minimal
```

## 校验一致

构建完成后：

```powershell
Get-Item .\dist\BondWeather.exe | Select-Object Length
Get-FileHash .\dist\BondWeather.exe -Algorithm SHA256
```

应得到：

```text
Length  63236976
Hash    EF7CD34D87E959B650D2649A6711511490653A0DB7B1724780934BD0EB15F659
```

这个结果已经实测验证：在 2026-12-21 的当前源码上，删除本目录全部 `bin/obj` 后重建、以及用不含 `bin/obj/dist/artifacts` 的源码副本放到另一个完全不同的目录重建，得到相同文件大小与相同 SHA-256（字节级一致）；同版本源码运行 72 项核心测试全部通过。

> 注意：**同一目录在改过源码后直接增量重建，可能与全新构建的哈希不同**（旧 `obj` 中的中间产物被复用）。校验哈希前请先删除 `src`、`tests` 下的 `bin` 与 `obj`（或直接从干净的 Git 克隆构建）；`build.ps1` 在 git 克隆的干净目录中运行即等价于全新构建。

### 保证可复现的关键点（请勿随意修改）

- `global.json`：固定 SDK 9.0.302。
- `Directory.Build.props`：`Deterministic=true`、`ContinuousIntegrationBuild=true`。
- `Directory.Build.props`：`IncludeSourceRevisionInInformationalVersion=false`，不把本地 Git 提交号嵌入程序集；否则同一份源码在克隆仓库后构建会得到不同哈希。
- 项目文件的版本号固定为 `1.11.1` / `1.11.1.0`。
- 发布参数固定：`Release`、`win-x64`、`self-contained`、单文件、包含原生库自解压、压缩、`DebugType=None`、`DebugSymbols=false`。
- `BondWeather.Core` 中 `ChinaMoneyClient` 的期限匹配正则使用普通 `static readonly Regex`，**不使用** `[GeneratedRegex]` 源生成器（后者的生成类型名会让不同构建的二进制不一致）。
- 构建前不要手工编辑生成的 `obj`，并先删除 `src`、`tests` 下的 `bin`/`obj`；Git 克隆本身就是干净的（`bin/obj` 被 `.gitignore` 忽略）。增量重建（复用旧 `obj`）不保证与全新构建一致。

## 首次测试的 NuGet 还原

测试项目 `tests\BondWeather.Core.Tests` 使用 xUnit / Microsoft.NET.Test.Sdk / coverlet.collector，版本在 csproj 中固定。首次在新电脑运行 `dotnet test` 时 NuGet 会访问 `api.nuget.org`（或你配置的镜像）还原包。如果离线且没有缓存，可以先用 `-SkipTests` 构建出 exe；测试可稍后联网再跑。

## 可选的源码维护脚本

- `tools/refresh_seed.py`：仅开发者使用，需要 Python 3 + 网络；从中国货币网抓取最新债券基础资料并写入 `src\BondWeather.Core\Data\bond_meta_seed.json.gz`。**重新发版前如不需要更新种子数据，请不要运行它**，否则嵌入的静态资料变化会改变 exe 哈希。
- 应用内的行情、指数、红利指数（日线 / 分时 / 估值）与 10 年国债收益率在运行时联网获取，并缓存到 `%LOCALAPPDATA%\BondWeather\cache\`，不参与编译。

## 自动界面验收（可选）

```powershell
.\dist\BondWeather.exe --screenshots .\artifacts\shots
```

该开关只用于 QA：真实启动 WPF 界面、加载实时数据、截图并运行交互检查后退出（含红利板块的六只分时指数卡、卡片详情弹窗的 分时/近1月/近3月/近6月/近1年/近3年/近5年/近10年/全部 区间切换与“年化收益”、估值板块、红利温度计、刷新与 1240×820 窄屏检查）。日志写入输出目录的 `runner.log`。不传此参数时不产生任何截图或 QA 日志。由于每月晴雨、红利指数（日线、实时报价与分时）与 10 年收益率需要联网抓取公开接口，建议在联网环境下运行。

## 常见问题

- **`dotnet --version` 显示其他版本**：确认在仓库根目录运行，且已安装 9.0.302；`global.json` 不应该被改。
- **`dotnet` 找不到**：安装 .NET 9 SDK 9.0.302 并重新打开终端。
- **运行 `build.ps1` 提示禁止运行脚本**：使用上面的 `powershell -ExecutionPolicy Bypass -File .\build.ps1`。
- **发布时报 `The process cannot access the file 'dist\BondWeather.exe'`**：关闭仍在运行的 `BondWeather.exe` 后重新运行（`Get-Process BondWeather | Stop-Process`）。
- **重建出的哈希不同**：首先确认 SDK 正好是 9.0.302、`Directory.Build.props`/`global.json` 未被修改、发布参数完整；删除 `src`、`tests` 下的 `bin`/`obj` 后重新运行脚本。若仍不一致，请提交 issue 并附上 `dotnet --version` 与构建日志。
- **红利板块有卡片显示“缓存”并有黄色提示**：中证指数接口对短时间高频访问会临时返回 403（WAF 限流）。应用已把请求限制为每只指数单次请求、最多 2 并发、间隔 400ms，并在失败时自动回退到本地缓存；等待一段时间后自动刷新或点“刷新行情”即可恢复“实时快照”。
