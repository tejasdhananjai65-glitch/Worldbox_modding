using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace SaiyanBox
{
    /// <summary>
    /// Registers the custom Saiyan species ("unit_saiyan") in AssetManager.actor_library
    /// and a matching Saiyan civilization kingdom in AssetManager.kingdoms.
    /// Sets need_colored_sprite = false, use_phenotypes = false, and has_override_sprite = true
    /// so WorldBox's QuantumSpriteLibrary renders our 16x16 anime Saiyan unit cleanly on the map.
    /// </summary>
    public static class SaiyanSpecies
    {
        public const string SpeciesId = "unit_saiyan";
        public const string KingdomId = "saiyan_empire";

        private static readonly Dictionary<string, Sprite> _cachedSprites = new Dictionary<string, Sprite>();
        private static Sprite _fallbackSprite;

        public static void Init()
        {
            RegisterSaiyanActorAsset();
            RegisterSaiyanKingdomAsset();
        }

        private static void RegisterSaiyanActorAsset()
        {
            if (AssetManager.actor_library.get(SpeciesId) != null) return;

            ActorAsset template = AssetManager.actor_library.get("unit_human");
            if (template == null)
            {
                template = AssetManager.actor_library.get("human");
            }

            ActorAsset saiyan = null;
            if (template != null)
            {
                AssetManager.actor_library.clone(out saiyan, template);
            }
            else
            {
                saiyan = new ActorAsset();
                saiyan.base_stats = new BaseStats();
            }

            saiyan.id = SpeciesId;
            saiyan.name_locale = SpeciesId;
            saiyan.color_hex = "#FF8C00";
            saiyan.is_humanoid = true;
            saiyan.can_have_subspecies = false;
            saiyan.can_edit_traits = true;
            saiyan.finish_scale_on_creation = true;

            // CRITICAL: Disable vanilla humanoid modular palette/phenotype recoloring
            // so WorldBox directly renders the custom pixel-art frames without failing DynamicSpriteCreator
            saiyan.need_colored_sprite = false;
            saiyan.use_phenotypes = false;
            saiyan.has_baby_form = false;
            saiyan.texture_atlas = 0; // UnitTextureAtlasID.None
            saiyan.has_advanced_textures = false;
            saiyan.has_sprite_renderer = false;
            saiyan.render_heads_for_babies = false;
            saiyan.texture_asset = new ActorTextureSubAsset("actors/saiyanbox/" + SpeciesId + "/", false);
            saiyan.animation_walk = ActorAnimationSequences.walk_0_3;
            saiyan.animation_swim = ActorAnimationSequences.swim_0_3;
            saiyan.animation_idle = ActorAnimationSequences.idle_0_3;

            // Direct sprite override callback: QuantumSpriteLibrary calls this directly every render tick
            saiyan.has_override_sprite = true;
            saiyan.get_override_sprite = GetSaiyanSprite;

            // Base Saiyan warrior stats (stronger, tougher, and more aggressive than vanilla humans)
            if (saiyan.base_stats == null)
            {
                saiyan.base_stats = new BaseStats();
            }
            saiyan.base_stats["health"] = 350f;
            saiyan.base_stats["damage"] = 32f;
            saiyan.base_stats["speed"] = 7f;
            saiyan.base_stats["attack_speed"] = 2f;
            saiyan.base_stats["armor"] = 12f;
            saiyan.base_stats["critical_chance"] = 0.12f;
            saiyan.base_stats["scale"] = 0.1f;
            saiyan.base_stats["size"] = 0.55f;
            saiyan.base_stats["lifespan"] = 120f;
            saiyan.base_stats["stamina"] = 150f;
            saiyan.base_stats["mana"] = 150f;
            saiyan.base_stats["skill_combat"] = 20f;
            saiyan.base_stats["warfare"] = 15f;

            // Innate starting traits for every Saiyan
            if (saiyan.traits == null)
            {
                saiyan.traits = new List<string>();
            }
            if (!saiyan.traits.Contains(SaiyanTraits.TraitSaiyanBlood))
            {
                saiyan.traits.Add(SaiyanTraits.TraitSaiyanBlood);
            }
            if (!saiyan.traits.Contains(SaiyanTraits.TraitSaiyanTail))
            {
                saiyan.traits.Add(SaiyanTraits.TraitSaiyanTail);
            }

            AssetManager.actor_library.add(saiyan);

            RelinkActorLibrary(saiyan);
        }

        public static Sprite GetSaiyanSprite(Actor pActor)
        {
            if (pActor == null) return GetFallbackSprite();

            string action = "idle";
            int frame = 0;

            if (!pActor.isAlive())
            {
                action = "idle";
                frame = 0;
            }
            else if (!pActor.is_moving)
            {
                action = "idle";
                frame = (int)(Time.time * 4f) % 4;
            }
            else if (pActor.current_tile != null && pActor.current_tile.Type.liquid && pActor.position_height <= 0f)
            {
                action = "swim";
                frame = (int)(Time.time * 8f) % 4;
            }
            else
            {
                action = "walk";
                frame = (int)(Time.time * 8f) % 4;
            }

            string spriteKey = "actors/saiyanbox/" + SpeciesId + "/main/" + action + "_" + frame;
            Sprite s;
            if (!_cachedSprites.TryGetValue(spriteKey, out s) || s == null)
            {
                s = SpriteTextureLoader.getSprite(spriteKey);
                if (s == null)
                {
                    s = GetFallbackSprite();
                }
                _cachedSprites[spriteKey] = s;
            }
            return s;
        }

        private static Sprite GetFallbackSprite()
        {
            if (_fallbackSprite == null)
            {
                _fallbackSprite = SpriteTextureLoader.getSprite("actors/saiyanbox/" + SpeciesId + "/main/idle_0");
            }
            return _fallbackSprite;
        }

        private static void RelinkActorLibrary(ActorAsset pSaiyanAsset)
        {
            object lib = AssetManager.actor_library;
            if (lib == null) return;
            Type libType = lib.GetType();

            if (pSaiyanAsset != null)
            {
                InvokeIfPresent(lib, libType, "loadTexturesAndSprites", new object[] { pSaiyanAsset });
            }
            InvokeIfPresent(lib, libType, "loadAutoTextures", new object[] { AssetManager.actor_library.list });
            InvokeIfPresent(lib, libType, "linkSpells", null);
            InvokeIfPresent(lib, libType, "loadShadows", null);
            InvokeIfPresent(lib, libType, "setupBoolsAvatarPrefabs", null);
            InvokeIfPresent(lib, libType, "setupBoolSpriteOverrides", null);
            InvokeIfPresent(lib, libType, "linkArchitectures", null);
            InvokeIfPresent(lib, libType, "generateFmodPaths", null);
        }

        private static void InvokeIfPresent(object pTarget, Type pType, string pMethodName, object[] pArgs)
        {
            try
            {
                MethodInfo m = AccessTools.Method(pType, pMethodName);
                if (m != null)
                {
                    m.Invoke(pTarget, pArgs);
                }
            }
            catch (Exception e)
            {
                Main.LogWarning("ActorAssetLibrary." + pMethodName + " note: " + e.Message);
            }
        }

        private static void RegisterSaiyanKingdomAsset()
        {
            try
            {
                if (AssetManager.kingdoms == null || AssetManager.kingdoms.get(KingdomId) != null) return;

                KingdomAsset humanKingdom = AssetManager.kingdoms.get("human");
                KingdomAsset saiyanKingdom = new KingdomAsset();
                saiyanKingdom.id = KingdomId;
                saiyanKingdom.civ = true;
                if (humanKingdom != null)
                {
                    saiyanKingdom.default_kingdom_color = humanKingdom.default_kingdom_color;
                    saiyanKingdom.default_civ_color_index = humanKingdom.default_civ_color_index;
                    saiyanKingdom.color_building = humanKingdom.color_building;
                }
                AssetManager.kingdoms.add(saiyanKingdom);
            }
            catch (Exception e)
            {
                Main.LogWarning("KingdomAsset registration note: " + e.Message);
            }
        }
    }
}
