using System;
using System.Collections.Generic;
using System.Text;
namespace DeepSpaceBadges
{
    internal static class ModCompat
    {
        internal const string IdBrewing = "brewing_expansion";
        internal const string IdItemDetails = "item_details";
        internal const string TagMagnifier = "MAGNIFYING_GLASS";
        internal const string TagHand = "HAND_TAG";
        internal const string TagContainer = "CONTAINER_TAG";
        internal const string TagStandardMachine = "STANDARD_MACHINE_TAG";
        internal const string TagBrokenMachine = "BROKEN_MACHINE_TAG";
        internal const string TagBerry = "BERRY_TAG";
        internal const string TagBerryCondition = "BERRY_CONDITION_INT";
        private static bool? presentBrewing, presentItemDetails;
        private static readonly HashSet<int> PlayerProduced = new HashSet<int>();
        private static readonly List<GraphNodeStorage> Pending = new List<GraphNodeStorage>(16);
        private static readonly HashSet<GraphNodeStorage> Seen = new HashSet<GraphNodeStorage>();
        private static string[] extraKeys;
        private static string extraSource;
        private static ConfigEntry truthEntry;
        internal static void ResetCache()
        {
            presentBrewing = null;
            presentItemDetails = null;
            extraKeys = null;
            extraSource = null;
            truthEntry = null;
            GunCompat.ResetCache();
            PlayerProduced.Clear();
        }
        internal static void MarkPlayerProduced(GameItem item)
        {
            if (item == null) return;
            if (PlayerProduced.Count > 20000) PlayerProduced.Clear();
            PlayerProduced.Add(item.uniqueId);
        }
        internal static bool BrewingPresent { get { return IsPresent(ref presentBrewing, IdBrewing); } }
        internal static bool ItemDetailsPresent { get { return IsPresent(ref presentItemDetails, IdItemDetails); } }
        private static bool IsPresent(ref bool? cache, string id)
        {
            if (cache.HasValue) return cache.Value;
            bool value = false;
            try { value = ModHelper.IsModRunning(id); } catch (Exception) { }
            cache = value;
            return value;
        }
        internal static bool IsBrewingItem(GameItem item)
        {
            return item != null && item.identifier != null && item.identifier.StartsWith("be_", StringComparison.Ordinal);
        }
        internal static bool IsDarkroomOrStoreContainer(GameItem item)
        {
            return item != null && item.IsTag(TagContainer);
        }
        internal static bool IsPlayerContext(GameItem item)
        {
            if (item == null) return false;
            try
            {
                if (GeneralHelper.IsItemOwned(item)) return true;
                if (PlayerProduced.Contains(item.uniqueId)) return true;
                EmporiumEntry e = EmporiumEntry.Instance;
                if (e == null) return false;
                bool front; bool under = IsUnderAny(item, e.frontInvinvElement, e.backInvinvElement, e.invElement,
                    e.showcaseElement, e.docInvElement, e.hiddenElement, out front);                return under && !front;
            }
            catch (Exception) { return false; }
        }
        // 一次沿父链遍历，同时判断 front（客户货）与玩家容器；不 new 集合。
        private static bool IsUnderAny(GameItem item, GraphNodeStorage front, GraphNodeStorage back,
            GraphNodeStorage inv, GraphNodeStorage showcase, GraphNodeStorage doc, GraphNodeStorage hidden, out bool frontHit)
        {
            frontHit = false;
            if (item == null || item.parentInventory == null) return false;
            Pending.Clear();
            Seen.Clear();
            Pending.Add(item.parentInventory);
            bool own = false;
            int guard = 0;
            while (Pending.Count > 0 && guard < 512)
            {
                guard++;
                GraphNodeStorage node = Pending[Pending.Count - 1];
                Pending.RemoveAt(Pending.Count - 1);
                if (node == null || !Seen.Add(node)) continue;
                if (front != null && node == front) { frontHit = true; return false; }
                if ((back != null && node == back) || (inv != null && node == inv)
                    || (showcase != null && node == showcase) || (doc != null && node == doc)
                    || (hidden != null && node == hidden)) own = true;
                List<GraphNodeStorage> parents = node.parents;
                if (parents == null) continue;
                for (int i = 0; i < parents.Count; i++)
                    if (parents[i] != null) Pending.Add(parents[i]);
            }
            return own;
        }
        internal static bool Blacklisted(GameItem item)
        {
            if (item == null) return false;
            try
            {
                if (ModEntry.HideContainersOn && item.IsTag(TagContainer) && !HasInformativeFeature(item)) return true;
                if (ModEntry.HideMachinesOn
                    && (item.IsGameItemType("MACHINE") || item.IsTag(TagStandardMachine) || item.IsTag(TagBrokenMachine))
                    && !(BrewingPresent && IsBrewingItem(item)) && !HasInformativeFeature(item)) return true;
                string[] keys = ExtraKeys();
                for (int i = 0; i < keys.Length; i++)
                    if (item.IsTag(keys[i]) || item.IsGameItemType(keys[i])) return true;
            }
            catch (Exception) { return false; }
            return false;
        }
        private static string[] ExtraKeys()
        {
            string extra = ModEntry.BlacklistExtraValue;
            if (extra == extraSource && extraKeys != null) return extraKeys;
            extraSource = extra;
            if (string.IsNullOrEmpty(extra)) { extraKeys = new string[0]; return extraKeys; }
            string[] parts = extra.Split(',');
            int n = 0;
            for (int i = 0; i < parts.Length; i++)
            {
                string key = parts[i].Trim().ToUpperInvariant();
                if (key.Length > 0) parts[n++] = key;
            }
            string[] keys = new string[n];
            Array.Copy(parts, keys, n);
            extraKeys = keys;
            return keys;
        }
        private static bool HasInformativeFeature(GameItem item)
        {
            try
            {
                List<ItemFeature> features = item.itemFeatures;
                if (features == null) return false;
                for (int i = 0; i < features.Count; i++)
                {
                    ItemFeature f = features[i];
                    if (f == null || f.isDisabled || f.category == null) continue;
                    string c = f.category;
                    if (c == "CATEGORY_SHABBY" || c == "CATEGORY_SECOND_HAND" || c == "CATEGORY_RUSTED"
                        || c == "CATEGORY_EXPIRED" || c == "CATEGORY_DENTED" || c == "CATEGORY_OPEN_BOX"
                        || c == "CATEGORY_FREE" || c == "CATEGORY_MODULE_STUCK") continue;
                    return true;
                }
            }
            catch (Exception) { }
            return false;
        }
        internal static bool TryBerryScore(GameItem item, out int score)
        {
            score = 0;
            if (item == null || !item.IsTag(TagBerry)) return false;
            try
            {
                TagState state = item.GetTagReadonly(TagBerryCondition);
                if (state == null) return false;
                int condition = state.GetInt();
                if (condition == 2) score = 2;
                else if (condition == 1 || condition == 0) score = 1;
                else if (condition == -1) score = 0;
                else if (condition == -2) score = -1;
                else return false;
                return true;
            }
            catch (Exception) { return false; }
        }
        internal static bool HasInspectTool()
        {
            try
            {
                EmporiumEntry e = EmporiumEntry.Instance;
                if (e == null) return false;
                List<GameItem> items = e.GetAllItems();
                if (items == null) return false;
                for (int i = 0; i < items.Count; i++)
                {
                    GameItem item = items[i];
                    if (item != null && (item.IsTag(TagMagnifier) || item.IsTag(TagHand)) && IsPlayerContext(item)) return true;
                }
            }
            catch (Exception) { }
            return false;
        }
        internal static bool ItemDetailsTruthOn()
        {
            if (!ModEntry.CompatOn || !ItemDetailsPresent) return false;
            try
            {
                if (truthEntry == null)
                {
                    ModConfig cfg = ModConfig.Find(IdItemDetails);
                    if (cfg == null) return false;
                    truthEntry = cfg.Get("show_authenticity");
                    if (truthEntry == null) return false;
                }
                object boxed = truthEntry.BoxedValue;
                if (boxed is bool) return (bool)boxed;
                if (boxed is string)
                {
                    bool parsed;
                    string s = (string)boxed;
                    if (bool.TryParse(s, out parsed)) return parsed;
                    s = s.Trim().ToLowerInvariant();
                    return s == "on" || s == "true" || s == "always";
                }
            }
            catch (Exception) { }
            return false;
        }
        internal static string Summary()
        {
            try
            {
                List<LoadedMod> mods = ModLoader.Mods;
                if (mods == null) return "MOD 检测：加载器未就绪";
                StringBuilder sb = new StringBuilder();
                for (int i = 0; i < mods.Count; i++)
                {
                    LoadedMod mod = mods[i];
                    if (mod == null || mod.Manifest == null) continue;
                    string id = mod.Manifest.ID;
                    if (id != GunCompat.IdGunsmith && id != GunCompat.IdTarkov && id != IdBrewing && id != IdItemDetails) continue;
                    if (sb.Length > 0) sb.Append(" / ");
                    sb.Append(mod.Manifest.Name).Append(" v").Append(mod.Manifest.ModVersion)
                        .Append(mod.IsEnabled ? " 启用" : " 未启用");
                }
                return sb.Length == 0 ? "MOD 检测：未发现枪械扩展 / 酿酒 / ItemDetails" : "MOD 检测：" + sb.ToString();
            }
            catch (Exception) { return "MOD 检测：读取失败"; }
        }
    }
}
