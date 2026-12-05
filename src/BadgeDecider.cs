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
    /// isFeatureExposed 定「是否已知」，fakeCondition 与 realCondition 的价值修正定「真伪」，不自己猜。
    /// 注意 initiallyShown 只表示 tooltip 是否先展示标称值，不能当「已鉴定」用。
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

            // 枪械/装备没有原版真伪数据，也不该走枪械赝品清单；
            // 统一交给 GunCompat 门控，原版枪只保留通用成色百分比。
            if (GunCompat.IsGunLike(item))
            {
                return false;
            }

            return item.IsTag(TagInspectable) || item.IsTag(TagAppraisal);
        }

        internal static BadgeKind Decide(GameItem item)
        {
            return Decide(item, false);
        }

        /// <summary>
        /// revealTruth=true 时忽略「未揭穿」门槛，直接按 fake/real 比较给 ✓ / ✗。
        /// 只在 ItemDetails 开了真伪直显、且物品属于玩家上下文时由渲染层传入。
        /// </summary>
        internal static BadgeKind Decide(GameItem item, bool revealTruth)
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
                    if (f == null || f.isDisabled || !IsRelevant(f))
                    {
                        continue;
                    }

                    relevant = true;

                    // 只有 isFeatureExposed 才代表「玩家已经核验过」。
                    // initiallyShown 是工具提示里「先给你看标称值」的开关，不是已知真伪；
                    // 旧逻辑把 !IsInitiallyShown 也当成未知，导致商人/未检物品直接按标称值
                    // 出 ✓ / ✗，未鉴定门控失效。
                    if (!revealTruth && !f.IsExposed())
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
                || cate == CatCigarette
                || cate == CatStamp
                || cate == CatInjector
                || cate == CatFreshness
                || cate == CatReplica
                || cate == CatWine;
            // 成色 CATEGORY_EQUIPMENT_CONDITION 是肉眼可见的同档磨损，不是诈骗对装；
            // 不进 ? / ✓ / ✗ 判定，只走价格增幅通道。
        }

        /// <summary>
        /// 真实档比标称档差 → 赝品/次品。直接调原生 ItemFeature.IsRealFeatureCheaper()，
        /// 条件特征比 fake/real，非条件特征比 preExpose/valueModifier，方向与游戏完全一致。
        /// </summary>
        internal static bool IsWorseThanAdvertised(ItemFeature f)
        {
            return f.IsRealFeatureCheaper();
        }
    }
}
