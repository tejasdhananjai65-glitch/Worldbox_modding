using System;
using System.Collections.Generic;
using NeoModLoader.General;
using NeoModLoader.General.UI.Tab;
using UnityEngine;

namespace SaiyanBox
{
    /// <summary>
    /// Registers all Saiyan God Powers and creates the "Saiyan Box" PowersTab once the UI is ready.
    /// </summary>
    public static class SaiyanPowers
    {
        public const string TabId = "saiyan_tab";
        public const string TabGroup = "saiyan_powers_group";

        public const string PowerSpawnSaiyan = "spawn_saiyan";
        public const string PowerSSJ1 = "power_ssj1";
        public const string PowerSSJ2 = "power_ssj2";
        public const string PowerSSJ3 = "power_ssj3";
        public const string PowerLSSJ = "power_lssj";
        public const string PowerSSG = "power_ssg";
        public const string PowerSSB = "power_ssb";
        public const string PowerMUI = "power_mui";
        public const string PowerFullMoon = "power_full_moon";
        public const string PowerKamehameha = "power_kamehameha_strike";

        public static void Init()
        {
            RegisterSpawnSaiyanPower();
            RegisterTransformationPower(PowerSSJ1, "ui/icons/iconSSJ1", SaiyanTraits.TraitSSJ1);
            RegisterTransformationPower(PowerSSJ2, "ui/icons/iconSSJ2", SaiyanTraits.TraitSSJ2);
            RegisterTransformationPower(PowerSSJ3, "ui/icons/iconSSJ3", SaiyanTraits.TraitSSJ3);
            RegisterTransformationPower(PowerLSSJ, "ui/icons/iconLSSJ", SaiyanTraits.TraitLSSJ);
            RegisterTransformationPower(PowerSSG, "ui/icons/iconSSG", SaiyanTraits.TraitSSG);
            RegisterTransformationPower(PowerSSB, "ui/icons/iconSSB", SaiyanTraits.TraitSSB);
            RegisterTransformationPower(PowerMUI, "ui/icons/iconMUI", SaiyanTraits.TraitMUI);
            RegisterFullMoonPower();
            RegisterKamehamehaPower();
        }

        private static void RegisterSpawnSaiyanPower()
        {
            if (AssetManager.powers.get(PowerSpawnSaiyan) != null) return;

            GodPower power = new GodPower();
            power.id = PowerSpawnSaiyan;
            power.name = PowerSpawnSaiyan;
            power.path_icon = "ui/icons/iconSaiyanBlood";
            power.actor_asset_id = SaiyanSpecies.SpeciesId;
            power.show_spawn_effect = true;
            power.force_brush = "circ_0";

            power.click_action = (WorldTile pTile, string pPowerId) =>
            {
                if (pTile == null || MapBox.instance == null) return false;
                Actor unit = SafeActorAPI.SpawnSaiyanUnit(pTile);
                if (unit != null)
                {
                    SafeActorAPI.SpawnVisualEffectOnTile(pTile);
                    return true;
                }
                return false;
            };

            AssetManager.powers.add(power);
        }

        private static void RegisterTransformationPower(string pPowerId, string pIconPath, string pFormTraitId)
        {
            if (AssetManager.powers.get(pPowerId) != null) return;

            GodPower power = new GodPower();
            power.id = pPowerId;
            power.name = pPowerId;
            power.path_icon = pIconPath;

            power.click_action = (WorldTile pTile, string pId) =>
            {
                if (pTile == null || MapBox.instance == null) return false;

                Vector3 clickPos = SafeActorAPI.GetTilePosition(pTile);
                bool anyTransformed = false;

                foreach (Actor actor in MapBox.instance.units)
                {
                    if (actor == null || !actor.isAlive() || actor.current_tile == null) continue;

                    bool inRange = (actor.current_tile == pTile);
                    if (!inRange && clickPos != Vector3.zero)
                    {
                        Vector3 unitPos = SafeActorAPI.GetActorWorldPosition(actor);
                        if ((unitPos - clickPos).sqrMagnitude <= 16f)
                        {
                            inRange = true;
                        }
                    }

                    if (inRange && SafeActorAPI.IsSaiyan(actor))
                    {
                        SaiyanTraits.TransformSaiyan(actor, pFormTraitId, false);
                        anyTransformed = true;
                    }
                }

                if (anyTransformed)
                {
                    SafeActorAPI.SpawnKiShockwave(pTile, 1.8f);
                }
                return anyTransformed;
            };

            AssetManager.powers.add(power);
        }

        private static void RegisterFullMoonPower()
        {
            if (AssetManager.powers.get(PowerFullMoon) != null) return;

            GodPower power = new GodPower();
            power.id = PowerFullMoon;
            power.name = PowerFullMoon;
            power.path_icon = "ui/icons/iconFullMoon";

            power.click_action = (WorldTile pTile, string pPowerId) =>
            {
                if (pTile == null || MapBox.instance == null) return false;

                Vector3 clickPos = SafeActorAPI.GetTilePosition(pTile);
                bool anyAffected = false;

                foreach (Actor actor in MapBox.instance.units)
                {
                    if (actor == null || !actor.isAlive() || actor.current_tile == null) continue;

                    bool inRange = (actor.current_tile == pTile);
                    if (!inRange && clickPos != Vector3.zero)
                    {
                        Vector3 unitPos = SafeActorAPI.GetActorWorldPosition(actor);
                        if ((unitPos - clickPos).sqrMagnitude <= 36f)
                        {
                            inRange = true;
                        }
                    }

                    if (inRange && SafeActorAPI.IsSaiyan(actor) && actor.hasTrait(SaiyanTraits.TraitSaiyanTail))
                    {
                        SafeActorAPI.AddStatus(actor, SaiyanStatusEffects.StatusBlutzWaves, 45f);
                        SaiyanTraits.TransformSaiyan(actor, SaiyanTraits.TraitOozaru, false);
                        anyAffected = true;
                    }
                }

                SafeActorAPI.SpawnKiShockwave(pTile, 2.2f);
                return anyAffected;
            };

            AssetManager.powers.add(power);
        }

        private static void RegisterKamehamehaPower()
        {
            if (AssetManager.powers.get(PowerKamehameha) != null) return;

            GodPower power = new GodPower();
            power.id = PowerKamehameha;
            power.name = PowerKamehameha;
            power.path_icon = "ui/icons/iconKamehameha";

            power.click_action = (WorldTile pTile, string pPowerId) =>
            {
                if (pTile == null || MapBox.instance == null) return false;

                SafeActorAPI.SpawnKiShockwave(pTile, 3.5f);
                SafeActorAPI.SpawnVisualEffectOnTile(pTile);

                Vector3 center = SafeActorAPI.GetTilePosition(pTile);
                foreach (Actor actor in MapBox.instance.units)
                {
                    if (actor == null || !actor.isAlive() || actor.current_tile == null) continue;
                    Vector3 pos = SafeActorAPI.GetActorWorldPosition(actor);
                    if (center != Vector3.zero && (pos - center).sqrMagnitude <= 25f)
                    {
                        if (SafeActorAPI.IsSaiyan(actor))
                        {
                            actor.restoreHealth(10000);
                            SafeActorAPI.AddStatus(actor, SaiyanStatusEffects.StatusKaioken, 20f);
                        }
                    }
                }
                return true;
            };

            AssetManager.powers.add(power);
        }

        public static void CreatePowerTab()
        {
            Sprite tabIcon = SpriteTextureLoader.getSprite("ui/icons/iconSaiyanTab");
            if (tabIcon == null)
            {
                tabIcon = SpriteTextureLoader.getSprite("ui/icons/iconSSJ1");
            }
            if (tabIcon == null) return;

            PowersTab tab = TabManager.CreateTab(TabId, TabId, TabId + "_description", tabIcon);
            tab.SetLayout(new List<string> { TabGroup });

            AddButton(tab, PowerSpawnSaiyan, "ui/icons/iconSaiyanBlood");
            AddButton(tab, PowerSSJ1, "ui/icons/iconSSJ1");
            AddButton(tab, PowerSSJ2, "ui/icons/iconSSJ2");
            AddButton(tab, PowerSSJ3, "ui/icons/iconSSJ3");
            AddButton(tab, PowerLSSJ, "ui/icons/iconLSSJ");
            AddButton(tab, PowerSSG, "ui/icons/iconSSG");
            AddButton(tab, PowerSSB, "ui/icons/iconSSB");
            AddButton(tab, PowerMUI, "ui/icons/iconMUI");
            AddButton(tab, PowerFullMoon, "ui/icons/iconFullMoon");
            AddButton(tab, PowerKamehameha, "ui/icons/iconKamehameha");

            tab.UpdateLayout();
        }

        private static void AddButton(PowersTab pTab, string pPowerId, string pIconPath)
        {
            Sprite icon = SpriteTextureLoader.getSprite(pIconPath);
            if (icon == null) return;
            pTab.AddPowerButton(TabGroup, PowerButtonCreator.CreateGodPowerButton(pPowerId, icon));
        }
    }
}
