using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Sakuga
{
    /// <summary>
    /// The leaderboard on screen (setting "Leaderboard on screen", on by default): a small panel at the top
    /// right with the strongest fighters of the world (ten by default, up to twenty: "Leaderboard size"),
    /// their tier and their kills; click a name to open the fighter's window, click the title for the full
    /// Rankings. It hides while a window is open, while the world has no fighters, and in Worldfall's 3D view.
    /// </summary>
    internal static class Leaderboard
    {
        private const int Rows = 20;
        private const float Width = 132f;
        private const float RowH = 11f;

        private static GameObject _root;
        private static RectTransform _rt;
        private static Text _title;
        private static readonly Text[] _names = new Text[Rows];
        private static readonly Text[] _values = new Text[Rows];
        private static readonly Image[] _icons = new Image[Rows];
        private static readonly Image[] _skulls = new Image[Rows];
        private static readonly GameObject[] _rows = new GameObject[Rows];
        private static readonly Actor[] _who = new Actor[Rows];
        private static float _refresh;
        private static string _lang;

        [SakugaInit]
        private static void Init()
        {
            Hooks.FrameTick += dt => Update();
            Hooks.WorldCleared += () =>
            {
                for (int i = 0; i < Rows; i++)
                {
                    _who[i] = null;
                }
            };
        }

        private static void Update()
        {
            try
            {
                bool want = Settings.LeaderboardOnScreen && World.world != null && CanvasMain.instance != null
                    && !ScrollWindow.isWindowActive() && !Worldfall3D.Active;
                if (!want)
                {
                    if (_root != null && _root.activeSelf)
                    {
                        _root.SetActive(false);
                    }
                    return;
                }
                _refresh -= Time.unscaledDeltaTime;
                if (_refresh > 0f && _root != null)
                {
                    return;
                }
                _refresh = 0.5f;
                List<Fighter> list = Rankings.Strongest();
                if (list.Count == 0)
                {
                    if (_root != null && _root.activeSelf)
                    {
                        _root.SetActive(false);
                    }
                    return;
                }
                Ensure();
                if (_root == null)
                {
                    return;
                }
                Relabel();
                if (!_root.activeSelf)
                {
                    _root.SetActive(true);
                }
                int n = Mathf.Min(Mathf.Min(Rows, Settings.LeaderboardSize), list.Count);
                for (int i = 0; i < Rows; i++)
                {
                    bool on = i < n;
                    _rows[i].SetActive(on);
                    if (!on)
                    {
                        _who[i] = null;
                        continue;
                    }
                    Actor a = list[i].A;
                    _who[i] = a;
                    string name = a.getName();
                    if (name.Length > 16)
                    {
                        name = name.Substring(0, 15) + "…";
                    }
                    _names[i].text = (i + 1) + ". " + Toolbox.coloredString(name, Rankings.TierHex(a));
                    _values[i].text = Rankings.Kills(a).ToString();
                    Sprite s = SpriteTextureLoader.getSprite(CombatTab.TierIcon(a));
                    if (s != null)
                    {
                        _icons[i].sprite = s;
                    }
                }
                _rt.sizeDelta = new Vector2(Width, 14f + n * RowH + 3f);
            }
            catch (Exception e)
            {
                SakugaMod.Report("leaderboard", e);
            }
        }

        private static void Ensure()
        {
            if (_root != null)
            {
                return;
            }
            Transform parent = CanvasMain.instance.canvas_ui.transform;
            Font font = LocalizedTextManager.current_font;
            _root = new GameObject("CombatGodsLeaderboard", typeof(RectTransform), typeof(Image));
            _root.transform.SetParent(parent, false);
            _rt = (RectTransform)_root.transform;
            // top right, under the corner buttons (the top left is the game's log of world events)
            _rt.anchorMin = _rt.anchorMax = new Vector2(1f, 1f);
            _rt.pivot = new Vector2(1f, 1f);
            _rt.anchoredPosition = new Vector2(-6f, -48f);
            Image bg = _root.GetComponent<Image>();
            bg.color = new Color(0.05f, 0.04f, 0.08f, 0.62f);
            bg.raycastTarget = false;
            // a thin gold line along the top
            GameObject line = new GameObject("line", typeof(RectTransform), typeof(Image));
            line.transform.SetParent(_root.transform, false);
            RectTransform lr = (RectTransform)line.transform;
            lr.anchorMin = new Vector2(0f, 1f);
            lr.anchorMax = new Vector2(1f, 1f);
            lr.pivot = new Vector2(0.5f, 1f);
            lr.sizeDelta = new Vector2(0f, 1f);
            lr.anchoredPosition = Vector2.zero;
            Image li = line.GetComponent<Image>();
            li.color = new Color(1f, 0.82f, 0.29f, 0.85f);
            li.raycastTarget = false;

            _title = MakeText(_root.transform, font, 8, TextAnchor.MiddleLeft, new Vector2(4f, -2f), new Vector2(Width - 8f, 11f));
            _title.text = Toolbox.coloredString(Locale.Get("sakuga_ui_leaderboard"), "#FFD24A");
            _title.raycastTarget = true;
            Clickable(_title.gameObject, () => Rankings.Open());

            for (int i = 0; i < Rows; i++)
            {
                GameObject row = new GameObject("row" + i, typeof(RectTransform), typeof(Image));
                row.transform.SetParent(_root.transform, false);
                RectTransform rr = (RectTransform)row.transform;
                rr.anchorMin = rr.anchorMax = new Vector2(0f, 1f);
                rr.pivot = new Vector2(0f, 1f);
                rr.anchoredPosition = new Vector2(2f, -14f - i * RowH);
                rr.sizeDelta = new Vector2(Width - 4f, RowH);
                Image hit = row.GetComponent<Image>();
                hit.color = new Color(1f, 1f, 1f, 0f);   // (invisible: only there to be clicked)
                int idx = i;
                Clickable(row, () => Rankings.OpenUnit(_who[idx]));

                GameObject ic = new GameObject("icon", typeof(RectTransform), typeof(Image));
                ic.transform.SetParent(row.transform, false);
                RectTransform ir = (RectTransform)ic.transform;
                ir.anchorMin = ir.anchorMax = new Vector2(0f, 0.5f);
                ir.pivot = new Vector2(0f, 0.5f);
                ir.anchoredPosition = new Vector2(1f, 0f);
                ir.sizeDelta = new Vector2(9f, 9f);
                _icons[i] = ic.GetComponent<Image>();
                _icons[i].raycastTarget = false;
                _icons[i].preserveAspect = true;

                _names[i] = MakeText(row.transform, font, 7, TextAnchor.MiddleLeft, new Vector2(12f, 0f), new Vector2(Width - 46f, RowH));
                _values[i] = MakeText(row.transform, font, 7, TextAnchor.MiddleRight, new Vector2(Width - 30f, 0f), new Vector2(24f, RowH));

                // the kills, with the game's own kills icon before them
                GameObject sk = new GameObject("kills", typeof(RectTransform), typeof(Image));
                sk.transform.SetParent(row.transform, false);
                RectTransform sr = (RectTransform)sk.transform;
                sr.anchorMin = sr.anchorMax = new Vector2(0f, 0.5f);
                sr.pivot = new Vector2(0f, 0.5f);
                sr.anchoredPosition = new Vector2(Width - 33f, 0f);
                sr.sizeDelta = new Vector2(7f, 7f);
                _skulls[i] = sk.GetComponent<Image>();
                _skulls[i].raycastTarget = false;
                _skulls[i].preserveAspect = true;
                Sprite kills = SpriteTextureLoader.getSprite("ui/Icons/iconKills");
                if (kills != null)
                {
                    _skulls[i].sprite = kills;
                }
                else
                {
                    sk.SetActive(false);
                }
                _values[i].color = new Color(0.75f, 0.75f, 0.75f, 1f);
                _rows[i] = row;
            }
        }

        /// <summary>The player switched the game's language: the title in it, and every line in its font.</summary>
        private static void Relabel()
        {
            string lang = LocalizedTextManager.instance != null ? LocalizedTextManager.instance.language : null;
            if (lang == _lang || _title == null)
            {
                return;
            }
            _lang = lang;
            Font font = LocalizedTextManager.current_font;
            _title.text = Toolbox.coloredString(Locale.Get("sakuga_ui_leaderboard"), "#FFD24A");
            if (font != null)
            {
                _title.font = font;
                for (int i = 0; i < Rows; i++)
                {
                    if (_names[i] != null)
                    {
                        _names[i].font = font;
                    }
                    if (_values[i] != null)
                    {
                        _values[i].font = font;
                    }
                }
            }
        }

        private static Text MakeText(Transform parent, Font font, int size, TextAnchor anchor, Vector2 pos, Vector2 box)
        {
            GameObject go = new GameObject("text", typeof(RectTransform), typeof(Text), typeof(Shadow));
            go.transform.SetParent(parent, false);
            RectTransform r = (RectTransform)go.transform;
            r.anchorMin = r.anchorMax = new Vector2(0f, 1f);
            r.pivot = new Vector2(0f, 1f);
            r.anchoredPosition = new Vector2(pos.x, pos.y == 0f ? 0f : pos.y);
            if (parent != _root.transform)
            {
                r.anchorMin = r.anchorMax = new Vector2(0f, 0.5f);
                r.pivot = new Vector2(0f, 0.5f);
                r.anchoredPosition = new Vector2(pos.x, 0f);
            }
            r.sizeDelta = box;
            Text t = go.GetComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.alignment = anchor;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.supportRichText = true;
            t.color = Color.white;
            t.raycastTarget = false;
            go.GetComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.8f);
            return t;
        }

        private static void Clickable(GameObject go, Action click)
        {
            Button b = go.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() =>
            {
                try
                {
                    click();
                }
                catch (Exception e)
                {
                    SakugaMod.Report("leaderboard click", e);
                }
            });
        }
    }
}
