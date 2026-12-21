# 验收记录 · BondWeather v1.11.1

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
