using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Sakuga
{
    // =====================================================================================================
    // What the Spirit Pact does for its own: a ring of wisps that take blows for it, a leash of light that
    // drags a foe into its pack's jaws, a totem that heals and maddens its beasts, a roar that sends them
    // into a frenzy, and the soul swap (it trades places with one of its beasts).
    // =====================================================================================================

    // --------------------------------------------------------------------------------- Wisp Ward --

    /// <summary>Wisps circle the caller and each one throws itself in front of a blow (it pops; the blow strikes nothing).</summary>
    internal sealed class WardHazard : PactHazard
    {
        private static readonly Dictionary<long, WardHazard> _on = new Dictionary<long, WardHazard>();

        private sealed class W
        {
            public float Phase;
            public bool Gone;
            public Vector2 P;
        }

        private readonly List<W> _w = new List<W>();
        private readonly float _life;
        private readonly Tier _tier;
        private float _trail;

        public WardHazard(Actor a, Move by, Hue hue, int n, float life) : base(a, by, hue, Scale.Light)
        {
            _life = life;
            _tier = Tiers.Of(a);
            for (int i = 0; i < n; i++)
            {
                _w.Add(new W { Phase = i / (float)n * Mathf.PI * 2f, P = Choreo.BodyAt(a, 0.5f) });
            }
            if (_on.TryGetValue(a.Sid(), out WardHazard old) && old != this)
            {
                old.Age = old._life;   // (a new ward replaces the old one)
            }
            _on[a.Sid()] = this;
        }

        [SakugaInit]
        private static void Init()
        {
            Combat.ContactHandlers.Insert(0, Block);
            Hooks.BeforeOrdinaryHit.Add(BlockOrdinary);
            Hooks.WorldCleared += () => _on.Clear();
        }

        private int Left
        {
            get
            {
                int n = 0;
                foreach (W w in _w)
                {
                    if (!w.Gone)
                    {
                        n++;
                    }
                }
                return n;
            }
        }

        /// <summary>Has it a ward up now (with a wisp left)?</summary>
        public static bool Active(Actor a)
        {
            return Warded(a, out _);
        }

        private static bool Warded(Actor v, out WardHazard h)
        {
            h = null;
            return v != null && _on.Count > 0 && _on.TryGetValue(v.Sid(), out h) && h.Age < h._life && h.OwnerOk && h.Left > 0;
        }

        /// <summary>A technique reaches a warded summoner: a wisp takes it (one far stronger than its caller breaks the wisp and comes through).</summary>
        private static Contact Block(Move m, Actor v, bool area)
        {
            if (m == null || m.A == null || m.A == v || !Warded(v, out WardHazard h))
            {
                return Contact.Hit;
            }
            bool through = (int)Tiers.Of(m.A) > (int)h._tier + 1 || area && Random.value < 0.5f;
            h.Pop(m.A.current_position);
            return through ? Contact.Hit : Contact.Evaded;
        }

        private static bool BlockOrdinary(AttackData data, Actor v)
        {
            if (!Warded(v, out WardHazard h))
            {
                return false;
            }
            Actor atk = data.initiator != null && data.initiator.isActor() ? data.initiator.a : null;
            h.Pop(atk != null ? atk.current_position : v.current_position + Vector2.right);
            return true;
        }

        /// <summary>The wisp nearest the blow throws itself in front of it and bursts in a flash of its ward.</summary>
        private void Pop(Vector2 toward)
        {
            W best = null;
            float bestD = float.MaxValue;
            foreach (W w in _w)
            {
                if (w.Gone)
                {
                    continue;
                }
                float d = (w.P - toward).sqrMagnitude;
                if (d < bestD)
                {
                    bestD = d;
                    best = w;
                }
            }
            if (best == null)
            {
                return;
            }
            best.Gone = true;
            Vector2 body = Choreo.BodyAt(A, 0.5f);
            Vector2 dir = toward - A.current_position;
            dir = dir.sqrMagnitude > 1e-4f ? dir.normalized : Vector2.right;
            Vector2 at = body + dir * 0.45f * Mathf.Max(1f, K);
            if (Fx.OnScreen(at))
            {
                Kit.Line(best.P, at, Px, 0.12f, 1, FxLayer.Top, 20, Color.white, Fx.WithA(Hue.Main, 0.7f), Fx.WithA(Hue.Edge, 0f));
                Fx.Ring(at, Px, 0.25f, 1f, 7f, 2, 1, FxLayer.Top, 21, 1f, 2f, Color.white, Fx.WithA(Hue.Main, 0.8f), Fx.WithA(Hue.Edge, 0f));
                Fx.Glint(at, Px, 0.22f, Color.white, 1.1f);
                ChoreoFx.Motes(at, Px, 6, 9f, 0.35f, Color.white, Hue.Main, FxLayer.Top);
            }
            Anim.Sound("event:/SFX/HIT/HitSwordSword", A.current_tile);
        }

        public override bool Tick(float dt)
        {
            Age += dt;
            if (!OwnerOk || Age >= _life || Left == 0)
            {
                Kill();
                return false;
            }
            Vector2 body = Choreo.BodyAt(A, 0.45f);
            float r = 0.55f * Mathf.Max(1f, K);
            bool trail = false;
            _trail -= dt;
            if (_trail <= 0f)
            {
                _trail = 0.05f;
                trail = true;
            }
            float fade = Mathf.Clamp01((_life - Age) / 0.6f);
            foreach (W w in _w)
            {
                if (w.Gone)
                {
                    continue;
                }
                float ang = w.Phase + Age * 3.2f;
                w.P = body + new Vector2(Mathf.Cos(ang) * r, Mathf.Sin(ang) * r * 0.5f + 0.12f * Mathf.Sin(Age * 4f + w.Phase));
                if (!Fx.OnScreen(w.P))
                {
                    continue;
                }
                // in front of the body on the near half of its loop, behind it on the far half
                int order = Mathf.Sin(ang) < 0f ? 22 : 8;
                Fx.Spawn(Art.Disk(4, 1f, 0.7f), w.P, Px, 0.04f, FxLayer.Top, order - 1)?.Color(Fx.WithA(Hue.Main, 0.6f * fade));
                Fx.Spawn(Art.Disk(2, 1f, 0.35f), w.P, Px, 0.04f, FxLayer.Top, order)?.Color(Fx.WithA(Color.white, fade));
                if (trail)
                {
                    Fx.Spawn(Art.Pixel, w.P, Px, 0.3f, FxLayer.Top, order - 2)?.Color(Fx.WithA(Hue.Core, 0.8f * fade), Fx.WithA(Hue.Main, 0.5f * fade), Fx.WithA(Hue.Edge, 0f));
                }
            }
            return true;
        }

        public override void Kill()
        {
            if (A != null && _on.TryGetValue(A.Sid(), out WardHazard h) && h == this)
            {
                _on.Remove(A.Sid());
            }
            foreach (W w in _w)
            {
                if (!w.Gone && Fx.OnScreen(w.P))
                {
                    Fx.Glint(w.P, Px, 0.15f, Color.white, 0.5f);
                }
                w.Gone = true;
            }
        }
    }

    // ------------------------------------------------------------------------------ Spirit Snare --

    /// <summary>A leash of jade light whips out of the caller's hand, catches a foe and drags it in, into its spirits' jaws.</summary>
    internal sealed class SnareHazard : PactHazard
    {
        private readonly Actor _t;
        private readonly long _tid;
        private readonly float _mult;
        private readonly int _level;
        private int _ph;
        private float _pt, _draw;
        private Vector2 _tip;

        public SnareHazard(Actor a, Move by, Hue hue, Actor target, int level, float mult) : base(a, by, hue, Scale.Light)
        {
            _t = target;
            _tid = target.Sid();
            _level = level;
            _mult = mult;
            _tip = Hand();
        }

        private Vector2 Hand()
        {
            return Choreo.BodyAt(A, 0.7f) + new Vector2(A.flip ? -0.15f : 0.15f, 0f);
        }

        private bool Alive => _t != null && _t.Sid() == _tid && _t.isAlive();

        public override bool Tick(float dt)
        {
            Age += dt;
            _pt += dt;
            if (!OwnerOk || !Alive || Age > 2.5f)
            {
                return false;
            }
            Vector2 hand = Hand();
            Vector2 foe = Choreo.BodyAt(_t, 0.5f);
            switch (_ph)
            {
                case 0:
                    {
                        // the leash flies out, curling
                        float k = Mathf.Clamp01(_pt / 0.16f);
                        _tip = Vector2.Lerp(hand, foe, Anim.OutQuad(k));
                        Leash(hand, _tip, 1f - k);
                        if (k >= 1f)
                        {
                            Blow(_t, _mult, Hurt.None, A.current_position, 0f);
                            if (Fx.OnScreen(foe))
                            {
                                Fx.Glint(foe, Px, 0.2f, Color.white, 1f);
                                ChoreoFx.Motes(foe, Px, 6, 8f, 0.3f, Color.white, Hue.Main, FxLayer.Top);
                            }
                            Anim.Sound("event:/SFX/HIT/HitGeneric", _t.current_tile);
                            _ph = 1;
                            _pt = 0f;
                        }
                        break;
                    }
                case 1:
                    {
                        // taut a breath, then the yank
                        Leash(hand, foe, 0f);
                        if (_pt >= 0.14f)
                        {
                            Yank();
                            _ph = 2;
                            _pt = 0f;
                        }
                        break;
                    }
                default:
                    {
                        // it reels in after the foe and fades
                        float k = Mathf.Clamp01(_pt / 0.3f);
                        Leash(hand, Vector2.Lerp(foe, hand, k), 0f, 1f - k);
                        if (k >= 1f)
                        {
                            return false;
                        }
                        break;
                    }
            }
            return true;
        }

        private void Yank()
        {
            Vector2 to = A.current_position - _t.current_position;
            float d = to.magnitude;
            if (d > 1.2f && !Moves.Locked(_t) && !Duels.InDuel(_t))
            {
                Combat.LaunchDir(_t, to / d, Mathf.Max(0f, d - 1.1f * Mathf.Max(1f, K)), 0.5f, 0f);
            }
            if (Fx.OnScreen(Choreo.BodyAt(_t, 0.5f)))
            {
                DuelFx.Starburst(Choreo.BodyAt(_t, 0.5f), Px, 0.35f, Color.white, Hue.Main, Hue.Edge, 0.08f);
            }
            Anim.Sound("event:/SFX/UNIQUE/SpawnWhoosh", _t.current_tile);
            // its beasts fall on the foe it drags in
            double until = Fighter.Now + 2.5 + 0.5 * _level;
            foreach (Spirit s in Pact.Pack(A))
            {
                PactBond b = (PactBond)s.Tag;
                b.Command = _t;
                b.CommandUntil = until;
                SpiritBeast.Rally(s, _t);
            }
        }

        /// <summary>The leash: a chain of light, wavy as it flies, taut once it holds.</summary>
        private void Leash(Vector2 a, Vector2 b, float wave, float alpha = 1f)
        {
            _draw -= Time.deltaTime;
            Vector2 mid = (a + b) * 0.5f;
            if (!Fx.OnScreen(mid) && !Fx.OnScreen(b))
            {
                return;
            }
            Vector2 d = b - a;
            float len = d.magnitude;
            if (len < 0.05f)
            {
                return;
            }
            Vector2 side = new Vector2(-d.y, d.x) / len;
            int n = Mathf.Clamp(Mathf.CeilToInt(len / (2.5f * Px)), 2, 40);
            Sprite link = ChoreoArt.ChainLink();
            float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            for (int i = 0; i <= n; i++)
            {
                float k = i / (float)n;
                Vector2 p = a + d * k + side * Mathf.Sin(k * Mathf.PI * 3f + Age * 30f) * wave * 0.25f * Mathf.Sin(k * Mathf.PI);
                Particle q = Fx.Spawn(link, p, Px, 0.04f, FxLayer.Top, 18);
                if (q == null)
                {
                    return;
                }
                q.Rot = ang + (i % 2 == 0 ? 0f : 90f);
                q.Color(Fx.WithA(Color.Lerp(Color.white, Hue.Main, 0.35f), alpha), Fx.WithA(Hue.Main, 0.85f * alpha));
            }
        }
    }

    // ------------------------------------------------------------------------------- Spirit Totem --

    /// <summary>
    /// A carved totem of spirit light rises from the ground beside its caller: every beat its eyes flash
    /// and a ring of light goes out, healing its caller's beasts in reach and driving them into a frenzy
    /// (II, III: the thunderbird on its top throws a bolt at a foe too).
    /// </summary>
    internal sealed class TotemHazard : PactHazard
    {
        private readonly Vector2 _at;
        private readonly float _life, _reach, _heal;
        private readonly int _level;
        private Particle _p, _glow;
        private float _beat = 0.7f, _bolt = 1.2f, _mote;
        private static readonly HashSet<long> _planted = new HashSet<long>();

        /// <summary>Has it a totem standing now?</summary>
        public static bool Active(Actor a)
        {
            return a != null && _planted.Contains(a.Sid());
        }

        public TotemHazard(Actor a, Move by, Hue hue, Vector2 at, int level, float life) : base(a, by, hue, Scale.Light)
        {
            _at = Combat.Clamp(at);
            _level = level;
            _life = life;
            _reach = (4f + 0.5f * level) * Mathf.Max(1f, K);
            _planted.Add(a.Sid());
            _heal = 0.05f + 0.02f * level;
            float s = Mathf.Max(1f, K);
            _glow = Hold(Art.Disk(9, Art.Ground, 0.8f), _at, Px * s, FxLayer.Ground, 4);
            _glow?.Color(Fx.WithA(Hue.Main, 0f));
            _p = Hold(PactArt.Totem, _at, Px * 0.9f * s, FxLayer.Top, 12);
            if (_p != null)
            {
                _p.SY = 0.05f;
            }
            if (Fx.OnScreen(_at))
            {
                Kit.DustRing(_at, Px, Combat.TileAt(_at), 8, 22f, 0.45f, s);
                SummonCast.Gate(_at, Px, s * 1.2f, Hue);
            }
            Anim.Sound("event:/SFX/EXPLOSIONS/ExplosionSmall", Combat.TileAt(_at));
        }

        private Vector2 Top => _at + new Vector2(0f, 24f * Px * 0.9f * Mathf.Max(1f, K));

        public override bool Tick(float dt)
        {
            Age += dt;
            if (!OwnerHere)
            {
                Kill();
                return false;
            }
            // it rises out of the ground, stands, and sinks back at the end
            float up = Anim.OutBack(Mathf.Clamp01(Age / 0.45f));
            float down = Mathf.Clamp01((Age - _life) / 0.5f);
            if (_p != null)
            {
                _p.SY = Mathf.Max(0.05f, up * (1f - Anim.InQuad(down)));
                _p.SX = 1f + 0.08f * Mathf.Max(0f, 1f - Age / 0.3f);
                _p.Color(Fx.WithA(Color.white, 1f - down));
            }
            float pulse = Mathf.Clamp01(1f - (_beat > 0f ? Mathf.Min(1f, (1.6f - _beat) / 0.3f) : 0f));
            _glow?.Color(Fx.WithA(Hue.Main, (0.18f + 0.15f * Mathf.Sin(Age * 3f)) * (1f - down)));
            if (down >= 1f)
            {
                Kill();
                return false;
            }
            if (Age >= _life || !OwnerOk)
            {
                return true;
            }
            _mote -= dt;
            if (_mote <= 0f && Fx.OnScreen(_at))
            {
                _mote = 0.12f;
                DuelFx.Rising(_at + new Vector2(Random.Range(-0.3f, 0.3f), 0.2f), Px, 1, 4f * Px, Hue.Main);
            }
            _beat -= dt;
            if (_beat <= 0f)
            {
                _beat = 1.6f;
                Pulse();
            }
            if (_level >= 2)
            {
                _bolt -= dt;
                if (_bolt <= 0f)
                {
                    _bolt = 2.2f - 0.3f * _level;
                    Bolt();
                }
            }
            return true;
        }

        /// <summary>Its eyes flash and a ring of light goes out: its caller's beasts in reach are healed and maddened.</summary>
        private void Pulse()
        {
            if (Fx.OnScreen(_at))
            {
                DuelFx.GroundRing(_at, Px, 1f, _reach / Px, 0.6f, 2, 1, Color.white, Fx.WithA(Hue.Main, 0.7f), Fx.WithA(Hue.Edge, 0f));
                float s = Mathf.Max(1f, K) * Px * 0.9f;
                Fx.Glint(_at + new Vector2(-1.5f * s, 18f * s), Px, 0.2f, new Color(1f, 0.85f, 0.4f, 1f), 0.6f);
                Fx.Glint(_at + new Vector2(1.5f * s, 18f * s), Px, 0.2f, new Color(1f, 0.85f, 0.4f, 1f), 0.6f);
                Fx.Glint(_at + new Vector2(0f, 10f * s), Px, 0.2f, new Color(1f, 0.6f, 0.3f, 1f), 0.6f);
            }
            double until = Fighter.Now + 1.9;
            float r2 = _reach * _reach;
            foreach (Spirit s in Pact.Pack(A))
            {
                if ((s.A.current_position - _at).sqrMagnitude > r2)
                {
                    continue;
                }
                PactBond b = (PactBond)s.Tag;
                if (b.FrenzyUntil < until)
                {
                    b.FrenzyUntil = until;
                }
                s.A.restoreHealthPercent(_heal);
                if (Fx.OnScreen(s.A.current_position))
                {
                    Kit.Line(Top, Choreo.BodyAt(s.A, 0.5f), Px, 0.14f, 1, FxLayer.Top, 16, Fx.WithA(Color.white, 0.8f), Fx.WithA(Hue.Main, 0.5f), Fx.WithA(Hue.Edge, 0f));
                    ChoreoFx.Motes(Choreo.BodyAt(s.A, 0.5f), Px, 4, 6f, 0.4f, Color.white, Hue.Main, FxLayer.Top);
                }
            }
            if (OwnerOk && (A.current_position - _at).sqrMagnitude <= r2)
            {
                A.restoreHealthPercent(_heal * 0.4f);
            }
        }

        /// <summary>The thunderbird on its top throws a bolt of spirit lightning at a foe in reach.</summary>
        private void Bolt()
        {
            List<Actor> foes = Foes(_at, _reach * 1.2f);
            if (foes.Count == 0)
            {
                return;
            }
            Actor v = foes[Random.Range(0, foes.Count)];
            Vector2 from = Top;
            Vector2 to = Choreo.BodyAt(v, 0.5f);
            if (Fx.OnScreen(to) || Fx.OnScreen(from))
            {
                PrimFx.Bolt(from, to, 0.06f * Mathf.Max(1f, K), 0.16f, Hue.Main, FxLayer.Top, 26, false, 1);
                Kit.Flash(to, Px, 5, 0.1f, Fx.WithA(Color.white, 0.8f));
            }
            Blow(v, 0.3f + 0.12f * _level, Hurt.Flinch, from, 0.15f);
            Anim.Sound("event:/SFX/HIT/HitGeneric", v.current_tile);
        }

        public override void Kill()
        {
            Drop(ref _p);
            Drop(ref _glow);
            _planted.Remove(AId);
        }
    }

    // ------------------------------------------------------------------------------- Pack Frenzy --

    internal static class PackFrenzy
    {
        /// <summary>The caller's roar: every beast of it within reach roars back and fights in a frenzy for 'secs' (and is healed a little).</summary>
        public static int Roar(Actor a, Hue h, float secs, float heal, float reach)
        {
            Vector2 at = a.current_position;
            float px = Choreo.PxOf(a), k = Mathf.Max(1f, Choreo.KOf(a));
            if (Fx.OnScreen(at))
            {
                DuelFx.GroundRing(at, px, 1f, reach / px * 0.5f, 0.6f, 3, 1, Color.white, new Color(1f, 0.6f, 0.25f, 0.9f), new Color(0.9f, 0.2f, 0.1f, 0f));
                Fx.Ring(Choreo.BodyAt(a, 0.75f), px, 0.4f, 2f, 12f * k, 2, 1, FxLayer.Top, 20, 1f, 2f, Color.white, new Color(1f, 0.55f, 0.2f, 0.8f), new Color(1f, 0.2f, 0.1f, 0f));
            }
            Anim.Sound("event:/SFX/EXPLOSIONS/ExplosionSmall", a.current_tile);
            double until = Fighter.Now + secs;
            int n = 0;
            foreach (Spirit s in Pact.Pack(a))
            {
                if ((s.A.current_position - at).sqrMagnitude > reach * reach)
                {
                    continue;
                }
                n++;
                PactBond b = (PactBond)s.Tag;
                b.FrenzyUntil = until;
                s.A.restoreHealthPercent(heal);
                Vector2 p = s.A.current_position;
                if (Fx.OnScreen(p))
                {
                    float sk = Mathf.Sqrt(b.Kind.Size);
                    DuelFx.GroundRing(p, px, 1f, 9f * sk, 0.45f, 2, 1, Color.white, new Color(1f, 0.6f, 0.25f, 0.85f), new Color(0.9f, 0.2f, 0.1f, 0f));
                    DuelFx.Embers(Choreo.BodyAt(s.A, 0.6f), px, Fx.Count(8), 6f * sk, new Color(1f, 0.45f, 0.2f, 1f));
                    Fx.Glint(Choreo.BodyAt(s.A, 0.8f), px, 0.25f, new Color(1f, 0.9f, 0.6f, 1f), 0.9f * sk);
                    Kit.Line(Choreo.BodyAt(a, 0.7f), Choreo.BodyAt(s.A, 0.6f), px, 0.18f, 1, FxLayer.Top, 15, Fx.WithA(Color.white, 0.85f), new Color(1f, 0.55f, 0.2f, 0.6f), new Color(1f, 0.2f, 0.1f, 0f));
                }
            }
            return n;
        }
    }

    // --------------------------------------------------------------------------------- Soul Swap --

    /// <summary>
    /// The caller and one of its beasts trade places in a flash: it comes apart into light, is where the beast was,
    /// and the beast stands where it stood, its arrival a ring of light that throws the foes round it back.
    /// </summary>
    internal sealed class SoulSwap : Move
    {
        private readonly Spirit _s;
        private readonly Hue _hue;
        private readonly float _mult;
        private Vector2 _from, _to;
        private bool _swapped;

        public SoulSwap(Actor a, Technique tech, int level, Spirit beast, float mult) : base(a)
        {
            Tech = tech;
            Level = level;
            _s = beast;
            _mult = mult;
            _hue = Hue.For(a, School.SpiritPact, level);
            _from = a.current_position;
        }

        public override bool Interruptible => false;
        public override bool SuperArmor => true;

        public override void Tick(float dt)
        {
            float k = Mathf.Clamp01(T / 0.14f);
            if (!_swapped)
            {
                // it thins into light
                Pose.SX = 1f - 0.7f * k;
                Pose.SY = 1f + 0.3f * k;
                if (Fx.OnScreen(Pose.Ground) && ((int)(T * 60f) & 1) == 0)
                {
                    ChoreoFx.Motes(BodyPos(), Px, 2, 6f, 0.3f, Color.white, _hue.Main, FxLayer.Top);
                }
                if (k >= 1f)
                {
                    Swap();
                }
                return;
            }
            float j = Mathf.Clamp01((T - 0.14f) / 0.16f);
            Pose.SX = Mathf.Lerp(0.3f, 1f, Anim.OutBack(j));
            Pose.SY = Mathf.Lerp(1.3f, 1f, Anim.OutQuad(j));
            if (j >= 1f)
            {
                Pose.SX = Pose.SY = 1f;
                Finished = true;
            }
        }

        private void Swap()
        {
            _swapped = true;
            if (_s == null || !_s.Valid || _s.Leaving)
            {
                return;
            }
            _to = _s.A.current_position;
            if (Fx.OnScreen(_from) || Fx.OnScreen(_to))
            {
                Fx.Afterimage(this, 0.35f, Fx.WithA(_hue.Main, 0.6f), Fx.WithA(_hue.Edge, 0f));
                Vector2 up = new Vector2(0f, 3f * Px);
                Kit.Line(_from + up, _to + up, Px, 0.22f, 2, FxLayer.Top, 16, Color.white, Fx.WithA(_hue.Main, 0.7f), Fx.WithA(_hue.Edge, 0f));
                Kit.Line(_from + up * 1.6f, _to + up * 1.6f, Px, 0.18f, 1, FxLayer.Top, 16, Color.white, Fx.WithA(_s.Look.Edge, 0.7f), Fx.WithA(_s.Look.Mote2, 0f));
            }
            Pose.Ground = _to;
            if (Moves.TryGet(_s.A, out Move m) && m is SpiritBeast sb && !sb.Puppet)
            {
                sb.BlinkTo(_from);
            }
            if (Fx.OnScreen(_to))
            {
                Fx.Glint(BodyPos(), Px, 0.3f, Color.white, 1.2f);
            }
            Anim.Sound("event:/SFX/UNIQUE/SpawnWhoosh", A.current_tile);
            // the beast's arrival where its caller stood throws back the foes that were on it
            float r = 1.6f * Mathf.Max(1f, K);
            if (Fx.OnScreen(_from))
            {
                DuelFx.GroundRing(_from, Px, 1f, 13f * Mathf.Max(1f, K), 0.45f, 2, 1, Color.white, Fx.WithA(_s.Look.Edge, 0.85f), Fx.WithA(_s.Look.Mote2, 0f));
                DuelFx.Starburst(_from + new Vector2(0f, 0.3f), Px, 0.6f, Color.white, _s.Look.Edge, _s.Look.Mote2, 0.1f);
            }
            WorldTile t = Combat.TileAt(_from);
            if (t == null)
            {
                return;
            }
            Actor first = null;
            foreach (Actor u in Finder.getUnitsFromChunk(t, 1))
            {
                if (u == null || u == A || !u.isAlive() || Spirits.Is(u) || !Combat.IsFoe(A, u) || (u.current_position - _from).sqrMagnitude > r * r)
                {
                    continue;
                }
                if (!Choreo.FairBlow(A, u, this, out float cm, out bool full, true) || Combat.Reach(this, u, true) != Contact.Hit)
                {
                    continue;
                }
                Combat.Hit(A, u, _mult * cm, true, false, 0f, this);
                if (u.isAlive() && full && !Moves.Locked(u))
                {
                    Vector2 away = u.current_position - _from;
                    Victims.Hurt(u, A, this, Impact.Of(Hurt.Reel, away.sqrMagnitude > 1e-4f ? away.normalized : Vector2.right, 0.8f));
                }
                first = first ?? u;
            }
            if (first != null)
            {
                SpiritBeast.Rally(_s, first);
            }
        }
    }
}
