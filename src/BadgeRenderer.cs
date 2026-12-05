using System;
using UnityEngine;
using UnityEngine.UI;

namespace DeepSpaceBadges
{
    /// <summary>
    /// 把三态画到 GameItemElement 上：真层挂 middle、幽灵层挂 fakeMiddle，
    /// 两套都画，否则拖拽/取件预览时角标会消失。
    /// </summary>
    internal static class BadgeRenderer
    {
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
            BadgeKind kind = ModEntry.Enabled ? BadgeDecider.Decide(el) : BadgeKind.None;

            Draw(el, st, false, kind);
            Draw(el, st, true, kind);
        }

        private static void Draw(GameItemElement el, BadgeState st, bool fake, BadgeKind kind)
        {
            TreeNodeRender parent = fake ? el.fakeMiddle : el.middle;
            if (kind == BadgeKind.None || parent == null || parent.rectTransform == null)
            {
                Hide(st, fake);
                return;
            }

            if (fake)
            {
                if (!FakeVisible(el))
                {
                    Hide(st, fake);
                    return;
                }
            }
            else if (!RealVisible(el))
            {
                Hide(st, fake);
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
            int px = Mathf.RoundToInt(side * 0.5f);
            if (px < 6)
            {
                px = 6;
            }

            if (px > 16)
            {
                px = 16;
            }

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

            Image img = EnsureNode(el, st, fake, prt);
            if (img == null)
            {
                return;
            }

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

        private static Image EnsureNode(GameItemElement el, BadgeState st, bool fake, RectTransform parent)
        {
            Image img = fake ? st.FakeImg : st.RealImg;
            if (img != null)
            {
                return img;
            }

            GameObject go = new GameObject(fake ? "DSB_GhostBadge" : "DSB_Badge");
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.SetAsLastSibling();

            img = go.AddComponent<Image>();
            img.raycastTarget = false;
            img.preserveAspect = true;

            if (fake)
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

        private static void Hide(BadgeState st, bool fake)
        {
            Image img = fake ? st.FakeImg : st.RealImg;
            if (img != null && img.enabled)
            {
                img.enabled = false;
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
