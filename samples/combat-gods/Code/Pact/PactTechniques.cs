using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Sakuga
{
    // =====================================================================================================
    // The Spirit Pact's techniques. A summoner calls (wolves, a bear, a legion of its own kind, a behemoth),
    // commands (Pack Command, Soul Chains), and at the top calls the great spirits (Pact/PactHazards.cs).
    // Its own hand only throws wisps.
    // =====================================================================================================

    /// <summary>
    /// The summoner's casting: it raises a hand, a pact sigil draws itself at its feet and motes spiral in;
    /// at the casting's height 'cast' is called once (the summons, the command), then it settles.
    /// </summary>
    internal sealed class SummonCast : Move
    {
        private readonly float _dur;
        private readonly Action<SummonCast> _cast;
        private readonly Hue _hue;
        private bool _done;
        private float _beat;

        public readonly Actor Target;
        public Vector2 Point;

        public SummonCast(Actor a, Technique tech, int level, Actor target, Vector2 point, float dur, Action<SummonCast> cast) : base(a)
        {
            Tech = tech;
            Level = level;
            Target = target;
            Point = point;
            _dur = dur;
            _cast = cast;
            _hue = Hue.For(a, School.SpiritPact, level);
            Pose.FaceRight = target != null ? target.current_position.x >= a.current_position.x : point.x >= a.current_position.x;
        }

        public override Actor Aim => Target;
        public Hue HueOf => _hue;

        public override void Tick(float dt)
        {
            float k = Mathf.Clamp01(T / _dur);
            float rise = Anim.OutQuad(Mathf.Clamp01(k / 0.6f));
            Pose.Rot = -6f * rise;
            Pose.SY = 1f + 0.06f * rise;
            Pose.SX = 1f - 0.03f * rise;
            Pose.Height = 1.2f * A.actor_scale * rise;
            _beat -= dt;
            if (_beat <= 0f && !_done && Fx.OnScreen(Pose.Ground))
            {
                _beat = 0.04f;
                Vector2 hand = HeadPos() + new Vector2((Pose.FaceRight ? 1f : -1f) * 1.5f * Px, 1f * Px);
                SchoolStyle.Gather(School.SpiritPact, hand, BodyPos(), Pose.Ground, Px, K, k, _hue, Target);
            }
            if (!_done && k >= 0.72f)
            {
                _done = true;
                if (Fx.OnScreen(Pose.Ground))
                {
                    Fx.Spawn(ChoreoArt.Sigil(Mathf.RoundToInt(9f * K)), Pose.Ground, Px, 0.6f, FxLayer.Ground, 5)?
                        .Color(Fx.WithA(Color.white, 0.95f), Fx.WithA(_hue.Main, 0.85f), Fx.WithA(_hue.Edge, 0f));
                    Fx.Glint(HeadPos(), Px, 0.3f, Color.white, 1.1f);
                }
                try
                {
                    _cast?.Invoke(this);
                }
                catch (Exception e)
                {
                    SakugaMod.Report("pact cast " + (Tech != null ? Tech.Id : "?"), e);
                }
            }
            if (T >= _dur + 0.14f)
            {
                Pose.Rot = 0f;
                Pose.SX = Pose.SY = 1f;
                Pose.Height = 0f;
                Finished = true;
            }
        }

        /// <summary>A summoning circle and a pillar of light at a spot (where a spirit comes into the world).</summary>
        public static void Gate(Vector2 at, float px, float k, Hue h)
        {
            if (!Fx.OnScreen(at))
            {
                return;
            }
            Particle s = Fx.Spawn(ChoreoArt.Sigil(Mathf.Clamp(Mathf.RoundToInt(7f * k), 5, 40)), at, px, 0.9f, FxLayer.Ground, 5);
            if (s != null)
            {
                s.Color(Fx.WithA(Color.white, 0f), Fx.WithA(Color.white, 0.95f), Fx.WithA(h.Main, 0.8f), Fx.WithA(h.Edge, 0f));
                s.Spin = 90f;
            }
            PrimFx.Ray(at, 90f, 9f * px * k * 3f, 3f * px * k, 0.4f, FxLayer.Top, 17, false, Fx.WithA(Color.white, 0.9f), Fx.WithA(h.Main, 0.7f), Fx.WithA(h.Edge, 0f));
            DuelFx.Rising(at + new Vector2(0f, 2f * px), px, Fx.Count(6), 5f * px * k, h.Main);
        }
    }

    /// <summary>A Spirit Pact technique.</summary>
    internal abstract class PactTech : Technique
    {
        public override School School => School.SpiritPact;

        protected static Actor Nearest(Ctx c)
        {
            if (c.ForceTarget != null)
            {
                return c.ForceTarget;
            }
            if (c.Target != null && c.Enemies.Contains(c.Target))
            {
                return c.Target;
            }
            return c.Enemies.Count > 0 ? c.Enemies[0] : null;
        }

        /// <summary>Spots for 'n' spirits round the caller, on the side of 'toward'.</summary>
        protected static List<Vector2> Spots(Actor a, Vector2 toward, int n, float r)
        {
            List<Vector2> list = new List<Vector2>(n);
            Vector2 p = a.current_position;
            Vector2 d = toward - p;
            float baseAng = d.sqrMagnitude > 0.01f ? Mathf.Atan2(d.y, d.x) : (a.flip ? 0f : Mathf.PI);
            for (int i = 0; i < n; i++)
            {
                float off = n == 1 ? 0f : Mathf.Lerp(-1.1f, 1.1f, i / (float)(n - 1));
                float ang = baseAng + off;
                list.Add(p + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang) * 0.75f) * r);
            }
            return list;
        }
    }

    /// <summary>Calls summoned beasts: the more room under its cap and the more foes, the more it wants to.</summary>
    internal abstract class SummonTech : PactTech
    {
        protected abstract SummonKind Kind { get; }
        protected abstract int CountAt(int level);
        protected virtual float CastTime => 0.55f;
        protected virtual float Worth => 1f;

        public override Role Role => Role.Single;
        public override Form Forms => Form.Ki | Form.Clone;

        public override Plan Plan(Ctx c, int level)
        {
            int room = Pact.Room(c.Self);
            if (room <= 0)
            {
                return null;
            }
            Actor t = Nearest(c);
            if (t == null)
            {
                return null;
            }
            int beasts = Pact.Beasts(c.Self);
            int n = Mathf.Min(room, CountAt(level));
            float empty = room / (float)Mathf.Max(1, Pact.Cap(c.Self));
            float score = c.D * Worth * (2.2f + 1.4f * n) * (beasts == 0 ? 1.9f : 1f + 0.5f * empty) * (c.Near4 > 0 ? 1.25f : 1f);
            return new Plan { Target = t, Point = t.current_position, Score = score, Count = n };
        }

        public override bool Begin(Actor a, Plan p)
        {
            int room = Pact.Room(a);
            int n = Mathf.Min(room, CountAt(p.Level));
            if (n <= 0)
            {
                return false;
            }
            Vector2 toward = p.Target != null ? p.Target.current_position : p.Point;
            SummonKind kind = Kind;
            float r = 1.4f + 0.4f * kind.Size;
            List<Vector2> spots = Spots(a, toward, n, r);
            Hue h = Hue.For(a, School.SpiritPact, p.Level);
            float px = Choreo.PxOf(a), k = Choreo.KOf(a);
            foreach (Vector2 s in spots)
            {
                SummonCast.Gate(s, px, k * Mathf.Sqrt(kind.Size), h);
            }
            int level = p.Level;
            SummonCast cast = new SummonCast(a, this, level, p.Target, toward, CastTime * Mathf.Lerp(1f, 0.75f, ((int)Tiers.Of(a) - 1) / 5f), m =>
            {
                foreach (Vector2 s in spots)
                {
                    Pact.Summon(m.A, kind, s, level);
                }
                Anim.Sound("event:/SFX/UNIQUE/SpawnWhoosh", m.A.current_tile);
            });
            return Moves.Start(cast);
        }
    }

    // ---------------------------------------------------------------------------------- Novice --

    /// <summary>SPIRIT WOLF (Novice): a wolf of jade light out of a pact circle (I one, II two, III three).</summary>
    internal sealed class SpiritWolfTech : SummonTech
    {
        public override string Id => "spirit_wolf";
        public override Tier Entry => Tier.Novice;
        public override float[] ManaCost => new[] { 8f, 12f, 16f };
        public override float[] Cooldown => new[] { 7f, 8f, 9f };
        protected override SummonKind Kind => Pact.Wolf;
        protected override int CountAt(int level) => level;
    }

    /// <summary>
    /// WISP LANCE (Novice): the summoner's own hand. Wisps of jade light spin up round its palm and fly
    /// at a foe on curving paths, each one a small blow (I three, II four, III five).
    /// </summary>
    internal sealed class WispLanceTech : PactTech
    {
        public override string Id => "wisp_lance";
        public override Tier Entry => Tier.Novice;
        public override Role Role => Role.Single;
        public override Form Forms => Form.Ki | Form.Projectile;
        public override float[] ManaCost => new[] { 6f, 9f, 13f };
        public override float[] Cooldown => new[] { 4f, 4.5f, 5f };

        public override Plan Plan(Ctx c, int level)
        {
            Actor t = Nearest(c);
            if (t == null || !c.Forced && (c.Dist(t) > 7.5f || !c.Allowed(t)))
            {
                return null;
            }
            int n = 2 + level;
            return new Plan { Target = t, Point = t.current_position, Score = c.Expected(t, 0.42f * n) };
        }

        public override bool Begin(Actor a, Plan p)
        {
            Actor t = p.Target;
            if (t == null)
            {
                return false;
            }
            int n = 2 + p.Level;
            int level = p.Level;
            SummonCast cast = new SummonCast(a, this, level, t, t.current_position, 0.32f, m =>
            {
                Areas.Add(new WispHazard(m.A, m, m.HueOf, t, n, 0.42f));
            });
            return Moves.Start(cast);
        }
    }

    // ----------------------------------------------------------------------------------- Adept --

    /// <summary>SPIRIT BEAR (Adept): a great bear of moonlight that guards its caller and draws its attackers.</summary>
    internal sealed class SpiritBearTech : SummonTech
    {
        public override string Id => "spirit_bear";
        public override Tier Entry => Tier.Adept;
        public override float[] ManaCost => new[] { 14f, 20f, 28f };
        public override float[] Cooldown => new[] { 10f, 11f, 12f };
        protected override SummonKind Kind => Pact.Bear;
        protected override int CountAt(int level) => level >= 3 ? 2 : 1;
        protected override float Worth => 1.2f;
        protected override float CastTime => 0.6f;
    }

    /// <summary>
    /// HAWK FLIGHT (Adept): spirit hawks wheel over its head and stoop on its foes again and again, each
    /// dive a blow (I three hawks for eight seconds, II four for ten, III six for twelve).
    /// </summary>
    internal sealed class HawkFlightTech : PactTech
    {
        public override string Id => "hawk_flight";
        public override Tier Entry => Tier.Adept;
        public override Role Role => Role.Area;
        public override Form Forms => Form.Ki | Form.Aerial | Form.Projectile;
        public override float[] ManaCost => new[] { 14f, 22f, 30f };
        public override float[] Cooldown => new[] { 11f, 12f, 13f };

        public override Plan Plan(Ctx c, int level)
        {
            Actor t = Nearest(c);
            if (t == null || !c.Forced && c.Dist(t) > 8f)
            {
                return null;
            }
            int foes = c.CountNear(c.Pos, 8f);
            return new Plan { Target = t, Point = c.Pos, Score = c.D * (1.6f + 0.35f * Mathf.Min(foes, 8)) * (0.9f + 0.15f * level), AreaRadius = 8f };
        }

        public override bool Begin(Actor a, Plan p)
        {
            int n = p.Level == 1 ? 3 : p.Level == 2 ? 4 : 6;
            float life = 6f + 2f * p.Level;
            int level = p.Level;
            SummonCast cast = new SummonCast(a, this, level, p.Target, a.current_position, 0.45f, m =>
            {
                Areas.Add(new HawkHazard(m.A, m, m.HueOf, n, life, level));
            });
            return Moves.Start(cast);
        }
    }

    // ---------------------------------------------------------------------------------- Expert --

    /// <summary>
    /// PACK COMMAND (Expert): it points, a jade mark burns on the foe, and every spirit it has falls on
    /// that one at once, lunging from wherever they are; at III a great spirit maw bites through it
    /// when they have.
    /// </summary>
    internal sealed class PackCommandTech : PactTech
    {
        public override string Id => "pack_command";
        public override Tier Entry => Tier.Expert;
        public override Role Role => Role.Single;
        public override Form Forms => Form.Ki | Form.Feint;
        public override float[] ManaCost => new[] { 12f, 18f, 26f };
        public override float[] Cooldown => new[] { 8f, 8.5f, 9f };

        public override Plan Plan(Ctx c, int level)
        {
            int beasts = Pact.Beasts(c.Self);
            if (beasts <= 0)
            {
                return null;
            }
            Actor t = c.ForceTarget;
            if (t == null)
            {
                // the most dangerous foe near: the one going for it, else the strongest within reach
                float best = 0f;
                foreach (Actor e in c.Enemies)
                {
                    if (c.Dist(e) > 9f)
                    {
                        continue;
                    }
                    float th = c.Threat(e) + (e.has_attack_target && e.attack_target == c.Self ? 2f : 0f);
                    if (th > best)
                    {
                        best = th;
                        t = e;
                    }
                }
            }
            if (t == null)
            {
                return null;
            }
            return new Plan { Target = t, Point = t.current_position, Score = c.D * (1.4f + 1.1f * beasts) * (0.9f + 0.1f * level) };
        }

        public override bool Begin(Actor a, Plan p)
        {
            Actor t = p.Target;
            if (t == null || !t.isAlive())
            {
                return false;
            }
            int level = p.Level;
            SummonCast cast = new SummonCast(a, this, level, t, t.current_position, 0.28f, m =>
            {
                Hue h = m.HueOf;
                if (Fx.OnScreen(t.current_position))
                {
                    Kit.Mark(t, h.Main, 1.4f, 1f);
                }
                double until = Fighter.Now + 4.5;
                foreach (Spirit s in Spirits.All)
                {
                    if (s.Owner == m.A && s.Tag is PactBond b && s.Valid && !s.Leaving)
                    {
                        b.Command = t;
                        b.CommandUntil = until;
                        SpiritBeast.Rally(s, t);
                    }
                }
                if (level >= 3)
                {
                    Areas.Add(new MawHazard(m.A, m, h, t, 0.75f, 1.6f));
                }
            });
            return Moves.Start(cast);
        }
    }

    /// <summary>
    /// SOUL CHAINS (Expert): chains of jade light burst from the ground round a foe and bind it where it
    /// stands (I 1.4 s, II 1.8, III 2.4), and its caller's spirits fall on it while it is held.
    /// </summary>
    internal sealed class SoulChainsTech : PactTech
    {
        public override string Id => "soul_chains";
        public override Tier Entry => Tier.Expert;
        public override Role Role => Role.Single;
        public override Form Forms => Form.Ki | Form.Grab;
        public override float[] ManaCost => new[] { 16f, 24f, 34f };
        public override float[] Cooldown => new[] { 10f, 11f, 12f };

        public override Plan Plan(Ctx c, int level)
        {
            Actor t = Nearest(c);
            if (t == null || !c.Forced && (c.Dist(t) > 8f || !c.Allowed(t)) || Moves.Locked(t))
            {
                return null;
            }
            float beasts = Pact.Beasts(c.Self);
            return new Plan { Target = t, Point = t.current_position, Score = c.Expected(t, 0.7f + 0.15f * level) + c.D * (0.8f + 0.7f * beasts) };
        }

        public override bool Begin(Actor a, Plan p)
        {
            Actor t = p.Target;
            if (t == null || !t.isAlive())
            {
                return false;
            }
            int level = p.Level;
            float hold = level == 1 ? 1.4f : level == 2 ? 1.8f : 2.4f;
            SummonCast cast = new SummonCast(a, this, level, t, t.current_position, 0.35f, m =>
            {
                if (!t.isAlive() || !Combat.IsFoe(m.A, t))
                {
                    return;
                }
                Contact ct = Combat.Reach(m, t, false);
                if (ct != Contact.Hit)
                {
                    return;
                }
                Combat.Hit(m.A, t, 0.6f + 0.15f * level, false, true, 0f, m);
                Bound.Begin(t, m.A, hold, m.HueOf);
                double until = Fighter.Now + hold + 1.5;
                foreach (Spirit s in Spirits.All)
                {
                    if (s.Owner == m.A && s.Tag is PactBond b && s.Valid && !s.Leaving)
                    {
                        b.Command = t;
                        b.CommandUntil = until;
                        SpiritBeast.Rally(s, t);
                    }
                }
            });
            return Moves.Start(cast);
        }
    }

    /// <summary>A foe held by Soul Chains: it strains where it stands, the chains of light pulled taut on it.</summary>
    internal sealed class Bound : Move
    {
        private readonly float _hold;
        private readonly Hue _hue;
        private readonly Actor _by;
        private readonly Vector2[] _anchor = new Vector2[4];
        private float _draw;

        private Bound(Actor v, Actor by, float hold, Hue hue) : base(v)
        {
            _hold = hold;
            _hue = hue;
            _by = by;
            Vector2 p = v.current_position;
            float r = 1.5f * Mathf.Max(1f, Choreo.KOf(v));
            for (int i = 0; i < 4; i++)
            {
                float ang = (45f + 90f * i + Random.Range(-15f, 15f)) * Mathf.Deg2Rad;
                _anchor[i] = p + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang) * 0.6f) * r;
            }
        }

        public override bool Interruptible => true;
        public override bool SuperArmor => false;

        public static bool Begin(Actor v, Actor by, float hold, Hue hue)
        {
            if (v == null || !v.isAlive() || Weights.Heavy(v) || Primordials.Any && Primordials.Is(v) && !Primordials.Is(by) || Moves.Locked(v))
            {
                return false;
            }
            Moves.Interrupt(v);
            Bound b = new Bound(v, by, hold, hue);
            if (!Moves.Start(b))
            {
                return false;
            }
            if (Fx.OnScreen(v.current_position))
            {
                for (int i = 0; i < 4; i++)
                {
                    Kit.DustRing(b._anchor[i], b.Px, Combat.TileAt(b._anchor[i]), 3, 14f, 0.4f, b.K);
                }
                Anim.Sound("event:/SFX/OTHER/Punch", v.current_tile);
            }
            return true;
        }

        public override void Tick(float dt)
        {
            Pose.Nudge = new Vector2(((int)(T * 40f) & 1) == 0 ? 0.5f : -0.5f, 0f);
            Pose.SX = 1f + 0.03f * Mathf.Sin(T * 30f);
            _draw -= dt;
            if (_draw <= 0f && Fx.OnScreen(Pose.Ground))
            {
                _draw = 0.05f;
                Vector2 body = BodyPos();
                float grow = Mathf.Clamp01(T / 0.15f);
                for (int i = 0; i < 4; i++)
                {
                    Vector2 to = Vector2.Lerp(_anchor[i], body, grow);
                    Chain(_anchor[i], to);
                }
            }
            if (T >= _hold)
            {
                Pose.Nudge = Vector2.zero;
                Pose.SX = 1f;
                if (Fx.OnScreen(Pose.Ground))
                {
                    ChoreoFx.Motes(BodyPos(), Px, 10, 12f * K, 0.4f, Color.white, _hue.Main, FxLayer.Over);
                }
                Finished = true;
            }
        }

        private void Chain(Vector2 from, Vector2 to)
        {
            Vector2 d = to - from;
            float len = d.magnitude;
            if (len < 0.05f)
            {
                return;
            }
            float step = 3f * Px;
            int n = Mathf.Clamp(Mathf.CeilToInt(len / step), 1, 30);
            float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            Sprite link = ChoreoArt.ChainLink();
            for (int i = 0; i <= n; i++)
            {
                Particle p = Fx.Spawn(link, from + d * (i / (float)n), Px, 0.06f, FxLayer.Top, 18);
                if (p == null)
                {
                    return;
                }
                p.Rot = ang + (i % 2 == 0 ? 0f : 90f);
                p.Color(Color.Lerp(Color.white, _hue.Main, 0.35f), Fx.WithA(_hue.Main, 0.85f));
            }
        }
    }

    // ---------------------------------------------------------------------------------- Master --

    /// <summary>SPECTRAL LEGION (Master): warriors of its own kind rise in violet light (I three, II four, III five).</summary>
    internal sealed class SpectralLegionTech : SummonTech
    {
        public override string Id => "spectral_legion";
        public override Tier Entry => Tier.Master;
        public override float[] ManaCost => new[] { 26f, 36f, 48f };
        public override float[] Cooldown => new[] { 16f, 17f, 18f };
        protected override SummonKind Kind => Pact.Legion;
        protected override int CountAt(int level) => level == 1 ? 3 : level == 2 ? 4 : 5;
        protected override float Worth => 1.1f;
        protected override float CastTime => 0.7f;
    }

    /// <summary>
    /// PHOENIX RITE (Master): a phoenix of living fire rises from a pact circle, wheels over the battle
    /// and stoops on the thickest knots of its caller's foes, bursting into flame on them (I two
    /// stoops, II three, III four), then climbs away in a rain of embers.
    /// </summary>
    internal sealed class PhoenixRiteTech : PactTech
    {
        public override string Id => "phoenix_rite";
        public override Tier Entry => Tier.Master;
        public override Role Role => Role.Area;
        public override Form Forms => Form.Ki | Form.Aerial | Form.Area;
        public override float[] ManaCost => new[] { 30f, 42f, 56f };
        public override float[] Cooldown => new[] { 16f, 17f, 18f };
        public override Scale Scale => Scale.Heavy;

        public override Plan Plan(Ctx c, int level)
        {
            Actor t = Nearest(c);
            if (t == null || !c.Forced && c.Dist(t) > 10f)
            {
                return null;
            }
            int foes = c.CountNear(t.current_position, 2.2f);
            if (!c.Forced && foes < 2 && c.Enemies.Count < 3 && c.Threat(t) < 1.5f)
            {
                return null;
            }
            return new Plan { Target = t, Point = t.current_position, Score = c.D * (2.4f + 0.6f * foes) * (0.9f + 0.15f * level), AreaRadius = 2.2f };
        }

        public override bool Begin(Actor a, Plan p)
        {
            int level = p.Level;
            SummonCast cast = new SummonCast(a, this, level, p.Target, p.Point, 0.6f, m =>
            {
                Areas.Add(new PhoenixHazard(m.A, m, m.HueOf, level, p.Target));
            });
            return Moves.Start(cast);
        }
    }

    // ----------------------------------------------------------------------------- Grandmaster --

    /// <summary>SPIRIT BEHEMOTH (Grandmaster): a colossal beast of gold light that charges through enemy lines.</summary>
    internal sealed class SpiritBehemothTech : SummonTech
    {
        public override string Id => "spirit_behemoth";
        public override Tier Entry => Tier.Grandmaster;
        public override float[] ManaCost => new[] { 70f, 95f, 120f };
        public override float[] Cooldown => new[] { 24f, 26f, 28f };
        public override Scale Scale => Scale.Heavy;
        protected override SummonKind Kind => Pact.Behemoth;
        protected override int CountAt(int level) => level >= 3 ? 2 : 1;
        protected override float Worth => 1.8f;
        protected override float CastTime => 0.8f;
    }

    /// <summary>
    /// SPIRIT STORM (Grandmaster): a whirlwind of spirit hawks and wisps wraps round its caller and
    /// shreds whoever comes near, and the caller fights on from its eye (I seven seconds, II eight,
    /// III nine).
    /// </summary>
    internal sealed class SpiritStormTech : PactTech
    {
        public override string Id => "spirit_storm";
        public override Tier Entry => Tier.Grandmaster;
        public override Role Role => Role.Area;
        public override Form Forms => Form.Ki | Form.Area | Form.Guard;
        public override float[] ManaCost => new[] { 60f, 80f, 100f };
        public override float[] Cooldown => new[] { 20f, 21f, 22f };

        public override Plan Plan(Ctx c, int level)
        {
            Actor t = Nearest(c);
            if (t == null)
            {
                return null;
            }
            int near = c.CountNear(c.Pos, 3.2f);
            if (!c.Forced && near < 2 && !c.Outnumbered)
            {
                return null;
            }
            return new Plan { Target = t, Point = c.Pos, Score = c.D * (1.8f + 0.9f * near) * (0.9f + 0.15f * level), AreaRadius = 3f };
        }

        public override bool Begin(Actor a, Plan p)
        {
            int level = p.Level;
            SummonCast cast = new SummonCast(a, this, level, p.Target, a.current_position, 0.5f, m =>
            {
                Areas.Add(new StormHazard(m.A, m, m.HueOf, level));
            });
            return Moves.Start(cast);
        }
    }

    // ------------------------------------------------------------------------------------- God --

    /// <summary>
    /// CELESTIAL SERPENT (God): the sky opens in a ring of light and a serpent dragon of gold pours out of
    /// it, coils through the battle (everything its body passes over is thrown), calls lightning on its
    /// caller's foes, and at the last rears up and dives into the thick of them.
    /// </summary>
    internal sealed class CelestialSerpentTech : PactTech
    {
        public override string Id => "celestial_serpent";
        public override Tier Entry => Tier.God;
        public override Role Role => Role.Area;
        public override Form Forms => Form.Ki | Form.Area | Form.Aerial | Form.Beam;
        public override float[] ManaCost => new[] { 150f, 200f, 250f };
        public override float[] Cooldown => new[] { 34f, 36f, 38f };
        public override Scale Scale => Scale.Heavy;

        public override Plan Plan(Ctx c, int level)
        {
            Actor t = Nearest(c);
            if (t == null || !c.Forced && c.Dist(t) > 14f)
            {
                return null;
            }
            int foes = c.CountNear(c.Pos, 10f);
            if (!c.Forced && foes < 3 && c.Threat(t) < 2.5f)
            {
                return null;
            }
            return new Plan { Target = t, Point = t.current_position, Score = c.D * (4f + 0.7f * foes) * (0.9f + 0.1f * level), AreaRadius = 6f };
        }

        public override bool Begin(Actor a, Plan p)
        {
            int level = p.Level;
            SummonCast cast = new SummonCast(a, this, level, p.Target, p.Point, 0.75f, m =>
            {
                Areas.Add(new SerpentHazard(m.A, m, level, p.Target));
            });
            return Moves.Start(cast);
        }
    }

    /// <summary>
    /// NIGHT PARADE (God): a hundred spirits answer at once: a stampede of spirit beasts (wolves, bears,
    /// rhinos, buffalo, hyenas, foxes) thunders out of the light behind its caller and across the
    /// battle in a wide band, trampling and throwing every foe in its way (I twelve beasts, II sixteen,
    /// III twenty).
    /// </summary>
    internal sealed class NightParadeTech : PactTech
    {
        public override string Id => "night_parade";
        public override Tier Entry => Tier.God;
        public override Role Role => Role.Line;
        public override Form Forms => Form.Ki | Form.Line | Form.Dash | Form.Area;
        public override float[] ManaCost => new[] { 140f, 190f, 240f };
        public override float[] Cooldown => new[] { 30f, 32f, 34f };
        public override Scale Scale => Scale.Heavy;

        public override Plan Plan(Ctx c, int level)
        {
            Actor t = Nearest(c);
            if (t == null || !c.Forced && c.Dist(t) > 12f)
            {
                return null;
            }
            Vector2 dir = (t.current_position - c.Pos).normalized;
            int inBand = c.OnRay(dir, 16f, 3.5f);
            if (!c.Forced && inBand < 4)
            {
                return null;
            }
            return new Plan { Target = t, Point = t.current_position, Dir = dir, Score = c.D * (3f + 0.8f * inBand) * (0.9f + 0.1f * level), Count = inBand };
        }

        public override bool Begin(Actor a, Plan p)
        {
            int level = p.Level;
            Vector2 dir = p.Dir.sqrMagnitude > 0.01f ? p.Dir : (p.Point - a.current_position).normalized;
            SummonCast cast = new SummonCast(a, this, level, p.Target, p.Point, 0.6f, m =>
            {
                Areas.Add(new ParadeHazard(m.A, m, m.HueOf, level, dir));
            });
            return Moves.Start(cast);
        }
    }
}
