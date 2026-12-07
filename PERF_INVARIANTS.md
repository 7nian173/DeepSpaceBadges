# DeepSpaceBadges 隐式不变量：形式化陈述、证明与反例

- 分支 HEAD：本提交；源码 1343 行；30 个补丁类。
- 记号：`E` = `ModEntry.Enabled`；`B(e)` = `ModCompat.Blacklisted(e)`；`On(e,i)` = `BadgeState.Nodes[i].enabled`；`P(x)` = `ModCompat.IsPlayerContext(x)`；`O(x)` = `GeneralHelper.IsItemOwned(x)`；`F(x)` = 在 `frontInvinvElement` 子树下；`U(x)` = 在任一玩家容器子树下。
- 证明均是**代码路径证明**，不是游戏内实机验证；最后列出未证明项。

| ID | 形式化陈述 | 证明（路径/行号） | 反例 / 边界 |
|---|---|---|---|
| I1 | `∀e: (¬E ∨ B(e)) ⇒` 一次 `Render(e)` 结束后 `∀i∈[0,5] ¬On(e,i)` | `BadgeRenderer.cs:19` 关闭时只调 `BadgeHost.Hide`；`:23` 黑名单不进显示分支；`:69` `kind=None` 关主标；`:84` `quickText=null` 关快捷/小字；`:157` 父层不可见时 `HideLayer` 全关 | 若 `Draw` 在 `Ensure`/`Place` 抛异常，`SafeRender` 只记日志（`BadgeRenderer.cs:11-15`），可能留下上一帧的 enabled 节点；I1 仅在异常自由路径成立 |
| I2 | `∀i,m: p=round(100((1+i/100)^+·(1+m/100)^+-1)) ≥ -100` | `QuickBadge.cs:36-37` 两因子 `Math.Max(0.0,...)`；乘积 ≥0；`p ≥ -100`；`:40` `Debug.Assert(p >= -100)`（Release 下 DEBUG 条件编译不抛） | `i/m` 为极端 `Int32` 值时 `innate+mod` 或 double 溢出，形式前提“无整数溢出”不成立；游戏数值范围未形式化 |
| I3 | `TryPrice` 返回 true ⇒ `percent ≠ 0`；`percent=0` 时 `Render` 不设置 `quickText` | `QuickBadge.cs:39` 直接 `return percent != 0`；`BadgeRenderer.cs:31` 只用 `hasPrice` 的 true 分支；`:84` 无 `quickText` 时关快捷 | 品质优先分支：有品质时即使 `percent=0` 也会画品质（这是设计口径，不违反“0% 不画价格”）；旧节点若被异常打断可能残留 |
| I4 | `kind ≠ None ⇒ NeedsAppraisal(e)`（可鉴定/非枪） | `BadgeDecider.cs:18-24` 先要求 `INSPECTABLE_TAG` 或 `APPRAISAL_ITEM`，再排除 `GunCompat.IsGunLike`；`BadgeRenderer.cs:26` 只把该结果传入 `Decide`；`:28` | 直接调用内部重载 `Decide(item, true, true)` 可绕过；该重载仅内部使用，外部无调用。若未来新增调用方，I4 失效 |
| I5 | `P(x)` 是单值函数；语义式 `F(x) ⇒ ¬P(x)` **不成立** | `ModCompat.cs:51-64`：`:56` 先 `O(x)` 返回 true；`:57` 玩家产出；`:60-61` 才计算 `U && !F`。故 `P = O ∨ PP ∨ (U∧¬F)` | **反例**：一件带 `IS_OWNED_TAG` 的物品同时挂在 `frontInvinvElement` 下 → `O=true`，`P=true`，尽管 `F=true`。这是旧代码已有的优先级；本轮未改。若要 `F⇒¬P`，需把 front 检查提前，属于行为变更 |
| I6 | 同一 `GameItem` 实例连续双击不会重复 `OnInspectItem` | `Patch_DoubleClick.cs:23` `ui.currentInspectingItem == newItem` 直接 `return false`；`OnInspectItem` 由原生在 `:25` 调用 | 反例：两个不同 `GameItem` 实例代表同一逻辑物品且 `currentInspectingItem` 指向另一个实例；或原生在两次事件之间清空 `currentInspectingItem`。单线程下正常 UI 不触发 |
| I7 | `RequestRefreshAll` 幂等：调用 n 次与 1 次最终显示相同 | `BadgeHost.cs:31-34` 只置 `dirty=true,cursor=0`；`:103` 16 帧轮询只决定是否置脏；`:122` `Prune` 仅去空/销毁项；`Render` 写绝对位置/颜色，节点 `Ensure` 只缺则建 | 若两次调用之间配置/物品特征变化，最终显示按新状态（这是预期）；异常中断可能留下中间态 |
| I8 | `Shutdown` 后不再创建节点；已登记节点被隐藏/销毁，索引清空 | `BadgeRenderer.cs:19` 禁用时先 `Hide` 再返回，不 `GetState`；`BadgeHost.cs:50` `Hide` 只清已有 `Image`；`:51-65` 逐个 `Destroy`、`States.Clear`、`Order.Clear`、`BadgeSprites.ClearCache` | **修复前反例**：禁用后元素钩子仍 `SafeRender`，旧 `Render` 先 `GetState` 并 `Ensure`，会新建 6 个节点。现在由 `:19` 早退阻断。`Object.Destroy` 是帧末延迟销毁，不是即时从场景移除 |
| I9 | 配置热更改不会每帧分配，也不会无限保留旧配置对象；最迟 16 帧生效 | `BadgeHost.cs:74-97` 12 字段快照比较，无字符串拼接；`:103` `(frameCount & 15)==0` 才轮询；变化置脏 | 反例：配置在 16 帧内改回原值，期间不会重画；最终值相同所以显示正确，但“每次都立即重画”不成立。`ModEntry` 仍持有旧 `ConfigEntry` 值引用，直到下次快照覆盖 |
| I10 | 配置变更不会导致无界缓存增长 | `ModCompat.cs:110` `ExtraKeys` 仅在 `extra != extraSource` 时重建；`BadgeSprites` 数值缓存有 1024 上限；`ClearCache` 在 Shutdown 释放纹理 | **反例（不同命题）**：`TextCache` 按任意文本键缓存 Sprite/Texture，没有硬上限；超长会话中价格/品质文本无限多样时可增长。配置本身不产生新文本，故 I10 对“配置热更”成立，对“任意物品流”不成立 |
| I11 | 公开入口对 null 安全；内部 `GetState/Hide` 只承接已判空对象 | 入口 `Render` 判 `el==null`（`:18`）；`NeedsAppraisal` 判 null（`BadgeDecider.cs:20`）；`IsPlayerContext` 判 null（`:52`）；`TryPrice/TryGet/TryBerryScore` 判 null；`TextPixelWidth(null)=0` | 反例：直接调用内部 `BadgeHost.GetState(null)` / `BadgeHost.Hide(null)` 会抛（Dictionary null key）；它们不是公开 API，当前调用点均在判空之后 |
| I12 | 枪械附加逻辑严格受 `CompatOn ∧ (Gunsmith ∨ Tarkov)` 门控；Tarkov 在跑时不抢双击 | `GunCompat.cs:19-22` `Enabled/CanRevealOwnedGuns`；`:27-33` 入口先查门控、gsx_、`P(x)`；`:18` `Patch_DoubleClick` 只在 `!ItemDetailsPresent` 时尝试 | 反例：缓存后运行状态变化（启动后热启用/停用扩展）不会重新查询；`ResetCache` 只在 `OnEnable/OnGameLoaded`。需要重启才能保证 |
| I13 | `Patch_Inspection` 只给自有香烟/邮票/注射器补清单；已对质/交易锁不补 | `Patch_Inspection.cs:17` 非 owned 直接 return；`:18` `ALREADY_CONFRONTED_TAG`/`IsConfrontLocked` return；`:20-24` 按 tag+feature 调 `Open*ConfrontPanel` | 反例：`FindItemFeatureByCategory` 抛异常时 `HasFeature` 返回 false，不补清单（原生只剩空放大镜）；这是保底行为，不是保证 |
| I14 | 一次议价/一次整桌购买最多弹一次“未鉴定”确认；打开/关闭面板重置 | `Patch_BulkBuy.cs:14` `skippedNegotiation=true`；`:27` `skippedTable=true`；`:38` `Open/CloseUI` 调 `ResetSession` | 反例：`ShowPanel` 因 panel 为空提前返回时，`skipped...` 已置 true，本次会话不再提示；`CanPrompt` 已先检查 panel 非空，属于防御性边界 |
| I15 | 无反射；30 个 Harmony 目标全部存在；DLL 不含运行时反射调用 | `verifypatches` 输出 30/missing 0；`scanreflection` 输出 0 | 反例：运行时 Harmony 目标签名若被游戏版本改动，verifypatches 的静态结果会变；本轮仅对 0.46D DLL 验证 |

## 静态检查工具

`tools\VerifyInvariants.exe src`（源码在 `tools\VerifyInvariants.cs`）检查：

- 源码行数 ≤1343；
- `[HarmonyPatch]` 属性数 =30；
- I1 黑名单门/禁用早退；
- I2 双 `Math.Max` + `percent != 0` + `Debug.Assert`；
- I3 标签在枪械扫描前；
- I4 `return under && !front`；
- I5 `currentInspectingItem` 去重；
- I6 `RequestRefreshAll` 只置脏；
- I7 `States/Order/ClearCache`；
- I8 `ConfigPoll`/`ConfigChanged`；
- I13 `Patch_Inspection` owned 闸；
- dead-code 符号不存在。

最近输出：`RESULT: PASS`（14 项）。它是**代码形状检查**，不能替代上表的语义证明/实机验证。

## 未证明清单（必须保留）

1. **I1 异常路径**：`SafeRender` 捕获异常后可能留下上一帧已启用角标；没有 finally 强制清层。
2. **I5 front/owned 重叠**：`IS_OWNED_TAG` + `frontInvinvElement` 同时成立时 `P=true`；语义“客户货必非自有”不成立。
3. **I10 TextCache 上限**：单会话任意文本可无界增长 Sprite/Texture；仅 Shutdown 清理。
4. **I2 极端整数溢出**：`innate/market` 累加和 double 转换在极端输入下未形式化。
5. **I6 重复实例**：不同 `GameItem` 实例代表同一逻辑物品时不保证去重。
6. **I8 Destroy 时序**：Unity `Destroy` 帧末生效，不是同步移除场景节点。
7. **I13 特征异常**：`HasFeature` 异常时静默不补清单。
8. **I12 运行状态缓存**：扩展运行状态变化后不热刷新，需重启/`ResetCache`。
9. **实机性能**：没有 Unity Profiler 帧耗时；551× 是 headless 热路径，不是游戏内 FPS。
