using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Sakuga
{
    // =====================================================================================================
    // The Spirit Pact's great spirits (Grandmaster and God): the thunderbird, the nine-tailed fox, the sky
    // whale, the fusion of its beasts into one, the covenant of heaven's lances, and the grand menagerie.
    // =====================================================================================================

    /// <summary>A great spirit's moment: a title card and a short dim, when the cinematics allow one.</summary>
    internal static class PactCine
    {
        public static bool Open(object owner, Vector2 at, string key, Hue h, float dim = 0.3f)
        {
            if (Settings.Cinematics <= 0 || !Cinema.FullAt(at) || !Cinema.TryBegin(owner, 8f))
            {
                return false;
            }
            if (dim > 0f)
            {
                Cinema.Dim(dim, Color.black, 0.15f, true);
            }
            if (!string.IsNullOrEmpty(key) && Settings.TitleCards)
            {
                Cinema.Title(Locale.Get(key), h.Edge, 1.6f, at);
            }
            Cinema.SlowMo(0.4f, 0.4f);
            return true;
        }

        public static void Close(object owner)
        {
            Cinema.End(owner);
        }
    }

    // ------------------------------------------------------------------------------- Thunderbird --

    /// <summary>
    /// The thunderbird: a great spirit bird of storm light rises from a pact circle, wheels high over the battle
    /// calling lightning down on its caller's foes, then stoops on the thickest knot of them in a thunderclap.
    /// </summary>
    internal sealed class ThunderbirdHazard : PactHazard
    {
        private enum St
        {
            Rise,
            Wheel,
            Dive,
            Away,
        }

        private static readonly Color Storm = new Color(0.8f, 0.9f, 1f, 0.95f);
        private static readonly Color Volt = new Color(0.55f, 0.75f, 1f, 1f);
        private static readonly Color Gold = new Color(1f, 0.92f, 0.55f, 1f);

        private readonly int _level;
        private readonly float _life;
        private St _st;
        private float _t, _h, _fromH, _ang, _bolt, _spark;
        private Vector2 _g, _from, _to, _home;
        private Particle _p, _halo;

        public ThunderbirdHazard(Actor a, Move by, Hue hue, int level) : base(a, by, hue, Scale.Heavy)
        {
            _level = level;
            _life = 4.5f + level;
            _home = a.current_position;
            _g = a.current_position + new Vector2(a.flip ? 1f : -1f, 0f) * Mathf.Max(1f, K);
            _h = 0.3f;
            float s = Mathf.Max(1f, K);
            _halo = Hold(Art.Disk(14, 1f, 0.9f), _g, Px * s, FxLayer.Top, 32);
            _halo?.Color(Fx.WithA(Volt, 0.22f));
            _p = Hold(PactArt.Hawk, _g, Px * 2.4f * s, FxLayer.Top, 34);
            if (_p != null)
            {
                _p.Fps = 7f;
                _p.Loop = true;
                _p.Color(Storm);
            }
            SummonCast.Gate(_g, Px, s * 1.8f, Hue);
            Anim.Sound("event:/SFX/EXPLOSIONS/ExplosionBig", a.current_tile);
            _bolt = 1f;
        }

        private float S => Mathf.Max(1f, K);

        private Vector2 WheelPoint(out float h)
        {
            float ang = Age * 1.1f;
            h = (4.4f + 0.4f * Mathf.Sin(Age * 1.4f)) * S;
            return _home + new Vector2(Mathf.Cos(ang) * 3.6f, Mathf.Sin(ang) * 2f) * S;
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
            if (OwnerOk)
            {
                _home = Vector2.Lerp(_home, A.current_position, Mathf.Clamp01(dt * 1.2f));
            }
            Vector2 prev = _g + new Vector2(0f, _h);
            switch (_st)
            {
                case St.Rise:
                    {
                        float k = Mathf.Clamp01(_t / 0.8f);
                        Vector2 w = WheelPoint(out float wh);
                        _g = Vector2.Lerp(_g, w, Mathf.Clamp01(dt * 2f));
                        _h = Mathf.Lerp(0.3f, wh, Anim.OutCubic(k));
                        if (k >= 1f)
                        {
                            Go(St.Wheel);
                            Clap(Choreo.BodyAt(A, 0.5f) + new Vector2(0f, _h), false);
                        }
                        break;
                    }
                case St.Wheel:
                    {
                        Vector2 w = WheelPoint(out float wh);
                        _g = Vector2.Lerp(_g, w, Mathf.Clamp01(dt * 2.5f));
                        _h = Mathf.Lerp(_h, wh, Mathf.Clamp01(dt * 2.5f));
                        _bolt -= dt;
                        if (_bolt <= 0f && OwnerOk)
                        {
                            _bolt = Mathf.Max(0.3f, 0.65f - 0.08f * _level);
                            Bolt();
                        }
                        if (_t >= _life || !OwnerOk)
                        {
                            if (OwnerOk && PickPoint(out _to))
                            {
                                _from = _g;
                                _fromH = _h;
                                Go(St.Dive);
                            }
                            else
                            {
                                Go(St.Away);
                            }
                        }
                        break;
                    }
                case St.Dive:
                    {
                        float k = Mathf.Clamp01(_t / 0.42f);
                        _g = Vector2.Lerp(_from, _to, Anim.InOutSine(k));
                        _h = Mathf.Lerp(_fromH, 0.3f, Anim.InQuad(k));
                        if (Fx.OnScreen(_g) && _p != null)
                        {
                            Particle g = Fx.Spawn(PactArt.Hawk[2], _g + new Vector2(0f, _h), Px * 2.4f * S, 0.14f, FxLayer.Top, 33);
                            if (g != null)
                            {
                                g.Rot = _p.Rot;
                                g.SY = _p.SY;
                                g.Color(Fx.WithA(Volt, 0.5f), Fx.WithA(Volt, 0f));
                            }
                        }
                        if (k >= 1f)
                        {
                            Thunderclap(_to);
                            Go(St.Away);
                        }
                        break;
                    }
                default:
                    {
                        float k = Mathf.Clamp01(_t / 0.9f);
                        _h += dt * 6f * S;
                        _g += new Vector2(0f, dt * 1.5f);
                        _p?.Color(Fx.WithA(Storm, 0.95f * (1f - k)));
                        _halo?.Color(Fx.WithA(Volt, 0.22f * (1f - k)));
                        if (k >= 1f)
                        {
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
                _ang = Mathf.LerpAngle(_ang, Deg(vel), Mathf.Clamp01(dt * 8f));
            }
            if (_p != null)
            {
                _p.Pos = now;
                Aim(_p, _ang);
                _p.Fps = _st == St.Dive ? 0f : 7f;
            }
            if (_halo != null)
            {
                _halo.Pos = now;
            }
            Shadow(_g, Px, _h, 9f * S);
            _spark -= dt;
            if (_spark <= 0f && Fx.OnScreen(now))
            {
                // static crawling over its wings
                _spark = Random.Range(0.06f, 0.14f);
                Vector2 a = now + Random.insideUnitCircle * 1.1f * S;
                Vector2 b = a + Random.insideUnitCircle * 0.5f * S;
                Kit.Line(a, b, Px, 0.08f, 1, FxLayer.Top, 35, Color.white, Fx.WithA(Volt, 0.8f), Fx.WithA(Volt, 0f));
            }
            return true;
        }

        private void Go(St st)
        {
            _st = st;
            _t = 0f;
        }

        /// <summary>It calls lightning down out of its wings onto a foe under the storm.</summary>
        private void Bolt()
        {
            List<Actor> foes = Foes(_home, 9f * S);
            if (foes.Count == 0)
            {
                return;
            }
            Actor v = foes[Random.Range(0, foes.Count)];
            Vector2 from = _g + new Vector2(0f, _h);
            Vector2 to = v.current_position;
            if (Fx.OnScreen(to) || Fx.OnScreen(from))
            {
                PrimFx.Bolt(from, to, 0.09f * S, 0.2f, Volt, FxLayer.Top, 31, false, 2);
                Kit.Flash(to, Px, 8, 0.12f, Fx.WithA(Color.white, 0.85f));
                Kit.Crater(to, Px * 0.6f, Combat.TileAt(to), true, 2f, true, Volt);
                ChoreoFx.Motes(to + new Vector2(0f, 0.2f), Px, 5, 9f, 0.3f, Color.white, Volt, FxLayer.Top);
            }
            Blow(v, 0.55f + 0.12f * _level, Hurt.Knockdown, from, 0.35f);
            Anim.Sound("event:/SFX/HIT/HitGeneric", v.current_tile);
        }

        /// <summary>A thunderclap ring (its cry as it takes the sky, and its landing).</summary>
        private void Clap(Vector2 at, bool ground)
        {
            if (!Fx.OnScreen(at))
            {
                return;
            }
            Fx.Ring(at, Px, 0.35f, 3f, 2.4f * S / Px, 2, 1, ground ? FxLayer.Ground : FxLayer.Top, ground ? 6 : 30, ground ? Art.Ground : 1f, 2f, Color.white, Fx.WithA(Volt, 0.8f), Fx.WithA(Volt, 0f));
            Fx.Glint(at, Px, 0.25f, Color.white, 1.6f * S);
        }

        private void Thunderclap(Vector2 at)
        {
            float r = (2.2f + 0.2f * _level) * S;
            if (Fx.OnScreen(at))
            {
                Kit.Flash(at, Px, Mathf.RoundToInt(r / Px * 1.2f), 0.2f, Fx.WithA(Color.white, 0.9f));
                Clap(at, true);
                DuelFx.Starburst(at + new Vector2(0f, 0.4f * S), Px, r * 0.7f, Color.white, Volt, Gold, 0.16f);
                Kit.Crater(at, Px * 1.3f * S, Combat.TileAt(at), true, 3f, false, Volt);
                Kit.DustRing(at, Px, Combat.TileAt(at), 12, 34f, 0.55f, r / 1.8f);
                for (int i = 0; i < 6; i++)
                {
                    // bolts racing out along the ground
                    float ang = i * Mathf.PI / 3f + Random.Range(-0.3f, 0.3f);
                    Vector2 end = at + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang) * Art.Ground) * r;
                    int len = Mathf.Clamp(Mathf.RoundToInt((end - at).magnitude / Px), 4, 120);
                    Particle b = Fx.Spawn(ChoreoArt.Bolt(len, Random.Range(0, 8)), at, Px, 0.22f, FxLayer.Top, 30);
                    if (b != null)
                    {
                        b.Rot = Deg(end - at);
                        b.Color(Color.white, Fx.WithA(Volt, 0.9f), Fx.WithA(Volt, 0f));
                    }
                }
            }
            Anim.Sound("event:/SFX/EXPLOSIONS/ExplosionBig", Combat.TileAt(at));
            foreach (Actor u in new List<Actor>(Foes(at, r)))
            {
                float near = 1f - 0.45f * Mathf.Clamp01((u.current_position - at).magnitude / r);
                Blow(u, (1.3f + 0.3f * _level) * near, Hurt.Launch, at, 1.6f * near, 1.1f * S, true, 1.2f);
            }
        }

        private bool PickPoint(out Vector2 at)
        {
            at = Vector2.zero;
            List<Actor> foes = new List<Actor>(Foes(_home, 10f * S));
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
                    if ((o.current_position - u.current_position).sqrMagnitude < 5f)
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

        public override void Kill()
        {
            Drop(ref _p);
            Drop(ref _halo);
        }
    }

    // ---------------------------------------------------------------------------- Nine-Tailed Fox --

    /// <summary>
    /// The nine-tailed fox: a colossal fox of gold light rises behind its caller, its nine tails fanning open one
    /// by one; from each tail's tip a ball of blue foxfire flies at a foe, and then it pounces on the one its
    /// caller fights, the ground breaking under it.
    /// </summary>
    internal sealed class NineTailsHazard : PactHazard
    {
        private sealed class Orb
        {
            public Vector2 P, V;
            public Actor T;
            public long TId;
            public bool Live, Done;
        }

        private static readonly Color Fire = new Color(0.6f, 0.72f, 1f, 1f);
        private static readonly Color FireDeep = new Color(0.55f, 0.4f, 1f, 1f);
        private static readonly Color Fur = new Color(1f, 0.78f, 0.3f, 1f);
        private static readonly Color TailLight = new Color(1f, 0.92f, 0.6f, 1f);
        private static readonly SpiritLook Look = MakeLook();

        private static SpiritLook MakeLook()
        {
            SpiritLook l = SpiritLook.Of(new Color(1f, 0.66f, 0.18f, 1f), new Color(1f, 0.9f, 0.55f, 1f), 0.92f);
            l.Edge = new Color(1f, 0.86f, 0.45f, 1f);
            l.Mote2 = Fire;
            l.Outer = true;
            l.MoteEvery = 0.12f;
            return l;
        }

        private const float Size = 3.2f;
        private readonly int _level;
        private readonly Actor _t;
        private readonly long _tid;
        private readonly Particle[] _tail = new Particle[9];
        private readonly float[] _tailGlow = new float[9];
        private readonly List<Orb> _orbs = new List<Orb>();
        private Spirit _s;
        private SpiritPuppet _m;
        private bool _cine;
        private int _ph, _fired;
        private float _pt, _fire;
        private Vector2 _from, _land;
        private Vector2 _last;

        public NineTailsHazard(Actor a, Move by, Hue hue, int level, Actor target) : base(a, by, hue, Scale.Ultimate)
        {
            _level = level;
            _t = target;
            _tid = target != null ? target.Sid() : 0;
            _last = target != null ? target.current_position : a.current_position;
            Vector2 toward = _last - a.current_position;
            Vector2 dir = toward.sqrMagnitude > 0.01f ? toward.normalized : (a.flip ? Vector2.left : Vector2.right);
            Vector2 spot = Combat.Clamp(a.current_position - dir * 1.8f * S);
            Actor u = Pact.SpawnShape(a, "fox", spot, "sakuga_spirit_nine_tails");
            if (u != null)
            {
                _s = Spirits.Bind(u, a, Look, 12f, 400f);
                _s.Tag = this;
                _m = new SpiritPuppet(u, Size);
                if (!Moves.Start(_m))
                {
                    Spirits.Release(_s, 0.1f);
                    _s = null;
                }
                else
                {
                    _m.Pose.Ground = spot;
                    _m.Pose.FaceRight = dir.x >= 0f;
                }
            }
            for (int i = 0; i < 9; i++)
            {
                _tail[i] = Hold(PactArt.FoxTail, spot, Px * Size * 0.36f, FxLayer.Over, 4 + i);
                if (_tail[i] != null)
                {
                    _tail[i].SX = 0f;
                    _tail[i].Color(Fx.WithA(Fur, 0f));
                }
            }
            SummonCast.Gate(spot, Px, S * 2.4f, Hue);
            _cine = PactCine.Open(this, Choreo.BodyAt(a, 0.6f), "sakuga_title_nine_tailed_fox", hue);
            Anim.Sound("event:/SFX/EXPLOSIONS/ExplosionBig", a.current_tile);
        }

        private float S => Mathf.Max(1f, K);
        private bool Ok => _s != null && _s.Valid && !_s.Leaving && _m != null && !_m.Finished;
        private bool TargetOk => _t != null && _t.Sid() == _tid && _t.isAlive();
        private float Face => _m != null && _m.Pose.FaceRight ? 1f : -1f;

        public override bool Tick(float dt)
        {
            Age += dt;
            _pt += dt;
            if (!OwnerHere || !Ok)
            {
                Kill();
                return false;
            }
            if (_cine && Age >= 1.7f)
            {
                _cine = false;
                PactCine.Close(this);
            }
            if (TargetOk)
            {
                _last = _t.current_position;
            }
            float hover = (0.15f + 0.05f * Mathf.Sin(Age * 2.4f)) * S;
            switch (_ph)
            {
                case 0:
                    {
                        // it swells into being and its tails open one by one
                        float k = Mathf.Clamp01(_pt / 0.8f);
                        _m.Pose.SX = _m.Pose.SY = Size * Mathf.Lerp(0.3f, 1f, Anim.OutBack(k));
                        _m.Pose.Height = hover;
                        if (Fx.OnScreen(_m.Pose.Ground) && ((int)(_pt * 30f) & 1) == 0)
                        {
                            DuelFx.Rising(_m.BodyPos(), Px, 2, 8f * Px * Size, Fur);
                        }
                        if (k >= 1f)
                        {
                            Next(1);
                        }
                        break;
                    }
                case 1:
                    {
                        // the foxfire: one ball from each tail's tip, at the foes round its caller
                        _m.Pose.Height = hover;
                        _m.Pose.FaceRight = _last.x >= _m.Pose.Ground.x;
                        _fire -= dt;
                        if (_fired < 9 && _fire <= 0f)
                        {
                            _fire = 0.12f;
                            Launch(_fired);
                            _fired++;
                        }
                        if (_fired >= 9 && _pt >= 1.5f)
                        {
                            _from = _m.Pose.Ground;
                            Next(2);
                        }
                        break;
                    }
                case 2:
                    {
                        // it crouches, its tails flaring
                        float k = Mathf.Clamp01(_pt / 0.3f);
                        _m.Pose.SY = Size * (1f - 0.14f * k);
                        _m.Pose.SX = Size * (1f + 0.08f * k);
                        _m.Pose.Rot = -10f * k;
                        _m.Pose.Height = hover * (1f - k);
                        _m.Pose.FaceRight = _last.x >= _m.Pose.Ground.x;
                        for (int i = 0; i < 9; i++)
                        {
                            _tailGlow[i] = Mathf.Max(_tailGlow[i], k);
                        }
                        if (k >= 1f)
                        {
                            _from = _m.Pose.Ground;
                            Vector2 d = _last - _from;
                            _land = d.sqrMagnitude > 1f ? _last - d.normalized * 0.6f * S : _last;
                            Next(3);
                        }
                        break;
                    }
                case 3:
                    {
                        // the pounce: a great arc onto its foe
                        float k = Mathf.Clamp01(_pt / 0.34f);
                        Vector2 d = _last - _from;
                        Vector2 land = d.sqrMagnitude > 1f ? _last - d.normalized * 0.6f * S : _last;
                        _land = Vector2.Lerp(_land, land, Mathf.Clamp01(dt * 10f));
                        _m.Pose.Ground = Vector2.Lerp(_from, _land, Anim.OutQuad(k));
                        _m.Pose.Height = Mathf.Sin(Mathf.PI * k) * 1.8f * S;
                        _m.Pose.Rot = Mathf.Lerp(24f, -14f, k);
                        _m.Pose.SX = Size * 1.1f;
                        _m.Pose.SY = Size * 0.92f;
                        if (Fx.OnScreen(_m.Pose.Ground))
                        {
                            Fx.Afterimage(_m, 0.22f, Fx.WithA(Fur, 0.55f), Fx.WithA(Fire, 0f));
                        }
                        if (k >= 1f)
                        {
                            Crash(_last);
                            Next(4);
                        }
                        break;
                    }
                case 4:
                    {
                        float k = Mathf.Clamp01(_pt / 0.6f);
                        _m.Pose.Rot = Mathf.Lerp(-14f, 0f, Mathf.Clamp01(k * 3f));
                        _m.Pose.SX = _m.Pose.SY = Size;
                        _m.Pose.Height = 0f;
                        if (k >= 1f)
                        {
                            Spirits.Burst(_s, 1f);
                            Spirits.Release(_s, 0.5f);
                            Next(5);
                        }
                        break;
                    }
                default:
                    if (_pt >= 0.5f)
                    {
                        Kill();
                        return false;
                    }
                    break;
            }
            Tails(dt);
            Orbs(dt);
            return true;
        }

        private void Next(int ph)
        {
            _ph = ph;
            _pt = 0f;
        }

        /// <summary>Where its tails grow from (its rump), and the angle of tail 'i' (degrees, fanned up and back, swaying).</summary>
        private Vector2 Root()
        {
            float u = _s.A.actor_scale * Size;
            return _m.BodyPos() + new Vector2(-Face * 3.2f * u, 0.6f * u);
        }

        private float TailAngle(int i)
        {
            float a = Mathf.Lerp(78f, 222f, i / 8f) + 7f * Mathf.Sin(Age * 2.1f + i * 0.75f);
            return Face > 0f ? a : 180f - a;
        }

        private Vector2 Tip(int i)
        {
            float ang = TailAngle(i) * Mathf.Deg2Rad;
            float len = 22f * Px * Size * 0.36f;
            return Root() + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * len;
        }

        private void Tails(float dt)
        {
            Vector2 root = Root();
            float fade = _ph >= 5 ? 1f - Mathf.Clamp01(_pt / 0.4f) : 1f;
            for (int i = 0; i < 9; i++)
            {
                Particle p = _tail[i];
                if (p == null)
                {
                    continue;
                }
                float open = Mathf.Clamp01((Age - 0.15f - 0.06f * i) / 0.25f);
                p.Pos = root;
                float ang = TailAngle(i);
                p.Rot = ang;
                p.SX = Anim.OutBack(open);
                float c = Mathf.Cos(ang * Mathf.Deg2Rad);
                p.SY = (c < 0f ? -1f : 1f) * 0.6f;
                _tailGlow[i] = Mathf.Max(0f, _tailGlow[i] - dt * 2.5f);
                Color col = Color.Lerp(i % 2 == 0 ? Fur : TailLight, Color.white, 0.08f + 0.6f * _tailGlow[i]);
                p.Color(Fx.WithA(col, Mathf.Min(1f, open * 2f) * fade));
                if (open > 0.5f && fade > 0.5f && Random.value < dt * 5f)
                {
                    Vector2 tip = Tip(i);
                    if (Fx.OnScreen(tip))
                    {
                        Fx.Spawn(Art.Pixel, tip, Px, 0.45f, FxLayer.Top, 20)?.Moving(new Vector2(0f, 0.6f)).Color(Color.white, Fx.WithA(Fire, 0.8f), Fx.WithA(FireDeep, 0f));
                    }
                }
            }
        }

        /// <summary>A ball of foxfire leaves tail 'i' for a foe (spread over them; its caller's foe gets the most).</summary>
        private void Launch(int i)
        {
            List<Actor> foes = new List<Actor>(Foes(A.current_position, 11f * S));
            Actor v = null;
            if (TargetOk && (i % 3 == 0 || foes.Count <= 1))
            {
                v = _t;
            }
            else if (foes.Count > 0)
            {
                v = foes[i % foes.Count];
            }
            _tailGlow[i] = 1f;
            Vector2 tip = Tip(i);
            if (v == null)
            {
                return;
            }
            Vector2 up = new Vector2(Mathf.Cos(TailAngle(i) * Mathf.Deg2Rad), Mathf.Sin(TailAngle(i) * Mathf.Deg2Rad));
            _orbs.Add(new Orb { P = tip, V = up * 5f * S, T = v, TId = v.Sid(), Live = true });
            if (Fx.OnScreen(tip))
            {
                Fx.Glint(tip, Px, 0.2f, Color.white, 1f);
            }
            Anim.Sound("event:/SFX/UNIQUE/SpawnWhoosh", A.current_tile);
        }

        private void Orbs(float dt)
        {
            foreach (Orb o in _orbs)
            {
                if (o.Done)
                {
                    continue;
                }
                bool ok = o.T != null && o.T.Sid() == o.TId && o.T.isAlive();
                if (!ok)
                {
                    o.Done = true;
                    Pop(o.P, 0.6f);
                    continue;
                }
                Vector2 goal = Choreo.BodyAt(o.T, 0.5f);
                Vector2 to = goal - o.P;
                float d = to.magnitude;
                float speed = 13f * S;
                o.V = Vector2.MoveTowards(o.V, d > 1e-4f ? to / d * speed : Vector2.zero, 45f * S * dt);
                o.P += o.V * dt;
                if (Fx.OnScreen(o.P))
                {
                    Fx.Spawn(Art.Disk(4, 1f, 0.3f), o.P, Px, 0.04f, FxLayer.Top, 27)?.Color(Fx.WithA(FireDeep, 0.5f));
                    Fx.Spawn(Art.Disk(2, 1f, 0.2f), o.P, Px, 0.04f, FxLayer.Top, 28)?.Color(Fx.WithA(Fire, 0.95f));
                    Fx.Spawn(Art.Pixel, o.P, Px, 0.04f, FxLayer.Top, 29)?.Color(Color.white);
                    Fx.Spawn(Art.Pixel, o.P + Random.insideUnitCircle * 0.1f, Px, 0.3f, FxLayer.Top, 26)?.Moving(new Vector2(0f, 0.8f)).Color(Fx.WithA(Fire, 0.9f), Fx.WithA(FireDeep, 0f));
                }
                if (d < 0.35f * S)
                {
                    o.Done = true;
                    Blow(o.T, 0.55f + 0.1f * _level, Hurt.Reel, o.P - o.V.normalized, 0.5f);
                    Pop(o.P, 1f);
                }
            }
        }

        private void Pop(Vector2 at, float k)
        {
            if (!Fx.OnScreen(at))
            {
                return;
            }
            DuelFx.Starburst(at, Px, 0.45f * k * S, Color.white, Fire, FireDeep, 0.1f);
            ChoreoFx.Motes(at, Px, Mathf.RoundToInt(6 * k) + 1, 9f, 0.35f, Color.white, Fire, FxLayer.Top);
            Anim.Sound("event:/SFX/HIT/HitGeneric", Combat.TileAt(at));
        }

        /// <summary>Its pounce lands: its caller's foe takes the blow, the ground breaks, foxfire bursts round it.</summary>
        private void Crash(Vector2 at)
        {
            float r = 2.2f * S;
            if (Fx.OnScreen(at))
            {
                Kit.Flash(at, Px, Mathf.RoundToInt(r / Px), 0.2f, Fx.WithA(Color.white, 0.85f));
                DuelFx.GroundRing(at, Px, 2f, r / Px, 0.6f, 3, 1, Color.white, Fx.WithA(Fur, 0.85f), Fx.WithA(Fire, 0f));
                DuelFx.Starburst(at + new Vector2(0f, 0.5f * S), Px, r * 0.6f, Color.white, Fur, Fire, 0.16f);
                Kit.Crater(at, Px * 1.4f * S, Combat.TileAt(at), false, 3f, false, Fur);
                Kit.DustRing(at, Px, Combat.TileAt(at), 14, 36f, 0.6f, r / 1.6f);
                for (int i = 0; i < 12; i++)
                {
                    float ang = i * Mathf.PI / 6f;
                    Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang) * Art.Ground);
                    Particle p = Fx.Spawn(Art.Disk(2, 1f, 0.2f), at + dir * 0.3f, Px, 0.5f, FxLayer.Top, 24);
                    p?.Moving(dir * 4f * S, 0f, 2.5f).Color(Color.white, Fx.WithA(Fire, 0.9f), Fx.WithA(FireDeep, 0f));
                }
            }
            Anim.Sound("event:/SFX/EXPLOSIONS/ExplosionBig", Combat.TileAt(at));
            if (TargetOk)
            {
                Blow(_t, 2f + 0.4f * _level, Hurt.Launch, _from, 1.8f, 1.4f * S, true, 1.3f);
            }
            foreach (Actor u in new List<Actor>(Foes(at, r)))
            {
                if (u == _t)
                {
                    continue;
                }
                float near = 1f - 0.45f * Mathf.Clamp01((u.current_position - at).magnitude / r);
                Blow(u, (0.9f + 0.2f * _level) * near, Hurt.Reel, at, 1.2f * near);
            }
        }

        public override void Kill()
        {
            for (int i = 0; i < 9; i++)
            {
                Drop(ref _tail[i]);
            }
            if (_s != null && !_s.Leaving)
            {
                Spirits.Release(_s, 0.3f);
            }
            if (_cine)
            {
                _cine = false;
                PactCine.Close(this);
            }
        }
    }

    // --------------------------------------------------------------------------------- Sky Whale --

    /// <summary>
    /// The sky whale: the clouds part and a whale of pale spirit light swims across the sky over the battle, a
    /// rain of spirit water falling from it on the foes under its shadow; over its caller's foe it turns and
    /// dives, and where it strikes the ground a tide of light bursts out in rings.
    /// </summary>
    internal sealed class WhaleHazard : PactHazard
    {
        private static readonly Color Pale = new Color(0.78f, 0.9f, 1f, 0.92f);
        private static readonly Color Deep = new Color(0.4f, 0.65f, 1f, 1f);
        private static readonly Color Foam = new Color(0.92f, 0.98f, 1f, 1f);

        private readonly int _level;
        private readonly Actor _t;
        private readonly long _tid;
        private Vector2 _start, _over, _g, _diveFrom;
        private float _h, _ang, _rain, _drip, _song, _swim, _pt;
        private int _ph;
        private Particle _p, _glow;
        private bool _cine;
        private readonly List<float> _rings = new List<float>();
        private Vector2 _hitAt;

        public WhaleHazard(Actor a, Move by, Hue hue, int level, Actor target) : base(a, by, hue, Scale.Ultimate)
        {
            _level = level;
            _t = target;
            _tid = target != null ? target.Sid() : 0;
            Vector2 goal = target != null ? target.current_position : a.current_position + new Vector2(a.flip ? -4f : 4f, 0f);
            Vector2 d = goal - a.current_position;
            Vector2 dir = d.sqrMagnitude > 0.01f ? new Vector2(Mathf.Sign(d.x == 0f ? 1f : d.x), 0f) : Vector2.right;
            _start = Combat.Clamp(goal - dir * 10f * S + new Vector2(0f, -1f * S));
            _over = goal;
            _g = _start;
            _h = 5.5f * S;
            _swim = Mathf.Clamp((goal - _start).magnitude / (6f * S), 1.6f, 2.6f);
            _glow = Hold(Art.Disk(22, 0.5f, 0.9f), _g, Px * S * 1.5f, FxLayer.Top, 28);
            _glow?.Color(Fx.WithA(Deep, 0f));
            _p = Hold(PactArt.Whale, _g, Px * 1.5f * S, FxLayer.Top, 30);
            if (_p != null)
            {
                _p.Fps = 4f;
                _p.Loop = true;
                _p.Color(Fx.WithA(Pale, 0f));
            }
            _cine = PactCine.Open(this, Choreo.BodyAt(a, 0.6f), "sakuga_title_sky_whale", hue, 0.35f);
            SummonCast.Gate(a.current_position, Px, S * 1.6f, Hue);
            Anim.Sound("event:/SFX/EXPLOSIONS/ExplosionBig", a.current_tile);
        }

        private float S => Mathf.Max(1f, K);
        private bool TargetOk => _t != null && _t.Sid() == _tid && _t.isAlive();

        public override bool Tick(float dt)
        {
            Age += dt;
            _pt += dt;
            if (!OwnerHere)
            {
                Kill();
                return false;
            }
            if (_cine && Age >= 1.8f)
            {
                _cine = false;
                PactCine.Close(this);
            }
            if (TargetOk && _ph == 0)
            {
                _over = Vector2.Lerp(_over, _t.current_position, Mathf.Clamp01(dt * 2f));
            }
            Vector2 prev = _g + new Vector2(0f, _h);
            switch (_ph)
            {
                case 0:
                    {
                        // it swims across the sky toward its caller's foe, rising and falling as it goes
                        float k = Mathf.Clamp01(_pt / _swim);
                        Vector2 end = _over + new Vector2(0f, 0.3f * S);
                        _g = Vector2.Lerp(_start, end, Anim.InOutSine(k));
                        _h = (5.5f + 0.5f * Mathf.Sin(k * Mathf.PI * 2f)) * S;
                        float appear = Mathf.Clamp01(_pt / 0.6f);
                        _p?.Color(Fx.WithA(Pale, 0.92f * appear));
                        _glow?.Color(Fx.WithA(Deep, 0.2f * appear));
                        Rain(dt);
                        if (k >= 1f)
                        {
                            _diveFrom = _g;
                            Next(1);
                        }
                        break;
                    }
                case 1:
                    {
                        // it rolls its great head down and dives
                        float k = Mathf.Clamp01(_pt / 0.5f);
                        Vector2 g = TargetOk ? _t.current_position : _over;
                        _g = Vector2.Lerp(_diveFrom, g, Anim.InQuad(k));
                        _h = 5.5f * S * (1f - Anim.InQuad(k)) + 0.2f;
                        if (Fx.OnScreen(_g) && _p != null)
                        {
                            Particle gh = Fx.Spawn(PactArt.Whale[0], _g + new Vector2(0f, _h), Px * 1.5f * S, 0.16f, FxLayer.Top, 29);
                            if (gh != null)
                            {
                                gh.Rot = _p.Rot;
                                gh.SY = _p.SY;
                                gh.Color(Fx.WithA(Deep, 0.45f), Fx.WithA(Deep, 0f));
                            }
                        }
                        if (k >= 1f)
                        {
                            _hitAt = _g;
                            Tide(_hitAt);
                            Next(2);
                        }
                        break;
                    }
                default:
                    {
                        // it is gone into the ground in a fountain of light; the tide's rings keep going out
                        float k = Mathf.Clamp01(_pt / 0.5f);
                        if (_p != null)
                        {
                            _p.Color(Fx.WithA(Pale, 0.92f * (1f - k)));
                            _p.SX = 1f - 0.4f * k;
                        }
                        _glow?.Color(Fx.WithA(Deep, 0.2f * (1f - k)));
                        _h = Mathf.Max(0f, _h - dt * 6f);
                        for (int i = _rings.Count - 1; i >= 0; i--)
                        {
                            if (_pt >= _rings[i])
                            {
                                _rings.RemoveAt(i);
                                Ripple(_hitAt, 1f + 0.5f * (2 - i));
                            }
                        }
                        if (k >= 1f && _rings.Count == 0)
                        {
                            Kill();
                            return false;
                        }
                        break;
                    }
            }
            Vector2 now = _g + new Vector2(0f, _h);
            Vector2 vel = now - prev;
            if (vel.sqrMagnitude > 1e-6f && _ph < 2)
            {
                _ang = Mathf.LerpAngle(_ang, Deg(vel), Mathf.Clamp01(dt * (_ph == 1 ? 10f : 3f)));
            }
            if (_p != null)
            {
                _p.Pos = now;
                Aim(_p, _ang);
            }
            if (_glow != null)
            {
                _glow.Pos = now;
            }
            if (_ph < 2)
            {
                Shadow(_g, Px, Mathf.Min(_h, 3f), 20f * S);
            }
            return true;
        }

        private void Next(int ph)
        {
            _ph = ph;
            _pt = 0f;
        }

        /// <summary>Spirit water falls from its belly (a light blow on the foes under it); now and then it sings, a ring of light round it.</summary>
        private void Rain(float dt)
        {
            Vector2 body = _g + new Vector2(0f, _h);
            _drip -= dt;
            if (_drip <= 0f && Fx.OnScreen(_g))
            {
                _drip = 0.03f;
                Vector2 at = body + new Vector2(Random.Range(-2.6f, 2.6f), Random.Range(-0.8f, -0.3f)) * S;
                Particle d = Fx.Spawn(Art.Pixel, at, Px, 0.7f, FxLayer.Top, 27);
                if (d != null)
                {
                    d.Moving(new Vector2(0f, -7f * S), 0f, 0f, 0f);
                    d.SY = 2.5f;
                    d.Color(Foam, Fx.WithA(Deep, 0.8f), Fx.WithA(Deep, 0f));
                }
            }
            _song -= dt;
            if (_song <= 0f)
            {
                _song = 0.9f;
                if (Fx.OnScreen(body))
                {
                    Fx.Ring(body, Px, 0.7f, 10f, 3.6f * S / Px, 2, 1, FxLayer.Top, 26, 0.55f, 1.6f, Fx.WithA(Color.white, 0.6f), Fx.WithA(Pale, 0.35f), Fx.WithA(Deep, 0f));
                }
            }
            _rain -= dt;
            if (_rain <= 0f)
            {
                _rain = 0.4f;
                foreach (Actor u in new List<Actor>(Foes(_g, 2.6f * S)))
                {
                    Blow(u, 0.12f + 0.04f * _level, Hurt.Flinch, _g + new Vector2(0f, 1f), 0.05f);
                }
            }
        }

        /// <summary>Its dive strikes the ground: a tide of light bursts out, everything near is thrown.</summary>
        private void Tide(Vector2 at)
        {
            float r = (3f + 0.3f * _level) * S;
            if (Fx.OnScreen(at))
            {
                Kit.Flash(at, Px, Mathf.RoundToInt(r / Px), 0.25f, Fx.WithA(Color.white, 0.9f));
                DuelFx.Starburst(at + new Vector2(0f, 0.6f * S), Px, r * 0.6f, Color.white, Pale, Deep, 0.18f);
                PrimFx.Ray(at, 90f, 8f * S, 1.6f * S, 0.6f, FxLayer.Top, 31, false, Fx.WithA(Color.white, 0.95f), Fx.WithA(Pale, 0.7f), Fx.WithA(Deep, 0f));
                Kit.Crater(at, Px * 1.6f * S, Combat.TileAt(at), false, 3.5f, false, Deep);
                int n = Fx.Count(40);
                for (int i = 0; i < n; i++)
                {
                    float ang = Random.value * Mathf.PI * 2f;
                    Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang) * Art.Ground);
                    Particle p = Fx.Spawn(Art.Pixel, at + dir * 0.3f, Px, Random.Range(0.6f, 1f), FxLayer.Top, 25);
                    p?.Moving(dir * Random.Range(2f, 6f) * S + new Vector2(0f, Random.Range(2f, 6f) * S), 0f, 0f, 9f * S).Sized(1.6f, 1f).Color(Foam, Fx.WithA(Pale, 0.8f), Fx.WithA(Deep, 0f));
                }
            }
            Ripple(at, 1f);
            _rings.Add(0.18f);
            _rings.Add(0.36f);
            Anim.Sound("event:/SFX/EXPLOSIONS/ExplosionBig", Combat.TileAt(at));
            foreach (Actor u in new List<Actor>(Foes(at, r)))
            {
                float near = 1f - 0.45f * Mathf.Clamp01((u.current_position - at).magnitude / r);
                Blow(u, (2.4f + 0.5f * _level) * near, Hurt.Launch, at, 2f * near, 1.3f * S, true, 1.4f);
            }
        }

        private void Ripple(Vector2 at, float k)
        {
            if (!Fx.OnScreen(at))
            {
                return;
            }
            float r = (3f + 0.3f * _level) * S * k;
            Fx.Ring(at, Px, 0.6f, 4f, r / Px, 3, 1, FxLayer.Ground, 6, Art.Ground, 2f, Fx.WithA(Foam, 0.95f), Fx.WithA(Pale, 0.7f), Fx.WithA(Deep, 0f));
            Kit.DustRing(at, Px, Combat.TileAt(at), 8, 30f * k, 0.5f, k);
        }

        public override void Kill()
        {
            Drop(ref _p);
            Drop(ref _glow);
            if (_cine)
            {
                _cine = false;
                PactCine.Close(this);
            }
        }
    }

    // ------------------------------------------------------------------------------ Spirit Fusion --

    /// <summary>
    /// The fusion: every beast of the caller streams into one point of light in front of it, the light swells with each,
    /// and out of it bursts a chimera of all of them, which charges through its caller's foes (the more beasts went
    /// into it, the greater it is and the harder it strikes).
    /// </summary>
    internal sealed class FusionHazard : PactHazard
    {
        private sealed class Feed
        {
            public Spirit S;
            public float Delay;
            public bool Done;
            public Vector2 From;
        }

        private static readonly SpiritLook Chimera = MakeChimera();

        private static SpiritLook MakeChimera()
        {
            SpiritLook l = SpiritLook.Of(new Color(1f, 0.92f, 0.75f, 1f), new Color(1f, 1f, 0.95f, 1f), 0.92f);
            l.Edge = new Color(1f, 0.8f, 0.45f, 1f);
            l.Mote2 = new Color(0.5f, 1f, 0.8f, 1f);
            l.Outer = true;
            l.MoteEvery = 0.1f;
            return l;
        }

        private readonly List<Feed> _feed = new List<Feed>();
        private readonly int _level;
        private readonly Actor _t;
        private readonly long _tid;
        private readonly Vector2 _at;
        private Particle _orb, _core;
        private int _fed;
        private string _shape = "bear";
        private float _best;
        private bool _burst;

        public FusionHazard(Actor a, Move by, Hue hue, int level, Actor target, List<Spirit> beasts) : base(a, by, hue, Scale.Heavy)
        {
            _level = level;
            _t = target;
            _tid = target != null ? target.Sid() : 0;
            Vector2 toward = target != null ? target.current_position - a.current_position : new Vector2(a.flip ? -1f : 1f, 0f);
            _at = Combat.Clamp(a.current_position + (toward.sqrMagnitude > 0.01f ? toward.normalized : Vector2.right) * 1.4f * S);
            for (int i = 0; i < beasts.Count; i++)
            {
                _feed.Add(new Feed { S = beasts[i], Delay = 0.1f + 0.09f * i });
            }
            _orb = Hold(Art.Disk(6, 1f, 0.8f), _at + new Vector2(0f, 0.8f * S), Px, FxLayer.Top, 26);
            _orb?.Color(Fx.WithA(Chimera.Edge, 0.5f));
            _core = Hold(Art.Disk(3, 1f, 0.3f), _at + new Vector2(0f, 0.8f * S), Px, FxLayer.Top, 27);
            _core?.Color(Color.white);
            SummonCast.Gate(_at, Px, S * 1.8f, Hue);
        }

        private float S => Mathf.Max(1f, K);

        public override bool Tick(float dt)
        {
            Age += dt;
            if (!OwnerHere)
            {
                Kill();
                return false;
            }
            Vector2 c = _at + new Vector2(0f, 0.8f * S);
            bool waiting = false;
            foreach (Feed f in _feed)
            {
                if (f.Done)
                {
                    continue;
                }
                waiting = true;
                f.Delay -= dt;
                if (f.Delay > 0f)
                {
                    continue;
                }
                f.Done = true;
                if (f.S == null || !f.S.Valid || f.S.Leaving || !(f.S.Tag is PactBond b))
                {
                    continue;
                }
                // it streams into the light
                Vector2 from = Choreo.BodyAt(f.S.A, 0.5f);
                if (Fx.OnScreen(from) || Fx.OnScreen(c))
                {
                    Kit.Line(from, c, Px, 0.3f, 2, FxLayer.Top, 22, Color.white, Fx.WithA(f.S.Look.Edge, 0.85f), Fx.WithA(f.S.Look.Mote2, 0f));
                    ChoreoFx.Motes(from, Px, 8, 10f, 0.4f, Color.white, f.S.Look.Edge, FxLayer.Top);
                    Fx.Glint(c, Px, 0.2f, Color.white, 1f + 0.15f * _fed);
                }
                Spirits.Burst(f.S, 0.5f);
                Spirits.Release(f.S, 0.2f);
                _fed++;
                float worth = b.Kind.Size * (1f + 0.5f * b.Kind.Damage);
                if (worth > _best && b.Kind.Asset != null)
                {
                    _best = worth;
                    _shape = b.Kind.Asset;
                }
                Anim.Sound("event:/SFX/UNIQUE/SpawnWhoosh", Combat.TileAt(c));
            }
            float swell = 1f + 0.35f * _fed + 0.12f * Mathf.Sin(Age * 20f);
            if (_orb != null)
            {
                _orb.SX = _orb.SY = swell * S;
            }
            if (_core != null)
            {
                _core.SX = _core.SY = swell * S;
            }
            if (Fx.OnScreen(c) && Random.value < dt * 30f)
            {
                Vector2 o = Random.insideUnitCircle.normalized * (1.4f + 0.2f * _fed) * S;
                Particle p = Fx.Spawn(Art.Pixel, c + o, Px, 0.25f, FxLayer.Top, 25);
                p?.Moving(-o * 4f).Color(Color.white, Fx.WithA(Chimera.Edge, 0f));
            }
            if (!waiting && !_burst && Age >= 0.35f + 0.09f * _feed.Count)
            {
                _burst = true;
                Burst(c);
                Kill();
                return false;
            }
            return true;
        }

        /// <summary>The light bursts and the chimera charges out of it.</summary>
        private void Burst(Vector2 c)
        {
            if (Fx.OnScreen(c))
            {
                Kit.Flash(c, Px, Mathf.RoundToInt(10f + 3f * _fed), 0.2f, Fx.WithA(Color.white, 0.9f));
                DuelFx.Starburst(c, Px, 0.8f + 0.15f * _fed, Color.white, Chimera.Edge, Chimera.Mote2, 0.14f);
                Fx.Ring(c, Px, 0.4f, 3f, (1.6f + 0.25f * _fed) * S / Px, 3, 1, FxLayer.Top, 24, 1f, 2f, Color.white, Fx.WithA(Chimera.Edge, 0.8f), Fx.WithA(Chimera.Mote2, 0f));
            }
            Anim.Sound("event:/SFX/EXPLOSIONS/ExplosionBig", Combat.TileAt(c));
            if (_fed <= 0)
            {
                return;
            }
            List<Actor> targets = new List<Actor>();
            if (_t != null && _t.Sid() == _tid && _t.isAlive())
            {
                targets.Add(_t);
            }
            ShadeHazard.Spec spec = new ShadeHazard.Spec
            {
                Asset = _shape,
                Size = Mathf.Min(5f, 2.6f + 0.35f * _fed),
                Look = Chimera,
                Style = ShadeStyle.Charge,
                Mult = (0.9f + 0.4f * _fed) * (1f + 0.15f * (_level - 1)),
                Radius = 3.5f,
                From = _at,
                NameKey = "sakuga_spirit_chimera",
            };
            Areas.Add(new ShadeHazard(A, By, Hue, Scale.Heavy, spec, targets, targets.Count > 0 ? targets[0].current_position : _at + new Vector2(A.flip ? -5f : 5f, 0f)));
        }

        public override void Kill()
        {
            Drop(ref _orb);
            Drop(ref _core);
        }
    }

    // ------------------------------------------------------------------------- Heaven's Covenant --

    /// <summary>
    /// The covenant: sigils of gold draw themselves in the sky over its caller's foes and spirit lances fall out
    /// of them, volley after volley, each one into a foe; at the last a great sigil opens over the one its
    /// caller fights and a great lance comes down on it.
    /// </summary>
    internal sealed class CovenantHazard : PactHazard
    {
        private sealed class L
        {
            public Actor T;
            public long TId;
            public Vector2 G;
            public float T0, Fall;
            public int Ph;
            public bool Great;
            public Particle Sigil, Lance;
        }

        private static readonly Color Gold = new Color(1f, 0.88f, 0.5f, 1f);
        private static readonly Color Pale = new Color(1f, 0.97f, 0.85f, 1f);

        private readonly List<L> _l = new List<L>();
        private readonly int _level, _volleys;
        private readonly Actor _t;
        private readonly long _tid;
        private int _volley;
        private float _next;
        private bool _cine, _greatSent;

        public CovenantHazard(Actor a, Move by, Hue hue, int level, Actor target) : base(a, by, hue, Scale.Ultimate)
        {
            _level = level;
            _volleys = 2 + level;
            _t = target;
            _tid = target != null ? target.Sid() : 0;
            _cine = PactCine.Open(this, Choreo.BodyAt(a, 0.6f), "sakuga_title_heavens_covenant", hue, 0.3f);
            _next = 0.25f;
            if (Fx.OnScreen(a.current_position))
            {
                PrimFx.Ray(Choreo.BodyAt(a, 0.8f), 90f, 10f * S, 0.8f * S, 0.6f, FxLayer.Top, 30, false, Fx.WithA(Color.white, 0.95f), Fx.WithA(Gold, 0.7f), Fx.WithA(Gold, 0f));
            }
            Anim.Sound("event:/SFX/EXPLOSIONS/ExplosionBig", a.current_tile);
        }

        private float S => Mathf.Max(1f, K);
        private bool TargetOk => _t != null && _t.Sid() == _tid && _t.isAlive();
        private float Top => 4.4f * S;

        public override bool Tick(float dt)
        {
            Age += dt;
            if (!OwnerHere)
            {
                Kill();
                return false;
            }
            if (_cine && Age >= 1.7f)
            {
                _cine = false;
                PactCine.Close(this);
            }
            _next -= dt;
            if (_next <= 0f && OwnerOk)
            {
                if (_volley < _volleys)
                {
                    Volley();
                    _volley++;
                    _next = 0.75f;
                }
                else if (!_greatSent)
                {
                    _greatSent = true;
                    if (TargetOk)
                    {
                        _l.Add(Open(_t, true));
                    }
                }
            }
            bool any = !_greatSent || _volley < _volleys;
            foreach (L l in _l)
            {
                if (l.Ph >= 4)
                {
                    continue;
                }
                any = true;
                Step(l, dt);
            }
            if (!any)
            {
                Kill();
            }
            return any;
        }

        /// <summary>One volley: a sigil over each of the foes (its caller's foe first), a lance out of each.</summary>
        private void Volley()
        {
            List<Actor> foes = new List<Actor>(Foes(TargetOk ? _t.current_position : A.current_position, 9f * S));
            int n = Mathf.Min(foes.Count, 3 + _level);
            if (TargetOk)
            {
                foes.Remove(_t);
                foes.Insert(0, _t);
            }
            for (int i = 0; i < n && i < foes.Count; i++)
            {
                L l = Open(foes[i], false);
                l.T0 = -0.06f * i;
                _l.Add(l);
            }
        }

        private L Open(Actor v, bool great)
        {
            L l = new L { T = v, TId = v.Sid(), G = v.current_position, Great = great };
            float s = great ? 2.2f : 1f;
            l.Sigil = Hold(ChoreoArt.Sigil(Mathf.RoundToInt(11f * s)), l.G + new Vector2(0f, Top), Px * S, FxLayer.Top, 28);
            if (l.Sigil != null)
            {
                l.Sigil.SY = 0f;
                l.Sigil.SX = 0f;
                l.Sigil.Color(Fx.WithA(Gold, 0.95f));
            }
            return l;
        }

        private void Step(L l, float dt)
        {
            l.T0 += dt;
            bool ok = l.T != null && l.T.Sid() == l.TId && l.T.isAlive();
            if (ok && l.Ph < 2)
            {
                l.G = Vector2.Lerp(l.G, l.T.current_position, Mathf.Clamp01(dt * 8f));
            }
            float s = l.Great ? 2.2f : 1f;
            Vector2 sky = l.G + new Vector2(0f, Top * (l.Great ? 1.15f : 1f));
            if (l.Sigil != null)
            {
                l.Sigil.Pos = sky;
                l.Sigil.Rot += dt * (l.Great ? 60f : 140f);
            }
            switch (l.Ph)
            {
                case 0:
                    {
                        // the sigil draws itself open
                        float k = Mathf.Clamp01(l.T0 / (l.Great ? 0.5f : 0.28f));
                        if (l.Sigil != null)
                        {
                            l.Sigil.SX = Anim.OutBack(k);
                            l.Sigil.SY = 0.45f * Anim.OutBack(k);
                        }
                        if (k >= 1f)
                        {
                            l.Ph = 1;
                            l.T0 = 0f;
                            l.Lance = Hold(PactArt.Lance, sky, Px * 1.2f * S * s, FxLayer.Top, 29);
                            if (l.Lance != null)
                            {
                                l.Lance.Rot = -90f;
                                l.Lance.Color(Pale);
                            }
                            if (Fx.OnScreen(sky))
                            {
                                Fx.Glint(sky, Px, 0.22f, Color.white, 1.2f * s);
                            }
                        }
                        break;
                    }
                case 1:
                    {
                        // the lance falls out of it, straight down onto its foe
                        float k = Mathf.Clamp01(l.T0 / (l.Great ? 0.26f : 0.16f));
                        Vector2 tip = Vector2.Lerp(sky, l.G + new Vector2(0f, 0.6f * S * s), Anim.InQuad(k));
                        if (l.Lance != null)
                        {
                            l.Lance.Pos = tip;
                        }
                        if (Fx.OnScreen(tip))
                        {
                            Kit.Line(sky, tip, Px, 0.12f, l.Great ? 3 : 1, FxLayer.Top, 27, Fx.WithA(Color.white, 0.85f), Fx.WithA(Gold, 0.6f), Fx.WithA(Gold, 0f));
                        }
                        if (k >= 1f)
                        {
                            Strike(l);
                            l.Ph = 2;
                            l.T0 = 0f;
                        }
                        break;
                    }
                case 2:
                    {
                        // stuck in the ground, glowing, then fading with its sigil
                        float k = Mathf.Clamp01(l.T0 / 0.5f);
                        l.Lance?.Color(Fx.WithA(Pale, 1f - k));
                        l.Sigil?.Color(Fx.WithA(Gold, 0.95f * (1f - k)));
                        if (k >= 1f)
                        {
                            Drop(ref l.Lance);
                            Drop(ref l.Sigil);
                            l.Ph = 4;
                        }
                        break;
                    }
            }
        }

        private void Strike(L l)
        {
            Vector2 at = l.G;
            float r = (l.Great ? 2.4f : 0.7f) * S;
            if (Fx.OnScreen(at))
            {
                Kit.Flash(at, Px, Mathf.RoundToInt(r / Px), 0.16f, Fx.WithA(Color.white, 0.85f));
                PrimFx.Ray(at, 90f, (l.Great ? 9f : 4f) * S, (l.Great ? 1.4f : 0.45f) * S, 0.4f, FxLayer.Top, 26, false, Fx.WithA(Color.white, 0.9f), Fx.WithA(Gold, 0.65f), Fx.WithA(Gold, 0f));
                DuelFx.Starburst(at + new Vector2(0f, 0.3f), Px, r * 0.6f, Color.white, Gold, Pale, l.Great ? 0.16f : 0.1f);
                Kit.Crater(at, Px * (l.Great ? 1.5f : 0.6f) * S, Combat.TileAt(at), false, 3f, !l.Great, Gold);
                if (l.Great)
                {
                    DuelFx.GroundRing(at, Px, 3f, r / Px, 0.6f, 3, 1, Color.white, Fx.WithA(Gold, 0.85f), Fx.WithA(Gold, 0f));
                    Kit.DustRing(at, Px, Combat.TileAt(at), 14, 36f, 0.6f, r / 1.6f);
                }
            }
            Anim.Sound(l.Great ? "event:/SFX/EXPLOSIONS/ExplosionBig" : "event:/SFX/HIT/HitSwordSword", Combat.TileAt(at));
            if (l.Great)
            {
                foreach (Actor u in new List<Actor>(Foes(at, r)))
                {
                    float near = 1f - 0.45f * Mathf.Clamp01((u.current_position - at).magnitude / r);
                    Blow(u, (2.2f + 0.4f * _level) * near, Hurt.Launch, at, 1.6f * near, 1.2f * S, true, 1.3f);
                }
            }
            else if (l.T != null && l.T.Sid() == l.TId && l.T.isAlive() && (l.T.current_position - at).sqrMagnitude <= r * r * 1.5f)
            {
                Blow(l.T, 0.75f + 0.15f * _level, Hurt.Knockdown, at + new Vector2(0f, 0.5f), 0.2f);
            }
        }

        public override void Kill()
        {
            foreach (L l in _l)
            {
                Drop(ref l.Lance);
                Drop(ref l.Sigil);
                l.Ph = 4;
            }
            if (_cine)
            {
                _cine = false;
                PactCine.Close(this);
            }
        }
    }

    // ---------------------------------------------------------------------------- Grand Menagerie --

    /// <summary>Gate after gate opens round its caller and a menagerie of great spirits steps out of them, passing guests that fight for it a while.</summary>
    internal sealed class MenagerieHazard : PactHazard
    {
        private readonly List<SummonKind> _kinds;
        private readonly List<Vector2> _spots;
        private readonly int _level;
        private readonly float _life;
        private int _i;
        private float _next;

        public MenagerieHazard(Actor a, Move by, Hue hue, int level, List<SummonKind> kinds, List<Vector2> spots, float life) : base(a, by, hue, Scale.Heavy)
        {
            _level = level;
            _kinds = kinds;
            _spots = spots;
            _life = life;
            foreach (Vector2 s in spots)
            {
                SummonCast.Gate(s, Px, Mathf.Max(1f, K) * 1.3f, Hue);
            }
            _next = 0.15f;
        }

        public override bool Tick(float dt)
        {
            Age += dt;
            if (!OwnerOk)
            {
                return false;
            }
            _next -= dt;
            if (_next <= 0f && _i < _kinds.Count)
            {
                _next = 0.11f;
                Spirit s = Pact.Summon(A, _kinds[_i], _spots[_i], _level, true, _life);
                if (s != null && Fx.OnScreen(_spots[_i]))
                {
                    PrimFx.Ray(_spots[_i], 90f, 6f * Px * 3f * Mathf.Sqrt(_kinds[_i].Size), 2f * Px * Mathf.Sqrt(_kinds[_i].Size), 0.4f, FxLayer.Top, 17, false, Fx.WithA(Color.white, 0.9f), Fx.WithA(_kinds[_i].Look.Edge, 0.7f), Fx.WithA(_kinds[_i].Look.Mote2, 0f));
                }
                _i++;
                if (_i >= _kinds.Count)
                {
                    PackFrenzy.Roar(A, Hue, 2.5f, 0f, 12f * Mathf.Max(1f, K));
                }
            }
            return _i < _kinds.Count;
        }
    }
}
