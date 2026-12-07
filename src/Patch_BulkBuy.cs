using System;
using System.Collections.Generic;
using HarmonyLib;
namespace DeepSpaceBadges
{
    internal static class BulkBuyGate
    {
        private static bool skippedNegotiation, skippedTable;
        internal static void ResetSession() { skippedNegotiation = false; skippedTable = false; }
        internal static bool InterceptNegotiation(NegociationUIManager ui, List<GameItem> items)
        {
            if (!ModEntry.BulkWarnOn || skippedNegotiation || ui == null || !ui.IsOpen || items == null || items.Count == 0
                || !BadgeDecider.HasUnidentified(items) || !CanPrompt()) return true;
            skippedNegotiation = true;
            NegociationUIManager captured = ui;
            List<GameItem> batch = items;
            ShowPanel(delegate { }, delegate { captured.BuyMultipleItem(batch); });
            return false;
        }
        internal static bool InterceptTable(PlayerStore store)
        {
            if (!ModEntry.BulkWarnOn || skippedTable || store == null || !CanPrompt()) return true;
            EmporiumEntry e = EmporiumEntry.Instance;
            if (e == null || e.backInvinvElement == null) return true;
            List<GameItem> items = e.backInvinvElement.childItems;
            if (items == null || items.Count == 0 || !BadgeDecider.HasUnidentified(items)) return true;
            skippedTable = true;
            PlayerStore captured = store;
            ShowPanel(delegate { }, delegate { captured.BuyAllItemFromTable(); });
            return false;
        }
        private static bool CanPrompt()
        {
            GenericConfirmationUIManager panel = GenericConfirmationUIManager.Instance;
            return panel != null && (panel.panel == null || !panel.panel.activeSelf);
        }
        private static void ShowPanel(Action onInspect, Action onSkip)
        {
            GenericConfirmationUIManager panel = GenericConfirmationUIManager.Instance;
            if (panel != null)
                panel.OpenPanel(ModEntry.Text("prompt.body", "有未鉴定物品，请查看"),
                    ModEntry.Text("prompt.confirm", "查看"), ModEntry.Text("prompt.cancel", "跳过"), onInspect, onSkip);
        }
    }
    internal static class Patch_BulkBuy
    {
        [HarmonyPatch(typeof(NegociationUIManager), "BuyMultipleItem", new Type[] { typeof(List<GameItem>) })]
        internal static class BuyMultipleItemPatch
        {
            private static bool Prefix(NegociationUIManager __instance, List<GameItem> items)
            {
                try { return BulkBuyGate.InterceptNegotiation(__instance, items); }
                catch (Exception e) { BadgeHost.NoteError(e); return true; }
            }
        }
        [HarmonyPatch(typeof(PlayerStore), "BuyAllItemFromTable", new Type[0])]
        internal static class BuyAllItemFromTablePatch
        {
            private static bool Prefix(PlayerStore __instance)
            {
                try { return BulkBuyGate.InterceptTable(__instance); }
                catch (Exception e) { BadgeHost.NoteError(e); return true; }
            }
        }
        [HarmonyPatch(typeof(NegociationUIManager), "OpenUI", new Type[0])]
        internal static class OpenUIPatch { private static void Postfix() { BulkBuyGate.ResetSession(); } }
        [HarmonyPatch(typeof(NegociationUIManager), "CloseUI", new Type[0])]
        internal static class CloseUIPatch { private static void Postfix() { BulkBuyGate.ResetSession(); } }
    }
}
