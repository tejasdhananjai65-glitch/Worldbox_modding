using System.Collections.Generic;
using FMOD.Studio;
using FMODUnity;
using UnityEngine;

namespace Sakuga
{
    /// <summary>
    /// Every sound the mod plays. Only the game's one-shots (hits, punches, impacts, explosions,
    /// whooshes) are played. The game's power-brush sounds (Powerup, DivineLight, Inspiration, Blessing,
    /// Curse, Fire, HeatRayMelts, WaterBomb...) are LOOPS made to hum while a power is drawn: fired as a
    /// one-shot one never ended (a loud sizzle that built up with every ceremony and charge), and even a
    /// short burst of one is a sizzle or a "woop". They are never played; the moments they marked keep
    /// their pictures and their one-shot impacts.
    /// </summary>
    internal static class Sounds
    {
        private sealed class Info
        {
            public bool Exists;
            public bool OneShot;
            public EventDescription Desc;
        }

        private static readonly Dictionary<string, Info> _info = new Dictionary<string, Info>();

        /// <summary>
        /// Sounds a fight asks for many times a second, and how often (and how loud) they may play:
        /// the whoosh (the game's "spawn" fwoop) rides almost every dash and flow strike, and played
        /// every time it was a "woop, woop, woop" over every fight.
        /// </summary>
        private static readonly Dictionary<string, (float gap, float volume)> Tame = new Dictionary<string, (float, float)>
        {
            ["event:/SFX/UNIQUE/SpawnWhoosh"] = (0.5f, 0.55f),
            ["event:/SFX/HIT/HitGeneric"] = (0.12f, 0.85f),
            ["event:/SFX/OTHER/Punch"] = (0.1f, 0.85f),
        };

        /// <summary>The least time between two plays of one sound (anything not tamed).</summary>
        private const float Gap = 0.06f;
        private static readonly Dictionary<string, float> _last = new Dictionary<string, float>();

        // dev: how often each sound was asked for (and how often it was skipped as a loop)
        private static readonly Dictionary<string, int> _asked = new Dictionary<string, int>();
        private static readonly Dictionary<string, int> _peak = new Dictionary<string, int>();
        private static readonly Dictionary<string, int> _thisSecond = new Dictionary<string, int>();
        private static int _second = -1;

        [SakugaInit]
        private static void Init()
        {
            // dev: every sound asked for this session: one-shot or loop (never played), how many times,
            // the most in one second, and how many of it are playing right now
            Dev.Commands["sounds"] = args =>
            {
                foreach (KeyValuePair<string, int> kv in _asked)
                {
                    Info i = Get(kv.Key);
                    int playing = 0;
                    if (i.Exists && i.Desc.getInstanceList(out EventInstance[] list) == FMOD.RESULT.OK && list != null)
                    {
                        foreach (EventInstance e in list)
                        {
                            if (e.isValid() && e.getPlaybackState(out PLAYBACK_STATE st) == FMOD.RESULT.OK && st != PLAYBACK_STATE.STOPPED)
                            {
                                playing++;
                            }
                        }
                    }
                    _peak.TryGetValue(kv.Key, out int peak);
                    _playedN.TryGetValue(kv.Key, out int played);
                    Dev.Log("sound " + kv.Key + ": " + (!i.Exists ? "missing" : i.OneShot ? "one-shot" : "LOOP (skipped)") + ", asked " + kv.Value
                        + " (peak " + peak + "/s), played " + played + ", PLAYING " + playing);
                }
                Dev.Log("sounds: " + _asked.Count + " kinds asked for");
            };
            // dev: every sound playing in the whole game right now (any bank, whoever started it)
            Dev.Commands["playing"] = args =>
            {
                int total = 0;
                try
                {
                    RuntimeManager.StudioSystem.getBankList(out Bank[] banks);
                    foreach (Bank bank in banks)
                    {
                        if (bank.getEventList(out EventDescription[] events) != FMOD.RESULT.OK || events == null)
                        {
                            continue;
                        }
                        foreach (EventDescription d in events)
                        {
                            if (d.getInstanceList(out EventInstance[] list) != FMOD.RESULT.OK || list == null || list.Length == 0)
                            {
                                continue;
                            }
                            int playing = 0;
                            foreach (EventInstance e in list)
                            {
                                if (e.isValid() && e.getPlaybackState(out PLAYBACK_STATE st) == FMOD.RESULT.OK && st != PLAYBACK_STATE.STOPPED)
                                {
                                    playing++;
                                }
                            }
                            if (playing > 0)
                            {
                                d.getPath(out string path);
                                d.isOneshot(out bool one);
                                Dev.Log("playing " + path + " x" + playing + (one ? "" : " (LOOP)"));
                                total += playing;
                            }
                        }
                    }
                }
                catch (System.Exception e)
                {
                    Dev.Log("playing: " + e.Message);
                }
                Dev.Log("playing: " + total + " sounds");
            };
            // dev: "clickpower id" clicks the performer with a god power, as the player does (the tab's buttons)
            Dev.Commands["clickpower"] = args =>
            {
                Actor p = Dev.Performer;
                GodPower power = AssetManager.powers.get(Dev.Arg(args, 1, Powers.MakePower + "novice"));
                if (p == null || power == null)
                {
                    Dev.Log("clickpower: no performer or no power " + Dev.Arg(args, 1, ""));
                    return;
                }
                bool done = power.click_action != null && power.click_action(p.current_tile, power.id);
                Dev.Log("clickpower " + power.id + " on " + p.asset.id + "#" + p.Sid() + ": " + done);
            };
            Dev.Commands["pause"] = args =>
            {
                Config.paused = Dev.Arg(args, 1, "on") == "on";
                Dev.Log("paused " + Config.paused);
            };
            Dev.Commands["soundsreset"] = args =>
            {
                _asked.Clear();
                _playedN.Clear();
                _peak.Clear();
                _thisSecond.Clear();
                Dev.Log("sound counts reset");
            };
        }

        /// <summary>Plays a one-shot sound at a tile (only where the camera can see, like the game's own).</summary>
        public static void Play(string id, WorldTile tile)
        {
            if (string.IsNullOrEmpty(id) || tile == null || !MusicBox.sounds_on)
            {
                return;
            }
            if (Dev.On)
            {
                Count(id);
            }
            Info info = Get(id);
            if (!info.Exists || !info.OneShot)
            {
                return;   // a power-brush loop: never as a cue
            }
            if (tile.zone == null || !tile.zone.visible)
            {
                return;
            }
            float gap = Gap, volume = 1f;
            if (Tame.TryGetValue(id, out (float gap, float volume) t))
            {
                gap = t.gap;
                volume = t.volume;
            }
            float now = Time.unscaledTime;
            if (_last.TryGetValue(id, out float at) && now - at < gap)
            {
                return;
            }
            _last[id] = now;
            if (Dev.On)
            {
                _playedN.TryGetValue(id, out int n);
                _playedN[id] = n + 1;
            }
            if (volume >= 0.999f)
            {
                MusicBox.playSound(id, tile, false, true);
                return;
            }
            if (info.Desc.createInstance(out EventInstance inst) != FMOD.RESULT.OK)
            {
                return;
            }
            inst.set3DAttributes(new Vector3(tile.pos.x, tile.pos.y, 0f).To3DAttributes());
            inst.setVolume(volume);
            inst.start();
            inst.release();
        }

        private static readonly Dictionary<string, int> _playedN = new Dictionary<string, int>();

        private static void Count(string id)
        {
            int sec = (int)Time.unscaledTime;
            if (sec != _second)
            {
                _second = sec;
                _thisSecond.Clear();
            }
            _asked.TryGetValue(id, out int n);
            _asked[id] = n + 1;
            _thisSecond.TryGetValue(id, out int s);
            _thisSecond[id] = s + 1;
            _peak.TryGetValue(id, out int p);
            if (s + 1 > p)
            {
                _peak[id] = s + 1;
            }
        }

        private static Info Get(string id)
        {
            if (_info.TryGetValue(id, out Info info))
            {
                return info;
            }
            info = new Info();
            try
            {
                if (RuntimeManager.StudioSystem.getEvent(id, out EventDescription desc) == FMOD.RESULT.OK && desc.isValid())
                {
                    info.Exists = true;
                    info.Desc = desc;
                    desc.isOneshot(out bool oneShot);
                    info.OneShot = oneShot;
                }
            }
            catch
            {
                info.Exists = false;
            }
            _info[id] = info;
            return info;
        }
    }
}
