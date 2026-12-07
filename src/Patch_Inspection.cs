using System;
using System.Collections.Generic;
using HarmonyLib;
namespace DeepSpaceBadges
{
    [HarmonyPatch(typeof(InspectionUIManager), "OnInspectItem", new Type[] { typeof(GameItem) })]
    internal static class Patch_Inspection
    {
        internal const string TagCigarette = "CIGARETTE_TAG";
        internal const string TagStamp = "FOOD_STAMP_TAG";
        internal const string TagInjector = "INS_INJECTOR_TAG";
        private static void Postfix(InspectionUIManager __instance, GameItem gameItem)
        {
            try
            {
                if (!ModEntry.Enabled || __instance == null || gameItem == null) return;
                LogInspectEntry(gameItem);
                if (!GeneralHelper.IsItemOwned(gameItem)) return;
                bool confront = gameItem.IsTag(TagCigarette) || gameItem.IsTag(TagStamp) || gameItem.IsTag(TagInjector);
                if (!confront) ExposeOwned(gameItem);
                if (gameItem.IsTag("ALREADY_CONFRONTED_TAG") || InspectionUIManager.IsConfrontLocked()) return;
                if (gameItem.IsTag(TagCigarette) && HasFeature(gameItem, "CATEGORY_GENUINE_CIGARETTE"))
                { __instance.OpenCigaretteConfrontPanel(gameItem); Log("cigarette", gameItem, "CATEGORY_GENUINE_CIGARETTE"); }
                else if (gameItem.IsTag(TagStamp) && HasFeature(gameItem, "CATEGORY_GENUINE_STAMP"))
                { __instance.OpenStampConfrontPanel(gameItem); Log("stamp", gameItem, "CATEGORY_GENUINE_STAMP"); }
                else if (gameItem.IsTag(TagInjector) && HasFeature(gameItem, "CATEGORY_GENUINE_INJECTOR"))
                { __instance.OpenInjectorConfrontPanel(gameItem); Log("injector", gameItem, "CATEGORY_GENUINE_INJECTOR"); }
                BadgeHost.RequestRefreshAll();
                BadgeHost.Refresh(gameItem, null);
            }
            catch (Exception e) { BadgeHost.NoteError(e); }
        }
        // 自有物品没有商人鉴定流程：打开放大镜即视为完成鉴定，把相关特征标为已知，
        // 否则 IsExposed 永远为 false，格子上的 ? 会一直留着。
        private static void ExposeOwned(GameItem item)
        {
            List<ItemFeature> features = item.itemFeatures;
            if (features == null) return;
            int exposed = 0;
            for (int i = 0; i < features.Count; i++)
            {
                ItemFeature f = features[i];
                if (f == null || f.isDisabled || f.IsExposed()) continue;
                try { f.ExposeFeature(true, false); exposed++; }
                catch (Exception) { }
            }
            if (exposed > 0 && ModEntry.Logger != null)
                ModEntry.Logger.Log("owned inspect exposed " + exposed + " feature(s): id=" + item.identifier);
        }
        private static bool HasFeature(GameItem item, string category)
        {
            try { return item.FindItemFeatureByCategory(category) != null; } catch (Exception) { return false; }
        }
        private static void LogInspectEntry(GameItem item)
        {
            if (ModEntry.Logger == null) return;
            try
            {
                ModEntry.Logger.Log("OnInspectItem: id=" + item.identifier + " owned=" + GeneralHelper.IsItemOwned(item)
                    + " cigarette=" + item.IsTag(TagCigarette) + " stamp=" + item.IsTag(TagStamp)
                    + " injector=" + item.IsTag(TagInjector));
            }
            catch (Exception) { }
        }
        private static void Log(string kind, GameItem item, string category)
        {
            if (ModEntry.Logger == null) return;
            try
            {
                ItemFeature f = item.FindItemFeatureByCategory(category);
                ModEntry.Logger.Log("owned confront panel: " + kind + " id=" + item.identifier
                    + " exposed=" + (f != null && f.IsExposed()));
            }
            catch (Exception) { }
        }
    }
}
