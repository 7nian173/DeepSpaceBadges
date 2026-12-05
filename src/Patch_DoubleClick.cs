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
    /// 直接调 InspectionUIManager.Instance.OnInspectItem(item)。
    /// 注意该方法首行就访问 EmporiumEntry.Instance.frontInvinvElement，没有判空，
    /// 所以前缀必须先把 Instance / EmporiumEntry / frontInvinvElement / 当前物品 四道门过一遍。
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

                    if (!BadgeDecider.NeedsAppraisal(newItem))
                    {
                        return true;
                    }

                    if (ModEntry.RequireToolOn && !ModCompat.HasInspectTool())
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
    }
}
