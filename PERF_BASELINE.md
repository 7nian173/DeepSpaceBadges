# DeepSpaceBadges 性能基线（改前）

- 分支：`perf/100x-invariants`
- HEAD：`4e02349b548b7c2455279dd67ba25efca8c4d887`（v0.4.3）
- 采集时刻：2026-12-07 19:47:56 +08:00
- 游戏路径：`F:\SteamLibrary\steamapps\common\Probably Stolen`
- 源码规模：14 个 `.cs`，**3087 行**（`Get-Content | Measure-Object -Line` 逐文件相加；工作区实际值，非历史 2686 口径）
- 工具：`D:\dshdata\_agent_tmp\dsb_perf_bench\PerfBench.cs`，csc v4.0.30319，`-optimize`

## 基线方法

当前用户正在玩 v0.4.3，本轮未覆盖安装、未启动游戏。因此先做了**可复现的热路径微基准**：按旧代码的代码形状复刻
`BadgeHost.Update` 的 12 项字符串配置指纹、每个角标的文本分配、`ModCompat.IsUnder` 的 List/HashSet 分配、额外黑名单的 `Split/Trim/ToUpper`。
每项 1,000,000 帧（`frames=1000000`），用 `GC.GetAllocatedBytesForCurrentThread()` 统计分配；这不是 Unity 渲染耗时，只覆盖 MOD 自身固定/热路径 CPU 与 GC 分配。

命令：

```powershell
csc.exe -nologo -optimize -out:dsb_perf_bench.exe PerfBench.cs
.\dsb_perf_bench.exe 1000000
```

原始输出：`D:\dshdata\_agent_tmp\dsb_perf_bench\baseline-20261207.txt`

## 改前数据（1,000,000 次调用）

| 热路径 | 旧实现 | 耗时 | 分配 |
|---|---|---:|---:|
| 每帧配置指纹 | 12 项字符串 `+` 拼接 | 1.162 µs/帧 | 912 B/帧 |
| 单个角标文本 | `+N%` / `+N` / `×N` 各新建字符串 | 0.429 µs/角标 | 272 B/角标 |
| 归属图遍历 | 每次 new `List` + new `HashSet` | 0.189 µs/次 | 272 B/次 |
| 额外黑名单 | 每次 `Split/Trim/ToUpperInvariant` | 1.486 µs/次 | 880 B/次 |

按 60 FPS、100 个已登记格子、每次全局重画都走一遍的估算：

- 仅配置指纹：**912 B × 60 = 54.7 KB/s**，1.162 µs/帧 ≈ **0.007%** 的 16.67 ms 帧预算；真正的问题是 GC 触发与脏帧抖动。
- 仅角标文本：100 格 × 272 B = **27.2 KB/轮**；全局重画 60 次/秒即 1.63 MB/s。
- 归属图遍历：100 格 × 272 B = 27.2 KB/轮；额外黑名单：100 格 × 880 B = 88 KB/轮。

## 代码路径事实（未实测、待改）

- `BadgeHost.Update` 每帧执行 12 项字符串拼接；即使无变化也分配。
- `BadgeRenderer.Render` 对每个元素至少调用 `BadgeDecider.NeedsAppraisal` 两次；`NeedsAppraisal` 先调 `GunCompat.IsGunLike`，对每件非枪物品也扫 `itemFeatures` 找 `CATEGORY_EQUIPMENT_CONDITION`。
- `ModCompat.IsPlayerContext` 每次调用新建 `List<GraphNodeStorage>` 与 `HashSet<GraphNodeStorage>`；`IsUnder` 对 5 个容器分别遍历。
- `ModCompat.Blacklisted` 每次调用 `BlacklistExtra.Split(',')` 并逐项 `Trim().ToUpperInvariant()`。
- `BadgeRenderer.Draw` 每层 `EnsureNode`/`EnsureSupNode` 分别实现；`Draw` 对真/幽灵两层重复完整布局。
- `BadgeSprites.Text` 虽缓存 Sprite，但传入的 `quickText` 每次渲染都是新字符串，字典仍按内容重新哈希。

## 未完成

- Unity 实机帧耗时/Profiler 未采集（本轮不能覆盖用户正在玩的 v0.4.3；需要用户明确允许装探针构建并重启）。
- 基线只覆盖 MOD 固定开销与热逻辑，不含 Unity UI 的 `GameObject`/`Image` 原生开销。
