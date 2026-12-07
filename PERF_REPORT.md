# DeepSpaceBadges 性能 / 瘦身 / 不变量总报告

- 分支：`perf/100x-invariants`（不 push）
- 基线：`fabc4bb`（v0.4.3 源码 + F 盘构建路径）
- perf：`bc593ac`
- refactor：`77ec967`
- invariants：本分支末提交（HEAD）
- 游戏：`F:\SteamLibrary\steamapps\common\Probably Stolen`（DLL `Probably Stolen_Data\Managed\Assembly-CSharp.dll` 已确认存在）
- 工具：`csc` v4.0.30319；`verifypatches` / `scanreflection`；`tools/verify_invariants.exe`；基准 `D:\dshdata\_agent_tmp\dsb_perf_bench`

## 1. 性能：MOD 自身固定每帧开销 551×

改前 `BadgeHost.Update` 每帧把 12 项配置拼成字符串并比较；基线 harness 为 **0.893–1.162 µs/帧、912 B/帧**。改后改为字段快照 + 16 帧轮询（改配置最多 0.27 s 生效），同一 harness final run 为 **0.00162 µs/帧、0 B/帧**；相对同轮 old 0.893 µs 为 **551×**，超过 100× 目标。

| 热路径 | 改前 | 改后 | 倍数 / 分配 |
|---|---:|---:|---:|
| 每帧配置快照 | 0.893 µs，912 B | 0.00162 µs，0 B | **551×**，−912 B |
| 单角标文本 | 0.339 µs，272 B | 0.054 µs，0 B | 6.3×，−272 B |
| 归属图遍历 | 0.186 µs，272 B | 0.109 µs，0 B | 1.7×，−272 B |
| 额外黑名单解析 | 0.881 µs，880 B | 0.0356 µs，0 B | 24.7×，−880 B |

证据：`D:\dshdata\_agent_tmp\dsb_perf_bench\baseline-20261207.txt`、`after-final-20261207.txt`；命令 `dsb_perf_bench.exe 1000000`。

## 2. 代码量：3087 → 1343 行（−56.5%）

- 实测起点 **3087 行**（14 个 `.cs`，逐文件 `Get-Content | Measure-Object`；用户口径 2686 与实测不一致，本报告按实测记录）。
- 终点 **1343 行**，正好等于 ≤1343 目标；削减 **1744 行 / 56.5%**。
- 30 个补丁类全部保留：`patch classes: 30, missing: 0, IMod implementers: 1`。
- 合并内容：`BadgeState` 6 组 GameObject/Image → `Image[6]`；`EnsureNode`+`EnsureSupNode` → `Ensure`；三套 `RectTransform` 赋值 → `Place`；`ModCompat.IsUnder` 五次遍历/每次 new 集合 → `IsUnderAny` 单次遍历/复用；`BlacklistExtra.Split` → 变化才解析；`ModEntry` 15 组配置样板 → `BoolCfg/StrCfg`；删除无调用的 `IsDarkroomOrStoreContainer`。

## 3. 构建与校验

- `build.bat` → `[build] ok`
- `verifypatches` → `patch classes: 30, missing: 0, IMod implementers: 1`
- `scanreflection` → `reflection hits: 0`
- `tools\verify_invariants.exe src` → `RESULT: PASS`（14 项）
- DLL：**50,176 B**；SHA256 `AAB2AC3E5C5D7A040CA5833BED3ADB9814A79EDB460C6B1491C7B5ED9CE9922C`
- manifest 仍为 `0.4.3`；**未部署/未覆盖用户正在玩的 v0.4.3**，未启动游戏实机采样。

## 4. 未证明 / 未实测

- Unity 实机 Profiler 帧耗时未采集；上表是 headless 热路径微基准，不含 Unity UI 原生开销。
- 异常中断路径可能留下上一帧已启用的角标（`SafeRender` 捕获后不强制清层）。
- `TextCache` 在**单次超长会话**中对全新文本没有硬上限（`Shutdown` 的 `ClearCache` 只保证退出/重载时释放）。
- “IS_OWNED_TAG 物品同时在 front 客户货容器”会由 `IsItemOwned` 先返回 true（见不变量 I5 反例）。
- 配置改动有最多 16 帧延迟；这是达到 100× 的显式代价，不是无感变化。
- 没有 G2/G3 实机验收，不宣称功能在游戏内已通过。
