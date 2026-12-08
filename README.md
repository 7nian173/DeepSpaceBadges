# DeepSpaceBadges · 深空当铺：可能是真的（鉴定角标）

当前发布版本：`0.1.1`。内部 ID 仍为 `DeepSpaceBadges`，不要改，否则会变成另一个 MOD。

《深空当铺：可能是偷的》(Probably Stolen, appid 4348910) 的显示层 MOD。

## 下载 / 安装

- **Steam 创意工坊**：https://steamcommunity.com/sharedfiles/filedetails/?id=3852937944
- **GitHub Releases**：https://github.com/7nian173/DeepSpaceBadges/releases
- **手动安装**：把 `DeepSpaceBadges.dll`、`manifest.xml`、`preview.png` 和 `Localization/` 放进 `游戏目录\Mods\DeepSpaceBadges\`，在游戏 Mods 页启用后重启游戏。

只支持 **Probably Stolen 0.46D**（appid `4348910`）。纯显示层，不改数值、不写存档。MIT License。

## 功能

- **未鉴定提醒**：给游戏标了「待鉴定物品 / 可使用放大镜进行检查」的物品画三态角标 ——
  `?` 未鉴定（黄）/ `✓` 已鉴定·正品（绿）/ `✗` 已鉴定·赝品（红）
- **快捷显示（两类）**：
  1. **价格增幅**：只算物品自身带的价格特征（成色、纯度、黑市/管制溢价），按原版
     `AccumulateFeatureStages` / `ComposeStagedValue` 分阶段换算成 `+25%` / `-15%`；
     只有非 0 才画，0% 不画（“判定过没有”只由三态角标负责），不显示绝对售价。
  2. **品质数值**：荧光莓 `+2/+1/0/-1`、酒评分 `+2`、酵母/反应器 `+1`，紧跟主字右侧小号 `×N`
     （N = 还能发酵几次）。
- **两套独立位置**（各四选一）、像素大小 4–24 可调；容器/机器只有外观/破损特征时不画（消除箱子的 −75% 误标），
  带纯度/成色/酒质等有效特征的容器与机器会正常显示
- **双击快速鉴定**：持有放大镜时，双击待鉴定物品直接打开原生鉴定页；枪械扩展在跑时才接管枪械双击
- **工坊适配**：Gunsmith/Tarkov 枪械附加逻辑统一门控、酿酒品质值、ItemDetails 真伪直显联动；只在检测到 MOD 时启用
- 点「全部买下」时，若报价里有未鉴定物品，用游戏原生确认框提示，可跳过直接成交

## 兼容 MOD

检测到才启用，没检测到就跳过：

- [Gunsmith Expansion / 枪匠](https://steamcommunity.com/sharedfiles/filedetails/?id=3834619049)
- [枪匠：更好的改枪界面](https://steamcommunity.com/sharedfiles/filedetails/?id=3831650864)
- [Brewing Expansion / 酿酒拓展](https://steamcommunity.com/sharedfiles/filedetails/?id=3829730904)
- [ItemDetails / 物品详情](https://steamcommunity.com/sharedfiles/filedetails/?id=3828868413)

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
- **价格增幅**（如 `+100%`）：与 `GameItem.AccumulateFeatureStages` 同算法，
  Innate 阶段把未禁用特征的 `GetCurrentValueMod()` 百分点相加；Market 阶段只认
  `contrabandMarkUp` / `restritedMarkUp`（黑市 / 管制溢价），不把零售加价、砍价、活动价
  这类临时市场特征算进来；`CATEGORY_GENUINE_*` / `CATEGORY_REPLICA` 是鉴定结论不是价格特征，
  也不计。Final 阶段与 Event 特征跳过。合成
  `(1+innate/100)*(1+market/100)−1`。水质、金属锭纯度按原生 tooltip 口径，只在
  `IsFeatureDiscovered()`（检过）之后参与。**只有非 0 增幅才画；0% 不画**——「有没有判定过」
  只由 `? / ✓ / ✗` 那一层负责。绝对售价（`unitValue` / `GetCurrentValue`）不归本 MOD。
  相关公式见 `https://wiki.biligame.com/probablystolen/价格机制`。
- **品质数值**：荧光莓读 `BERRY_CONDITION_INT`（2→+2、1/0→+1、−1→0、−2→−1）；
  酒读 `WINE_SCORE_INT`（评分 2 = 手工自酿档），所有酿酒相关只走品质、不折价格，
  陈酿等绝对金额不显示；酵母/反应器读 `WINE_YEAST_TAG`
  （手册写明「酵母 +1 分，不叠加」），次数 `×N` 用
  `ceil(FERMENTATION_TIME_REMAINING_INT / WINE_YEAST_POWER_INT)`（与 `WineHelper.CreateTooltip`
  同一算法），无剩余时间时记 1。自己的直接显示；商家货默认画 `?`。
- **位置**：未鉴定角标贴 `badge_corner`（默认右下），快捷显示贴 `quick_corner`（默认左下），各自四选一；
  两套同角时快捷层自动换到水平另一侧。**大小**：`badge_px`（4–24，默认 10）是主字高度。
- **`+N ×N` 排版**：主字 `+1` 用完整 `badge_px`；`×N` 是**紧跟主字右侧**的小号乘式，
  字号 = 主字 60%（默认 10px 主字 → 6px 小字），间距 1 个字体像素（随整体缩放），
  **底边对齐**（小字顶边 = 主字底边 + 小字高度），不是右上角上标。整组按格子宽度等比缩小。
- **三态判据**用原生语义：`ItemFeature.IsExposed()` / `IsInitiallyShown()` 定「未鉴定」，
  `fakeCondition` / `realCondition` 的 `modValue`、`compareValue` 定「正品 / 赝品」，不自己推断真伪。
- **黑名单**：`CONTAINER_TAG` 容器与 itemType `MACHINE` / `STANDARD_MACHINE_TAG` / `BROKEN_MACHINE_TAG`
  机器，只有在特征全是外观/破损（`SHABBY` / `SECOND_HAND` / `RUSTED` / `EXPIRED` / `DENTED` /
  `OPEN_BOX` / `FREE` / `MODULE_STUCK`）时才吞掉；带纯度、成色、酒质、鉴定类特征的会放行。
  酿酒拓展的 `be_` 机器不做无特征拦截。`blacklist_extra` 可补逗号分隔的标签/类型。
- **荧光莓**：读 `BERRY_TAG` 与 `BERRY_CONDITION_INT`，按 `InsBerryUI.OnInit` 的五态映射给分
  （2→+2、1/0→+1、−1→0、−2→−1）。`ModCompat.IsPlayerContext` 判自己的，
  直接显示；商家货仍画 `?`（可关）。收获/孵化器/证书统一由 `WineHelper.SetBerryCondition` 触发重画。
- **双击鉴定**：prefix `ItemMouseDoubleClickHandler.DoubleClickAction(GameItem, Vector2)`。
  普通鉴定件仍走原生 `InspectionUIManager.OnInspectItem`；枪械双击收进 `GunCompat`：
  只有 Gunsmith 在跑、Tarkov 不在跑时，才对自己拥有的 `gsx_` 枪揭穿成色。
  Tarkov 在跑时让出双击（它要开改枪界面）；没有枪械扩展时枪械分支完全不执行。
  原版枪没有赝品清单，本 MOD 也不再给原版枪开这个面板。
- **自有鉴定件清单**：原生 `OnInspectItem → HandleCigarette/HandleStamp/HandleInjector`
  会在 `CanOpenConfrontPanel` 里因 `IsItemOwned` 把 `confrontPanel` 关掉，所以自有香烟/
  邮票/注射器只剩大镜。`Patch_Inspection` 在 `OnInspectItem` 后补开对应的
  `Open*ConfrontPanel`，只绕开“自有”这一闸；`ALREADY_CONFRONTED_TAG` 与交易锁仍按原生。
  真品香烟/邮票/注射器显示 5 格清单；赝品香烟/邮票按原生只显示 1 格，注射器赝品原生仍隐藏。
  对质按钮需要 `PlayerStore.currentClientInstance`，自有物品没有客户实例，点击只会空转。
- **未鉴定判定**：只看 `ItemFeature.IsExposed()`。`IsInitiallyShown` 只是 tooltip
  先展示标称值的开关，不能当「已鉴定」；旧版混用会把商人货直接画成 ✓/✗、并让一键买入的未鉴定门控失效。
- **枪械门控**：`GunCompat` 是唯一模块。`gunsmith_expansion` 或 `gunmod_tarkov`
  任一在跑（且总兼容开关开）→ 整套枪械附加逻辑启用；都没跑 → 整块跳过。
  门控状态每次启动只打一行：
  `GunCompat 启用/关闭（Gunsmith … / Tarkov …）`，不重试、不报错。
  原版枪不因门控而丢成色增幅——成色百分比是通用 `QuickBadge` 路径，任何带
  `CATEGORY_EQUIPMENT_CONDITION` 的物品都算，门控关闭也照常出。
- **成色与真伪**：原版枪只有成色百分比，没有真伪数据，因此不画 ✓/✗，也不进赝品清单。
  `Gunsmith` 的 `gsx_` 枪也只多出“成色揭穿”这一项；它没有 `CATEGORY_GENUINE_*` /
  `fakeCondition` / `realCondition` 数据，所以枪械真伪判定保留在 `GunCompat` 里但不产生角标。
  `be_` 酒只走酒质/评分品质值，不折价格；果实走品质分。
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
