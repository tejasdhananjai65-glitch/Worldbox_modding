using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace Sakuga
{
    /// <summary>Small helpers to build UI out of the game's own window parts (their frames, rows and tabs).</summary>
    internal static class UiKit
    {
        public static Transform Find(Transform root, string path)
        {
            return root == null ? null : root.Find(path);
        }

        public static Transform Clone(Transform src, Transform parent, string name)
        {
            GameObject go = UnityEngine.Object.Instantiate(src.gameObject, parent);
            go.name = name;
            go.transform.SetAsLastSibling();
            return go.transform;
        }

        public static void SetKey(Transform t, string key)
        {
            if (t == null)
            {
                return;
            }
            LocalizedText lt = t.GetComponent<LocalizedText>();
            if (lt != null)
            {
                lt.key = key;
                lt.setKeyAndUpdate(key);
                return;
            }
            Text tx = t.GetComponent<Text>();
            if (tx != null)
            {
                tx.text = LocalizedTextManager.getText(key);
            }
        }

        public static void SetIcon(Transform t, string path)
        {
            Image im = t != null ? t.GetComponent<Image>() : null;
            Sprite s = SpriteTextureLoader.getSprite(path);
            if (im != null && s != null)
            {
                im.sprite = s;
            }
        }

        /// <summary>A copy of a stats-row section (background, layout) driven by a rows component of ours.</summary>
        public static Transform Rows<T>(Transform src, Transform parent, string name) where T : StatsRowsContainer
        {
            Transform t = Clone(src, parent, name);
            for (int i = t.childCount - 1; i >= 0; i--)
            {
                UnityEngine.Object.DestroyImmediate(t.GetChild(i).gameObject);
            }
            foreach (StatsRowsContainer c in t.GetComponents<StatsRowsContainer>())
            {
                UnityEngine.Object.DestroyImmediate(c);
            }
            foreach (WindowMetaElementBase c in t.GetComponents<WindowMetaElementBase>())
            {
                UnityEngine.Object.DestroyImmediate(c);
            }
            t.gameObject.AddComponent<T>();
            return t;
        }

        /// <summary>A section title in the style of a window's own titles (a copy of 'src', a text).</summary>
        public static Transform Header(Transform src, Transform parent, string name, string key)
        {
            GameObject holder = new GameObject(name, typeof(RectTransform), typeof(LayoutElement));
            holder.transform.SetParent(parent, false);
            holder.transform.SetAsLastSibling();
            RectTransform hr = holder.GetComponent<RectTransform>();
            hr.sizeDelta = new Vector2(210f, 14f);
            LayoutElement le = holder.GetComponent<LayoutElement>();
            le.minHeight = 14f;
            le.preferredHeight = 14f;
            Transform text = UnityEngine.Object.Instantiate(src.gameObject, holder.transform).transform;
            text.name = "Title";
            RectTransform tr = text.GetComponent<RectTransform>();
            tr.anchorMin = new Vector2(0f, 0f);
            tr.anchorMax = new Vector2(1f, 1f);
            tr.offsetMin = Vector2.zero;
            tr.offsetMax = Vector2.zero;
            tr.anchoredPosition = Vector2.zero;
            SetKey(text, key);
            return holder.transform;
        }

        /// <summary>An icon path for the stats rows (relative to ui/Icons/) if the game has it, else the fallback.</summary>
        public static string IconOr(string rel, string fallback)
        {
            return SpriteTextureLoader.getSprite("ui/Icons/" + rel) != null ? rel : fallback;
        }

        /// <summary>The first child (depth first) whose name starts with 'prefix', or null.</summary>
        public static Transform FindPrefix(Transform root, string prefix)
        {
            if (root == null)
            {
                return null;
            }
            for (int i = 0; i < root.childCount; i++)
            {
                Transform c = root.GetChild(i);
                if (c.name.StartsWith(prefix, StringComparison.Ordinal))
                {
                    return c;
                }
            }
            for (int i = 0; i < root.childCount; i++)
            {
                Transform f = FindPrefix(root.GetChild(i), prefix);
                if (f != null)
                {
                    return f;
                }
            }
            return null;
        }

        /// <summary>Opens a window now, or as soon as the window animation playing allows.</summary>
        public static void Show(string id)
        {
            if (ScrollWindow.isAnimationActive() && SakugaMod.Instance != null)
            {
                SakugaMod.Instance.StartCoroutine(ShowWhenFree(id));
            }
            else
            {
                ScrollWindow.showWindow(id);
            }
        }

        private static IEnumerator ShowWhenFree(string id)
        {
            for (int i = 0; i < 120 && ScrollWindow.isAnimationActive(); i++)
            {
                yield return null;
            }
            ScrollWindow.showWindow(id);
        }

        [SakugaInit]
        private static void Init()
        {
            Dev.Commands["showtab"] = args => ShowTab(Dev.Arg(args, 1, "unit"), Dev.Arg(args, 2, CombatTab.TabName));
            // dev: "settingswin [0..1]" opens our settings window, scrolled that far down (0: the top)
            Dev.Commands["settingswin"] = args =>
            {
                Settings.OpenWindow();
                _scrollTo = Mathf.Clamp01(Dev.ArgF(args, 1, 0f));
                _scrollIn = 0.35f;
                Dev.Log("settingswin");
            };
            Hooks.FrameTick += dt =>
            {
                if (_scrollIn <= 0f)
                {
                    return;
                }
                _scrollIn -= Time.unscaledDeltaTime;
                if (_scrollIn > 0f)
                {
                    return;
                }
                NeoModLoader.ui.ModConfigureWindow w = UnityEngine.Object.FindObjectOfType<NeoModLoader.ui.ModConfigureWindow>();
                UnityEngine.UI.ScrollRect sr = w != null ? w.GetComponentInChildren<UnityEngine.UI.ScrollRect>() : null;
                if (sr != null)
                {
                    sr.verticalNormalizedPosition = 1f - _scrollTo;
                }
                Dev.Log("settingswin scrolled " + (sr != null));
            };
            // dev: "settingstexts word" logs the settings window's texts that contain 'word' (size, fit, overflow, box)
            Dev.Commands["settingstexts"] = args =>
            {
                string word = Dev.Arg(args, 1, "");
                NeoModLoader.ui.ModConfigureWindow w = UnityEngine.Object.FindObjectOfType<NeoModLoader.ui.ModConfigureWindow>();
                if (w == null)
                {
                    Dev.Log("settingstexts: no window");
                    return;
                }
                foreach (UnityEngine.UI.Text t in w.GetComponentsInChildren<UnityEngine.UI.Text>(true))
                {
                    if (word.Length > 0 && t.text.IndexOf(word, System.StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        continue;
                    }
                    RectTransform r = t.rectTransform;
                    Dev.Log("text '" + t.text + "' size " + t.fontSize + " fit " + t.resizeTextForBestFit + " " + t.resizeTextMinSize + "-" + t.resizeTextMaxSize
                        + " h " + t.horizontalOverflow + " v " + t.verticalOverflow + " rect " + r.rect.size + " path " + t.transform.parent.name + "/" + t.name
                        + " fitter " + (t.GetComponent<UnityEngine.UI.ContentSizeFitter>() != null) + " layout " + (t.GetComponent<UnityEngine.UI.LayoutElement>() != null));
                }
            };
            // dev: "clicktrait id" clicks that trait's button in the open trait editor, as the player would
            Dev.Commands["clicktrait"] = args =>
            {
                string id = Dev.Arg(args, 1, "");
                foreach (ActorTraitsEditor ed in Resources.FindObjectsOfTypeAll<ActorTraitsEditor>())
                {
                    if (ed == null || !ed.isActiveAndEnabled)
                    {
                        continue;
                    }
                    foreach (ActorTraitEditorButton b in ed.GetComponentsInChildren<ActorTraitEditorButton>(true))
                    {
                        ActorTrait t = b != null && b.augmentation_button != null ? b.augmentation_button.getElementAsset() : null;
                        if (t == null || t.id != id)
                        {
                            continue;
                        }
                        System.Reflection.MethodInfo click = typeof(AugmentationsEditor<ActorTrait, ActorTraitButton, ActorTraitEditorButton, ActorTraitGroupAsset, ActorTraitGroupElement, ITraitWindow<ActorTrait, ActorTraitButton>, ITraitsEditor<ActorTrait>>)
                            .GetMethod("editorButtonClick", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
                        click?.Invoke(ed, new object[] { b });
                        Actor u = SelectedUnit.unit;
                        System.Collections.Generic.List<string> schools = new System.Collections.Generic.List<string>();
                        if (u != null)
                        {
                            foreach (School sc in Schools.Of(u))
                            {
                                schools.Add(Schools.Id(sc));
                            }
                        }
                        Item w = u != null && u.equipment != null && !u.equipment.getSlot(EquipmentType.Weapon).isEmpty() ? u.equipment.getSlot(EquipmentType.Weapon).getItem() : null;
                        Dev.Log("clicktrait " + id + " (" + (click != null) + "): " + (u != null ? u.getName() : "no unit") + " walks " + string.Join(", ", schools)
                            + ", holds " + (w != null ? w.getAsset().id : "nothing") + ", selected " + (b.selected_icon != null && b.selected_icon.gameObject.activeSelf));
                        return;
                    }
                }
                Dev.Log("clicktrait: no open editor button for " + id);
            };
            // dev: "lang ru" switches the game's language (saved in the player's settings, like the menu does)
            Dev.Commands["lang"] = args =>
            {
                string was = LocalizedTextManager.instance.language;
                LocalizedTextManager.instance.setLanguage(Dev.Arg(args, 1, "en"));
                Dev.Log("lang " + was + " -> " + LocalizedTextManager.instance.language + ", font " + (LocalizedTextManager.current_font != null ? LocalizedTextManager.current_font.name : "none"));
            };
            // dev: "titlekey sakuga_title_x" shows that text's title card over the performer
            Dev.Commands["titlekey"] = args =>
            {
                Actor p = Dev.Performer;
                string text = Locale.Get(Dev.Arg(args, 1, "sakuga_title_meteor_slam"));
                Cinema.Title(text, Tiers.Color(Tier.God), Dev.ArgF(args, 2, 4f), p != null ? p.current_position : (Vector2)World.world.camera.transform.position, CineKit.TitleSize(text, 1f));
                Sprite s = PixelFont.Render(text, false);
                Dev.Log("titlekey: " + text + " (" + (s != null ? s.rect.width + "x" + s.rect.height + ", scale " + PixelFont.Scale(s) : "no sprite") + ")");
            };
            // dev: "uitree window [depth]" logs a game window's transform tree (names, active, components)
            Dev.Commands["uitree"] = args =>
            {
                string id = Dev.Arg(args, 1, "unit");
                int depth = (int)Dev.ArgF(args, 2, 6f);
                if (!ScrollWindow._all_windows.TryGetValue(id, out ScrollWindow w) || w == null)
                {
                    ScrollWindow.showWindow(id);
                    ScrollWindow._all_windows.TryGetValue(id, out w);
                }
                if (w == null)
                {
                    Dev.Log("uitree: no window " + id);
                    return;
                }
                StringBuilder sb = new StringBuilder();
                Dump(w.transform, 0, depth, sb);
                Dev.Log("uitree " + id + ":\n" + sb);
            };
        }

        private static float _scrollIn, _scrollTo;

        /// <summary>Dev "showtab window tab": switches an open window to one of its tabs (by the tab button's name).</summary>
        private static void ShowTab(string window, string tab)
        {
            if (!ScrollWindow._all_windows.TryGetValue(window, out ScrollWindow w) || w == null)
            {
                Dev.Log("showtab: no window " + window);
                return;
            }
            foreach (WindowMetaTab t in w.GetComponentsInChildren<WindowMetaTab>(true))
            {
                if (t.name == tab)
                {
                    WindowMetaTabButtonsContainer c = t.GetComponentInParent<WindowMetaTabButtonsContainer>();
                    if (c != null)
                    {
                        c.showTab(t);
                        Dev.Log("showtab: " + window + " on " + tab);
                        return;
                    }
                }
            }
            Dev.Log("showtab: no tab " + tab + " in " + window);
        }

        private static void Dump(Transform t, int level, int depth, StringBuilder sb)
        {
            sb.Append(' ', level * 2).Append(t.name).Append(t.gameObject.activeSelf ? "" : " (off)");
            foreach (Component c in t.GetComponents<Component>())
            {
                if (c != null && !(c is Transform))
                {
                    sb.Append(" [").Append(c.GetType().Name).Append(']');
                }
            }
            sb.Append('\n');
            if (level >= depth)
            {
                return;
            }
            for (int i = 0; i < t.childCount; i++)
            {
                Dump(t.GetChild(i), level + 1, depth, sb);
            }
        }
    }

    /// <summary>Re-fills a window's rows while it is open (once a second, like the game's own windows).</summary>
    internal class RowsRefresher : MonoBehaviour
    {
        private float _t;
        public float Every = 1f;

        private void Update()
        {
            _t += Time.unscaledDeltaTime;
            if (_t < Every)
            {
                return;
            }
            _t = 0f;
            foreach (SakugaRows c in GetComponentsInChildren<SakugaRows>())
            {
                // only a section whose figures changed is filled again (re-filling makes its rows pop in anew)
                int stamp;
                try
                {
                    stamp = c.Stamp();
                }
                catch
                {
                    stamp = 0;
                }
                if (stamp != c.Shown)
                {
                    c.gameObject.SetActive(false);
                    c.gameObject.SetActive(true);
                }
            }
        }
    }

    /// <summary>Our rows sections (the refresher only re-fills ours, never the game's).</summary>
    internal abstract class SakugaRows : StatsRowsContainer
    {
        /// <summary>The stamp of what is shown (RowsRefresher fills the section again when it changes).</summary>
        public int Shown;

        /// <summary>A cheap fingerprint of the figures the section shows.</summary>
        public virtual int Stamp()
        {
            return 0;
        }

        public override void showStats()
        {
            try
            {
                Shown = Stamp();
                Fill();
            }
            catch (Exception e)
            {
                SakugaMod.Report("ui rows " + GetType().Name, e);
            }
        }

        protected abstract void Fill();
    }
}
