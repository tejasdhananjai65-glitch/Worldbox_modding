using System.Collections.Generic;
using UnityEngine;

namespace Sakuga
{
    // =====================================================================================================
    // More of the Spirit Pact: five more techniques at every tier. Passing spirits that strike once (a fox's
    // fang, a viper rising, a ram's charge, a crab's clamp, a tiger's claws, a crocodile's death roll, a
    // great toad, a colossus, unicorns), more beasts to call (foxes, a tortoise, a tiger, an ape, wraiths, a
    // scorpion), swarms, wards, a totem, and at the top the great spirits (Pact/PactGreats.cs).
    // =====================================================================================================

    /// <summary>Looks of the passing spirits that are not one of the beasts' own.</summary>
    internal static class ShadeLooks
    {
        public static readonly SpiritLook Viper = SpiritLook.Of(new Color(0.55f, 1f, 0.45f, 1f), new Color(0.9f, 1f, 0.85f, 1f));
        public static readonly SpiritLook Ram = SpiritLook.Of(new Color(0.62f, 0.8f, 1f, 1f), new Color(0.9f, 0.96f, 1f, 1f), 0.88f);
        public static readonly SpiritLook Crab = SpiritLook.Of(new Color(1f, 0.6f, 0.5f, 1f), new Color(1f, 0.9f, 0.85f, 1f), 0.88f);
        public static readonly SpiritLook Croc = SpiritLook.Of(new Color(0.4f, 0.86f, 0.7f, 1f), new Color(0.85f, 1f, 0.95f, 1f), 0.9f);
        public static readonly SpiritLook Toad = SpiritLook.Of(new Color(0.72f, 0.96f, 0.45f, 1f), new Color(0.96f, 1f, 0.85f, 1f), 0.9f);
        public static readonly SpiritLook Colossus = MakeColossus();
        public static readonly SpiritLook Unicorn = MakeUnicorn();

        private static SpiritLook MakeColossus()
        {
            SpiritLook l = SpiritLook.Of(new Color(0.96f, 0.86f, 0.5f, 1f), new Color(1f, 0.97f, 0.85f, 1f), 0.86f);
            l.Mote2 = new Color(0.5f, 1f, 0.8f, 1f);
            l.Outer = true;
            return l;
        }

        private static SpiritLook MakeUnicorn()
        {
            SpiritLook l = SpiritLook.Of(new Color(1f, 0.92f, 1f, 1f), new Color(1f, 1f, 1f, 1f), 0.9f);
            l.Edge = new Color(0.86f, 0.76f, 1f, 1f);
            l.Mote2 = new Color(0.6f, 0.9f, 1f, 1f);
            l.Outer = true;
            l.MoteEvery = 0.12f;
            return l;
        }
    }

    /// <summary>A passing spirit (or several) that comes for one strike at a foe and goes (ShadeHazard).</summary>
    internal abstract class ShadeTech : PactTech
    {
        protected abstract ShadeHazard.Spec SpecAt(int level);
        protected virtual int CountAt(int level) => 1;
        protected virtual float Range => 7f;
        protected virtual float CastTime => 0.3f;
        /// <summary>How near the foe its other strikes look for foes (several shades: one each, the first foe again if there are none).</summary>
        protected virtual float Spread => 3.5f;

        public override Role Role => Role.Single;

        public override Plan Plan(Ctx c, int level)
        {
            Actor t = Nearest(c);
            if (t == null || !c.Forced && (c.Dist(t) > Range || !c.Allowed(t)))
            {
                return null;
            }
            ShadeHazard.Spec spec = SpecAt(level);
            int n = CountAt(level);
            int others = n > 1 ? Mathf.Min(n - 1, c.CountNear(t.current_position, Spread) - 1) : 0;
            float score = c.Expected(t, spec.Mult * (n > 1 ? 1f + 0.6f * (n - 1 - Mathf.Max(0, others)) : 1f)) + c.D * 0.35f * Mathf.Max(0, others) * spec.Mult;
            return new Plan { Target = t, Point = t.current_position, Score = score, Count = n };
        }

        public override bool Begin(Actor a, Plan p)
        {
            Actor t = p.Target;
            if (t == null || !t.isAlive())
            {
                return false;
            }
            int level = p.Level;
            ShadeHazard.Spec spec = SpecAt(level);
            int n = CountAt(level);
            Scale scale = ScaleAt(level);
            SummonCast cast = new SummonCast(a, this, level, t, t.current_position, CastTime, m =>
            {
                List<Actor> targets = Targets(m.A, t, n);
                if (targets.Count > 0)
                {
                    Areas.Add(new ShadeHazard(m.A, m, m.HueOf, scale, spec, targets, t.current_position));
                }
            });
            return Moves.Start(cast);
        }

        /// <summary>Its foe first, then the foes nearest it (the first again when there are not enough).</summary>
        protected List<Actor> Targets(Actor a, Actor t, int n)
        {
            List<Actor> list = new List<Actor>(n);
            if (t == null || !t.isAlive())
            {
                return list;
            }
            list.Add(t);
            if (n <= 1)
            {
                return list;
            }
            List<Actor> near = new List<Actor>();
            WorldTile tile = t.current_tile;
            if (tile != null)
            {
                float r2 = Spread * Spread;
                foreach (Actor u in Finder.getUnitsFromChunk(tile, 1))
                {
                    if (u != null && u != t && u.isAlive() && !Spirits.Is(u) && Combat.IsFoe(a, u) && (u.current_position - t.current_position).sqrMagnitude <= r2)
                    {
                        near.Add(u);
                    }
                }
                near.Sort((x, y) => (x.current_position - t.current_position).sqrMagnitude.CompareTo((y.current_position - t.current_position).sqrMagnitude));
            }
            for (int i = 1; i < n; i++)
            {
                list.Add(i - 1 < near.Count ? near[i - 1] : t);
            }
            return list;
        }
    }

    // ---------------------------------------------------------------------------------- Novice --

    /// <summary>FOX FANG (Novice): a spirit fox springs out of a pact circle beside the foe and bites (III: two foxes).</summary>
    internal sealed class FoxFangTech : ShadeTech
    {
        public override string Id => "fox_fang";
        public override Tier Entry => Tier.Novice;
        public override Form Forms => Form.Ki | Form.Dash;
        public override float[] ManaCost => new[] { 6f, 9f, 12f };
        public override float[] Cooldown => new[] { 4f, 4.5f, 5f };
        protected override int CountAt(int level) => level >= 3 ? 2 : 1;

        protected override ShadeHazard.Spec SpecAt(int level) => new ShadeHazard.Spec
        {
            Asset = "fox", Size = 1.3f, Look = Pact.Fox.Look, Style = ShadeStyle.Pounce, Mult = level == 1 ? 0.85f : level == 2 ? 1f : 1.05f,
            Hurt = Hurt.Reel, Push = 0.5f, NameKey = "sakuga_spirit_fox",
        };
    }

    /// <summary>SPIRIT FOX (Novice): foxes of amber foxfire, quick and many, that pounce from afar (I two, II two, III three).</summary>
    internal sealed class SpiritFoxTech : SummonTech
    {
        public override string Id => "spirit_fox";
        public override Tier Entry => Tier.Novice;
        public override float[] ManaCost => new[] { 7f, 10f, 14f };
        public override float[] Cooldown => new[] { 7f, 8f, 9f };
        protected override SummonKind Kind => Pact.Fox;
        protected override int CountAt(int level) => level >= 3 ? 3 : 2;
        protected override float Worth => 0.9f;
        protected override float CastTime => 0.45f;
    }

    /// <summary>FIREFLY SWARM (Novice): a cloud of spirit fireflies drifts onto a foe, swirls round it and stings whoever is in it.</summary>
    internal sealed class FireflySwarmTech : PactTech
    {
        public override string Id => "firefly_swarm";
        public override Tier Entry => Tier.Novice;
        public override Role Role => Role.Area;
        public override Form Forms => Form.Ki | Form.Area | Form.Projectile;
        public override float[] ManaCost => new[] { 7f, 10f, 14f };
        public override float[] Cooldown => new[] { 7f, 7.5f, 8f };

        public override Plan Plan(Ctx c, int level)
        {
            Actor t = Nearest(c);
            if (t == null || !c.Forced && c.Dist(t) > 8f)
            {
                return null;
            }
            int foes = c.CountNear(t.current_position, 1.6f);
            return new Plan { Target = t, Point = t.current_position, Score = c.D * (1.1f + 0.45f * Mathf.Min(foes, 6)) * (0.9f + 0.15f * level), AreaRadius = 1.6f };
        }

        public override bool Begin(Actor a, Plan p)
        {
            Actor t = p.Target;
            if (t == null || !t.isAlive())
            {
                return false;
            }
            int level = p.Level;
            SummonCast cast = new SummonCast(a, this, level, t, t.current_position, 0.35f, m =>
            {
                Areas.Add(new FireflyHazard(m.A, m, m.HueOf, t, 6 + 4 * level, 2.5f + 0.5f * level, 0.1f + 0.02f * level));
            });
            return Moves.Start(cast);
        }
    }

    /// <summary>WISP WARD (Novice): wisps circle the summoner and each throws itself in front of a blow (I two, II three, III four).</summary>
    internal sealed class WispWardTech : PactTech
    {
        public override string Id => "wisp_ward";
        public override Tier Entry => Tier.Novice;
        public override Role Role => Role.Defense;
        public override Form Forms => Form.Ki | Form.Guard;
        public override float[] ManaCost => new[] { 6f, 9f, 12f };
        public override float[] Cooldown => new[] { 12f, 13f, 14f };

        public override Plan Plan(Ctx c, int level)
        {
            if (WardHazard.Active(c.Self))
            {
                return null;
            }
            Actor t = Nearest(c);
            if (t == null || !c.Forced && c.Dist(t) > 6f && c.Near4 == 0)
            {
                return null;
            }
            float score = c.D * (0.9f + 0.45f * c.Near4) * (c.HpPct < 0.6f ? 1.5f : 1f) * (0.9f + 0.1f * level);
            return new Plan { Target = t, Point = c.Pos, Score = score };
        }

        public override bool Begin(Actor a, Plan p)
        {
            int level = p.Level;
            SummonCast cast = new SummonCast(a, this, level, p.Target, a.current_position, 0.25f, m =>
            {
                Areas.Add(new WardHazard(m.A, m, m.HueOf, level + 1, 8f + 2f * level));
            });
            return Moves.Start(cast);
        }
    }

    /// <summary>SPIRIT SNARE (Novice): a leash of jade light whips out, catches a foe and drags it in, into its spirits' jaws.</summary>
    internal sealed class SpiritSnareTech : PactTech
    {
        public override string Id => "spirit_snare";
        public override Tier Entry => Tier.Novice;
        public override Role Role => Role.Single;
        public override Form Forms => Form.Ki | Form.Grab;
        public override float[] ManaCost => new[] { 6f, 9f, 12f };
        public override float[] Cooldown => new[] { 6f, 6.5f, 7f };

        public override Plan Plan(Ctx c, int level)
        {
            Actor t = Nearest(c);
            if (t == null || !c.Forced && (c.Dist(t) > 8f || c.Dist(t) < 2.5f || !c.Allowed(t)) || Moves.Locked(t))
            {
                return null;
            }
            int beasts = Pact.Pack(c.Self).Count;
            return new Plan { Target = t, Point = t.current_position, Score = c.Expected(t, 0.4f + 0.1f * level) + c.D * (0.5f + 0.6f * Mathf.Min(beasts, 4)) };
        }

        public override bool Begin(Actor a, Plan p)
        {
            Actor t = p.Target;
            if (t == null || !t.isAlive())
            {
                return false;
            }
            int level = p.Level;
            SummonCast cast = new SummonCast(a, this, level, t, t.current_position, 0.22f, m =>
            {
                Areas.Add(new SnareHazard(m.A, m, m.HueOf, t, level, 0.4f + 0.1f * level));
            });
            return Moves.Start(cast);
        }
    }

    // ----------------------------------------------------------------------------------- Adept --

    /// <summary>VIPER STRIKE (Adept): spirit vipers rise out of the ground under the foes and strike upward, throwing them (I one, II two, III three).</summary>
    internal sealed class ViperStrikeTech : ShadeTech
    {
        public override string Id => "viper_strike";
        public override Tier Entry => Tier.Adept;
        public override Form Forms => Form.Ki | Form.Rising | Form.Low;
        public override float[] ManaCost => new[] { 12f, 17f, 23f };
        public override float[] Cooldown => new[] { 7f, 7.5f, 8f };
        protected override int CountAt(int level) => level;
        protected override float Range => 7.5f;

        protected override ShadeHazard.Spec SpecAt(int level) => new ShadeHazard.Spec
        {
            Asset = "snake", Size = 1.6f, Look = ShadeLooks.Viper, Style = ShadeStyle.Rise, Mult = 0.9f + 0.1f * level, Hurt = Hurt.Launch, Gap = 0.12f,
            NameKey = "sakuga_spirit_viper",
        };
    }

    /// <summary>RAM CHARGE (Adept): a spirit ram charges out from behind its caller, straight through the foe and every one in its path.</summary>
    internal sealed class RamChargeTech : ShadeTech
    {
        public override string Id => "ram_charge";
        public override Tier Entry => Tier.Adept;
        public override Role Role => Role.Line;
        public override Form Forms => Form.Ki | Form.Charge | Form.Dash | Form.Line;
        public override float[] ManaCost => new[] { 12f, 17f, 23f };
        public override float[] Cooldown => new[] { 7f, 7.5f, 8f };
        protected override int CountAt(int level) => level >= 3 ? 2 : 1;
        protected override float Range => 7f;

        protected override ShadeHazard.Spec SpecAt(int level) => new ShadeHazard.Spec
        {
            Asset = "goat", Size = 1.8f, Look = ShadeLooks.Ram, Style = ShadeStyle.Charge, Mult = 0.95f + 0.15f * level, Radius = 3f, Gap = 0.25f,
            NameKey = "sakuga_spirit_ram",
        };

        public override Plan Plan(Ctx c, int level)
        {
            Plan p = base.Plan(c, level);
            if (p == null)
            {
                return null;
            }
            Vector2 dir = (p.Target.current_position - c.Pos).normalized;
            int line = c.OnRay(dir, 9f, 1.2f);
            p.Score += c.D * 0.4f * Mathf.Max(0, line - 1);
            p.Dir = dir;
            return p;
        }
    }

    /// <summary>SHELL GUARDIAN (Adept): a great tortoise of sea-green light, slow and all but unbreakable, that draws its caller's attackers.</summary>
    internal sealed class ShellGuardianTech : SummonTech
    {
        public override string Id => "shell_guardian";
        public override Tier Entry => Tier.Adept;
        public override float[] ManaCost => new[] { 14f, 20f, 27f };
        public override float[] Cooldown => new[] { 12f, 13f, 14f };
        protected override SummonKind Kind => Pact.Turtle;
        protected override int CountAt(int level) => level >= 3 ? 2 : 1;
        protected override float Worth => 1.05f;
        protected override float CastTime => 0.6f;
    }

    /// <summary>BUTTERFLY VEIL (Adept): a veil of spirit butterflies; blows may pass through a body that is for an instant only butterflies.</summary>
    internal sealed class ButterflyVeilTech : PactTech
    {
        public override string Id => "butterfly_veil";
        public override Tier Entry => Tier.Adept;
        public override Role Role => Role.Defense;
        public override Form Forms => Form.Ki | Form.Guard;
        public override float[] ManaCost => new[] { 12f, 17f, 23f };
        public override float[] Cooldown => new[] { 15f, 16f, 17f };

        public override Plan Plan(Ctx c, int level)
        {
            if (VeilHazard.Active(c.Self))
            {
                return null;
            }
            Actor t = Nearest(c);
            if (t == null || !c.Forced && c.Dist(t) > 7f && c.Near4 == 0)
            {
                return null;
            }
            float score = c.D * (1f + 0.5f * c.Near4 + 0.4f * c.ThreatAround) * (c.HpPct < 0.6f ? 1.5f : 1f) * (0.9f + 0.1f * level);
            return new Plan { Target = t, Point = c.Pos, Score = score };
        }

        public override bool Begin(Actor a, Plan p)
        {
            int level = p.Level;
            SummonCast cast = new SummonCast(a, this, level, p.Target, a.current_position, 0.35f, m =>
            {
                Areas.Add(new VeilHazard(m.A, m, m.HueOf, level, 6 + 2 * level, 5f + level, 0.28f + 0.07f * level));
            });
            return Moves.Start(cast);
        }
    }

    /// <summary>CRAB CLAMP (Adept): a spirit crab bursts up out of the ground under a foe and holds it fast in its claws, pinching.</summary>
    internal sealed class CrabClampTech : ShadeTech
    {
        public override string Id => "crab_clamp";
        public override Tier Entry => Tier.Adept;
        public override Form Forms => Form.Ki | Form.Grab | Form.Low;
        public override float[] ManaCost => new[] { 12f, 17f, 23f };
        public override float[] Cooldown => new[] { 8f, 8.5f, 9f };

        protected override ShadeHazard.Spec SpecAt(int level) => new ShadeHazard.Spec
        {
            Asset = "crab", Size = 1.8f, Look = ShadeLooks.Crab, Style = ShadeStyle.Clamp, Mult = 0.85f + 0.15f * level, Hold = 0.7f + 0.3f * level,
            NameKey = "sakuga_spirit_crab",
        };

        public override Plan Plan(Ctx c, int level)
        {
            Plan p = base.Plan(c, level);
            if (p == null || Moves.Locked(p.Target))
            {
                return null;
            }
            p.Score += c.D * 0.5f * Mathf.Min(Pact.Pack(c.Self).Count, 4);   // (held, it is its beasts' to bite)
            return p;
        }
    }

    // ---------------------------------------------------------------------------------- Expert --

    /// <summary>TIGER CLAW (Expert): a white tiger of frost light pounces on the foe and rakes it three times, the last throwing it (III: two tigers).</summary>
    internal sealed class TigerClawTech : ShadeTech
    {
        public override string Id => "tiger_claw";
        public override Tier Entry => Tier.Expert;
        public override Form Forms => Form.Ki | Form.Dash;
        public override float[] ManaCost => new[] { 18f, 26f, 34f };
        public override float[] Cooldown => new[] { 7f, 7.5f, 8f };
        protected override int CountAt(int level) => level >= 3 ? 2 : 1;

        protected override ShadeHazard.Spec SpecAt(int level) => new ShadeHazard.Spec
        {
            Asset = "cat", Size = 2.4f, Look = Pact.Tiger.Look, Style = ShadeStyle.Rake, Mult = level == 1 ? 1.4f : level == 2 ? 1.6f : 1.5f,
            Hurt = Hurt.Reel, Push = 1f, Gap = 0.2f, NameKey = "sakuga_spirit_tiger",
        };
    }

    /// <summary>SPIRIT TIGER (Expert): a great white tiger of frost light that pounces from afar (III: two).</summary>
    internal sealed class SpiritTigerTech : SummonTech
    {
        public override string Id => "spirit_tiger";
        public override Tier Entry => Tier.Expert;
        public override float[] ManaCost => new[] { 22f, 30f, 40f };
        public override float[] Cooldown => new[] { 14f, 15f, 16f };
        protected override SummonKind Kind => Pact.Tiger;
        protected override int CountAt(int level) => level >= 3 ? 2 : 1;
        protected override float Worth => 1.3f;
        protected override float CastTime => 0.6f;
    }

    /// <summary>RAVEN MURDER (Expert): a murder of shadow ravens bursts from the summoner in a fan and tears through every foe in its way.</summary>
    internal sealed class RavenMurderTech : PactTech
    {
        public override string Id => "raven_murder";
        public override Tier Entry => Tier.Expert;
        public override Role Role => Role.Line;
        public override Form Forms => Form.Ki | Form.Projectile | Form.Line | Form.Area;
        public override float[] ManaCost => new[] { 18f, 26f, 34f };
        public override float[] Cooldown => new[] { 9f, 9.5f, 10f };

        public override Plan Plan(Ctx c, int level)
        {
            Actor t = Nearest(c);
            if (t == null || !c.Forced && c.Dist(t) > 7.5f)
            {
                return null;
            }
            Vector2 dir = (t.current_position - c.Pos).normalized;
            int fan = c.OnRay(dir, 8f, 2.6f);
            if (!c.Forced && fan < 1)
            {
                return null;
            }
            return new Plan { Target = t, Point = t.current_position, Dir = dir, Score = c.D * (1.3f + 0.6f * Mathf.Min(fan, 8)) * (0.9f + 0.12f * level), Count = fan };
        }

        public override bool Begin(Actor a, Plan p)
        {
            int level = p.Level;
            Actor t = p.Target;
            SummonCast cast = new SummonCast(a, this, level, t, p.Point, 0.32f, m =>
            {
                Vector2 to = (t != null && t.isAlive() ? t.current_position : m.Point) - m.A.current_position;
                Vector2 dir = to.sqrMagnitude > 0.01f ? to.normalized : (m.Pose.FaceRight ? Vector2.right : Vector2.left);
                Areas.Add(new RavenHazard(m.A, m, m.HueOf, dir, 5 + 3 * level, 7.5f, 0.32f + 0.05f * level));
            });
            return Moves.Start(cast);
        }
    }

    /// <summary>SOUL SWAP (Expert): pressed hard, the summoner trades places with one of its beasts; the beast's arrival throws back the foes that were on it.</summary>
    internal sealed class SoulSwapTech : PactTech
    {
        public override string Id => "soul_swap";
        public override Tier Entry => Tier.Expert;
        public override Role Role => Role.Mobility;
        public override Form Forms => Form.Ki | Form.Teleport;
        public override float[] ManaCost => new[] { 10f, 14f, 18f };
        public override float[] Cooldown => new[] { 9f, 8.5f, 8f };

        public override Plan Plan(Ctx c, int level)
        {
            if (!c.Forced && c.Near2 == 0)
            {
                return null;
            }
            if (!c.Forced && c.HpPct > 0.75f && !c.Surrounded)
            {
                return null;
            }
            Spirit best = Pick(c.Self);
            if (best == null)
            {
                return null;
            }
            float score = c.D * (1.4f + 0.9f * c.Near2) * (c.Desperate ? 1.8f : 1f) * (c.Surrounded ? 1.4f : 1f);
            return new Plan { Target = Nearest(c), Point = best.A.current_position, Score = score, Data = best };
        }

        /// <summary>The beast farthest from its caller (1.8 to 12 tiles off): the swap that takes it furthest from the press.</summary>
        private static Spirit Pick(Actor a)
        {
            Spirit best = null;
            float bestScore = 0f;
            foreach (Spirit s in Pact.Pack(a))
            {
                float d = (s.A.current_position - a.current_position).magnitude;
                if (d < 1.8f || d > 12f || Director.InScene(s.A) || !Moves.TryGet(s.A, out Move m) || !(m is SpiritBeast sb) || sb.Puppet)
                {
                    continue;
                }
                float score = d;
                if (score > bestScore)
                {
                    bestScore = score;
                    best = s;
                }
            }
            return best;
        }

        public override bool Begin(Actor a, Plan p)
        {
            Spirit s = p.Data as Spirit ?? Pick(a);
            if (s == null || !s.Valid || s.Leaving)
            {
                return false;
            }
            return Moves.Start(new SoulSwap(a, this, p.Level, s, 0.45f + 0.15f * p.Level));
        }
    }

    /// <summary>CROCODILE JAWS (Expert): a spirit crocodile surges up under a foe, clamps its jaws on it, and with a death roll flings it away.</summary>
    internal sealed class CrocJawsTech : ShadeTech
    {
        public override string Id => "croc_jaws";
        public override Tier Entry => Tier.Expert;
        public override Form Forms => Form.Ki | Form.Grab | Form.Throw | Form.Low;
        public override float[] ManaCost => new[] { 18f, 26f, 34f };
        public override float[] Cooldown => new[] { 9f, 9.5f, 10f };

        protected override ShadeHazard.Spec SpecAt(int level) => new ShadeHazard.Spec
        {
            Asset = "crocodile", Size = 1.5f, Look = ShadeLooks.Croc, Style = ShadeStyle.Clamp, Mult = 1.2f + 0.2f * level, Hold = 0.7f + 0.2f * level,
            Finish = Hurt.Launch, NameKey = "sakuga_spirit_crocodile",
        };

        public override Plan Plan(Ctx c, int level)
        {
            Plan p = base.Plan(c, level);
            return p == null || Moves.Locked(p.Target) ? null : p;
        }
    }

    // ---------------------------------------------------------------------------------- Master --

    /// <summary>SPIRIT APE (Master): a great ape of amber earth-light whose heavy blows shake the ground round its foe (III: two).</summary>
    internal sealed class SpiritApeTech : SummonTech
    {
        public override string Id => "spirit_ape";
        public override Tier Entry => Tier.Master;
        public override float[] ManaCost => new[] { 28f, 38f, 50f };
        public override float[] Cooldown => new[] { 16f, 17f, 18f };
        protected override SummonKind Kind => Pact.Ape;
        protected override int CountAt(int level) => level >= 3 ? 2 : 1;
        protected override float Worth => 1.3f;
        protected override float CastTime => 0.65f;
    }

    /// <summary>GREAT TOAD (Master): a giant spirit toad appears in a puff of smoke high over the foe and falls on it, breaking the ground (III: two).</summary>
    internal sealed class GreatToadTech : ShadeTech
    {
        public override string Id => "great_toad";
        public override Tier Entry => Tier.Master;
        public override Role Role => Role.Area;
        public override Form Forms => Form.Ki | Form.Overhead | Form.Area;
        public override float[] ManaCost => new[] { 26f, 36f, 48f };
        public override float[] Cooldown => new[] { 12f, 13f, 14f };
        public override Scale Scale => Scale.Heavy;
        protected override int CountAt(int level) => level >= 3 ? 2 : 1;
        protected override float Range => 9f;
        protected override float Spread => 4.5f;

        protected override ShadeHazard.Spec SpecAt(int level) => new ShadeHazard.Spec
        {
            Asset = "frog", Size = level == 1 ? 3f : 3.4f, Look = ShadeLooks.Toad, Style = ShadeStyle.Drop, Mult = level == 1 ? 1.5f : 1.75f,
            Hurt = Hurt.Knockdown, Push = 0.8f, Radius = level == 1 ? 1.8f : 2.1f, Gap = 0.35f, NameKey = "sakuga_spirit_toad",
        };

        public override Plan Plan(Ctx c, int level)
        {
            Plan p = base.Plan(c, level);
            if (p == null)
            {
                return null;
            }
            int crowd = c.CountNear(p.Target.current_position, 2f);
            p.Score += c.D * 0.5f * Mathf.Max(0, crowd - 1);
            p.AreaRadius = 2f;
            return p;
        }
    }

    /// <summary>KOI TIDE (Master): a tide of spirit koi leaps out of a pact circle in high arcs and dives onto its foes; at III the last is a great koi.</summary>
    internal sealed class KoiTideTech : PactTech
    {
        public override string Id => "koi_tide";
        public override Tier Entry => Tier.Master;
        public override Role Role => Role.Area;
        public override Form Forms => Form.Ki | Form.Projectile | Form.Area;
        public override float[] ManaCost => new[] { 28f, 38f, 50f };
        public override float[] Cooldown => new[] { 13f, 14f, 15f };
        public override Scale Scale => Scale.Heavy;

        public override Plan Plan(Ctx c, int level)
        {
            Actor t = Nearest(c);
            if (t == null || !c.Forced && c.Dist(t) > 9f)
            {
                return null;
            }
            int foes = c.CountNear(t.current_position, 3.5f);
            return new Plan { Target = t, Point = t.current_position, Score = c.D * (1.8f + 0.55f * Mathf.Min(foes, 8)) * (0.9f + 0.15f * level), AreaRadius = 3f };
        }

        public override bool Begin(Actor a, Plan p)
        {
            Actor t = p.Target;
            if (t == null || !t.isAlive())
            {
                return false;
            }
            int level = p.Level;
            SummonCast cast = new SummonCast(a, this, level, t, t.current_position, 0.45f, m =>
            {
                int n = 5 + 3 * level;
                List<Vector2> spots = new List<Vector2>(n);
                List<Actor> foes = new List<Actor>();
                WorldTile tile = t.isAlive() ? t.current_tile : null;
                if (tile != null)
                {
                    foreach (Actor u in Finder.getUnitsFromChunk(tile, 1))
                    {
                        if (u != null && u.isAlive() && !Spirits.Is(u) && Combat.IsFoe(m.A, u) && (u.current_position - t.current_position).sqrMagnitude < 16f)
                        {
                            foes.Add(u);
                        }
                    }
                }
                Vector2 center = t.isAlive() ? t.current_position : m.Point;
                for (int i = 0; i < n; i++)
                {
                    if (level >= 3 && i == n - 1)
                    {
                        spots.Add(center);
                    }
                    else if (foes.Count > 0 && i % 3 != 2)
                    {
                        spots.Add(foes[i % foes.Count].current_position + Random.insideUnitCircle * 0.3f);
                    }
                    else
                    {
                        spots.Add(Combat.Clamp(center + Random.insideUnitCircle * 2.4f));
                    }
                }
                Areas.Add(new KoiHazard(m.A, m, m.HueOf, level, spots, 0.42f + 0.06f * level));
            });
            return Moves.Start(cast);
        }
    }

    /// <summary>SPIRIT TOTEM (Master): a carved totem of spirit light rises beside the summoner and heals and maddens its beasts in reach.</summary>
    internal sealed class SpiritTotemTech : PactTech
    {
        public override string Id => "spirit_totem";
        public override Tier Entry => Tier.Master;
        public override Role Role => Role.Defense;
        public override Form Forms => Form.Ki;
        public override float[] ManaCost => new[] { 24f, 32f, 42f };
        public override float[] Cooldown => new[] { 22f, 23f, 24f };

        public override Plan Plan(Ctx c, int level)
        {
            if (TotemHazard.Active(c.Self))
            {
                return null;
            }
            int beasts = Pact.Pack(c.Self).Count;
            Actor t = Nearest(c);
            if (!c.Forced && (beasts == 0 || t == null || c.Dist(t) > 10f))
            {
                return null;
            }
            return new Plan { Target = t, Point = c.Pos, Score = c.D * (0.8f + 0.9f * Mathf.Min(beasts, 6)) * (0.9f + 0.1f * level) };
        }

        public override bool Begin(Actor a, Plan p)
        {
            int level = p.Level;
            SummonCast cast = new SummonCast(a, this, level, p.Target, a.current_position, 0.5f, m =>
            {
                Vector2 back = new Vector2(m.Pose.FaceRight ? -1f : 1f, 0.3f) * 1.1f * Mathf.Max(1f, Choreo.KOf(m.A));
                Areas.Add(new TotemHazard(m.A, m, m.HueOf, m.A.current_position + back, level, 10f + 2f * level));
            });
            return Moves.Start(cast);
        }
    }

    /// <summary>WRAITH HOST (Master): pale violet wraiths rise round the summoner and pass through all they strike (I three, II four, III five).</summary>
    internal sealed class WraithHostTech : SummonTech
    {
        public override string Id => "wraith_host";
        public override Tier Entry => Tier.Master;
        public override float[] ManaCost => new[] { 26f, 36f, 48f };
        public override float[] Cooldown => new[] { 16f, 17f, 18f };
        protected override SummonKind Kind => Pact.Wraith;
        protected override int CountAt(int level) => level + 2;
        protected override float Worth => 1.05f;
        protected override float CastTime => 0.65f;
    }

    // ----------------------------------------------------------------------------- Grandmaster --

    /// <summary>SPIRIT SCORPION (Grandmaster): a scorpion of crimson light whose sting throws its foes off their feet (III: two).</summary>
    internal sealed class SpiritScorpionTech : SummonTech
    {
        public override string Id => "spirit_scorpion";
        public override Tier Entry => Tier.Grandmaster;
        public override float[] ManaCost => new[] { 60f, 80f, 100f };
        public override float[] Cooldown => new[] { 22f, 24f, 26f };
        public override Scale Scale => Scale.Heavy;
        protected override SummonKind Kind => Pact.Scorpion;
        protected override int CountAt(int level) => level >= 3 ? 2 : 1;
        protected override float Worth => 1.6f;
        protected override float CastTime => 0.75f;
    }

    /// <summary>THUNDERBIRD (Grandmaster): a great bird of storm light wheels over the battle calling lightning down, then stoops in a thunderclap.</summary>
    internal sealed class ThunderbirdTech : PactTech
    {
        public override string Id => "thunderbird";
        public override Tier Entry => Tier.Grandmaster;
        public override Role Role => Role.Area;
        public override Form Forms => Form.Ki | Form.Aerial | Form.Area | Form.Beam;
        public override float[] ManaCost => new[] { 60f, 80f, 100f };
        public override float[] Cooldown => new[] { 20f, 21f, 22f };
        public override Scale Scale => Scale.Heavy;

        public override Plan Plan(Ctx c, int level)
        {
            Actor t = Nearest(c);
            if (t == null || !c.Forced && c.Dist(t) > 10f)
            {
                return null;
            }
            int foes = c.CountNear(c.Pos, 9f);
            if (!c.Forced && foes < 2 && c.Threat(t) < 1.5f)
            {
                return null;
            }
            return new Plan { Target = t, Point = t.current_position, Score = c.D * (2.6f + 0.55f * Mathf.Min(foes, 10)) * (0.9f + 0.12f * level), AreaRadius = 3f };
        }

        public override bool Begin(Actor a, Plan p)
        {
            int level = p.Level;
            SummonCast cast = new SummonCast(a, this, level, p.Target, p.Point, 0.6f, m =>
            {
                Areas.Add(new ThunderbirdHazard(m.A, m, m.HueOf, level));
            });
            return Moves.Start(cast);
        }
    }

    /// <summary>GUARDIAN COLOSSUS (Grandmaster): a towering spirit of its caller's own kind rises behind it and brings both fists down on the foe.</summary>
    internal sealed class GuardianColossusTech : ShadeTech
    {
        public override string Id => "guardian_colossus";
        public override Tier Entry => Tier.Grandmaster;
        public override Role Role => Role.Area;
        public override Form Forms => Form.Ki | Form.Overhead | Form.Area;
        public override float[] ManaCost => new[] { 60f, 80f, 100f };
        public override float[] Cooldown => new[] { 16f, 17f, 18f };
        public override Scale Scale => Scale.Heavy;
        protected override float Range => 6f;
        protected override float CastTime => 0.4f;

        protected override ShadeHazard.Spec SpecAt(int level) => new ShadeHazard.Spec
        {
            Asset = null, Size = 3.6f, Look = ShadeLooks.Colossus, Style = ShadeStyle.Slam, Mult = 1.5f + 0.3f * level, Hurt = Hurt.Launch, Push = 1.4f,
            Radius = 1.9f + 0.3f * level, NameKey = "sakuga_spirit_colossus",
        };

        public override Plan Plan(Ctx c, int level)
        {
            Plan p = base.Plan(c, level);
            if (p == null)
            {
                return null;
            }
            int crowd = c.CountNear(p.Target.current_position, 2.4f);
            p.Score += c.D * 0.6f * Mathf.Max(0, crowd - 1);
            p.AreaRadius = 2.4f;
            return p;
        }
    }

    /// <summary>PACK FRENZY (Grandmaster): the summoner roars and every beast of it roars back, fighting in a frenzy (faster, harder) and healed a little.</summary>
    internal sealed class PackFrenzyTech : PactTech
    {
        public override string Id => "pack_frenzy";
        public override Tier Entry => Tier.Grandmaster;
        public override Role Role => Role.Defense;
        public override Form Forms => Form.Ki;
        public override float[] ManaCost => new[] { 30f, 40f, 50f };
        public override float[] Cooldown => new[] { 18f, 19f, 20f };

        public override Plan Plan(Ctx c, int level)
        {
            List<Spirit> pack = Pact.Pack(c.Self);
            int calm = 0;
            foreach (Spirit s in pack)
            {
                if (!((PactBond)s.Tag).Frenzied)
                {
                    calm++;
                }
            }
            Actor t = Nearest(c);
            if (!c.Forced && (calm < (level >= 3 ? 1 : 2) || t == null || c.Dist(t) > 9f))
            {
                return null;
            }
            return new Plan { Target = t, Point = c.Pos, Score = c.D * (0.8f + 0.95f * Mathf.Min(calm, 8)) * (0.9f + 0.1f * level) };
        }

        public override bool Begin(Actor a, Plan p)
        {
            int level = p.Level;
            SummonCast cast = new SummonCast(a, this, level, p.Target, a.current_position, 0.35f, m =>
            {
                PackFrenzy.Roar(m.A, m.HueOf, 4f + 2f * level, 0.1f + 0.05f * level, 11f * Mathf.Max(1f, Choreo.KOf(m.A)));
            });
            return Moves.Start(cast);
        }
    }

    /// <summary>UNICORN LANCE (Grandmaster): unicorns of prism light charge one after another through its foes, horns first (I one, II two, III three).</summary>
    internal sealed class UnicornLanceTech : ShadeTech
    {
        public override string Id => "unicorn_lance";
        public override Tier Entry => Tier.Grandmaster;
        public override Role Role => Role.Line;
        public override Form Forms => Form.Ki | Form.Charge | Form.Dash | Form.Line;
        public override float[] ManaCost => new[] { 55f, 75f, 95f };
        public override float[] Cooldown => new[] { 15f, 16f, 17f };
        public override Scale Scale => Scale.Heavy;
        protected override int CountAt(int level) => level;
        protected override float Range => 8f;
        protected override float Spread => 5f;

        protected override ShadeHazard.Spec SpecAt(int level) => new ShadeHazard.Spec
        {
            Asset = "unicorn", Size = 2.4f, Look = ShadeLooks.Unicorn, Style = ShadeStyle.Charge, Mult = 1.4f + 0.2f * level, Radius = 4f, Gap = 0.22f,
            NameKey = "sakuga_spirit_unicorn",
        };
    }

    // ------------------------------------------------------------------------------------- God --

    /// <summary>NINE-TAILED FOX (God): a colossal fox of gold light, its nine tails throwing foxfire, pounces on the summoner's foe.</summary>
    internal sealed class NineTailedFoxTech : PactTech
    {
        public override string Id => "nine_tailed_fox";
        public override Tier Entry => Tier.God;
        public override Role Role => Role.Area;
        public override Form Forms => Form.Ki | Form.Area | Form.Projectile;
        public override float[] ManaCost => new[] { 160f, 210f, 260f };
        public override float[] Cooldown => new[] { 36f, 38f, 40f };
        public override Scale Scale => Scale.Ultimate;

        public override Plan Plan(Ctx c, int level)
        {
            Actor t = Nearest(c);
            if (t == null || !c.Forced && c.Dist(t) > 11f)
            {
                return null;
            }
            int foes = c.CountNear(c.Pos, 10f);
            if (!c.Forced && foes < 3 && c.Threat(t) < 2.5f)
            {
                return null;
            }
            return new Plan { Target = t, Point = t.current_position, Score = c.D * (4f + 0.6f * Mathf.Min(foes, 10)) * (0.9f + 0.1f * level), AreaRadius = 4f };
        }

        public override bool Begin(Actor a, Plan p)
        {
            int level = p.Level;
            Actor t = p.Target;
            SummonCast cast = new SummonCast(a, this, level, t, p.Point, 0.7f, m =>
            {
                Areas.Add(new NineTailsHazard(m.A, m, m.HueOf, level, t != null && t.isAlive() ? t : null));
            });
            return Moves.Start(cast);
        }
    }

    /// <summary>SKY WHALE (God): a whale of spirit light swims across the sky raining on the summoner's foes, then dives into them in a tide of light.</summary>
    internal sealed class SkyWhaleTech : PactTech
    {
        public override string Id => "sky_whale";
        public override Tier Entry => Tier.God;
        public override Role Role => Role.Area;
        public override Form Forms => Form.Ki | Form.Aerial | Form.Area | Form.Overhead;
        public override float[] ManaCost => new[] { 170f, 220f, 270f };
        public override float[] Cooldown => new[] { 38f, 40f, 42f };
        public override Scale Scale => Scale.Ultimate;

        public override Plan Plan(Ctx c, int level)
        {
            Actor t = Nearest(c);
            if (t == null || !c.Forced && c.Dist(t) > 12f)
            {
                return null;
            }
            int foes = c.CountNear(t.current_position, 3.5f);
            if (!c.Forced && foes < 3 && c.Threat(t) < 2.5f)
            {
                return null;
            }
            return new Plan { Target = t, Point = t.current_position, Score = c.D * (4.2f + 0.8f * Mathf.Min(foes, 10)) * (0.9f + 0.1f * level), AreaRadius = 3.5f };
        }

        public override bool Begin(Actor a, Plan p)
        {
            int level = p.Level;
            Actor t = p.Target;
            SummonCast cast = new SummonCast(a, this, level, t, p.Point, 0.75f, m =>
            {
                Areas.Add(new WhaleHazard(m.A, m, m.HueOf, level, t != null && t.isAlive() ? t : null));
            });
            return Moves.Start(cast);
        }
    }

    /// <summary>SPIRIT FUSION (God): every beast of the summoner streams into one light and a chimera of them all charges out of it.</summary>
    internal sealed class SpiritFusionTech : PactTech
    {
        public override string Id => "spirit_fusion";
        public override Tier Entry => Tier.God;
        public override Role Role => Role.Line;
        public override Form Forms => Form.Ki | Form.Charge | Form.Line;
        public override float[] ManaCost => new[] { 120f, 160f, 200f };
        public override float[] Cooldown => new[] { 28f, 30f, 32f };
        public override Scale Scale => Scale.Heavy;

        public override Plan Plan(Ctx c, int level)
        {
            int beasts = Pact.Pack(c.Self).Count;
            Actor t = Nearest(c);
            if (t == null || !c.Forced && (beasts < 2 || c.Dist(t) > 10f || !c.Allowed(t)))
            {
                return null;
            }
            // (it spends its beasts: worth it on a foe that matters, or a line of them)
            Vector2 dir = (t.current_position - c.Pos).normalized;
            int line = c.OnRay(dir, 10f, 1.6f);
            float score = c.Expected(t, 0.9f + 0.4f * beasts) + c.D * 0.5f * Mathf.Max(0, line - 1) - c.D * 0.6f * beasts;
            if (!c.Forced && c.Threat(t) < 1.5f && line < 3)
            {
                return null;
            }
            return new Plan { Target = t, Point = t.current_position, Dir = dir, Score = score };
        }

        public override bool Begin(Actor a, Plan p)
        {
            int level = p.Level;
            Actor t = p.Target;
            SummonCast cast = new SummonCast(a, this, level, t, p.Point, 0.45f, m =>
            {
                List<Spirit> pack = Pact.Pack(m.A);
                pack.RemoveAll(s => (s.A.current_position - m.A.current_position).sqrMagnitude > 196f);
                if (pack.Count > 8)
                {
                    pack.RemoveRange(8, pack.Count - 8);
                }
                Areas.Add(new FusionHazard(m.A, m, m.HueOf, level, t != null && t.isAlive() ? t : null, pack));
            });
            return Moves.Start(cast);
        }
    }

    /// <summary>HEAVEN'S COVENANT (God): sigils of gold open in the sky over the summoner's foes and spirit lances fall out of them, volley after volley.</summary>
    internal sealed class HeavensCovenantTech : PactTech
    {
        public override string Id => "heavens_covenant";
        public override Tier Entry => Tier.God;
        public override Role Role => Role.Area;
        public override Form Forms => Form.Ki | Form.Overhead | Form.Projectile | Form.Area;
        public override float[] ManaCost => new[] { 160f, 210f, 260f };
        public override float[] Cooldown => new[] { 36f, 38f, 40f };
        public override Scale Scale => Scale.Ultimate;

        public override Plan Plan(Ctx c, int level)
        {
            Actor t = Nearest(c);
            if (t == null || !c.Forced && c.Dist(t) > 12f)
            {
                return null;
            }
            int foes = c.CountNear(t.current_position, 8f);
            if (!c.Forced && foes < 3 && c.Threat(t) < 2.5f)
            {
                return null;
            }
            return new Plan { Target = t, Point = t.current_position, Score = c.D * (4f + 0.7f * Mathf.Min(foes, 10)) * (0.9f + 0.1f * level), AreaRadius = 6f };
        }

        public override bool Begin(Actor a, Plan p)
        {
            int level = p.Level;
            Actor t = p.Target;
            SummonCast cast = new SummonCast(a, this, level, t, p.Point, 0.7f, m =>
            {
                Areas.Add(new CovenantHazard(m.A, m, m.HueOf, level, t != null && t.isAlive() ? t : null));
            });
            return Moves.Start(cast);
        }
    }

    /// <summary>GRAND MENAGERIE (God): gate after gate opens round the summoner and great spirits step out to fight for it a while.</summary>
    internal sealed class GrandMenagerieTech : PactTech
    {
        public override string Id => "grand_menagerie";
        public override Tier Entry => Tier.God;
        public override Role Role => Role.Single;
        public override Form Forms => Form.Ki | Form.Clone;
        public override float[] ManaCost => new[] { 150f, 200f, 250f };
        public override float[] Cooldown => new[] { 40f, 42f, 44f };
        public override Scale Scale => Scale.Heavy;

        private static List<SummonKind> KindsAt(int level)
        {
            List<SummonKind> k = new List<SummonKind> { Pact.Tiger, Pact.Ape, Pact.Bear, Pact.Wolf, Pact.Wolf };
            if (level >= 2)
            {
                k.Add(Pact.Scorpion);
                k.Add(Pact.Fox);
            }
            if (level >= 3)
            {
                k.Add(Pact.Behemoth);
                k.Add(Pact.Turtle);
                k.Add(Pact.Wraith);
            }
            return k;
        }

        public override Plan Plan(Ctx c, int level)
        {
            int guests = Spirits.CountOf(c.Self, s => s.Tag is PactBond b && b.Fleeting);
            Actor t = Nearest(c);
            if (t == null || !c.Forced && (guests > 0 || c.Dist(t) > 12f))
            {
                return null;
            }
            int foes = c.CountNear(c.Pos, 10f);
            if (!c.Forced && foes < 3 && c.Threat(t) < 2f)
            {
                return null;
            }
            return new Plan { Target = t, Point = t.current_position, Score = c.D * (3.2f + 0.7f * Mathf.Min(foes, 10)) * (0.9f + 0.1f * level) };
        }

        public override bool Begin(Actor a, Plan p)
        {
            int level = p.Level;
            List<SummonKind> kinds = KindsAt(level);
            Vector2 toward = p.Target != null ? p.Target.current_position : p.Point;
            float k = Mathf.Max(1f, Choreo.KOf(a));
            // two arcs: the great ones nearer, the rest further out
            List<Vector2> spots = new List<Vector2>(kinds.Count);
            List<Vector2> inner = Spots(a, toward, Mathf.Min(4, kinds.Count), 2.4f * k);
            List<Vector2> outer = Spots(a, toward, kinds.Count - inner.Count, 4f * k);
            spots.AddRange(inner);
            spots.AddRange(outer);
            for (int i = 0; i < spots.Count; i++)
            {
                spots[i] = Combat.Clamp(spots[i]);
            }
            SummonCast cast = new SummonCast(a, this, level, p.Target, toward, 0.8f, m =>
            {
                Areas.Add(new MenagerieHazard(m.A, m, m.HueOf, level, kinds, spots, 14f + 2f * level));
            });
            return Moves.Start(cast);
        }
    }
}
