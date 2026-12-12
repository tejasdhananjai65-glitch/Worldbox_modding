using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace SaiyanBox
{
    /// <summary>
    /// Harmony patches for:
    /// 1. Autonomous Ultra Instinct (MUI / UI Sign) Dodge, Instant Transmission Step, and Counter-Strike.
    /// 2. Zenkai Boost & Combat Rage Awakening when a Saiyan survives near-death damage (<30% HP).
    /// 3. Automatic Saiyan genetics initialization on newly spawned unit_saiyan actors.
    /// </summary>
    public static class SaiyanPatches
    {
        private static readonly Dictionary<Actor, float> _lastZenkaiTime = new Dictionary<Actor, float>();
        private static readonly Dictionary<Actor, int> _battleIntensity = new Dictionary<Actor, int>();

        public static void ApplyDynamicPatches(Harmony pHarmony)
        {
            if (pHarmony == null) return;

            try
            {
                // Dynamically patch Actor.getHit (and BaseSimObject.getHit if declared there) without
                // hardcoding parameter types that could trigger AmbiguousMatchException across builds.
                int patchedCount = 0;
                MethodInfo prefix = AccessTools.Method(typeof(SaiyanPatches), nameof(Prefix_ActorGetHit));
                MethodInfo postfix = AccessTools.Method(typeof(SaiyanPatches), nameof(Postfix_ActorGetHit));

                foreach (MethodInfo method in AccessTools.GetDeclaredMethods(typeof(Actor)))
                {
                    if (method.Name == "getHit" && !method.IsAbstract)
                    {
                        pHarmony.Patch(method, new HarmonyMethod(prefix), new HarmonyMethod(postfix));
                        patchedCount++;
                    }
                }

                if (patchedCount == 0)
                {
                    foreach (MethodInfo method in AccessTools.GetDeclaredMethods(typeof(BaseSimObject)))
                    {
                        if (method.Name == "getHit" && !method.IsAbstract)
                        {
                            pHarmony.Patch(method, new HarmonyMethod(prefix), new HarmonyMethod(postfix));
                            patchedCount++;
                        }
                    }
                }

                Main.LogInfo("Patched " + patchedCount + " getHit overload(s) for MUI Autonomous Dodge & Zenkai Boost.");
            }
            catch (Exception e)
            {
                Main.LogWarning("Dynamic getHit patch note: " + e.Message);
            }
        }

        /// <summary>
        /// Harmony Prefix on getHit:
        /// Implements Autonomous Ultra Instinct (MUI 92% dodge / UI Sign 70% dodge) and Instant Counter!
        /// </summary>
        public static bool Prefix_ActorGetHit(object __instance)
        {
            Actor defender = __instance as Actor;
            if (defender == null || !defender.isAlive()) return true;

            // Enforce Saiyan-only rule: if a non-Saiyan somehow has MUI/UI Sign, strip it first
            if (!SafeActorAPI.IsSaiyan(defender))
            {
                SaiyanTraits.EnforceSaiyanExclusivity(defender);
                return true;
            }

            bool hasMui = defender.hasTrait(SaiyanTraits.TraitMUI);
            bool hasUiSign = !hasMui && defender.hasTrait(SaiyanTraits.TraitUISign);

            if (hasMui || hasUiSign)
            {
                int dodgeThreshold = hasMui ? SaiyanConfig.MuiDodgeChance : 70;
                int roll = UnityEngine.Random.Range(0, 100);
                if (roll < dodgeThreshold)
                {
                    // AUTONOMOUS ULTRA INSTINCT DODGE!
                    PerformUltraInstinctDodgeAndCounter(defender, hasMui);
                    return false; // Skip original getHit — zero damage taken!
                }
            }

            return true;
        }

        /// <summary>
        /// Harmony Postfix on getHit:
        /// Tracks battle intensity, triggers Zenkai Boost when surviving below 30% HP,
        /// and awakens higher Super Saiyan / Divine / Ultra Instinct forms in desperate combat!
        /// </summary>
        public static void Postfix_ActorGetHit(object __instance)
        {
            Actor defender = __instance as Actor;
            if (defender == null || !defender.isAlive()) return;
            if (!SafeActorAPI.IsSaiyan(defender)) return;

            int intensity = 0;
            _battleIntensity.TryGetValue(defender, out intensity);
            intensity++;
            _battleIntensity[defender] = intensity;

            float hpRatio = SafeActorAPI.GetHealthRatio(defender);
            float now = Time.time;

            // 1. Zenkai Boost when surviving near-death (< 32% HP)
            if (hpRatio > 0f && hpRatio <= 0.32f)
            {
                float lastZenkai = -999f;
                _lastZenkaiTime.TryGetValue(defender, out lastZenkai);
                if (now - lastZenkai >= 25f)
                {
                    _lastZenkaiTime[defender] = now;
                    defender.addTrait(SaiyanTraits.TraitZenkaiBoost);
                    SafeActorAPI.AddStatus(defender, SaiyanStatusEffects.StatusZenkaiSurge, 15f);
                    defender.restoreHealth(350);
                }
            }

            // 2. Natural Combat Rage & Limit-Breaker Ascension (if enabled in config)
            if (!SaiyanConfig.AutoTransform) return;

            string currentForm = SaiyanTraits.GetActiveTransformation(defender);

            if (currentForm == null && (hpRatio <= 0.65f || intensity >= 6))
            {
                SaiyanTraits.TransformSaiyan(defender, SaiyanTraits.TraitSSJ1);
            }
            else if (currentForm == SaiyanTraits.TraitSSJ1 && (hpRatio <= 0.50f || intensity >= 14))
            {
                SaiyanTraits.TransformSaiyan(defender, SaiyanTraits.TraitSSJ2);
            }
            else if (currentForm == SaiyanTraits.TraitSSJ2 && (hpRatio <= 0.40f || intensity >= 24))
            {
                SaiyanTraits.TransformSaiyan(defender, SaiyanTraits.TraitSSJ3);
            }
            else if (currentForm == SaiyanTraits.TraitSSJ3 && (hpRatio <= 0.35f || intensity >= 36))
            {
                SaiyanTraits.TransformSaiyan(defender, SaiyanTraits.TraitSSG);
            }
            else if (currentForm == SaiyanTraits.TraitSSG && (hpRatio <= 0.30f || intensity >= 50))
            {
                SaiyanTraits.TransformSaiyan(defender, SaiyanTraits.TraitSSB);
            }
            else if (currentForm == SaiyanTraits.TraitSSB && (hpRatio <= 0.22f || intensity >= 68))
            {
                // Limit-Breaker: SSB pushed to the absolute brink awakens Ultra Instinct -Sign-!
                SaiyanTraits.TransformSaiyan(defender, SaiyanTraits.TraitUISign);
            }
            else if (currentForm == SaiyanTraits.TraitUISign && (hpRatio <= 0.18f || intensity >= 88))
            {
                // Mastering Ultra Instinct!
                SaiyanTraits.TransformSaiyan(defender, SaiyanTraits.TraitMUI);
            }
        }

        private static void PerformUltraInstinctDodgeAndCounter(Actor pSaiyan, bool pIsMastered)
        {
            if (pSaiyan == null || !pSaiyan.isAlive()) return;

            WorldTile currentTile = pSaiyan.current_tile;
            if (currentTile != null)
            {
                // Instant Transmission sidestep to an adjacent tile
                WorldTile dodgeTile = SafeActorAPI.GetRandomNeighbourTile(currentTile);
                if (dodgeTile != null && dodgeTile != currentTile)
                {
                    try
                    {
                        pSaiyan.spawnOn(dodgeTile, 0f);
                    }
                    catch
                    {
                    }
                }

                // Trigger silver shockwave & Autonomous Counter Flow buff
                SafeActorAPI.SpawnKiShockwave(currentTile, pIsMastered ? 0.9f : 0.6f);
                SafeActorAPI.AddStatus(pSaiyan, SaiyanStatusEffects.StatusUltraInstinctFlow, 10f);
                pSaiyan.restoreHealth(pIsMastered ? 150 : 60);
            }
        }
    }
}
