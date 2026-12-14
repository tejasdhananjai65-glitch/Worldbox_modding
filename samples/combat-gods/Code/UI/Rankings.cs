using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Sakuga
{
    /// <summary>
    /// THE RANKINGS: who is strongest in the world. A fighter ranks by its tier first (a Primordial above
    /// every God), then by its record (kills, plus a kill for every 60 XP), then its level and XP.
    ///   - the Rankings window (a button in the Combat Gods tab): how many fighters of each tier and school
    ///     the world has, the strongest fighters (hover for the unit's card, click to open it), and every
    ///     kingdom by the strength of its fighters (click: the kingdom's own Fighters tab);
    ///   - a Fighters tab in every kingdom's window (FightersTab): its tiers, schools and champions;
    ///   - the leaderboard on screen (setting, on by default): the five strongest, always in view.
    /// </summary>
    internal static class Rankings
    {
        public const string WindowId = "sakuga_rankings";
        private static ScrollWindow _w;
        private static bool _registered;

        private static readonly List<Fighter> _sorted = new List<Fighter>();
        private static float _sortedAt = -10f;
        private static int _sortedFrame = -1;

        /// <summary>The fighters of the world (alive, tiered), strongest first. Re-sorted at most twice a second.</summary>
        public static List<Fighter> Strongest()
        {
            if (Time.frameCount == _sortedFrame || Time.unscaledTime - _sortedAt < 0.5f)
            {
                return _sorted;
            }
            _sortedFrame = Time.frameCount;
            _sortedAt = Time.unscaledTime;
            _sorted.Clear();
            foreach (Fighter f in Fighters.All)
            {
                if (f != null && f.Valid && f.Tier != Tier.None && !Spirits.Is(f.A))
                {
                    _sorted.Add(f);
                }
            }
            _sorted.Sort((x, y) => Score(y.A).CompareTo(Score(x.A)));
            return _sorted;
        }

        /// <summary>A fingerprint of the world's fighters (who, what tier, what record, in what order, of what kingdom).</summary>
        public static int WorldStamp(Kingdom only = null)
        {
            unchecked
            {
                int h = 17;
                foreach (Fighter f in Strongest())
                {
                    if (only != null && f.A.kingdom != only)
                    {
                        continue;
                    }
                    h = h * 31 + (int)f.A.getID();
                    h = h * 31 + (int)f.Tier + (Primordials.Is(f.A) ? 9 : 0);
                    h = h * 31 + Kills(f.A);
                    h = h * 31 + (f.A.kingdom != null ? (int)f.A.kingdom.getID() : 0);
                    h = h * 31 + (int)Schools.PrimaryOf(f.A);
                }
                return h;
            }
        }

        /// <summary>Its kills (what the leaderboard and the rankings show beside a fighter).</summary>
        public static int Kills(Actor a)
        {
            return a != null && a.data != null ? Mathf.Max(0, a.data.kills) : 0;
        }

        /// <summary>The ranking score: tier, then kills, then combat XP, then level.</summary>
        public static double Score(Actor a)
        {
            Tier t = Tiers.Of(a);
            double tier = Primordials.Is(a) ? 7 : (int)t;
            return tier * 1e9 + Mathf.Min(Kills(a), 999999) * 1e3 + Mathf.Min(Progression.Sxp(a), 99999f) * 1e-2 + Mathf.Min(a.data.level, 999) * 1e-6;
        }

        /// <summary>A fighter's place in the world (1 = strongest), 0 if it is no fighter.</summary>
        public static int Place(Actor a)
        {
            List<Fighter> list = Strongest();
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].A == a)
                {
                    return i + 1;
                }
            }
            return 0;
        }

        /// <summary>The unit's tier icon (relative to ui/Icons/).</summary>
        public static string TierIcon(Actor a)
        {
            return CombatTab.Rel(CombatTab.TierIcon(a));
        }

        public static string TierHex(Actor a)
        {
            if (Primordials.Is(a))
            {
                return "#FF5A4A";
            }
            Tier t = Tiers.Of(a);
            return t == Tier.None ? "#B8B8B8" : Tiers.Info(t).Hex;
        }

        public static string TierName(Actor a)
        {
            return Primordials.Is(a) ? Locale.Get("trait_" + Primordials.TraitId) : Tiers.Name(Tiers.Of(a));
        }

        /// <summary>Opens a unit's window (and moves the camera to it).</summary>
        public static void OpenUnit(Actor a)
        {
            if (a == null || !a.isAlive())
            {
                return;
            }
            try
            {
                ActionLibrary.openUnitWindow(a);
            }
            catch (Exception e)
            {
                SakugaMod.Report("open unit", e);
            }
        }

        // ------------------------------------------------------------------ the window --

        public static void Open()
        {
            try
            {
                Ensure();
                if (_w != null)
                {
                    UiKit.Show(WindowId);
                }
            }
            catch (Exception e)
            {
                SakugaMod.Report("rankings window", e);
            }
        }

        private static void Ensure()
        {
            if (!_registered)
            {
                _registered = true;
                AssetManager.window_library.add(new WindowAsset { id = WindowId, icon_path = "sakuga/iconRankings", preload = false });
            }
            if (_w != null)
            {
                return;
            }
            ScrollWindow pf = Resources.Load<ScrollWindow>("windows/kingdom");
            if (pf == null)
            {
                Debug.LogError("[Sakuga] no kingdom window prefab");
                return;
            }
            GameObject go = pf.gameObject;
            bool was = go.activeSelf;
            go.SetActive(false);
            ScrollWindow w;
            try
            {
                w = UnityEngine.Object.Instantiate(pf, CanvasMain.instance.transformWindows);
            }
            finally
            {
                go.SetActive(was);
            }
            w.name = WindowId;
            w.screen_id = WindowId;
            Build(w);
            ScrollWindow._all_windows[WindowId] = w;
            w.gameObject.SetActive(true);
            w.create(true);
            _w = w;
        }

        private static void Build(ScrollWindow w)
        {
            Transform t = w.transform;
            Transform content = UiKit.Find(t, "Background/Scroll View/Viewport/Content");
            Transform viewport = UiKit.Find(t, "Background/Scroll View/Viewport");
            foreach (MonoBehaviour mb in w.GetComponents<MonoBehaviour>())
            {
                if (mb != null && !(mb is ScrollWindow))
                {
                    UnityEngine.Object.DestroyImmediate(mb);
                }
            }
            foreach (string path in new[] { "Background/Tabs", "Tabs Right", "Background/NameInputElement", "Background/RaceIcon", "Background/Container", "ButtonEditKingdom" })
            {
                Transform x = UiKit.Find(t, path);
                if (x != null)
                {
                    UnityEngine.Object.DestroyImmediate(x.gameObject);
                }
            }
            Transform header = viewport != null ? viewport.Find("Header") : null;
            if (header != null)
            {
                UnityEngine.Object.DestroyImmediate(header.gameObject);
            }
            Transform title = content.Find("tab_title_container_kingdom") ?? UiKit.FindPrefix(content, "tab_title_container");
            Transform stats = content.Find("content_stats");
            Transform relTitle = UiKit.Find(content, "content_relations/Title Diplomacy");
            List<Transform> parts = new List<Transform>
            {
                UiKit.Rows<WorldTierRows>(stats, content.parent, "content_rank_tiers"),
            };
            if (relTitle != null)
            {
                parts.Add(UiKit.Header(relTitle, content.parent, "rank_header_strongest", "sakuga_ui_strongest"));
            }
            parts.Add(UiKit.Rows<WorldStrongestRows>(stats, content.parent, "content_rank_strongest"));
            if (relTitle != null)
            {
                parts.Add(UiKit.Header(relTitle, content.parent, "rank_header_kingdoms", "sakuga_ui_kingdoms"));
            }
            parts.Add(UiKit.Rows<WorldKingdomRows>(stats, content.parent, "content_rank_kingdoms"));
            if (relTitle != null)
            {
                parts.Add(UiKit.Header(relTitle, content.parent, "rank_header_schools", "sakuga_ui_schools"));
            }
            parts.Add(UiKit.Rows<WorldSchoolRows>(stats, content.parent, "content_rank_schools"));
            for (int i = content.childCount - 1; i >= 0; i--)
            {
                Transform c = content.GetChild(i);
                if (c != title)
                {
                    UnityEngine.Object.DestroyImmediate(c.gameObject);
                }
            }
            if (title != null)
            {
                UiKit.SetKey(title.Find("title_tab"), "sakuga_ui_rankings");
                UiKit.SetIcon(title.Find("icon_left"), "ui/Icons/sakuga/iconRankings");
                UiKit.SetIcon(title.Find("icon_right"), "ui/Icons/sakuga/iconRankings");
                title.gameObject.SetActive(true);
            }
            foreach (Transform p in parts)
            {
                p.SetParent(content, false);
                p.gameObject.SetActive(true);
            }
            VerticalLayoutGroup vlg = content.GetComponent<VerticalLayoutGroup>();
            if (vlg != null)
            {
                vlg.padding.top = 8;
            }
            Transform frameTitle = UiKit.Find(t, "Background/Title");
            if (frameTitle != null)
            {
                frameTitle.gameObject.SetActive(true);
                UiKit.SetKey(frameTitle, "sakuga_ui_rankings");
                Text tx = frameTitle.GetComponent<Text>();
                if (tx != null)
                {
                    tx.fontSize = 10;
                }
            }
            w.gameObject.AddComponent<RowsRefresher>();
        }

        [SakugaInit]
        private static void Init()
        {
            Dev.Commands["rankings"] = args =>
            {
                Open();
                List<Fighter> list = Strongest();
                for (int i = 0; i < Mathf.Min(10, list.Count); i++)
                {
                    Actor a = list[i].A;
                    Dev.Log("#" + (i + 1) + " " + a.getName() + " " + Tiers.Of(a) + " record " + Progression.Record(a) + " lvl " + a.data.level);
                }
            };
        }

        // --------------------------------------------------------------- shared rows --

        /// <summary>Counts by tier (index = tier, 7 = Primordial) over some fighters.</summary>
        public static int[] CountTiers(IEnumerable<Fighter> fighters, Kingdom only = null)
        {
            int[] n = new int[8];
            foreach (Fighter f in fighters)
            {
                if (f == null || !f.Valid || f.Tier == Tier.None || Spirits.Is(f.A) || only != null && f.A.kingdom != only)
                {
                    continue;
                }
                n[Primordials.Is(f.A) ? 7 : (int)f.Tier]++;
            }
            return n;
        }

        /// <summary>Counts by school (index = school) over some fighters.</summary>
        public static int[] CountSchools(IEnumerable<Fighter> fighters, Kingdom only = null)
        {
            int[] n = new int[Schools.Count + 1];
            foreach (Fighter f in fighters)
            {
                if (f == null || !f.Valid || f.Tier == Tier.None || Spirits.Is(f.A) || only != null && f.A.kingdom != only)
                {
                    continue;
                }
                n[(int)Schools.PrimaryOf(f.A)]++;
            }
            return n;
        }

        /// <summary>Rows "Combat God: 2" ... "Novice: 31" (strongest first; the tiers nobody holds left out).</summary>
        public static void TierRows(StatsRowsContainer c, int[] n)
        {
            int total = 0;
            for (int i = 1; i < n.Length; i++)
            {
                total += n[i];
            }
            c.showStatRow("sakuga_ui_fighters", total, total > 0 ? "#FFC984" : "#9A9A9A", MetaType.None, -1L, false, "sakuga/iconCombatGodsTab");
            for (int i = 7; i >= 1; i--)
            {
                if (n[i] <= 0)
                {
                    continue;
                }
                bool prim = i == 7;
                string name = prim ? Locale.Get("trait_" + Primordials.TraitId) : Tiers.Name((Tier)i);
                string hex = prim ? "#FF5A4A" : Tiers.Info((Tier)i).Hex;
                string icon = prim ? "sakuga/iconTierPrimordial" : CombatTab.Rel(Tiers.Info((Tier)i).Icon);
                c.showStatRow(name, n[i], hex, MetaType.None, -1L, true, icon, null, null, false);
            }
        }

        /// <summary>Rows per school, most walked first.</summary>
        public static void SchoolRows(StatsRowsContainer c, int[] n)
        {
            List<int> order = new List<int>();
            for (int i = 1; i < n.Length; i++)
            {
                if (n[i] > 0)
                {
                    order.Add(i);
                }
            }
            order.Sort((x, y) => n[y].CompareTo(n[x]));
            foreach (int i in order)
            {
                School s = (School)i;
                ActorTrait tr = Schools.Trait(s);
                c.showStatRow(Locale.Get("trait_" + Schools.TraitId(s)), n[i], "#" + ColorUtility.ToHtmlStringRGB(Schools.Color(s)), MetaType.None, -1L, true,
                    "sakuga/iconSchool" + Technique.Pascal(Schools.Id(s)), tr != null ? "trait" : null, tr != null ? () => new TooltipData { trait = tr } : null, false);
            }
            if (order.Count == 0)
            {
                c.showStatRow("sakuga_ui_nobody", "", null, MetaType.None, -1L, false, UiKit.IconOr("iconQuestionMark", "sakuga/iconCombatGodsTab"));
            }
        }

        /// <summary>One row a fighter: "#3 Name   Combat Master · 12" (hover: the unit's card, click: its window).</summary>
        public static void FighterRow(StatsRowsContainer c, Actor a, int place)
        {
            string name = "#" + place + "  " + a.getName();
            KeyValueField row = c.showStatRow(name, "", TierHex(a), MetaType.Unit, a.getID(), true, TierIcon(a), null, null, false);
            row.value.text = Toolbox.coloredString(TierName(a), TierHex(a)) + "  " + Toolbox.coloredString(Locale.Format("sakuga_ui_kills", Kills(a)), "#B8B8B8");
        }
    }

    /// <summary>The world's fighters by tier.</summary>
    internal class WorldTierRows : SakugaRows
    {
        public override int Stamp()
        {
            return Rankings.WorldStamp();
        }

        protected override void Fill()
        {
            Rankings.TierRows(this, Rankings.CountTiers(Fighters.All));
        }
    }

    /// <summary>The 30 strongest fighters of the world.</summary>
    internal class WorldStrongestRows : SakugaRows
    {
        public override int Stamp()
        {
            return Rankings.WorldStamp();
        }

        protected override void Fill()
        {
            List<Fighter> list = Rankings.Strongest();
            for (int i = 0; i < Mathf.Min(30, list.Count); i++)
            {
                Rankings.FighterRow(this, list[i].A, i + 1);
            }
            if (list.Count == 0)
            {
                showStatRow("sakuga_ui_nobody", "", null, MetaType.None, -1L, false, UiKit.IconOr("iconQuestionMark", "sakuga/iconCombatGodsTab"));
            }
        }
    }

    /// <summary>The world's fighters by school.</summary>
    internal class WorldSchoolRows : SakugaRows
    {
        public override int Stamp()
        {
            return Rankings.WorldStamp();
        }

        protected override void Fill()
        {
            Rankings.SchoolRows(this, Rankings.CountSchools(Fighters.All));
        }
    }

    /// <summary>Every kingdom with fighters, by their combined strength: its tiers in a line (click: its Fighters tab).</summary>
    internal class WorldKingdomRows : SakugaRows
    {
        public override int Stamp()
        {
            return Rankings.WorldStamp();
        }

        private static readonly Dictionary<Kingdom, float> _power = new Dictionary<Kingdom, float>();
        private static readonly Dictionary<Kingdom, int[]> _tiers = new Dictionary<Kingdom, int[]>();

        protected override void Fill()
        {
            _power.Clear();
            _tiers.Clear();
            foreach (Fighter f in Fighters.All)
            {
                if (f == null || !f.Valid || f.Tier == Tier.None || Spirits.Is(f.A) || f.A.kingdom == null || !f.A.kingdom.isAlive())
                {
                    continue;
                }
                Kingdom k = f.A.kingdom;
                _power.TryGetValue(k, out float p);
                _power[k] = p + Tiers.Power(f.A);
                if (!_tiers.TryGetValue(k, out int[] n))
                {
                    _tiers[k] = n = new int[8];
                }
                n[Primordials.Is(f.A) ? 7 : (int)f.Tier]++;
            }
            List<Kingdom> list = new List<Kingdom>(_power.Keys);
            list.Sort((x, y) => _power[y].CompareTo(_power[x]));
            foreach (Kingdom k in list)
            {
                string color = k.getColor().color_text;
                KeyValueField row = showStatRow(k.name, "", color, MetaType.Kingdom, k.getID(), true, "iconKingdom", null, null, false);
                Sprite species = k.getSpeciesIcon();
                if (species != null)
                {
                    row.icon.sprite = species;
                    row.icon.gameObject.SetActive(true);
                }
                row.value.text = Line(_tiers[k]);
                Kingdom kk = k;
                row.on_click_value = () => FightersTab.OpenOn(kk);
            }
            if (list.Count == 0)
            {
                showStatRow("sakuga_ui_nobody", "", null, MetaType.None, -1L, false, UiKit.IconOr("iconQuestionMark", "sakuga/iconCombatGodsTab"));
            }
        }

        /// <summary>"1 2 5 12" in the tiers' colours, strongest first (the tiers it has none of left out).</summary>
        public static string Line(int[] n)
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            for (int i = 7; i >= 1; i--)
            {
                if (n[i] <= 0)
                {
                    continue;
                }
                string hex = i == 7 ? "#FF5A4A" : Tiers.Info((Tier)i).Hex;
                if (sb.Length > 0)
                {
                    sb.Append(' ');
                }
                sb.Append(Toolbox.coloredString(n[i].ToString(), hex));
            }
            return sb.ToString();
        }
    }
}
