using System;
using System.Collections.Generic;
namespace DeepSpaceBadges
{
    internal static class GunCompat
    {
        internal const string IdGunsmith = "gunsmith_expansion";
        internal const string IdTarkov = "gunmod_tarkov";
        internal const string CatCondition = "CATEGORY_EQUIPMENT_CONDITION";
        private static bool? presentGunsmith, presentTarkov;
        internal static void ResetCache() { presentGunsmith = null; presentTarkov = null; }
        internal static bool GunsmithPresent { get { return IsRunning(ref presentGunsmith, IdGunsmith); } }
        internal static bool TarkovPresent { get { return IsRunning(ref presentTarkov, IdTarkov); } }
        internal static bool AnyPresent { get { return GunsmithPresent || TarkovPresent; } }
        internal static bool Enabled { get { return ModEntry.CompatOn && AnyPresent; } }
        internal static bool CanRevealOwnedGuns { get { return Enabled && GunsmithPresent && !TarkovPresent; } }
        internal static bool IsGunLike(GameItem item)
        {
            if (item == null) return false;
            try
            {
                if (!string.IsNullOrEmpty(item.identifier) && item.identifier.StartsWith("gsx_", StringComparison.Ordinal)) return true;
                return item.FindItemFeatureByCategory(CatCondition) != null;
            }
            catch (Exception) { return false; }
        }
        internal static bool TryInterceptDoubleClick(GameItem item)
        {
            if (!CanRevealOwnedGuns || item == null) return false;
            if (item.identifier == null || !item.identifier.StartsWith("gsx_", StringComparison.Ordinal)) return false;
            if (!ModCompat.IsPlayerContext(item)) return false;
            ItemFeature condition;
            try { condition = item.FindItemFeatureByCategory(CatCondition); }
            catch (Exception) { return false; }
            if (condition == null || condition.isDisabled) return false;
            if (!condition.IsExposed())
            {
                try
                {
                    condition.ExposeFeature(false, condition.IsRealFeatureCheaper());
                    BadgeHost.RequestRefreshAll(); BadgeHost.Refresh(item, null);
                }
                catch (Exception)
                {
                    try { condition.SetExposed(true); BadgeHost.RequestRefreshAll(); BadgeHost.Refresh(item, null); }
                    catch (Exception) { }
                }
            }
            return true;
        }
        private static bool IsRunning(ref bool? cache, string id)
        {
            if (cache.HasValue) return cache.Value;
            bool value = false;
            try { value = ModHelper.IsModRunning(id); } catch (Exception) { }
            cache = value;
            return value;
        }
        internal static string GateSummary()
        {
            if (!ModEntry.CompatOn) return "GunCompat 关闭（总兼容开关关）";
            string g = GunsmithPresent ? "在跑" : "未启用", t = TarkovPresent ? "在跑" : "未启用";
            if (!AnyPresent) return "GunCompat 关闭（未检测到枪械扩展）";
            if (TarkovPresent) return "GunCompat 启用（Gunsmith " + g + " / Tarkov " + t + "；双击枪交给 Tarkov）";
            return "GunCompat 启用（Gunsmith " + g + " / Tarkov " + t + "）";
        }
    }
}
