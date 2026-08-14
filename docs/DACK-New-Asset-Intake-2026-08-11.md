# DACK New Asset Intake — 2026-08-11

- **Source vault:** `raw base assets/New/`
- **Status:** read-only audit complete; four importer fixtures proven
- **Shipping rule:** nothing in this vault is public-build or hub-export eligible merely because it was downloaded, purchased, free, or successfully imported

## Executive result

The intake is valuable, but it contains four different legal/technical classes:

1. **Clear redistribution permission:** Urizen and Robot Warfare are CC0 and are the safest candidates for curated runtime subsets.
2. **Game-use permission but raw redistribution prohibited:** Tiny RPG, Abandoned Outpost, Pixel Crawler, Tech Dungeon, Outer Buddies, and likely several other store packs. These may be local creator sources, but DACK must not expose their raw pixels in a public shelf or portable level pack.
3. **License evidence missing or external-only:** the Godot project, RPG effects, Basic Asset Pack, Mana Seed, Raven icons, GandalfHardcore packs, Female Adventurer, and several others remain quarantined pending exact source terms. The standalone cat sheet is now identified, but its no-redistribution terms keep it local-only.
4. **Expressly incompatible:** `32rogues` prohibits generative-AI projects. DACK is AI-assisted, so the pack is excluded rather than treated as an ordinary local-only source.

No source asset was copied into `dack/assets/` during this audit.

## Proven importer fixtures

### Standalone Cat Sprite Sheet

- File: `Cat Sprite Sheet.png`
- SHA-256: `28723E8039CDE4218DA26FF51CBBACA05052AB7C27CA2EB896CF4BB11392FD29`
- Canvas: 256×320.
- Candidate grid: 8×10 cells at 32×32, no gutters.
- Occupancy: 57 visible cells and 23 deliberate blanks.
- Import value: mixed action lengths, blank-cell rejection, a single sheet containing four-column and eight-column visual groupings, and eventual hand-labeled cat actions.
- Exact source: Elthen's Pixel Art Shop, [2D Pixel Art Cat Sprites](https://elthen.itch.io/2d-pixel-art-cat-sprites). The page identifies the download as `Cat Sprite Sheet.png`, specifies a 32×32 slice, and lists the same action vocabulary represented by this 256×320 sheet.
- License: **Elthen's Common Sense License 1.0**, conservatively applying the current terms because the local intake occurred after the license's November 1, 2025 transition date and no older acquisition record is attached. Personal/commercial project use and modification are permitted; resale or redistribution, even modified, is prohibited. The source also prohibits blockchain/crypto/NFT/P2E/metaverse use and use for training an LLM or generative-AI system. Credit is appreciated but not required. Preserve the [creator's license page](https://www.patreon.com/posts/licensing-27430241) with the intake record.
- DACK disposition: **RAW-LOCAL / local prototype only**. The restriction is compatible with using the art in a local game prototype; DACK is not training a model on it. It is not compatible with committing the raw sheet, exposing it through a public creator shelf, embedding it in a portable hub package, or making it extractable through a Card. A public starter pet should use original or redistribution-safe art unless Elthen grants an editor-specific redistribution exception.

This file is not the same as `Basic Asset Pack/.../MeowingCat.png`, which is a separate 64×16 four-frame strip with a different hash.

### Mattz Art FREE Cat 2D Pixel Art

- Folder: `CATS/FREE_Cat 2D Pixel Art/FREE_Cat 2D Pixel Art/`.
- Exact source: Mattz Art, [Cat 2D Pixel Art](https://xzany.itch.io/cat-2d-pixel-art).
- License: personal/commercial game-project use and modification permitted; resale or redistribution **as a game asset** prohibited; the art must remain part of a project; credit optional but appreciated; NFT use prohibited. The local `License.txt` matches the official page.
- Contents: seven named transparent animation strips—Idle 8, Walk 12, Run 8, Attack 8, Hurt 4, Jump 3, and Running Jump 3—for 46 frames total.
- Geometry: every frame occupies an 80×64 canvas around approximately 32×32 visible cat art. Strip widths divide exactly into 80-pixel frames.
- Import value: this is a nearly ideal named-strip fixture and has useful locomotion, pounce/attack, hurt, and jump coverage for Laser Pointer Chase. A shared baseline avoids the size/offset defects previously caused by per-frame destructive trimming.
- Disposition: **admitted built-in Ambient pet, not an asset shelf**. DACK may render it as part of the installed application, levels may reference its built-in ID, and compiled playable exports may incorporate it as a functional game actor. Sprite Studio may tune animation metadata and functional previews, but pixel editing, loose-frame extraction, loose/derived art export, and editable asset-pack redistribution remain disabled. A portable package that carries the pixels must be a playable project and must not expose them as reusable assets.

### Urizen OneBit Tileset v2.0

- File: `urizen_onebit_tileset__v2d0.png`
- SHA-256: `F5D927E5E9877A3C088BC488AA64D50F85CE09FD73DED3C1FD25AD715B3AC617`
- Canvas: 2679×651.
- Exact grid: 206×50 cells; 12×12 cell, origin `(1,1)`, gap `(1,1)`.
- Candidate cells: 10,300.
- Occupied non-black cells: 5,751.
- License: CC0 1.0, confirmed by the exact official filename and current source page: <https://vurmux.itch.io/urizen-onebit-tileset>.
- Import value: large guttered atlas, deliberate blank cells, black-as-transparent/background policy, thousands of semantic icons, text-like actors, office/terminal/RPG Cards, and recolorable one-bit rendering.

Urizen is the strongest first public-safe object-library candidate in this intake. Promotion should still be curated by category rather than dumping 5,751 anonymous tiles into one shelf.

### Tiny RPG Character Packs 01 and 02

The two ZIPs are now inspected directly; they do not need to be unpacked.

| Archive | PNG | Aseprite | Useful structure |
| --- | ---: | ---: | --- |
| Free Soldier & Orc | 34 | 4 | named Idle, Walk, Attack, Hurt, Death strips; combined sheets; shadow/no-shadow variants; projectile |
| Free Demon A & Blood Monster A | 28 | 4 | named Idle, Walk, two Attacks, Hurt, Death; combined sheets; shadow/no-shadow variants |

The official pack states 100×100 cells and allows personal/commercial game use and modification, while prohibiting redistribution/re-upload of modified or unmodified assets and AI training: <https://zerie.itch.io/tiny-rpg-character-asset-pack>. The archives contain no embedded license file, so the source URL and acquisition evidence must remain attached externally.

For DACK these are excellent local animation/compiler fixtures, but not starter shelf content and not raw-exportable Cards.

## Direct-ZIP intake

`SpriteArchiveInspector` now provides bounded, read-only ZIP intake:

- no extraction, so long Windows paths do not matter;
- no trust in archive paths;
- rejects absolute paths and `..` traversal;
- 10,000-entry limit;
- 64 MiB per-entry limit;
- 512 MiB expanded-total limit;
- reads PNG dimensions from the header without decoding the whole image;
- exposes explicit PNG bytes only when an entry is selected;
- reports embedded license/readme candidates.

The two Tiny RPG archives pass. Their longest internal names are only 131 and 162 characters; the failure is the combined Explorer destination/temp path, not invalid ZIP content.

The large Godot ZIP has a different problem: 973 entries dominated by `.godot` shader/import caches and `__MACOSX` resource forks. Its useful source subset is small—project configuration, scenes/scripts, player/enemy/pickup sprites, tileset/props, and one OGG. There is no license candidate in the archive, and the music has no independent provenance. Keep it reference-only and never import `.godot`, `.import`, `__MACOSX`, `.DS_Store`, or precompiled cache files.

## Pack disposition

| Pack | Technical value | Current disposition |
| --- | --- | --- |
| Urizen OneBit v2 | 5,751 one-bit semantic tiles; ASCII-like actors/objects/UI | **CC0; curate for runtime** |
| Robot Warfare | 45 PNGs; robots, weapons/effects and overhead-combat material | **CC0; curate after visual taxonomy** |
| Cat Sprite Sheet | 57 occupied 32×32 frames across a mixed grid; strong ambient-pet action set | **RAW-LOCAL prototype; no repository, public shelf, or hub export** |
| Mattz Art FREE Cat | 46 frames in seven exact named strips; strong locomotion/pounce set | **Admitted built-in DACK pet; compiled-game use, no reusable asset export** |
| Tiny RPG 01/02 | clean 100×100 named character/action strips | **Direct-ZIP local fixture; no raw export** |
| 32rogues | roguelike sheets | **Excluded: generative-AI-project prohibition** |
| Abandoned Outpost + demo/palette | 16×16 sci-fi platformer, tiles, props and likely player/enemy actions | **Local-only; no redistribution/resale** |
| Pixel Crawler | 181 PNGs, many 64-pixel action strips and dungeon content | **Local-only; store terms prohibit asset sale/marketing** |
| Tech Dungeon demo | top-down player/enemy/projectile/UI test | **Local-only; no redistribution/resale** |
| Outer Buddies demo | one multi-action 32×32 character family | **Local-only; no redistribution/resale** |
| Legacy Fantasy High Forest | useful 16×16 side-view world/character material | **Local-only pending retained exact terms** |
| Craftpix Undead | 262 PNGs, many discrete 16/32/64/128 cells | **Local-only pending exact captured Craftpix license** |
| Mana Seed Base Demo | 359 PNGs, mostly 512×512 action/direction components | **Quarantine pending exact page license** |
| Raven Fantasy Icons | 6,581 local files; enormous RPG object vocabulary | **Quarantine pending exact redistribution terms; never bulk-shelf** |
| GandalfHardcore Character Pack | 65 uniform 800×448 sheets, likely 32-pixel grids | **Quarantine pending exact source/license** |
| GandalfHardcore Platformer | 72 PNGs; platformer objects/backgrounds/actions | **Quarantine pending exact source/license** |
| Basic Asset Pack | 15 named 64×16 four-frame animals plus Aseprite/GIF | **Quarantine pending source/license** |
| RPG Effect All Free | 252 large effect frames/atlases, about 65 MiB | **Quarantine; no local license** |
| Female Adventurer | 49 common 384×64 strips plus sheets | **Quarantine pending exact source/license** |
| sample(idle&walk) | three PNGs with unrelated geometries | **Quarantine; source unknown** |
| GodotProject | old sample game source/assets/audio plus cache debris | **Reference-only; license/audio provenance absent** |

## Recommended next intake order

1. **Urizen category compiler:** black-key transparency, 12×12 gutter grid, occupied-cell index, category/region labels, searchable object cards, recolor preview.
2. **Robot Warfare taxonomy:** identify actors, directions, projectiles, impacts, and action strips; it is the easiest cleared overhead-combat expansion.
3. **Tiny RPG direct-ZIP animation intake:** select Soldier or Orc, build clips from named strips, preserve the source as local-only, and prove v2 sequence/events without extraction.
4. **Local cat profile:** manually group the 57 frames into named actions, preserve blank cells as unavailable rather than renumbering ambiguously, and use it to prove the Ambient Desk Pet behavior Card. Keep the source local and provide a redistribution-safe fallback for public builds.
5. **License queue:** Mana Seed, Raven, GandalfHardcore, Basic Asset Pack, Female Adventurer, RPG Effects, and the Godot sample.

The importer should display distribution state beside every source and inherited Card. “Successfully imported” must never be presented as “safe to publish.”

## Audit command

```powershell
.\Godot_v4.7.1-stable_mono_win64\Godot_v4.7.1-stable_mono_win64_console.exe --headless --path .\dack res://NewAssetIntakeAudit.tscn
```

This audit reads the ignored local vault and does not belong in public CI unless equivalent private fixtures are provisioned.
