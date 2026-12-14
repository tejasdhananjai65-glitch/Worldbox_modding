# Sample mods

Reference implementations that ship with this repo. `SKILL.md` tells an agent to
read these before writing code — they are the "what does good look like" layer
that the prose in `references/` cannot fully convey.

| Sample | Files | Role |
|---|---|---|
| [`combat-gods/`](./combat-gods/) | 959 | **The gold standard.** Studio-grade NML mod, vendored verbatim |
| [`sample-mod/`](./sample-mod/) | 8 | Minimal: `mod.json` + one trait + one power button |
| [`sample-mod2/`](./sample-mod2/) | 7 | Extended: localised traits, custom statuses, custom tab |
| [`eval-with-skill/`](./eval-with-skill/) | 7 | The mod an agent produced using only `SKILL.md` |

---

## `combat-gods/` — the gold standard

**Combat Gods — Anime Combat for WorldBox** by **Turbo**, vendored here
**byte-for-byte unmodified** (959 files, 9.45 MB). This is the reference
implementation every other sample is measured against.

```text
combat-gods/
├── README.md            28 KB — Turbo's own design document. Read this first.
├── mod.json             NEOMOD, GUID TURBO_SAKUGA, targetGameBuild 719
├── default_config.json
├── icon.png
├── Code/                303 .cs files — the actual implementation
│   ├── SakugaMod.cs     entry point: BasicMod<SakugaMod>
│   ├── Combat.cs        damage, hit detection, duels
│   ├── Brain.cs         unit AI, tier selection, target reading
│   ├── Moves.cs         technique execution
│   ├── Techniques/      the eight schools
│   ├── Choreo/          animation sequencing
│   ├── Dynamics/        motion, knockback, trajectories
│   ├── Pact/            spirit summons
│   ├── Spirits/         summoned entities
│   ├── Primordial/      endgame abilities
│   ├── Compat/          compatibility shims for other mods
│   ├── UI/              tab and panel wiring
│   └── Forge/           technique data tables
├── Forge/               8 JSON technique definitions, one per school
├── GameResources/       sprites patched into the game
└── Locales/             5 languages + per-technique locale trees
```

### Why this one

It is the only mod in the corpus that does **all** of the hard things at once,
which is exactly what makes it instructive:

- **It is AI-assisted.** Turbo built it with Claude (Anthropic) from his own
  design — so the code demonstrates what a competent AI-authored NML mod looks
  like when a human is directing the architecture. That makes it the most
  directly relevant reference for an agent skill.
- **Frame-by-frame animation.** Squash and stretch, smears, afterimages,
  swooshes, dust, craters, shockwaves and hit-stops — all drawn in the game's own
  pixel art at the pixel size of the unit, by the mod's own code. See
  `Code/Anim.cs`, `Code/Art.cs`, `Code/Fx.cs`.
- **A real AI brain.** `Code/Brain.cs` reads the battlefield, picks techniques,
  chains them into combos and fights long duels — not scripted animations.
- **Graceful degradation.** `Code/Compat/` contains a dedicated compatibility
  module for the *Worldfall3D* mod, i.e. it detects other mods and stays out of
  their way.
- **Data-driven content.** The eight combat schools are defined as JSON in
  `Forge/` and loaded at runtime, so adding a school is data, not code.

The earlier `saiyanbox-check/` sample was removed from this repo: it was a
smaller, less disciplined mod and did not earn the "gold standard" slot.

### Attribution and terms

| | |
|---|---|
| **Author** | Turbo — Steam `turbonexic`, GameBanana `nexic` |
| **Mod name** | Combat Gods – Anime Combat for WorldBox |
| **Version** | 1.0.4 |
| **Steam Workshop** | <https://steamcommunity.com/sharedfiles/filedetails/?id=3819684072> |
| **GameBanana** | <https://gamebanana.com/mods/727740> |
| **Licence** | None published by the author — the mod is distributed as a free public download |

This copy is included **unmodified**, for reference and study. All rights in the
mod, its code, art and design remain with **Turbo**. It is not authored by, or
affiliated with, the maintainers of this repository. If the author asks for it to
be removed, delete the `combat-gods/` directory — nothing in `SKILL.md` or
`references/` depends on it.

> **Note for agents:** do not read `combat-gods/` and copy its structure blindly.
> It is 303 source files solving a far larger problem than most mods face. Read
> `references/patterns.md` for the idioms, then use `sample-mod/` and
> `sample-mod2/` as the shapes to actually start from.

---

## The other samples

### `sample-mod/`

The minimal shape: `mod.json`, one trait, one god power button, `Locales/en.json`.
Also carries `player-log-proof.md` — the real `Player.log` lines proving the
compile-and-load pipeline works end to end on a live install.

### `sample-mod2/`

Extends the above with localised traits, custom status effects and a custom power
tab layout. Use it when the request involves more than one asset type.

### `eval-with-skill/`

The mod an agent produced **using only `SKILL.md`** — no human edits. It exists
as evidence for the evaluation in `../evals/`, and doubles as a worked example of
the skill's output.

---

## Checking them yourself

Every sample compiles offline against your live install:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass `
  -File "<skill>\scripts\compile-mod.ps1" -ModPath "<repo>\samples\sample-mod"
```

Exit code `0` means the game will accept the code — the reference set is identical
to NML's. See `../references/troubleshooting.md` for what to do when it is not.
