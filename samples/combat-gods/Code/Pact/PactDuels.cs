using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Sakuga
{
    /// <summary>
    /// A SUMMONER'S DUEL. A Spirit Pact walker is no great fighter in its own body: in a duel it fights
    /// through its spirits, and the duel is built around them.
    ///   - Its own exchanges join the pool (Duels.Extra) and fill most of it: the PACK ASSAULT (its beasts
    ///     rush the other from every side while it commands from behind), the GUARDIAN (the other charges
    ///     it and a beast blinks in front of the blow, the rest flank and maul), BIND AND MAUL (chains of
    ///     light hold the other while the pack falls on it, Experts and up), and in the air the SKY HUNT
    ///     (hawks stall the other in mid-leap and spike it down, Adepts and up), the PHOENIX DIVE (Masters
    ///     and up) and the CELESTIAL COIL (a God's serpent pours out of the sky, coils round the other,
    ///     lifts it and slams it into the ground). The body-to-body exchanges grow rare (Weigh).
    ///   - It opens a duel by mustering its pack (Open), a God often with its serpent.
    ///   - In the free fighting it may start more techniques (Ration) and reaches for its spirits first
    ///     (Duels.Freshness), and its beasts go for the other at once, even in the middle of the other
    ///     duel exchanges (SpiritBeast.Pick), with their bites paced like its own techniques (Duels.Pace).
    /// The exchanges borrow its real beasts (SpiritBeast.Take: the same spirits that fight in the world)
    /// and pose them, calling new ones out of pact circles when it has room; they let them go hunting the
    /// other the moment the exchange ends.
    /// </summary>
    internal static class PactDuels
    {
        [SakugaInit]
        private static void Init()
        {
            Duels.Extra.Add(Extra);
            Duels.Weighers.Add(Weigh);
            Duels.Openings.Insert(0, Open);
            Duels.Rations.Add(Ration);
        }

        /// <summary>Does it fight a duel as a summoner (its own school is the Spirit Pact)?</summary>
        public static bool Summoner(Actor a)
        {
            return a != null && Settings.Schools && Tiers.Of(a) >= Tier.Novice && !Primordials.Is(a) && Schools.PrimaryOf(a) == School.SpiritPact;
        }

        /// <summary>The beast a summoner of tier 't' calls as the i-th of a pack (the great one first).</summary>
        public static SummonKind KindFor(Tier t, int i)
        {
            if (i == 0)
            {
                return t >= Tier.Grandmaster ? Pact.Behemoth : t >= Tier.Expert ? Pact.Tiger : t >= Tier.Adept ? Pact.Bear : Pact.Wolf;
            }
            if (i == 1)
            {
                return t >= Tier.Grandmaster ? Pact.Scorpion : t >= Tier.Master ? Pact.Ape : t >= Tier.Adept ? Pact.Fox : Pact.Wolf;
            }
            if (t >= Tier.Master && i % 2 == 1)
            {
                return Pact.Legion;
            }
            if (t >= Tier.Expert && i == 2)
            {
                return Pact.Bear;
            }
            return i % 3 == 2 ? Pact.Fox : Pact.Wolf;
        }

        private static IEnumerable<Exchange> Extra(Duel d)
        {
            if (!Summoner(d.A) && !Summoner(d.B))
            {
                return null;
            }
            return new Exchange[] { new PackAssault(), new GuardianWall(), new ChainMaul(), new SkyHunt(), new PhoenixDive(), new SerpentCoil() };
        }

        /// <summary>
        /// A summoner's duel is its spirits' fight (about four exchanges in five): the blades and fists between
        /// bodies grow rare. Its own exchanges wear out slower than the pool's others (each plays out
        /// differently with the beasts it has and the clash), and a duel of Gods doesn't push them aside for
        /// the world-breaking set pieces.
        /// </summary>
        private static float Weigh(Duel d, Exchange ex)
        {
            if (!Summoner(d.A) && !Summoner(d.B))
            {
                return 1f;
            }
            if (ex is PactExchange)
            {
                int seen = 0;
                foreach (string h in d.History)
                {
                    if (h == ex.Id)
                    {
                        seen++;
                    }
                }
                // (the pool's own penalty is 0.45 a time: this leaves about 0.75)
                return Mathf.Pow(1.65f, Mathf.Min(seen, 6)) * (d.Gods ? 1.9f : 1f);
            }
            switch (ex.Id)
            {
                case "signature":
                    return 1.2f;   // (its school's great technique: the serpent, the parade, the storm)
                case "salvo":
                    return 0.25f;   // (its wisps against the other's shots)
                case "circle":
                case "spiral":
                case "recover":
                    return 1f;
                default:
                    return ex is Catastrophe ? 0.1f : 0.07f;
            }
        }

        /// <summary>A summoner opens a duel by calling its pack (a God, often, by opening the sky for its serpent).</summary>
        private static bool Open(Duel d, List<Exchange> queue)
        {
            bool a = Summoner(d.A), b = Summoner(d.B);
            if (!a && !b)
            {
                return false;
            }
            if (d.TA >= Tier.Expert && d.TB >= Tier.Expert || d.Rivals)
            {
                queue.Add(new StareDown());
            }
            queue.Add(new PactMuster());
            Tier top = Tier.None;
            if (a)
            {
                top = d.TA;
            }
            if (b && d.TB > top)
            {
                top = d.TB;
            }
            if (top >= Tier.God && Random.value < 0.6f)
            {
                queue.Add(new SerpentCoil());
            }
            else
            {
                queue.Add(new PackAssault());
            }
            return true;
        }

        /// <summary>A summoner always has its turn in the free fighting (two from Master up): its spirits are its fighting.</summary>
        private static void Ration(Duel d, int[] allow)
        {
            int least = d.Flow ? 2 : 1;
            if (Summoner(d.A))
            {
                allow[0] = Mathf.Max(allow[0], least);
            }
            if (Summoner(d.B))
            {
                allow[1] = Mathf.Max(allow[1], least);
            }
        }
    }

    /// <summary>
    /// What the summoner's exchanges share: which duelist summons (S) and which faces it (O), the beasts
    /// it borrows (Pack) and how they are posed, a bite that lands through the duel's own damage (Chip),
    /// a blow turned aside, a beast broken.
    /// </summary>
    internal abstract class PactExchange : Exchange
    {
        /// <summary>One borrowed beast and where its part of the choreography takes it.</summary>
        protected sealed class Slot
        {
            public SpiritBeast B;
            public Vector2 From, To, Home;
            public float At;
            public int St;
            public bool Struck;

            public bool Ok => B != null && B.Valid && B.Puppet && B.Spirit != null && B.Spirit.Valid && !B.Spirit.Leaving;
        }

        protected bool SA;
        protected Duelist S, O;
        /// <summary>Where the summoner and the other stood, and where the exchange stands them.</summary>
        protected Vector2 S0, O0, SS, OS;
        protected Hue H;
        protected int Lv = 1;
        protected Clash C;
        protected readonly List<Slot> Pack = new List<Slot>();
        private bool _released;
        private float _jolt;

        protected abstract float Base { get; }

        /// <summary>The summoner's tier this exchange asks for.</summary>
        protected virtual Tier Needs => Tier.Novice;

        public override Form Forms => Form.Clone | Form.Ki;

        protected Tier CallerTier => SA ? D.TA : D.TB;

        protected bool SWins => !C.Even && C.AWins == SA;

        protected bool OWins => !C.Even && C.AWins != SA;

        protected bool Crush => C.Kind == ClashKind.Overwhelm;

        /// <summary>From the other toward the summoner, along the ground.</summary>
        protected Vector2 ToS => (SS - OS).sqrMagnitude > 1e-4f ? (SS - OS).normalized : Vector2.left;

        private bool Can(Actor a, Tier t)
        {
            return PactDuels.Summoner(a) && t >= Needs;
        }

        public override float Weight()
        {
            return Can(D.A, D.TA) || Can(D.B, D.TB) ? Base : 0f;
        }

        /// <summary>Picks the summoner (one of two summoners at random) and stands the two 'gap' apart.</summary>
        protected bool Choose(float gap)
        {
            bool a = Can(D.A, D.TA), b = Can(D.B, D.TB);
            if (!a && !b)
            {
                return false;
            }
            SA = a && (!b || Random.value < 0.5f);
            if (!DuelGeo.Stance(A0, B0, gap, out Vector2 sa, out Vector2 sb) && !DuelGeo.Stance(A0, B0, gap * 0.7f, out sa, out sb))
            {
                return false;
            }
            S0 = SA ? A0 : B0;
            O0 = SA ? B0 : A0;
            SS = SA ? sa : sb;
            OS = SA ? sb : sa;
            return true;
        }

        public override void Start()
        {
            S = SA ? P : Q;
            O = SA ? Q : P;
            Lv = Mathf.Clamp(S.Lv, 1, 3);
            H = Hue.For(S.A, School.SpiritPact, Lv);
            Begin();
        }

        protected abstract void Begin();

        protected abstract void Play(float dt);

        /// <summary>Let go of whatever sprites it holds.</summary>
        protected virtual void Drop()
        {
        }

        protected sealed override void Tick(float dt)
        {
            foreach (Slot sl in Pack)
            {
                if (sl.Ok)
                {
                    sl.B.Keep();
                }
            }
            _jolt -= dt;
            Play(dt);
            if (_jolt > 0f && O != null)
            {
                O.Pose.Nudge = Choreo.Tremble(T, 1.4f * _jolt / 0.12f);
            }
            if (Done)
            {
                Finish();
            }
        }

        public override void Abort()
        {
            Finish();
        }

        /// <summary>The beasts go hunting the other at once, the sprites are let go.</summary>
        private void Finish()
        {
            if (_released)
            {
                return;
            }
            _released = true;
            foreach (Slot sl in Pack)
            {
                if (sl.Ok)
                {
                    sl.B.Free(O != null ? O.A : null);
                }
            }
            Pack.Clear();
            try
            {
                Drop();
            }
            catch (System.Exception e)
            {
                SakugaMod.Report("pact duel drop", e);
            }
        }

        // ---------------------------------------------------------------------------- the pack --

        /// <summary>Takes up to 'want' of its beasts in the world, nearest first (one far behind blinks to its side).</summary>
        protected void Borrow(int want)
        {
            List<Spirit> mine = new List<Spirit>();
            foreach (Spirit s in Spirits.All)
            {
                if (s.Owner == S.A && s.OwnerAlive && s.Tag is PactBond && s.Valid && !s.Leaving)
                {
                    mine.Add(s);
                }
            }
            Vector2 at = S.Pose.Ground;
            mine.Sort((x, y) => (x.A.current_position - at).sqrMagnitude.CompareTo((y.A.current_position - at).sqrMagnitude));
            foreach (Spirit s in mine)
            {
                if (Pack.Count >= want)
                {
                    break;
                }
                SpiritBeast b = SpiritBeast.Take(s);
                if (b == null)
                {
                    continue;
                }
                if ((b.Pose.Ground - SS).sqrMagnitude > 36f)
                {
                    b.BlinkTo(Combat.Clamp(SS + ToS * -1.2f * K + new Vector2(0f, (Pack.Count % 2 == 0 ? 0.8f : -0.8f) * K)));
                }
                Pack.Add(new Slot { B = b, From = b.Pose.Ground, Home = b.Pose.Ground });
            }
        }

        /// <summary>Calls up to 'n' new beasts out of pact circles at 'spots' (as many as it has room for). How many came.</summary>
        protected int Call(int n, List<Vector2> spots)
        {
            n = Mathf.Min(n, Pact.Room(S.A));
            int made = 0;
            for (int i = 0; i < spots.Count && made < n; i++)
            {
                SummonKind kind = PactDuels.KindFor(CallerTier, Pack.Count);
                SummonCast.Gate(spots[i], Px, K * Mathf.Sqrt(kind.Size), H);
                Spirit s = Pact.Summon(S.A, kind, spots[i], Lv);
                SpiritBeast b = s != null ? SpiritBeast.Take(s) : null;
                if (b == null)
                {
                    continue;
                }
                Pack.Add(new Slot { B = b, From = b.Pose.Ground, Home = b.Pose.Ground });
                made++;
            }
            if (made > 0)
            {
                D.Sound("event:/SFX/UNIQUE/SpawnWhoosh");
            }
            return made;
        }

        /// <summary>Places at the summoner's back for the beasts that only watch (out of the fighters' way).</summary>
        protected List<Vector2> Behind(int n)
        {
            return Fan(SS, SS + (SS - OS), Mathf.Max(1, n), 1.3f * K, 1.1f);
        }

        /// <summary>'n' spots fanned out from 'from' toward 'toward', 'r' away.</summary>
        protected static List<Vector2> Fan(Vector2 from, Vector2 toward, int n, float r, float spread = 1.1f)
        {
            List<Vector2> list = new List<Vector2>(n);
            Vector2 d = toward - from;
            float baseAng = d.sqrMagnitude > 1e-4f ? Mathf.Atan2(d.y, d.x) : 0f;
            for (int i = 0; i < n; i++)
            {
                float off = n == 1 ? 0f : Mathf.Lerp(-spread, spread, i / (float)(n - 1));
                float ang = baseAng + off;
                list.Add(Combat.Clamp(from + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang) * 0.7f) * r));
            }
            return list;
        }

        /// <summary>A spot round the other at 'ang' radians from the way to the summoner, 'r' away (flattened like the ground).</summary>
        protected Vector2 Around(float ang, float r)
        {
            Vector2 u = ToS;
            float c = Mathf.Cos(ang), s = Mathf.Sin(ang);
            Vector2 d = new Vector2(u.x * c - u.y * s, u.x * s + u.y * c);
            return Combat.Clamp(OS + new Vector2(d.x, d.y * 0.7f) * r);
        }

        /// <summary>How close a beast stands to strike the other.</summary>
        protected float Reach(Slot sl)
        {
            return (0.55f + 0.25f * sl.B.Scale) * K;
        }

        protected int Alive
        {
            get
            {
                int n = 0;
                foreach (Slot sl in Pack)
                {
                    if (sl.Ok)
                    {
                        n++;
                    }
                }
                return n;
            }
        }

        /// <summary>The biggest beast it has here (null: none left).</summary>
        protected Slot Biggest()
        {
            Slot best = null;
            foreach (Slot sl in Pack)
            {
                if (sl.Ok && (best == null || sl.B.Scale > best.B.Scale))
                {
                    best = sl;
                }
            }
            return best;
        }

        // ---------------------------------------------------------------------------- beast poses --

        protected static void FaceB(SpiritBeast b, Vector2 at)
        {
            float dx = at.x - b.Pose.Ground.x;
            if (Mathf.Abs(dx) > 0.03f)
            {
                b.Pose.FaceRight = dx > 0f;
            }
        }

        /// <summary>Standing (hovering) at 'at', facing 'look'.</summary>
        protected static void Stand(Slot sl, Vector2 at, Vector2 look)
        {
            SpiritBeast b = sl.B;
            b.Pose.Ground = at;
            b.Pose.Height = b.Hover;
            b.Pose.Rot = 0f;
            b.Pose.SX = b.Pose.SY = b.Scale;
            FaceB(b, look);
        }

        /// <summary>Gathering itself to spring: low, leaning back.</summary>
        protected static void Crouch(Slot sl, float amt, Vector2 look)
        {
            SpiritBeast b = sl.B;
            b.Pose.Height = b.Hover * (1f - amt);
            b.Pose.Rot = -7f * amt;
            b.Pose.SX = b.Scale * (1f + 0.08f * amt);
            b.Pose.SY = b.Scale * (1f - 0.12f * amt);
            FaceB(b, look);
        }

        /// <summary>A glide from 'from' to 'to' at progress k (leaning into it, afterimages), then facing 'look'.</summary>
        protected void Glide(Slot sl, Vector2 from, Vector2 to, float k, Vector2 look)
        {
            SpiritBeast b = sl.B;
            k = Mathf.Clamp01(k);
            b.Pose.Ground = Vector2.Lerp(from, to, Anim.OutCubic(k));
            float lean = Mathf.Sin(Mathf.PI * k);
            b.Pose.Rot = 10f * lean;
            b.Pose.SX = b.Scale * (1f + 0.06f * lean);
            b.Pose.SY = b.Scale * (1f - 0.05f * lean);
            b.Pose.Height = b.Hover;
            if (k < 0.85f && (to - from).sqrMagnitude > 0.01f)
            {
                b.Pose.FaceRight = to.x >= from.x;
            }
            else
            {
                FaceB(b, look);
            }
            if (lean > 0.45f && Vis && ((int)(T * 40f) & 1) == 0)
            {
                b.Ghost(0.18f, 0.45f);
            }
        }

        /// <summary>A pounce from 'from' to 'to' at progress k, 'apex' tiles high at its top.</summary>
        protected void Pounce(Slot sl, Vector2 from, Vector2 to, float k, float apex)
        {
            SpiritBeast b = sl.B;
            k = Mathf.Clamp01(k);
            b.Pose.Ground = Vector2.Lerp(from, to, Anim.OutQuad(k));
            b.Pose.Height = b.Hover + apex * 4f * k * (1f - k);
            b.Pose.Rot = 16f - 20f * k;
            b.Pose.SX = b.Scale * 1.12f;
            b.Pose.SY = b.Scale * 0.92f;
            if ((to - from).sqrMagnitude > 0.0004f)
            {
                b.Pose.FaceRight = to.x >= from.x;
            }
            if (Vis && ((int)(T * 60f) & 1) == 0)
            {
                b.Ghost(0.16f, 0.55f);
            }
        }

        /// <summary>Thrown back from 'from' to 'to' at progress k (tumbling a little).</summary>
        protected static void Thrown(Slot sl, Vector2 from, Vector2 to, float k)
        {
            SpiritBeast b = sl.B;
            k = Mathf.Clamp01(k);
            b.Pose.Ground = Vector2.Lerp(from, to, Anim.OutCubic(k));
            b.Pose.Height = b.Hover + 0.35f * Mathf.Sin(Mathf.PI * k);
            b.Pose.Rot = -25f * Mathf.Sin(Mathf.PI * k);
            b.Pose.SX = b.Scale;
            b.Pose.SY = b.Scale;
        }

        // ---------------------------------------------------------------------------- blows --

        /// <summary>A beast's bite or maul lands on the other (the duel's own chip: never more than the duel allows).</summary>
        protected void Bite(Slot sl, float chip, bool heavy)
        {
            if (!sl.Ok)
            {
                return;
            }
            Vector2 at = O.BodyPos();
            sl.B.Rake(at, at - sl.B.BodyPos(), heavy ? 1.7f : 1f);
            if (chip > 0f)
            {
                D.Chip(S, O, chip, heavy);
            }
            D.Sound(heavy ? "event:/SFX/OTHER/Punch" : "event:/SFX/HIT/HitGeneric");
            _jolt = 0.12f;
            if (heavy)
            {
                Stop(0.06f);
            }
        }

        /// <summary>The other turns a beast aside with a swing (sparks between them).</summary>
        protected void Parry(Slot sl, int kind)
        {
            if (!sl.Ok)
            {
                return;
            }
            Face(O, sl.B.Pose.Ground);
            Slash(O, kind, 0.14f);
            Vector2 at = Vector2.Lerp(O.BodyPos(), sl.B.BodyPos(), 0.5f);
            if (Vis)
            {
                Fx.Glint(at, Px, 0.18f, Color.white, 1f);
                Kit.Sparks(at, Px, 5, 30f, 70f, Color.Lerp(Color.white, O.Pal.Core, 0.4f));
            }
            D.Sound("event:/SFX/HIT/HitGeneric");
        }

        /// <summary>
        /// The other has broken through the spirits: a dash at the summoner from 'from' at progress k (true once
        /// it lands: its blow goes through, 'chip', and the summoner is thrown back a step).
        /// </summary>
        protected bool Breach(Vector2 from, float k, ref float ghost, float dt, float chip, ref Knock ks)
        {
            Vector2 to = Combat.Clamp(SS - ToS * 0.9f * K);
            DashPose(O, from, to, Mathf.Clamp01(k));
            Trail(O, ref ghost, dt, 0.03f, 0.18f);
            Face(S, O.Pose.Ground);
            if (k < 1f)
            {
                return false;
            }
            Strike(O, S, chip, Crush);
            ks = Knock.Skid(SS, DuelGeo.Land(SS, ToS, 0.7f * K), 0.28f, -16f, 0.25f);
            Stop(0.06f);
            return true;
        }

        /// <summary>The other cuts a beast down: it bursts into its light and is gone.</summary>
        protected void Break(Slot sl)
        {
            if (!sl.Ok)
            {
                return;
            }
            if (Vis)
            {
                Vector2 at = sl.B.BodyPos();
                DuelFx.Starburst(at, Px, 0.6f * Mathf.Sqrt(sl.B.Scale), Color.white, sl.B.Spirit.Look.Edge, sl.B.Spirit.Look.Mote2, 0.12f);
                Fx.Glint(at, Px, 0.3f, Color.white, 1.3f);
            }
            Spirits.Burst(sl.B.Spirit, 1.6f);
            Spirits.Release(sl.B.Spirit, 0.12f);
            D.Sound("event:/SFX/HIT/HitGeneric");
        }

        /// <summary>The summoner calls on its pact: a sigil under its feet, the light gathering at its hand.</summary>
        protected void Command(float k, bool sigil)
        {
            float rise = Anim.OutQuad(Mathf.Clamp01(k));
            S.Pose.Rot = -8f * rise;
            S.Pose.SY = 1f + 0.05f * rise;
            S.Pose.SX = 1f - 0.03f * rise;
            S.Pose.Height = 0.08f * K * rise;
            if (sigil && Vis)
            {
                Fx.Spawn(ChoreoArt.Sigil(Mathf.RoundToInt(9f * K)), S.Pose.Ground, Px, 0.6f, FxLayer.Ground, 5)?
                    .Color(Fx.WithA(Color.white, 0.95f), Fx.WithA(H.Main, 0.85f), Fx.WithA(H.Edge, 0f));
                Fx.Glint(S.HeadPos(), Px, 0.3f, Color.white, 1.1f);
            }
            if (Vis && ((int)(T * 25f) & 1) == 0)
            {
                Vector2 hand = S.HeadPos() + new Vector2(S.Fwd * 1.5f * Px, 1f * Px);
                SchoolStyle.Gather(School.SpiritPact, hand, S.BodyPos(), S.Pose.Ground, Px, K, Mathf.Clamp01(k), H, O.A);
            }
        }

        /// <summary>Back to standing.</summary>
        protected static void Calm(Duelist m, float t, float phase)
        {
            Settle(m, t, phase);
            m.Pose.Height = 0f;
        }

        // ---------------------------------------------------------------------------- sprites --

        /// <summary>A sprite the exchange holds and steers (Kill it when done).</summary>
        protected static Particle Held(Sprite[] frames, Vector2 pos, float px, int order)
        {
            Particle p = Fx.Spawn(frames, pos, px, 999f, FxLayer.Top, order);
            if (p != null)
            {
                p.Held = true;
            }
            return p;
        }

        protected static Particle Held(Sprite s, Vector2 pos, float px, int order)
        {
            Particle p = Fx.Spawn(s, pos, px, 999f, FxLayer.Top, order);
            if (p != null)
            {
                p.Held = true;
            }
            return p;
        }

        protected static float Deg(Vector2 d)
        {
            return Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
        }

        /// <summary>Points a side-view sprite that heads right along 'deg' (mirrored, not upside down, going left).</summary>
        protected static void Aim(Particle p, float deg)
        {
            if (p == null)
            {
                return;
            }
            p.Rot = deg;
            float c = Mathf.Cos(deg * Mathf.Deg2Rad);
            p.SY = c < 0f ? -Mathf.Abs(p.SY) : Mathf.Abs(p.SY);
        }

        /// <summary>A soft shadow on the ground under something 'h' tiles up.</summary>
        protected void Shadow(Vector2 ground, float h, float size)
        {
            if (!Vis)
            {
                return;
            }
            int r = Mathf.Clamp(Mathf.RoundToInt(size), 1, 30);
            Particle s = Fx.Spawn(Art.Disk(r, Art.Ground, 0.6f), ground, Px, 0.05f, FxLayer.Ground, 3);
            s?.Color(new Color(0f, 0f, 0f, Mathf.Clamp01(0.28f - 0.025f * h)));
        }

        /// <summary>A crooked bolt of light from the sky down to 'to'.</summary>
        protected void Bolt(Vector2 to, float height, Color c)
        {
            if (!Vis)
            {
                return;
            }
            Vector2 from = to + new Vector2(Random.Range(-0.6f, 0.6f) * K, height);
            Vector2 prev = from;
            for (int i = 1; i <= 4; i++)
            {
                Vector2 p = Vector2.Lerp(from, to, i / 4f) + (i < 4 ? new Vector2(Random.Range(-0.35f, 0.35f) * K, 0f) : Vector2.zero);
                Kit.Line(prev, p, Px, 0.12f, 1, FxLayer.Top, 26, Color.white, Fx.WithA(c, 0.8f), Fx.WithA(c, 0f));
                prev = p;
            }
            Fx.Glint(to, Px, 0.15f, Color.white, 0.9f);
        }
    }

    /// <summary>
    /// The celestial serpent's body for the duel: a head steered by its exchange, and the body and tail
    /// laid along the way the head has come (so it coils where the head circled).
    /// </summary>
    internal sealed class SerpentRig
    {
        public static readonly Color Gold = new Color(1f, 0.9f, 0.55f, 1f);
        public static readonly Color GoldEdge = new Color(1f, 0.7f, 0.3f, 1f);

        private readonly Particle _head, _tail;
        private readonly Particle[] _seg;
        private readonly List<Vector3> _trail = new List<Vector3>(512);
        private readonly float _px, _spacing, _size;
        private float _spark;
        public float Alpha = 1f;
        /// <summary>The head: ground x, y and height.</summary>
        public Vector3 Head;
        public Vector2 Dir = Vector2.right;

        /// <summary>'size': its pixels this many times the world's (the hazard's serpent is 1.7; a duel's coil reads better smaller).</summary>
        public SerpentRig(Vector3 at, int segments, float px, float k, float size = 1.6f)
        {
            _px = px;
            _size = size;
            _spacing = 0.4f * Mathf.Max(1f, k) * size / 1.6f;
            Vector2 p = new Vector2(at.x, at.y + at.z);
            _head = Hold(PactArt.SerpentHead, p, px * size, 40);
            _seg = new Particle[segments];
            for (int i = 0; i < segments; i++)
            {
                int r = Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(6f, 2.5f, i / (float)segments)), 2, 8);
                _seg[i] = Hold(PactArt.Segment(r), p, px * size, 39 - Mathf.Min(i, 30));
            }
            _tail = Hold(PactArt.SerpentTail, p, px * size * 0.88f, 8);
            Head = at;
            for (int i = 0; i < 3; i++)
            {
                _trail.Add(at);
            }
        }

        private static Particle Hold(Sprite s, Vector2 pos, float px, int order)
        {
            Particle p = Fx.Spawn(s, pos, px, 999f, FxLayer.Top, order);
            if (p != null)
            {
                p.Held = true;
                p.Color(Fx.WithA(Gold, 0f));
            }
            return p;
        }

        /// <summary>The head moves on to 'to' (ground x, y, height).</summary>
        public void Move(Vector3 to)
        {
            Vector2 d = new Vector2(to.x - Head.x, to.y + to.z - Head.y - Head.z);
            if (d.sqrMagnitude > 1e-6f)
            {
                Dir = d;
            }
            Head = to;
            _trail.Insert(0, to);
            if (_trail.Count > 600)
            {
                _trail.RemoveAt(_trail.Count - 1);
            }
        }

        /// <summary>Lays the body along the trail (call once a frame after Move).</summary>
        public void Paint(bool vis)
        {
            Vector2 head = new Vector2(Head.x, Head.y + Head.z);
            if (_head != null)
            {
                _head.Pos = head;
                Aim(_head, Mathf.Atan2(Dir.y, Dir.x) * Mathf.Rad2Deg);
                _head.Color(Fx.WithA(Color.Lerp(Gold, Color.white, 0.35f), Alpha));
            }
            float acc = 0f;
            int ti = 0;
            Vector3 prev = _trail[0];
            for (int i = 0; i <= _seg.Length; i++)
            {
                float want = _spacing * (i + 1.3f);
                while (ti + 1 < _trail.Count && acc + Vector2.Distance(_trail[ti], _trail[ti + 1]) < want)
                {
                    acc += Vector2.Distance(_trail[ti], _trail[ti + 1]);
                    ti++;
                }
                Vector3 p = ti < _trail.Count ? _trail[ti] : prev;
                Vector3 q = ti + 1 < _trail.Count ? _trail[ti + 1] : p;
                Vector2 pos = new Vector2(p.x, p.y + p.z);
                Vector2 dir = new Vector2(p.x - q.x, p.y + p.z - q.y - q.z);
                Particle s = i < _seg.Length ? _seg[i] : _tail;
                if (s != null)
                {
                    s.Pos = pos;
                    if (dir.sqrMagnitude > 1e-6f)
                    {
                        if (i < _seg.Length)
                        {
                            Aim(s, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
                        }
                        else
                        {
                            s.Rot = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
                        }
                    }
                    float shade = Mathf.Lerp(1f, 0.82f, i / (float)_seg.Length);
                    s.Color(Fx.WithA(Gold * shade + new Color(0f, 0f, 0f, 1f), Alpha * 0.98f));
                }
                if (vis && i % 3 == 0 && p.z > 0.2f)
                {
                    int r = 4;
                    Particle sh = Fx.Spawn(Art.Disk(r, Art.Ground, 0.6f), new Vector2(p.x, p.y), _px, 0.05f, FxLayer.Ground, 3);
                    sh?.Color(new Color(0f, 0f, 0f, Mathf.Clamp01(0.26f - 0.025f * p.z) * Alpha));
                }
                prev = p;
            }
            _spark -= Time.deltaTime;
            if (vis && _spark <= 0f && Alpha > 0.5f)
            {
                _spark = 0.05f;
                Vector3 r = _trail[Random.Range(0, Mathf.Min(_trail.Count, 120))];
                Fx.Glint(new Vector2(r.x, r.y + r.z) + Random.insideUnitCircle * 0.4f, _px, 0.3f, Color.white, Random.Range(0.6f, 1.1f));
            }
        }

        /// <summary>A point somewhere along its body (bolts and glints).</summary>
        public Vector2 Along(float f)
        {
            int i = Mathf.Clamp(Mathf.RoundToInt(f * Mathf.Min(_trail.Count - 1, 160)), 0, _trail.Count - 1);
            Vector3 p = _trail[i];
            return new Vector2(p.x, p.y + p.z);
        }

        /// <summary>Glints all along it (it comes apart).</summary>
        public void Scatter(int n)
        {
            for (int i = 0; i < n; i++)
            {
                Fx.Glint(Along(Random.value) + Random.insideUnitCircle * 0.3f, _px, Random.Range(0.25f, 0.5f), Color.white, Random.Range(0.8f, 1.4f));
            }
        }

        public void Kill()
        {
            _head?.Kill();
            _tail?.Kill();
            foreach (Particle p in _seg)
            {
                p?.Kill();
            }
        }

        private static void Aim(Particle p, float deg)
        {
            p.Rot = deg;
            float c = Mathf.Cos(deg * Mathf.Deg2Rad);
            p.SY = c < 0f ? -Mathf.Abs(p.SY) : Mathf.Abs(p.SY);
        }
    }
}
