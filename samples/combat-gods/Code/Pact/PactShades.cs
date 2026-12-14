using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Sakuga
{
    /// <summary>How a passing spirit (a shade) makes its one strike.</summary>
    internal enum ShadeStyle
    {
        /// <summary>Out of a pact circle beside the foe: a crouch, a leap, the bite.</summary>
        Pounce,
        /// <summary>A pounce, then three raking claws, the last one throwing the foe.</summary>
        Rake,
        /// <summary>From behind its caller's line of sight: a charge straight through the foe and on, trampling all in its path.</summary>
        Charge,
        /// <summary>Up out of the ground under the foe: it strikes upward and throws it into the air.</summary>
        Rise,
        /// <summary>Up out of the ground under the foe, and it holds it fast, pinching, for a while.</summary>
        Clamp,
        /// <summary>Out of a puff of summoning smoke high over the foe: it falls on it and the ground breaks round it.</summary>
        Drop,
        /// <summary>A towering spirit rising behind its caller, then a blow that shakes the ground round the foe.</summary>
        Slam,
    }

    /// <summary>A passing spirit's body while its ShadeHazard poses it (it does nothing of its own).</summary>
    internal sealed class SpiritPuppet : Move
    {
        public SpiritPuppet(Actor a, float size) : base(a)
        {
            Pose.SX = Pose.SY = size * 0.25f;
            Pose.FaceRight = a.flip;
        }

        public override bool Interruptible => true;
        public override bool SuperArmor => true;

        public override void Tick(float dt)
        {
            if (!Spirits.TryGet(A, out Spirit s) || !s.Valid)
            {
                Finished = true;
            }
        }
    }

    /// <summary>
    /// SHADES: spirits that come into the world for one strike and go. Each is a real creature in spirit
    /// form (a fox, a viper, a ram, a crab, a tiger, a crocodile, a spider, a unicorn, a colossus of its
    /// caller's own kind), steered here through its style (ShadeStyle): it rises out of a pact circle or
    /// the ground or drops from the sky, makes its strike (the caller's own technique blow, so it scales
    /// with its tier like everything else), and fades in a burst of its light. Several go one after
    /// another, each at its own foe.
    /// </summary>
    internal sealed class ShadeHazard : PactHazard
    {
        public sealed class Spec
        {
            /// <summary>The creature it takes the shape of (null: its caller's own kind).</summary>
            public string Asset;
            public float Size = 1.5f;
            public SpiritLook Look;
            public ShadeStyle Style;
            /// <summary>Its strike (Rake: the three rakes together, Clamp: the bite and the pinches together).</summary>
            public float Mult = 1f;
            public Hurt Hurt = Hurt.Reel;
            public float Push = 0.6f;
            /// <summary>Clamp: how long it holds the foe.</summary>
            public float Hold = 1.2f;
            /// <summary>Clamp: how it lets go (None: it just sinks away; Launch: a death roll that throws the foe).</summary>
            public Hurt Finish = Hurt.None;
            /// <summary>Slam: the reach of the blow round its foe (tiles; Charge: how far past the foe it runs).</summary>
            public float Radius = 2f;
            /// <summary>Seconds between one shade and the next.</summary>
            public float Gap = 0.14f;
            /// <summary>Charge: where it comes out of (null: behind its caller's line to the foe).</summary>
            public Vector2? From;
            public string NameKey = "sakuga_spirit_shade";
        }

        private sealed class Shade
        {
            public Spirit S;
            public SpiritPuppet M;
            public Actor T;
            public long TId;
            public Vector2 Spot, From, To, Dir, Last;
            public float Delay, Pt, Ghost;
            public int Ph;
            public int Rakes;
            public bool Spawned, Over, Puffed;
            public readonly HashSet<long> Hit = new HashSet<long>();
        }

        private readonly Spec _spec;
        private readonly List<Shade> _shades = new List<Shade>();
        private readonly float _k;

        public ShadeHazard(Actor a, Move by, Hue hue, Scale scale, Spec spec, List<Actor> targets, Vector2 point) : base(a, by, hue, scale)
        {
            _spec = spec;
            _k = Mathf.Max(1f, K);
            if (targets == null || targets.Count == 0)
            {
                _shades.Add(new Shade { Last = point });
            }
            else
            {
                for (int i = 0; i < targets.Count; i++)
                {
                    Actor t = targets[i];
                    _shades.Add(new Shade { T = t, TId = t.Sid(), Last = t.current_position, Delay = i * spec.Gap });
                }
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
            foreach (Shade sh in _shades)
            {
                if (sh.Over)
                {
                    continue;
                }
                any = true;
                if (sh.Delay > 0f)
                {
                    sh.Delay -= dt;
                    continue;
                }
                if (!sh.Spawned)
                {
                    sh.Spawned = true;
                    if (!Spawn(sh))
                    {
                        sh.Over = true;
                        continue;
                    }
                }
                if (sh.S == null || !sh.S.Valid || sh.S.Leaving || sh.M == null || sh.M.Finished)
                {
                    sh.Over = true;
                    continue;
                }
                if (sh.T != null && sh.T.Sid() == sh.TId && sh.T.isAlive())
                {
                    sh.Last = sh.T.current_position;
                }
                sh.Pt += dt;
                Step(sh, dt);
            }
            return any;
        }

        private bool Alive(Shade sh)
        {
            return sh.T != null && sh.T.Sid() == sh.TId && sh.T.isAlive();
        }

        // ------------------------------------------------------------------------------ the spawn --

        private bool Spawn(Shade sh)
        {
            Vector2 foe = sh.Last;
            Vector2 toward = foe - A.current_position;
            sh.Dir = toward.sqrMagnitude > 0.01f ? toward.normalized : (A.flip ? Vector2.left : Vector2.right);
            Vector2 perp = new Vector2(-sh.Dir.y, sh.Dir.x);
            switch (_spec.Style)
            {
                case ShadeStyle.Charge:
                    sh.Spot = _spec.From ?? Combat.Clamp(foe - sh.Dir * 3f * _k);
                    if (_spec.From.HasValue)
                    {
                        Vector2 run = foe - sh.Spot;
                        sh.Dir = run.sqrMagnitude > 0.01f ? run.normalized : sh.Dir;
                    }
                    sh.To = Combat.Clamp(foe + sh.Dir * _spec.Radius * _k);
                    break;
                case ShadeStyle.Rise:
                case ShadeStyle.Clamp:
                case ShadeStyle.Drop:
                    sh.Spot = Combat.Clamp(foe - sh.Dir * 0.15f);
                    break;
                case ShadeStyle.Slam:
                    sh.Spot = Combat.Clamp(A.current_position - sh.Dir * 1.4f * _k);
                    break;
                default:
                    // beside the foe, on its caller's side, a little to one side
                    sh.Spot = Combat.Clamp(foe - sh.Dir * 1.6f * _k + perp * Random.Range(-0.9f, 0.9f) * _k);
                    break;
            }
            Actor u = Pact.SpawnShape(A, _spec.Asset, sh.Spot, _spec.NameKey);
            if (u == null)
            {
                return false;
            }
            sh.S = Spirits.Bind(u, A, _spec.Look ?? Pact.Wolf.Look, 6f, 80f);
            sh.S.Tag = this;
            sh.M = new SpiritPuppet(u, _spec.Size);
            if (!Moves.Start(sh.M))
            {
                Spirits.Release(sh.S, 0.1f);
                return false;
            }
            sh.M.Pose.Ground = sh.Spot;
            sh.M.Pose.FaceRight = foe.x >= sh.Spot.x;
            Vector2 gate = sh.Spot;
            if (Fx.OnScreen(gate))
            {
                if (_spec.Style == ShadeStyle.Rise || _spec.Style == ShadeStyle.Clamp)
                {
                    Kit.DustRing(gate, Px, Combat.TileAt(gate), 6, 22f, 0.4f, Mathf.Sqrt(_spec.Size));
                    DuelFx.GroundRing(gate, Px, 1f, 7f * Mathf.Sqrt(_spec.Size), 0.35f, 2, 1, Color.white, Fx.WithA(sh.S != null ? sh.S.Look.Edge : Hue.Main, 0.8f), Fx.WithA(Hue.Edge, 0f));
                }
                else if (_spec.Style != ShadeStyle.Drop)
                {
                    SummonCast.Gate(gate, Px, K * Mathf.Sqrt(_spec.Size), Hue);
                }
            }
            return true;
        }

        // ------------------------------------------------------------------------------ the styles --

        private void Step(Shade sh, float dt)
        {
            switch (_spec.Style)
            {
                case ShadeStyle.Pounce:
                case ShadeStyle.Rake:
                    PounceStep(sh, dt);
                    break;
                case ShadeStyle.Charge:
                    ChargeStep(sh, dt);
                    break;
                case ShadeStyle.Rise:
                case ShadeStyle.Clamp:
                    RiseStep(sh, dt);
                    break;
                case ShadeStyle.Drop:
                    DropStep(sh, dt);
                    break;
                case ShadeStyle.Slam:
                    SlamStep(sh, dt);
                    break;
            }
        }

        private float Size => _spec.Size;

        private float Hover(Shade sh)
        {
            return (2f + Mathf.Sin(Age * 3f + sh.Spot.x)) * sh.S.A.actor_scale * Size * 0.4f;
        }

        private void Next(Shade sh, int ph)
        {
            sh.Ph = ph;
            sh.Pt = 0f;
        }

        /// <summary>It comes into the world: it swells out of nothing to its size.</summary>
        private bool Appear(Shade sh, float dur)
        {
            float k = Mathf.Clamp01(sh.Pt / dur);
            float e = 1f + 0.12f * Mathf.Sin(Mathf.PI * Mathf.Min(1f, k * 1.3f));
            sh.M.Pose.SX = Size * Mathf.Lerp(0.25f, 1f, Anim.OutQuad(k)) * (k < 1f ? e : 1f);
            sh.M.Pose.SY = Size * Mathf.Lerp(0.25f, 1f, Anim.OutQuad(k));
            sh.M.Pose.Height = Hover(sh);
            sh.M.Pose.FaceRight = sh.Last.x >= sh.M.Pose.Ground.x;
            if (k >= 1f && Fx.OnScreen(sh.M.Pose.Ground))
            {
                Fx.Glint(sh.M.HeadPos(), Px, 0.25f, Color.white, 0.9f + 0.1f * Size);
            }
            return k >= 1f;
        }

        private void Ghost(Shade sh, float dt, float every = 0.04f)
        {
            sh.Ghost -= dt;
            if (sh.Ghost <= 0f && Fx.OnScreen(sh.M.Pose.Ground))
            {
                sh.Ghost = every;
                Fx.Afterimage(sh.M, 0.2f, Fx.WithA(sh.S.Look.Edge, 0.55f), Fx.WithA(sh.S.Look.Mote2, 0f));
            }
        }

        private void Fade(Shade sh, float fade = 0.35f)
        {
            if (sh.S != null && !sh.S.Leaving)
            {
                Spirits.Burst(sh.S, 0.6f);
                Spirits.Release(sh.S, fade);
            }
            sh.Over = true;
        }

        /// <summary>Its claws (or fangs) across the foe: the blow's look.</summary>
        private void Rake(Shade sh, Vector2 at, Vector2 dir, float size)
        {
            if (!Fx.OnScreen(at))
            {
                return;
            }
            Vector2 dn = dir.sqrMagnitude > 1e-4f ? dir.normalized : Vector2.right;
            Fx.HitSpark(at, Px, 2, dn, 4);
            DuelFx.Starburst(at, Px, 0.4f * Mathf.Sqrt(Size) * size, Color.white, sh.S.Look.Edge, sh.S.Look.Mote2, 0.09f);
            Vector2 side = new Vector2(-dn.y, dn.x);
            float m = 2.6f * Px * Mathf.Sqrt(Size) * size;
            for (int i = -1; i <= 1; i++)
            {
                Vector2 o = dn * i * 1.4f * Px;
                Kit.Line(at + o - side * m, at + o + side * m, Px, 0.15f, 1, FxLayer.Top, 19, Color.white, Fx.WithA(sh.S.Look.Edge, 0.85f), Fx.WithA(sh.S.Look.Mote2, 0f));
            }
        }

        private bool Land(Shade sh, float mult, Hurt hurt, float push, float lift = -1f)
        {
            if (!Alive(sh))
            {
                return false;
            }
            bool ok = Blow(sh.T, mult, hurt, sh.M.Pose.Ground, push, lift);
            Anim.Sound(Size > 1.8f ? "event:/SFX/OTHER/Punch" : "event:/SFX/HIT/HitGeneric", sh.T.current_tile);
            return ok;
        }

        private void PounceStep(Shade sh, float dt)
        {
            switch (sh.Ph)
            {
                case 0:
                    if (Appear(sh, 0.16f))
                    {
                        Next(sh, 1);
                    }
                    break;
                case 1:
                    {
                        // gathering itself, low, leaning back
                        float k = Mathf.Clamp01(sh.Pt / 0.12f);
                        sh.M.Pose.SY = Size * (1f - 0.14f * k);
                        sh.M.Pose.SX = Size * (1f + 0.08f * k);
                        sh.M.Pose.Rot = -8f * k;
                        sh.M.Pose.Height = Hover(sh) * (1f - k);
                        sh.M.Pose.FaceRight = sh.Last.x >= sh.M.Pose.Ground.x;
                        if (k >= 1f)
                        {
                            sh.From = sh.M.Pose.Ground;
                            Next(sh, 2);
                        }
                        break;
                    }
                case 2:
                    {
                        // the leap, an arc onto the foe
                        float k = Mathf.Clamp01(sh.Pt / 0.2f);
                        Vector2 d = sh.Last - sh.From;
                        float reach = (0.35f + 0.2f * Size) * _k;
                        Vector2 to = d.sqrMagnitude > reach * reach ? sh.Last - d.normalized * reach : sh.From;
                        sh.M.Pose.Ground = Vector2.Lerp(sh.From, to, Anim.OutQuad(k));
                        sh.M.Pose.Height = Hover(sh) + Mathf.Sin(Mathf.PI * k) * 0.55f * Mathf.Sqrt(Size) * _k;
                        sh.M.Pose.Rot = Mathf.Lerp(22f, -12f, k);
                        sh.M.Pose.SX = Size * 1.12f;
                        sh.M.Pose.SY = Size * 0.92f;
                        Ghost(sh, dt, 0.03f);
                        if (k >= 1f)
                        {
                            Vector2 at = Alive(sh) ? Choreo.BodyAt(sh.T, 0.5f) : sh.Last;
                            if (_spec.Style == ShadeStyle.Rake)
                            {
                                sh.Rakes = 0;
                                Next(sh, 4);
                            }
                            else
                            {
                                Rake(sh, at, sh.Last - sh.From, 1f);
                                Land(sh, _spec.Mult, _spec.Hurt, _spec.Push);
                                sh.To = sh.M.Pose.Ground - d.normalized * 0.5f;
                                Next(sh, 3);
                            }
                        }
                        break;
                    }
                case 3:
                    {
                        // a spring back, then it is gone
                        float k = Mathf.Clamp01(sh.Pt / 0.18f);
                        Vector2 from = sh.To + (sh.M.Pose.Ground - sh.To);
                        sh.M.Pose.Ground = Vector2.Lerp(sh.M.Pose.Ground, sh.To, Mathf.Clamp01(dt * 10f));
                        sh.M.Pose.Rot = Mathf.Lerp(-12f, 0f, k);
                        sh.M.Pose.SX = sh.M.Pose.SY = Size;
                        sh.M.Pose.Height = Hover(sh);
                        if (k >= 1f)
                        {
                            Fade(sh);
                        }
                        break;
                    }
                case 4:
                    {
                        // three rakes, quick, the last one throws the foe
                        float beat = 0.09f;
                        while (sh.Rakes < 3 && sh.Pt >= sh.Rakes * beat)
                        {
                            sh.Rakes++;
                            bool last = sh.Rakes == 3;
                            Vector2 at = Alive(sh) ? Choreo.BodyAt(sh.T, 0.5f) : sh.Last;
                            Vector2 swipe = new Vector2(sh.M.Pose.FaceRight ? 1f : -1f, sh.Rakes == 2 ? 0.6f : -0.6f);
                            Rake(sh, at, swipe, last ? 1.4f : 1f);
                            Land(sh, _spec.Mult / 3f, last ? _spec.Hurt : Hurt.Flinch, last ? _spec.Push : 0.1f);
                        }
                        float w = Mathf.Sin(sh.Pt * 40f);
                        sh.M.Pose.Rot = 10f * w;
                        sh.M.Pose.SX = Size * (1.08f + 0.05f * w);
                        sh.M.Pose.SY = Size * (0.94f - 0.04f * w);
                        if (sh.Pt >= beat * 3f + 0.12f)
                        {
                            sh.To = sh.M.Pose.Ground - sh.Dir * 0.6f;
                            Next(sh, 3);
                        }
                        break;
                    }
            }
        }

        private void ChargeStep(Shade sh, float dt)
        {
            switch (sh.Ph)
            {
                case 0:
                    if (Appear(sh, 0.16f))
                    {
                        Next(sh, 1);
                    }
                    break;
                case 1:
                    {
                        // rearing, a stamp of the forefeet that throws up dust
                        float k = Mathf.Clamp01(sh.Pt / 0.2f);
                        sh.M.Pose.Rot = -16f * Mathf.Sin(Mathf.PI * k);
                        sh.M.Pose.Height = Hover(sh) + 0.25f * _k * Mathf.Sin(Mathf.PI * k);
                        sh.M.Pose.FaceRight = sh.To.x >= sh.Spot.x;
                        if (k >= 1f)
                        {
                            if (Fx.OnScreen(sh.Spot))
                            {
                                DuelFx.Puff(sh.Spot, Px, Combat.TileAt(sh.Spot), 3, 16f);
                            }
                            Anim.Sound("event:/SFX/UNIQUE/SpawnWhoosh", Combat.TileAt(sh.Spot));
                            sh.From = sh.M.Pose.Ground;
                            Next(sh, 2);
                        }
                        break;
                    }
                case 2:
                    {
                        float dur = Mathf.Clamp((sh.To - sh.From).magnitude / (14f * _k), 0.25f, 0.6f);
                        float k = Mathf.Clamp01(sh.Pt / dur);
                        Vector2 prev = sh.M.Pose.Ground;
                        sh.M.Pose.Ground = Vector2.Lerp(sh.From, sh.To, Anim.InOutSine(k));
                        float gallop = Mathf.Abs(Mathf.Sin(sh.Pt * 16f));
                        sh.M.Pose.Height = Hover(sh) * 0.5f + gallop * 0.12f * _k * Mathf.Sqrt(Size);
                        sh.M.Pose.Rot = 12f - 8f * gallop;
                        sh.M.Pose.SX = Size * 1.1f;
                        sh.M.Pose.SY = Size * 0.93f;
                        Ghost(sh, dt, 0.03f);
                        if (Fx.OnScreen(sh.M.Pose.Ground) && (sh.M.Pose.Ground - prev).sqrMagnitude > 1e-5f)
                        {
                            DuelFx.SkidDust(sh.M.Pose.Ground, sh.M.Pose.Ground - prev, Px, Combat.TileAt(sh.M.Pose.Ground), 0.8f * Mathf.Sqrt(Size));
                        }
                        Trample(sh);
                        if (k >= 1f)
                        {
                            Fade(sh, 0.4f);
                        }
                        break;
                    }
            }
        }

        /// <summary>The charge runs over every foe in its path once: a blow, and it is thrown aside.</summary>
        private void Trample(Shade sh)
        {
            Vector2 p = sh.M.Pose.Ground;
            float r = (0.55f + 0.25f * Size) * _k;
            foreach (Actor u in Foes(p, r))
            {
                if (sh.Hit.Contains(u.Sid()))
                {
                    continue;
                }
                sh.Hit.Add(u.Sid());
                if (!Blow(u, _spec.Mult, Hurt.None, p, 0f))
                {
                    continue;
                }
                if (u.isAlive() && !Moves.Locked(u) && !Duels.InDuel(u))
                {
                    Vector2 side = u.current_position - p;
                    Vector2 throwDir = (sh.Dir + (side.sqrMagnitude > 1e-4f ? side.normalized : Vector2.up) * 0.8f).normalized;
                    Combat.LaunchDir(u, throwDir, 2f * Mathf.Sqrt(Size), 0.7f, 540f);
                }
                Vector2 at = Choreo.BodyAt(u, 0.5f);
                if (Fx.OnScreen(at))
                {
                    Fx.HitSpark(at, Px, 3, sh.Dir, 6);
                    DuelFx.Starburst(at, Px, 0.45f * Mathf.Sqrt(Size), Color.white, sh.S.Look.Edge, sh.S.Look.Mote2, 0.08f);
                }
                Anim.Sound("event:/SFX/OTHER/Punch", u.current_tile);
            }
        }

        private void RiseStep(Shade sh, float dt)
        {
            switch (sh.Ph)
            {
                case 0:
                    {
                        // up out of the ground under the foe: a viper rears up head first, a clamping beast bursts up squeezed then springing
                        float k = Mathf.Clamp01(sh.Pt / (_spec.Style == ShadeStyle.Rise ? 0.18f : 0.16f));
                        sh.M.Pose.Ground = sh.Spot;
                        if (_spec.Style == ShadeStyle.Rise)
                        {
                            sh.M.Pose.Rot = Mathf.Lerp(10f, 76f, Anim.OutQuad(k));
                            sh.M.Pose.SX = Size * Mathf.Lerp(0.2f, 1.05f, Anim.OutQuad(k));
                            sh.M.Pose.SY = Size;
                        }
                        else
                        {
                            sh.M.Pose.SX = Size * Mathf.Lerp(1.3f, 1f, k);
                            sh.M.Pose.SY = Size * Mathf.Lerp(0.15f, 1.1f, Anim.OutQuad(k));
                        }
                        sh.M.Pose.Height = 0f;
                        sh.M.Pose.FaceRight = sh.Dir.x < 0f;   // (it rises facing its caller's foe's way back: toward the caller)
                        if (k >= 1f)
                        {
                            Vector2 at = Alive(sh) ? Choreo.BodyAt(sh.T, 0.5f) : sh.Last;
                            Rake(sh, at, Vector2.up, 1.2f);
                            if (_spec.Style == ShadeStyle.Clamp)
                            {
                                Land(sh, _spec.Mult * 0.4f, Hurt.Flinch, 0f);
                                if (Alive(sh))
                                {
                                    Bound.Begin(sh.T, A, _spec.Hold, Hue);
                                }
                                sh.Rakes = 0;
                                Next(sh, 2);
                            }
                            else
                            {
                                Land(sh, _spec.Mult, Hurt.Launch, 0.4f, 1.1f * _k);
                                Next(sh, 1);
                            }
                        }
                        break;
                    }
                case 1:
                    {
                        // it sways a breath at its full height, then sinks back into the ground
                        float k = Mathf.Clamp01(sh.Pt / 0.45f);
                        float sink = Mathf.Clamp01((k - 0.5f) / 0.5f);
                        if (_spec.Style == ShadeStyle.Rise)
                        {
                            sh.M.Pose.SY = Size;
                            sh.M.Pose.SX = Size * Mathf.Lerp(1.05f, 0.15f, Anim.InQuad(sink));
                            sh.M.Pose.Rot = 76f + 7f * Mathf.Sin(sh.Pt * 12f) * (1f - sink);
                        }
                        else
                        {
                            sh.M.Pose.SX = Size;
                            sh.M.Pose.SY = Size * Mathf.Lerp(1.05f, 0.15f, Anim.InQuad(sink));
                            sh.M.Pose.Rot = 8f * Mathf.Sin(sh.Pt * 14f) * (1f - sink);
                        }
                        if (k >= 1f)
                        {
                            Fade(sh, 0.15f);
                        }
                        break;
                    }
                case 2:
                    {
                        // the clamp: it holds the foe, pinching it again and again
                        float beat = 0.32f;
                        int pinches = Mathf.Max(1, Mathf.FloorToInt(_spec.Hold / beat));
                        while (sh.Rakes < pinches && sh.Pt >= (sh.Rakes + 1) * beat)
                        {
                            sh.Rakes++;
                            Vector2 at = Alive(sh) ? Choreo.BodyAt(sh.T, 0.5f) : sh.Last;
                            Rake(sh, at, new Vector2(sh.Rakes % 2 == 0 ? 1f : -1f, 0.3f), 0.8f);
                            Land(sh, _spec.Mult * 0.6f / pinches, Hurt.None, 0f);
                        }
                        if (Alive(sh))
                        {
                            sh.M.Pose.Ground = Vector2.Lerp(sh.M.Pose.Ground, sh.T.current_position, Mathf.Clamp01(dt * 12f));
                        }
                        float w = Mathf.Sin(sh.Pt * 26f);
                        sh.M.Pose.SX = Size * (1.05f + 0.06f * w);
                        sh.M.Pose.SY = Size * (1f - 0.05f * w);
                        if (sh.Pt >= _spec.Hold)
                        {
                            Next(sh, _spec.Finish != Hurt.None ? 3 : 1);
                        }
                        break;
                    }
                case 3:
                    {
                        // the death roll: it spins over with the foe in its jaws and flings it away
                        float k = Mathf.Clamp01(sh.Pt / 0.3f);
                        sh.M.Pose.Rot = 360f * Anim.InOutSine(k) * (sh.M.Pose.FaceRight ? -1f : 1f);
                        sh.M.Pose.SX = Size * 1.05f;
                        sh.M.Pose.SY = Size * (1f - 0.1f * Mathf.Sin(Mathf.PI * k));
                        Ghost(sh, dt, 0.03f);
                        if (k >= 1f)
                        {
                            Vector2 at = Alive(sh) ? Choreo.BodyAt(sh.T, 0.5f) : sh.Last;
                            Rake(sh, at, Vector2.up, 1.5f);
                            if (Alive(sh) && Moves.TryGet(sh.T, out Move held) && held is Bound)
                            {
                                Moves.Interrupt(sh.T);
                            }
                            Land(sh, _spec.Mult * 0.5f, _spec.Finish, 1.2f, _spec.Finish == Hurt.Launch ? 1.2f * _k : -1f);
                            if (Fx.OnScreen(sh.M.Pose.Ground))
                            {
                                Kit.DustRing(sh.M.Pose.Ground, Px, Combat.TileAt(sh.M.Pose.Ground), 8, 26f, 0.45f, Mathf.Sqrt(Size));
                            }
                            sh.M.Pose.Rot = 0f;
                            Next(sh, 1);
                        }
                        break;
                    }
            }
        }

        private void DropStep(Shade sh, float dt)
        {
            float top = 3.4f * _k;
            switch (sh.Ph)
            {
                case 0:
                    {
                        // a puff of summoning smoke high over the foe, and it is there in it
                        float k = Mathf.Clamp01(sh.Pt / 0.24f);
                        sh.M.Pose.Ground = Alive(sh) ? sh.T.current_position : sh.Last;
                        sh.M.Pose.Height = top;
                        sh.M.Pose.SX = sh.M.Pose.SY = Size * Mathf.Lerp(0.4f, 1f, Anim.OutQuad(k));
                        sh.M.Pose.Rot = 0f;
                        if (!sh.Puffed)
                        {
                            sh.Puffed = true;
                            Vector2 sky = sh.M.Pose.Ground + new Vector2(0f, top + 0.4f * Size * _k);
                            if (Fx.OnScreen(sky))
                            {
                                ChoreoFx.Smoke(sky, Px, 14, 9f * Mathf.Sqrt(Size), new Color(0.95f, 0.95f, 1f, 1f), 0.8f);
                                ChoreoFx.Smoke(sky, Px, 6, 6f * Mathf.Sqrt(Size), sh.S.Look.Edge, 0.6f);
                                Fx.Glint(sky, Px, 0.3f, Color.white, 1.2f * Mathf.Sqrt(Size));
                            }
                            Anim.Sound("event:/SFX/UNIQUE/SpawnWhoosh", Combat.TileAt(sh.M.Pose.Ground));
                        }
                        Shadow(sh.M.Pose.Ground, Px, top, 3f * Size * k);
                        if (k >= 1f)
                        {
                            Next(sh, 1);
                        }
                        break;
                    }
                case 1:
                    {
                        // it falls, belly first, its legs out
                        float k = Mathf.Clamp01(sh.Pt / 0.22f);
                        Vector2 g = Alive(sh) ? sh.T.current_position : sh.Last;
                        sh.M.Pose.Ground = Vector2.Lerp(sh.M.Pose.Ground, g, Mathf.Clamp01(dt * 14f));
                        sh.M.Pose.Height = top * (1f - Anim.InQuad(k));
                        sh.M.Pose.SX = Size * (1f + 0.12f * k);
                        sh.M.Pose.SY = Size * (1f - 0.06f * k);
                        Ghost(sh, dt, 0.03f);
                        Shadow(sh.M.Pose.Ground, Px, sh.M.Pose.Height, 3f * Size);
                        if (k >= 1f)
                        {
                            Crush(sh, sh.M.Pose.Ground);
                            Next(sh, 2);
                        }
                        break;
                    }
                case 2:
                    {
                        // squashed flat by its landing, it springs back up, puffs its throat, and is gone in smoke
                        float k = Mathf.Clamp01(sh.Pt / 0.6f);
                        float sq = 1f - Anim.OutQuad(Mathf.Clamp01(sh.Pt / 0.2f));
                        sh.M.Pose.Height = 0f;
                        sh.M.Pose.SX = Size * (1f + 0.3f * sq);
                        sh.M.Pose.SY = Size * (1f - 0.32f * sq + 0.06f * Mathf.Sin(Mathf.Clamp01((sh.Pt - 0.25f) / 0.25f) * Mathf.PI));
                        if (k >= 1f)
                        {
                            if (Fx.OnScreen(sh.M.Pose.Ground))
                            {
                                ChoreoFx.Smoke(sh.M.BodyPos(), Px, 10, 8f * Mathf.Sqrt(Size), new Color(0.95f, 0.95f, 1f, 1f), 0.7f);
                            }
                            Fade(sh, 0.12f);
                        }
                        break;
                    }
            }
        }

        /// <summary>Its landing: the ground breaks round where it fell and everything near is thrown down.</summary>
        private void Crush(Shade sh, Vector2 at)
        {
            float r = _spec.Radius * _k * Mathf.Sqrt(Size / 2.5f);
            if (Fx.OnScreen(at))
            {
                Kit.Flash(at, Px, Mathf.RoundToInt(r / Px), 0.2f, Fx.WithA(Color.white, 0.75f));
                DuelFx.GroundRing(at, Px, 1f, r / Px, 0.5f, 3, 1, Color.white, Fx.WithA(sh.S.Look.Edge, 0.85f), Fx.WithA(sh.S.Look.Mote2, 0f));
                Kit.Crater(at, Px * _k * 0.9f, Combat.TileAt(at), false, 3f, false, sh.S.Look.Edge);
                Kit.DustRing(at, Px, Combat.TileAt(at), 12, 34f, 0.55f, r / _k);
            }
            Anim.Sound("event:/SFX/EXPLOSIONS/ExplosionSmall", Combat.TileAt(at));
            foreach (Actor u in new List<Actor>(Foes(at, r)))
            {
                float d = (u.current_position - at).magnitude;
                float near = 1f - 0.45f * Mathf.Clamp01(d / Mathf.Max(0.1f, r));
                Blow(u, _spec.Mult * near, _spec.Hurt, at, _spec.Push * near);
            }
        }

        private void SlamStep(Shade sh, float dt)
        {
            switch (sh.Ph)
            {
                case 0:
                    {
                        // a towering spirit rising up behind its caller
                        float k = Mathf.Clamp01(sh.Pt / 0.5f);
                        sh.M.Pose.SX = sh.M.Pose.SY = Size * Mathf.Lerp(0.3f, 1f, Anim.OutQuad(k));
                        sh.M.Pose.Height = Hover(sh) + 0.2f * _k * k;
                        sh.M.Pose.FaceRight = sh.Last.x >= sh.M.Pose.Ground.x;
                        if (Fx.OnScreen(sh.Spot) && ((int)(sh.Pt * 30f) & 1) == 0)
                        {
                            DuelFx.Rising(sh.M.BodyPos(), Px, 2, 6f * Px * Size, sh.S.Look.Edge);
                        }
                        if (k >= 1f)
                        {
                            Next(sh, 1);
                        }
                        break;
                    }
                case 1:
                    {
                        // it rears back, gathering the blow
                        float k = Mathf.Clamp01(sh.Pt / 0.3f);
                        sh.M.Pose.Rot = -14f * Anim.OutQuad(k);
                        sh.M.Pose.SY = Size * (1f + 0.08f * k);
                        sh.M.Pose.Height = Hover(sh) + (0.2f + 0.25f * k) * _k;
                        if (k >= 1f)
                        {
                            sh.From = sh.M.Pose.Ground;
                            Next(sh, 2);
                        }
                        break;
                    }
                case 2:
                    {
                        // down onto the foe with everything it has
                        float k = Mathf.Clamp01(sh.Pt / 0.18f);
                        Vector2 g = sh.Last - sh.Dir * 0.6f * _k;
                        sh.M.Pose.Ground = Vector2.Lerp(sh.From, g, Anim.InQuad(k));
                        sh.M.Pose.Rot = Mathf.Lerp(-14f, 22f, k);
                        sh.M.Pose.Height = Mathf.Lerp(0.45f * _k, 0f, k);
                        sh.M.Pose.SY = Size * Mathf.Lerp(1.08f, 0.86f, k);
                        Ghost(sh, dt, 0.03f);
                        if (k >= 1f)
                        {
                            Quake(sh, sh.Last);
                            Next(sh, 3);
                        }
                        break;
                    }
                case 3:
                    {
                        float k = Mathf.Clamp01(sh.Pt / 0.35f);
                        sh.M.Pose.Rot = Mathf.Lerp(22f, 0f, k);
                        sh.M.Pose.SY = Size * Mathf.Lerp(0.86f, 1f, k);
                        if (k >= 1f)
                        {
                            Fade(sh, 0.5f);
                        }
                        break;
                    }
            }
        }

        /// <summary>The colossus' blow: the ground breaks round the foe and everything near is thrown down.</summary>
        private void Quake(Shade sh, Vector2 at)
        {
            float r = _spec.Radius * _k;
            if (Fx.OnScreen(at))
            {
                Kit.Flash(at, Px, Mathf.RoundToInt(r / Px), 0.25f, Fx.WithA(Color.white, 0.8f));
                Fx.Ring(at, Px, 0.45f, 3f, r / Px, 3, 1, FxLayer.Ground, 6, Art.Ground, 2f, Color.white, Fx.WithA(sh.S.Look.Edge, 0.85f), Fx.WithA(sh.S.Look.Mote2, 0f));
                DuelFx.Starburst(at + new Vector2(0f, 0.4f * _k), Px, 0.9f * r / _k, Color.white, sh.S.Look.Edge, sh.S.Look.Mote2, 0.14f);
                Kit.Crater(at, Px * _k * 0.8f, Combat.TileAt(at), false, 3f, false, sh.S.Look.Edge);
                Kit.DustRing(at, Px, Combat.TileAt(at), 10, 34f, 0.55f, r / _k);
            }
            Anim.Sound("event:/SFX/EXPLOSIONS/ExplosionSmall", Combat.TileAt(at));
            foreach (Actor u in new List<Actor>(Foes(at, r)))
            {
                float d = (u.current_position - at).magnitude;
                float near = 1f - 0.5f * Mathf.Clamp01(d / Mathf.Max(0.1f, r));
                Blow(u, _spec.Mult * near, _spec.Hurt, at, _spec.Push * near, _spec.Hurt == Hurt.Launch ? 1.2f * _k : -1f);
            }
        }

        public override void Kill()
        {
            foreach (Shade sh in _shades)
            {
                if (sh.S != null && !sh.S.Leaving)
                {
                    Spirits.Release(sh.S, 0.2f);
                }
                sh.Over = true;
            }
        }
    }
}
