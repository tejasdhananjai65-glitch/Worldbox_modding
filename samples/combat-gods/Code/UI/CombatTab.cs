using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sakuga
{
    /// <summary>
    /// A "Combat" tab in the game's own unit window, built from the window's own parts (a tab button, the
    /// title, the stats rows), so it looks and behaves like the other tabs. It shows what the mod gives a
    /// unit and never shows as traits: its tier and school, how far it is on the way to the next tier
    /// (XP, kills, years, a deed, room under the caps), and every technique it knows with its level
    /// (hover one for its card). Techniques come with the tier, so they are listed here, not as traits.
    /// </summary>
    internal static class CombatTab
    {
        public const string TabName = "Combat";
        private static bool _done;
        private static WindowMetaTab _tab;
        private static Transform _title;

        [SakugaInit]
        private static void Init()
        {
            ScrollWindow.addCallbackShowStarted(OnShowStarted);
        }

        private static void OnShowStarted(string id)
        {
            if (id != "unit")
            {
                return;
            }
            try
            {
                if (!_done && ScrollWindow._all_windows.TryGetValue("unit", out ScrollWindow w) && w != null)
                {
                    _done = true;
                    Inject(w);
                }
                Retitle();
            }
            catch (Exception e)
            {
                SakugaMod.Report("combat tab", e);
            }
        }

        private static void Inject(ScrollWindow w)
        {
            Transform content = UiKit.Find(w.transform, "Background/Scroll View/Viewport/Content");
            Transform tabs = UiKit.Find(w.transform, "Background/Tabs");
            if (content == null || tabs == null)
            {
                Debug.LogError("[Sakuga] unit window layout not found");
                return;
            }
            Transform srcTitle = content.Find("tab_title_container_unit");
            Transform srcStats = content.Find("content_stats");
            Transform srcHeader = UiKit.Find(content, "content_metas/title");
            Transform srcTab = tabs.Find("Mind") ?? tabs.Find("Traits");
            if (srcTitle == null || srcStats == null || srcTab == null)
            {
                Debug.LogError("[Sakuga] unit window parts not found");
                return;
            }
            List<Transform> elements = new List<Transform>();
            Transform title = UiKit.Clone(srcTitle, content, "tab_title_container_combat");
            UiKit.SetKey(title.Find("title_tab"), "sakuga_ui_combat");
            _title = title;
            elements.Add(title);
            elements.Add(UiKit.Rows<CombatSummaryRows>(srcStats, content, "content_combat_summary"));
            if (srcHeader != null)
            {
                elements.Add(UiKit.Header(srcHeader, content, "content_combat_techniques_title", "sakuga_ui_techniques"));
            }
            elements.Add(UiKit.Rows<CombatTechniqueRows>(srcStats, content, "content_combat_techniques"));

            // the tab button: a copy of Mind, in the place of a spacer so the column keeps its height
            Transform spacer = tabs.Find("space (1)");
            WindowMetaTab tab = UnityEngine.Object.Instantiate(srcTab.gameObject, tabs).GetComponent<WindowMetaTab>();
            tab.name = TabName;
            if (spacer != null)
            {
                tab.transform.SetSiblingIndex(spacer.GetSiblingIndex());
                UnityEngine.Object.DestroyImmediate(spacer.gameObject);
            }
            _tab = tab;
            WindowMetaTabButtonsContainer container = tabs.GetComponent<WindowMetaTabButtonsContainer>();
            tab.tab_elements.Clear();
            tab.tab_elements.AddRange(elements);
            tab.tab_action = new WindowMetaTabEvent();
            tab.tab_action.AddListener(t => container.showTab(t));
            UiKit.SetIcon(tab.transform.Find("Icon"), "ui/Icons/sakuga/iconCombatGodsTab");
            TipButton tip = tab.GetComponent<TipButton>();
            if (tip != null)
            {
                tip.textOnClick = "sakuga_ui_combat";
                tip.textOnClickDescription = "sakuga_ui_combat_description";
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
            w.gameObject.AddComponent<RowsRefresher>();
        }

        /// <summary>The title's two icons show the unit's tier.</summary>
        private static void Retitle()
        {
            if (_title == null)
            {
                return;
            }
            Actor a = SelectedUnit.unit;
            string icon = a != null ? TierIcon(a) : "ui/Icons/sakuga/iconCombatGodsTab";
            UiKit.SetIcon(_title.Find("icon_left"), icon);
            UiKit.SetIcon(_title.Find("icon_right"), icon);
        }

        /// <summary>The unit's tier icon (full path), the mod's icon for none.</summary>
        public static string TierIcon(Actor a)
        {
            if (Primordials.Is(a))
            {
                return "ui/Icons/sakuga/iconTierPrimordial";
            }
            Tier t = Tiers.Of(a);
            return t == Tier.None ? "ui/Icons/sakuga/iconCombatGodsTab" : Tiers.Info(t).Icon;
        }

        /// <summary>An icon path as the stats rows take it (relative to ui/Icons/).</summary>
        public static string Rel(string full)
        {
            const string root = "ui/Icons/";
            return full != null && full.StartsWith(root, StringComparison.Ordinal) ? full.Substring(root.Length) : full;
        }
    }

    /// <summary>Tier, school, and the way to the next tier.</summary>
    internal class CombatSummaryRows : SakugaRows
    {
        public override int Stamp()
        {
            Actor a = SelectedUnit.unit;
            if (a == null || !a.isAlive())
            {
                return 0;
            }
            unchecked
            {
                int h = (int)a.getID() * 31 + (int)Tiers.Of(a);
                h = h * 31 + (int)Progression.Sxp(a);
                h = h * 31 + Progression.Record(a);
                h = h * 31 + a.data.level;
                h = h * 31 + (int)(Progression.Years(a) * 10f);
                h = h * 31 + (Primordials.Is(a) ? 1 : 0) + 2 * (int)Schools.PrimaryOf(a);
                h = h * 31 + (Progression.Eligible(a, Tiers.Of(a), Tiers.Of(a) + 1) ? 1 : 0);
                return h;
            }
        }

        protected override void Fill()
        {
            Actor a = SelectedUnit.unit;
            if (a == null || !a.isAlive())
            {
                return;
            }
            bool prim = Primordials.Is(a);
            Tier t = Tiers.Of(a);
            if (t == Tier.None)
            {
                showStatRow("sakuga_ui_tier", Locale.Get("sakuga_ui_none"), "#9A9A9A", MetaType.None, -1L, false, "sakuga/iconCombatGodsTab");
            }
            else
            {
                string name = prim ? Locale.Get("trait_" + Primordials.TraitId) : Tiers.Name(t);
                string hex = prim ? "#FF5A4A" : Tiers.Info(t).Hex;
                showStatRow("sakuga_ui_tier", name, hex, MetaType.None, -1L, false, CombatTab.Rel(CombatTab.TierIcon(a)));
            }
            School s = Schools.PrimaryOf(a);
            if (s != School.None)
            {
                string sid = Schools.TraitId(s);
                showStatRow("sakuga_ui_school", Locale.Get("trait_" + sid), "#" + ColorUtility.ToHtmlStringRGB(Schools.Color(s)), MetaType.None, -1L, false,
                    "sakuga/iconSchool" + Technique.Pascal(Schools.Id(s)), "trait", () => new TooltipData { trait = Schools.Trait(s), actor = a });
            }
            else if (t != Tier.None && !prim)
            {
                showStatRow("sakuga_ui_school", Locale.Get("sakuga_ui_none"), "#9A9A9A", MetaType.None, -1L, false, "sakuga/iconCombatGodsTab");
            }
            Way(a, t, prim);
            int known = 0;
            foreach (Technique tech in Techniques.All)
            {
                if (Techniques.Level(a, tech, t) > 0)
                {
                    known++;
                }
            }
            showStatRow("sakuga_ui_known", known, known > 0 ? "#FFC984" : "#9A9A9A", MetaType.None, -1L, false, "sakuga/iconCombatGodsTab");
        }

        /// <summary>XP and the gates to the next tier (what is met in green, what is missing in grey).</summary>
        private void Way(Actor a, Tier t, bool prim)
        {
            float sxp = Progression.Sxp(a);
            if (prim || t == Tier.God)
            {
                showStatRow("sakuga_ui_xp", Mathf.FloorToInt(sxp) + "  " + Locale.Get("sakuga_ui_peak"), "#FFD24A", MetaType.None, -1L, false, "sakuga/iconTierGod");
                return;
            }
            Tier next = t + 1;
            TierInfo ni = Tiers.Info(next);
            if (ni == null)
            {
                return;
            }
            const string Met = "#43FF43", Missing = "#B8B8B8";
            showStatRow("sakuga_ui_next", Tiers.Name(next), ni.Hex, MetaType.None, -1L, false, CombatTab.Rel(ni.Icon));
            showStatRow("sakuga_ui_xp", Mathf.FloorToInt(sxp) + " / " + Mathf.CeilToInt(ni.Sxp), sxp >= ni.Sxp ? Met : Missing, MetaType.None, -1L, false, UiKit.IconOr("iconExperience", "sakuga/iconTierAdept"));
            int record = Progression.Record(a);
            showStatRow("sakuga_ui_record", record + " / " + ni.Kills, record >= ni.Kills ? Met : Missing, MetaType.None, -1L, false, UiKit.IconOr("iconKills", "sakuga/iconTierExpert"));
            if (ni.Level > 0)
            {
                showStatRow("sakuga_ui_level", a.data.level + " / " + ni.Level, a.data.level >= ni.Level ? Met : Missing, MetaType.None, -1L, false, UiKit.IconOr("iconLevels", "sakuga/iconTierMaster"));
            }
            if (t != Tier.None)
            {
                float need = ni.Seasoning * Settings.SeasonMult;
                float years = Mathf.Min(Progression.Years(a), 999f);
                if (need > 0f)
                {
                    showStatRow("sakuga_ui_years", years.ToString("0.#") + " / " + need.ToString("0.#"), years >= need ? Met : Missing, MetaType.None, -1L, false, UiKit.IconOr("iconClock", "sakuga/iconTierNovice"));
                }
            }
            if (next == Tier.Grandmaster)
            {
                bool deed = (Progression.Proof(a) & (Progression.ProofMasterDuel | Progression.ProofTitan | Progression.ProofSlayer
                    | Progression.ProofFiend | Progression.ProofDuel | Progression.ProofBrink)) != 0 || Progression.Years(a) >= 6f * Settings.SeasonMult;
                showStatRow("sakuga_ui_deed", Locale.Get(deed ? "sakuga_ui_yes" : "sakuga_ui_not_yet"), deed ? Met : Missing, MetaType.None, -1L, false, "sakuga/iconTierGrandmaster");
            }
            if (next == Tier.God)
            {
                showStatRow("sakuga_ui_ascension", Locale.Get("sakuga_ui_ascension_how"), "#FFD24A", MetaType.None, -1L, false, "sakuga/iconTierGod");
            }
            string state;
            string color;
            if (Settings.ProgressSpeed == 0)
            {
                state = Locale.Get("sakuga_ui_growth_off");
                color = Missing;
            }
            else if ((int)next > Settings.MaxTier)
            {
                state = Locale.Get("sakuga_ui_capped");
                color = Missing;
            }
            else if (Progression.Eligible(a, t, next))
            {
                state = Locale.Get("sakuga_ui_ready");
                color = Met;
            }
            else
            {
                state = Locale.Get("sakuga_ui_training");
                color = Missing;
            }
            showStatRow("sakuga_ui_state", state, color, MetaType.None, -1L, false, "sakuga/iconCombatGodsTab");
        }
    }

    /// <summary>Every technique the unit knows, lowest tier first, with its level (hover: its card).</summary>
    internal class CombatTechniqueRows : SakugaRows
    {
        public override int Stamp()
        {
            Actor a = SelectedUnit.unit;
            if (a == null || !a.isAlive())
            {
                return 0;
            }
            unchecked
            {
                int h = (int)a.getID() * 31 + (int)Tiers.Of(a);
                h = h * 31 + (int)Schools.PrimaryOf(a);
                h = h * 31 + a.traits.Count;
                return h;
            }
        }

        private static readonly List<KeyValuePair<Technique, int>> _list = new List<KeyValuePair<Technique, int>>();

        protected override void Fill()
        {
            Actor a = SelectedUnit.unit;
            if (a == null || !a.isAlive())
            {
                return;
            }
            Tier tier = Tiers.Of(a);
            _list.Clear();
            foreach (Technique t in Techniques.All)
            {
                int level = Techniques.Level(a, t, tier);
                if (level > 0)
                {
                    _list.Add(new KeyValuePair<Technique, int>(t, level));
                }
            }
            if (_list.Count == 0)
            {
                showStatRow(tier == Tier.None ? "sakuga_ui_no_techniques" : "sakuga_ui_no_techniques_tier", "", null, MetaType.None, -1L, false, UiKit.IconOr("iconQuestionMark", "sakuga/iconCombatGodsTab"));
                return;
            }
            _list.Sort((x, y) =>
            {
                int c = x.Key.SortOrder.CompareTo(y.Key.SortOrder);
                return c != 0 ? c : string.CompareOrdinal(x.Key.Id, y.Key.Id);
            });
            string[] levelHex = { "#FFFFFF", "#FFFFFF", Tiers.Info(tier == Tier.None ? Tier.Novice : tier).Hex, "#FFE680" };
            foreach (KeyValuePair<Technique, int> kv in _list)
            {
                Technique t = kv.Key;
                ActorTrait trait = Techniques.Trait(t);
                string name = Locale.Get("trait_" + t.TraitId);
                string icon = CombatTab.Rel(t.Icon);
                if (SpriteTextureLoader.getSprite(t.Icon) == null)
                {
                    icon = t.School != School.None ? "sakuga/iconSchool" + Technique.Pascal(Schools.Id(t.School)) : "sakuga/iconCombatGodsTab";
                }
                KeyValueField row = showStatRow(name, Techniques.Roman(kv.Value), levelHex[Mathf.Clamp(kv.Value, 0, 3)], MetaType.None, -1L, false, icon,
                    trait != null ? "trait" : null, trait != null ? () => new TooltipData { trait = trait, actor = a } : null, false);
            }
        }
    }
}
