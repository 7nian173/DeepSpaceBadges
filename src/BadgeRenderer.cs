using System;
using UnityEngine;
using UnityEngine.UI;

namespace DeepSpaceBadges
{
    /// <summary>
    /// 两类显示都画在 GameItemElement 上：
    /// 1) 未鉴定提醒（? / ✓ / ✗）——挂在角上，位置可配；
    /// 2) 快捷显示（品相合计百分比，如 +25% / −75%）——挂在另一侧底角，可与 ? 共存。
    /// 真层挂 middle、幽灵层挂 fakeMiddle，两套都画，否则拖拽/取件预览时角标会消失。
    /// </summary>
    internal static class BadgeRenderer
    {
        private static readonly Color32 QuickGood = new Color32(76, 217, 100, 255);   // 绿
        private static readonly Color32 QuickBad = new Color32(232, 69, 60, 255);     // 红

        internal static void SafeRender(GameItemElement el)
        {
            try
            {
                Render(el);
            }
            catch (Exception e)
            {
                BadgeHost.NoteError(e);
            }
        }

        private static void Render(GameItemElement el)
        {
            if (el == null || el.IsDestroyed())
            {
                return;
            }

            BadgeState st = BadgeHost.GetState(el);

            BadgeKind kind = (ModEntry.Enabled && ModEntry.UnknownOn)
                ? BadgeDecider.Decide(el)
                : BadgeKind.None;

            int quickSum = 0;
            bool quick = ModEntry.Enabled && ModEntry.QuickOn && QuickBadge.TryEvaluate(el, out quickSum);
            string quickText = quick ? QuickBadge.Format(quickSum) : null;

            Draw(el, st, false, kind, quickText, quickSum);
            Draw(el, st, true, kind, quickText, quickSum);
        }

        private static void Draw(GameItemElement el, BadgeState st, bool fake, BadgeKind kind, string quickText, int quickSum)
        {
            TreeNodeRender parent = fake ? el.fakeMiddle : el.middle;
            bool any = kind != BadgeKind.None || quickText != null;

            if (!any || parent == null || parent.rectTransform == null)
            {
                Hide(st, fake, kind != BadgeKind.None, quickText != null);
                return;
            }

            if (fake)
            {
                if (!FakeVisible(el))
                {
                    Hide(st, fake, true, true);
                    return;
                }
            }
            else if (!RealVisible(el))
            {
                Hide(st, fake, true, true);
                return;
            }

            RectTransform prt = parent.rectTransform;
            float w = prt.rect.width;
            float h = prt.rect.height;

            if (w <= 0f || h <= 0f)
            {
                w = GridSize();
                h = w;
            }

            float side = Mathf.Min(w, h);
            int px = ModEntry.BadgePxValue;
            if (px > side - 2f)
            {
                px = Mathf.Max(4, Mathf.RoundToInt(side - 2f));
            }

            // 父链上的 rotator 会按 orientation 转 90°、flipped 时 x 轴镜像。
            // 直接读 rotator 的实际旋转/缩放来反向补偿，字形始终正着看。
            TreeNodeRender rotator = el.rotator;
            float parentZ = 0f;
            bool parentFlipped = false;
            if (rotator != null && rotator.rectTransform != null)
            {
                parentZ = rotator.rectTransform.localEulerAngles.z;
                parentFlipped = rotator.rectTransform.localScale.x < 0f;
            }

            BadgeCorner corner = ModEntry.CurrentCorner;

            // ---- 未鉴定提醒 ----
            Image img = EnsureNode(el, st, fake, false, prt);
            if (img != null && kind != BadgeKind.None)
            {
                RectTransform rt = img.rectTransform;
                rt.anchorMin = new Vector2(0f, 1f);
                rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 1f);
                rt.sizeDelta = new Vector2(px, px);

                float x = 0f;
                float y = 0f;
                switch (corner)
                {
                    case BadgeCorner.TopRight:
                        x = w - px - 1f;
                        break;
                    case BadgeCorner.BottomLeft:
                        y = -(h - px - 1f);
                        break;
                    case BadgeCorner.BottomRight:
                        x = w - px - 1f;
                        y = -(h - px - 1f);
                        break;
                }

                rt.anchoredPosition = new Vector2(x, y);
                rt.localEulerAngles = new Vector3(0f, 0f, -parentZ);
                rt.localScale = new Vector3(parentFlipped ? -1f : 1f, 1f, 1f);

                img.sprite = BadgeSprites.For(kind);
                img.color = BadgeSprites.Tint(kind);
                img.raycastTarget = false;
                img.preserveAspect = true;
                img.enabled = true;
            }
            else if (img != null)
            {
                img.enabled = false;
            }

            // ---- 快捷显示（品相合计）----
            Image q = EnsureNode(el, st, fake, true, prt);
            if (q != null && quickText != null)
            {
                int texW = BadgeSprites.TextPixelWidth(quickText);
                int texH = BadgeSprites.TextPixelHeight;

                float scale = (float)px / texH;
                float maxW = w - 2f;
                if (texW * scale > maxW)
                {
                    scale = maxW / texW;
                }

                float qh = texH * scale;
                float qw = texW * scale;

                if (qh < 4f || qw <= 0f)
                {
                    q.enabled = false;
                }
                else
                {
                    RectTransform rt = q.rectTransform;
                    rt.anchorMin = new Vector2(0f, 1f);
                    rt.anchorMax = new Vector2(0f, 1f);
                    rt.pivot = new Vector2(0f, 1f);
                    rt.sizeDelta = new Vector2(qw, qh);

                    // 未鉴定角标在左下时，快捷显示让到右下；其余情况统一在左下。
                    bool rightSide = corner == BadgeCorner.BottomLeft;
                    float x = rightSide ? (w - qw - 1f) : 1f;
                    rt.anchoredPosition = new Vector2(x, -(h - qh - 1f));

                    rt.localEulerAngles = new Vector3(0f, 0f, -parentZ);
                    rt.localScale = new Vector3(parentFlipped ? -1f : 1f, 1f, 1f);

                    q.sprite = BadgeSprites.Text(quickText);
                    q.color = quickSum > 0 ? QuickGood : QuickBad;
                    q.raycastTarget = false;
                    q.preserveAspect = false;
                    q.enabled = true;
                }
            }
            else if (q != null)
            {
                q.enabled = false;
            }
        }

        private static Image EnsureNode(GameItemElement el, BadgeState st, bool fake, bool quick, RectTransform parent)
        {
            Image img = quick
                ? (fake ? st.FakeQuickImg : st.RealQuickImg)
                : (fake ? st.FakeImg : st.RealImg);

            if (img != null)
            {
                return img;
            }

            string name = quick
                ? (fake ? "DSB_GhostQuick" : "DSB_Quick")
                : (fake ? "DSB_GhostBadge" : "DSB_Badge");

            GameObject go = new GameObject(name);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.SetAsLastSibling();

            img = go.AddComponent<Image>();
            img.raycastTarget = false;
            img.preserveAspect = false;

            if (quick)
            {
                if (fake)
                {
                    st.FakeQuickGo = go;
                    st.FakeQuickImg = img;
                }
                else
                {
                    st.RealQuickGo = go;
                    st.RealQuickImg = img;
                }
            }
            else if (fake)
            {
                st.FakeGo = go;
                st.FakeImg = img;
            }
            else
            {
                st.RealGo = go;
                st.RealImg = img;
            }

            return img;
        }

        private static void Hide(BadgeState st, bool fake, bool unknown, bool quick)
        {
            if (unknown)
            {
                Image img = fake ? st.FakeImg : st.RealImg;
                if (img != null && img.enabled)
                {
                    img.enabled = false;
                }
            }

            if (quick)
            {
                Image img = fake ? st.FakeQuickImg : st.RealQuickImg;
                if (img != null && img.enabled)
                {
                    img.enabled = false;
                }
            }
        }

        /// <summary>
        /// 背景被隐藏（如暗格/不可见物品）时角标一起隐藏，别把藏起来的东西标出来。
        /// 读的是 background 的 Image 开关（ToggleBackground 里 background.image.enabled = enabled，
        /// 与私有的 markHiddenWithBackground 同步）。只走公开成员，不碰反射。
        /// </summary>
        private static bool RealVisible(GameItemElement el)
        {
            try
            {
                return el.background != null
                    && el.background.image != null
                    && el.background.image.enabled;
            }
            catch (Exception)
            {
                return true;
            }
        }

        /// <summary>幽灵层是否正开着（游戏用 fakeBackground 的 Image 开关表示）。</summary>
        private static bool FakeVisible(GameItemElement el)
        {
            try
            {
                return el.fakeBackground != null
                    && el.fakeBackground.image != null
                    && el.fakeBackground.image.enabled;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static int GridSize()
        {
            UISettings ui = UISettings.current;
            if (ui == null || ui.gridSize <= 0)
            {
                return 16;
            }

            return ui.gridSize;
        }
    }
}
