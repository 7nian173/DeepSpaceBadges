using System;
using HarmonyLib;

namespace DeepSpaceBadges
{
    /// <summary>
    /// MOD 入口。游戏内置加载器会发现本程序集里唯一实现 IMod 的类型，
    /// 先用 Activator 造实例，再 PatchAll(整个程序集)，最后调 Init / OnEnable。
    /// 所以这里不需要自己建 Harmony 实例，只需要给每个补丁类打 [HarmonyPatch]。
    /// </summary>
    public sealed class ModEntry : IMod
    {
        public const string ModId = "DeepSpaceBadges";

        internal static ModManifest Manifest;
        internal static ModLog Logger;
        internal static bool Enabled;

        // ---- 配置项（自动进游戏「模组 → 齿轮设置」）----
        internal static ConfigEntry<bool> BulkWarn;
        internal static ConfigEntry<string> Corner;
        internal static ConfigEntry<bool> ShowIngot;
        internal static ConfigEntry<bool> ShowWater;
        internal static ConfigEntry<bool> ShowChemical;
        internal static ConfigEntry<bool> ShowGun;
        internal static ConfigEntry<bool> ShowMisc;

        /// <summary>角标位置选项。存的就是这四个字，换语言也不影响已保存的值。</summary>
        internal static readonly string[] CornerChoices = new string[] { "左上", "右上", "左下", "右下" };

        public void Init(ModManifest manifest)
        {
            Manifest = manifest;
            Logger = new ModLog(manifest);

            try
            {
                ModConfig cfg = ModConfig.For(ModId);

                BulkWarn = cfg.Define("bulk_warn", true, "提示",
                    delegate { return Text("cfg.bulk_warn", "批量购买时提示未鉴定物品"); },
                    delegate { return Text("cfg.bulk_warn.tip", "点「全部买下」时，如果报价里有未鉴定物品，弹出游戏原生确认框。"); },
                    false);

                Corner = cfg.Define("badge_corner", "右下", "角标",
                    delegate { return Text("cfg.corner", "角标位置"); },
                    CornerChoices,
                    delegate { return Text("cfg.corner.tip", "角标贴在物品格子的哪个角。和其它 MOD 撞位置时换一个。"); },
                    false);

                ShowIngot = DefineCategory(cfg, "show_ingot", "金属锭纯度");
                ShowWater = DefineCategory(cfg, "show_water", "水纯度");
                ShowChemical = DefineCategory(cfg, "show_chem", "化学品纯度");
                ShowGun = DefineCategory(cfg, "show_gun", "枪械成色");
                ShowMisc = DefineCategory(cfg, "show_misc", "其它（烟/酒/邮票/注射器/食品/锈蚀凹陷开封过期）");
            }
            catch (Exception e)
            {
                if (Logger != null)
                {
                    Logger.Error("config setup failed: " + e);
                }
            }

            BadgeSprites.Init();
            BadgeHost.Install();

            // 开档 / 醒来 / 夜间结算后全量重算（事件是 ModHook 的公开静态 event）。
            ModHook.OnGameLoadedLate += BadgeHost.RequestRefreshAll;
            ModHook.OnWakingUpLate += BadgeHost.RequestRefreshAll;
            ModHook.OnHandlingNightlyServicesLate += BadgeHost.RequestRefreshAll;

            Enabled = true;
            BadgeHost.RequestRefreshAll();

            if (Logger != null)
            {
                Logger.Log(ModId + " v" + manifest.ModVersion + " loaded.");
            }
        }

        public void OnEnable()
        {
            Enabled = true;
            BadgeHost.RequestRefreshAll();
        }

        public void OnDisable()
        {
            Enabled = false;
            ModHook.OnGameLoadedLate -= BadgeHost.RequestRefreshAll;
            ModHook.OnWakingUpLate -= BadgeHost.RequestRefreshAll;
            ModHook.OnHandlingNightlyServicesLate -= BadgeHost.RequestRefreshAll;
            BadgeHost.Shutdown();
        }

        // ---------------------------------------------------------------
        private static ConfigEntry<bool> DefineCategory(ModConfig cfg, string key, string label)
        {
            string labelText = label;
            string keyText = key;
            return cfg.Define(keyText, true, "显示分类",
                delegate { return Text("cfg." + keyText, labelText); },
                delegate { return Text("cfg." + keyText + ".tip", "关掉后这一类物品不再画角标。"); },
                false);
        }

        /// <summary>取本地化文本；键缺失时用调用方给的兜底中文。</summary>
        internal static string Text(string key, string fallback)
        {
            try
            {
                string s = ModHelper.GetLocalized(ModId, key, null);
                if (s != null && s != key)
                {
                    return s;
                }
            }
            catch (Exception)
            {
                // 本地化系统未就绪时不要连带影响配置面板
            }

            return fallback;
        }

        // ---------------------------------------------------------------
        internal static bool IngotOn
        {
            get { return Enabled && (ShowIngot == null || ShowIngot.Value); }
        }

        internal static bool WaterOn
        {
            get { return Enabled && (ShowWater == null || ShowWater.Value); }
        }

        internal static bool ChemicalOn
        {
            get { return Enabled && (ShowChemical == null || ShowChemical.Value); }
        }

        internal static bool GunOn
        {
            get { return Enabled && (ShowGun == null || ShowGun.Value); }
        }

        internal static bool MiscOn
        {
            get { return Enabled && (ShowMisc == null || ShowMisc.Value); }
        }

        internal static bool BulkWarnOn
        {
            get { return Enabled && (BulkWarn == null || BulkWarn.Value); }
        }

        internal static BadgeCorner CurrentCorner
        {
            get
            {
                string v = CornerValue;
                if (v == "左上") return BadgeCorner.TopLeft;
                if (v == "右上") return BadgeCorner.TopRight;
                if (v == "左下") return BadgeCorner.BottomLeft;
                return BadgeCorner.BottomRight;
            }
        }

        /// <summary>原始配置值，BadgeHost 用它感知「位置改了」并触发重画。</summary>
        internal static string CornerValue
        {
            get { return Corner == null ? "右下" : Corner.Value; }
        }
    }

    internal enum BadgeCorner
    {
        TopLeft,
        TopRight,
        BottomLeft,
        BottomRight
    }
}
