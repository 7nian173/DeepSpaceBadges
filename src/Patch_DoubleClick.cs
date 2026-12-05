using System;
using HarmonyLib;
using UnityEngine;

namespace DeepSpaceBadges
{
    /// <summary>
    /// 双击鉴定。挂游戏原生的 ItemMouseDoubleClickHandler.DoubleClickAction：
    /// 它已经是「双击某件物品」的唯一出口（ItemDetails 也 prefix 在这里），
    /// 我们不再自己装 ticker，也不借机械手的面板逻辑。
    ///
    /// 玩家自有的枪/装备没有 INSPECTABLE_TAG，也不在 InspectionUIManager 的
    /// Handle* 分支里（原生根本不支持枪械赝品清单），双击只会开一个空的放大镜框。
    /// 对这类物品改成直接揭穿成色特征：有放大镜/机械手时 SetExposed(true)，
    /// 让成色从「标称值」变「真实值」，不再开无用面板。
    /// 商人/客户货仍走原生 OnInspectItem（香烟/邮票/注射器才会出赝品清单）。
    /// </summary>
    internal static class Patch_DoubleClick
    {
        [HarmonyPatch(typeof(ItemMouseDoubleClickHandler), "DoubleClickAction", new Type[] { typeof(GameItem), typeof(Vector2) })]
        internal static class DoubleClickActionPatch
        {
            private static bool Prefix(GameItem newItem, Vector2 mousePosition)
            {
                try
                {
                    if (!ModEntry.DoubleClickOn || newItem == null)
                    {
                        return true;
                    }

                    if (ModEntry.RequireToolOn && !ModCompat.HasInspectTool())
                    {
                        return true;
                    }

                    // 自有装备：双击 = 用检测工具验成色，不开空放大镜。
                    // ItemDetails 在跑时把双击让给它，避免抢它的详情面板。
                    if (!ModCompat.ItemDetailsPresent
                        && ModCompat.IsPlayerContext(newItem)
                        && TryRevealOwnedEquipment(newItem))
                    {
                        return false;
                    }

                    if (!BadgeDecider.NeedsAppraisal(newItem))
                    {
                        return true;
                    }

                    InspectionUIManager ui = InspectionUIManager.Instance;
                    if (ui == null)
                    {
                        return true;
                    }

                    EmporiumEntry emporium = EmporiumEntry.Instance;
                    if (emporium == null || emporium.frontInvinvElement == null)
                    {
                        return true;
                    }

                    if (ui.currentInspectingItem == newItem)
                    {
                        return false;
                    }

                    ui.OnInspectItem(newItem);
                    return false;
                }
                catch (Exception e)
                {
                    BadgeHost.NoteError(e);
                    return true;
                }
            }
        }

        /// <summary>
        /// 自有装备的成色特征：已揭穿就直接吞掉双击；未揭穿则揭穿并重画。
        /// 没有成色特征的物品返回 false，交回原生流程。
        /// </summary>
        private static bool TryRevealOwnedEquipment(GameItem item)
        {
            ItemFeature condition = item.FindItemFeatureByCategory("CATEGORY_EQUIPMENT_CONDITION");
            if (condition == null || condition.isDisabled)
            {
                return false;
            }

            if (!condition.IsExposed())
            {
                try
                {
                    condition.ExposeFeature(false, BadgeDecider.IsWorseThanAdvertised(condition));
                    BadgeHost.RequestRefreshAll();
                }
                catch (Exception)
                {
                    // 非议价场景 NegociationUIManager.Instance 可能为空，退回无副作用写值。
                    condition.SetExposed(true);
                    BadgeHost.RequestRefreshAll();
                }
            }

            return true;
        }
    }
}
