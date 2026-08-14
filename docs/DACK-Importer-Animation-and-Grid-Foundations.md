# DACK Importer, Animation, and Grid Foundations

- **Status:** Implemented foundation / proven generated fixtures
- **Baseline:** 2026-08-11
- **Scope:** deterministic sprite cells, arbitrary animation sequences and timeline events, seeded grid generation

This work converts three useful lessons from the purchased local reference vault into original, releasable DACK infrastructure. No purchased image, source file, executable, or archive is copied by the implementation or its tests.

## 1. Deterministic sprite-sheet cells

`SpriteSheetSlicer` owns regular source-grid geometry. A `SpriteSheetGridSpec` records cell size, origin, inter-cell gap, and optional row/column limits. A zero limit means “use every complete cell that fits.” Partial cells are rejected rather than silently creating a malformed final frame.

The same calculator now drives both existing regular-grid imports and named horizontal-strip imports in `SpriteAnimationSet`. It therefore replaces two local slicing interpretations with one rule while preserving the shared foot-baseline correction used by grid actors.

The generated regression strip is 304×16 pixels: exactly nineteen 16×16 cells with distinct markers. The audit verifies:

- exactly nineteen cells;
- first and last coordinates;
- no overlap between adjacent cells;
- no empty admitted cell;
- no dependency on purchased artwork.

### Intake-grid hook

The future interactive sprite intake overlay should edit a `SpriteSheetGridSpec`, not move independent frame rectangles by default. Creator changes to cell width, height, origin, horizontal gap, vertical gap, rows, and columns can therefore preview through the exact same geometry used at runtime. Irregular atlases remain a separate explicit layout mode.

## 2. Animation clips are sequences, not merely ranges

`AnimationClipDefinition` represents an action as an ordered list of source-frame indexes. The list may skip frames, revisit frames, repeat one frame, or run in either direction. `FromRange` remains a convenience for the current range UI, and its ping-pong expansion turns a three-frame clip into five positions: `0, 1, 2, 1, 0`.

`AnimationTimelineEvent` binds behavior to a sequence position. Initial event kinds are sound, projectile, hitbox on/off, impact, effect, and a custom extension.

Attaching events to sequence positions is important. A source frame can appear twice in one action but fire a projectile only on the intended occurrence. The generated PixelMob-style fixture proves a non-contiguous, repeated ten-position sequence and a projectile event without importing PixelMob code or art.

Existing range-based runtime clip construction now resolves through this sequence model. This gives the current actors the same foundation while keeping their saved behavior compatible.

### Initial editor integration — implemented 2026-08-11

Each Sprite Studio action now has a compact second row for an optional exact Sequence and Events lane. Leaving Sequence blank preserves Start/End behavior. Explicit displayed-frame numbers may skip or repeat frames, preview in their exact authored order, and override the matching runtime action when labels are applied. Ping appends the reverse path.

Events use one-based playback positions, for example `3:Projectile=default-shot; 5:Sound=pew`. The editor validates positions, kinds, and frame bounds. Version 2 `.dackanim.json` manifests persist displayed/internal sequences and zero-based event positions; version 1 Start/End manifests remain loadable.

The clip definition travels with an applied runtime animation set, but gameplay event dispatch is the next boundary: the simulation clock must emit each crossed timeline event exactly once, including low-frame-rate catch-up, looping, one-shot, and reverse/ping-pong cases. Authoring and persistence are implemented; event-driven projectile/sound/hitbox execution is not yet claimed.

## 3. Seeded grid generation

`GridGenerationService` is independent of a particular playset. Its first proven generator is an iterative depth-first maze with explicit width, height, and seed; stable local randomness; solid outer boundaries; walkable endpoints; and one connected carved floor network.

The fixture proves identical output for identical seeds, different output for a different seed, reachable endpoints, and closed boundaries. It does not yet render a maze or turn it into Cards. Generation creates semantic cells; a later adapter chooses whether walls become text regions, paragraph objects, platforms, tiles, hazards, or invisible navigation data.

### Extension order

1. Room-and-corridor generator.
2. Document-mask constraints and creator-authored keep-out regions.
3. Cave/cellular generator.
4. Walker/tunneling generator.
5. Rectangular and hexagonal neighborhood adapters.
6. Conversion into level objects, Environment Map regions, and pathfinding graphs.

All generators should accept a seed, have deterministic fixtures, and return semantic data before visuals. Generation must never mutate the captured source or clone merely by being previewed.

## 4. Verification

Build:

```powershell
dotnet build .\dack\Dack.csproj
```

Run only the generated foundation scene:

```powershell
.\Godot_v4.7.1-stable_mono_win64\Godot_v4.7.1-stable_mono_win64_console.exe --headless --path .\dack res://FoundationAudit.tscn
```

Expected final line: `FOUNDATION FIXTURE AUDIT PASS: sprite grid, animation sequence/events, seeded maze`.

The dedicated scene avoids booting screenshots, OCR, actors, audio, or the editor UI. This makes importer and generator regressions quick to isolate.

## 5. Performance and ownership

- Cell calculation is proportional to the number of cells, not the number of image pixels.
- Transparency checks scan only admitted cells and remain an import-time operation.
- Animation resolution is proportional to clip sequence length and produces the runtime frame array once.
- Maze generation is linear in the carved grid size and allocates one grid, one path stack, and one four-entry candidate buffer.
- Imported source geometry belongs to the asset definition; a placed actor keeps only its definition reference and overrides.
- Generated grids belong to level-generation data until explicitly committed as level objects.
- Purchased-vault paths remain developer input only and cannot become export dependencies.
