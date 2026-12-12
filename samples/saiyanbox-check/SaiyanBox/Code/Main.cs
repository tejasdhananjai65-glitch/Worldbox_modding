using System;
using System.Reflection;
using HarmonyLib;
using NeoModLoader.api;
using NeoModLoader.General;
using UnityEngine;

namespace SaiyanBox
{
    /// <summary>
    /// Entry point for SaiyanBox.
    /// NeoModLoader scans for the first non-abstract MonoBehaviour implementing IMod,
    /// so Main is the ONLY MonoBehaviour in this assembly.
    /// </summary>
    public class Main : BasicMod<Main>
    {
        public const string ModGuid = "com.saiyanbox.worldbox";
        private bool _tabCreated;
        private Harmony _harmony;

        protected override void OnModLoad()
        {
            LogInfo("SaiyanBox loading — awakening Saiyan bloodlines...");

            Stage("Localization", SaiyanLocale.Init);
            Stage("StatusEffects", SaiyanStatusEffects.Init);
            Stage("Traits", SaiyanTraits.Init);
            Stage("Species", SaiyanSpecies.Init);
            Stage("Powers", SaiyanPowers.Init);
            Stage("HarmonyPatches", InitHarmony);

            LogInfo("SaiyanBox ready!");
        }

        private void InitHarmony()
        {
            _harmony = new Harmony(ModGuid);
            _harmony.PatchAll(Assembly.GetExecutingAssembly());
            SaiyanPatches.ApplyDynamicPatches(_harmony);
        }

        private static void Stage(string pName, Action pAction)
        {
            try
            {
                pAction();
                LogInfo("Stage '" + pName + "' initialized.");
            }
            catch (Exception e)
            {
                LogError("Stage '" + pName + "' failed: " + e);
            }
        }

        private void Update()
        {
            if (!global::Config.game_loaded) return;
            if (MapBox.instance == null) return;

            if (!_tabCreated)
            {
                _tabCreated = true;
                try
                {
                    SaiyanPowers.CreatePowerTab();
                    LogInfo("SaiyanBox power tab created.");
                }
                catch (Exception e)
                {
                    LogError("Failed to create SaiyanBox power tab: " + e);
                }
            }

            try
            {
                SaiyanCombatAndAuraManager.Tick(Time.deltaTime);
            }
            catch (Exception e)
            {
                LogWarning("SaiyanCombatAndAuraManager tick warning: " + e.Message);
            }
        }
    }
}
