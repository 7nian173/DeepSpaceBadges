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
    /// 枪械相关的双击/成色揭穿全部收进 GunCompat：只有 Gunsmith 在跑、Tarkov 不在跑时，
    /// 才对自有 gsx_ 枪做成色揭穿；否则原样交回原生（不抢 Tarkov 的改枪界面）。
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

                    LogEntry(newItem);

                    if (ModEntry.RequireToolOn && !ModCompat.HasInspectTool())
                    {
                        return true;
                    }

                    // 枪械扩展的自有 gsx_ 枪：由 GunCompat 统一门控处理。
                    // 没检测到枪械扩展 / Tarkov 在跑时直接返回 false，交回原生或 Tarkov。
                    if (!ModCompat.ItemDetailsPresent && GunCompat.TryInterceptDoubleClick(newItem))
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

        /// <summary>双击入口实证日志；每条只打一行，便于确认是否走到本补丁。</summary>
        private static void LogEntry(GameItem item)
        {
            if (ModEntry.Logger == null)
            {
                return;
            }

            try
            {
                bool owned = GeneralHelper.IsItemOwned(item);
                ModEntry.Logger.Log("DoubleClickAction: id=" + item.identifier
                    + " cigarette=" + item.IsTag("CIGARETTE_TAG")
                    + " stamp=" + item.IsTag("FOOD_STAMP_TAG")
                    + " injector=" + item.IsTag("INS_INJECTOR_TAG")
                    + " owned=" + owned
                    + " gunLike=" + GunCompat.IsGunLike(item));
            }
            catch (Exception)
            {
            }
        }
    }
}
