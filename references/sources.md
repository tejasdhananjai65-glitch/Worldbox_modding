# Sources

Every claim in this skill traces to one of the sources below. Nothing here is recalled
from memory — it was read out of the live install or fetched from the web.

---

## 1. Local artifacts (primary — highest authority)

| Path | What it proves |
|---|---|
| `worldbox_Data\StreamingAssets\mods\NML\commit` | The exact NML revision in use. Measured at `02266fe8185d940c4065185de0a117c18975cf09` (1.2.0.1); the live install has since moved to `f6017bdcb6a3cfd4855d634e41b274f013463092` (1.2.1.1), and the API was re-verified against both — they agree on every point documented here. **Read this file, never assume it.** |
| `worldbox_Data\StreamingAssets\mods\NeoModLoader.dll` | The loader itself — `IMod`, `BasicMod<T>`, `ModDeclare`, `LM`, `RF`, `PowerButtonCreator`, `TabManager`, the feature system. Read via Mono.Cecil metadata + IL, no execution. |
| `worldbox_Data\StreamingAssets\mods\NML\Assembly-CSharp-Publicized.dll` | The de-obfuscated + publicized game assembly. The source of every game API signature in `game-api.md`. |
| `worldbox_Data\StreamingAssets\mods\NML\Assemblies\` | The embedded toolchain: `Microsoft.CodeAnalysis*.dll` (Roslyn **4.9.2**), `0Harmony.dll` (**2.9.0**), `Mono.Cecil.dll`, `MonoMod.*`, `YamlDotNet`, `Facepunch.Steamworks.*`. |
| `worldbox_Data\StreamingAssets\mods\NML\CompiledMods\` | 27 compiled mod DLL/PDB pairs — proof that the runtime-compile path works. |
| `worldbox_Data\StreamingAssets\mods\NML\mod_compile_records.json` | NML's compile cache and its record schema. |
| `worldbox_Data\StreamingAssets\mods\NML\tab_order_records.json` | Power-tab ordering persistence. |
| `worldbox_Data\StreamingAssets\mods\NML\ModCompileLoadService` source (pinned checkout) | The exact compile pipeline: reference set, source discovery, output path, precompiled-DLL escape hatch, entry-class discovery, locale loading. |
| `worldbox_Data\Managed\Assembly-CSharp.dll` | The real game assembly (**Beebyte-obfuscated**). Source of the original (non-publicized) signatures. |
| `worldbox_data\Managed\Beebyte.Obfuscator.dll` | Proof that the game is obfuscated. |
| `worldbox_Data\globalgamemanagers` | Unity version **2022.3.60f1**. |
| `worldbox_Data\resources.assets` | The game's own localisation strings — the authoritative source for the locale key conventions in `game-api.md` §7. |
| `%USERPROFILE%\AppData\LocalLow\mkarpenko\WorldBox\Player.log` | 4 MB of real runtime log: `Compile Mod` lines, `No mod.json file for folder`, `missing text:` keys, `Failed to construct listener instance`, and `Experimental mode is enabled`. |
| `%USERPROFILE%\AppData\LocalLow\mkarpenko\WorldBox\mods_config\` | Where per-mod player settings are persisted. |
| `Mods\` (20 installed mods) | Real working mods: `SCPBOX_MOD`, `TAYFIM_ABYSSFALL`, `_VILTRUM_EMPIRE`, `traitbox`, `CORE4777_COREBOX`, `AGRICHE_GODZILLA`, `TRIICKSTR_*`, `AVOIDINGBOREDOM_*`, `RAYTRACERX_SHINOBIBOX`, `TURBO_SAKUGA`, `INVASION_SUMMONER`, `KIVEN_CHEN_CLANSUCCESSION`. Source of every idiom in `patterns.md`. |
| `StreamingAssets\mods\ElementalPowersMod\` | A locally authored mod using the raw `IMod` interface — the source of the `tab.SetLayout` / `AddPowerButton` / `UpdateLayout` pattern. |
| `StreamingAssets\mods\NeoModLoader.AutoUpdate_memload.dll` | The auto-updater. Decompiled to recover `UpdateHelper.BackupFile` / `TryReplaceFile` / `GetDLLVersion` — the mechanism behind the loader-loss incident in `troubleshooting.md`. |
| `NML\mod_compile_records.json` | The `compile_environment` field — the real preprocessor symbols (`NML_WINDOWS`, `NML_GAME_VERSION_0_51_2`, `NML_GAME_VERSION_0_51`). |
| `NML\CompiledMods\COM_EXAMPLE_WORLDBOXMODDERTEMPLATE.dll` | The compiled output of the verification mod — proof the whole pipeline works. |
| `Mods\TURBO_SAKUGA\` (vendored at `samples\combat-gods\`) | **Combat Gods** by Turbo — 959 files, 303 `.cs`, the gold-standard reference implementation. Copied byte-for-byte from the live install; see `samples/README.md` for attribution and terms |

### Pinned upstream source

The loader source was cloned at the exact commit the live install reports:

```
https://github.com/WorldBoxOpenMods/ModLoader
  commit 02266fe8185d940c4065185de0a117c18975cf09
  local copy: <repo-root>\_tools\src-pinned\ModLoader-02266fe8185d940c4065185de0a117c18975cf09\
```

To re-pin after a loader update, read the new hash from `NML\commit` and check out that
revision.

---

## 2. Web sources

Fetched successfully. Ratings: 5 = authoritative and detailed, 1 = thin or outdated.

| URL | Contributed | Rating |
|---|---|---|
| https://github.com/WorldBoxOpenMods/ModLoader | The loader source itself, wiki, releases | 5 |
| https://github.com/WorldBoxOpenMods/ModLoader/releases/tag/1.2.1 | NML 1.2.1 release notes — Mod Hub upload, `SELECT` config type, Workshop tags | 5 |
| https://github.com/WorldBoxOpenMods/ModLoader/releases/tag/1.2.1.1 | The newest NML release at time of writing | 5 |
| https://raw.githubusercontent.com/MarkamiBox/worldbox-modding-box/main/src/content/en/nml/01-mod-structure.md | Mod folder structure, `Assemblies\` rule | 5 |
| https://raw.githubusercontent.com/MarkamiBox/worldbox-modding-box/main/src/content/en/nml/03-logs-and-debugging.md | Log format, healthy-log shape, staged-init pattern, world-not-ready guard | 5 |
| https://raw.githubusercontent.com/MarkamiBox/worldbox-modding-box/main/src/content/en/nml/04-localization.md | Locale file naming, CSV format, key conventions, `ApplyLocale` discipline | 5 |
| https://raw.githubusercontent.com/MarkamiBox/worldbox-modding-box/main/src/content/en/nml/05-sprites-and-resources.md | Sprite pipeline | 5 |
| https://raw.githubusercontent.com/MarkamiBox/worldbox-modding-box/main/src/content/en/nml/06-mod-config.md | `default_config.json` schema, config locale rows, config file path | 5 |
| https://raw.githubusercontent.com/MarkamiBox/worldbox-modding-box/main/src/content/en/nml/07-harmony-patches.md | HarmonyX rules, magic parameter names, threading warning, patch targets | 5 |
| https://raw.githubusercontent.com/MarkamiBox/worldbox-modding-box/main/src/content/en/nml/08-publishing.md | Publishing channels, GameBanana packaging | 4 |
| https://raw.githubusercontent.com/MarkamiBox/worldbox-modding-box/main/src/content/en/install-nml.md | Install paths per platform, log folder location | 4 |
| https://raw.githubusercontent.com/MarkamiBox/worldbox-modding-box/main/src/content/en/toolbox/04-getting-the-sprites.md | AssetRipper workflow, resource path rule | 4 |
| https://raw.githubusercontent.com/MarkamiBox/worldbox-modding-box/main/src/content/en/toolbox/05-bepinex-modding.md | BepInEx alternative | 3 |
| https://raw.githubusercontent.com/MarkamiBox/worldbox-modding-box/main/src/content/en/toolbox/07-bepinex-publishing.md | BepInEx packaging and log location | 3 |
| https://raw.githubusercontent.com/Lous12/worldbox-modding-docs/main/src/content/docs/recipes/read-player-log.md | The three-question diagnosis order, signature table | 5 |
| https://raw.githubusercontent.com/Lous12/worldbox-modding-docs/main/src/content/docs/troubleshooting/csharp-compile-errors.md | How to read `error CSxxxx` lines | 5 |
| https://raw.githubusercontent.com/Lous12/worldbox-modding-docs/main/src/content/docs/troubleshooting/common-player-log-noise.md | Which log noise to ignore | 4 |
| https://raw.githubusercontent.com/Lous12/worldbox-modding-docs/main/src/content/docs/troubleshooting/nml-listener-errors.md | `Failed to construct listener instance` is scoped | 4 |
| https://lous12.github.io/worldbox-modding-docs/troubleshooting/nullreferenceexception/ | NullReference triage | 4 |
| https://lous12.github.io/worldbox-modding-docs/troubleshooting/stack-overflow-recursive-initialization/ | Recursive-init failure mode | 3 |
| https://raw.githubusercontent.com/WorldBoxOpenMods/ModTemplate/master/mod.json | Canonical `mod.json` template | 5 |
| https://raw.githubusercontent.com/WorldBoxOpenMods/ModTemplate/master/ModClass.cs | Canonical entry class template | 5 |
| https://raw.githubusercontent.com/WorldBoxOpenMods/ModTemplate/master/Locales/en.json | Canonical locale file template | 5 |
| https://raw.githubusercontent.com/wiki/WorldBoxOpenMods/ModLoader/ModTutorialHome.md | Official mod tutorial | 4 |
| https://raw.githubusercontent.com/WorldBoxOpenMods/ModLoader/master/README.md | Loader distribution contents (`.dll` + `.pdb`) | 4 |
| https://the-official-worldbox-wiki.fandom.com/wiki/Modding | Official wiki modding page — the six mod systems, install paths, sprite extraction tools | 4 |
| https://worldbox.fandom.com/ru/wiki/Моддинг | Russian wiki — install paths, workshop item ids, precompiled-mod rules | 3 |
| https://gamebanana.com/tuts/20297 | NML + BepInEx guide (newer) | 4 |
| https://gamebanana.com/tuts/16266 | Legacy NCMS guide — concepts and the older localisation approach | 2 |
| https://gamebanana.com/games/11196 | GameBanana WorldBox hub — where the modding scene actually lives. **Game id confirmed 11196** via the page's own `gb:gameid` / `gb:game_name` / canonical-link metadata (2026-11-10). Section counts then: Mods 796, Questions 35, Tutorials 11, Tools 9 | 3 |
| https://worldboxopenmods.gitbook.io/mod-tutorial-en/make-mod/start | The official GitBook — environment, code editors, decompilers, asset tools, debug tools. **Every page has a Markdown version: append `.md`. Index at `/llms.txt`** | 5 |
| https://worldboxopenmods.gitbook.io/mod-tutorial-en/make-mod/createmod | Creating a mod — from the ModTemplate or from an empty folder; IDE setup, .NET Framework 4.8 | 5 |
| https://worldboxopenmods.gitbook.io/mod-tutorial-en/make-mod/bepinex | NML↔BepInEx recognition: the four assembly attributes, plugin folder layout, "a DLL is recognised as a mod only when it references `Assembly-CSharp.dll`" | 5 |
| https://worldboxopenmods.gitbook.io/mod-tutorial-en/packed/basicmod | `BasicMod` vs `IMod`, `Locales/` auto-load, `default_config.json`, CSV localisation | 4 |
| https://worldboxopenmods.gitbook.io/mod-tutorial-en/other-techs/modupload | The Steam Workshop upload gesture (8 clicks, <1 s apart, wait 3 s), `fileID`/changelog fields, the three authentication routes | 5 |
| https://github.com/WorldBoxOpenMods/ModExample/ | The canonical example project — a **`.csproj`/`.sln`**, not a loose source folder. `content/`, `ui/`, `Locales/`, `GameResources/`, `additional_resources/`. Its `mod.json` has no `GUID` (packed form) | 5 |
| https://www.w3schools.com/cs/index.php | Learning C# — the community's own recommended starting point | 3 |
| https://www.w3schools.com/git/ | Learning Git | 3 |
| https://the-official-worldbox-wiki.fandom.com/wiki/How_to_make_mods_(native_modding_system) | The vanilla path: VS setup, the `WorldBoxMod` class contract, build/install steps. **⚠️ Contains stale API names — see `modding-paths.md` §3** | 3 |
| https://markamibox.github.io/worldbox-modding-box/ | The "Worldbox Modding-Box" guide — traced against NML 1.2.0.1 / WorldBox 0.51.2 build 719. Raw Markdown sources already indexed above | 5 |
| https://gamebanana.com/posts/9625612 | "How To I Publish A Mod" thread — source of the "select **WorldBox** as your game" caveat | 4 |
| https://steamcommunity.com/sharedfiles/filedetails/?id=2106187116 | BepInEx guide (Steam). **Body unverified — Steam returned HTTP 429 at fetch time** | 2 |
| https://steamcommunity.com/sharedfiles/filedetails/?id=3819684072 | **Combat Gods** on the Steam Workshop, by `turbonexic`. Confirms the author, the "mod by Turbo / made with the help of Claude (AI)" credit, and the NML requirement | 5 |
| https://gamebanana.com/mods/727740 | **Combat Gods** on GameBanana — the canonical distribution page. Credits "nexic — Creator"; versions 1.0.0 → 1.0.7; "Requires NeoModLoader and works with WorldBox 0.51.2" | 5 |
| https://www.reddit.com/r/Worldbox/comments/1x60zdd/introducing_combat_gods_the_coolest_fighting_mod/ | The author's own announcement — "most of the mod's code was written by Claude (an AI), based on my design and guidance" | 4 |
| https://steamcommunity.com/app/1206560/workshop/ | The live Workshop — confirms app id **1206560** and the current mod categories | 5 |
| https://steamcommunity.com/sharedfiles/filedetails/?id=3080294469 | NML Workshop item — returns "hidden or no permission", so **unverified as publicly subscribable** | 2 |
| https://steamcommunity.com/sharedfiles/filedetails/?id=3273791624 | WBML Workshop item — confirmed **removed** from the community | 4 |
| https://github.com/DipCrai/WorldBoxModLoader | The legacy WBML loader | 2 |
| https://denq04.github.io/ncms/downloads/ | Legacy NCMS downloads | 2 |
| https://github.com/Perfare/AssetStudio | Sprite extraction tool | 3 |
| https://api.github.com/repos/DipCrai/WorldBoxModLoader | Legacy loader repo metadata | 1 |

### Not fetched

Cited by other sources but not retrieved directly, so treat their details as unconfirmed:

- https://gamebanana.com/mods/ — the GameBanana mod listings themselves
- https://lous12.github.io/worldbox-modding-docs/ — the site root (individual pages above were fetched)

---

## 3. Where the sources disagree

- **`mod.json` field naming.** The GameBanana NML guide and the lous12 docs describe a
  slightly different field set from the one `ModDeclare` actually parses. The
  `ModDeclare` schema in `nml-api.md` §2 is the one that wins — it was read from the
  installed loader.
- **God power locale keys.** The NML `PowerButtonCreator` XML doc comment says
  `"{pId}"` and `"{pId} Description"` (space, capital D). That form is real, but only
  for **mod settings rows**. The game's own god powers use `<id>` and `<id>_description`,
  confirmed against `resources.assets`. The god power convention in this skill follows
  the game, not the doc comment.
- **NML version.** The API was measured against loader **1.2.0.1** (commit `02266fe8`)
  and re-verified against **1.2.1.1** (commit `f6017bdc`); both agree on every point
  documented here. The live install is currently on 1.2.1.1. Features added in 1.2.1
  (Mod Hub upload, `SELECT` config type) are therefore available but were not part
  of the original measurement.
- **The installed `NeoModLoader.dll` is newer than the pinned commit** recorded in
  `NML\commit` — it contains types absent from that commit and from upstream `master`
  (notably `NeoModLoader.utils.Builders.*`). The installed DLL is treated as ground
  truth; the pinned source is used only to explain semantics.
- **Community guides are not a substitute for this skill's API reference.** The
  official wiki's native modding guide uses `AssetManager.unitStats` and
  `giantTrait.baseStats.scale`. Neither exists in the live assembly: the library is
  `AssetManager.actor_library`, and `BaseStats` exposes an indexer, not a typed
  `scale` field (`PROP System.Single Item { get; set; }`). The guide's
  `human.traits.Add("giant")` *is* correct. Checked against
  `<repo-root>/research/evidence/eval-baseline/api/game-api-full.txt` on 2026-11-10 — full
  evidence in `modding-paths.md` §3. **Verify every member name against
  `game-api.md`, whatever the source claims.**

---

## 4. Known gaps

- **The `IncompatibleWith` and `targetGameBuild` fields are declared but not
  implemented** by NML. Do not rely on them.
- **Races** are not implemented as a separate `Race` type in this build — the Cecil
  sweep found no `Race` type. Custom civs are built from `ActorAsset` +
  `AssetManager.actor_library`. Treat any "custom race" recipe with suspicion until
  verified against the live assembly.
- The exact **sprite size** the game expects for custom icons is not enforced by any
  loader code; 64×64 is the safe default observed in the community, not a hard
  requirement.
