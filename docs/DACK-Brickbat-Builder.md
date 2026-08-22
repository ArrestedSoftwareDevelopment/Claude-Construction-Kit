# DACK Brickbat Builder

## Semantic Power-ups (implemented RAD pass, 2026-08-15)

Brickbat can now interpret cached imported words as power-ups instead of placing
generic capsules over the document. Eligible words receive a translucent colored
"brick-up" treatment that leaves the native source pixels untouched:

- `COPY`, `CLONE`, `DUPLICATE`, `MULTI` → **Duplicate Copy** (multiball, maximum three);
- `DELETE`, `EDIT`, `REDACT`, `LASER`, `ZAP` → **Redaction Beam**;
- `DEADLINE`, `DUE`, `EXTENSION`, `OVERTIME` → **Deadline Extension**, a temporary glowing loss-edge gate;
- `RETURN`, `CURVE`, `ARC`, `SLING` → **Curved Return**, six jai-alai-like paddle returns;
- `MARGIN`, `WIDE`, `EXPAND`, `WIDTH` → **Wide Margins**, a temporary wider paddle.

The mapping is deterministic and consumes only labels already cached by import.
Unknown words remain ordinary targets; gameplay never blocks waiting for OCR.
This is the intended DACK answer to letter-coded capsules: the document's own
vocabulary becomes the pickup language.

### Semantic word-drops (planned)

A semantic target may do more than trigger an effect immediately. When struck,
its **overlay clone** can detach from the page, retain the recognized word as its
label, and fall toward the paddle as a small typographic actor. The source image
and cached OCR record never move. A word-drop has its own runtime identity and
can be beneficial, hostile, neutral, or chaotic; it expires harmlessly when it
leaves the playfield and does not block board completion unless the recipe opts
it in.

The first hostile word-drop is **Cold Snap**:

- `ICE` and `FREEZE` may drop in a cold-blue, clearly telegraphed treatment;
- touching the paddle temporarily locks its movement (default 1.5 seconds;
  creator range 0.5–2.0 seconds) while balls and other actors continue;
- repeated cold contacts refresh the timer only up to the configured cap rather
  than stacking into a long loss of control;
- a thaw flash and countdown communicate exactly when control will return;
- bottom- and side-paddle layouts use the active drain/gravity direction, so the
  word always threatens the paddle rather than blindly falling down-screen.

Recipes expose eligible vocabulary, drop chance, role, duration, appearance,
collision response, and a small maximum-active count. A safe starting ceiling is
three simultaneous word-drops. This contract can later support semantic enemies,
helpful pickups, and counter-words (for example, `HEAT` thawing `FREEZE`) without
coupling those behaviors to OCR or mutation code.

**Status:** Proven play loop; builder/productization in progress  
**Last updated:** August 2026 importer/Brickbat diagnostics pass
**Authority:** Canonical Brickbat rules and builder vocabulary; engineering sequence remains in [`DACK-Optimization-and-Refactoring-Plan.md`](DACK-Optimization-and-Refactoring-Plan.md)

## Identity

**Brickbat** is DACK’s document-native paddle/target-clearing family. It began as an arcade proof, but its product identity is broader:

- ordinary visible letters, words, headings, icons, pillboxes, cells, actors, or accepted regions become targets;
- the cloned document itself is the board;
- clearing reveals the sampled regional background and changes shared terrain;
- optional Word Sense turns destruction into literary bonuses, found poems, word goals, and semantic missions;
- effects can range from quiet office markup to full analog-neon overkill;
- the creator decides which targets bounce, break, pass through, transform, score, or persist.

Historical paddle-and-brick games are useful mechanical references. Product-facing UI should use **Brickbat**, **Paddle / Clearing**, **target**, **letter**, **word**, and **region** rather than another game’s title.

## Canonical Ball/Reserve State Machine

The standard game owns **three total served balls**.

1. **New Game**
   - Restore the configured new-game Snapshot/variant.
   - Set `ballsRemainingToServe = 3`.
   - Clear transient balls, bonuses, cooldowns, and round score.
   - Serve one ball and decrement the reserve to `2`.
2. **Ball In Play**
   - One served ball begins active.
   - A multiball bonus may create additional active balls up to the configured on-screen cap (default/cap: `3`).
   - Bonus-created balls do **not** consume the reserve.
3. **Partial Loss**
   - If one active ball is lost while another remains, play continues.
   - No reserve ball is served while any active ball remains.
4. **All Active Balls Lost**
   - If `ballsRemainingToServe > 0`, serve exactly one and decrement the reserve.
   - Preserve score, destroyed targets, clone mutations, OCR labels, word ticker, and applicable power-up state.
5. **Final Loss**
   - If no active ball remains and `ballsRemainingToServe == 0`, the run ends.
   - The board remains visibly deformed until the creator/player explicitly chooses **New Game**, **Restore Snapshot**, or another configured reset action.

Switching to another playset does not implicitly restore the page. Platformer, Pinball, Snake/Maze, or another toolkit may inherit Brickbat’s holes. Reset/persistence policy is an explicit level setting.

## Cleared-Playfield State

`BoardCleared` is a first-class Brickbat state, distinct from `FinalLoss`, a temporarily empty target query, and the global decision to restore the Snapshot. For imported documents, the default completion recipe is **Close Enough**: complete when ten or fewer required word targets remain. The last fragments often act as satisfying organic decoys, while demanding exact zero can turn importer uncertainty into a scavenger hunt without an end. Builders may choose Exact Clear (`0`), a different remaining-target threshold, a percentage, or an explicit required bank. Optional decoration, persistent actors, bonus targets, synthetic power-up words, and excluded paddle-apron content do not prevent completion unless the recipe opts them in.

The default 1.0 behavior is **Complete and Hold**:

1. stop ball simulation cleanly after the final resolved hit;
2. preserve the score, word ticker, OCR labels, effects, and deformed working clone;
3. present a clear completion banner/count-up without restoring or changing the source;
4. wait for an explicit New Game, Restore Snapshot, playset switch, or level transition.

The builder should later expose a small `On Board Cleared` behavior card with these reusable policies:

- **Complete and Hold:** end on the cleared clone; the safe default;
- **Bonus Run:** keep the balls active for a timed score/effect celebration with no phantom collisions;
- **Next Wave / Refill:** instantiate the next authored target bank without restoring unrelated mutations;
- **Reveal Boss:** activate a hidden actor or encounter assembled from the same Cards system;
- **Advance Page/Room:** move to the next admitted Snapshot or stitched-page tile;
- **Switch Playset:** hand the cleared/deformed clone to Platformer, Pinball, Snake/Maze, or another configured family;
- **Free Play:** leave an empty board running until the player exits, primarily for effects, toys, or creator testing.

Completion policy, required target groups, transition delay, effects/sound, score bonus, and clone persistence are saved level data. No cleared-screen behavior may silently reset the board or modify the creator's original source.

`P`/Play resumes the current run. It must not restore targets, serve a fresh
stock, clear the poem, reset score, or rebuild power-ups. **Relaunch Brickbat**
is the explicit command for a new run from the current authored recipe; Restore
Snapshot remains the distinct command that also restores clone pixels.

## Target Model

Brickbat targets are stable environmental/object IDs, not rectangles rediscovered every frame.

Target sources:

- letter/glyph;
- word;
- line, heading, or paragraph;
- icon, button, pillbox, cell, or detected UI region;
- actor/enemy/object card;
- creator-painted region;
- semantic label or category;
- target group/bank.

### Gantt color-bar target recipe (planned)

The Gantt Chart Brickbat demonstration promotes detected colored schedule bars
from the structural/object analysis layer. Each accepted bar remains one visible
native-resolution source object, but the recipe subdivides its bounds into a
row of **invisible Brickbat target segments**. The collision pieces are gameplay
metadata; DACK does not draw replacement orange/colored bricks over the chart.

- Bar admission uses coherent fill color, rectangular extent, timeline/grid
  alignment, and minimum thickness. Gridlines, cell borders, legend swatches,
  selection highlights, text labels, and blank cells are excluded or presented
  for creator confirmation when ambiguous.
- Slicing may follow underlying timeline cells when reliable, otherwise a
  bounded creator-selected segment width. Children receive stable IDs derived
  from the parent bar and slice ordinal, never fresh rectangles rediscovered
  during play.
- A hit resolves one segment. The configured mutation may erase/fade only that
  portion of the Working Clone, damage the whole bar, reveal progress beneath
  it, or leave the visible chart unchanged while scoring the invisible target.
  The immutable Snapshot and source spreadsheet are never edited.
- Parent/child state supports partial damage, whole-bar bonuses, bank completion,
  and accurate cleared-board accounting. Adjacent bars of the same color remain
  separate objects unless the creator explicitly joins them.
- Understand mode can preview bar bounds and segment seams; normal Play hides
  all collision overlays.

This is feature inventory only. Implementation begins after the current
architecture refactor and its persistence/UI regression suite are complete.

### ANSI Target-Table Mode

Brickbat may use an ANSI/ASCII/CP437 render as a visual target-wall or table skin, especially on a blank or nearly blank text document. The art supplies color, framing, logos, and atmosphere; the active target model still comes from accepted letters, words, icons, cells, or creator-painted regions.

Composition policies:

- `opaque-art`: ANSI art is the visible wall/table and only explicitly promoted cells/regions are targets;
- `text-over-art`: native text/target regions remain legible above a dimmed ANSI image;
- `background-mask`: the shared background map lets ANSI color show through while target ink remains native;
- `art-only`: no destruction targets are inferred until the creator adds a target recipe.

Brickbat art cards should include board skins, logos, target-wall frames, bonus banners, paddle/ball skins, score typography, and letter-shard palettes. A visual card never creates a target or collision rule by itself. The creator may promote selected ANSI cells or color regions into letter/word proxies, but the promotion is explicit and reversible. This keeps the King Diamond-style ANSI look compatible with exact one-letter/one-word clearing and with cross-playset mutation.

Each target can define:

- presentation and authority;
- collision mode: `Bounce`, `PassThrough`, `Destroy`, `Damage`, `Transform`, `TriggerOnly`, or conditional;
- hit points;
- score/base multiplier;
- background/mutation recipe;
- Word Sense label/category;
- group/bank and completion event;
- bonus deck;
- effect/sound profile;
- persistence policy.

The 1.0 Brickbat target recipe is **Word only**. The earlier Letter option exposed permissive physical ink components as though they were reconstructed typographic characters; dividers, antialias fragments, and partial strokes could therefore become targets. Letter-level destruction remains an internal effects/projectile capability and a future importer goal, but it does not return as a creator-selectable Brickbat accuracy mode until character identity, collision, OCR association, and erasure share a reviewed reference mask. A word hit must never erase an unrelated adjacent word merely because their bounding boxes touch.

## Text Clearing

Text clearing uses the shared Snapshot environmental model:

1. Query nearby target IDs through the spatial index.
2. Select the exact target according to the current granularity/recipe.
3. Mark it inactive immediately so collision and every playset agree.
4. Fill/mask its bounded anti-aliased component using the cached regional background model.
5. Clean only the small padded dirty region.
6. Commit visual mutations at most once per simulation frame.
7. Record an undoable/persistable mutation.

Small leftover components below the configured “period-sized” threshold may fade or be cleaned, but cleanup must remain bounded so it cannot eat valid punctuation or nearby light text.

## Paddle and Deflection

Builder controls:

- bottom, top, left, or right paddle;
- paddle length/thickness;
- mouse/direct, keyboard, assisted, or AI movement;
- acceleration/smoothing;
- edge clamp and dead zone;
- flat, curved, sticky, magnetic, split, or temporary side paddle;
- deflection curve by impact point;
- minimum/maximum outgoing angle;
- spin/english and speed gain;
- ball speed tiers and maximum speed.

The default deflection should give deliberate control: center hits return a straighter angle; edge hits produce stronger lateral angles; a minimum vertical/horizontal component prevents boring near-flat or near-vertical loops.

Any document content behind the paddle/drain/serve zone may be neutralized by an explicit reversible **preflight mutation**. The area below a bottom paddle (or beyond the equivalent drain edge) receives a translucent patterned veil: source pixels remain visibly present for immersion, while target admission and collision still treat the protected lane as non-playable.

## Multiball

- Maximum active balls: `3`.
- Default cooldown: approximately `30 seconds`.
- Multiball never consumes reserve balls.
- Ball speed may scale with active count: three faster than two, two faster than one, within a readable maximum.
- Effects and sound must not obscure the balls; active balls redraw on the gameplay-critical layer and may use high-contrast/inverted treatment while spectacle is active.

The builder may expose a smaller cap/cooldown, but ordinary presets should not exceed three.

## Laser

The literary/arcade laser is a reusable beam profile:

- roll strength `1–10`;
- map it to `10–100%` of the available travel distance and/or an authored deletion budget;
- arm briefly, then fire at a semi-random readable moment;
- aim along the paddle’s inward axis;
- focus toward an eligible nearby target column/row without snapping unpredictably across the board;
- erase/score intersected targets up to the strength budget;
- show charge, beam, impact, score, and sound as separate effect events.

Higher strength must reliably clear more eligible letters/words, not merely draw a longer cosmetic line. The builder can change the beam to score, reveal, recolor, transform, or damage rather than erase.

## Literary Bonus Deck

Starter bonuses:

- **Footnote:** widen the paddle and add a citation-tail effect.
- **Plot Twist:** sharply alter the next controlled deflection.
- **Second Draft:** save one miss and rewrite the ball into play.
- **Red Pen:** temporary pass-through text deletion.
- **Bookmark:** place a temporary relaunch/checkpoint position.
- **Alliteration:** chain compatible labeled words once Word Sense resolves them.
- **Marginalia:** create a temporary side paddle.
- **Quotation:** protect or duplicate a labeled word instead of deleting it.
- **Run-On Sentence:** temporary uninterrupted pass-through chain.
- **Thesaurus:** transform one semantic target/bonus category into another.

Geometry-only fallback names/effects are always available. OCR/Word Sense enriches the deck; it never gates play.

Power-ups are cards with:

- eligibility/rarity;
- cooldown and duration;
- stacking rule;
- target filter;
- gameplay commands;
- effect/sound profile;
- geometry-only fallback;
- Word Sense upgrade.

## Word Ticker and Found Poems

When a destroyed target has a label, push it into the HUD ticker. The current **Found Poem** presentation keeps a rolling `7–10` recognized-word window in destruction order and balances it across three short lines (`2/3/2`, `3/2/3`, `3/3/3`, or `3/4/3`). It deliberately does not claim syllable-perfect haiku; it produces compact accidental office poetry while character/word meaning remains optional. Unknown targets use restrained fallbacks rather than flooding the poem with `TEXT`.

Brickbat's speculative runtime OCR queue is off by default. When the creator
explicitly enables it, the queue stops once the ten-word Found Poem window is
full. Exact labels already cached for targets remain usable without further
recognition. A packaged `words.json` analysis cache lets authored levels begin
in this quiet state immediately; semantic missions, creator recapture, or
explicit OCR tools may independently request additional recognition.

Semantic preparation should first inspect the complete cached document
vocabulary, not only a fixed handful of literal words. Curated synonyms,
document/app profiles, and creator mappings may promote suitable labels into the
power-up deck. If fewer than the recipe's minimum semantic targets exist, DACK
may deterministically scatter a small number of synthetic typographic pickups in
accepted whitespace. They are overlay objects with their own IDs and a clearly
DACK-authored treatment—not OCR results, source text, or clone mutations.

The default document-neon effect palette should be deliberately high saturation
and high chroma. Monochrome office pages provide the negative space; explosions,
word bursts, beams, gates, and semantic outlines provide the color. Gameplay
balls/projectiles retain the highest contrast and draw priority.

The Office Platformer-to-Brickbat playtest made accepted menu/button strips more
compelling to destroy than ordinary prose. This validates mixed target recipes:
words remain the completion backbone, while recognized buttons, pills, icons,
tool strips, and other UI elements can become high-value bonus targets or enemy
objects without being misrepresented as OCR words.

The HUD:

- starts in detected whitespace;
- can be dragged/pinned in Build mode;
- fades/slides on ball approach;
- never becomes collision;
- preserves its position in the level;
- recomputes automatic placement only when its size, source/mutation generation, or avoidance map changes.

## Effects and Sound

Brickbat calls the shared effects/audio libraries:

- target flash, paddle tick, sparks, shock ring;
- word or component-letter shrapnel;
- score caption and combo typography;
- multiball bloom;
- laser charge/fire/impact;
- ball lost, serve, round banner, and game-over count-up.
- optional comic captions selected from the shared onomatopoeia vocabulary (`POW`, `BANG`, `BOOM`, `KABOOM`, `ZAP`, `PEW PEW`, and related variants).

Each burst may choose a strong solid color, scale, rotation, vector/spline motion, and palette family. Spectacle opacity/quantity adapts to quality and accessibility settings. Balls, paddle, targeting, and required HUD information remain readable above effects.

The shared **Onomatopoeia** toggle is presentation-only. Off means no comic impact words are drawn; it does not disable scoring, sound, target erasure, letter shrapnel, or gameplay. The same policy is available to Platformer, Pinball, Overhead, Snake/Maze, and UI feedback so a creator can establish one coherent tone for a playset.

## Family Contributions to the Shared Shell

Brickbat contributes controls, cards, shelves, inspector schemas, overlays, and
validation to the accepted stable task workspaces. It does not own a separate
Builder page or a family-local session spine.

| Stable workspace | Brickbat contributions |
| --- | --- |
| **Overview** | Preset summary, board readiness, ball/reserve state, target count, warnings, and family-specific run diagnostics. No New/Open/Save/Play controls. |
| **Player** | Paddle side, size, response, deflection, and control mapping. |
| **Actors** | Balls, active cap, speed tiers, launch randomization, destructible enemies, and actor-target behavior. |
| **World** | Target source/granularity, filters, hit points, collision/pass-through policy, mutation recipe, blast cleanup, persistence, and Board Skin/Art Card composition. |
| **Logic** | Reserve rules, bonus deck, rarity, cooldowns, laser strength/aim/delay, deletion and scoring rules, values, combos, completion rules, and multipliers. |
| **Effects** | HUD layout/fade, word ticker, typography, visual intensity, sound hooks, and accessibility profiles. |
| **Assets** | Paddle, ball, target-wall, ANSI board, logo, bonus, effect, typography, and sound cards. |
| **Understand** | Target masks, collision proxies, erased/damaged regions, OCR/Word Sense state, fallback labels, background confidence, and performance diagnostics. |

The earlier proof of concept grouped these as eleven collapsible family sections:
Session, Paddle, Balls, Targets, Mutation, Bonuses, Laser, Scoring, Word Sense, Board
Skin/Art Cards, and HUD/Effects/Sound. That list remains useful domain vocabulary,
but the **Session** section is retired. New/Open/Save, snapshot restoration,
Play/Build transport, Boss, close/return, and source capture are global shell
commands. Brickbat can expose explicit family rule actions such as **Serve Ball** or
**Reset Brickbat Round**, but those actions must not impersonate global lifecycle
commands.

All family controls are descriptors feeding the shared Inspector and session state.
Brickbat also does not own effects drawing, OCR process management, or document
analysis; it consumes those shared services.

## Current Proof vs. Product Work

| Area | Status |
| --- | --- |
| Letter/word target creation and clone erasure | Proven |
| Three-ball reserve loop | Proven; formalized here |
| Multiball, laser, literary effects, word ticker, sound | Proven at RAD depth |
| Draggable/whitespace-aware HUD | Proven at RAD depth |
| Actors/enemies as destructible targets | Proven |
| Stable region IDs/spatial index/batched mutation | Planned in active optimization pass |
| Schema-driven workspace contributions and target cards | Planned |
| Versioned persistence and replayable deterministic tests | Planned |
| Semantic missions/bonus decks beyond starter rules | Exploratory after Word Sense/product spine |

Implementation sequencing and performance gates are intentionally not duplicated here; follow the active optimization/refactoring plan.
