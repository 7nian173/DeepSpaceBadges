using System;

namespace DeepSpaceBadges
{
    /// <summary>
    /// 品质 / 数值通道：显示物品自身的品质值（如荧光莓 +2、酒评分 +2），
    /// 可选带上「还能用几次」的小字 ×N。与价格增幅分开，不把品质折成价格。
    /// </summary>
    internal static class QualityBadge
    {
        internal const string TagWineScore = "WINE_SCORE_INT";
        internal const string TagFermentRemaining = "FERMENTATION_TIME_REMAINING_INT";
        internal const string TagYeastPower = "WINE_YEAST_POWER_INT";
        internal const string TagYeast = "WINE_YEAST_TAG";

        /// <summary>
        /// count > 0 才画紧跟主字右侧的小号 ×N；count = 0 表示没有次数概念。
        /// </summary>
        internal static bool TryGet(GameItem item, out int value, out int count)
        {
            value = 0;
            count = 0;

            if (item == null)
            {
                return false;
            }

            if (ModCompat.TryBerryScore(item, out value))
            {
                return true;
            }

            if (TryWineScore(item, out value))
            {
                count = FermentCount(item);
                return true;
            }

            // 酵母/酵母反应器：酿酒手册写明「酵母 +1 分（不叠加）」，每个酵母一次发酵。
            if (item.IsTag(TagYeast))
            {
                value = 1;
                count = FermentCount(item);
                if (count <= 0)
                {
                    count = 1;
                }

                return true;
            }

            return false;
        }

        private static bool TryWineScore(GameItem item, out int score)
        {
            score = 0;

            try
            {
                // 果酸评分（Wine Score）不只在成品酒上：酵母反应器这类
                // 「发酵容器」也带 +1 评分。这里只认标签，不要求品质特征。
                if (!item.IsTag(TagWineScore))
                {
                    return false;
                }

                TagState state = item.GetTagReadonly(TagWineScore);
                if (state == null)
                {
                    return false;
                }

                score = state.GetInt();
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>
        /// 还能发酵几次：与 WineHelper.CreateTooltip 的算法一致，
        /// ceil(剩余发酵时间 / 酵母强度)；没有这两个标签就是 0。
        /// </summary>
        internal static int FermentCount(GameItem item)
        {
            try
            {
                if (!item.IsTag(TagFermentRemaining) || !item.IsTag(TagYeastPower))
                {
                    return 0;
                }

                int remaining = item.GetTagReadonly(TagFermentRemaining).GetInt();
                int power = item.GetTagReadonly(TagYeastPower).GetInt();
                if (remaining <= 0)
                {
                    return 0;
                }

                if (power < 1)
                {
                    power = 1;
                }

                return (remaining + power - 1) / power;
            }
            catch (Exception)
            {
                return 0;
            }
        }

        internal static string Format(int value)
        {
            if (value > 0)
            {
                return "+" + value;
            }

            return value.ToString();
        }

        /// <summary>店铺里的机器是玩家自己的固定物，不需要按「柜台客户货」隐藏品质。</summary>
        internal static bool IsFixture(GameItem item)
        {
            try
            {
                return item != null
                    && (item.IsGameItemType("MACHINE")
                        || item.IsTag("STANDARD_MACHINE_TAG")
                        || item.IsTag("BROKEN_MACHINE_TAG"));
            }
            catch (Exception)
            {
                return false;
            }
        }
    }
}
