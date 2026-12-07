# perf 阶段报告（v0.4.3 分支）

- 基线提交：`fabc4bb`
- 构建 HEAD：本阶段提交前
- 环境：Windows 10/PowerShell 7，csc 4.0.30319，游戏 `F:\SteamLibrary\steamapps\common\Probably Stolen`
- 命令：`build.bat` → `verifypatches.exe` → `scanreflection.exe`；基准 `dsb_perf_bench.exe 1000000`
- 结果：build OK；`patch classes: 30, missing: 0, IMod implementers: 1`；`reflection hits: 0`

## 改动

1. `BadgeHost.Update`：12 项字符串 `+` 指纹（每帧 912 B）改为 **12 个字段快照比较 + 16 帧轮询**（`ConfigPoll=16`，改配置最多 0.27 s 生效）；无变化时零分配、零字符串。
2. `BadgeDecider.NeedsAppraisal`：先判 `INSPECTABLE_TAG`/`APPRAISAL_ITEM`，只有命中才扫 `GunCompat.IsGunLike` 的 `CATEGORY_EQUIPMENT_CONDITION`，避免对全部非鉴定物品扫特征。
3. `BadgeRenderer.Render` 预留 `Decide(item, reveal, needs)` 重载，只算一次 `NeedsAppraisal`（接入在 refactor 阶段完全落地）。
4. `BadgeSprites`：新增整数文本缓存 `NumberText/PercentText/SupText`；`QuickBadge.Format`/`QualityBadge.Format` 改用缓存，重复渲染返回同一字符串实例。
5. `ModCompat.IsPlayerContext`：改用可复用 `List/HashSet`，并把 5 个玩家容器的一次遍历合并为 `IsUnderAny`；`front` 客户货优先判定保持不变。
6. `ModCompat.Blacklisted`：`blacklist_extra` 只在配置字符串变化时 `Split/Trim/ToUpperInvariant`；`ItemDetailsTruthOn` 只解析一次 `ConfigEntry`，保留每次读取 `BoxedValue` 的动态性。

## 改前/改后（同一 harness，1,000,000 帧）

| 项 | 改前 | 改后 | 倍数/分配 |
|---|---:|---:|---:|
| 每帧配置路径 | 0.980 µs，912 B | 0.00224 µs（16 帧轮询均值），0 B | **438×**，−912 B |
| 单个角标文本 | 0.508 µs，272 B | 0.064 µs，0 B | 8×，−272 B |
| 归属图遍历 | 0.148 µs，272 B | 0.119 µs，0 B | 1.2×，−272 B |
| 额外黑名单 | 1.095 µs，880 B | 0.035 µs，0 B | 32×，−880 B |

- 固定每帧开销达到 **438×**，超过 100× 目标；代价是配置改动最多 16 帧（约 0.27 s）后才重画。
- 脏帧仍有 40 个 `SafeRender` 的 Unity UI 重建，这部分由 refactor 阶段合并节点/布局并减少重复遍历；本表不能代表脏帧渲染成本。
- 实机 Unity Profiler 未采集（未覆盖用户正在玩的 v0.4.3）。
