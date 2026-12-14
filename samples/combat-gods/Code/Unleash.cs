using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sakuga
{
    /// <summary>
    /// UNLEASH (the god power): click a fighter and it performs its strongest technique, now.
    ///   - The strongest it knows: the highest tier's technique first, then the highest level, then the
    ///     one that suits the moment best. A God shows a God's technique, not a Novice's jab.
    ///   - Busy (mid-technique, in a duel's stare-down, a God's ability waiting): it unleashes at its first
    ///     opening (up to five seconds), instead of refusing.
    ///   - Nobody to use it on (no enemy in reach, or none it may touch): a sparring phantom forms out of
    ///     silver light a few steps in front of it, a translucent copy of its own kind, and takes the
    ///     technique. The phantom is a foe to that fighter alone, never fights back, never dies, teaches
    ///     nothing and counts as no kill; it fades away a moment after the technique ends.
    /// </summary>
    internal static class Unleash
    {
        private sealed class Pending
        {
            public Actor A;
            public long Id;
            public float Until;
            public Spirit Phantom;
            public bool Tipped;
        }

        private enum Result
        {
            Done,
            Busy,
            NoOpening,
        }

        private static readonly Dictionary<long, Pending> _pending = new Dictionary<long, Pending>();
        private static readonly List<long> _drop = new List<long>();
        /// <summary>Phantoms waiting for their fighter's technique to end (fighter id → phantom).</summary>
        private static readonly Dictionary<long, Spirit> _phantoms = new Dictionary<long, Spirit>();

        [SakugaInit]
        private static void Init()
        {
            Hooks.FrameTick += Tick;
            Hooks.MoveEnded += (m, aborted) =>
            {
                if (m?.A != null && _phantoms.TryGetValue(m.A.Sid(), out Spirit ph) && !Moves.TryGet(m.A, out _))
                {
                    // the technique is over: the phantom lingers a breath, then fades
                    ph.Life = ph.Age + 0.9f;
                    _phantoms.Remove(m.A.Sid());
                }
            };
            Hooks.WorldCleared += () =>
            {
                _pending.Clear();
                _phantoms.Clear();
            };
            Dev.Commands["unleash"] = args =>
            {
                Actor p = Dev.Performer;
                if (p == null)
                {
                    Dev.Log("unleash: no performer");
                    return;
                }
                bool ok = Order(p);
                Dev.Log("unleash " + p.getName() + ": " + ok);
            };
        }

        /// <summary>The god power's click.</summary>
        public static bool OrderAt(WorldTile tile)
        {
            Actor u = Powers.UnitAt(tile, x => Techniques.AnyTrait(x) || Tiers.Of(x) != Tier.None);
            if (u == null)
            {
                Tip("sakuga_tip_no_fighter");
                return false;
            }
            return Order(u);
        }

        public static bool Order(Actor u)
        {
            if (Spirits.Is(u))
            {
                return false;
            }
            switch (TryNow(u, null, out Technique used))
            {
                case Result.Done:
                    Tip("sakuga_tip_unleashed", u.getName(), Locale.Get("trait_" + used.TraitId));
                    return true;
                case Result.Busy:
                    Queue(u, null);
                    Tip("sakuga_tip_unleash_waits", u.getName());
                    return true;
                default:
                    Spirit ph = SummonPhantom(u);
                    if (ph == null)
                    {
                        Tip("sakuga_tip_no_opening", u.getName());
                        return false;
                    }
                    Queue(u, ph);
                    return true;
            }
        }

        private static void Queue(Actor u, Spirit phantom)
        {
            _pending[u.Sid()] = new Pending { A = u, Id = u.Sid(), Until = Time.unscaledTime + 5f, Phantom = phantom };
        }

        private static void Tick(float dt)
        {
            if (_pending.Count == 0)
            {
                return;
            }
            _drop.Clear();
            foreach (KeyValuePair<long, Pending> kv in _pending)
            {
                Pending p = kv.Value;
                if (p.A == null || p.A.Sid() != p.Id || !p.A.isAlive())
                {
                    _drop.Add(kv.Key);
                    if (p.Phantom != null)
                    {
                        Spirits.Release(p.Phantom);
                    }
                    continue;
                }
                if (dt <= 0f)
                {
                    continue;   // (paused: it waits with the world)
                }
                Actor target = p.Phantom != null && p.Phantom.Valid ? p.Phantom.A : null;
                // a phantom must be all there first (it takes a moment to form)
                if (p.Phantom != null && (target == null || p.Phantom.Fade < 0.7f))
                {
                    if (target == null)
                    {
                        _drop.Add(kv.Key);
                    }
                    continue;
                }
                Result r = TryNow(p.A, target, out Technique used);
                if (r == Result.Done)
                {
                    _drop.Add(kv.Key);
                    if (p.Phantom != null)
                    {
                        _phantoms[p.Id] = p.Phantom;
                    }
                    Tip("sakuga_tip_unleashed", p.A.getName(), Locale.Get("trait_" + used.TraitId));
                    continue;
                }
                if (r == Result.NoOpening && p.Phantom == null)
                {
                    // free now, but nobody to use it on: a phantom after all
                    Spirit ph = SummonPhantom(p.A);
                    if (ph != null)
                    {
                        p.Phantom = ph;
                        p.Until = Time.unscaledTime + 4f;
                        continue;
                    }
                }
                if (Time.unscaledTime > p.Until)
                {
                    _drop.Add(kv.Key);
                    if (p.Phantom != null)
                    {
                        Spirits.Release(p.Phantom);
                    }
                    Tip(r == Result.Busy ? "sakuga_tip_busy" : "sakuga_tip_no_opening", p.A.getName());
                }
            }
            foreach (long id in _drop)
            {
                _pending.Remove(id);
            }
        }

        /// <summary>Plans every technique it knows (as a god power's order: "find a way") and starts the strongest.</summary>
        private static Result TryNow(Actor u, Actor phantom, out Technique used)
        {
            used = null;
            if (!Moves.CanPerform(u) || Director.InScene(u) || Held(u) || MeteorSlam.IsDoomed(u))
            {
                return Result.Busy;
            }
            Fighter f = Fighters.Get(u);
            if (f == null)
            {
                return Result.NoOpening;
            }
            Ctx c = new Ctx();
            c.Build(f);
            c.Forced = true;
            if (phantom != null)
            {
                c.ForceTarget = phantom;
                c.Target = phantom;
            }
            Plan best = null;
            float bestKey = float.MinValue;
            foreach (Technique t in Techniques.All)
            {
                if (t.Team && !Settings.TeamTechniques || t.Reactive)
                {
                    continue;
                }
                int level = Techniques.Level(u, t, f.Tier);
                if (level <= 0)
                {
                    continue;
                }
                Plan p = null;
                try
                {
                    p = t.Plan(c, level);
                }
                catch (Exception e)
                {
                    Debug.LogError("[Sakuga] unleash plan " + t.Id + ": " + e);
                }
                if (p == null || p.Score <= 0f)
                {
                    continue;
                }
                if (phantom != null && p.Target != null && p.Target != phantom)
                {
                    continue;   // (only the phantom is there to take it)
                }
                p.Tech = t;
                p.Level = level;
                // the strongest: the highest tier's technique, then the highest level, then the best fit
                float key = (int)t.Entry * 1000f + (t.GodAbility ? 500f : 0f) + level * 100f + Mathf.Clamp(p.Score, 0f, 99f) * UnityEngine.Random.Range(0.9f, 1.1f);
                if (key > bestKey)
                {
                    bestKey = key;
                    best = p;
                }
            }
            if (best == null)
            {
                return Result.NoOpening;
            }
            if (!Brain.Execute(f, best))
            {
                return Moves.CanPerform(u) ? Result.NoOpening : Result.Busy;
            }
            used = best.Tech;
            if (Dev.On)
            {
                Dev.Log("unleash: " + u.getName() + " (" + f.Tier + ") " + best.Tech.Id + " " + Techniques.Roman(best.Level) + (phantom != null ? " on its sparring phantom" : best.Target != null ? " on " + best.Target.getName() : ""));
            }
            return Result.Done;
        }

        /// <summary>A sparring phantom a few steps in front of the fighter (its own kind if it may strike that, else a person).</summary>
        private static Spirit SummonPhantom(Actor u)
        {
            if (!Moves.CanPerform(u))
            {
                return null;
            }
            Vector2 p = u.current_position;
            float face = u.flip ? -1f : 1f;
            Vector2 want = p + new Vector2(face * 2.4f, 0f);
            if (!Combat.FindLanding(want, 2.5f, out Vector2 at) && !Combat.FindLanding(p + new Vector2(-face * 2.4f, 0f), 2.5f, out at))
            {
                return null;
            }
            WorldTile tile = Combat.TileAt(at);
            if (tile == null)
            {
                return null;
            }
            string kind = PhantomKind(u);
            Actor ph;
            try
            {
                ph = World.world.units.spawnNewUnit(kind, tile, false, false, 0f, null, false, true);
            }
            catch (Exception e)
            {
                SakugaMod.Report("unleash phantom", e);
                return null;
            }
            if (ph == null)
            {
                return null;
            }
            if (Settings.ClassLimits && !Combat.Allowed(u, ph, out _) && kind != "human")
            {
                ph.die(true, AttackType.Other, false, false);
                ph = World.world.units.spawnNewUnit("human", tile, false, false, 0f, null, false, true);
                if (ph == null)
                {
                    return null;
                }
            }
            ph.data.favorite = false;
            ph.flip = ph.current_position.x > u.current_position.x;
            Moves.Hold(ph);
            Spirit s = Spirits.Bind(ph, u, SpiritLook.Phantom, 14f, 100000f, true);
            if (Dev.On)
            {
                Dev.Log("unleash: a sparring phantom (" + ph.asset.id + ") for " + u.getName());
            }
            // it forms out of silver light: a ring at its feet, motes rising
            float px = Mathf.Clamp(ph.actor_scale, 0.04f, 0.4f);
            if (Fx.OnScreen(ph.current_position))
            {
                DuelFx.GroundRing(ph.current_position, px, 1f, 7f, 0.5f, 2, 1, SpiritLook.Phantom.Edge, Fx.WithA(SpiritLook.Phantom.Mote2, 0f));
                DuelFx.Rising(ph.current_position + new Vector2(0f, 3f * px), px, Fx.Count(8), 5f * px, SpiritLook.Phantom.Edge);
            }
            Anim.Sound("event:/SFX/UNIQUE/SpawnWhoosh", tile);
            return s;
        }

        private static string PhantomKind(Actor u)
        {
            ActorAsset s = u.asset;
            if (s == null || s.is_boat || s.special || s.has_avatar_prefab || s.ignore_generic_render || !s.has_sprite_renderer || s.skip_fight_logic
                || !s.can_be_moved_by_powers || s.id == "crabzilla")
            {
                return "human";
            }
            return s.id;
        }

        private static bool Held(Actor u)
        {
            for (int i = 0; i < Hooks.HoldTechniques.Count; i++)
            {
                if (Hooks.HoldTechniques[i](u))
                {
                    return true;
                }
            }
            return false;
        }

        private static void Tip(string key, params object[] args)
        {
            WorldTip.showNow(Locale.Format(key, args), false, "top", 2.2f);
        }
    }
}
