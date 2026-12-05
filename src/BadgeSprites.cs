using System.Collections.Generic;
using UnityEngine;

namespace DeepSpaceBadges
{
    /// <summary>
    /// 运行时画像素风字形（11×11 的三态符号 + 5×7 数字/符号字体），白色笔画 + 透明底，
    /// 用 Image.color 上色。不依赖任何贴图文件，MOD 文件夹里只有 dll + manifest + 本地化。
    /// </summary>
    internal static class BadgeSprites
    {
        private const int Size = 11;
        private const int FontW = 5;
        private const int FontH = 7;
        private const int FontGap = 1;

        private static Sprite question;
        private static Sprite check;
        private static Sprite cross;
        private static readonly Dictionary<string, Sprite> TextCache = new Dictionary<string, Sprite>();

        internal static void Init()
        {
            if (question != null)
            {
                return;
            }

            question = BuildQuestion();
            check = BuildCheck();
            cross = BuildCross();
        }

        // ---------------------------------------------------------------
        // 5×7 像素字体：0-9 + + - %。整个字符串烘成一张贴图，按字符串缓存。
        internal static int TextPixelWidth(string text)
        {
            if (text == null || text.Length == 0)
            {
                return 0;
            }

            return text.Length * (FontW + FontGap) - FontGap;
        }

        internal static int TextPixelHeight
        {
            get { return FontH; }
        }

        internal static Sprite Text(string text)
        {
            if (text == null || text.Length == 0)
            {
                return null;
            }

            Sprite cached;
            if (TextCache.TryGetValue(text, out cached))
            {
                return cached;
            }

            int w = TextPixelWidth(text);
            Color32[] buf = new Color32[w * FontH];
            for (int i = 0; i < buf.Length; i++)
            {
                buf[i] = new Color32(255, 255, 255, 0);
            }

            for (int c = 0; c < text.Length; c++)
            {
                string rows = Glyph(text[c]);
                if (rows == null)
                {
                    continue;
                }

                int ox = c * (FontW + FontGap);
                for (int row = 0; row < FontH; row++)
                {
                    string line = rows.Substring(row * FontW, FontW);
                    int y = FontH - 1 - row;
                    for (int x = 0; x < FontW; x++)
                    {
                        if (line[x] == '1')
                        {
                            buf[y * w + ox + x] = new Color32(255, 255, 255, 255);
                        }
                    }
                }
            }

            Texture2D tex = new Texture2D(w, FontH, TextureFormat.ARGB32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.SetPixels32(buf);
            tex.Apply();

            Sprite sp = Sprite.Create(tex, new Rect(0f, 0f, w, FontH), new Vector2(0.5f, 0.5f), FontH, 0, SpriteMeshType.FullRect);
            TextCache[text] = sp;
            return sp;
        }

        private static string Glyph(char c)
        {
            switch (c)
            {
                case '0': return "01110" + "10001" + "10001" + "10001" + "10001" + "10001" + "01110";
                case '1': return "00100" + "01100" + "00100" + "00100" + "00100" + "00100" + "01110";
                case '2': return "01110" + "10001" + "00001" + "00010" + "00100" + "01000" + "11111";
                case '3': return "11111" + "00010" + "00100" + "00010" + "00001" + "10001" + "01110";
                case '4': return "00010" + "00110" + "01010" + "10010" + "11111" + "00010" + "00010";
                case '5': return "11111" + "10000" + "11110" + "00001" + "00001" + "10001" + "01110";
                case '6': return "00110" + "01000" + "10000" + "11110" + "10001" + "10001" + "01110";
                case '7': return "11111" + "00001" + "00010" + "00100" + "01000" + "01000" + "01000";
                case '8': return "01110" + "10001" + "10001" + "01110" + "10001" + "10001" + "01110";
                case '9': return "01110" + "10001" + "10001" + "01111" + "00001" + "00010" + "01100";
                case '+': return "00000" + "00100" + "00100" + "11111" + "00100" + "00100" + "00000";
                case '-': return "00000" + "00000" + "00000" + "11111" + "00000" + "00000" + "00000";
                case '%': return "11001" + "11010" + "00010" + "00100" + "01000" + "01011" + "10011";
                case '×': return "00000" + "10001" + "01010" + "00100" + "01010" + "10001" + "00000";
                default: return null;
            }
        }

        internal static Sprite For(BadgeKind kind)
        {
            if (kind == BadgeKind.Unknown)
            {
                return question;
            }

            if (kind == BadgeKind.Genuine)
            {
                return check;
            }

            return cross;
        }

        internal static Color Tint(BadgeKind kind)
        {
            if (kind == BadgeKind.Unknown)
            {
                return new Color32(245, 197, 24, 255);   // 黄
            }

            if (kind == BadgeKind.Genuine)
            {
                return new Color32(76, 217, 100, 255);   // 绿
            }

            return new Color32(232, 69, 60, 255);        // 红
        }

        // ---------------------------------------------------------------
        private static Sprite BuildQuestion()
        {
            Color32[] buf = Clear();

            // 上方圆弧（圆心 5.2, 7.4，半径 2.6，从 195° 扫到 -15°）
            float cx = 5.2f;
            float cy = 7.4f;
            float r = 2.6f;
            float px = cx + r * Mathf.Cos(195f * Mathf.Deg2Rad);
            float py = cy + r * Mathf.Sin(195f * Mathf.Deg2Rad);
            for (int deg = 185; deg >= -15; deg -= 10)
            {
                float nx = cx + r * Mathf.Cos(deg * Mathf.Deg2Rad);
                float ny = cy + r * Mathf.Sin(deg * Mathf.Deg2Rad);
                Line(buf, px, py, nx, ny, 0.85f);
                px = nx;
                py = ny;
            }

            // 弧尾向下收到中间，再补一个点
            Line(buf, px, py, 5.5f, 4.7f, 0.85f);
            Line(buf, 5.4f, 2.4f, 5.6f, 2.0f, 1.0f);

            return Bake(buf);
        }

        private static Sprite BuildCheck()
        {
            Color32[] buf = Clear();
            Line(buf, 1.8f, 5.3f, 4.4f, 2.3f, 1.0f);
            Line(buf, 4.4f, 2.3f, 9.2f, 8.5f, 1.0f);
            return Bake(buf);
        }

        private static Sprite BuildCross()
        {
            Color32[] buf = Clear();
            Line(buf, 2.2f, 2.2f, 8.8f, 8.8f, 0.9f);
            Line(buf, 8.8f, 2.2f, 2.2f, 8.8f, 0.9f);
            return Bake(buf);
        }

        // ---------------------------------------------------------------
        private static Color32[] Clear()
        {
            Color32[] buf = new Color32[Size * Size];
            for (int i = 0; i < buf.Length; i++)
            {
                buf[i] = new Color32(255, 255, 255, 0);
            }

            return buf;
        }

        private static Sprite Bake(Color32[] buf)
        {
            Texture2D tex = new Texture2D(Size, Size, TextureFormat.ARGB32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.SetPixels32(buf);
            tex.Apply();

            return Sprite.Create(tex, new Rect(0f, 0f, Size, Size), new Vector2(0.5f, 0.5f), Size, 0, SpriteMeshType.FullRect);
        }

        /// <summary>把一条线段画进缓冲：像素中心到线段的距离小于 half 就点亮。</summary>
        private static void Line(Color32[] buf, float x0, float y0, float x1, float y1, float half)
        {
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float px = x + 0.5f;
                    float py = y + 0.5f;
                    if (DistanceToSegment(px, py, x0, y0, x1, y1) <= half)
                    {
                        buf[y * Size + x] = new Color32(255, 255, 255, 255);
                    }
                }
            }
        }

        private static float DistanceToSegment(float px, float py, float x0, float y0, float x1, float y1)
        {
            float dx = x1 - x0;
            float dy = y1 - y0;
            float lenSq = dx * dx + dy * dy;

            if (lenSq <= 0.0001f)
            {
                return Mathf.Sqrt((px - x0) * (px - x0) + (py - y0) * (py - y0));
            }

            float t = ((px - x0) * dx + (py - y0) * dy) / lenSq;
            if (t < 0f)
            {
                t = 0f;
            }
            else if (t > 1f)
            {
                t = 1f;
            }

            float qx = x0 + t * dx;
            float qy = y0 + t * dy;
            return Mathf.Sqrt((px - qx) * (px - qx) + (py - qy) * (py - qy));
        }
    }
}
