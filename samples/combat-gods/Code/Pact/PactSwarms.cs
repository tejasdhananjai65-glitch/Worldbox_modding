using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Sakuga
{
    // =====================================================================================================
    // The Spirit Pact's swarms: many small spirits at once. Fireflies that settle round a foe and dart in,
    // a veil of butterflies blows pass through, a murder of shadow ravens thrown in a fan, a tide of koi
    // leaping in arcs onto its caller's foes.
    // =====================================================================================================

    // ------------------------------------------------------------------------------ Firefly Swarm --

    /// <summary>A cloud of spirit fireflies drifts onto a foe, swirls round it, and darts into whoever is in it, one sting at a time.</summary>
    internal sealed class FireflyHazard : PactHazard
    {
        private sealed class F
        {
            public Vector2 P, V;
            public float Phase, Rad, Dart, Glow;
            public bool In;
            public Actor Hit;
            public long HitId;
        }

        private static readonly Color Lit = new Color(0.93f, 1f, 0.55f, 1f);
        private static readonly Color Dim = new Color(0.55f, 0.95f, 0.45f, 1f);

        private readonly List<F> _f = new List<F>();
        private readonly Actor _t;
        private readonly long _tid;
        private readonly float _life, _mult;
        private Vector2 _c;
        private float _next;

        public FireflyHazard(Actor a, Move by, Hue hue, Actor target, int n, float life, float mult) : base(a, by, hue, Scale.Light)
        {
            _t = target;
            _tid = target.Sid();
            _life = life;
            _mult = mult;
            _c = target.current_position;
            Vector2 hand = Choreo.BodyAt(a, 0.7f);
            for (int i = 0; i < n; i++)
            {
                Vector2 v = Random.insideUnitCircle * 3f + (target.current_position - a.current_position).normalized * 2f;
                _f.Add(new F { P = hand + Random.insideUnitCircle * 0.2f, V = v, Phase = Random.value * 6.28f, Rad = Random.Range(0.35f, 1.2f) });
            }
            _next = 0.5f;
        }

        public override bool Tick(float dt)
        {
            Age += dt;
            if (!OwnerHere)
            {
                return false;
            }
            bool alive = _t != null && _t.Sid() == _tid && _t.isAlive();
            if (alive)
            {
                _c = Vector2.Lerp(_c, _t.current_position, Mathf.Clamp01(dt * 3f));
            }
            bool leaving = Age >= _life;
            float r = 1.4f * Mathf.Max(1f, K);
            _next -= dt;
            if (!leaving && _next <= 0f)
            {
                _next = Random.Range(0.2f, 0.32f);
                Dart(r);
            }
            bool any = false;
            foreach (F f in _f)
            {
                if (f.Glow < 0f)
                {
                    continue;
                }
                any = true;
                Vector2 goal;
                if (leaving)
                {
                    // they rise away and wink out one by one
                    f.V = Vector2.Lerp(f.V, new Vector2(Mathf.Sin(Age * 3f + f.Phase), 2.2f), Mathf.Clamp01(dt * 3f));
                    f.P += f.V * dt;
                    if (Age - _life > 0.2f + f.Phase * 0.1f)
                    {
                        Wink(f.P);
                        f.Glow = -1f;
                        continue;
                    }
                }
                else if (f.Hit != null)
                {
                    // a dart into its foe
                    bool ok = f.Hit.Sid() == f.HitId && f.Hit.isAlive();
                    goal = ok ? Choreo.BodyAt(f.Hit, 0.55f) : _c;
                    Vector2 d = goal - f.P;
                    f.P += d.normalized * Mathf.Min(d.magnitude, 16f * dt);
                    if (d.sqrMagnitude < 0.04f)
                    {
                        if (ok)
                        {
                            Blow(f.Hit, _mult, Hurt.Flinch, f.P - f.V.normalized, 0.05f);
                            Sting(f.P);
                        }
                        f.Hit = null;
                        f.V = Random.insideUnitCircle * 3f;
                    }
                }
                else
                {
                    // the swirl round the foe: each on its own little orbit, bobbing
                    float ang = f.Phase + Age * (1.6f + f.Rad);
                    goal = _c + new Vector2(Mathf.Cos(ang) * f.Rad, 0.45f + Mathf.Sin(ang) * f.Rad * 0.55f + 0.25f * Mathf.Sin(Age * 4f + f.Phase)) * Mathf.Max(1f, K);
                    f.V = Vector2.Lerp(f.V, (goal - f.P) * 4f, Mathf.Clamp01(dt * 4f));
                    f.P += f.V * dt;
                }
                Draw(f, dt);
            }
            return any;
        }

        /// <summary>One of them darts into a foe in the cloud (the one it swirls round, most often).</summary>
        private void Dart(float r)
        {
            List<Actor> foes = Foes(_c, r);
            if (foes.Count == 0)
            {
                return;
            }
            Actor v = foes[Random.Range(0, foes.Count)];
            F best = null;
            float bestD = float.MaxValue;
            foreach (F f in _f)
            {
                if (f.Glow < 0f || f.Hit != null)
                {
                    continue;
                }
                float d = (f.P - v.current_position).sqrMagnitude;
                if (d < bestD)
                {
                    bestD = d;
                    best = f;
                }
            }
            if (best != null)
            {
                best.Hit = v;
                best.HitId = v.Sid();
            }
        }

        private void Draw(F f, float dt)
        {
            if (!Fx.OnScreen(f.P))
            {
                return;
            }
            // they blink: a slow glow up and down, each on its own beat
            float lit = 0.5f + 0.5f * Mathf.Sin(Age * 5f + f.Phase * 3f);
            Color c = Color.Lerp(Dim, Lit, lit);
            Fx.Spawn(Art.Disk(2, 1f, 0.6f), f.P, Px, 0.04f, FxLayer.Top, 19)?.Color(Fx.WithA(c, 0.12f + 0.3f * lit));
            Fx.Spawn(Art.Pixel, f.P, Px, 0.04f, FxLayer.Top, 20)?.Color(Fx.WithA(Color.Lerp(c, Color.white, lit * 0.6f), 0.6f + 0.4f * lit));
            f.Glow -= dt;
            if (f.Glow <= 0f)
            {
                f.Glow = 0.07f;
                Fx.Spawn(Art.Pixel, f.P, Px, 0.3f, FxLayer.Top, 18)?.Color(Fx.WithA(c, 0.5f), Fx.WithA(Dim, 0f));
            }
        }

        private void Sting(Vector2 at)
        {
            if (!Fx.OnScreen(at))
            {
                return;
            }
            Fx.Glint(at, Px, 0.16f, Lit, 0.7f);
            ChoreoFx.Motes(at, Px, 3, 6f, 0.3f, Color.white, Lit, FxLayer.Top);
        }

        private void Wink(Vector2 at)
        {
            if (Fx.OnScreen(at))
            {
                Fx.Glint(at, Px, 0.14f, Lit, 0.45f);
            }
        }
    }

    // ----------------------------------------------------------------------------- Butterfly Veil --

    /// <summary>
    /// A veil of spirit butterflies round the caller: a blow aimed at it may pass through a body that is,
    /// for an instant, only butterflies (Evade). When the veil's time is up they scatter onto its foes.
    /// </summary>
    internal sealed class VeilHazard : PactHazard
    {
        private static readonly Dictionary<long, VeilHazard> _on = new Dictionary<long, VeilHazard>();

        private sealed class B
        {
            public Vector2 P;
            public float H, Phase, Rad, Speed;
            public Particle S;
            public Actor Goal;
            public long GoalId;
            public bool Done;
        }

        private static readonly Color[] Wings =
        {
            new Color(0.75f, 0.85f, 1f, 0.95f),
            new Color(1f, 0.78f, 0.95f, 0.95f),
            new Color(0.75f, 1f, 0.9f, 0.95f),
            new Color(1f, 0.95f, 0.7f, 0.95f),
        };

        private readonly List<B> _b = new List<B>();
        private readonly float _life, _chance, _mult;
        private readonly int _level;
        private bool _scattered;

        public VeilHazard(Actor a, Move by, Hue hue, int level, int n, float life, float chance) : base(a, by, hue, Scale.Light)
        {
            _level = level;
            _life = life;
            _chance = chance;
            _mult = 0.18f + 0.06f * level;
            for (int i = 0; i < n; i++)
            {
                B b = new B { P = a.current_position, H = 0.4f, Phase = i / (float)n * 6.283f, Rad = Random.Range(0.9f, 1.7f), Speed = Random.Range(1.2f, 2f) * (i % 2 == 0 ? 1f : -1f) };
                b.S = Hold(PactArt.Butterfly, b.P, Px * 0.38f, FxLayer.Top, 23 + i % 4);
                if (b.S != null)
                {
                    b.S.Fps = Random.Range(10f, 14f);
                    b.S.Loop = true;
                    b.S.Color(Wings[i % Wings.Length]);
                }
                _b.Add(b);
            }
            _on[a.Sid()] = this;
            if (Fx.OnScreen(a.current_position))
            {
                ChoreoFx.Motes(Choreo.BodyAt(a, 0.5f), Px, 10, 12f, 0.5f, Color.white, Wings[1], FxLayer.Top);
            }
        }

        [SakugaInit]
        private static void Init()
        {
            Combat.ContactHandlers.Insert(0, Evade);
            Hooks.BeforeOrdinaryHit.Add(EvadeOrdinary);
            Hooks.WorldCleared += () => _on.Clear();
        }

        /// <summary>Is it veiled now?</summary>
        public static bool Active(Actor a)
        {
            return Veiled(a, out _);
        }

        private static bool Veiled(Actor v, out VeilHazard h)
        {
            h = null;
            return v != null && _on.Count > 0 && _on.TryGetValue(v.Sid(), out h) && !h._scattered && h.OwnerHere;
        }

        /// <summary>A technique reaches a veiled summoner: it may pass through the butterflies.</summary>
        private static Contact Evade(Move m, Actor v, bool area)
        {
            if (m == null || !Veiled(v, out VeilHazard h) || m.A == v)
            {
                return Contact.Hit;
            }
            if (Random.value > h._chance * (area ? 0.6f : 1f))
            {
                return Contact.Hit;
            }
            h.Scatter(m.A);
            return Contact.Evaded;
        }

        private static bool EvadeOrdinary(AttackData data, Actor v)
        {
            if (!Veiled(v, out VeilHazard h) || Random.value > h._chance * 0.8f)
            {
                return false;
            }
            Actor atk = data.initiator != null && data.initiator.isActor() ? data.initiator.a : null;
            h.Scatter(atk);
            return true;
        }

        /// <summary>The blow passes through: the body blurs into butterflies for an instant and they whirl back.</summary>
        private void Scatter(Actor from)
        {
            Vector2 body = Choreo.BodyAt(A, 0.5f);
            if (Fx.OnScreen(body))
            {
                if (Moves.TryGet(A, out Move m))
                {
                    Fx.Afterimage(m, 0.25f, Fx.WithA(Wings[1], 0.6f), Fx.WithA(Wings[0], 0f));
                }
                for (int i = 0; i < Fx.Count(6); i++)
                {
                    Particle p = Fx.Spawn(PactArt.Butterfly, body + Random.insideUnitCircle * 0.3f, Px * 0.36f, Random.Range(0.35f, 0.55f), FxLayer.Top, 24);
                    if (p != null)
                    {
                        p.Fps = 14f;
                        p.Loop = true;
                        float ang = Random.value * 6.283f;
                        p.Moving(new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * Random.Range(1.5f, 3f), 0f, 3f);
                        p.Rot = ang * Mathf.Rad2Deg;
                        p.Color(Wings[i % Wings.Length], Fx.WithA(Wings[(i + 1) % Wings.Length], 0f));
                    }
                }
                ChoreoFx.Motes(body, Px, 6, 10f, 0.35f, Color.white, Wings[0], FxLayer.Top);
            }
            Anim.Sound("event:/SFX/UNIQUE/SpawnWhoosh", A.current_tile);
            // the butterflies near the blow whirl round its body
            foreach (B b in _b)
            {
                b.Phase += Random.Range(1f, 2f);
            }
        }

        public override bool Tick(float dt)
        {
            Age += dt;
            if (!OwnerHere)
            {
                Kill();
                return false;
            }
            if (!_scattered && Age >= _life)
            {
                ScatterOnFoes();
            }
            bool any = false;
            Vector2 c = A.current_position;
            foreach (B b in _b)
            {
                if (b.S == null)
                {
                    continue;
                }
                any = true;
                Vector2 prev = b.P + new Vector2(0f, b.H);
                if (b.Goal != null)
                {
                    bool ok = b.Goal.Sid() == b.GoalId && b.Goal.isAlive();
                    Vector2 to = ok ? b.Goal.current_position : b.P;
                    Vector2 d = to - b.P;
                    b.P += d.normalized * Mathf.Min(d.magnitude, 9f * dt);
                    b.H = Mathf.Lerp(b.H, 0.4f * Mathf.Max(1f, K), Mathf.Clamp01(dt * 6f));
                    if (d.sqrMagnitude < 0.06f || !ok)
                    {
                        if (ok)
                        {
                            Blow(b.Goal, _mult, Hurt.Flinch, b.P, 0.1f);
                        }
                        Pop(b);
                        continue;
                    }
                }
                else if (_scattered)
                {
                    // no foe for it: it flutters up and away
                    b.H += dt * 1.8f;
                    b.P += new Vector2(Mathf.Sin(Age * 5f + b.Phase) * dt, dt * 0.6f);
                    float k = Mathf.Clamp01((Age - _life) / 1f);
                    b.S.Color(Fx.WithA(Wings[(int)(b.Phase * 10f) % Wings.Length], 0.95f * (1f - k)));
                    if (k >= 1f)
                    {
                        Drop(ref b.S);
                        continue;
                    }
                }
                else
                {
                    // round the caller, each on its own tilted loop, drifting up and down
                    float ang = b.Phase + Age * b.Speed;
                    float r = b.Rad * Mathf.Max(1f, K);
                    Vector2 goal = c + new Vector2(Mathf.Cos(ang) * r, Mathf.Sin(ang) * r * 0.45f);
                    b.P = Vector2.Lerp(b.P, goal, Mathf.Clamp01(dt * 6f));
                    b.H = Mathf.Lerp(b.H, (0.5f + 0.7f * (0.5f + 0.5f * Mathf.Sin(Age * 1.7f + b.Phase * 2f))) * Mathf.Max(1f, K) * A.actor_scale * 8f, Mathf.Clamp01(dt * 3f));
                }
                Vector2 now = b.P + new Vector2(0f, b.H);
                Vector2 vel = now - prev;
                b.S.Pos = now;
                if (vel.sqrMagnitude > 1e-6f)
                {
                    b.S.Rot = Mathf.LerpAngle(b.S.Rot, Deg(vel) - 90f, Mathf.Clamp01(dt * 10f));
                }
                if (Fx.OnScreen(now) && Random.value < dt * 6f)
                {
                    Fx.Spawn(Art.Pixel, now, Px, 0.35f, FxLayer.Top, 21)?.Moving(new Vector2(0f, -0.3f)).Color(Color.white, Fx.WithA(Wings[(int)(b.Phase * 10f) % Wings.Length], 0f));
                }
            }
            if (!any)
            {
                _on.Remove(A.Sid());
            }
            return any;
        }

        /// <summary>The veil's time is up: the butterflies scatter, each onto a foe near (a small blow), the rest away.</summary>
        private void ScatterOnFoes()
        {
            _scattered = true;
            _on.Remove(A.Sid());
            List<Actor> foes = new List<Actor>(Foes(A.current_position, 5f));
            int i = 0;
            foreach (B b in _b)
            {
                if (foes.Count == 0 || _level < 2 && i % 2 == 1)
                {
                    i++;
                    continue;
                }
                Actor v = foes[i % foes.Count];
                b.Goal = v;
                b.GoalId = v.Sid();
                i++;
            }
        }

        private void Pop(B b)
        {
            Vector2 at = b.P + new Vector2(0f, b.H);
            if (Fx.OnScreen(at))
            {
                Fx.Glint(at, Px, 0.18f, Color.white, 0.7f);
                ChoreoFx.Motes(at, Px, 4, 7f, 0.35f, Color.white, Wings[(int)(b.Phase * 10f) % Wings.Length], FxLayer.Top);
            }
            Drop(ref b.S);
        }

        public override void Kill()
        {
            foreach (B b in _b)
            {
                Drop(ref b.S);
            }
            if (A != null && _on.TryGetValue(A.Sid(), out VeilHazard h) && h == this)
            {
                _on.Remove(A.Sid());
            }
        }
    }

    // ------------------------------------------------------------------------------- Raven Murder --

    /// <summary>A murder of shadow ravens bursts from the caller in a fan and tears through every foe in its way, then wheels off in a storm of feathers.</summary>
    internal sealed class RavenHazard : PactHazard
    {
        private sealed class R
        {
            public Vector2 P, Dir;
            public float H, Delay, Dist, Weave, Ang;
            public Particle S;
            public bool Turned;
            public readonly HashSet<long> Hit = new HashSet<long>();
        }

        private static readonly Color Ink = new Color(0.36f, 0.3f, 0.52f, 0.95f);
        private static readonly Color Sheen = new Color(0.7f, 0.55f, 1f, 1f);

        private readonly List<R> _r = new List<R>();
        private readonly float _range, _mult;

        public RavenHazard(Actor a, Move by, Hue hue, Vector2 dir, int n, float range, float mult) : base(a, by, hue, Scale.Light)
        {
            _range = range * Mathf.Max(1f, K);
            _mult = mult;
            Vector2 from = a.current_position;
            float baseAng = Mathf.Atan2(dir.y, dir.x);
            for (int i = 0; i < n; i++)
            {
                float off = Mathf.Lerp(-0.45f, 0.45f, n == 1 ? 0.5f : i / (float)(n - 1)) + Random.Range(-0.08f, 0.08f);
                Vector2 d = new Vector2(Mathf.Cos(baseAng + off), Mathf.Sin(baseAng + off));
                R r = new R { P = from + Random.insideUnitCircle * 0.3f, Dir = d, H = Random.Range(0.4f, 0.9f), Delay = Random.Range(0f, 0.25f), Weave = Random.value * 6.28f };
                r.S = Hold(PactArt.Raven, r.P, Px * 0.45f, FxLayer.Top, 25 + i % 5);
                if (r.S != null)
                {
                    r.S.Fps = 14f;
                    r.S.Loop = true;
                    r.S.Color(Fx.WithA(Ink, 0f));
                }
                _r.Add(r);
            }
            Vector2 body = Choreo.BodyAt(a, 0.6f);
            if (Fx.OnScreen(body))
            {
                ChoreoFx.Smoke(body, Px, 10, 6f, new Color(0.2f, 0.15f, 0.3f, 1f), 0.6f);
                Fx.Glint(body, Px, 0.25f, Sheen, 1.2f);
            }
            Anim.Sound("event:/SFX/UNIQUE/SpawnWhoosh", a.current_tile);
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
            foreach (R r in _r)
            {
                if (r.S == null)
                {
                    continue;
                }
                any = true;
                if (r.Delay > 0f)
                {
                    r.Delay -= dt;
                    r.S.Pos = r.P + new Vector2(0f, r.H);
                    continue;
                }
                Vector2 prev = r.P + new Vector2(0f, r.H);
                float speed = 11f * Mathf.Max(1f, Mathf.Sqrt(K));
                if (!r.Turned)
                {
                    Vector2 side = new Vector2(-r.Dir.y, r.Dir.x);
                    r.P += (r.Dir + side * Mathf.Sin(Age * 9f + r.Weave) * 0.25f) * speed * dt;
                    r.Dist += speed * dt;
                    r.H = Mathf.Lerp(r.H, 0.55f + 0.2f * Mathf.Sin(Age * 6f + r.Weave), Mathf.Clamp01(dt * 5f));
                    r.S.Color(Fx.WithA(Ink, Mathf.Clamp01(r.Dist / 0.8f) * 0.95f));
                    Tear(r);
                    if (r.Dist >= _range)
                    {
                        r.Turned = true;
                        r.Dist = 0f;
                    }
                }
                else
                {
                    // wheeling up and off, coming apart into feathers
                    r.Dir = Choreo.Rotate(r.Dir, (r.Weave > 3.14f ? 1f : -1f) * 260f * dt);
                    r.P += r.Dir * speed * 0.7f * dt;
                    r.H += dt * 2.5f;
                    r.Dist += dt;
                    float k = Mathf.Clamp01(r.Dist / 0.55f);
                    r.S.Color(Fx.WithA(Ink, 0.95f * (1f - k)));
                    if (Fx.OnScreen(r.P) && Random.value < 0.5f)
                    {
                        Feather(r.P + new Vector2(0f, r.H));
                    }
                    if (k >= 1f)
                    {
                        Drop(ref r.S);
                        continue;
                    }
                }
                Vector2 now = r.P + new Vector2(0f, r.H);
                Vector2 vel = now - prev;
                if (vel.sqrMagnitude > 1e-6f)
                {
                    r.Ang = Mathf.LerpAngle(r.Ang, Deg(vel), Mathf.Clamp01(dt * 16f));
                }
                r.S.Pos = now;
                Aim(r.S, r.Ang);
                if (Fx.OnScreen(now) && !r.Turned && Random.value < dt * 10f)
                {
                    Fx.Spawn(Art.Pixel, now - vel.normalized * 0.3f, Px, 0.25f, FxLayer.Top, 22)?.Color(Fx.WithA(Sheen, 0.7f), Fx.WithA(Ink, 0f));
                }
                Shadow(r.P, Px, r.H, 2f);
            }
            return any;
        }

        /// <summary>A raven tears through the foes it passes over (each once).</summary>
        private void Tear(R r)
        {
            foreach (Actor u in Foes(r.P, 0.55f * Mathf.Max(1f, K)))
            {
                long id = u.Sid();
                if (r.Hit.Contains(id))
                {
                    continue;
                }
                r.Hit.Add(id);
                Blow(u, _mult, Hurt.SnapBack, r.P - r.Dir, 0.25f);
                Vector2 at = Choreo.BodyAt(u, 0.55f);
                if (Fx.OnScreen(at))
                {
                    Vector2 side = new Vector2(-r.Dir.y, r.Dir.x);
                    Kit.Line(at - side * 2.2f * Px + r.Dir * Px, at + side * 2.2f * Px - r.Dir * Px, Px, 0.12f, 1, FxLayer.Top, 21, Color.white, Fx.WithA(Sheen, 0.8f), Fx.WithA(Ink, 0f));
                    for (int i = 0; i < 2; i++)
                    {
                        Feather(at);
                    }
                }
                Anim.Sound("event:/SFX/HIT/HitGeneric", u.current_tile);
            }
        }

        private void Feather(Vector2 at)
        {
            Particle f = Fx.Spawn(Art.Pixel, at + Random.insideUnitCircle * 0.2f, Px, Random.Range(0.5f, 0.9f), FxLayer.Top, 20);
            if (f != null)
            {
                f.Moving(new Vector2(Random.Range(-0.8f, 0.8f), Random.Range(-0.6f, 0.4f)), 0f, 1.5f);
                f.SX = 2f;
                f.Rot = Random.Range(0f, 180f);
                f.Spin = Random.Range(-200f, 200f);
                f.Color(Fx.WithA(Ink, 0.9f), Fx.WithA(Sheen, 0.5f), Fx.WithA(Ink, 0f));
            }
        }

        public override void Kill()
        {
            foreach (R r in _r)
            {
                Drop(ref r.S);
            }
        }
    }

    // ---------------------------------------------------------------------------------- Koi Tide --

    /// <summary>
    /// A tide of spirit koi pours out of a pact circle at the caller's feet: one after another they leap
    /// in high arcs over the battle and dive onto its foes in a splash of spirit water; at III the last
    /// one is a great koi whose dive throws up a ring of water round its foe.
    /// </summary>
    internal sealed class KoiHazard : PactHazard
    {
        private sealed class K2
        {
            public Vector2 From, To;
            public float T, Dur, Peak, Delay, Size;
            public Particle S;
            public bool Great, Done;
            public float Drip;
        }

        private static readonly Color Water = new Color(0.55f, 0.85f, 1f, 1f);
        private static readonly Color Foam = new Color(0.9f, 0.98f, 1f, 1f);

        private readonly List<K2> _k = new List<K2>();
        private readonly float _mult;
        private readonly int _level;

        public KoiHazard(Actor a, Move by, Hue hue, int level, List<Vector2> spots, float mult) : base(a, by, hue, Scale.Heavy)
        {
            _level = level;
            _mult = mult;
            Vector2 from = a.current_position + new Vector2(a.flip ? -0.6f : 0.6f, 0f);
            SummonCast.Gate(from, Px, Mathf.Max(1f, K) * 1.4f, Hue);
            for (int i = 0; i < spots.Count; i++)
            {
                bool great = level >= 3 && i == spots.Count - 1;
                float d = (spots[i] - from).magnitude;
                K2 k = new K2
                {
                    From = from + Random.insideUnitCircle * 0.3f,
                    To = spots[i],
                    Dur = Mathf.Clamp(0.45f + d * 0.05f, 0.5f, 0.95f) * (great ? 1.3f : 1f),
                    Peak = (1.6f + d * 0.25f) * Mathf.Max(1f, K) * (great ? 1.5f : 1f),
                    Delay = i * 0.11f + (great ? 0.35f : 0f),
                    Size = great ? 2.2f : Random.Range(0.85f, 1.1f),
                    Great = great,
                };
                _k.Add(k);
            }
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
            foreach (K2 k in _k)
            {
                if (k.Done)
                {
                    continue;
                }
                any = true;
                if (k.Delay > 0f)
                {
                    k.Delay -= dt;
                    if (k.Delay <= 0f)
                    {
                        k.S = Hold(PactArt.Koi, k.From, Px * 0.8f * k.Size, FxLayer.Top, 26);
                        if (k.S != null)
                        {
                            k.S.Fps = 12f;
                            k.S.Loop = true;
                        }
                        Leap(k.From, k.Size);
                    }
                    continue;
                }
                k.T += dt;
                float t = Mathf.Clamp01(k.T / k.Dur);
                Vector2 g = Vector2.Lerp(k.From, k.To, t);
                float h = 4f * k.Peak * t * (1f - t);
                Vector2 now = g + new Vector2(0f, h);
                // its heading: the arc's slope (up out of the water, down into it)
                Vector2 dg = (k.To - k.From) / k.Dur;
                float vh = 4f * k.Peak * (1f - 2f * t) / k.Dur;
                if (k.S != null)
                {
                    k.S.Pos = now;
                    Aim(k.S, Deg(new Vector2(dg.x, dg.y + vh)));
                    k.S.Color(Color.white);
                }
                k.Drip -= dt;
                if (k.Drip <= 0f && Fx.OnScreen(now))
                {
                    k.Drip = 0.03f;
                    Particle d = Fx.Spawn(Art.Pixel, now + Random.insideUnitCircle * 0.15f, Px, 0.45f, FxLayer.Top, 24);
                    d?.Moving(new Vector2(0f, -0.5f), 0f, 0f, 2f).Color(Foam, Fx.WithA(Water, 0.7f), Fx.WithA(Water, 0f));
                    if (k.Great)
                    {
                        Fx.Spawn(Art.Disk(3, 1f, 0.3f), now, Px, 0.2f, FxLayer.Top, 23)?.Color(Fx.WithA(Water, 0.5f), Fx.WithA(Water, 0f));
                    }
                }
                Shadow(g, Px, h, 2f * k.Size);
                if (t >= 1f)
                {
                    Dive(k);
                    k.Done = true;
                    Drop(ref k.S);
                }
            }
            return any;
        }

        /// <summary>It bursts up out of the circle in a spray.</summary>
        private void Leap(Vector2 at, float size)
        {
            if (!Fx.OnScreen(at))
            {
                return;
            }
            for (int i = 0; i < Fx.Count(Mathf.RoundToInt(5 * size)); i++)
            {
                Particle d = Fx.Spawn(Art.Pixel, at, Px, Random.Range(0.35f, 0.6f), FxLayer.Top, 22);
                d?.Moving(new Vector2(Random.Range(-1.2f, 1.2f), Random.Range(1f, 2.5f)), 0f, 0f, 6f).Color(Foam, Fx.WithA(Water, 0f));
            }
        }

        private void Dive(K2 k)
        {
            Vector2 at = k.To;
            float r = (k.Great ? 2.2f : 0.8f) * Mathf.Max(1f, K);
            if (Fx.OnScreen(at))
            {
                Fx.Ring(at, Px, k.Great ? 0.6f : 0.4f, 2f, r / Px, k.Great ? 3 : 2, 1, FxLayer.Ground, 6, Art.Ground, 2f, Fx.WithA(Foam, 0.95f), Fx.WithA(Water, 0.7f), Fx.WithA(Water, 0f));
                int n = Fx.Count(k.Great ? 26 : 9);
                for (int i = 0; i < n; i++)
                {
                    float ang = Random.value * Mathf.PI * 2f;
                    Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang) * Art.Ground);
                    Particle p = Fx.Spawn(Art.Pixel, at + dir * 0.1f, Px, Random.Range(0.4f, 0.75f), FxLayer.Top, 22);
                    p?.Moving(dir * Random.Range(1f, k.Great ? 4f : 2f), 0f, 0f, 6f).Sized(1.5f, 1f).Color(Foam, Fx.WithA(Water, 0.8f), Fx.WithA(Water, 0f));
                    Particle up = Fx.Spawn(Art.Pixel, at + dir * 0.2f, Px, Random.Range(0.4f, 0.7f), FxLayer.Top, 22);
                    up?.Moving(new Vector2(dir.x * 0.5f, Random.Range(1.5f, k.Great ? 5f : 3f)), 0f, 0f, 7f).Color(Foam, Fx.WithA(Water, 0f));
                }
                Fx.Glint(at + new Vector2(0f, 0.3f), Px, 0.2f, Foam, k.Great ? 1.6f : 0.8f);
                if (k.Great)
                {
                    DuelFx.Starburst(at + new Vector2(0f, 0.4f), Px, 1.2f, Color.white, Water, new Color(1f, 0.55f, 0.3f, 1f), 0.14f);
                    Kit.Crater(at, Px * 1.1f, Combat.TileAt(at), false, 3f, false, Water);
                }
            }
            Anim.Sound(k.Great ? "event:/SFX/EXPLOSIONS/ExplosionSmall" : "event:/SFX/HIT/HitGeneric", Combat.TileAt(at));
            foreach (Actor u in new List<Actor>(Foes(at, r)))
            {
                float near = 1f - 0.4f * Mathf.Clamp01((u.current_position - at).magnitude / r);
                Blow(u, _mult * (k.Great ? 2.4f : 1f) * near, k.Great ? Hurt.Launch : Hurt.Reel, at, k.Great ? 1.4f : 0.5f, k.Great ? 1f : -1f);
            }
        }

        public override void Kill()
        {
            foreach (K2 k in _k)
            {
                Drop(ref k.S);
                k.Done = true;
            }
        }
    }
}
