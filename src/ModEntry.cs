using System;
using HarmonyLib;
namespace DeepSpaceBadges
{
    public sealed class ModEntry : IMod
    {
        public const string ModId = "DeepSpaceBadges";
        internal static ModManifest Manifest;
        internal static ModLog Logger;
        internal static bool Enabled;
        internal static ConfigEntry<bool> BulkWarn, ShowUnknown, ShowQuick, HideContainers, HideMachines,
            ShowBerry, BerryShopUnknown, DoubleClickInspect, RequireInspectTool, DetailTruthDirect, CompatMods;
        internal static ConfigEntry<string> Corner, QuickCorner, BlacklistExtra;
        internal static ConfigEntry<int> BadgePx;
        internal static readonly string[] CornerChoices = new string[] { "左上", "右上", "左下", "右下" };
        public void Init(ModManifest manifest)
        {
            Manifest = manifest;
            Logger = new ModLog(manifest);
            try
            {
                ModConfig cfg = ModConfig.For(ModId);
                BulkWarn = BoolCfg(cfg, "bulk_warn", true, "提示", "cfg.bulk_warn", "批量购买时提示未鉴定物品",
                    "cfg.bulk_warn.tip", "点「全部买下」时，如果报价里有未鉴定物品，弹出游戏原生确认框。");
                Corner = StrCfg(cfg, "badge_corner", "右下", "鉴定相关", "cfg.corner", "未鉴定角标位置",
                    "cfg.corner.tip", "未鉴定角标（? / ✓ / ✗）贴在物品格子的哪个角。快捷显示另有独立位置。", CornerChoices);
                QuickCorner = StrCfg(cfg, "quick_corner", "左下", "鉴定相关", "cfg.quick_corner", "快捷显示位置",
                    "cfg.quick_corner.tip", "价格增幅 / 品质数值贴在哪个角。与未鉴定角标同角时自动换到水平另一侧。", CornerChoices);
                BadgePx = cfg.Define("badge_px", 10, "鉴定相关",
                    delegate { return Text("cfg.badge_px", "角标像素大小"); }, 4, 24,
                    delegate
                    {
                        int px = BadgePxValue; int grid = GridPx();
                        float cells = grid > 0 ? (float)px / grid : 0f;
                        return Text("cfg.badge_px.tip", "角标（含快捷显示的百分比）的像素高度，越小越不挡物品。默认 10。")
                            + "\n当前 " + px + " px ≈ " + cells.ToString("0.00") + " 格";
                    }, false);
                ShowUnknown = BoolCfg(cfg, "show_unknown", true, "鉴定相关", "cfg.show_unknown", "显示未鉴定角标",
                    "cfg.show_unknown.tip", "只给游戏标了「待鉴定物品 / 可使用放大镜进行检查」的物品画 ? / ✓ / ✗。");
                ShowQuick = BoolCfg(cfg, "show_quick", true, "鉴定相关", "cfg.show_quick", "显示价格增幅",
                    "cfg.show_quick.tip", "只算物品自身的价格特征（成色/纯度/黑市溢价等），按原版分阶段算法换算成百分比；只有非 0 增幅才显示，0% 不画（鉴定与否由 ? / ✓ / ✗ 负责）。不显示绝对售价。");
                ShowBerry = BoolCfg(cfg, "show_berry", true, "鉴定相关", "cfg.show_berry", "显示品质数值",
                    "cfg.show_berry.tip", "荧光莓 / 酒 / 发酵类机器的品质值。主字如 +2，次数紧跟右侧小字 ×N（如 +1×1）。自己的（种出/自有容器）直接显示；商家货默认画 ?。");
                BerryShopUnknown = BoolCfg(cfg, "berry_shop_unknown", true, "鉴定相关", "cfg.berry_shop_unknown", "非自有品质仍画问号",
                    "cfg.berry_shop_unknown.tip", "商家卖的荧光莓/酒等未鉴定时仍画 ?，不泄露品质。关掉后非自有品质不画任何角标。");
                HideContainers = BoolCfg(cfg, "hide_containers", true, "过滤", "cfg.hide_containers", "容器不画角标",
                    "cfg.hide_containers.tip", "箱子/柜子/背包/保险柜这类容器不画未鉴定角标，也不画品相百分比（此前箱子的 −75% 就是这里误标）。");
                HideMachines = BoolCfg(cfg, "hide_machines", true, "过滤", "cfg.hide_machines", "机器不画角标",
                    "cfg.hide_machines.tip", "机器类物品不画未鉴定角标，也不画品相百分比。");
                BlacklistExtra = cfg.Define("blacklist_extra", "", "过滤",
                    delegate { return Text("cfg.blacklist_extra", "额外黑名单标签"); }, null,
                    delegate { return Text("cfg.blacklist_extra.tip", "逗号分隔的标签或物品类型，例如 STANDARD_MACHINE_TAG。留空即可；未知键会被忽略。"); }, false);
                DoubleClickInspect = BoolCfg(cfg, "double_click_inspect", true, "兼容", "cfg.double_click_inspect", "双击快速鉴定",
                    "cfg.double_click_inspect.tip", "对需要鉴定的物品双击，直接打开游戏原生鉴定页；面板开着时双击另一件可切换。");
                RequireInspectTool = BoolCfg(cfg, "require_inspect_tool", true, "兼容", "cfg.require_inspect_tool", "需要放大镜/机械手",
                    "cfg.require_inspect_tool.tip", "只有持有放大镜或仿生机械手时，双击才打开鉴定页。关掉则不限道具。");
                DetailTruthDirect = BoolCfg(cfg, "detail_truth_direct", true, "兼容", "cfg.detail_truth_direct", "ItemDetails 开真伪直显时跟着直显",
                    "cfg.detail_truth_direct.tip", "检测到 ItemDetails 且它开了「直接显示真伪」时，自己的物品跳过问号直接画 ✓ / ✗；商家物品仍画 ?。结论由本 MOD 自算。");
                CompatMods = cfg.Define("compat_mods", true, "兼容",
                    delegate { return Text("cfg.compat_mods", "启用已安装 MOD 适配"); },
                    delegate { return Text("cfg.compat_mods.tip", "自动识别枪械扩展（Gunsmith / Tarkov）、酿酒、ItemDetails；枪械附加逻辑整套跟随枪械扩展门控，未检测到就完全跳过。") + "\n" + ModCompat.Summary(); }, false);
            }
            catch (Exception e)
            {
                if (Logger != null) Logger.Error("config setup failed: " + e);
            }
            BadgeSprites.Init();
            BadgeHost.Install();
            ModHook.OnGameLoadedLate += OnGameLoaded;
            ModHook.OnWakingUpLate += BadgeHost.RequestRefreshAll;
            ModHook.OnHandlingNightlyServicesLate += BadgeHost.RequestRefreshAll;
            Enabled = true;
            BadgeHost.RequestRefreshAll();
            if (Logger != null)
                Logger.Log(ModId + " v" + manifest.ModVersion + " loaded. " + ModCompat.Summary() + " | " + GunCompat.GateSummary());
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
        private static ConfigEntry<bool> BoolCfg(ModConfig cfg, string key, bool def, string category,
            string titleKey, string title, string tipKey, string tip)
        {
            return cfg.Define(key, def, category,
                delegate { return Text(titleKey, title); },
                delegate { return Text(tipKey, tip); }, false);
        }
        private static ConfigEntry<string> StrCfg(ModConfig cfg, string key, string def, string category,
            string titleKey, string title, string tipKey, string tip, string[] choices)
        {
            return cfg.Define(key, def, category,
                delegate { return Text(titleKey, title); }, choices,
                delegate { return Text(tipKey, tip); }, false);
        }
        internal static string Text(string key, string fallback)
        {
            try
            {
                string s = ModHelper.GetLocalized(ModId, key, null);
                if (s != null && s != key) return s;
            }
            catch (Exception) { }
            return fallback;
        }
        internal static bool UnknownOn { get { return Enabled && (ShowUnknown == null || ShowUnknown.Value); } }
        internal static bool QuickOn { get { return Enabled && (ShowQuick == null || ShowQuick.Value); } }
        internal static bool BulkWarnOn { get { return Enabled && (BulkWarn == null || BulkWarn.Value); } }
        internal static bool ShowBerryOn { get { return Enabled && (ShowBerry == null || ShowBerry.Value); } }
        internal static bool BerryShopUnknownOn { get { return Enabled && (BerryShopUnknown == null || BerryShopUnknown.Value); } }
        internal static bool HideContainersOn { get { return Enabled && (HideContainers == null || HideContainers.Value); } }
        internal static bool HideMachinesOn { get { return Enabled && (HideMachines == null || HideMachines.Value); } }
        internal static bool DoubleClickOn { get { return Enabled && (DoubleClickInspect == null || DoubleClickInspect.Value); } }
        internal static bool RequireToolOn { get { return Enabled && (RequireInspectTool == null || RequireInspectTool.Value); } }
        internal static bool DetailTruthDirectOn { get { return Enabled && (DetailTruthDirect == null || DetailTruthDirect.Value); } }
        internal static bool CompatOn { get { return Enabled && (CompatMods == null || CompatMods.Value); } }
        internal static int BadgePxValue
        {
            get
            {
                if (BadgePx == null) return 10;
                int v = BadgePx.Value;
                return v < 4 ? 4 : v > 24 ? 24 : v;
            }
        }
        internal static BadgeCorner CurrentCorner { get { return ParseCorner(CornerValue, BadgeCorner.BottomRight); } }
        internal static BadgeCorner CurrentQuickCorner { get { return ParseCorner(QuickCornerValue, BadgeCorner.BottomLeft); } }
        internal static string CornerValue { get { return Corner == null ? "右下" : Corner.Value; } }
        internal static string QuickCornerValue { get { return QuickCorner == null ? "左下" : QuickCorner.Value; } }
        internal static string BlacklistExtraValue { get { return BlacklistExtra == null ? "" : BlacklistExtra.Value; } }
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
                if (ui != null && ui.gridSize > 0) return ui.gridSize;
            }
            catch (Exception) { }
            return 16;
        }
    }
    internal enum BadgeCorner { TopLeft, TopRight, BottomLeft, BottomRight }
}
