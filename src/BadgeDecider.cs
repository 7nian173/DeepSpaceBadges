using System.Collections.Generic;

namespace DeepSpaceBadges
{
    internal enum BadgeKind
    {
        None,
        Unknown,
        Genuine,
        Fake
    }

    /// <summary>
    /// 三态判定，纯逻辑、不碰渲染。
    /// 只用游戏原生语义：isFeatureExposed / isInitiallyShown 定「是否已知」，
    /// fakeCondition 与 realCondition 的价值修正定「真伪」，不自己猜。
    ///
    /// 分类用的是游戏里的分类字符串本身（如 "CATEGORY_WATER_PURITY"）。
    /// 注意：ItemFeatureList 里 CATEGORY_EQUIPMENT_CONDITION / CATEGORY_REPLICA /
    /// CATEGORY_WINE_QUALITY 三个常量在 cctor 里并没有赋值（实测是 null），
    /// 游戏自己的代码也是直接写字符串字面量，所以这里同样用字面量，避免 null 进比较。
    /// </summary>
    internal static class BadgeDecider
    {
        internal const string CatIngot = "CATEGORY_INGOT_PURITY";
        internal const string CatWater = "CATEGORY_WATER_PURITY";
        internal const string CatChemical = "CATEGORY_CHEMICAL_PURITY";
        internal const string CatEquipment = "CATEGORY_EQUIPMENT_CONDITION";
        internal const string CatCigarette = "CATEGORY_GENUINE_CIGARETTE";
        internal const string CatStamp = "CATEGORY_GENUINE_STAMP";
        internal const string CatInjector = "CATEGORY_GENUINE_INJECTOR";
        internal const string CatFreshness = "CATEGORY_FRESHNESS";
        internal const string CatRusted = "CATEGORY_RUSTED";
        internal const string CatDented = "CATEGORY_DENTED";
        internal const string CatOpenBox = "CATEGORY_OPEN_BOX";
        internal const string CatExpired = "CATEGORY_EXPIRED";
        internal const string CatReplica = "CATEGORY_REPLICA";
        internal const string CatWine = "CATEGORY_WINE_QUALITY";
        internal const string CatShabby = "CATEGORY_SHABBY";
        internal const string CatSecondHand = "CATEGORY_SECOND_HAND";

        internal static BadgeKind Decide(GameItem item)
        {
            if (item == null || item.itemFeatures == null)
            {
                return BadgeKind.None;
            }

            List<ItemFeature> features = item.itemFeatures;
            bool relevant = false;
            bool unknown = false;
            bool worse = false;

            for (int i = 0; i < features.Count; i++)
            {
                ItemFeature f = features[i];
                if (f == null || f.isDisabled || !IsRelevant(f) || !IsCategoryOn(f))
                {
                    continue;
                }

                relevant = true;

                if (!f.IsExposed() && !f.IsInitiallyShown())
                {
                    unknown = true;
                    continue;
                }

                if (IsWorseThanAdvertised(f))
                {
                    worse = true;
                }
            }

            if (!relevant)
            {
                return BadgeKind.None;
            }

            if (unknown)
            {
                return BadgeKind.Unknown;
            }

            return worse ? BadgeKind.Fake : BadgeKind.Genuine;
        }

        /// <summary>批量购买提示用：有没有「这类信息开着、但还没鉴定」的特征。</summary>
        internal static bool HasUnidentified(List<GameItem> items)
        {
            if (items == null)
            {
                return false;
            }

            for (int i = 0; i < items.Count; i++)
            {
                GameItem item = items[i];
                if (item == null || item.itemFeatures == null)
                {
                    continue;
                }

                List<ItemFeature> features = item.itemFeatures;
                for (int j = 0; j < features.Count; j++)
                {
                    ItemFeature f = features[j];
                    if (f == null || f.isDisabled || !IsRelevant(f) || !IsCategoryOn(f))
                    {
                        continue;
                    }

                    if (!f.IsExposed() && !f.IsInitiallyShown())
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        // ---------------------------------------------------------------
        // 只认「鉴定类」特征分类，避免把折扣、零售加价等临时特征算进来。
        internal static bool IsRelevant(ItemFeature f)
        {
            string cate = f.category;
            return cate == CatIngot
                || cate == CatWater
                || cate == CatChemical
                || cate == CatEquipment
                || cate == CatCigarette
                || cate == CatStamp
                || cate == CatInjector
                || cate == CatFreshness
                || cate == CatRusted
                || cate == CatDented
                || cate == CatOpenBox
                || cate == CatExpired
                || cate == CatReplica
                || cate == CatWine
                || cate == CatShabby
                || cate == CatSecondHand;
        }

        internal static bool IsCategoryOn(ItemFeature f)
        {
            string cate = f.category;

            if (cate == CatIngot)
            {
                return ModEntry.IngotOn;
            }

            if (cate == CatWater)
            {
                return ModEntry.WaterOn;
            }

            if (cate == CatChemical)
            {
                return ModEntry.ChemicalOn;
            }

            if (cate == CatEquipment)
            {
                return ModEntry.GunOn;
            }

            return ModEntry.MiscOn;
        }

        /// <summary>
        /// 真实档比标称档差 → 赝品/次品。与游戏 ItemFeature.IsRealFeatureCheaper 同算法，
        /// 但只用公开成员，避免读私有字段。
        /// </summary>
        internal static bool IsWorseThanAdvertised(ItemFeature f)
        {
            if (f.useCondition && f.fakeCondition != null && f.realCondition != null)
            {
                if (f.fakeCondition.modValue != 0 || f.realCondition.modValue != 0)
                {
                    return f.fakeCondition.modValue > f.realCondition.modValue;
                }

                return f.fakeCondition.compareValue > f.realCondition.compareValue;
            }

            return f.GetFakeValueModifier() > f.GetActualValueModifier();
        }
    }
}
