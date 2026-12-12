# 05 — Modding paths, publishing, and the community gate

> **Scope:** the five ways to mod WorldBox, the tools each needs, how a finished mod
> gets in front of players, and how the `Modder` role is obtained.
>
> **Date of pass:** 2026-11-10.
>
> **Relationship to the rest of the corpus:** `01-nml-api.md`, `02-game-api.md` and
> `references/` document *the NML path in depth*. This document covers the *other*
> paths, the publishing pipeline, and the places where the public guides disagree
> with the live assembly.

---

## 0. Headline finding

**The two most-read community guides for WorldBox modding contain API calls that do
not compile against the current build.** Both are still online, still linked, and
still the top search result for their topic.

| Guide | Stale member | Correct member |
|---|---|---|
| Official wiki, native modding | `AssetManager.unitStats` | `AssetManager.actor_library` |
| Official wiki, native modding | `AssetManager.unitStats.get("unit_human")` | `AssetManager.actor_library.get("human")` |
| Official wiki, native modding | `giantTrait.baseStats.scale = 0.5f` | `giantTrait.base_stats["scale"] = 0.5f` |

This is not a criticism of the guides — they were accurate against the build they
targeted. It is the strongest possible argument for this corpus existing: **a member
name that is not verified against the live assembly is a coin flip.**

Full evidence in §4.

---

## 1. Source inventory

Everything below was fetched on 2026-11-10 unless noted.

### 1.1 Learning C#

| Source | Type | Contributes |
|---|---|---|
| <https://www.w3schools.com/cs/index.php> | Reference site | C# fundamentals. The NML tutorial's own "People" section names this as "the most basic CSharp knowledge" and pairs it with <https://www.w3schools.com/git/> for Git |
| <https://www.w3schools.com/git/> | Reference site | Basic Git usage — also a community prerequisite |

Target framework for every path is **.NET Framework 4.8** (`net48`), not modern .NET.
The official example project uses `LangVersion 11` and `AllowUnsafeBlocks`.

### 1.2 Making NML mods

| Source | Type | Contributes |
|---|---|---|
| <https://worldboxopenmods.gitbook.io/mod-tutorial-en/make-mod/start> | GitBook, official (WorldBoxOpenMods) | Environment, code editors, decompilers, asset tools, debugging tools, "People" section. **Last updated 2024-02-19** |
| <https://worldboxopenmods.gitbook.io/mod-tutorial-en/make-mod/createmod> | GitBook | The two ways to create a mod: from the ModTemplate, or from an empty folder with `mod.json` + `Main.cs`. IDE setup, `.NET Framework 4.8` |
| <https://worldboxopenmods.gitbook.io/mod-tutorial-en/make-mod/bepinex> | GitBook | NML↔BepInEx recognition rules, the four assembly attributes, plugin folder layout |
| <https://worldboxopenmods.gitbook.io/mod-tutorial-en/packed/basicmod> | GitBook | `BasicMod` vs `IMod`, `Locales/` auto-load, `default_config.json`, CSV localisation |
| <https://worldboxopenmods.gitbook.io/mod-tutorial-en/llms.txt> | GitBook index | The complete documentation index — use it to discover further pages |
| <https://github.com/WorldBoxOpenMods/ModExample/> | GitHub repo, official (MIT) | The canonical example project. A **`.csproj`/`.sln`**, not a loose source folder |

**The GitBook is the highest-quality public NML documentation.** It publishes a
Markdown version of every page — append `.md` to any page URL — and a full index at
`/llms.txt`. Both were used to fetch it cleanly.

#### The `ModExample` layout

```
ExampleMod/
├── ExampleMod.csproj / ExampleMod.sln    net48, LangVersion 11, AllowUnsafeBlocks
├── ExampleModCode.cs
├── content/            ExampleTraits.cs, ExampleGodPowers.cs, ExampleItems.cs,
│                       ExampleActorOverrideSprite.cs, ExampleEventHandlers.cs,
│                       ExampleNameGenerators.cs, ExampleActions.cs, handlers/
├── ui/                 ExampleTab.cs, prefabs/SimpleText.cs, windows/
├── Locales/            en.json, cz.json, items_lang.csv, worldlog_lang.csv
├── GameResources/      actors/races/items/…, ui/icons/items/…
├── additional_resources/ name_generators/items.json
├── default_config.json
├── mod.json            name, author, version, description, iconPath, Dependencies
├── icon.png
└── LICENSE
```

Its `mod.json` has **no `GUID`** field — the packed form does not need one, because
there is no runtime compile keyed off the mod id.

Its `.csproj` references the live install by relative path:

```xml
<Reference Include="NeoModLoader">
  <HintPath>..\..\worldbox_Data\StreamingAssets\mods\NeoModLoader.dll</HintPath>
</Reference>
<Reference Include="Assembly-CSharp">
  <HintPath>..\..\worldbox_Data\StreamingAssets\mods\NML\Assembly-CSharp-Publicized.dll</HintPath>
</Reference>
```

⚠️ Those `..\..\` paths assume the project sits **inside** the game folder. Copy the
file as a reference for *which* assemblies to reference, not verbatim.

### 1.3 Making NCMS mods

| Source | Type | Contributes |
|---|---|---|
| <https://gamebanana.com/tuts/16266> | GameBanana tutorial | *"Your guide to Modding"* by **AdinizWarcraft**, published 2023-06-20, modified 2023-06-22. GameBanana WorldBox game id **11196**, category **Mods** |

The body is rendered client-side, so only the metadata and the surrounding guide
context were machine-readable at fetch time. The concepts it teaches — the mod
folder concept, localisation, the mod.json shape — are the same concepts NML kept.

**NCMS was officially discontinued by its own creator**, with the stated reason that
NML is better than NCMS. NML runs NCMS mods, so there is no authoring case for it.

### 1.4 Making BepInEx mods

| Source | Type | Contributes |
|---|---|---|
| <https://steamcommunity.com/sharedfiles/filedetails/?id=2106187116> | Steam Workshop guide | BepInEx modding walkthrough. **Not machine-readable at fetch time** — Steam returned HTTP 429 (rate-limited) to the fetch. Content summarised from the official wiki and the GitBook instead; the guide's URL is recorded as a source but its body is **unverified** |
| <https://the-official-worldbox-wiki.fandom.com/wiki/Modding> | Official wiki | BepInEx as one of the three official mod-loader types; install paths; sprite extraction tools |
| <https://worldbox.fandom.com/ru/wiki/Моддинг> | Russian wiki | Pins **BepInEx 5.4.23.2** and warns "not 6.0.0-pre.1". The English official wiki still points at **5.4.21** |
| <https://worldboxopenmods.gitbook.io/mod-tutorial-en/make-mod/bepinex> | GitBook | The NML↔BepInEx bridge (verified, see below) |

Verified BepInEx facts (from the GitBook and the two wikis, which agree):

- Install the Windows archive `BepInEx_x64_5.4.23.2.zip` into the **game root**;
  expect `BepInEx\`, `winhttp.dll`, `doorstop_config.ini`, `changelog.txt` next to
  `worldbox.exe`. macOS uses the `_unix` build and edits `run_bepinex.sh`.
- After the first launch, `BepInEx\plugins\` must exist.
- Set `HideManagerGameObject = true` under `[Chainloader]` in
  `BepInEx\config\BepInEx.cfg` so Unity cleanup cannot silently kill a plugin.
- **NML does not load BepInEx.** NML *recognises* a BepInEx mod, links it to the local
  BepInEx `plugins` folder, and installs BepInEx automatically if it is missing.
- For NML to recognise it, the assembly must carry `AssemblyTitleAttribute` (name),
  `AssemblyCompanyAttribute` (author), `AssemblyVersionAttribute` (version),
  `AssemblyDescriptionAttribute` (description).
- Folder shape must be `BepInEx/plugins/<ModFolder>/` containing the single main DLL,
  `icon.png`, other non-DLL files, and other folders.
- **A DLL is recognised as a mod only when it references `Assembly-CSharp.dll`.**

### 1.5 Making native mods

| Source | Type | Contributes |
|---|---|---|
| <https://the-official-worldbox-wiki.fandom.com/wiki/How_to_make_mods_(native_modding_system)> | Official wiki | The vanilla modding system. Article id 618, revision 11600, word count 1123, categories *Technical Help* and *Modding* |

The mechanism (extracted from the page's own metadata):

> Download Visual Studio Community 2019, select **.NET desktop development**, and
> check the **.NET Framework 4.6.1 / 4.6.2 / 4.7 / 4.7.1 / 4.8** development tools.

Verified from the wiki page content:

- Project type is **Class library (.NET Framework)** — *not* "Class library (.NET Core)".
- Project name = namespace = output DLL name, CamelCase, no spaces.
- References: `Assembly-CSharp.dll`, `UnityEngine.dll`, `UnityEngine.CoreModule.dll`,
  copied out of `worldbox_Data\Managed\` into a `Libs\` folder in the project.
- The entry class **must be named `WorldBoxMod`** and derive from `MonoBehaviour` —
  the vanilla modding system looks for that exact class name. Do not rename it.
- Gate on `Config.gameLoaded` inside `Update()`; do the real work once.
- Build, then copy the `.dll` into `worldbox_Data\StreamingAssets\Mods\`.
  If nothing changes, run the game **as administrator**.
- **Do not rename the `.dll`.**

### 1.6 The modding-box guide

| Source | Type | Contributes |
|---|---|---|
| <https://markamibox.github.io/worldbox-modding-box/> | Static site | "A modern-Box guide and tools for making WorldBox mods" — by **MarkamiBox**. Traces itself against **NML 1.2.0.1** and **WorldBox 0.51.2 build 719**, i.e. the same versions this corpus was verified against |

This is the most complete modern public guide, and its raw Markdown sources are on
GitHub — already indexed in `references/sources.md` §2 (the `MarkamiBox/worldbox-modding-box`
`src/content/en/nml/*.md` and `toolbox/*.md` rows). It also carries the
`bepinex-modding` and `bepinex-publishing` pages.

The published site is a JavaScript SPA, so the page body is not in the fetched HTML;
the GitHub raw sources are the citable form and are already covered.

### 1.7 Uploading a mod on GameBanana

| Source | Type | Contributes |
|---|---|---|
| <https://gamebanana.com/posts/9625612> | GameBanana post | A post in GameBanana question **20954** ("How To I Publish A Mod"), by **Amaruq** |

The load-bearing detail, stated by the source:

> ⚠️ When uploading a mod for WorldBox, select **"WorldBox"** as your game — not the
> example game used in the guide.

Following the walkthrough literally files the mod under the wrong game, and it never
appears in the WorldBox mod listings. WorldBox's GameBanana game id is **11196**,
category **Mods**.

### 1.8 Receiving the modder role

From the same community guide as §1.7:

> DM a mod manager (<@546194587920760853> or <@298119061320237056> or
> <@497810906277871616> as of writing this message) with a link to a mod you've made
> and published on GameBanana, asking for the role and saying why you want it. Within
> a few days, you'll receive feedback on whether you're eligible to receive the role
> and why.

Three observations:

1. **GameBanana publication is the gate.** The role request requires a published mod
   link, so "publish first, then ask" is the order — not parallel.
2. **The request must carry a reason**, not just a link.
3. **The Discord IDs are point-in-time.** They are recorded here as the source states
   them ("as of writing this message"); resolve the handles if the IDs no longer work.

---

## 2. The five paths, as the community actually classifies them

The Russian wiki lays out the taxonomy most completely; the official English wiki
names the three official loader types.

| Path | Ships | Lands in | Loader needed | Status |
|---|---|---|---|---|
| **NML** (NeoModLoader) | source, or packed `.dll` | `worldbox_Data\StreamingAssets\mods\` + `worldbox\Mods\` | Yes | **Maintained. Default.** |
| **BepInEx** | compiled `.dll` | `worldbox\BepInEx\plugins\` | Yes | Maintained, v5.x |
| **Native** (vanilla) | one `.dll` | `worldbox_Data\StreamingAssets\Mods\` | No | Works; no toolchain |
| **NCMS** | folder / `.zip` / `.mod` | `worldbox\Mods\` | NCMS | **Discontinued** by its creator; NML runs these mods |
| **Assembly-CSharp replacement** | overwrites the game's DLLs | game folder | No | Actively discouraged |

On the fifth row, the community guidance is unambiguous: overwriting
`Assembly-CSharp.dll` "guarantees to break at the slightest game update", and such
mods are "completely incompatible with each other". Back up the originals; never do
this for an ordinary mod.

---

## 3. NML's two flavours

The skill's scripts target the **source-compiled** form. The official example repo
ships the **packed project** form. Both are legitimate.

| | Source-compiled | Packed project |
|---|---|---|
| What the player gets | `mod.json` + `Code\*.cs` | a built `.dll` (+ `mod.json`) |
| `GUID` required | **Yes** — keys the compiled DLL, saved config, dependency symbols | Not needed in the official example |
| Needs an IDE | No | Yes |
| Offline compile guarantee | `scripts/compile-mod.ps1`, ~2 s | The IDE's own build |
| Iteration speed | Fast | Slower |

`BasicMod<T>` — the base class this skill recommends — comes from the packed
documentation but applies to both: it implements `IMod`'s `OnLoad` and calls
`OnModLoad` for you, auto-loads `Locales\`, and provides the `default_config.json`
mechanism.

Localisation conventions confirmed by the packed docs:

- `cz.json` = Simplified Chinese, `en.json` = English, `ch.json` = Traditional Chinese.
- `.json` is a flat `{"key":"value"}` map.
- `.csv` is also accepted, with a header row `key,cz,en,ch`; the filename does not matter.

---

## 4. ⚠️ Verified API discrepancies

Every claim in this section was checked against
`<repo-root>/research/evidence/eval-baseline/api/game-api-full.txt` — the type/IL catalog
extracted from the live `Assembly-CSharp-Publicized.dll`.

### 4.1 `AssetManager.unitStats` does not exist

The official native guide writes:

```csharp
var human = AssetManager.unitStats.get("unit_human");
```

Searching the live assembly for `unitStats` returns only:

```
METHOD System.Void setUnitStatsDirty()
=== TYPE UnitStatsElement : UnitElement
```

Neither is an `AssetManager` library. The species library is:

```
=== TYPE AssetManager
    FIELD ActorAssetLibrary actor_library [static]
```

The correct call is `AssetManager.actor_library.get("human")` — the actor id is
`human`, not `unit_human`.

### 4.2 `baseStats.scale` does not exist

The same guide writes:

```csharp
var giantTrait = AssetManager.traits.get("giant");
giantTrait.baseStats.scale = 0.50f;
```

Two errors. The field on the asset is snake_case:

```
=== TYPE BaseUnlockableAsset : Asset
    FIELD BaseStats base_stats
```

and `BaseStats` has **no typed `scale` field** — it is a dictionary-like container:

```
=== TYPE BaseStats : System.Object
    FIELD System.Collections.Generic.Dictionary`2<System.String,BaseStatsContainer> _stats_dict
    PROP System.Single Item { get; set; }
    METHOD System.Single get(System.String pID)
    METHOD System.Void set(System.String pID, System.Single pAmount)
```

So the working form is:

```csharp
giantTrait.base_stats["scale"] = 0.50f;     // indexer
// equivalently:
giantTrait.base_stats.set("scale", 0.50f);
```

This matches what `references/game-api.md` §3 already documents — `base_stats` is a
dictionary of stat id → value, and `multiplier_*` entries are percentages.

### 4.3 `traits.Add(...)` is correct

```
=== TYPE ActorAsset
    FIELD System.Collections.Generic.List`1<System.String> traits
```

`human.traits.Add("giant")` from the guide is valid as written.

### 4.4 What this means

Two of the four lines in the official native guide's flagship example do not
compile. A reader who trusted the guide would hit `CS0117`/`CS1061` and have no
idea the API had moved.

The general rule this corpus already encodes — **no member name in a mod is trusted
until it is read out of the live assembly** — applies to *guides*, not just to
hallucinations. That is the single most portable lesson of this pass.

---

## 5. Publishing pipeline

### 5.1 Steam Workshop — from inside the game

Upload from the game: it "provides a basic guarantee that your mod works".

**The gesture:** click the mod icon **eight times exactly**, interval **under 1 second**,
then wait **3 seconds**. An upload window appears.

| Field | Value |
|---|---|
| Top | `fileID` — **empty** on first upload; later, the id from the item's Workshop URL |
| Bottom | changelog (may be empty; editable on the item page) |

**Three authentication routes:**

| Route | Requirement | Result |
|---|---|---|
| Discord | the **`Modder`** role on the official WorldBox Discord | Verified Workshop upload |
| GitHub Organization | join **`WorldBoxOpenMods`**, email **<wbopenmods@gmail.com>**, subject `WorldBoxOpenMods`, body = your GitHub username, attach the mod. Up to **one week** | Verified Workshop upload |
| Skip Authentication | none | Tagged **`Unverified Mods`** |

Steam app id: **1206560**.

### 5.2 GameBanana

Post-then-comment site; the busiest WorldBox modding hub. Game id **11196**, category
**Mods**. Publish here **first** — the modder-role request requires a published
GameBanana link.

⚠️ **Select "WorldBox" as the game**, not the example game in the walkthrough.

### 5.3 GitHub

Source repository. Not a player-facing distribution channel, but the `RepoUrl` field
in `mod.json` and the mod's website field point at it.

---

## 6. Recommended learning order

Assembled from the sources above, in the order they imply:

1. **C# basics** — <https://www.w3schools.com/cs/index.php>. The community's own
   recommendation.
2. **Git basics** — <https://www.w3schools.com/git/>.
3. **Read the game** — ILSpy for readable decompiled code and `.pdb` export; dnSpy for
   the nicer UI and for seeing the IL index directly. Both are recommended, for
   different strengths.
4. **Assets** — AssetRipper exports the game as a Unity project.
5. **Runtime inspection** — UnityExplorer, a BepInEx plugin.
6. **Pick a path** — NML by default; BepInEx or native only for a real reason.
7. **Ship it** — GameBanana, then the Steam Workshop, then ask for the `Modder` role.

---

## 7. How to re-verify this document

| Claim | Re-verify with |
|---|---|
| A member name exists / does not exist | grep `<repo-root>/research/evidence/eval-baseline/api/game-api-full.txt` for the type, e.g. `=== TYPE AssetManager` and `=== TYPE BaseStats` |
| The NML revision in use | `worldbox_Data\StreamingAssets\mods\NML\commit` |
| The GitBook content | append `.md` to any page URL; index at `/llms.txt` |
| The `ModExample` layout | <https://api.github.com/repos/WorldBoxOpenMods/ModExample/git/trees/master?recursive=1> |
| GameBanana game id | <https://gamebanana.com/games/11196> |

**Not verified in this pass:** the Steam guide `id=2106187116` (HTTP 429 on fetch) and
the GameBanana tutorial/post bodies (client-side rendered — metadata only). Both are
recorded as sources; their bodies should be confirmed in a browser before being
treated as authoritative.

---

## 8. Sources

| URL | Type | Rating |
|---|---|---|
| https://www.w3schools.com/cs/index.php | Learning C# | 3 |
| https://www.w3schools.com/git/ | Learning Git | 3 |
| https://worldboxopenmods.gitbook.io/mod-tutorial-en/make-mod/start | NML — environment, tools | 5 |
| https://worldboxopenmods.gitbook.io/mod-tutorial-en/make-mod/createmod | NML — creating a mod | 5 |
| https://worldboxopenmods.gitbook.io/mod-tutorial-en/make-mod/bepinex | NML↔BepInEx bridge | 5 |
| https://worldboxopenmods.gitbook.io/mod-tutorial-en/packed/basicmod | NML — BasicMod, locales, config | 4 |
| https://worldboxopenmods.gitbook.io/mod-tutorial-en/llms.txt | NML — full doc index | 4 |
| https://github.com/WorldBoxOpenMods/ModExample/ | NML — canonical example project | 5 |
| https://gamebanana.com/tuts/16266 | NCMS — legacy guide | 2 |
| https://steamcommunity.com/sharedfiles/filedetails/?id=2106187116 | BepInEx — Steam guide | 2 (body unverified) |
| https://the-official-worldbox-wiki.fandom.com/wiki/How_to_make_mods_(native_modding_system) | Native — official guide | 3 (stale API names) |
| https://the-official-worldbox-wiki.fandom.com/wiki/Modding | The three loader types | 4 |
| https://worldbox.fandom.com/ru/wiki/Моддинг | Six-way taxonomy, pinned BepInEx version | 3 |
| https://markamibox.github.io/worldbox-modding-box/ | The modern-box guide | 5 |
| https://gamebanana.com/posts/9625612 | Publishing — "select WorldBox as your game" | 4 |
| https://gamebanana.com/games/11196 | GameBanana WorldBox hub | 3 |
| https://steamcommunity.com/app/1206560/workshop/ | Steam Workshop — app id 1206560 | 5 |
