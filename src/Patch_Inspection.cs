using System;
using HarmonyLib;

namespace DeepSpaceBadges
{
    /// <summary>
    /// 玩家自有的香烟/邮票/注射器：原生 OnInspectItem 会把大镜面板打开，
    /// 但 Handle* 里的 CanOpenConfrontPanel 看到 IS_OWNED 就返回 false，
    /// 随后把 confrontPanel 关掉——于是只剩空放大镜。
    ///
    /// 这里在原生 OnInspectItem 之后补开对应清单。只绕开「自有」这一道闸，
    /// ALREADY_CONFRONTED_TAG 与交易锁仍按原生保留。
    /// </summary>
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
                if (!ModEntry.Enabled || __instance == null || gameItem == null)
                {
                    return;
                }

                LogInspectEntry(gameItem);

                // 原生已经给非自有物品开清单；这里只补自有物品。
                if (!GeneralHelper.IsItemOwned(gameItem))
                {
                    return;
                }

                // 已对质过 / 正在逮捕、交火、中弹时仍按原生关闭。
                if (gameItem.IsTag("ALREADY_CONFRONTED_TAG")
                    || InspectionUIManager.IsConfrontLocked())
                {
                    return;
                }

                if (gameItem.IsTag(TagCigarette) && HasFeature(gameItem, "CATEGORY_GENUINE_CIGARETTE"))
                {
                    __instance.OpenCigaretteConfrontPanel(gameItem);
                    Log("cigarette", gameItem, "CATEGORY_GENUINE_CIGARETTE");
                }
                else if (gameItem.IsTag(TagStamp) && HasFeature(gameItem, "CATEGORY_GENUINE_STAMP"))
                {
                    __instance.OpenStampConfrontPanel(gameItem);
                    Log("stamp", gameItem, "CATEGORY_GENUINE_STAMP");
                }
                else if (gameItem.IsTag(TagInjector) && HasFeature(gameItem, "CATEGORY_GENUINE_INJECTOR"))
                {
                    __instance.OpenInjectorConfrontPanel(gameItem);
                    Log("injector", gameItem, "CATEGORY_GENUINE_INJECTOR");
                }
            }
            catch (Exception e)
            {
                BadgeHost.NoteError(e);
            }
        }

        private static bool HasFeature(GameItem item, string category)
        {
            try
            {
                return item.FindItemFeatureByCategory(category) != null;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static void LogInspectEntry(GameItem item)
        {
            if (ModEntry.Logger == null)
            {
                return;
            }

            try
            {
                ModEntry.Logger.Log("OnInspectItem: id=" + item.identifier
                    + " owned=" + GeneralHelper.IsItemOwned(item)
                    + " cigarette=" + item.IsTag(TagCigarette)
                    + " stamp=" + item.IsTag(TagStamp)
                    + " injector=" + item.IsTag(TagInjector));
            }
            catch (Exception)
            {
            }
        }

        private static void Log(string kind, GameItem item, string category)
        {
            if (ModEntry.Logger == null)
            {
                return;
            }

            try
            {
                ItemFeature f = item.FindItemFeatureByCategory(category);
                bool exposed = f != null && f.IsExposed();
                ModEntry.Logger.Log("owned confront panel: " + kind
                    + " id=" + item.identifier
                    + " exposed=" + exposed);
            }
            catch (Exception)
            {
            }
        }
    }
}
