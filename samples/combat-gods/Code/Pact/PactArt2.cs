using UnityEngine;

namespace Sakuga
{
    /// <summary>
    /// More of the Spirit Pact's creatures, drawn by code (all heading right, the effects turn them):
    ///   - the spirit butterfly, seen from above, four beats of its wings (grey: tinted);
    ///   - the shadow raven, seen from above, broad fingered wings and a wedge tail (grey: tinted dark);
    ///   - the koi, in its own colours (orange, white patches, a red crown), its tail sweeping;
    ///   - the sky whale, a humpback seen from the side, long pectoral fin, throat grooves (grey: tinted);
    ///   - the pack totem, a carved pole of three faces under a thunderbird (in its own colours);
    ///   - a fox's tail (a plume, pivot at its root, for the nine tails) and a spirit lance (grey: tinted).
    /// </summary>
    internal static partial class PactArt
    {
        private static Sprite[] _butterfly, _raven, _koi, _whale;
        private static Sprite _totem, _foxTail, _lance;

        public static Sprite[] Butterfly => _butterfly ??= Frames("sakuga_pact_butterfly", 13, 11, f => DrawButterfly(f));
        public static Sprite[] Raven => _raven ??= Frames("sakuga_pact_raven", 19, 15, f => DrawRaven(f));
        public static Sprite[] Koi => _koi ??= Frames("sakuga_pact_koi", 19, 11, f => DrawKoi(f));
        public static Sprite[] Whale => _whale ??= Frames("sakuga_pact_whale", 64, 28, f => DrawWhale(f));

        public static Sprite Totem
        {
            get
            {
                if (_totem == null)
                {
                    _canvas = new Canvas(13, 27);
                    DrawTotem(_canvas);
                    _totem = _canvas.ToSprite("sakuga_pact_totem", new Vector2(0.5f, 0.5f / 27f));
                }
                return _totem;
            }
        }

        /// <summary>A fox's tail, pivot at its root (so a fan of them can sway from one point).</summary>
        public static Sprite FoxTail
        {
            get
            {
                if (_foxTail == null)
                {
                    _canvas = new Canvas(26, 11);
                    DrawFoxTail(_canvas);
                    _foxTail = _canvas.ToSprite("sakuga_pact_foxtail", new Vector2(1.5f / 26f, 0.5f));
                }
                return _foxTail;
            }
        }

        public static Sprite Lance
        {
            get
            {
                if (_lance == null)
                {
                    _canvas = new Canvas(21, 7);
                    DrawLance(_canvas);
                    _lance = _canvas.ToSprite("sakuga_pact_lance", new Vector2(0.5f, 0.5f));
                }
                return _lance;
            }
        }

        // ------------------------------------------------------------------------------ butterfly --

        private static void DrawButterfly(float flap)
        {
            Canvas c = _canvas;
            float cy = c.H / 2f;
            float open = 0.3f + 0.7f * flap;
            foreach (float side in new[] { 1f, -1f })
            {
                // the forewing (toward the head) and the smaller hindwing, a pale eye-spot on each
                Ellipse(c, 7.6f, cy + side * 2.9f * open, 2.7f, 2.5f * open + 0.4f, (x, y, d) => Grey(d < 0.25f ? 1f : Mathf.Lerp(0.96f, 0.68f, d)));
                Ellipse(c, 4.4f, cy + side * 2.2f * open, 2.1f, 1.9f * open + 0.4f, (x, y, d) => Grey(Mathf.Lerp(0.9f, 0.62f, d)));
                Put(c, 8f, cy + side * 3.4f * open, Grey(1f));
            }
            Line(c, 3f, cy, 10f, cy, 0.6f, 0.7f, t => Grey(0.5f));
            Ellipse(c, 10.6f, cy, 0.9f, 0.85f, (x, y, d) => Grey(0.55f));
            foreach (float side in new[] { 1f, -1f })
            {
                Line(c, 11f, cy + side * 0.4f, 12.6f, cy + side * 1.8f, 0.3f, 0.3f, t => Grey(0.55f));
            }
        }

        // ---------------------------------------------------------------------------------- raven --

        private static void DrawRaven(float flap)
        {
            Canvas c = _canvas;
            float cx = c.W / 2f, cy = c.H / 2f;
            float reach = 7.2f * (0.42f + 0.58f * flap);
            float back = 2.2f + 2f * (1f - flap);
            foreach (float side in new[] { 1f, -1f })
            {
                Vector2[] poly = Wing(cx, cy, side, reach, back, 4);
                Fill(c, poly, (x, y) => Grey(Mathf.Lerp(0.92f, 0.62f, Mathf.Min(1f, Mathf.Abs(y - cy) / Mathf.Max(1f, reach)))));
            }
            // the wedge tail
            Fill(c, new[] { new Vector2(cx - 1.5f, cy + 1f), new Vector2(cx - 6.6f, cy + 2.2f), new Vector2(cx - 7.4f, cy), new Vector2(cx - 6.6f, cy - 2.2f), new Vector2(cx - 1.5f, cy - 1f) }, (x, y) => Grey(0.66f));
            Ellipse(c, cx, cy, 2.4f, 1.45f, (x, y, d) => Grey(0.9f - 0.2f * d));
            Ellipse(c, cx + 2.7f, cy, 1.3f, 1.15f, (x, y, d) => Grey(0.95f));
            Fill(c, new[] { new Vector2(cx + 3.6f, cy + 0.7f), new Vector2(cx + 5.8f, cy), new Vector2(cx + 3.6f, cy - 0.7f) }, (x, y) => Grey(0.55f));
            Put(c, cx + 3f, cy + 0.5f, Grey(1f));
        }

        // ------------------------------------------------------------------------------------ koi --

        private static void DrawKoi(float flap)
        {
            Canvas c = _canvas;
            float cy = c.H / 2f;
            float bend = (flap - 0.6f) * 2.2f;
            Color32 orange = new Color32(255, 128, 44, 255), deep = new Color32(232, 86, 30, 255), white = new Color32(252, 246, 238, 255), red = new Color32(226, 44, 36, 255);
            Color32 fin = new Color32(255, 170, 110, 210);
            // the tail fan (it sweeps with the beat), and the fins
            Fill(c, new[] { new Vector2(5.2f, cy + 0.8f), new Vector2(1f, cy + 3.4f + bend), new Vector2(2.6f, cy + bend * 0.5f), new Vector2(1f, cy - 3.4f + bend), new Vector2(5.2f, cy - 0.8f) }, (x, y) => fin);
            Fill(c, new[] { new Vector2(8f, cy + 2f), new Vector2(10.5f, cy + 4.2f), new Vector2(12.5f, cy + 2f) }, (x, y) => fin);
            Ellipse(c, 12.4f, cy - 2.4f, 1.6f, 0.8f, (x, y, d) => fin);
            // the body: orange with white patches, darker along the back, a red crown on the head
            Ellipse(c, 10.4f, cy, 6.3f, 2.5f, (x, y, d) =>
            {
                bool patch = Mathf.Sin(x * 0.85f + 0.6f) + Mathf.Cos(y * 1.4f + x * 0.3f) > 0.75f;
                if (x > 13.5f && y > cy - 0.2f)
                {
                    return red;
                }
                if (patch)
                {
                    return white;
                }
                return y > cy + 1f ? deep : orange;
            });
            Ellipse(c, 15.6f, cy, 2.2f, 2f, (x, y, d) => y > cy + 0.3f ? red : white);
            Put(c, 16.4f, cy + 0.6f, new Color32(30, 20, 20, 255));
            Put(c, 17.6f, cy - 0.6f, new Color32(220, 110, 60, 255));
        }

        // ---------------------------------------------------------------------------------- whale --

        private static void DrawWhale(float flap)
        {
            Canvas c = _canvas;
            float cy = 13.5f;
            float lift = (flap - 0.6f) * 3.2f;
            // the flukes, the tail stock, the body and the great head
            Fill(c, new[] { new Vector2(7f, cy + 0.4f), new Vector2(0.6f, cy + 6.4f + lift), new Vector2(3.4f, cy + lift * 0.4f), new Vector2(0.6f, cy - 5.4f + lift), new Vector2(7f, cy - 0.6f) }, (x, y) => Grey(0.8f));
            Fill(c, new[] { new Vector2(6f, cy + 1.2f), new Vector2(22f, cy + 5.4f), new Vector2(22f, cy - 4.2f), new Vector2(6f, cy - 1.2f) }, (x, y) => Grey(y > cy ? 0.78f : 0.9f));
            Ellipse(c, 36f, cy, 20f, 8.6f, (x, y, d) => Grey(y > cy + 3.5f ? 0.74f : y > cy - 2f ? 0.86f : 1f));
            Ellipse(c, 51.5f, cy - 0.5f, 10f, 7.4f, (x, y, d) => Grey(y > cy + 3f ? 0.76f : y > cy - 2.2f ? 0.88f : 1f));
            // the long pectoral fin, sweeping back and down
            Fill(c, new[] { new Vector2(44f, cy - 3.6f), new Vector2(31f, cy - 11.6f), new Vector2(29f, cy - 11f), new Vector2(39f, cy - 3.8f) }, (x, y) => Grey(0.84f));
            // throat grooves along the belly, the mouth line, the eye, a few barnacle bumps on the head
            for (int k = 0; k < 4; k++)
            {
                float y0 = cy - 4.6f - k * 0.9f;
                Line(c, 40f + k * 1.5f, y0, 59f - k * 0.6f, y0 + 1.6f, 0.3f, 0.3f, t => Grey(0.72f));
            }
            Line(c, 61f, cy - 0.6f, 47f, cy - 1.8f, 0.4f, 0.35f, t => Grey(0.6f));
            Put(c, 52f, cy + 1.2f, Grey(0.25f));
            Put(c, 53f, cy + 1.2f, Grey(0.4f));
            foreach (float bx in new[] { 55f, 57.5f, 59.5f })
            {
                Put(c, bx, cy + 4.6f - (bx - 55f) * 0.5f, Grey(0.68f));
            }
            // the dorsal hump
            Fill(c, new[] { new Vector2(24f, cy + 6.4f), new Vector2(27.5f, cy + 9.4f), new Vector2(30f, cy + 7.6f) }, (x, y) => Grey(0.74f));
        }

        // ---------------------------------------------------------------------------------- totem --

        private static void DrawTotem(Canvas c)
        {
            Color32 wood = new Color32(168, 108, 62, 255), dark = new Color32(116, 70, 40, 255), paint = new Color32(204, 62, 46, 255);
            Color32 eye = new Color32(150, 255, 224, 255), teal = new Color32(60, 170, 150, 255), black = new Color32(40, 26, 20, 255);
            // the pole
            for (int y = 0; y < 21; y++)
            {
                for (int x = 4; x <= 8; x++)
                {
                    c.Px[y * c.W + x] = x == 4 || x == 8 ? dark : wood;
                }
            }
            // three faces stacked up the pole: brows, glowing eyes, a mouth
            for (int f = 0; f < 3; f++)
            {
                int b = 1 + f * 6;
                for (int x = 4; x <= 8; x++)
                {
                    c.Px[(b + 5) * c.W + x] = f == 1 ? teal : paint;
                }
                c.Px[(b + 3) * c.W + 5] = eye;
                c.Px[(b + 3) * c.W + 7] = eye;
                c.Px[(b + 4) * c.W + 5] = black;
                c.Px[(b + 4) * c.W + 7] = black;
                for (int x = 5; x <= 7; x++)
                {
                    c.Px[(b + 1) * c.W + x] = f == 2 ? teal : black;
                }
                c.Px[(b + 1) * c.W + 3] = dark;
                c.Px[(b + 1) * c.W + 9] = dark;
            }
            // the thunderbird on top, wings spread
            Fill(c, new[] { new Vector2(6.5f, 20f), new Vector2(0f, 24.6f), new Vector2(0.6f, 21.2f), new Vector2(3f, 19.6f) }, (x, y) => y > 22.5f ? paint : wood);
            Fill(c, new[] { new Vector2(6.5f, 20f), new Vector2(13f, 24.6f), new Vector2(12.4f, 21.2f), new Vector2(10f, 19.6f) }, (x, y) => y > 22.5f ? paint : wood);
            Ellipse(c, 6.5f, 23.4f, 1.8f, 2.2f, (x, y, d) => d > 0.6f ? dark : wood);
            c.Px[24 * c.W + 6] = eye;
            Put(c, 6.5f, 21.6f, teal);
        }

        // ------------------------------------------------------------------------- tail and lance --

        private static void DrawFoxTail(Canvas c)
        {
            float cy = c.H / 2f;
            for (int i = 0; i <= 60; i++)
            {
                float t = i / 60f;
                float x = 1.5f + 23f * t;
                float y = cy + Mathf.Sin(t * 2.4f) * 1.3f;
                float r = 0.7f + 3.2f * Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.75f)) * (t < 0.9f ? 1f : 1f - (t - 0.9f) * 6f);
                Color32 col = Grey(t > 0.78f ? 1f : Mathf.Lerp(0.72f, 0.92f, t));
                for (int yy = (int)(y - r - 1); yy <= (int)(y + r + 1); yy++)
                {
                    float ddy = yy + 0.5f - y;
                    if (ddy * ddy <= r * r)
                    {
                        Put(c, x, yy, col);
                    }
                }
            }
        }

        private static void DrawLance(Canvas c)
        {
            float cy = c.H / 2f;
            Line(c, 0.5f, cy, 15f, cy, 0.5f, 0.7f, t => Grey(Mathf.Lerp(0.7f, 0.95f, t)));
            Fill(c, new[] { new Vector2(13.5f, cy + 2.6f), new Vector2(20.5f, cy), new Vector2(13.5f, cy - 2.6f), new Vector2(15f, cy) }, (x, y) => Grey(1f));
            Line(c, 14.5f, cy, 19.5f, cy, 0.3f, 0.2f, t => Grey(1f));
        }
    }
}
