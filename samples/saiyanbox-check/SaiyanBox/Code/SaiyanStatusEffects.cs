namespace SaiyanBox
{
    /// <summary>
    /// Registers custom Dragon Ball status effects:
    /// - status_kaioken (Kaio-ken x10 burst buff)
    /// - status_ultra_instinct_flow (Autonomous Counter Flow triggered upon MUI dodge)
    /// - status_zenkai_surge (Rapid healing + battle surge after surviving near-death)
    /// - status_blutz_waves (Lunar Blutz radiation triggering Great Ape Oozaru on tailed Saiyans)
    /// </summary>
    public static class SaiyanStatusEffects
    {
        public const string StatusKaioken = "status_kaioken";
        public const string StatusUltraInstinctFlow = "status_ultra_instinct_flow";
        public const string StatusZenkaiSurge = "status_zenkai_surge";
        public const string StatusBlutzWaves = "status_blutz_waves";

        public static void Init()
        {
            CreateKaioken();
            CreateUltraInstinctFlow();
            CreateZenkaiSurge();
            CreateBlutzWaves();
        }

        private static void CreateKaioken()
        {
            if (AssetManager.status.get(StatusKaioken) != null) return;

            StatusAsset effect = new StatusAsset();
            effect.id = StatusKaioken;
            effect.locale_id = StatusKaioken;
            effect.locale_description = StatusKaioken + "_description";
            effect.duration = 20f;
            effect.action_interval = 2f;
            effect.path_icon = "ui/icons/iconSSG";

            AssetManager.status.add(effect);

            effect.base_stats["multiplier_speed"] = 1.0f;
            effect.base_stats["multiplier_damage"] = 1.0f;
            effect.base_stats["multiplier_attack_speed"] = 0.75f;

            effect.action = (BaseSimObject pTarget, WorldTile pTile) =>
            {
                Actor actor = pTarget as Actor;
                if (actor != null && actor.isAlive())
                {
                    SafeActorAPI.SpawnKiShockwave(actor.current_tile, 0.5f);
                }
                return true;
            };
        }

        private static void CreateUltraInstinctFlow()
        {
            if (AssetManager.status.get(StatusUltraInstinctFlow) != null) return;

            StatusAsset effect = new StatusAsset();
            effect.id = StatusUltraInstinctFlow;
            effect.locale_id = StatusUltraInstinctFlow;
            effect.locale_description = StatusUltraInstinctFlow + "_description";
            effect.duration = 12f;
            effect.action_interval = 1.5f;
            effect.path_icon = "ui/icons/iconMUI";

            AssetManager.status.add(effect);

            effect.base_stats["multiplier_attack_speed"] = 1.50f;
            effect.base_stats["multiplier_speed"] = 1.20f;
            effect.base_stats["critical_chance"] = 0.50f;
            effect.base_stats["critical_damage_multiplier"] = 1.00f;

            effect.action = (BaseSimObject pTarget, WorldTile pTile) =>
            {
                Actor actor = pTarget as Actor;
                if (actor != null && actor.isAlive())
                {
                    actor.restoreHealth(250);
                }
                return true;
            };
        }

        private static void CreateZenkaiSurge()
        {
            if (AssetManager.status.get(StatusZenkaiSurge) != null) return;

            StatusAsset effect = new StatusAsset();
            effect.id = StatusZenkaiSurge;
            effect.locale_id = StatusZenkaiSurge;
            effect.locale_description = StatusZenkaiSurge + "_description";
            effect.duration = 15f;
            effect.action_interval = 1f;
            effect.path_icon = "ui/icons/iconZenkaiBoost";

            AssetManager.status.add(effect);

            effect.base_stats["multiplier_damage"] = 0.60f;
            effect.base_stats["armor"] = 25f;

            effect.action = (BaseSimObject pTarget, WorldTile pTile) =>
            {
                Actor actor = pTarget as Actor;
                if (actor != null && actor.isAlive())
                {
                    actor.restoreHealth(300);
                }
                return true;
            };
        }

        private static void CreateBlutzWaves()
        {
            if (AssetManager.status.get(StatusBlutzWaves) != null) return;

            StatusAsset effect = new StatusAsset();
            effect.id = StatusBlutzWaves;
            effect.locale_id = StatusBlutzWaves;
            effect.locale_description = StatusBlutzWaves + "_description";
            effect.duration = 45f;
            effect.action_interval = 2f;
            effect.path_icon = "ui/icons/iconFullMoon";

            AssetManager.status.add(effect);

            effect.base_stats["multiplier_health"] = 0.50f;

            effect.action = (BaseSimObject pTarget, WorldTile pTile) =>
            {
                Actor actor = pTarget as Actor;
                if (actor != null && actor.isAlive() && SafeActorAPI.IsSaiyan(actor) && actor.hasTrait(SaiyanTraits.TraitSaiyanTail))
                {
                    if (!actor.hasTrait(SaiyanTraits.TraitOozaru))
                    {
                        SaiyanTraits.TransformSaiyan(actor, SaiyanTraits.TraitOozaru);
                    }
                }
                return true;
            };
        }
    }
}
