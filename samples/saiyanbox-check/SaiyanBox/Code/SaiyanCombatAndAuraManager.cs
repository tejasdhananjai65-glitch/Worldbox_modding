using System;
using System.Collections.Generic;
using UnityEngine;

namespace SaiyanBox
{
    /// <summary>
    /// Runs on the main Unity thread from Main.Update():
    /// 1. Enforces Saiyan-only transformation rules on all units.
    /// 2. Overlays transformed Super Saiyan Hair (Layer 2) and Dragon Ball Ki Auras (Layer 1)
    ///    in world space above the natively-rendered animated Saiyan body.
    /// 3. Triggers SSG/MUI/LSSJ Regeneration and Ranged Ki Blasts / Shockwaves.
    /// </summary>
    public static class SaiyanCombatAndAuraManager
    {
        private class SaiyanVisualHolder
        {
            public GameObject RootObj;
            public SpriteRenderer AuraRenderer;
            public SpriteRenderer ModelRenderer;
            public string CurrentFormKey;
            public Vector3 LastPos;
            public bool FlipX;
        }

        private static readonly Dictionary<Actor, SaiyanVisualHolder> _activeVisuals = new Dictionary<Actor, SaiyanVisualHolder>();
        private static readonly Dictionary<string, Sprite[]> _auraFramesCache = new Dictionary<string, Sprite[]>();
        private static readonly Dictionary<string, Sprite> _hairCache = new Dictionary<string, Sprite>();
        private static readonly List<Actor> _cleanupBuffer = new List<Actor>();

        private static float _combatTickTimer;
        private static float _auraAnimTimer;
        private static int _currentAuraFrame;
        private static int _resolvedSortingLayerId;
        private static bool _sortingLayerResolved;

        public static void Tick(float pDeltaTime)
        {
            if (MapBox.instance == null || MapBox.instance.units == null) return;

            _auraAnimTimer += pDeltaTime;
            if (_auraAnimTimer >= 0.10f)
            {
                _auraAnimTimer = 0f;
                _currentAuraFrame = (_currentAuraFrame + 1) % 3;
            }

            _combatTickTimer += pDeltaTime;
            bool doCombatTick = false;
            if (_combatTickTimer >= 1.25f)
            {
                _combatTickTimer = 0f;
                doCombatTick = true;
            }

            float pulse = 1.0f + 0.09f * Mathf.Sin(Time.time * 9.0f);

            foreach (Actor actor in MapBox.instance.units)
            {
                if (actor == null || !actor.isAlive()) continue;

                if (doCombatTick)
                {
                    SaiyanTraits.EnforceSaiyanExclusivity(actor);
                }

                bool isSaiyan = SafeActorAPI.IsSaiyan(actor);
                if (!isSaiyan)
                {
                    if (_activeVisuals.ContainsKey(actor))
                    {
                        RemoveVisualsForActor(actor);
                    }
                    continue;
                }

                string activeForm = SaiyanTraits.GetActiveTransformation(actor);
                if (activeForm != null && doCombatTick)
                {
                    ProcessTransformedSaiyanCombatEffects(actor, activeForm);
                }

                if (SaiyanConfig.ShowAuras)
                {
                    string formKey = activeForm ?? "base";
                    UpdateSaiyanVisuals(actor, formKey, activeForm != null, pulse);
                }
                else
                {
                    RemoveVisualsForActor(actor);
                }
            }

            if (doCombatTick)
            {
                CleanupDeadActorVisuals();
            }
        }

        private static void ProcessTransformedSaiyanCombatEffects(Actor pSaiyan, string pForm)
        {
            if (pForm == SaiyanTraits.TraitSSG || pForm == SaiyanTraits.TraitMUI)
            {
                pSaiyan.restoreHealth(pForm == SaiyanTraits.TraitMUI ? 450 : 220);
            }
            else if (pForm == SaiyanTraits.TraitLSSJ)
            {
                pSaiyan.restoreHealth(180);
            }

            if (!SaiyanConfig.EnableKiBlasts || pSaiyan.current_tile == null) return;

            if (pForm == SaiyanTraits.TraitSSJ2 || pForm == SaiyanTraits.TraitSSJ3 ||
                pForm == SaiyanTraits.TraitSSB || pForm == SaiyanTraits.TraitLSSJ ||
                pForm == SaiyanTraits.TraitMUI || pForm == SaiyanTraits.TraitOozaru)
            {
                if (UnityEngine.Random.value < 0.14f)
                {
                    float blastScale = (pForm == SaiyanTraits.TraitMUI || pForm == SaiyanTraits.TraitOozaru) ? 1.1f : 0.65f;
                    SafeActorAPI.SpawnKiShockwave(pSaiyan.current_tile, blastScale);
                }
            }
        }

        private static void UpdateSaiyanVisuals(Actor pActor, string pFormKey, bool pHasAura, float pPulse)
        {
            Vector3 worldPos = SafeActorAPI.GetActorWorldPosition(pActor);
            if (worldPos == Vector3.zero && pActor.current_tile == null) return;

            SaiyanVisualHolder holder;
            if (!_activeVisuals.TryGetValue(pActor, out holder) || holder == null || holder.RootObj == null)
            {
                holder = CreateVisualHolder(pFormKey);
                holder.LastPos = worldPos;
                _activeVisuals[pActor] = holder;
            }

            holder.CurrentFormKey = pFormKey;

            // Determine facing direction from horizontal movement
            float dx = worldPos.x - holder.LastPos.x;
            if (Mathf.Abs(dx) > 0.01f)
            {
                holder.FlipX = dx < 0f;
            }
            holder.LastPos = worldPos;

            // Follow unit position
            float rawScale = SafeActorAPI.GetActorVisualScale(pActor);
            float relativeScale = Mathf.Clamp(rawScale / 0.1f, 0.5f, 5.0f);
            holder.RootObj.transform.position = new Vector3(worldPos.x, worldPos.y, -0.2f);
            holder.RootObj.transform.localScale = new Vector3(relativeScale, relativeScale, 1f);

            // 1. Transformed Super Saiyan Hair Overlay (sits directly on top of the native unit body)
            if (pHasAura && pFormKey != "base")
            {
                Sprite hairSprite = GetHairSprite(pFormKey);
                if (hairSprite != null)
                {
                    holder.ModelRenderer.enabled = true;
                    holder.ModelRenderer.sprite = hairSprite;
                    holder.ModelRenderer.flipX = holder.FlipX;

                    float boundsH = Mathf.Max(0.001f, hairSprite.bounds.size.y);
                    float hairScale = 1.0f / boundsH;
                    holder.ModelRenderer.transform.localScale = new Vector3(hairScale, hairScale, 1f);

                    float offsetX = -hairSprite.bounds.center.x * hairScale;
                    float offsetY = -hairSprite.bounds.center.y * hairScale;
                    holder.ModelRenderer.transform.localPosition = new Vector3(offsetX, offsetY, -0.01f);
                }
                else
                {
                    holder.ModelRenderer.enabled = false;
                }
            }
            else
            {
                holder.ModelRenderer.enabled = false;
            }

            // 2. Transformed Dragon Ball Pulsing Ki Aura (behind unit)
            if (pHasAura && pFormKey != "base")
            {
                Sprite[] auraFrames = GetAuraFrames(pFormKey);
                Sprite auraSprite = (auraFrames != null && auraFrames.Length > 0)
                    ? auraFrames[_currentAuraFrame % auraFrames.Length]
                    : null;

                if (auraSprite != null)
                {
                    holder.AuraRenderer.enabled = true;
                    holder.AuraRenderer.sprite = auraSprite;

                    float auraBoundsH = Mathf.Max(0.001f, auraSprite.bounds.size.y);
                    float auraScale = (2.2f / auraBoundsH) * pPulse;
                    holder.AuraRenderer.transform.localScale = new Vector3(auraScale, auraScale, 1f);

                    float auraOffsetX = -auraSprite.bounds.center.x * auraScale;
                    float auraOffsetY = -auraSprite.bounds.center.y * auraScale;
                    holder.AuraRenderer.transform.localPosition = new Vector3(auraOffsetX, auraOffsetY, 0.01f);
                }
                else
                {
                    holder.AuraRenderer.enabled = false;
                }
            }
            else
            {
                holder.AuraRenderer.enabled = false;
            }
        }

        private static int GetForegroundSortingLayerId()
        {
            if (_sortingLayerResolved) return _resolvedSortingLayerId;
            _sortingLayerResolved = true;
            _resolvedSortingLayerId = 0;

            try
            {
                SortingLayer[] layers = SortingLayer.layers;
                if (layers != null && layers.Length > 0)
                {
                    for (int i = 0; i < layers.Length; i++)
                    {
                        string name = layers[i].name ?? "";
                        if (name.IndexOf("EffectsTop", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            name.IndexOf("Objects", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            name.IndexOf("Units", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            _resolvedSortingLayerId = layers[i].id;
                        }
                    }

                    if (_resolvedSortingLayerId == 0 && layers.Length > 1)
                    {
                        _resolvedSortingLayerId = layers[layers.Length - 1].id;
                    }
                }
            }
            catch
            {
            }
            return _resolvedSortingLayerId;
        }

        private static SaiyanVisualHolder CreateVisualHolder(string pFormKey)
        {
            int sortingLayerId = GetForegroundSortingLayerId();

            GameObject root = new GameObject("SaiyanBox_UnitVisuals");

            // Layer 1: Back Pulsing Dragon Ball Ki Aura
            GameObject auraObj = new GameObject("KiAuraLayer");
            auraObj.transform.SetParent(root.transform, false);
            SpriteRenderer auraSr = auraObj.AddComponent<SpriteRenderer>();
            auraSr.sortingLayerID = sortingLayerId;
            auraSr.sortingOrder = 500;

            // Layer 2: Transformed Saiyan Hair Overlay
            GameObject modelObj = new GameObject("HairOverlayLayer");
            modelObj.transform.SetParent(root.transform, false);
            SpriteRenderer modelSr = modelObj.AddComponent<SpriteRenderer>();
            modelSr.sortingLayerID = sortingLayerId;
            modelSr.sortingOrder = 510;

            return new SaiyanVisualHolder
            {
                RootObj = root,
                AuraRenderer = auraSr,
                ModelRenderer = modelSr,
                CurrentFormKey = pFormKey
            };
        }

        private static Sprite LoadCrispSprite(string pPrimaryPath, string pFallbackPath)
        {
            Sprite sp = SpriteTextureLoader.getSprite(pPrimaryPath);
            if (sp == null && !string.IsNullOrEmpty(pFallbackPath))
            {
                sp = SpriteTextureLoader.getSprite(pFallbackPath);
            }
            if (sp != null && sp.texture != null)
            {
                sp.texture.filterMode = FilterMode.Point;
            }
            return sp;
        }

        private static Sprite[] GetAuraFrames(string pFormKey)
        {
            Sprite[] frames;
            if (_auraFramesCache.TryGetValue(pFormKey, out frames))
            {
                return frames;
            }

            frames = new Sprite[3];
            for (int i = 0; i < 3; i++)
            {
                string shortName = "aura_" + pFormKey + "_" + i;
                frames[i] = LoadCrispSprite("effects/auras/" + shortName, "ui/icons/" + shortName);
            }
            _auraFramesCache[pFormKey] = frames;
            return frames;
        }

        private static Sprite GetHairSprite(string pFormKey)
        {
            if (string.IsNullOrEmpty(pFormKey)) return null;
            Sprite sp;
            if (_hairCache.TryGetValue(pFormKey, out sp))
            {
                return sp;
            }
            string path = "effects/hair/hair_" + pFormKey;
            sp = LoadCrispSprite(path, "ui/icons/" + path);
            _hairCache[pFormKey] = sp;
            return sp;
        }

        private static void RemoveVisualsForActor(Actor pActor)
        {
            SaiyanVisualHolder holder;
            if (_activeVisuals.TryGetValue(pActor, out holder))
            {
                if (holder != null && holder.RootObj != null)
                {
                    UnityEngine.Object.Destroy(holder.RootObj);
                }
                _activeVisuals.Remove(pActor);
            }
        }

        private static void CleanupDeadActorVisuals()
        {
            _cleanupBuffer.Clear();
            foreach (KeyValuePair<Actor, SaiyanVisualHolder> kvp in _activeVisuals)
            {
                if (kvp.Key == null || !kvp.Key.isAlive())
                {
                    if (kvp.Value != null && kvp.Value.RootObj != null)
                    {
                        UnityEngine.Object.Destroy(kvp.Value.RootObj);
                    }
                    _cleanupBuffer.Add(kvp.Key);
                }
            }
            for (int i = 0; i < _cleanupBuffer.Count; i++)
            {
                _activeVisuals.Remove(_cleanupBuffer[i]);
            }
        }
    }
}
