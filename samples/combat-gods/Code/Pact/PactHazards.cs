using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Sakuga
{
    /// <summary>The Spirit Pact's set pieces: what they share (finding foes, landing a blow, held sprites).</summary>
    internal abstract class PactHazard : Hazard
    {
        protected PactHazard(Actor a, Move by, Hue hue, Scale scale) : base(a, by, hue, scale)
        {
        }

        /// <summary>Fair foes of the caller within 'r' tiles of 'at' (a shared list: copy it to keep it).</summary>
        protected List<Actor> Foes(Vector2 at, float r)
        {
            Near.Clear();
            WorldTile t = Combat.TileAt(at);
            if (t == null || !OwnerHere)
            {
                return Near;
            }
            int chunks = r > 8f ? 2 : 1;
            float r2 = r * r;
            foreach (Actor u in Finder.getUnitsFromChunk(t, chunks))
            {
                if (u == null || !u.isAlive() || (u.current_position - at).sqrMagnitude > r2)
                {
                    continue;
                }
                if (!Choreo.FairBlow(A, u, By, out _, out _, true) || Spirits.IsPhantom(u, out Actor ph) && ph != A)
                {
                    continue;
                }
                Near.Add(u);
            }
            return Near;
        }

        /// <summary>A blow from the set piece (an area blow: it may be evaded, never parried). True if it landed.</summary>
        protected bool Blow(Actor u, float mult, Hurt hurt, Vector2 from, float push, float lift = -1f, bool lethal = true, float power = 1f)
        {
            if (u == null || !OwnerHere || !Choreo.FairBlow(A, u, By, out float cm, out bool full, true))
            {
                return false;
            }
            if (Combat.Reach(By, u, true) != Contact.Hit)
            {
                return false;
            }
            HitResult r = Combat.Hit(A, u, mult * cm, lethal, false, 0f, By);
            if (!full)
            {
                hurt = Hurt.Stagger;
            }
            if (u.isAlive() && hurt != Hurt.None && !Moves.Locked(u))
            {
                Vector2 away = u.current_position - from;
                Impact im = Impact.Of(hurt, away.sqrMagnitude > 1e-4f ? away.normalized : Vector2.right, push, power);
                im.Lift = lift;
                im.Owed = MeteorSlam.AtDeathsDoor(u);
                Victims.Hurt(u, A, By, im);
            }
            Victims.Flash(u, Color.white, 0.05f);
            return r.Landed;
        }

        /// <summary>A sprite the set piece holds and steers itself (Kill it when done).</summary>
        protected static Particle Hold(Sprite[] frames, Vector2 pos, float px, FxLayer layer, int order)
        {
            Particle p = Fx.Spawn(frames, pos, px, 999f, layer, order);
            if (p != null)
            {
                p.Held = true;
            }
            return p;
        }

        protected static Particle Hold(Sprite s, Vector2 pos, float px, FxLayer layer, int order)
        {
            Particle p = Fx.Spawn(s, pos, px, 999f, layer, order);
            if (p != null)
            {
                p.Held = true;
            }
            return p;
        }

        protected static void Drop(ref Particle p)
        {
            p?.Kill();
            p = null;
        }

        /// <summary>A soft dark shadow on the ground under something flying 'h' tiles up.</summary>
        protected static void Shadow(Vector2 ground, float px, float h, float size)
        {
            if (!Fx.OnScreen(ground))
            {
                return;
            }
            int r = Mathf.Clamp(Mathf.RoundToInt(size), 1, 30);
            Particle s = Fx.Spawn(Art.Disk(r, Art.Ground, 0.6f), ground, px, 0.05f, FxLayer.Ground, 3);
            s?.Color(new Color(0f, 0f, 0f, Mathf.Clamp01(0.28f - 0.025f * h)));
        }

        /// <summary>Angle in degrees of a direction.</summary>
        protected static float Deg(Vector2 d)
        {
            return Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
        }

        /// <summary>Points a side-view sprite that heads right along 'deg' (mirrored, not upside down, going left).</summary>
        protected static void Aim(Particle p, float deg)
        {
            if (p == null)
            {
                return;
            }
            p.Rot = deg;
            float c = Mathf.Cos(deg * Mathf.Deg2Rad);
            p.SY = c < 0f ? -Mathf.Abs(p.SY) : Mathf.Abs(p.SY);
        }
    }

    // --------------------------------------------------------------------------------- Wisp Lance --

    /// <summary>Wisps fly out of the caller's palm on curving paths and home in on the foe, each a small blow.</summary>
    internal sealed class WispHazard : PactHazard
    {
        private sealed class W
        {
            public Vector2 P, V;
            public float Delay;
            public bool Done;
        }

        private readonly Actor _t;
        private readonly long _tid;
        private readonly float _mult;
        private readonly List<W> _w = new List<W>();

        public WispHazard(Actor a, Move by, Hue hue, Actor target, int n, float mult) : base(a, by, hue, Scale.Light)
        {
            _t = target;
            _tid = target.Sid();
            _mult = mult;
            Vector2 hand = Choreo.BodyAt(a, 0.7f);
            Vector2 to = target.current_position - a.current_position;
            float baseAng = Mathf.Atan2(to.y, to.x);
            for (int i = 0; i < n; i++)
            {
                float ang = baseAng + Mathf.Lerp(-1.6f, 1.6f, n == 1 ? 0.5f : i / (float)(n - 1)) + Random.Range(-0.2f, 0.2f);
                _w.Add(new W { P = hand, V = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * Random.Range(3f, 4.5f), Delay = i * 0.07f });
            }
        }

        public override bool Tick(float dt)
        {
            Age += dt;
            bool alive = _t != null && _t.Sid() == _tid && _t.isAlive();
            bool any = false;
            Vector2 goal = alive ? Choreo.BodyAt(_t, 0.5f) : Vector2.zero;
            foreach (W w in _w)
            {
                if (w.Done)
                {
                    continue;
                }
                any = true;
                if (w.Delay > 0f)
                {
                    w.Delay -= dt;
                    continue;
                }
                if (!alive || Age > 2.4f)
                {
                    w.Done = true;
                    Pop(w.P, 0.5f);
                    continue;
                }
                Vector2 to = goal - w.P;
                float d = to.magnitude;
                float speed = Mathf.Lerp(4f, 15f, Mathf.Clamp01(Age / 0.6f));
                Vector2 want = d > 1e-4f ? to / d * speed : Vector2.zero;
                w.V = Vector2.MoveTowards(w.V, want, 40f * dt);
                w.P += w.V * dt;
                if (Fx.OnScreen(w.P))
                {
                    Fx.Spawn(Art.Disk(2, 1f, 0.3f), w.P, Px, 0.04f, FxLayer.Top, 20)?.Color(Color.white, Fx.WithA(Hue.Main, 0.9f));
                    Particle tr = Fx.Spawn(Art.Pixel, w.P, Px, 0.25f, FxLayer.Top, 19);
                    tr?.Color(Fx.WithA(Hue.Core, 0.9f), Fx.WithA(Hue.Main, 0.6f), Fx.WithA(Hue.Edge, 0f));
                }
                if (d < 0.35f)
                {
                    w.Done = true;
                    Blow(_t, _mult, Hurt.Flinch, w.P - w.V.normalized, 0.15f);
                    Pop(w.P, 1f);
                }
            }
            return any;
        }

        private void Pop(Vector2 at, float k)
        {
            if (!Fx.OnScreen(at))
            {
                return;
            }
            Fx.Glint(at, Px, 0.2f, Color.white, 0.7f * k + 0.3f);
            ChoreoFx.Motes(at, Px, Mathf.RoundToInt(4 * k) + 1, 6f, 0.3f, Color.white, Hue.Main, FxLayer.Top);
        }
    }

    // -------------------------------------------------------------------------------- Hawk Flight --

    /// <summary>Spirit hawks wheel over the caller and stoop on its foes, one dive a blow, until their time is up.</summary>
    internal sealed class HawkHazard : PactHazard
    {
        private sealed class H
        {
            public Vector2 G, From;
            public float Hgt, FromH, T, Cool, Ang, Phase;
            public int St;
            public Actor Target;
            public long TId;
            public Particle P;
        }

        private readonly List<H> _h = new List<H>();
        private readonly float _life;
        private readonly int _level;
        private Vector2 _center;
        private static readonly Color Tint = new Color(0.72f, 1f, 0.9f, 0.92f);

        public HawkHazard(Actor a, Move by, Hue hue, int n, float life, int level) : base(a, by, hue, Scale.Light)
        {
            _life = life;
            _level = level;
            _center = a.current_position;
            for (int i = 0; i < n; i++)
            {
                H h = new H { Phase = i / (float)n * Mathf.PI * 2f, Hgt = 0.3f, G = a.current_position, Cool = 0.6f + i * 0.25f };
                h.P = Hold(PactArt.Hawk, h.G, Px * 0.75f, FxLayer.Top, 24 + i);
                if (h.P != null)
                {
                    h.P.Fps = 10f;
                    h.P.Loop = true;
                    h.P.Color(Tint);
                }
                _h.Add(h);
            }
            Anim.Sound("event:/SFX/UNIQUE/SpawnWhoosh", a.current_tile);
        }

        private Vector2 Orbit(H h, out float height)
        {
            float r = 2.6f + 0.35f * ((int)(h.Phase * 10f) % 2);
            float ang = h.Phase + Age * 1.5f;
            height = 2.3f + 0.3f * Mathf.Sin(Age * 2f + h.Phase);
            return _center + new Vector2(Mathf.Cos(ang) * r, Mathf.Sin(ang) * r * 0.6f);
        }

        public override bool Tick(float dt)
        {
            Age += dt;
            if (OwnerOk)
            {
                _center = Vector2.Lerp(_center, A.current_position, Mathf.Clamp01(dt * 3f));
            }
            bool leaving = Age >= _life || !OwnerOk;
            bool any = false;
            foreach (H h in _h)
            {
                if (h.P == null)
                {
                    continue;
                }
                any = true;
                Vector2 prevG = h.G;
                float prevH = h.Hgt;
                if (leaving && h.St != 3)
                {
                    h.St = 3;
                    h.T = 0f;
                    h.From = h.G;
                    h.FromH = h.Hgt;
                }
                h.T += dt;
                h.Cool -= dt;
                switch (h.St)
                {
                    case 0:
                        {
                            Vector2 o = Orbit(h, out float oh);
                            h.G = Vector2.Lerp(h.G, o, Mathf.Clamp01(dt * 5f));
                            h.Hgt = Mathf.Lerp(h.Hgt, oh, Mathf.Clamp01(dt * 4f));
                            if (h.Cool <= 0f && Age > 0.6f)
                            {
                                Actor t = PickTarget(h);
                                if (t != null)
                                {
                                    h.Target = t;
                                    h.TId = t.Sid();
                                    h.St = 1;
                                    h.T = 0f;
                                    h.From = h.G;
                                    h.FromH = h.Hgt;
                                }
                                else
                                {
                                    h.Cool = 0.4f;
                                }
                            }
                            break;
                        }
                    case 1:
                        {
                            const float Dur = 0.38f;
                            float k = Mathf.Clamp01(h.T / Dur);
                            bool ok = h.Target != null && h.Target.Sid() == h.TId && h.Target.isAlive();
                            Vector2 to = ok ? h.Target.current_position : h.From;
                            h.G = Vector2.Lerp(h.From, to, Anim.OutQuad(k));
                            h.Hgt = Mathf.Lerp(h.FromH, 0.35f, Anim.InQuad(k));
                            if (Fx.OnScreen(h.G))
                            {
                                Particle g = Fx.Spawn(PactArt.Hawk[2], h.G + new Vector2(0f, h.Hgt), Px * 0.75f, 0.14f, FxLayer.Top, 22);
                                if (g != null)
                                {
                                    g.Rot = h.P.Rot;
                                    g.Color(Fx.WithA(Hue.Main, 0.55f), Fx.WithA(Hue.Edge, 0f));
                                }
                            }
                            if (k >= 1f)
                            {
                                if (ok)
                                {
                                    Strike(h);
                                }
                                h.St = 2;
                                h.T = 0f;
                                h.From = h.G;
                                h.FromH = h.Hgt;
                                h.Cool = Random.Range(0.7f, 1.3f) / (0.9f + 0.1f * _level);
                            }
                            break;
                        }
                    case 2:
                        {
                            const float Dur = 0.5f;
                            float k = Mathf.Clamp01(h.T / Dur);
                            Vector2 o = Orbit(h, out float oh);
                            h.G = Vector2.Lerp(h.From, o, Anim.OutCubic(k));
                            h.Hgt = Mathf.Lerp(h.FromH, oh, Anim.OutCubic(k));
                            if (k >= 1f)
                            {
                                h.St = 0;
                            }
                            break;
                        }
                    default:
                        {
                            // away into the sky, fading
                            float k = Mathf.Clamp01(h.T / 0.7f);
                            h.G = h.From + new Vector2(0f, 1.2f * k);
                            h.Hgt = h.FromH + 2.5f * k;
                            h.P.Color(Fx.WithA(Tint, 0.92f * (1f - k)));
                            if (k >= 1f)
                            {
                                Drop(ref h.P);
                                continue;
                            }
                            break;
                        }
                }
                Vector2 vel = (h.G + new Vector2(0f, h.Hgt)) - (prevG + new Vector2(0f, prevH));
                if (vel.sqrMagnitude > 1e-6f)
                {
                    h.Ang = Mathf.LerpAngle(h.Ang, Deg(vel), Mathf.Clamp01(dt * 14f));
                }
                h.P.Pos = h.G + new Vector2(0f, h.Hgt);
                h.P.Rot = h.Ang;
                h.P.Fps = h.St == 1 ? 0f : 10f;
                Shadow(h.G, Px, h.Hgt, 3f);
            }
            return any;
        }

        private Actor PickTarget(H h)
        {
            List<Actor> foes = Foes(_center, 8f);
            if (foes.Count == 0)
            {
                return null;
            }
            // spread out: each hawk goes for one of the nearest few
            foes.Sort((x, y) => (x.current_position - h.G).sqrMagnitude.CompareTo((y.current_position - h.G).sqrMagnitude));
            return foes[Random.Range(0, Mathf.Min(3, foes.Count))];
        }

        private void Strike(H h)
        {
            Actor v = h.Target;
            Vector2 at = Choreo.BodyAt(v, 0.55f);
            Blow(v, 0.32f + 0.08f * _level, Hurt.SnapBack, h.From, 0.3f);
            if (Fx.OnScreen(at))
            {
                Vector2 d = (v.current_position - h.From).normalized;
                Vector2 side = new Vector2(-d.y, d.x);
                float m = 2.4f * Px;
                for (int i = -1; i <= 1; i++)
                {
                    Vector2 o = d * i * 1.2f * Px;
                    Kit.Line(at + o - side * m, at + o + side * m, Px, 0.13f, 1, FxLayer.Top, 21, Color.white, Fx.WithA(Hue.Main, 0.8f), Fx.WithA(Hue.Edge, 0f));
                }
                ChoreoFx.Motes(at, Px, 5, 8f, 0.35f, Color.white, Hue.Main, FxLayer.Top);
            }
            Anim.Sound("event:/SFX/HIT/HitGeneric", v.current_tile);
        }

        public override void Kill()
        {
            foreach (H h in _h)
            {
                Drop(ref h.P);
            }
        }
    }

    // ------------------------------------------------------------------- Pack Command III: the maw --

    /// <summary>A great spirit maw lunges through the commanded foe: a serpent's head of jade light and its body behind it.</summary>
    internal sealed class MawHazard : PactHazard
    {
        private readonly Actor _t;
        private readonly long _tid;
        private readonly float _delay, _mult;
        private Vector2 _from, _to;
        private bool _started, _hit;
        private Particle _head;
        private readonly List<Vector2> _trail = new List<Vector2>();
        private readonly Particle[] _body = new Particle[6];

        public MawHazard(Actor a, Move by, Hue hue, Actor target, float delay, float mult) : base(a, by, hue, Scale.Heavy)
        {
            _t = target;
            _tid = target.Sid();
            _delay = delay;
            _mult = mult;
        }

        public override bool Tick(float dt)
        {
            Age += dt;
            if (Age < _delay)
            {
                return true;
            }
            bool alive = _t != null && _t.Sid() == _tid && _t.isAlive();
            if (!_started)
            {
                if (!alive || !OwnerOk)
                {
                    return false;
                }
                _started = true;
                Vector2 tp = _t.current_position;
                Vector2 d = tp - A.current_position;
                d = d.sqrMagnitude > 0.01f ? d.normalized : Vector2.right;
                _from = tp - d * 5f + new Vector2(0f, 1.6f);
                _to = tp + d * 2.5f;
                _head = Hold(PactArt.SerpentHead, _from, Px * 1.4f, FxLayer.Top, 32);
                for (int i = 0; i < _body.Length; i++)
                {
                    _body[i] = Hold(PactArt.Segment(5 - i / 2), _from, Px * 1.4f, FxLayer.Top, 31 - i);
                }
                if (Fx.OnScreen(_from))
                {
                    SummonCast.Gate(_from - new Vector2(0f, 1.6f), Px, Choreo.KOf(A) * 1.5f, Hue);
                }
                Anim.Sound("event:/SFX/UNIQUE/SpawnWhoosh", A.current_tile);
            }
            float k = Mathf.Clamp01((Age - _delay) / 0.42f);
            Vector2 p = Vector2.Lerp(_from, _to, Anim.InOutSine(k));
            _trail.Insert(0, p);
            if (_trail.Count > 40)
            {
                _trail.RemoveAt(_trail.Count - 1);
            }
            Color body = Color.Lerp(Color.white, Hue.Main, 0.45f);
            float fade = Mathf.Clamp01((1f - k) * 4f);
            if (_head != null)
            {
                _head.Pos = p;
                Aim(_head, Deg(_to - _from));
                _head.Color(Fx.WithA(body, 0.95f * fade + 0.05f));
            }
            for (int i = 0; i < _body.Length; i++)
            {
                if (_body[i] == null)
                {
                    continue;
                }
                int idx = Mathf.Min(_trail.Count - 1, (i + 1) * 2);
                _body[i].Pos = _trail[idx];
                _body[i].Rot = Deg(_to - _from);
                _body[i].Color(Fx.WithA(body, (0.85f - 0.1f * i) * fade));
            }
            if (!_hit && alive && k >= 0.55f)
            {
                _hit = true;
                Vector2 at = Choreo.BodyAt(_t, 0.5f);
                Blow(_t, _mult, Hurt.Launch, _from, 2.5f, 1.5f, true, 1.5f);
                if (Fx.OnScreen(at))
                {
                    DuelFx.Starburst(at, Px, 1.1f, Color.white, Hue.Main, Hue.Edge, 0.14f);
                    Fx.Ring(at, Px, 0.4f, 2f, 18f * K, 2, 1, FxLayer.Top, 22, 1f, 2f, Color.white, Fx.WithA(Hue.Main, 0.7f), Fx.WithA(Hue.Edge, 0f));
                }
                Anim.Sound("event:/SFX/OTHER/Punch", _t.current_tile);
            }
            if (k >= 1f)
            {
                Kill();
                return false;
            }
            return true;
        }

        public override void Kill()
        {
            Drop(ref _head);
            for (int i = 0; i < _body.Length; i++)
            {
                Drop(ref _body[i]);
            }
        }
    }

    // ------------------------------------------------------------------------------ Phoenix Rite --

    /// <summary>The phoenix: it rises, wheels, stoops on the thickest knot of foes (a burst of flame), climbs, again; then away in embers.</summary>
    internal sealed class PhoenixHazard : PactHazard
    {
        private enum St
        {
            Rise,
            Wheel,
            Dive,
            Climb,
            Away,
        }

        private readonly int _level;
        private readonly int _dives;
        private int _done;
        private St _st;
        private float _t;
        private Vector2 _g, _from, _to;
        private float _h, _fromH, _ang;
        private Particle _p;
        private Vector2 _home;
        private float _ember;

        public PhoenixHazard(Actor a, Move by, Hue hue, int level, Actor target) : base(a, by, hue, Scale.Heavy)
        {
            _level = level;
            _dives = level + 1;
            _home = a.current_position;
            _g = a.current_position + new Vector2(a.flip ? 1f : -1f, 0f);
            _h = 0.2f;
            _p = Hold(PactArt.Phoenix, _g, Px * 0.85f, FxLayer.Top, 34);
            if (_p != null)
            {
                _p.Fps = 9f;
                _p.Loop = true;
            }
            SummonCast.Gate(_g, Px, Choreo.KOf(a) * 1.6f, Hue);
            Anim.Sound("event:/SFX/EXPLOSIONS/ExplosionBig", a.current_tile);
        }

        private Vector2 WheelPoint(out float h)
        {
            float ang = Age * 1.6f;
            h = 3.6f + 0.4f * Mathf.Sin(Age * 1.3f);
            return _home + new Vector2(Mathf.Cos(ang) * 4f, Mathf.Sin(ang) * 2.4f);
        }

        public override bool Tick(float dt)
        {
            Age += dt;
            _t += dt;
            if (OwnerOk)
            {
                _home = Vector2.Lerp(_home, A.current_position, Mathf.Clamp01(dt * 1.5f));
            }
            Vector2 prev = _g + new Vector2(0f, _h);
            switch (_st)
            {
                case St.Rise:
                    {
                        float k = Mathf.Clamp01(_t / 0.7f);
                        Vector2 w = WheelPoint(out float wh);
                        _g = Vector2.Lerp(_g, w, Mathf.Clamp01(dt * 2.5f));
                        _h = Mathf.Lerp(0.2f, wh, Anim.OutCubic(k));
                        if (k >= 1f)
                        {
                            Go(St.Wheel);
                        }
                        break;
                    }
                case St.Wheel:
                    {
                        Vector2 w = WheelPoint(out float wh);
                        _g = Vector2.Lerp(_g, w, Mathf.Clamp01(dt * 3f));
                        _h = Mathf.Lerp(_h, wh, Mathf.Clamp01(dt * 3f));
                        if (_t >= 0.9f)
                        {
                            if (!OwnerOk || _done >= _dives || !PickPoint(out _to))
                            {
                                Go(St.Away);
                            }
                            else
                            {
                                _from = _g;
                                _fromH = _h;
                                Go(St.Dive);
                            }
                        }
                        break;
                    }
                case St.Dive:
                    {
                        float k = Mathf.Clamp01(_t / 0.45f);
                        _g = Vector2.Lerp(_from, _to, Anim.InOutSine(k));
                        _h = Mathf.Lerp(_fromH, 0.25f, Anim.InQuad(k));
                        if (k >= 1f)
                        {
                            Burst(_to);
                            _done++;
                            _from = _g;
                            _fromH = _h;
                            Go(St.Climb);
                        }
                        break;
                    }
                case St.Climb:
                    {
                        float k = Mathf.Clamp01(_t / 0.65f);
                        Vector2 w = WheelPoint(out float wh);
                        _g = Vector2.Lerp(_from, w, Anim.OutCubic(k));
                        _h = Mathf.Lerp(_fromH, wh, Anim.OutCubic(k));
                        if (k >= 1f)
                        {
                            Go(St.Wheel);
                        }
                        break;
                    }
                default:
                    {
                        float k = Mathf.Clamp01(_t / 0.9f);
                        _h += dt * 5f;
                        _g += new Vector2(0f, dt * 1.5f);
                        if (_p != null)
                        {
                            _p.Color(Fx.WithA(Color.white, 1f - k));
                        }
                        if (k >= 1f)
                        {
                            // a last rain of embers where it vanished
                            Vector2 at = _g + new Vector2(0f, _h);
                            if (Fx.OnScreen(at))
                            {
                                for (int i = 0; i < Fx.Count(18); i++)
                                {
                                    Kit.Ember(at + Random.insideUnitCircle * 1.2f, Px, Random.Range(0.6f, 1.2f), new Vector2(Random.Range(-1.5f, 1.5f), Random.Range(-2f, 0.5f)), PactArt.Fire(Random.Range(0.1f, 0.6f)));
                                }
                            }
                            Kill();
                            return false;
                        }
                        break;
                    }
            }
            Vector2 now = _g + new Vector2(0f, _h);
            Vector2 vel = now - prev;
            if (vel.sqrMagnitude > 1e-6f)
            {
                _ang = Mathf.LerpAngle(_ang, Deg(vel), Mathf.Clamp01(dt * 10f));
            }
            if (_p != null)
            {
                _p.Pos = now;
                _p.Rot = _ang;
                _p.Fps = _st == St.Dive ? 18f : 9f;
            }
            Shadow(_g, Px, _h, 6f);
            _ember -= dt;
            if (_ember <= 0f && Fx.OnScreen(now))
            {
                _ember = 0.03f;
                Vector2 back = vel.sqrMagnitude > 1e-6f ? -vel.normalized : Vector2.down;
                Kit.Ember(now + back * 0.6f + Random.insideUnitCircle * 0.4f, Px, Random.Range(0.35f, 0.7f), back * Random.Range(0.5f, 2f) + new Vector2(0f, -0.5f), PactArt.Fire(Random.Range(0.1f, 0.7f)));
                Particle glow = Fx.Spawn(Art.Disk(6, Art.Ground, 0.8f), _g, Px, 0.06f, FxLayer.Ground, 4);
                glow?.Color(new Color(1f, 0.6f, 0.2f, Mathf.Clamp01(0.3f - 0.04f * _h)));
            }
            return true;
        }

        private void Go(St st)
        {
            _st = st;
            _t = 0f;
        }

        /// <summary>The thickest knot of foes within ten tiles of its caller.</summary>
        private bool PickPoint(out Vector2 at)
        {
            at = Vector2.zero;
            List<Actor> foes = new List<Actor>(Foes(_home, 10f));
            if (foes.Count == 0)
            {
                return false;
            }
            int best = -1;
            foreach (Actor u in foes)
            {
                int n = 0;
                foreach (Actor o in foes)
                {
                    if ((o.current_position - u.current_position).sqrMagnitude < 4.4f)
                    {
                        n++;
                    }
                }
                if (n > best)
                {
                    best = n;
                    at = u.current_position;
                }
            }
            return true;
        }

        private void Burst(Vector2 at)
        {
            float r = 1.8f + 0.25f * _level;
            foreach (Actor u in new List<Actor>(Foes(at, r)))
            {
                if (Blow(u, 0.9f + 0.25f * _level, Hurt.Launch, at, 1.6f, 1f, true, 1.2f) && u.isAlive())
                {
                    try
                    {
                        u.addStatusEffect("burning");
                    }
                    catch
                    {
                        // (a creature that can't burn)
                    }
                }
            }
            if (Fx.OnScreen(at))
            {
                DuelFx.Starburst(at + new Vector2(0f, 0.4f), Px, r, new Color(1f, 0.98f, 0.85f, 1f), new Color(1f, 0.6f, 0.15f, 1f), new Color(0.85f, 0.2f, 0.1f, 1f), 0.16f);
                Fx.Ring(at, Px, 0.45f, 2f, r * 10f, 3, 1, FxLayer.Ground, 6, Art.Ground, 2f, new Color(1f, 0.9f, 0.6f, 1f), new Color(1f, 0.45f, 0.1f, 0.7f), new Color(0.6f, 0.1f, 0.05f, 0f));
                Kit.Crater(at, Px * 1.2f, Combat.TileAt(at), true, 3f, false, new Color(1f, 0.5f, 0.15f, 1f));
                for (int i = 0; i < Fx.Count(16); i++)
                {
                    float ang = Random.value * Mathf.PI * 2f;
                    Kit.Ember(at, Px, Random.Range(0.4f, 0.9f), new Vector2(Mathf.Cos(ang), Mathf.Sin(ang) * 0.6f) * Random.Range(2f, 5f) + new Vector2(0f, 2f), PactArt.Fire(Random.Range(0.05f, 0.6f)));
                }
            }
            Anim.Sound("event:/SFX/EXPLOSIONS/ExplosionBig", Combat.TileAt(at));
        }

        public override void Kill()
        {
            Drop(ref _p);
        }
    }

    // ------------------------------------------------------------------------------ Spirit Storm --

    /// <summary>A whirl of spirit hawks and wisps round the caller: whoever comes near is cut again and again.</summary>
    internal sealed class StormHazard : PactHazard
    {
        private static readonly HashSet<long> _eyes = new HashSet<long>();

        /// <summary>Is this summoner in the eye of its storm (its spirits guard it more surely)?</summary>
        public static bool InEye(Actor a)
        {
            return a != null && _eyes.Count > 0 && _eyes.Contains(a.Sid());
        }

        private readonly int _level;
        private readonly float _life;
        private readonly Particle[] _o;
        private float _beat, _arc;

        public StormHazard(Actor a, Move by, Hue hue, int level) : base(a, by, hue, Scale.Heavy)
        {
            _level = level;
            _life = 6f + level;
            _o = new Particle[10 + 2 * level];
            for (int i = 0; i < _o.Length; i++)
            {
                _o[i] = i % 2 == 0 ? Hold(PactArt.Hawk, a.current_position, Px * 0.55f, FxLayer.Top, 22) : Hold(Art.Disk(1, 1f, 0.3f), a.current_position, Px, FxLayer.Top, 21);
                if (_o[i] != null)
                {
                    _o[i].Fps = 12f;
                    _o[i].Loop = true;
                }
            }
            _eyes.Add(a.Sid());
            Anim.Sound("event:/SFX/UNIQUE/SpawnWhoosh", a.current_tile);
        }

        private float Radius => 2.2f + 0.2f * _level;

        public override bool Tick(float dt)
        {
            Age += dt;
            if (!OwnerOk || Age >= _life + 0.6f)
            {
                Kill();
                return false;
            }
            bool ending = Age >= _life;
            float spread = ending ? 1f + (Age - _life) * 4f : Mathf.Clamp01(Age / 0.4f);
            float fade = ending ? 1f - (Age - _life) / 0.6f : 1f;
            Vector2 c = A.current_position;
            float r = Radius * spread;
            for (int i = 0; i < _o.Length; i++)
            {
                Particle p = _o[i];
                if (p == null)
                {
                    continue;
                }
                float ang = Age * 3.2f + i / (float)_o.Length * Mathf.PI * 2f;
                float rr = r * (0.85f + 0.15f * Mathf.Sin(Age * 4f + i));
                float h = 0.5f + 0.9f * (0.5f + 0.5f * Mathf.Sin(Age * 2.3f + i * 1.7f));
                Vector2 g = c + new Vector2(Mathf.Cos(ang) * rr, Mathf.Sin(ang) * rr * 0.6f);
                p.Pos = g + new Vector2(0f, h);
                p.Rot = ang * Mathf.Rad2Deg + 90f;
                p.Color(Fx.WithA(i % 2 == 0 ? new Color(0.72f, 1f, 0.9f, 1f) : new Color(0.88f, 1f, 0.95f, 1f), 0.9f * fade));
                if (i % 2 == 1 && Fx.OnScreen(p.Pos))
                {
                    Particle tr = Fx.Spawn(Art.Pixel, p.Pos, Px, 0.2f, FxLayer.Top, 20);
                    tr?.Color(Fx.WithA(Hue.Main, 0.8f * fade), Fx.WithA(Hue.Edge, 0f));
                }
            }
            _arc -= dt;
            if (_arc <= 0f && Fx.OnScreen(c) && !ending)
            {
                _arc = 0.06f;
                int ar = Mathf.Clamp(Mathf.RoundToInt(Radius * 10f * Random.Range(0.7f, 1.05f)), 6, 60);
                Particle a = Fx.Spawn(Art.Arc(ar, Art.Ground, 70f, -60f, 1), c + new Vector2(0f, Random.Range(0.2f, 1.2f)), Px, 0.18f, FxLayer.Top, 19);
                if (a != null)
                {
                    a.Rot = Random.Range(0f, 360f);
                    a.Spin = 900f;
                    a.Color(Fx.WithA(Color.white, 0.7f), Fx.WithA(Hue.Main, 0.5f), Fx.WithA(Hue.Edge, 0f));
                }
            }
            _beat -= dt;
            if (_beat <= 0f && !ending)
            {
                _beat = 0.35f;
                foreach (Actor u in new List<Actor>(Foes(c, Radius + 0.5f)))
                {
                    Blow(u, 0.22f + 0.06f * _level, Hurt.SnapBack, c, 0.45f);
                    if (Fx.OnScreen(u.current_position))
                    {
                        Vector2 at = Choreo.BodyAt(u, 0.55f);
                        Kit.Line(at + new Vector2(-2f, 1f) * Px, at + new Vector2(2f, -1f) * Px, Px, 0.12f, 1, FxLayer.Top, 21, Color.white, Fx.WithA(Hue.Main, 0f));
                    }
                }
            }
            return true;
        }

        public override void Kill()
        {
            for (int i = 0; i < _o.Length; i++)
            {
                Drop(ref _o[i]);
            }
            if (A != null)
            {
                _eyes.Remove(AId);
            }
        }
    }

    // ------------------------------------------------------------------------- Celestial Serpent --

    /// <summary>
    /// The celestial serpent: out of a ring of light in the sky, through the battle along its foes (its
    /// body throws whatever it passes over low), lightning on whoever is near its head, then it rears
    /// up over the thickest of them and dives into the ground.
    /// </summary>
    internal sealed class SerpentHazard : PactHazard
    {
        private enum St
        {
            Pour,
            Coil,
            Rear,
            Dive,
            Fade,
        }

        private readonly int _level;
        private readonly float _life;
        private readonly List<Vector2> _ways = new List<Vector2>();
        private readonly List<float> _wayH = new List<float>();
        private int _way;
        private St _st;
        private float _t;
        private Vector2 _g, _vel, _diveAt;
        private float _h;
        private readonly List<Vector3> _trail = new List<Vector3>();
        private Particle _head, _tail;
        private readonly Particle[] _seg;
        private float _bolt, _spark;
        private readonly HashSet<long> _passHit = new HashSet<long>();
        private static readonly Color Gold = new Color(1f, 0.9f, 0.55f, 1f);
        private Hue _gold;

        public SerpentHazard(Actor a, Move by, int level, Actor target) : base(a, by, Hue.For(a, School.SpiritPact, level), Scale.Heavy)
        {
            _level = level;
            _life = 8f + level;
            _gold = Hue;
            _gold.Main = Gold;
            _gold.Core = Color.white;
            _gold.Edge = new Color(1f, 0.7f, 0.3f, 1f);
            Vector2 tp = target != null && target.isAlive() ? target.current_position : a.current_position + new Vector2(a.flip ? 5f : -5f, 0f);
            Vector2 d = (tp - a.current_position).sqrMagnitude > 0.01f ? (tp - a.current_position).normalized : Vector2.right;
            _g = a.current_position - d * 4f + new Vector2(0f, 2f);
            _h = 7f;
            _vel = d * 4f;
            Plan(tp);
            _seg = new Particle[14 + 4 * level];
            _head = Hold(PactArt.SerpentHead, _g, Px * 1.7f, FxLayer.Top, 40);
            for (int i = 0; i < _seg.Length; i++)
            {
                int r = Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(6f, 2.5f, i / (float)_seg.Length)), 2, 8);
                _seg[i] = Hold(PactArt.Segment(r), _g, Px * 1.7f, FxLayer.Top, 39 - Mathf.Min(i, 30));
            }
            _tail = Hold(PactArt.SerpentTail, _g, Px * 1.5f, FxLayer.Top, 8);
            Portal(_g + new Vector2(0f, _h));
            Anim.Sound("event:/SFX/EXPLOSIONS/ExplosionBig", a.current_tile);
        }

        /// <summary>Its course: through the knots of foes, round its caller, and back over the thickest.</summary>
        private void Plan(Vector2 first)
        {
            _ways.Clear();
            _wayH.Clear();
            List<Actor> foes = new List<Actor>(Foes(A.current_position, 14f));
            _ways.Add(first);
            _wayH.Add(1.2f);
            List<Vector2> picked = new List<Vector2> { first };
            for (int i = 0; i < 3 && foes.Count > 0; i++)
            {
                Actor best = null;
                float bestD = 0f;
                foreach (Actor u in foes)
                {
                    float near = float.MaxValue;
                    foreach (Vector2 p in picked)
                    {
                        near = Mathf.Min(near, (u.current_position - p).sqrMagnitude);
                    }
                    if (near > bestD)
                    {
                        bestD = near;
                        best = u;
                    }
                }
                if (best == null || bestD < 4f)
                {
                    break;
                }
                picked.Add(best.current_position);
                _ways.Add(best.current_position);
                _wayH.Add(1.1f);
            }
            // a loop round its caller, high
            Vector2 c = A.current_position;
            _ways.Add(c + new Vector2(3.5f, 1.5f));
            _wayH.Add(2.6f);
            _ways.Add(c + new Vector2(-3.5f, 2f));
            _wayH.Add(2.4f);
        }

        private void Portal(Vector2 at)
        {
            if (!Fx.OnScreen(at))
            {
                return;
            }
            Particle s = Fx.Spawn(ChoreoArt.Sigil(Mathf.RoundToInt(16f * K)), at, Px * 1.5f, 1.6f, FxLayer.Top, 15);
            if (s != null)
            {
                s.Color(Fx.WithA(Color.white, 0f), Fx.WithA(Color.white, 0.95f), Fx.WithA(Gold, 0.9f), Fx.WithA(_gold.Edge, 0f));
                s.Spin = 60f;
            }
            Kit.Flash(at, Px, Mathf.RoundToInt(24f * K), 0.4f, Fx.WithA(Color.white, 0.8f));
            Fx.Ring(at, Px, 0.7f, 4f, 30f * K, 3, 1, FxLayer.Top, 16, 1f, 2f, Color.white, Fx.WithA(Gold, 0.8f), Fx.WithA(_gold.Edge, 0f));
        }

        public override bool Tick(float dt)
        {
            Age += dt;
            _t += dt;
            if (!OwnerHere)
            {
                Kill();
                return false;
            }
            float speed = 9f + 1f * _level;
            switch (_st)
            {
                case St.Pour:
                case St.Coil:
                    {
                        Vector2 goal = _way < _ways.Count ? _ways[_way] : _g;
                        float goalH = _way < _wayH.Count ? _wayH[_way] : 2f;
                        Vector2 to = goal - _g;
                        float d = to.magnitude;
                        Vector2 want = d > 0.01f ? to / d * speed : _vel;
                        _vel = Vector3.RotateTowards(_vel, want, 4.2f * dt, speed * 3f * dt);
                        _vel = _vel.normalized * speed;
                        _g += _vel * dt;
                        _h = Mathf.MoveTowards(_h, goalH, 4f * dt);
                        if (d < 1.4f)
                        {
                            _way++;
                            _passHit.Clear();
                            _st = St.Coil;
                        }
                        if (_way >= _ways.Count || Age >= _life - 1.6f)
                        {
                            PickDive();
                            Go(St.Rear);
                        }
                        Sweep();
                        Lightning(dt);
                        break;
                    }
                case St.Rear:
                    {
                        // up over the thickest of them, head turning down
                        Vector2 goal = _diveAt + new Vector2(0f, 0.5f);
                        _g = Vector2.MoveTowards(_g, goal, speed * 0.8f * dt);
                        _h = Mathf.MoveTowards(_h, 6f, 6f * dt);
                        _vel = Vector2.Lerp(_vel, new Vector2(0f, 1f) * speed * 0.3f, dt * 4f);
                        if (_t >= 0.9f)
                        {
                            Go(St.Dive);
                        }
                        break;
                    }
                case St.Dive:
                    {
                        float k = Mathf.Clamp01(_t / 0.3f);
                        _g = Vector2.MoveTowards(_g, _diveAt, speed * 2f * dt);
                        _h = Mathf.Lerp(6f, 0f, Anim.InQuad(k));
                        _vel = new Vector2(0f, -speed);
                        if (k >= 1f)
                        {
                            Crash();
                            Go(St.Fade);
                        }
                        break;
                    }
                default:
                    {
                        float k = Mathf.Clamp01(_t / 0.7f);
                        Paint(1f - k);
                        if (k >= 1f)
                        {
                            Kill();
                            return false;
                        }
                        return true;
                    }
            }
            _trail.Insert(0, new Vector3(_g.x, _g.y, _h));
            if (_trail.Count > 400)
            {
                _trail.RemoveAt(_trail.Count - 1);
            }
            Paint(Mathf.Clamp01(Age / 0.4f));
            return true;
        }

        private void Go(St st)
        {
            _st = st;
            _t = 0f;
        }

        /// <summary>Draws the serpent along its trail: the head, the segments every so far behind, the tail.</summary>
        private void Paint(float alpha)
        {
            Vector2 head = _g + new Vector2(0f, _h);
            Vector2 headDir = _vel + new Vector2(0f, 0f);
            if (_head != null)
            {
                _head.Pos = head;
                Aim(_head, Deg(headDir.sqrMagnitude > 1e-4f ? headDir : Vector2.right));
                _head.Color(Fx.WithA(Color.Lerp(Gold, Color.white, 0.35f), alpha));
            }
            float spacing = 0.42f * Mathf.Max(1f, K);
            float acc = 0f;
            int ti = 0;
            Vector3 prev = _trail.Count > 0 ? _trail[0] : new Vector3(_g.x, _g.y, _h);
            for (int i = 0; i <= _seg.Length; i++)
            {
                float want = spacing * (i + 1.3f);
                while (ti + 1 < _trail.Count && acc + Vector2.Distance(_trail[ti], _trail[ti + 1]) < want)
                {
                    acc += Vector2.Distance(_trail[ti], _trail[ti + 1]);
                    ti++;
                }
                Vector3 p = ti < _trail.Count ? _trail[ti] : prev;
                Vector3 q = ti + 1 < _trail.Count ? _trail[ti + 1] : p;
                Vector2 pos = new Vector2(p.x, p.y + p.z);
                Vector2 dir = new Vector2(p.x - q.x, p.y + p.z - q.y - q.z);
                Particle s = i < _seg.Length ? _seg[i] : _tail;
                if (s != null)
                {
                    s.Pos = pos;
                    if (dir.sqrMagnitude > 1e-6f)
                    {
                        if (i < _seg.Length)
                        {
                            Aim(s, Deg(dir));
                        }
                        else
                        {
                            s.Rot = Deg(dir);
                        }
                    }
                    float shade = Mathf.Lerp(1f, 0.82f, i / (float)_seg.Length);
                    s.Color(Fx.WithA(Gold * shade + new Color(0f, 0f, 0f, 1f), alpha * 0.98f));
                }
                if (i % 3 == 0)
                {
                    Shadow(new Vector2(p.x, p.y), Px, p.z, 4f);
                }
                prev = p;
            }
            _spark -= Time.deltaTime;
            if (_spark <= 0f && alpha > 0.5f && Fx.OnScreen(head))
            {
                _spark = 0.05f;
                Vector3 r = _trail.Count > 0 ? _trail[Random.Range(0, Mathf.Min(_trail.Count, 120))] : new Vector3(_g.x, _g.y, _h);
                Fx.Glint(new Vector2(r.x, r.y + r.z) + Random.insideUnitCircle * 0.4f, Px, 0.3f, Color.white, Random.Range(0.6f, 1.1f));
            }
        }

        /// <summary>Whatever its head passes over low is thrown (once a stretch of its course).</summary>
        private void Sweep()
        {
            if (_h > 2.8f)
            {
                return;
            }
            float r = 1.4f;
            foreach (Actor u in new List<Actor>(Foes(_g, r)))
            {
                if (_passHit.Contains(u.Sid()))
                {
                    continue;
                }
                _passHit.Add(u.Sid());
                Vector2 side = u.current_position - _g;
                Blow(u, 1f + 0.2f * _level, Hurt.Launch, _g - _vel.normalized * 0.5f, 2.2f, 1.6f, true, 1.4f);
                if (Fx.OnScreen(u.current_position))
                {
                    DuelFx.Starburst(Choreo.BodyAt(u, 0.5f), Px, 0.8f, Color.white, Gold, _gold.Edge, 0.1f);
                }
            }
        }

        private void Lightning(float dt)
        {
            _bolt -= dt;
            if (_bolt > 0f)
            {
                return;
            }
            _bolt = 0.7f - 0.1f * _level;
            List<Actor> foes = Foes(_g, 7f);
            if (foes.Count == 0)
            {
                return;
            }
            Actor v = foes[Random.Range(0, foes.Count)];
            Vector2 from = _g + new Vector2(0f, _h);
            Vector2 to = Choreo.BodyAt(v, 0.5f);
            Vector2 d = to - from;
            if (Fx.OnScreen(to) || Fx.OnScreen(from))
            {
                int len = Mathf.Clamp(Mathf.RoundToInt(d.magnitude / Px), 4, 120);
                Particle b = Fx.Spawn(ChoreoArt.Bolt(len, Random.Range(0, 8)), from, Px, 0.18f, FxLayer.Top, 26);
                if (b != null)
                {
                    b.Rot = Deg(d);
                    b.Color(Color.white, Fx.WithA(Gold, 0.9f), Fx.WithA(_gold.Edge, 0f));
                }
                Kit.Flash(to, Px, 6, 0.12f, Fx.WithA(Color.white, 0.8f));
            }
            Blow(v, 0.55f + 0.1f * _level, Hurt.Knockdown, from, 0.4f);
            Anim.Sound("event:/SFX/HIT/HitGeneric", v.current_tile);
        }

        private void PickDive()
        {
            List<Actor> foes = new List<Actor>(Foes(A.current_position, 14f));
            _diveAt = A.current_position + new Vector2(A.flip ? 3f : -3f, 0f);
            int best = -1;
            foreach (Actor u in foes)
            {
                int n = 0;
                foreach (Actor o in foes)
                {
                    if ((o.current_position - u.current_position).sqrMagnitude < 9f)
                    {
                        n++;
                    }
                }
                if (n > best)
                {
                    best = n;
                    _diveAt = u.current_position;
                }
            }
        }

        private void Crash()
        {
            float r = 3.2f + 0.3f * _level;
            foreach (Actor u in new List<Actor>(Foes(_diveAt, r)))
            {
                Blow(u, 2.2f + 0.4f * _level, Hurt.Launch, _diveAt, 3.2f, 2.4f, true, 2f);
            }
            if (Fx.OnScreen(_diveAt))
            {
                Kit.Flash(_diveAt, Px, Mathf.RoundToInt(40f * K), 0.35f, Fx.WithA(Color.white, 0.9f));
                DuelFx.Starburst(_diveAt + new Vector2(0f, 0.5f), Px, r, Color.white, Gold, _gold.Edge, 0.2f);
                Kit.Shockwave(_diveAt, Px, 2f, r * 12f, 0.6f, Fx.WithA(Gold, 0.85f), 3);
                Kit.Crater(_diveAt, Px * 2f, Combat.TileAt(_diveAt), true, 4f, false, Gold);
                ChoreoFx.Motes(_diveAt + new Vector2(0f, 1f), Px, 30, 30f * K, 0.9f, Color.white, Gold, FxLayer.Top);
            }
            Anim.Sound("event:/SFX/EXPLOSIONS/ExplosionBig", Combat.TileAt(_diveAt));
        }

        public override void Kill()
        {
            Drop(ref _head);
            Drop(ref _tail);
            for (int i = 0; i < _seg.Length; i++)
            {
                if (_seg[i] != null && Fx.OnScreen(_seg[i].Pos) && i % 2 == 0)
                {
                    ChoreoFx.Motes(_seg[i].Pos, Px, 3, 6f, 0.5f, Color.white, Gold, FxLayer.Top);
                }
                Drop(ref _seg[i]);
            }
        }
    }

    // ------------------------------------------------------------------------------- Night Parade --

    /// <summary>The night parade: spirit beasts out of the light behind the caller, thundering across the battle in a band.</summary>
    internal sealed class ParadeHazard : PactHazard
    {
        private static readonly string[] Kinds = { "wolf", "bear", "rhino", "buffalo", "hyena", "fox", "wolf", "bear" };
        private static readonly SpiritLook Night = MakeNight();

        private static SpiritLook MakeNight()
        {
            SpiritLook l = SpiritLook.Of(new Color(0.55f, 0.6f, 1f, 1f), new Color(0.85f, 0.88f, 1f, 1f), 0.82f);
            l.MoteEvery = 0.15f;
            return l;
        }

        private sealed class Runner
        {
            public Spirit S;
            public Vector2 From, To;
            public float Delay, Dur, T;
            public bool Started;
            public readonly HashSet<long> Hit = new HashSet<long>();
        }

        private readonly List<Runner> _r = new List<Runner>();
        private readonly Dictionary<long, int> _hits = new Dictionary<long, int>();
        private readonly Vector2 _dir;
        private readonly float _blow;
        private float _lantern;
        private readonly Vector2 _origin;

        public ParadeHazard(Actor a, Move by, Hue hue, int level, Vector2 dir) : base(a, by, hue, Scale.Heavy)
        {
            _dir = dir.sqrMagnitude > 0.01f ? dir.normalized : Vector2.right;
            _blow = Pact.Blow(a) * (0.9f + 0.15f * level);
            Vector2 perp = new Vector2(-_dir.y, _dir.x);
            _origin = a.current_position - _dir * 2.5f;
            int n = level == 1 ? 12 : level == 2 ? 16 : 20;
            for (int i = 0; i < n; i++)
            {
                Vector2 from = _origin + perp * Random.Range(-3.6f, 3.6f) - _dir * Random.Range(0f, 2.5f);
                from = Combat.Clamp(from);
                _r.Add(new Runner { From = from, To = Combat.Clamp(from + _dir * Random.Range(15f, 18f)), Delay = Random.Range(0f, 0.7f), Dur = Random.Range(1.3f, 1.7f) });
            }
            SummonCast.Gate(_origin, Px, Choreo.KOf(a) * 2.2f, Hue);
            Anim.Sound("event:/SFX/EXPLOSIONS/ExplosionBig", a.current_tile);
        }

        public override bool Tick(float dt)
        {
            Age += dt;
            if (!OwnerHere)
            {
                Kill();
                return false;
            }
            bool any = false;
            foreach (Runner r in _r)
            {
                if (r.Delay > 0f)
                {
                    r.Delay -= dt;
                    any = true;
                    continue;
                }
                if (!r.Started)
                {
                    r.Started = true;
                    r.S = Spawn(r.From);
                    if (r.S == null)
                    {
                        continue;
                    }
                }
                if (r.S == null || !r.S.Valid)
                {
                    continue;
                }
                any = true;
                r.T += dt;
                float k = Mathf.Clamp01(r.T / r.Dur);
                Vector2 p = Vector2.Lerp(r.From, r.To, k);
                if (Moves.TryGet(r.S.A, out Move m) && m is Stampede st)
                {
                    st.Pose.Ground = p;
                    st.Pose.FaceRight = _dir.x >= 0f;
                }
                Trample(r, p);
                if (k >= 1f && !r.S.Leaving)
                {
                    Spirits.Release(r.S, 0.4f);
                }
            }
            _lantern -= dt;
            if (_lantern <= 0f && Age < 2.6f && Fx.OnScreen(_origin))
            {
                // lanterns of the parade drifting above it
                _lantern = 0.08f;
                Vector2 perp = new Vector2(-_dir.y, _dir.x);
                Vector2 at = _origin + _dir * Random.Range(0f, 14f) + perp * Random.Range(-3.5f, 3.5f) + new Vector2(0f, Random.Range(1.2f, 2.4f));
                Particle l = Fx.Spawn(Art.Disk(2, 1f, 0.3f), at, Px, Random.Range(0.8f, 1.4f), FxLayer.Top, 18);
                l?.Moving(_dir * 0.8f + new Vector2(0f, 0.3f), 0f, 0.5f).Color(Fx.WithA(new Color(1f, 0.8f, 0.4f, 1f), 0f), new Color(1f, 0.85f, 0.5f, 0.95f), Fx.WithA(new Color(1f, 0.5f, 0.2f, 1f), 0f));
            }
            return any || Age < 1f;
        }

        private Spirit Spawn(Vector2 at)
        {
            WorldTile tile = Combat.TileAt(at);
            if (tile == null)
            {
                return null;
            }
            string kind = Kinds[Random.Range(0, Kinds.Length)];
            Actor u;
            try
            {
                u = World.world.units.spawnNewUnit(kind, tile, false, false, 0f, null, false, true);
            }
            catch
            {
                return null;
            }
            if (u == null)
            {
                return null;
            }
            u.setKingdom(A.kingdom);
            u.data.name = Locale.Get("sakuga_spirit_parade");
            Spirit s = Spirits.Bind(u, A, Night, 4f, 50f);
            s.Tag = this;
            Moves.Start(new Stampede(u, kind == "rhino" || kind == "buffalo" || kind == "bear" ? 1.35f : 1.1f));
            return s;
        }

        /// <summary>Each beast tramples each foe it runs over once; no foe is trampled more than three times in all.</summary>
        private void Trample(Runner r, Vector2 p)
        {
            WorldTile tile = Combat.TileAt(p);
            if (tile == null)
            {
                return;
            }
            foreach (Actor u in Finder.getUnitsFromChunk(tile, 1))
            {
                if (u == null || !u.isAlive() || r.Hit.Contains(u.Sid()) || (u.current_position - p).sqrMagnitude > 0.81f)
                {
                    continue;
                }
                if (!Choreo.FairBlow(A, u, By, out _, out _, true) || Spirits.Is(u))
                {
                    continue;
                }
                r.Hit.Add(u.Sid());
                _hits.TryGetValue(u.Sid(), out int n);
                if (n >= 3)
                {
                    continue;
                }
                _hits[u.Sid()] = n + 1;
                if (Combat.Reach(By, u, true) != Contact.Hit)
                {
                    continue;
                }
                Combat.Hit(r.S.A, u, 0f, true, true, _blow, null);
                if (u.isAlive() && !Moves.Locked(u))
                {
                    Vector2 side = u.current_position - p;
                    Vector2 throwDir = (_dir + side.normalized * 0.8f).normalized;
                    Combat.LaunchDir(u, throwDir, 2f, 0.7f, 540f);
                }
                if (Fx.OnScreen(u.current_position))
                {
                    Fx.HitSpark(Choreo.BodyAt(u, 0.5f), Px, 3, _dir, 5);
                }
            }
        }

        public override void Kill()
        {
            foreach (Runner r in _r)
            {
                if (r.S != null && !r.S.Leaving)
                {
                    Spirits.Release(r.S, 0.3f);
                }
            }
        }
    }

    /// <summary>A beast of the night parade at full gallop (its course is steered by ParadeHazard).</summary>
    internal sealed class Stampede : Move
    {
        private readonly float _size;
        private float _ghost;
        private Vector2 _last;

        public Stampede(Actor a, float size) : base(a)
        {
            _size = size;
            Pose.SX = Pose.SY = size;
            _last = a.current_position;
        }

        public override bool Interruptible => true;
        public override bool SuperArmor => true;

        public override void Tick(float dt)
        {
            if (!Spirits.TryGet(A, out Spirit s) || !s.Valid)
            {
                Finished = true;
                return;
            }
            float gallop = Mathf.Abs(Mathf.Sin(T * 14f));
            Pose.Height = gallop * 2f * A.actor_scale * _size;
            Pose.Rot = 10f - 8f * gallop;
            Pose.SX = _size * (1f + 0.06f * gallop);
            Pose.SY = _size * (1f - 0.05f * gallop);
            _ghost -= dt;
            if (_ghost <= 0f && Fx.OnScreen(Pose.Ground))
            {
                _ghost = 0.05f;
                Fx.Afterimage(this, 0.2f, Fx.WithA(s.Look.Edge, 0.45f), Fx.WithA(s.Look.Mote2, 0f));
                if ((Pose.Ground - _last).sqrMagnitude > 0.0001f)
                {
                    DuelFx.SkidDust(Pose.Ground, Pose.Ground - _last, Px, A.current_tile, 0.7f);
                }
            }
            _last = Pose.Ground;
        }
    }
}
