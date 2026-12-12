using System;
using System.Collections.Generic;
using NeoModLoader.General;

namespace SaiyanBox
{
    /// <summary>
    /// Registers the Saiyan Transformation trait group, base Saiyan genetics traits,
    /// and all transformation tiers (SSJ1, SSJ2, SSJ3, Oozaru, LSSJ, SSG, SSB, UI Sign, MUI).
    /// All stats strictly use the 67 verified WorldBox BaseStats IDs.
    /// </summary>
    public static class SaiyanTraits
    {
        public const string GroupId = "saiyan_transformations";

        // Innate / passive Saiyan biology traits
        public const string TraitSaiyanBlood = "saiyan_blood";
        public const string TraitSaiyanTail = "saiyan_tail";
        public const string TraitZenkaiBoost = "zenkai_boost";

        // Exclusive Saiyan Transformation Forms
        public const string TraitSSJ1 = "ssj1";
        public const string TraitSSJ2 = "ssj2";
        public const string TraitSSJ3 = "ssj3";
        public const string TraitOozaru = "oozaru";
        public const string TraitLSSJ = "legendary_ssj";
        public const string TraitSSG = "ssg";
        public const string TraitSSB = "ssb";
        public const string TraitUISign = "ui_sign";
        public const string TraitMUI = "mui";

        public static readonly string[] AllTransformationForms = new string[]
        {
            TraitSSJ1,
            TraitSSJ2,
            TraitSSJ3,
            TraitOozaru,
            TraitLSSJ,
            TraitSSG,
            TraitSSB,
            TraitUISign,
            TraitMUI
        };

        public static void Init()
        {
            CreateTraitGroup();
            CreateBiologyTraits();
            CreateTransformationTraits();
        }

        private static void CreateTraitGroup()
        {
            if (AssetManager.trait_groups.get(GroupId) != null) return;

            ActorTraitGroupAsset group = new ActorTraitGroupAsset();
            group.id = GroupId;
            group.name = "trait_group_" + GroupId;
            group.color = "#ff9900ff";
            AssetManager.trait_groups.add(group);
        }

        private static void CreateBiologyTraits()
        {
            // 1. Saiyan Bloodline (Required for all transformations)
            ActorTrait blood = RegisterTrait(TraitSaiyanBlood, "ui/icons/iconSaiyanBlood");
            blood.base_stats["health"] = 250f;
            blood.base_stats["damage"] = 20f;
            blood.base_stats["multiplier_attack_speed"] = 0.20f;
            blood.base_stats["skill_combat"] = 15f;
            blood.base_stats["lifespan"] = 60f;
            blood.base_stats["warfare"] = 10f;
            // action_birth is a WorldAction delegate: bool (BaseSimObject pTarget, WorldTile pTile)
            blood.action_birth = (BaseSimObject pTarget, WorldTile pTile) =>
            {
                Actor child = pTarget as Actor;
                if (child != null && child.isAlive())
                {
                    child.addTrait(TraitSaiyanBlood);
                    child.addTrait(TraitSaiyanTail);
                    // 2% chance a Saiyan child is born as the Legendary Super Saiyan mutant!
                    if (UnityEngine.Random.value < 0.02f)
                    {
                        TransformSaiyan(child, TraitLSSJ);
                    }
                }
                return true;
            };

            // 2. Saiyan Tail (Enables Great Ape / Oozaru under Blutz Waves or Moon Era)
            ActorTrait tail = RegisterTrait(TraitSaiyanTail, "ui/icons/iconSaiyanTail");
            tail.base_stats["critical_chance"] = 0.08f;
            tail.base_stats["multiplier_speed"] = 0.10f;
            tail.base_stats["stamina"] = 30f;

            // 3. Zenkai Boost (Permanent power surge after surviving near-death)
            ActorTrait zenkai = RegisterTrait(TraitZenkaiBoost, "ui/icons/iconZenkaiBoost");
            zenkai.base_stats["health"] = 450f;
            zenkai.base_stats["multiplier_health"] = 0.35f;
            zenkai.base_stats["damage"] = 40f;
            zenkai.base_stats["multiplier_damage"] = 0.35f;
            zenkai.base_stats["multiplier_speed"] = 0.25f;
            zenkai.base_stats["armor"] = 10f;
        }

        private static void CreateTransformationTraits()
        {
            // SSJ1 — Super Saiyan (Golden Aura, 1.2x scale, +50% speed/damage/hp)
            ActorTrait ssj1 = RegisterTrait(TraitSSJ1, "ui/icons/iconSSJ1");
            ssj1.base_stats["health"] = 800f;
            ssj1.base_stats["multiplier_health"] = 0.50f;
            ssj1.base_stats["damage"] = 65f;
            ssj1.base_stats["multiplier_damage"] = 0.50f;
            ssj1.base_stats["multiplier_speed"] = 0.50f;
            ssj1.base_stats["multiplier_attack_speed"] = 0.35f;
            ssj1.base_stats["armor"] = 15f;
            ssj1.base_stats["critical_chance"] = 0.20f;
            ssj1.base_stats["scale"] = 0.02f;
            ssj1.base_stats["size"] = 0.15f;
            ssj1.base_stats["knockback"] = 0.8f;

            // SSJ2 — Super Saiyan 2 (Golden Aura + Bio-Electric Lightning, +100% stats)
            ActorTrait ssj2 = RegisterTrait(TraitSSJ2, "ui/icons/iconSSJ2");
            ssj2.base_stats["health"] = 1800f;
            ssj2.base_stats["multiplier_health"] = 1.00f;
            ssj2.base_stats["damage"] = 140f;
            ssj2.base_stats["multiplier_damage"] = 1.00f;
            ssj2.base_stats["multiplier_speed"] = 0.90f;
            ssj2.base_stats["multiplier_attack_speed"] = 0.65f;
            ssj2.base_stats["armor"] = 25f;
            ssj2.base_stats["critical_chance"] = 0.35f;
            ssj2.base_stats["critical_damage_multiplier"] = 0.50f;
            ssj2.base_stats["scale"] = 0.025f;
            ssj2.base_stats["size"] = 0.25f;
            ssj2.base_stats["knockback"] = 1.5f;

            // SSJ3 — Super Saiyan 3 (Long Golden Hair, Massive Output, High Stamina Drain)
            ActorTrait ssj3 = RegisterTrait(TraitSSJ3, "ui/icons/iconSSJ3");
            ssj3.base_stats["health"] = 3500f;
            ssj3.base_stats["multiplier_health"] = 1.80f;
            ssj3.base_stats["damage"] = 260f;
            ssj3.base_stats["multiplier_damage"] = 1.80f;
            ssj3.base_stats["multiplier_speed"] = 1.40f;
            ssj3.base_stats["multiplier_attack_speed"] = 0.95f;
            ssj3.base_stats["armor"] = 40f;
            ssj3.base_stats["critical_chance"] = 0.50f;
            ssj3.base_stats["critical_damage_multiplier"] = 1.00f;
            ssj3.base_stats["scale"] = 0.04f;
            ssj3.base_stats["size"] = 0.40f;
            ssj3.base_stats["knockback"] = 3.0f;
            ssj3.base_stats["area_of_effect"] = 2.0f;
            ssj3.base_stats["stamina"] = -20f;

            // Oozaru — Great Ape (Colossal 3.2x Visual Size, Crushing AoE & Armor)
            ActorTrait oozaru = RegisterTrait(TraitOozaru, "ui/icons/iconOozaru");
            oozaru.base_stats["health"] = 5000f;
            oozaru.base_stats["multiplier_health"] = 2.50f;
            oozaru.base_stats["damage"] = 220f;
            oozaru.base_stats["multiplier_damage"] = 1.50f;
            oozaru.base_stats["multiplier_speed"] = -0.15f;
            oozaru.base_stats["armor"] = 55f;
            oozaru.base_stats["scale"] = 0.22f; // +0.22 on base 0.1 => 3.2x giant ape visual size!
            oozaru.base_stats["size"] = 1.20f;  // huge melee reach
            oozaru.base_stats["knockback"] = 4.5f;
            oozaru.base_stats["area_of_effect"] = 3.5f;

            // LSSJ — Legendary Super Saiyan (Broly Emerald Berserker, Towering 1.8x Size)
            ActorTrait lssj = RegisterTrait(TraitLSSJ, "ui/icons/iconLSSJ");
            lssj.base_stats["health"] = 6500f;
            lssj.base_stats["multiplier_health"] = 3.00f;
            lssj.base_stats["damage"] = 360f;
            lssj.base_stats["multiplier_damage"] = 2.50f;
            lssj.base_stats["multiplier_speed"] = 1.30f;
            lssj.base_stats["multiplier_attack_speed"] = 0.85f;
            lssj.base_stats["armor"] = 65f;
            lssj.base_stats["critical_chance"] = 0.55f;
            lssj.base_stats["scale"] = 0.08f; // 1.8x towering muscular build
            lssj.base_stats["size"] = 0.65f;
            lssj.base_stats["knockback"] = 4.5f;
            lssj.base_stats["area_of_effect"] = 2.5f;

            // SSG — Super Saiyan God (Crimson Divine Ki, Lean Physique, Divine Regeneration)
            ActorTrait ssg = RegisterTrait(TraitSSG, "ui/icons/iconSSG");
            ssg.base_stats["health"] = 8500f;
            ssg.base_stats["multiplier_health"] = 3.50f;
            ssg.base_stats["damage"] = 440f;
            ssg.base_stats["multiplier_damage"] = 3.00f;
            ssg.base_stats["multiplier_speed"] = 2.00f;
            ssg.base_stats["multiplier_attack_speed"] = 1.30f;
            ssg.base_stats["armor"] = 70f;
            ssg.base_stats["critical_chance"] = 0.55f;
            ssg.base_stats["scale"] = 0.01f; // Sleek, agile divine form
            ssg.base_stats["size"] = 0.50f;
            ssg.base_stats["lifespan"] = 500f;
            ssg.base_stats["skill_combat"] = 50f;

            // SSB — Super Saiyan Blue (Azure God Ki, Ranged Kamehameha Blasts, Massive Multipliers)
            ActorTrait ssb = RegisterTrait(TraitSSB, "ui/icons/iconSSB");
            ssb.base_stats["health"] = 15000f;
            ssb.base_stats["multiplier_health"] = 5.00f;
            ssb.base_stats["damage"] = 780f;
            ssb.base_stats["multiplier_damage"] = 4.50f;
            ssb.base_stats["multiplier_speed"] = 2.80f;
            ssb.base_stats["multiplier_attack_speed"] = 1.80f;
            ssb.base_stats["armor"] = 88f;
            ssb.base_stats["critical_chance"] = 0.65f;
            ssb.base_stats["critical_damage_multiplier"] = 1.50f;
            ssb.base_stats["scale"] = 0.03f;
            ssb.base_stats["size"] = 0.75f;
            ssb.base_stats["knockback"] = 3.5f;
            ssb.base_stats["range"] = 6.0f;
            ssb.base_stats["lifespan"] = 600f;

            // UI Sign — Ultra Instinct -Sign- (70% Autonomous Dodge + Counter)
            ActorTrait uiSign = RegisterTrait(TraitUISign, "ui/icons/iconUISign");
            uiSign.base_stats["health"] = 20000f;
            uiSign.base_stats["multiplier_health"] = 6.00f;
            uiSign.base_stats["damage"] = 1050f;
            uiSign.base_stats["multiplier_damage"] = 6.00f;
            uiSign.base_stats["multiplier_speed"] = 3.50f;
            uiSign.base_stats["multiplier_attack_speed"] = 2.30f;
            uiSign.base_stats["armor"] = 92f;
            uiSign.base_stats["critical_chance"] = 0.75f;
            uiSign.base_stats["critical_damage_multiplier"] = 2.00f;
            uiSign.base_stats["scale"] = 0.025f;
            uiSign.base_stats["size"] = 0.85f;
            uiSign.base_stats["accuracy"] = 80f;
            uiSign.base_stats["skill_combat"] = 80f;

            // MUI — Mastered Ultra Instinct (92% Autonomous Dodge + Instant Transmission Counter + Silver Aura)
            ActorTrait mui = RegisterTrait(TraitMUI, "ui/icons/iconMUI");
            mui.base_stats["health"] = 30000f;
            mui.base_stats["multiplier_health"] = 8.00f;
            mui.base_stats["damage"] = 1500f;
            mui.base_stats["multiplier_damage"] = 8.00f;
            mui.base_stats["multiplier_speed"] = 4.50f;
            mui.base_stats["multiplier_attack_speed"] = 3.00f;
            mui.base_stats["armor"] = 99f;
            mui.base_stats["critical_chance"] = 0.90f;
            mui.base_stats["critical_damage_multiplier"] = 2.50f;
            mui.base_stats["scale"] = 0.03f;
            mui.base_stats["size"] = 1.00f;
            mui.base_stats["knockback"] = 5.0f;
            mui.base_stats["area_of_effect"] = 3.0f;
            mui.base_stats["accuracy"] = 100f;
            mui.base_stats["skill_combat"] = 100f;
            mui.base_stats["lifespan"] = 1000f;
        }

        private static ActorTrait RegisterTrait(string pId, string pIconPath)
        {
            ActorTrait existing = AssetManager.traits.get(pId);
            if (existing != null) return existing;

            ActorTrait trait = new ActorTrait();
            trait.id = pId;
            trait.group_id = GroupId;
            trait.path_icon = pIconPath;
            trait.type = TraitType.Positive;
            trait.can_be_given = true;
            trait.can_be_removed = true;

            AssetManager.traits.add(trait);
            trait.unlock(true);
            return trait;
        }

        /// <summary>
        /// Transforms a Saiyan into the requested form, removing any other active transformation
        /// so only one form is active at a time. Rejects non-Saiyans unless pGrantBloodIfMissing is true.
        /// </summary>
        public static bool TransformSaiyan(Actor pActor, string pTargetFormId, bool pGrantBloodIfMissing = false)
        {
            if (pActor == null || !pActor.isAlive()) return false;

            if (!SafeActorAPI.IsSaiyan(pActor))
            {
                if (!pGrantBloodIfMissing)
                {
                    // Strictly restricted to the Saiyan race!
                    return false;
                }
                pActor.addTrait(TraitSaiyanBlood);
            }

            // Oozaru requires a Saiyan Tail
            if (pTargetFormId == TraitOozaru && !pActor.hasTrait(TraitSaiyanTail))
            {
                return false;
            }

            // Remove all other transformation forms so forms never stack
            for (int i = 0; i < AllTransformationForms.Length; i++)
            {
                string form = AllTransformationForms[i];
                if (form != pTargetFormId && pActor.hasTrait(form))
                {
                    SafeActorAPI.RemoveTrait(pActor, form);
                }
            }

            bool added = pActor.addTrait(pTargetFormId);
            pActor.restoreHealth(25000);
            SafeActorAPI.SpawnKiShockwave(pActor.current_tile, 1.4f);
            return added;
        }

        /// <summary>
        /// Returns the highest active Saiyan transformation form ID on the actor, or null if in base form.
        /// </summary>
        public static string GetActiveTransformation(Actor pActor)
        {
            if (pActor == null || !pActor.isAlive()) return null;
            for (int i = AllTransformationForms.Length - 1; i >= 0; i--)
            {
                string form = AllTransformationForms[i];
                if (pActor.hasTrait(form)) return form;
            }
            return null;
        }

        /// <summary>
        /// Enforces the rule that ONLY Saiyans can hold Saiyan transformations.
        /// Also ensures that if multiple forms were added via the Trait Editor, only the highest tier remains.
        /// </summary>
        public static void EnforceSaiyanExclusivity(Actor pActor)
        {
            if (pActor == null || !pActor.isAlive()) return;

            bool isSaiyan = SafeActorAPI.IsSaiyan(pActor);
            if (!isSaiyan)
            {
                for (int i = 0; i < AllTransformationForms.Length; i++)
                {
                    if (pActor.hasTrait(AllTransformationForms[i]))
                    {
                        SafeActorAPI.RemoveTrait(pActor, AllTransformationForms[i]);
                    }
                }
                return;
            }

            string highest = null;
            for (int i = AllTransformationForms.Length - 1; i >= 0; i--)
            {
                string form = AllTransformationForms[i];
                if (pActor.hasTrait(form))
                {
                    if (highest == null)
                    {
                        highest = form;
                    }
                    else
                    {
                        SafeActorAPI.RemoveTrait(pActor, form);
                    }
                }
            }
        }
    }
}
