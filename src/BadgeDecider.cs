using System.Collections.Generic;
namespace DeepSpaceBadges
{
    internal enum BadgeKind { None, Unknown, Genuine, Fake }
    internal static class BadgeDecider
    {
        internal const string TagInspectable = "INSPECTABLE_TAG";
        internal const string TagAppraisal = "APPRAISAL_ITEM";
        internal const string CatIngot = "CATEGORY_INGOT_PURITY";
        internal const string CatWater = "CATEGORY_WATER_PURITY";
        internal const string CatChemical = "CATEGORY_CHEMICAL_PURITY";
        internal const string CatCigarette = "CATEGORY_GENUINE_CIGARETTE";
        internal const string CatStamp = "CATEGORY_GENUINE_STAMP";
        internal const string CatInjector = "CATEGORY_GENUINE_INJECTOR";
        internal const string CatFreshness = "CATEGORY_FRESHNESS";
        internal const string CatReplica = "CATEGORY_REPLICA";
        internal const string CatWine = "CATEGORY_WINE_QUALITY";
        internal static bool NeedsAppraisal(GameItem item)
        {
            if (item == null) return false;
            // 先看原生标签；非鉴定物品不进入枪械特征扫描。
            if (!item.IsTag(TagInspectable) && !item.IsTag(TagAppraisal)) return false;
            return !GunCompat.IsGunLike(item);
        }
        internal static BadgeKind Decide(GameItem item) { return Decide(item, false); }
        internal static BadgeKind Decide(GameItem item, bool revealTruth)
        {
            return Decide(item, revealTruth, NeedsAppraisal(item));
        }
        internal static BadgeKind Decide(GameItem item, bool revealTruth, bool needs)
        {
            if (!needs) return BadgeKind.None;
            List<ItemFeature> features = item.itemFeatures;
            bool relevant = false, unknown = false, worse = false;
            if (features != null)
            {
                for (int i = 0; i < features.Count; i++)
                {
                    ItemFeature f = features[i];
                    if (f == null || f.isDisabled || !IsRelevant(f)) continue;
                    relevant = true;
                    if (!revealTruth && !f.IsExposed()) { unknown = true; continue; }
                    if (f.IsRealFeatureCheaper()) worse = true;
                }
            }
            if (unknown) return BadgeKind.Unknown;
            return !relevant ? BadgeKind.None : worse ? BadgeKind.Fake : BadgeKind.Genuine;
        }
        internal static bool HasUnidentified(List<GameItem> items)
        {
            if (items == null) return false;
            for (int i = 0; i < items.Count; i++)
                if (Decide(items[i]) == BadgeKind.Unknown) return true;
            return false;
        }
        internal static bool IsRelevant(ItemFeature f)
        {
            string c = f.category;
            return c == CatIngot || c == CatWater || c == CatChemical || c == CatCigarette
                || c == CatStamp || c == CatInjector || c == CatFreshness || c == CatReplica || c == CatWine;
        }
    }
}
