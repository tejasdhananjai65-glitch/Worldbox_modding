using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sakuga
{
    /// <summary>
    /// A "Fighters" tab in the game's own kingdom window: how many fighters of each tier and each school
    /// the kingdom has, and its champions (its strongest, with their place in the world). Built from the
    /// window's own parts, like the other tabs.
    /// </summary>
    internal static class FightersTab
    {
        public const string TabName = "Fighters";
        private static bool _done;
        private static WindowMetaTab _tab;
        private static WindowMetaTabButtonsContainer _container;
        private static bool _openOnTab;

        /// <summary>Opens the kingdom's own window straight on the Fighters tab.</summary>
        public static void OpenOn(Kingdom k)
        {
            if (k == null || !k.isAlive())
            {
                return;
            }
            SelectedMetas.selected_kingdom = k;
            _openOnTab = true;
            UiKit.Show("kingdom");
        }

        /// <summary>The kingdom the window shows.</summary>
        public static Kingdom Shown => SelectedMetas.selected_kingdom;

        [SakugaInit]
        private static void Init()
        {
            ScrollWindow.addCallbackShowStarted(OnShowStarted);
            // dev: "kgods" tells how many Gods the performer's kingdom has against the per-kingdom cap, and
            // whether a Grandmaster of it could still rise to God by itself
            Dev.Commands["kgods"] = args =>
            {
                Actor p = Dev.Performer;
                Kingdom k = p?.kingdom;
                if (k == null)
                {
                    Dev.Log("kgods: no performer kingdom");
                    return;
                }
                int gods = Progression.GodsOf(k);
                bool held = Settings.GodCapKingdom > 0 && gods >= Settings.GodCapKingdom;
                Dev.Log("kgods: " + k.name + " has " + gods + " God(s), cap " + Settings.GodCapKingdom + ", world census " + Progression.Census(Tier.God) + "/" + Progression.Cap(Tier.God)
                    + (held ? ": held back, no more Gods rise here" : ": room for another"));
            };
            // dev: "ktab" opens the performer's kingdom on its Fighters tab
            Dev.Commands["ktab"] = args =>
            {
                Kingdom k = Dev.Performer?.kingdom;
                if (k != null)
                {
                    OpenOn(k);
                }
                Dev.Log("ktab " + (k != null ? k.name : "no kingdom"));
            };
        }

        private static void OnShowStarted(string id)
        {
            if (id != "kingdom")
            {
                return;
            }
            try
            {
                if (!_done && ScrollWindow._all_windows.TryGetValue("kingdom", out ScrollWindow w) && w != null)
                {
                    _done = true;
                    Inject(w);
                }
                Aim();
            }
            catch (Exception e)
            {
                SakugaMod.Report("fighters tab", e);
            }
        }

        private static void Inject(ScrollWindow w)
        {
            Transform content = UiKit.Find(w.transform, "Background/Scroll View/Viewport/Content");
            Transform tabs = UiKit.Find(w.transform, "Background/Tabs");
            if (content == null || tabs == null)
            {
                Debug.LogError("[Sakuga] kingdom window layout not found");
                return;
            }
            Transform srcTitle = content.Find("tab_title_container_villages") ?? UiKit.FindPrefix(content, "tab_title_container");
            Transform srcStats = content.Find("content_stats");
            Transform srcHeader = UiKit.Find(content, "content_relations/Title Diplomacy");
            Transform srcTab = tabs.Find("Villages");
            if (srcTab == null)
            {
                srcTab = tabs.GetComponentInChildren<WindowMetaTab>(true)?.transform;
            }
            if (srcTitle == null || srcStats == null || srcTab == null)
            {
                Debug.LogError("[Sakuga] kingdom window parts not found");
                return;
            }
            List<Transform> elements = new List<Transform>();
            Transform title = UiKit.Clone(srcTitle, content, "tab_title_container_fighters");
            UiKit.SetKey(title.Find("title_tab"), "sakuga_ui_fighters_tab");
            UiKit.SetIcon(title.Find("icon_left"), "ui/Icons/sakuga/iconCombatGodsTab");
            UiKit.SetIcon(title.Find("icon_right"), "ui/Icons/sakuga/iconCombatGodsTab");
            elements.Add(title);
            elements.Add(UiKit.Rows<KingdomTierRows>(srcStats, content, "content_fighters_tiers"));
            if (srcHeader != null)
            {
                elements.Add(UiKit.Header(srcHeader, content, "content_fighters_champions_title", "sakuga_ui_champions"));
            }
            elements.Add(UiKit.Rows<KingdomChampionRows>(srcStats, content, "content_fighters_champions"));
            if (srcHeader != null)
            {
                elements.Add(UiKit.Header(srcHeader, content, "content_fighters_schools_title", "sakuga_ui_schools"));
            }
            elements.Add(UiKit.Rows<KingdomSchoolRows>(srcStats, content, "content_fighters_schools"));

            // the tab button: a copy of Villages, in a spacer's place if one is left (another mod may have taken it)
            Transform spacer = tabs.Find("space (1)") ?? tabs.Find("space");
            WindowMetaTab tab = UnityEngine.Object.Instantiate(srcTab.gameObject, tabs).GetComponent<WindowMetaTab>();
            tab.name = TabName;
            if (spacer != null)
            {
                tab.transform.SetSiblingIndex(spacer.GetSiblingIndex());
                UnityEngine.Object.DestroyImmediate(spacer.gameObject);
            }
            else
            {
                tab.transform.SetSiblingIndex(srcTab.GetSiblingIndex() + 1);
            }
            _tab = tab;
            _container = tabs.GetComponent<WindowMetaTabButtonsContainer>();
            tab.tab_elements.Clear();
            tab.tab_elements.AddRange(elements);
            WindowMetaTabButtonsContainer container = _container;
            tab.tab_action = new WindowMetaTabEvent();
            tab.tab_action.AddListener(t => container.showTab(t));
            UiKit.SetIcon(tab.transform.Find("Icon"), "ui/Icons/sakuga/iconCombatGodsTab");
            TipButton tip = tab.GetComponent<TipButton>();
            if (tip != null)
            {
                tip.textOnClick = "sakuga_ui_fighters_tab";
                tip.textOnClickDescription = "sakuga_ui_fighters_tab_description";
                tip.text_description_2 = "";
            }
            if (container != null && container._initialized)
            {
                container._tabs.Add(tab);
                tab.container = container;
            }
            foreach (Transform e in elements)
            {
                e.gameObject.SetActive(false);
            }
            if (w.GetComponent<RowsRefresher>() == null)
            {
                w.gameObject.AddComponent<RowsRefresher>();
            }
        }

        /// <summary>When asked, the window wakes up on our tab (the tab buttons open the last tab shown).</summary>
        private static void Aim()
        {
            if (!_openOnTab || _tab == null || _container == null)
            {
                return;
            }
            _openOnTab = false;
            _container._tab_last = _tab;
        }
    }

    internal class KingdomTierRows : SakugaRows
    {
        public override int Stamp()
        {
            Kingdom k = FightersTab.Shown;
            return k == null ? 0 : (int)k.getID() * 7919 + Rankings.WorldStamp(k) + Settings.GodCapKingdom;
        }

        protected override void Fill()
        {
            Kingdom k = FightersTab.Shown;
            if (k == null)
            {
                return;
            }
            Rankings.TierRows(this, Rankings.CountTiers(Fighters.All, k));
            int gods = Progression.GodsOf(k);
            if (Settings.GodCapKingdom > 0)
            {
                showStatRow("sakuga_god_cap_kingdom", gods + " / " + Settings.GodCapKingdom, gods >= Settings.GodCapKingdom ? "#FFD24A" : "#B8B8B8",
                    MetaType.None, -1L, false, "sakuga/iconTierGod");
            }
        }
    }

    /// <summary>The kingdom's ten strongest, with their place in the world.</summary>
    internal class KingdomChampionRows : SakugaRows
    {
        public override int Stamp()
        {
            Kingdom k = FightersTab.Shown;
            return k == null ? 0 : (int)k.getID() * 7919 + Rankings.WorldStamp(k) + Settings.GodCapKingdom;
        }

        protected override void Fill()
        {
            Kingdom k = FightersTab.Shown;
            if (k == null)
            {
                return;
            }
            List<Fighter> list = Rankings.Strongest();
            int shown = 0;
            for (int i = 0; i < list.Count && shown < 10; i++)
            {
                if (list[i].A.kingdom == k)
                {
                    Rankings.FighterRow(this, list[i].A, i + 1);
                    shown++;
                }
            }
            if (shown == 0)
            {
                showStatRow("sakuga_ui_nobody", "", null, MetaType.None, -1L, false, UiKit.IconOr("iconQuestionMark", "sakuga/iconCombatGodsTab"));
            }
        }
    }

    internal class KingdomSchoolRows : SakugaRows
    {
        public override int Stamp()
        {
            Kingdom k = FightersTab.Shown;
            return k == null ? 0 : (int)k.getID() * 7919 + Rankings.WorldStamp(k) + Settings.GodCapKingdom;
        }

        protected override void Fill()
        {
            Kingdom k = FightersTab.Shown;
            if (k == null)
            {
                return;
            }
            Rankings.SchoolRows(this, Rankings.CountSchools(Fighters.All, k));
        }
    }
}
