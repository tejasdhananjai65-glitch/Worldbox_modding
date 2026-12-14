using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Sakuga
{
    // =============================================================================== MUSTER ==

    /// <summary>
    /// THE MUSTER (a summoner's duel opens with it). The two square up; the summoner rises a hand-span
    /// on its pact, a sigil flares under it and its pack comes out of the light in a fan before it (the
    /// beasts it has glide into place, the rest are called out of pact circles), crouches, and rears up
    /// at the other all together. The other takes its guard.
    /// </summary>
    internal sealed class PactMuster : PactExchange
    {
        private const int Set_ = 0, Raise = 1, Roar = 2;
        private int _want;
        private List<Vector2> _fan;
        private bool _called;

        public override string Id => "pact_muster";

        public override bool Intense => false;

        protected override float Base => 0f;   // (only the duel's opening calls it: PactDuels.Open)

        public override bool Plan()
        {
            return Choose((D.Gods ? 6f : D.Grand ? 5.2f : 4.4f) * K);
        }

        protected override void Begin()
        {
            _want = Mathf.Clamp(Pact.Cap(S.A), 1, 5);
            Borrow(_want);
            _fan = Fan(SS, OS, _want, (1.3f + 0.15f * _want) * K, 1.25f);
            for (int i = 0; i < Pack.Count; i++)
            {
                Pack[i].From = Pack[i].B.Pose.Ground;
                Pack[i].Home = _fan[Mathf.Min(i, _fan.Count - 1)];
            }
        }

        protected override void Play(float dt)
        {
            switch (Ph)
            {
                case Set_:
                    {
                        float k = Mathf.Clamp01(Pt / 0.2f);
                        Reposition(S, S0, SS, k, OS);
                        Reposition(O, O0, OS, k, SS);
                        FaceEach();
                        foreach (Slot sl in Pack)
                        {
                            if (sl.Ok)
                            {
                                Glide(sl, sl.From, sl.Home, k, OS);
                            }
                        }
                        if (k >= 1f)
                        {
                            Next(Raise);
                        }
                        break;
                    }
                case Raise:
                    {
                        float k = Mathf.Clamp01(Pt / 0.55f);
                        Command(k, Enter());
                        Guard(O, T, 0f, 1.1f);
                        Face(O, SS);
                        if (!_called && Pt >= 0.28f)
                        {
                            _called = true;
                            int have = Pack.Count;
                            if (have < _want && have < _fan.Count)
                            {
                                Call(_want - have, _fan.GetRange(have, _fan.Count - have));
                                for (int i = have; i < Pack.Count; i++)
                                {
                                    Pack[i].Home = Pack[i].B.Pose.Ground;
                                }
                            }
                        }
                        foreach (Slot sl in Pack)
                        {
                            if (sl.Ok)
                            {
                                Stand(sl, sl.Home, OS);
                                Crouch(sl, 0.45f * k, OS);
                            }
                        }
                        if (k >= 1f)
                        {
                            Next(Roar);
                        }
                        break;
                    }
                default:
                    {
                        float k = Mathf.Clamp01(Pt / 0.42f);
                        if (Enter())
                        {
                            foreach (Slot sl in Pack)
                            {
                                if (sl.Ok && Vis)
                                {
                                    SpiritLook look = sl.B.Spirit.Look;
                                    DuelFx.GroundRing(sl.B.Pose.Ground, Px, 1f, 10f * Mathf.Sqrt(sl.B.Scale) * K, 0.45f, 2, 1, Color.white, Fx.WithA(look.Edge, 0.8f), Fx.WithA(look.Mote2, 0f));
                                    Fx.Glint(sl.B.HeadPos(), Px, 0.3f, Color.white, 1f);
                                }
                            }
                            D.Sound("event:/SFX/UNIQUE/SpawnWhoosh");
                            Stop(0.05f);
                        }
                        // the pack rears up at the other, then stands
                        float rear = Mathf.Sin(Mathf.PI * k);
                        foreach (Slot sl in Pack)
                        {
                            if (!sl.Ok)
                            {
                                continue;
                            }
                            Stand(sl, sl.Home, OS);
                            sl.B.Pose.SY = sl.B.Scale * (1f + 0.16f * rear);
                            sl.B.Pose.SX = sl.B.Scale * (1f - 0.06f * rear);
                            sl.B.Pose.Rot = -12f * rear;
                            sl.B.Pose.Height = sl.B.Hover + 0.25f * K * rear;
                        }
                        Command(1f - k, false);
                        Guard(O, T, 0f, 1.25f);
                        if (k >= 1f)
                        {
                            Opens(S, Link.None);
                            Done = true;
                        }
                        break;
                    }
            }
        }
    }

    // ========================================================================== PACK ASSAULT ==

    /// <summary>
    /// PACK ASSAULT. The summoner stands back and points; its beasts crouch in a fan before it, then
    /// rush the other one after another, each from its own side (the fourth and later round its back).
    /// The clash rule: the summoner's way, every bite lands and the biggest beast leaps in last and mauls
    /// it off its feet; even, the other turns half of them aside and they circle it; the other's way, it
    /// turns every one aside, cuts the last one down when it overwhelms, and bursts out of the pack.
    /// </summary>
    internal sealed class PackAssault : PactExchange
    {
        private const int Set_ = 0, Order = 1, Rush = 2, Finale = 3, Fin = 4;
        private const float Dash = 0.15f, Back = 0.16f;
        private int _want;
        private float _gap;
        private Knock _ko, _ks;
        private Slot _big;
        private bool _mauled, _breached;
        private float _ghost;

        public override string Id => "pact_pack";

        protected override float Base => 3f;

        public override bool Plan()
        {
            return Choose((D.Gods ? 5.6f : D.Grand ? 4.8f : 4f) * K);
        }

        protected override void Begin()
        {
            _want = Mathf.Clamp(Pact.Cap(S.A), 1, 5);
            Borrow(_want);
            List<Vector2> fan = Fan(SS, OS, Mathf.Max(1, Pack.Count), 1.4f * K);
            for (int i = 0; i < Pack.Count; i++)
            {
                Pack[i].From = Pack[i].B.Pose.Ground;
                Pack[i].Home = fan[i];
            }
            _gap = D.Flow ? 0.1f : 0.15f;
        }

        /// <summary>Where each one comes at the other from, and when.</summary>
        private void Assign()
        {
            int n = Pack.Count;
            for (int i = 0; i < n; i++)
            {
                Slot sl = Pack[i];
                float ang = n == 1 ? 0f : Mathf.Lerp(-1.25f, 1.25f, Mathf.Min(i, 2) / (float)Mathf.Max(1, Mathf.Min(n, 3) - 1));
                if (i >= 3)
                {
                    ang = (i % 2 == 0 ? 1f : -1f) * (2.2f + 0.25f * (i - 3));
                }
                sl.To = Around(ang, Reach(sl));
                sl.At = i * _gap;
                sl.St = 0;
                sl.Struck = false;
            }
        }

        protected override void Play(float dt)
        {
            switch (Ph)
            {
                case Set_:
                    {
                        float k = Mathf.Clamp01(Pt / 0.2f);
                        Reposition(S, S0, SS, k, OS);
                        Reposition(O, O0, OS, k, SS);
                        FaceEach();
                        foreach (Slot sl in Pack)
                        {
                            if (sl.Ok)
                            {
                                Glide(sl, sl.From, sl.Home, k, OS);
                            }
                        }
                        if (k >= 1f)
                        {
                            Next(Order);
                        }
                        break;
                    }
                case Order:
                    {
                        float dur = Rest(0.45f) + 0.12f;
                        float k = Mathf.Clamp01(Pt / dur);
                        bool first = Enter();
                        Command(k, first);
                        if (first)
                        {
                            // a pack of two at least: the rest come out of the light now
                            int need = Mathf.Min(_want, Mathf.Max(2, Pack.Count)) - Pack.Count;
                            if (need > 0)
                            {
                                int had = Pack.Count;
                                Call(need, Fan(SS, OS, need, 1.9f * K, 0.7f));
                                for (int i = had; i < Pack.Count; i++)
                                {
                                    Pack[i].Home = Pack[i].From = Pack[i].B.Pose.Ground;
                                }
                            }
                        }
                        Guard(O, T, 0f, 1.2f);
                        Face(O, SS);
                        foreach (Slot sl in Pack)
                        {
                            if (sl.Ok)
                            {
                                Stand(sl, sl.Home, OS);
                                Crouch(sl, k, OS);
                            }
                        }
                        if (k >= 1f)
                        {
                            if (Alive == 0)
                            {
                                Opens(null, Link.None);
                                Done = true;
                                break;
                            }
                            C = D.Resolve(true);
                            Assign();
                            Next(Rush);
                        }
                        break;
                    }
                case Rush:
                    {
                        int n = Pack.Count;
                        bool all = true;
                        Slot coming = null;
                        for (int i = 0; i < n; i++)
                        {
                            Slot sl = Pack[i];
                            if (!sl.Ok)
                            {
                                continue;
                            }
                            float t = Pt - sl.At;
                            if (t < 0f)
                            {
                                Stand(sl, sl.Home, OS);
                                Crouch(sl, 1f, OS);
                                all = false;
                                continue;
                            }
                            if (t < Dash)
                            {
                                Pounce(sl, sl.Home, sl.To, t / Dash, 0.3f * K);
                                coming = sl;
                                all = false;
                                continue;
                            }
                            if (!sl.Struck)
                            {
                                sl.Struck = true;
                                Strike(sl, i, n);
                                sl.From = sl.To;
                                sl.Home = Combat.Clamp(OS + (sl.To - OS) * 1.7f);
                            }
                            if (t < Dash + Back)
                            {
                                Glide(sl, sl.From, sl.Home, (t - Dash) / Back, OS);
                                all = false;
                                continue;
                            }
                            Stand(sl, sl.Home, OS);
                        }
                        O.Pose.Ground = OS;
                        Guard(O, T, 0f, 1.3f);
                        if (coming != null)
                        {
                            Face(O, coming.B.Pose.Ground);
                        }
                        Command(1f, false);
                        if (all)
                        {
                            Next(Finale);
                        }
                        break;
                    }
                case Finale:
                    Final(dt);
                    break;
                default:
                    {
                        if (!_ks.Active || _ks.Step(S, dt))
                        {
                            Calm(S, Pt, 0f);
                        }
                        if (!_ko.Active || _ko.Step(O, dt))
                        {
                            Calm(O, Pt, 1f);
                        }
                        foreach (Slot sl in Pack)
                        {
                            if (sl.Ok)
                            {
                                Stand(sl, sl.Home, O.Pose.Ground);
                            }
                        }
                        if (Pt >= Rest(0.3f) && (!_ko.Active || _ko.T >= _ko.Dur) && (!_ks.Active || _ks.T >= _ks.Dur))
                        {
                            Done = true;
                        }
                        break;
                    }
            }
        }

        /// <summary>One beast reaches the other: a bite, or a blow turned aside (the last one cut down when the other overwhelms).</summary>
        private void Strike(Slot sl, int i, int n)
        {
            // (the bites share the exchange's worth: a pack of five bites no harder in all than a pack of two)
            if (SWins)
            {
                Bite(sl, (Crush ? 0.4f : 0.3f) / Mathf.Max(1, n), false);
            }
            else if (C.Even)
            {
                if (i % 2 == 1)
                {
                    Bite(sl, 0.15f / Mathf.Max(1, n / 2), false);
                }
                else
                {
                    Parry(sl, i % 2);
                }
            }
            else
            {
                Parry(sl, i % 2);
                if (Crush && i == n - 1 && n > 1)
                {
                    Break(sl);
                }
            }
        }

        private void Final(float dt)
        {
            if (Enter())
            {
                _big = Biggest();
                if (_big != null)
                {
                    _big.From = _big.B.Pose.Ground;
                    Vector2 d = _big.From - OS;
                    _big.To = Combat.Clamp(OS + (d.sqrMagnitude > 1e-4f ? d.normalized : ToS) * Reach(_big) * 0.75f);
                }
                if (OWins)
                {
                    // the other bursts out of the pack: a ring that throws them all back
                    if (Vis)
                    {
                        Fx.Ring(O.BodyPos(), Px, 0.35f, 2f, 22f * K, 3, 1, FxLayer.Top, 18, 1f, 2f, Color.white, Fx.WithA(O.Pal.Core, 0.8f), Fx.WithA(O.Pal.Edge, 0f));
                        Kit.DustRing(OS, Px, Combat.TileAt(OS), 6, 30f, 0.45f, K);
                    }
                    Slash(O, 2, 0.2f);
                    foreach (Slot sl in Pack)
                    {
                        if (sl.Ok)
                        {
                            sl.From = sl.B.Pose.Ground;
                            Vector2 d = sl.From - OS;
                            sl.Home = Combat.Clamp(OS + (d.sqrMagnitude > 1e-4f ? d.normalized : -ToS) * 1.9f * K);
                        }
                    }
                    D.Sound("event:/SFX/HIT/HitGeneric");
                    Stop(0.05f);
                }
            }
            Command(1f, false);
            if (SWins && _big != null && _big.Ok)
            {
                // the biggest leaps in last and mauls it off its feet
                float k = Mathf.Clamp01(Pt / 0.2f);
                if (!_mauled)
                {
                    Pounce(_big, _big.From, _big.To, k, 0.9f * K);
                    Guard(O, T, 0f, 1.3f);
                    Face(O, _big.B.Pose.Ground);
                }
                if (k >= 1f && !_mauled)
                {
                    _mauled = true;
                    Bite(_big, Crush ? 0.35f : 0.25f, true);
                    Vector2 away = OS - _big.To;
                    Vector2 dest = DuelGeo.Land(OS, away.sqrMagnitude > 1e-4f ? away.normalized : -ToS, 0.9f * K);
                    _ko = Knock.Skid(OS, dest, 0.3f, -18f, 0.25f);
                    Wreck(OS, 0.8f, L >= 3 ? 2 : 1, S);
                    if (Vis)
                    {
                        Kit.DustRing(OS, Px, Combat.TileAt(OS), 6, 26f, 0.4f, K);
                    }
                    _big.From = _big.To;
                    _big.Home = Combat.Clamp(_big.To + (_big.To - OS) * 0.6f);
                }
                if (_mauled)
                {
                    _ko.Step(O, dt);
                    Glide(_big, _big.From, _big.Home, (Pt - 0.2f) / 0.2f, O.Pose.Ground);
                    Trail(O, ref _ghost, dt, 0.04f, 0.2f);
                }
                foreach (Slot sl in Pack)
                {
                    if (sl.Ok && sl != _big)
                    {
                        Stand(sl, sl.Home, O.Pose.Ground);
                    }
                }
                if (_mauled && Pt >= 0.55f)
                {
                    Opens(S, Link.Close);
                    Next(Fin);
                }
            }
            else if (OWins)
            {
                // out of the pack, and straight through to the summoner
                float k = Mathf.Clamp01(Pt / 0.3f);
                foreach (Slot sl in Pack)
                {
                    if (sl.Ok)
                    {
                        Thrown(sl, sl.From, sl.Home, k);
                    }
                }
                if (Pt < 0.2f)
                {
                    Guard(O, T, 0f, 1f);
                }
                else if (!_breached && Breach(OS, (Pt - 0.2f) / 0.16f, ref _ghost, dt, Crush ? 0.55f : 0.4f, ref _ks))
                {
                    _breached = true;
                }
                if (_breached)
                {
                    _ks.Step(S, dt);
                    if (k >= 1f)
                    {
                        Opens(O, Link.Close);
                        Next(Fin);
                    }
                }
            }
            else
            {
                // even (or nothing left to maul with): they circle it, snarling, the other on guard
                float k = Mathf.Clamp01(Pt / Rest(0.35f));
                foreach (Slot sl in Pack)
                {
                    if (sl.Ok)
                    {
                        Stand(sl, sl.Home, OS);
                        sl.B.Pose.Rot = -6f * Mathf.Sin(T * 9f + sl.At * 7f);
                    }
                }
                Guard(O, T, 0f, 1.3f);
                if (k >= 1f)
                {
                    Opens(null, Link.None);
                    Next(Fin);
                }
            }
        }
    }

    // ============================================================================== GUARDIAN ==

    /// <summary>
    /// THE GUARDIAN. The other charges the summoner; halfway there its toughest beast blinks in front of
    /// it and braces, and the blow lands on the beast (when the other overwhelms, it cuts the guardian
    /// down and its blade reaches the summoner, glancing). Then the rest of the pack falls on the other's
    /// flanks: the summoner's way, they maul it and throw it back; even, it vaults out of their jaws; the
    /// other's way, it turns them aside.
    /// </summary>
    internal sealed class GuardianWall : PactExchange
    {
        private const int Set_ = 0, Wind = 1, Charge = 2, Block = 3, Counter = 4, Fin = 5;
        private Slot _guard;
        private Vector2 _oTo, _wall, _oEnd;
        private bool _blinked, _broke, _landed;
        private Knock _ko, _ks;
        private float _ghost;

        public override string Id => "pact_guard";

        public override Form Forms => Form.Clone | Form.Guard | Form.Counter;

        protected override float Base => 2f;

        public override bool Plan()
        {
            return Choose((D.Grand ? 4f : 3.4f) * K);
        }

        protected override void Begin()
        {
            Borrow(Mathf.Clamp(Pact.Cap(S.A), 1, 4));
            foreach (Slot sl in Pack)
            {
                if (sl.Ok && (_guard == null || sl.B.Bond.Kind.Tough > _guard.B.Bond.Kind.Tough))
                {
                    _guard = sl;
                }
            }
            _wall = Combat.Clamp(SS - ToS * 0.65f * K);
            _oTo = Combat.Clamp(_wall - ToS * 0.75f * K);
            List<Vector2> flank = Fan(SS, OS, Mathf.Max(1, Pack.Count), 1.2f * K, 1.5f);
            for (int i = 0; i < Pack.Count; i++)
            {
                Pack[i].From = Pack[i].B.Pose.Ground;
                Pack[i].Home = flank[i];
            }
        }

        protected override void Play(float dt)
        {
            switch (Ph)
            {
                case Set_:
                    {
                        float k = Mathf.Clamp01(Pt / 0.18f);
                        Reposition(S, S0, SS, k, OS);
                        Reposition(O, O0, OS, k, SS);
                        FaceEach();
                        foreach (Slot sl in Pack)
                        {
                            if (sl.Ok)
                            {
                                Glide(sl, sl.From, sl.Home, k, OS);
                            }
                        }
                        if (k >= 1f)
                        {
                            if (_guard == null)
                            {
                                // nothing to stand guard: one comes out of the light right in front of it
                                int had = Pack.Count;
                                Call(1, new List<Vector2> { _wall });
                                if (Pack.Count > had)
                                {
                                    _guard = Pack[had];
                                    _guard.Home = _guard.B.Pose.Ground;
                                }
                            }
                            Next(Wind);
                        }
                        break;
                    }
                case Wind:
                    {
                        // the other gathers itself for the charge
                        float k = Mathf.Clamp01(Pt / Rest(0.25f));
                        O.Pose.Rot = -8f * k;
                        O.Pose.SX = 1f + 0.08f * k;
                        O.Pose.SY = 1f - 0.1f * k;
                        Face(O, SS);
                        Command(0.4f * k, false);
                        Idle();
                        if (k >= 1f)
                        {
                            D.Sound("event:/SFX/UNIQUE/SpawnWhoosh");
                            Next(Charge);
                        }
                        break;
                    }
                case Charge:
                    {
                        float k = Mathf.Clamp01(Pt / 0.16f);
                        DashPose(O, OS, _oTo, k);
                        Trail(O, ref _ghost, dt, 0.03f, 0.18f);
                        Command(0.4f + 0.6f * k, false);
                        if (!_blinked && k >= 0.4f && _guard != null && _guard.Ok)
                        {
                            _blinked = true;
                            _guard.B.BlinkTo(_wall);
                            _guard.Home = _wall;
                        }
                        Idle();
                        if (k >= 1f)
                        {
                            Next(Block);
                        }
                        break;
                    }
                case Block:
                    {
                        if (Enter())
                        {
                            C = D.Resolve(true);
                            Slash(O, 0, 0.16f);
                            if (_guard != null && _guard.Ok)
                            {
                                Meet((O.BodyPos() + _guard.B.BodyPos()) * 0.5f, 0.6f * K, C, 6);
                                if (Vis)
                                {
                                    Fx.Ring(_guard.B.BodyPos(), Px, 0.3f, 2f, 10f * K, 2, 1, FxLayer.Top, 18, 1f, 2f, Color.white, Fx.WithA(_guard.B.Spirit.Look.Edge, 0.8f), Fx.WithA(_guard.B.Spirit.Look.Mote2, 0f));
                                }
                                if (OWins && Crush)
                                {
                                    // it cuts through the guardian; the blade reaches the summoner, glancing
                                    _broke = true;
                                    Break(_guard);
                                    Strike(O, S, 0.5f, true);
                                    _ks = Knock.Skid(SS, DuelGeo.Land(SS, ToS, 0.6f * K), 0.25f, -14f, 0.2f);
                                }
                                else
                                {
                                    _guard.From = _wall;
                                    _guard.To = Combat.Clamp(_wall + ToS * 0.25f * K);
                                }
                            }
                            else
                            {
                                // no guardian came: the summoner takes it
                                _broke = true;
                                Strike(O, S, 0.45f, false);
                                _ks = Knock.Skid(SS, DuelGeo.Land(SS, ToS, 0.6f * K), 0.25f, -14f, 0.2f);
                            }
                            Stop(0.07f);
                        }
                        float k = Mathf.Clamp01(Pt / 0.22f);
                        if (_guard != null && _guard.Ok)
                        {
                            // braced, skidding back a hand's width
                            Glide(_guard, _guard.From, _guard.To, k, _oTo);
                            _guard.B.Pose.SX = _guard.B.Scale * Mathf.Lerp(1.16f, 1f, k);
                            _guard.B.Pose.SY = _guard.B.Scale * Mathf.Lerp(0.84f, 1f, k);
                            _guard.B.Pose.Rot = Mathf.Lerp(-12f, 0f, k);
                        }
                        if (_ks.Active)
                        {
                            _ks.Step(S, dt);
                        }
                        else
                        {
                            Command(1f, false);
                        }
                        O.Pose.Ground = _oTo;
                        Guard(O, T, 0f, 1f);
                        Idle(true);
                        if (k >= 1f)
                        {
                            if (_broke)
                            {
                                Opens(O, Link.Close);
                                Next(Fin);
                            }
                            else
                            {
                                Plan2();
                                Next(Counter);
                            }
                        }
                        break;
                    }
                case Counter:
                    Strikes(dt);
                    break;
                default:
                    {
                        if (!_ks.Active || _ks.Step(S, dt))
                        {
                            Calm(S, Pt, 0f);
                        }
                        if (!_ko.Active || _ko.Step(O, dt))
                        {
                            Calm(O, Pt, 1f);
                        }
                        foreach (Slot sl in Pack)
                        {
                            if (sl.Ok)
                            {
                                Stand(sl, sl.Home, O.Pose.Ground);
                            }
                        }
                        if (Pt >= Rest(0.3f) && (!_ko.Active || _ko.T >= _ko.Dur) && (!_ks.Active || _ks.T >= _ks.Dur))
                        {
                            Done = true;
                        }
                        break;
                    }
            }
        }

        /// <summary>The pack waits on its flanks, crouched.</summary>
        private void Idle(bool tense = false)
        {
            foreach (Slot sl in Pack)
            {
                if (sl.Ok && sl != _guard)
                {
                    Stand(sl, sl.Home, O.Pose.Ground);
                    Crouch(sl, tense ? 1f : 0.5f, O.Pose.Ground);
                }
            }
            if (_guard != null && _guard.Ok && !_blinked)
            {
                Stand(_guard, _guard.Home, O.Pose.Ground);
            }
        }

        /// <summary>The flankers' marks on the other's sides (the guardian bites from the front).</summary>
        private void Plan2()
        {
            int i = 0;
            foreach (Slot sl in Pack)
            {
                if (!sl.Ok)
                {
                    continue;
                }
                sl.From = sl.B.Pose.Ground;
                float side = i % 2 == 0 ? 1f : -1f;
                float ang = sl == _guard ? 0f : side * (1.35f + 0.3f * (i / 2));
                Vector2 u = ToS;
                float c = Mathf.Cos(ang), s = Mathf.Sin(ang);
                Vector2 d = new Vector2(u.x * c - u.y * s, u.x * s + u.y * c);
                sl.To = Combat.Clamp(_oTo + new Vector2(d.x, d.y * 0.7f) * Reach(sl));
                sl.At = sl == _guard ? 0.12f : 0.05f + 0.08f * i;
                sl.Struck = false;
                i++;
            }
            if (C.Even)
            {
                // it vaults back out of their jaws
                _oEnd = DuelGeo.Land(_oTo, -ToS, 1.1f * K);
                _ko = Knock.Fly(_oTo, _oEnd, 0.36f, 0.6f * K, ToS.x > 0f ? 300f : -300f, 0.2f);
            }
        }

        private void Strikes(float dt)
        {
            const float Leap = 0.15f;
            bool all = true;
            int n = 0, k = 0;
            foreach (Slot sl in Pack)
            {
                if (sl.Ok)
                {
                    n++;
                }
            }
            foreach (Slot sl in Pack)
            {
                if (!sl.Ok)
                {
                    continue;
                }
                float t = Pt - sl.At;
                if (t < 0f)
                {
                    Stand(sl, sl.B.Pose.Ground, _oTo);
                    Crouch(sl, 1f, _oTo);
                    all = false;
                    k++;
                    continue;
                }
                if (t < Leap)
                {
                    Pounce(sl, sl.From, sl.To, t / Leap, 0.35f * K);
                    all = false;
                    k++;
                    continue;
                }
                if (!sl.Struck)
                {
                    sl.Struck = true;
                    bool last = k == n - 1;
                    if (SWins)
                    {
                        Bite(sl, last ? 0.25f : 0.25f / Mathf.Max(1, n - 1), last);
                        if (last)
                        {
                            Vector2 dest = DuelGeo.Land(_oTo, -ToS, 0.9f * K);
                            _ko = Knock.Skid(_oTo, dest, 0.3f, -18f, 0.25f);
                            Wreck(_oTo, 0.7f, L >= 3 ? 2 : 1, S);
                        }
                    }
                    else if (C.Even)
                    {
                        if (Vis)
                        {
                            Fx.Glint(sl.B.BodyPos(), Px, 0.15f, Color.white, 0.8f);   // (snapping on air)
                        }
                    }
                    else
                    {
                        Parry(sl, k % 2);
                    }
                    sl.From = sl.To;
                    Vector2 d = sl.To - _oTo;
                    sl.Home = Combat.Clamp(_oTo + (d.sqrMagnitude > 1e-4f ? d.normalized : ToS) * 1.5f * K);
                }
                if (t < Leap + 0.16f)
                {
                    Glide(sl, sl.From, sl.Home, (t - Leap) / 0.16f, _oTo);
                    all = false;
                }
                else
                {
                    Stand(sl, sl.Home, O.Pose.Ground);
                }
                k++;
            }
            if (_ko.Active)
            {
                _ko.Step(O, dt);
            }
            else
            {
                O.Pose.Ground = _oTo;
                Guard(O, T, 0f, 1.2f);
            }
            Command(1f, false);
            if (all && Pt > 0.2f)
            {
                if (OWins && !_ks.Active)
                {
                    // the flankers turned aside, its riposte carries through to the summoner
                    Strike(O, S, 0.35f, false);
                    _ks = Knock.Skid(SS, DuelGeo.Land(SS, ToS, 0.6f * K), 0.25f, -14f, 0.2f);
                }
                Opens(SWins ? S : OWins ? O : null, SWins || OWins ? Link.Close : Link.None);
                Next(Fin);
            }
        }
    }

    // ============================================================================ BIND AND MAUL ==

    /// <summary>
    /// BIND AND MAUL (Experts and up). The pack circles the other; the summoner drops to a knee and
    /// slams its palm down: a sigil flares under the other and four chains of light burst out of the
    /// ground and hold it. The clash rule: the other's way, it tears the chains apart before a beast can
    /// reach it and throws them back; otherwise the beasts take turns biting it (twice round on the
    /// summoner's way) and then, the summoner's way, all leap at once in a great maul that breaks the
    /// chains and throws it down; even, it breaks free at the end.
    /// </summary>
    internal sealed class ChainMaul : PactExchange
    {
        private const int Set_ = 0, Slam = 1, Rise = 2, Maul = 3, Last = 4, Fin = 5;
        private readonly Vector2[] _anchor = new Vector2[4];
        private float _chain;
        private bool _broken, _slammed, _done, _breached;
        private int _rounds, _bites;
        private float _beat, _cycle, _ghost;
        private Knock _ko, _ks;

        public override string Id => "pact_chains";

        public override Form Forms => Form.Clone | Form.Grab | Form.Ground;

        protected override Tier Needs => Tier.Expert;

        protected override float Base => 2.2f;

        public override bool Plan()
        {
            return Choose((D.Grand ? 4.4f : 3.8f) * K);
        }

        protected override void Begin()
        {
            Borrow(Mathf.Clamp(Pact.Cap(S.A), 1, 4));
            Ring();
            for (int i = 0; i < 4; i++)
            {
                float a = (45f + 90f * i) * Mathf.Deg2Rad;
                _anchor[i] = Combat.Clamp(OS + new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.7f) * 1.15f * K);
            }
        }

        /// <summary>Their places in the ring round the other (evenly, the first on the summoner's side).</summary>
        private void Ring()
        {
            int n = Mathf.Max(1, Pack.Count);
            for (int i = 0; i < Pack.Count; i++)
            {
                Pack[i].From = Pack[i].B.Pose.Ground;
                Pack[i].Home = Around(Mathf.PI * 2f * i / n + 0.35f, 1.8f * K);
            }
        }

        protected override void Play(float dt)
        {
            switch (Ph)
            {
                case Set_:
                    {
                        float k = Mathf.Clamp01(Pt / 0.2f);
                        Reposition(S, S0, SS, k, OS);
                        Reposition(O, O0, OS, k, SS);
                        FaceEach();
                        foreach (Slot sl in Pack)
                        {
                            if (sl.Ok)
                            {
                                Glide(sl, sl.From, sl.Home, k, OS);
                            }
                        }
                        if (k >= 1f)
                        {
                            Next(Slam);
                        }
                        break;
                    }
                case Slam:
                    {
                        float k = Mathf.Clamp01(Pt / 0.3f);
                        // down to a knee, the palm slammed into the ground
                        float e = Anim.OutQuad(k);
                        S.Pose.Rot = 18f * e;
                        S.Pose.SY = 1f - 0.14f * e;
                        S.Pose.SX = 1f + 0.08f * e;
                        S.Pose.Height = 0f;
                        Guard(O, T, 0f, 1.1f);
                        Face(O, SS);
                        if (!_slammed && Pt >= 0.18f)
                        {
                            _slammed = true;
                            if (Vis)
                            {
                                Fx.Spawn(ChoreoArt.Sigil(Mathf.RoundToInt(11f * K)), OS, Px, 0.9f, FxLayer.Ground, 5)?
                                    .Color(Fx.WithA(Color.white, 0.95f), Fx.WithA(H.Main, 0.85f), Fx.WithA(H.Edge, 0f));
                                DuelFx.GroundRing(SS, Px, 1f, 8f * K, 0.35f, 2, 1, Color.white, Fx.WithA(H.Main, 0.8f), Fx.WithA(H.Edge, 0f));
                                Kit.DustRing(SS, Px, Combat.TileAt(SS), 5, 22f, 0.35f, K);
                            }
                            if (Pack.Count < 2)
                            {
                                int had = Pack.Count;
                                Call(2 - had, Fan(OS, SS, 2 - had, 1.8f * K, 2.4f));
                                for (int i = had; i < Pack.Count; i++)
                                {
                                    Pack[i].Home = Pack[i].From = Pack[i].B.Pose.Ground;
                                }
                            }
                            C = D.Resolve(true);
                            D.Sound("event:/SFX/HIT/HitGeneric");
                        }
                        StandAll();
                        if (k >= 1f)
                        {
                            Next(Rise);
                        }
                        break;
                    }
                case Rise:
                    {
                        float k = Mathf.Clamp01(Pt / 0.2f);
                        _chain = Anim.OutCubic(k);
                        O.Pose.Ground = OS;
                        Guard(O, T, 0f, 1.3f);
                        O.Pose.Nudge = Choreo.Tremble(T, 0.8f);
                        Kneel();
                        StandAll();
                        if (k >= 1f)
                        {
                            Stop(0.05f);
                            int alive = Alive;
                            _rounds = SWins ? 2 : 1;
                            _beat = D.Flow ? 0.1f : 0.14f;
                            _cycle = Mathf.Max(0.3f, alive * _beat);
                            _bites = Mathf.Max(1, alive * _rounds);
                            foreach (Slot sl in Pack)
                            {
                                sl.Struck = false;
                                sl.St = 0;
                            }
                            Next(Maul);
                        }
                        break;
                    }
                case Maul:
                    MaulTick(dt);
                    break;
                case Last:
                    LastTick(dt);
                    break;
                default:
                    {
                        _chain = 0f;
                        if (!_ks.Active || _ks.Step(S, dt))
                        {
                            Calm(S, Pt, 0f);
                        }
                        if (!_ko.Active || _ko.Step(O, dt))
                        {
                            Calm(O, Pt, 1f);
                        }
                        foreach (Slot sl in Pack)
                        {
                            if (sl.Ok)
                            {
                                Stand(sl, sl.Home, O.Pose.Ground);
                            }
                        }
                        if (Pt >= Rest(0.3f) && (!_ko.Active || _ko.T >= _ko.Dur) && (!_ks.Active || _ks.T >= _ks.Dur))
                        {
                            Done = true;
                        }
                        break;
                    }
            }
            if (_chain > 0f && !_broken)
            {
                Chains();
            }
        }

        private void Kneel()
        {
            S.Pose.Rot = 18f;
            S.Pose.SY = 0.86f;
            S.Pose.SX = 1.08f;
            S.Pose.Height = 0f;
        }

        private void StandAll()
        {
            foreach (Slot sl in Pack)
            {
                if (sl.Ok)
                {
                    Stand(sl, sl.Home, OS);
                    Crouch(sl, 0.6f, OS);
                }
            }
        }

        /// <summary>The beasts take turns: a leap in, the bite, back to the ring.</summary>
        private void MaulTick(float dt)
        {
            if (!_breached)
            {
                Kneel();
                O.Pose.Ground = OS;
                Guard(O, T, 0f, 1.35f);
                O.Pose.Nudge = Choreo.Tremble(T, 0.9f);
            }
            if (OWins)
            {
                // it tears the chains apart before a beast can reach it
                if (Pt >= 0.15f && !_broken)
                {
                    _broken = true;
                    Shatter();
                    foreach (Slot sl in Pack)
                    {
                        if (sl.Ok)
                        {
                            sl.From = sl.B.Pose.Ground;
                            Vector2 d = sl.From - OS;
                            sl.To = Combat.Clamp(OS + (d.sqrMagnitude > 1e-4f ? d.normalized : -ToS) * 2.4f * K);
                        }
                    }
                }
                if (_broken)
                {
                    float k = Mathf.Clamp01((Pt - 0.15f) / 0.3f);
                    foreach (Slot sl in Pack)
                    {
                        if (sl.Ok)
                        {
                            Thrown(sl, sl.From, sl.To, k);
                            sl.Home = sl.To;
                        }
                    }
                    // free, it goes straight for the summoner
                    if (!_breached && Breach(OS, (Pt - 0.25f) / 0.16f, ref _ghost, dt, Crush ? 0.5f : 0.4f, ref _ks))
                    {
                        _breached = true;
                    }
                    if (_breached)
                    {
                        _ks.Step(S, dt);
                    }
                    if (k >= 1f && _breached)
                    {
                        Opens(O, Link.Close);
                        Next(Fin);
                    }
                }
                else
                {
                    StandAll();
                }
                return;
            }
            const float In = 0.12f, Out = 0.12f;
            bool all = true;
            int i = 0;
            foreach (Slot sl in Pack)
            {
                if (!sl.Ok)
                {
                    continue;
                }
                int r = sl.St;   // (its round)
                float t0 = i * _beat + r * _cycle;
                float t = Pt - t0;
                i++;
                if (r >= _rounds)
                {
                    Stand(sl, sl.Home, OS);
                    continue;
                }
                all = false;
                if (t < 0f)
                {
                    Stand(sl, sl.Home, OS);
                    Crouch(sl, 0.8f, OS);
                    continue;
                }
                Vector2 d = sl.Home - OS;
                Vector2 bite = Combat.Clamp(OS + (d.sqrMagnitude > 1e-4f ? d.normalized : ToS) * Reach(sl));
                if (t < In)
                {
                    Pounce(sl, sl.Home, bite, t / In, 0.25f * K);
                    continue;
                }
                if (!sl.Struck)
                {
                    sl.Struck = true;
                    Bite(sl, (SWins ? 0.3f : 0.15f) / _bites, false);
                }
                if (t < In + Out)
                {
                    Glide(sl, bite, sl.Home, (t - In) / Out, OS);
                    continue;
                }
                sl.St++;
                sl.Struck = false;
                Stand(sl, sl.Home, OS);
            }
            if (all)
            {
                Next(Last);
            }
        }

        /// <summary>The summoner's way: the great maul, all at once. Even: the other breaks free.</summary>
        private void LastTick(float dt)
        {
            if (SWins)
            {
                float k = Mathf.Clamp01(Pt / 0.18f);
                foreach (Slot sl in Pack)
                {
                    if (!sl.Ok)
                    {
                        continue;
                    }
                    Vector2 d = sl.Home - OS;
                    Vector2 bite = Combat.Clamp(OS + (d.sqrMagnitude > 1e-4f ? d.normalized : ToS) * Reach(sl) * 0.8f);
                    if (!_done)
                    {
                        Pounce(sl, sl.Home, bite, k, 0.5f * K);
                    }
                    else
                    {
                        Glide(sl, bite, sl.Home, (Pt - 0.18f) / 0.2f, O.Pose.Ground);
                    }
                }
                if (k >= 1f && !_done)
                {
                    _done = true;
                    Slot big = Biggest();
                    if (big != null)
                    {
                        Bite(big, Crush ? 0.35f : 0.28f, true);
                    }
                    _broken = true;
                    Shatter();
                    if (Vis)
                    {
                        DuelFx.Starburst(O.BodyPos(), Px, 1.1f * K, Color.white, H.Main, H.Edge, 0.14f);
                    }
                    Wreck(OS, 0.9f, L >= 3 ? 2 : 1, S);
                    _ko = Knock.Skid(OS, DuelGeo.Land(OS, -ToS, 0.8f * K), 0.32f, -24f, 0.3f);
                }
                if (_done)
                {
                    _ko.Step(O, dt);
                }
                else
                {
                    O.Pose.Nudge = Choreo.Tremble(T, 1f);
                    Guard(O, T, 0f, 1.35f);
                }
                Kneel();
                if (_done && Pt >= 0.4f)
                {
                    Opens(S, Link.Down);
                    Next(Fin);
                }
                return;
            }
            // even: it gathers itself and the chains burst
            float g = Mathf.Clamp01(Pt / 0.25f);
            O.Pose.Nudge = Choreo.Tremble(T, 1.2f * (1f - g));
            O.Pose.SY = 1f - 0.12f * g;
            O.Pose.SX = 1f + 0.08f * g;
            if (g >= 1f && !_broken)
            {
                _broken = true;
                Shatter();
                foreach (Slot sl in Pack)
                {
                    if (sl.Ok)
                    {
                        sl.From = sl.B.Pose.Ground;
                        Vector2 d = sl.From - OS;
                        sl.To = Combat.Clamp(OS + (d.sqrMagnitude > 1e-4f ? d.normalized : -ToS) * 2.2f * K);
                    }
                }
            }
            if (_broken)
            {
                float k = Mathf.Clamp01((Pt - 0.25f) / 0.28f);
                foreach (Slot sl in Pack)
                {
                    if (sl.Ok)
                    {
                        Thrown(sl, sl.From, sl.To, k);
                        sl.Home = sl.To;
                    }
                }
                if (k >= 1f)
                {
                    Opens(null, Link.None);
                    Next(Fin);
                }
            }
            else
            {
                StandAll();
            }
            Kneel();
        }

        /// <summary>The four chains, from their anchors in the ground to the other's body (they grow out at first).</summary>
        private void Chains()
        {
            if (!Vis)
            {
                return;
            }
            Vector2 to = O.BodyPos();
            Sprite link = ChoreoArt.ChainLink();
            for (int c = 0; c < 4; c++)
            {
                Vector2 from = _anchor[c];
                Vector2 d = (to - from) * _chain;
                float len = d.magnitude;
                if (len < 0.05f)
                {
                    continue;
                }
                // a taut line of light under the links (it reads from far away), the links over it
                Kit.Line(from, from + d, Px, 0.05f, 2, FxLayer.Top, 17, Fx.WithA(Color.white, 0.85f), Fx.WithA(H.Main, 0.7f));
                float step = 3f * Px;
                int n = Mathf.Clamp(Mathf.CeilToInt(len / step), 1, 30);
                float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
                for (int i = 0; i <= n; i++)
                {
                    Particle p = Fx.Spawn(link, from + d * (i / (float)n), Px * 1.3f, 0.05f, FxLayer.Top, 18);
                    if (p == null)
                    {
                        return;
                    }
                    p.Rot = ang + (i % 2 == 0 ? 0f : 90f);
                    p.Color(Color.Lerp(Color.white, H.Main, 0.35f), Fx.WithA(H.Main, 0.85f));
                }
            }
        }

        /// <summary>The chains fly apart: glints along them and a ring of light off the other.</summary>
        private void Shatter()
        {
            _chain = 0f;
            if (Vis)
            {
                Vector2 to = O.BodyPos();
                foreach (Vector2 a in _anchor)
                {
                    for (int i = 1; i <= 3; i++)
                    {
                        Fx.Glint(Vector2.Lerp(a, to, i / 4f), Px, 0.3f, Color.white, 0.9f);
                    }
                }
                Fx.Ring(to, Px, 0.35f, 2f, 18f * K, 3, 1, FxLayer.Top, 18, 1f, 2f, Color.white, Fx.WithA(H.Main, 0.8f), Fx.WithA(H.Edge, 0f));
            }
            D.Sound("event:/SFX/HIT/HitGeneric");
            Stop(0.05f);
        }
    }

    // ============================================================================== SKY HUNT ==

    /// <summary>
    /// SKY HUNT (Adepts and up). The other leaps at the summoner through the air; the summoner throws
    /// up a hand, a sigil flares over it and a flight of spirit hawks pours out and meets the other in
    /// mid-air: they wheel round it and dart through it one after another, holding it up there. The clash
    /// rule: the summoner's way, they gather over it and spike it down into the ground; even, it cuts a few
    /// of them apart and drops to its feet; the other's way, it cuts through them all and dives on the
    /// summoner, its blow glancing.
    /// </summary>
    internal sealed class SkyHunt : PactExchange
    {
        private sealed class Hawk
        {
            public Particle P;
            public Vector2 Pos, Prev;
            public float Phase;
            public bool Gone;
        }

        private const int Set_ = 0, Leap = 1, Swarm = 2, Strikes = 3, Down = 4, Fin = 5;
        private static readonly Color Tint = new Color(0.72f, 1f, 0.9f, 0.92f);
        private readonly List<Hawk> _hawks = new List<Hawk>();
        private Vector2 _sky, _m, _land, _from;
        private float _h, _ghost, _spin;
        private int _passes, _pass;
        private bool _hit, _spiked;
        private Knock _ko, _ks;

        public override string Id => "pact_hawks";

        public override Form Forms => Form.Clone | Form.Aerial | Form.AntiAir;

        protected override Tier Needs => Tier.Adept;

        protected override float Base => 2f;

        public override bool Plan()
        {
            if (!Choose((D.Grand ? 3.8f : 3.2f) * K))
            {
                return false;
            }
            _h = (L <= 1 ? 1.6f : L == 2 ? 2f : 2.5f) * K + (D.Gods ? 0.5f : 0f);
            _m = Vector2.Lerp(OS, SS, 0.4f);
            return true;
        }

        private int Count => CallerTier >= Tier.God ? 7 : CallerTier >= Tier.Grandmaster ? 6 : CallerTier >= Tier.Master ? 5 : CallerTier >= Tier.Expert ? 4 : 3;

        protected override void Begin()
        {
            // the beasts on the ground watch, standing guard by their caller
            Borrow(Mathf.Clamp(Pact.Cap(S.A), 0, 3));
            List<Vector2> guard = Behind(Pack.Count);
            for (int i = 0; i < Pack.Count; i++)
            {
                Pack[i].From = Pack[i].B.Pose.Ground;
                Pack[i].Home = guard[i];
            }
        }

        private Vector2 OBody => O.BodyPos();

        protected override void Play(float dt)
        {
            switch (Ph)
            {
                case Set_:
                    {
                        float k = Mathf.Clamp01(Pt / 0.16f);
                        Reposition(S, S0, SS, k, OS);
                        Reposition(O, O0, OS, k, SS);
                        FaceEach();
                        Pack.ForEach(sl =>
                        {
                            if (sl.Ok)
                            {
                                Glide(sl, sl.From, sl.Home, k, OS);
                            }
                        });
                        if (k >= 1f)
                        {
                            Next(Leap);
                        }
                        break;
                    }
                case Leap:
                    {
                        float k = Mathf.Clamp01(Pt / 0.28f);
                        if (Enter())
                        {
                            if (Vis)
                            {
                                DuelFx.Puff(OS, Px, Combat.TileAt(OS), 3, 14f);
                            }
                            _sky = S.BodyPos() + new Vector2(0f, 1.7f * K);
                            if (Vis)
                            {
                                Particle s = Fx.Spawn(ChoreoArt.Sigil(Mathf.RoundToInt(8f * K)), _sky, Px, 0.7f, FxLayer.Top, 15);
                                if (s != null)
                                {
                                    s.Color(Fx.WithA(Color.white, 0f), Fx.WithA(Color.white, 0.95f), Fx.WithA(H.Main, 0.8f), Fx.WithA(H.Edge, 0f));
                                    s.Spin = 120f;
                                }
                            }
                            int n = Count;
                            float size = Px * 0.75f * (D.Gods ? 1.15f : 1f);
                            for (int i = 0; i < n; i++)
                            {
                                Hawk hk = new Hawk { Phase = i / (float)n * Mathf.PI * 2f, Pos = _sky + Random.insideUnitCircle * 0.3f };
                                hk.Prev = hk.Pos;
                                hk.P = Held(PactArt.Hawk, hk.Pos, size, 24 + i);
                                if (hk.P != null)
                                {
                                    hk.P.Fps = 12f;
                                    hk.P.Loop = true;
                                    hk.P.Color(Tint);
                                }
                                _hawks.Add(hk);
                            }
                            D.Sound("event:/SFX/UNIQUE/SpawnWhoosh");
                        }
                        float e = Anim.OutQuad(k);
                        O.Pose.Ground = Vector2.Lerp(OS, _m, e);
                        O.Pose.Height = _h * e;
                        O.Pose.SX = 1f - 0.08f * (1f - k);
                        O.Pose.SY = 1f + 0.1f * (1f - k);
                        O.Pose.Rot = 10f;
                        Face(O, SS);
                        Trail(O, ref _ghost, dt, 0.04f, 0.2f);
                        Command(k, false);
                        Guards();
                        foreach (Hawk hk in _hawks)
                        {
                            Fly(hk, _sky + new Vector2(Mathf.Cos(hk.Phase + T * 4f), Mathf.Sin(hk.Phase + T * 4f) * 0.5f) * 0.6f * K);
                        }
                        if (k >= 1f)
                        {
                            Next(Swarm);
                        }
                        break;
                    }
                case Swarm:
                    {
                        float k = Mathf.Clamp01(Pt / 0.22f);
                        if (Enter())
                        {
                            C = D.Resolve(true);
                            _passes = _hawks.Count + (SWins ? _hawks.Count / 2 : 0);
                        }
                        Hang();
                        Command(1f, false);
                        Guards();
                        foreach (Hawk hk in _hawks)
                        {
                            Vector2 orbit = Orbit(hk);
                            Vector2 ctrl = (_sky + orbit) * 0.5f + new Vector2(0f, 1.2f * K);
                            float e = Anim.OutCubic(k);
                            Vector2 p = (1f - e) * (1f - e) * _sky + 2f * (1f - e) * e * ctrl + e * e * orbit;
                            Fly(hk, p);
                        }
                        if (k >= 1f)
                        {
                            Next(Strikes);
                        }
                        break;
                    }
                case Strikes:
                    {
                        const float Every = 0.085f, Dart = 0.07f;
                        Hang();
                        Command(1f, false);
                        Guards();
                        int live = 0;
                        foreach (Hawk hk in _hawks)
                        {
                            if (!hk.Gone)
                            {
                                live++;
                            }
                        }
                        // which hawk is darting through it now (one pass at a time, round the flight)
                        int p = Mathf.FloorToInt(Pt / Every);
                        float into = Pt - p * Every;
                        Hawk darter = live > 0 && p < _passes ? Nth(p % live) : null;
                        foreach (Hawk hk in _hawks)
                        {
                            if (hk.Gone)
                            {
                                continue;
                            }
                            if (hk == darter && into < Dart)
                            {
                                Vector2 a = Orbit(hk);
                                Vector2 b = OBody + (OBody - a);
                                Fly(hk, Vector2.Lerp(a, b, into / Dart));
                                if (!_hit && into >= Dart * 0.5f)
                                {
                                    _hit = true;
                                    Pass(hk, p);
                                }
                            }
                            else
                            {
                                Fly(hk, Orbit(hk));
                            }
                        }
                        if (into >= Dart)
                        {
                            _hit = false;
                        }
                        if (p >= _passes || live == 0)
                        {
                            Next(Down);
                        }
                        break;
                    }
                case Down:
                    DownTick(dt);
                    break;
                default:
                    {
                        if (!_ko.Active || _ko.Step(O, dt))
                        {
                            Calm(O, Pt, 1f);
                        }
                        if (!_ks.Active || _ks.Step(S, dt))
                        {
                            Calm(S, Pt, 0f);
                        }
                        Guards();
                        Home(dt, Mathf.Clamp01(Pt / 0.35f));
                        if (Pt >= Mathf.Max(Rest(0.3f), 0.36f) && (!_ko.Active || _ko.T >= _ko.Dur) && (!_ks.Active || _ks.T >= _ks.Dur))
                        {
                            Done = true;
                        }
                        break;
                    }
            }
        }

        private Hawk Nth(int i)
        {
            foreach (Hawk hk in _hawks)
            {
                if (!hk.Gone && i-- == 0)
                {
                    return hk;
                }
            }
            return null;
        }

        /// <summary>The other held up in the air, trembling, turning to the hawks.</summary>
        private void Hang()
        {
            O.Pose.Ground = _m;
            O.Pose.Height = _h + 0.08f * K * Mathf.Sin(T * 7f);
            O.Pose.Rot = 6f * Mathf.Sin(T * 11f);
            O.Pose.SX = O.Pose.SY = 1f;
            O.Pose.Nudge = Choreo.Tremble(T, 0.5f);
        }

        private Vector2 Orbit(Hawk hk)
        {
            float ang = hk.Phase + T * 6.5f;
            return OBody + new Vector2(Mathf.Cos(ang) * 1f * K, Mathf.Sin(ang) * 0.6f * K);
        }

        private void Fly(Hawk hk, Vector2 to)
        {
            hk.Prev = hk.Pos;
            hk.Pos = to;
            if (hk.P == null)
            {
                return;
            }
            hk.P.Pos = to;
            Vector2 v = hk.Pos - hk.Prev;
            if (v.sqrMagnitude > 1e-6f)
            {
                Aim(hk.P, Deg(v));
            }
        }

        /// <summary>One hawk darts through the other: a cut of light, or it is cut out of the air.</summary>
        private void Pass(Hawk hk, int p)
        {
            Vector2 at = OBody;
            bool lands = SWins || C.Even && p % 2 == 1;
            if (lands)
            {
                if (Vis)
                {
                    Vector2 d = hk.Pos - hk.Prev;
                    Vector2 n = d.sqrMagnitude > 1e-6f ? d.normalized : Vector2.right;
                    Kit.Line(at - n * 0.6f * K, at + n * 0.6f * K, Px, 0.14f, 1, FxLayer.Top, 22, Color.white, Fx.WithA(H.Main, 0.8f), Fx.WithA(H.Edge, 0f));
                    Fx.HitSpark(at, Px, 2, n, 3);
                }
                D.Chip(S, O, SWins ? 0.25f / Mathf.Max(1, _passes) : 0.12f / Mathf.Max(1, _passes / 2), false);
                D.Sound("event:/SFX/HIT/HitGeneric");
                return;
            }
            Slash(O, p % 2, 0.12f);
            Pop(hk);
        }

        private void Pop(Hawk hk)
        {
            if (hk.Gone)
            {
                return;
            }
            hk.Gone = true;
            if (Vis)
            {
                ChoreoFx.Motes(hk.Pos, Px, 7, 8f * K, 0.4f, Color.white, H.Main, FxLayer.Top);
                Fx.Glint(hk.Pos, Px, 0.2f, Color.white, 0.9f);
            }
            hk.P?.Kill();
            hk.P = null;
        }

        private void DownTick(float dt)
        {
            Guards();
            if (SWins)
            {
                // they gather over it and drive it down into the ground
                const float Gather = 0.1f, Fall = 0.16f;
                if (Pt < Gather)
                {
                    Hang();
                    Vector2 over = OBody + new Vector2(0f, 1.2f * K);
                    foreach (Hawk hk in _hawks)
                    {
                        if (!hk.Gone)
                        {
                            Fly(hk, Vector2.Lerp(hk.Pos, over + new Vector2(Mathf.Cos(hk.Phase) * 0.4f * K, 0f), Mathf.Clamp01(dt * 18f)));
                        }
                    }
                    return;
                }
                float k = Mathf.Clamp01((Pt - Gather) / Fall);
                float e = Anim.InQuad(k);
                O.Pose.Ground = _m;
                O.Pose.Height = _h * (1f - e);
                O.Pose.Rot = 160f * e * (O.Pose.FaceRight ? -1f : 1f);
                foreach (Hawk hk in _hawks)
                {
                    if (!hk.Gone)
                    {
                        Fly(hk, OBody + new Vector2(Mathf.Cos(hk.Phase) * 0.3f * K, 0.5f * K));
                    }
                }
                if (k >= 1f && !_spiked)
                {
                    _spiked = true;
                    D.Chip(S, O, Crush ? 0.4f : 0.3f, true);
                    if (Vis)
                    {
                        Kit.Crater(_m, Px * K * 0.6f, Combat.TileAt(_m), false, 3f, true, H.Main);
                        DuelFx.Starburst(O.BodyPos(), Px, 0.9f * K, Color.white, H.Main, H.Edge, 0.12f);
                        Kit.DustRing(_m, Px, Combat.TileAt(_m), 7, 30f, 0.45f, K);
                    }
                    Wreck(_m, 0.9f, L >= 3 ? 2 : 1, S);
                    Stop(0.08f);
                    D.Sound("event:/SFX/OTHER/Punch");
                    foreach (Hawk hk in _hawks)
                    {
                        Pop(hk);
                    }
                    _ko = Knock.Skid(_m, DuelGeo.Land(_m, -ToS, 0.5f * K), 0.3f, -50f, 0.4f);
                    Opens(S, Link.Down);
                    Next(Fin);
                }
                return;
            }
            if (C.Even)
            {
                // it drops to its feet; the flight wheels back to the summoner
                float k = Mathf.Clamp01(Pt / 0.3f);
                if (Enter())
                {
                    _land = DuelGeo.Land(_m, -ToS, 0.4f * K);
                }
                float e = Anim.InQuad(k);
                O.Pose.Ground = Vector2.Lerp(_m, _land, k);
                O.Pose.Height = _h * (1f - e);
                O.Pose.Rot = 0f;
                Home(dt, k);
                if (k >= 1f)
                {
                    if (Vis)
                    {
                        DuelFx.Puff(_land, Px, Combat.TileAt(_land), 3, 14f);
                    }
                    Opens(null, Link.None);
                    Next(Fin);
                }
                return;
            }
            // the other's way: through the flight and down on the summoner, its blow glancing
            {
                float k = Mathf.Clamp01(Pt / 0.18f);
                if (Enter())
                {
                    foreach (Hawk hk in _hawks)
                    {
                        Pop(hk);
                    }
                    Slash(O, 2, 0.2f);
                    _from = _m;
                    _land = Combat.Clamp(SS - ToS * 0.8f * K);
                }
                float e = Anim.InQuad(k);
                O.Pose.Ground = Vector2.Lerp(_from, _land, e);
                O.Pose.Height = _h * (1f - e);
                O.Pose.Rot = -25f * (O.Pose.FaceRight ? 1f : -1f);
                Trail(O, ref _ghost, dt, 0.03f, 0.18f);
                if (k >= 1f)
                {
                    Strike(O, S, Crush ? 0.5f : 0.4f, Crush);
                    _ks = Knock.Skid(SS, DuelGeo.Land(SS, ToS, 0.6f * K), 0.25f, -14f, 0.2f);
                    if (Vis)
                    {
                        Kit.DustRing(_land, Px, Combat.TileAt(_land), 5, 22f, 0.35f, K);
                    }
                    O.Pose.Height = 0f;
                    Opens(O, Link.Close);
                    Next(Fin);
                }
            }
        }

        /// <summary>The flight wheels back over the summoner and fades into motes.</summary>
        private void Home(float dt, float k)
        {
            foreach (Hawk hk in _hawks)
            {
                if (hk.Gone)
                {
                    continue;
                }
                Vector2 goal = S.BodyPos() + new Vector2(Mathf.Cos(hk.Phase + T * 3f) * 0.8f * K, 1.4f * K);
                Fly(hk, Vector2.Lerp(hk.Pos, goal, Mathf.Clamp01(dt * 8f)));
                hk.P?.Color(Fx.WithA(Tint, Tint.a * (1f - k)));
                if (k >= 1f)
                {
                    Pop(hk);
                }
            }
        }

        /// <summary>The beasts on the ground stand by their caller, watching the sky.</summary>
        private void Guards()
        {
            foreach (Slot sl in Pack)
            {
                if (sl.Ok)
                {
                    Stand(sl, sl.Home, O.Pose.Ground);
                }
            }
        }

        protected override void Drop()
        {
            foreach (Hawk hk in _hawks)
            {
                hk.P?.Kill();
                hk.P = null;
            }
            _hawks.Clear();
        }
    }

    // =========================================================================== PHOENIX DIVE ==

    /// <summary>
    /// PHOENIX DIVE (Masters and up). The summoner raises both hands; a pillar of fire-light goes up from
    /// its sigil and the phoenix rises out of it, climbs high over the other, hangs there a breath, and
    /// stoops on it as a burning comet. The clash rule: the summoner's way, it bursts on the other in a
    /// blast of fire that throws it tumbling and sets the ground alight; even, the other splits it with a
    /// blow and the embers rain round it; the other's way, it cuts the bird apart in the air.
    /// </summary>
    internal sealed class PhoenixDive : PactExchange
    {
        private const int Set_ = 0, Rise = 1, Hang = 2, Dive = 3, Burst = 4, Fin = 5;
        private static readonly Color Flame = new Color(1f, 0.62f, 0.2f, 1f);
        private static readonly Color Ember = new Color(1f, 0.35f, 0.12f, 1f);
        private Particle _p;
        private Vector2 _from, _ctrl, _apex, _pos, _prev;
        private Knock _ko, _ks;
        private float _ember;

        public override string Id => "pact_phoenix";

        public override Form Forms => Form.Clone | Form.Aerial | Form.Heavy;

        protected override Tier Needs => Tier.Master;

        protected override float Base => 2f;

        public override bool Plan()
        {
            return Choose((D.Grand ? 5f : 4.4f) * K);
        }

        protected override void Begin()
        {
            Borrow(Mathf.Clamp(Pact.Cap(S.A), 0, 3));
            List<Vector2> guard = Behind(Pack.Count);
            for (int i = 0; i < Pack.Count; i++)
            {
                Pack[i].From = Pack[i].B.Pose.Ground;
                Pack[i].Home = guard[i];
            }
        }

        private void Guards(float k = 1f)
        {
            foreach (Slot sl in Pack)
            {
                if (sl.Ok)
                {
                    if (Ph == Set_)
                    {
                        Glide(sl, sl.From, sl.Home, k, OS);
                    }
                    else
                    {
                        Stand(sl, sl.Home, O.Pose.Ground);
                    }
                }
            }
        }

        private void Place(Vector2 pos, float fps)
        {
            _prev = _pos;
            _pos = pos;
            if (_p == null)
            {
                return;
            }
            _p.Pos = pos;
            _p.Fps = fps;
            Vector2 v = _pos - _prev;
            if (v.sqrMagnitude > 1e-6f)
            {
                Aim(_p, Deg(v));
            }
            _ember -= Time.deltaTime;
            if (Vis && _ember <= 0f)
            {
                _ember = 0.05f;
                DuelFx.Embers(pos, Px, 2, 4f * K, Flame);
            }
        }

        protected override void Play(float dt)
        {
            switch (Ph)
            {
                case Set_:
                    {
                        float k = Mathf.Clamp01(Pt / 0.18f);
                        Reposition(S, S0, SS, k, OS);
                        Reposition(O, O0, OS, k, SS);
                        FaceEach();
                        Guards(k);
                        if (k >= 1f)
                        {
                            Next(Rise);
                        }
                        break;
                    }
                case Rise:
                    {
                        float k = Mathf.Clamp01(Pt / 0.6f);
                        if (Enter())
                        {
                            _from = S.BodyPos();
                            _apex = Vector2.Lerp(OS, SS, 0.2f) + new Vector2(0f, 4.6f * K);
                            _ctrl = SS + ToS * 2f * K + new Vector2(0f, 4f * K);
                            if (Vis)
                            {
                                PrimFx.Ray(S.Pose.Ground, 90f, 9f * Px * K * 4f, 3f * Px * K, 0.5f, FxLayer.Top, 17, false, Fx.WithA(Color.white, 0.9f), Fx.WithA(Flame, 0.8f), Fx.WithA(Ember, 0f));
                                Fx.Spawn(ChoreoArt.Sigil(Mathf.RoundToInt(10f * K)), S.Pose.Ground, Px, 0.9f, FxLayer.Ground, 5)?
                                    .Color(Fx.WithA(Color.white, 0.95f), Fx.WithA(Flame, 0.85f), Fx.WithA(Ember, 0f));
                            }
                            _p = Held(PactArt.Phoenix, _from, Px * 0.85f * (D.Gods ? 1.3f : 1f), 34);
                            if (_p != null)
                            {
                                _p.Loop = true;
                            }
                            _pos = _prev = _from;
                            D.Sound("event:/SFX/UNIQUE/SpawnWhoosh");
                        }
                        float e = Anim.InOutSine(k);
                        Vector2 p = (1f - e) * (1f - e) * _from + 2f * (1f - e) * e * _ctrl + e * e * _apex;
                        Place(p, 12f);
                        if (Vis)
                        {
                            Shadow(new Vector2(p.x, Mathf.Lerp(SS.y, OS.y, e)), 3f * K, 5f);
                        }
                        Command(k, false);
                        S.Pose.Height = 0.12f * K * Anim.OutQuad(k);
                        Guard(O, T, 0f, 1.2f);
                        Face(O, SS);
                        Guards();
                        if (k >= 1f)
                        {
                            Next(Hang);
                        }
                        break;
                    }
                case Hang:
                    {
                        float k = Mathf.Clamp01(Pt / 0.16f);
                        // a breath at the top, wings beating, turning down on the other
                        Vector2 to = O.BodyPos();
                        Vector2 look = Vector2.Lerp(_apex - _prev + _apex, to, k);
                        Place(_apex + new Vector2(0f, 0.1f * K * Mathf.Sin(T * 20f)), 18f);
                        if (_p != null)
                        {
                            Aim(_p, Deg(look - _apex));
                        }
                        Command(1f, false);
                        Guard(O, T, 0f, 1.3f);
                        Guards();
                        if (k >= 1f)
                        {
                            Next(Dive);
                        }
                        break;
                    }
                case Dive:
                    {
                        float k = Mathf.Clamp01(Pt / 0.2f);
                        if (Enter())
                        {
                            C = D.Resolve(true);
                            D.Sound("event:/SFX/UNIQUE/SpawnWhoosh");
                        }
                        Vector2 at = O.BodyPos();
                        Vector2 p = Vector2.Lerp(_apex, at, Anim.InQuad(k));
                        Vector2 last = _pos;
                        Place(p, 6f);
                        if (_p != null)
                        {
                            _p.SX = Mathf.Abs(_p.SX) > 0f ? 1.25f : 1f;
                        }
                        if (Vis)
                        {
                            Kit.Line(last, p, Px, 0.22f, 2, FxLayer.Top, 22, Color.white, Fx.WithA(Flame, 0.9f), Fx.WithA(Ember, 0f));
                        }
                        // the other braces (or swings, when it means to cut the bird down)
                        O.Pose.SX = 1f + 0.1f * k;
                        O.Pose.SY = 1f - 0.12f * k;
                        O.Pose.Rot = -8f * k;
                        Face(O, SS);
                        Command(1f, false);
                        Guards();
                        if (k >= 1f)
                        {
                            Next(Burst);
                        }
                        break;
                    }
                case Burst:
                    {
                        if (Enter())
                        {
                            Blast();
                        }
                        if (!_ko.Active || _ko.Step(O, dt))
                        {
                            Calm(O, Pt, 1f);
                        }
                        if (!_ks.Active || _ks.Step(S, dt))
                        {
                            Calm(S, Pt, 0f);
                        }
                        Guards();
                        if (Pt >= 0.4f && (!_ko.Active || _ko.T >= _ko.Dur) && (!_ks.Active || _ks.T >= _ks.Dur))
                        {
                            Next(Fin);
                        }
                        break;
                    }
                default:
                    Calm(S, Pt, 0f);
                    Calm(O, Pt, 1f);
                    Guards();
                    if (Pt >= Rest(0.3f))
                    {
                        Done = true;
                    }
                    break;
            }
        }

        private void Blast()
        {
            Vector2 at = O.BodyPos();
            _p?.Kill();
            _p = null;
            if (SWins)
            {
                if (Vis)
                {
                    Kit.Flash(at, Px, Mathf.RoundToInt(22f * K), 0.3f, Fx.WithA(Flame, 0.85f));
                    DuelFx.Starburst(at, Px, 1.4f * K, Color.white, Flame, Ember, 0.16f);
                    Fx.Ring(OS, Px, 0.45f, 3f, 28f * K, 3, 1, FxLayer.Ground, 6, 0.55f, 2f, Color.white, Fx.WithA(Flame, 0.8f), Fx.WithA(Ember, 0f));
                    DuelFx.Embers(at, Px, Fx.Count(24), 18f * K, Flame);
                }
                D.Chip(S, O, Crush ? 0.6f : 0.45f, true);
                Wreck(OS, 1.2f, L >= 3 ? 3 : 2, S, true);
                Stop(0.08f);
                D.Sound("event:/SFX/EXPLOSIONS/ExplosionSmall");
                Vector2 dest = DuelGeo.Land(OS, -ToS, 1.4f * K);
                _ko = Knock.Fly(OS, dest, 0.45f, 0.6f * K, ToS.x > 0f ? 260f : -260f, 0.3f);
                Opens(S, Link.Down);
                return;
            }
            Slash(O, C.Even ? 0 : 2, 0.2f);
            if (Vis)
            {
                // the bird splits: its fire rains round the other (even) or flies off it (cut down)
                DuelFx.Starburst(at, Px, 0.8f * K, Color.white, Flame, Ember, 0.12f);
                DuelFx.Embers(at + (C.Even ? Vector2.zero : (Vector2)(-ToS) * 0.5f * K), Px, Fx.Count(C.Even ? 18 : 12), (C.Even ? 14f : 20f) * K, Flame);
            }
            D.Sound("event:/SFX/HIT/HitGeneric");
            if (C.Even)
            {
                D.Chip(S, O, 0.12f, false);
                _ko = Knock.Skid(OS, DuelGeo.Land(OS, -ToS, 0.5f * K), 0.25f, -14f, 0.2f);
                Opens(null, Link.None);
            }
            else
            {
                // the cut that split the bird flies on along the ground to its caller
                if (Vis)
                {
                    Kit.Line(O.BodyPos(), S.BodyPos(), Px, 0.2f, 2, FxLayer.Top, 22, Color.white, Fx.WithA(O.Pal.Core, 0.85f), Fx.WithA(O.Pal.Edge, 0f));
                }
                Strike(O, S, Crush ? 0.45f : 0.35f, Crush);
                _ks = Knock.Skid(SS, DuelGeo.Land(SS, ToS, 0.6f * K), 0.25f, -14f, 0.2f);
                Opens(O, Link.Close);
            }
        }

        protected override void Drop()
        {
            _p?.Kill();
            _p = null;
        }
    }

    // ========================================================================= CELESTIAL COIL ==

    /// <summary>
    /// CELESTIAL COIL (a God summoner). It lifts both hands and the sky opens in a ring of gold over the
    /// other; the serpent pours out of it in a spiral down round the other, coils tight about it and lifts
    /// it off the ground while lightning walks down its body. The clash rule: the summoner's way, it rears
    /// high with the other in its coils and slams it down into the earth (a crater, the world shaking);
    /// even, at the top the other bursts its aura and the serpent comes apart in glints; the other's way,
    /// it cuts its way out of the coil.
    /// </summary>
    internal sealed class SerpentCoil : PactExchange
    {
        private const int Set_ = 0, Open_ = 1, Pour = 2, Coil = 3, Rear = 4, Slam = 5, Fin = 6;
        private SerpentRig _rig;
        private Vector3 _start, _rear;
        private Vector2 _gate;
        private float _ang, _lift, _bolt, _fade, _r0;
        private bool _broke, _hit;
        private Knock _ko, _ks;

        public override string Id => "pact_serpent";

        public override Form Forms => Form.Clone | Form.Aerial | Form.Grab | Form.Ultimate;

        protected override Tier Needs => Tier.God;

        protected override float Base => 2.6f;

        public override bool Plan()
        {
            return Choose(5f * K);
        }

        protected override void Begin()
        {
            Borrow(Mathf.Clamp(Pact.Cap(S.A), 0, 3));
            List<Vector2> guard = Behind(Pack.Count);
            for (int i = 0; i < Pack.Count; i++)
            {
                Pack[i].From = Pack[i].B.Pose.Ground;
                Pack[i].Home = guard[i];
            }
        }

        private void Guards(float k = 1f)
        {
            foreach (Slot sl in Pack)
            {
                if (sl.Ok)
                {
                    if (Ph == Set_)
                    {
                        Glide(sl, sl.From, sl.Home, k, OS);
                    }
                    else
                    {
                        Stand(sl, sl.Home, O.Pose.Ground);
                    }
                }
            }
        }

        /// <summary>A head position round the other: 'ang' radians, 'r' tiles out, 'h' tiles up.</summary>
        private Vector3 Round(float ang, float r, float h)
        {
            return new Vector3(OS.x + Mathf.Cos(ang) * r, OS.y + Mathf.Sin(ang) * r * 0.6f, h);
        }

        protected override void Play(float dt)
        {
            switch (Ph)
            {
                case Set_:
                    {
                        float k = Mathf.Clamp01(Pt / 0.2f);
                        Reposition(S, S0, SS, k, OS);
                        Reposition(O, O0, OS, k, SS);
                        FaceEach();
                        Guards(k);
                        if (k >= 1f)
                        {
                            Next(Open_);
                        }
                        break;
                    }
                case Open_:
                    {
                        float k = Mathf.Clamp01(Pt / 0.42f);
                        bool first = Enter();
                        Command(k, first);
                        S.Pose.Height = 0.15f * K * Anim.OutQuad(k);
                        Guard(O, T, 0f, 1.2f);
                        Face(O, SS);
                        Guards();
                        if (first)
                        {
                            // the sky opens over the other, a little beyond it
                            Vector2 g = Combat.Clamp(OS - ToS * 1.6f * K);
                            float h = 6.5f * K;
                            _start = new Vector3(g.x, g.y, h);
                            _gate = new Vector2(g.x, g.y + h);
                            if (Vis)
                            {
                                Particle s = Fx.Spawn(ChoreoArt.Sigil(Mathf.RoundToInt(16f * K)), _gate, Px * 1.5f, 1.8f, FxLayer.Top, 15);
                                if (s != null)
                                {
                                    s.Color(Fx.WithA(Color.white, 0f), Fx.WithA(Color.white, 0.95f), Fx.WithA(SerpentRig.Gold, 0.9f), Fx.WithA(SerpentRig.GoldEdge, 0f));
                                    s.Spin = 60f;
                                }
                                Kit.Flash(_gate, Px, Mathf.RoundToInt(24f * K), 0.4f, Fx.WithA(Color.white, 0.8f));
                                Fx.Ring(_gate, Px, 0.7f, 4f, 30f * K, 3, 1, FxLayer.Top, 16, 1f, 2f, Color.white, Fx.WithA(SerpentRig.Gold, 0.8f), Fx.WithA(SerpentRig.GoldEdge, 0f));
                            }
                            D.Sound("event:/SFX/EXPLOSIONS/ExplosionBig");
                        }
                        if (k >= 1f)
                        {
                            _rig = new SerpentRig(_start, 26, Px, K, 1.15f);
                            _rig.Alpha = 0f;
                            Vector2 d = new Vector2(_start.x - OS.x, (_start.y - OS.y) / 0.6f);
                            _ang = Mathf.Atan2(d.y, d.x);
                            _r0 = Mathf.Max(1.4f * K, d.magnitude);
                            Next(Pour);
                        }
                        break;
                    }
                case Pour:
                    {
                        // a spiral down out of the ring, tightening round the other
                        float k = Mathf.Clamp01(Pt / 0.7f);
                        float e = Anim.InOutSine(k);
                        _ang += dt * Mathf.Lerp(4f, 8f, k);
                        float r = Mathf.Lerp(_r0, 1.45f * K, e);
                        float h = Mathf.Lerp(_start.z, 1.2f * K, e);
                        _rig.Alpha = Mathf.Clamp01(Pt / 0.2f);
                        _rig.Move(Round(_ang, r, h));
                        _rig.Paint(Vis);
                        Lightning(dt);
                        Command(1f, false);
                        Guard(O, T, 0f, 1.3f);
                        O.Pose.Nudge = Choreo.Tremble(T, 0.5f * k);
                        Face(O, new Vector2(_rig.Head.x, _rig.Head.y));
                        Guards();
                        if (k >= 1f)
                        {
                            C = D.Resolve(true);
                            Next(Coil);
                        }
                        break;
                    }
                case Coil:
                    CoilTick(dt);
                    break;
                case Rear:
                    {
                        // up high with the other in its coils, the head turning down
                        float k = Mathf.Clamp01(Pt / 0.32f);
                        if (Enter())
                        {
                            _rear = new Vector3(OS.x, OS.y, _lift + 3.6f * K);
                        }
                        Vector3 from = _rig.Head;
                        _rig.Move(Vector3.Lerp(from, _rear, Mathf.Clamp01(dt * 10f)));
                        _rig.Paint(Vis);
                        Lightning(dt);
                        Held(1f);
                        Command(1f, false);
                        Guards();
                        if (k >= 1f)
                        {
                            Next(Slam);
                        }
                        break;
                    }
                case Slam:
                    {
                        float k = Mathf.Clamp01(Pt / 0.16f);
                        float e = Anim.InQuad(k);
                        _rig.Move(Vector3.Lerp(_rear, new Vector3(OS.x, OS.y, 0.2f * K), e));
                        _rig.Paint(Vis);
                        if (!_hit)
                        {
                            O.Pose.Ground = OS;
                            O.Pose.Height = _lift * (1f - e);
                            O.Pose.Rot = 140f * e * (O.Pose.FaceRight ? -1f : 1f);
                            O.Pose.SX = 0.9f;
                            O.Pose.SY = 1.06f;
                        }
                        if (k >= 1f && !_hit)
                        {
                            _hit = true;
                            Impact();
                        }
                        if (_hit)
                        {
                            _ko.Step(O, dt);
                        }
                        Command(1f, false);
                        Guards();
                        if (_hit)
                        {
                            Next(Fin);
                        }
                        break;
                    }
                default:
                    {
                        // the serpent comes apart in glints; the two find their feet
                        _fade += dt;
                        if (_rig != null)
                        {
                            Vector3 h = _rig.Head;
                            _rig.Move(_broke ? h + new Vector3(0f, 0f, dt * 4f * K) : h);
                            _rig.Alpha = Mathf.Clamp01(1f - _fade / 0.45f);
                            _rig.Paint(Vis);
                            if (_rig.Alpha <= 0f)
                            {
                                _rig.Kill();
                                _rig = null;
                            }
                        }
                        if (_lift > 0.01f && !_hit)
                        {
                            // dropped out of the coil
                            float k = Mathf.Clamp01(_fade / 0.28f);
                            O.Pose.Height = _lift * (1f - Anim.InQuad(k));
                            O.Pose.Rot = 0f;
                            O.Pose.SX = O.Pose.SY = 1f;
                            if (k >= 1f)
                            {
                                _lift = 0f;
                                if (Vis)
                                {
                                    DuelFx.Puff(OS, Px, Combat.TileAt(OS), 3, 14f);
                                }
                            }
                        }
                        else if (!_ko.Active || _ko.Step(O, dt))
                        {
                            Calm(O, Pt, 1f);
                        }
                        if (!_ks.Active || _ks.Step(S, dt))
                        {
                            Calm(S, Pt, 0f);
                        }
                        Guards();
                        if (_rig == null && _lift <= 0.01f && Pt >= Rest(0.3f) && (!_ko.Active || _ko.T >= _ko.Dur) && (!_ks.Active || _ks.T >= _ks.Dur))
                        {
                            Done = true;
                        }
                        break;
                    }
            }
        }

        /// <summary>Round and round it, tight, lifting it off the ground (the other's way: it cuts out halfway).</summary>
        private void CoilTick(float dt)
        {
            float dur = 0.75f;
            float k = Mathf.Clamp01(Pt / dur);
            float top = (OWins ? 0.9f : 2.2f) * K;
            _lift = top * Anim.OutQuad(Mathf.Clamp01(k / 0.8f));
            _ang += dt * 7f;
            float h = _lift + 0.3f * K + 0.3f * K * Mathf.Sin(_ang * 1.5f);
            _rig.Move(Round(_ang, 1.4f * K, h));
            _rig.Paint(Vis);
            Lightning(dt);
            Held(k);
            Command(1f, false);
            Guards();
            if (Enter())
            {
                D.Sound("event:/SFX/UNIQUE/SpawnWhoosh");
            }
            if (OWins && Pt >= 0.35f)
            {
                // it cuts its way out of the coil
                _broke = true;
                Slash(O, 2, 0.22f);
                if (Vis)
                {
                    Fx.Ring(O.BodyPos(), Px, 0.4f, 3f, 26f * K, 3, 1, FxLayer.Top, 20, 1f, 2f, Color.white, Fx.WithA(O.Pal.Core, 0.8f), Fx.WithA(O.Pal.Edge, 0f));
                    _rig.Scatter(Fx.Count(18));
                }
                Stop(0.06f);
                D.Sound("event:/SFX/HIT/HitGeneric");
                // the great spirit cut down: the pact lashes back at its caller (its sigil cracks under it)
                D.Chip(O, S, Crush ? 0.5f : 0.4f, true);
                if (Vis)
                {
                    Fx.Spawn(ChoreoArt.Sigil(Mathf.RoundToInt(9f * K)), SS, Px, 0.5f, FxLayer.Ground, 5)?
                        .Color(Fx.WithA(Color.white, 0.9f), Fx.WithA(SerpentRig.Gold, 0.7f), Fx.WithA(SerpentRig.GoldEdge, 0f));
                    Kit.Sparks(S.BodyPos(), Px, 8, 30f, 80f, SerpentRig.Gold);
                }
                _ks = Knock.Skid(SS, DuelGeo.Land(SS, ToS, 0.6f * K), 0.3f, -18f, 0.25f);
                Opens(O, Link.Close);
                Next(Fin);
                return;
            }
            if (k >= 1f)
            {
                if (SWins)
                {
                    D.Chip(S, O, 0.1f, false);   // (the coils crush)
                    Next(Rear);
                    return;
                }
                // even: at the top it bursts its aura and the serpent comes apart
                _broke = true;
                D.Chip(S, O, 0.06f, false);
                if (Vis)
                {
                    Kit.Flash(O.BodyPos(), Px, Mathf.RoundToInt(16f * K), 0.3f, Fx.WithA(O.Pal.Core, 0.8f));
                    Fx.Ring(O.BodyPos(), Px, 0.45f, 3f, 30f * K, 3, 1, FxLayer.Top, 20, 1f, 2f, Color.white, Fx.WithA(O.Pal.Core, 0.8f), Fx.WithA(O.Pal.Edge, 0f));
                    _rig.Scatter(Fx.Count(14));
                }
                Stop(0.06f);
                D.Sound("event:/SFX/HIT/HitGeneric");
                Opens(null, Link.None);
                Next(Fin);
            }
        }

        /// <summary>The other in the coils: lifted, squeezed, shaking.</summary>
        private void Held(float k)
        {
            O.Pose.Ground = OS;
            O.Pose.Height = _lift;
            O.Pose.SX = 1f - 0.1f * k;
            O.Pose.SY = 1f + 0.06f * k;
            O.Pose.Rot = 4f * Mathf.Sin(T * 13f);
            O.Pose.Nudge = Choreo.Tremble(T, 0.9f);
        }

        private void Lightning(float dt)
        {
            _bolt -= dt;
            if (_bolt > 0f || _rig == null)
            {
                return;
            }
            _bolt = Random.Range(0.1f, 0.18f);
            Bolt(_rig.Along(Random.Range(0f, 0.8f)), 4f * K, SerpentRig.Gold);
        }

        private void Impact()
        {
            Vector2 at = new Vector2(OS.x, OS.y + 0.5f * K);
            if (Vis)
            {
                Kit.Flash(at, Px, Mathf.RoundToInt(34f * K), 0.4f, Fx.WithA(Color.white, 0.85f));
                Fx.Ring(OS, Px, 0.6f, 4f, 44f * K, 4, 1, FxLayer.Ground, 6, 0.55f, 2f, Color.white, Fx.WithA(SerpentRig.Gold, 0.85f), Fx.WithA(SerpentRig.GoldEdge, 0f));
                DuelFx.Starburst(at, Px, 2f * K, Color.white, SerpentRig.Gold, SerpentRig.GoldEdge, 0.18f);
                Kit.Crater(OS, Px * K, Combat.TileAt(OS), true, 4f, false, SerpentRig.Gold);
                Kit.DustRing(OS, Px, Combat.TileAt(OS), 10, 40f, 0.6f, K * 1.4f);
                _rig?.Scatter(Fx.Count(16));
            }
            D.Chip(S, O, Crush ? 0.6f : 0.5f, true);
            Wreck(OS, 2.2f, 3, S);
            Stop(0.1f);
            D.Sound("event:/SFX/EXPLOSIONS/ExplosionBig");
            _ko = Knock.Skid(OS, DuelGeo.Land(OS, -ToS, 0.8f * K), 0.35f, -40f, 0.4f);
            O.Pose.Rot = 0f;
            O.Pose.SX = O.Pose.SY = 1f;
            _lift = 0f;
            Opens(S, Link.Down);
        }

        protected override void Drop()
        {
            _rig?.Kill();
            _rig = null;
        }
    }
}
