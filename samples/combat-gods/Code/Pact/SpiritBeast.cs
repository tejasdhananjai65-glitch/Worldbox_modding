using System.Collections.Generic;
using UnityEngine;

namespace Sakuga
{
    /// <summary>
    /// A summoned beast's body and mind for as long as it is in the world (a light move that never ends:
    /// any technique may take it over, a throw or a grab, and Pact starts it again when it is free).
    /// It glides (spirits float a hair above the ground and cross water and rough land alike):
    ///   - standing guard: it circles its caller at its own place in the ring, facing out;
    ///   - hunting: it picks whom its caller fights (whoever is going for its caller first, then its
    ///     caller's own foe, then the nearest foe near its caller), closes in, and strikes: a lunge with
    ///     afterimages, the blow, a spring back, again when its pace allows;
    ///   - the behemoth charges through a line of foes now and then, trampling everyone in its path;
    ///   - when its caller is struck at, it blinks in front of the blow (Pact.Guard) and braces.
    /// It never strays more than about ten tiles from its caller (one left behind blinks back to it), and
    /// never touches a foe held in someone else's scene (a team technique), except its caller's own duel
    /// opponent: a summoner's beasts are its fists in a duel. A duel exchange of the Spirit Pact
    /// (PactDuels) takes beasts over as puppets (Take / Free) and poses them itself.
    /// </summary>
    internal sealed class SpiritBeast : Move
    {
        private enum St
        {
            Roam,
            Lunge,
            Recoil,
            Brace,
            Charge,
        }

        private readonly Spirit _s;
        private readonly PactBond _b;
        private St _st;
        private float _stT;
        private Actor _target;
        private long _targetId;
        private float _look;
        private float _cool;
        private float _chargeCool;
        private Vector2 _vel;
        private Vector2 _from, _to;
        private float _bob;
        private float _ghost;
        private readonly HashSet<long> _trampled = new HashSet<long>();
        private bool _puppet;
        /// <summary>This lunge is a pounce from afar (the fox, the tiger): longer, in an arc.</summary>
        private bool _pounce;
        private float _flame;
        /// <summary>Seconds since its exchange last posed it (a puppet nobody poses for a while is let go).</summary>
        private float _unposed;

        private SpiritBeast(Spirit s) : base(s.A)
        {
            _s = s;
            _b = (PactBond)s.Tag;
            Pose.SX = Pose.SY = _b.Kind.Size;
            Pose.FaceRight = s.A.flip;
            _bob = Random.value * 6.283f;
            _cool = 0.4f;
            _chargeCool = 2.5f;
        }

        public override bool Interruptible => true;
        public override bool SuperArmor => false;
        public override Actor Aim => _st == St.Lunge || _st == St.Charge ? _target : null;

        public Spirit Spirit => _s;
        public PactBond Bond => _b;

        /// <summary>A duel exchange is posing it (PactDuels): its own mind waits.</summary>
        public bool Puppet => _puppet;

        /// <summary>A duel exchange takes the beast over (null: it can't be had: gone, leaving, in someone's hands).</summary>
        public static SpiritBeast Take(Spirit s)
        {
            if (s == null || !s.Valid || s.Leaving)
            {
                return null;
            }
            if (!Moves.TryGet(s.A, out Move m))
            {
                if (!Begin(s) || !Moves.TryGet(s.A, out m))
                {
                    return null;
                }
            }
            if (!(m is SpiritBeast sb) || sb._puppet)
            {
                return null;
            }
            sb._puppet = true;
            sb._unposed = 0f;
            sb._st = St.Roam;
            sb._stT = 0f;
            sb._vel = Vector2.zero;
            return sb;
        }

        /// <summary>The exchange lets it go: it hunts again at once (whom it was posed against first).</summary>
        public void Free(Actor onto = null)
        {
            _puppet = false;
            _st = St.Roam;
            _stT = 0f;
            _vel = Vector2.zero;
            _look = onto != null ? 0.5f : 0f;
            _cool = Mathf.Min(_cool, 0.15f);
            if (onto != null && onto.isAlive())
            {
                _target = onto;
                _targetId = onto.Sid();
            }
            Pose.SX = Pose.SY = Size;
            Pose.Rot = 0f;
        }

        /// <summary>Its exchange posed it this frame (else it is let go after a moment).</summary>
        public void Keep()
        {
            _unposed = 0f;
        }

        /// <summary>Drawn this many times its creature's size.</summary>
        public float Scale => Size;

        /// <summary>The hover it would have now (exchanges keep it breathing).</summary>
        public float Hover => (2f + Mathf.Sin(_bob)) * A.actor_scale * Size * 0.5f;

        /// <summary>An afterimage in its own light.</summary>
        public void Ghost(float life = 0.2f, float alpha = 0.55f)
        {
            if (Fx.OnScreen(Pose.Ground))
            {
                Fx.Afterimage(this, life, Fx.WithA(_s.Look.Edge, alpha), Fx.WithA(_s.Look.Mote2, 0f));
            }
        }

        /// <summary>Its claws across a body at 'at' (the blow's look, no damage).</summary>
        public void Rake(Vector2 at, Vector2 away, float size = 1f)
        {
            if (!Fx.OnScreen(at))
            {
                return;
            }
            float px = Px;
            Vector2 dn = away.sqrMagnitude > 1e-4f ? away.normalized : Vector2.right;
            Fx.HitSpark(at, px, 2, dn, 4);
            DuelFx.Starburst(at, px, 0.35f * Mathf.Sqrt(Size) * size, Color.white, _s.Look.Edge, _s.Look.Mote2, 0.08f);
            Vector2 side = new Vector2(-dn.y, dn.x);
            float m = 2.5f * px * Mathf.Sqrt(Size) * size;
            for (int i = -1; i <= 1; i++)
            {
                Vector2 o = dn * i * 1.4f * px;
                Kit.Line(at + o - side * m, at + o + side * m, px, 0.14f, 1, FxLayer.Top, 19, Color.white, Fx.WithA(_s.Look.Edge, 0.8f), Fx.WithA(_s.Look.Mote2, 0f));
            }
        }

        /// <summary>It vanishes and is at 'spot' (a streak of its light between): left behind, or called to a place.</summary>
        public void BlinkTo(Vector2 spot)
        {
            Vector2 from = Pose.Ground;
            float px = Px;
            if (Fx.OnScreen(from) || Fx.OnScreen(spot))
            {
                Fx.Afterimage(this, 0.3f, Fx.WithA(_s.Look.Edge, 0.6f), Fx.WithA(_s.Look.Mote2, 0f));
                Vector2 up = new Vector2(0f, 3f * px * Size);
                Kit.Line(from + up, spot + up, px, 0.2f, 2, FxLayer.Top, 16, Fx.WithA(Color.white, 0.9f), Fx.WithA(_s.Look.Edge, 0.6f), Fx.WithA(_s.Look.Mote2, 0f));
            }
            Pose.Ground = spot;
            _vel = Vector2.zero;
            if (Fx.OnScreen(spot))
            {
                Fx.Glint(BodyPos(), px, 0.25f, Color.white, 1f);
            }
        }

        public static bool Begin(Spirit s)
        {
            return s != null && s.Valid && !s.Leaving && Moves.Start(new SpiritBeast(s));
        }

        /// <summary>The beast blinks to 'spot' (between its caller and 'atk') and braces to take a blow.</summary>
        public static bool Intercept(Spirit s, Vector2 spot, Actor atk)
        {
            if (!Moves.TryGet(s.A, out Move m) || !(m is SpiritBeast sb))
            {
                if (!Begin(s) || !Moves.TryGet(s.A, out m) || !(m is SpiritBeast sb2))
                {
                    return false;
                }
                sb = sb2;
            }
            sb.Blink(spot, atk);
            return true;
        }

        /// <summary>Its caller commands it onto 't': it turns on it at once, ready to strike.</summary>
        public static void Rally(Spirit s, Actor t)
        {
            if (s == null || t == null || !Moves.TryGet(s.A, out Move m) || !(m is SpiritBeast sb))
            {
                return;
            }
            sb._target = t;
            sb._targetId = t.Sid();
            sb._look = 0.6f;
            sb._cool = Mathf.Min(sb._cool, 0.05f);
            sb._chargeCool = Mathf.Min(sb._chargeCool, 0f);
            if (Fx.OnScreen(sb.Pose.Ground))
            {
                Fx.Glint(sb.HeadPos(), sb.Px, 0.25f, Color.white, 0.9f);
            }
        }

        private float Size => _b.Kind.Size;

        /// <summary>Its reach to a foe's centre, in tiles.</summary>
        private float Reach(Actor v)
        {
            return _b.Kind.Reach * Mathf.Sqrt(Size) * 0.85f + Mathf.Max(0f, v.stats["size"]) * 0.5f;
        }

        private void Blink(Vector2 spot, Actor atk)
        {
            Vector2 from = Pose.Ground;
            float px = Px;
            if (Fx.OnScreen(from) || Fx.OnScreen(spot))
            {
                Fx.Afterimage(this, 0.25f, Fx.WithA(_s.Look.Edge, 0.6f), Fx.WithA(_s.Look.Mote2, 0f));
                Vector2 up = new Vector2(0f, 3f * px * Size);
                Kit.Line(from + up, spot + up, px, 0.18f, 2, FxLayer.Top, 16, Fx.WithA(Color.white, 0.9f), Fx.WithA(_s.Look.Edge, 0.6f), Fx.WithA(_s.Look.Mote2, 0f));
            }
            Pose.Ground = spot;
            _vel = Vector2.zero;
            Pose.FaceRight = atk.current_position.x > spot.x;
            _st = St.Brace;
            _stT = 0f;
            _target = atk;
            _targetId = atk.Sid();
            _cool = Mathf.Min(_cool, 0.3f);
            if (Fx.OnScreen(spot))
            {
                Vector2 body = BodyPos();
                Fx.Ring(body, px, 0.3f, 2f, 9f * Mathf.Sqrt(Size), 2, 1, FxLayer.Top, 18, 1f, 2f, Color.white, Fx.WithA(_s.Look.Edge, 0.8f), Fx.WithA(_s.Look.Mote2, 0f));
                Fx.Glint(body, px, 0.25f, Color.white, 1.1f);
            }
        }

        public override void Tick(float dt)
        {
            if (!_s.Valid)
            {
                Finished = true;
                return;
            }
            _stT += dt;
            _look -= dt;
            _cool -= dt;
            _chargeCool -= dt;
            _bob += dt * 3.2f;
            // it floats a hair above the ground, breathing
            float hover = (2f + Mathf.Sin(_bob)) * A.actor_scale * Size * 0.5f;
            if (_s.Leaving)
            {
                _puppet = false;
                Pose.Height = Mathf.Lerp(Pose.Height, hover + 0.15f, dt * 3f);
                Pose.Rot = 0f;
                return;
            }
            if (_puppet)
            {
                _unposed += dt;
                if (_unposed < 0.6f)
                {
                    return;   // (the exchange poses it)
                }
                Free();   // (its exchange is gone without letting go)
            }
            switch (_st)
            {
                case St.Roam:
                    Roam(dt, hover);
                    break;
                case St.Lunge:
                    Lunge(dt, hover);
                    break;
                case St.Recoil:
                    {
                        float k = Mathf.Clamp01(_stT / 0.2f);
                        Pose.Ground = Vector2.Lerp(_from, _to, Anim.OutCubic(k));
                        Pose.SX = Size * Mathf.Lerp(0.92f, 1f, k);
                        Pose.SY = Size * Mathf.Lerp(1.08f, 1f, k);
                        Pose.Rot = Mathf.Lerp(-8f, 0f, k);
                        Pose.Height = hover;
                        if (k >= 1f)
                        {
                            _st = St.Roam;
                            _stT = 0f;
                        }
                        break;
                    }
                case St.Brace:
                    {
                        float k = Mathf.Clamp01(_stT / 0.25f);
                        Pose.SX = Size * Mathf.Lerp(1.12f, 1f, k);
                        Pose.SY = Size * Mathf.Lerp(0.88f, 1f, k);
                        Pose.Rot = Mathf.Lerp(-10f, 0f, k);
                        Pose.Height = hover * k;
                        if (k >= 1f)
                        {
                            _st = St.Roam;
                            _stT = 0f;
                        }
                        break;
                    }
                case St.Charge:
                    Charge(dt, hover);
                    break;
            }
            Pose.Ground = Combat.Clamp(Pose.Ground);
        }

        private void Roam(float dt, float hover)
        {
            Actor owner = _s.Owner;
            if (owner != null && _s.OwnerAlive && (owner.current_position - Pose.Ground).sqrMagnitude > 81f)
            {
                // its caller has gone on (a duel carried across the map): it is at its side in a blink
                float ang = (_b.Slot + Random.value * 0.2f) * Mathf.PI * 2f;
                Vector2 near = owner.current_position + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang) * 0.6f) * (1.3f + 0.45f * Size);
                if (Combat.FindLanding(near, 2f, out Vector2 spot, true))
                {
                    near = spot;
                }
                BlinkTo(Combat.Clamp(near));
                _look = 0f;
            }
            if (_look <= 0f)
            {
                _look = 0.25f;
                Actor t = Pick();
                if (t != _target)
                {
                    _target = t;
                    _targetId = t != null ? t.Sid() : -1L;
                }
            }
            if (_target != null && (_target.Sid() != _targetId || !_target.isAlive() || !Combat.IsFoe(A, _target)))
            {
                _target = null;
                _look = 0f;
            }
            float speed = _b.Kind.Speed;
            Vector2 goal;
            Vector2 p = Pose.Ground;
            if (_target != null)
            {
                Vector2 tp = _target.current_position;
                Vector2 d = tp - p;
                float dist = d.magnitude;
                float reach = Reach(_target);
                // high in the air (a duel in the sky): it circles beneath, snapping, until it comes down
                float up = Moves.TryGet(_target, out Move tm) ? tm.Pose.Height : 0f;
                if (up > 1.1f)
                {
                    float ang = (_b.Slot + (float)Fighter.Now * 0.4f) * Mathf.PI * 2f;
                    goal = tp + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang) * 0.6f) * (reach + 0.6f);
                    Steer(goal, speed, dt, hover);
                    Pose.FaceRight = tp.x > Pose.Ground.x;
                    return;
                }
                if (_b.Kind.Trample && _chargeCool <= 0f && dist > 2.4f && dist < 7f && Combat.ClearPath(p, tp, true))
                {
                    StartCharge(tp);
                    return;
                }
                if (_b.Kind.Leap > 0f && _cool <= 0f && dist > reach * 1.3f && dist <= reach * (1f + _b.Kind.Leap) + 0.3f)
                {
                    StartLunge(tp, reach);
                    _pounce = true;
                    return;
                }
                if (dist <= reach + 0.2f && _cool <= 0f)
                {
                    StartLunge(tp, reach);
                    return;
                }
                goal = dist > 0.01f ? tp - d / dist * reach * 0.92f : p;
            }
            else
            {
                // guard: its place in the ring round its caller, slowly turning
                Vector2 op = owner != null && _s.OwnerAlive ? owner.current_position : p;
                float r = 1.3f + 0.45f * Size;
                float ang = (_b.Slot + (float)Fighter.Now * 0.05f) * Mathf.PI * 2f;
                goal = op + new Vector2(Mathf.Cos(ang) * r, Mathf.Sin(ang) * r * 0.6f);
                speed *= 0.7f;
            }
            Steer(goal, speed, dt, hover);
            float spd = _vel.magnitude;
            if (_target != null)
            {
                Pose.FaceRight = _target.current_position.x > Pose.Ground.x;
            }
            else if (Mathf.Abs(_vel.x) > 0.25f)
            {
                Pose.FaceRight = _vel.x > 0f;
            }
            else if (owner != null)
            {
                Pose.FaceRight = Pose.Ground.x > owner.current_position.x;   // (on guard: it faces out)
            }
            float lean = Mathf.Clamp01(spd / Mathf.Max(0.1f, speed));
            Pose.Rot = 7f * lean;
            Pose.SX = Size * (1f + 0.04f * lean);
            Pose.SY = Size * (1f - 0.03f * lean);
            Pose.Height = hover;
            _ghost -= dt;
            if (lean > 0.6f && _ghost <= 0f && Fx.OnScreen(Pose.Ground))
            {
                _ghost = 0.09f;
                Fx.Afterimage(this, 0.2f, Fx.WithA(_s.Look.Edge, 0.35f), Fx.WithA(_s.Look.Mote2, 0f));
            }
            Frenzy(dt);
        }

        /// <summary>A beast in a frenzy burns red-gold.</summary>
        private void Frenzy(float dt)
        {
            if (!_b.Frenzied)
            {
                return;
            }
            _flame -= dt;
            if (_flame <= 0f && Fx.OnScreen(Pose.Ground))
            {
                _flame = 0.1f;
                DuelFx.Embers(BodyPos(), Px, 2, 3f * Mathf.Sqrt(Size), new Color(1f, 0.45f, 0.2f, 1f));
            }
        }

        /// <summary>Glides toward 'goal' at up to 'speed' (easing in as it arrives).</summary>
        private void Steer(Vector2 goal, float speed, float dt, float hover)
        {
            Vector2 p = Pose.Ground;
            Vector2 want = goal - p;
            float wl = want.magnitude;
            Vector2 desired = wl > 0.05f ? want / wl * Mathf.Min(speed, wl * 6f) : Vector2.zero;
            _vel = Vector2.MoveTowards(_vel, desired, speed * 9f * dt);
            Pose.Ground = p + _vel * dt;
            Pose.Height = hover;
        }

        /// <summary>Whom it goes for: whoever is going for its caller, its caller's foe, the nearest foe near its caller; a commanded target first.</summary>
        private Actor Pick()
        {
            Actor owner = _s.Owner;
            if (owner == null || !_s.OwnerAlive)
            {
                return null;
            }
            Vector2 op = owner.current_position;
            if (_b.Command != null && Fighter.Now < _b.CommandUntil && Fair(_b.Command, op))
            {
                return _b.Command;
            }
            // in a duel its caller's opponent is the one foe that matters
            Actor rival = Duels.Opponent(owner);
            if (rival != null && Fair(rival, op))
            {
                return rival;
            }
            WorldTile tile = owner.current_tile;
            if (tile == null)
            {
                return null;
            }
            Actor best = null;
            float bestScore = float.MaxValue;
            Vector2 me = Pose.Ground;
            foreach (Actor u in Finder.getUnitsFromChunk(tile, 1))
            {
                if (!Fair(u, op))
                {
                    continue;
                }
                float score = (u.current_position - me).magnitude;
                if (u.has_attack_target && u.attack_target == owner)
                {
                    score -= 6f;   // whoever is going for its caller, first
                }
                else if (owner.has_attack_target && owner.attack_target == u)
                {
                    score -= 3f;
                }
                if (score < bestScore)
                {
                    bestScore = score;
                    best = u;
                }
            }
            return best;
        }

        private bool Fair(Actor u, Vector2 ownerPos)
        {
            if (u == null || u == A || !u.isAlive() || !u.hasHealth() || !Combat.IsFoe(A, u) || Spirits.IsPhantom(u, out _))
            {
                return false;
            }
            bool rival = Duels.Opponent(_s.Owner) == u;
            if ((u.current_position - ownerPos).sqrMagnitude > (rival ? 400f : 100f))
            {
                return false;   // (it keeps within ten tiles of its caller; twenty after its caller's duel opponent)
            }
            if (Moves.Intangible(u) || MeteorSlam.IsDoomed(u))
            {
                return false;
            }
            // held in a scene: only its caller's own duel (the opponent there is its to bite)
            return rival || !Director.InScene(u);
        }

        private void StartLunge(Vector2 tp, float reach)
        {
            _st = St.Lunge;
            _stT = 0f;
            _pounce = false;
            _from = Pose.Ground;
            Vector2 d = tp - _from;
            float l = d.magnitude;
            _to = l > 0.01f ? tp - d / l * Mathf.Min(reach * 0.45f, l) : _from;
            Pose.FaceRight = tp.x > _from.x;
        }

        private void Lunge(float dt, float hover)
        {
            float dur = _pounce ? 0.24f : 0.13f;
            float k = Mathf.Clamp01(_stT / dur);
            Pose.Ground = Vector2.Lerp(_from, _to, Anim.OutQuad(k));
            Pose.SX = Size * Mathf.Lerp(1.12f, 1.05f, k);
            Pose.SY = Size * Mathf.Lerp(0.9f, 0.96f, k);
            Pose.Rot = _pounce ? Mathf.Lerp(20f, -10f, k) : 14f;
            Pose.Height = hover + Mathf.Sin(Mathf.PI * k) * (_pounce ? 0.55f * Mathf.Sqrt(Size) : 2f * A.actor_scale * Size);
            _ghost -= dt;
            if (_ghost <= 0f && Fx.OnScreen(Pose.Ground))
            {
                _ghost = 0.035f;
                Fx.Afterimage(this, 0.18f, Fx.WithA(_s.Look.Edge, 0.55f), Fx.WithA(_s.Look.Mote2, 0f));
            }
            if (k < 1f)
            {
                return;
            }
            Strike();
            Vector2 back = _from - _to;
            float bl = back.magnitude;
            _from = Pose.Ground;
            _to = Pose.Ground + (bl > 0.01f ? back / bl * 0.4f : Vector2.zero);
            _st = St.Recoil;
            _stT = 0f;
            _cool = _b.Every * Random.Range(0.85f, 1.15f) * (_target != null && Duels.Opponent(_s.Owner) == _target ? 1.4f : 1f) * (_b.Frenzied ? 0.55f : 1f);
        }

        private void Strike()
        {
            Actor v = _target;
            if (v == null || v.Sid() != _targetId || !v.isAlive() || !Combat.IsFoe(A, v))
            {
                return;
            }
            if ((v.current_position - Pose.Ground).magnitude > Reach(v) * 1.7f + 0.3f)
            {
                return;   // (it slipped away)
            }
            Contact c = Combat.Reach(this, v, false);
            Vector2 at = Choreo.BodyAt(v, 0.5f);
            Vector2 away = v.current_position - Pose.Ground;
            bool vis = Fx.OnScreen(at);
            if (c != Contact.Hit)
            {
                if (vis)
                {
                    Fx.Glint(at, Px, 0.15f, Color.white, 0.8f);
                }
                return;
            }
            // (its caller's duel opponent: the duel's exchanges carry that fight, the beasts only harry it between them)
            bool rival = Duels.Opponent(_s.Owner) == v;
            HitResult r = Combat.Hit(A, v, 0f, true, true, _b.Damage * (rival ? 0.5f : 1f) * (_b.Frenzied ? 1.4f : 1f), this);
            if (vis)
            {
                float px = Px;
                Vector2 dn = away.sqrMagnitude > 1e-4f ? away.normalized : Vector2.right;
                Fx.HitSpark(at, px, 2, dn, 4);
                DuelFx.Starburst(at, px, 0.35f * Mathf.Sqrt(Size), Color.white, _s.Look.Edge, _s.Look.Mote2, 0.08f);
                // three pale claw rakes
                Vector2 side = new Vector2(-dn.y, dn.x);
                float m = 2.5f * px * Mathf.Sqrt(Size);
                for (int i = -1; i <= 1; i++)
                {
                    Vector2 o = dn * i * 1.4f * px;
                    Kit.Line(at + o - side * m, at + o + side * m, px, 0.14f, 1, FxLayer.Top, 19, Color.white, Fx.WithA(_s.Look.Edge, 0.8f), Fx.WithA(_s.Look.Mote2, 0f));
                }
            }
            if (r.Landed)
            {
                Anim.Sound(Size > 1.6f ? "event:/SFX/OTHER/Punch" : "event:/SFX/HIT/HitGeneric", v.current_tile);
                bool free = !Moves.Locked(v) && !Duels.InDuel(v);
                if (_b.Kind.Sting)
                {
                    if (free && v.isAlive())
                    {
                        Vector2 dn = away.sqrMagnitude > 1e-4f ? away.normalized : Vector2.right;
                        Victims.Hurt(v, A, this, Impact.Of(Hurt.Knockdown, dn, 0.5f));
                    }
                    if (vis)
                    {
                        Fx.Glint(at, Px, 0.2f, new Color(1f, 0.6f, 0.75f, 1f), 1.1f);
                    }
                }
                else if (_b.Kind.Kind == SpiritKind.Bear || _b.Kind.Kind == SpiritKind.Behemoth)
                {
                    if (Random.value < 0.35f && free)
                    {
                        Combat.Launch(v, Pose.Ground, 1.4f * Mathf.Sqrt(Size), 0.35f, 360f);
                    }
                }
                if (_b.Kind.Quake)
                {
                    Shake(v);
                }
            }
            if (_b.Kind.Pierce)
            {
                PassThrough(v);
            }
        }

        /// <summary>The great ape's blow shakes the ground: the foes round the one it hit stagger and take a share.</summary>
        private void Shake(Actor hit)
        {
            Vector2 at = hit.current_position;
            float r = 1.4f * Mathf.Sqrt(Size);
            if (Fx.OnScreen(at))
            {
                DuelFx.GroundRing(at, Px, 1f, 10f * Mathf.Sqrt(Size), 0.35f, 2, 1, Color.white, Fx.WithA(_s.Look.Edge, 0.8f), Fx.WithA(_s.Look.Mote2, 0f));
                Kit.DustRing(at, Px, Combat.TileAt(at), 6, 24f, 0.4f, Mathf.Sqrt(Size));
            }
            WorldTile t = Combat.TileAt(at);
            if (t == null)
            {
                return;
            }
            foreach (Actor u in Finder.getUnitsFromChunk(t, 1))
            {
                if (u == null || u == hit || u == A || !u.isAlive() || !Combat.IsFoe(A, u) || Spirits.Is(u) || (u.current_position - at).sqrMagnitude > r * r)
                {
                    continue;
                }
                if (Director.InScene(u) && Duels.Opponent(_s.Owner) != u)
                {
                    continue;
                }
                Combat.Hit(A, u, 0f, true, true, _b.Damage * 0.45f, this);
                if (!Moves.Locked(u) && !Duels.InDuel(u))
                {
                    Vector2 away = u.current_position - at;
                    Victims.Hurt(u, A, this, Impact.Of(Hurt.Stagger, away.sqrMagnitude > 1e-4f ? away.normalized : Vector2.right, 0.3f));
                }
            }
        }

        /// <summary>The wraith passes through: every other foe on its way is cut too, a little less.</summary>
        private void PassThrough(Actor hit)
        {
            Vector2 a = _from, b = Pose.Ground + (Pose.Ground - _from).normalized * 0.8f;
            WorldTile t = Combat.TileAt(Pose.Ground);
            if (t == null)
            {
                return;
            }
            foreach (Actor u in Finder.getUnitsFromChunk(t, 1))
            {
                if (u == null || u == hit || u == A || !u.isAlive() || !Combat.IsFoe(A, u) || Spirits.Is(u))
                {
                    continue;
                }
                if (Director.InScene(u) && Duels.Opponent(_s.Owner) != u)
                {
                    continue;
                }
                Vector2 p = u.current_position;
                Vector2 ab = b - a;
                float k = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude));
                if ((a + ab * k - p).sqrMagnitude > 0.5f)
                {
                    continue;
                }
                Combat.Hit(A, u, 0f, true, true, _b.Damage * 0.7f, this);
                if (Fx.OnScreen(p))
                {
                    Fx.Glint(Choreo.BodyAt(u, 0.5f), Px, 0.18f, _s.Look.Edge, 0.9f);
                }
            }
        }

        private void StartCharge(Vector2 tp)
        {
            _st = St.Charge;
            _stT = 0f;
            _from = Pose.Ground;
            Vector2 d = tp - _from;
            float l = Mathf.Max(0.01f, d.magnitude);
            _to = Combat.Clamp(_from + d / l * (l + 1.8f));
            _trampled.Clear();
            Pose.FaceRight = tp.x > _from.x;
            _chargeCool = 6f + Random.value * 3f;
            if (Fx.OnScreen(_from))
            {
                DuelFx.Puff(_from, Px, A.current_tile, 3, 14f);
                Anim.Sound("event:/SFX/UNIQUE/SpawnWhoosh", A.current_tile);
            }
        }

        /// <summary>The behemoth's charge: through a line of foes, each one trampled and thrown aside once.</summary>
        private void Charge(float dt, float hover)
        {
            float dur = Mathf.Clamp((_to - _from).magnitude / 14f, 0.22f, 0.5f);
            float k = Mathf.Clamp01(_stT / dur);
            Vector2 prev = Pose.Ground;
            Pose.Ground = Vector2.Lerp(_from, _to, Anim.InOutSine(k));
            Pose.Rot = 12f;
            Pose.SX = Size * 1.1f;
            Pose.SY = Size * 0.93f;
            Pose.Height = hover * 0.5f;
            bool vis = Fx.OnScreen(Pose.Ground);
            _ghost -= dt;
            if (vis && _ghost <= 0f)
            {
                _ghost = 0.03f;
                Fx.Afterimage(this, 0.22f, Fx.WithA(_s.Look.Edge, 0.6f), Fx.WithA(_s.Look.Mote2, 0f));
                DuelFx.SkidDust(Pose.Ground, Pose.Ground - prev, Px, A.current_tile, 1.2f);
            }
            WorldTile tile = Combat.TileAt(Pose.Ground);
            if (tile != null)
            {
                float r = 0.8f * Mathf.Sqrt(Size);
                foreach (Actor u in Finder.getUnitsFromChunk(tile, 1))
                {
                    if (u == null || u == A || _trampled.Contains(u.Sid()) || !Combat.IsFoe(A, u) || Director.InScene(u) && Duels.Opponent(_s.Owner) != u)
                    {
                        continue;
                    }
                    if ((u.current_position - Pose.Ground).sqrMagnitude > r * r)
                    {
                        continue;
                    }
                    _trampled.Add(u.Sid());
                    if (Combat.Reach(this, u, true) != Contact.Hit)
                    {
                        continue;
                    }
                    Combat.Hit(A, u, 0f, true, true, _b.Damage * 0.8f, this);
                    Vector2 side = u.current_position - Pose.Ground;
                    Vector2 fwd = (_to - _from).normalized;
                    Vector2 throwDir = (side - Vector2.Dot(side, fwd) * fwd).normalized + fwd * 0.6f;
                    if (!Moves.Locked(u) && !Duels.InDuel(u))
                    {
                        Combat.LaunchDir(u, throwDir.sqrMagnitude > 1e-4f ? throwDir.normalized : fwd, 2.2f, 0.6f, 540f);
                    }
                    if (Fx.OnScreen(u.current_position))
                    {
                        Fx.HitSpark(Choreo.BodyAt(u, 0.5f), Px, 3, throwDir, 6);
                    }
                }
            }
            if (k >= 1f)
            {
                if (vis)
                {
                    Kit.DustRing(Pose.Ground, Px, A.current_tile, 6, 30f, 0.5f, Mathf.Sqrt(Size));
                }
                Vector2 back = _from - _to;
                _from = Pose.Ground;
                _to = Pose.Ground + back.normalized * 0.5f;
                _st = St.Recoil;
                _stT = 0f;
                _cool = 0.4f;
            }
        }
    }
}
