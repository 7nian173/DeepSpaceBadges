using System;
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
                if (gameItem.IsTag("BERRY_TAG")) { BadgeHost.Refresh(gameItem, null); return; }
                if (gameItem.IsTag("ALREADY_CONFRONTED_TAG") || InspectionUIManager.IsConfrontLocked()) return;
                if (gameItem.IsTag(TagCigarette) && HasFeature(gameItem, "CATEGORY_GENUINE_CIGARETTE"))
                { __instance.OpenCigaretteConfrontPanel(gameItem); Log("cigarette", gameItem, "CATEGORY_GENUINE_CIGARETTE"); }
                else if (gameItem.IsTag(TagStamp) && HasFeature(gameItem, "CATEGORY_GENUINE_STAMP"))
                { __instance.OpenStampConfrontPanel(gameItem); Log("stamp", gameItem, "CATEGORY_GENUINE_STAMP"); }
                else if (gameItem.IsTag(TagInjector) && HasFeature(gameItem, "CATEGORY_GENUINE_INJECTOR"))
                { __instance.OpenInjectorConfrontPanel(gameItem); Log("injector", gameItem, "CATEGORY_GENUINE_INJECTOR"); }
            }
            catch (Exception e) { BadgeHost.NoteError(e); }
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
