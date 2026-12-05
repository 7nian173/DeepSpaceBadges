# DeepSpaceBadges · 深空当铺 鉴定角标

《深空当铺：可能是偷的》(Probably Stolen, appid 4348910) 的显示层 MOD。

- **未鉴定提醒**：给游戏标了「待鉴定物品 / 可使用放大镜进行检查」的物品画三态角标 ——
  `?` 未鉴定（黄）/ `✓` 已鉴定·正品（绿）/ `✗` 已鉴定·赝品（红）
- **快捷显示**：品相合计百分比（纯度/成色/品阶/破旧/冷藏/酒质…各项相加，最低 −100%）；
  荧光莓/工坊果实显示品质分 `+2 / +1 / 0 / −1`；没有品相层的工坊物品可显示基础价
- **两套独立位置**（各四选一）、像素大小 4–24 可调；容器/机器默认不画（消除箱子的 −75% 误标）
- **双击快速鉴定**：持有放大镜/机械手时，双击待鉴定物品直接打开原生鉴定页
- **工坊适配**：Gunsmith 成色 %、酿酒酒质 %、ItemDetails 真伪直显联动；只在检测到 MOD 时启用
- 点「全部买下」时，若报价里有未鉴定物品，用游戏原生确认框提示，可跳过直接成交

## 目录

```
src/                      源码（C# 5，无 dotnet SDK，走 csc）
mod/manifest.xml          清单（ID/版本/程序集/权限）
Localization/*.csv        本地化（key,"文本"）
build.bat                 编译 + 组装 dist
deploy.bat                拷进游戏 Mods\<ID>\
```

## 构建

```bat
build.bat
deploy.bat
```

依赖游戏自带程序集：`Assembly-CSharp.dll`、`0Harmony.dll`、`UnityEngine.CoreModule.dll`、`UnityEngine.UI.dll`、`Unity.TextMeshPro.dll`、`netstandard.dll`。
编译器用 `%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe`（C# 5）。

## 设计要点（与施工卡的关系）

分两类显示，可以同时出现在同一格物品上：

- **未鉴定提醒**（`?` 黄 / `✓` 绿 / `✗` 红）：只看原生标签 `IsTag("INSPECTABLE_TAG")`（tooltip 那行
  「待鉴定物品 / 可使用放大镜进行检查」就是 `InspectableHelper.CreateInspectableTooltip` 在
  这个标签成立时加的；放大镜的 `canThisTargetItemFunc` 也认它）与 `IsTag("APPRAISAL_ITEM")`
  （鉴定公会报价单，`AppraisalHelper.InitAppraisalItem` 打上）。不按物品 id，不按分类白名单。
- **快捷显示**（品相合计百分比，如 `+85%` / `-100%`）：与游戏 `GameItem.AccumulateFeatureStages`
  同算法，取 `GetValueStage() == Innate` 且未禁用的 `ItemFeature.GetCurrentValueMod()` 相加，
  下限 −100%（价格为 0）。水质、金属锭纯度这两类按游戏 tooltip 的口径，只在
  `IsFeatureDiscovered()`（检过）之后才画；合计 0 不画，避免满屏 `0%`。
  相关公式见 `https://wiki.biligame.com/probablystolen/价格机制`。
- **位置**：未鉴定角标贴 `badge_corner`（默认右下），快捷显示贴 `quick_corner`（默认左下），各自四选一；
  两套同角时快捷层自动换到水平另一侧。**大小**：`badge_px`（4–24，默认 10）同时控制两类角标，
  百分比会按格子宽度自动缩小以免出格。
- **三态判据**用原生语义：`ItemFeature.IsExposed()` / `IsInitiallyShown()` 定「未鉴定」，
  `fakeCondition` / `realCondition` 的 `modValue`、`compareValue` 定「正品 / 赝品」，不自己推断真伪。
- **黑名单**：`CONTAINER_TAG` 容器 + itemType `MACHINE` / `STANDARD_MACHINE_TAG` / `BROKEN_MACHINE_TAG` 机器，
  默认两类都不画；`blacklist_extra` 可补逗号分隔的标签/类型。
- **荧光莓**：读 `BERRY_TAG` 与 `BERRY_CONDITION_INT`，按 `InsBerryUI.OnInit` 的五态映射给分
  （2→+2、1/0→+1、−1→0、−2→−1）。`GeneralHelper.IsItemOwned` 或「父容器非非自有」判自己的，
  直接显示；商家货仍画 `?`（可关）。收获/孵化器/证书统一由 `WineHelper.SetBerryCondition` 触发重画。
- **双击鉴定**：prefix `ItemMouseDoubleClickHandler.DoubleClickAction(GameItem, Vector2)`，
  四道判空后直调 `InspectionUIManager.Instance.OnInspectItem(item)`；与 ItemDetails 同挂点共存。
- **工坊适配**：`gsx_` 枪沿用成色 Innate %，配件/弹药无品相层时才显示 `unitValue`；`be_` 酒沿用酒质+冰镇 %，
  果实走品质分；ItemDetails 只读其 `show_authenticity` 开关（`ModConfig.Find` + `BoxedValue`），结论自算。
  全部用 `ModHelper.IsModRunning` 惰性缓存，没装 MOD 时不进分支。
- **挂点**：角标节点挂在官方 `GameItemElement.middle`（假层挂 `fakeMiddle`）。
  施工卡原写 `markOverlayNode`，实测它是 `AnimalMarkHelper` 的动物标记方块——
  `UpdateMarkOverlay` 每次都会把它的 `sizeDelta` 强制改成 5px×5px、改色并切 `image.enabled`，
  把角标直接放在它下面会和原生标记抢同一节点。挂在它的父节点 `middle` 上坐标系等价且不冲突。
- **可见性**：真层跟 `background.image.enabled`（`ToggleBackground` 会同步改写私有 `markHiddenWithBackground`，
  背景被隐藏时角标一起隐藏，不泄露暗格内容），假层跟 `fakeBackground.image.enabled`（幽灵层没开时不画，避免重影）。
- **不申请任何权限**：不用 `Traverse` / `AccessTools` / `System.Reflection`。实机 scanner v4 会把
  `HarmonyLib.Traverse.GetValue` 判成 `reflection-external` 并拒载（弹窗「使用了清单文件中未声明的权限」）。
  自检：`tools/verify/ScanReflection.cs`（`reflection hits: 0` 才算干净）。
- **刷新**：`ValidateSelectLocked` postfix + 鉴定/净化/评级等 Helper 的 postfix → 标记脏，
  下一个 `Update` 分帧重画（每帧最多 40 个元素）。
- **批量购买**：拦 `NegociationUIManager.BuyMultipleItem` 与 `PlayerStore.BuyAllItemFromTable`，
  前置返回 false → 弹 `GenericConfirmationUIManager.OpenPanel`；「跳过」回调里再调原方法。
