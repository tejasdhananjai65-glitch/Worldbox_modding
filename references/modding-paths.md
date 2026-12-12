# Modding paths

WorldBox has **five** ways to add a mod. They are not interchangeable, and picking
the wrong one is the most common reason a mod "doesn't load".

This reference exists because the agent's default assumption — "everything is NML" —
is wrong for a meaningful minority of requests, and because the two most-read
community guides describe **older API names that no longer compile**.

---

## 1. Pick the path first

| Path | What you ship | Install target | Difficulty | Use when |
|---|---|---|---|---|
| **NML** (NeoModLoader) | **Source** (`.cs` + `mod.json`) or a packed `.dll` | `worldbox_Data\StreamingAssets\mods\` (loader) + `worldbox\Mods\` (your mod) | Low | **Default.** Traits, items, god powers, buildings, biomes, UI tabs, localisation |
| **BepInEx** | Compiled `.dll` plugin | `worldbox\BepInEx\plugins\` | High | Dev tools, overlays, engine-level hooks, code that must run **before** the game initialises |
| **Native** (vanilla) | One `.dll` | `worldbox_Data\StreamingAssets\mods\` | Medium | No loader available; small self-contained mods; experts writing their own loader |
| **NCMS** (legacy) | Folder / `.zip` / `.mod` | `worldbox\Mods\` | Very low | **Playing** an old NCMS-only mod. Never for new work |
| **Assembly-CSharp replacement** | Overwrite the game's own DLLs | Game folder | Low to make, **highest to maintain** | Never for a normal mod |

**NCMS is dead.** It was "officially discontinued by its own creator because NML is
better than NCMS". NML *runs* NCMS mods, so there is never a reason to author for it.

**NML and BepInEx coexist.** NML does not load BepInEx — it *recognises* a BepInEx
mod and links it to your local BepInEx `plugins` folder, and it installs BepInEx
automatically if it is missing. A BepInEx plugin is only recognised as a mod when
it references `Assembly-CSharp.dll`.

### Assembly-CSharp replacement is a trap

Overwriting the game's `Assembly-CSharp.dll` "guarantees to break at the slightest
game update", and mods of this type are "completely incompatible with each other".
Back up the originals if you ever do it. For a normal mod, never.

---

## 2. NML has two flavours

Both are legitimate; they differ in what you hand the player.

### 2a. Source-compiled (what this skill's scripts target)

```
<ModFolder>/
├── mod.json      required — without it NML skips the folder silently
├── Code/         all .cs sources
├── Locales/      en.json etc — auto-loaded only if the class implements ILocalizable
└── GameResources/ PNGs patched into the game's Resources tree
```

NML compiles the source **at game startup** with an embedded Roslyn 4.9.2. Mod authors
ship source, not DLLs. `scripts/compile-mod.ps1` checks this offline in ~2 s.

### 2b. Packed project (.csproj → .dll)

The official `ModExample` repository ships a **Visual Studio project**, not a loose
source folder:

```
ExampleMod/
├── ExampleMod.csproj      net48, LangVersion 11, AllowUnsafeBlocks
├── ExampleMod.sln
├── ExampleModCode.cs
├── content/               ExampleTraits.cs, ExampleGodPowers.cs, ExampleItems.cs, ...
├── ui/                    ExampleTab.cs, windows/, prefabs/
├── Locales/               en.json, cz.json, items_lang.csv, worldlog_lang.csv
├── GameResources/         actors/races/items/..., ui/icons/items/...
├── additional_resources/  name_generators/
├── default_config.json
├── mod.json
└── icon.png
```

Reference `HintPath`s point at the live install:

```xml
<Reference Include="NeoModLoader">
  <HintPath>..\..\worldbox_Data\StreamingAssets\mods\NeoModLoader.dll</HintPath>
</Reference>
<Reference Include="Assembly-CSharp">
  <HintPath>..\..\worldbox_Data\StreamingAssets\mods\NML\Assembly-CSharp-Publicized.dll</HintPath>
</Reference>
```

⚠️ Copy `ExampleMod.csproj` as a *reference for which references to add*, not verbatim.
The relative `..\..\` paths assume the project sits inside the game folder.

**When to use packed:** you want a real IDE with IntelliSense, or you are shipping a
binary rather than source. **When to use source-compiled:** faster iteration, no IDE
setup, and `compile-mod.ps1` gives you the same compile guarantee offline.

---

## 3. ⚠️ The native path uses a DIFFERENT API surface

This is the single most important cross-reference in this skill.

The **native** path compiles against the raw game assembly. The **NML** path compiles
against `Assembly-CSharp-Publicized.dll`. Both are the same game API — but community
guides written for older builds use names that **no longer exist**.

The official wiki's native guide
([`How to make mods (native modding system)`](https://the-official-worldbox-wiki.fandom.com/wiki/How_to_make_mods_(native_modding_system)))
contains this sample:

```csharp
var giantTrait = AssetManager.traits.get("giant");
giantTrait.baseStats.scale = 0.50f;              // default is 0.05f

var human = AssetManager.unitStats.get("unit_human");
human.traits.Add("giant");
```

**Two of those four lines do not compile against the current build.** Checked against
the live assembly:

| Guide writes | Reality | Evidence |
|---|---|---|
| `AssetManager.unitStats` | **Does not exist.** The species library is `AssetManager.actor_library` (`FIELD ActorAssetLibrary actor_library [static]`). The only `unitStats` hits in the assembly are `setUnitStatsDirty()` and the UI type `UnitStatsElement`. | `game-api-full.txt` |
| `unit_human` | The actor id is **`human`** — `AssetManager.actor_library.get("human")` | `game-api-full.txt` |
| `giantTrait.baseStats.scale = 0.5f` | The field is **`base_stats`** (snake_case, `FIELD BaseStats base_stats`), and `BaseStats` has **no typed `scale` field** — only an indexer (`PROP System.Single Item { get; set; }`) plus `get(String)` / `set(String, Single)` | `game-api-full.txt` |
| `human.traits.Add("giant")` | ✅ **Correct.** `ActorAsset.traits` is `List<string>` | `game-api-full.txt` |

The corrected native form:

```csharp
var giantTrait = AssetManager.traits.get("giant");
giantTrait.base_stats["scale"] = 0.50f;          // indexer, not a field

var human = AssetManager.actor_library.get("human");
human.traits.Add("giant");
```

**Rule: whatever the source, verify the member name against
`references/game-api.md` before writing it.** The same rule already applies to the
`AssetManager.actor_assets` / `powers_tab` / `races` names that do not exist.

### Native path requirements (from the official guide)

- Visual Studio Community 2019, workload **.NET desktop development**, with the
  .NET Framework 4.6.1 / 4.6.2 / 4.7 / 4.7.1 / 4.8 targeting packs.
- Project type: **Class library (.NET Framework)**. Not "Class library (.NET Core)".
- Project name = namespace = output DLL name. **CamelCase, no spaces.**
- References: `Assembly-CSharp.dll`, `UnityEngine.dll`, `UnityEngine.CoreModule.dll`
  copied out of `worldbox_Data\Managed\` into a `Libs\` folder in the project.
- The entry class **must be named `WorldBoxMod` and derive from `MonoBehaviour`** —
  the vanilla modding system looks for that exact name. Do not rename it.
- Gate your work on `Config.gameLoaded` inside `Update()`; do the real work once.

```csharp
using UnityEngine;

namespace ExampleMod
{
    public class WorldBoxMod : MonoBehaviour
    {
        static bool initialized = false;

        void Update()
        {
            if (!Config.gameLoaded) return;
            if (!initialized) { init(); initialized = true; }
        }

        void init()
        {
            var giantTrait = AssetManager.traits.get("giant");
            giantTrait.base_stats["scale"] = 0.50f;
        }
    }
}
```

- Build → copy the `.dll` → `worldbox_Data\StreamingAssets\Mods\`.
  If nothing changes, run the game **as administrator**.
- **Do not rename the `.dll`.**

---

## 4. BepInEx

- Version: **BepInEx 5 (Mono x64)**. The Russian wiki pins **v5.4.23.2** and warns
  explicitly "not 6.0.0-pre.1". The English official wiki still points at **5.4.21**.
- Windows archive `BepInEx_x64_5.4.23.2.zip` extracts to the **game root** — expect
  `BepInEx\`, `winhttp.dll`, `doorstop_config.ini` and `changelog.txt` next to
  `worldbox.exe`. On macOS use the `_unix` build and edit `run_bepinex.sh`.
- After the first launch `BepInEx\plugins\` must exist. If it does not, the install
  went wrong.
- Set `HideManagerGameObject = true` under `[Chainloader]` in `BepInEx\config\BepInEx.cfg`
  so Unity cleanup cannot silently kill your plugin.
- For NML to *recognise* a BepInEx mod, the assembly must carry these attributes:

  | Attribute | Carries |
  |---|---|
  | `AssemblyTitleAttribute` | mod name |
  | `AssemblyCompanyAttribute` | mod author |
  | `AssemblyVersionAttribute` | mod version |
  | `AssemblyDescriptionAttribute` | mod description |

  and the folder layout must be:

  ```
  BepInEx/plugins/<ModFolder>/
  ├── The only main DLL file
  ├── icon.png            (mod icon)
  ├── other non-DLL files
  └── other folders
  ```

- A DLL is recognised as a mod **only when it references `Assembly-CSharp.dll`**.
- For debugging, enable `Logging.Console` in `BepInEx\config\BepInEx.cfg` — the game's
  built-in console is not usable for this.

---

## 5. Toolchain

| Tool | Job |
|---|---|
| **ILSpy** | Readable decompiled code, and exports symbolic files (`.pdb`) |
| **dnSpy** | Nicer UI than ILSpy — buttons highlight on hover, and the IL view shows the index directly. **Also the tool that can edit and save a DLL in place.** |
| **dotPeek** (JetBrains) | Another decompiler the native guide recommends |
| **AssetRipper** | Exports the game as a Unity project |
| **UnityExplorer** | A BepInEx plugin for inspecting the live scene at runtime |
| **Rider** (paid, free for students / open source) → **Visual Studio Community** → **VS Code** → **Notepad** | Editor, in the community's order of preference |

**Both ILSpy and dnSpy are recommended** — they have different strengths.

---

## 6. Learning C#

The language used to mod WorldBox is **C#**. The community's own pointer
(the NML tutorial's "People" section) is
[W3Schools C#](https://www.w3schools.com/cs/index.php), described as
"the most basic CSharp knowledge", alongside
[W3Schools Git](https://www.w3schools.com/git/) for basic Git usage.

Two things worth knowing before starting:

- The target framework is **.NET Framework 4.8** (`net48`) — not .NET 6/7/8.
  `LangVersion 11` is what the official example uses.
- The game assembly is **Beebyte-obfuscated**. The *original* `Assembly-CSharp.dll`
  under `worldbox_Data\Managed\` is obfuscated; NML ships
  `Assembly-CSharp-Publicized.dll` (de-obfuscated) for you to compile against.

---

## Sources

| URL | Contributed |
|---|---|
| https://worldboxopenmods.gitbook.io/mod-tutorial-en/make-mod/start | Environment, editors, decompilers, tools, "People" section |
| https://worldboxopenmods.gitbook.io/mod-tutorial-en/make-mod/createmod | Creating a mod: template vs. empty folder, `mod.json` + `Main.cs`, IDE setup |
| https://worldboxopenmods.gitbook.io/mod-tutorial-en/make-mod/bepinex | NML↔BepInEx recognition, assembly attributes, plugin layout |
| https://worldboxopenmods.gitbook.io/mod-tutorial-en/packed/basicmod | `BasicMod`, `Locales/` auto-load, `default_config.json` |
| https://worldboxopenmods.gitbook.io/mod-tutorial-en/llms.txt | Complete GitBook index |
| https://github.com/WorldBoxOpenMods/ModExample/ | The official example project — `.csproj` layout, `content/`, `ui/`, `Locales/` |
| https://www.w3schools.com/cs/index.php | C# fundamentals (the community's recommended starting point) |
| https://the-official-worldbox-wiki.fandom.com/wiki/How_to_make_mods_(native_modding_system) | Native path: VS setup, `WorldBoxMod` class contract, build/install steps |
| https://steamcommunity.com/sharedfiles/filedetails/?id=2106187116 | BepInEx guide (Steam Workshop) |
| https://gamebanana.com/tuts/16266 | Legacy NCMS guide ("Your guide to Modding", AdinizWarcraft, 2023-06-20) |
| https://markamibox.github.io/worldbox-modding-box/ | The "Worldbox Modding-Box" guide — the most complete modern reference |
| https://the-official-worldbox-wiki.fandom.com/wiki/Modding | The three official mod-loader types (NML, BepInEx, Native) |
| https://worldbox.fandom.com/ru/wiki/Моддинг | Russian wiki — the six-way taxonomy, pinned BepInEx version |
