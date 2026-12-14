using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace Sakuga
{
    /// <summary>
    /// Combat Gods' effects inside Worldfall's 3D view. Worldfall draws its own picture of the world and
    /// hides the map camera, so none of the mod's effect sprites would show there. This draws every live
    /// effect over Worldfall's picture, each where it is in the world: placed with Worldfall's own
    /// projection of the frame on screen (read through reflection, never copied), on the ground's
    /// height there, sized by its distance, far ones first. Ground effects (craters, rings, sigils) lie
    /// flattened on the ground; everything else stands up facing the eye. The flat copies of units the
    /// 2D effects use for afterimages are left out (the 3D view has its own bodies).
    /// </summary>
    internal sealed class Worldfall3DOverlay : MonoBehaviour
    {
        private static Worldfall3DOverlay _me;
        private static PropertyInfo _shown, _terrain;
        private static MethodInfo _project, _sample;
        private static FieldInfo _width, _height;
        private static bool _broken;

        private struct Item
        {
            public Particle P;
            public float Col, Row, Depth, Size;
        }

        private readonly List<Item> _items = new List<Item>(512);
        private readonly object[] _args = new object[6];
        private readonly object[] _hargs = new object[2];

        [SakugaInit]
        private static void Init()
        {
            Hooks.FrameTick += dt =>
            {
                if (_me == null && !_broken && Worldfall3D.Present && Worldfall3D.Active)
                {
                    GameObject go = new GameObject("CombatGodsWorldfallOverlay");
                    DontDestroyOnLoad(go);
                    _me = go.AddComponent<Worldfall3DOverlay>();
                }
            };
        }

        private static bool Bind(object mod)
        {
            if (_project != null)
            {
                return true;
            }
            try
            {
                Type t = mod.GetType();
                const BindingFlags f = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                _shown = t.GetProperty("Shown", f);
                _terrain = t.GetProperty("SceneTerrain", f);
                Type proj = _shown?.PropertyType;
                if (proj == null)
                {
                    _broken = true;
                    return false;
                }
                foreach (MethodInfo m in proj.GetMethods(f))
                {
                    if (m.Name == "Project" && m.GetParameters().Length == 6)
                    {
                        _project = m;
                    }
                }
                _width = proj.GetField("Width", f);
                _height = proj.GetField("Height", f);
                if (_terrain != null)
                {
                    _sample = _terrain.PropertyType.GetMethod("SampleHeight", f, null, new[] { typeof(float), typeof(float) }, null);
                }
                _broken = _project == null || _width == null || _height == null;
                if (_broken)
                {
                    Debug.LogWarning("[Sakuga] Worldfall's projection not found: effects stay off its 3D view");
                }
                return !_broken;
            }
            catch (Exception e)
            {
                _broken = true;
                Debug.LogWarning("[Sakuga] Worldfall overlay: " + e.Message);
                return false;
            }
        }

        private void OnGUI()
        {
            GUI.depth = -1001;   // (over Worldfall's picture, which it draws at -1000)
            if (Event.current.type != EventType.Repaint || !Worldfall3D.Active || Worldfall3D.MenuOpen)
            {
                return;
            }
            object mod = Worldfall3D.Mod;
            if (mod == null || !Bind(mod))
            {
                return;
            }
            try
            {
                Draw(mod);
            }
            catch (Exception e)
            {
                SakugaMod.Report("worldfall overlay", e);
            }
        }

        private void Draw(object mod)
        {
            object shown = _shown.GetValue(mod);   // (boxed once a frame, every effect projected through it)
            object terrain = _terrain != null ? _terrain.GetValue(mod) : null;
            int fw = (int)_width.GetValue(shown);
            int fh = (int)_height.GetValue(shown);
            if (fw <= 0 || fh <= 0)
            {
                return;
            }
            float sx = Screen.width / (float)fw, sy = Screen.height / (float)fh;
            _items.Clear();
            List<Particle> live = Fx.LiveList;
            Material silhouette = Fx.SilhouetteMaterial;
            for (int i = 0; i < live.Count; i++)
            {
                Particle p = live[i];
                SpriteRenderer r = p.R;
                if (r == null || !r.enabled || r.sprite == null || (object)r.sharedMaterial == silhouette || r.color.a < 0.02f)
                {
                    continue;
                }
                Vector2 g = p.Pos;
                if (!Worldfall3D.InSight(g))
                {
                    continue;
                }
                float ground = Height(terrain, g.x, g.y);
                _args[0] = g.x;
                _args[1] = g.y;
                _args[2] = ground + Mathf.Max(0f, p.Z) + 0.05f;
                _args[3] = 0f;
                _args[4] = 0f;
                _args[5] = 0f;
                if (!(bool)_project.Invoke(shown, _args))
                {
                    continue;
                }
                float depth = (float)_args[5];
                if (depth < 1.6f)
                {
                    continue;   // (at the lens: a dust mote would fill the screen)
                }
                _items.Add(new Item { P = p, Col = (float)_args[3] * sx, Row = (float)_args[4] * sy, Depth = depth });
            }
            if (_items.Count == 0)
            {
                return;
            }
            _items.Sort((a, b) => b.Depth.CompareTo(a.Depth));
            // the scale of one world unit at depth 1, on screen (from two projected points a unit apart)
            float unit = UnitScale(shown, terrain) * sy;
            Color was = GUI.color;
            Matrix4x4 m0 = GUI.matrix;
            foreach (Item it in _items)
            {
                Paint(it, unit);
            }
            GUI.color = was;
            GUI.matrix = m0;
        }

        private int _unitAt = -1;
        private float _unit = 400f;

        /// <summary>Screen pixels (in the frame's rows) of one world unit at a distance of one: measured from the eye's own view once a frame.</summary>
        private float UnitScale(object shown, object terrain)
        {
            if (_unitAt == Time.frameCount)
            {
                return _unit;
            }
            _unitAt = Time.frameCount;
            Vector2 e = Worldfall3D.Eye;
            // two points one unit apart vertically, 6 units in front of the eye along its view
            for (int k = 0; k < 4; k++)
            {
                float ang = k * Mathf.PI * 0.5f;
                float x = e.x + Mathf.Cos(ang) * 6f, y = e.y + Mathf.Sin(ang) * 6f;
                float h = Height(terrain, x, y);
                _args[0] = x;
                _args[1] = y;
                _args[2] = h;
                _args[3] = _args[4] = _args[5] = 0f;
                if (!(bool)_project.Invoke(shown, _args))
                {
                    continue;
                }
                float r0 = (float)_args[4], d0 = (float)_args[5];
                _args[0] = x;
                _args[1] = y;
                _args[2] = h + 1f;
                _args[3] = _args[4] = _args[5] = 0f;
                if (!(bool)_project.Invoke(shown, _args))
                {
                    continue;
                }
                float r1 = (float)_args[4];
                _unit = Mathf.Abs(r0 - r1) * d0;
                break;
            }
            return _unit;
        }

        private float Height(object terrain, float x, float y)
        {
            if (terrain == null || _sample == null)
            {
                return 0f;
            }
            _hargs[0] = x;
            _hargs[1] = y;
            try
            {
                return (float)_sample.Invoke(terrain, _hargs);
            }
            catch
            {
                return 0f;
            }
        }

        private static void Paint(Item it, float unit)
        {
            Particle p = it.P;
            SpriteRenderer r = p.R;
            Sprite s = r.sprite;
            Vector3 sc = p.Tr.localScale;
            float ws = Mathf.Abs(s.rect.width / s.pixelsPerUnit * sc.x);
            float hs = Mathf.Abs(s.rect.height / s.pixelsPerUnit * sc.y);
            float k = unit / it.Depth;
            float w = ws * k, h = hs * k;
            if (w < 0.5f && h < 0.5f)
            {
                return;
            }
            Color color = r.color;
            float most = Screen.height * 0.6f;
            if (w > most || h > most)
            {
                // (an effect bigger than most of the screen is one the eye stands inside: smaller and fainter)
                float shrink = most / Mathf.Max(w, h);
                w *= shrink;
                h *= shrink;
                color.a *= 0.5f;
            }
            bool ground = r.sortingLayerID == Fx.GroundLayer;
            if (ground)
            {
                h *= 0.35f;   // (lying on the ground, seen from a man's height)
            }
            Vector2 pivot = s.pivot / s.rect.size;
            Rect rect = new Rect(it.Col - w * pivot.x, it.Row - h * (1f - pivot.y), w, h);
            Texture2D tex = s.texture;
            Rect uv = new Rect(s.textureRect.x / tex.width, s.textureRect.y / tex.height, s.textureRect.width / tex.width, s.textureRect.height / tex.height);
            if (sc.x < 0f)
            {
                uv = new Rect(uv.xMax, uv.y, -uv.width, uv.height);
            }
            if (sc.y < 0f)
            {
                uv = new Rect(uv.x, uv.yMax, uv.width, -uv.height);
            }
            GUI.color = color;
            float roll = ground ? 0f : -p.Tr.eulerAngles.z;
            if (Mathf.Abs(Mathf.DeltaAngle(0f, roll)) > 0.5f)
            {
                Matrix4x4 m = GUI.matrix;
                GUIUtility.RotateAroundPivot(roll, new Vector2(it.Col, it.Row));
                GUI.DrawTextureWithTexCoords(rect, tex, uv, true);
                GUI.matrix = m;
            }
            else
            {
                GUI.DrawTextureWithTexCoords(rect, tex, uv, true);
            }
        }
    }
}
