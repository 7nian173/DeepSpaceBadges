using System;
using HarmonyLib;

namespace DeepSpaceBadges
{
    /// <summary>
    /// 枪械适配的唯一模块 + 唯一门控。
    ///
    /// 原版没有枪械「真伪辨别」数据：枪只带 CATEGORY_EQUIPMENT_CONDITION（成色），
    /// 不带 INSPECTABLE_TAG / APPRAISAL_ITEM，也没有可打开的「赝品检查」清单。
    /// 所以本 MOD 对原版枪只做一件事——通用价格通道里的成色百分比，不加 ✓/✗、不抢双击。
    ///
    /// 枪械扩展在跑时才启用这里：
    ///   gunsmith_expansion（3834619049）——新增 gsx_ 枪械；
    ///   gunmod_tarkov（3831650864）——改枪界面，双击枪由它接管。
    ///
    /// 门控只认「运行中」：一次 ModHelper.IsModRunning 查询、结果缓存，不重试、不报错。
    /// 关闭时双击/成色揭穿/枪械鉴定分支整块不执行；通用成色百分比不受影响。
    /// </summary>
    internal static class GunCompat
    {
        internal const string IdGunsmith = "gunsmith_expansion";
        internal const string IdTarkov = "gunmod_tarkov";

        private static bool? presentGunsmith;
        private static bool? presentTarkov;

        internal static void ResetCache()
        {
            presentGunsmith = null;
            presentTarkov = null;
        }

        internal static bool GunsmithPresent
        {
            get { return IsRunning(ref presentGunsmith, IdGunsmith); }
        }

        internal static bool TarkovPresent
        {
            get { return IsRunning(ref presentTarkov, IdTarkov); }
        }

        /// <summary>任一枪械扩展在跑。</summary>
        internal static bool AnyPresent
        {
            get { return GunsmithPresent || TarkovPresent; }
        }

        /// <summary>枪械扩展的整套附加逻辑是否启用（还受总兼容开关约束）。</summary>
        internal static bool Enabled
        {
            get { return ModEntry.CompatOn && AnyPresent; }
        }

        /// <summary>
        /// 是否能替玩家揭穿自有枪械成色。
        /// Tarkov 的双击是「打开改枪界面」，不能抢；因此只在 Gunsmith 单独在跑时做。
        /// </summary>
        internal static bool CanRevealOwnedGuns
        {
            get { return Enabled && GunsmithPresent && !TarkovPresent; }
        }

        /// <summary>
        /// 枪械/装备类：带成色特征，或 Gunsmith 的 gsx_ 物品。
        /// 这个判定不受门控影响，只用于「不要给枪画 ✓/✗」的排除。
        /// </summary>
        internal static bool IsGunLike(GameItem item)
        {
            if (item == null)
            {
                return false;
            }

            try
            {
                if (!string.IsNullOrEmpty(item.identifier)
                    && item.identifier.StartsWith("gsx_", StringComparison.Ordinal))
                {
                    return true;
                }

                return item.FindItemFeatureByCategory("CATEGORY_EQUIPMENT_CONDITION") != null;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>
        /// 双击拦截：只处理 Gunsmith 的自有 gsx_ 枪，且 Tarkov 没在跑。
        /// 返回 true = 本次双击已被消费；false = 交回原生/其它 MOD。
        /// </summary>
        internal static bool TryInterceptDoubleClick(GameItem item)
        {
            if (!CanRevealOwnedGuns || item == null)
            {
                return false;
            }

            if (!IsGunsmithItem(item) || !ModCompat.IsPlayerContext(item))
            {
                return false;
            }

            ItemFeature condition = FindCondition(item);
            if (condition == null || condition.isDisabled)
            {
                return false;
            }

            if (!condition.IsExposed())
            {
                try
                {
                    condition.ExposeFeature(false, condition.IsRealFeatureCheaper());
                    BadgeHost.RequestRefreshAll();
                }
                catch (Exception)
                {
                    try
                    {
                        condition.SetExposed(true);
                        BadgeHost.RequestRefreshAll();
                    }
                    catch (Exception)
                    {
                    }
                }
            }

            return true;
        }

        private static bool IsGunsmithItem(GameItem item)
        {
            return item != null
                && !string.IsNullOrEmpty(item.identifier)
                && item.identifier.StartsWith("gsx_", StringComparison.Ordinal);
        }

        private static ItemFeature FindCondition(GameItem item)
        {
            try
            {
                return item.FindItemFeatureByCategory("CATEGORY_EQUIPMENT_CONDITION");
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static bool IsRunning(ref bool? cache, string id)
        {
            if (cache.HasValue)
            {
                return cache.Value;
            }

            bool value = false;
            try
            {
                value = ModHelper.IsModRunning(id);
            }
            catch (Exception)
            {
                value = false;
            }

            cache = value;
            return value;
        }

        /// <summary>一行门控状态，供启动日志/配置页直接读，不重复刷屏。</summary>
        internal static string GateSummary()
        {
            if (!ModEntry.CompatOn)
            {
                return "GunCompat 关闭（总兼容开关关）";
            }

            string gunsmith = GunsmithPresent ? "在跑" : "未启用";
            string tarkov = TarkovPresent ? "在跑" : "未启用";

            if (!AnyPresent)
            {
                return "GunCompat 关闭（未检测到枪械扩展）";
            }

            if (TarkovPresent)
            {
                return "GunCompat 启用（Gunsmith " + gunsmith + " / Tarkov " + tarkov + "；双击枪交给 Tarkov）";
            }

            return "GunCompat 启用（Gunsmith " + gunsmith + " / Tarkov " + tarkov + "）";
        }
    }
}
