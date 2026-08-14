# Purchased Asset Intake — 2026-08-11

> Status: **Raw-vault audit complete; no runtime promotion performed**  
> Source: `raw base assets/Purchased/`  
> Authority for shipping eligibility: `dack/assets/ASSET_PROVENANCE.md`

## Executive assessment

The folder contains 999 files and about 57 MiB across eight acquisitions plus one orphan PNG. Its highest value is a coherent set of **small-grid algorithms and reference projects**, not bulk art. Nothing in this audit is copied into DACK's runtime project.

All ten local files named as CC0 licenses, including the Niwl license, are byte-identical copies of the complete CC0 1.0 legal text (SHA-256 `A2010F343487D3F7618AFFE54F789F5487602331C0A8D03F49E9A7C547CF0499`). That is useful evidence, but mixed projects still require code/art/audio/dependency boundaries before promotion.

| Source | Files | Size | Local evidence | DACK disposition |
| --- | ---: | ---: | --- | --- |
| PixelInterface source | 484 | 1.58 MiB | local CC0 text; current upstream exposes MIT code + CC0 art | Alternate RPG/terminal HUD skin and theme-architecture reference; strip network/demo dependencies |
| PixelItem source | 44 | 0.29 MiB | local CC0 text; upstream split still to verify | Excellent fixed 16×16 item/object-card importer fixture |
| PixelLevel source | 161 | 1.26 MiB | local CC0 text; current upstream exposes MIT code + CC0 art | Highest priority algorithm/reference corpus: dungeon, maze, cave, room, walker, template generation |
| PixelMob source | 80 | 0.46 MiB | local CC0 text; current upstream exposes MIT code + CC0 art | Excellent named-animation/state-machine enemy fixture |
| PixelFood Windows build | 2 | 33.2 MiB | no source/license beside executable | Playable local reference only; never extract or package its PCK |
| Godot Starter Assets | 28 | 0.19 MiB | complete local CC0 text | Low-priority 3D controller/shader reference; useful interpolation/input notes |
| RageTileMap | 131 | 2.43 MiB | no license in local copy or visible upstream root | Architecture reference only; do not copy code or art |
| Rgsdev Space Shooter Pack | 60 | 0.03 MiB | custom `public-license.txt` is internally inconsistent | Raw-local importer/reference use only; no public build or hub export |
| `archives/` | 8 | 17.56 MiB | source archives of the extracted folders | Cold storage only; scanners must not index both archive and extraction |
| root `Free.png` | 1 | 26 KiB | no adjacent provenance | Quarantine as an orphan until its source/license is bound |

## 1. PixelLevel: priority algorithm corpus

The local project targets Godot 3.3.4. It is not a drop-in Godot 4.7/C# module. Its value is the unusually close match to DACK's planned grid and document-dungeon services:

- `GenerateMaze`: maze construction;
- `GenerateDungeon`: rooms and connecting tunnels;
- `GenerateCave`: cellular cave generation, connected-component/disjoint-set cleanup, edge outlining, outside regions, and decoration passes;
- `GenerateWalker`: random-walker carving;
- `GenerateTemplate`: connection-aware rotated templates;
- `GenerateRoom` and `GenerateBasic`: simple baselines;
- `DisjointSet`: grouping/cleanup primitive;
- `Level`, `Path`, `Target`, and light/mask resources: grid display, paths, target feedback, and visibility concepts.

### DACK use

Build a clean C# `GridGenerationService` over DACK's own Environment Map. Algorithms accept a bounded rectangular/hex grid plus a seed and emit semantic cells/regions; they never paint the immutable Snapshot directly. The same output can become:

- a Rogue/dungeon overlay on whitespace or a creator region;
- text-block maze routes;
- Snake/Maze and Tower Defense paths;
- office-document rooms connected through gutters;
- cave masks for dark-mode/flashlight play;
- creator-visible path/point overlays;
- deterministic test fixtures for pathfinding and FOV.

Do not mechanically translate Godot 3 scene or viewport code. Reimplement the small pure algorithms against DACK contracts, retain upstream notices when code is substantially derived, and add seed-based tests.

### Art

The art is built around 16-pixel cells. `Theme.png` is a 464×64 strip; other tile strips cover water, edges, cliffs, rubble, lighting, outside terrain, and doodads. This is a useful dungeon/RPG skin, but it should be admitted separately from the algorithms through an exact CC0 art manifest.

## 2. PixelMob: animation-schema gold standard

PixelMob provides nine 16-pixel-high slime strips and six scene variants. The useful part is its explicit animation vocabulary:

- `Attack`;
- `Walk`;
- `Idle0`, `Idle1`, and `Idle2` with weighted random selection;
- exact frame sequences that may repeat or revisit frames;
- per-clip timing at 1/16-second steps;
- sound events embedded at meaningful animation times;
- a small animation state machine with `idle`, `walk`, and `attack` transitions.

This validates the current DACK direction: a clip is **an ordered, renumberable sequence**, not merely a contiguous start/end range. It may repeat frames, reverse, ping-pong, contain event markers, or explicitly be unavailable. Sound/projectile/impact markers belong on the clip timeline.

The standalone PixelMob and the copy embedded in PixelLevel share 48 byte-identical non-art files, while nine PNG strips differ at the file level. Treat them as duplicate source branches, choose one canonical intake, compare decoded pixels before promotion, and never create two shelf families from both folders.

## 3. PixelItem: deterministic object-card fixture

`Item.png` is a 304×16 strip: nineteen discrete 16×16 cells. Nineteen `AtlasTexture` resources already map offsets `0` through `288` in 16-pixel increments.

This is an ideal importer acceptance test:

1. detect or accept a fixed 16×16 grid;
2. produce exactly nineteen non-overlapping cells;
3. preview and name each cell;
4. convert cells into Item/Object Card definitions;
5. preserve transparent pixels and nearest-neighbor display;
6. allow user labels such as weapon, armor, potion, tool, key, or treasure.

It is also a good proof that the interactive grid massager belongs inside the asset importer even if the document importer no longer needs to expose a word grid.

## 4. PixelInterface: alternate playset skin, not primary chrome

The pack contains 177 PNGs, a complete Godot 3 Theme, three bitmap fonts, cursor states, buttons, tabs, scrolling parts, equipment slots, status icons, tooltips, callouts, particles, masks, and RPG commands. It is much more ornate and game-like than the restrained Kenney/DACK office UI.

Recommended use:

- optional RPG, terminal/BBS, or dark-dungeon HUD theme;
- Item/Equipment and command-card icon vocabulary;
- theme-import and nine-patch test fixture;
- cursor/drag/drop state reference;
- pixel-particle and vignette reference.

Do not import the included Nakama/Firebase/connect demo, Docker configuration, or all 177 images into the editor shell. The networking addon is a separate dependency and the three externally named WAV files require independent source/license verification even though the project root contains CC0 text.

## 5. Godot Starter Assets

This is a current Godot 4.x CC0 project containing first- and third-person 3D controllers, ray-marched sky shaders, a reticle shader, and manual camera interpolation. DACK is keyboard/mouse-first and primarily 2D, so the controllers are not runtime candidates.

Useful lessons are limited but real:

- input gathering should remain separate from movement resolution;
- camera/render interpolation should not alter fixed physics;
- frame-rate independence must be tested explicitly;
- quality-scaled shader variants (`full`, `half`, `quarter`) are a useful model for graceful visual degradation.

The shaders may become reference material for future high-resolution sprite deformation or a space/air spectacle layer, not a near-term dependency.

## 6. RageTileMap

The Unity/C# project demonstrates:

- array-indexed multi-layer tile maps;
- flip/rotate flags and animated tiles;
- TMX/CSV and JSON intake;
- A*-style pathfinding and visible path arrows;
- minimap generation;
- raycast lighting/fog of war;
- editor painting, pan, pinch, zoom, and oriented backgrounds;
- explicit blocked, door, stair, and color-query vocabulary.

These ideas fit DACK's Environment Map and Perception architecture exceptionally well. However, neither the local tree nor the visible upstream repository root includes a license file. Credits and a public GitHub repository are not a redistribution license. Keep the entire project **reference-only**. DACK may implement standard algorithms and concepts independently, but must not copy its code or bundled art until the author provides clear terms.

## 7. Rgsdev Space Shooter Pack

The pack has 59 PNGs: nine ship families, projectiles, fifteen tall blast/beam images, seven explosion frames, asteroids, planets, power-ups, heart/shield extras, and two 180×320 backgrounds. Most objects are 16×16 or 32×32; the largest ships are 128×72 and contain multi-state steering/facing art.

The local license calls the work “public domain” and permits personal/commercial games, then prohibits resale or redistribution even when modified. Those statements cannot safely be treated as an unrestricted public-domain dedication. For DACK this matters more than for an ordinary fixed game: an editor shelf or hub package can expose/repackage the original assets.

Policy:

- permitted working assumption: local visual/importer experiments and behavior-schema design;
- prohibited without clarification: repository copy, public DACK build, starter library, downloadable Card, or hub export;
- if used in a private gameplay prototype, bind it by source ID so packaging can replace it with a procedural/CC0 fallback automatically.

## 8. PixelFood binary

The Windows build is Godot 3.3.4 (`PixelFood.exe` plus `PixelFood.pck`). It has no adjacent source or license record in this purchase folder. It may be run as a local interaction/reference demo, but its PCK must not be unpacked for asset harvesting and neither file belongs in DACK packaging.

## Recommended intake order

1. **PixelItem importer fixture — proven 2026-08-11.** One shared fixed-grid calculator now drives regular grid and horizontal strip imports; a generated nineteen-cell fixture guards boundaries and overlap.
2. **PixelMob clip/event fixture — proven 2026-08-11.** Original DACK clip definitions support arbitrary/repeated frame sequences and sequence-position timeline events. Full timeline authoring UI remains planned.
3. **GridGenerationService spike from first principles — maze proven 2026-08-11.** Seeded deterministic maze data, connectivity, endpoints, and closed boundaries are tested. Room/tunnel, cave, and walker generators remain planned.
4. **PixelLevel CC0 art manifest** — only after exact code/art license notices are retained separately.
5. **PixelInterface alternate HUD skin** — curated, optional, never the default editor chrome.
6. **Godot Starter Assets notes** — reference only unless a specific shader need appears.
7. **RageTileMap and Rgsdev** — reference/quarantine pending clearer licenses.
8. **PixelFood** — playable reference only.

## Importer requirements exposed by this vault

- fixed-grid and creator-adjusted slicing;
- strips and atlases as first-class source layouts;
- decoded-pixel duplicate detection, not file-hash-only detection;
- named arbitrary clip sequences with repeats, reverse, ping-pong, and null clips;
- clip timeline events for sound, projectile, hitbox, impact, and effects;
- nearest-neighbor preview independent from collision/motion origin;
- explicit code/art/audio license partitions within one source project;
- source-family deduplication so embedded subprojects do not become duplicate shelves;
- packaging fallbacks for raw-local or export-forbidden Cards.

The raw folder and its archives remain unchanged. This audit creates design knowledge and release boundaries; it does not promote assets by implication.

Implementation details and the generated audit command are recorded in [`DACK-Importer-Animation-and-Grid-Foundations.md`](DACK-Importer-Animation-and-Grid-Foundations.md).
