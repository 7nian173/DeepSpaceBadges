using System;
using UnityEngine;
using UnityEngine.UI;
namespace DeepSpaceBadges
{
    internal static class BadgeRenderer
    {
        private const int Main = 0, Quick = 1, Sup = 2;
        private static readonly Color32 Good = new Color32(76, 217, 100, 255), Bad = new Color32(232, 69, 60, 255);
        private static readonly Color32 Zero = new Color32(245, 197, 24, 255), PriceTint = new Color32(235, 235, 235, 255);
        internal static void SafeRender(GameItemElement el)
        {
            try { Render(el); }
            catch (Exception e) { BadgeHost.NoteError(e); }
        }
        private static void Render(GameItemElement el)
        {
            if (el == null || el.IsDestroyed()) return;
            if (!ModEntry.Enabled) { BadgeHost.Hide(el); return; }
            BadgeState st = BadgeHost.GetState(el);
            BadgeKind kind = BadgeKind.None;
            string quickText = null, quickSup = null;
            Color32 quickColor = PriceTint;
            if (ModEntry.Enabled && !ModCompat.Blacklisted(el))
            {
                bool needs = BadgeDecider.NeedsAppraisal(el);
                bool mine = false, mineKnown = false;
                if (ModEntry.DetailTruthDirectOn && needs && ModCompat.ItemDetailsTruthOn()) { mine = ModCompat.IsPlayerContext(el); mineKnown = true; }
                kind = ModEntry.UnknownOn ? BadgeDecider.Decide(el, mine, needs) : BadgeKind.None;
                int percent = 0;
                bool hasPrice = ModEntry.QuickOn && QuickBadge.TryPrice(el, out percent);
                int value = 0, count = 0;
                bool hasQuality = ModEntry.ShowBerryOn && QualityBadge.TryGet(el, out value, out count);
                if (hasQuality && !QualityBadge.IsFixture(el))
                {
                    if (!mineKnown) { mine = ModCompat.IsPlayerContext(el); mineKnown = true; }
                    if (!mine) { hasQuality = false; if (ModEntry.BerryShopUnknownOn && kind == BadgeKind.None) kind = BadgeKind.Unknown; }
                }
                if (hasQuality)
                {
                    quickText = QualityBadge.Format(value);
                    quickColor = BerryTint(value);
                    if (count > 0) quickSup = BadgeSprites.SupText(count);
                }
                else if (hasPrice) { quickText = QuickBadge.Format(percent); quickColor = percent > 0 ? Good : percent < 0 ? Bad : Zero; }
            }
            Draw(el, st, false, kind, quickText, quickSup, quickColor);
            Draw(el, st, true, kind, quickText, quickSup, quickColor);
        }
        private static void Draw(GameItemElement el, BadgeState st, bool fake, BadgeKind kind,
            string quickText, string quickSup, Color32 quickColor)
        {
            TreeNodeRender parent = fake ? el.fakeMiddle : el.middle;
            if (parent == null || parent.rectTransform == null || !Visible(el, fake)) { HideLayer(st, fake); return; }
            RectTransform prt = parent.rectTransform;
            float w = prt.rect.width, h = prt.rect.height;
            if (w <= 0f || h <= 0f) w = h = GridSize();
            float side = Mathf.Min(w, h);
            int px = ModEntry.BadgePxValue;
            if (px > side - 2f) px = Mathf.Max(4, Mathf.RoundToInt(side - 2f));
            TreeNodeRender rotator = el.rotator;
            float parentZ = 0f;
            bool flipped = false;
            if (rotator != null && rotator.rectTransform != null) { parentZ = rotator.rectTransform.localEulerAngles.z; flipped = rotator.rectTransform.localScale.x < 0f; }
            BadgeCorner corner = ModEntry.CurrentCorner;
            Image img = Ensure(el, st, fake, Main, prt);
            if (img != null)
            {
                if (kind == BadgeKind.None) img.enabled = false;
                else
                {
                    float x, y; CornerXY(corner, w, h, px, px, out x, out y);
                    Place(img.rectTransform, px, px, x, y, parentZ, flipped);
                    img.sprite = BadgeSprites.For(kind);
                    img.color = BadgeSprites.Tint(kind);
                    img.raycastTarget = false;
                    img.preserveAspect = true;
                    img.enabled = true;
                }
            }
            Image q = Ensure(el, st, fake, Quick, prt);
            Image sup = Ensure(el, st, fake, Sup, prt);
            if (q == null) return;
            if (quickText == null) { q.enabled = false; if (sup != null) sup.enabled = false; return; }
            int texW = BadgeSprites.TextPixelWidth(quickText);
            int texH = BadgeSprites.TextPixelHeight;
            int supW = quickSup != null ? BadgeSprites.TextPixelWidth(quickSup) : 0;
            float supRatio = 0.6f, gapPx = 1f;
            float totalW = texW + (quickSup != null ? gapPx + supW * supRatio : 0f);
            BadgeCorner qCorner = ModEntry.CurrentQuickCorner;
            bool conflict = kind != BadgeKind.None && qCorner == corner;
            if (conflict) qCorner = OppositeSide(qCorner);
            float scale = (float)px / texH;
            float maxW = conflict ? w - px - 3f : w - 2f;
            if (maxW < 4f) maxW = w - 2f;
            if (totalW * scale > maxW) scale = maxW / totalW;
            float qh = texH * scale, qw = texW * scale;
            float sw = supW * supRatio * scale, sh = texH * supRatio * scale;
            float totalPx = qw + (quickSup != null ? gapPx * scale + sw : 0f);
            if (qh < 4f || qw <= 0f) { q.enabled = false; if (sup != null) sup.enabled = false; return; }
            float qx, qy; CornerXY(qCorner, w, h, totalPx, qh, out qx, out qy);
            Place(q.rectTransform, qw, qh, qx, qy, parentZ, flipped);
            q.sprite = BadgeSprites.Text(quickText);
            q.color = quickColor;
            q.raycastTarget = false;
            q.preserveAspect = false;
            q.enabled = true;
            if (sup != null)
            {
                if (quickSup == null) sup.enabled = false;
                else
                {
                    Place(sup.rectTransform, sw, sh, qx + qw + gapPx * scale, qy + sh - qh, parentZ, flipped);
                    sup.sprite = BadgeSprites.Text(quickSup);
                    sup.color = quickColor;
                    sup.raycastTarget = false;
                    sup.preserveAspect = false;
                    sup.enabled = true;
                }
            }
        }
        private static void Place(RectTransform rt, float w, float h, float x, float y, float parentZ, bool flipped)
        {
            rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(0f, 1f); rt.pivot = new Vector2(0f, 1f);
            rt.sizeDelta = new Vector2(w, h); rt.anchoredPosition = new Vector2(x, y);
            rt.localEulerAngles = new Vector3(0f, 0f, -parentZ); rt.localScale = new Vector3(flipped ? -1f : 1f, 1f, 1f);
        }
        private static void CornerXY(BadgeCorner corner, float w, float h, float iw, float ih, out float x, out float y)
        {
            x = width(corner, w, iw);
            y = height(corner, h, ih);
        }
        private static float width(BadgeCorner c, float w, float iw) { return c == BadgeCorner.TopRight || c == BadgeCorner.BottomRight ? w - iw - 1f : 1f; }
        private static float height(BadgeCorner c, float h, float ih) { return c == BadgeCorner.BottomLeft || c == BadgeCorner.BottomRight ? -(h - ih - 1f) : -1f; }
        private static BadgeCorner OppositeSide(BadgeCorner c)
        {
            return c == BadgeCorner.TopLeft ? BadgeCorner.TopRight : c == BadgeCorner.TopRight ? BadgeCorner.TopLeft
                : c == BadgeCorner.BottomLeft ? BadgeCorner.BottomRight : BadgeCorner.BottomLeft;
        }
        private static Color32 BerryTint(int score) { return score > 0 ? Good : score == 0 ? Zero : Bad; }
        private static Image Ensure(GameItemElement el, BadgeState st, bool fake, int which, RectTransform parent)
        {
            int idx = (fake ? 3 : 0) + which;
            Image img = st.Nodes[idx];
            if (img != null) return img;
            string name = (fake ? "DSB_Ghost" : "DSB_") + (which == Main ? "Badge" : which == Quick ? "Quick" : "Sup");
            GameObject go = new GameObject(name);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false); rt.SetAsLastSibling();
            img = go.AddComponent<Image>();
            img.raycastTarget = false; img.preserveAspect = false; st.Nodes[idx] = img;
            return img;
        }
        private static void HideLayer(BadgeState st, bool fake)
        {
            int baseIdx = fake ? 3 : 0;
            for (int i = 0; i < 3; i++) { Image img = st.Nodes[baseIdx + i]; if (img != null && img.enabled) img.enabled = false; }
        }
        private static bool Visible(GameItemElement el, bool fake)
        {
            try { TreeNodeRender bg = fake ? el.fakeBackground : el.background; return bg != null && bg.image != null && bg.image.enabled; }
            catch (Exception) { return !fake; }
        }
        private static int GridSize()
        {
            UISettings ui = UISettings.current;
            return ui == null || ui.gridSize <= 0 ? 16 : ui.gridSize;
        }
    }
}
