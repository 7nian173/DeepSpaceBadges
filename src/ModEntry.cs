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
        internal static ConfigEntry<int> BadgePx;
        internal static ConfigEntry<bool> ShowUnknown;
        internal static ConfigEntry<bool> ShowQuick;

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
                    delegate { return Text("cfg.corner.tip", "未鉴定角标贴在物品格子的哪个角。其它 MOD 撞位置时换一个。"); },
                    false);

                BadgePx = cfg.Define("badge_px", 10, "角标",
                    delegate { return Text("cfg.badge_px", "角标像素大小"); },
                    4,
                    24,
                    delegate { return Text("cfg.badge_px.tip", "角标（含快捷显示的百分比）的像素高度，越小越不挡物品。默认 10。"); },
                    false);

                ShowUnknown = cfg.Define("show_unknown", true, "未鉴定提醒",
                    delegate { return Text("cfg.show_unknown", "显示未鉴定角标"); },
                    delegate { return Text("cfg.show_unknown.tip", "只给游戏标了「待鉴定物品 / 可使用放大镜进行检查」的物品画 ? / ✓ / ✗。"); },
                    false);

                ShowQuick = cfg.Define("show_quick", true, "快捷显示",
                    delegate { return Text("cfg.show_quick", "显示品相合计"); },
                    delegate { return Text("cfg.show_quick.tip", "在物品角上显示品相合计百分比（各项品相相加，最低 −100%），水质/金属锭纯度要检测过才显示。"); },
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
