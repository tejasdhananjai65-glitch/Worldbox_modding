# Publishing a mod

A mod that works but is not published is a mod nobody can install. This reference
covers the three distribution channels and the community gate that sits in front
of the two biggest ones.

---

## 1. Which channel

| Channel | What it is | Notes |
|---|---|---|
| **Steam Workshop** | In-game upload, auto-updates for subscribers | Requires the **Modder** role to publish unverified, or you get an `Unverified Mods` tag |
| **GameBanana** | The modding scene's home — downloads, screenshots, comments | **Where the community actually is.** Publish here first |
| **GitHub** | Source code | Not a player-facing distribution channel, but expected for anything serious |

The community consensus is **GameBanana first, Steam Workshop as the auto-update
mirror**. The WorldBox Steam app id is **1206560**.

---

## 2. Steam Workshop — upload from inside the game

The game can upload a mod to the Workshop directly. Upload **from the game** first —
it "provides a basic guarantee that your mod works".

### The upload gesture

> **Click the mod icon eight times exactly, with an interval under 1 second.**
> Then wait **3 seconds**. An upload window should pop up.

Miss the count or the timing and nothing happens.

### The upload window

| Field | What to put |
|---|---|
| Top | The **`fileID`** — leave it **empty** the first time. When you edit an existing item later, paste the `fileID` from the URL of that mod's Workshop item page |
| Bottom | The **changelog** — may be empty; it can be edited later on the Workshop item page |

### Authentication — three options

1. **Discord** — you need the **`Modder`** role in the official WorldBox Discord
   server. Contact an administrator to get it (see §4).
2. **GitHub Organization** — join the **`WorldBoxOpenMods`** GitHub organization,
   which owns NML. Send an email to **<wbopenmods@gmail.com>** with:
   - subject: `WorldBoxOpenMods`
   - body: your GitHub username
   - attachment: your mod

   Wait up to a week.
3. **Skip Authentication** — the mod uploads with the tag **`Unverified Mods`**.

### Before you upload

- Your mod **must work in any directory**. Players install into arbitrary paths.
- Upload from the game once so the Workshop item is created, then keep editing the
  item page on the Workshop itself.

---

## 3. GameBanana

GameBanana is a **post-then-comment** site, and it is the busiest WorldBox modding
hub (game id **11196**, category **Mods**).

### ⚠️ The one thing that trips everyone up

> **When you upload a mod for WorldBox, select "WorldBox" as your game** — not the
> example game shown in the upload guide.

The published upload walkthrough uses a different game as its running example.
Following it literally files your WorldBox mod under the wrong game and it will
never appear in the WorldBox mod listings.

### Practical notes

- Publish the **GameBanana page first**, then use that page's URL as the mod's
  homepage. `mod.json` has a `RepoUrl` field and NML mods expose a `GetUrl()`-style
  website field for exactly this.
- Include: a description, a screenshot or two, the supported game version, and
  **which loader it needs** (NML / BepInEx / Native) and where the DLL goes.
- If your mod has dependencies, list them — GameBanana pages carry a dependency
  field that NML's own `Dependencies` / `OptionalDependencies` in `mod.json` mirror.

### The legacy NCMS guide

[`gamebanana.com/tuts/16266`](https://gamebanana.com/tuts/16266) — *"Your guide to
Modding"* by **AdinizWarcraft** (published 2023-06-20, modified 2023-06-22) — is the
classic community guide. It teaches the concepts and the older localisation
approach, and it is **NCMS-era**.

**Read it for the concepts. Do not copy its API calls.** See
`references/modding-paths.md` §3 for the specific names in it that no longer compile.

---

## 4. Getting the `Modder` role

The `Modder` role on the official WorldBox Discord is what lets you publish to the
Steam Workshop without the `Unverified Mods` tag.

**Process:**

1. **Publish a mod on GameBanana first.** The role is gated on having actually
   shipped something.
2. **DM a mod manager** with:
   - a **link to your published GameBanana mod**, and
   - **why you want the role**.
3. Within a few days you get feedback on whether you're eligible and why.

**Mod managers to DM** (Discord user IDs, *as of the source's writing* — these can
change, so resolve the handles if the IDs no longer resolve):

- `<@546194587920760853>`
- `<@298119061320237056>`
- `<@497810906277871616>`

Also mentioned in the same guide: the **GitHub Organization** route to `<wbopenmods@gmail.com>`
(§2, option 2) is the alternative to Discord when you want a verified Workshop
upload without the Discord role.

---

## 5. Pre-flight checklist

Before publishing anything:

- [ ] `mod.json` present at the mod root, `GUID` set, and **never changed after release**
      (NML keys the compiled DLL, the saved config, and dependency symbols off it)
- [ ] Mod compiles clean (`scripts/compile-mod.ps1` → exit `0`)
- [ ] Loads in-game — `Player.log` shows your mod's own log line with no exception after it
- [ ] **Works from any directory** — no absolute paths anywhere in the mod
- [ ] Localisation keys resolve (no raw keys shown in game)
- [ ] Icon renders (not a blank sprite)
- [ ] Dependencies declared in `mod.json`
- [ ] Loader requirement stated on the page (NML / BepInEx / Native) **and** the
      install steps for it
- [ ] `README` / install instructions say where the files go
- [ ] Version bumped in `mod.json` and the changelog written

---

## Sources

| URL | Contributed |
|---|---|
| https://worldboxopenmods.gitbook.io/mod-tutorial-en/other-techs/modupload | Workshop upload gesture, `fileID`/changelog fields, three authentication routes |
| https://gamebanana.com/posts/9625612 | "How To I Publish A Mod" thread (post by Amaruq, in GameBanana question 20954) — the "select WorldBox as your game" caveat |
| https://gamebanana.com/tuts/16266 | Legacy NCMS guide — concepts, older localisation approach |
| https://gamebanana.com/games/11196 | GameBanana WorldBox hub — game id 11196, Mods category |
| https://raw.githubusercontent.com/MarkamiBox/worldbox-modding-box/main/src/content/en/nml/08-publishing.md | Publishing channels, GameBanana packaging |
| https://raw.githubusercontent.com/MarkamiBox/worldbox-modding-box/main/src/content/en/toolbox/07-bepinex-publishing.md | BepInEx packaging and log location |
| https://steamcommunity.com/app/1206560/workshop/ | The live Workshop — confirms app id 1206560 |
