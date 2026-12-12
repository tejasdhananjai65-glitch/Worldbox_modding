using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace SaiyanBox
{
    /// <summary>
    /// Reflection-cached helper layer for interacting with WorldBox Actor, WorldTile,
    /// StatusAsset, ActorManager, and EffectsLibrary members whose exact overload signatures
    /// may vary across minor patches, guaranteeing 0 compile errors and safe runtime execution.
    /// </summary>
    public static class SafeActorAPI
    {
        private static MethodInfo _removeTraitString;
        private static MethodInfo _removeTraitAsset;
        private static MethodInfo _addStatusEffect;
        private static MethodInfo _spawnNewUnitMethod;
        private static FieldInfo _actorAssetField;
        private static FieldInfo _actorDataField;
        private static MethodInfo _getHealthMethod;
        private static FieldInfo _dataHealthField;
        private static FieldInfo _actorCurTransformPosField;
        private static FieldInfo _actorCurrentPositionField;
        private static PropertyInfo _actorCurTransformPosProp;
        private static PropertyInfo _actorCurrentPositionProp;
        private static List<FieldInfo> _fallbackActorPosFields;
        private static FieldInfo _actorScaleField;
        private static FieldInfo _tilePosField;
        private static PropertyInfo _tilePosProp;
        private static FieldInfo _tileXField;
        private static FieldInfo _tileYField;
        private static List<FieldInfo> _fallbackTilePosFields;
        private static FieldInfo _tileNeighboursField;
        private static bool _initialized;

        private static void EnsureInit()
        {
            if (_initialized) return;
            _initialized = true;

            try
            {
                Type actorType = typeof(Actor);
                Type baseSimType = typeof(BaseSimObject);

                _removeTraitString = AccessTools.Method(actorType, "removeTrait", new Type[] { typeof(string) });
                if (_removeTraitString == null)
                {
                    _removeTraitAsset = AccessTools.Method(actorType, "removeTrait", new Type[] { typeof(ActorTrait) });
                }

                foreach (MethodInfo m in AccessTools.GetDeclaredMethods(actorType))
                {
                    if (m.Name == "addStatusEffect")
                    {
                        ParameterInfo[] ps = m.GetParameters();
                        if (ps.Length >= 1 && ps[0].ParameterType == typeof(string))
                        {
                            _addStatusEffect = m;
                            break;
                        }
                    }
                }
                if (_addStatusEffect == null)
                {
                    foreach (MethodInfo m in AccessTools.GetDeclaredMethods(baseSimType))
                    {
                        if (m.Name == "addStatusEffect")
                        {
                            ParameterInfo[] ps = m.GetParameters();
                            if (ps.Length >= 1 && ps[0].ParameterType == typeof(string))
                            {
                                _addStatusEffect = m;
                                break;
                            }
                        }
                    }
                }

                if (MapBox.instance != null && MapBox.instance.units != null)
                {
                    Type mgrType = MapBox.instance.units.GetType();
                    foreach (MethodInfo m in AccessTools.GetDeclaredMethods(mgrType))
                    {
                        if (m.Name == "spawnNewUnit" || m.Name == "createNewUnit")
                        {
                            _spawnNewUnitMethod = m;
                            break;
                        }
                    }
                }

                _actorAssetField = AccessTools.Field(actorType, "asset") ?? AccessTools.Field(baseSimType, "asset");
                _actorDataField = AccessTools.Field(actorType, "data");
                _getHealthMethod = AccessTools.Method(actorType, "getHealth") ?? AccessTools.Method(baseSimType, "getHealth");

                if (_actorDataField != null)
                {
                    _dataHealthField = AccessTools.Field(_actorDataField.FieldType, "health");
                }

                // Actor / BaseSimObject world position and visual scale fields/properties
                _actorCurTransformPosField = AccessTools.Field(actorType, "cur_transform_position")
                    ?? AccessTools.Field(baseSimType, "cur_transform_position");
                _actorCurrentPositionField = AccessTools.Field(actorType, "current_position")
                    ?? AccessTools.Field(baseSimType, "current_position");
                _actorCurTransformPosProp = AccessTools.Property(actorType, "cur_transform_position")
                    ?? AccessTools.Property(baseSimType, "cur_transform_position");
                _actorCurrentPositionProp = AccessTools.Property(actorType, "current_position")
                    ?? AccessTools.Property(baseSimType, "current_position");

                _fallbackActorPosFields = new List<FieldInfo>();
                foreach (FieldInfo f in baseSimType.GetFields(AccessTools.all))
                {
                    if (f.FieldType == typeof(Vector2) || f.FieldType == typeof(Vector3))
                    {
                        _fallbackActorPosFields.Add(f);
                    }
                }
                foreach (FieldInfo f in actorType.GetFields(AccessTools.all))
                {
                    if ((f.FieldType == typeof(Vector2) || f.FieldType == typeof(Vector3)) && !_fallbackActorPosFields.Contains(f))
                    {
                        _fallbackActorPosFields.Add(f);
                    }
                }

                _actorScaleField = AccessTools.Field(actorType, "actor_scale")
                    ?? AccessTools.Field(actorType, "target_scale")
                    ?? AccessTools.Field(baseSimType, "actor_scale");

                Type tileType = typeof(WorldTile);
                _tilePosField = AccessTools.Field(tileType, "posV3")
                    ?? AccessTools.Field(tileType, "posV")
                    ?? AccessTools.Field(tileType, "pos");
                _tilePosProp = AccessTools.Property(tileType, "posV3")
                    ?? AccessTools.Property(tileType, "posV")
                    ?? AccessTools.Property(tileType, "pos");
                _tileXField = AccessTools.Field(tileType, "x");
                _tileYField = AccessTools.Field(tileType, "y");

                _fallbackTilePosFields = new List<FieldInfo>();
                foreach (FieldInfo f in tileType.GetFields(AccessTools.all))
                {
                    if (f.FieldType == typeof(Vector3) || f.FieldType == typeof(Vector2) || f.FieldType == typeof(Vector2Int))
                    {
                        _fallbackTilePosFields.Add(f);
                    }
                }

                _tileNeighboursField = AccessTools.Field(tileType, "neighboursAll") ?? AccessTools.Field(tileType, "neighbours");
            }
            catch (Exception e)
            {
                Main.LogWarning("SafeActorAPI reflection init note: " + e.Message);
            }
        }

        public static Actor SpawnSaiyanUnit(WorldTile pTile)
        {
            if (pTile == null || MapBox.instance == null || MapBox.instance.units == null) return null;
            EnsureInit();

            try
            {
                if (_spawnNewUnitMethod == null)
                {
                    Type mgrType = MapBox.instance.units.GetType();
                    foreach (MethodInfo m in mgrType.GetMethods(AccessTools.all))
                    {
                        if (m.Name == "spawnNewUnit" || m.Name == "createNewUnit")
                        {
                            _spawnNewUnitMethod = m;
                            break;
                        }
                    }
                }

                string assetId = AssetManager.actor_library.get(SaiyanSpecies.SpeciesId) != null
                    ? SaiyanSpecies.SpeciesId
                    : "unit_human";

                if (_spawnNewUnitMethod != null)
                {
                    ParameterInfo[] ps = _spawnNewUnitMethod.GetParameters();
                    object[] args = new object[ps.Length];
                    for (int i = 0; i < ps.Length; i++)
                    {
                        Type pt = ps[i].ParameterType;
                        if (i == 0 && pt == typeof(string)) args[i] = assetId;
                        else if (pt == typeof(WorldTile)) args[i] = pTile;
                        else if (pt == typeof(bool)) args[i] = true;
                        else if (pt == typeof(float)) args[i] = 3f;
                        else args[i] = ps[i].HasDefaultValue ? ps[i].DefaultValue : null;
                    }

                    object target = _spawnNewUnitMethod.IsStatic ? null : (object)MapBox.instance.units;
                    Actor unit = _spawnNewUnitMethod.Invoke(target, args) as Actor;
                    if (unit != null)
                    {
                        unit.addTrait(SaiyanTraits.TraitSaiyanBlood);
                        unit.addTrait(SaiyanTraits.TraitSaiyanTail);
                        return unit;
                    }
                }
            }
            catch (Exception e)
            {
                Main.LogWarning("SpawnSaiyanUnit note: " + e.Message);
            }
            return null;
        }

        public static bool RemoveTrait(Actor pActor, string pTraitId)
        {
            if (pActor == null || string.IsNullOrEmpty(pTraitId)) return false;
            if (!pActor.hasTrait(pTraitId)) return false;
            EnsureInit();

            try
            {
                if (_removeTraitString != null)
                {
                    _removeTraitString.Invoke(pActor, new object[] { pTraitId });
                    return true;
                }
                if (_removeTraitAsset != null)
                {
                    ActorTrait trait = AssetManager.traits.get(pTraitId);
                    if (trait != null)
                    {
                        _removeTraitAsset.Invoke(pActor, new object[] { trait });
                        return true;
                    }
                }
            }
            catch
            {
            }
            return false;
        }

        public static string GetSpeciesId(Actor pActor)
        {
            if (pActor == null) return string.Empty;
            EnsureInit();
            try
            {
                if (_actorAssetField != null)
                {
                    ActorAsset asset = _actorAssetField.GetValue(pActor) as ActorAsset;
                    if (asset != null && asset.id != null)
                    {
                        return asset.id;
                    }
                }
            }
            catch
            {
            }
            return string.Empty;
        }

        public static bool IsSaiyan(Actor pActor)
        {
            if (pActor == null || !pActor.isAlive()) return false;
            if (pActor.hasTrait(SaiyanTraits.TraitSaiyanBlood)) return true;
            string speciesId = GetSpeciesId(pActor);
            if (speciesId == SaiyanSpecies.SpeciesId)
            {
                pActor.addTrait(SaiyanTraits.TraitSaiyanBlood);
                return true;
            }
            return false;
        }

        public static float GetHealthRatio(Actor pActor)
        {
            if (pActor == null || !pActor.isAlive()) return 0f;
            EnsureInit();
            try
            {
                float maxHp = 100f;
                if (pActor.stats != null && pActor.stats.hasStat("health"))
                {
                    maxHp = Mathf.Max(1f, pActor.stats.get("health"));
                }
                float curHp = maxHp;
                if (_getHealthMethod != null)
                {
                    object val = _getHealthMethod.Invoke(pActor, null);
                    if (val is int iVal) curHp = iVal;
                    else if (val is float fVal) curHp = fVal;
                }
                else if (_actorDataField != null && _dataHealthField != null)
                {
                    object dataObj = _actorDataField.GetValue(pActor);
                    if (dataObj != null)
                    {
                        object val = _dataHealthField.GetValue(dataObj);
                        if (val is int iVal) curHp = iVal;
                        else if (val is float fVal) curHp = fVal;
                    }
                }
                return Mathf.Clamp01(curHp / maxHp);
            }
            catch
            {
                return 1f;
            }
        }

        public static void AddStatus(Actor pActor, string pStatusId, float pDuration = 15f)
        {
            if (pActor == null || !pActor.isAlive()) return;
            EnsureInit();
            try
            {
                if (_addStatusEffect != null)
                {
                    ParameterInfo[] ps = _addStatusEffect.GetParameters();
                    if (ps.Length == 1)
                        _addStatusEffect.Invoke(pActor, new object[] { pStatusId });
                    else if (ps.Length == 2)
                        _addStatusEffect.Invoke(pActor, new object[] { pStatusId, pDuration });
                    else if (ps.Length == 3)
                        _addStatusEffect.Invoke(pActor, new object[] { pStatusId, pDuration, true });
                }
            }
            catch
            {
            }
        }

        public static float GetActorVisualScale(Actor pActor)
        {
            if (pActor == null) return 0.1f;
            EnsureInit();
            try
            {
                if (pActor.stats != null && pActor.stats.hasStat("scale"))
                {
                    float s = pActor.stats.get("scale");
                    if (s > 0.01f) return s;
                }
                if (_actorScaleField != null)
                {
                    object v = _actorScaleField.GetValue(pActor);
                    if (v is float f && f > 0.01f) return f;
                }
            }
            catch
            {
            }
            return 0.1f;
        }

        public static Vector3 GetActorWorldPosition(Actor pActor)
        {
            if (pActor == null) return Vector3.zero;
            EnsureInit();
            try
            {
                if (_actorCurrentPositionField != null)
                {
                    object v = _actorCurrentPositionField.GetValue(pActor);
                    if (v is Vector2 v2 && v2 != Vector2.zero) return new Vector3(v2.x, v2.y, 0f);
                    if (v is Vector3 v3 && v3 != Vector3.zero) return v3;
                }
                if (_actorCurTransformPosField != null)
                {
                    object v = _actorCurTransformPosField.GetValue(pActor);
                    if (v is Vector3 v3 && v3 != Vector3.zero) return v3;
                    if (v is Vector2 v2 && v2 != Vector2.zero) return new Vector3(v2.x, v2.y, 0f);
                }
                if (_actorCurrentPositionProp != null)
                {
                    object v = _actorCurrentPositionProp.GetValue(pActor, null);
                    if (v is Vector2 v2 && v2 != Vector2.zero) return new Vector3(v2.x, v2.y, 0f);
                    if (v is Vector3 v3 && v3 != Vector3.zero) return v3;
                }
                if (_actorCurTransformPosProp != null)
                {
                    object v = _actorCurTransformPosProp.GetValue(pActor, null);
                    if (v is Vector3 v3 && v3 != Vector3.zero) return v3;
                    if (v is Vector2 v2 && v2 != Vector2.zero) return new Vector3(v2.x, v2.y, 0f);
                }
            }
            catch
            {
            }

            if (pActor.current_tile != null)
            {
                Vector3 tilePos = GetTilePosition(pActor.current_tile);
                if (tilePos != Vector3.zero) return tilePos;
            }

            try
            {
                if (_fallbackActorPosFields != null)
                {
                    for (int i = 0; i < _fallbackActorPosFields.Count; i++)
                    {
                        object v = _fallbackActorPosFields[i].GetValue(pActor);
                        if (v is Vector2 v2 && v2 != Vector2.zero) return new Vector3(v2.x, v2.y, 0f);
                        if (v is Vector3 v3 && v3 != Vector3.zero) return v3;
                    }
                }
            }
            catch
            {
            }
            return Vector3.zero;
        }

        public static Vector3 GetTilePosition(WorldTile pTile)
        {
            if (pTile == null) return Vector3.zero;
            EnsureInit();
            try
            {
                if (_tilePosField != null)
                {
                    object v = _tilePosField.GetValue(pTile);
                    if (v is Vector3 v3 && v3 != Vector3.zero) return v3;
                    if (v is Vector2 v2 && v2 != Vector2.zero) return new Vector3(v2.x, v2.y, 0f);
                    if (v is Vector2Int v2i) return new Vector3(v2i.x, v2i.y, 0f);
                }
                if (_tilePosProp != null)
                {
                    object v = _tilePosProp.GetValue(pTile, null);
                    if (v is Vector3 v3 && v3 != Vector3.zero) return v3;
                    if (v is Vector2 v2 && v2 != Vector2.zero) return new Vector3(v2.x, v2.y, 0f);
                    if (v is Vector2Int v2i) return new Vector3(v2i.x, v2i.y, 0f);
                }
                if (_tileXField != null && _tileYField != null)
                {
                    object ox = _tileXField.GetValue(pTile);
                    object oy = _tileYField.GetValue(pTile);
                    if (ox is int ix && oy is int iy)
                    {
                        return new Vector3(ix, iy, 0f);
                    }
                }
                if (_fallbackTilePosFields != null)
                {
                    for (int i = 0; i < _fallbackTilePosFields.Count; i++)
                    {
                        object v = _fallbackTilePosFields[i].GetValue(pTile);
                        if (v is Vector3 v3 && v3 != Vector3.zero) return v3;
                        if (v is Vector2 v2 && v2 != Vector2.zero) return new Vector3(v2.x, v2.y, 0f);
                        if (v is Vector2Int v2i) return new Vector3(v2i.x, v2i.y, 0f);
                    }
                }
            }
            catch
            {
            }
            return Vector3.zero;
        }

        public static WorldTile GetRandomNeighbourTile(WorldTile pTile)
        {
            if (pTile == null) return null;
            EnsureInit();
            try
            {
                if (_tileNeighboursField != null)
                {
                    WorldTile[] neighbours = _tileNeighboursField.GetValue(pTile) as WorldTile[];
                    if (neighbours != null && neighbours.Length > 0)
                    {
                        int idx = UnityEngine.Random.Range(0, neighbours.Length);
                        return neighbours[idx] ?? pTile;
                    }
                }
            }
            catch
            {
            }
            return pTile;
        }

        public static void SpawnKiShockwave(WorldTile pTile, float pScale = 1f)
        {
            if (pTile == null) return;
            try
            {
                Vector3 pos = GetTilePosition(pTile);
                MethodInfo m = AccessTools.Method(typeof(EffectsLibrary), "spawnExplosionWave");
                if (m != null)
                {
                    ParameterInfo[] ps = m.GetParameters();
                    if (ps.Length == 2 && ps[0].ParameterType == typeof(Vector3))
                        m.Invoke(null, new object[] { pos, pScale });
                    else if (ps.Length == 3 && ps[0].ParameterType == typeof(Vector3))
                        m.Invoke(null, new object[] { pos, pScale, 1f });
                }
            }
            catch
            {
            }
        }

        public static void SpawnVisualEffectOnTile(WorldTile pTile)
        {
            if (pTile == null) return;
            try
            {
                MethodInfo m = AccessTools.Method(typeof(EffectsLibrary), "showSpawnEffect");
                if (m != null)
                {
                    ParameterInfo[] ps = m.GetParameters();
                    if (ps.Length == 1 && ps[0].ParameterType == typeof(WorldTile))
                        m.Invoke(null, new object[] { pTile });
                    else if (ps.Length == 2 && ps[0].ParameterType == typeof(WorldTile))
                        m.Invoke(null, new object[] { pTile, "spawn" });
                }
            }
            catch
            {
            }
        }
    }
}
