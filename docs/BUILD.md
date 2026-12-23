# 从源码重建 BondWeather v1.18.0

本文说明如何从本仓库重新编译出与发布版**完全一致**的完整 Windows 单文件 exe。

## 目标产物

| 项目 | 值 |
| --- | --- |
| 输出文件 | `dist\BondWeather.exe` |
| 版本 | 1.18.0（FileVersion 1.18.0.0） |
| 大小 | **63,308,843 字节** |
| SHA-256 | `89841DB709CDA7C7CB33A0E9DD9275EE41F07C50656D910D1B80CAEB231D2A99` |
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
2. 运行 `tests\BondWeather.Core.Tests`（79 项测试）；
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
  -p:Version=1.18.0 -p:FileVersion=1.18.0.0 `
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
Length  63308843
Hash    EDB205921FE24327DDEEE3654CA68AC96A018E7DEA21440203EF3164EFC16245
```

这个结果已经实测验证：在 2026-12-23 的当前源码上，删除 `src`、`tests` 下全部 `bin/obj` 后连续做了**两次**干净构建（两次都先清空 `bin/obj` 与 `dist`），两次产物大小与 SHA-256 完全一致（63,308,843 字节 / `89841DB7…B231D2A99`），测试 79 项全部通过。注意：这里的两次构建都在同一路径下进行，未做“另一路径源码副本”的交叉验证；如遇哈希不符，请先确认 `obj` 已删除、SDK 为 9.0.302、`global.json` 与 `Directory.Build.props` 未被改动。

> 注意：**同一目录在改过源码后直接增量重建，可能与全新构建的哈希不同**（旧 `obj` 中的中间产物被复用）。校验哈希前请先删除 `src`、`tests` 下的 `bin` 与 `obj`（或直接从干净的 Git 克隆构建）；`build.ps1` 在 git 克隆的干净目录中运行即等价于全新构建。

### 保证可复现的关键点（请勿随意修改）

- `global.json`：固定 SDK 9.0.302。
- `Directory.Build.props`：`Deterministic=true`、`ContinuousIntegrationBuild=true`。
- `Directory.Build.props`：`IncludeSourceRevisionInInformationalVersion=false`，不把本地 Git 提交号嵌入程序集；否则同一份源码在克隆仓库后构建会得到不同哈希。
- 项目文件的版本号固定为 `1.18.0` / `1.18.0.0`。
- 发布参数固定：`Release`、`win-x64`、`self-contained`、单文件、包含原生库自解压、压缩、`DebugType=None`、`DebugSymbols=false`。
- `BondWeather.Core` 中 `ChinaMoneyClient` 的期限匹配正则使用普通 `static readonly Regex`，**不使用** `[GeneratedRegex]` 源生成器（后者的生成类型名会让不同构建的二进制不一致）。
- 构建前不要手工编辑生成的 `obj`，并先删除 `src`、`tests` 下的 `bin`/`obj`；Git 克隆本身就是干净的（`bin/obj` 被 `.gitignore` 忽略）。增量重建（复用旧 `obj`）不保证与全新构建一致。

## 首次测试的 NuGet 还原

测试项目 `tests\BondWeather.Core.Tests` 使用 xUnit / Microsoft.NET.Test.Sdk / coverlet.collector，版本在 csproj 中固定。首次在新电脑运行 `dotnet test` 时 NuGet 会访问 `api.nuget.org`（或你配置的镜像）还原包。如果离线且没有缓存，可以先用 `-SkipTests` 构建出 exe；测试可稍后联网再跑。

## 可选的源码维护脚本

- `tools/refresh_seed.py`：仅开发者使用，需要 Python 3 + 网络；从中国货币网抓取最新债券基础资料并写入 `src\BondWeather.Core\Data\bond_meta_seed.json.gz`。**重新发版前如不需要更新种子数据，请不要运行它**，否则嵌入的静态资料变化会改变 exe 哈希。
- 应用内的行情、指数、红利指数（日线 / 分时 / 估值）与 10 年国债收益率在运行时联网获取，并缓存到 `%LOCALAPPDATA%\BondWeather\cache\`，不参与编译。红利估值原始数据（PE / PB / 股息率 / ROE）来自易方达指数直通车公开文件（`cdn.efunds.com.cn`），标普红利低波50 来自数息路公开接口（`xushilu.com`），均在 `DividendSession.RefreshValuationsCoreAsync` 中抓取并写入 `dividend-valuations.json` 缓存。黄金板块的现货黄金、美元指数、WTI、COMEX 铜来自东方财富公开行情接口，美债实际利率来自美国财政部 CSV，美国 EPU 来自 PolicyUncertainty.com，中国央行黄金储备来自 IMF IFS（DBnomics 镜像）与国家外汇管理局 Excel，均在 `GoldSession` 中抓取并写入 `gold-inputs.json` 缓存。

## 自动界面验收（可选）

```powershell
.\dist\BondWeather.exe --screenshots .\artifacts\shots
```

该开关只用于 QA：真实启动 WPF 界面、加载实时数据、截图并运行交互检查后退出（含红利板块的六只分时指数卡、卡片详情弹窗的 分时/近1月/近3月/近6月/近1年/近3年/近5年/近10年/全部 区间切换、小于一年区间隐藏“年化收益”卡片、估值板块 8 列（股息率 / PE / PB / ROE / 股债利差 / 估值位置 / 年线偏离率）、点击估值行打开的“各指标百分位与历史曲线”详情弹窗（含 ROE、纵轴不显示数字、右上角 近1年 / 近3年 / 近5年 / 近10年 / 全部 历史曲线观察区间切换）、红利温度计的七项权重与六只指数各自的历史温度曲线卡片、点击指数温度卡片打开的历史温度弹窗（观察区间 近5年 / 近10年 / 全部）、债市温度计历史走势观察区间（近5年 / 近10年 / 全部）、两个温度计的自定义寒冷刻度线滑块（刻度线以下蓝色显示）、黄金板块（现货黄金分时 / 历史区间切换、六项黄金估值指标与历史曲线弹窗（近1年 / 近3年 / 近5年 / 近10年 / 全部）、金价温度计与历史温度走势（近5年 / 近10年 / 全部）、寒冷刻度线滑块）、刷新与 1240×820 窄屏检查）。日志写入输出目录的 `runner.log`。不传此参数时不产生任何截图或 QA 日志。由于每月晴雨、红利指数（日线、实时报价与分时）、红利估值（易方达指数直通车 / 数息路）与 10 年收益率需要联网抓取公开接口，建议在联网环境下运行。QA 结束时会把寒冷刻度线恢复为默认 40° 并写回本机 `settings.json`。

## 常见问题

- **`dotnet --version` 显示其他版本**：确认在仓库根目录运行，且已安装 9.0.302；`global.json` 不应该被改。
- **`dotnet` 找不到**：安装 .NET 9 SDK 9.0.302 并重新打开终端。
- **运行 `build.ps1` 提示禁止运行脚本**：使用上面的 `powershell -ExecutionPolicy Bypass -File .\build.ps1`。
- **发布时报 `The process cannot access the file 'dist\BondWeather.exe'`**：关闭仍在运行的 `BondWeather.exe` 后重新运行（`Get-Process BondWeather | Stop-Process`）。
- **重建出的哈希不同**：首先确认 SDK 正好是 9.0.302、`Directory.Build.props`/`global.json` 未被修改、发布参数完整；删除 `src`、`tests` 下的 `bin`/`obj` 后重新运行脚本。若仍不一致，请提交 issue 并附上 `dotnet --version` 与构建日志。
- **红利板块有卡片或估值格显示“缓存”/“暂无数据”**：中证指数日线/分时接口与 10 年国债接口对短时间高频访问会临时返回 403（WAF 限流），应用已把请求限制为每只指数单次请求、最多 2 并发、间隔 400ms，并在失败时自动回退到本地缓存；易方达指数直通车与数息路为公开静态文件接口，失败时同样保留上次成功缓存（`dividend-valuations.json`）。等待一段时间后自动刷新或点“刷新行情”即可恢复。标普红利低波50 与恒生港股通央企红利目前无公开 ROE，估值格显示“—”，温度计计算时直接去掉 ROE 这一项、指数权重仍按 100% 计。
