using System;
using UnityEngine;
using UnityEngine.UI;

namespace DeepSpaceBadges
{
    /// <summary>
    /// 两类显示都画在 GameItemElement 上：
    /// 1) 未鉴定提醒（? / ✓ / ✗）——位置可配；
    /// 2) 快捷显示（品相合计 % / 荧光莓品质分 / MOD 物品基础价）——独立位置，可与 ? 共存。
    /// 真层挂 middle、幽灵层挂 fakeMiddle，两套都画，否则拖拽/取件预览时角标会消失。
    /// </summary>
    internal static class BadgeRenderer
    {
        private static readonly Color32 QuickGood = new Color32(76, 217, 100, 255);   // 绿
        private static readonly Color32 QuickBad = new Color32(232, 69, 60, 255);     // 红
        private static readonly Color32 QuickZero = new Color32(245, 197, 24, 255);   // 黄
        private static readonly Color32 PriceTint = new Color32(235, 235, 235, 255);  // 白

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

            BadgeKind kind = BadgeKind.None;
            string quickText = null;
            string quickSup = null;
            Color32 quickColor = PriceTint;

            if (ModEntry.Enabled && !ModCompat.Blacklisted(el))
            {
                // 归属只在需要时算：待鉴定物品（真伪直显）或品质数值。
                bool mine = false;
                bool mineKnown = false;
                bool reveal = false;

                if (ModEntry.DetailTruthDirectOn && BadgeDecider.NeedsAppraisal(el) && ModCompat.ItemDetailsTruthOn())
                {
                    mine = ModCompat.IsPlayerContext(el);
                    mineKnown = true;
                    reveal = mine;
                }

                kind = ModEntry.UnknownOn ? BadgeDecider.Decide(el, reveal) : BadgeKind.None;

                int percent = 0;
                bool hasPrice = ModEntry.QuickOn && QuickBadge.TryPrice(el, out percent);

                int value = 0;
                int count = 0;
                bool hasQuality = ModEntry.ShowBerryOn && QualityBadge.TryGet(el, out value, out count);

                if (hasQuality && !QualityBadge.IsFixture(el))
                {
                    if (!mineKnown)
                    {
                        mine = ModCompat.IsPlayerContext(el);
                        mineKnown = true;
                    }

                    if (!mine)
                    {
                        hasQuality = false;
                        if (ModEntry.BerryShopUnknownOn && kind == BadgeKind.None)
                        {
                            kind = BadgeKind.Unknown;
                        }
                    }
                }

                // 品质（酿酒评分 / 荧光莓 / 酵母）优先：用户口径是「显示 +N 的数值，不显示价格」。
                // 没有品质时才走价格增幅；价格引擎只在非 0 时返回，0% 不画。
                if (hasQuality)
                {
                    quickText = QualityBadge.Format(value);
                    quickColor = BerryTint(value);
                    if (count > 0)
                    {
                        quickSup = "×" + count;
                    }
                }
                else if (hasPrice)
                {
                    quickText = QuickBadge.Format(percent);
                    quickColor = percent > 0 ? QuickGood : (percent < 0 ? QuickBad : QuickZero);
                }
            }

            Draw(el, st, false, kind, quickText, quickSup, quickColor);
            Draw(el, st, true, kind, quickText, quickSup, quickColor);
        }

        private static void Draw(GameItemElement el, BadgeState st, bool fake, BadgeKind kind, string quickText, string quickSup, Color32 quickColor)
        {
            TreeNodeRender parent = fake ? el.fakeMiddle : el.middle;

            if (parent == null || parent.rectTransform == null)
            {
                HideLayer(st, fake);
                return;
            }

            if (fake)
            {
                if (!FakeVisible(el))
                {
                    HideLayer(st, fake);
                    return;
                }
            }
            else if (!RealVisible(el))
            {
                HideLayer(st, fake);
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
            if (img != null)
            {
                if (kind == BadgeKind.None)
                {
                    img.enabled = false;
                }
                else
                {
                    float x;
                    float y;
                    CornerXY(corner, w, h, px, px, out x, out y);

                    RectTransform rt = img.rectTransform;
                    rt.anchorMin = new Vector2(0f, 1f);
                    rt.anchorMax = new Vector2(0f, 1f);
                    rt.pivot = new Vector2(0f, 1f);
                    rt.sizeDelta = new Vector2(px, px);
                    rt.anchoredPosition = new Vector2(x, y);
                    rt.localEulerAngles = new Vector3(0f, 0f, -parentZ);
                    rt.localScale = new Vector3(parentFlipped ? -1f : 1f, 1f, 1f);

                    img.sprite = BadgeSprites.For(kind);
                    img.color = BadgeSprites.Tint(kind);
                    img.raycastTarget = false;
                    img.preserveAspect = true;
                    img.enabled = true;
                }
            }

            // ---- 快捷显示 ----
            Image q = EnsureNode(el, st, fake, true, prt);
            Image sup = EnsureSupNode(el, st, fake, prt);

            if (q != null)
            {
                if (quickText == null)
                {
                    q.enabled = false;
                    if (sup != null)
                    {
                        sup.enabled = false;
                    }
                }
                else
                {
                    int texW = BadgeSprites.TextPixelWidth(quickText);
                    int texH = BadgeSprites.TextPixelHeight;
                    int supW = quickSup != null ? BadgeSprites.TextPixelWidth(quickSup) : 0;
                    // ×N 是紧跟主字右侧的小号乘式，不是右上角上标：约 60% 字号、底边对齐。
                    float supRatio = 0.6f;
                    float gapPx = 1f;
                    float totalW = texW + (quickSup != null ? gapPx + supW * supRatio : 0f);

                    BadgeCorner qCorner = ModEntry.CurrentQuickCorner;
                    bool conflict = kind != BadgeKind.None && qCorner == corner;
                    if (conflict)
                    {
                        qCorner = OppositeSide(qCorner);
                    }

                    float scale = (float)px / texH;
                    float maxW = conflict ? (w - px - 3f) : (w - 2f);
                    if (maxW < 4f)
                    {
                        maxW = w - 2f;
                    }

                    if (totalW * scale > maxW)
                    {
                        scale = maxW / totalW;
                    }

                    float qh = texH * scale;
                    float qw = texW * scale;
                    float sw = supW * supRatio * scale;
                    float sh = texH * supRatio * scale;
                    float totalPx = qw + (quickSup != null ? gapPx * scale + sw : 0f);

                    if (qh < 4f || qw <= 0f)
                    {
                        q.enabled = false;
                        if (sup != null)
                        {
                            sup.enabled = false;
                        }
                    }
                    else
                    {
                        float x;
                        float y;
                        CornerXY(qCorner, w, h, totalPx, qh, out x, out y);

                        RectTransform rt = q.rectTransform;
                        rt.anchorMin = new Vector2(0f, 1f);
                        rt.anchorMax = new Vector2(0f, 1f);
                        rt.pivot = new Vector2(0f, 1f);
                        rt.sizeDelta = new Vector2(qw, qh);
                        rt.anchoredPosition = new Vector2(x, y);
                        rt.localEulerAngles = new Vector3(0f, 0f, -parentZ);
                        rt.localScale = new Vector3(parentFlipped ? -1f : 1f, 1f, 1f);

                        q.sprite = BadgeSprites.Text(quickText);
                        q.color = quickColor;
                        q.raycastTarget = false;
                        q.preserveAspect = false;
                        q.enabled = true;

                        if (sup != null)
                        {
                            if (quickSup == null)
                            {
                                sup.enabled = false;
                            }
                            else
                            {
                                RectTransform srt = sup.rectTransform;
                                srt.anchorMin = new Vector2(0f, 1f);
                                srt.anchorMax = new Vector2(0f, 1f);
                                srt.pivot = new Vector2(0f, 1f);
                                srt.sizeDelta = new Vector2(sw, sh);
                                // 主字底边 = y - qh；小字顶边 = 底边 + sh，因此 y + sh - qh。
                                srt.anchoredPosition = new Vector2(x + qw + gapPx * scale, y + sh - qh);
                                srt.localEulerAngles = new Vector3(0f, 0f, -parentZ);
                                srt.localScale = new Vector3(parentFlipped ? -1f : 1f, 1f, 1f);

                                sup.sprite = BadgeSprites.Text(quickSup);
                                sup.color = quickColor;
                                sup.raycastTarget = false;
                                sup.preserveAspect = false;
                                sup.enabled = true;
                            }
                        }
                    }
                }
            }
        }

        private static void CornerXY(BadgeCorner corner, float w, float h, float iw, float ih, out float x, out float y)
        {
            x = 1f;
            y = -1f;

            switch (corner)
            {
                case BadgeCorner.TopRight:
                    x = w - iw - 1f;
                    break;
                case BadgeCorner.BottomLeft:
                    y = -(h - ih - 1f);
                    break;
                case BadgeCorner.BottomRight:
                    x = w - iw - 1f;
                    y = -(h - ih - 1f);
                    break;
            }
        }

        private static BadgeCorner OppositeSide(BadgeCorner corner)
        {
            if (corner == BadgeCorner.TopLeft) return BadgeCorner.TopRight;
            if (corner == BadgeCorner.TopRight) return BadgeCorner.TopLeft;
            if (corner == BadgeCorner.BottomLeft) return BadgeCorner.BottomRight;
            return BadgeCorner.BottomLeft;
        }

        private static Color32 BerryTint(int score)
        {
            if (score > 0)
            {
                return QuickGood;
            }

            if (score == 0)
            {
                return QuickZero;
            }

            return QuickBad;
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

        private static Image EnsureSupNode(GameItemElement el, BadgeState st, bool fake, RectTransform parent)
        {
            Image img = fake ? st.FakeSupImg : st.RealSupImg;
            if (img != null)
            {
                return img;
            }

            string name = fake ? "DSB_GhostSup" : "DSB_Sup";
            GameObject go = new GameObject(name);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.SetAsLastSibling();

            img = go.AddComponent<Image>();
            img.raycastTarget = false;
            img.preserveAspect = false;

            if (fake)
            {
                st.FakeSupGo = go;
                st.FakeSupImg = img;
            }
            else
            {
                st.RealSupGo = go;
                st.RealSupImg = img;
            }

            return img;
        }

        private static void HideLayer(BadgeState st, bool fake)
        {
            Image img = fake ? st.FakeImg : st.RealImg;
            Image quick = fake ? st.FakeQuickImg : st.RealQuickImg;
            Image sup = fake ? st.FakeSupImg : st.RealSupImg;

            if (img != null && img.enabled)
            {
                img.enabled = false;
            }

            if (quick != null && quick.enabled)
            {
                quick.enabled = false;
            }

            if (sup != null && sup.enabled)
            {
                sup.enabled = false;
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
