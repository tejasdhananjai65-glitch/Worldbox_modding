using System;
using UnityEngine;

namespace Sakuga
{
    /// <summary>
    /// Training mends the body (setting, on by default): a fighter sheds bodily weaknesses as it climbs.
    /// Experts shake off weak, slow, clumsy and fat; Masters also frail health, soft skin and short
    /// sight; Grandmasters and Gods also mend a crippling wound, a lost eye, burn scars and heliophobia.
    /// Checked when a tier is gained and every few seconds after (a wound taken later heals too). The
    /// mind's traits (greedy, paranoid, stupid...) are the unit's own and stay.
    /// </summary>
    internal static class Tempering
    {
        private static readonly (string Id, Tier From)[] Weaknesses =
        {
            ("weak", Tier.Expert), ("slow", Tier.Expert), ("clumsy", Tier.Expert), ("fat", Tier.Expert),
            ("fragile_health", Tier.Master), ("soft_skin", Tier.Master), ("short_sighted", Tier.Master),
            ("crippled", Tier.Grandmaster), ("eyepatch", Tier.Grandmaster), ("skin_burns", Tier.Grandmaster),
            ("heliophobia", Tier.Grandmaster),
        };

        private static float _sweep;
        private static int _cursor;

        [SakugaInit]
        private static void Init()
        {
            Hooks.TierChanged += (a, old, now, natural) =>
            {
                if (now > old)
                {
                    Temper(a, now);
                }
            };
            Hooks.FrameTick += dt =>
            {
                _sweep -= Time.unscaledDeltaTime;
                if (_sweep > 0f)
                {
                    return;
                }
                _sweep = 0.5f;
                Sweep();
            };
            // dev: "temper" gives the performer every weakness, then lets its tier mend what it may
            Dev.Commands["temper"] = args =>
            {
                Actor p = Dev.Performer;
                if (p == null)
                {
                    Dev.Log("temper: no performer");
                    return;
                }
                foreach ((string id, Tier _) in Weaknesses)
                {
                    p.addTrait(id);
                }
                int shed = Temper(p, Tiers.Of(p));
                Dev.Log("temper: " + p.asset.id + "#" + p.Sid() + " (" + Tiers.Of(p) + ") shed " + shed + ", left:" + Left(p));
            };
        }

        /// <summary>A few fighters every half second (all of them about every few seconds).</summary>
        private static void Sweep()
        {
            if (!Settings.Tempering || World.world == null)
            {
                return;
            }
            var all = Fighters.All;
            int n = all.Count;
            for (int i = 0; i < Mathf.Min(n, 40); i++)
            {
                if (_cursor >= n)
                {
                    _cursor = 0;
                }
                Fighter f = all[_cursor++];
                if (f != null && f.Valid && f.Tier >= Tier.Expert)
                {
                    Temper(f.A, f.Tier);
                }
            }
        }

        /// <summary>Sheds the weaknesses this tier is past. How many it shed.</summary>
        public static int Temper(Actor a, Tier tier)
        {
            if (!Settings.Tempering || a == null || !a.isAlive() || tier < Tier.Expert || a.traits.Count == 0)
            {
                return 0;
            }
            int shed = 0;
            try
            {
                foreach ((string id, Tier from) in Weaknesses)
                {
                    if (tier >= from && a.hasTrait(id))
                    {
                        a.removeTrait(id);
                        shed++;
                    }
                }
                if (shed > 0)
                {
                    a.setStatsDirty();
                    Show(a, tier);
                }
            }
            catch (Exception e)
            {
                SakugaMod.Report("tempering", e);
            }
            return shed;
        }

        /// <summary>Motes of the tier's light rise off the unit as the weakness leaves it.</summary>
        private static void Show(Actor a, Tier tier)
        {
            Vector2 at = a.current_position;
            if (!Fx.OnScreen(at))
            {
                return;
            }
            TierInfo info = Tiers.Info(tier);
            float px = Mathf.Clamp(a.actor_scale, 0.04f, 0.4f);
            Vector2 body = at + new Vector2(0f, 4f * px);
            DuelFx.Rising(body, px, Fx.Count(6), 5f * px, info.Light);
            Fx.Glint(body + new Vector2(0f, 2f * px), px, 0.35f, info.Light, 0.8f);
        }

        private static string Left(Actor a)
        {
            string s = "";
            foreach ((string id, Tier _) in Weaknesses)
            {
                if (a.hasTrait(id))
                {
                    s += " " + id;
                }
            }
            return s.Length == 0 ? " none" : s;
        }
    }
}
