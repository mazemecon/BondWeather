# 从源码重建 投资温度计（InvestmentThermometer，原 BondWeather）v1.29.1

本文说明如何从本仓库重新编译出与发布版**完全一致**的完整 Windows 单文件 exe。

## 目标产物

| 项目 | 值 |
| --- | --- |
| 输出文件 | `dist\投资温度计.exe` |
| 版本 | 1.29.1（FileVersion 1.29.1.0） |
| 大小 | **63,437,942 字节** |
| SHA-256 | `FC282AB4650E1926D69A2B49F463530C2778BAEF8AC40F5CAADA3092F387A51E` |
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
   v1.19.0 起 `BondWeather.Core` 引用 `ExcelDataReader 3.7.0`（解析 GPR 月度 `.xls`），发布应用随单文件 exe 一并打包；除此之外只依赖 .NET SDK 内置的 WPF/运行时包，测试项目另用 xUnit 系列。

仓库结构、种子数据和版本号都在源码内；构建过程不依赖本机 `%LOCALAPPDATA%` 的缓存。

## 一键构建（推荐）

在仓库根目录打开 PowerShell：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

脚本会依次：

1. 打印并使用由 `global.json` 固定的 SDK 9.0.302；
2. 运行 `tests\BondWeather.Core.Tests`（96 项测试）；
3. 以固定参数 `dotnet publish` 到 `dist\投资温度计.exe`（文件名取自 `BondWeather.App.csproj` 的 `AssemblyName`）；
4. 输出文件大小和 SHA-256。

如果只需要重新出 exe、跳过测试：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -SkipTests
```

> 如果系统策略禁止直接运行 `.ps1`，请保留上面的 `-ExecutionPolicy Bypass`（只对本次进程生效）。
> 发布前请关闭正在运行的 `投资温度计.exe`（包括此前用 `--screenshots` 启动的实例），否则 `dist\投资温度计.exe` 被占用会导致发布步骤报 `MSB4018`。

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
  -p:Version=1.29.1 -p:FileVersion=1.29.1.0 `
  -o .\dist --nologo -v minimal
```

## 校验一致

构建完成后：

```powershell
Get-Item .\dist\投资温度计.exe | Select-Object Length
Get-FileHash .\dist\投资温度计.exe -Algorithm SHA256
```

应得到：

```text
Length  63437942
Hash    FC282AB4650E1926D69A2B49F463530C2778BAEF8AC40F5CAADA3092F387A51E
```

v1.29.1 在 `build.ps1` 下运行 96 项测试全部通过，发布产物为 **63,437,942 字节**、SHA-256 `FC282AB4650E1926D69A2B49F463530C2778BAEF8AC40F5CAADA3092F387A51E`（本轮仅将债券页标题 / 眉标改为“债券”，并同步版本号；构建前已删除 `src`、`tests` 下的 `bin/obj` 与旧 `dist\投资温度计.exe`）。v1.29.0 历史记录：运行 96 项测试全部通过，发布产物为 **63,437,959 字节**、SHA-256 `9F194338930475EC41E421234082AB459DEA03F081CD5800632ED4FFA8E654FF`（品牌更名：AssemblyName / AssemblyTitle / Product 改为“投资温度计”，窗口与提示文案同步）。v1.28.0 历史记录：发布产物为 **63,437,927 字节**、SHA-256 `809764C6FBBAD548078BDA32F58F6303D86D4C3E2035795E31EAE9EF37FD03C2`；同一源码另行发布到独立目录（`dotnet publish` 同参数、不同输出目录）的 exe 大小与哈希与之逐字节一致。v1.27.0 历史记录：删除 `src`、`tests` 下的 `bin/obj` 与旧 `dist\BondWeather.exe` 后执行了一次干净构建（`build.ps1`，`dotnet test -c Release` 93 项全部通过），产物为 **63,430,456 字节**、SHA-256 `17244B90EBAA96A2B10F73CCBC6D0F61E749C1999E19DDFCC5FFEAB9C26BF72B`；此前改码后未删 `bin/obj` 的增量构建产物大小与哈希完全相同。构建前需关闭仍在运行的 `投资温度计.exe`，否则 `dist\投资温度计.exe` 被占用会导致 `MSB4018`。更早历史记录：v1.26.0 为 63,429,490 字节 / `4D01F94F922880CFD2EA5A8E20D0F34670334000F26FE639581D70BC17C8020B`（删除 `bin/obj` 后两次干净构建一致）；v1.25.0 为 63,429,269 字节 / `82142AF4A622EA1BAC0590BA9DD0DF7E422EA5BEE2E21A0531D7E35CB3A75317`；v1.24.0 为 63,402,841 字节 / `9960006FE958E6B437BA51C53937373BA4F35D123C5398B925AB878754A0568E`；v1.23.0 为 63,403,617 字节 / `699F382CE7284B7A81A73379BC128B9F46323C59AB0A1833BB1D9EE05BAC5AC8`；v1.22.0 为 63,403,477 字节 / `971A2402432AEC64ABFE2F9C8012AA5FBA6F2378E9B95C395024F6DF05BFE87B`；v1.21.0 为 63,403,474 字节 / `0335B2D457F4A2DC7ECCA510B3F354E275F3757212EA538559B8D18BE41D29DD`；v1.20.0 在清理 `bin/obj` 后两次干净构建均为 63,403,606 字节 / `C62075B7079E8B3911671664A2975BC087EB8734016E97B6F36FB3E94CEDD018`；v1.19.0 为增量构建 63,401,277 字节 / `6B743C2F00665708B38DBE1F3E6825B255E3D9E008EE615E08BA78C918F3CBB1`（未做两次干净构建复核）；v1.18.0 删除全部 `bin/obj` 后连续两次干净构建均为 63,308,843 字节 / `89841DB709CDA7C7CB33A0E9DD9275EE41F07C50656D910D1B80CAEB231D2A99`；v1.18.0 之前的各版本亦均为两次干净构建一致。如遇哈希不符，请先确认 `obj` 已删除、SDK 为 9.0.302、`global.json` 与 `Directory.Build.props` 未被改动。

> 注意：**同一目录在改过源码后直接增量重建，可能与全新构建的哈希不同**（旧 `obj` 中的中间产物被复用）。校验哈希前请先删除 `src`、`tests` 下的 `bin` 与 `obj`（或直接从干净的 Git 克隆构建）；`build.ps1` 在 git 克隆的干净目录中运行即等价于全新构建。

### 保证可复现的关键点（请勿随意修改）

- `global.json`：固定 SDK 9.0.302。
- `Directory.Build.props`：`Deterministic=true`、`ContinuousIntegrationBuild=true`。
- `Directory.Build.props`：`IncludeSourceRevisionInInformationalVersion=false`，不把本地 Git 提交号嵌入程序集；否则同一份源码在克隆仓库后构建会得到不同哈希。
- 项目文件的版本号固定为 `1.29.1` / `1.29.1.0`（`build.ps1`、`BondWeather.App.csproj`、`MainWindow.xaml` 的侧栏版本行）。
- 发布参数固定：`Release`、`win-x64`、`self-contained`、单文件、包含原生库自解压、压缩、`DebugType=None`、`DebugSymbols=false`。
- `BondWeather.Core` 中 `ChinaMoneyClient` 的期限匹配正则使用普通 `static readonly Regex`，**不使用** `[GeneratedRegex]` 源生成器（后者的生成类型名会让不同构建的二进制不一致）。
- 构建前不要手工编辑生成的 `obj`，并先删除 `src`、`tests` 下的 `bin`/`obj`；Git 克隆本身就是干净的（`bin/obj` 被 `.gitignore` 忽略）。增量重建（复用旧 `obj`）不保证与全新构建一致。

## 首次测试的 NuGet 还原

测试项目 `tests\BondWeather.Core.Tests` 使用 xUnit / Microsoft.NET.Test.Sdk / coverlet.collector，版本在 csproj 中固定。v1.19.0 起 Core 项目新增 `ExcelDataReader 3.7.0`（解析 GPR 月度 `.xls` 工作簿），属于发布应用唯一使用的第三方 NuGet 包（其余仍为 .NET SDK 内置运行时）。首次在新电脑运行 `dotnet test` 或 `dotnet publish` 时 NuGet 会访问 `api.nuget.org`（或你配置的镜像）还原包。如果离线且没有缓存，先在有缓存的机器构建；测试可稍后联网再跑。

## 可选的源码维护脚本

- `tools/refresh_seed.py`：仅开发者使用，需要 Python 3 + 网络；从中国货币网抓取最新债券基础资料并写入 `src\BondWeather.Core\Data\bond_meta_seed.json.gz`。**重新发版前如不需要更新种子数据，请不要运行它**，否则嵌入的静态资料变化会改变 exe 哈希。
- 应用内的行情、指数、红利指数（日线 / 分时 / 估值）与 10 年国债收益率在运行时联网获取，并缓存到 `%LOCALAPPDATA%\BondWeather\cache\`，不参与编译。红利估值原始数据（PE / PB / 股息率，v1.24.0 起不再抓取 ROE）来自易方达指数直通车公开文件（`cdn.efunds.com.cn`），标普红利低波50 来自数息路公开接口（`xushilu.com`），均在 `DividendSession.RefreshValuationsCoreAsync` 中抓取并写入 `dividend-valuations.json` 缓存。黄金板块（v1.22.0）：现货黄金 XAU 与沪金主连 AU0 的日线 / 分时、WTI 原油、COMEX 铜 HG 来自新浪财经公开期货行情接口（东方财富 `122.XAU` / `113.aum` / `102.CL00Y` / `101.HG00Y` 为回退；新浪 HG 报价为美分/磅，代码内 ÷100 换算为美元/磅），美债实际利率来自美国财政部按年 CSV，美元指数来自美联储 H.10 `FRB_h10_xml.zip`（名义广义美元指数），全球央行净购金来自世界黄金协会 WGC Supply & Demand，GPR 来自 Caldara & Iacoviello 月度 `.xls`，美国 CPI 来自 IMF SDMX API，全球金矿季度平均 AISC 来自 WGC / Metals Focus 序列（经 t-goldream.com 转发的 `cost-aisc` 系列 + 页面最新季度绝对值，2012Q1 起 58 季；WGC 官方 Goldhub 图表接口需登录），黄金 ETF 资金流来自 SPDR Gold Shares 历史持仓 `.xlsx`，CFTC 投机净多头来自 Tradingster 整理的 CFTC COT，均在 `GoldSession` 中抓取并写入 `gold-inputs.json` 缓存。成长板块（v1.27.0 指数标的为四只：中证A500 000510、创业板指 399006、科创50 000688、恒生互联网 HSIII；v1.28.0 起为十项估值模型）：PE / PB / PS / 股息率 / 市现率取自易方达指数直通车公开文件（`index_valuation_percentile_{code}.json` 的 `pETtm / pBLf / pSTtm / pCFTtm` 与 `index_dividend_ratio_{code}.json`，`cdn.efunds.com.cn`，四只均有覆盖；HSIII 以大写请求，估值行日期为 `yyyy-MM-dd`，PB / 股息率 2,795 行、PE 2,715 行，2015-08-17 起）；ROE 与净利润同比增速取自 `index_financial_indicator_{code}.json`（字段 `rOE` / `netProfitYoy`，仅 000510 / 399006 / 000688 有，HSIII 返回 404），用于 ROE 与 PEG；成长比值基准中证红利 000922 的日线取自腾讯公开 K 线 `sh000922`（`web.ifzq.gtimg.cn`，实测 1,697 根、2019-12-25 至 2026-12-24，写入 `growth-benchmark-000922.json` 缓存），日线中 000510 / 000688 取自中证指数有限公司官方行情接口，399006（`sz399006`）取自腾讯公开 K 线接口（`web.ifzq.gtimg.cn`，按 7 年分块、单次最多 2000 根，回溯至 2012-01-01），恒生互联网（`HKHSIII`）取自雪球公开 K 线接口（`stock.xueqiu.com/v5/stock/chart/kline.json`，`DividendQuoteClient.GetDailyHistoryAsync` 复用雪球会话，每页 1,000 根按 `begin` 向前翻页，实测 2,124 根、2018-05-11 至 2026-12-24），分时与实时报价取自雪球公开行情（`SH000510 / SZ399006 / SH000688 / HKHSIII`），10 年期国债收益率取本机 `ten-year-yield.json`；均在 `GrowthSession` 中抓取并写入 `growth-{indexId}.json` 与 `growth-valuations.json` 缓存（加载估值缓存时仅保留当前目录中的指数，旧目录条目被忽略），不污染红利缓存。恒生互联网为港股指数（币种 HKD，16:00 收盘）。

## 自动界面验收（可选）

```powershell
.\dist\投资温度计.exe --screenshots .\artifacts\shots
```

该开关只用于 QA：真实启动 WPF 界面、加载实时数据、截图并运行交互检查后退出（含红利板块的六只分时指数卡、卡片详情弹窗的 分时/近1月/近3月/近6月/近1年/近3年/近5年/近10年/全部 区间切换、小于一年区间隐藏“年化收益”卡片、**红利估值（v1.23.0 黄金同款，一次一个指数；v1.24.0 权重再平衡并删除 ROE）**：右上角 6 个“切换估值指数” chips、6 张按权重降序排列的指标卡（股息率 25% / PE 25% / 股债利差 20% / PB 20% / 估值位置 5% / 年线偏离率 5%，六只指数均为 6/6 项可用）、点击指标卡打开黄金同款详情弹窗（固定近 10 年窗口最低 / 中位 / 最高 / 样本，观察区间 近1年 / 近3年 / 近5年 / 近10年 / 全部 只切换 `ChartKind.Metric` 曲线；含股债利差弹窗与“ROE 已移除不可打开”检查 `removed-roe`）、**红利温度计（v1.23.0 黄金同款）**：右上角 7 个 chips 在「综合」与六只单指数间切换（综合历史由 `BuildCompositeHistory` 逐日复合，默认近10年）、结论横幅、仪表盘、分项组件列表、历史温度走势观察区间（近5年 / 近10年 / 全部）与寒冷刻度线滑块（刻度线以下蓝色显示）、债市温度计历史走势观察区间（近5年 / 近10年 / 全部）与寒冷刻度线滑块、黄金板块（金价走势“金价市场” chips 在现货黄金 XAU/USD 与沪金主连 AU0 之间切换及各自分时 / 历史区间、三层十一项黄金估值指标（权重合计 100% 并按权重从高到低排列：金价 / 开采成本 AISC 30%、美元指数 15%、实际利率 10%、金油比 / 金铜比 / 长期趋势偏离度各 10%、实际价格分位 5%、GPR 3%、CFTC 3%、全球央行净购金 2%、ETF 2%，含央行净购金与 GPR 反向计分）与历史曲线弹窗（含 AISC 与央行净购金示例，近1年 / 近3年 / 近5年 / 近10年 / 全部）、金价温度计与历史温度走势（近5年 / 近10年 / 全部）、寒冷刻度线滑块）、成长板块（v1.25.0 新增；v1.28.0 十项估值模型）：成长页四只指数分时卡（2 列 × 2 行）、成长估值一次一个指数（默认中证A500 000510，十张指标卡按权重降序：历史点位 15% / 成长比值 15% / PB 10% / PE 10% / PS 10% / ROE 10% / 股权风险溢价 10% / PEG 10% / 股息率 5% / 自由现金流 5%）、右上角 4 个“切换估值指数” chips 切换科创50 000688（10/10 项可用）后切回 000510、点击第一张可用指标卡打开详情弹窗（中证A500 历史点位，近10年窗口 2,426 交易日与观察区间只切换曲线）、成长温度计 5 个 chips（「综合」27.9° 与四只单指数分项，综合按可用权重加权 26.3/26.3/26.3/21.1%）切到单指数恒生互联网 HSIII 8.4°（8/10 项，缺 ROE / PEG）后切回综合、历史温度走势与寒冷刻度滑块、刷新与 1240×820 窄屏检查）。日志写入输出目录的 `runner.log`（v1.29.0 输出 87 张 PNG + `runner.log` 273 行 + `qa-drawdown.csv`，其中成长板块截图 5 张 `13-growth-{cards,valuation,valuation-detail,temperature,temperature-history}.png`；v1.28.0 为 412 行）。不传此参数时不产生任何截图或 QA 日志。由于每月晴雨、红利指数（日线、实时报价与分时）、红利估值（易方达指数直通车 / 数息路）与 10 年收益率需要联网抓取公开接口，建议在联网环境下运行；黄金板块需要访问新浪财经、美联储、美国财政部、WGC、GPR、IMF、SPDR、Tradingster 与 t-goldream.com（AISC 转发）等公开数据源；成长板块需要访问易方达指数直通车（`cdn.efunds.com.cn`，估值文件与财务指标文件）、中证指数有限公司（`www.csindex.com.cn`）、腾讯公开 K 线（`web.ifzq.gtimg.cn`，含中证红利 000922 基准日线 `sh000922`）与雪球行情（`stock.xueqiu.com`，含恒生互联网日线）。QA 结束时会把寒冷刻度线恢复为默认 40° 并写回本机 `settings.json`。

## 常见问题

- **`dotnet --version` 显示其他版本**：确认在仓库根目录运行，且已安装 9.0.302；`global.json` 不应该被改。
- **`dotnet` 找不到**：安装 .NET 9 SDK 9.0.302 并重新打开终端。
- **运行 `build.ps1` 提示禁止运行脚本**：使用上面的 `powershell -ExecutionPolicy Bypass -File .\build.ps1`。
- **发布时报 `The process cannot access the file 'dist\投资温度计.exe'`**：关闭仍在运行的 `投资温度计` 后重新运行（`Get-Process 投资温度计 | Stop-Process`；也可在任务管理器结束该进程）。
- **重建出的哈希不同**：首先确认 SDK 正好是 9.0.302、`Directory.Build.props`/`global.json` 未被修改、发布参数完整；删除 `src`、`tests` 下的 `bin`/`obj` 后重新运行脚本。若仍不一致，请提交 issue 并附上 `dotnet --version` 与构建日志。
- **红利板块有卡片、估值指标卡或温度计分项显示“缓存”/“暂无数据”**：中证指数日线/分时接口与 10 年国债接口对短时间高频访问会临时返回 403（WAF 限流），应用已把请求限制为每只指数单次请求、最多 2 并发、间隔 400ms，并在失败时自动回退到本地缓存；易方达指数直通车与数息路为公开静态文件接口，失败时同样保留上次成功缓存（`dividend-valuations.json`）。等待一段时间后自动刷新或点“刷新行情”即可恢复。v1.24.0 起红利估值已删除 ROE 指标：估值源为易方达指数直通车与数息路的 PE / PB / 股息率三条序列，六只指数均为 6 项指标、权重 25 / 25 / 20 / 20 / 5 / 5 全部可用（股息率 25%、PE 25%、股债利差 20%、PB 20%、估值位置 5%、年线偏离率 5%）；点击 ROE 键不会再打开详情弹窗（`removed-roe open=False; detail=null`）。
- **成长板块显示“缓存”或“暂无数据”**：成长板块自 v1.28.0 起为十项估值模型（历史点位 15%、成长比值 15%、PB 10%、PE 10%、PS 10%、ROE 10%、股权风险溢价 10%、PEG 10%、股息率 5%、自由现金流 5%，按权重降序排列；综合温度为四只按可用权重加权，中证A500 / 创业板指 / 科创50 各 26.3%、恒生互联网 21.1%）。PE / PB / PS / 股息率 / 市现率失败时保留 `growth-valuations.json` 缓存，财务指标（ROE / 净利润增速）失败时保留上次缓存序列，日线与中证红利基准（`growth-benchmark-000922.json`）失败时保留 `growth-{indexId}.json` 缓存（加载估值缓存时只保留当前目录中的指数）；000510 / 000688 日线来自中证官方接口，399006（`sz399006`）与中证红利 000922（`sh000922`）日线来自腾讯公开 K 线，恒生互联网（`HKHSIII`）日线来自雪球公开 K 线（每页 1,000 根翻页取全量）；雪球代码 `SH000510 / SZ399006 / SH000688 / HKHSIII`；恒生互联网为港股指数（HKD，16:00 收盘），其报价时间与红利页 HSSCSOY 同口径；10 年期国债收益率取本机 `ten-year-yield.json`（缺失时 ERP 缺失并按其余可用项归一化）。恒生互联网无财务指标文件，ROE 与 PEG 缺失（8/10 项可用，按 80 权重归一化）；PEG 仅在最近报告期净利润同比增速 > 0 时计入。待后续用户给出进一步调整时，只需修改 `GrowthValuationAnalytics` 与 `GrowthIndexCatalog`。
