using System;
using System.Collections.Generic;
namespace DeepSpaceBadges
{
    internal static class QuickBadge
    {
        internal const string CatWater = "CATEGORY_WATER_PURITY";
        internal const string CatIngot = "CATEGORY_INGOT_PURITY";
        internal const string CatChemical = "CATEGORY_CHEMICAL_PURITY";
        internal const string CatContraband = "contrabandMarkUp";
        internal const string CatRestricted = "restritedMarkUp";
        internal static bool TryPrice(GameItem item, out int percent)
        {
            percent = 0;
            if (item == null || item.itemFeatures == null) return false;
            List<ItemFeature> features = item.itemFeatures;
            bool any = false;
            int innate = 0, market = 0;
            for (int i = 0; i < features.Count; i++)
            {
                ItemFeature f = features[i];
                if (f == null || f.isDisabled || f.featureType == ItemFeature.FeatureType.Event) continue;
                ItemFeature.ValueStage stage = f.GetValueStage();
                if (stage == ItemFeature.ValueStage.Final) continue;
                string cate = f.category;
                if (cate == "CATEGORY_WINE_QUALITY") continue;
                if (cate != null && (cate.StartsWith("CATEGORY_GENUINE_") || cate == "CATEGORY_REPLICA")) continue;
                if ((cate == CatWater || cate == CatIngot) && !f.IsFeatureDiscovered()) continue;
                if (stage == ItemFeature.ValueStage.Market && cate != CatContraband && cate != CatRestricted) continue;
                int mod = f.GetCurrentValueMod();
                if (stage == ItemFeature.ValueStage.Innate) innate += mod;
                else market += mod;
                any = true;
            }
            if (!any) return false;
            double inf = Math.Max(0.0, 1.0 + innate / 100.0);
            double mf = Math.Max(0.0, 1.0 + market / 100.0);
            percent = (int)Math.Round((inf * mf - 1.0) * 100.0);
            System.Diagnostics.Debug.Assert(percent >= -100);
            return percent != 0;
        }
        internal static string Format(int percent) { return BadgeSprites.PercentText(percent); }
    }
}
