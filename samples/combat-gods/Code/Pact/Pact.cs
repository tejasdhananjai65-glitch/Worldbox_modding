using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sakuga
{
    /// <summary>The kinds of spirit beast a summoner calls into the world (each a game creature in spirit form).</summary>
    internal enum SpiritKind
    {
        Wolf,
        Bear,
        Legion,
        Behemoth,
    }

    /// <summary>What a kind of summoned spirit is: its shape, its pace, its bite, how hard it is to break.</summary>
    internal sealed class SummonKind
    {
        public SpiritKind Kind;
        /// <summary>The game creature it takes the shape of (null: its caller's own kind).</summary>
        public string Asset;
        public string NameKey;
        /// <summary>Drawn this many times its creature's size.</summary>
        public float Size = 1f;
        /// <summary>Tiles a second when it glides.</summary>
        public float Speed = 6f;
        /// <summary>Tiles from a foe it strikes from.</summary>
        public float Reach = 0.9f;
        /// <summary>A strike: times its caller's own technique blow.</summary>
        public float Damage = 0.6f;
        /// <summary>Seconds between its strikes.</summary>
        public float Every = 0.9f;
        /// <summary>How hard it is to break (times its caller's tier's toughness).</summary>
        public float Tough = 1f;
        /// <summary>Seconds it stays at level I (each level adds six).</summary>
        public float Life = 26f;
        /// <summary>It draws its caller's attackers onto itself.</summary>
        public bool Taunt;
        /// <summary>Now and then it charges through a line of foes, trampling them.</summary>
        public bool Trample;
        /// <summary>It pounces from this many times its reach away, in an arc (0: it only lunges).</summary>
        public float Leap;
        /// <summary>Its blows shake the ground: a ring that staggers the foes round the one it hit.</summary>
        public bool Quake;
        /// <summary>Its sting knocks the foe off its feet.</summary>
        public bool Sting;
        /// <summary>It passes through what it strikes: every foe on its way is cut.</summary>
        public bool Pierce;
        public float Hover = 0.07f;
        public SpiritLook Look;
    }

    /// <summary>What binds one summoned spirit to its caller (Spirit.Tag).</summary>
    internal sealed class PactBond
    {
        public SummonKind Kind;
        public int Level;
        /// <summary>One strike's damage (fixed when it was called).</summary>
        public float Damage;
        public float Every;
        /// <summary>Its place round its caller when it stands guard (0..1 of the circle).</summary>
        public float Slot;
        /// <summary>Game time from which it may leap in front of a blow again.</summary>
        public double GuardReady;
        public double CommandUntil;
        public Actor Command;
        /// <summary>Called for a moment by a great technique (the menagerie): not one of the beasts its tier may keep.</summary>
        public bool Fleeting;
        /// <summary>Game time until which it fights in a frenzy (Pack Frenzy, the totem): faster and harder.</summary>
        public double FrenzyUntil;
        public bool Frenzied => Fighter.Now < FrenzyUntil;
    }

    /// <summary>
    /// THE SPIRIT PACT (the eighth school): its walkers are no great fighters in their own bodies (a fifth
    /// less damage, see Schools.Register), but they call spirits into the world that fight for them.
    ///   - Summoned beasts (wolves, bears, a legion of its own kind, a behemoth) are real units in spirit
    ///     form (Spirits): they glide anywhere (over water too), hunt their caller's foes, bite and maul
    ///     with its strength, and fade away when their time is up or their caller falls. How many at once
    ///     grows with the tier: one for a Novice up to six for a God. How hard they hit and how much they
    ///     take grows with their caller's tier and its technique's level.
    ///   - They guard their caller: one near it leaps in front of a blow aimed at it (Guard) and takes it
    ///     instead, more surely the higher the tier; the bear and the behemoth draw its attackers onto
    ///     themselves. A summoner surrounded by its spirits is seldom hit at all.
    ///   - A kill one of its spirits makes is its caller's; killing a spirit is no kill, no lesson.
    /// The techniques that call them are in Pact/PactTechniques.cs; the great set pieces (hawks, the
    /// phoenix, the storm, the celestial serpent, the night parade) in Pact/PactHazards.cs.
    /// </summary>
    internal static class Pact
    {
        public static readonly Color Jade = new Color(0.36f, 0.92f, 0.74f, 1f);
        public static readonly Color JadeLight = new Color(0.78f, 1f, 0.92f, 1f);

        public static readonly SummonKind Wolf = new SummonKind
        {
            Kind = SpiritKind.Wolf, Asset = "wolf", NameKey = "sakuga_spirit_wolf", Size = 1.15f, Speed = 7.5f, Reach = 0.85f, Damage = 0.42f, Every = 0.75f, Tough = 1f, Life = 26f,
            Look = SpiritLook.Of(new Color(0.36f, 0.92f, 0.74f, 1f), new Color(0.78f, 1f, 0.92f, 1f)),
        };

        public static readonly SummonKind Bear = new SummonKind
        {
            Kind = SpiritKind.Bear, Asset = "bear", NameKey = "sakuga_spirit_bear", Size = 1.3f, Speed = 5f, Reach = 1.05f, Damage = 0.65f, Every = 1.2f, Tough = 2.4f, Life = 30f, Taunt = true,
            Look = SpiritLook.Of(new Color(0.55f, 0.8f, 1f, 1f), new Color(0.86f, 0.95f, 1f, 1f), 0.88f),
        };

        public static readonly SummonKind Legion = new SummonKind
        {
            Kind = SpiritKind.Legion, Asset = null, NameKey = "sakuga_spirit_legion", Size = 1.05f, Speed = 6.5f, Reach = 0.9f, Damage = 0.48f, Every = 0.85f, Tough = 1.5f, Life = 24f,
            Look = SpiritLook.Of(new Color(0.72f, 0.62f, 1f, 1f), new Color(0.92f, 0.88f, 1f, 1f), 0.8f),
        };

        public static readonly SummonKind Behemoth = new SummonKind
        {
            Kind = SpiritKind.Behemoth, Asset = "rhino", NameKey = "sakuga_spirit_behemoth", Size = 1.75f, Speed = 5.5f, Reach = 1.3f, Damage = 1.15f, Every = 1.5f, Tough = 5f, Life = 32f,
            Taunt = true, Trample = true, Hover = 0.04f,
            Look = MakeBehemothLook(),
        };

        /// <summary>The spirit fox: quick, amber foxfire, darting bites.</summary>
        public static readonly SummonKind Fox = new SummonKind
        {
            Kind = SpiritKind.Wolf, Asset = "fox", NameKey = "sakuga_spirit_fox", Size = 1.3f, Speed = 9f, Reach = 0.8f, Damage = 0.36f, Every = 0.55f, Tough = 0.9f, Life = 22f, Leap = 1.8f,
            Look = SpiritLook.Of(new Color(1f, 0.7f, 0.32f, 1f), new Color(1f, 0.93f, 0.76f, 1f)),
        };

        /// <summary>The shell guardian: a great tortoise of sea-green light, slow, very hard to break, it draws attackers.</summary>
        public static readonly SummonKind Turtle = new SummonKind
        {
            Kind = SpiritKind.Bear, Asset = "turtle", NameKey = "sakuga_spirit_turtle", Size = 2.1f, Speed = 3.6f, Reach = 1f, Damage = 0.42f, Every = 1.4f, Tough = 4.5f, Life = 30f, Taunt = true, Hover = 0.03f,
            Look = SpiritLook.Of(new Color(0.42f, 0.95f, 0.78f, 1f), new Color(0.85f, 1f, 0.95f, 1f), 0.88f),
        };

        /// <summary>The white tiger: a great cat of frost light that pounces from afar.</summary>
        public static readonly SummonKind Tiger = new SummonKind
        {
            Kind = SpiritKind.Wolf, Asset = "cat", NameKey = "sakuga_spirit_tiger", Size = 2.5f, Speed = 8f, Reach = 1f, Damage = 0.72f, Every = 0.9f, Tough = 1.9f, Life = 26f, Leap = 2.4f,
            Look = MakeTigerLook(),
        };

        /// <summary>The great ape: amber earth-light, slow heavy blows that shake the ground.</summary>
        public static readonly SummonKind Ape = new SummonKind
        {
            Kind = SpiritKind.Bear, Asset = "monkey", NameKey = "sakuga_spirit_ape", Size = 2.6f, Speed = 5.5f, Reach = 1.1f, Damage = 0.8f, Every = 1.3f, Tough = 2.6f, Life = 28f, Quake = true,
            Look = SpiritLook.Of(new Color(0.98f, 0.74f, 0.42f, 1f), new Color(1f, 0.92f, 0.74f, 1f), 0.86f),
        };

        /// <summary>The spirit scorpion: crimson light, its sting throws foes down.</summary>
        public static readonly SummonKind Scorpion = new SummonKind
        {
            Kind = SpiritKind.Bear, Asset = "scorpion", NameKey = "sakuga_spirit_scorpion", Size = 2.2f, Speed = 5.2f, Reach = 1.15f, Damage = 0.88f, Every = 1.2f, Tough = 3f, Life = 28f, Sting = true, Hover = 0.03f,
            Look = SpiritLook.Of(new Color(0.98f, 0.42f, 0.58f, 1f), new Color(1f, 0.84f, 0.9f, 1f), 0.86f),
        };

        /// <summary>The wraith: a pale violet ghost that passes through what it strikes.</summary>
        public static readonly SummonKind Wraith = new SummonKind
        {
            Kind = SpiritKind.Legion, Asset = "ghost", NameKey = "sakuga_spirit_wraith", Size = 1.25f, Speed = 6.5f, Reach = 0.85f, Damage = 0.5f, Every = 0.8f, Tough = 1.2f, Life = 22f, Pierce = true, Hover = 0.14f,
            Look = MakeWraithLook(),
        };

        private static SpiritLook MakeTigerLook()
        {
            SpiritLook l = SpiritLook.Of(new Color(0.82f, 0.9f, 1f, 1f), new Color(1f, 1f, 1f, 1f), 0.9f);
            l.Edge = new Color(0.6f, 0.82f, 1f, 1f);
            l.Mote2 = new Color(0.55f, 0.75f, 1f, 1f);
            l.Outer = true;
            return l;
        }

        private static SpiritLook MakeWraithLook()
        {
            SpiritLook l = SpiritLook.Of(new Color(0.78f, 0.7f, 1f, 1f), new Color(0.95f, 0.92f, 1f, 1f), 0.62f);
            l.Flicker = 0.14f;
            l.MoteEvery = 0.16f;
            return l;
        }

        private static SpiritLook MakeBehemothLook()
        {
            SpiritLook l = SpiritLook.Of(new Color(1f, 0.85f, 0.45f, 1f), new Color(1f, 0.96f, 0.8f, 1f), 0.9f);
            l.Body = new Color(1f, 0.88f, 0.55f, 1f);
            l.Glow = Fx.WithA(new Color(1f, 0.9f, 0.6f, 1f), 0.42f);   // (a golden veil, a little lighter than the rest: the great beast keeps its shape)
            l.Outer = true;
            l.MoteEvery = 0.18f;
            return l;
        }

        /// <summary>How many summoned beasts a tier may keep at once (index: the tier).</summary>
        private static readonly int[] CapOf = { 0, 2, 3, 3, 4, 5, 6 };

        /// <summary>How hard a summoned beast is to break, by its caller's tier (incoming damage is divided by it).</summary>
        private static readonly float[] ToughOf = { 1f, 2f, 3f, 5f, 8f, 14f, 26f };

        private static readonly Dictionary<string, Subspecies> _subspecies = new Dictionary<string, Subspecies>();
        private static float _aggro;

        public static int Cap(Actor owner)
        {
            Tier t = Tiers.Of(owner);
            int c = CapOf[Mathf.Clamp((int)t, 0, CapOf.Length - 1)];
            return Primordials.Is(owner) ? c + 2 : Mathf.Max(1, c);
        }

        /// <summary>The summoned beasts (not the set pieces, nor the menagerie's passing guests) it has in the world now.</summary>
        public static int Beasts(Actor owner)
        {
            return Spirits.CountOf(owner, s => s.Tag is PactBond b && !b.Fleeting);
        }

        /// <summary>Every beast of its that can fight now (its tier's own and the passing guests).</summary>
        public static List<Spirit> Pack(Actor owner)
        {
            List<Spirit> list = new List<Spirit>();
            foreach (Spirit s in Spirits.All)
            {
                if (s.Owner == owner && s.OwnerAlive && s.Tag is PactBond && s.Valid && !s.Leaving)
                {
                    list.Add(s);
                }
            }
            return list;
        }

        /// <summary>Room for more beasts.</summary>
        public static int Room(Actor owner)
        {
            return Cap(owner) - Beasts(owner);
        }

        /// <summary>Its own blow as its techniques reckon it (its school's malus left out: the spirits carry its strength whole).</summary>
        public static float Blow(Actor owner)
        {
            TierInfo ti = Tiers.Info(Tiers.Of(owner));
            float d = Mathf.Max(4f, owner.stats["damage"]) * Fighters.DamageMult(owner) * (ti != null ? ti.Might : 1f);
            if (Schools.Knows(owner, School.SpiritPact))
            {
                d *= 1.25f;
            }
            return d * Primordials.DamageMult(owner, null);
        }

        /// <summary>Calls one beast of 'kind' into the world at 'at' for 'owner' (at technique level 'level'). Null if it could not.</summary>
        public static Spirit Summon(Actor owner, SummonKind kind, Vector2 at, int level)
        {
            return Summon(owner, kind, at, level, false, 0f);
        }

        /// <summary>'fleeting': a passing guest (not counted against its tier's beasts); 'life' > 0 overrides how long it stays.</summary>
        public static Spirit Summon(Actor owner, SummonKind kind, Vector2 at, int level, bool fleeting, float lifeOverride)
        {
            if (owner == null || !owner.isAlive() || owner.kingdom == null || World.world == null)
            {
                return null;
            }
            if (!Combat.FindLanding(at, 2f, out Vector2 spot, true))
            {
                spot = owner.current_position;
            }
            WorldTile tile = Combat.TileAt(spot);
            if (tile == null)
            {
                return null;
            }
            string asset = kind.Asset ?? OwnKind(owner);
            Subspecies sub = kind.Asset == null ? owner.subspecies : Sub(asset);
            Actor u;
            try
            {
                u = World.world.units.spawnNewUnit(asset, tile, false, false, 0f, sub, false, true);
            }
            catch (Exception e)
            {
                SakugaMod.Report("pact summon " + asset, e);
                return null;
            }
            if (u == null)
            {
                return null;
            }
            if (kind.Asset != null && u.subspecies != null && !_subspecies.ContainsKey(asset))
            {
                _subspecies[asset] = u.subspecies;
            }
            try
            {
                u.setKingdom(owner.kingdom);
                u.data.name = Locale.Get(kind.NameKey);
                u.data.favorite = false;
                if (u.equipment != null)
                {
                    ActorEquipmentSlot w = u.equipment.getSlot(EquipmentType.Weapon);
                    if (w != null && !w.isEmpty())
                    {
                        Item it = w.getItem();
                        w.takeAwayItem();
                        World.world.items.removeObject(it);
                    }
                }
            }
            catch (Exception e)
            {
                SakugaMod.Report("pact bind", e);
            }
            Tier tier = Tiers.Of(owner);
            float tough = ToughOf[Mathf.Clamp((int)tier, 0, ToughOf.Length - 1)] * kind.Tough * (1f + 0.25f * (level - 1)) * (Primordials.Is(owner) ? 4f : 1f);
            float life = lifeOverride > 0f ? lifeOverride : kind.Life + 6f * (level - 1);
            Spirit s = Spirits.Bind(u, owner, kind.Look, life, tough);
            PactBond b = new PactBond
            {
                Kind = kind,
                Level = level,
                Damage = Blow(owner) * kind.Damage * (1f + 0.18f * (level - 1)),
                Every = kind.Every * (1f - 0.05f * Mathf.Max(0, (int)tier - 1)),
                Slot = UnityEngine.Random.value,
                Fleeting = fleeting,
            };
            s.Tag = b;
            SpiritBeast.Begin(s);
            Hooks.Safe(() => Arrive(u, kind), "pact arrival");
            if (Dev.On)
            {
                Dev.Log("pact: " + owner.getName() + " (" + tier + ") calls a " + kind.Kind + " " + Techniques.Roman(level) + " (blow " + b.Damage.ToString("F0")
                    + ", toughness " + tough.ToString("F1") + ", " + life.ToString("F0") + " s)");
            }
            return s;
        }

        /// <summary>A beast arrives: a ring of its light at its feet and motes rising off it.</summary>
        private static void Arrive(Actor u, SummonKind kind)
        {
            Vector2 p = u.current_position;
            if (!Fx.OnScreen(p))
            {
                return;
            }
            float px = Mathf.Clamp(u.actor_scale, 0.04f, 0.4f);
            float k = Mathf.Sqrt(kind.Size);
            DuelFx.GroundRing(p, px, 1f, 9f * k, 0.5f, 2, 1, Color.white, Fx.WithA(kind.Look.Edge, 0.8f), Fx.WithA(kind.Look.Mote2, 0f));
            DuelFx.Rising(p + new Vector2(0f, 3f * px), px, Fx.Count(10), 6f * px * k, kind.Look.Edge);
            Fx.Glint(p + new Vector2(0f, 4f * px * kind.Size), px, 0.35f, Color.white, 1f + 0.3f * kind.Size);
        }

        /// <summary>
        /// Spawns a creature of 'asset' (null: the caller's own kind) at 'at' to be a spirit of 'owner': its
        /// kingdom, a spirit's name, no weapon. Null if it could not (the caller binds it: Spirits.Bind).
        /// </summary>
        internal static Actor SpawnShape(Actor owner, string asset, Vector2 at, string nameKey)
        {
            if (owner == null || owner.kingdom == null || World.world == null)
            {
                return null;
            }
            WorldTile tile = Combat.TileAt(at);
            if (tile == null)
            {
                return null;
            }
            string shape = asset ?? OwnKind(owner);
            Subspecies sub = asset == null ? owner.subspecies : Sub(shape);
            Actor u;
            try
            {
                u = World.world.units.spawnNewUnit(shape, tile, false, false, 0f, sub, false, true);
            }
            catch (Exception e)
            {
                SakugaMod.Report("pact shape " + shape, e);
                return null;
            }
            if (u == null)
            {
                return null;
            }
            if (asset != null && u.subspecies != null && !_subspecies.ContainsKey(shape))
            {
                _subspecies[shape] = u.subspecies;
            }
            try
            {
                u.setKingdom(owner.kingdom);
                u.data.name = Locale.Get(nameKey);
                u.data.favorite = false;
                if (u.equipment != null)
                {
                    ActorEquipmentSlot w = u.equipment.getSlot(EquipmentType.Weapon);
                    if (w != null && !w.isEmpty())
                    {
                        Item it = w.getItem();
                        w.takeAwayItem();
                        World.world.items.removeObject(it);
                    }
                }
            }
            catch (Exception e)
            {
                SakugaMod.Report("pact shape bind", e);
            }
            return u;
        }

        /// <summary>The caller's own kind, if a beast can take its shape (else a person's).</summary>
        internal static string OwnKind(Actor owner)
        {
            ActorAsset s = owner.asset;
            if (s == null || s.is_boat || s.special || s.has_avatar_prefab || s.ignore_generic_render || !s.has_sprite_renderer || s.skip_fight_logic || s.id == "crabzilla")
            {
                return "human";
            }
            return s.id;
        }

        /// <summary>One subspecies per creature for every summon of it (no new species every time a wolf is called).</summary>
        internal static Subspecies Sub(string asset)
        {
            if (_subspecies.TryGetValue(asset, out Subspecies s))
            {
                if (s != null && !s.isRekt())
                {
                    return s;
                }
                _subspecies.Remove(asset);
            }
            return null;
        }

        /// <summary>A free beast near 'v' that may leap in front of a blow (null: none).</summary>
        private static Spirit FreeGuard(Actor v, Vector2 near, float range)
        {
            Spirit best = null;
            float bestD = range * range;
            double now = Fighter.Now;
            foreach (Spirit s in Spirits.All)
            {
                if (s.Owner != v || s.Leaving || !s.Valid || !(s.Tag is PactBond b) || now < b.GuardReady || s.Fade < 0.8f)
                {
                    continue;
                }
                if (Moves.TryGet(s.A, out Move m) && (!(m is SpiritBeast sb) || sb.Puppet))
                {
                    continue;   // (in someone's hands, or posed by its caller's duel)
                }
                float d2 = (s.A.current_position - near).sqrMagnitude;
                if (d2 < bestD)
                {
                    bestD = d2;
                    best = s;
                }
            }
            return best;
        }

        /// <summary>How surely a summoner's beast leaps in front of a blow, by its tier.</summary>
        private static float GuardChance(Actor v)
        {
            if (StormHazard.InEye(v))
            {
                return 0.95f;   // in the eye of its spirit storm
            }
            switch (Tiers.Of(v))
            {
                case Tier.Novice: return 0.35f;
                case Tier.Adept: return 0.45f;
                case Tier.Expert: return 0.55f;
                case Tier.Master: return 0.65f;
                case Tier.Grandmaster: return 0.75f;
                case Tier.God: return Primordials.Is(v) ? 0.95f : 0.85f;
                default: return 0.3f;
            }
        }

        /// <summary>A technique reaches a summoner (Combat.ContactHandlers): one of its beasts may take the blow instead.</summary>
        private static Contact Guard(Move m, Actor v, bool area)
        {
            if (area || m == null || v == null || Spirits.Count == 0)
            {
                return Contact.Hit;
            }
            Actor atk = m.A;
            if (atk == null || atk == v || !atk.isAlive() || !Combat.Living(v) || Spirits.Is(v) || Director.InScene(v))
            {
                return Contact.Hit;
            }
            if (Moves.TryGet(v, out Move vm) && vm is Puppet)
            {
                return Contact.Hit;
            }
            float chance = GuardChance(v) * (m.Tech == null ? 0.6f : 1f);
            if (Duels.Opponent(v) == atk)
            {
                chance *= 0.55f;   // (an equal in a duel finds its way past the spirits half the time)
            }
            if (UnityEngine.Random.value > chance)
            {
                return Contact.Hit;
            }
            Spirit g = FreeGuard(v, v.current_position, 4.5f * Mathf.Max(1f, Choreo.KOf(v)));
            if (g == null || !Step(g, v, atk))
            {
                return Contact.Hit;
            }
            // the blow falls on the spirit instead
            Combat.Hit(atk, g.A, m.Tech != null ? 1.4f : 1f, true, true, 0f, null);
            return Contact.Parried;
        }

        /// <summary>An ordinary blow is about to land on a summoner (Hooks.BeforeOrdinaryHit): one of its beasts may take it.</summary>
        private static bool GuardOrdinary(AttackData data, Actor v)
        {
            if (v == null || Spirits.Count == 0 || Spirits.Is(v) || !v.isAlive())
            {
                return false;
            }
            Actor atk = data.initiator != null && data.initiator.isActor() ? data.initiator.a : null;
            if (atk == null || atk == v || Director.InScene(v))
            {
                return false;
            }
            if (UnityEngine.Random.value > GuardChance(v) * 0.55f * (Duels.Opponent(v) == atk ? 0.55f : 1f))
            {
                return false;
            }
            Spirit g = FreeGuard(v, v.current_position, 3.5f * Mathf.Max(1f, Choreo.KOf(v)));
            if (g == null || !Step(g, v, atk))
            {
                return false;
            }
            Combat.Hit(atk, g.A, 1f, true, true, 0f, null);
            return true;
        }

        /// <summary>The beast blinks between its caller and the attacker (a jade streak, a ward flashing).</summary>
        private static bool Step(Spirit g, Actor v, Actor atk)
        {
            Vector2 vp = v.current_position;
            Vector2 to = atk.current_position - vp;
            float d = to.magnitude;
            Vector2 dir = d > 0.01f ? to / d : new Vector2(v.flip ? 1f : -1f, 0f);
            Vector2 spot = d < 1.1f ? Vector2.Lerp(vp, atk.current_position, 0.45f) : vp + dir * Mathf.Min(0.55f * Mathf.Max(1f, Choreo.KOf(v)), d * 0.5f);
            spot = Combat.Clamp(spot);
            PactBond b = (PactBond)g.Tag;
            b.GuardReady = Fighter.Now + 1.6f;
            if (!SpiritBeast.Intercept(g, spot, atk))
            {
                return false;
            }
            if (Dev.On)
            {
                Dev.Trace("pact guard: a " + b.Kind.Kind + " takes " + atk.asset.id + "'s blow for " + v.getName());
            }
            return true;
        }

        [SakugaInit]
        private static void Init()
        {
            Combat.ContactHandlers.Insert(0, Guard);
            Hooks.BeforeOrdinaryHit.Add(GuardOrdinary);
            Hooks.WorldCleared += () => _subspecies.Clear();
            Hooks.FrameTick += Tick;
            // dev: "makepact" makes the performer walk the Spirit Pact alone (its other schools taken away)
            Dev.Commands["makepact"] = args =>
            {
                Actor p = Dev.Performer;
                if (p == null)
                {
                    Dev.Log("makepact: no performer");
                    return;
                }
                for (int i = 1; i <= Schools.Count; i++)
                {
                    ActorTrait st = Schools.Trait((School)i);
                    if (st != null && p.hasTrait(st) && (School)i != School.SpiritPact)
                    {
                        p.removeTrait(st);
                    }
                }
                p.addTrait(Schools.Trait(School.SpiritPact), true);
                Fighters.Touch(p);
                Schools.Arm(p, true);
                Dev.Log("makepact: " + p.getName() + " (" + Tiers.Of(p) + ") walks the Spirit Pact");
            };
            // dev: "follow [zoom]" has the camera follow the performer
            Dev.Commands["follow"] = args =>
            {
                Actor p = Dev.Performer;
                if (p == null || MoveCamera.instance == null)
                {
                    return;
                }
                MoveCamera.instance.focusOnAndFollow(p, null, null);
                World.world.move_camera.setTargetZoom(Dev.ArgF(args, 1, 9f));
                Dev.Log("follow " + p.getName());
            };
            // dev: "itemprobe" lists units whose held item has no sprites (the game's unit rendering throws on them)
            Dev.Commands["itemprobe"] = args =>
            {
                int bad = 0;
                foreach (Actor u in World.world.units)
                {
                    if (u == null || !u.isAlive())
                    {
                        continue;
                    }
                    try
                    {
                        if (!u.checkHasRenderedItem())
                        {
                            continue;
                        }
                        IHandRenderer h = u.getHandRendererAsset();
                        if (h != null && h.getSprites() != null)
                        {
                            continue;
                        }
                        bad++;
                        string w = u.equipment != null && !u.equipment.weapon.isEmpty() ? u.equipment.weapon.getItem().getAsset().id : "-";
                        Dev.Log("itemprobe: " + u.asset.id + "#" + u.Sid() + " spirit " + Spirits.Is(u) + " weapon " + w + " renderer " + (h == null ? "null" : h.GetType().Name + ":" + ((Asset)h).id)
                            + " task " + (u.hasTask() ? u.ai.task.id : "-") + " carrying " + u.isCarryingResources());
                    }
                    catch (Exception e)
                    {
                        Dev.Log("itemprobe: " + u.asset.id + "#" + u.Sid() + " threw " + e.Message);
                    }
                }
                Dev.Log("itemprobe: " + bad + " bad of " + World.world.units.Count);
            };
            Dev.Commands["summon"] = args =>
            {
                Actor p = Dev.Performer;
                if (p == null)
                {
                    Dev.Log("summon: no performer");
                    return;
                }
                SummonKind k = KindOf(Dev.Arg(args, 1, "wolf"));
                int n = (int)Dev.ArgF(args, 2, 1f);
                int level = (int)Dev.ArgF(args, 3, 3f);
                for (int i = 0; i < n; i++)
                {
                    Vector2 at = p.current_position + UnityEngine.Random.insideUnitCircle.normalized * 1.6f;
                    Summon(p, k, at, Mathf.Clamp(level, 1, 3));
                }
            };
        }

        public static SummonKind KindOf(string id)
        {
            switch (id)
            {
                case "bear": return Bear;
                case "legion": return Legion;
                case "behemoth": return Behemoth;
                case "fox": return Fox;
                case "turtle": return Turtle;
                case "tiger": return Tiger;
                case "ape": return Ape;
                case "scorpion": return Scorpion;
                case "wraith": return Wraith;
                default: return Wolf;
            }
        }

        /// <summary>Keeps every beast's controller on, and the taunters drawing their caller's attackers.</summary>
        private static void Tick(float dt)
        {
            if (Spirits.Count == 0 || dt <= 0f)
            {
                return;
            }
            foreach (Spirit s in Spirits.All)
            {
                if (!(s.Tag is PactBond) || s.Leaving || !s.Valid)
                {
                    continue;
                }
                if (!Moves.TryGet(s.A, out _) && !s.A.under_forces)
                {
                    SpiritBeast.Begin(s);   // (a throw or a grab took it over; it is free again)
                }
            }
            _aggro -= dt;
            if (_aggro > 0f)
            {
                return;
            }
            _aggro = 0.5f;
            foreach (Spirit s in Spirits.All)
            {
                if (!(s.Tag is PactBond b) || s.Leaving || !s.Valid || !s.OwnerAlive)
                {
                    continue;
                }
                float chance = b.Kind.Taunt ? 0.85f : 0.25f;
                Draw(s, chance);
            }
        }

        /// <summary>Foes near its caller who are going for it turn on the spirit instead (some of them).</summary>
        private static void Draw(Spirit s, float chance)
        {
            Actor owner = s.Owner;
            WorldTile tile = owner.current_tile;
            if (tile == null)
            {
                return;
            }
            Vector2 op = owner.current_position;
            float range = s.Tag is PactBond pb && pb.Kind.Taunt ? 7f : 4f;
            float r2 = range * range;
            foreach (Actor u in Finder.getUnitsFromChunk(tile, 1))
            {
                if (u == null || !u.isAlive() || u == owner || Spirits.Is(u) || !u.has_attack_target || u.attack_target != owner)
                {
                    continue;
                }
                if ((u.current_position - op).sqrMagnitude > r2 || UnityEngine.Random.value > chance || !Combat.IsFoe(u, s.A))
                {
                    continue;
                }
                if (Moves.TryGet(u, out _) || Director.InScene(u) || Duels.InDuel(u))
                {
                    continue;   // (a duelist keeps to its duel)
                }
                u.setAttackTarget(s.A);
            }
        }
    }
}
