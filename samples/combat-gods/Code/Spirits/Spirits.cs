using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace Sakuga
{
    /// <summary>How a spirit is drawn: its body's tint, its glowing edge, the motes it sheds.</summary>
    internal sealed class SpiritLook
    {
        /// <summary>The body is the unit's own sprite multiplied by this (alpha: how solid it is).</summary>
        public Color Body = new Color(0.62f, 0.9f, 1f, 0.84f);
        /// <summary>The one-pixel edge around it.</summary>
        public Color Edge = new Color(0.78f, 0.98f, 1f, 1f);
        /// <summary>A faint light laid over the body (the glow from within).</summary>
        public Color Glow = new Color(0.8f, 0.97f, 1f, 0.22f);
        public Color Mote = Color.white;
        public Color Mote2 = new Color(0.5f, 0.85f, 1f, 1f);
        /// <summary>Seconds between motes (0: none).</summary>
        public float MoteEvery = 0.3f;
        /// <summary>A second, fainter ring outside the first (the bigger summons).</summary>
        public bool Outer;
        /// <summary>The body flickers a little, like a flame (0: steady).</summary>
        public float Flicker = 0.06f;

        public static SpiritLook Of(Color main, Color light, float solid = 0.84f)
        {
            // the body keeps its own shading (only tinted: a solid body, so the glowing rim under it never
            // shows through and washes its shape out); 'solid' below 1 only for ghosts meant to be half there
            return new SpiritLook
            {
                Body = new Color(Mathf.Lerp(1f, main.r, 0.6f), Mathf.Lerp(1f, main.g, 0.6f), Mathf.Lerp(1f, main.b, 0.6f), solid >= 0.8f ? 1f : solid),
                Edge = Color.Lerp(light, Color.white, 0.2f),
                // the light within: laid over the body, it turns a brown bear into a pale spirit of one
                // and leaves only a ghost of its shading
                Glow = Fx.WithA(Color.Lerp(light, main, 0.35f), 0.48f),
                Mote = Color.Lerp(light, Color.white, 0.5f),
                Mote2 = main,
            };
        }

        /// <summary>The sparring phantom of Unleash: silver-white, half there.</summary>
        public static readonly SpiritLook Phantom = new SpiritLook
        {
            Body = new Color(0.86f, 0.9f, 1f, 0.6f),
            Edge = new Color(0.92f, 0.95f, 1f, 1f),
            Glow = new Color(1f, 1f, 1f, 0.18f),
            Mote = Color.white,
            Mote2 = new Color(0.75f, 0.8f, 0.95f, 1f),
            MoteEvery = 0.45f,
            Flicker = 0.1f,
        };
    }

    /// <summary>One spirit: a unit called into the world by a technique, bound to its caller.</summary>
    internal sealed class Spirit
    {
        public long Id;
        public Actor A;
        public Actor Owner;
        public long OwnerId;
        public SpiritLook Look;
        /// <summary>Seconds of world time it has been here.</summary>
        public float Age;
        /// <summary>How long it stays (seconds of world time; 0: until it is released).</summary>
        public float Life;
        /// <summary>Incoming damage is divided by this (a God's summons are far harder to break).</summary>
        public float Toughness = 1f;
        /// <summary>0..1: how far it has come into the world (fades in when called, out when it leaves).</summary>
        public float Fade;
        public bool Leaving;
        public float LeaveT;
        /// <summary>The sparring phantom of Unleash (a foe to its caller only, and to nobody else).</summary>
        public bool Phantom;
        /// <summary>Drawn by its own code: the game's sprite of it is not drawn.</summary>
        public bool Hidden;
        /// <summary>Whatever the technique that called it keeps on it.</summary>
        public object Tag;
        /// <summary>Called once when it leaves the world (any way: time, a blow, its caller's fall).</summary>
        public Action<Spirit> OnGone;

        // drawing
        internal readonly SpriteRenderer[] R = new SpriteRenderer[9];
        internal int N;
        internal int Seen;
        internal float Phase, MoteT;

        public bool Valid => A != null && A.Sid() == Id && A.isAlive();
        public bool OwnerAlive => Owner != null && Owner.Sid() == OwnerId && Owner.isAlive();
    }

    /// <summary>
    /// SPIRITS: units called into the world by a technique (the Spirit Pact's summons, the sparring
    /// phantom of Unleash). The game draws them as itself, only translucent and tinted in their own
    /// light, with no shadow, a glowing one-pixel edge, a soft light from within and motes rising off
    /// them. They fade in when called. When their time is up, their caller falls or a blow breaks
    /// them, they come apart into motes: never a corpse, never a kill to anyone's name (a kill a
    /// summon makes is its caller's), never a death in the world's books.
    /// </summary>
    internal static class Spirits
    {
        private static readonly Dictionary<long, Spirit> _all = new Dictionary<long, Spirit>();
        private static readonly List<Spirit> _list = new List<Spirit>();
        private static readonly List<Spirit> _gone = new List<Spirit>();
        private static readonly Stack<SpriteRenderer> _free = new Stack<SpriteRenderer>();
        private static Transform _root;
        private static int _frame;
        private static float _budget;

        public static IReadOnlyList<Spirit> All => _list;

        /// <summary>Actor data: this unit is a spirit (no world loaded from a save keeps one).</summary>
        private const string KeySpirit = "sakuga_spirit";
        private static float _sweepFor;
        public static int Count => _list.Count;

        public static bool Is(Actor a)
        {
            return a != null && _all.Count > 0 && _all.TryGetValue(a.Sid(), out Spirit s) && s.A == a;
        }

        public static bool TryGet(Actor a, out Spirit s)
        {
            s = null;
            return a != null && _all.Count > 0 && _all.TryGetValue(a.Sid(), out s) && s.A == a;
        }

        /// <summary>Is 'a' a sparring phantom (and whose)?</summary>
        public static bool IsPhantom(Actor a, out Actor owner)
        {
            owner = null;
            if (TryGet(a, out Spirit s) && s.Phantom)
            {
                owner = s.Owner;
                return true;
            }
            return false;
        }

        /// <summary>Binds a fresh unit to its caller as a spirit. It fades in from nothing.</summary>
        public static Spirit Bind(Actor a, Actor owner, SpiritLook look, float life, float toughness, bool phantom = false)
        {
            if (a == null)
            {
                return null;
            }
            Spirit s = new Spirit
            {
                Id = a.Sid(),
                A = a,
                Owner = owner,
                OwnerId = owner != null ? owner.Sid() : -1L,
                Look = look ?? new SpiritLook(),
                Life = life,
                Toughness = Mathf.Max(0.1f, toughness),
                Phantom = phantom,
                Phase = UnityEngine.Random.value * 6.283f,
            };
            _all[s.Id] = s;
            _list.Add(s);
            try
            {
                a.data.favorite = false;
                a.show_shadow = false;
                a._has_emotions = false;   // (no mood bubble over a spirit)
                a.data.set(KeySpirit, 1);  // (a world saved with it in it: it is gone when the world is loaded again)
                a.addTrait("mute");        // (and no talk bubble)
                a.cancelAllBeh();          // (and no task icon)
            }
            catch
            {
                // (an asset without these)
            }
            return s;
        }

        /// <summary>Sends a spirit back where it came from (it fades out over 'fade' seconds, motes rising).</summary>
        public static void Release(Spirit s, float fade = 0.45f)
        {
            if (s == null || s.Leaving)
            {
                return;
            }
            s.Leaving = true;
            s.LeaveT = Mathf.Max(0.05f, fade);
            if (s.Valid)
            {
                Burst(s, 0.6f);
            }
        }

        /// <summary>Every spirit a caller has.</summary>
        public static void ReleaseAllOf(Actor owner, float fade = 0.45f)
        {
            foreach (Spirit s in _list)
            {
                if (s.Owner == owner)
                {
                    Release(s, fade);
                }
            }
        }

        public static int CountOf(Actor owner, Func<Spirit, bool> filter = null)
        {
            int n = 0;
            foreach (Spirit s in _list)
            {
                if (s.Owner == owner && !s.Leaving && s.Valid && (filter == null || filter(s)))
                {
                    n++;
                }
            }
            return n;
        }

        [SakugaInit]
        private static void Init()
        {
            Hooks.FrameTick += Tick;
            Hooks.WorldCleared += () =>
            {
                Clear();
                _sweepFor = 6f;   // (the next seconds: a save being loaded may bring spirits back)
            };
            Hooks.FrameTick += dt =>
            {
                if (_sweepFor <= 0f)
                {
                    return;
                }
                float before = _sweepFor;
                _sweepFor -= Time.unscaledDeltaTime;
                // once a second while a world comes in
                if ((int)before != (int)_sweepFor || _sweepFor <= 0f)
                {
                    SweepSaved();
                }
            };
        }

        private static void Tick(float dt)
        {
            if (_list.Count == 0)
            {
                return;
            }
            _gone.Clear();
            foreach (Spirit s in _list)
            {
                try
                {
                    Step(s, dt);
                }
                catch (Exception e)
                {
                    SakugaMod.Report("spirit", e);
                    _gone.Add(s);
                }
            }
            foreach (Spirit s in _gone)
            {
                Remove(s, true);
            }
        }

        private static void Step(Spirit s, float dt)
        {
            if (!s.Valid)
            {
                _gone.Add(s);
                return;
            }
            s.Age += dt;
            s.A._has_emotions = false;
            // its tint on the unit itself too (Worldfall's 3D view reads it there)
            Color tint = s.Look.Body;
            tint.a = Mathf.Max(0.3f, s.Fade) * (tint.a < 0.99f ? tint.a : 1f);
            s.A.color = tint;
            if (s.Leaving)
            {
                s.LeaveT -= dt;
                s.Fade = Mathf.Clamp01(s.Fade - dt / 0.45f);
                if (s.LeaveT <= 0f || s.Fade <= 0f)
                {
                    _gone.Add(s);
                }
                return;
            }
            s.Fade = Mathf.Clamp01(s.Fade + dt / 0.35f);
            if (s.Owner != null && !s.OwnerAlive)
            {
                Release(s, 0.6f);   // its caller fell: it goes with it
                return;
            }
            if (s.Life > 0f && s.Age >= s.Life)
            {
                Release(s, 0.5f);
            }
        }

        /// <summary>Spirits a loaded world kept (it was saved with them in it): gone without a trace.</summary>
        private static void SweepSaved()
        {
            if (World.world == null || World.world.units == null)
            {
                return;
            }
            List<Actor> gone = null;
            foreach (Actor a in World.world.units)
            {
                if (a == null || !a.isAlive() || a.data == null)
                {
                    continue;
                }
                a.data.get(KeySpirit, out int v, 0);
                if (v == 1 && !Is(a))
                {
                    (gone ??= new List<Actor>()).Add(a);
                }
            }
            if (gone == null)
            {
                return;
            }
            foreach (Actor a in gone)
            {
                try
                {
                    a.die(true, AttackType.Other, false, false);
                }
                catch (Exception e)
                {
                    SakugaMod.Report("saved spirit", e);
                }
            }
            Debug.Log("[Sakuga] " + gone.Count + " spirits from a saved world sent back");
        }

        /// <summary>Takes a spirit out of the world (a burst of motes, no corpse) and forgets it.</summary>
        private static void Remove(Spirit s, bool destroy)
        {
            if (!_all.Remove(s.Id))
            {
                return;
            }
            _list.Remove(s);
            ReleaseDraw(s);
            try
            {
                s.OnGone?.Invoke(s);
            }
            catch (Exception e)
            {
                SakugaMod.Report("spirit gone", e);
            }
            Moves.Held.TryRemove(s.Id, out _);
            if (destroy && s.A != null && s.A.Sid() == s.Id && s.A.isAlive())
            {
                try
                {
                    if (Moves.TryGet(s.A, out Move m))
                    {
                        Moves.Interrupt(s.A);
                    }
                    s.A.die(true, AttackType.Other, false, false);
                }
                catch (Exception e)
                {
                    SakugaMod.Report("spirit destroy", e);
                }
            }
        }

        /// <summary>A blow killed it: it shatters into motes (the death itself is a quiet one: Spirits' die patch).</summary>
        internal static void Shatter(Spirit s)
        {
            Burst(s, 1f);
            Remove(s, false);
        }

        private static void Clear()
        {
            foreach (Spirit s in _list)
            {
                ReleaseDraw(s);
            }
            _all.Clear();
            _list.Clear();
        }

        /// <summary>Motes of its light flying off it.</summary>
        internal static void Burst(Spirit s, float k)
        {
            Actor a = s.A;
            if (a == null || !Fx.OnScreen(a.current_position))
            {
                return;
            }
            float px = Mathf.Clamp(a.actor_scale, 0.04f, 0.4f);
            Vector2 body = a.current_position + new Vector2(0f, 3f * px * Mathf.Max(1f, a.actor_scale / 0.1f));
            int n = Fx.Count(Mathf.RoundToInt(10 * k));
            for (int i = 0; i < n; i++)
            {
                Particle p = Fx.Spawn(Art.Pixel, body + UnityEngine.Random.insideUnitCircle * 3f * px, px, UnityEngine.Random.Range(0.5f, 0.9f), FxLayer.Over, 3);
                if (p == null)
                {
                    break;
                }
                p.Snap = true;
                Vector2 v = UnityEngine.Random.insideUnitCircle.normalized * UnityEngine.Random.Range(4f, 12f) * px;
                p.Moving(v + new Vector2(0f, UnityEngine.Random.Range(6f, 14f) * px), 0f, 1.6f);
                p.Color(Fx.WithA(s.Look.Mote, 1f), Fx.WithA(s.Look.Edge, 0.9f), Fx.WithA(s.Look.Mote2, 0f));
            }
            Fx.Glint(body, px, 0.3f, s.Look.Edge, 0.9f + 0.4f * k);
        }

        // ------------------------------------------------------------------- drawing --

        /// <summary>Right after the game has worked out how to draw every visible unit: our spirits' look.</summary>
        internal static void Draw(ActorManager units)
        {
            _frame++;
            if (_list.Count == 0)
            {
                return;
            }
            ActorVisibleDataArray vis = units.visible_units;
            ActorRenderData rd = units.render_data;
            int count = Mathf.Min(vis.count, rd.positions.Length);
            float time = Time.unscaledTime;
            float dt = Clock.Dt;
            _budget = Mathf.Min(24f, _budget + 70f * dt);
            Camera cam = World.world != null ? World.world.camera : null;
            bool particles = dt > 0f && cam != null && cam.orthographicSize <= 45f;
            for (int i = 0; i < count; i++)
            {
                Actor a = vis.array[i];
                if (a == null || !TryGet(a, out Spirit s))
                {
                    continue;
                }
                float fade = s.Fade;
                float flicker = 1f - s.Look.Flicker * (0.5f + 0.5f * Mathf.Sin(time * 11f + s.Phase) * Mathf.Sin(time * 4.3f + s.Phase * 2f));
                Color body = s.Look.Body;
                if (body.a >= 0.99f)
                {
                    // a solid spirit flickers in its brightness (its alpha only fades it in and out)
                    body.r = Mathf.Min(1f, body.r * flicker + 0.05f);
                    body.g = Mathf.Min(1f, body.g * flicker + 0.05f);
                    body.b = Mathf.Min(1f, body.b * flicker + 0.05f);
                    body.a = fade;
                }
                else
                {
                    body.a *= fade * flicker;
                }
                rd.colors[i] = body;
                rd.shadows[i] = false;
                rd.has_item[i] = false;
                if (s.Hidden)
                {
                    rd.has_normal_render[i] = false;
                    continue;
                }
                Sprite sp = rd.main_sprite_colored[i] ?? rd.main_sprites[i];
                Vector3 sc = rd.scales[i];
                if (sp == null || Mathf.Abs(sc.x) < 1e-4f || Mathf.Abs(sc.y) < 1e-4f || !rd.has_normal_render[i])
                {
                    continue;
                }
                s.Seen = _frame;
                Place(s, sp, rd.positions[i], sc, rd.rotations[i], rd.flip_x_states[i], fade, time);
                if (particles && _budget >= 1f && s.Look.MoteEvery > 0f)
                {
                    s.MoteT -= dt;
                    if (s.MoteT <= 0f)
                    {
                        s.MoteT = s.Look.MoteEvery * UnityEngine.Random.Range(0.7f, 1.3f);
                        _budget -= 1f;
                        Mote(s, sp, rd.positions[i], sc, fade);
                    }
                }
            }
            foreach (Spirit s in _list)
            {
                if (s.Seen != _frame && s.N > 0)
                {
                    ReleaseDraw(s);
                }
            }
        }

        private static readonly Vector2[] Offsets =
        {
            new Vector2(1f, 0f), new Vector2(-1f, 0f), new Vector2(0f, 1f), new Vector2(0f, -1f),
            new Vector2(2f, 0f), new Vector2(-2f, 0f), new Vector2(0f, 2f), new Vector2(0f, -2f)
        };

        /// <summary>The edge (four copies a pixel out each way, four more two out for the big ones) and the glow over the body.</summary>
        private static void Place(Spirit s, Sprite sp, Vector3 pos, Vector3 sc, Vector3 rot, bool flip, float fade, float time)
        {
            int edges = s.Look.Outer ? 8 : 4;
            int want = edges + 1;
            while (s.N < want)
            {
                SpriteRenderer sr = Take();
                if (sr == null)
                {
                    return;
                }
                bool glow = s.N == want - 1;
                sr.sortingLayerID = glow ? Fx.UnitsLayer : Fx.GroundLayer;
                sr.sortingOrder = glow ? 32000 : (s.N < 4 ? 900 : 899);
                s.R[s.N++] = sr;
            }
            float texel = Mathf.Abs(sc.y) / Mathf.Max(1f, sp.pixelsPerUnit);
            float wave = Mathf.Sin(time * 2.2f + s.Phase);
            Color edge = s.Look.Edge;
            edge.a = Mathf.Clamp01((0.62f + 0.12f * wave) * fade);
            Color outer = s.Look.Edge;
            outer.a = Mathf.Clamp01((0.24f + 0.06f * wave) * fade);
            Color glowC = s.Look.Glow;
            glowC.a *= fade * (0.88f + 0.12f * wave);
            Quaternion q = Quaternion.Euler(rot);
            for (int k = 0; k < s.N; k++)
            {
                SpriteRenderer sr = s.R[k];
                if (sr == null)
                {
                    continue;
                }
                if ((object)sr.sprite != sp)
                {
                    sr.sprite = sp;
                }
                bool glow = k == s.N - 1;
                Vector2 o = glow ? Vector2.zero : Offsets[k] * texel;
                Transform tr = sr.transform;
                tr.SetPositionAndRotation(new Vector3(pos.x + o.x, pos.y + o.y, pos.z), q);
                tr.localScale = sc;
                sr.flipX = false;   // (the game's scale already carries the flip)
                sr.color = glow ? glowC : k < 4 ? edge : outer;
                if (!sr.enabled)
                {
                    sr.enabled = true;
                }
            }
        }

        private static void Mote(Spirit s, Sprite sp, Vector3 pos, Vector3 sc, float fade)
        {
            float texel = Mathf.Abs(sc.y) / Mathf.Max(1f, sp.pixelsPerUnit);
            float h = sp.rect.height * texel;
            float w = sp.rect.width * texel;
            float side = UnityEngine.Random.value < 0.5f ? -1f : 1f;
            Vector2 at = new Vector2(pos.x + side * w * UnityEngine.Random.Range(0.1f, 0.45f), pos.y + h * UnityEngine.Random.Range(0.05f, 0.8f));
            Particle p = Fx.Spawn(Art.Pixel, at, texel, UnityEngine.Random.Range(0.7f, 1.2f), FxLayer.Over, -4);
            if (p == null)
            {
                return;
            }
            p.Snap = true;
            p.Moving(new Vector2(side * UnityEngine.Random.Range(0.3f, 1.6f), UnityEngine.Random.Range(5f, 10f)) * texel, 0f, 0.4f);
            p.Color(Fx.WithA(s.Look.Mote, 0f), Fx.WithA(s.Look.Mote, 0.9f * fade), Fx.WithA(s.Look.Mote2, 0.6f * fade), Fx.WithA(s.Look.Mote2, 0f));
        }

        private static SpriteRenderer Take()
        {
            while (_free.Count > 0)
            {
                SpriteRenderer pooled = _free.Pop();
                if (pooled != null)
                {
                    return pooled;
                }
            }
            if (_root == null)
            {
                GameObject root = new GameObject("CombatGodsSpirits");
                UnityEngine.Object.DontDestroyOnLoad(root);
                _root = root.transform;
            }
            GameObject go = new GameObject("spirit");
            go.transform.SetParent(_root, false);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sharedMaterial = Fx.SilhouetteMaterial;
            sr.sortingLayerID = Fx.GroundLayer;
            sr.enabled = false;
            return sr;
        }

        private static void ReleaseDraw(Spirit s)
        {
            for (int k = 0; k < s.N; k++)
            {
                SpriteRenderer sr = s.R[k];
                if (sr != null)
                {
                    sr.enabled = false;
                    _free.Push(sr);
                }
                s.R[k] = null;
            }
            s.N = 0;
        }
    }

    // ------------------------------------------------------------------------ patches --

    [HarmonyPatch(typeof(ActorManager), nameof(ActorManager.calculateVisibleActors))]
    internal static class SpiritDrawPatch
    {
        private static void Postfix(ActorManager __instance)
        {
            try
            {
                Spirits.Draw(__instance);
            }
            catch (Exception e)
            {
                SakugaMod.Report("spirits draw", e);
            }
        }
    }

    /// <summary>A spirit takes a blow by its toughness; one leaving the world takes none.</summary>
    [HarmonyPatch(typeof(Actor), nameof(Actor.getHit))]
    internal static class SpiritHitPatch
    {
        [HarmonyPriority(Priority.High)]
        private static bool Prefix(Actor __instance, ref float pDamage)
        {
            if (Spirits.Count == 0 || !Spirits.TryGet(__instance, out Spirit s))
            {
                return true;
            }
            if (s.Leaving)
            {
                return false;
            }
            pDamage /= s.Toughness;
            return true;
        }
    }

    /// <summary>A spirit's death is quiet: no corpse, no death in the books, no favourite's obituary.</summary>
    [HarmonyPatch(typeof(Actor), "die")]
    internal static class SpiritDiePatch
    {
        private static void Prefix(Actor __instance, ref bool pDestroy, ref bool pCountDeath, ref bool pLogFavorite)
        {
            if (Spirits.Count == 0 || !Spirits.TryGet(__instance, out Spirit s))
            {
                return;
            }
            pDestroy = true;
            pCountDeath = false;
            pLogFavorite = false;
            try
            {
                Spirits.Shatter(s);
            }
            catch (Exception e)
            {
                SakugaMod.Report("spirit shatter", e);
            }
        }
    }

    /// <summary>
    /// Killing a spirit is no kill (no count, no lesson); a kill a summon makes is its caller's (the
    /// caller's count, its lessons, its trials).
    /// </summary>
    [HarmonyPatch(typeof(Actor), nameof(Actor.newKillAction))]
    internal static class SpiritKillPatch
    {
        [HarmonyPriority(Priority.First)]
        private static bool Prefix(Actor __instance, Actor pDeadUnit, Kingdom pPrevKingdom, AttackType pAttackType)
        {
            if (Spirits.Count == 0)
            {
                return true;
            }
            if (Spirits.Is(pDeadUnit))
            {
                return false;
            }
            if (Spirits.TryGet(__instance, out Spirit s))
            {
                if (s.OwnerAlive && !s.Phantom)
                {
                    try
                    {
                        s.Owner.newKillAction(pDeadUnit, pPrevKingdom, pAttackType);
                    }
                    catch (Exception e)
                    {
                        SakugaMod.Report("spirit kill credit", e);
                    }
                }
                return false;
            }
            return true;
        }
    }
}
