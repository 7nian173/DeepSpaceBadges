# DeepSpaceBadges · 深空当铺 鉴定角标

《深空当铺：可能是偷的》(Probably Stolen, appid 4348910) 的显示层 MOD。

- 给需要鉴定的物品在格子角落画三态角标：`?` 未鉴定（黄）/ `✓` 已鉴定·正品（绿）/ `✗` 已鉴定·赝品（红）
- 角标位置四选一（左上/右上/左下/右下），每一类物品可单独开关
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

- **画不画**：只看游戏原生标签 —— `GameItem.IsTag("INSPECTABLE_TAG")`（tooltip 那行
  「待鉴定物品 / 可使用放大镜进行检查」就是 `InspectableHelper.CreateInspectableTooltip` 在
  `IsTag("INSPECTABLE_TAG")` 时加的；放大镜的 `canThisTargetItemFunc` 也认这个标签），
  以及 `IsTag("APPRAISAL_ITEM")`（鉴定公会报价单，`AppraisalHelper.InitAppraisalItem` 打上）。
  不按物品 id、不按分类白名单，箱子和肉眼可见的破损/二手不再进判定。
- **三态判据**用原生语义：`ItemFeature.IsExposed()` / `IsInitiallyShown()` 定「未鉴定」，
  `fakeCondition` / `realCondition` 的 `modValue`、`compareValue` 定「正品 / 赝品」，不自己推断真伪。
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
