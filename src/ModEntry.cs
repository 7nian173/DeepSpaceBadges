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
        internal static ConfigEntry<string> QuickCorner;
        internal static ConfigEntry<int> BadgePx;
        internal static ConfigEntry<bool> ShowUnknown;
        internal static ConfigEntry<bool> ShowQuick;
        internal static ConfigEntry<bool> HideContainers;
        internal static ConfigEntry<bool> HideMachines;
        internal static ConfigEntry<string> BlacklistExtra;
        internal static ConfigEntry<bool> ShowBerry;
        internal static ConfigEntry<bool> BerryShopUnknown;
        internal static ConfigEntry<bool> DoubleClickInspect;
        internal static ConfigEntry<bool> RequireInspectTool;
        internal static ConfigEntry<bool> DetailTruthDirect;
        internal static ConfigEntry<bool> ShowModPrice;
        internal static ConfigEntry<bool> CompatMods;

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

                Corner = cfg.Define("badge_corner", "右下", "鉴定相关",
                    delegate { return Text("cfg.corner", "未鉴定角标位置"); },
                    CornerChoices,
                    delegate { return Text("cfg.corner.tip", "未鉴定角标（? / ✓ / ✗）贴在物品格子的哪个角。快捷显示另有独立位置。"); },
                    false);

                QuickCorner = cfg.Define("quick_corner", "左下", "鉴定相关",
                    delegate { return Text("cfg.quick_corner", "快捷显示位置"); },
                    CornerChoices,
                    delegate { return Text("cfg.quick_corner.tip", "品相百分比 / 荧光莓品质 / MOD 物品价格贴在哪个角。与未鉴定角标同角时自动换到水平另一侧。"); },
                    false);

                BadgePx = cfg.Define("badge_px", 10, "鉴定相关",
                    delegate { return Text("cfg.badge_px", "角标像素大小"); },
                    4,
                    24,
                    delegate
                    {
                        int px = BadgePxValue;
                        int grid = GridPx();
                        float cells = grid > 0 ? (float)px / grid : 0f;
                        return Text("cfg.badge_px.tip", "角标（含快捷显示的百分比）的像素高度，越小越不挡物品。默认 10。")
                            + "\n当前 " + px + " px ≈ " + cells.ToString("0.00") + " 格";
                    },
                    false);

                ShowUnknown = cfg.Define("show_unknown", true, "鉴定相关",
                    delegate { return Text("cfg.show_unknown", "显示未鉴定角标"); },
                    delegate { return Text("cfg.show_unknown.tip", "只给游戏标了「待鉴定物品 / 可使用放大镜进行检查」的物品画 ? / ✓ / ✗。"); },
                    false);

                ShowQuick = cfg.Define("show_quick", true, "鉴定相关",
                    delegate { return Text("cfg.show_quick", "显示品相合计"); },
                    delegate { return Text("cfg.show_quick.tip", "在物品角上显示品相合计百分比（各项品相相加，最低 −100%），水质/金属锭纯度要检测过才显示。"); },
                    false);

                ShowBerry = cfg.Define("show_berry", true, "鉴定相关",
                    delegate { return Text("cfg.show_berry", "显示荧光莓品质"); },
                    delegate { return Text("cfg.show_berry.tip", "荧光莓与工坊果实按品质显示 +2 / +1 / 0 / −1。自己的（种出/自有容器）直接显示；商家货默认画 ?。"); },
                    false);

                BerryShopUnknown = cfg.Define("berry_shop_unknown", true, "鉴定相关",
                    delegate { return Text("cfg.berry_shop_unknown", "非自有荧光莓仍画问号"); },
                    delegate { return Text("cfg.berry_shop_unknown.tip", "商家卖的荧光莓未鉴定时仍画 ?，不泄露品质。关掉后非自有荧光莓不画任何角标。"); },
                    false);

                HideContainers = cfg.Define("hide_containers", true, "过滤",
                    delegate { return Text("cfg.hide_containers", "容器不画角标"); },
                    delegate { return Text("cfg.hide_containers.tip", "箱子/柜子/背包/保险柜这类容器不画未鉴定角标，也不画品相百分比（此前箱子的 −75% 就是这里误标）。"); },
                    false);

                HideMachines = cfg.Define("hide_machines", true, "过滤",
                    delegate { return Text("cfg.hide_machines", "机器不画角标"); },
                    delegate { return Text("cfg.hide_machines.tip", "机器类物品不画未鉴定角标，也不画品相百分比。"); },
                    false);

                BlacklistExtra = cfg.Define("blacklist_extra", "", "过滤",
                    delegate { return Text("cfg.blacklist_extra", "额外黑名单标签"); },
                    null,
                    delegate { return Text("cfg.blacklist_extra.tip", "逗号分隔的标签或物品类型，例如 STANDARD_MACHINE_TAG。留空即可；未知键会被忽略。"); },
                    false);

                DoubleClickInspect = cfg.Define("double_click_inspect", true, "兼容",
                    delegate { return Text("cfg.double_click_inspect", "双击快速鉴定"); },
                    delegate { return Text("cfg.double_click_inspect.tip", "对需要鉴定的物品双击，直接打开游戏原生鉴定页；面板开着时双击另一件可切换。"); },
                    false);

                RequireInspectTool = cfg.Define("require_inspect_tool", true, "兼容",
                    delegate { return Text("cfg.require_inspect_tool", "需要放大镜/机械手"); },
                    delegate { return Text("cfg.require_inspect_tool.tip", "只有持有放大镜或仿生机械手时，双击才打开鉴定页。关掉则不限道具。"); },
                    false);

                DetailTruthDirect = cfg.Define("detail_truth_direct", true, "兼容",
                    delegate { return Text("cfg.detail_truth_direct", "ItemDetails 开真伪直显时跟着直显"); },
                    delegate { return Text("cfg.detail_truth_direct.tip", "检测到 ItemDetails 且它开了「直接显示真伪」时，自己的物品跳过问号直接画 ✓ / ✗；商家物品仍画 ?。结论由本 MOD 自算。"); },
                    false);

                ShowModPrice = cfg.Define("show_mod_price", true, "兼容",
                    delegate { return Text("cfg.show_mod_price", "MOD 物品显示基础价"); },
                    delegate { return Text("cfg.show_mod_price.tip", "Gunsmith 配件/弹药、酿酒非酒类等没有品相层的物品，改为在角上显示基础价数字（unitValue）。"); },
                    false);

                CompatMods = cfg.Define("compat_mods", true, "兼容",
                    delegate { return Text("cfg.compat_mods", "启用已安装 MOD 适配"); },
                    delegate { return Text("cfg.compat_mods.tip", "自动识别 Gunsmith / 酿酒 / ItemDetails，只在检测到时启用对应显示。") + "\n" + ModCompat.Summary(); },
                    false);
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
            ModHook.OnGameLoadedLate += OnGameLoaded;
            ModHook.OnWakingUpLate += BadgeHost.RequestRefreshAll;
            ModHook.OnHandlingNightlyServicesLate += BadgeHost.RequestRefreshAll;

            Enabled = true;
            BadgeHost.RequestRefreshAll();

            if (Logger != null)
            {
                Logger.Log(ModId + " v" + manifest.ModVersion + " loaded. " + ModCompat.Summary());
            }
        }

        public void OnEnable()
        {
            Enabled = true;
            ModCompat.ResetCache();
            BadgeHost.RequestRefreshAll();
        }

        public void OnDisable()
        {
            Enabled = false;
            ModHook.OnGameLoadedLate -= OnGameLoaded;
            ModHook.OnWakingUpLate -= BadgeHost.RequestRefreshAll;
            ModHook.OnHandlingNightlyServicesLate -= BadgeHost.RequestRefreshAll;
            BadgeHost.Shutdown();
        }

        private static void OnGameLoaded()
        {
            ModCompat.ResetCache();
            BadgeHost.RequestRefreshAll();
        }

        // ---------------------------------------------------------------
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
        internal static bool UnknownOn
        {
            get { return Enabled && (ShowUnknown == null || ShowUnknown.Value); }
        }

        internal static bool QuickOn
        {
            get { return Enabled && (ShowQuick == null || ShowQuick.Value); }
        }

        internal static bool BulkWarnOn
        {
            get { return Enabled && (BulkWarn == null || BulkWarn.Value); }
        }

        internal static bool ShowBerryOn
        {
            get { return Enabled && (ShowBerry == null || ShowBerry.Value); }
        }

        internal static bool BerryShopUnknownOn
        {
            get { return Enabled && (BerryShopUnknown == null || BerryShopUnknown.Value); }
        }

        internal static bool HideContainersOn
        {
            get { return Enabled && (HideContainers == null || HideContainers.Value); }
        }

        internal static bool HideMachinesOn
        {
            get { return Enabled && (HideMachines == null || HideMachines.Value); }
        }

        internal static bool DoubleClickOn
        {
            get { return Enabled && (DoubleClickInspect == null || DoubleClickInspect.Value); }
        }

        internal static bool RequireToolOn
        {
            get { return Enabled && (RequireInspectTool == null || RequireInspectTool.Value); }
        }

        internal static bool DetailTruthDirectOn
        {
            get { return Enabled && (DetailTruthDirect == null || DetailTruthDirect.Value); }
        }

        internal static bool ShowModPriceOn
        {
            get { return Enabled && (ShowModPrice == null || ShowModPrice.Value); }
        }

        internal static bool CompatOn
        {
            get { return Enabled && (CompatMods == null || CompatMods.Value); }
        }

        /// <summary>角标边长（像素），4..24。BadgeHost 每帧比对，改了立即重画。</summary>
        internal static int BadgePxValue
        {
            get
            {
                if (BadgePx == null)
                {
                    return 10;
                }

                int v = BadgePx.Value;
                if (v < 4)
                {
                    return 4;
                }

                if (v > 24)
                {
                    return 24;
                }

                return v;
            }
        }

        internal static BadgeCorner CurrentCorner
        {
            get { return ParseCorner(CornerValue, BadgeCorner.BottomRight); }
        }

        internal static BadgeCorner CurrentQuickCorner
        {
            get { return ParseCorner(QuickCornerValue, BadgeCorner.BottomLeft); }
        }

        /// <summary>原始配置值，BadgeHost 用它感知「位置改了」并触发重画。</summary>
        internal static string CornerValue
        {
            get { return Corner == null ? "右下" : Corner.Value; }
        }

        internal static string QuickCornerValue
        {
            get { return QuickCorner == null ? "左下" : QuickCorner.Value; }
        }

        internal static string BlacklistExtraValue
        {
            get { return BlacklistExtra == null ? "" : BlacklistExtra.Value; }
        }

        private static BadgeCorner ParseCorner(string v, BadgeCorner fallback)
        {
            if (v == "左上") return BadgeCorner.TopLeft;
            if (v == "右上") return BadgeCorner.TopRight;
            if (v == "左下") return BadgeCorner.BottomLeft;
            if (v == "右下") return BadgeCorner.BottomRight;
            return fallback;
        }

        private static int GridPx()
        {
            try
            {
                UISettings ui = UISettings.current;
                if (ui != null && ui.gridSize > 0)
                {
                    return ui.gridSize;
                }
            }
            catch (Exception)
            {
            }

            return 16;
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
