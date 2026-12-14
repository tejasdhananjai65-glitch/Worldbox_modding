using System;
using System.Reflection;
using UnityEngine;

namespace Sakuga
{
    /// <summary>
    /// What Combat Gods knows of the Worldfall mod (s3cond2's first-person 3D view), read through
    /// reflection only: whether it is installed, whether its 3D view is on screen right now (and not
    /// still diving in), and whom the player possesses. Nothing of Worldfall is changed or copied.
    /// While the 3D view shows, the map camera is blank, so Combat Gods' own effects are drawn by
    /// Worldfall3DOverlay instead, and anything that would freeze the world for a 2D cinematic is skipped.
    /// </summary>
    internal static class Worldfall3D
    {
        private static bool _looked;
        private static Type _type;
        private static PropertyInfo _instance, _isFirstPerson, _diving, _host, _anyMenu, _godShown;
        private static int _frame = -1;
        private static bool _active;

        /// <summary>Worldfall is loaded at all.</summary>
        public static bool Present
        {
            get
            {
                Look();
                return _type != null;
            }
        }

        /// <summary>Worldfall's own object (null when it isn't loaded).</summary>
        public static object Mod
        {
            get
            {
                Look();
                try
                {
                    return _instance?.GetValue(null);
                }
                catch
                {
                    return null;
                }
            }
        }

        /// <summary>The 3D view (first person or Worldfall's 3D god view) is what the player sees this frame.</summary>
        public static bool Active
        {
            get
            {
                if (Time.frameCount == _frame)
                {
                    return _active;
                }
                _frame = Time.frameCount;
                _active = false;
                object m = Mod;
                if (m == null)
                {
                    return false;
                }
                try
                {
                    bool fp = _isFirstPerson != null && (bool)_isFirstPerson.GetValue(m);
                    bool god = _godShown != null && (bool)_godShown.GetValue(m);
                    bool diving = _diving != null && (bool)_diving.GetValue(m);
                    _active = (fp || god) && !diving;
                }
                catch
                {
                    _active = false;
                }
                return _active;
            }
        }

        private static PropertyInfo _view;
        private static FieldInfo _viewX, _viewY;
        private static int _eyeFrame = -1;
        private static Vector2 _eye;

        /// <summary>Where the eye of the 3D view stands on the map (tiles), this frame.</summary>
        public static Vector2 Eye
        {
            get
            {
                if (Time.frameCount == _eyeFrame)
                {
                    return _eye;
                }
                _eyeFrame = Time.frameCount;
                object m = Mod;
                try
                {
                    if (m != null && _view != null)
                    {
                        object v = _view.GetValue(m);
                        if (_viewX == null)
                        {
                            _viewX = v.GetType().GetField("X");
                            _viewY = v.GetType().GetField("Y");
                        }
                        _eye = new Vector2((float)_viewX.GetValue(v), (float)_viewY.GetValue(v));
                        return _eye;
                    }
                }
                catch
                {
                    // (falls back to whom it possesses)
                }
                Actor h = Host;
                _eye = h != null ? h.current_position : Vector2.zero;
                return _eye;
            }
        }

        /// <summary>Close enough to the eye of the 3D view for its effects to be worth drawing.</summary>
        public static bool InSight(Vector2 p)
        {
            return (p - Eye).sqrMagnitude < 48f * 48f;
        }

        /// <summary>One of Worldfall's menus is open over the 3D view.</summary>
        public static bool MenuOpen
        {
            get
            {
                object m = Mod;
                try
                {
                    return m != null && _anyMenu != null && (bool)_anyMenu.GetValue(m);
                }
                catch
                {
                    return false;
                }
            }
        }

        /// <summary>The creature the player possesses (null: none).</summary>
        public static Actor Host
        {
            get
            {
                object m = Mod;
                try
                {
                    return m != null && _host != null ? _host.GetValue(m) as Actor : null;
                }
                catch
                {
                    return null;
                }
            }
        }

        /// <summary>A member of Worldfall's mod object by name (public or internal), for the overlay.</summary>
        internal static MemberInfo Member(string name)
        {
            Look();
            if (_type == null)
            {
                return null;
            }
            const BindingFlags f = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            return (MemberInfo)_type.GetProperty(name, f) ?? _type.GetField(name, f);
        }

        [SakugaInit]
        private static void Init()
        {
            // dev: "watch3d [tiles]" stands an onlooker that many tiles west of the performer, facing it, and
            // possesses it (Worldfall then dives into its eyes); "unwatch3d" lets go
            Dev.Commands["watch3d"] = args =>
            {
                Actor p = Dev.Performer;
                if (p == null || World.world == null)
                {
                    Dev.Log("watch3d: no performer");
                    return;
                }
                float d = Dev.ArgF(args, 1, 6f);
                WorldTile t = Combat.TileAt(p.current_position + new Vector2(-d, 0f));
                Actor o = t != null ? World.world.units.spawnNewUnit("human", t, false, false, 0f, null, false, true) : null;
                if (o == null)
                {
                    Dev.Log("watch3d: no onlooker");
                    return;
                }
                Kingdom neutral = World.world.kingdoms_wild.get("neutral_animals");
                if (neutral != null)
                {
                    o.setKingdom(neutral);   // (nobody's foe: it only watches)
                }
                o.flip = false;
                ControllableUnit.setControllableCreature(o);
                Dev.Log("watch3d: " + o.getName() + " watches from " + d + " tiles; Worldfall present " + Present);
            };
            Dev.Commands["unwatch3d"] = args =>
            {
                ControllableUnit.clear();
                Dev.Log("unwatch3d");
            };
            Dev.Commands["view3d"] = args => Dev.Log("3D view active " + Active + ", eye " + Eye + ", host " + (Host != null ? Host.getName() : "none"));
        }

        private static void Look()
        {
            if (_looked)
            {
                return;
            }
            _looked = true;
            try
            {
                foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
                {
                    string n = asm.GetName().Name;
                    if (n != "Worldfall" && n.IndexOf("Worldfall", StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        continue;
                    }
                    Type t = asm.GetType("FirstPerson.WorldBoxMod", false);
                    if (t != null)
                    {
                        _type = t;
                        break;
                    }
                }
                if (_type == null)
                {
                    return;
                }
                const BindingFlags inst = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                _instance = _type.GetProperty("Instance", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                _isFirstPerson = _type.GetProperty("IsFirstPerson", inst);
                _diving = _type.GetProperty("Diving", inst);
                _host = _type.GetProperty("Host", inst);
                _anyMenu = _type.GetProperty("AnyMenuOpen", inst);
                _godShown = _type.GetProperty("GodShown", inst);
                _view = _type.GetProperty("View", inst);
                Debug.Log("[Sakuga] Worldfall found: 3D view support on" + (_instance == null || _isFirstPerson == null ? " (partly: its members changed)" : ""));
            }
            catch (Exception e)
            {
                _type = null;
                Debug.LogWarning("[Sakuga] Worldfall lookup: " + e.Message);
            }
        }
    }
}
