using System.Collections.Generic;
using UnityEngine;

namespace DungeonRush.UI
{
    /// <summary>
    /// HUD icons painted at runtime from simple shapes (anti-aliased signed distances), so the HUD
    /// has crisp weapon/ability/upgrade icons without image files. Each icon is cached as a Sprite.
    /// Coordinates are on a 64 x 64 canvas, y up.
    /// </summary>
    public static class Icons
    {
        private const int Size = 64;
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Cache.Clear();

        private static readonly Color White = Color.white;
        private static readonly Color Shade = new Color(0.72f, 0.72f, 0.72f);
        private static readonly Color Dark = new Color(0.35f, 0.35f, 0.35f);

        public static Sprite Sword => Get("sword", c =>
        {
            c.Seg(19, 19, 50, 50, 3.4f, White);
            c.Seg(19, 19, 46, 46, 1.0f, Shade);
            c.Seg(11, 27, 27, 11, 2.6f, Shade);
            c.Seg(19, 19, 10, 10, 2.4f, Dark);
            c.Circle(8, 8, 3.6f, Shade);
        });

        public static Sprite Bow => Get("bow", c =>
        {
            c.Arc(6, 6, 44, 0f, 90f, 2.8f, White);
            c.Seg(50, 6, 6, 50, 0.8f, Shade);
            c.Seg(14, 14, 50, 50, 1.6f, Shade);
            c.Poly(Shade, new Vector2(56, 56), new Vector2(44, 52), new Vector2(52, 44));
            c.Seg(14, 14, 20, 10, 1.2f, Dark);
            c.Seg(14, 14, 10, 20, 1.2f, Dark);
        });

        public static Sprite Staff => Get("staff", c =>
        {
            c.Seg(12, 6, 40, 44, 2.6f, Shade);
            c.Ring(45, 50, 9f, 2f, White);
            c.Circle(45, 50, 5.5f, White);
            c.Poly(White, new Vector2(45, 63), new Vector2(40, 54), new Vector2(50, 54));
        });

        public static Sprite Flask => Get("flask", c =>
        {
            c.Circle(32, 22, 16f, White);
            c.Seg(32, 36, 32, 50, 5.5f, White);
            c.Seg(25, 54, 39, 54, 3f, Shade);
            c.Circle(26, 18, 4f, new Color(1f, 1f, 1f, 0f), true);
        });

        public static Sprite Coin => Get("coin", c =>
        {
            c.Circle(32, 32, 26f, White);
            c.Ring(32, 32, 19f, 1.8f, Shade);
            c.Poly(Shade, new Vector2(32, 46), new Vector2(24, 28), new Vector2(32, 18), new Vector2(40, 28));
        });

        public static Sprite Heart => Get("heart", c =>
        {
            c.Circle(22, 38, 13f, White);
            c.Circle(42, 38, 13f, White);
            c.Poly(White, new Vector2(10.5f, 33), new Vector2(53.5f, 33), new Vector2(32, 8));
        });

        public static Sprite Bolt => Get("bolt", c =>
        {
            c.Poly(White, new Vector2(38, 60), new Vector2(16, 30), new Vector2(30, 30), new Vector2(24, 4), new Vector2(48, 36), new Vector2(34, 36));
        });

        public static Sprite Flame => Get("flame", c =>
        {
            c.Circle(32, 22, 15f, White);
            c.Poly(White, new Vector2(17.5f, 25), new Vector2(46.5f, 25), new Vector2(34, 60));
            c.Circle(32, 20, 7f, Shade);
        });

        public static Sprite Shield => Get("shield", c =>
        {
            c.Poly(White, new Vector2(12, 54), new Vector2(52, 54), new Vector2(52, 30), new Vector2(32, 6), new Vector2(12, 30));
            c.Seg(32, 50, 32, 14, 2f, Shade);
        });

        public static Sprite Diamond => Get("diamond", c =>
        {
            c.Poly(White, new Vector2(32, 60), new Vector2(54, 32), new Vector2(32, 4), new Vector2(10, 32));
        });

        public static Sprite DiamondHollow => Get("diamond_hollow", c =>
        {
            c.Poly(White, new Vector2(32, 60), new Vector2(54, 32), new Vector2(32, 4), new Vector2(10, 32));
            c.Poly(new Color(1f, 1f, 1f, 0f), true, new Vector2(32, 50), new Vector2(46, 32), new Vector2(32, 14), new Vector2(18, 32));
        });

        /// <summary>A soft radial glow (for icon halos and pulses).</summary>
        public static Sprite Glow => Get("glow", c => c.SoftDot());

        /// <summary>Vertical gradient for bar fills: bright top highlight to a darker base.</summary>
        public static Sprite BarGradient => Get("bar", c => c.BarGradient());

        /// <summary>Smooth left-to-right fade (opaque left, transparent right) for menu scrims.</summary>
        public static Sprite HorizontalFade => Get("hfade", c => c.HorizontalFade());

        /// <summary>Smooth radial edge vignette (clear centre, shaded edges) for menus and low-HP danger.</summary>
        public static Sprite Vignette => Get("vignette", c => c.Vignette());

        private static Sprite Get(string key, System.Action<IconCanvas> paint)
        {
            if (Cache.TryGetValue(key, out Sprite s) && s != null) return s;
            var c = new IconCanvas();
            paint(c);
            Texture2D tex = c.ToTexture(key);
            s = Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), 100f);
            s.name = key;
            Cache[key] = s;
            return s;
        }

        private class IconCanvas
        {
            private readonly Color[] px = new Color[Size * Size];

            public Texture2D ToTexture(string name)
            {
                var t = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { name = "Icon_" + name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                t.SetPixels(px);
                t.Apply(false, true);
                return t;
            }

            private void Paint(System.Func<float, float, float> sdf, Color col, bool erase = false)
            {
                for (int y = 0; y < Size; y++)
                    for (int x = 0; x < Size; x++)
                    {
                        float d = sdf(x + 0.5f, y + 0.5f);
                        float a = Mathf.Clamp01(0.5f - d);
                        if (a <= 0f) continue;
                        int i = y * Size + x;
                        if (erase) { px[i].a *= 1f - a; continue; }
                        float srcA = a * col.a;
                        Color dst = px[i];
                        float outA = srcA + dst.a * (1f - srcA);
                        if (outA <= 0f) continue;
                        Color rgb = (new Color(col.r, col.g, col.b) * srcA + new Color(dst.r, dst.g, dst.b) * dst.a * (1f - srcA)) / outA;
                        px[i] = new Color(rgb.r, rgb.g, rgb.b, outA);
                    }
            }

            public void Circle(float cx, float cy, float r, Color col, bool erase = false) =>
                Paint((x, y) => Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - r, col, erase);

            public void Ring(float cx, float cy, float r, float halfWidth, Color col) =>
                Paint((x, y) => Mathf.Abs(Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - r) - halfWidth, col);

            public void Seg(float ax, float ay, float bx, float by, float halfWidth, Color col)
            {
                var a = new Vector2(ax, ay);
                var b = new Vector2(bx, by);
                Paint((x, y) => SegDist(new Vector2(x, y), a, b) - halfWidth, col);
            }

            public void Arc(float cx, float cy, float r, float fromDeg, float toDeg, float halfWidth, Color col)
            {
                Paint((x, y) =>
                {
                    float ang = Mathf.Atan2(y - cy, x - cx) * Mathf.Rad2Deg;
                    if (ang < fromDeg || ang > toDeg)
                    {
                        Vector2 p = new Vector2(x, y);
                        Vector2 e1 = new Vector2(cx + Mathf.Cos(fromDeg * Mathf.Deg2Rad) * r, cy + Mathf.Sin(fromDeg * Mathf.Deg2Rad) * r);
                        Vector2 e2 = new Vector2(cx + Mathf.Cos(toDeg * Mathf.Deg2Rad) * r, cy + Mathf.Sin(toDeg * Mathf.Deg2Rad) * r);
                        return Mathf.Min(Vector2.Distance(p, e1), Vector2.Distance(p, e2)) - halfWidth;
                    }
                    return Mathf.Abs(Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - r) - halfWidth;
                }, col);
            }

            public void Poly(Color col, params Vector2[] pts) => Poly(col, false, pts);

            public void Poly(Color col, bool erase, params Vector2[] pts)
            {
                Paint((x, y) =>
                {
                    var p = new Vector2(x, y);
                    float d = float.MaxValue;
                    bool inside = false;
                    for (int i = 0, j = pts.Length - 1; i < pts.Length; j = i++)
                    {
                        d = Mathf.Min(d, SegDist(p, pts[i], pts[j]));
                        if ((pts[i].y > y) != (pts[j].y > y) && x < (pts[j].x - pts[i].x) * (y - pts[i].y) / (pts[j].y - pts[i].y) + pts[i].x)
                            inside = !inside;
                    }
                    return inside ? -d : d;
                }, col, erase);
            }

            public void SoftDot()
            {
                for (int y = 0; y < Size; y++)
                    for (int x = 0; x < Size; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(32f, 32f)) / 32f;
                        float a = Mathf.Clamp01(1f - d);
                        px[y * Size + x] = new Color(1f, 1f, 1f, a * a);
                    }
            }

            public void BarGradient()
            {
                for (int y = 0; y < Size; y++)
                {
                    float t = y / (Size - 1f);
                    float v = Mathf.Lerp(0.62f, 1f, Mathf.SmoothStep(0f, 1f, t));
                    if (t > 0.7f && t < 0.85f) v = 1.15f;
                    if (t > 0.94f) v = 0.75f;
                    for (int x = 0; x < Size; x++) px[y * Size + x] = new Color(Mathf.Min(1f, v), Mathf.Min(1f, v), Mathf.Min(1f, v), 1f);
                }
            }

            public void HorizontalFade()
            {
                for (int y = 0; y < Size; y++)
                    for (int x = 0; x < Size; x++)
                    {
                        float t = x / (Size - 1f);
                        float a = Mathf.Pow(1f - t, 1.65f);
                        px[y * Size + x] = new Color(1f, 1f, 1f, a);
                    }
            }

            public void Vignette()
            {
                float half = (Size - 1f) * 0.5f;
                for (int y = 0; y < Size; y++)
                    for (int x = 0; x < Size; x++)
                    {
                        float dx = (x - half) / half;
                        float dy = (y - half) / half;
                        float r = Mathf.Sqrt(dx * dx + dy * dy);
                        float a = Mathf.Clamp01((r - 0.52f) / 0.78f);
                        px[y * Size + x] = new Color(1f, 1f, 1f, a * a);
                    }
            }

            private static float SegDist(Vector2 p, Vector2 a, Vector2 b)
            {
                Vector2 ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude));
                return Vector2.Distance(p, a + ab * t);
            }
        }
    }
}
