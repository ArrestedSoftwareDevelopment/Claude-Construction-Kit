# DACK Ambient Toys and Desk Pets

**Status:** LO-0 live idle and early LO-1/LO-2 interaction/pointer behavior implemented experimentally

**Live runtime dependency:** Cat behaviors begin after the transparent,
click-through, globally Boss-safe LO-0/LO-1 gates in
[DACK Live Desktop Overlay Pipeline](DACK-Live-Desktop-Overlay-Pipeline.md).
The toy may receive live pointer intent without continuous screen capture or OCR.

## Purpose

Ambient Toys are the lowest-intensity expression of DACK: small actors that inhabit a cloned document or desktop without demanding that the user play a conventional game. A cat, creature, vehicle, worker, garden, or tiny squad can explore the page, react to activity, and accept brief invitations to play.

This is not a virtual-pet obligation loop. The default has no hunger, neglect, sickness, permanent loss, or productivity punishment. Ignoring the actor is always safe. The toy should add life to the workspace, not become another inbox.

## Flagship Desk Pet

The first complete Ambient preset should be a **Desk Cat** assembled from the same reusable Cards as other actors:

- Actor Card: sprite, scale, baseline, shadow, collision, animation clips, and optional sounds.
- Behavior Cards: idle, groom, sleep, wander, investigate, sit on a text line, follow, flee, and play.
- Perception Card: pointer position, nearby document geometry, text surfaces, edges, hazards, recent activity, and optional semantic words.
- Interaction Cards: laser chase, string/toy chase, pointer greeting, word pounce, and optional collectible play.
- Presentation Card: ambient opacity, shadow, allowed effects, reduced-motion behavior, and whether the actor may appear over UI or only inside the playfield.

The pet can sit on headings, walk along text baselines, jump between paragraphs, peer over a window boundary, sleep in detected whitespace, or investigate a newly captured region. It never alters the live source. Any paw prints, displaced letters, or scratched-up words exist only in the clone and are opt-in.

### Cat-local behavior card

Right-clicking the Desk Cat in Build mode opens a compact, cat-themed behavior
card at the pointer rather than forcing a round trip through the full Actor
workspace. Its first durable settings are Observe, Watch Pointer, Chase Pointer,
or Laser Pointer; Bash Letters and Words; Wander When Idle; and Nap When Idle.
It also offers a Pounce preview and an explicit route to the complete Actor Card.
The card is a contextual projection of the same actor/behavior data, not a second
source of truth, and its values persist with the placed cat instance.

The embedded skin comes from ToffeeCraft's Cat User Interface free atlas. It is
packaged as functional DACK UI under the creator's project-use terms and is never
exposed as a raw UI asset, frame export, or downloadable shelf item. Non-pointer
and accessibility routes remain required before this contextual menu is treated
as the only way to reach any durable setting.

## Laser Pointer Chase

Laser chase is a first-class optional behavior, not a hardcoded cat exception. It converts a pointer target into movement intent so the same capability can later drive dogs, insects, homing enemies, training dummies, or lure mechanics.

### Player experience

- The creator enables **Laser Pointer Chase** on the actor or Ambient preset.
- A dedicated play command or held binding produces a clearly virtual dot inside the cloned playfield. Normal Windows pointer behavior is not secretly repurposed.
- The actor notices the dot within its configurable perception radius, stalks it, runs or climbs toward it, anticipates motion, pounces using a parabola, overshoots occasionally, searches briefly when it vanishes, then returns to ambient behavior.
- Short cooldowns, imperfect anticipation, and weighted variation prevent the response from looking like rigid cursor tracking.

The first live implementation exposes two Laser target policies:

- **Pointer Offset:** the rendered lure stays at a creator-selected pixel distance
  and angle from the real pointer. This lets the user lead the cat without asking
  it to attack the pointer itself. Screen-angle convention is `0°` right, `90°`
  down, `180°` left, and `-90°` up.
- **Autonomous:** the lure independently chooses bounded destinations and glides
  between them at varied intervals. It provides a hands-off desktop toy and a
  repeatable test source for pursuit, anticipation, pounce, and pathfinding.

Autonomous targeting observes the locomotion toggle. With **Use frozen text
surfaces** enabled and a valid map bound, destinations are sampled from analyzed
line surfaces and the Motor seeks reachable upward steps toward them. With the
toggle disabled, destinations are sampled freely from the usable screen. Both
are intentional presets: document-inhabiting pet versus unconstrained desktop
toy.

Both policies render a distinct red/white laser dot. They share the same target
Intent; only the target provider differs. The offset distance and direction are
stored with the actor instance. Autonomous timing/area controls can join the
card after the initial motion is tuned.
- Laser play stops immediately on Escape/Boss Key, loss of playfield focus, opening a blocking editor, or disabling the interaction.

### Behavior states

`unaware → notice → orient → stalk → chase → pounce → recover → search/bored → ambient`

Each transition is data-driven. Useful whole-number properties include notice range, interest chance, reaction delay, chase speed, pounce distance, overshoot, search time, boredom limit, and cooldown. Terrain capabilities remain authoritative: a cat cannot run through a solid paragraph merely because its target is on the other side, and it uses ladders/climbable text only if its Card permits them.

### Input and safety

- Pointer sampling produces a target intent; it never directly writes actor position. The Motor, terrain rules, and physics remain responsible for movement.
- The target is clamped to the current authored playfield and transformed through the same source/Snapshot/playfield/window/DPI mapping as every object.
- The feature does not inject input into other applications, click the underlying document, or move the real Windows pointer.
- A pointer-hidden gameplay mode may render the laser dot instead. Accessibility settings can retain the normal pointer, enlarge the dot, change its color, or use a keyboard-driven target.
- Reduced-motion mode limits acceleration, camera response, particles, and rapid direction changes. No strobing is required.

## Activity and document reactions

Ambient actors consume the shared Activity Event Map rather than polling applications independently. Presets may react to:

- typing or accepted text changes by looking toward, approaching, or celebrating the affected region;
- scrolling by riding, hopping, retreating, or briefly hiding;
- pointer motion by watching without necessarily chasing;
- an opened region or window by investigating its boundary;
- inactivity by grooming, sleeping, wandering, or leaving the stage;
- OCR-resolved words by preferring amusing targets such as `CAT`, `FISH`, `NAP`, or creator-authored lure words.

OCR is not required for the Desk Pet to function. Snapshot geometry and pointer intent provide the complete base loop; stored OCR merely enriches reactions.

## Text-aware live locomotion milestone

The next cat milestone binds the last explicitly accepted Snapshot Environment
Map to the live overlay's desktop-pixel transform. It does not restart continuous
OCR. The cat's Motor will query text baselines, word/paragraph solids, whitespace,
gaps, creator-authored climb surfaces, and monitor bounds from that coherent map.

Initial rules:

1. run along the current text/platform support rather than only the taskbar floor;
2. stop, turn, or plan a jump at a detected gap or obstacle;
3. jump between reachable text lines/paragraph ledges using the shared parabola
   and gravity contract;
4. climb text only when both the actor and surface allow it, respecting line
   spacing and creator overrides;
5. prefer an authored ladder when it is the valid route;
6. fall safely to a lower discovered surface, with no desktop-toy death penalty;
7. show the bound Snapshot age and suspend semantic movement when alignment is
   stale or invalid rather than walking through apparently solid text.

This is the first proof that Live Desktop actors and Snapshot games consume the
same Environment Map. Jump/Climb transitions belong to the Locomotion state lane;
laser and pointer choice remain target Intent providers.

**Experimental implementation checkpoint (2026-08-14):** `PlayfieldSurface`
now exports an immutable live-text DTO containing Snapshot/revision identity,
native pixel size, application boundary, and word-bounded line segments. The live
overlay registers it at native 1:1 pixels from monitor 0's top-left, leaves any
remaining monitor space outside the semantic map, and reports the binding in Interaction Mode. The
cat can currently stand/land on line tops, fall from their ends, jump toward a
nearby higher line, and crawl upward through closely spaced overlapping lines.
Text-mesh word cells, not broad analysis-line or UI-container parents, determine
each segment's horizontal extent; unusually large whitespace gaps split a line
into separate surfaces. This prevents a short label from becoming an invisible
full-width platform.

Watch Pointer changes gaze only and never supplies vertical movement intent.
Direct pointer pursuit has a conservative upward-attention range so a pointer
passing over a high toolbar cannot send the cat into a confused climb. A virtual
laser remains an explicit play target and may intentionally request longer
vertical routes.
The behavior card includes a **Use frozen text surfaces** toggle. Missing or
oversized geometry falls back to the usable desktop floor. This is the first
motor slice, not finished pathfinding: creator-authored ladders, route planning,
paragraph collision sides, baseline calibration, staleness confirmation, and
more natural jump selection remain ahead.

**Route-mapping checkpoint (2026-08-14):** the frozen word-surface set now
builds a bounded navigation graph. Plausible walk, jump, close-climb, and drop
transitions are weighted edges; a short A*-style search selects only the next
useful waypoint toward the current pointer or laser intent. It replans at a low
cadence or when the target moves materially, falls back to direct movement when
no credible route exists, and never mixes input reading into actor motion. This
is intentionally the first shared `Intent -> Route -> Motor` slice rather than
a cat-only behavior hack. Authored ladders, hazards, one-way surfaces, actor
ability profiles, and multi-step animation anticipation remain later graph data.

## Performance contract

Ambient must be cheaper than an active game:

- sleeping or offstage actors are event-driven rather than running full perception every frame;
- decisions run at a low fixed cadence, while rendering interpolates smoothly;
- perception uses the shared environmental map and cached Snapshot analysis;
- background OCR stays off unless explicitly enabled, and ordinary play uses stored import results;
- sound concurrency, particles, and actor count have conservative defaults;
- losing focus or invoking the Boss Key immediately suspends simulation and audio.

The first target is one actor with negligible impact during normal office work. Crowds, litters, flocks, and multiple-monitor wandering are later presets over the same scheduler, not special alternate engines.

## Editing and packaging

Ambient actors use normal DACK Cards and Shelves. A creator can drag a pet onto the playfield, edit its placed instance in the Inspector, or open the complete Actor/Sprite Studio only when animation work is needed. The lightweight playfield Inspector can swap behaviors, sounds, effects, perception range, and laser-chase settings without a round trip.

Every inherited asset keeps its provenance and distribution capabilities. A locally licensed sprite can prove behavior without becoming public content. If an asset forbids redistribution, its Card must not enter the repository, a default public shelf, or a hub package; public presets substitute redistribution-safe art or fail packaging with an actionable explanation.

For Elthen's 2D Pixel Art Cat Sprites specifically, the identified license permits local project use and modification but prohibits redistribution and imposes additional no-blockchain and no-AI-training restrictions. It is therefore a good local behavior/import fixture, not the art for DACK's publicly shipped starter pet.

Mattz Art's FREE Cat 2D Pixel Art is the admitted built-in baseline. Its license expressly allows personal/commercial game-project use and modification while requiring the art to remain part of a project rather than being redistributed **as a game asset**. DACK honors that distinction technically: it renders the installed cat as a functional actor, permits gameplay-instance configuration, stores only its built-in ID in ordinary levels, and allows incorporation into compiled playable games. Sprite Studio can tune labels, endpoints, sequences, timing/loop flags, and events using functional previews, while pixel editing and loose or derived art export remain disabled. A portable package that carries the pixels must remain a playable project, not an editable asset bundle. Mattz Art receives a courtesy credit.

## Definition of done for the first prototype

1. A redistribution-safe placeholder cat can be placed from the Ambient shelf.
2. Idle, walk/run, groom, sleep, paw, jump, scared, and recovery clips can be mapped or explicitly marked unavailable.
3. The actor finds text floors and whitespace resting areas using the shared Snapshot map.
4. Laser Pointer Chase follows the intent/Motor boundary and respects collision, range, cooldown, pause, and Boss Key.
5. The actor remains non-demanding when ignored and consumes negligible CPU while asleep.
6. Save/load preserves the Actor Card, placed-instance overrides, current ambient state policy, and interaction settings.
7. Public packaging refuses restricted source art while retaining a fallback actor and the behavior configuration.
