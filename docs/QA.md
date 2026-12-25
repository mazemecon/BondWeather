# 验收记录 · 投资温度计（InvestmentThermometer，原 BondWeather）v1.29.1

验收时间：2026-12-25（北京时间 13:10–13:13）
验收构建：`dist\投资温度计.exe`，63,437,942 字节
SHA-256：`FC282AB4650E1926D69A2B49F463530C2778BAEF8AC40F5CAADA3092F387A51E`
环境：Windows x64，.NET 9 SDK 9.0.302；WPF Release 自包含单文件发布。

## v1.29.1 本轮需求验收（债券页标题“债市晴雨表” → “债券”）

本轮用户原话：「债市晴雨表改成债券」

| 本次指令 | 实现与验证 |
| --- | --- |
| 1. 页面标题 | `src/BondWeather.App/ViewModels/MarketViewModel.cs`：`Title` 由 `债市晴雨表` 改为 `债券`；上方英文眉标 `Eyebrow` 由 `MARKET WEATHER  ·  实时` 改为 `BOND  ·  债券`，与红利 `DIVIDEND  ·  红利`、黄金 `GOLD  ·  黄金`、成长 `GROWTH  ·  成长` 的“英文眉标 · 板块名 + 中文标题”格式统一。 |
| 2. 界面核对 | `docs/screenshots/01-market.png`（本轮 QA 重新生成）：债券页左上显示眉标 `BOND  ·  债券` 与大标题 `债券`，侧栏导航仍为“债券 / 晴雨 · 指数 · 收蛋 · 回撤 · 估值”；页面内“月度晴雨”“今日收蛋预估”“债券估值”等功能名称与业务逻辑不变。 |
| 3. 不改动项 | 侧栏导航文案、页面内功能区块、数据源、算法、权重、缓存目录（`%LOCALAPPDATA%\BondWeather\`）、代码命名空间 / 项目名均未改；`MarketViewModel` 仅改 2 个字符串常量。 |
| 4. 版本与构建 | `BondWeather.App.csproj` Version 1.29.1 / FileVersion 1.29.1.0；`build.ps1` `$version = '1.29.1'`；`MainWindow.xaml` 侧栏版本行 `v1.29.1  债券 · 红利 · 黄金 · 成长  ·  仅供研究参考`。删除 `src`、`tests` 下 `bin/obj` 与旧 `dist\投资温度计.exe` 后运行 `build.ps1`：`dist\投资温度计.exe` **63,437,942 字节**，SHA-256 `FC282AB4650E1926D69A2B49F463530C2778BAEF8AC40F5CAADA3092F387A51E`。 |
| 5. 测试 | `dotnet test -c Release` **96 通过 / 0 失败 / 0 跳过**（本轮仅文案与版本号改动，无新增用例）。 |
| 6. 自动界面验收 | `dist\投资温度计.exe --screenshots <输出目录>` 退出码 0；输出 87 张 PNG + `runner.log`（271 行）+ `qa-drawdown.csv` 共 89 文件；`docs/screenshots` 中 87 张 PNG、`docs/qa/runner.log`（首行输出路径改写为 `../artifacts/qa_v1291`）与 `docs/qa/qa-drawdown.csv` 已同步为本轮输出。 |
| 7. 文档 | `README.md`（当前版本 v1.29.1、新增 v1.29.1 更新要点、v1.29.0 标为历史版本记录、功能表债券行与验收记录同步、构建大小 / SHA-256）、`docs/BUILD.md`（v1.29.1 产物名 / 大小 / SHA-256 / 版本号与命令）、`docs/QA.md`（本节）、`dist\使用说明.txt`（版本与页面名）。 |

### 自动界面验收读数（v1.29.1，2026-12-25 13:10–13:13 北京时间盘中）

- **债券（本轮改动页）**：`01-market.png` 顶部眉标 `BOND  ·  债券`、大标题 `债券`、侧栏底部 `v1.29.1`；债市温度计 `score=83.3; zone='过热 · 高估'; verdict='债市过热 · 估值高估'; components=4; historyPoints=2500`（10 年期国债收益率 1.537% / 近5年分位 1% / 热度 99 / 贡献 29.7°）；股债性价比 `spread='6.11%'`（近10年分位 85%）；`visibleBlocks=307; coverageRemoved=True; marketSubtitleRemoved=True`；顶部三张官方指数卡与天气卡、月度晴雨弹窗打开正常。
- **红利**：六只卡 `withData=6/6; live=5/6; intradayCharts=5/6; error=''`；估值默认中证红利低波 H30269 `74.9° · 偏热 · 高估（6/6 项指标可用）`（估值数据截至 2026-12-24）；红利温度计综合 `80.2° · 过热 · 极度高估`（历史 2,789 点），单指数 H30269 `74.9°`（历史 2,429 点）；刷新后 `notice='有 4 只红利指数未更新成功，已保留最近一次可用数据。'`（外部数据源波动，非本轮改动）。
- **黄金**：现货黄金 3,636.76 美元/盎司（分时 1,185 点）；估值 `11/11` 项可用；金价温度计 `51.2° · 中性`（历史 2,335 点，区间最高 83.9° / 最低 20.9°）。
- **成长**：四只卡 `withData=4/4; live=3/4; intradayCharts=4/4; error=''`；成长温度计综合 `27.7° · 偏冷 · 低估`（历史 2,546 点）；单指数恒生互联网 HSIII `8.6° · 冰点 · 极度低估`（8 分项 / 历史 2,460 点）；`notice='有 2 只成长指数未更新成功，已保留最近一次可用数据。'`（外部数据源波动，非本轮改动）。

---

# 历史验收记录 · 投资温度计（InvestmentThermometer，原 BondWeather）v1.29.0

验收时间：2026-12-25（北京时间 12:08–12:11）
验收构建：`dist\投资温度计.exe`，63,437,959 字节
SHA-256：`9F194338930475EC41E421234082AB459DEA03F081CD5800632ED4FFA8E654FF`
环境：Windows x64，.NET 9 SDK 9.0.302；WPF Release 自包含单文件发布。

## v1.29.0 本轮需求验收（软件更名为「投资温度计」）

本轮用户原话：「帮我把这个软件的名字改为投资温度计」

| 本次指令 | 实现与验证 |
| --- | --- |
| 1. 品牌可见名称 | `MainWindow.xaml` 窗口 `Title` 改为 `投资温度计`；侧栏品牌区 Logo 字 `债` → `投`、标题 `债市晴雨` → `投资温度计`、英文副标 `BOND WEATHER` → `INVESTMENT THERMOMETER`（8px，1240×820 窄屏下完整不截断，见 `01-market.png`、`09-narrow-1.png`）；`App.xaml.cs` 启动失败与未处理异常 `MessageBox` 标题改为 `投资温度计`；HTTP User-Agent 改为 `InvestmentThermometer/1.0 (desktop research tool)`。 |
| 2. 程序集与产物文件名 | `BondWeather.App.csproj`：`AssemblyName` → `投资温度计`、`AssemblyTitle` → `投资温度计`、`Product` → `投资温度计`；`Version` 1.29.0、`FileVersion` 1.29.0.0；`build.ps1` 的 `$version` 1.29.0，产物检查由固定 `dist\BondWeather.exe` 改为在 `dist\*.exe` 中取最新生成文件（脚本保持纯 ASCII，避免 PowerShell 5.1 无 BOM 中文脚本解析问题）。`.gitignore` 的 `dist/BondWeather.exe` 改为 `dist/*.exe`。 |
| 3. 兼容与不改动项 | 代码命名空间 / 解决方案 / 项目目录仍为 `BondWeather.*`；本机数据目录仍为 `%LOCALAPPDATA%\BondWeather\`（旧缓存、`settings.json` 与各寒冷刻度线原样沿用）；债券板块“债市晴雨表”作为页面 / 功能名称保留（`MarketViewModel.Title` 未改）；本轮无业务逻辑、算法、权重、数据源改动。 |
| 4. 版本与界面 | 侧栏版本行 `v1.29.0  债券 · 红利 · 黄金 · 成长  ·  仅供研究参考`；`build.ps1`、`BondWeather.App.csproj`、`MainWindow.xaml` 三处版本一致。 |
| 5. 文档 | `README.md`（标题改为“投资温度计 · InvestmentThermometer（原名：债市晴雨 · BondWeather）”、简介改为多资产估值温度计工具、当前版本 v1.29.0、新增 v1.29.0 更新要点、v1.28.0 标为历史版本记录、快速开始 / 构建 / 目录结构中的 exe 名改为 `投资温度计.exe`）、`docs/BUILD.md`（v1.29.0 产物名、大小、SHA-256、版本号、命令与 FAQ）、`docs/QA.md`（本节）、`dist\使用说明.txt` 标题与启动行同步更名。 |
| 6. 测试 | `dotnet test -c Release` **96 通过 / 0 失败 / 0 跳过**（本轮仅更名与元数据，无新增用例）。 |
| 7. 构建 | 先删除 `src`、`tests` 下 `bin/obj` 与旧 `dist\BondWeather.exe`，运行 `build.ps1`：`dist\投资温度计.exe` **63,437,959 字节**，SHA-256 `9F194338930475EC41E421234082AB459DEA03F081CD5800632ED4FFA8E654FF`。 |
| 8. 自动界面验收 | `dist\投资温度计.exe --screenshots <输出目录>` 退出码 0；输出 87 张 PNG + `runner.log`（273 行）+ `qa-drawdown.csv` 共 89 文件；`docs/screenshots` 中 87 张 PNG、`docs/qa/runner.log`（首行输出路径改写为 `../artifacts/qa_v1290`）与 `docs/qa/qa-drawdown.csv` 已同步为本轮输出（`docs/screenshots` 共 98 张，另 11 张历史图未重出）。 |

### 自动界面验收读数（v1.29.0，2026-12-25 12:08–12:11 北京时间盘中）

- **债券**：债市温度计 `score=83.3°`、`zone='过热 · 高估'`、`components=4`、历史 2,500 点；股债性价比 `spread=6.11%`（近10年分位 85%）；月度晴雨 2026年12月 / 上月切换 `error=False`。
- **红利**：六只卡 `withData=6/6`、`live=5/6`、`intradayCharts=5/6`、`error=''`；估值数据截至 2026-12-24，默认中证红利低波（H30269）`74.9° · 偏热 · 高估（6/6）`；红利温度计综合 `80.2° · 过热 · 极度高估`（历史 2,789 点），窄屏读数一致。`notice='有 4 只红利指数未更新成功，已保留最近一次可用数据。'`（外部行情源波动，非本轮改动）。
- **黄金**：现货黄金 3,636.76 美元/盎司（+0.35%），分时 1,185 点；估值 11/11 项；金价温度计 `51.2°`、历史 2,335 点。
- **成长**：四只卡 `withData=4/4`、`live=3/4`、`intradayCharts=4/4`、`error=''`；分时卡 中证A500 4699.43、创业板指 2204.08、科创50 1230.92、恒生互联网 1800.02。估值默认 000510 中证A500 `36.5° · 偏冷 · 低估（10/10）`、科创50 000688 `44.9° · 中性（10/10）`；成长温度计综合 `27.7° · 偏冷 · 低估`（历史 2,546 点，四只 36.5 / 17.1 / 44.9 / 8.6°），单指数恒生互联网 HSIII `8.6° · 冰点 · 极度低估`（8/10 项）。`notice='有 2 只成长指数未更新成功，已保留最近一次可用数据。'`（外部行情源波动，非本轮改动）；窄屏 1240×820 检查通过。
- **更名核对**：`01-market.png`、`09-narrow-1.png` 可见侧栏“投 / 投资温度计 / INVESTMENT THERMOMETER”与底部 `v1.29.0`；截图目录 87 张 PNG 均由新 exe 重新渲染。

---

# 历史验收记录 · BondWeather v1.28.0

验收时间：2026-12-24（北京时间 23:13–23:18，盘后）
验收构建：`dist\BondWeather.exe`，63,437,927 字节
SHA-256：`809764C6FBBAD548078BDA32F58F6303D86D4C3E2035795E31EAE9EF37FD03C2`
环境：Windows x64，.NET 9 SDK 9.0.302；WPF Release 自包含单文件发布。

## v1.28.0 本轮需求验收（成长板块十项估值模型并按权重降序排列）

本轮用户原话：「我们继续完善这个项目：1.成长板块中：PB占10%，PE占10%，PS占10%，ROE占10%，股权风险溢价（ERP）占10%，股息率5%，自由现金流5%，历史点位15%，成长比值（中证红利和指数的比值）15%，PEG占10%，并按权重比例排序」

| 本次指令 | 实现与验证 |
| --- | --- |
| 1. 十项指标与权重（合计 100%） | `GrowthValuationAnalytics` 重写为独立成长引擎，权重常量：历史点位 15、成长比值 15、PB 10、PE 10、PS 10、ROE 10、股权风险溢价（ERP）10、PEG 10、股息率 5、自由现金流 5（`WeightSum = 100`）。`ComponentCatalog` 按权重严格降序：`historical_level, growth_ratio, pb, pe, ps, roe, erp, peg, dividend_yield, fcf`，测试 `Growth_valuation_model_uses_the_ten_indicator_weights_and_catalog_order` 断言 10 项顺序与权重值、总和 100 且严格递减。 |
| 2. 按权重比例排序 | 估值指标卡与温度计分项均由 `ComponentCatalog` 顺序驱动：3 列网格从左到右、从上到下依次为 历史点位 15% → 成长比值 15% → PB 10% → PE 10% → PS 10% → ROE 10% → 股权风险溢价 10% → PEG 10% → 股息率 5% → 自由现金流 5%（QA 日志 `cardKeys` 与截图 `13-growth-valuation.png` 已核对）；温度计单指数 10 个分项同序（`13-growth-temperature.png`）。 |
| 3. 指标口径 | **历史点位** = 指数收盘点位近 10 年滚动分位（正向，越高越热）；**成长比值** = 中证红利（000922）收盘 ÷ 该指数收盘，比值越高说明成长相对红利越贵（反向，热度 = 100 − 分位）；**PB / PE / PS** = 易方达指数直通车 `pBLf / pETtm / pSTtm` 历史分位（正向）；**ROE** = 财务指标 `rOE` 最新报告期值在历史报告期中的分位（反向，盈利越强温度越低）；**股权风险溢价 ERP** = 100 / PE − 逐日对齐的 10 年期国债收益率（反向，ERP 越高股票越便宜、温度越低）；**PEG** = PE(TTM) ÷ 最近报告期净利润同比增速（%，仅增速 > 0 计入，时点对齐；正向）；**股息率** = 易方达 `index_dividend_ratio`（反向）；**自由现金流** = 100 / 市现率 TTM（`pCFTtm` 倒数，现金流收益率口径，反向）。 |
| 4. 数据接入 | `EfIndexValuationClient`：估值文件一次解析 PE / PB / PS / 市现率（新增 `ParseValuationSeries`，保留 `ParseValuationPercentile` 兼容）；新增 `GetFinancialSeriesAsync` / `ParseFinancialIndicator` 解析 `index_financial_indicator_{code}.json` 的 `rOE` 与 `netProfitYoy`（四只中 000510 / 399006 / 000688 有，HSIII 404 → ROE / PEG 缺失自动剔除并归一化）。`GrowthIndexCatalog.DividendBenchmark` 新增中证红利 000922（`Tencent` / `sh000922`，来源“中证指数有限公司 · 经腾讯行情”）；`GrowthSession` 并行刷新基准日线并缓存 `growth-benchmark-000922.json`（1,697 根，2019-12-25 至 2026-12-24）；估值缓存同时持久化 PS / 市现率 / ROE / 净利润增速；`CacheService` 新增基准缓存读写。 |
| 5. 数据源探测 | 易方达估值文件自带 `pSTtm`、`pCFTtm`（四只全覆盖）；`index_financial_indicator_{000510,399006,000688}.json` 返回 `rOE` 与 `netProfitYoy` 时间序列，`HSIII` 返回 404；中证指数接口 `csindex-home/perf/index-perf` 对 000922 长区间返回 403（WAF），腾讯公开 K 线 `web.ifzq.gtimg.cn` 的 `sh000922` 实测可取 1,697 根日线，故成长比值基准走腾讯 K 线。 |
| 6. 温度合成 | 单指数温度 = 可用十项指标 `Σ(热度 × 权重) ÷ 可用权重`，可用权重不足 40 不出温度；缺失项剔除后按其余可用权重归一化。综合温度 = 各指数温度按可用权重加权平均（各指数 `AvailableWeight`：中证A500 / 创业板指 / 科创50 均 100，恒生互联网 80，故各 26.3% / 26.3% / 26.3% / 21.1%）。历史温度逐日滚动重算（新 10 序列 + `RollingWindowStats`），综合历史由 `BuildCompositeHistory` 逐日复合。 |
| 7. 界面、文案与版本 | `GrowthViewModel` 的 `IndicatorCatalog` 重写为 10 个 `IndicatorMeta`（英文键、中文名、方向、计分方式、口径、权重、单位、Hint）；来源按指标显示（历史点位 → 指数来源；成长比值 → `指数来源 · 中证红利经腾讯行情`；ROE / PEG → 易方达指数直通车（财务指标）；其余 → 易方达指数直通车）；估值区块标题“系统估值 · 十项指标加权”，温度计说明与页脚口径全部改为十项权重；`GrowthView.xaml` 同步；`MainWindow.xaml` 侧栏版本行 **v1.28.0**；`build.ps1` / `BondWeather.App.csproj` 版本 **1.28.0 / 1.28.0.0**。 |
| 8. 测试 | `dotnet test -c Release` **96 通过 / 0 失败 / 0 跳过**：删除旧六项门面测试，新增 `Growth_valuation_model_uses_the_ten_indicator_weights_and_catalog_order`、`Growth_valuation_metrics_compute_all_ten_indicators_and_temperature`（手算十项与总分 83.0）、`Growth_temperature_renormalises_missing_indicators_and_requires_weight_threshold`（缺 ROE / PEG 可用权重 80、温度 91.25；仅价格 + 基准 30 < 40；无基准剩 15）、`Growth_composite_temperature_weights_each_index_by_available_weight`；`EfIndex_parsers_read_pe_pb_and_dividend_yield_series` 扩展 PS / 市现率 / 财务指标断言；`Growth_catalog_lists_four_growth_indices_and_routes_data_sources` 增加 `DividendBenchmark` 断言。 |
| 9. 文档 | `README.md`（顶部简介 / 当前版本 / v1.28.0 更新要点、功能表成长行、第 10 节、测试与 QA 记录、构建段落、版本沿革、数据边界）、`docs/BUILD.md`、`docs/QA.md` 已更新；`docs/screenshots`、`docs/qa/runner.log`、`docs/qa/qa-drawdown.csv` 已替换为本轮 QA 输出。 |

**成长十项指标模型（v1.28.0，权重合计 100%，界面按权重降序）**

| 顺序 | 指标（键） | 方向 | 权重 | 热度换算 | 数据来源 |
| --- | --- | --- | --- | --- | --- |
| 1 | 历史点位（`historical_level`） | 越高越热 | 15% | 指数收盘点位的近 10 年分位 | 指数日线（中证官方 / 腾讯 / 雪球） |
| 2 | 成长比值（`growth_ratio`） | 越高越冷 | 15% | 100 − 比值（中证红利 000922 ÷ 指数）分位 | 000922 腾讯 K 线 + 指数日线 |
| 3 | PB（`pb`） | 越高越热 | 10% | PB 分位 | 易方达指数直通车 `pBLf` |
| 4 | PE（`pe`） | 越高越热 | 10% | PE(TTM) 分位 | 易方达指数直通车 `pETtm` |
| 5 | PS（`ps`） | 越高越热 | 10% | PS(TTM) 分位 | 易方达指数直通车 `pSTtm` |
| 6 | ROE（`roe`） | 越高越冷 | 10% | 100 − ROE 报告期分位 | 易方达财务指标 `rOE`（HSIII 无） |
| 7 | 股权风险溢价（`erp`） | 越高越冷 | 10% | 100 − ERP 分位（ERP = 100/PE − 10Y 国债） | 易方达 PE + 本机 `ten-year-yield.json` |
| 8 | PEG（`peg`） | 越高越热 | 10% | PEG 分位（PE(TTM) ÷ 净利润同比增速，仅增速 > 0） | 易方达 PE + 财务指标 `netProfitYoy`（HSIII 无） |
| 9 | 股息率（`dividend_yield`） | 越高越冷 | 5% | 100 − 股息率分位 | 易方达 `index_dividend_ratio` |
| 10 | 自由现金流（`fcf`） | 越高越冷 | 5% | 100 − 现金流收益率（100 ÷ 市现率 TTM）分位 | 易方达指数直通车 `pCFTtm` |
| 合计 | — | — | **100%** | — | — |

### 实现要点（v1.28.0）

- **Core**：`Models/DividendValuationModels.cs` 扩展 `DividendSeriesBundle` / `DividendValuationRaw`（`PsSeries`、`CashFlowSeries`、`RoeSeries`、`NetProfitGrowthSeries`）；`Analytics/DividendValuationAnalytics.cs` 将 `NormalizeSeries` / `WindowSnapshot` / `RollingWindowStats` / `ComputeStats` / `YieldAsOf` / `MaxDate` 改为 internal 供成长复用（红利逻辑未动），`DividendValuationMetrics` 新增 `PsStats / RoeStats / ErpStats / FcfStats / HistoricalLevelStats / GrowthRatioStats / PegStats`；`Models/GrowthModels.cs` 新增 `DividendBenchmark`、`GrowthFinancialPoint` / `GrowthFinancialSeries`；`Data/EfIndexValuationClient.cs` 新增 `ParseValuationSeries`、`GetFinancialSeriesAsync`、`ParseFinancialIndicator`；`Analytics/GrowthValuationAnalytics.cs` 完全重写（独立成长引擎：十项序列构建、滚动历史、阈值 40、综合加权、`ZoneKeyFor` / `ZoneLabelFor` / `WindowLabel`）。
- **App**：`Services/GrowthSession.cs` 新增基准序列加载与刷新、估值 / 财务并行取数与 `Include(fresh, cached)` 回退、`ValuationDate` 取五条日度序列最大日期；`Services/CacheService.cs` 新增 `LoadGrowthBenchmarkSeries` / `SaveGrowthBenchmarkSeries`（`growth-benchmark-000922.json`）；`ViewModels/GrowthViewModel.cs` 十项 `IndicatorCatalog`、按指标来源文案 `SourceNameFor`、格式化规则（股息率 / ERP / 自由现金流 / ROE 两位百分数、历史点位千分位两位小数、成长比值三位小数）；`Views/GrowthView.xaml` 文案；`ScreenshotRunner.cs` 成长 QA 注释同步。
- **测试**：`tests/BondWeather.Core.Tests/CoreTests.cs` 新增 `SampleGrowthInputs()` 与 4 项成长模型测试，扩展 EfIndex 解析与目录测试。
- **版本**：`build.ps1`、`src/BondWeather.App/BondWeather.App.csproj` 1.28.0 / 1.28.0.0，`MainWindow.xaml` 侧栏 `v1.28.0  债券 · 红利 · 黄金 · 成长`。

### 测试（v1.28.0）

`dotnet test -c Release`：**96 通过 / 0 失败 / 0 跳过**（v1.27.0 为 93 项）。
- `Growth_valuation_model_uses_the_ten_indicator_weights_and_catalog_order`：`ComponentCatalog` 10 项且顺序为 `historical_level, growth_ratio, pb, pe, ps, roe, erp, peg, dividend_yield, fcf`，权重 15/15/10/10/10/10/10/10/5/5，合计 100，严格递减。
- `Growth_valuation_metrics_compute_all_ten_indicators_and_temperature`：十项分量、热度、权重与总分均与手算一致（综合温度 83.0）。
- `Growth_temperature_renormalises_missing_indicators_and_requires_weight_threshold`：缺 ROE / PEG 时可用权重 80、归一化后温度 91.25；仅价格 + 基准可用权重 30 < 40 无温度；缺基准仅剩 15 无温度。
- `Growth_composite_temperature_weights_each_index_by_available_weight`：多指数综合温度按各指数可用权重加权。
- `EfIndex_parsers_read_pe_pb_and_dividend_yield_series`：扩展断言 PS / 市现率 / `ParseFinancialIndicator`（ROE 2 条、净利润增速 3 条含负值、坏 JSON 为空）。
- `Growth_catalog_lists_four_growth_indices_and_routes_data_sources`：增加 `DividendBenchmark`（000922 / `Tencent` / `sh000922`）断言。

### 最终构建验收（v1.28.0）

| 项 | 结果 |
| --- | --- |
| 构建 | `build.ps1`：96 项测试全过；`dist\BondWeather.exe` **63,437,927 字节**、SHA-256 `809764C6FBBAD548078BDA32F58F6303D86D4C3E2035795E31EAE9EF37FD03C2`；与另行发布到 `staging\BondWeather.exe` 的产物（同大小、同 SHA-256）逐字节一致，两次独立发布结果一致。构建前本机已无占用 `dist\BondWeather.exe` 的进程。 |
| 自动界面验收 | 以与 dist 逐字节一致的 exe 执行 `--screenshots ../artifacts/qa_v1280_c`（工作目录 `staging`，仅使用不含空格 / 中文的相对路径）退出码 0；输出 87 张 PNG + `runner.log`（412 行）+ `qa-drawdown.csv` 共 89 文件；`docs/qa/runner.log`、`docs/qa/qa-drawdown.csv` 与 `docs/screenshots` 中 87 张 PNG 已同步为本轮输出（`docs/screenshots` 仍共 98 张）。 |
| 截图更新 | 成长 5 张 `13-growth-{cards,valuation,valuation-detail,temperature,temperature-history}.png` 已更新：估值页 10 张卡按 15/15/10/10/10/10/10/10/5/5 降序排列、成长比值来源“中证指数有限公司 · 中证红利经腾讯行情”、ROE / PEG 来源“易方达指数直通车（财务指标）”、温度计单指数 10 个分项与历史曲线正常。 |

### 自动界面验收读数（v1.28.0，2026-12-24 23:13–23:18 盘后）

- **成长分布**：`section active=True; title='成长研究工作台'; tagline='成长指数 · 走势 · 估值 · 温度计'; badge='实时快照'; snapshot='数据源快照  2026-12-24 收盘'; fetched='本机快照  2026-12-24 23:17:39'; cards=4; withData=4/4; live=0/4; intradayCharts=4/4; error=''; notice=''`。
- **分时卡**：`中证A500=4726.73, 创业板指=2238.04, 科创50=1263.06, 恒生互联网=1800.02`。
- **估值默认 000510 中证A500**：`verdict='中证A500（000510）综合温度 36.6° · 偏冷 · 低估（10/10 项指标可用）'; date='估值数据截至 2026-12-24'; fetch='估值更新  2026-12-24 23:17:38'; indicators=10; available=10; cardKeys='historical_level,growth_ratio,pb,pe,ps,roe,erp,peg,dividend_yield,fcf'`；十卡（值 / 分位 / 热度 / 方向 / 权重）：历史点位 4,726.73（近10年 59% · 59° · 越高越热 · 15%）、成长比值 1.177（85% · 15° · 越高越冷 · 15%）、PB 1.51（近2.2年 24% · 24° · 越高越热 · 10%）、PE 15.43（40% · 40° · 越高越热 · 10%）、PS 1.34（40% · 40° · 越高越热 · 10%）、ROE 9.05%（近2年 33% · 67° · 越高越冷 · 10%）、股权风险溢价 4.96%（近2.2年 73% · 27° · 越高越冷 · 10%）、PEG 2.47（近2.2年 26% · 26° · 越高越热 · 10%）、股息率 2.58%（近2.2年 64% · 36° · 越高越冷 · 5%）、自由现金流 19.92%（近2.2年 72% · 28° · 越高越冷 · 5%）。卡片来源备注：历史点位“中证指数有限公司 · 最新 2026-12-24 · 样本 2,426 交易日”、成长比值“中证指数有限公司 · 中证红利经腾讯行情 · 最新 2026-12-24 · 样本 2,426 交易日”、ROE“易方达指数直通车（财务指标）· 最新 2026-09-30 · 样本 9 报告期”、PEG“易方达指数直通车（财务指标）· 最新 2026-12-23 · 样本 541 交易日”。
- **切换 000688 科创50**：`verdict='科创50（000688）综合温度 44.7° · 中性（10/10 项指标可用）'`；历史点位 1,263.06 / 58°、成长比值 4.403 / 51°、PB 7.09 / 82°、PE 40.77 / 10°、PS 9.07 / 76°、ROE 6.71% / 60°、ERP 0.93% / 0°、PEG 0.30 / 0°、股息率 0.18% / 99°、自由现金流 4.13% / 7°；随后切回 `000510`。
- **指标详情（自动打开第一张可用卡：000510 历史点位）**：`name='历史点位'; value='4,726.73'; percentile='近10年分位 59%'; heat='热度 59°'; window='近10年窗口（2016-12-26 起）：最低 3,255.28 · 中位 4,605.57 · 最高 6,577.13 · 样本 2,426 交易日'; range='近10年 · 2016-12 至 2026-12 · 2,426 交易日'; stats='区间最高 6,577.13（2021-02-10） · 最低 3,255.28（2019-01-03） · 均值 4,749.31'; points=2426`。
- **温度计「综合」**：`score='27.9°'; zone='偏冷 · 低估'; verdict='成长偏冷 · 低估'; components=4; historyPoints=2545; historyRange='2016-12 至 2026-12 · 2,545 个交易日'; historyStats='区间最高 82.6°（2020-08-03） · 最低 10.9°（2024-02-02） · 均值 43.2°'; coldThreshold='40°'; badge='指标加权 · 实时估值'`；分项：中证A500 36.6°（权重 26.3% / 贡献 9.6°）、创业板指 18.0°（26.3% / 4.7°）、科创50 44.7°（26.3% / 11.8°）、恒生互联网 8.4°（21.1% / 1.8°）。
- **温度计单指数 HSIII 恒生互联网**：`score='8.4°'; zone='冰点 · 极度低估'; verdict='恒生互联网 冰点 · 极度低估'; components=8; historyPoints=2460; historyRange='2016-12 至 2026-12 · 2,460 个交易日'`（HSIII 无 ROE 与 PEG 财务数据，8/10 项可用，按 80 权重归一化），随后切回 `composite`。
- **缓存落盘**：新增 `growth-benchmark-000922.json`（170,741 字节，1,697 根日线，2019-12-25 至 2026-12-24）；`growth-valuations.json` 保留四只并包含 PS / 市现率 / ROE / 净利润增速序列；`growth-{000510,399006,000688,HSIII}.json` 日线缓存沿用并增量更新。
- **已知外部异常**：本轮 QA 中债券页“月度晴雨 · 上月”检查 `monthWeatherPrev period=2026年11月; cells=0; error=True; message='该月曲线数据暂不可用：无法连接数据源，请检查网络或稍后重试。'`，属外部数据源网络波动，与成长板块改动无关；成长页全程 `error=''`、`notice=''`。

### 已知说明（v1.28.0）

- **财务指标仅覆盖 A 股三只**：ROE 与 PEG 依赖易方达 `index_financial_indicator_{code}.json`，000510 / 399006 / 000688 有数据（季度报告期），恒生互联网 HSIII 返回 404，故 HSIII 为 8/10 项可用、按可用权重归一化后计入综合温度（权重 21.1%）；PEG 仅在最近报告期净利润同比增速 > 0 时计入（增速 ≤ 0 时该指数 PEG 缺失并归一化）。
- **成长比值基准**：中证红利 000922 取自腾讯公开 K 线 `sh000922`（1,697 根，2019-12-25 起），故成长比值分位窗口约 6.9 年；中证指数接口对长区间返回 403 WAF 限流，未采用。
- **PS / 市现率**：易方达估值文件自带 `pSTtm`、`pCFTtm`，与 PE / PB 同源同期；自由现金流采用 100 ÷ 市现率 TTM 的现金流收益率代理口径，并非报表自由现金流绝对值。
- **分位窗口**：所有指标分位与中位固定按近 10 年滚动窗口（历史不足按全部可得）计算，观察区间只切换详情曲线展示范围，不改变分位、热度与温度。
- **口径**：全部为价格指数（恒生互联网以港元计价），不含股息再投资。以上仅作研究参考，不构成投资建议。

---

# 历史验收记录 · v1.27.0

验收时间：2026-12-24（北京时间 17:53–17:56，盘后，估值数据截至 2026-12-23）
验收构建：`dist\BondWeather.exe`，63,430,456 字节
SHA-256：`17244B90EBAA96A2B10F73CCBC6D0F61E749C1999E19DDFCC5FFEAB9C26BF72B`
环境：Windows x64，.NET 9 SDK 9.0.302；WPF Release 自包含单文件发布。

## v1.27.0 本轮需求验收（去掉沪深300、恒生科技换成恒生互联网，并推送 GitHub）

本轮用户原话：「成长里去掉沪深300，把恒生科技换成恒生互联网，然后代码上传github」

| 本次指令 | 实现与验证 |
| --- | --- |
| 1. 四只标的与顺序 | `GrowthIndexCatalog.All`（`src/BondWeather.Core/Models/GrowthModels.cs`）按用户指定重写为 4 只：**中证A500（000510）→ 创业板指（399006）→ 科创50（000688）→ 恒生互联网（HSIII）**；移除 沪深300（000300），恒生科技（HSTECH）替换为恒生互联网科技业指数；`Get(id)` 对旧代码 `000300` / `HSTECH` / `h30269` 均抛 `ArgumentException`；测试 `Growth_catalog_lists_four_growth_indices_and_routes_data_sources` 断言顺序、去重 4 及每只市场 / 币种 / 数据源 / 雪球与易方达代码。 |
| 2. 恒生互联网定为港股指数 | `HSIII`：`Id="HSIII"`、名称“恒生互联网”、全称“恒生互联网科技业指数”、`Code="HSIII"`、`Market="港股"`、`Currency="HKD"`、`Source="恒生指数公司 · 经雪球行情"`、`Provider=DividendIndexProvider.Xueqiu`、`ProviderSymbol="HKHSIII"`、`QuoteProvider=Xueqiu`、`QuoteSymbol="HKHSIII"`、`EfIndexCode="HSIII"`、`CloseTime=16:00`；A 股三只保持 15:00 收盘。 |
| 3. 数据源探测与路由 | 2026-12-24 17:4x 实测：雪球 `stock.xueqiu.com/v5/stock/quote.json?symbol=HKHSIII` 返回 `code="HSIII"`、`current=1800.02`、`last_close=1787.25`、`percent=0.71`；`minute.json?symbol=HKHSIII` 返回 332 条分时，`last_close=1787.25`；雪球 kline（`period=day&type=before&count=-1000`）分页返回 1,000 + 1,000 + 124 根，共 **2,124 根、2018-05-11 至 2026-12-24**（第 4 次请求为空）；腾讯公开 K 线 `hkHSIII` 返回 `code=0` 但 `day:[]`（无数据）；中证 `index-perf` 不覆盖该指数；易方达指数直通车 `index_valuation_percentile_HSIII.json` / `index_dividend_ratio_HSIII.json` 均 200（PB / 股息率 2,795 行、PE 2,715 行，2015-08-17 至 2026-12-23，`trdDt` 为 `yyyy-MM-dd`）。据此：恒生互联网日线走雪球 K 线、分时与实时报价走雪球 `HKHSIII`、估值走易方达 `HSIII`。 |
| 4. 雪球日线客户端 | `DividendModels.cs` 的 `DividendIndexProvider` 新增 `Xueqiu`（Tencent 注释改回仅深证指数）；`DividendQuoteClient` 新增 `XueqiuKlineUrl`、`GetDailyHistoryAsync`（复用既有雪球会话与 400016 重试，`begin` 从 `end` 次日 0 点前 1ms 起向过去翻页，每页 1,000 根，最早日期 ≤ 起点或本页不足 1,000 根即停）与静态 `ParseXueqiuKline`（按 `data.column` 找 `close` 列、过滤区间、去重、升序、北京时间换算）；`GrowthSession` 新增 `FetchHistoryAsync` 路由：`DividendIndexProvider.Xueqiu` → `_quoteClient.GetDailyHistoryAsync`，其余仍走 `DividendIndexClient.GetHistoryAsync`。 |
| 5. 综合温度与 chips 数量 | 目录改为 4 只后自动生效：温度计分项权重各 **25.0%**（各指数均 100% 可用），综合温度 = 四只温度等权平均；估值区块“切换估值指数” chips 4 个（默认第一只 000510 中证A500）；成长温度计“切换温度计指数” chips 5 个（综合 + 四只单指数）；成长走势卡片网格由 3 列改为 **2 列**（`UniformGrid Columns="2"`，四张卡 2×2 排列）。 |
| 6. 旧缓存兼容 | `GrowthSession` 加载 `growth-valuations.json` 仍仅保留当前目录中的指数，旧目录 `000300` / `HSTECH` 及 v1.25.0 旧六只缓存条目被忽略并在下次保存时清除；`growth-HSIII.json` 按新 id 独立缓存（首次 QA 写入 2,124 点）。 |
| 7. 文案、版本与 QA 脚本 | `GrowthViewModel`：`ValuationSourceText` / `TemperatureSource` 改为四只与新数据源（易方达四只；中证 000510 / 000688 日线；腾讯 399006 日线；雪球 HSIII 日线与分时）；`GrowthView.xaml` 标题说明、温度计说明与口径说明改为四只（恒生互联网 16:00 收盘、雪球 K 线 2018-05 起）；`MainWindow.xaml` 侧栏成长说明改为“四只成长指数”与版本行 **v1.27.0**；`ScreenshotRunner.cs` 成长日志 `/4`、估值切换改为 `000688` 后切回 `000510`、温度计单指数改为 `HSIII` 后切回综合；`build.ps1`、`BondWeather.App.csproj` 版本号同步 **1.27.0 / 1.27.0.0**。 |
| 8. 文档 | `README.md` 顶部简介 / 当前版本 / v1.27.0 更新要点、功能表成长行、截图图注、第 10 节成长板块、测试与 QA 记录、构建段落、版本沿革与数据边界均已更新；`docs/BUILD.md` 版本 / 大小 / 哈希 / 测试数 / 成长数据说明 / QA 说明 / FAQ 已更新；`docs/qa/runner.log`、`docs/qa/qa-drawdown.csv` 与 `docs/screenshots` 87 张 PNG 已替换为本轮 QA 输出。 |
| 9. GitHub | 本轮用户要求上传 GitHub：代码与文档提交后推送到 `origin/main`（https://github.com/mazemecon/BondWeather.git）。 |

**成长指数目录与数据源（`GrowthIndexCatalog`，v1.27.0 四只）**

| 代码 | 名称 | 全称 | 市场 / 币种 | 日线源 | 行情 / 分时（雪球） | 易方达估值 | 估值序列起点（行数） |
| --- | --- | --- | --- | --- | --- | --- | --- |
| 000510 | 中证A500 | 中证A500指数 | A股 / CNY | 中证指数有限公司（`000510`） | `SH000510` | 000510 | 2024-09-23（546） |
| 399006 | 创业板指 | 创业板指数 | 深市 / CNY | 腾讯公开 K 线（`sz399006`） | `SZ399006` | 399006 | 2010-06-01（4,023） |
| 000688 | 科创50 | 上证科创板50成份指数 | A股 / CNY | 中证指数有限公司（`000688`） | `SH000688` | 000688 | 2020-07-23（1,558） |
| HSIII | 恒生互联网 | 恒生互联网科技业指数 | 港股 / HKD（16:00 收盘） | 雪球公开 K 线（`HKHSIII`，2,124 根自 2018-05-11） | `HKHSIII` | HSIII | 2015-08-17（PB / 股息率 2,795、PE 2,715） |

> 雪球日线：`https://stock.xueqiu.com/v5/stock/chart/kline.json?symbol=HKHSIII&begin={ms}&period=day&type=before&count=-1000&indicator=kline`（需匿名会话 cookie，`DividendQuoteClient` 自动获取并重试）；`data.column = [timestamp, volume, open, high, low, close, ...]`，`data.item` 为行数组，`timestamp` 为北京时间 00:00 的毫秒值。易方达估值：`https://cdn.efunds.com.cn/etf-net/index_valuation_percentile_HSIII.json` 与 `index_dividend_ratio_HSIII.json`（Referer `https://www.etf.com.cn/`）。

### 实现要点（v1.27.0）

- **Core**：`Models/GrowthModels.cs` 重写 `GrowthIndexCatalog.All` 为四只 `DividendIndexInfo`（去掉 000300；`HSIII` 取代 `HSTECH`，Provider 改为 `Xueqiu`、Symbol `HKHSIII`、`CloseTime=16:00`、`EfIndexCode=HSIII`）；`Models/DividendModels.cs` 新增 `DividendIndexProvider.Xueqiu` 并更新 Tencent 注释；`Data/DividendQuoteClient.cs` 新增雪球 kline 取数与解析（`GetDailyHistoryAsync` / `ParseXueqiuKline`）；`Data/DividendIndexClient.cs` 仅更新注释（腾讯日线现仅用于 `sz399006`，恒生互联网走雪球）。
- **App**：`Services/GrowthSession.cs` 注释与 `FetchHistoryAsync` 路由；`ViewModels/GrowthViewModel.cs` 来源行（估值与温度计）改为四只 / 新数据源；`Views/GrowthView.xaml` 卡片网格 2 列、说明文案四只；`MainWindow.xaml` 侧栏说明与版本行 v1.27.0；`ScreenshotRunner.cs` 成长 QA 日志 `/4`、切换标的 `000688 → 000510`、`HSIII → composite`；`build.ps1` / `BondWeather.App.csproj` 1.27.0 / 1.27.0.0。
- **测试**：`tests/BondWeather.Core.Tests/CoreTests.cs` 更新成长目录测试并改名 `Growth_catalog_lists_four_growth_indices_and_routes_data_sources`，新增 `Xueqiu_kline_json_parses_daily_closes_in_range`，保留腾讯 `day` 数组解析用例。

### 测试（v1.27.0）

`dotnet test -c Release`：**93 通过 / 0 失败 / 0 跳过 / 0 警告**（v1.26.0 为 92 项）。
- `Growth_catalog_lists_four_growth_indices_and_routes_data_sources`：Id 顺序 `000510, 399006, 000688, HSIII`；`HSIII` 的 `港股 / HKD / Xueqiu / HKHSIII / HKHSIII / EfIndexCode=HSIII / CloseTime=16:00`；四只均雪球报价且 `EfIndexCode` 非空；`Get("000300")`、`Get("HSTECH")`、`Get("h30269")` 抛 `ArgumentException`。
- `Xueqiu_kline_json_parses_daily_closes_in_range`：雪球 kline 样本在 `[2026-12-23, 2026-12-31]` 解析出 `2026-12-23 / 1787.25` 与 `2026-12-24 / 1800.02`；单日区间 `[2026-12-24, 2026-12-24]` 仅 1 点；区间外 / `error_code=400016, data=null` 返回空。

### 最终构建验收（v1.27.0）

| 项 | 结果 |
| --- | --- |
| 干净构建 | 删除 `src`、`tests` 下 `bin/obj` 与旧 `dist\BondWeather.exe` 后执行 `build.ps1`：93 项测试全过；`dist\BondWeather.exe` **63,430,456 字节**、SHA-256 `17244B90EBAA96A2B10F73CCBC6D0F61E749C1999E19DDFCC5FFEAB9C26BF72B`；与此前未删 `bin/obj` 的改码后增量构建产物大小 / 哈希完全一致。 |
| 自动界面验收 | `dist\BondWeather.exe --screenshots <输出目录>` 退出码 0（17:53–17:56）；输出 87 张 PNG + `runner.log`（329 行）+ `qa-drawdown.csv` 共 89 文件；`docs/qa/runner.log`、`docs/qa/qa-drawdown.csv` 与 `docs/screenshots` 中 87 张 PNG 已同步为本轮输出（`docs/screenshots` 共 98 张，另 11 张历史图未重出）。 |
| 截图更新 | 成长 5 张 `13-growth-{cards,valuation,valuation-detail,temperature,temperature-history}.png` 已更新（卡片 2×2、四只 chips、默认中证A500、温度计 4 分项各 25%）；成长卡片截图含本轮 notice“有 2 只成长指数未更新成功，已保留最近一次可用数据。”（000510 / 000688 中证日线本轮沿用缓存）。 |
| 推送 | `git push origin main`（https://github.com/mazemecon/BondWeather.git） |

### 自动界面验收读数（v1.27.0，2026-12-24 17:53–17:56 盘后，估值截至 2026-12-23）

- **成长分布**：`section active=True; title='成长研究工作台'; tagline='成长指数 · 走势 · 估值 · 温度计'; badge='实时快照'; snapshot='数据源快照  2026-12-24 收盘'; fetched='本机快照  2026-12-24 17:56:17'; cards=4; withData=4/4; live=0/4; intradayCharts=4/4; error=''; notice='有 2 只成长指数未更新成功，已保留最近一次可用数据。'`。
- **分时卡**：`中证A500=4726.73, 创业板指=2238.04, 科创50=1263.06, 恒生互联网=1800.02`。
- **估值默认 000510**：`verdict='中证A500（000510）综合温度 33.4° · 偏冷 · 低估（6/6 项指标可用）'; date='估值数据截至 2026-12-23'; fetch='估值更新  2026-12-24 17:56:19'; indicators=6; cardKeys='dividend_yield,pe,spread,pb,valuation_position,ma_deviation'`；六卡：股息率 2.58%（近2.2年分位 64% · 36° · 越高越冷 · 25%）、PE 15.43（40% · 46° · 越高越热 · 25%）、股债利差 4.96%（73% · 27° · 越高越冷 · 20%）、PB 1.51（24% · 24° · 越高越热 · 20%）、估值位置 40%（偏低 · PE 15.43 · 40° · 越高越热 · 5%）、年线偏离率 −16.18%（3% · 10° · 越高越热 · 5%）。
- **切换 000688**：`verdict='科创50（000688）综合温度 41.9° · 中性（6/6 项指标可用）'`；股息率 0.18% / 99°、PE 40.77 / 0°、股债利差 0.93% / 0°、PB 7.09 / 82°、估值位置 10% / 10°、年线偏离率 −18.57% / 4°；随后切回 `000510`。
- **指标详情（000510 股息率）**：`name='股息率'; value='2.58%'; percentile='近2.2年分位 64%'; heat='热度 36°'; window='近2.2年窗口（2024-09-23 起）：最低 1.94% · 中位 2.44% · 最高 3.38% · 样本 546 交易日'; range='近10年 · 2024-09 至 2026-12 · 546 交易日'; stats='区间最高 3.38%（2025-04-07） · 最低 1.94%（2026-06-25） · 均值 2.54%'; points=546`。
- **温度计「综合」**：`score='21.2°'; zone='偏冷 · 低估'; verdict='成长偏冷 · 低估'; components=4; historyPoints=2532; historyRange='2016-12 至 2026-12 · 2,532 个交易日'; historyStats='区间最高 85.3°（2021-01-25） · 最低 1.2°（2023-10-23） · 均值 43.4°'; coldThreshold='40°'; badge='指标加权 · 实时估值'`；分项：中证A500 33.4° / 贡献 8.3°、创业板指 3.9° / 1.0°、科创50 41.9° / 10.5°、恒生互联网 5.7° / 1.4°（各 25.0%）。
- **温度计单指数 HSIII**：`score='5.7°'; zone='冰点 · 极度低估'; verdict='恒生互联网 冰点 · 极度低估'; components=6; historyPoints=2460; historyRange='2016-12 至 2026-12 · 2,460 个交易日'`，随后切回 `composite`。
- **缓存落盘**：`growth-HSIII.json`（2,124 点，2018-05-11 至 2026-12-24，`fetched=2026-12-24 17:56:17`）；`growth-399006.json` 同步刷新至 2026-12-24；`growth-valuations.json` 保留 `000510 / 399006 / 000688 / HSIII` 4 项（`HSIII` PE 2,715 行、PB / 股息率 2,795 行）；旧 `growth-000300.json` / `growth-HSTECH.json` 不再加载。
- **回归**：债券温度计 83.5°「过热 · 高估」（4 分项，历史 2,500 点）；红利 H30269 估值 75.4°「偏热 · 高估」、温度计 80.1°「红利过热 · 极度高估」（`withData=6/6; live=0/6; intradayCharts=5/6`；本轮 notice 提示 1–4 只红利指数未更新，保留缓存）；黄金 51.6°（11/11 项，历史 2,335 点，现货 3,652.57 美元/盎司 +0.78%）；窄屏 1240×820 检查通过；`settings.json` 各寒冷刻度均 40。

### 已知说明（v1.27.0）

- **仍为框架占位口径**：四只指数的估值与温度仍沿用红利六项权重 25 / 25 / 20 / 20 / 5 / 5 与 10 年滚动窗口；综合温度为四只按可用权重等权平均（各 25.0%）。待用户给出成长专属指标与权重后，只需调整 `GrowthValuationAnalytics` 门面与 `GrowthIndexCatalog`。
- **中证日线接口本轮未返回**：QA 期间 000510 / 000688 的中证日线未刷新成功，应用沿用本机缓存（`fetched=2026-12-24 16:40`）并显示 notice；其余 399006（腾讯）与 HSIII（雪球）均实时刷新。该限流为上游接口行为，非本轮改动导致。
- **恒生互联网数据边界**：雪球 kline 最早 2018-05-11（早于该日无数据），东财 124.HSIII 亦仅自 2019-08-12 起；易方达估值自 2015-08-17 起。单指数历史温度 2,460 点自 2016-12 起，是由 HSIII 估值（2015-08 起）与 10 年国债收益率等可得指标逐日回溯得到（价格类分项自 2018-05 起才有值）；综合历史自 2016-12 起（2,532 点）。
- **口径**：全部为价格指数（恒生互联网以港元计价），不含股息再投资；分位与热度固定按近 10 年滚动窗口（不足按全部可得）计算，观察区间只切换曲线展示范围。以上仅作研究参考，不构成投资建议。

---

# 历史验收记录 · v1.26.0

验收时间：2026-12-24（北京时间 14:50–14:51，盘中，估值数据截至 2026-12-23）
验收构建：`dist\BondWeather.exe`，63,429,490 字节
SHA-256：`4D01F94F922880CFD2EA5A8E20D0F34670334000F26FE639581D70BC17C8020B`
环境：Windows x64，.NET 9 SDK 9.0.302；WPF Release 自包含单文件发布。

## v1.26.0 本轮需求验收（成长指数标的改为五只：沪深300、中证A500、创业板指、科创50、恒生科技）

本轮用户原话：「把指数标的改为 沪深300（000300），中证A500（000510），创业板指（399006），科创50（000688），恒生科技（HSTECH）」

| 本次指令 | 实现与验证 |
| --- | --- |
| 1. 五只标的与顺序 | `GrowthIndexCatalog.All`（`src/BondWeather.Core/Models/GrowthModels.cs`）按用户顺序重写为 5 只：000300 沪深300、000510 中证A500、399006 创业板指、000688 科创50、HSTECH 恒生科技（原暂定六只 399006 / 000688 / 399673 / 931643 / 000918 / 000852 被替换）；`Get(id)` 对旧代码 `h30269` / `931643` 抛 `ArgumentException`；测试 `Growth_catalog_lists_five_growth_indices_and_routes_data_sources` 断言顺序、去重 5 及每只市场 / 币种 / 数据源 / 雪球与易方达代码。 |
| 2. 恒生科技定为港股指数 | `HSTECH`：`Id="HSTECH"`、名称“恒生科技”、全称“恒生科技指数”、`Market="港股"`、`Currency="HKD"`、`Provider=DividendIndexProvider.Tencent`、`ProviderSymbol="hkHSTECH"`、`QuoteSymbol="HKHSTECH"`、`EfIndexCode="HSTECH"`、`CloseTime=16:00`；A 股四只保持 15:00 收盘。 |
| 3. 数据源探测与路由 | 2026-12-24 14:2x 实测：易方达指数直通车 `index_valuation_percentile_{code}.json` / `index_dividend_ratio_{code}.json` 对 `000300 / 000510 / 399006 / 000688 / HSTECH`（大写）全部 200（小写 `hstech`、`HSTECH.HI`、`H30333` 为 404）；中证指数接口 `index-perf` 对 000300 / 000510 / 000688 有数据，399006、HSTECH 返回空 `data: []`；腾讯公开 K 线对 `sz399006` 与 `hkHSTECH`（`day` 数组 1,581 根，首 2020-07-27）返回 200（`r_hkHSTECH`、`hkHSTECH.HI` 返回 `param error`）。据此：000300 / 000510 / 000688 日线走中证官方接口，399006 / HSTECH 日线走腾讯 K 线（`TencentKlineUrl`，7 年分块、单次最多 2000 根），五只分时与实时报价走雪球（`SH000300 / SH000510 / SZ399006 / SH000688 / HKHSTECH`），五只估值走易方达，10 年期收益率取本机 `ten-year-yield.json`。恒生科技估值行 `trdDt` 为 `yyyy-MM-dd`，`EfIndexValuationClient.TryGetDate` 已兼容。 |
| 4. 综合温度与 chips 数量 | `GrowthIndexCatalog` 改为 5 只后，`RebuildCompositeTemperature` 按 `AvailableWeight / totalWeight` 自动等权：温度计分项权重各 **20.0%**；估值区块“切换估值指数” chips 5 个（默认第一只 000300 沪深300，原默认 399006）；成长温度计“切换温度计指数” chips 6 个（综合 + 五只单指数）。 |
| 5. 旧缓存兼容 | `GrowthSession` 加载 `growth-valuations.json` 时仅保留当前目录中的指数（`GrowthIndexCatalog.All.Any(x => x.Id == item.IndexId)`），旧目录（399673 / 931643 / 000918 / 000852）缓存条目被忽略，下次保存自然清除；`growth-{indexId}.json` 按新 id 独立缓存。 |
| 6. 文案、版本与 QA 脚本 | `GrowthViewModel`：`BadgeText` 由 `/6` 改为 `/{GrowthIndexCatalog.All.Count}`（`载入中 n/5`），`ValuationSourceText` / `TemperatureSource` 与 `EnsureLoadedAsync` 注释改为五只与新数据源（中证 000300 / 000510 / 000688、腾讯 399006 / HSTECH、恒生科技为港股 16:00）；`GrowthView.xaml` 全部“六只”改为“五只”并列出五只代码与数据源；`MainWindow.xaml` 侧栏成长说明与版本行改为 v1.26.0；`ScreenshotRunner.cs` 成长日志 `/5`、估值切换改为 `000688` 后切回 `000300`、温度计单指数改为 `HSTECH` 后切回综合；`build.ps1`、`BondWeather.App.csproj`、`MainWindow.xaml` 版本号同步 **1.26.0 / 1.26.0.0**。 |
| 7. GitHub | 本轮用户未要求推送；仅本地提交，未推送 GitHub。 |

**成长指数目录与数据源（`GrowthIndexCatalog`，v1.26.0 五只）**

| 代码 | 名称 | 全称 | 市场 / 币种 | 日线源 | 行情 / 分时（雪球） | 易方达估值 | 估值序列起点（行数） |
| --- | --- | --- | --- | --- | --- | --- | --- |
| 000300 | 沪深300 | 沪深300指数 | A股 / CNY | 中证指数有限公司（`000300`） | `SH000300` | 000300 | 2005-04-08（5,276） |
| 000510 | 中证A500 | 中证A500指数 | A股 / CNY | 中证指数有限公司（`000510`） | `SH000510` | 000510 | 2024-09-23（546） |
| 399006 | 创业板指 | 创业板指数 | 深市 / CNY | 腾讯公开 K 线（`sz399006`） | `SZ399006` | 399006 | 2010-06-01（4,023） |
| 000688 | 科创50 | 上证科创板50成份指数 | A股 / CNY | 中证指数有限公司（`000688`） | `SH000688` | 000688 | 2020-07-23（1,558） |
| HSTECH | 恒生科技 | 恒生科技指数 | 港股 / HKD（16:00 收盘） | 腾讯公开 K 线（`hkHSTECH`） | `HKHSTECH` | HSTECH | 2020-07-27（1,579） |

> 腾讯 K 线端点：`https://web.ifzq.gtimg.cn/appstock/app/fqkline/get?param={symbol},day,{start},{end},{count},qfq`（Referer `https://gu.qq.com/`，取 `qfqday` 或 `day` 行 `[date, open, close, high, low, volume]`，单次最多约 2,000 根）。易方达估值使用 `https://cdn.efunds.com.cn/etf-net/index_valuation_percentile_{code}.json` 与 `index_dividend_ratio_{code}.json`（Referer `https://www.etf.com.cn/`）。中证指数接口为 `https://www.csindex.com.cn/csindex-home/perf/index-perf?indexCode=…&startDate=…&endDate=…`（Referer `https://www.csindex.com.cn/`）。雪球代码映射 `SH000300 / SH000510 / SZ399006 / SH000688 / HKHSTECH`。本轮探测雪球直连 curl 因无会话 cookie 返回 400 `error_code 400016`（探测环境限制），应用内 `DividendQuoteClient` 带会话与缓存，验收实测 5/5 实时、5/5 分时正常。

**成长估值权重、方向与排序（仍为 v1.25.0 框架占位口径：沿用红利六项，合计 100%；待成长专属指标与权重确定后替换）**

| 界面顺序 | 指标（键） | 方向 | 占位权重 | 热度换算 |
| --- | --- | --- | --- | --- |
| 1 | 股息率（`dividend_yield`） | 越高越冷（100 − 分位） | 25% | 100 − 股息率历史分位 |
| 2 | PE（`pe`） | 越高越热 | 25% | 相对近 10 年中位数偏离，±30% 映射 0–100 |
| 3 | 股债利差（`spread`） | 越高越冷（100 − 分位） | 20% | 100 − 利差历史分位（利差 = 1 ÷ PE × 100 − 10 年期国债收益率） |
| 4 | PB（`pb`） | 越高越热 | 20% | PB 历史分位 |
| 5 | 估值位置（`valuation_position`） | 越高越热 | 5% | PE 近 10 年分位 |
| 6 | 年线偏离率（`ma_deviation`） | 越高越热 | 5% | `50 + 偏离率 ÷ 20 × 50`，截断 0–100 |
| 合计 | — | — | **100%** | — |

**实测读数（2026-12-24 14:50，估值数据截至 2026-12-23，盘中）**

- 页面状态：`active=True; title='成长研究工作台'; tagline='成长指数 · 走势 · 估值 · 温度计'; busy=False; badge='实时快照'; snapshot='数据源快照  2026-12-24 14:50'; fetched='本机快照  2026-12-24 14:50:47'; cards=5; withData=5/5; live=5/5; intradayCharts=5/5; error=''; notice=''`。
- 分时卡（`QA growth cards`）：沪深300 **3927.92**、中证A500 **4724.27**、创业板指 **2236.44**、科创50 **1260.08**、恒生科技 **3621.78**（昨收 3592.58，日 +0.81%；右上“实时 12:09”与红利页 HSSCSOY 同为雪球港股指数报价时间口径，分时曲线显示 `分时 · 截至 14:50`）。

| 指数（估值 / 温度计共享） | 综合温度 | 档位 | 可用项 | 六项分项（值 · 分位 · 热度 · 权重 · 贡献） |
| --- | --- | --- | --- | --- |
| 沪深300 000300（默认估值指数） | **33.1°** | 偏冷 · 低估 | 6/6 | 股息率 2.77%（近10年分位 74% · 26° · 25% · 6.4°）、PE 13.18（59% · 56° · 25%）、股债利差 6.07%（82% · 18° · 20%）、PB 1.36（27% · 27° · 20%）、估值位置 59%（适中 · PE 13.18 · 59° · 5%）、年线偏离率 −13.70%（7% · 16° · 5%） |
| 科创50 000688（切换验证） | **41.9°** | 中性 | 6/6 | 股息率 0.18%（99°）、PE 40.77（0°）、股债利差 0.93%（0°）、PB 7.09（82°）、估值位置 10%（10°）、年线偏离率 −18.57%（4°） |
| 中证A500 000510 | 33.4° | 偏冷 · 低估 | 6/6 | 温度计分项 33° · 权重 20.0% · 贡献 6.7° |
| 创业板指 399006 | 3.9° | 冰点 · 极度低估 | 6/6 | 温度计分项 4° · 权重 20.0% · 贡献 0.8° |
| 恒生科技 HSTECH | 8.3° | 冰点 · 极度低估 | 6/6 | 温度计分项 8° · 权重 20.0% · 贡献 1.7° |
| **综合（五只等权）** | **24.1°** | **偏冷 · 低估** | 6/6 | 分项（权重均 20.0%）：沪深300 33.1° / 6.6°、中证A500 33.4° / 6.7°、创业板指 3.9° / 0.8°、科创50 41.9° / 8.4°、恒生科技 8.3° / 1.7° |

- 估值区块日志：`QA growth valuation index=000300; verdict='沪深300（000300）综合温度 33.1° · 偏冷 · 低估（6/6 项指标可用）'; date='估值数据截至 2026-12-23'; fetch='估值更新  2026-12-24 14:50:46'; indicators=6; available=6; cardKeys='dividend_yield,pe,spread,pb,valuation_position,ma_deviation'`；切到 000688：`verdict='科创50（000688）综合温度 41.9° · 中性（6/6 项指标可用）'; available=6`，随后切回 000300。
- 指标详情弹窗（000300 股息率）：`open=True; name='股息率'; value='2.77%'; percentile='近10年分位 74%'; heat='热度 26°'; window='近10年窗口（2016-12-23 起）：最低 1.47%  ·  中位 2.47%  ·  最高 3.67%  ·  样本 2,428 交易日'; range='近10年 · 2016-12 至 2026-12  ·  2,428 交易日'; stats='区间最高 3.67%（2025-04-07）  ·  最低 1.47%（2017-07-10）  ·  均值 2.48%'; points=2428`；脚注含“热度 26° × 有效权重 25% = 对指数温度的贡献 6.4°”。
- 成长温度计「综合」：`score='24.1°'; zone='偏冷 · 低估'; verdict='成长偏冷 · 低估'; components=5; historyPoints=2497; historyRange='2016-12 至 2026-12  ·  2,497 个交易日'; historyStats='区间最高 91.5°（2021-01-25）  ·  最低 5.1°（2023-10-23）  ·  均值 39.5°'; coldThreshold='40°'; badge='指标加权 · 实时估值'`。
- 成长温度计单指数 HSTECH：`score='8.3°'; zone='冰点 · 极度低估'; verdict='恒生科技 冰点 · 极度低估'; components=6; historyPoints=1580; historyRange='2020-07 至 2026-12  ·  1,580 个交易日'`，随后切回「综合」。
- 回归读数：红利估值默认 H30269 `综合温度 75.4° · 偏热 · 高估（6/6 项指标可用）`、切 SPCLLHCP 97.5°、HSSCSOY 80.1°、温度计综合 80.1°（2,789 点，最高 96.3° / 最低 3.6° / 均值 46.9°）、`notice=''; error=''`；窄屏红利 `actual=1240x820; withData=6/6; live=6/6; charts=5/6; indicators=6; valuationChips=6; temperature='80.1°'; temperatureChips=7`；黄金 `verdict='黄金估值综合温度 51.6° · 中性（11/11 项指标可用）'; date='估值数据截至 2026-12-24'`、温度计 `score='51.6°'; zone='中性'; components=11; historyPoints=2335; historyStats='区间最高 83.9°（2020-08-05）  ·  最低 20.9°（2022-10-20）  ·  均值 58.9°'`；窄屏黄金 `actual=1240x820; valuationRows=11/11; temp='51.7°'; historyPoints=2335; coldThreshold='40°'`；1240×820 窄屏布局正常。
- `settings.json` 验收后：`DrawdownThresholdPct / BondThermometerColdThreshold / DividendThermometerColdThreshold / GoldThermometerColdThreshold / GrowthThermometerColdThreshold` 均为 40。

### 实现要点（v1.26.0）

- **Core 目录**：`Models/GrowthModels.cs` 重写 `GrowthIndexCatalog.All` 为五只 `DividendIndexInfo`（含 `EfIndexCode`；`HSTECH` 额外设 `CloseTime = 16:00`、市场“港股”、币种 HKD、腾讯 `hkHSTECH` / 雪球 `HKHSTECH`），类注释更新为五只与新数据源；`Get(id)` 改为按新目录查找并抛 `ArgumentException($"未知的成长指数：{id}")`。`Models/DividendModels.cs` 的 `DividendIndexProvider.Tencent` 注释改为“创业板指 sz399006 / 恒生科技 hkHSTECH”。
- **Core 客户端**：`Data/DividendIndexClient.cs` 仅更新注释（`GetTencentHistoryAsync` 覆盖 `sz399006` 与 `hkHSTECH`）；`ParseTencentKline` 已支持 `qfqday` / `day` 行，无需逻辑改动。`Analytics/GrowthValuationAnalytics.cs`、抓取客户端与红利权重逻辑本轮未改。
- **App 会话**：`Services/GrowthSession.cs` 构造函数加载 `LoadGrowthValuations()` 后新增过滤：
  ```csharp
  foreach (var item in cachedValuations.Items)
      if (GrowthIndexCatalog.All.Any(x => x.Id == item.IndexId))
          _valuations[item.IndexId] = item;
  ```
  其余按 `GrowthIndexCatalog.All` 计数与遍历的抓取 / 刷新 / 历史逻辑无需改动；注释“six”→“five”。
- **App 界面**：`ViewModels/GrowthViewModel.cs` 的 `BadgeText` 改为 `$"载入中 {withData}/{GrowthIndexCatalog.All.Count}"`，`ValuationSourceText` / `TemperatureSource` 更新为易方达（五只）× 中证（000300、000510、000688）× 腾讯（399006、HSTECH）× 雪球分时 × 10 年期国债收益率；`Views/GrowthView.xaml` Block1–Block4 文案改为五只（列出五只代码、数据源与港股 16:00 口径、等权 20.0%）；`MainWindow.xaml` 侧栏说明“成长板块：五只成长指数的分时走势、估值与成长温度计（框架阶段）。”与版本行 v1.26.0。
- **QA 脚本（`ScreenshotRunner.cs`）**：成长日志 `withData={…}/5; live={…}/5; intradayCharts={…}/5`；估值切换 `SelectValuationIndexCommand.Execute("000688")` 记录后 `Execute("000300")` 切回；温度计 `SelectTemperatureIndexCommand.Execute("HSTECH")` 记录后 `Execute("composite")` 切回；注释更新为 five intraday cards（含恒生科技）。
- **测试**：`tests/BondWeather.Core.Tests/CoreTests.cs` 的 `DividendIndexTests` 中 `Growth_catalog_lists_five_growth_indices_and_routes_data_sources` 重写为断言五只顺序 `000300 / 000510 / 399006 / 000688 / HSTECH`、去重 5、各只数据源 / 雪球代码 / `EfIndexCode` / `HSTECH` 的“港股”“HKD”“16:00”与 `Get("h30269")` / `Get("931643")` 抛 `ArgumentException`；新增 `Tencent_kline_json_parses_hk_index_day_rows`（腾讯 `hkHSTECH` `day` 数组样例解析出 2 点）；`Tencent_kline_json_parses_daily_closes_in_range`（`sz399006`）与 `Growth_valuation_facade_uses_the_six_indicator_framework_defaults` 保持通过；`dotnet test -c Release` **92 通过 / 0 失败 / 0 跳过 / 0 警告**。
- **版本与文档**：`build.ps1` 的 `$version = '1.26.0'`、`BondWeather.App.csproj` 的 `<Version>1.26.0</Version>` / `<FileVersion>1.26.0.0</FileVersion>`、`MainWindow.xaml` 侧栏版本行“v1.26.0  债券 · 红利 · 黄金 · 成长  ·  仅供研究参考”；`README.md`、`docs/BUILD.md`、`docs/QA.md` 更新为 v1.26.0 并保留历史章节。

### 最终构建验收（v1.26.0）

| 项目 | 结果 |
| --- | --- |
| 单元测试 | `dotnet test -c Release`：92 通过 / 0 失败 / 0 跳过 / 0 警告 |
| 发布 | 删除 `bin/obj` 与旧 `dist\BondWeather.exe` 后两次干净发布（`dotnet publish` 与 `build.ps1` 相同参数），结果一致 |
| 产物 | `dist\BondWeather.exe` 63,429,490 字节，SHA-256 `4D01F94F922880CFD2EA5A8E20D0F34670334000F26FE639581D70BC17C8020B` |
| 自动验收 | `--screenshots artifacts\qa_v1260` 退出码 0，无 `last-error.log`；`runner.log` 272 行全部非空、无非空 error / notice；87 张 PNG + `runner.log` + `qa-drawdown.csv` 共 89 个文件（2026-12-24 14:50:01–14:51:07） |
| 成长读数 | 5/5 有数据、5/5 实时、5/5 分时（沪深300 3927.92 / 中证A500 4724.27 / 创业板指 2236.44 / 科创50 1260.08 / 恒生科技 3621.78）；估值默认 000300 33.1°「偏冷 · 低估」（6/6，六卡 25/25/20/20/5/5）、切 000688 41.9°「中性」；详情弹窗股息率 2.77% / 74% / 26° / 窗口 1.47–2.47–3.67% / 2,428 交易日；温度计综合 24.1°「偏冷 · 低估」、五分项各 20.0%、历史 2,497 点（最高 91.5°（2021-01-25） / 最低 5.1°（2023-10-23） / 均值 39.5°），单指数 HSTECH 8.3°「冰点 · 极度低估」、历史 1,580 点；寒冷刻度 40° |
| 回归 | 红利 H30269 估值 75.4° / 温度计综合 80.1°（2,789 点）、窄屏 `indicators=6; temperature='80.1°'`；黄金 51.6° / 11 项 / 2,335 点、窄屏 1240×820 `valuationRows=11/11; temp='51.7°'`；`settings.json` 各阈值均 40 |
| 截图更新 | `docs/screenshots` 共 98 张：本次刷新 87 张（含成长 5 张 `13-growth-{cards,valuation,valuation-detail,temperature,temperature-history}.png` 改为五只新标的），其余 11 张非本轮界面截图保持不变 |

### 已知说明（v1.26.0）

- **仍为框架占位口径**：五只指数的估值与温度仍沿用红利六项权重 25 / 25 / 20 / 20 / 5 / 5 与 10 年滚动窗口，属框架阶段默认口径；综合温度为五只按可用权重等权平均（各 20.0%）。待用户给出成长专属指标与权重后，只需调整 `GrowthValuationAnalytics` 门面与 `GrowthIndexCatalog`。
- **指数目录与覆盖**：000300 / 000510 / 000688 日线来自中证官方接口，399006 / HSTECH 来自腾讯公开 K 线（中证接口不覆盖深证与恒生指数）；五只估值均来自易方达指数直通车（HSTECH 请求代码为大写）。中证A500 估值序列仅 546 行（2024-09-23 起）、科创50 1,558 行（2020-07-23 起）、恒生科技 1,579 行（2020-07-27 起），分位与历史按全部可得数据计算并在界面标注实际窗口。
- **恒生科技时间口径**：港股指数，代码内 `CloseTime = 16:00`；雪球对 `HKHSTECH` 的 `timestamp` 显示“实时 12:09”（与红利页 `HSSCSOY` 一致），分时曲线显示“分时 · 截至 14:50”，属既有港股报价时间口径而非本轮缺陷。
- **旧缓存**：本机 `growth-valuations.json` 中旧目录指数（399673 / 931643 / 000918 / 000852）条目在加载时被过滤，不影响新五只读数。
- **读数时点**：盘中 14:50–14:51 的成长分时点位与估值读数（估值截至 2026-12-23）为时点数据，仅用于说明口径，不构成投资建议。
- 本轮仅本地提交，未推送 GitHub（用户未要求推送）。

---

# 历史验收记录 · v1.25.0

验收时间：2026-12-24（北京时间 14:06–14:09，盘中，估值数据截至 2026-12-23）
验收构建：`dist\BondWeather.exe`，63,429,269 字节
SHA-256：`82142AF4A622EA1BAC0590BA9DD0DF7E422EA5BEE2E21A0531D7E35CB3A75317`
环境：Windows x64，.NET 9 SDK 9.0.302；WPF Release 自包含单文件发布。

## v1.25.0 本轮需求验收（新增第四板块「成长」框架，镜像红利）

本轮用户原话：「现在我们有了债券红利黄金，第四项我打算做个板块，叫成长，你先搭个框架出来，参考红利那一块做就可以了」

| 本次指令 | 实现与验证 |
| --- | --- |
| 1. 新增第四个板块「成长」 | 侧边栏新增第 4 个导航项（`RadioButton`，图标「成」，底色 `#27324A` / 前景 `#A9C2F0`，标题“成长”、副标题“走势 · 估值 · 温度计”）；`MainViewModel` 新增 `GrowthSectionKey = "growth"`、`Growth` 属性（`GrowthViewModel`）与 `IsGrowthSection`；`App.xaml` 新增 `GrowthViewModel → GrowthView` 数据模板；进入成长页时工作台标题为“成长研究工作台”、副标题“成长指数 · 走势 · 估值 · 温度计”；`SelectSectionCommand("growth")` 切换并首次 `EnsureLoadedAsync()`。实测 `QA growth section active=True; title='成长研究工作台'; tagline='成长指数 · 走势 · 估值 · 温度计'; busy=False; badge='实时快照'`。 |
| 2. 参考红利那一块做 | 成长页完整镜像红利页面四段结构：Block1 六只成长指数分时卡（点击卡片打开日线详情，区间 分时 / 近1月 / 近3月 / 近6月 / 近1年 / 近3年 / 近5年 / 近10年 / 全部）；Block2 估值一次只显示一个指数（右上角“切换估值指数” chips 6 只，默认创业板指 399006），六张指标卡 + 指标详情弹窗（固定近 10 年窗口最低 / 中位 / 最高 / 样本 + 观察区间 近1年 / 近3年 / 近5年 / 近10年 / 全部 只切换曲线）；Block3 成长温度计（右上角“切换温度计指数” chips 7 个：综合 + 六只单指数，结论横幅、0–100° 仪表盘、寒冷刻度线滑块、分项组件、历史温度走势 近5年 / 近10年 / 全部）；Block4 口径说明。`GrowthView.xaml`（729 行）由 `DividendView.xaml` 改写，`GrowthViewModel` 由 `DividendViewModel` 改写，UI 记录名改为 `GrowthIndexCardUi / GrowthValuationIndicatorUi / GrowthValuationDetailUi / GrowthTemperatureComponentUi`，`GroupName` 为 `GrowthRange / GrowthValuationIndex / GrowthTemperatureIndex`，历史温度区块 `x:Name="GrowthTemperatureHistoryBlock"`。 |
| 3. 先搭个框架（数据与算法占位） | `GrowthIndexCatalog`（六只指数暂定目录）、`GrowthValuationAnalytics`（门面，当前全部委托 `DividendValuationAnalytics`，占位沿用红利六项指标与权重，类注释注明替换点）、`GrowthSession`（独立数据会话，缓存 `growth-{indexId}.json` / `growth-valuations.json`）、`AppSettings.GrowthThermometerColdThreshold = 40`、`CacheService.LoadGrowthSeries / SaveGrowthSeries / LoadGrowthValuations / SaveGrowthValuations`。界面口径说明、来源行与温度计注释均标注“当前为成长板块框架的默认口径（沿用红利六项指标与权重，待成长专属指标与权重确定后调整）”。 |
| 4. 数据源接入 | 行情 / 分时沿用 `DividendQuoteClient`（雪球，六只代码 `SZ399006 / SH000688 / SZ399673 / CSI931643 / SH000918 / SH000852`）；PE / PB / 股息率沿用 `EfIndexValuationClient`（易方达指数直通车，六只均有覆盖）；日线：000688 / 931643 / 000918 / 000852 走中证指数官方行情接口，399006 / 399673 新增 `DividendIndexProvider.Tencent`（腾讯公开 K 线 `web.ifzq.gtimg.cn`，7 年分块、单次最多 2000 根，回溯至 2012-01-01）；股债利差用本机 `ten-year-yield.json` 的 10 年期国债收益率。 |
| 5. 刷新节奏与独立缓存 | 手动“刷新行情”调用 `Growth.RefreshAsync()`；盘中 60 秒自动刷新只覆盖成长指数实时报价与分时（`AutoRefreshActivePageAsync` → `Growth.AutoRefreshAsync()`）；时钟循环每 3 小时调用 `Growth.RefreshHistoryAsync()`（`_lastGrowthHistoryUtc`）；`growth-*.json` 与红利 `dividend-*.json` 互不干扰；成长页使用独立 `GrowthThermometerColdThreshold` 设置项。 |
| 6. 版本与文档 | 版本号三处同步为 **1.25.0** / FileVersion `1.25.0.0`（`build.ps1` 的 `$version`、`BondWeather.App.csproj`、`MainWindow.xaml` 侧栏版本行“v1.25.0  债券 · 红利 · 黄金 · 成长  ·  仅供研究参考”）；`README.md`、`docs/BUILD.md`、`docs/QA.md` 更新为 v1.25.0 并保留历史章节。 |
| 7. GitHub | 本轮用户未要求推送；仅本地提交，未推送 GitHub。 |

**成长指数目录与数据源（`GrowthIndexCatalog`，暂定，可替换）**

| 代码 | 名称 | 全称 | 日线源 | 行情 / 分时 | 易方达估值 | 估值序列起点（行数） |
| --- | --- | --- | --- | --- | --- | --- |
| 399006 | 创业板指 | 创业板指数 | 腾讯公开 K 线（`sz399006`） | 雪球 `SZ399006` | 399006 | 2010-06-01（4,023） |
| 000688 | 科创50 | 上证科创板50成份指数 | 中证指数有限公司 | 雪球 `SH000688` | 000688 | 2020-07-23（1,558） |
| 399673 | 创业板50 | 创业板50指数 | 腾讯公开 K 线（`sz399673`） | 雪球 `SZ399673` | 399673 | 2014-06-18（3,045） |
| 931643 | 科创创业50 | 中证科创创业50指数 | 中证指数有限公司 | 雪球 `CSI931643` | 931643 | 2021-06-01（1,351） |
| 000918 | 沪深300成长 | 沪深300成长指数 | 中证指数有限公司 | 雪球 `SH000918` | 000918 | 2008-01-21（4,599） |
| 000852 | 中证1000 | 中证1000指数 | 中证指数有限公司 | 雪球 `SH000852` | 000852 | 2014-10-17（2,964） |

> 腾讯 K 线端点：`https://web.ifzq.gtimg.cn/appstock/app/fqkline/get?param={symbol},day,{start},{end},{count},qfq`（Referer `https://gu.qq.com/`，取 `qfqday` 或 `day` 行 `[date, open, close, high, low, volume]`，单次最多约 2,000 根，`GetTencentHistoryAsync` 按 7 年分块从 `end` 向 `start` 合并去重）。本轮探测：中证接口对 399006 / 399673 返回空数组（深证指数不在中证接口内），故这两只改走腾讯；易方达指数直通车 `index_valuation_percentile_{code}.json` / `index_dividend_ratio_{code}.json` 对六只均返回 200。

**成长估值权重、方向与排序（v1.25.0 框架占位口径：沿用红利六项，合计 100%；待成长专属指标与权重确定后替换）**

| 界面顺序 | 指标（键） | 方向 | 占位权重 | 热度换算 |
| --- | --- | --- | --- | --- |
| 1 | 股息率（`dividend_yield`） | 越高越冷（100 − 分位） | 25% | 100 − 股息率历史分位 |
| 2 | PE（`pe`） | 越高越热 | 25% | 相对近 10 年中位数偏离，±30% 映射 0–100 |
| 3 | 股债利差（`spread`） | 越高越冷（100 − 分位） | 20% | 100 − 利差历史分位（利差 = 1 ÷ PE × 100 − 10 年期国债收益率） |
| 4 | PB（`pb`） | 越高越热 | 20% | PB 历史分位 |
| 5 | 估值位置（`valuation_position`） | 越高越热 | 5% | PE 近 10 年分位 |
| 6 | 年线偏离率（`ma_deviation`） | 越高越热 | 5% | `50 + 偏离率 ÷ 20 × 50`，截断 0–100 |
| 合计 | — | — | **100%** | — |

**实测读数（2026-12-24 14:09，估值数据截至 2026-12-23，盘中）**

- 页面状态：`active=True; title='成长研究工作台'; tagline='成长指数 · 走势 · 估值 · 温度计'; busy=False; badge='实时快照'; snapshot='数据源快照  2026-12-24 14:09'; fetched='本机快照  2026-12-24 14:09:10'; cards=6; withData=6/6; live=6/6; intradayCharts=6/6; error=''; notice=''`。
- 分时卡（`QA growth cards`）：创业板指 **2231.62**、科创50 **1248.02**、创业板50 **2171.94**、科创创业50 **1482.82**、沪深300成长 **3906.69**、中证1000 **6055.78**。

| 指数（估值 / 温度计共享） | 综合温度 | 档位 | 可用项 | 六项分项（值 · 分位 · 热度 · 权重 · 贡献） |
| --- | --- | --- | --- | --- |
| 创业板指 399006（默认估值指数） | **3.9°** | 冰点 · 极度低估 | 6/6 | 股息率 1.38%（近10年分位 96% · 4° · 25% · 0.9°）、PE 25.81（近10年分位 3% · 0° · 25% · 0.0°）、股债利差 2.35%（近10年分位 100% · 0° · 20% · 0.0°）、PB 3.70（近10年分位 14% · 14° · 20% · 2.8°）、估值位置 3%（很低 · PE 25.81 · 3° · 5% · 0.2°）、年线偏离率 −32.33%（近10年分位 0% · 0° · 5% · 0.0°） |
| 科创50 000688（切换验证） | **41.9°** | 中性 | 6/6 | 股息率 0.18%（99°）、PE 40.77（0°）、股债利差 0.93%（0°）、PB 7.09（82°）、估值位置 10%（10°）、年线偏离率 −18.57%（4°） |
| **综合（六只等权）** | **17.6°** | **冰点 · 极度低估** | 6/6 | 分项（权重均 16.7%）：创业板指 3.9° / 0.6°、科创50 41.9° / 7.0°、创业板50 1.4° / 0.2°、科创创业50 25.3° / 4.2°、沪深300成长 17.0° / 2.8°、中证1000 15.9° / 2.6° |

- 估值区块日志：`QA growth valuation index=399006; verdict='创业板指（399006）综合温度 3.9° · 冰点 · 极度低估（6/6 项指标可用）'; date='估值数据截至 2026-12-23'; fetch='估值更新  2026-12-24 14:09:08'; indicators=6; available=6; cardKeys='dividend_yield,pe,spread,pb,valuation_position,ma_deviation'`；切到 000688：`verdict='科创50（000688）综合温度 41.9° · 中性（6/6 项指标可用）'; available=6`，随后切回 399006。
- 指标详情弹窗（399006 股息率）：`open=True; name='股息率'; value='1.38%'; percentile='近10年分位 96%'; heat='热度 4°'; window='近10年窗口（2016-12-23 起）：最低 0.30%  ·  中位 0.63%  ·  最高 1.78%  ·  样本 2,428 交易日'; range='近10年 · 2016-12 至 2026-12  ·  2,428 交易日'; stats='区间最高 1.78%（2024-09-23）  ·  最低 0.30%（2021-06-11）  ·  均值 0.73%'; points=2428`；脚注含“热度 4° × 有效权重 25% = 对指数温度的贡献 0.9°”。
- 成长温度计「综合」：`score='17.6°'; zone='冰点 · 极度低估'; verdict='成长冰点 · 极度低估'; components=6; historyPoints=2429; historyRange='2016-12 至 2026-12  ·  2,429 个交易日'; historyStats='区间最高 83.4°（2020-07-13）  ·  最低 3.8°（2024-02-02）  ·  均值 38.6°'; coldThreshold='40°'; badge='指标加权 · 实时估值'`。
- 成长温度计单指数 399006：`score='3.9°'; zone='冰点 · 极度低估'; verdict='创业板指 冰点 · 极度低估'; components=6; historyPoints=2428; historyRange='2016-12 至 2026-12  ·  2,428 个交易日'`，随后切回「综合」。
- 回归读数：红利估值默认 H30269 `综合温度 75.4° · 偏热 · 高估（6/6 项指标可用）`、温度计综合 80.1°、`notice=''; error=''`；窄屏红利 `indicators=6; temperature='80.1°'; temperatureChips=7`；黄金 `score='51.5°'; zone='中性'; components=11; historyPoints=2335; historyStats='区间最高 83.9°（2020-08-05）  ·  最低 20.9°（2022-10-20）  ·  均值 58.9°'`；窄屏 1240×820 黄金 `valuationRows=11/11; temp='51.5°'; historyPoints=2335; coldThreshold='40°'`。
- `settings.json` 验收后：`DrawdownThresholdPct / BondThermometerColdThreshold / DividendThermometerColdThreshold / GoldThermometerColdThreshold / GrowthThermometerColdThreshold` 均为 40。

### 实现要点（v1.25.0）

- **Core 目录与模型**：`Models/GrowthModels.cs` 新增 `GrowthIndexCatalog.All`（六只 `DividendIndexInfo`，含 `EfIndexCode`）与 `Get(id)`（未知 id 抛 `ArgumentException`）；`Models/DividendModels.cs` 的 `DividendIndexProvider` 新增 `Tencent`。
- **Core 数据源**：`Data/DividendIndexClient.cs` 新增常量 `TencentKlineUrl / TencentChunkYears = 7 / TencentMaxBars = 2000`；`GetHistoryAsync` 的 switch 增加 `DividendIndexProvider.Tencent => GetTencentHistoryAsync(...)`；`GetTencentHistoryAsync` 按 7 年分块请求并合并升序；`ParseTencentKline(JsonElement root, string symbol, DateTime start, DateTime end)` 为 `public static` 便于测试，校验 `data.<symbol>` 数组、行 `[date, open, close, …]`、`0 < close ≤ 1_000_000`、按区间过滤、去重保最后、升序。
- **Core 分析门面**：`Analytics/GrowthValuationAnalytics.cs` 转发 `ZoneUnavailable / ZoneUnavailableLabel / WeightValuationPosition / WeightDividendYield / WeightSpread / WeightMaDeviation / WeightPe / WeightPb / PeScale / MaScalePct / PercentileYears / MaWindow / MinimumWeightForTemperature / ComponentCatalog`，`Evaluate / Summarize / BuildCompositeHistory / ZoneKeyFor / ZoneLabelFor / WindowLabel` 全部委托 `DividendValuationAnalytics`；类注释说明框架阶段占位与替换点。
- **App 数据层**：`Services/AppSettings.cs` 新增 `GrowthThermometerColdThreshold = 40`；`Services/CacheService.cs` 新增 `LoadGrowthSeries / SaveGrowthSeries`（`growth-{indexId}.json`）与 `LoadGrowthValuations / SaveGrowthValuations`（`growth-valuations.json`，加载即标 `IsFromCache = true`）；`Services/GrowthSession.cs` 由 `DividendSession` 改写（`HistoryStart = 2012-01-01`、`IncrementalLookbackDays = 21`、`RefreshAllAsync / RefreshHistoryAsync / RefreshRealtimeAsync / RefreshIntradayAsync / EnsureIntradayFreshAsync / RefreshAsync`、估值来源“易方达指数直通车（PE / PB / 股息率）”、提示文案全部“成长”化）。
- **App 界面**：`ViewModels/GrowthViewModel.cs`、`Views/GrowthView.xaml`（729 行）、`Views/GrowthView.xaml.cs` 新增；`App.xaml` 注册 `DataTemplate`；`App.xaml.cs` 创建 `GrowthSession` 并传入 `MainViewModel`；`MainViewModel.cs` 接线 `GrowthSectionKey / Growth / IsGrowthSection / WorkspaceTitle / WorkspaceTagline / RefreshCommand / SelectSectionAsync / 3 小时历史刷新 / AutoRefreshActivePageAsync`；`MainWindow.xaml` 第 4 个导航项、侧栏说明与版本行。
- **QA 脚本（`ScreenshotRunner.cs`）**：`RunAsync` 在 `CaptureGoldAsync` 后调用 `CaptureGrowthAsync`；`CaptureGrowthAsync` 记录成长页状态与六张分时卡、成长估值 verdict / 日期 / 更新时间 / 六卡顺序与各行、切换 000688 后切回 399006、点击首张指标卡（股息率）验证详情弹窗并关闭、温度计综合状态与六分项、单指数 399006 后切回综合，最后切回债券页；截图 `13-growth-cards.png`、`13-growth-valuation.png`、`13-growth-valuation-detail.png`、`13-growth-temperature.png`、`13-growth-temperature-history.png`。
- **测试**：`tests/BondWeather.Core.Tests/CoreTests.cs` 的 `DividendIndexTests` 新增 3 项（`Growth_catalog_lists_six_growth_indices_and_routes_data_sources`、`Tencent_kline_json_parses_daily_closes_in_range`、`Growth_valuation_facade_uses_the_six_indicator_framework_defaults`）；`dotnet test -c Release` **91 通过 / 0 失败 / 0 跳过 / 0 警告**。
- **版本**：`1.25.0` / FileVersion `1.25.0.0`（`build.ps1`、`BondWeather.App.csproj`、`MainWindow.xaml` 侧栏版本行同步）。

### 最终构建验收（v1.25.0）

| 项目 | 结果 |
| --- | --- |
| 单元测试 | `dotnet test -c Release`：91 通过 / 0 失败 / 0 跳过 / 0 警告 |
| 发布 | 删除 `bin/obj` 与旧 `dist\BondWeather.exe` 后两次干净发布（`dotnet publish` 与 `build.ps1` 相同参数），结果一致 |
| 产物 | `dist\BondWeather.exe` 63,429,269 字节，SHA-256 `82142AF4A622EA1BAC0590BA9DD0DF7E422EA5BEE2E21A0531D7E35CB3A75317` |
| 自动验收 | `--screenshots artifacts\qa_v1250` 退出码 0，无 `last-error.log`；`runner.log` 279 行无非空 error / notice；87 张 PNG + `runner.log` + `qa-drawdown.csv` 共 89 个文件 |
| 成长读数 | 6/6 有数据、6/6 实时、6/6 分时；估值默认 399006 3.9°「冰点 · 极度低估」（6/6，六卡 25/25/20/20/5/5）、切 000688 41.9°「中性」；详情弹窗股息率 1.38% / 96% / 4° / 窗口 0.30–0.63–1.78% / 2,428 交易日；温度计综合 17.6°「冰点 · 极度低估」、历史 2,429 点（最高 83.4°（2020-07-13） / 最低 3.8°（2024-02-02） / 均值 38.6°），单指数 399006 3.9°、历史 2,428 点；寒冷刻度 40° |
| 回归 | 红利 H30269 估值 75.4° / 温度计综合 80.1°、窄屏 `indicators=6; temperature='80.1°'`；黄金 51.5° / 11 项 / 2,335 点 / 窄屏 `1240x820` 正常；`settings.json` 新增 `GrowthThermometerColdThreshold: 40` 并保持 40 |
| 截图更新 | `docs/screenshots` 共 98 张：本次刷新 82 张 + 新增 `13-growth-cards.png`、`13-growth-valuation.png`、`13-growth-valuation-detail.png`、`13-growth-temperature.png`、`13-growth-temperature-history.png` 5 张 |

### 已知说明（v1.25.0）

- **框架阶段**：成长板块的估值与温度口径为占位默认值——完全沿用红利六项指标、方向、权重（25 / 25 / 20 / 20 / 5 / 5）与 10 年滚动窗口；待用户给出成长专属指标与权重后，只需修改 `GrowthValuationAnalytics` 门面与 `GrowthIndexCatalog` 目录（必要时补数据抓取），界面、缓存键与 QA 脚本无需重写。界面内已明确标注“当前为成长板块框架的默认口径”。
- **指数目录为暂定**：六只（创业板指、科创50、创业板50、科创创业50、沪深300成长、中证1000）由本轮探测可用数据源后暂定，可替换为其他成长指数；399006 / 399673 日线来自腾讯公开 K 线（中证接口不覆盖深证指数），其余四只来自中证官方接口；000688 / 931643 等估值历史短于 10 年，分位与窗口按全部可得数据计算并在界面标注实际窗口（如 000688 样本 1,558 交易日）。
- **股债利差依赖本机缓存**：10 年期国债收益率取自 `cache\ten-year-yield.json`（由债券 / 红利页刷新写入）；成长页首次在全新环境打开且尚未生成该文件时，股债利差缺失、该指数按其余五项归一化，待债券 / 红利页刷新写入后恢复 6/6。
- **探测环境限制（非应用缺陷）**：本轮用 curl 直连雪球返回 `403 Forbidden. Seek IP Blacklisted.`、CNBC 返回 403，属无匿名会话 cookie 的探测环境限制；应用内 `DividendQuoteClient` 带 `CookieContainer` 与会话初始化，验收实测成长 6/6 实时、6/6 分时正常。
- **读数时点**：盘中 14:06–14:09 的成长分时点位与估值读数（估值截至 2026-12-23）为时点数据；399006 年线偏离率 −32.33% 与 PE 分位 3% 等读数反映 2026 年行情，仅用于说明口径，不构成投资建议。
- 本轮仅本地提交，未推送 GitHub（用户未要求推送）。

---

# 历史验收记录 · v1.24.0

验收时间：2026-12-24（北京时间 11:31–11:33，盘中，估值数据截至 2026-12-23）
验收构建：`dist\BondWeather.exe`，63,402,841 字节
SHA-256：`9960006FE958E6B437BA51C53937373BA4F35D123C5398B925AB878754A0568E`
环境：Windows x64，.NET 9 SDK 9.0.302；WPF Release 自包含单文件发布。

## v1.24.0 本轮需求验收（红利估值权重再分配并删除 ROE）

| 本次指令 | 实现与验证 |
| --- | --- |
| 1. 估值位置给 5% 的权重 | `DividendValuationAnalytics.WeightValuationPosition = 5`（v1.23.0 为 20%）；`ComponentCatalog` 排第 5，`IndicatorCatalog` 同步；实测 H30269 估值位置 79%（偏高 · PE 9.21）→ 热度 79° × 5% = 贡献 4.0°，指标卡与温度计分项 Role「越高越热 · 权重 5%」。 |
| 2. 股息率给 25% 权重 | `WeightDividendYield = 25`（v1.23.0 为 20%）；排序第 1；H30269 股息率 4.37% · 近10年分位 41% → 热度 59° × 25% = 14.7°，Role「越高越冷 · 权重 25%」。 |
| 3. 股债利差给 20% 权重 | `WeightSpread = 20`（不变）；排序第 3；H30269 股债利差 9.34% · 近10年分位 21% → 热度 79° × 20% = 15.8°，Role「越高越冷 · 权重 20%」。 |
| 4. 年线偏离率给 5% | `WeightMaDeviation = 5`（v1.23.0 为 15%）；排序第 6；H30269 年线偏离率 +2.43% · 近10年分位 48% → 热度 56° × 5% = 2.8°，Role「越高越热 · 权重 5%」。 |
| 5. PE 给 25% 权重 | `WeightPe = 25`（v1.23.0 为 10%）；排序第 2；H30269 PE 9.21 · 近10年分位 79% → 热度 100° × 25% = 25.0°，Role「越高越热 · 权重 25%」。 |
| 6. PB 给 20% 权重 | `WeightPb = 20`（v1.23.0 为 10%）；排序第 4；H30269 PB 0.88 · 近10年分位 66% → 热度 66° × 20% = 13.1°，Role「越高越热 · 权重 20%」。 |
| 7. 删除 ROE 这个指标 | **模型**：删除 `WeightRoe`、`DividendValuationMetrics.RoeStats`、`DividendSeriesBundle.RoeSeries`、`DividendValuationRaw.RoeSeries`；`Evaluate` 不再计算 ROE、候选列表去掉 `("roe","ROE",…)`、`AvailableWeight = availableWeight`（去掉原“仅缺 ROE 记 100”的特殊分支）；`BuildTemperatureHistory` 去掉 roe 参数与 `Add(WeightRoe, …)`；`ComponentCatalog` 去掉 roe。**抓取**：`EfIndexValuationClient.GetSeriesAsync` 只请求 `index_valuation_percentile_{code}.json` 与 `index_dividend_ratio_{code}.json`，不再请求 `index_financial_indicator_{code}.json` 并删除 `ParseFinancialIndicator`；`XushiluValuationClient` 注释同步。**会话**：`DividendSession` 去掉 roe 合并，来源统一为“易方达指数直通车（PE / PB / 股息率）”。**视图**：`DividendViewModel.IndicatorCatalog` 6 项、`StatsFor` / `FormatValue` 去掉 roe、`AvailableBaseWeight` 注释更新、`ValuationNote` / `ValuationSourceText` / `TemperatureSource` / verdict 去掉“无 ROE 归一化”，`DividendView.xaml` 5 处文案改为“六项指标加权”与新权重表，`ChartModels.cs` 注释去掉 ROE。**QA**：`ScreenshotRunner` 第二个详情弹窗由 ROE 改为股债利差（`spread`），并新增 `OpenValuationDetailCommand.Execute("roe")` 被拒绝检查，实测 `removed-roe open=False; detail=null`。**测试**：`EfIndex_parsers_read_pe_pb_dividend_yield_and_roe_series` 更名 `EfIndex_parsers_read_pe_pb_and_dividend_yield_series`，删除 ROE 解析断言。六只指数均 6/6 项可用、`AvailableWeight = 100`，v1.23.0 的无 ROE 六项归一化（有效权重 21% / 21% / 21% / 16% / 11% / 11%）随之取消。 |
| 8. 六项合计与归一化 | 5 + 25 + 20 + 5 + 25 + 20 = **100%**（`WeightValuationPosition + WeightDividendYield + WeightSpread + WeightMaDeviation + WeightPe + WeightPb`）；缺失项仍自动剔除并按其余可用指标权重归一化，可用权重合计不足 40 的指数不出温度；综合温度仍为六只指数按可用权重加权平均（各 100%，即等权，分项权重 16.7%）。 |
| 9. GitHub | 本轮用户未要求推送；仅本地提交，未推送 GitHub。 |

**红利六项权重、方向与排序（v1.24.0）**

| 界面顺序 | 指标（键） | 方向 | 权重 | 热度换算 |
| --- | --- | --- | --- | --- |
| 1 | 股息率（`dividend_yield`） | **越高越冷**（100 − 分位） | **25%** | 100 − 股息率历史分位 |
| 2 | PE（`pe`） | 越高越热 | **25%** | 相对近 10 年中位数偏离，±30% 映射 0–100 |
| 3 | 股债利差（`spread`） | **越高越冷**（100 − 分位） | **20%** | 100 − 利差历史分位 |
| 4 | PB（`pb`） | 越高越热 | **20%** | PB 历史分位 |
| 5 | 估值位置（`valuation_position`） | 越高越热 | **5%** | PE 近 10 年分位 |
| 6 | 年线偏离率（`ma_deviation`） | 越高越热 | **5%** | `50 + 偏离率 ÷ 20 × 50`，截断 0–100 |
| 合计 | — | — | **100%** | — |

> 同权重保持模型候选顺序：股息率在 PE 前、估值位置在年线偏离率前。v1.23.0 的七项（估值位置 20 / 股息率 20 / 股债利差 20 / 年线偏离率 15 / PE 10 / PB 10 / ROE 5）已废止。

**实测读数（2026-12-24 11:32，估值数据截至 2026-12-23，盘中）**

| 指数（估值 / 温度计共享） | 综合温度 | 档位 | 可用项 | 六项分项（值 · 分位 · 热度 · 权重 · 贡献） |
| --- | --- | --- | --- | --- |
| 中证红利低波 H30269 | **75.4°** | 偏热 · 高估 | 6/6 | 股息率 4.37%（近10年分位 41% · 59° · 25% · 14.7°）、PE 9.21（79% · 100° · 25% · 25.0°）、股债利差 9.34%（21% · 79° · 20% · 15.8°）、PB 0.88（66% · 66° · 20% · 13.1°）、估值位置 79%（偏高 · PE 9.21 · 79° · 5% · 4.0°）、年线偏离率 +2.43%（48% · 56° · 5% · 2.8°） |
| 东证红利低波 931446 | 85.4° | 过热 · 极度高估 | 6/6 | 温度计分项 85° · 贡献 14.2° |
| 红利低波100 930955 | 73.9° | 偏热 · 高估 | 6/6 | 温度计分项 74° · 贡献 12.3° |
| 标普红利低波50 SPCLLHCP | **97.5°** | 过热 · 极度高估 | 6/6 | 股息率 4.09%（近5.1年分位 1% · 99° · 25% · 24.8°，样本 1,237）、PE 9.87（98% · 100° · 25% · 25.0°，样本 1,596）、股债利差 8.61%（2% · 98° · 20% · 19.5°）、PB 0.95（99% · 99° · 20% · 19.8°）、估值位置 98%（很高 · PE 9.87 · 98° · 5% · 4.9°）、年线偏离率 +7.26%（近2年分位 97% · 68° · 5% · 3.4°）；note 均为「数息路（平安指数口径） · 最新 2026-12-23」 |
| 中证A500红利低波 932422 | 68.4° | 偏热 · 高估 | 6/6 | 温度计分项 68° · 贡献 11.4° |
| 恒生港股通央企红利 HSSCSOY | **80.1°** | 过热 · 极度高估 | 6/6 | 股息率 5.32%（近3.5年分位 11% · 89° · 25% · 22.3°，样本 871）、PE 7.01（90% · 80° · 25% · 20.0°）、股债利差 12.74%（15% · 85° · 20% · 17.0°）、PB 0.65（69% · 69° · 20% · 13.8°）、估值位置 90%（很高 · PE 7.01 · 90° · 5% · 4.5°）、年线偏离率 −0.10%（近2年分位 14% · 50° · 5% · 2.5°）；note 易方达指数直通车 · 样本 871 交易日 |
| **综合（六只等权）** | **80.1°** | **过热 · 极度高估** | 6/6 | 分项（权重均 16.7%）：中证红利低波 75.4° / 12.6°、东证红利低波 85.4° / 14.2°、红利低波100 73.9° / 12.3°、标普红利低波50 97.5° / 16.3°、中证A500红利低波 68.4° / 11.4°、恒生港股通央企红利 80.1° / 13.3° |

与 v1.23.0 对比（同一估值日 2026-12-23，v1.23.0 于 10:29 盘中记录）：H30269 73.2° → **75.4°**、931446 83.8° → **85.4°**、930955 74.6° → **73.9°**、SPCLLHCP 93.9° → **97.5°**、932422 76.5° → **68.4°**、HSSCSOY 79.1° → **80.1°**、综合 80.2° → **80.1°**。

- 综合历史（`BuildCompositeHistory`，观察区间默认近10年）：2,789 点，2016-12 至 2026-12，最高 96.3°（2017-04-12）· 最低 3.6°（2022-10-31）· 均值 46.9°；近5年 1,567 点（2021-12 起，最高 88.0°（2025-11-12）· 最低 3.6° · 均值 50.8°）；全部 3,524 点（2013-12 至 2026-12，最高 99.9°（2015-06-08）· 最低 3.6° · 均值 50.3°）。
- 单指数历史：H30269 2,429 点（2016-12 起，最高 99.0°（2018-01-23）· 最低 1.4°（2022-10-31）· 均值 43.9°）；SPCLLHCP 1,595 点（2021-11 起，最高 99.0°（2024-12-30）· 最低 6.6° · 均值 70.1°）；HSSCSOY 870 点（2023-06 起，最高 99.8°（2025-11-12）· 最低 11.2° · 均值 76.2°）。
- 页面数据状态：`badge='实时快照'`、6/6 只估值有数据、6/6 只实时、5/6 只分时（SPCLLHCP 无分时）、`valuationChips=6`、`temperatureChips=7`、`error=''`、`notice=''`；页内刷新后 `done=True; withData=6/6; live=6/6; charts=5; badge='实时快照'; valuation='估值数据截至 2026-12-23'; valuationVerdict='中证红利低波（H30269）综合温度 75.4° · 偏热 · 高估（6/6 项指标可用）'; valuationIndex=h30269; indicators=6; temperatureIndex=composite; temperature='80.1°'; temperatureVerdict='红利过热 · 极度高估'; notice='有 4 只红利指数未更新成功，已保留最近一次可用数据。'; error=''`。

### 实现要点（v1.24.0）

- **Core（`DividendValuationAnalytics.cs`）**：权重常量改为 `WeightValuationPosition = 5`、`WeightDividendYield = 25`、`WeightSpread = 20`、`WeightMaDeviation = 5`、`WeightPe = 25`、`WeightPb = 20`，删除 `WeightRoe`；`DividendValuationMetrics` 删除 `RoeStats`；`ComponentCatalog`（权重降序）为 `("dividend_yield","股息率",25)`、`("pe","PE",25)`、`("spread","股债利差",20)`、`("pb","PB",20)`、`("valuation_position","估值位置",5)`、`("ma_deviation","年线偏离率",5)`；`Evaluate` 去掉 roe 序列、计算、候选与 `RoeStats` 赋值，`AvailableWeight = availableWeight`；`BuildTemperatureHistory(pe, pb, dy, spread, ma)` 去掉 roe 参数、窗口去重与 `Add(WeightRoe, …)`；类注释与 `MinimumWeightForTemperature = 40`、`PeScale = 0.30`、`MaScalePct = 20` 等其余常量不变。
- **Core（模型 / 抓取）**：`DividendValuationModels.cs` 的 `DividendSeriesBundle`、`DividendValuationRaw` 删除 `RoeSeries`，`HasAny` 去掉 Roe 项；`EfIndexValuationClient.cs` 的 `GetSeriesAsync` 不再请求 `index_financial_indicator_{code}.json`、删除 `ParseFinancialIndicator`，注释改为两份静态 JSON（valuationTask + dividendTask）；`XushiluValuationClient.cs` 注释去掉 ROE 说明。
- **App（会话 / 视图模型 / 界面）**：`DividendSession.cs` 去掉 roe 合并与 `RoeSeries` 赋值，来源统一“易方达指数直通车（PE / PB / 股息率）”；`DividendViewModel.cs` 的 `IndicatorCatalog.All` 改为 6 项（`dividend_yield, pe, spread, pb, valuation_position, ma_deviation`，权重引用常量），`StatsFor` / `FormatValue` 去掉 roe，`AvailableBaseWeight` 注释更新，`_valuationNote` 改为六项权重与降序说明，`_temperatureComment` / `ZoneInfo` 去掉 ROE 措辞，`ValuationSourceText` / `TemperatureSource` 改为“六项权重合计 100%（股息率 25%、PE 25%、股债利差 20%、PB 20%、估值位置 5%、年线偏离率 5%）”，`RebuildValuationView` verdict 仅保留 `（{available}/{IndicatorCatalog.All.Count} 项指标可用）`，缺失 Note 统一为 `$"{sourceName} · 暂无公开数据"`，综合温度分项 Hint 改为“六项指标合成单指数温度”；`DividendView.xaml` 5 处文案更新（“六项指标加权”、温度计说明权重表、口径说明去掉 ROE 并注明“ROE 已于 v1.24.0 从模型中移除”）；`Controls/ChartModels.cs` 注释去掉 ROE。
- **QA 脚本（`ScreenshotRunner.cs`）**：注释同步为六项 25 / 25 / 20 / 20 / 5 / 5；第二个指标详情弹窗改为 `OpenValuationDetailCommand.Execute("spread")`（`12-dividend-valuation-detail-spread.png`，日志 `detail spread open=True … 热度 79° × 有效权重 20% = 对指数温度的贡献 15.8°`）；删除原 `spcllhcp-roe` 流程，改为 `OpenValuationDetailCommand.Execute("roe")` 后记录 `removed-roe open=False; detail=null` 并切回 h30269。
- **版本**：`1.24.0` / FileVersion `1.24.0.0`（`build.ps1`、`BondWeather.App.csproj`、`MainWindow.xaml` 侧栏版本行同步）。
- **测试**：`tests/BondWeather.Core.Tests/CoreTests.cs` 更新 6 项红利相关测试并重命名 EfIndex 解析测试（详见 README「测试与质量记录」）；`dotnet test -c Release` **88 通过 / 0 失败 / 0 跳过 / 0 警告**（用例数与 v1.23.0 相同）。

### 最终构建验收（v1.24.0）

| 项目 | 结果 |
| --- | --- |
| 单元测试 | `dotnet test -c Release`：88 通过 / 0 失败 / 0 跳过 / 0 警告 |
| 发布 | 删除 `bin/obj` 与旧 `dist\BondWeather.exe` 后两次干净发布（`dotnet publish` 与 `build.ps1` 相同参数），结果一致 |
| 产物 | `dist\BondWeather.exe` 63,402,841 字节，SHA-256 `9960006FE958E6B437BA51C53937373BA4F35D123C5398B925AB878754A0568E` |
| 自动验收 | `--screenshots artifacts\qa_v1240` 退出码 0，无 `last-error.log`；`runner.log` 256 行（257 行含末尾空行）无非空 error；82 张 PNG + `runner.log` + `qa-drawdown.csv` 共 84 个文件 |
| 红利读数 | 估值默认 H30269 75.4°（6/6）、SPCLLHCP 97.5°（6/6）、HSSCSOY 80.1°（6/6），六卡顺序 股息率 / PE / 股债利差 / PB / 估值位置 / 年线偏离率（25/25/20/20/5/5）；温度计综合 80.1°「过热 · 极度高估」，历史 2,789 点（最高 96.3° / 最低 3.6° / 均值 46.9°） |
| 黄金页回归 | `score='51.1°'; components=11; historyPoints=2335; historyStats='区间最高 83.9°（2020-08-05）  ·  最低 20.9°（2022-10-20）  ·  均值 58.9°'`；寒冷刻度 40° → 30° → 40°；刷新 `valuationRows=11/11; temp='51.1°'; historyPoints=2335; error=''; notice=''`；窄屏 `actual=1240x820; valuationRows=11/11; temp='51.1°'; historyPoints=2335; coldThreshold='40°'` |
| 截图更新 | `docs/screenshots` 共 93 张：本次刷新 82 张；新增 `12-dividend-valuation-detail-spread.png`（股债利差详情弹窗），删除已失效的 `12-dividend-valuation-detail-roe.png`；其余红利截图（估值 h30269 / spcllhcp / hsscsoy、温度计 composite / h30269 / spcllhcp / hsscsoy、历史区间、寒冷刻度、窄屏）已按六项新布局刷新 |

### 已知说明（v1.24.0）

- 本轮按用户指定权重重配六项并删除 ROE；方向、热度换算、缺失项重归一化、可用权重 40 门槛与综合温度算法不变。股息率与股债利差为“越高越冷”（100 − 分位）；PE 相对 10 年中位 ±30% 线性、年线偏离率 ±20% 线性、估值位置与 PB 取分位。
- 红利估值与温度计默认截图为 H30269（75.4°）；SPCLLHCP 97.5°、HSSCSOY 80.1° 均为 6/6 项可用，不再出现缺项或“— / 样本不足”。
- 页内刷新时 `notice='有 4 只红利指数未更新成功，已保留最近一次可用数据。'`：短时间多次运行触发中证 / 国债接口 403 限流，属已知数据源边界（`error=''`，估值与温度读数正常）。
- 验收环境曾把 `%LOCALAPPDATA%\BondWeather\settings.json` 的 `DividendThermometerColdThreshold` 留为 30（上一轮末尾写入）；已修正为默认 40 并重跑 `--screenshots`，最终 `12-dividend-temperature.png` 与 `12-dividend-temperature-cold30.png` 分别为 40° 与 30°，验收后恢复 40°。
- 本轮仅本地提交，未推送 GitHub（用户未要求推送）。

---

# 历史验收记录 · v1.23.0

验收时间：2026-12-24（北京时间 10:29–10:30，盘中，估值数据截至 2026-12-23）
验收构建：`dist\BondWeather.exe`，63,403,617 字节
SHA-256：`699F382CE7284B7A81A73379BC128B9F46323C59AB0A1833BB1D9EE05BAC5AC8`
环境：Windows x64，.NET 9 SDK 9.0.302；WPF Release 自包含单文件发布。

## v1.23.0 本轮需求验收（红利估值与红利温度计改为黄金同款 UI）

| 本次指令 | 实现与验证 |
| --- | --- |
| 1. 红利的估值板块参考黄金估值同款 UI 设计 | `DividendView.xaml` 估值区块由“六只指数 × 七列”宽表重写为黄金同款：3 列 `UniformGrid` `ClickableCardButtonStyle` 指标卡（Border `#FBFCFA`/`#E8EFEA`、Padding `13,10,13,9`、Margin `0,0,12,12`；卡内 Role 标签 `#F1F5F0` 9 号 `#5F7A62`、Name 13.5 SemiBold、大号值 21 Bold、分位标签 `#F3F7F4` 10 号 SemiBold `Accent`、热度 10.5、`HeatBar` 高 6px、Hint 10 号、Note 与“历史曲线 ›”）；上方 verdict 条（绿点 `#5F7D45` + `ValuationVerdictText` 12.5 SemiBold + 右侧 `ValuationDateText`），底部 `ValuationSourceText` / `ValuationFetchText`；空态“红利估值暂不可用”+ 原因；说明文本 `ValuationNote` 同步为七项权重与排列顺序。点击指标卡打开黄金同款指标详情弹窗（见第 4 行）。 |
| 2. 估值板块一次只显示一个指数的信息 | `DividendViewModel` 移除 `DividendValuationRowUi / ValuationRows`，新增 `DividendValuationIndicatorUi`（`Key / Name / Role / ValueText / PercentileText / HeatText / HeatScore / Note / Hint / Accent / HasValue`）、`DividendValuationDetailUi`；`ValuationIndicators` 一次只承载所选指数（默认中证红利低波 H30269）的 7 张指标卡，按权重从高到低：估值位置 20% → 股息率 20% → 股债利差 20% → 年线偏离率 15% → PE 10% → PB 10% → ROE 5%；无 ROE 的 SPCLLHCP、HSSCSOY 显示 6 张可用卡并注明“6/7 项指标可用，无 ROE 按其余六项归一化”，ROE 卡显示“— / 样本不足”（`HasValue=False`）。实测默认 `indicators=7`、`verdict='中证红利低波（H30269）综合温度 73.2° · 偏热 · 高估（7/7 项指标可用）'`，切到 `spcllhcp` 显示 6 张卡 + ROE 占位（`12-dividend-valuation-spcllhcp.png`）。 |
| 3. 可以在估值板块右上角切换不同指数 | 估值区块头部右列新增“切换估值指数” chips：`ValuationIndexOptions`（6 只：中证红利低波 H30269 / 东证红利低波 931446 / 红利低波100 930955 / 标普红利低波50 SPCLLHCP / 中证A500红利低波 932422 / 恒生港股通央企红利 HSSCSOY，`WrapPanel` 右对齐），`ChipRadioStyle`、`GroupName="DividendValuationIndex"`、`IsChecked="{Binding IsSelected, Mode=OneWay}"`、`SelectValuationIndexCommand`（参数 `Key`）；切换后 `ValuationIndicators`、`ValuationVerdictText`、`ValuationDateText`、`ValuationNote` 同步刷新，并关闭已打开的旧指标弹窗（清空 `ValuationDetail`）。实测 `valuationChips=6`；`SelectValuationIndexCommand("spcllhcp")` → 93.9°「过热 · 极度高估」、6/7 项；`SelectValuationIndexCommand("hsscsoy")` → 79.1°「偏热 · 高估」、6/7 项；切回 `h30269` 恢复 73.2°、7/7 项。 |
| 4. 红利估值指标详情弹窗（黄金同款） | 新增 `ValuationDetail` 弹窗（`IsValuationDetailOpen`，`Panel.ZIndex=25` 遮罩 `#99112632`，Border MaxWidth 1000，Padding `22,15,20,13`）：头部指数名称 20 Bold + Role 标签 + `IndexLine`（指数 · 市场 · 最新观测日），右侧圆角 pill（最新值 16 Bold `Accent` + `PercentileText` + `HeatText`）与「关闭」`OutlineButtonStyle`（`CloseValuationDetailCommand` 同时清空 `IsValuationDetailOpen`、`_valuationDetailKey`、`ValuationDetail`）；第二行 `WindowText`（固定近 10 年窗口最低 / 中位 / 最高 / 样本，不随观察区间变化）+ 右“观察区间” chips（`ValuationDetailRangeOptions`：近1年 / 近3年 / 近5年 / 近10年 / 全部，默认全部，`GroupName="DividendValuationDetailRange"`，`SelectValuationDetailRangeCommand`）；`ChartKind.Metric` 曲线（高 300px、无纵轴数字）+ 空态 `ChartMessage`；`RangeText` / `StatsText`（区间最高 / 最低 / 均值）+ 右提示；`Footnote`（含“热度 xx° × 有效权重 xx% = 对指数温度的贡献 xx°”）。实测 H30269 估值位置：Role「估值水平 · 正向计分（值越高温度越高：热度 = 分位）」、79%、「近10年分位 79%」、「热度 79°」、窗口 4.59 / 7.00 / 14.29 / 2,428 交易日；观察区间 全部 3,164（2013-12-19 起，均值 7.48）/ 近1年 243（2025-12-23 至 2026-12-23，最高 9.60（2026-11-20）/ 最低 7.59 / 均值 8.52）/ 近3年 726（2023-12-25 起，最低 5.49 / 均值 7.67）/ 近5年 1,212（2021-12-23 起，最低 4.59 / 均值 6.74）/ 近10年 2,428（2016-12-23 起，最高 14.29（2018-01-23）/ 最低 4.59（2022-11-03）/ 均值 7.59）；ROE 弹窗：Role「盈利质量 · 反向计分（值越高温度越低：热度 = 100 − 分位）」、8.99%、「近10年分位 2%」、「热度 98°」、窗口 8.99% / 10.42% / 14.40% / 41 报告期、区间 41 报告期（2016-09 至 2026-09）、贡献 4.9°；`spcllhcp` 下打开 `roe` 被拒绝（`spcllhcp-roe open=False; detail=null`）。 |
| 5. 红利温度计板块也参考黄金同款 UI | 温度计区块重写为黄金同款：verdict 横幅（`TemperatureZoneBrush` 背景圆角 15、左侧大号 verdict 25 Bold 白 + comment、右侧温度分数 32 Bold + `TemperatureScoreLabel`）；左 360px 仪表盘 Border（`ThermometerGauge Height=258`、0° 冰点 / 100° 过热标注、寒冷刻度线滑块 0–100 `IsSnapToTickEnabled` 绑定 `ColdThreshold` + 说明）；右分项组件列表 `ItemsControl TemperatureComponents`（`#FAFCFA`/`#E8EFEB`，Name 12.5 + Role 右对齐、值 19 Bold + 分位、热度、贡献、`HeatBar`、Hint）与空态；下方 `DividendTemperatureHistoryBlock`（标题「历史温度走势」+ 色条 + 副标题、右“观察区间” chips、`TimeSeriesChart Kind="Temperature" Height="228"`、`TemperatureHistoryRangeText` / `TemperatureHistoryStats`，`TemperatureHistoryRangeOptions`：近5年 / 近10年 / 全部，默认近10年）与 `TemperatureSourceLine`。实测「综合」`score='80.2°'; zone='过热 · 极度高估'; verdict='红利过热 · 极度高估'; scoreLabel='当前红利温度'; badge='指标加权 · 实时估值'; components=6`（六只指数各 16.7%：73.2 / 83.8 / 74.6 / 93.9 / 76.5 / 79.1°，贡献 12.2 / 14.0 / 12.4 / 15.6 / 12.8 / 13.2°）；历史 2,800 点（2016-12 至 2026-12，最高 95.3°（2017-04-13）· 最低 7.3°（2022-10-31）· 均值 49.9°），近5年 1,569 点（最高 86.8°（2025-11-12）· 均值 53.8°），全部 3,535 点（2013-12 至 2026-12，最高 99.1°（2015-06-08）· 均值 52.7°）；寒冷刻度滑块 30° → `coldThreshold changed='30°'; value=30; viaSlider=True; slider=30; chartThresholds='30'` → 恢复 40°。 |
| 6. 红利温度计右上角切换不同指数 | 温度计区块头部右列新增“切换温度计指数” chips：`TemperatureIndexOptions`（7 个：**综合** `composite` + 六只单指数，`GroupName="DividendTemperatureIndex"`，`SelectTemperatureIndexCommand`）；选「综合」时 `TemperatureComponents` 为六只指数的等权分项（名称 / 档位、当前温度、热度、权重 16.7%、贡献、说明），`TemperatureHistoryPoints` 来自 `DividendValuationAnalytics.BuildCompositeHistory`（日期并集，逐日用各指数 `Date ≤ 当日` 的最新温度按 `AvailableWeight` 加权平均）；选单指数时为该指数的七项（无 ROE 为六项）指标组件与逐日回溯历史，verdict / 仪表盘 / 分数标签（`当前指数温度`）同步切换，空态 `TemperatureEmptyText`。实测 `temperatureChips=7`；切 H30269 → 73.2°「偏热 · 高估」、`verdict='中证红利低波 偏热 · 高估'`、7 分项（贡献 15.8 / 11.7 / 15.8 / 8.4 / 10.0 / 6.6 / 4.9°）、历史 2,443 点（最高 96.4°（2017-06-27）· 最低 8.8° · 均值 47.8°）；SPCLLHCP → 93.9°、6 分项、历史 1,595 点（2021-11 起，最高 99.0° / 最低 3.2° / 均值 70.3°）；HSSCSOY → 79.1°、6 分项、历史 870 点（2023-06 起，最高 99.9°（2025-11-12）/ 最低 5.9° / 均值 76.2°）；切回「综合」恢复 80.2° 与 2,800 点。 |
| 7. 未改权重 / 算法 | `DividendValuationAnalytics` 七项基准权重 20 / 20 / 20 / 15 / 10 / 10 / 5（合计 100%）、方向与热度换算、借用权重 ≥ 40 才出温度、无 ROE 指数去掉 ROE 按 95 归一化（六项有效权重 20→21%、15→16%、10→11%）等口径全部不变；改动仅限：`DividendIndicatorStats` 增加 `WindowMin / WindowMax`；`ComponentCatalog` 顺序改为权重降序（估值位置 / 股息率 / 股债利差 / 年线偏离率 / PE / PB / ROE）；新增 `BuildCompositeHistory` 综合历史。 |
| 8. 排版约束 | 页面仍为 红利指数走势（六卡仅分时）/ 红利估值 / 红利温度计 / 口径说明 四段；1480×980 下估值 3 列 7 卡（无 ROE 为 3 列 6 卡）、温度计 360px 仪表盘 + 右侧分项、历史走势 228px 与寒冷刻度均完整；1240×820 窄屏下 `valuationIndex=h30269; indicators=7; valuationChips=6; temperatureIndex=composite; temperature='80.2°'; temperatureChips=7`，chips 自动换行不溢出，估值详情弹窗与单指数温度计正常（`13-narrow-dividend*.png`）。 |
| 9. GitHub | 本轮用户未要求推送；仅本地提交，未推送 GitHub。 |

**红利七项权重、方向与排序（v1.23.0：权重未改，仅改为权重降序展示）**

| 界面顺序 | 指标（键） | 方向 | 基准权重 | 无 ROE 指数有效权重 | 热度换算 |
| --- | --- | --- | --- | --- | --- |
| 1 | 估值位置（`valuation_position`） | 越高越热（分位） | 20% | 21% | PE 近 10 年分位 |
| 2 | 股息率（`dividend_yield`） | **越高越冷**（100 − 分位） | 20% | 21% | 100 − 股息率分位 |
| 3 | 股债利差（`spread`） | **越高越冷**（100 − 分位） | 20% | 21% | 100 − 利差分位 |
| 4 | 年线偏离率（`ma_deviation`） | 越高越热 | 15% | 16% | `50 + 偏离率 ÷ 20 × 50`，截断 0–100 |
| 5 | PE（`pe`） | 越高越热 | 10% | 11% | 相对近 10 年中位数偏离，±30% 映射 0–100 |
| 6 | PB（`pb`） | 越高越热 | 10% | 11% | PB 分位 |
| 7 | ROE（`roe`） | **越高越冷**（100 − 分位） | 5% | —（无 ROE 指数去掉） | 100 − ROE 分位 |
| 合计 | — | — | **100%** | 100% | — |

**实测读数（2026-12-24 10:29，估值数据截至 2026-12-23）**

| 指数（估值 / 温度计共享） | 综合温度 | 档位 | 可用项 | 关键分项（值 · 分位 · 热度） |
| --- | --- | --- | --- | --- |
| 中证红利低波 H30269 | 73.2° | 偏热 · 高估 | 7/7 | 估值位置 79%（79%）· PE 9.21（79%）· 估值位置热度 79°、PE 热度 100°、PB 0.88（66% · 66°）、股息率 4.37%（41% · 59°）、股债利差 9.34%（21% · 79°）、年线偏离率 +2.43%（48% · 56°）、ROE 8.99%（2% · 98°） |
| 东证红利低波 931446 | 83.8° | 过热 · 极度高估 | 7/7 | 温度计分项 84° · 贡献 14.0° |
| 红利低波100 930955 | 74.6° | 偏热 · 高估 | 7/7 | 温度计分项 75° · 贡献 12.4° |
| 标普红利低波50 SPCLLHCP | 93.9° | 过热 · 极度高估 | 6/7（无 ROE，按其余六项归一化） | 估值位置 98%（很高 · PE 9.87）98°（20%，有效 21%）、股息率 4.09%（近5.1年分位 1%）99°、股债利差 8.61%（近5.1年分位 2%）98°、年线偏离率 +7.26%（近2年分位 97%）68°（15%，有效 16%）、PE 9.87（近5.1年分位 98%）100°（10%，有效 11%）、PB 0.95（近5.1年分位 99%）99°、ROE「— / 样本不足」 |
| 中证A500红利低波 932422 | 76.5° | 偏热 · 高估 | 7/7 | 温度计分项 77° · 贡献 12.8° |
| 恒生港股通央企红利 HSSCSOY | 79.1° | 偏热 · 高估 | 6/7（无 ROE） | 估值位置 90%（很高 · PE 7.01）90°、股息率 5.32%（近3.5年分位 11%）89°、股债利差 12.74%（近3.5年分位 15%）85°、年线偏离率 −0.10%（近2年分位 14%）50°、PE 7.01（近3.5年分位 90%）80°、PB 0.65（近3.5年分位 69%）69°、ROE 缺失 |
| **综合（六只等权）** | **80.2°** | **过热 · 极度高估** | 6/6 | 分项（权重均 16.7%）：73.2° / 12.2°、83.8° / 14.0°、74.6° / 12.4°、93.9° / 15.6°、76.5° / 12.8°、79.1° / 13.2° |

- 综合历史（`BuildCompositeHistory`，观察区间默认近10年）：2,800 点，2016-12 至 2026-12，最高 95.3°（2017-04-13）· 最低 7.3°（2022-10-31）· 均值 49.9°；近5年 1,569 点（最高 86.8°（2025-11-12）· 最低 7.3° · 均值 53.8°）；全部 3,535 点（2013-12 至 2026-12，最高 99.1°（2015-06-08）· 最低 7.3° · 均值 52.7°）。
- 单指数历史：H30269 2,443 点（最高 96.4°（2017-06-27）· 最低 8.8° · 均值 47.8°）；SPCLLHCP 1,595 点（2021-11 起，最高 99.0° · 最低 3.2° · 均值 70.3°）；HSSCSOY 870 点（2023-06 起，最高 99.9°（2025-11-12）· 最低 5.9° · 均值 76.2°）。
- 页面数据状态：6/6 只估值有数据、6/6 只实时、5/6 只分时（SPCLLHCP 无分时）、`valuationChips=6`、`temperatureChips=7`、`error=''`、`notice=''`；页内刷新后 `done=True; withData=6/6; live=6/6; charts=5; badge='实时快照'; valuation='估值数据截至 2026-12-23'; valuationVerdict='…73.2°…'; valuationIndex=h30269; indicators=7; temperatureIndex=composite; temperature='80.2°'; temperatureVerdict='红利过热 · 极度高估'; notice=''; error=''`。
- 黄金页回归：`valuationRows=11/11; temp='50.8°'; historyPoints=2335; error=''; notice=''`，寒冷刻度 30° → 40° 正常。

### 实现要点（v1.23.0）

- **Core（`DividendValuationAnalytics.cs`）**：`DividendIndicatorStats` 新增 `WindowMin / WindowMax`（`ComputeStats` 中取窗口序列极值，`Empty` 为 null）；`ComponentCatalog` 顺序改为权重降序 `valuation_position(20), dividend_yield(20), spread(20), ma_deviation(15), pe(10), pb(10), roe(5)`；新增 `BuildCompositeHistory(metrics)`——筛选 `Temperature != null && AvailableWeight > 0 && TemperatureHistory.Count > 0` 的指数，日期并集排序，逐日推进各指数 `Date ≤ 当日` 的最新温度，按 `AvailableWeight` 加权平均并 `Clamp(0, 100)`。
- **ViewModel（`DividendViewModel.cs`）**：移除旧 `DividendValuationRowUi / ValuationRows / TemperatureIndexes / TemperatureDetail / DividendTemperatureIndexUi / OpenTemperatureDetailCommand / SelectTemperatureDetailRangeCommand`；新增 `DividendValuationIndicatorUi`、`DividendValuationDetailUi`、`DividendTemperatureComponentUi`；属性 `ValuationIndicators / HasValuation / ValuationVerdictText / ValuationNote / ValuationDateText / ValuationFetchText / ValuationSourceText / ValuationIndexId / IsValuationDetailOpen / ValuationDetail / TemperatureScore / HasThermometer / TemperatureZoneLabel / TemperatureZoneBrush / TemperatureScoreText / TemperatureScoreLabel / TemperatureVerdictText / TemperatureComment / TemperatureEmptyText / TemperatureBadgeText / TemperatureSourceLine / TemperatureComponents / HasTemperatureComponents / TemperatureIndexKey / TemperatureHistoryPoints / TemperatureHistoryRangeText / TemperatureHistoryStats / HasThermometerHistory / ColdThreshold / ColdThresholdText`；集合 `ValuationIndexOptions`（6）、`TemperatureIndexOptions`（composite + 6）、`TemperatureRangeOptions`（近5年 / 近10年 / 全部）、`ValuationDetailRangeOptions`（近1年 / 近3年 / 近5年 / 近10年 / 全部）；命令 `SelectValuationIndexCommand`、`SelectTemperatureIndexCommand`、`SelectTemperatureRangeCommand`、`OpenValuationDetailCommand`、`SelectValuationDetailRangeCommand`、`CloseValuationDetailCommand`（同时清空 `_valuationDetailKey` 与 `ValuationDetail`）；`RebuildValuationDetail` 生成详情内容（`RangeText = "{区间} · {起} 至 {止} · {n} {单位}"`）；无 ROE 指数请求 `roe` 直接忽略；`ZoneInfo` 默认分支改为「数据不足」。
- **界面（`DividendView.xaml`）**：整文件重写红利估值与温度计两区块（黄金同款 3 列指标卡、verdict 条、指标详情弹窗、verdict 横幅、360px 仪表盘 + 寒冷刻度滑块、分项组件列表、历史温度走势与观察区间、来源行、口径说明）；红利指数走势六卡与日线详情弹窗保持不变。
- **QA 脚本（`ScreenshotRunner.cs`）**：`CaptureDividendAsync` 重写为估值 chips 切换（h30269 → spcllhcp → hsscsoy → h30269）、指标卡顺序核对、估值详情弹窗与 5 个观察区间、ROE 弹窗与不可打开检查、温度计综合 / 单指数（h30269、spcllhcp、hsscsoy、composite）切换、历史观察区间（5y / all / 10y）、寒冷刻度 30° → 40°；`CaptureNarrowDividendAsync` 同步改为新 UI 检查；删除旧温度弹窗 / 估值宽表日志辅助方法。
- **版本**：`1.23.0` / FileVersion `1.23.0.0`（`build.ps1`、`BondWeather.App.csproj`、`MainWindow.xaml` 侧栏版本行同步）。
- **测试**：`tests/BondWeather.Core.Tests/CoreTests.cs` 新增 2 项——`Dividend_indicator_catalog_is_weight_descending_and_stats_carry_window_min_max`、`Dividend_composite_history_chains_each_index_and_matches_the_summary_score`；`dotnet test -c Release` **88 通过 / 0 失败 / 0 跳过 / 0 警告**。

### 最终构建验收（v1.23.0）

| 项目 | 结果 |
| --- | --- |
| 单元测试 | `dotnet test -c Release`：88 通过 / 0 失败 / 0 跳过 / 0 警告 |
| 发布 | 删除 `bin/obj` 与旧 `dist\BondWeather.exe` 后两次干净发布（`dotnet publish` 与 `build.ps1` 相同参数），结果一致 |
| 产物 | `dist\BondWeather.exe` 63,403,617 字节，SHA-256 `699F382CE7284B7A81A73379BC128B9F46323C59AB0A1833BB1D9EE05BAC5AC8` |
| 自动验收 | `--screenshots artifacts\qa_v1230` 退出码 0，无 `last-error.log`；`runner.log` 274 行无非空 error；82 张 PNG + `runner.log` + `qa-drawdown.csv` 共 84 个文件 |
| 红利读数 | 估值默认 H30269 73.2°（7/7）、SPCLLHCP 93.9°（6/7）、HSSCSOY 79.1°（6/7）；温度计综合 80.2°「过热 · 极度高估」，历史 2,800 点（最高 95.3° / 最低 7.3° / 均值 49.9°） |
| 截图更新 | `docs/screenshots` 共 93 张：本次刷新 82 张，新增 `12-dividend-valuation-{spcllhcp,hsscsoy}.png`、`12-dividend-valuation-detail-roe.png`、`12-dividend-temperature-{composite,h30269,spcllhcp,hsscsoy}.png`、`12-dividend-temperature-history-{5y,all}.png`、`13-narrow-dividend-temperature-h30269.png` 等；移除已失效的 7 张旧红利截图（`12-dividend-temperature-detail{,-5y,-all}.png`、`12-dividend-temperature-indexes.png`、`12-dividend-valuation-detail-spcllhcp.png`、`13-narrow-dividend-temperature-detail.png`、`13-narrow-dividend-temperature-indexes.png`） |

### 已知说明（v1.23.0）

- 本轮仅改界面与展示顺序，红利估值权重、方向、温度算法与数据源均未变；综合温度仍为六只指数等权平均，综合历史为按各指数可用权重复合（与当前综合温度口径一致）。
- 标普红利低波50 与恒生港股通央企红利无公开 ROE：估值一次显示 6 张可用卡 + ROE 占位卡，温度计为 6 个分项，权重按其余六项归一化（有效权重 21% / 21% / 21% / 16% / 11% / 11%）。
- 估值指标详情弹窗第二行始终为近 10 年窗口统计（最低 / 中位 / 最高 / 样本），右上角观察区间只截取曲线展示范围，不改变分位、中位与温度。
- 寒冷刻度线默认 40°，保存于 `settings.json` 的 `DividendThermometerColdThreshold`；验收后已恢复 40°。

---

# 历史验收记录 · v1.22.0

验收时间：2026-12-23（北京时间 17:54–17:55，盘中）
验收构建：`dist\BondWeather.exe`，63,403,477 字节
SHA-256：`971A2402432AEC64ABFE2F9C8012AA5FBA6F2378E9B95C395024F6DF05BFE87B`
环境：Windows x64，.NET 9 SDK 9.0.302；WPF Release 自包含单文件发布。


## v1.22.0 本轮需求验收（实际利率降至 10%、金价 / 开采成本升至 30%，并推送 GitHub）

| 本次指令 | 实现与验证 |
| --- | --- |
| 美债 10 年期实际利率权重降低到 10% | `RealYieldWeight = 0.10`；实测 2.86%（分位 99% → 热度 1°）× 10% = 贡献 0.1°。 |
| 金价 / 开采成本权重加到 30% | `GoldAiscRatioWeight = 0.30`；实测 1.87 倍（分位 75% → 热度 75°）× 30% = 贡献 22.6°。 |
| 其余九项权重不变 | 美元指数 15%、金油比 10%、金铜比 10%、长期趋势偏离度 10%、黄金实际价格分位 5%、GPR 3%、CFTC 3%、全球央行净购金 2%、黄金 ETF 资金流 2%；十一项合计仍为 **100%**，`AssignedWeightTotal = 1.00`、`UnassignedWeight = 0.00`。 |
| 分层合计 | 宏观定价环境 45% → **35%**（美元指数 15% + 金油比 10% + 实际利率 10%）；需求与避险环境 15% 不变；市场估值与交易状态 40% → **50%**（AISC 30% + 趋势偏离度 10% + 实际价格 5% + CFTC 3% + ETF 2%）。 |
| 界面排序同步 | `GoldViewModel.Catalog` 按权重降序重排（同权重保持原层内顺序）；`RebuildValuation` 与 `RebuildTemperature` 均按权重降序输出；3 列 `UniformGrid` 顺序：金价 / 开采成本 AISC 30% → 美元指数 15% → 美债 10 年期实际利率 10% → 金油比 10% → 金铜比 10% → 长期趋势偏离度 10% → 黄金实际价格分位 5% → 全球地缘政治风险 3% → CFTC 投机净多头 3% → 全球央行净购金 2% → 黄金 ETF 资金流 2%。 |
| 排版约束 | 金价走势 / 黄金估值 / 金价温度计三区块、估值 3 列 11 卡、温度计 11 条分项、详情弹窗、历史温度走势与寒冷刻度滑块结构均未改动，仅改权重、顺序与说明文本。 |
| 上传到 GitHub | 提交推送到 `origin/main`（`https://github.com/mazemecon/BondWeather.git`）。 |

**权重统计（v1.22.0：合计 100%，无未分配权重）**

| 界面顺序 | 层 | 指标（键） | 方向 | 权重 | 有效权重 |
| --- | --- | --- | --- | --- | --- |
| 1 | 第三层 黄金市场估值与交易状态（50%） | 金价 / 开采成本 AISC（`gold_aisc_ratio`） | 越高越热（分位） | **30%** | 30% |
| 2 | 第一层 黄金宏观定价环境（35%） | 美元指数（`dollar_index`） | 越低越热（100 − 分位） | 15% | 15% |
| 3 | 第一层 | 美债 10 年期实际利率（`real_yield`） | 越低越热（100 − 分位） | **10%** | 10% |
| 4 | 第一层 | 金油比（`gold_oil_ratio`） | 越高越热（分位） | 10% | 10% |
| 5 | 第二层 黄金需求与避险环境（15%） | 金铜比（`gold_copper_ratio`） | 越高越热（分位） | 10% | 10% |
| 6 | 第三层 | 长期趋势偏离度（`trend_deviation`） | 越高越热（分位） | 10% | 10% |
| 7 | 第三层 | 黄金实际价格分位（`real_gold_price`） | 越高越热（分位） | 5% | 5% |
| 8 | 第二层 | 全球地缘政治风险 GPR（`geopolitical_risk`） | **越高越冷**（100 − 分位） | 3% | 3% |
| 9 | 第三层 | CFTC 投机净多头（`cftc_net_long`） | 越高越热（分位） | 3% | 3% |
| 10 | 第二层 | 全球央行净购金（`central_bank_buying`） | **越高越冷**（100 − 分位） | 2% | 2% |
| 11 | 第三层 | 黄金 ETF 资金流（`etf_flow`） | 越高越热（分位） | 2% | 2% |
| 合计 | — | 11 项 | — | **100%** | 100% |

**实测读数（2026-12-23 17:54，现货黄金 3,604.73 美元/盎司）**

| 指标（按界面顺序） | 最新值 | 最新观测 | 近10年分位 | 热度 | 权重 | 贡献 | 窗口样本 |
| --- | --- | --- | --- | --- | --- | --- | --- |
| 金价 / 开采成本 AISC | 1.87 倍 | 2026-12-23 | 75% | 75° | 30% | 22.6° | 2,591 交易日 |
| 美元指数 | 125.88 | 2026-12-18 | 95% | 5° | 15% | 0.8° | 2,495 交易日 |
| 美债10年期实际利率 | 2.86% | 2026-12-22 | 99% | 1° | 10% | 0.1° | 2,499 交易日 |
| 金油比 | 44.06 | 2026-12-23 | 77% | 77° | 10% | 7.7° | 2,586 交易日 |
| 金铜比 | 661.27 | 2026-12-23 | 84% | 84° | 10% | 8.4° | 2,589 交易日 |
| 长期趋势偏离度 | +6.2% | 2026-12-23 | 31% | 31° | 10% | 3.1° | 2,591 交易日 |
| 黄金实际价格分位 | 2353.29 | 2026-11 | 89% | 89° | 5% | 4.4° | 120 月 |
| 全球地缘政治风险 | 119.0 | 2026-11 | 59% | **41°（反向）** | 3% | 1.2° | 121 月 |
| CFTC 投机净多头 | +168,557 手 | 2026-12-16 | 37% | 37° | 3% | 1.1° | 521 周 |
| 全球央行净购金 | +321.2 吨 | 2026-09 | 89% | **11°（反向）** | 2% | 0.2° | 41 季 |
| 黄金 ETF 资金流 | -9.2 吨 | 2026-11 | 38% | 38° | 2% | 0.8° | 121 月 |

- 综合温度 = Σ(有效权重 × 热度) = **50.5°「中性」**（v1.21.0 为 43.0°「中性」；AISC 权重提高使温度上行约 +7.5°）。
- 历史温度走势：`historyPoints=2334`，首点 2017-12-19 42.4°，末点 2026-12-23 50.5°（`matchesCurrent=True`）；`historyStats='区间最高 83.9°（2020-08-05）  ·  最低 20.9°（2022-10-20）  ·  均值 58.9°'`；近 5 年 1,293 点（最高 77.7°（2025-09-16） / 最低 20.9° / 均值 57.5°）。
- 详情弹窗：金价 / 开采成本 AISC（窗口最低 1.26 / 中位 1.59 / 最高 3.18 倍，全部 3,825 个交易日 2012-04 至 2026-12，贡献 22.6°）、央行净购金（全 67 季，窗口 41 季，反向计分，贡献 0.2°）、美债实际利率（全 5,997 点，窗口 2,499，贡献 0.1°）均正常；寒冷刻度 40° → 30° → 40° 切换正常。

### 实现要点（v1.22.0）

- **权重常量**：`GoldValuationAnalytics` 中 `RealYieldWeight = 0.10`、`GoldAiscRatioWeight = 0.30`，其余九项不变；`AssignedWeightTotal` 求和仍为 1.00、`UnassignedWeight = 0.00`；类注释分层合计更新为 35% / 15% / 50%。
- **目录与排序**：`GoldViewModel.Catalog` 顺序调整为 AISC 30% → 美元指数 15% → 实际利率 10% → 金油比 / 金铜比 / 趋势偏离度各 10% → 实际价格 5% → GPR / CFTC 各 3% → 央行 / ETF 各 2%；`RebuildValuation` 与 `RebuildTemperature` 以权重降序输出，保持一致。
- **文案**：估值说明（`_valuationNote`）、温度计说明（`GoldView.xaml`）、来源行改为新分层合计 35% / 15% / 50% 与新权重清单；`WeightText` 仍只在缺项时追加“（有效 X%）”。
- **测试**：`Gold_analytics_weights_sum_to_100_percent_and_respect_directions` 断言 `RealYieldWeight = 0.10`、`GoldAiscRatioWeight = 0.30`，合计 1.0、未分配 0；`dotnet test -c Release` 86 通过 / 0 失败 / 0 跳过 / 0 警告。
- **版本**：`1.22.0` / FileVersion `1.22.0.0`（`build.ps1`、`BondWeather.App.csproj`、`MainWindow.xaml` 侧栏版本行同步）。

### 最终构建验收（v1.22.0）

| 项目 | 结果 |
| --- | --- |
| 单元测试 | `dotnet test -c Release`：86 通过 / 0 失败 / 0 跳过 / 0 警告 |
| 发布 | `build.ps1 -SkipTests` 两次干净发布（先删 `bin/obj` 与旧 `dist\BondWeather.exe`），结果一致 |
| 产物 | `dist\BondWeather.exe` 63,403,477 字节，SHA-256 `971A2402432AEC64ABFE2F9C8012AA5FBA6F2378E9B95C395024F6DF05BFE87B` |
| 自动验收 | `--screenshots artifacts\qa_v1220` 退出码 0，无 `last-error.log`；`runner.log` 255 行无非空 error；77 张 PNG + `runner.log` + `qa-drawdown.csv` 共 79 个文件 |
| 黄金读数 | 11/11 可用，综合 50.5°「中性」，历史 2,334 点（2017-12-19 42.4° → 50.5°，最高 83.9° / 最低 20.9° / 均值 58.9°） |
| 回归 | 债市温度计与红利温度计页面正常；窄屏 1240×820 黄金页 11/11、50.5° |

### 已知说明（v1.22.0）

- AISC 仍为 t-goldream.com 转发的 WGC / Metals Focus 季度序列（WGC 官方 Goldhub 图表接口需登录），季度末后最多沿用 200 天；COMEX 铜新浪源以美分/磅报价、代码内 ÷100 换算。
- 历史温度起点受 CFTC（2016-12）与铜（2016-12-23）限制，自 2017-12-19 起。
- AISC 权重升至 30% 后综合温度对其分位更敏感（当前分位 75% 贡献 22.6°）；AISC 为季度数据，单季更新会带来较明显影响。
- 权重合计 100%，后续如再调整某项权重，需同时调整其他项以保持合计 100%。

## v1.21.0 历史验收记录（黄金权重补齐至 100% 并按权重排序）

| 本次指令 | 实现与验证 |
| --- | --- |
| 黄金 ETF 资金流给 2% 权重 | `EtfFlowWeight = 0.02`；实测 -9.2 吨、分位 38% → 热度 38°、权重 2%、贡献 0.8°。 |
| CFTC 投机净多头给 3% 权重 | `CftcWeight = 0.03`；实测 +168,557 手、分位 37% → 热度 37°、权重 3%、贡献 1.1°。 |
| 长期趋势偏离度给 10% | `TrendDeviationWeight = 0.10`；实测 +6.3%、分位 31% → 热度 31°、权重 10%、贡献 3.1°。 |
| 金价 / 开采成本给 20% | `GoldAiscRatioWeight = 0.20`；实测 1.87 倍、分位 75% → 热度 75°、权重 20%、贡献 15.1°。 |
| 美债 10 年期实际利率给 20% | `RealYieldWeight = 0.20`；实测 2.86%、分位 99% → 热度 1°、权重 20%、贡献 0.2°。 |
| 金铜比给 10% | `GoldCopperWeight = 0.10`；实测 661.28、分位 84% → 热度 84°、权重 10%、贡献 8.4°。 |
| 未改动的其余五项 | 美元指数 15%、金油比 10%、黄金实际价格分位 5%、全球地缘政治风险 GPR 3%、全球央行净购金 2%；十一项合计 100%（45% + 15% + 40%），`AssignedWeightTotal = 1.00`、`UnassignedWeight = 0.00`。 |
| 按权重从左到右、从上到下排列 | `Catalog` 重排为 20/20/15/10/10/10/5/3/3/2/2，`RebuildValuation` 与温度计分项均按权重降序输出（同权重保持原层内顺序）；3 列 `UniformGrid` 实际顺序：美债 10 年期实际利率 → 金价 / 开采成本 AISC → 美元指数 → 金油比 → 金铜比 → 长期趋势偏离度 → 黄金实际价格分位 → 全球地缘政治风险 → CFTC 投机净多头 → 全球央行净购金 → 黄金 ETF 资金流；窄屏 1240×820 下 11 卡 3 列排列不溢出（`13-narrow-gold-valuation.png`）。 |
| 排版约束 | 页面仍为 金价走势 / 黄金估值 / 金价温度计 三区块；估值 3 列 11 卡、温度计 11 条分项、详情弹窗、历史温度走势与寒冷刻度滑块结构不变，仅更新顺序与说明文本。 |

**权重统计（v1.21.0：合计 100%，无未分配权重）**

| 界面顺序 | 层 | 指标（键） | 方向 | 权重 | 有效权重 |
| --- | --- | --- | --- | --- | --- |
| 1 | 第一层 黄金宏观定价环境（45%） | 美债 10 年期实际利率（`real_yield`） | 越低越热（100 − 分位） | 20% | 20% |
| 2 | 第三层 黄金市场估值与交易状态（40%） | 金价 / 开采成本 AISC（`gold_aisc_ratio`） | 越高越热（分位） | 20% | 20% |
| 3 | 第一层 | 美元指数（`dollar_index`） | 越低越热（100 − 分位） | 15% | 15% |
| 4 | 第一层 | 金油比（`gold_oil_ratio`） | 越高越热（分位） | 10% | 10% |
| 5 | 第二层 黄金需求与避险环境（15%） | 金铜比（`gold_copper_ratio`） | 越高越热（分位） | 10% | 10% |
| 6 | 第三层 | 长期趋势偏离度（`trend_deviation`） | 越高越热（分位） | 10% | 10% |
| 7 | 第三层 | 黄金实际价格分位（`real_gold_price`） | 越高越热（分位） | 5% | 5% |
| 8 | 第二层 | 全球地缘政治风险 GPR（`geopolitical_risk`） | **越高越冷**（100 − 分位） | 3% | 3% |
| 9 | 第三层 | CFTC 投机净多头（`cftc_net_long`） | 越高越热（分位） | 3% | 3% |
| 10 | 第二层 | 全球央行净购金（`central_bank_buying`） | **越高越冷**（100 − 分位） | 2% | 2% |
| 11 | 第三层 | 黄金 ETF 资金流（`etf_flow`） | 越高越热（分位） | 2% | 2% |
| 合计 | — | 11 项 | — | **100%** | 100% |

**实测读数（2026-12-23 16:58，现货黄金 3,607.70 美元/盎司）**

| 指标（按界面顺序） | 最新值 | 最新观测 | 近10年分位 | 热度 | 权重 | 贡献 | 窗口样本 |
| --- | --- | --- | --- | --- | --- | --- | --- |
| 美债10年期实际利率 | 2.86% | 2026-12-22 | 99% | 1° | 20% | 0.2° | 2,499 交易日 |
| 金价 / 开采成本 AISC | 1.87 倍 | 2026-12-23 | 75% | 75° | 20% | 15.1° | 2,591 交易日 |
| 美元指数 | 125.88 | 2026-12-18 | 95% | 5° | 15% | 0.8° | 2,495 交易日 |
| 金油比 | 43.71 | 2026-12-23 | 76% | 76° | 10% | 7.6° | 2,586 交易日 |
| 金铜比 | 661.28 | 2026-12-23 | 84% | 84° | 10% | 8.4° | 2,589 交易日 |
| 长期趋势偏离度 | +6.3% | 2026-12-23 | 31% | 31° | 10% | 3.1° | 2,591 交易日 |
| 黄金实际价格分位 | 2353.29 | 2026-11 | 89% | 89° | 5% | 4.4° | 120 月 |
| 全球地缘政治风险 | 119.0 | 2026-11 | 59% | **41°（反向）** | 3% | 1.2° | 121 月 |
| CFTC 投机净多头 | +168,557 手 | 2026-12-16 | 37% | 37° | 3% | 1.1° | 521 周 |
| 全球央行净购金 | +321.2 吨 | 2026-09 | 89% | **11°（反向）** | 2% | 0.2° | 41 季 |
| 黄金 ETF 资金流 | -9.2 吨 | 2026-11 | 38% | 38° | 2% | 0.8° | 121 月 |

- 综合温度 = Σ(有效权重 × 热度) = **43.0°「中性」**（v1.20.0 为 37.3°「偏冷 · 低估」）。
- 历史温度走势：`historyPoints=2334`，首点 2017-12-19 41.5°，末点 2026-12-23 43.0°（`matchesCurrent=True`）；`historyStats='区间最高 83.9°（2020-08-05）  ·  最低 19.1°（2022-10-20）  ·  均值 54.9°'`。
- 详情弹窗：美债实际利率（近10年 2,499 / 全部 5,997）、金价 / 开采成本 AISC（全 3,825 个交易日 2012-04 至 2026-12，近 10 年 2,591，窗口最低 1.26 / 中位 1.59 / 最高 3.18 倍）、央行净购金（全 67 季 2010-03 起，窗口 41 季，反向计分）均正常；寒冷刻度 40°→30° 切换与恢复正常。

### 实现要点（v1.21.0）

- **权重与合计**：`GoldValuationAnalytics` 权重常量更新为 `RealYieldWeight=0.20, DollarIndexWeight=0.15, GoldOilWeight=0.10, CentralBankWeight=0.02, GeopoliticalRiskWeight=0.03, GoldCopperWeight=0.10, RealGoldPriceWeight=0.05, GoldAiscRatioWeight=0.20, EtfFlowWeight=0.02, CftcWeight=0.03, TrendDeviationWeight=0.10`；`AssignedWeightTotal` 求和 = 1.00，`UnassignedWeight = 0.00`；类注释分层合计更新为 45% / 15% / 40%。
- **排序**：`GoldViewModel.Catalog` 按权重降序重排（同权重保持原层内顺序：实际利率 20% 在 AISC 20% 之前；金油比 / 金铜比 / 趋势偏离度依次 10%；GPR 在 CFTC 之前 3%；央行净购金在 ETF 之前 2%）；`RebuildValuation` 以 `Catalog.OrderByDescending(BaseWeight)` 输出，`RebuildTemperature` 以 `result.Indicators.OrderByDescending(x => x.Weight)` 输出，两处顺序一致。
- **文案**：估值说明、温度计说明（`GoldView.xaml`）、来源行（`RebuildValuation` / `GoldSourceLine`）改为“权重合计 100%（无未分配权重），指标卡 / 分项按权重从高到低排列”；`WeightText` 的 93% 归一化说明移除（`AssignedWeightTotal = 1` 时有效权重即权重，缺失项时才追加“（有效 X%）”）。
- **测试**：权重测试改名为 `Gold_analytics_weights_sum_to_100_percent_and_respect_directions`，断言合计 1.0、`UnassignedWeight = 0.0`、各权重新值与每项 `EffectiveWeight == Weight`；缺项重归一化测试保持通过；`dotnet test -c Release` 86 通过 / 0 失败 / 0 警告。
- **版本**：`1.21.0` / FileVersion `1.21.0.0`（`build.ps1`、`BondWeather.App.csproj`、`MainWindow.xaml` 侧栏版本行同步）。

### 最终构建验收（v1.21.0）

| 项目 | 结果 |
| --- | --- |
| 单元测试 | `dotnet test -c Release`：86 通过 / 0 失败 / 0 跳过 / 0 警告 |
| 发布 | `build.ps1 -SkipTests` 两次干净发布（先删 `bin/obj` 与旧 `dist\BondWeather.exe`），结果一致 |
| 产物 | `dist\BondWeather.exe` 63,403,474 字节，SHA-256 `0335B2D457F4A2DC7ECCA510B3F354E275F3757212EA538559B8D18BE41D29DD` |
| 自动验收 | `--screenshots artifacts\qa_v1210` 退出码 0，无 `last-error.log`；`runner.log` 260 行无非空 error；77 张 PNG + `runner.log` + `qa-drawdown.csv` 共 79 个文件 |
| 黄金读数 | 11/11 可用，综合 43.0°「中性」，历史 2,334 点（2017-12-19 41.5° → 43.0°，最高 83.9° / 最低 19.1° / 均值 54.9°） |
| 回归 | 债市温度计 82.8°（过热 · 高估）、红利温度计 78.4°（偏热 · 高估）；窄屏 1240×820 黄金页 11/11、43.0° |

### 已知说明（v1.21.0）

- AISC 仍为 t-goldream.com 转发的 WGC / Metals Focus 季度序列（WGC 官方 Goldhub 图表接口需登录），季度末后最多沿用 200 天；COMEX 铜新浪源以美分/磅报价、代码内 ÷100 换算。
- 历史温度起点受 CFTC（2016-12）与铜（2016-12-23）限制，自 2017-12-19 起。
- 权重已合计 100%，后续如再调整某项权重，需同时调整其他项以保持合计 100%（或恢复未分配权重常量）。

## v1.20.0 历史验收记录（黄金模型 v2 权重调整）

| 本次指令 | 实现与验证 |
| --- | --- |
| 1. 全球央行净购金改成购金越多温度越低，权重改成 2% | `central_bank_buying` 改为 `Invert = true`（热度 = 100 − 分位，越高越冷），`CentralBankWeight = 0.02`；实测 +321.2 吨、近10年分位 89% → **反向热度 11°**、有效权重 2%、贡献 0.2°；卡片与温度计 role 为「越高越冷 · 权重 2%」，弹窗 role 为「需求避险 · 反向计分（值越高温度越低：热度 = 100 − 分位）」，Hint 为“全球央行季度净购金越多 → 黄金越值得买入 → 温度越低（反向计分）”。 |
| 2. 全球地缘政治风险越高温度应该越低，权重 3% | `geopolitical_risk` 改为 `Invert = true`，`GeopoliticalRiskWeight = 0.03`；实测 119.0、近10年分位 59% → **反向热度 41°**、有效权重 3%、贡献 1.3°；role「越高越冷 · 权重 3%」，Hint 说明 GPR 越高 → 避险需求越强、黄金越值得买入 → 温度越低（反向计分）。 |
| 3. 把美国 EPU 删了 | 删除 `GoldInputs.UsEpu`、`GoldIndicatorKeys.UsEpu`、`EpuWeight`、`UsEpuUrl`、`GetUsEpuAsync / ParseUsEpuCsv`、PolicyUncertainty 数据源与所有界面 / 测试引用；`Catalog` 11 项、`BuildInputKey` 11 路；`runner.log` 全文不再出现 `us_epu` / EPU；旧截图 `14-gold-valuation-detail-epu.png` 已移除，新增 `14-gold-valuation-detail-aisc.png`。 |
| 4. 把金银比改成金铜比，越高温度越高、越低温度越低 | 移除 `Silver / XAG`、`gold_silver_ratio`、`GoldSilverWeight` 与新浪 `XAG` 解析；恢复 `gold_copper_ratio` = 现货黄金 ÷ COMEX 铜 HG，`GoldCopperWeight = 0.05`、`Invert = false`（越高越热）；主源新浪 `getGlobalFuturesDailyKLine?symbol=HG`（2,590 条，2016-12-23 起；美分/磅 ÷100 → 美元/磅），回退东方财富 `101.HG00Y`（美元/磅）；实测 **660.83**、近10年分位 84% → 热度 84°、贡献 4.5°（样本 2,589）。 |
| 5. 黄金实际价格分位权重改为 5% | `RealGoldPriceWeight = 0.05`；实测 2353.29、分位 89% → 热度 89°、有效权重 5%、贡献 4.8°。 |
| 6. 新增“金价 / 黄金开采成本（AISC）的比值”，越高越热，权重 15% | 新增 `gold_aisc_ratio` = 现货黄金（美元/盎司）÷ WGC / Metals Focus 全球金矿季度平均 AISC（美元/盎司），`GoldAiscRatioWeight = 0.15`、`Invert = false`；WGC 官方 Goldhub 图表接口需登录（401），采用 t-goldream.com 转发的同一 WGC 序列：`/api/gold-data/series?ids=210&range=MAX&mode=pct`（58 季，2012Q1 起，相对 2012Q1 的累计 %）+ `/gold-production-cost` 页面最新季度绝对值（2026Q2 1,929.54 美元/盎司），反推基期 926.80 还原各季绝对水平；每个金价交易日取“当日之前最新已发布季报”（季末后最多沿用 200 天，无前视）；实测 **1.87 倍**、分位 76% → 热度 76°、有效权重 16%、贡献 12.2°；弹窗 role「市场估值 · 正向计分（值越高温度越高：热度 = 分位）」，全 3,825 个交易日（2012-04 起），区间最高 3.18 倍（2026-01-28）/ 最低 1.06 倍（2013-06-27）/ 均值 1.61 倍。 |
| 7. 剩下没加的权重先不管，统计出来以后调整 | 十一项已分配合计 `AssignedWeightTotal = 0.93`、未分配 `UnassignedWeight = 0.07`；综合温度按已分配权重重新归一化（有效权重 = Weight ÷ 0.93，缺失项时再归一化）；页面估值说明与温度计说明均标注“已分配权重合计 93%，剩余 7% 暂未分配”，权重统计见下表。 |
| 排版约束 | 页面仍为 金价走势 / 黄金估值 / 金价温度计 三区块；估值 11 张指标卡 3 列 `UniformGrid`、温度计 11 条分项、详情弹窗、历史温度走势与寒冷刻度滑块结构均不变；仅更新说明文本、方向文案（「越高越冷」）与新增 AISC 弹窗示例；窄屏 1240×820 下 `valuationRows=11/11; temp='37.3°'; historyPoints=2334; coldThreshold='40°'`，无重叠或换行溢出（`13-narrow-gold*.png`）。 |

**权重统计（v1.20.0：已分配 93% + 未分配 7%）**

| 层 | 指标（键） | 方向 | 权重 | 11 项齐备时有效权重 |
| --- | --- | --- | --- | --- |
| 第一层 黄金宏观定价环境（50%） | 美债 10 年期实际利率（`real_yield`） | 越低越热（100 − 分位） | 25% | 27% |
| | 美元指数（`dollar_index`） | 越低越热（100 − 分位） | 15% | 16% |
| | 金油比（`gold_oil_ratio`） | 越高越热（分位） | 10% | 11% |
| 第二层 黄金需求与避险环境（10%） | 全球央行净购金（`central_bank_buying`） | **越高越冷**（100 − 分位） | 2% | 2% |
| | 全球地缘政治风险 GPR（`geopolitical_risk`） | **越高越冷**（100 − 分位） | 3% | 3% |
| | 金铜比（`gold_copper_ratio`） | 越高越热（分位） | 5% | 5% |
| 第三层 黄金市场估值与交易状态（33%） | 黄金实际价格分位（`real_gold_price`） | 越高越热（分位） | 5% | 5% |
| | 金价 / 开采成本 AISC（`gold_aisc_ratio`） | 越高越热（分位） | 15% | 16% |
| | 黄金 ETF 资金流（`etf_flow`） | 越高越热（分位） | 5% | 5% |
| | CFTC 投机净多头（`cftc_net_long`） | 越高越热（分位） | 4% | 4% |
| | 长期趋势偏离度（`trend_deviation`） | 越高越热（分位） | 4% | 4% |
| 已分配合计 | 11 项 | — | **93%** | 100% |
| 未分配（待用户后续调整） | — | — | **7%** | — |

**实测读数（2026-12-23 16:06，现货黄金 3,607.11 美元/盎司）**

| 指标 | 最新值 | 最新观测 | 近10年分位 | 热度 | 有效权重 | 贡献 | 窗口样本 |
| --- | --- | --- | --- | --- | --- | --- | --- |
| 美债10年期实际利率 | 2.86% | 2026-12-22 | 99% | 1° | 27% | 0.3° | 2,499 交易日 |
| 美元指数 | 125.88 | 2026-12-18 | 95% | 5° | 16% | 0.8° | 2,495 交易日 |
| 金油比 | 43.59 | 2026-12-23 | 76% | 76° | 11% | 8.2° | 2,586 交易日 |
| 全球央行净购金 | +321.2 吨 | 2026-09 | 89% | **11°（反向）** | 2% | 0.2° | 41 季 |
| 全球地缘政治风险 | 119.0 | 2026-11 | 59% | **41°（反向）** | 3% | 1.3° | 121 月 |
| 金铜比 | 660.83 | 2026-12-23 | 84% | 84° | 5% | 4.5° | 2,589 交易日 |
| 黄金实际价格分位 | 2353.29 | 2026-11 | 89% | 89° | 5% | 4.8° | 120 月 |
| 金价 / 开采成本 AISC | 1.87 倍 | 2026-12-23 | 76% | 76° | 16% | 12.2° | 2,591 交易日 |
| 黄金 ETF 资金流 | -9.2 吨 | 2026-11 | 38% | 38° | 5% | 2.0° | 121 月 |
| CFTC 投机净多头 | +168,557 手 | 2026-12-16 | 37% | 37° | 4% | 1.6° | 521 周 |
| 长期趋势偏离度 | +6.4% | 2026-12-23 | 32% | 32° | 4% | 1.4° | 2,591 交易日 |

- 综合温度 = Σ(有效权重 × 热度) = **37.3°「偏冷 · 低估」**（v1.19.0 为 42.4°「中性」；主要变化：AISC 76° 以 16% 有效权重贡献 12.2°，央行净购金由 89° 反转为 11°、GPR 由 59° 反转为 41°，金铜比 84° 替代金银比 80°）。
- 历史温度走势：`historyPoints=2334`，`historyRange='2017-12 至 2026-12  ·  2,334 个交易日'`，首点 2017-12-19 42.6°，末点 2026-12-23 37.3°（`matchesCurrent=True`）；`historyStats='区间最高 82.8°（2020-08-28）  ·  最低 15.1°（2022-10-20）  ·  均值 51.0°'`；观察区间 近5年 `1293` 点（`区间最高 64.3°（2022-03-08）  ·  最低 15.1°（2022-10-20）  ·  均值 44.6°`）/ 近10年 `2334` / 全部 `2334`（历史起点受 CFTC 2016-12 与铜 2016-12-23 限制）。
- 详情弹窗：美债实际利率 `role='宏观定价 · 反向计分（值越高温度越低：热度 = 100 − 分位）'`、近 10 年窗口最低 -1.19% · 中位 0.79% · 最高 2.95% · 样本 2,499，观察区间 近1年 251 / 近3年 748 / 近5年 1,249 / 近10年 2,499 / 全部 5,997（2003-01 起），`metricCharts=1`；**金价 / 开采成本 AISC** `key=gold_aisc_ratio`、`role='市场估值 · 正向计分（值越高温度越高：热度 = 分位）'`、窗口最低 1.26 倍 · 中位 1.59 倍 · 最高 3.18 倍 · 样本 2,591、全部 3,825 点（2012-04 至 2026-12）、`footnote` 注明“热度 76° × 有效权重 16% = 对综合温度的贡献 12.2°”；**全球央行净购金** `role='需求避险 · 反向计分（值越高温度越低：热度 = 100 − 分位）'`、窗口 41 季（最低 -10.6 吨 · 中位 +158.57 吨 · 最高 +456.91 吨）、全部 67 季（2010-03 起）、`热度 11° × 有效权重 2% = 对综合温度的贡献 0.2°`。
- 寒冷刻度滑块：`coldThreshold 40° → 30°`：`viaSlider=True; slider=30; gaugeThreshold=30; tempCharts=1; chartThresholds='30'`，恢复 `40°`。

### 实现要点（v1.20.0）

- **Core 模型（`GoldModels.cs`）**：`GoldInputs` 移除 `Silver / UsEpu`，新增 `Copper`（COMEX 铜，美元/磅）与 `Aisc`（WGC / Metals Focus 全球金矿季度平均 AISC，美元/盎司）两个 `List<GoldIndicatorPoint>`；`GoldIndicatorKeys` 为 `real_yield / dollar_index / gold_oil_ratio / central_bank_buying / geopolitical_risk / gold_copper_ratio / real_gold_price / gold_aisc_ratio / etf_flow / cftc_net_long / trend_deviation`（11 键）。
- **Core 算法（`GoldValuationAnalytics.cs`）**：权重常量 `RealYieldWeight=0.25, DollarIndexWeight=0.15, GoldOilWeight=0.10, CentralBankWeight=0.02, GeopoliticalRiskWeight=0.03, GoldCopperWeight=0.05, RealGoldPriceWeight=0.05, GoldAiscRatioWeight=0.15, EtfFlowWeight=0.05, CftcWeight=0.04, TrendDeviationWeight=0.04`，`AssignedWeightTotal = 0.93`、`UnassignedWeight = 0.07`；`BuildSpecs` 中 `CentralBankBuying` 与 `GeopoliticalRisk` `Invert = true`，`GoldCopperRatio = BuildRatio(gold, copper)`（日频、正向），新增 `BuildGoldAiscRatio(gold, aisc)`（对每个金价日线点取 `aisc.Date ≤ gold.Date` 的最新季末 AISC，`latest.Value > 0` 且季末后 ≤ 200 天时输出 `gold / aisc`，point-in-time 无前视），删除 `UsEpu` 与 `GoldSilverRatio`；有效权重 = Weight ÷ ΣWeight（当前 0.93，缺失项时按剩余项归一化）；删除 `EpuWeight`、`GoldSilverWeight`。
- **Core 数据（`GoldDataClient.cs`）**：新增 `GetCopperAsync`（新浪 `getGlobalFuturesDailyKLine?symbol=HG` → `Close / 100.0` 美分→美元，空则回退东财 `101.HG00Y`）与 `GetGoldAiscAsync`（`TgdAiscSeriesUrl` 系列 JSON + `TgdAiscPageUrl` 页面 HTML；静态解析器 `ParseAiscSeriesPoints`（取 slug `cost-aisc`、校验 -100 ≤ pct ≤ 100000、去重排序）、`ParseAiscLatestQuarter`（季度表正则 → 季末日期与值）、`ParseAiscHeadlineValue`（“最新季度AISC $x”正则）、`ParseGoldAiscSeries`（以最新季绝对值 ÷(1 + 最新季 pct/100) 为基期，须 200–5000，各季 `round(base × (1 + pct/100), 2)`，页面季度不在系列中则返回空））；删除 `GetUsEpuAsync / ParseUsEpuCsv / GetSilverAsync` 与 `SilverSecId / SinaSilverSymbol / UsEpuUrl`。
- **App 会话与 ViewModel**：`GoldSession.RefreshInputsCoreAsync` 12 路输入中 `GetSilverAsync → GetCopperAsync`、`GetUsEpuAsync → GetGoldAiscAsync`，`HasAnyInput` 改用 `Copper / Aisc`（`TotalInputSources=14` 不变）；`GoldViewModel` 的 `Catalog` 11 项（央行净购金/GPR 方向改为「越高越冷」并更新 Hint，删除美国 EPU，新增金铜比与金价 / 开采成本 AISC）、`BaseWeight`、`WeightText(item, showEffective)`（按 93% 归一显示，仅当有效权重与 Weight ÷ 0.93 相差 > 0.0005 时追加“（有效 X%）”）、`FormatValue`（金铜比 `F2`、AISC `F2 + " 倍"`）、`ValuationSourceText / _valuationNote / _temperatureComment / GoldSourceLine / ZoneInfo` 文案、`BuildInputKey` 11 路。
- **界面（`GoldView.xaml`）**：仅更新黄金估值与温度计的说明文本（新权重、93% 已分配 / 7% 未分配、反向计分说明），布局、`x:Name`、3 列 11 卡、温度计 11 条组件、弹窗与滑块结构不变。
- **QA 脚本（`ScreenshotRunner.cs`）**：第二个详情弹窗示例由 `us_epu` 改为 `gold_aisc_ratio`，截图 `14-gold-valuation-detail-aisc.png`；保留央行净购金弹窗 `14-gold-valuation-detail-cb.png`。
- **版本**：`1.20.0` / FileVersion `1.20.0.0`（`BondWeather.App.csproj`、`build.ps1`、`MainWindow.xaml` 侧栏版本行同步）。
- **测试**：`tests/BondWeather.Core.Tests/GoldTests.cs` 新增 `Aisc_parsers_rebuild_quarterly_cost_levels`，权重测试改为 `Gold_analytics_weights_assigned_to_93_percent_and_respect_directions`，解析器测试改为铜 K 线（`HG00Y` close 5.48）并删除 EPU 断言，合成输入改用 `Copper 4` 与季度 `Aisc 800`；`dotnet test` **86 通过 / 0 失败 / 0 跳过 / 0 警告**。

### 最终构建验收（v1.20.0）

| 检查 | 结果 |
| --- | --- |
| `dotnet test`（核心库） | **86 通过 / 0 失败 / 0 跳过**（889 ms；原 75 项 + 黄金测试 11 项；xUnit2000 参数顺序警告已修正） |
| 构建 | 删除 `src` 下 `bin/obj` 与旧 `dist\BondWeather.exe` 后连续两次干净运行 `build.ps1 -SkipTests`：两次均为 **63,403,606 字节**、SHA-256 `C62075B7079E8B3911671664A2975BC087EB8734016E97B6F36FB3E94CEDD018`（首次发布前因 14:30 启动的旧 `BondWeather.exe` 占用 dist 报 `MSB4018`，关闭该测试实例后成功）。 |
| `--screenshots` 自动验收（最终 exe，`artifacts\qa_v1200`，16:04–16:06） | 退出码 **0**；`runner.log` 286 行，非空 `error` 记录 0 条；无 `last-error.log`；输出 79 个文件（77 张 PNG + `runner.log` + `qa-drawdown.csv`）；`docs/screenshots` 共 88 张（本次刷新 77 张，新增 `14-gold-valuation-detail-aisc.png`，移除 `14-gold-valuation-detail-epu.png`） |
| 金价走势（现货黄金） | `market='现货黄金 XAU'; unit='美元/盎司'; text='3,607.11'; change='+7.79  +0.22%'; range='分时 · 07:00–16:04 · 545 个点'; baseline=3599.32; source='新浪财经 · 现货黄金 XAU/USD（美元/盎司）'; badge='实时 · 现货黄金'`；近1月 23 / 近1年 259（4,484.54 → 3,609.76）/ 近10年 2,591（1,135.08 → 3,609.76）/ 全部 5,185 点（2006-12-25 起，620.75 起），切回分时恢复 545 点与昨收 |
| 金价走势（沪金主连） | `market='沪金主连 AU'; unit='元/克'; text='778.56'; change='+0.24  +0.03%'; range='分时 · 21:00–14:59 · 557 个点'; baseline=778.32; source='新浪财经 · 沪金主连 AU0（元/克）'; badge='实时 · 沪金主连'; snapshot='沪金主连  778.56 元/克  +0.03%'`；近1月 22 交易日、近1年 243 交易日；切回现货恢复 545 点 |
| 黄金估值 | `verdict='黄金估值综合温度 37.3° · 偏冷 · 低估（11/11 项指标可用）'; date='估值数据截至 2026-12-23'; rows=11; available=11/11`；各指标值与分位 / 热度 / 有效权重 / 贡献见上表；卡片 role 文案逐项核对（含「越高越冷 · 权重 2%」「越高越冷 · 权重 3%」「越高越热 · 权重 15%」）；弹窗 3 类（美债实际利率、金价 / 开采成本 AISC、全球央行净购金）正常，`metricCharts=1` |
| 金价温度计 | `score='37.3°'; zone='偏冷 · 低估'; verdict='金价偏冷 · 估值偏低'; components=11; historyPoints=2334; historyRange='2017-12 至 2026-12  ·  2,334 个交易日'; coldThreshold='40°'`；历史末点 = 当前温度（`matchesCurrent=True`）；观察区间 近5年 1,293（最高 64.3° · 最低 15.1° · 均值 44.6°）/ 近10年 2,334 / 全部 2,334 |
| 刷新 | `done=True; badge='实时 · 现货黄金'; price='3,607.11'; range='分时 · 07:00–16:04 · 545 个点'; valuationRows=11/11; temp='37.3°'; historyPoints=2334; error=''; notice=''` |
| 窄屏 1240×820 | 黄金页、估值（11 卡 3 列）、估值详情弹窗、温度计与历史温度图完整显示（`13-narrow-gold*.png`）；`valuationRows=11/11; temp='37.3°'; historyPoints=2334; coldThreshold='40°'` |
| 回归 | 债券页：债市温度计 82.8°（过热 · 高估），股债性价比 6.11%（近10年分位 85%，股票性价比高）；红利页：估值数据截至 2026-12-22，综合温度 78.3°（偏热 · 高估），中证红利低波估值弹窗 72.3°，刷新 `withData=6/6; live=0/6`，提示“有 4 只红利指数未更新成功，已保留最近一次可用数据”（中证接口限流，不影响估值与温度） |

### 已知说明（v1.20.0）

- **AISC 数据源**：WGC 官方 Goldhub 的 AISC 图表端点（`fsapi-secure.gold.org/api/productioncosts/v13/charts/aisc`）需登录（401），`fsapi.gold.org` 版 403/404；本轮使用第三方 t-goldream.com 转发的同一 WGC / Metals Focus 季度序列（`cost-aisc`，58 季，2012Q1–2026Q2）与页面最新季度绝对值（2026Q2 1,929.54 美元/盎司）还原绝对水平，已与 WGC 新闻（Q1 2026 $1,785、Q2 2026 $1,930 纪录）及年度表（2012 均值 999.3 … 2026 均值 1,859.9）交叉验证一致。该站为第三方转发站，若中断或改版，AISC 将按 GoldSession 缓存容错保留旧值并按陈旧规则处理，需要时更换数据源。转换公式：`base(Q1 2012) = latest / (1 + lastPct/100)`（926.80），各季 `round(base × (1 + pct/100), 2)`。
- **COMEX 铜**：新浪 `HG` 报价为美分/磅（本次最新 544.85 美分/磅），代码 ÷100 换算为 5.4485 美元/磅后计算金铜比；东方财富 `101.HG00Y` 回退源直接为美元/磅。金铜比口径为 黄金（美元/盎司）÷ 铜（美元/磅），数值为 660 量级，与 v1.18.0 东财口径一致；分位与热度对统一单位缩放不敏感。
- **未分配 7% 权重**：当前 `AssignedWeightTotal = 0.93`、`UnassignedWeight = 0.07`，十一项权重合计 93%，温度按已分配权重重归一化；后续用户确定剩余 7% 的归属时，修改 `GoldValuationAnalytics` 中对应权重常量与 `AssignedWeightTotal`，并同步 `GoldTests`、`GoldView.xaml` 与文档中的说明即可。
- **口径提示**：央行净购金与 GPR 为反向计分（值越高温度越低），仅代表按用户模型设定的配置含义，不构成因果判断；所有温度与分位为相对历史分位指标，不构成黄金价格预测或投资建议。
- 新浪财经为公开期货行情转发接口，Tradingster 为 CFTC COT 二手整理，SPDR GLD 为美国最大黄金 ETF 的代理口径，沪金主连为连续主力合约（换月不连续）；数据时点、频率与陈旧规则同 v1.19.0。

---

# 历史验收记录 · v1.19.0

验收时间：2026-12-23（北京时间 14:22–14:23，盘中）  
验收构建：`dist\BondWeather.exe`，63,401,277 字节  
SHA-256：`6B743C2F00665708B38DBE1F3E6825B255E3D9E008EE615E08BA78C918F3CBB1`  
环境：Windows x64，.NET 9 SDK 9.0.302；WPF Release 自包含单文件发布。

## v1.19.0 本轮需求验收（金价走势切沪金 · 金铜比改金银比 · 三层十一项黄金估值模型）

| 本次指令 | 实现与验证 |
| --- | --- |
| 1. 金价走势加上一个切换按钮，可以切换国内的沪金价格 2. 金铜比改成金银比 3. 我重新设计了一个模型，请按新模型修改黄金估值和金价温度计，但尽量不改变排版，数据来源可自定只要准确 | ① **金价市场切换**：金价走势区块头部右侧新增“金价市场” chips——`现货黄金 XAU`（默认）/ `沪金主连 AU`（`SelectPriceMarketCommand`，`PriceMarketOptions`，`GroupName="GoldPriceMarket"`）。切换后价格单位（美元/盎司 ↔ 元/克）、来源说明、徽章、页头快照与走势图同步切换，区间 chips（分时 / 近1月 … 全部）沿用。主源新浪财经：现货黄金 `GlobalFuturesService.getGlobalFuturesDailyKLine/getGlobalFuturesMinLine?symbol=XAU`（分时 07:00 起），沪金主连 `InnerFuturesNewService.getDailyKLine/getMinLine?symbol=AU0`（分时 21:00 夜盘起）；东方财富 `122.XAU` / `113.aum` 保留为回退。实测（14:22–14:23）：现货黄金 `3,593.62 美元/盎司`、`-5.70 / -0.16%`、分时 440 点（07:00–14:19，昨收 3,599.32）、`badge='实时 · 现货黄金'`、`source='新浪财经 · 现货黄金 XAU/USD（美元/盎司）'`；区间 近1月 23 点（2026-11-23 至 2026-12-23，3,635.23 → 3,591.57）、近1年 259 点（2025-12-23 起，4,484.54 起）、近10年 2,591 点（2016-12-23 起，1,135.08 起）、全部 5,185 点（2006-12-25 起，620.75 起）；切到沪金主连 `777.86 元/克`、`-0.46 / -0.06%`、分时 505 点（21:00–14:07，昨收 778.32）、`badge='实时 · 沪金主连'`、`source='新浪财经 · 沪金主连 AU0（元/克）'`、`snapshot='沪金主连  777.86 元/克  -0.06%'`，区间 近1月 22 个交易日（2026-11-23 至 2026-12-22）、近1年 243 个交易日（2025-12-22 至 2026-12-22）；切回现货黄金恢复 440 点与昨收 3,599.32。② **金铜比 → 金银比**：指标键 `gold_copper_ratio` 与 COMEX 铜输入整体移除，新增 `gold_silver_ratio` = 现货黄金 ÷ 现货白银（新浪 `XAG` 日线，回退东方财富 `122.XAG`），权重 5%、越高越热。实测金银比 `87.35`、近10年分位 80%、热度 80°、贡献 4.0°（样本 2,591）。③ **三层十一项模型**：权重与方向按用户模型落地（见下表），总权重 100%；实测 11/11 项可用，综合 **42.4°「中性」**（`黄金估值综合温度 42.4° · 中性（11/11 项指标可用）`、`金价中性 · 估值均衡`），历史温度 2,334 点（2017-12-19 43.1° → 2026-12-23 42.4°，末点 = 当前温度）。界面保持原三区块排版，估值卡仍为 3 列网格（11 张），弹窗结构不变。 |
| 排版约束 | 页面仍为 金价走势 / 黄金估值 / 金价温度计 三区块；估值 11 张指标卡沿用 3 列 `UniformGrid`（4 行，末行 2 张）；详情弹窗、历史温度走势、寒冷刻度滑块结构不变；仅金价走势头部右列宽度固定为 290px 并在底部新增一行“金价市场” chips。窄屏 1240×820 下 `valuationRows=11/11; temp='42.4°'; historyPoints=2334; coldThreshold='40°'`，无重叠截断（`13-narrow-gold*.png`）。 |

**三层十一项权重、方向与数据源（v1.19.0）**

| 层 | 指标（键） | 权重 | 方向 | 数据源与频率 |
| --- | --- | --- | --- | --- |
| 第一层 黄金宏观定价环境（50%） | 美债 10 年期实际利率（`real_yield`） | 25% | 越低越热（100 − 分位） | 美国财政部 Daily Treasury Real Yield Curve（`10 YR`，2003 年起按年 CSV）；日频 |
| | 美元指数（`dollar_index`） | 15% | 越低越热（100 − 分位） | 美联储 H.10 名义广义美元指数（`FX="BRD"`、`JRXWTFB_N.B`，与 FRED DTWEXBGS 同源，1997-01=100）；日频 |
| | 金油比（`gold_oil_ratio`） | 10% | 越高越热（分位） | 现货黄金 ÷ WTI 原油（新浪 `XAU` / `CL`）；日频 |
| 第二层 黄金需求与避险环境（30%） | 全球央行净购金（`central_bank_buying`） | 12% | 越高越热（分位） | 世界黄金协会 WGC 季度需求（Central banks，吨，2010Q1 起）；季频 |
| | 全球地缘政治风险 GPR（`geopolitical_risk`） | 8% | 越高越热（分位） | Caldara & Iacoviello GPR 月度导出表（1985-01 起）；月频 |
| | 美国 EPU（`us_epu`） | 5% | 越高越热（分位） | PolicyUncertainty.com 美国 EPU 月度 CSV（1900-01 起）；月频 |
| | 金银比（`gold_silver_ratio`） | 5% | 越高越热（分位） | 现货黄金 ÷ 现货白银（新浪 `XAU` / `XAG`）；日频 |
| 第三层 黄金市场估值与交易状态（20%） | 黄金实际价格分位（`real_gold_price`） | 7% | 越高越热（分位） | 月末现货黄金 ÷ IMF 美国 CPI（2010=100）× 100；月频 |
| | 黄金 ETF 资金流（`etf_flow`） | 5% | 越高越热（分位） | SPDR Gold Shares（GLD）月度持仓变化（吨，剔除当月未完结月）；月频 |
| | CFTC 投机净多头（`cftc_net_long`） | 4% | 越高越热（分位） | CFTC COT COMEX 黄金（代码 088691）NonCommercial 净头寸，Tradingster 整理；周频 |
| | 长期趋势偏离度（`trend_deviation`） | 4% | 越高越热（分位） | 现货黄金日线相对 3 年移动均线偏离（%）；日频 |

**实测读数（2026-12-23 14:23，现货黄金 3,593.62 美元/盎司）**

| 指标 | 最新值 | 最新观测 | 近10年分位 | 热度 | 有效权重 | 贡献 | 窗口样本 |
| --- | --- | --- | --- | --- | --- | --- | --- |
| 美债10年期实际利率 | 2.86% | 2026-12-22 | 99% | 1° | 25% | 0.2° | 2,499 交易日 |
| 美元指数 | 125.88 | 2026-12-18 | 95% | 5° | 15% | 0.8° | 2,495 交易日 |
| 金油比 | 42.83 | 2026-12-23 | 76% | 76° | 10% | 7.6° | 2,586 交易日 |
| 全球央行净购金 | +321.2 吨 | 2026-09 | 89% | 89° | 12% | 10.7° | 41 季 |
| 全球地缘政治风险 | 119.0 | 2026-11 | 59% | 59° | 8% | 4.7° | 121 月 |
| 美国 EPU | 236.4 | 2026-11 | 73% | 73° | 5% | 3.7° | 121 月 |
| 金银比 | 87.35 | 2026-12-23 | 80% | 80° | 5% | 4.0° | 2,591 交易日 |
| 黄金实际价格分位 | 2353.29 | 2026-11 | 89% | 89° | 7% | 6.2° | 120 月 |
| 黄金 ETF 资金流 | -9.2 吨 | 2026-11 | 38% | 38° | 5% | 1.9° | 121 月 |
| CFTC 投机净多头 | +168,557 手 | 2026-12-16 | 37% | 37° | 4% | 1.5° | 521 周 |
| 长期趋势偏离度 | +5.9% | 2026-12-23 | 30% | 30° | 4% | 1.2° | 2,591 交易日 |

- 综合温度 = Σ(有效权重 × 热度) = **42.4°「中性」**（分项贡献合计 42.3°，四舍五入差 0.1°）。
- 历史温度走势：`historyPoints=2334`，`historyRange='2017-12 至 2026-12  ·  2,334 个交易日'`，首点 2017-12-19 43.1°，末点 2026-12-23 42.4°（`matchesCurrent=True`）；`historyStats='区间最高 74.0°（2019-08-30）  ·  最低 27.2°（2022-06-14）  ·  均值 51.6°'`；观察区间 近5年 `1293` 点（`区间最高 62.2°（2021-12-30）  ·  最低 27.2°（2022-06-14）  ·  均值 48.3°`）/ 近10年 `2334` / 全部 `2334`（全部可得历史即 10 年窗口起点）。
- 详情弹窗：美债实际利率 `role='宏观定价 · 越低越热（反向计分 100 − 分位）'`、`window='近 10 年窗口（2016-12-22 起）：最低 -1.19%  ·  中位 0.79%  ·  最高 2.95%  ·  样本 2,499 个交易日'`、观察区间 近1年 251 / 近3年 748 / 近5年 1,249 / 近10年 2,499 / 全部 5,997（2003-01 起），`metricCharts=1`；美国 EPU 窗口 121 个月（最低 76.8 · 中位 179.3 · 最高 724.9）、全部 1,523 个月（1900-01 起）；全球央行净购金窗口 41 季（最低 -10.6 吨 · 中位 +158.57 吨 · 最高 +456.91 吨）、全部 67 季（2010-03 起）。
- 寒冷刻度滑块：`coldThreshold 40° → 30°`：`viaSlider=True; slider=30; gaugeThreshold=30; tempCharts=1; chartThresholds='30'`，恢复 `40°`。

### 实现要点（v1.19.0）

- **Core 数据层（`GoldDataClient.cs` 重写）**：主源改为新浪财经公开期货行情（日线 `getGlobalFuturesDailyKLine` / `getDailyKLine`，分时 `getGlobalFuturesMinLine` / `getMinLine`，JSONP 解析 `ParseSinaDaily / ParseSinaGlobalMinLine / ParseSinaInnerMinLine`，夜盘 21:00 归属前一自然日），东方财富 `kline` / `trends2` 保留为回退；美元指数主源改为美联储 H.10 ZIP + XML 流式解析（`ParseFedH10BroadDollar`，仅取 `FX=BRD` 且 `SERIES_NAME=JRXWTFB_N.B`）；新增 WGC 季度央行购金（`ParseWgcCentralBankDemand`，Supply & Demand 页面 endpoint + fsapi v11 JSON）、GPR 月度 Excel（`ParseGprWorkbook`，ExcelDataReader 3.7.0）、IMF 美国 CPI SDMX XML（`ParseUsCpiXml`）、SPDR GLD 历史持仓 xlsx（`ParseSpdrGldMonthlyFlows`，月度净流并剔除未完结月）、Tradingster 周度 CFTC 净多（`ParseTradingsterCftc`，内嵌 `dataNet` 正则）；`GetStringAsync` 改按响应字节与 `charset` 解码（新浪 `gbk`）。`BondWeather.Core.csproj` 新增 `ExcelDataReader 3.7.0`。
- **Core 模型与算法**：`GoldModels.cs` 增加 `ShanghaiGoldDaily / ShanghaiIntraday / ShanghaiIntradayPreClose`、`Silver / GeopoliticalRisk / UsCpi / EtfFlow / CftcNetLong`，移除 `GoldCopper` 等旧字段，`GoldIndicatorKeys` 重排为 11 键；`GoldValuationAnalytics.cs` 重写为三层十一项（权重常量合计 1.0；`enum GoldFrequency { Daily, Weekly, Monthly, Quarterly }`；最少样本 250 / 52 / 60 / 20；陈旧容忍 14 / 16 / 90 / 130 天；10 年滚动窗口 mid-rank 分位；缺失项按有效权重重归一化；`BuildRealGoldPrice` 月末金价 ÷ 当月 CPI × 100；`BuildTrendDeviation` 相对 3 年滚动均线偏离；`BuildHistory` 用 Fenwick 树逐金价日线回溯，11 项齐备后开始）。
- **App 会话与 ViewModel**：`GoldSession`（`TotalInputSources=14`，`RefreshInputsCoreAsync` 并发 12 路，`RefreshRealtimeCoreAsync` 返回 `(Spot, Shanghai)` 分时刷新）；`GoldViewModel` 新增 `MarketXau / MarketShfe`、`PriceMarketOptions / SelectPriceMarketCommand`、`PriceUnitText`、11 项 `Catalog`（三层 kind、方向、来源提示）、`FrequencyOf`、`FormatValue`（CFTC 手数格式化为 `+168,557 手`）、历史温度/估值说明文案与 `BuildInputKey` 11 路。
- **界面**：`GoldView.xaml` 金价走势头部右列固定 290px 并新增“金价市场” chips（`ChipRadioStyle`，`GroupName="GoldPriceMarket"`），价格单位绑定 `PriceUnitText`，说明/徽章/估值说明文案更新；三个区块、估值 3 列网格、弹窗与温度计结构不变。
- **QA 脚本**：`ScreenshotRunner` 新增 `LogGoldPrice`，`CaptureGoldAsync` 增加沪金切换（`SelectPriceMarketCommand.Execute("shfe")` → `14-gold-shanghai.png`、近1月/近1年 → `14-gold-shanghai-1y.png`、切回现货）与 11 项估值/温度计日志；`CaptureNarrowGoldAsync` 同步记录 11 项读数。
- **版本**：`1.19.0` / FileVersion `1.19.0.0`（`BondWeather.App.csproj`、`build.ps1`、`MainWindow.xaml` 侧栏版本行同步）。
- **测试**：`tests/BondWeather.Core.Tests/GoldTests.cs` 重写并扩充为 10 项黄金测试（新浪日线/分时（含沪金夜盘）、美联储 H.10、WGC、IMF CPI、GPR 空输入、SPDR 持仓→月度净流、Tradingster CFTC、11 项权重/方向/合成温度/历史末点、缺失重归一化）；`dotnet test` **85 通过 / 0 失败 / 0 跳过**。

### 最终构建验收（v1.19.0）

| 检查 | 结果 |
| --- | --- |
| `dotnet test`（核心库） | **85 通过 / 0 失败 / 0 跳过**（原 75 项 + 黄金测试 10 项） |
| 构建 | `build.ps1` 发布成功：`dist\BondWeather.exe` **63,401,277 字节**，SHA-256 `6B743C2F00665708B38DBE1F3E6825B255E3D9E008EE615E08BA78C918F3CBB1`。**说明**：最终构建为修改源码后的增量构建，未做“删除 bin/obj 后连续两次干净构建”的哈希一致性复核（此前中间构建大小为 63,401,229 / 63,401,276 字节，哈希不同，已被最终构建覆盖）；如需校验可删除 `src`、`tests` 下 `bin/obj` 后重跑 `build.ps1`。 |
| `--screenshots` 自动验收（最终 exe，`artifacts\qa_v1190c`，14:22–14:23） | 退出码 **0**；`runner.log` 253 行，非空 `error` 记录 0 条；输出 79 个文件（77 张 PNG + `runner.log` + `qa-drawdown.csv`）；`docs/screenshots` 共 88 张（本次刷新/新增 77 张，新增 `14-gold-shanghai.png`、`14-gold-shanghai-1y.png`） |
| 金价走势（现货黄金） | `market='现货黄金 XAU'; marketOptions='现货黄金 XAU*,沪金主连 AU'; unit='美元/盎司'; text='3,593.62'; change='-5.70  -0.16%'; range='分时 · 07:00–14:19 · 440 个点'; baseline=3599.32; source='新浪财经 · 现货黄金 XAU/USD（美元/盎司）'; badge='实时 · 现货黄金'`；近1月 23 / 近1年 259 / 近10年 2,591 / 全部 5,185 点，切回分时恢复 |
| 金价走势（沪金主连） | `market='沪金主连 AU'; unit='元/克'; text='777.86'; change='-0.46  -0.06%'; range='分时 · 21:00–14:07 · 505 个点'; baseline=778.32; source='新浪财经 · 沪金主连 AU0（元/克）'; badge='实时 · 沪金主连'; snapshot='沪金主连  777.86 元/克  -0.06%'`；近1月 22 交易日、近1年 243 交易日；切回现货恢复 440 点 |
| 黄金估值 | `verdict='黄金估值综合温度 42.4° · 中性（11/11 项指标可用）'; date='估值数据截至 2026-12-23'; rows=11; available=11/11`；各指标值与分位/热度见上表；弹窗 3 类（实际利率、EPU、央行购金）正常，`metricCharts=1` |
| 金价温度计 | `score='42.4°'; zone='中性'; verdict='金价中性 · 估值均衡'; components=11; historyPoints=2334; historyRange='2017-12 至 2026-12  ·  2,334 个交易日'; coldThreshold='40°'`；历史末点 = 当前温度；观察区间 近5年 1,293 / 近10年 2,334 / 全部 2,334 |
| 刷新 | `done=True; badge='实时 · 现货黄金'; price='3,590.75'; range='分时 · 07:00–14:06 · 427 个点'; valuationRows=11/11; temp='42.4°'; historyPoints=2334; error=''; notice=''` |
| 窄屏 1240×820 | 黄金页、估值详情弹窗、温度计与历史温度图完整显示（`13-narrow-gold*.png`）；`valuationRows=11/11; temp='42.4°'; historyPoints=2334; coldThreshold='40°'` |
| 回归 | 债券页：债市温度计 82.8°（过热 · 高估），股债性价比 6.11%（近10年分位 85%，股票性价比高）；红利页：估值数据截至 2026-12-22，综合温度 78.3°（偏热 · 高估），中证红利低波估值弹窗 72.3°（六项指标完整），刷新 `withData=6/6; live=6/6`，提示“有 4 只红利指数未更新成功，已保留最近一次可用数据”（中证接口限流，不影响估值与温度） |

### 已知说明（v1.19.0）

- 新浪财经为公开期货行情转发接口（现货黄金 XAU、沪金主连 AU0、WTI、现货白银），非交易所直连；分时仅覆盖当前交易时段（现货 07:00 起、沪金夜盘 21:00 起，北京时间），非交易时段展示最近一次数据。东方财富 `122.XAU` / `113.aum` 仅作回退，本轮验收沙箱下东方财富多次返回 `HTTP=000`，故以新浪为主源。
- 美元指数取美联储 H.10 名义广义美元指数（`JRXWTFB_N.B`，与 FRED DTWEXBGS 同源），日频；最新值可能有 2–5 个交易日发布滞后（本次 2026-12-18）。
- 全球央行净购金为 WGC 季度需求口径（吨，当季全部央行净买入），较月度储备数据有发布滞后；GPR、EPU、IMF CPI、GLD 持仓均为月频；CFTC 为周频（每周五发布上周二数据，本次 2026-12-16）；各频率有独立最少样本与陈旧容忍（日 250 / 14 天、周 52 / 16 天、月 60 / 90 天、季 20 / 130 天）。
- 综合温度与分项热度为按公开历史分位的相对估值指标，权重按用户设计的模型固定，不构成黄金价格预测或投资建议。

---

# 历史验收记录 · v1.18.0

验收时间：2026-12-23（北京时间 10:55–10:58，盘中）  
验收构建：`dist\BondWeather.exe`，63,308,843 字节  
SHA-256：`89841DB709CDA7C7CB33A0E9DD9275EE41F07C50656D910D1B80CAEB231D2A99`  
环境：Windows x64，.NET 9 SDK 9.0.302；WPF Release 自包含单文件发布。

## v1.18.0 本轮需求验收（黄金数据接入与金价温度计）

| 本次指令 | 实现与验证 |
| --- | --- |
| 1. 金价走势：帮我找到一个可靠的数据源接入 2. 黄金估值：接入美债实际利率、美元指数、金油比、金铜比、中国央行购金数量、美国 EPU 数据 3. 金价温度计由黄金估值的这一系列指标加权得到，具体权重你自己定 | ① **金价走势**：接入东方财富现货黄金 XAU/USD（`122.XAU`）——分时 `trends2`（当日 07:00 起 1 分钟收盘 + `preClose` 昨收）与日线 `kline`（1992-05-19 起 8,998 条）。实测：默认分时 239 点（07:00–10:58），昨收基准线 3599.60，最新价 3,606.04 美元/盎司（+6.44 / +0.18%，红涨）；区间切换 近1月 23 点（2026-11-23 至 2026-12-23，3,635.45 → 3,606.12）、近1年 259 点（2025-12-23 起，4,484.75 → 3,606.12）、近10年 2,598 点（2016-12-23 起，1,133.82 起）、全部 8,998 点（1992-05-19 起，337.55 起），切回分时恢复分时与昨收基准线；历史区间 `baseline=NaN`，悬停显示收盘价 / 当日 / 区间累计。② **黄金估值**：六项指标全部接入并显示最新值、近 10 年滚动分位与热度、口径说明：美债实际利率 30%（2.86%，分位 99%，热度 1°）、美元指数 20%（106.21，93%，7°）、金油比 10%（42.90，76%，76°）、金铜比 10%（659.01，83%，83°）、中国央行购金 15%（+64 万盎司，90%，90°）、美国 EPU 15%（236.4，73%，73°）。点击指标卡打开历史曲线弹窗：美债实际利率固定窗口最低 -1.19% · 中位 0.79% · 最高 2.95% · 样本 2,499 个交易日，观察区间 近1年 251 点 / 近3年 748 点 / 近5年 1,249 点 / 近10年 2,499 点 / 全部 5,997 点（2003-01-02 起），切换区间不改变分位与热度；EPU 弹窗全部 1,523 个月（1900-01 起，窗口样本 121 个月）、央行购金弹窗全部 557 个月（1980-07 起，窗口最低 0 · 最高 +103 万盎司）；曲线为单张 `ChartKind.Metric` 大图、不画纵轴数字。③ **金价温度计**：权重自定为 美债实际利率 30% / 美元指数 20% / 金油比 10% / 金铜比 10% / 中国央行购金 15% / 美国 EPU 15%（合计 100%，实际利率与美元指数越低越热、按 100 − 分位计分，其余越高越热、按分位计分）；综合温度 = Σ(有效权重 × 热度) = 0.3 + 1.4 + 7.6 + 8.3 + 13.5 + 11.0 = **42.2°「中性」**（`金价中性 · 估值均衡`）；新增历史温度走势 2,598 点（2016-12-23 47.3° → 2026-12-23 42.2°，末点 = 当前温度），观察区间 近5年 1,300 点 / 近10年 2,598 点 / 全部 3,726 点（2012-08 起，最高 82.8° · 最低 20.0° · 均值 52.9°）。寒冷刻度滑块 40°→30° 时仪表盘 `gaugeThreshold=30`、温度历史图 `chartThresholds='30'`，恢复 40° 并写回 `settings.json`。 |

### 实现要点（v1.18.0）

- **Core 数据层**：新增 `Models/GoldModels.cs`（`GoldPricePoint`、`GoldIntradayPoint`、`GoldIndicatorPoint`、`GoldInputs`、`GoldIndicatorKeys`）、`Data/GoldDataClient.cs`（东方财富 K 线 / trends2 解析、美国财政部实际收益率 CSV 按年拉取 2003 起、PolicyUncertainty.com US EPU CSV、IMF IFS `M.CN.RAFAGOLDV_OZT` JSON、国家外汇管理局“官方储备资产”年度页 + `.xlsx` 解析，单位统一为万盎司 / 月度净购金）、`Analytics/GoldValuationAnalytics.cs`（六项固定权重、滚动 10 年 mid-rank 分位、日频 ≥250 / 月频 ≥60 样本、陈旧容忍 14 / 75 天、缺失按有效权重重归一、Fenwick 树逐日回溯历史温度）。
- **Core 测试**：新增 `tests/BondWeather.Core.Tests/GoldTests.cs` 4 项（各解析器、权重的方向与合成、缺失重归一化、SAFE Excel 每第二格取值），`dotnet test` 79 项全部通过。
- **App 会话与缓存**：`GoldSession` 改为真实抓取（并发拉取 7 路输入 + 分时，单源失败保留旧值与缓存并给出局部提示；全部失败时若无缓存给出错误提示），缓存文件 `cache\gold-inputs.json`；`App.xaml.cs` 注入 `new GoldSession(new GoldDataClient(http), cache)`；`MainViewModel` 为黄金页增加 3 小时 `RefreshHistoryAsync` 节奏。
- **ViewModel**：`GoldViewModel` 重写——金价走势（默认分时、9 个区间 chips、价格与涨跌、昨收基准）、黄金估值（六项指标卡 + 综合结论 + 指标详情弹窗与 1y/3y/5y/10y/all 观察区间）、金价温度计（仪表盘、分项权重 / 分位 / 热度 / 贡献、历史温度走势与 5y/10y/all 观察区间、寒冷刻度持久化）；分析结果按输入特征缓存，60 秒实时刷新只更新分时。
- **界面**：`GoldView.xaml` 按真实内容重写三个区块（含可点击指标卡、估值详情弹窗 overlay、历史温度图与寒冷刻度）；`TimeSeriesChart` 的 Index / Temperature 悬停标签支持点位自带 `TooltipLabel` / `TooltipValue`（缺省仍为原“指数 / 债市温度”，不影响债券与红利页）。
- **QA 脚本**：`ScreenshotRunner` 扩展 `CaptureGoldAsync`（分时与 1m/1y/10y/all 区间、六项指标与分位、估值详情弹窗与 1y/3y/5y/10y/all 区间、EPU 与央行购金详情、温度历史 5y/10y/all、寒冷刻度 30°→40°、整页刷新）并新增 `CaptureNarrowGoldAsync`（1240×820）。截图 18 张：`14-gold-top / valuation / temperature / temperature-history / bottom / range-1y / range-10y / temperature-cold30 / valuation-detail*.png` 与 `13-narrow-gold*.png`。
- **版本**：`1.18.0` / FileVersion `1.18.0.0`（csproj、build.ps1、侧栏版本行同步）。

### 最终构建验收（v1.18.0）

| 检查 | 结果 |
| --- | --- |
| `dotnet test`（核心库） | **79 通过 / 0 失败 / 0 跳过**（原有 75 项 + 新增 4 项黄金测试） |
| 构建 | 删除 `src`、`tests` 下全部 `bin/obj` 与旧 `dist\BondWeather.exe` 后连续做了**两次**干净构建，两次产物大小与 SHA-256 完全一致：`dist\BondWeather.exe` **63,308,843 字节**，SHA-256 `89841DB709CDA7C7CB33A0E9DD9275EE41F07C50656D910D1B80CAEB231D2A99` |
| `--screenshots` 自动验收（最终 exe，`artifacts\qa_v1180_final`，10:55–10:58） | 退出码 **0**；无 `last-error.log`；共 77 个文件；1480×980 与 1240×820 截图全部产出 |
| 金价走势 | `badge='实时 · 现货黄金'`；`snapshot='现货黄金 3,606.04 美元/盎司 +0.18%'`；默认 `分时*`，`rangeOptions=分时*,近1月,近3月,近6月,近1年,近3年,近5年,近10年,全部`；分时 239 点、baseline=3599.60；1m 23 点、1y 259 点、10y 2,598 点、all 8,998 点；切回分时恢复；`error='' notice=''` |
| 黄金估值 | `has=True; rows=6; available=6/6; verdict='黄金估值综合温度 42.2° · 中性（6/6 项指标可用）'; date='估值数据截至 2026-12-23'`；各指标 `value / percentile / heat` 见上；详情弹窗 `role='利率水平 · 越低越热（反向计分 100 − 分位）'`、窗口统计与区间点数见上、`metricCharts=1`；EPU 与央行购金弹窗正常 |
| 金价温度计 | `score='42.2°'; zone='中性'; verdict='金价中性 · 估值均衡'; components=6; history=True; historyPoints=2598; coldThreshold='40°'`；分项贡献合计 42.1°/42.2°（四舍五入）；历史末点 42.2° 与当前一致；寒冷刻度 `viaSlider=True; slider=30; gaugeThreshold=30; chartThresholds='30'` → 恢复 40° |
| 刷新 | `done=True; badge='实时 · 现货黄金'; valuationRows=6/6; temp='42.2°'; historyPoints=2598; error=''; notice=''` |
| 窄屏 1240×820 | 黄金页、估值详情弹窗、温度计与历史温度图完整显示（`13-narrow-gold*.png`）；`valuationRows=6/6; temp='42.2°'; coldThreshold='40°'` |
| 回归 | 债券页：债市温度计 82.8°（过热 · 高估），股债性价比 6.11%（近10年分位 85%，股票性价比高）；红利页：六只指数 6/6 有数据、综合 78.3°（偏热 · 高估）、中证红利低波弹窗 72.3°（近10年 2,443 点）、估值详情 6 张 Metric 曲线、寒冷刻度 30° → `chartThresholds='30'`（中证日线接口仍限流，提示“有 4 只红利指数未更新成功，已保留最近一次可用数据”，估值与温度不受影响）；`settings.json` 三项寒冷刻度均为 40 |

### 已知说明（v1.18.0）

- 金价、美元指数、WTI、COMEX 铜为东方财富公开行情接口转发，分时仅覆盖当日 07:00 起（北京时间），非交易时段展示最近一次数据；美债实际利率 2003 年起（美国财政部按年 CSV，24 个年度文件并发 4 个拉取），美国 EPU 为 1900 年起月度指数，中国央行黄金储备为 IMF IFS 月度序列并用外管局近两年 Excel 覆盖最新月份，月度数据存在发布滞后（陈旧容忍 75 天）。
- 综合温度与分项热度为按公开历史分位计算的相对估值指标，权重为本工具自定（30/20/10/10/15/15），不构成黄金价格预测或投资建议。

---

# 历史验收记录 · v1.17.0

验收时间：2026-12-23（北京时间 09:31–09:34，盘前）  
验收构建：`dist\BondWeather.exe`，63,268,838 字节  
SHA-256：`EDB205921FE24327DDEEE3654CA68AC96A018E7DEA21440203EF3164EFC16245`  
环境：Windows x64，.NET 9 SDK 9.0.302；WPF Release 自包含单文件发布。

## v1.17.0 本轮需求验收（黄金板块框架）

| 本次指令 | 实现与验证 |
| --- | --- |
| 接下来做第三个大板块，第三个大板块是黄金：① 金价走势，默认显示分时图，可以选择显示历史金价；② 黄金估值，使用几个指标和算法对黄金进行系统估值（具体指标和算法稍后给出）；③ 金价温度计，通过黄金估值给出的指标加权判断黄金现在的实际温度（高估还是低估）。先搭个框架出来，下一条指令再详细填充 | ① **金价走势**：侧边栏新增“黄金”板块入口（`MainViewModel.GoldSectionKey = "gold"`），页面第一区块为“金价走势”——默认选中 `分时`，观察区间 chips 提供 `分时 / 近1月 / 近3月 / 近6月 / 近1年 / 近3年 / 近5年 / 近10年 / 全部`（`PriceRangeOptions`、`SelectPriceRangeCommand`），切换后区间文案与空态提示即时更新；金价数据源尚未接入时显示明确空态“金价分时数据待接入 / 金价近1年历史数据待接入…”而非空图。② **黄金估值**：第二区块预留“黄金估值”，包含 估值指标 / 最新数值 / 历史分位 / 估值结论 四个占位格与说明文字，标注“系统估值 · 指标与算法待接入”。③ **金价温度计**：第三区块预留 0–100° 半圆仪表盘（`ThermometerGauge`，Score=NaN 空态）、中性结论横幅“等待黄金估值指标接入”、分项权重与贡献占位区，以及自定义寒冷刻度线滑块（默认 40°，保存于 `settings.json` 的 `GoldThermometerColdThreshold`，刻度线以下以蓝色显示）。实测：点击侧栏“黄金”后 `active=True; title='黄金研究工作台'; tagline='金价 · 估值 · 温度计'; badge='框架 · 待接入'`；`rangeOptions=分时*,近1月,近3月,近6月,近1年,近3年,近5年,近10年,全部`，依次切 近1年 / 近10年 / 全部 / 分时 文案与提示同步更新；寒冷刻度滑块真实拖动 40°→30°（`slider=30`）再恢复 40°；截图 `14-gold-top.png`、`14-gold-bottom.png` 已核对。 |

### 实现要点（v1.17.0）

- **新增文件**：`Services/GoldSession.cs`（数据源占位，预留 `RefreshAllAsync / RefreshHistoryAsync / RefreshRealtimeAsync`）、`ViewModels/GoldViewModel.cs`（三区块状态、区间 chips、寒冷刻度设置持久化、`GoldValuationIndicatorUi` 与 `GoldTemperatureComponentUi` 预留给下一步）、`Views/GoldView.xaml` 与 `Views/GoldView.xaml.cs`。
- **导航与宿主**：`MainViewModel` 新增 `GoldSectionKey = "gold"`、`Gold` 属性、`IsGoldSection`、`SelectSectionAsync` 的金色分支、`RefreshCommand` 与 `AutoRefreshActivePageAsync` 路由；`WorkspaceTitle / WorkspaceTagline` 增加黄金分支；`App.xaml` 增加 `GoldViewModel → GoldView` 数据模板；`App.xaml.cs` 注入 `GoldSession`。
- **界面**：`MainWindow.xaml` 侧边栏新增“黄金”（金色“金”图标、“走势 · 估值 · 温度计”），新增黄金板块说明文字，版本行改为 `v1.17.0  债券 · 红利 · 黄金  ·  仅供研究参考`；`AppSettings` 新增 `GoldThermometerColdThreshold = 40`。
- **QA 脚本**：`ScreenshotRunner` 新增 `CaptureGoldAsync`——切换黄金板块、记录三区块状态与 `rangeOptions`、依次切换 `1y / 10y / all / intraday`、拖动寒冷刻度滑块 40°→30°→40°，产出 `14-gold-top.png`、`14-gold-bottom.png`。
- **版本**：`1.17.0` / FileVersion `1.17.0.0`（csproj、build.ps1、侧栏同步）。
- **测试**：Core 未改，`dotnet test` 75 项全部通过；新增交互由 `--screenshots` 自动验收覆盖。

### 最终构建验收（v1.17.0）

| 检查 | 结果 |
| --- | --- |
| `dotnet test`（核心库） | **75 通过 / 0 失败 / 0 跳过** |
| 构建 | 删除 `src`、`tests` 下全部 `bin/obj` 与旧 `dist\BondWeather.exe` 后发布，连续做了**两次**干净构建，两次产物大小与 SHA-256 完全一致：`dist\BondWeather.exe` **63,268,838 字节**，SHA-256 `EDB205921FE24327DDEEE3654CA68AC96A018E7DEA21440203EF3164EFC16245`（未做另一路径源码副本的二次复建） |
| `--screenshots` 自动验收（最终 exe，`artifacts\qa_v1170`，09:31–09:34） | 退出码 **0**；无 `last-error.log`；共 55 个文件；1480×980 与 1240×820 截图全部产出；黄金框架检查通过，债券页与红利页回归全部通过 |
| 黄金板块框架 | `IsGoldSection=True`、`title='黄金研究工作台'`、`tagline='金价 · 估值 · 温度计'`、`badge='框架 · 待接入'`；`rangeOptions=分时*,近1月,近3月,近6月,近1年,近3年,近5年,近10年,全部`；切 1y → `近1年 · 等待数据 / 金价近1年历史数据待接入`，10y、all 同理，切回分时恢复；`valuation=False`（无虚构数值）；`thermometer=False`（空仪表盘）、`components=0`；寒冷刻度滑块 `viaSlider=True; slider=30` → 恢复 `slider=40`，`settings.json` 写回 40 |
| 回归 | 债券页与红利页全部自动检查通过；`settings.json` 中 `BondThermometerColdThreshold = DividendThermometerColdThreshold = GoldThermometerColdThreshold = 40` |

### 已知说明（v1.17.0）

- 黄金板块本轮仅搭建界面框架：金价数据源（分时与历史日线）、黄金估值指标与算法、金价温度计分项与权重均未接入，界面显示“待接入 / 等待数据”占位，不展示任何虚构行情或估值结论。
- 下一步将按下发口径在 `GoldSession` 接入金价数据、在 `Core` 新增黄金估值分析与测试，并填充 `GoldView` 的估值表与温度计分项。

---

# 历史验收记录 · v1.16.0

验收时间：2026-12-22（北京时间 17:51–17:52 进行界面验收；A 股与港股均已收盘）  
验收构建：`dist\BondWeather.exe`，63,262,863 字节  
SHA-256：`80BB9B5DF95F7960542871A715D1A3BD65C4172515E68F5B3A3CE685A1FF9BD7`  
环境：Windows x64，.NET 9 SDK 9.0.302；WPF Release 自包含单文件发布。

## v1.16.0 本轮需求验收

| 本次指令 | 实现与验证 |
| --- | --- |
| 红利估值板块点开的曲线纵轴字体都叠在一起了，把纵轴字体去掉，然后在右上角加上一年三年五年十年全部的历史曲线功能 | ① **去掉纵轴字体**：估值详情弹窗六行曲线使用 `ChartKind.Metric`（高度 66px），原来 `TimeSeriesChart.DrawYAxis` 对每个刻度都绘制纵轴数字，数字上下叠在一起。现改为 `Metric` 曲线只画水平网格线、跳过纵轴文字与纵轴刻度标签，并把 `PlotRect` 的左边距由 62px 收窄为 12px（紧凑模式 8px），曲线横向铺满；横轴日期、悬停 tooltip（日期 + 数值）、分位/中位/底色均保持不变。实测弹窗内 6 张 `Metric` 曲线 `metricCharts=6`，`12-dividend-valuation-detail.png`、`12-dividend-valuation-detail-1y.png`、`13-narrow-dividend-valuation-detail.png` 已核对无纵轴数字、无叠字。② **右上角历史曲线观察区间**：`DividendViewModel` 新增 `ValuationDetailRangeOptions`（`近1年 / 近3年 / 近5年 / 近10年 / 全部`，默认全部）、`SelectValuationDetailRangeCommand`，`DividendView.xaml` 估值详情弹窗头部下方新增一行，左侧说明“指标历史曲线 · 分位与中位按近 10 年窗口计算，不随观察区间变化”，右上角为“观察区间” chips；切换后 `BuildValuationDetail` 对六项指标分别以“该指标最新日期向前 N 年”为下界截取曲线（ROE 按报告期、年线偏离率按指数日线），并同步改写底部说明。实测 H30269（估值数据截至 2026-12-21）：默认全部 `rangeOptions=近1年,近3年,近5年,近10年,全部*`，六项点数 3,162 / 3,162 / 3,162 / 52 / 3,162 / 3,387（2013-12-19 起，年线偏离率 2013-01-11 起）；近1年 242 / 242 / 242 / 5 / 242 / 242（2025-12-22 至 2026-12-21，ROE 2025-09-30 至 2026-09-30）；近3年 726 / 726 / 726 / 13 / 726 / 726（2023-12-21 起）；近5年 1,212 / 1,212 / 1,212 / 21 / 1,212 / 1,212（2021-12-21 起）；近10年 2,428 / 2,428 / 2,428 / 41 / 2,428 / 2,429（2016-12-21 起）；切回全部恢复 3,162 / 52 / 3,387。各区间下分位、中位与温度不变（股息率 4.49% · 10年分位 45% · 中位 4.76%、PE 8.97 · 78%、PB 0.85 · 61%、ROE 8.99% · 2%、股债利差 9.63% · 22%、年线偏离率 +0.66% · 36%、可用权重 100/100 · 温度 70.5° · 偏热 · 高估）；标普红利低波50 弹窗回归正常（可用权重 100/100 · 温度 92.7° · 过热 · 极度高估，PE/PB/股债利差 1,595 点、股息率 1,236 点、年线偏离率 509 点、ROE 无数据）。截图 `12-dividend-valuation-detail.png`、`12-dividend-valuation-detail-1y.png`、`12-dividend-valuation-detail-3y.png`、`12-dividend-valuation-detail-5y.png`、`12-dividend-valuation-detail-10y.png`、`12-dividend-valuation-detail-spcllhcp.png`、`13-narrow-dividend-valuation-detail.png`。 |

### 实现要点（v1.16.0）

- **Controls**：`TimeSeriesChart.DrawYAxis` 对 `ChartKind.Metric` 只画水平网格线、不画纵轴文字（并从 switch 中移除 Metric 的数字分支）；`PlotRect` 中 `Metric` 单独走左侧 12px（紧凑 8px）的窄边距分支。
- **ViewModel**：`DividendViewModel` 新增 `ValuationDetailRangeDefs`（`1y/3y/5y/10y/all` → 1/3/5/10/0 年）、`_valuationDetailRangeKey`（默认 `all`）、`ValuationDetailRangeOptions`、`SelectValuationDetailRangeCommand`、`SyncValuationDetailRangeOptions`；`BuildValuationDetail(info, m, rangeKey)` 与 `BuildIndicator(..., rangeYears)` 按指标最新日期向前 N 年截取曲线点；底部说明按所选区间动态生成。
- **Views**：`DividendView.xaml` 估值详情弹窗由 3 行改为 4 行，新增“观察区间” chips 行（`ChipRadioStyle`、`GroupName="ValuationDetailRange"`），指标列表与底部说明依次下移一行。
- **QA 脚本**：`ScreenshotRunner` 记录 `rangeOptions`、`metricCharts`，依次切换 `1y / 3y / 5y / 10y / all` 并输出 `LogValuationDetailRange`（各指标点数与起止日期、说明文字），新增截图 `12-dividend-valuation-detail-{1y,3y,5y,10y}.png`；窄屏弹窗回归保留。
- **版本**：`1.16.0` / FileVersion `1.16.0.0`（csproj、build.ps1、侧栏版本行同步）。
- **测试**：Core 分析与测试用例未改，`dotnet test` 75 项全部通过；新增交互由 `--screenshots` 自动验收覆盖。

### 最终构建验收（v1.16.0）

| 检查 | 结果 |
| --- | --- |
| `dotnet test`（核心库） | **75 通过 / 0 失败 / 0 跳过** |
| 构建 | 删除 `src`、`tests` 下全部 `bin/obj` 与旧 `dist\BondWeather.exe` 后发布，连续做了**两次**干净构建，两次产物大小与 SHA-256 完全一致：`dist\BondWeather.exe` **63,262,863 字节**，SHA-256 `80BB9B5DF95F7960542871A715D1A3BD65C4172515E68F5B3A3CE685A1FF9BD7`（未做另一路径源码副本的二次复建） |
| `--screenshots` 自动验收（最终 exe，`artifacts\qa_v1160`，17:51–17:52） | 退出码 **0**；无 `last-error.log`；共 59 个文件；1480×980 与 1240×820 截图全部产出；债券页与红利页回归全部通过 |
| 估值详情弹窗 | 真实点击估值表首行打开 H30269；6 张 `Metric` 曲线无纵轴数字；默认全部：3,162 / 3,162 / 3,162 / 52 / 3,162 / 3,387 点；近1年 242 / 242 / 242 / 5 / 242 / 242；近3年 726 / 726 / 726 / 13 / 726 / 726；近5年 1,212 / 1,212 / 1,212 / 21 / 1,212 / 1,212；近10年 2,428 / 2,428 / 2,428 / 41 / 2,428 / 2,429；分位/中位/温度在切换前后不变；SPCLHCP 弹窗正常；1240×820 弹窗完整 |
| 债市温度计回归 | `score=82.9; zone='过热 · 高估'`；10年国债 1.521% / 1% / 99 / 29.8°、期限利差 0.467% / 29% / 71 / 14.2°、信用利差 0.501% / 55% / 45 / 9.0°、股债比价 5.02 倍 / 99% / 99 / 29.8°；观察区间近10年 2,500 点（最高 99.0° / 最低 21.1° / 均值 68.3°）、近5年 1,248 点（99.0° / 57.3° / 83.1°）、全部 2,636 点（99.0° / 21.1° / 68.9°）；启动寒冷刻度 40°，滑块 30° → `ColdThreshold=30`，恢复 40° |
| 红利回归 | 综合 75.8°（偏热 · 高估），六只指数 70.5 / 80.4 / 71.9 / 92.7 / 68.5 / 70.8°；指数温度弹窗 H30269 70.5°（近10年 2,443 / 近5年 1,217 / 全部 3,176 点）；刷新 `withData=6/6; live=0/6; charts=5; valuation='估值数据截至 2026-12-22'; temperature='75.8°'; notice='有 4 只红利指数未更新成功，已保留最近一次可用数据。'` |
| 本机设置 | 验收后 `settings.json`：`BondThermometerColdThreshold=40`、`DividendThermometerColdThreshold=40` |

### 已知说明（v1.16.0）

- **估值详情弹窗不再显示纵轴刻度数字**：曲线高度仅约 66px，为避免数字重叠，只保留水平网格线；具体数值可通过悬停 tooltip、左侧最新值和分位、以及各行中位数读取。其他图表（指数、债市温度、红利温度等）的纵轴不受影响。
- **观察区间只作用于曲线展示**：分位、中位数、分位窗口说明与温度始终按近 10 年窗口（不足按全部可得）计算，不随右上角区间切换变化；ROE 按报告期截取，近1年通常只有 5 个报告期。
- **数据时点**：验收时 H30269 估值截至 2026-12-21，SPCLHCP 截至 2026-12-22；债市温度计 82.9° 来自 17:46 快照（10 年期国债收益率 1.521%），与 v1.15.0 记录的 82.6°（1.515%）差异来自收益率快照更新，权重口径未变。

---

# 历史验收记录 · v1.15.0

验收时间：2026-12-22（北京时间 17:22 前后进行界面验收；A 股与港股均已收盘）  
验收构建：`dist\BondWeather.exe`，63,261,546 字节  
SHA-256：`D2F6205223C87040165A8A4D74E8BB96B81C513E8BAE08268A424EA4381E46FA`  
环境：Windows x64，.NET 9 SDK 9.0.302；WPF Release 自包含单文件发布。

## v1.15.0 本轮需求验收

| 本次指令 | 实现与验证 |
| --- | --- |
| 债券那个历史温度走势不太准，把权重改一下吧，十年期国债收益率权重改到30%，股债比价改到30%，信用利差改到20% | `ValuationAnalytics` 四个分项固定权重改为：`YieldLevelWeight = 0.30`（原 0.35）、`EquityBondWeight = 0.30`（原 0.20）、`CreditSpreadWeight = 0.20`（原 0.25）、`TermSpreadWeight = 0.20`（维持不变），合计仍为 100%。当前温度（`AnalyzeThermometer`）与历史温度走势（`AnalyzeThermometerHistory`，逐日回溯）共用同一组权重常量，历史曲线同步按新权重重算；`ValuationView.xaml` 顶部口径说明同步改为“10 年期国债收益率（30%）、期限利差（10年 − 1年，20%）、信用利差（5年AAA中短票 − 5年国债，20%）与股债比价（沪深300盈利收益率 ÷ 10年国债，30%）”。实测（2026-12-22 收盘数据）：当前温度由调整前的 **79.8°「偏热 · 偏高」** 变为 **82.6°「过热 · 高估」**；分项 10年期国债收益率 1.515%（近5年分位 0% · 热度 100 · 权重 30% · 贡献 29.9°）、期限利差 0.467%（28% · 72 · 20% · 14.3°）、信用利差 0.512%（57% · 43 · 20% · 8.6°）、股债比价 5.02 倍（99% · 99 · 30% · 29.8°），合计 82.6°。历史温度走势（默认近10年，2,500 点，2016-12 至 2026-12）：最高 99.0°（2024-01-10）· 最低 21.1°（2018-02-28）· 均值 68.3°；近5年 1,248 点（2021-12 起，最高 99.0° · 最低 57.3° · 均值 83.1°）；全部 2,635 点（2016-06 起，最高 99.0° · 最低 21.1° · 均值 68.9°）。截图 `10-valuation-top.png`、`10-valuation-history.png`、`10-valuation-history-5y.png`、`10-valuation-history-all.png` 已核对。 |

### 实现要点（v1.15.0）

- **Core**：`ValuationAnalytics` 权重常量调整（`YieldLevelWeight` 0.35→0.30、`CreditSpreadWeight` 0.25→0.20、`EquityBondWeight` 0.20→0.30、`TermSpreadWeight` 保持 0.20），并加注释说明四项权重合计为 1；`AnalyzeThermometer` 与 `AnalyzeThermometerHistory` 均按新权重计算，`EffectiveWeight` 由权重归一化得到，界面分项“权重 30% / 20% / 20% / 30%”与贡献自动跟随。
- **Views**：`ValuationView.xaml` 债市温度计口径说明文字中的四项权重更新为 30% / 20% / 20% / 30%。
- **测试**：`Thermometer_adds_equity_bond_ratio_component_and_history` 的权重断言更新为 0.30 / 0.20 / 0.20 / 0.30，并新增“四项权重合计 = 1”断言；其余用例不变，`dotnet test` 75 项全部通过。
- **版本**：`1.15.0` / FileVersion `1.15.0.0`（csproj、build.ps1、侧栏版本行同步）。
- **文档 / 截图**：README、docs/BUILD.md、docs/QA.md 同步；`docs/screenshots` 与 `docs/qa/runner.log` 由本次 `--screenshots` 输出覆盖更新（截图文件名不变）。

### 最终构建验收（v1.15.0）

| 检查 | 结果 |
| --- | --- |
| `dotnet test`（核心库） | **75 通过 / 0 失败 / 0 跳过** |
| 构建 | 删除 `src`、`tests` 下全部 `bin/obj` 与 `dist` 后执行发布，连续做了**两次**干净构建，两次产物大小与 SHA-256 完全一致：`dist\BondWeather.exe` **63,261,546 字节**，SHA-256 `D2F6205223C87040165A8A4D74E8BB96B81C513E8BAE08268A424EA4381E46FA`（未做另一路径源码副本的二次复建） |
| `--screenshots` 自动验收（最终 exe，`artifacts\qa_v1150`，17:21–17:23） | 退出码 **0**；无 `last-error.log`；共 55 个文件；1480×980 与 1240×820 截图全部产出；债券页与红利页回归全部通过 |
| 债市温度计 | `score=82.6; zone='过热 · 高估'; verdict='债市过热 · 估值高估'; components=4`（10年国债 1.515% / 0% / 100 / 29.9°、期限利差 0.467% / 28% / 72 / 14.3°、信用利差 0.512% / 57% / 43 / 8.6°、股债比价 5.02 倍 / 99% / 99 / 29.8°，合计 82.6°）；页面分项权重显示 30% / 20% / 20% / 30%；观察区间默认近10年 2,500 点（2016-12 至 2026-12，最高 99.0° / 最低 21.1° / 均值 68.3°），近5年 1,248 点（2021-12 起，最高 99.0° / 最低 57.3° / 均值 83.1°），全部 2,635 点（2016-06 起，最高 99.0° / 最低 21.1° / 均值 68.9°），切回近10年 2,500 点；启动时寒冷刻度 40°，滑块 30° → `ColdThreshold=30`、图表 `coldThreshold=30`，恢复 40° |
| 红利温度计回归 | `score='75.8°'; zone='偏热 · 高估'; verdict='综合 6/6 只指数，红利低波整体处于「偏热 · 高估」区间。'; components=7; indexes=6`；六只指数 70.5 / 80.4 / 71.9 / 92.7 / 68.5 / 70.8°（权重均为 100%，历史点数 3,176 / 1,622 / 2,338 / 1,594 / 414 / 868）；卡片点击弹窗 H30269 当前 70.5°（权重 100%），近10年 2,443 点 / 近5年 1,217 点 / 全部 3,176 点；滑块 30° → 全部 `DividendTemperature` 曲线 `chartThresholds='30'`，恢复 40° |
| 估值 / 刷新 / 窄屏回归 | 估值数据截至 2026-12-22；股债性价比：利差 6.10%（近10年分位 85%，股票性价比高）、沪深300 PE 13.14、盈利收益率 7.61%、股债比价 5.02 倍；刷新后 `withData=6/6; live=0/6; charts=5; valuation='估值数据截至 2026-12-22'; temperature='75.8°'; error=''`（中证日线接口仍限流，4 只中证指数保留缓存并提示）；1240×820 窄屏 `10-narrow-valuation-top.png`、`10-narrow-valuation-history.png`、`13-narrow-dividend-*.png` 完整 |
| 本机设置 | 验收后 `settings.json`：`BondThermometerColdThreshold=40`、`DividendThermometerColdThreshold=40` |

### 已知说明（v1.15.0）

- **权重为本工具设定**：债市温度计四项权重（30% / 30% / 20% / 20%）为固定权重，不是任何机构的官方结论；调整权重会改变读数与档位（本次同一数据下由 79.8°「偏热 · 偏高」变为 82.6°「过热 · 高估」）。
- **历史温度与当前温度口径一致**：历史温度走势逐日回溯时每个交易日都使用同一组新权重，并按各自滚动 5 年窗口计算分项热度；曲线末点与当前温度使用同一组权重与窗口定义。
- **其余功能未改**：观察区间（近5年 / 近10年 / 全部）、自定义寒冷刻度线（默认 40°）、红利温度计与估值板块均未改动，本次验收作为回归确认。

---

# 历史验收记录 · v1.14.0

验收时间：2026-12-22（北京时间 16:51–16:52 进行界面验收；A 股与港股均已收盘）  
验收构建：`dist\BondWeather.exe`，63,261,570 字节  
SHA-256：`2FA603DC02F7E0908F6754A47CA2503439E604BA616387291C9CEDF068288D54`  
环境：Windows x64，.NET 9 SDK 9.0.302；WPF Release 自包含单文件发布。

## v1.14.0 本轮需求验收

| 本次指令 | 实现与验证 |
| --- | --- |
| 1. 红利温度计那里，6 个指数加上鼠标点击指数卡片弹出新窗口的功能，新窗口会显示这个指数的历史温度 | 六张“各指数历史温度与当前温度”卡片改为 `Button`（`ClickableCardButtonStyle`，无悬停提示框），绑定 `OpenTemperatureDetailCommand`（参数 `IndexId`），卡片标题追加“历史 ›”提示。新增温度详情弹窗（`IsTemperatureDetailOpen` / `TemperatureDetail`，`Panel.ZIndex=26`）：头部为指数名称、代码与市场徽章、全称、当前温度与档位（按档位配色）徽章、关闭按钮；其下为“当前 xx° · 档位 · 权重 100%”与观察区间 chips；中间为 300px 高历史温度大图（`ChartKind.DividendTemperature`，0–100° 固定刻度、五档色带、悬停显示日期/温度/区间）；底部给出区间起止、交易日数、最高/最低/均值与口径说明。验收通过**真实按钮点击**第一张卡片打开（`id=h30269; temp='70.5°'; zone='偏热 · 高估'; verdict='当前 70.5° · 偏热 · 高估 · 权重 100%'`），`12-dividend-temperature-detail.png` 已核对。 |
| 2. 债市温度计的观察区间也显示 5 年、10 年、全部，红利温度计指数卡片点击弹窗之后的观察区间也显示 5 年、10 年、全部 | ① 债市温度计“历史温度走势”卡片右上角新增“观察区间” chips：`近5年 / 近10年 / 全部`（默认近10年），`SelectThermometerRangeCommand` 仅过滤全量历史温度（`AnalyzeThermometerHistory` 结果）的展示范围并重算区间文字与最高/最低/均值；当前温度与分项仍按近 5 年滚动分位定义（来源行注明“观察区间只切换历史温度的展示范围”）。实测：近10年 2,500 点（2016-12 至 2026-12，最高 98.9° · 最低 22.1° · 均值 69.1°）→ 近5年 1,248 点（2021-12 起，最高 98.9° · 最低 55.7° · 均值 83.0°）→ 全部 2,635 点（2016-06 起，最高 98.9° · 最低 22.1° · 均值 69.8°）→ 切回近10年 2,500 点。② 红利指数温度弹窗新增“观察区间” chips：`近5年 / 近10年 / 全部`（默认近10年），切换后按最新温度日期向前 5/10 年过滤该指数历史温度并重算统计。实测 H30269：近10年 2,443 点（2016-12-21 起，最高 96.4° · 最低 8.8° · 均值 47.9°）、近5年 1,217 点（2021-12-21 起，最高 79.5° · 最低 8.8° · 均值 43.8°）、全部 3,176 点（2013-12-20 起，最高 99.1° · 最低 8.8° · 均值 51.4°）。截图 `10-valuation-history-5y.png`、`10-valuation-history-all.png`、`12-dividend-temperature-detail-5y.png`、`12-dividend-temperature-detail-all.png` 已核对。 |
| 3. 债市温度计和红利温度计都加上一个用户可以自定义的刻度线，刻度线以下的部分用蓝色显示，表示寒冷 | ① 设置：`AppSettings` 新增 `BondThermometerColdThreshold` / `DividendThermometerColdThreshold`（默认 40°，保存到本机 `settings.json`，重启保留）；两处仪表盘卡片下方各新增“寒冷刻度线”滑块（0–100，步长 1，拖动即时生效）。② 仪表盘：`ThermometerGauge.Threshold`（默认 NaN 隐藏）；刻度线以下轨道染为浅蓝、填充弧 0→刻度为蓝色（>刻度部分为暖色渐变），并在刻度处画蓝色刻度标记。③ 历史曲线：`TimeSeriesChart.ColdThreshold`（仅 `Temperature` / `DividendTemperature` 生效）；刻度线以下覆盖淡蓝色带，曲线位于阈值以下的部分以蓝色曲线 + 蓝色渐变面积重绘，并绘制蓝色虚线及“寒冷刻度 xx°”标签（小卡片只显示“xx°”）；债市历史曲线、红利六张指数卡片小曲线、指数温度弹窗大曲线全部生效。实测：拖动滑块到 30° → 债市 `ColdThreshold=30` 且图表属性为 30、红利 `ColdThreshold=30` 且页面全部 `DividendTemperature` 曲线 `ColdThreshold=30`；再拖回 40°（`settings.json` 回执两项均为 40）。截图 `10-valuation-history-cold30.png`、`12-dividend-temperature-cold30.png`、`10-valuation-top.png` 已核对。 |

### 实现要点（v1.14.0）

- **Controls**：`ThermometerGauge` 新增 `Threshold` DP 与蓝色冷段/刻度标记绘制；`TimeSeriesChart` 新增 `ColdThreshold` DP、`DrawColdOverlay`（裁剪到阈值以下的蓝色面积+曲线重绘、阈值虚线与标签、小图紧凑标签）与冷色带底色。
- **App / ViewModel**：`ValuationViewModel` 新增 `ThermometerRangeOptions` / `SelectThermometerRangeCommand` / `ColdThreshold` / `ColdThresholdText`（注入 `AppSettings`），`RebuildThermometerHistory` 拆分全量历史与 `ApplyThermometerRange`；`DividendViewModel` 新增 `OpenTemperatureDetailCommand` / `CloseTemperatureDetailCommand` / `SelectTemperatureDetailRangeCommand` / `TemperatureDetailRangeOptions` / `IsTemperatureDetailOpen` / `TemperatureDetail`（`DividendTemperatureDetailUi`）/ `ColdThreshold`，`DividendTemperatureIndexUi` 新增 `IndexId`，`RebuildTemperatureDetail` 按观察区间过滤并生成统计；`MainViewModel` 将 `settings` 传入两个 VM。
- **Views**：`ValuationView.xaml` 温度计仪表盘卡片加入滑块，历史温度走势头部加入观察区间 chips、底部增加区间文字与统计、图表绑定 `ColdThreshold`；`DividendView.xaml` 仪表盘加入滑块、指数卡片改为可点击按钮并绑定 `ColdThreshold`、新增温度详情弹窗；两个视图更新功能说明文字。
- **QA 脚本**：`ScreenshotRunner` 记录 `coldThreshold`、`range`、`points`、`rangeText`、`stats`，真实拖动 `Slider` 到 30° 再恢复 40°，点击真实温度卡片打开弹窗；新增截图 `12-dividend-temperature-detail{,-5y,-all}.png`、`12-dividend-temperature-cold30.png`、`10-valuation-history-{5y,all,cold30}.png`、`13-narrow-dividend-temperature-detail.png`。
- **版本**：`1.14.0` / FileVersion `1.14.0.0`（csproj、build.ps1、侧栏版本行同步）。
- **测试**：Core 分析未改，`dotnet test` 75 项全部通过（沿用 v1.13.0 用例）；新增交互均由 `--screenshots` 自动界面验收覆盖。

### 最终构建验收（v1.14.0）

| 检查 | 结果 |
| --- | --- |
| `dotnet test`（核心库） | **75 通过 / 0 失败 / 0 跳过** |
| 构建 | 删除 `src`、`tests` 下全部 `bin/obj` 后运行 `build.ps1`；`dist\BondWeather.exe` **63,261,570 字节**，SHA-256 `2FA603DC02F7E0908F6754A47CA2503439E604BA616387291C9CEDF068288D54`（单次干净构建，未做另一路径副本二次复建） |
| `--screenshots` 自动验收（最终 exe，`artifacts\qa_v1140`，16:51–16:52） | 退出码 **0**；无 `last-error.log`；共 55 个文件；1480×980 与 1240×820 截图全部产出；债券页回归全部通过 |
| 债市温度计 | `score=79.8; zone='偏热 · 偏高'; components=4`（10年国债 1.515% / 0% / 100 / 34.8°、期限利差 0.467% / 28% / 72 / 14.3°、信用利差 0.512% / 57% / 43 / 10.8°、股债比价 5.02 倍 / 99% / 99 / 19.9°）；观察区间默认近10年（2,500 点，2016-12 至 2026-12，最高 98.9° / 最低 22.1° / 均值 69.1°），近5年 1,248 点（2021-12 起，最高 98.9° / 最低 55.7° / 均值 83.0°），全部 2,635 点（2016-06 起，最高 98.9° / 最低 22.1° / 均值 69.8°），切回近10年 2,500 点；滑块 30° → `ColdThreshold=30`、图表 `coldThreshold=30`，恢复 40° |
| 红利温度计 | `score='75.8°'; zone='偏热 · 高估'; verdict='综合 6/6 只指数，红利低波整体处于「偏热 · 高估」区间。'; components=7; indexes=6`；卡片点击弹窗 H30269 当前 70.5°（权重 100%），近10年 2,443 点 / 近5年 1,217 点 / 全部 3,176 点；六只指数历史温度点数 3,176 / 1,622 / 2,338 / 1,594 / 414 / 868（标普红利低波50 因数息路估值更新至 2026-12-22 变为 92.7°）；分项：估值位置 20.4% · 88° · +17.8°、股息率 20.4% · 73° · +14.9°、股债利差 20.4% · 82° · +16.6°、年线偏离率 15.3% · 55° · +8.4°、ROE 3.3% · 94° · +3.1°、PE 10.2% · 86° · +8.8°、PB 10.2% · 61° · +6.2°（合计 75.8°）；滑块 30° → `ColdThreshold=30`、全部温度曲线 `chartThresholds='30'`，恢复 40° |
| 估值 / 刷新 / 窄屏回归 | 估值数据截至 2026-12-22；H30269 行 `4.49% (10年分位 45%) | 8.97 (78%) | 0.85 (61%) | 8.99% (2%) | 9.63% (22%) | 78% (偏高) | +0.66% (36%)`；SPCLLHCP 当日更新 `4.15% (近5.1年分位 1%) | 9.75 (98%) | 0.93 (98%) | — | 8.74% (3%) | 98% | +5.66% (85%)`；刷新后 `withData=6/6; charts=5; valuation='估值数据截至 2026-12-22'; temperature='75.8°'; error=''`（中证日线限流，4 只保留缓存并提示）；1240×820 下 `13-narrow-dividend-temperature-detail.png` 等窄屏截图完整 |
| 本机设置 | 验收后 `settings.json`：`BondThermometerColdThreshold=40`、`DividendThermometerColdThreshold=40`（滑块拖动已恢复默认值） |

### 已知说明（v1.14.0）

- **观察区间的含义**：债市温度计的观察区间只改变历史温度曲线的展示范围与区间统计，当前温度与分项仍按近 5 年滚动分位定义；红利指数温度弹窗的观察区间只过滤该指数已有历史温度的展示范围，不重新计算温度。
- **寒冷刻度线**：默认 40°（对应红利温度“偏冷 / 中性”分界）；刻度线与滑块为纯展示设置，不参与温度计算。刻度值分别持久化到本机 `settings.json`，不影响其他设置。
- **中证日线限流**：验收时（16:51 前后）中证指数日线接口仍对当前 IP 临时限流，4 只中证系指数保留缓存并提示“有 4 只红利指数未更新成功，已保留最近一次可用数据”；估值（易方达 / 数息路）与温度计算不受影响。

---

# 历史验收记录 · v1.13.0

验收时间：2026-12-22（北京时间 15:57–15:58 进行界面验收；A 股与港股均已收盘）  
验收构建：`dist\BondWeather.exe`，63,254,381 字节  
SHA-256：`7B4C0D91A9C51D26040FD452CA5680EC6B54D1A05FCD82267F273C28F002AB7C`  
环境：Windows x64，.NET 9 SDK 9.0.302；WPF Release 自包含单文件发布。

## v1.13.0 本轮需求验收

| 本次指令 | 实现与验证 |
| --- | --- |
| 1. 红利指数走势里的卡片点开详情，小于一年的数据年化收益不显示 | 详情弹窗仅在区间为 **近1年 / 近3年 / 近5年 / 近10年 / 全部** 且区间数据跨度 ≥ 360 个自然日时显示“年化收益”统计卡（6 列）；**分时 / 近1月 / 近3月 / 近6月**（以及数据不足 360 天的区间）不显示该卡片，其余 5 张统计卡自动排为 5 列（`ShowAnnualized=false, StatColumns=5`）。实测 H30269：近1年 `showAnnualized=True, statColumns=6`，年化 +0.50%（按 365 个自然日折算）；近1月（22 个交易日，−1.87%）、近3月（60 日，+3.50%）、近6月（126 日，+7.41%）、分时（242 点，+0.89%）均 `showAnnualized=False, statColumns=5, annualized='--', annualizedSub=''`；近3年 +6.20%、近5年 +4.38%（1826 天）、近10年 +3.99%（3652 天）、全部 +7.04%（5469 天）仍显示；SPCLLHCP 近10年 +10.66%（按 1096 天，数据仅约 3 年）。截图 `12-dividend-detail-1m.png`（5 卡）与 `12-dividend-detail.png`（6 卡）已核对。 |
| 2. 恒生港股通央企红利和标普红利50虽然没有 ROE，但是温度计权重还是要设置为 100%，去掉 ROE 那一项计算即可 | `DividendValuationAnalytics.Evaluate`：当缺失的只有 ROE（其余六项可用，合计 95）时，单指数计算直接去掉 ROE 一项、其余六项按 95 归一化（估值位置 20/95、年线偏离率 15/95 等），同时该指数的权重 `AvailableWeight` 记为 **100**，不再按 95 折减计入综合温度。实测 SPCLLHCP 与 HSSCSOY 卡片均显示“权重 100%”，估值详情徽章为“可用权重 100/100 · 温度 90.6° · 过热 · 极度高估”/“可用权重 100/100 · 温度 70.8° · 偏热 · 高估”；综合温度按六只等权（各 100）加权。单元测试同步断言 100 权重、归一化权重合计 1、20/95 与 15/95、综合权重 100。 |
| 3. 估值板块的顺序要改一下，改成：指数——股息率——PE——PB——ROE，其他不变 | 表头与行模板、`DividendValuationRowUi.Cells` 顺序改为 **指数｜股息率｜PE｜PB｜ROE｜股债利差｜估值位置｜年线偏离率**（后三项位置不变）；估值详情弹窗同步为 股息率 / PE / PB / ROE / 股债利差 / 年线偏离率。实测 H30269 行：`4.49% (10年分位 45%) | 8.97 (10年分位 78%) | 0.85 (10年分位 61%) | 8.99% (10年分位 2%) | 9.63% (10年分位 22%) | 78% (偏高 · 10年分位) | +0.66% (10年分位 36%)`，其余五只数值不变仅列序调整。 |
| 4. 鼠标悬停在估值板块的卡上的时候，不要弹出那个蓝色框 | 移除估值表格单元格模板 `ValuationCellTemplate` 的 `ToolTip="{Binding Tip}"`、估值行按钮的 `ToolTip="点击查看…"`，以及估值详情弹窗指标行的 `ToolTip="{Binding Note}"`；估值板块说明文字同步去掉“悬停单元格查看计算口径”。点击任意一行仍打开估值详情弹窗。 |
| 5. 红利温度计显示每一只指数单独的历史温度曲线和当前温度，然后再算出综合温度 | 核心新增逐日回溯的单指数温度历史 `DividendValuationMetrics.TemperatureHistory`（经 `Summarize` 挂到 `DividendIndexTemperature.History`）：每个交易日只使用当日及之前可得的数据，各指标按该序列最近观测日的滚动近 10 年窗口计算分位 / 中位与热度分（ROE 按最近一期报告期延续、年线偏离率用当日 250 日均线偏离），可用权重不足 40 的日期跳过，末点与当前温度一致；滑动窗口用坐标压缩 + 树状数组（Fenwick）求分位与中位数，O(n log n)。界面温度计下方新增“各指数历史温度与当前温度”3 列 × 2 行卡片：名称、当前温度（按档位配色）与档位、0–100° 历史温度曲线（新增 `ChartKind.DividendTemperature`：固定 0/50/100° 刻度、五档色带、悬停显示日期·温度·所处区间）、历史起点 / 交易日数 / 权重 100%。综合温度仍由各指数温度按权重加权得到，仪表盘与“指标权重与贡献”保留。最上方三栏布局调整为 仪表盘 + 综合指标权重与贡献。 |

### 各指数历史温度曲线实测（2026-12-22 15:57 验收）

| 指数 | 当前温度 | 档位 | 历史曲线点数 | 历史起点 | 曲线末点 | 权重 |
| --- | --- | --- | --- | --- | --- | --- |
| 中证红利低波 H30269 | 70.5° | 偏热 · 高估 | 3,176 | 2013-12-20 | 70.5° | 100% |
| 东证红利低波 931446 | 80.4° | 过热 · 极度高估 | 1,622 | 2020-04-22 | 80.4° | 100% |
| 红利低波100 930955 | 71.9° | 偏热 · 高估 | 2,338 | 2017-05-31 | 71.9° | 100% |
| 标普红利低波50 SPCLLHCP | 90.6° | 过热 · 极度高估 | 1,593 | 2021-11-21 | 90.6° | 100% |
| 中证A500红利低波 932422 | 68.5° | 偏热 · 高估 | 414 | 2025-04-10 | 68.5° | 100% |
| 恒生港股通央企红利 HSSCSOY | 70.8° | 偏热 · 高估 | 868 | 2023-06-13 | 70.8° | 100% |

综合温度 **75.4°（偏热 · 高估）**，综合 6/6；分项（有效权重 / 热度分 / 贡献）：估值位置 20.4% / 88° / +17.8°、股息率 20.4% / 71° / +14.4°、股债利差 20.4% / 82° / +16.7°、年线偏离率 15.3% / 55° / +8.4°、ROE 3.3% / 94° / +3.1°、PE 10.2% / 86° / +8.8°、PB 10.2% / 61° / +6.2°（合计 75.4°）。

### 最终构建验收（v1.13.0）

| 检查 | 结果 |
| --- | --- |
| `dotnet test`（核心库） | **75 通过 / 0 失败 / 0 跳过**（v1.12.0 的 74 项 + 新增 `Dividend_temperature_history_is_rebuilt_from_data_available_on_each_day`；更新 `Dividend_temperature_renormalises_partial_data_and_excludes_insufficient_indexes` 的无 ROE 权重断言为 100） |
| 构建 | 删除 `src`、`tests` 下全部 `bin/obj` 后运行 `build.ps1`；`dist\BondWeather.exe` **63,254,381 字节**，SHA-256 `7B4C0D91A9C51D26040FD452CA5680EC6B54D1A05FCD82267F273C28F002AB7C`（单次干净构建，未做另一路径副本二次复建） |
| `--screenshots` 自动验收（最终 exe，`artifacts\qa_v1130`，15:57–15:58） | 退出码 **0**；无 `last-error.log`；共 47 个文件；1480×980 与 1240×820 截图全部产出（新增 `12-dividend-detail-1m.png`、`12-dividend-temperature-indexes.png`、`13-narrow-dividend-temperature-indexes.png`） |
| 估值板块 | `估值数据截至 2026-12-21`；8 列表头顺序 指数 / 股息率 / PE / PB / ROE / 股债利差 / 估值位置 / 年线偏离率；六行数值同 v1.12.0 仅 PE 与 PB 位置互换；单元格与行无 ToolTip 绑定（XAML 静态核对） |
| 估值详情弹窗 | H30269 指标顺序 股息率 / PE / PB / ROE / 股债利差 / 年线偏离率，曲线点数 3,162 / 3,162 / 3,162 / 52 期 / 3,162 / 3,387；SPCLLHCP `verdict='可用权重 100/100 · 温度 90.6° · 过热 · 极度高估'`，ROE 仍“暂无公开数据” |
| 红利温度计 | `score='75.4°'; zone='偏热 · 高估'; verdict='综合 6/6 只指数…'; components=7; indexes=6`；六张历史温度卡片（见上表）曲线均正常渲染，末点等于当前温度 |
| 刷新 | `done=True; withData=6/6; charts=5; valuation='估值数据截至 2026-12-21'; temperature='75.4°'; error=''`；本轮验收期间中证日线接口限流，提示“有 4 只红利指数未更新成功，已保留最近一次可用数据”，估值与温度不受影响 |
| 窄屏 1240×820 | `withData=6/6; charts=5/6; valuationRows=6; temperature='75.4°'`；8 列估值表、温度计顶部（仪表盘 + 综合贡献）、六张指数历史温度卡片（3 列 × 2 行）、详情弹窗 5/6 统计卡与估值详情弹窗均完整显示 |
| 债券页回归 | 全部通过（见 `docs/qa/runner.log`） |

### 实现要点（v1.13.0）

- **Core `DividendValuationAnalytics`**：`DividendValuationMetrics.TemperatureHistory` 与 `DividendIndexTemperature.History`；`WindowSnapshot` + `RollingWindowStats`（坐标压缩 + 树状数组维护滑动 10 年窗口，求分位与中位数）；`BuildTemperatureHistory` 按日期并集逐日汇总七项得分（同 Evaluate 的权重与 40 门槛）；`AvailableWeight` 在“仅缺 ROE”时为 100。
- **App**：`ChartKind.DividendTemperature`（`TimeSeriesChart` 中 0–100 固定轴/0-50-100 刻度/五档色带/紧凑边距/悬停显示指数温度与所处区间）；`DividendTemperatureIndexUi` 新增 `Points / HasHistory / HistoryText / ChartMessage`；`DividendView.xaml` 温度计区重排为“仪表盘 + 综合指标权重与贡献”一行与 `TemperatureIndexesPanel`（3×2 卡片，`TimeSeriesChart Kind="DividendTemperature"`，高 86）；详情弹窗 `UniformGrid Columns="{Binding StatColumns}"` 且年化卡片绑定 `ShowAnnualized`；估值表列与详情指标重排、移除悬停 ToolTip。
- **QA 脚本**：`LogDetail` 记录 `showAnnualized / statColumns`；区间遍历新增 1m / 3m / 6m 并截 `12-dividend-detail-1m.png`；温度指数日志增加 `points / first / last`；新增 `12-dividend-temperature-indexes.png`、`13-narrow-dividend-temperature-indexes.png`。
- **版本**：`1.13.0` / FileVersion `1.13.0.0`（csproj、build.ps1、侧栏版本行同步）。

### 已知说明（v1.13.0）

- **中证日线限流**：验收时（15:57–16:00）中证指数日线接口对当前 IP 临时限流，4 只中证系指数的日线刷新失败并保留缓存，页面提示“有 4 只红利指数未更新成功，已保留最近一次可用数据”；估值（易方达 / 数息路）与温度计不受影响，六只历史温度曲线仍正常基于缓存日线计算。
- **历史温度从可用权重 ≥ 40 的日期开始**：中证A500红利低波自 2025-04-10（414 点）、标普红利低波50 自 2021-11-21（1,593 点）；ROE 缺失的指数在 ROE 报告期出现前按其余六项计算（已归一化）。
- **历史温度为模型回溯值**：基于当前可得的历史序列按固定规则逐日重算，不含当时尚未发布的修订数据；仅用于观察估值冷热变化，不构成投资建议。

---

# 历史验收记录 · v1.12.0

验收时间：2026-12-22（北京时间 15:16–15:17 进行界面验收；A 股已收盘，港股仍在交易时段）  
验收构建：`dist\BondWeather.exe`，63,249,195 字节  
SHA-256：`E00F48CD9E986D8715BE6B136E71E9F103C3B80880A36408E221C36457E2BFE6`  
环境：Windows x64，.NET 9 SDK 9.0.302；WPF Release 自包含单文件发布。

## v1.12.0 本轮需求验收

| 本次指令 | 实现与验证 |
| --- | --- |
| 1. 切换数据源补全六个红利指数的股息率 / PB / PE（天天基金有的数据应该能找到） | 改用两个无需鉴权的公开数据源：**易方达指数直通车**（`cdn.efunds.com.cn/etf-net/index_{valuation_percentile│dividend_ratio│financial_indicator}_{code}.json`，覆盖 h30269 / 931446 / 930955 / 932422 / HSSCSOY）与**数息路**（`xushilu.com/api/valuation/{code}/history`，覆盖 SPCLLHCP）。六只指数的 股息率、PB、PE、股债利差、估值位置、年线偏离率全部有值，实测行见下表。 |
| 2. 估值板块再加上 ROE | 估值表由 7 列扩为 **8 列**：指数｜股息率｜PB｜**ROE**｜PE｜股债利差｜估值位置｜年线偏离率。ROE 取自易方达 `financial_indicator` 的 `rOE`（季度报告期序列）：H30269 自 2013-12-31 共 52 期（最新 8.99%）、931446 自 2020-06-30 共 26 期（8.35%）、930955 自 2017-06-30 共 38 期（8.35%）、932422 自 2025-06-30 共 6 期（8.59%）；SPCLLHCP、HSSCSOY 公开源暂无 ROE，格内显示“— 暂无数据”。温度计同步新增 ROE 项（基准权重 5，反向计分：ROE 越高盈利质量越强→越冷，即热度分 = 100 − ROE 分位）。 |
| 3. 所有估值指标加上百分位与曲线图显示 | ① 表格每格统一为“值 + 分位”两行：主值下方一律标注分位口径，如 `10年分位 45%` / `近6.7年分位 21%` / `近5.1年分位 98%`（窗口不足 10 年时如实写明“近 N 年”）。② 点击估值表任意一行打开**估值详情弹窗**：标题区（指数名称、代码与市场、全称、估值日期、可用权重·温度·档位徽章），下方 6 行指标（股息率、PB、ROE、PE、股债利差、年线偏离率）——左列显示当前值、分位徽章、中位数、方向提示与口径说明，右列渲染该指标**全部可得历史曲线**（`TimeSeriesChart Kind="Metric"`，悬停显示日期与数值，无 Y 轴百分号），曲线下方注明分位窗口与样本数及数据来源；无数据的 ROE 显示“暂无公开数据”。 |

### 六个指数估值实测（2026-12-22 15:16 验收，估值数据截至 2026-12-21）

| 指数 | 股息率 | PB | ROE | PE | 股债利差 | 估值位置 | 年线偏离率 | 单指数温度 |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 中证红利低波 H30269 | 4.49%（10年分位 45%） | 0.85（61%） | 8.99%（2%） | 8.97（78%） | 9.63%（22%） | 78%（偏高） | +0.66%（36%） | 70.5°（权重 100） |
| 东证红利低波 931446 | 3.97%（近6.7年 21%） | 0.86（75%） | 8.35%（近6.3年 4%） | 9.28（91%） | 9.27%（15%） | 91%（很高） | +1.86%（34%） | 80.4°（权重 100） |
| 红利低波100 930955 | 4.64%（10年 57%） | 0.86（57%） | 8.35%（近9.3年 3%） | 9.77（91%） | 8.72%（19%） | 91%（很高） | +2.09%（47%） | 71.9°（权重 100） |
| 标普红利低波50 SPCLLHCP | 4.35%（近5.1年 13%） | 0.94（98%） | — | 9.83（98%） | 8.66%（2%） | 98%（很高） | +5.66%（近2年 85%） | 90.6°（权重 95） |
| 中证A500红利低波 932422 | 3.89%（近1.7年 25%） | 0.98（17%） | 8.59%（近1.3年 17%） | 10.59（89%） | 7.93%（24%） | 89%（很高） | +3.95%（53%） | 68.5°（权重 100） |
| 恒生港股通央企红利 HSSCSOY | 5.46%（近3.5年 14%） | 0.63（57%） | — | 6.83（79%） | 13.12%（27%） | 79%（偏高） | −2.51%（近2年 8%） | 70.8°（权重 95） |

> 估值详情弹窗实测（`docs/qa/runner.log`）：H30269 股息率 4.49% / 10年分位 45% / 中位 4.76% / 3,162 点，PB 0.85 / 61% / 0.80 / 3,162 点，ROE 8.99% / 2% / 10.42% / 52 期，PE 8.97 / 78% / 7.00 / 3,162 点，股债利差 9.63% / 22% / 11.58% / 3,162 点，年线偏离率 +0.66% / 36% / +2.74% / 3,387 点；SPCLLHCP 股息率 4.35%（近5.1年 13%）/ 1,235 点，PB 0.94（98%）/ 1,594 点，ROE 无数据，PE 9.83（98%）/ 1,594 点，利差 8.66%（2%）/ 1,594 点，偏离率 +5.66%（近2年 85%）/ 509 点。

### 红利温度计（v1.12.0 口径与实测）

- **七项指标与基准权重（合计 100）**：估值位置 20、股息率 20、股债利差 20、年线偏离率 15、**ROE 5**、PE 10、PB 10。
- **热度分（0–100，越高越贵）**：估值位置 / PB = 分位；股息率 / 股债利差 = 100 − 分位；ROE = 100 − 分位（ROE 处历史高位 = 盈利质量强 = 更冷）；年线偏离率 = `50 + 偏离率 / 20 × 50`（截断 0–100）；PE = `50 + (PE / 十年中位数 − 1) × 100 / 30 × 50`（截断 0–100）。
- **纳入规则**：六只指数可用权重均 ≥ 40（四只 100，SPCLLHCP 与 HSSCSOY 无 ROE 为 95），全部纳入；每只按其可用指标权重重归一化。
- **实测**：综合 **75.4°**（偏热 · 高估），综合 6/6 只；分项（有效权重 / 热度 / 贡献）：估值位置 20.3% / 88° / +17.8°、股息率 20.3% / 71° / +14.4°、股债利差 20.3% / 82° / +16.6°、年线偏离率 15.3% / 55° / +8.4°、ROE 3.4% / 94° / +3.2°、PE 10.2% / 86° / +8.8°、PB 10.2% / 61° / +6.2°（合计 75.4°）。单指数：70.5° / 80.4° / 71.9° / 90.6°（权重 95）/ 68.5° / 70.8°（权重 95）。
- **与上一版（v1.11.1）的变化**：上一版仅 4/6 只纳入、综合 70.2°；本版数据补齐后 6/6 只纳入，综合升至 75.4°（新增指数温度较高，标普红利低波50 达 90.6°）。

### 最终构建验收（v1.12.0）

| 检查 | 结果 |
| --- | --- |
| `dotnet test`（核心库） | **74 通过 / 0 失败 / 0 跳过**（在 v1.11.1 的 72 项基础上新增 `EfIndex_parsers_read_pe_pb_dividend_yield_and_roe_series`、`Xushilu_parser_reads_ascending_history_and_skips_invalid_points`；并重写 `SampleValuationInputs` 与三项估值/温度计断言以覆盖 PE/PB/股息率/ROE 四序列、10 年窗口与七项权重） |
| 构建 | 删除 `src`、`tests` 下全部 `bin/obj` 后运行 `build.ps1`；`dist\BondWeather.exe` **63,249,195 字节**，SHA-256 `E00F48CD9E986D8715BE6B136E71E9F103C3B80880A36408E221C36457E2BFE6`（本轮为单次干净构建，未做另一路径副本二次复建） |
| `--screenshots` 自动验收（最终 exe，`artifacts\qa_final`，15:16–15:17） | 退出码 **0**；无 `last-error.log`；共 44 个文件；1480×980 与 1240×820 截图全部产出 |
| 估值板块（8 列 + 每格分位） | `date='估值数据截至 2026-12-21'; fetch='估值更新  2026-12-22 15:16:44'; rows=6`；六行 7 个指标格全部有值（仅 SPCLLHCP / HSSCSOY 的 ROE 为“— 暂无数据”），每格主值下方均带分位口径 |
| 估值详情弹窗 | h30269：`verdict='可用权重 100/100 · 温度 70.5° · 偏热 · 高估'`，6 个指标均有曲线（points 3162 / 3162 / 52 / 3162 / 3162 / 3387）；spcllhcp：`可用权重 95/100 · 温度 90.6° · 过热 · 极度高估`，5 个指标有曲线（points 1235 / 1594 / 1594 / 1594 / 509），ROE `hasChart=False` 显示“暂无公开数据”；关闭 `closed=True` |
| 红利温度计 | `score='75.4°'; zone='偏热 · 高估'; verdict='综合 6/6 只指数…'; components=7; indexes=6`，分项与单指数见上 |
| 刷新 | `done=True; withData=6/6; charts=5; valuation='估值数据截至 2026-12-21'; temperature='75.4°'; notice=''; error=''`（验收时港股未收盘，`live=1/6`） |
| 窄屏 1240×820 | `withData=6/6; charts=5/6; valuationRows=6; temperature='75.4°'`；8 列估值表、三栏温度计、日线详情与估值详情弹窗（h30269 六个指标曲线）均完整显示 |
| 数据一致性抽查 | 自算 10 年分位与易方达源自带 `pETtm10Y` / `pBLf10Y` 一致（如 78.38 vs 78.41、60.58 vs 60.57、91.35 vs 91.35、57.03 vs 56.99）；数息路自算 PE 分位 98.1 与其 `stats.pct` 98.15 相符。实现仍统一用自算分位/中位，便于全部指标同一 10 年窗口口径 |
| 债券页与其余红利回归 | 既有债券与走势/详情用例全部通过（见 `runner.log`） |

### 实现要点（v1.12.0）

- **新增客户端**：`EfIndexValuationClient`（并行取 `valuation_percentile` / `dividend_ratio` / `financial_indicator` 三个 JSON；404 留空；静态解析方法 `ParseValuationPercentile`、`ParseDividendRatio`、`ParseFinancialIndicator`，按日期升序去重）；`XushiluValuationClient`（并行取 `pe_ttm` / `pb` / `dividend_yield_ttm`，解析 `data.series[].{trade_date,value}` 仅保留正值有限值）。
- **模型**：`DividendValuationRaw` 由单一 PE 序列改为 `PeSeries / PbSeries / DividendYieldSeries / RoeSeries` 四条 `DividendMetricPoint(Date, Value)` 序列；`DividendIndexInfo` 新增 `EfIndexCode`、`XushiluCode`；旧 `FundDbValuationClient` 与 `CsIndexClient.GetPeHistoryAsync` 仍保留在代码中供回归，不再被红利页调用。
- **核心算法 `DividendValuationAnalytics`**：所有指标统一输出 `DividendIndicatorStats{Value, Percentile, Median, SampleCount, StartDate, Date, PeriodLabel, HasValue, HasPercentile}`；窗口 = 最新日期向前 10 年（不足用全部可得），`WindowLabel` 标“10年 / 近6.7年 / 近3个月”等；分位为窗口内 ≤ 当前值的占比，中位为中位数；股债利差由 PE 序列逐日对齐 10Y 国债收益率生成，年线偏离率由 ≥250 根日线滑动 250 日均线生成（不足 250 根回退全样本均值单点）；权重与温度公式见上。
- **会话缓存 `DividendSession`**：`RefreshValuationsCoreAsync` 按 `EfIndexCode` / `XushiluCode` 取数，成功则用新序列（失败或缺失时回退保留上次缓存序列），`ValuationDate = max(PE, PB, 股息率最新日期)`，写入 `dividend-valuations.json`；来源文案区分“易方达指数直通车（PE / PB / 股息率 / ROE）”“易方达指数直通车（PE / PB / 股息率）”“数息路（标普红利低波估值 · 平安指数口径：PE / PB / 股息率）”。
- **图表控件**：`TimeSeriesChart` 新增 `ChartKind.Metric`（Y 轴刻度不带 %、紧凑边距、悬停显示 `TooltipLabel: TooltipValue` 单行）；`ChartPoint` 新增可选 `TooltipLabel` / `TooltipValue`。
- **界面**：`DividendView.xaml` 估值表改 8 列，行模板为透明按钮（`ClickableCardButtonStyle`），指数名下方显示代码与“· 曲线 ›”；新增估值详情弹窗（`IsValuationDetailOpen` / `ValuationDetail` / `OpenValuationDetailCommand` / `CloseValuationDetailCommand`），复用 `TimeSeriesChart Kind="Metric"` 按指标绘制历史曲线；温度计与口径说明文案同步更新为七项。
- **QA 脚本**：`ScreenshotRunner` 在红利估值段新增打开首行估值详情（`12-dividend-valuation-detail.png`）、切标普红利低波50 打开详情（`12-dividend-valuation-detail-spcllhcp.png`）、窄屏打开估值详情（`13-narrow-dividend-valuation-detail.png`），并记录各指标值/分位/中位/点数。

### 数据源与已知边界（v1.12.0）

- **公开源限制**：易方达指数直通车不提供 SPCLLHCP，改由数息路覆盖（其 PE / PB 自 2021-11-19 起 1,594 点、股息率 1,235 点）；两家均不提供 SPCLLHCP、HSSCSOY 的 ROE，界面显示“—”且这两只温度权重按 95 归一化。
- **窗口长度不一**：931446 的 PE/PB/股息率自 2021 年前后约 6.7 年、932422 约 1.7 年、HSSCSOY 约 3.5 年，分位在对应可得窗口内计算并在表格与弹窗中明确标注“近 N 年”。
- **验收时点**：2026-12-22 15:16，A 股已收盘（收盘价 2026-12-21 为最新完整日线），港股仍在交易，故 `live=1/6`（HSSCSOY 分时实时），估值日期为 2026-12-21。
- **旧版记录**：以下 v1.11.1 / v1.11.0 验收内容保留作为历史回归参考，其数据源（中证 PE、韭圈儿）与 6 项权重口径已被 v1.12.0 取代。

---

# 历史验收记录 · v1.11.1

验收时间：2026-12-21（北京时间，A 股与港股均已收盘后的 17:47–18:00 进行界面验收）  
验收构建：`dist\BondWeather.exe`，63,236,976 字节  
SHA-256：`EF7CD34D87E959B650D2649A6711511490653A0DB7B1724780934BD0EB15F659`  
环境：Windows x64，.NET 9 SDK 9.0.302；WPF Release 自包含单文件发布。

## v1.11.1 本轮需求验收

| 本次指令 | 实现与验证 |
| --- | --- |
| 红利指数走势放大图里加一个年化收益 | 详情弹窗（放大图）统计卡由 5 张增至 6 张，在“区间涨跌”之后新增“**年化收益**”卡：按所选区间首个与最新交易日收盘点位折算 CAGR——`(末值 ÷ 初值)^(365.25 ÷ 区间自然日数) − 1`，红涨绿跌；子项显示“按 N 个自然日折算”，卡片提示给出起止日期、自然日数与公式说明；切换 分时 / 近1月 / 近3月 / 近6月 / 近1年 / 近3年 / 近5年 / 近10年 / 全部 时同步重算。实测中证红利低波：近1年 **−0.39%**（364 天）、近3年 **+5.90%**（1096 天）、近5年 **+4.12%**（1826 天）、近10年 **+3.90%**（3652 天）、全部 **+6.98%**（5468 天）；标普红利低波50 近10年 **+10.32%**（1095 天）；分时显示“--”并注明“分时区间不折算年化”；区间不足 25 个自然日（`MinAnnualizeDays`）不折算。1480×980 与 1240×820 截图均已核对（`12-dividend-detail*.png`、`13-narrow-dividend-detail.png`）。 |

## v1.11.0 需求的验收对照（回归）

| 本次指令 | 实现与验证 |
| --- | --- |
| 1. 红利指数走势中，曲线图只显示分时的数据，点进每个指数的卡里显示现在的详细数据，详细数据加上三年五年十年全部 | ① 走势区六张卡只画“分时”（1 分钟）曲线，卡片上不再有区间切换（日志 `rangeChipsOnCards=0`），图高 132，底部为“详情 ›”。五只有分时（A 股四只 242 点至 15:00，HSSCSOY 332 点至 16:00），SPCLLHCP 无分时数据，提示“该指数暂无分时走势”并显示收盘价与当日涨跌。② 点击卡片打开详情弹窗，展示原有卡片级详细数据（最新点位、当日涨跌、区间涨跌、区间最高/最低、上涨/下跌交易日与样本数、走势图含悬停、数据区间说明），区间选项为 **分时 / 近1月 / 近3月 / 近6月 / 近1年 / 近3年 / 近5年 / 近10年 / 全部**（默认近1年）。实测 H30269：近1年 242 点 −0.39%、近3年 726 点 +18.77%、**近5年 1,212 点 +22.34%**、**近10年 2,429 点 +46.66%（2016-12-21 起）**、**全部 3,636 点 +174.59%（2012-01-01 起）**、分时 242 点（高 11281.06 / 低 11169.57，昨收 11279.17）。数据源只提供约 3 年的 SPCLLHCP 选近10年显示 758 点并注明“数据源仅提供 2023-12-22 起的日线，近10年按全部可得数据展示”。 |
| 2. 在红利指数走势下面制作一个估值板块，分别显示六个指数的股息率、PB、PE、股债利差、估值位置、年线偏离率，排版自行设计 | 位于走势区下方、标题“估值板块”，右上角显示“估值数据截至 2026-12-18”与“估值更新 2026-12-21 17:22:54”。表格 7 列：指数（名称 + 代码）| 股息率 | PB | PE | 股债利差 | 估值位置 | 年线偏离率。每格主值为指标值、副值为分位/中位/年线，缺失显示“— 暂无数据”。实测 6 行：H30269 4.62%（10年分位 44%）/ 0.86（62%）/ 8.32（10年中位 6.97）/ 10.51%（分位 29%）/ 79%（偏高）/ +0.66%（年线 11106.50）；931446 — / — / 9.03（近6.7年中位 7.78）/ 9.57%（21%）/ 87% / +1.86%；930955 4.81% / 0.86 / 8.94 / 9.68% / 84% / +2.09%；SPCLLHCP 仅 +6.76%；932422 — / — / 10.37（近1.7年中位 9.76）/ 8.14%（19%）/ 91% / +3.95%；HSSCSOY 仅 −2.56%。 |
| 3. 在估值板块下面设计一个红利温度计，综合估值板块的指标给出温度显示，权重自行设计 | 位于估值板块下方、标题“红利温度计”，三栏排版：左栏温度计表盘（五档色带、当前 **70.2°**、档位“偏热 · 高估”）；中栏“各指数温度”六行温度条（67.3° / 76.4° / 64.2° / -- / 77.0° / --，未纳入者标“权重 15 · 未纳入”或“无估值 · 未纳入”）；右栏“指标权重与贡献”六行（基准权重 → 有效权重、热度分、贡献）。结论句“综合 4/6 只指数，红利低波整体处于「偏热 · 高估」区间。”，底部为口径说明。权重与算法见下文。 |

## 数据来源与缺失项（实测结论，如实说明）

| 指标 | 来源 | 覆盖情况 |
| --- | --- | --- |
| 日线（含全历史） | 中证指数 `index-perf`（H30269 / 931446 / 930955 / 932422）；CNBC `ts-api/charts`（SPCLLHCP / HSSCSOY） | 中证四只一次请求返回 2012-01-01 起全部日线（约 3,636 点）；SPCLLHCP / HSSCSOY 仅约 3 年日线（分别自 2023-12-22、2023-12-19 起，758 / 689 点）。 |
| PE（全历史） | 中证指数 `indexCsiDsPe?indexCode=`（`peg` 字段） | 仅四只中证系：H30269 自 2013-12-05（3,312 点，最新 8.32）、931446 自 2020-04-06（1,749 点，最新 9.03）、930955 自 2017-05-05（2,480 点，最新 8.94）、932422 自 2025-04-01（448 点，最新 10.37）。 |
| PB、股息率及分位 | 韭圈儿 `ai2.jiucaishuo.com` 指数估值详情（Referer funddb.cn） | 仅 H30269（`h30269.CSI`）、930955（`930955.CSI`）有 PE / PB / 股息率及 10 年分位，`update_time` 2026-12-18；931446、932422、`SPCLLHCP.SPI`、`HSSCSOY.HI` 均无有效数据。 |
| 估值位置 | 本地计算：最新 PE 在近 10 年 PE 日度序列中的分位 | 四只中证系；窗口不足 10 年按全部可得（931446 近 6.7 年、932422 近 1.7 年），界面如实标注窗口。 |
| 股债利差 | 本地计算：`100 / PE − 10 年期国债收益率`（同日或之前最近值，单位百分点） | 四只中证系；分位取近 10 年日度利差序列。10 年国债来自中债收益率曲线（缓存 5,203 点，至 2026-12-18，1.5054%）。 |
| 年线偏离率 | 本地计算：`最新收盘 / 近 250 日均线 − 1` | 六只全部可用（SPCLLHCP、HSSCSOY 仅此一项）。 |

未采用：xushilu.com 等估值页面口径不明且分位与其它源不一致；不引入新的第三方估值源替代官方 PE。

## 估值板块与红利温度计口径

- **股债利差**：`100 / PE − 10Y 国债收益率`（百分点）。用当日或之前最近的 10 年国债收益率；分位按近 10 年日度利差序列计算（双指针 O(n)）。
- **年线偏离率**：`最新收盘 / 250 日均线 − 1`；样本少于 20 日不计算，均线取最近 250 个交易日。
- **PE 分位 / 中位**：以最新 PE 日期向前推 10 年为窗口，不足则用全部历史；估值位置即该分位。
- **基准权重（合计 100）**：估值位置（PE 分位）25、股息率（100 − 分位）20、股债利差（100 − 分位）20、年线偏离率 15、PE 10、PB（分位）10。
- **热度分（0–100，越高越贵）**：估值位置 / PB = 分位；股息率 / 股债利差 = 100 − 分位；年线偏离率 = `50 + 偏离率 / 20 × 50`（截断 0–100）；PE = `50 + (PE / 十年中位数 − 1) × 100 / 30 × 50`（截断 0–100）。
- **单指数温度**：在可用指标内按基准权重归一化加权（Σ 归一化权重 = 1）。可用权重不足 40 视为“数据不足 / 未纳入”：SPCLLHCP、HSSCSOY 仅有年线偏离率（15），不纳入。
- **综合温度**：各纳入指数温度按其可用权重加权平均。综合分项有效权重 = Σ（指数可用权重 / 总权重 × 指数内归一化权重）× 100，各项贡献 = 有效权重 × 热度分 / 100，贡献之和等于综合温度（实测 25.1 + 5.9 + 17.3 + 9.8 + 8.7 + 3.5 = 70.2°）。
- **五档**：<20 冰点 · 极度低估；20–40 偏冷 · 低估；40–60 中性；60–80 偏热 · 高估；≥80 过热 · 极度高估；数据不足显示“--”与“数据不足”。
- **估值日期**：`max(PE 最新日期, 韭圈儿 update_time)`，不取价格日期（因此为 2026-12-18，而不是把当日收盘价 2026-12-21 混入估值日期）。

## 实现要点

- `DividendIndexInfo.FundDbCode`：仅 `h30269`、`930955` 配置韭圈儿代码。
- `CsIndexClient`：新增 `indexCsiDsPe` 的 PE 全历史抓取与解析（`peg` > 0 且 < 1000、按日期去重排序），限流重试逻辑抽为 `FetchWithGateAsync` 供日线与 PE 共用（2 并发、400ms 间隔、最多 2 次、403 不重试）。
- `FundDbValuationClient`：韭圈儿指数估值详情抓取与解析（`table[].name` 匹配 市盈率 / 市净率 / 股息率，`has_percent=false` 时分位记空）。
- `DividendValuationAnalytics`：估值指标与温度计的核心算法（见上），输出每指数指标、分项得分与贡献、综合温度与分项。
- `DividendSession`：日线起始日改为 2012-01-01；缓存 `dividend-{id}.json` 升级为全历史（检测到旧约 3 年缓存时自动全量重取一次）；新增 `dividend-valuations.json` 缓存估值原始数据；每 3 小时后台刷新日线 + 估值，手动刷新全量。
- `DividendViewModel` / `DividendView.xaml`：卡片仅分时；详情弹窗（9 个区间）；估值表格；温度计三栏；窄屏 1240×820 自适应。

## 最终构建验收

| 检查 | 结果 |
| --- | --- |
| `dotnet test`（核心库） | **72 通过 / 0 失败 / 0 跳过**（v1.10.1 的 65 项 + 6 项红利估值/温度计/区间 + 1 项 `Dividend_annualized_return_compounds_over_calendar_days_and_skips_short_windows`：`Dividend_range_start_supports_ten_years_and_all_history`、`Csindex_pe_history_parser_skips_invalid_rows_and_uses_official_endpoint`、`FundDb_valuation_parser_reads_pb_dividend_yield_and_percentiles`、`Dividend_valuation_metrics_compute_percentile_spread_deviation_and_temperature`、`Dividend_temperature_renormalises_partial_data_and_excludes_insufficient_indexes`、`Dividend_temperature_zones_and_linear_scores_are_bounded`） |
| `--screenshots` 自动验收（最终 exe，`artifacts\shots-v1110`，17:21–17:23） | 退出码 **0**；无 `last-error.log`；1480×980 与 1240×820 截图全部产出 |
| 红利页文案 | `title='红利研究工作台'; tagline='红利低波 · 走势 · 估值 · 温度计'; refresh='↻  刷新行情'; footer='实时行情每 60 秒自动刷新一次'`；版本行 v1.11.0 |
| 走势卡片只分时 | `intradayCharts=5/6; rangeChipsOnCards=0; live=0/6`：中证红利低波 11179.58（日 −0.88%，242 点）、东证红利低波 3465.31（−0.57%，242 点）、红利低波100 11904.45（−0.39%，242 点）、标普红利低波50 3963.82（−1.00%，无分时提示“该指数暂无分时走势”）、中证A500红利低波 3208.25（−0.53%，242 点）、恒生港股通央企红利 4074.69（+0.08%，332 点至 16:00）；`cache=False` |
| 详情弹窗（H30269） | 近1年 242 点 −0.39%（高 11620.31 / 低 9991.03 / 涨 121 / 跌 121）；近3年 726 点 +18.77%；近5年 1,212 点 +22.34%；近10年 2,429 点 +46.66%（2016-12-21 起）；全部 3,636 点 +174.59%（2012-01-01 起）；分时 242 点（高 11281.06 / 低 11169.57，昨收 11279.17）；开合正常 |
| 详情弹窗（SPCLLHCP 近10年） | 758 点 +34.24%，`span='数据源仅提供 2023-12-22 起的日线，近10年按全部可得数据展示（758 个交易日）'` |
| 估值板块 | `date='估值数据截至 2026-12-18'; fetch='估值更新  2026-12-21 17:22:54'; rows=6`，六行数值见上文需求对照表 |
| 红利温度计 | `score='70.2°'; zone='偏热 · 高估'; verdict='综合 4/6 只指数，红利低波整体处于「偏热 · 高估」区间。'; components=6; indexes=6`；分项：估值位置 25% → 有效 29.4% / 85° / +25.1°；股息率 20% → 11.8% / 50° / +5.9°；股债利差 20% → 23.5% / 73° / +17.3°；年线偏离率 15% → 17.6% / 55° / +9.8°；PE 10% → 11.8% / 74° / +8.7°；PB 10% → 5.9% / 59° / +3.5°；指数：67.3° / 76.4° / 64.2° / -- / 77.0° / -- |
| 刷新 | `done=True; withData=6/6; live=0/6; charts=5; badge='实时快照'; valuation='估值数据截至 2026-12-18'; temperature='70.2°'; notice=''; error=''` |
| 窄屏 1240×820 | `withData=6/6; charts=5/6; valuationRows=6; temperature='70.2°'`；走势、估值表、温度计三栏、详情弹窗完整显示 |
| 债券页回归 | 估值温度计 79.7°、股债性价比 6.09%、历史 2,634 点、回撤 2% → 6 段、组合图 6243 / 5203 点、指数详情 6243 点等全部通过 |
| 可复现构建 | 删除 `src`、`tests` 下全部 `bin/obj` 后在本目录全新构建，与不含 `bin/obj/dist/artifacts` 的源码副本放到另一路径全新构建，产物均为 **63,236,976 字节**、SHA-256 `EF7CD34D87E959B650D2649A6711511490653A0DB7B1724780934BD0EB15F659`（副本目录二次构建亦一致）。注意：改源码后原地增量构建（复用旧 `obj`）会得到不同哈希，校验前需删 `bin/obj` |

## 脚本驱动验收记录（摘录自 `docs/qa/runner.log`）

```text
QA dividend section active=True; title='红利研究工作台'; tagline='红利低波 · 走势 · 估值 · 温度计'; refresh='↻  刷新行情'; footer='实时行情每 60 秒自动刷新一次'; busy=True; cards=6
QA dividend card id=h30269; code=H30269; name=中证红利低波; hasData=True; hasChart=True; points=242; latest=11179.58; daily='日 -0.88%'; latestAt='分时 15:00'; range='分时 · 截至 15:00'; rangeReturn='-0.88%'; baseline=11279.17; live=False; cache=False; message=''
QA dividend card id=931446; code=931446; name=东证红利低波; hasData=True; hasChart=True; points=242; latest=3465.31; daily='日 -0.57%'; latestAt='分时 15:00'; range='分时 · 截至 15:00'; rangeReturn='-0.57%'; baseline=3485.30; live=False; cache=False; message=''
QA dividend card id=930955; code=930955; name=红利低波100; hasData=True; hasChart=True; points=242; latest=11904.45; daily='日 -0.39%'; latestAt='分时 15:00'; range='分时 · 截至 15:00'; rangeReturn='-0.39%'; baseline=11951.36; live=False; cache=False; message=''
QA dividend card id=spcllhcp; code=SPCLLHCP; name=标普红利低波50; hasData=True; hasChart=False; points=0; latest=3963.82; daily='日 -1.00%'; latestAt='收盘 15:00'; range=''; rangeReturn='-1.00%'; baseline=NaN; live=False; cache=False; message='该指数暂无分时走势'
QA dividend card id=932422; code=932422; name=中证A500红利低波; hasData=True; hasChart=True; points=242; latest=3208.25; daily='日 -0.53%'; latestAt='分时 15:00'; range='分时 · 截至 15:00'; rangeReturn='-0.53%'; baseline=3225.26; live=False; cache=False; message=''
QA dividend card id=hsscsoy; code=HSSCSOY; name=恒生港股通央企红利; hasData=True; hasChart=True; points=332; latest=4074.69; daily='日 +0.08%'; latestAt='分时 16:00'; range='分时 · 截至 16:00'; rangeReturn='+0.08%'; baseline=4071.32; live=False; cache=False; message=''
QA dividend summary badge='实时快照'; snapshot='数据源快照  2026-12-21 15:00'; fetched='本机快照  2026-12-21 17:22:53'; withData=6/6; live=0/6; intradayCharts=5/6; rangeChipsOnCards=0; error=''; notice=''
QA dividend valuation visible=True; has=True; date='估值数据截至 2026-12-18'; fetch='估值更新  2026-12-21 17:22:54'; rows=6
QA dividend valuation row=h30269; cells='4.62% (10年分位 44%) | 0.86 (10年分位 62%) | 8.32 (10年中位 6.97) | 10.51% (分位 29%) | 79% (偏高 · 10年分位) | +0.66% (年线 11106.50)'
QA dividend valuation row=931446; cells='— (暂无数据)[缺] | — (暂无数据)[缺] | 9.03 (近6.7年中位 7.78) | 9.57% (分位 21%) | 87% (很高 · 近6.7年分位) | +1.86% (年线 3402.17)'
QA dividend valuation row=930955; cells='4.81% (10年分位 56%) | 0.86 (10年分位 56%) | 8.94 (10年中位 7.67) | 9.68% (分位 37%) | 84% (很高 · 10年分位) | +2.09% (年线 11660.22)'
QA dividend valuation row=spcllhcp; cells='— (暂无数据)[缺] | — (暂无数据)[缺] | — (暂无数据)[缺] | — (暂无数据)[缺] | — (暂无数据)[缺] | +6.76% (年线 3750.43)'
QA dividend valuation row=932422; cells='— (暂无数据)[缺] | — (暂无数据)[缺] | 10.37 (近1.7年中位 9.76) | 8.14% (分位 19%) | 91% (很高 · 近1.7年分位) | +3.95% (年线 3086.44)'
QA dividend valuation row=hsscsoy; cells='— (暂无数据)[缺] | — (暂无数据)[缺] | — (暂无数据)[缺] | — (暂无数据)[缺] | — (暂无数据)[缺] | -2.56% (年线 4178.35)'
QA dividend temperature visible=True; score='70.2°'; zone='偏热 · 高估'; verdict='综合 4/6 只指数，红利低波整体处于「偏热 · 高估」区间。'; components=6; indexes=6
QA dividend temperature components: 估值位置=25% → 有效 29.4%/85°/+25.1° | 股息率=20% → 有效 11.8%/50°/+5.9° | 股债利差=20% → 有效 23.5%/73°/+17.3° | 年线偏离率=15% → 有效 17.6%/55°/+9.8° | PE=10% → 有效 11.8%/74°/+8.7° | PB=10% → 有效 5.9%/59°/+3.5°
QA dividend temperature indexes: 中证红利低波=67.3°/偏热 · 高估/ | 东证红利低波=76.4°/偏热 · 高估/权重 70 | 红利低波100=64.2°/偏热 · 高估/ | 标普红利低波50=--/数据不足/权重 15 · 未纳入 | 中证A500红利低波=77.0°/偏热 · 高估/权重 70 | 恒生港股通央企红利=--/数据不足/权重 15 · 未纳入
QA dividend detail open open=True; id=h30269; range='近1年'; hasChart=True; points=242; latest=11179.58; daily='日 -0.88%'; latestAt='收盘 15:00'; rangeText='近1年 · 242 个交易日'; rangeReturn='-0.39%'; high=11620.31; low=9991.03; up=121; down=121; samples='242'; span='数据区间 2025-12-22 至 2026-12-21，共 242 个交易日'; message=''
QA dividend detail 3y open=True; id=h30269; range='近3年'; hasChart=True; points=726; latest=11179.58; daily='日 -0.88%'; latestAt='收盘 15:00'; rangeText='近3年 · 726 个交易日'; rangeReturn='+18.77%'; high=11946.95; low=9301.46; up=388; down=338; samples='726'; span='数据区间 2023-12-21 至 2026-12-21，共 726 个交易日'; message=''
QA dividend detail 5y open=True; id=h30269; range='近5年'; hasChart=True; points=1212; latest=11179.58; daily='日 -0.88%'; latestAt='收盘 15:00'; rangeText='近5年 · 1,212 个交易日'; rangeReturn='+22.34%'; high=11946.95; low=8378.54; up=637; down=575; samples='1,212'; span='数据区间 2021-12-21 至 2026-12-21，共 1,212 个交易日'; message=''
QA dividend detail 10y open=True; id=h30269; range='近10年'; hasChart=True; points=2429; latest=11179.58; daily='日 -0.88%'; latestAt='收盘 15:00'; rangeText='近10年 · 2,429 个交易日'; rangeReturn='+46.66%'; high=11946.95; low=6882.79; up=1,256; down=1,172; samples='2,429'; span='数据区间 2016-12-21 至 2026-12-21，共 2,429 个交易日'; message=''
QA dividend detail all open=True; id=h30269; range='全部'; hasChart=True; points=3636; latest=11179.58; daily='日 -0.88%'; latestAt='收盘 15:00'; rangeText='全部 · 3,636 个交易日'; rangeReturn='+174.59%'; high=11946.95; low=3562.60; up=1,902; down=1,731; samples='3,636'; span='全部可得日线：2012-01-01 至 2026-12-21，共 3,636 个交易日'; message=''
QA dividend detail intraday open=True; id=h30269; range='分时'; hasChart=True; points=242; latest=11179.58; daily='日 -0.88%'; latestAt='分时 15:00'; rangeText='分时 · 截至 15:00'; rangeReturn='-0.88%'; high=11281.06; low=11169.57; up=--; down=--; samples='242 点'; span='分时区间 09:30–15:00，共 242 个分钟点；虚线为昨收 11279.17'; message=''
QA dividend detail spcllhcp-10y open=True; id=spcllhcp; range='近10年'; hasChart=True; points=758; latest=3963.82; daily='日 -1.00%'; latestAt='收盘 15:00'; rangeText='近10年 · 758 个交易日'; rangeReturn='+34.24%'; high=4046.69; low=2952.87; up=374; down=345; samples='758'; span='数据源仅提供 2023-12-22 起的日线，近10年按全部可得数据展示（758 个交易日）'; message=''
QA dividend refresh done=True; withData=6/6; live=0/6; charts=5; badge='实时快照'; valuation='估值数据截至 2026-12-18'; temperature='70.2°'; notice=''; error=''
QA narrow dividend active=True; actual=1240x820; withData=6/6; charts=5/6; live=0/6; valuationRows=6; temperature='70.2°'
```

完整日志：[qa/runner.log](qa/runner.log)；回撤 CSV 样本：[qa/qa-drawdown.csv](qa/qa-drawdown.csv)。

## 实际界面截图（最终 exe 渲染，2026-12-21 17:23）

- [红利板块 · 六只指数分时走势卡片](screenshots/12-dividend.png)
- [红利板块 · 估值板块](screenshots/12-dividend-valuation.png)
- [红利板块 · 红利温度计](screenshots/12-dividend-temperature.png)
- [红利板块 · 页面底部口径说明](screenshots/12-dividend-bottom.png)
- [指数详情弹窗 · 近1年（默认区间）](screenshots/12-dividend-detail.png)
- [指数详情弹窗 · 近10年](screenshots/12-dividend-detail-10y.png)
- [指数详情弹窗 · 全部](screenshots/12-dividend-detail-all.png)
- [指数详情弹窗 · 分时](screenshots/12-dividend-detail-intraday.png)
- [指数详情弹窗 · 标普红利低波50 近10年（注明数据源仅约 3 年）](screenshots/12-dividend-detail-spcllhcp-10y.png)
- [1240×820 窄屏 · 红利页](screenshots/13-narrow-dividend.png)
- [1240×820 窄屏 · 估值板块](screenshots/13-narrow-dividend-valuation.png)
- [1240×820 窄屏 · 红利温度计](screenshots/13-narrow-dividend-temperature.png)
- [1240×820 窄屏 · 详情弹窗](screenshots/13-narrow-dividend-detail.png)

## 已知边界

- **估值数据覆盖不完整是数据源限制**：股息率 / PB 仅 H30269、930955 两只可得；PE / 估值位置 / 股债利差仅四只中证系可得（931446、932422 的 PE 历史分别只有约 6.7 年、1.7 年，分位与中位按全部可得窗口计算并在界面标注）；SPCLLHCP、HSSCSOY 仅年线偏离率，权重 15 不足 40，按规则不纳入温度计（综合 4/6 只）。
- **SPCLLHCP / HSSCSOY 日线仅约 3 年**：CNBC 图表接口的 `5Y` / `10Y` 返回点数稀疏（300–400 点）且起始仅 2019–2020 年，`3Y` / `MAX` 为空，因此未改变取数方式；详情弹窗选近3年及以上区间时会注明“数据源仅提供 yyyy-MM-dd 起的日线，按全部可得数据展示”。
- **SPCLLHCP 暂无分时数据**：走势卡片提示“该指数暂无分时走势”，显示收盘价与当日涨跌；详情弹窗中分时区间同样无曲线。
- **估值日期为 2026-12-18**：最新 PE 与韭圈儿 PB / 股息率的日期均为 2026-12-18（12-21 的当日收盘价不参与估值日期），所以估值板块显示“估值数据截至 2026-12-18”，温度计同样基于该日数据。
- **温度计为相对热度而非收益预测**：五档与权重为自行设计的经验参数，仅用于横向观察估值冷热；PE 分位在近 10 年窗口内计算，窗口长短不同的指数（931446 近 6.7 年、932422 近 1.7 年）分位不完全可比。
- **盘后状态**：本次验收在 17:21–17:23 进行，六只指数均已收盘：五只分时卡“分时 15:00”（HSSCSOY “分时 16:00”），`live=0/6`，右上角仍为“实时快照”、数据源快照 15:00（与 v1.10.1 收盘冻结口径一致）。
- v1.10.x 已知边界仍适用：价格指数不含股息；实时报价与官方日线来自不同渠道可能有极小尾差；中证日线 / PE 接口被 403 限流时回退本地缓存；实时报价只存内存不落盘；中证 PE、韭圈儿估值与日线缓存落盘（`dividend-valuations.json`、`dividend-{id}.json`）。

## 可复现构建验证

- .NET SDK 固定为 **9.0.302**（`global.json`，rollForward=disable）；`Directory.Build.props` 开启 `Deterministic` 与 `ContinuousIntegrationBuild`；公开入口 `build.ps1`（版本 1.11.1 / FileVersion 1.11.1.0）。
- 删除 `src`、`tests` 下 `bin/obj` 后本目录全新 `build.ps1 -SkipTests`，与拷贝不含 `bin/obj/dist/artifacts` 的源码到另一路径全新构建，产物均为 **63,236,976 字节**、SHA-256 `EF7CD34D87E959B650D2649A6711511490653A0DB7B1724780934BD0EB15F659`；副本目录连续两次构建哈希一致。改源码后原地增量重建会复用旧 `obj` 导致哈希不同，校验前请删 `bin/obj`。
- 在另一台电脑上只需要 Windows x64 + .NET SDK 9.0.302（首次测试需要 NuGet 还原）；步骤见 [BUILD.md](BUILD.md)。
