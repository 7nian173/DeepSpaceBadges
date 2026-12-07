# refactor 阶段报告（DeepSpaceBadges v0.4.3 分支）

- 起点：baseline `fabc4bb` → perf `bc593ac`
- 本阶段：把 14 个 `.cs` 从 **3087 行（实测）压到 1336 行**，削减 **56.7%**；invariants 阶段加 7 行关闭/缓存守卫后，最终 **1343 行**，仍 ≤1343 目标。
- 补丁类：**30**；`missing: 0`；`IMod implementers: 1`；`scanreflection: 0`。
- DLL：49,664 B；SHA256 `8BDA3CC3840B2C78A9079ADBCFA58351AA4882401EA4F8630A4EAD31B4497FA1`。

## 删/合并清单（谁不再调用，或合并到哪）

| 旧实现 | 处理 | 证据 |
|---|---|---|
| `BadgeState` 的 6 个 GameObject + 6 个 Image 字段（Real/Fake × 主/快捷/小字） | 合并为一个 `Image[6]`；顺序 0..2 真层、3..5 幽灵层 | `BadgeHost.cs` 唯一 `BadgeState`；`BadgeRenderer.Ensure` 用 `(fake?3:0)+which` |
| `EnsureNode(quick)` + `EnsureSupNode` 两套 `AddComponent/SetParent` | 合并为 `Ensure(which)` 一个方法 | 全仓只有 `Ensure`；无 `EnsureNode/EnsureSupNode` 调用 |
| `HideLayer` 手写 3 个 Image 分支 | 合并为 `for (i=0..2)` | `BadgeRenderer.HideLayer` |
| `Draw` 内主/快捷/小字三套 `RectTransform` 赋值 | 合并为 `Place(rt,...)` | `BadgeRenderer.Place` 被主/快捷/小字共用 |
| `BadgeRenderer.CornerXY` 的 4 分支 switch | 拆成 `width/height` 两个纯函数（左右、上下对称） | 无 switch；`CornerXY` 仅组合 |
| `ModCompat.IsUnder` 对 5 个容器各遍历一次，每次 `new List` + `new HashSet` | 合并为 `IsUnderAny` 单次遍历；`Pending/Seen` 静态复用并 `Clear` | 调用点只有 `IsPlayerContext`；`front` 优先语义保留 |
| `ModCompat.Blacklisted` 每次 `Split/Trim/ToUpperInvariant` | `ExtraKeys` 按 `extra` 字符串变化缓存 | `ModCompat.Blacklisted`；无第二处 Split |
| `GunCompat.IsGunsmithItem` + `FindCondition` 两个包装方法 | 内联进 `TryInterceptDoubleClick` | 全仓无 `IsGunsmithItem/FindCondition` |
| `ModEntry` 15 个 `cfg.Define(...)` 匿名委托样板 | `BoolCfg` / `StrCfg` 两个工厂；`BadgePx` 保留动态 tip | 配置键、默认值、分类、顺序、本地化键全部未变 |
| `Patch_Refresh` 19 个补丁体重复 5 行 `Postfix` | 全部压成单行；`PlantHarvest`/`Context` 保留 `MarkPlayerProduced` | `verifypatches` 30/30 |
| `ModCompat.IsDarkroomOrStoreContainer` | 删除；无调用方 | 全仓 0 调用（此前仅定义） |
| `BadgeSprites` 大量分节注释、重复的 Build*/Bake 样板 | 保留算法，去注释/去重；像素字形表合并两字符一行 | 字形字符串逐字未改 |

## 行为保持证据

- 配置键：`bulk_warn`、`badge_corner`、`quick_corner`、`badge_px`、`show_unknown`、`show_quick`、`show_berry`、`berry_shop_unknown`、`hide_containers`、`hide_machines`、`blacklist_extra`、`double_click_inspect`、`require_inspect_tool`、`detail_truth_direct`、`compat_mods` 全部保留。
- `patch classes: 30, missing: 0`；`scanreflection: reflection hits: 0`。
- 价格公式、品质 `+N/×N`、黑名单、归属、枪械门控、双击、批量购买、私有物品赝品清单代码路径均保留；本阶段只做节点/遍历/配置样板合并，不改业务分支条件。
- 未实机验收：本轮未覆盖用户正在玩的 v0.4.3，未装到 F 盘。
