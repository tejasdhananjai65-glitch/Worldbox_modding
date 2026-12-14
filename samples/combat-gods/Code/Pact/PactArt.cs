using System.Collections.Generic;
using UnityEngine;

namespace Sakuga
{
    /// <summary>
    /// The Spirit Pact's own creatures, drawn by code like the rest of the mod's art (the same shapes as
    /// tools/sakuga-art/pact_sprites3.py, which previews them):
    ///   - the spirit hawk, seen from above with long swept wings, four beats of its wings (grey: tinted);
    ///   - the phoenix, seen from above, wings spread, three flame streamers for a tail, in its own fire;
    ///   - the celestial serpent: a horned dragon's head in profile (mane, fangs, whiskers), body segments
    ///     with a dorsal fin, and a fanned tail (grey: tinted gold, jade or white).
    /// Every creature heads right; the effects turn them to their heading.
    /// </summary>
    internal static partial class PactArt
    {
        private static Sprite[] _hawk, _phoenix;
        private static Sprite _head, _tail;
        private static readonly Dictionary<int, Sprite> _segments = new Dictionary<int, Sprite>();

        public static Sprite[] Hawk => _hawk ??= Frames("sakuga_pact_hawk", 19, 19, f => DrawHawk(f));
        public static Sprite[] Phoenix => _phoenix ??= Frames("sakuga_pact_phoenix", 35, 29, f => DrawPhoenix(f));

        public static Sprite SerpentHead
        {
            get
            {
                if (_head == null)
                {
                    Canvas c = new Canvas(28, 20);
                    DrawHead(c);
                    _head = c.ToSprite("sakuga_pact_serpent_head", new Vector2(7.5f / 28f, 10f / 20f));
                }
                return _head;
            }
        }

        public static Sprite SerpentTail
        {
            get
            {
                if (_tail == null)
                {
                    Canvas c = new Canvas(15, 9);
                    Line(c, 13f, 4.5f, 4f, 4.5f, 3f, 1f, t => Grey(Mathf.Lerp(0.9f, 0.8f, t)));
                    foreach (float dy in new[] { -3f, 0f, 3f })
                    {
                        Line(c, 4.5f, 4.5f, 0.5f, 4.5f + dy, 1f, 0.4f, t => Grey(Mathf.Lerp(1f, 0.75f, t)));
                    }
                    _tail = c.ToSprite("sakuga_pact_serpent_tail", new Vector2(13f / 15f, 0.5f));
                }
                return _tail;
            }
        }

        /// <summary>A body segment 'r' pixels in radius.</summary>
        public static Sprite Segment(int r)
        {
            r = Mathf.Clamp(r, 2, 16);
            if (_segments.TryGetValue(r, out Sprite s))
            {
                return s;
            }
            int w = 2 * r + 6;
            Canvas c = new Canvas(w, w);
            float m = w / 2f;
            Fill(c, new[] { new Vector2(m - 1.5f, m + r - 0.8f), new Vector2(m - 3.2f, m + r + 2.6f), new Vector2(m + 0.4f, m + r + 0.4f), new Vector2(m + 1.2f, m + r - 0.6f) }, (x, y) => Grey(0.86f));
            Ellipse(c, m, m, r, r, (x, y, d) => Grey(y > m + r * 0.25f ? 0.98f : y > m - r * 0.45f ? 0.84f : 0.66f));
            for (int x = (int)(m - r + 1); x < (int)(m + r); x++)
            {
                Put(c, x, m - r * 0.62f, x % 2 == 0 ? Grey(1f) : Grey(0.85f));
            }
            s = c.ToSprite("sakuga_pact_segment_" + r, new Vector2(0.5f, 0.5f));
            _segments[r] = s;
            return s;
        }

        // ------------------------------------------------------------------------- drawing kit --

        private static Sprite[] Frames(string name, int w, int h, System.Action<float> draw)
        {
            float[] flaps = { 1f, 0.6f, 0.2f, 0.6f };
            Sprite[] f = new Sprite[flaps.Length];
            for (int i = 0; i < flaps.Length; i++)
            {
                _canvas = new Canvas(w, h);
                draw(flaps[i]);
                f[i] = _canvas.ToSprite(name + "_" + i, new Vector2(0.5f, 0.5f));
            }
            return f;
        }

        private static Canvas _canvas;

        private static Color32 Grey(float v, float a = 1f)
        {
            byte b = (byte)Mathf.Clamp(Mathf.RoundToInt(v * 255f), 0, 255);
            return new Color32(b, b, b, (byte)Mathf.Clamp(Mathf.RoundToInt(a * 255f), 0, 255));
        }

        private static readonly Color32[] FireStops =
        {
            new Color32(255, 252, 230, 255), new Color32(255, 226, 110, 255), new Color32(255, 160, 50, 255), new Color32(232, 80, 30, 255), new Color32(150, 30, 25, 255)
        };

        /// <summary>The phoenix's fire: white-hot (0) through yellow and orange to deep red (1).</summary>
        public static Color32 Fire(float t)
        {
            t = Mathf.Clamp(t, 0f, 0.999f);
            float f = t * (FireStops.Length - 1);
            int i = (int)f;
            return Color32.Lerp(FireStops[i], FireStops[i + 1], f - i);
        }

        private static void Put(Canvas c, float x, float y, Color32 col)
        {
            int xi = Mathf.RoundToInt(x), yi = Mathf.RoundToInt(y);
            if ((uint)xi >= (uint)c.W || (uint)yi >= (uint)c.H)
            {
                return;
            }
            int k = yi * c.W + xi;
            if (c.Px[k].a <= col.a)
            {
                c.Px[k] = col;
            }
        }

        private static void Ellipse(Canvas c, float cx, float cy, float rx, float ry, System.Func<float, float, float, Color32> col)
        {
            for (int y = (int)(cy - ry - 1); y <= (int)(cy + ry + 1); y++)
            {
                for (int x = (int)(cx - rx - 1); x <= (int)(cx + rx + 1); x++)
                {
                    float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry;
                    float d = dx * dx + dy * dy;
                    if (d <= 1f)
                    {
                        Put(c, x, y, col(x, y, d));
                    }
                }
            }
        }

        private static void Line(Canvas c, float x0, float y0, float x1, float y1, float r0, float r1, System.Func<float, Color32> col)
        {
            int n = (int)(Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0)) * 3f) + 2;
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n;
                float x = Mathf.Lerp(x0, x1, t), y = Mathf.Lerp(y0, y1, t), r = Mathf.Lerp(r0, r1, t);
                Color32 cc = col(t);
                for (int yy = (int)(y - r - 1); yy <= (int)(y + r + 1); yy++)
                {
                    for (int xx = (int)(x - r - 1); xx <= (int)(x + r + 1); xx++)
                    {
                        float ddx = xx + 0.5f - x, ddy = yy + 0.5f - y;
                        if (ddx * ddx + ddy * ddy <= r * r)
                        {
                            Put(c, xx, yy, cc);
                        }
                    }
                }
            }
        }

        private static bool Inside(Vector2[] poly, float x, float y)
        {
            bool c = false;
            int n = poly.Length;
            for (int i = 0; i < n; i++)
            {
                Vector2 a = poly[i], b = poly[(i + 1) % n];
                if (a.y > y != b.y > y)
                {
                    float xi = a.x + (y - a.y) * (b.x - a.x) / (b.y - a.y);
                    if (x < xi)
                    {
                        c = !c;
                    }
                }
            }
            return c;
        }

        private static void Fill(Canvas c, Vector2[] poly, System.Func<float, float, Color32> col)
        {
            float x0 = float.MaxValue, x1 = float.MinValue, y0 = float.MaxValue, y1 = float.MinValue;
            foreach (Vector2 p in poly)
            {
                x0 = Mathf.Min(x0, p.x);
                x1 = Mathf.Max(x1, p.x);
                y0 = Mathf.Min(y0, p.y);
                y1 = Mathf.Max(y1, p.y);
            }
            for (int y = (int)y0 - 1; y <= (int)y1 + 1; y++)
            {
                for (int x = (int)x0 - 1; x <= (int)x1 + 1; x++)
                {
                    if (Inside(poly, x + 0.5f, y + 0.5f))
                    {
                        Put(c, x, y, col(x + 0.5f, y + 0.5f));
                    }
                }
            }
        }

        // ------------------------------------------------------------------------ the creatures --

        private static void DrawHawk(float flap)
        {
            Canvas c = _canvas;
            float cx = c.W / 2f - 1f, cy = c.H / 2f;
            float reach = 8f * (0.4f + 0.6f * flap);
            float sweep = 2f + 2f * (1f - flap);
            foreach (float side in new[] { 1f, -1f })
            {
                Vector2[] poly =
                {
                    new Vector2(cx + 1.2f, cy + side * 0.6f), new Vector2(cx + 1f, cy + side * reach * 0.45f), new Vector2(cx - sweep, cy + side * reach),
                    new Vector2(cx - sweep - 1.2f, cy + side * (reach - 0.4f)), new Vector2(cx - 1.6f, cy + side * reach * 0.42f), new Vector2(cx - 2.2f, cy + side * 0.6f)
                };
                Fill(c, poly, (x, y) => Grey(Mathf.Lerp(1f, 0.66f, Mathf.Min(1f, Mathf.Abs(y - cy) / Mathf.Max(1f, reach)))));
            }
            Fill(c, new[] { new Vector2(cx - 1f, cy + 0.9f), new Vector2(cx - 4.6f, cy + 1.7f), new Vector2(cx - 5f, cy), new Vector2(cx - 4.6f, cy - 1.7f), new Vector2(cx - 1f, cy - 0.9f) }, (x, y) => Grey(0.72f));
            Ellipse(c, cx, cy, 1.9f, 1.15f, (x, y, d) => Grey(1f - 0.25f * d));
            Ellipse(c, cx + 2.2f, cy, 1f, 0.95f, (x, y, d) => Grey(1f));
            Put(c, cx + 3.3f, cy - 0.5f, Grey(0.75f));
        }

        private static Vector2[] Wing(float cx, float cy, float side, float reach, float back, int feathers)
        {
            List<Vector2> pts = new List<Vector2> { new Vector2(cx + 1.5f, cy + side * 0.8f) };
            for (int i = 1; i <= 6; i++)
            {
                float t = i / 6f;
                pts.Add(new Vector2(cx + 1.5f + Mathf.Sin(t * Mathf.PI * 0.85f) * 2.2f - back * t * t, cy + side * (0.8f + (reach - 0.8f) * t)));
            }
            Vector2 tip = pts[pts.Count - 1];
            for (int i = 1; i <= feathers; i++)
            {
                float t = i / (float)feathers;
                float bx = Mathf.Lerp(tip.x - 1f, cx - 3.6f, t);
                float by = cy + side * Mathf.Lerp(reach - 0.6f, 0.9f, t);
                pts.Add(new Vector2(bx - 1.6f * (1f - t * 0.4f), by + side * 0.4f));
                pts.Add(new Vector2(bx + 0.3f, by - side * 0.6f));
            }
            pts.Add(new Vector2(cx - 3.6f, cy + side * 0.6f));
            return pts.ToArray();
        }

        private static void DrawPhoenix(float flap)
        {
            Canvas c = _canvas;
            float cx = c.W / 2f - 1f, cy = c.H / 2f;
            float reach = 12.5f * (0.42f + 0.58f * flap);
            float back = 3.4f + 2.6f * (1f - flap);
            foreach (float side in new[] { 1f, -1f })
            {
                Vector2[] poly = Wing(cx, cy, side, reach, back, 6);
                Fill(c, poly, (x, y) => Fire(0.1f + 0.85f * Mathf.Min(1f, Mathf.Abs(y - cy) / Mathf.Max(1f, reach) * 0.85f + Mathf.Max(0f, cx - x) * 0.05f)));
            }
            // three flame streamers for a tail
            float[] dys = { -3.2f, 0f, 3.2f };
            for (int k = 0; k < 3; k++)
            {
                float dy = dys[k];
                Vector2[] pts = new Vector2[12];
                for (int i = 0; i < 12; i++)
                {
                    float t = i / 11f;
                    pts[i] = new Vector2(cx - 2f - 14f * t, cy + dy * 0.25f + dy * t + Mathf.Sin(t * 5f + flap * 2.5f + k * 1.3f) * 1.3f * t);
                }
                for (int i = 0; i < 11; i++)
                {
                    float t = i / 10f;
                    Line(c, pts[i].x, pts[i].y, pts[i + 1].x, pts[i + 1].y, Mathf.Lerp(1.6f, 0.4f, t), Mathf.Lerp(1.5f, 0.35f, t), tt => Fire(0.2f + 0.75f * t));
                }
            }
            Ellipse(c, cx, cy, 3f, 1.35f, (x, y, d) => Fire(0.1f * 0.55f + 0.45f * d * 0.55f));
            Ellipse(c, cx + 3.5f, cy, 1.15f, 1.05f, (x, y, d) => Fire(0.03f + 0.2f * d));
            Put(c, cx + 4.8f, cy - 0.5f, Fire(0.2f));
            foreach (float dy in new[] { -1f, 1f })
            {
                Line(c, cx + 4.6f, cy + dy * 0.3f, cx + 2.4f, cy + dy * 2.6f, 0.75f, 0.3f, t => Fire(0.25f + 0.6f * t));
            }
        }

        private static void DrawHead(Canvas c)
        {
            // mane: four flame tufts streaming back from the skull
            float[][] tufts =
            {
                new[] { 9f, 12.5f, -7.5f, 2.8f, 1.8f }, new[] { 8f, 11f, -8f, 1f, 1.9f }, new[] { 8f, 9f, -7.5f, -2f, 1.8f }, new[] { 9f, 14f, -4.5f, 5.2f, 1.4f }
            };
            foreach (float[] tf in tufts)
            {
                Vector2[] pts = new Vector2[8];
                for (int i = 0; i < 8; i++)
                {
                    float t = i / 7f;
                    pts[i] = new Vector2(tf[0] + tf[2] * t + Mathf.Sin(t * 3.2f) * 0.9f, tf[1] + tf[3] * t);
                }
                for (int i = 0; i < 7; i++)
                {
                    float t = i / 6f;
                    Line(c, pts[i].x, pts[i].y, pts[i + 1].x, pts[i + 1].y, Mathf.Lerp(tf[4], 0.35f, t), Mathf.Lerp(tf[4] * 0.9f, 0.3f, t), tt => Grey(Mathf.Lerp(0.74f, 0.52f, t)));
                }
            }
            Vector2[] head =
            {
                new Vector2(7.5f, 11f), new Vector2(8.5f, 13.4f), new Vector2(11.5f, 14.4f), new Vector2(15.5f, 13.6f), new Vector2(17.5f, 12.8f), new Vector2(22.5f, 12.2f),
                new Vector2(25.5f, 11.2f), new Vector2(26.2f, 9.8f), new Vector2(25f, 9f), new Vector2(19f, 8.6f), new Vector2(14f, 8.4f), new Vector2(10f, 7.8f), new Vector2(8f, 9f)
            };
            Fill(c, head, (x, y) => Grey(y > 12f ? 1f : y > 10f ? 0.9f : 0.78f));
            // horns sweeping back over the mane
            float[][] horns = { new[] { 11f, 13.8f, 3f, 19.2f }, new[] { 13f, 14f, 8f, 19.6f } };
            foreach (float[] h in horns)
            {
                Vector2[] pts = new Vector2[9];
                for (int i = 0; i < 9; i++)
                {
                    float t = i / 8f;
                    pts[i] = new Vector2(Mathf.Lerp(h[0], h[2], t) + Mathf.Sin(t * Mathf.PI) * 0.6f, Mathf.Lerp(h[1], h[3], t) - Mathf.Sin(t * Mathf.PI) * 0.6f);
                }
                for (int i = 0; i < 8; i++)
                {
                    float t = i / 7f;
                    Line(c, pts[i].x, pts[i].y, pts[i + 1].x, pts[i + 1].y, Mathf.Lerp(1.1f, 0.35f, t), Mathf.Lerp(1f, 0.3f, t), tt => Grey(1f));
                }
            }
            Vector2[] jaw =
            {
                new Vector2(10.5f, 8f), new Vector2(14f, 7.6f), new Vector2(19.5f, 7.2f), new Vector2(23.5f, 6.4f), new Vector2(23f, 5.4f), new Vector2(18f, 5.2f), new Vector2(13f, 5.6f), new Vector2(10f, 6.4f)
            };
            Fill(c, jaw, (x, y) => Grey(y > 6.2f ? 0.7f : 0.6f));
            for (int x = 13; x < 24; x++)
            {
                c.Px[Mathf.RoundToInt(8f - (x - 13) * 0.12f) * c.W + x] = Grey(0.16f);
            }
            foreach (float fx in new[] { 16.5f, 20f, 22.5f })
            {
                Put(c, fx, 7.4f, Grey(1f));
                Put(c, fx, 8.2f - (fx - 16.5f) * 0.1f, Grey(1f));
            }
            // the eye: a bright slit with a dark pupil under the brow (left white for a glow)
            c.Px[12 * c.W + 14] = new Color32(255, 255, 255, 255);
            c.Px[12 * c.W + 15] = new Color32(255, 255, 255, 255);
            c.Px[12 * c.W + 16] = new Color32(50, 35, 35, 255);
            c.Px[13 * c.W + 14] = Grey(0.6f);
            c.Px[13 * c.W + 15] = Grey(0.6f);
            Put(c, 24.8f, 10.6f, Grey(0.3f));
            // whiskers: two long thin curls
            float[][] wh = { new[] { 9.4f, -3.4f }, new[] { 11f, 3.2f } };
            foreach (float[] w in wh)
            {
                for (int i = 0; i < 12; i++)
                {
                    float t = i / 11f;
                    Put(c, 24f - 13f * t, w[0] + w[1] * t * t + Mathf.Sin(t * 6f) * 0.6f, Grey(0.95f, 0.9f));
                }
            }
        }
    }
}
