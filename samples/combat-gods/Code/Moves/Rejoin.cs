using UnityEngine;

namespace Sakuga
{
    /// <summary>
    /// A duelist left adrift from its opponent (a blow sent it across the field, it fell into deep
    /// water, it is stuck behind something it can't walk round) doesn't wander off: it bounds straight
    /// back into the fight. One long arcing leap with afterimages in its colours, dust where it leaves
    /// and where it lands, on safe ground beside its opponent, facing it. Never while the player holds
    /// it (the magnet), never in flight, never mid-move. Driven by Duel.Regroup.
    /// </summary>
    internal sealed class Rejoin : Move
    {
        /// <summary>The farthest a duelist bounds back (beyond, the duel lets them part).</summary>
        public const float MaxRange = 32f;

        private readonly Vector2 _from, _to;
        private readonly float _dur, _height;
        private readonly bool _face;
        private readonly Palette _pal;
        private float _ghost;
        private bool _landed;

        private Rejoin(Actor a, Vector2 from, Vector2 to, bool faceRight, Palette pal) : base(a)
        {
            _from = from;
            _to = to;
            _face = faceRight;
            _pal = pal;
            float dist = (to - from).magnitude;
            _dur = Mathf.Clamp(0.26f + 0.022f * dist, 0.32f, 0.8f);
            _height = Mathf.Min(0.3f + 0.035f * dist, 1.3f);
            Pose.Ground = from;
            Pose.FaceRight = faceRight;
        }

        /// <summary>
        /// Free to leap: alive, on its own feet or swimming (water is no excuse to leave a duel), not
        /// already in a move, not thrown, held, flying, stunned or controlled; an ordinary unit.
        /// </summary>
        public static bool CanLeap(Actor a)
        {
            if (a == null || !a.isAlive() || !a.hasHealth() || Moves.TryGet(a, out _) || a.under_forces || a.position_height > 0.05f
                || a.isInsideSomething() || a.isInMagnet() || a.isFlying() || a.is_immovable || a.is_unconscious || a.hasStatusStunned())
            {
                return false;
            }
            ActorAsset s = a.asset;
            if (!s.has_sprite_renderer || s.is_boat || s.has_avatar_prefab || s.ignore_generic_render || s.special
                || s.skip_fight_logic || !s.can_be_moved_by_powers)
            {
                return false;
            }
            return !ControllableUnit.isControllingUnit(a);
        }

        /// <summary>'a' bounds back to 'toward': lands on safe ground a couple of tiles from it, on its own side.</summary>
        public static bool Begin(Actor a, Actor toward, Palette pal)
        {
            if (!CanLeap(a) || toward == null || !toward.isAlive())
            {
                return false;
            }
            Vector2 p = a.current_position, o = toward.current_position;
            float d = (o - p).magnitude;
            bool wet = a.isInLiquid();
            if (d < (wet ? 0.8f : 2f) || d > MaxRange)
            {
                return false;
            }
            Vector2 dir = (p - o) / d;
            if (!DuelGeo.FindFooting(o + dir * 1.8f, 3f, !Combat.Fireproof(a), out Vector2 to) || (to - o).sqrMagnitude > 16f)
            {
                return false;
            }
            bool face = Mathf.Abs(o.x - to.x) > 0.03f ? o.x > to.x : a.flip;
            if (!Moves.Start(new Rejoin(a, p, to, face, pal)))
            {
                return false;
            }
            DuelFx.Puff(p, Mathf.Clamp(a.actor_scale, 0.04f, 0.4f), a.current_tile, 2, 10f);
            Anim.Sound("event:/SFX/UNIQUE/SpawnWhoosh", a.current_tile);
            return true;
        }

        [SakugaInit]
        private static void Init()
        {
            // dev: "separate [tiles] [water]" sends the performer's duel opponent that far off (into a
            // patch of deep water with "water"), the way a big blow or a fall into the sea strands one
            Dev.Commands["separate"] = args =>
            {
                Actor p = Dev.Performer;
                Actor o = p != null ? Duels.Opponent(p) : null;
                if (o == null)
                {
                    Dev.Log("separate: the performer is in no duel");
                    return;
                }
                float n = Dev.ArgF(args, 1, 14f);
                bool water = Dev.Arg(args, 2, "") == "water";
                Vector2 dir = o.current_position - p.current_position;
                dir = dir.sqrMagnitude < 0.01f ? Vector2.right : dir.normalized;
                WorldTile t = Combat.TileAt(p.current_position + dir * n);
                if (t == null)
                {
                    Dev.Log("separate: no tile there");
                    return;
                }
                if (water)
                {
                    for (int dx = -2; dx <= 2; dx++)
                    {
                        for (int dy = -2; dy <= 2; dy++)
                        {
                            WorldTile w = World.world.GetTile(t.x + dx, t.y + dy);
                            if (w != null)
                            {
                                MapAction.terraformTile(w, TileLibrary.deep_ocean, null);
                            }
                        }
                    }
                }
                if (Moves.TryGet(o, out Move held))
                {
                    Moves.Cancel(held);
                }
                o.cancelAllBeh();
                o.spawnOn(t);
                Dev.Log("separate: " + o.asset.id + "#" + o.Sid() + " sent " + n.ToString("F0") + " tiles off" + (water ? " into deep water" : ""));
            };
        }

        public override void Tick(float dt)
        {
            float k = Mathf.Clamp01(T / _dur);
            Pose.Ground = Vector2.Lerp(_from, _to, Mathf.Lerp(k, Anim.OutQuad(k), 0.4f));
            float hop = Mathf.Sin(Mathf.PI * k);
            Pose.Height = _height * K * hop;
            Pose.Rot = -12f * hop;
            Pose.SX = 1f - 0.06f * hop;
            Pose.SY = 1f + 0.08f * hop;
            Pose.FaceRight = _face;
            _ghost -= dt;
            if (_ghost <= 0f && k < 0.92f)
            {
                _ghost = 0.035f;
                Fx.Afterimage(this, 0.22f, _pal.Ghost, _pal.GhostEnd);
            }
            if (!_landed && k > 0.93f)
            {
                _landed = true;
                DuelFx.Puff(_to, Px, Combat.TileAt(_to), 3, 12f);
            }
            if (k >= 1f)
            {
                Pose.Height = 0f;
                Pose.Rot = 0f;
                Pose.SX = Pose.SY = 1f;
                Finished = true;
            }
        }
    }
}
