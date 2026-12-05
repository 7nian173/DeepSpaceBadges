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
    ///
    /// 第一道门只看游戏自己的标签：物品身上有没有「待鉴定」的性质。
    ///   待鉴定物品 / 可使用放大镜进行检查  ←  InspectableHelper.CreateInspectableTooltip
    /// 该提示行的触发条件就是 <c>IsTag("INSPECTABLE_TAG")</c>；
    /// 鉴定公会报价的单子还会再挂一个 <c>"APPRAISAL_ITEM"</c>（PlasmaHelper / RibwichHelper 等
    /// 调 AppraisalHelper.InitAppraisalItem 时打上）。这两个标签是游戏原生语义，
    /// 箱子这类容器不带，所以不会再被误标。
    ///
    /// 第二道门才是三态：只认「鉴定类」特征分类，用游戏原生的
    /// isFeatureExposed / isInitiallyShown 定「是否已知」，fakeCondition 与 realCondition
    /// 的价值修正定「真伪」，不自己猜。
    ///
    /// 分类用的是游戏里的分类字符串本身（如 "CATEGORY_WATER_PURITY"）。
    /// 注意：ItemFeatureList 里 CATEGORY_EQUIPMENT_CONDITION / CATEGORY_REPLICA /
    /// CATEGORY_WINE_QUALITY 三个常量在 cctor 里并没有赋值（实测是 null），
    /// 游戏自己的代码也是直接写字符串字面量，所以这里同样用字面量，避免 null 进比较。
    /// </summary>
    internal static class BadgeDecider
    {
        /// <summary>「可使用放大镜进行检查」的原生标签。</summary>
        internal const string TagInspectable = "INSPECTABLE_TAG";

        /// <summary>鉴定公会报价单的原生标签。</summary>
        internal const string TagAppraisal = "APPRAISAL_ITEM";

        internal const string CatIngot = "CATEGORY_INGOT_PURITY";
        internal const string CatWater = "CATEGORY_WATER_PURITY";
        internal const string CatChemical = "CATEGORY_CHEMICAL_PURITY";
        internal const string CatEquipment = "CATEGORY_EQUIPMENT_CONDITION";
        internal const string CatCigarette = "CATEGORY_GENUINE_CIGARETTE";
        internal const string CatStamp = "CATEGORY_GENUINE_STAMP";
        internal const string CatInjector = "CATEGORY_GENUINE_INJECTOR";
        internal const string CatFreshness = "CATEGORY_FRESHNESS";
        internal const string CatReplica = "CATEGORY_REPLICA";
        internal const string CatWine = "CATEGORY_WINE_QUALITY";

        /// <summary>这个物品在游戏眼里「需不需要鉴定」。只看原生标签，不看物品 id、不看分类白名单。</summary>
        internal static bool NeedsAppraisal(GameItem item)
        {
            if (item == null)
            {
                return false;
            }

            return item.IsTag(TagInspectable) || item.IsTag(TagAppraisal);
        }

        internal static BadgeKind Decide(GameItem item)
        {
            if (!NeedsAppraisal(item))
            {
                return BadgeKind.None;
            }

            List<ItemFeature> features = item.itemFeatures;
            bool relevant = false;
            bool unknown = false;
            bool worse = false;

            if (features != null)
            {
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
            }

            // 游戏标了「待鉴定」，但我们手里没有可核验的特征（肋排/等离子匣/机械手/宝石这类
            // 真假信息存在标签里，不走 ItemFeature）——如实画问号，不冒充绿勾。
            if (!relevant)
            {
                return BadgeKind.Unknown;
            }

            if (unknown)
            {
                return BadgeKind.Unknown;
            }

            return worse ? BadgeKind.Fake : BadgeKind.Genuine;
        }

        /// <summary>批量购买提示用：这批东西里还有没有没核验的。</summary>
        internal static bool HasUnidentified(List<GameItem> items)
        {
            if (items == null)
            {
                return false;
            }

            for (int i = 0; i < items.Count; i++)
            {
                if (Decide(items[i]) == BadgeKind.Unknown)
                {
                    return true;
                }
            }

            return false;
        }

        // ---------------------------------------------------------------
        // 只认「鉴定类」特征分类，避免把折扣、零售加价等临时特征算进来；
        // 也不再收外观/破损类（开封、锈蚀、凹陷、二手、寒酸、过期）——
        // 那些是肉眼可见的成色，不是「鉴定」，而且正是箱子被误标的原因。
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
                || cate == CatReplica
                || cate == CatWine;
        }

        internal static bool IsCategoryOn(ItemFeature f)
        {
            string cate = f.category;

            if (cate == CatIngot)
            {
                return ModEntry.ShowIngot.Value;
            }

            if (cate == CatWater)
            {
                return ModEntry.ShowWater.Value;
            }

            if (cate == CatChemical)
            {
                return ModEntry.ShowChemical.Value;
            }

            if (cate == CatEquipment)
            {
                return ModEntry.ShowGun.Value;
            }

            return ModEntry.ShowMisc.Value;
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
