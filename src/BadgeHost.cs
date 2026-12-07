using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace DeepSpaceBadges
{
    internal sealed class BadgeState
    {
        internal readonly Image[] Nodes = new Image[6];
    }
    internal sealed class BadgeHost : MonoBehaviour
    {
        private const int PerFrame = 40;
        private const int ConfigPoll = 16;
        private static BadgeHost instance;
        private static readonly Dictionary<GameItemElement, BadgeState> States = new Dictionary<GameItemElement, BadgeState>();
        private static readonly List<GameItemElement> Order = new List<GameItemElement>();
        private static bool dirty;
        private static int cursor;
        private static int reportedErrors;
        private static string cfgCorner, cfgQuick, cfgExtra; private static int cfgPx;
        private static bool cfgUnknown, cfgQuickOn, cfgBerry, cfgBerryShop, cfgHideContainers, cfgHideMachines, cfgDetailTruth, cfgCompat;
        internal static void Install()
        {
            if (instance != null) return;
            GameObject go = new GameObject("DeepSpaceBadges.Host");
            UnityEngine.Object.DontDestroyOnLoad(go);
            instance = go.AddComponent<BadgeHost>();
        }
        internal static void RequestRefreshAll()
        {
            dirty = true;
            cursor = 0;
        }
        internal static void Refresh(GameItem item, ItemFeature f) { try { EmporiumEntry e = EmporiumEntry.Instance; GameItemElement el = f != null ? (e == null ? null : e.FindItemByUniqueID(f.parentItemUniqueId) as GameItemElement) : item as GameItemElement; if (el != null) el.ValidateSelect(true); } catch (Exception ex) { NoteError(ex); } }
        internal static BadgeState GetState(GameItemElement el)
        {
            BadgeState st;
            if (States.TryGetValue(el, out st)) return st;
            st = new BadgeState();
            States[el] = st;
            Order.Add(el);
            return st;
        }
        internal static void NoteError(Exception e)
        {
            reportedErrors++;
            if (ModEntry.Logger != null && reportedErrors <= 5) ModEntry.Logger.Warning("badge render error: " + e);
        }
        internal static void Hide(GameItemElement el) { BadgeState st; if (States.TryGetValue(el, out st)) for (int i = 0; i < 6; i++) { Image img = st.Nodes[i]; if (img != null) img.enabled = false; } }
        internal static void Shutdown()
        {
            dirty = false;
            cursor = 0;
            foreach (BadgeState st in States.Values)
            {
                for (int i = 0; i < st.Nodes.Length; i++)
                {
                    Image img = st.Nodes[i];
                    if (img != null) UnityEngine.Object.Destroy(img.gameObject);
                }
            }
            States.Clear();
            Order.Clear();
            BadgeSprites.ClearCache();
            if (instance != null)
            {
                UnityEngine.Object.Destroy(instance.gameObject);
                instance = null;
            }
            cfgCorner = cfgQuick = cfgExtra = null;
            cfgPx = 0;
        }
        private static bool ConfigChanged()
        {
            string corner = ModEntry.CornerValue;
            string quick = ModEntry.QuickCornerValue;
            string extra = ModEntry.BlacklistExtraValue;
            int px = ModEntry.BadgePxValue;
            bool unknown = ModEntry.UnknownOn, quickOn = ModEntry.QuickOn, berry = ModEntry.ShowBerryOn,
                 berryShop = ModEntry.BerryShopUnknownOn, hideContainers = ModEntry.HideContainersOn,
                 hideMachines = ModEntry.HideMachinesOn, detailTruth = ModEntry.DetailTruthDirectOn,
                 compat = ModEntry.CompatOn;
            if (corner == cfgCorner && quick == cfgQuick && extra == cfgExtra && px == cfgPx
                && unknown == cfgUnknown && quickOn == cfgQuickOn && berry == cfgBerry
                && berryShop == cfgBerryShop && hideContainers == cfgHideContainers
                && hideMachines == cfgHideMachines && detailTruth == cfgDetailTruth
                && compat == cfgCompat)
            {
                return false;
            }
            cfgCorner = corner; cfgQuick = quick; cfgExtra = extra; cfgPx = px;
            cfgUnknown = unknown; cfgQuickOn = quickOn; cfgBerry = berry; cfgBerryShop = berryShop;
            cfgHideContainers = hideContainers; cfgHideMachines = hideMachines;
            cfgDetailTruth = detailTruth; cfgCompat = compat;
            return true;
        }
        private void Update()
        {
            if (!dirty)
            {
                if ((Time.frameCount & (ConfigPoll - 1)) != 0 || !ConfigChanged()) return;
                dirty = true;
                cursor = 0;
            }
            int processed = 0;
            while (processed < PerFrame && cursor < Order.Count)
            {
                GameItemElement el = Order[cursor++];
                processed++;
                if (el == null || el.IsDestroyed()) continue;
                BadgeRenderer.SafeRender(el);
            }
            if (cursor >= Order.Count)
            {
                dirty = false;
                cursor = 0;
                Prune();
            }
        }
        private static void Prune()
        {
            for (int i = Order.Count - 1; i >= 0; i--)
            {
                GameItemElement el = Order[i];
                if (el == null || el.IsDestroyed())
                {
                    if (el != null) States.Remove(el);
                    Order.RemoveAt(i);
                }
            }
        }
    }
}
