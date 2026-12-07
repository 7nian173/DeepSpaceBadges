using System;
using HarmonyLib;
using UnityEngine;
namespace DeepSpaceBadges
{
    internal static class Patch_DoubleClick
    {
        [HarmonyPatch(typeof(ItemMouseDoubleClickHandler), "DoubleClickAction", new Type[] { typeof(GameItem), typeof(Vector2) })]
        internal static class DoubleClickActionPatch
        {
            private static bool Prefix(GameItem newItem, Vector2 mousePosition)
            {
                try
                {
                    if (!ModEntry.DoubleClickOn || newItem == null) return true;
                    LogEntry(newItem);
                    if (ModEntry.RequireToolOn && !ModCompat.HasInspectTool()) return true;
                    if (!ModCompat.ItemDetailsPresent && GunCompat.TryInterceptDoubleClick(newItem)) return false;
                    if (!BadgeDecider.NeedsAppraisal(newItem)) return true;
                    InspectionUIManager ui = InspectionUIManager.Instance;
                    EmporiumEntry e = EmporiumEntry.Instance;
                    if (ui == null || e == null || e.frontInvinvElement == null) return true;
                    if (ui.currentInspectingItem == newItem) return false;
                    ui.OnInspectItem(newItem);
                    return false;
                }
                catch (Exception ex) { BadgeHost.NoteError(ex); return true; }
            }
        }
        private static void LogEntry(GameItem item)
        {
            if (ModEntry.Logger == null) return;
            try
            {
                ModEntry.Logger.Log("DoubleClickAction: id=" + item.identifier
                    + " cigarette=" + item.IsTag("CIGARETTE_TAG") + " stamp=" + item.IsTag("FOOD_STAMP_TAG")
                    + " injector=" + item.IsTag("INS_INJECTOR_TAG") + " owned=" + GeneralHelper.IsItemOwned(item)
                    + " gunLike=" + GunCompat.IsGunLike(item));
            }
            catch (Exception) { }
        }
    }
}
