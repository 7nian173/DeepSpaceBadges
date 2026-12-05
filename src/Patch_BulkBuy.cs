using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace DeepSpaceBadges
{
    /// <summary>
    /// 批量购买提示。拦在真正成交的入口上（BuyMultipleItem / BuyAllItemFromTable），
    /// 这样「全部买下」和别处触发的批量成交都能覆盖，且拿到的就是即将扣钱的那批物品。
    ///
    /// 交互默认值（人类未明确定稿，按施工卡默认实现）：
    ///   正文「有未鉴定物品，请查看」 · 按钮「查看 / 跳过」
    ///   「查看」= 本次不成交（弹窗自己关） · 「跳过」= 照常成交
    ///   一次议价内只提示一次；开门/关面板会重置。
    /// </summary>
    internal static class BulkBuyGate
    {
        private static bool skippedNegotiation;
        private static bool skippedTable;

        internal static void ResetSession()
        {
            skippedNegotiation = false;
            skippedTable = false;
        }

        internal static bool InterceptNegotiation(NegociationUIManager ui, List<GameItem> items)
        {
            if (!ModEntry.BulkWarnOn || skippedNegotiation)
            {
                return true;
            }

            if (ui == null || !ui.IsOpen || items == null || items.Count == 0)
            {
                return true;
            }

            if (!BadgeDecider.HasUnidentified(items) || !CanPrompt())
            {
                return true;
            }

            skippedNegotiation = true;

            NegociationUIManager captured = ui;
            List<GameItem> batch = items;
            ShowPanel(
                delegate { },
                delegate { captured.BuyMultipleItem(batch); });

            return false;
        }

        internal static bool InterceptTable(PlayerStore store)
        {
            if (!ModEntry.BulkWarnOn || skippedTable)
            {
                return true;
            }

            if (store == null || !CanPrompt())
            {
                return true;
            }

            EmporiumEntry emporium = EmporiumEntry.Instance;
            if (emporium == null || emporium.backInvinvElement == null)
            {
                return true;
            }

            List<GameItem> items = emporium.backInvinvElement.childItems;
            if (items == null || items.Count == 0 || !BadgeDecider.HasUnidentified(items))
            {
                return true;
            }

            skippedTable = true;

            PlayerStore captured = store;
            ShowPanel(
                delegate { },
                delegate { captured.BuyAllItemFromTable(); });

            return false;
        }

        private static bool CanPrompt()
        {
            GenericConfirmationUIManager panel = GenericConfirmationUIManager.Instance;
            if (panel == null)
            {
                return false;
            }

            // 已经在弹别的确认框时不要叠上去
            return panel.panel == null || !panel.panel.activeSelf;
        }

        private static void ShowPanel(Action onInspect, Action onSkip)
        {
            GenericConfirmationUIManager panel = GenericConfirmationUIManager.Instance;
            if (panel == null)
            {
                return;
            }

            panel.OpenPanel(
                ModEntry.Text("prompt.body", "有未鉴定物品，请查看"),
                ModEntry.Text("prompt.confirm", "查看"),
                ModEntry.Text("prompt.cancel", "跳过"),
                onInspect,
                onSkip);
        }
    }

    internal static class Patch_BulkBuy
    {
        [HarmonyPatch(typeof(NegociationUIManager), "BuyMultipleItem", new Type[] { typeof(List<GameItem>) })]
        internal static class BuyMultipleItemPatch
        {
            private static bool Prefix(NegociationUIManager __instance, List<GameItem> items)
            {
                try
                {
                    return BulkBuyGate.InterceptNegotiation(__instance, items);
                }
                catch (Exception e)
                {
                    BadgeHost.NoteError(e);
                    return true;
                }
            }
        }

        [HarmonyPatch(typeof(PlayerStore), "BuyAllItemFromTable", new Type[0])]
        internal static class BuyAllItemFromTablePatch
        {
            private static bool Prefix(PlayerStore __instance)
            {
                try
                {
                    return BulkBuyGate.InterceptTable(__instance);
                }
                catch (Exception e)
                {
                    BadgeHost.NoteError(e);
                    return true;
                }
            }
        }

        [HarmonyPatch(typeof(NegociationUIManager), "OpenUI", new Type[0])]
        internal static class OpenUIPatch
        {
            private static void Postfix()
            {
                BulkBuyGate.ResetSession();
            }
        }

        [HarmonyPatch(typeof(NegociationUIManager), "CloseUI", new Type[0])]
        internal static class CloseUIPatch
        {
            private static void Postfix()
            {
                BulkBuyGate.ResetSession();
            }
        }
    }
}
