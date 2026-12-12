using System.Collections.Generic;
using NeoModLoader.General;

namespace SaiyanBox
{
    /// <summary>
    /// Ensures all localization keys are registered both via Locales/en.json and runtime LM API.
    /// Follows exact WorldBox key rules:
    /// - Trait: trait_<id> / trait_<id>_info
    /// - Trait group: trait_group_<id>
    /// - God power: <id> / <id>_description (no "power_" prefix added by the game)
    /// - Status effect: effect.locale_id / effect.locale_description
    /// </summary>
    public static class SaiyanLocale
    {
        public static void Init()
        {
            Dictionary<string, string> strings = new Dictionary<string, string>
            {
                { "trait_group_saiyan_transformations", "Saiyan Transformations & Ki" },
                { "unit_saiyan", "Saiyan" },
                { "unit_saiyan_description", "A proud, battle-hungry warrior race born with innate Ki potential, tails, Zenkai adaptation, and exclusive access to Super Saiyan and Divine transformations." },

                { "trait_saiyan_blood", "Saiyan Bloodline" },
                { "trait_saiyan_blood_info", "Pure Saiyan genetics. Grants natural combat prowess, Zenkai adaptation when surviving near-death battles, and exclusive access to all Saiyan transformations." },
                { "trait_saiyan_tail", "Saiyan Tail" },
                { "trait_saiyan_tail_info", "Prehensile Saiyan tail. Grants extra balance and allows transforming into a colossal Great Ape (Oozaru) under Blutz Waves or the Moon Era." },
                { "trait_zenkai_boost", "Zenkai Boost" },
                { "trait_zenkai_boost_info", "Saiyan cellular memory awakened by surviving near-fatal combat. Permanently elevates base health, speed, and destructive power." },

                { "trait_ssj1", "Super Saiyan (SSJ1)" },
                { "trait_ssj1_info", "The legendary golden warrior awakened by fury! Multiplies combat speed, strength, and durability with a blazing golden Ki aura. (Saiyan Exclusive)" },
                { "trait_ssj2", "Super Saiyan 2 (SSJ2)" },
                { "trait_ssj2_info", "Ascended Super Saiyan wreathed in crackling bio-electric lightning arcs. Deals chain-lightning shock damage to nearby foes. (Saiyan Exclusive)" },
                { "trait_ssj3", "Super Saiyan 3 (SSJ3)" },
                { "trait_ssj3_info", "Pushes mortal Saiyan Ki to its absolute limit with flowing waist-length golden hair and earth-shaking Dragon Fist shockwaves. (Saiyan Exclusive)" },
                { "trait_oozaru", "Great Ape (Oozaru)" },
                { "trait_oozaru_info", "Colossal primal beast awakened by Blutz Waves absorbed through a Saiyan tail. Crushes armies with titanic size and shockwaves. (Saiyan Exclusive)" },
                { "trait_legendary_ssj", "Legendary Super Saiyan (LSSJ)" },
                { "trait_legendary_ssj_info", "Once-in-a-millennium berserker mutation with overflowing emerald Ki that continuously surges higher in battle. (Saiyan Exclusive)" },
                { "trait_ssg", "Super Saiyan God (SSG)" },
                { "trait_ssg_info", "A Saiyan infused with crimson Divine Ki. Grants a sleeker form, fiery aura, rapid divine health regeneration, and immense speed. (Saiyan Exclusive)" },
                { "trait_ssb", "Super Saiyan Blue (SSB)" },
                { "trait_ssb_info", "Super Saiyan God Super Saiyan. Combines Super Saiyan power with tranquil azure God Ki and long-range Kamehameha Ki blasts. (Saiyan Exclusive)" },
                { "trait_ui_sign", "Ultra Instinct -Sign-" },
                { "trait_ui_sign_info", "The gateway to autonomous movement. The body reacts on its own, dodging 70% of incoming attacks and countering instantly. (Saiyan Exclusive)" },
                { "trait_mui", "Mastered Ultra Instinct (MUI)" },
                { "trait_mui_info", "The realm of the Angels. Silver hair and cosmic aura; autonomously dodges 92% of all attacks with Instant Transmission steps and devastating counter-strikes! (Saiyan Exclusive)" },

                { "status_kaioken", "Kaio-ken x10" },
                { "status_kaioken_description", "Multiplies speed and attack power at the cost of intense physical strain." },
                { "status_ultra_instinct_flow", "Autonomous Counter Flow" },
                { "status_ultra_instinct_flow_description", "Heightened angelic reflexes after an Ultra Instinct dodge, massively boosting attack speed and critical strikes." },
                { "status_zenkai_surge", "Zenkai Power Surge" },
                { "status_zenkai_surge_description", "Rapidly regenerating vitality and surging battle power after surviving a near-fatal blow." },
                { "status_blutz_waves", "Blutz Wave Radiation" },
                { "status_blutz_waves_description", "High-density lunar rays that force tailed Saiyans to transform into Great Apes (Oozaru)." },

                { "saiyan_tab", "Saiyan Box" },
                { "saiyan_tab_description", "Spawn Saiyan warriors, trigger SSJ1-3, SSG, SSB, LSSJ, Oozaru, and Mastered Ultra Instinct, or unleash Ki strikes." },
                { "spawn_saiyan", "Spawn Saiyan Warrior" },
                { "spawn_saiyan_description", "Spawns a pure-blooded Saiyan warrior with Saiyan Bloodline and a Saiyan Tail." },
                { "power_ssj1", "Awaken Super Saiyan (SSJ1)" },
                { "power_ssj1_description", "Transforms Saiyans on the target tile into Super Saiyan (SSJ1)." },
                { "power_ssj2", "Awaken Super Saiyan 2 (SSJ2)" },
                { "power_ssj2_description", "Transforms Saiyans on the target tile into bio-electric Super Saiyan 2 (SSJ2)." },
                { "power_ssj3", "Awaken Super Saiyan 3 (SSJ3)" },
                { "power_ssj3_description", "Transforms Saiyans on the target tile into Super Saiyan 3 (SSJ3)." },
                { "power_lssj", "Awaken Legendary Super Saiyan" },
                { "power_lssj_description", "Transforms Saiyans on the target tile into the berserker Legendary Super Saiyan (Broly form)." },
                { "power_ssg", "Super Saiyan God Ritual (SSG)" },
                { "power_ssg_description", "Bestows crimson Divine Ki upon Saiyans on the target tile, awakening Super Saiyan God." },
                { "power_ssb", "Awaken Super Saiyan Blue (SSB)" },
                { "power_ssb_description", "Transforms Saiyans on the target tile into Super Saiyan Blue (SSGSS)." },
                { "power_mui", "Awaken Mastered Ultra Instinct (MUI)" },
                { "power_mui_description", "Grants Saiyans on the target tile Mastered Ultra Instinct with 92% autonomous dodge and counter-attacks." },
                { "power_full_moon", "Blutz Wave Full Moon" },
                { "power_full_moon_description", "Bathes the area in lunar Blutz Waves, transforming tailed Saiyans into colossal Great Apes (Oozaru)." },
                { "power_kamehameha_strike", "Divine Kamehameha Detonation" },
                { "power_kamehameha_strike_description", "Unleashes a cataclysmic Ki blast wave on the clicked tile, obliterating enemies and empowering nearby Saiyans." },

                { "saiyanbox_config", "SaiyanBox Settings" },
                { "auto_transform", "Natural Combat Transformations" },
                { "auto_transform Description", "Allow Saiyans to naturally ascend through SSJ1, SSJ2, SSJ3, SSG, SSB, and Ultra Instinct during intense battles." },
                { "show_auras", "Anime Auras & Hair Models" },
                { "show_auras Description", "Render animated pulsing Dragon Ball Ki auras and form-specific anime hair overlays on transformed Saiyans." },
                { "enable_ki_blasts", "Ranged Ki Blasts & Shockwaves" },
                { "enable_ki_blasts Description", "Allow transformed Saiyans to fire explosive Ki blasts, bio-lightning arcs, and shockwaves in combat." },
                { "mui_dodge_chance", "MUI Autonomous Dodge %" },
                { "mui_dodge_chance Description", "Percentage chance (50-99%) for Mastered Ultra Instinct Saiyans to autonomously dodge and counter any incoming attack." }
            };

            foreach (KeyValuePair<string, string> kvp in strings)
            {
                LM.AddToCurrentLocale(kvp.Key, kvp.Value);
                LM.Add("en", kvp.Key, kvp.Value);
            }
            LM.ApplyLocale(false);
        }
    }
}
