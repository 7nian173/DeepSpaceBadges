using System.Collections.Generic;

namespace DeepSpaceBadges
{
    /// <summary>
    /// 快捷显示：品相合计（%）。
    /// 品相层 = 所有「品相」特征的百分比相加，乘到基础价值上；合计最低算到 −100%
    /// （价格为 0）。与游戏自己的 <c>GameItem.AccumulateFeatureStages</c> 同算法：
    /// 只累加 <c>GetValueStage() == Innate</c> 且未禁用的特征，数值取
    /// <c>ItemFeature.GetCurrentValueMod()</c>（未揭穿时给标签值，揭穿后给真实值）。
    ///
    /// 水质/金属锭纯度这两类，游戏自己的 tooltip 只在
    /// <c>IsFeatureDiscovered()</c> 成立时才显示纯度，所以这里同样等「检过」再画，
    /// 避免把没检过的瓶子按基础值标成 0%。
    /// </summary>
    internal static class QuickBadge
    {
        internal const string CatWater = "CATEGORY_WATER_PURITY";
        internal const string CatIngot = "CATEGORY_INGOT_PURITY";

        internal const int Floor = -100;

        internal static bool TryEvaluate(GameItem item, out int sum)
        {
            sum = 0;

            if (item == null || item.itemFeatures == null)
            {
                return false;
            }

            List<ItemFeature> features = item.itemFeatures;
            bool any = false;

            for (int i = 0; i < features.Count; i++)
            {
                ItemFeature f = features[i];
                if (f == null || f.isDisabled)
                {
                    continue;
                }

                if (f.GetValueStage() != ItemFeature.ValueStage.Innate)
                {
                    continue;
                }

                string cate = f.category;
                if (cate == CatWater || cate == CatIngot)
                {
                    if (!f.IsFeatureDiscovered())
                    {
                        return false;
                    }
                }

                sum += f.GetCurrentValueMod();
                any = true;
            }

            if (!any)
            {
                return false;
            }

            if (sum < Floor)
            {
                sum = Floor;
            }

            // 合计 0 不占地方：多数普通物品都是 0，画出来只会满屏 0%。
            return sum != 0;
        }

        internal static string Format(int sum)
        {
            if (sum > 0)
            {
                return "+" + sum + "%";
            }

            return sum + "%";
        }
    }
}
