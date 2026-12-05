using System;
using System.Collections.Generic;

namespace DeepSpaceBadges
{
    /// <summary>
    /// 价格增幅：只算物品自身带的、会进入原版价格复合的特征，
    /// 与 <c>GameItem.AccumulateFeatureStages</c> / <c>ComposeStagedValue</c> 同算法：
    ///   Innate 阶段：百分点相加；
    ///   Market 阶段：只认黑市/管制溢价（contrabandMarkUp / restritedMarkUp），
    ///                不把零售加价、砍价、活动价这类临时市场特征算进来；
    ///   Final 阶段：暂不参与（当前原版没有物品固有的 Final 增益，事件类已跳过）。
    /// 结果 = (1+innate/100)*(1+market/100) − 1，四舍五入成整数百分比。
    /// 只有非 0 才返回 true；0% 不画（判定与否由 ? / ✓ / ✗ 负责）。
    /// </summary>
    internal static class QuickBadge
    {
        internal const string CatWater = "CATEGORY_WATER_PURITY";
        internal const string CatIngot = "CATEGORY_INGOT_PURITY";
        internal const string CatChemical = "CATEGORY_CHEMICAL_PURITY";

        // 固有市场溢价分类（ItemFeatureList 里 valueStage=Market 的两类）
        internal const string CatContraband = "contrabandMarkUp";
        internal const string CatRestricted = "restritedMarkUp";

        internal static bool TryPrice(GameItem item, out int percent)
        {
            percent = 0;

            if (item == null || item.itemFeatures == null)
            {
                return false;
            }

            List<ItemFeature> features = item.itemFeatures;
            bool any = false;
            int innate = 0;
            int market = 0;

            for (int i = 0; i < features.Count; i++)
            {
                ItemFeature f = features[i];
                if (f == null || f.isDisabled)
                {
                    continue;
                }

                // 事件特征（限时活动价）不是物品自身属性。
                if (f.featureType == ItemFeature.FeatureType.Event)
                {
                    continue;
                }

                ItemFeature.ValueStage stage = f.GetValueStage();
                if (stage == ItemFeature.ValueStage.Final)
                {
                    continue;
                }

                string cate = f.category;

                // 酿酒相关只走品质通道，不折价格（酒质特征的 +75/−100 等一律不进价格角标）。
                if (cate == "CATEGORY_WINE_QUALITY")
                {
                    continue;
                }

                // 真伪/复制品是鉴定结论，不是价格特征；不参与价格增幅，免得满屏 0%。
                if (cate != null && (cate.StartsWith("CATEGORY_GENUINE_") || cate == "CATEGORY_REPLICA"))
                {
                    continue;
                }

                // 水质/金属锭纯度要「检过」才算已知，避免把没检过的瓶子标成 0%。
                if (cate == CatWater || cate == CatIngot)
                {
                    if (!f.IsFeatureDiscovered())
                    {
                        continue;
                    }
                }

                if (stage == ItemFeature.ValueStage.Market)
                {
                    if (cate != CatContraband && cate != CatRestricted)
                    {
                        continue;
                    }
                }

                int mod = f.GetCurrentValueMod();
                if (stage == ItemFeature.ValueStage.Innate)
                {
                    innate += mod;
                }
                else
                {
                    market += mod;
                }

                any = true;
            }

            if (!any)
            {
                return false;
            }

            double innateFactor = Math.Max(0.0, 1.0 + innate / 100.0);
            double marketFactor = Math.Max(0.0, 1.0 + market / 100.0);
            percent = (int)Math.Round((innateFactor * marketFactor - 1.0) * 100.0);

            // 只有确实存在非 0 增幅才画价格角标；0% 不画，不拿它表示「已判定」。
            // 已判定与否只由左侧 ? / ✓ / ✗ 提醒层负责。
            return percent != 0;
        }

        internal static string Format(int percent)
        {
            if (percent > 0)
            {
                return "+" + percent + "%";
            }

            return percent + "%";
        }
    }
}
