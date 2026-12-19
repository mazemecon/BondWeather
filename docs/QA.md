# 验收记录 · BondWeather v1.8.0

验收时间：2026-12-19（北京时间）  
验收构建：`dist\BondWeather.exe`，63,136,838 字节  
SHA-256：`81A169939B3A9AA4219F9810266557E7AFFC05D37DAA2A43C1849511E5C024BA`  
环境：Windows x64，.NET 9 SDK；WPF Release 自包含单文件发布。

## 本次修改的验收对照

| 本次指令 | 实现与验证 |
| --- | --- |
| 把十年期国债收益率和回撤曲线日期对应上，做在一个表里，但是不要重叠 | 原“回撤曲线”和“十年期国债收益率曲线”两张独立卡片合并为一张 **“回撤 × 十年期国债收益率”** 组合图：上图回撤、下图 10 年国债收益率，**上下两条独立 Y 轴、两个不重叠的绘图区**；两者共享同一条日期轴（同一 X 坐标 = 同一日期、共用竖向日期网格与 X 刻度）。上图为全历史指数回撤（2002-01-04 至 2026-12-18，6,243 点），下图为中债 10 年国债收益率（2006-03-01 至 2026-12-18，5,203 点）；2006 年之前下方无收益率数据（留白），而上方回撤仍正常绘制。 |
| 对应关系 / 同日期查看 | 悬停任意日期位置时，一条竖向参考线贯穿上下两图；同一个 tooltip 同时显示：日期、**回撤 %、前高、10 年国债收益率 %、较前日 BP**。由于两套数据按同一日期坐标映射（不是各自按索引铺满），2002–2006 期间回撤与收益率起始年份的对应关系也能看清楚；下方收益率曲线的起点与 2006 刻度对齐。 |
| 保持原有回撤功能 | 回撤阈值、达标区高亮、阈值线、摘要卡、超过阈值的日期段表、CSV 导出及口径说明全部保留；阈值 1%→2% 实测仍为 14→6 段；原独立“十年期国债收益率曲线”卡片已移除（合并入组合图）。 |

## 组合图设计与口径

- **上图：回撤曲线（%）**：Y 轴仅负值/0，越深表示距历史前高越远；阈值线为红色虚线（如阈值 2% 时显示 `阈值 -2%`），达到/超过阈值的区段用更粗的红色线强调。
- **下图：十年期国债收益率（%，2006 年起）**：中债国债到期收益率曲线 10 年；Y 轴百分比刻度；最新值与日变动显示在图下方右侧。
- **共享日期轴**：两图从同一 `startDate` 到 `endDate` 线性映射 X；每一条竖向日期网格线同时穿过上下两图，X 轴刻度只在下图底部绘制一次。
- **悬停对齐**：鼠标 X → 日期，再分别对回撤序列和收益率序列查找该日期（容差 7 天内）的最近点；同一竖向参考线穿过两图，tooltip 同时列出两套数值。
- 数据源：回撤基于当前观察基准的中债官方财富指数；10 年收益率来自中债“国债及其他债券收益率曲线”历史查询（`gjqx=10`, `qxId=hzsylqx`），按年分段读取（2006-03-01 起）并缓存为 `cache\ten-year-yield.json`。
- 验收时数据：10 年收益率 5,203 个交易日、最新 1.505%、日变动 +1.5BP；回撤全历史 6,243 点；组合图控件读取到 `drawdownPoints=6243; yieldPoints=5203; sharedDateAxis=True`。

## 最终构建运行验收

| 检查 | 结果 |
| --- | --- |
| `dotnet test`（核心库） | **42 通过 / 0 失败 / 0 跳过** |
| 清空 `%LOCALAPPDATA%\BondWeather` 后冷启动最终 exe | QA 退出码 0；无 `last-error.log` |
| 正常启动（已有缓存） | Responding=True；发送 WM_CLOSE 后退出码 **0**；无 `last-error.log` |
| 稳定后 CPU | 启动 10 秒后连续 8 秒约 **2.0% 单个核心** |
| 组合图 | `QA combinedChart drawdownPoints=6243; yieldPoints=5203; sharedDateAxis=True; height=430` |
| 回撤统计回归 | `drawdownSection visible=True`；阈值 1%→2% 为 14→6 段；CSV 6 行/855 字节；非法 `0` 校验与恢复通过 |
| 顶部指数/详情 | 3 张指数卡各 249 点；指数详情近 1 年 249 点、全部 6,243 点；旧模式词 0 |
| 月度晴雨 | 默认 2026年12月 35 格/14 个交易日；上月 2026年11月 42 格/21 个交易日；三类卡片均正常 |
| 样本弹窗 / 收蛋预估 | 17 条全部匹配、双向滚动条 Visible；7 张收蛋卡 `benchmarkSource='curve'`、整数蛋数 |
| 窄窗口 | `narrow requested=1240x820 actual=1240x820 state=Normal`；组合图与回撤区截图通过 |

## 脚本驱动验收记录（摘录自 `docs/qa/runner.log`）

```text
QA drawdownSection visible=True; yieldPoints=5203; yieldLatest='1.505%'; yieldChange='日变动 +1.5BP'; yieldSource='中债国债收益率曲线（10年）  ·  2006-03-01 至 2026-12-18  ·  5,203 个交易日'
QA drawdown threshold=2; episodes 14->6; validation=''
QA combinedChart drawdownPoints=6243; yieldPoints=5203; sharedDateAxis=True; height=430
QA drawdownCsv rows=6; fileLines=7; bytes=855
QA drawdown invalid applied=2; hasValidation=True; message=请输入大于 0 且不超过 50 的数值，例如 1 或 1.5%。
QA indexDetail open=True; title=中债-新综合指数; chart=249; period='+4.18%'; upDays='185 / 249（74%）'; legacyModeWords=0
QA monthWeather open=True; title=利率债; period=2026年12月; cells=35; tradingDays=14; kinds='晴/阴/雨'; canNext=False; error=False
QA estimates embedded=True; rateCards=4; creditCards=2; cdCards=1; quote='实时行情：2026-12-18 17:00'; eggRanges='碎蛋2~5个 | 碎蛋8~14个 | 碎蛋15~29个 | 碎蛋31~64个 | 碎蛋1~11个 | 碎蛋13~25个 | 碎蛋1~收蛋1个'
QA fundModel benchmarkSource='curve'; integerEggs=True; allRangesPresent=True
narrow requested=1240x820 actual=1240x820 state=Normal
```

完整日志：[qa/runner.log](qa/runner.log)；回撤 CSV 样本：[qa/qa-drawdown.csv](qa/qa-drawdown.csv)。

## 实际界面截图（最终 exe 渲染）

- [回撤 × 十年期国债收益率 · 同一日期轴、上下不重叠](screenshots/04-drawdown-yield.png)
- [回撤统计（嵌入收蛋预估下方）](screenshots/04-drawdown.png)
- [回撤阈值 2%（组合图阈值线）](screenshots/08-drawdown-2pct.png)
- [组合图 · 1240×820](screenshots/09-narrow-yield.png)
- [回撤统计 · 1240×820](screenshots/09-narrow-drawdown.png)
- [债市晴雨表首页](screenshots/01-market.png)
- [首页 · 1240×820](screenshots/09-narrow-market.png)
- [月度晴雨 · 2026年12月](screenshots/03-month-weather.png)
- [月度晴雨 · 2026年11月](screenshots/03-month-weather-prev.png)
- [指数详情放大窗口](screenshots/03-index-detail.png)
- [指数详情 · 全部历史](screenshots/03-index-detail-all.png)
- [展开明细视图](screenshots/01-market-expanded.png)
- [债券样本明细弹窗（双滚动条）](screenshots/01-market-popup.png)
- [今日收蛋预估区块](screenshots/02-estimate-section.png)

## 已知边界

- 10 年国债收益率数据从 2006-03-01 起，回撤指数从 2002-01-04 起；2002–2006-02 上图有回撤、下图无收益率线（空白，不虚构数据）。鼠标悬停在该区间时 tooltip 的收益率字段显示 `--`。
- 回撤与 10 年收益率使用各自纵轴刻度，不能按曲线高度直接比大小；对应关系请看横轴日期与悬停时同一 tooltip 中的两个数值。
- 10 年收益率按年分段读取，首次启动/刷新需数秒；网络失败时保留缓存并在来源行提示。
- 回撤统计、指数、月度晴雨、收蛋预估等页面内容较长，均在同一滚动页面中；本次未改变任何原有回撤或收蛋算法。

## 可复现构建验证

- .NET SDK 版本固定为 **9.0.302**（`global.json`，rollForward=disable）；`Directory.Build.props` 开启 `Deterministic` 与 `ContinuousIntegrationBuild`；公开构建入口为 `build.ps1`（参数、版本 1.8.0 / FileVersion 1.8.0.0、发布开关均固定）。
- 为避免 .NET 正则源生成器生成随构建变化的类型名，`ChinaMoneyClient` 的期限正则改为普通 `static readonly Regex`；清理 `bin/obj` 后从另一路径的干净副本重建，两次输出大小均为 **63,136,838 字节**、SHA-256 均为 `81A169939B3A9AA4219F9810266557E7AFFC05D37DAA2A43C1849511E5C024BA`，字节完全一致。
- 在另一台电脑上只需要 Windows x64 + .NET SDK 9.0.302（以及首次测试还原时的 NuGet 访问）；步骤见 [BUILD.md](BUILD.md)。
