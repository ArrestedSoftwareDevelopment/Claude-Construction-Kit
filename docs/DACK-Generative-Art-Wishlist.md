# DACK Generative Art Wishlist

- **Status:** Exploratory art-production inventory
- **Purpose:** Define what DACK should generate, how generated masters become
  reliable game assets, and which visual experiments provide the most reusable
  value.
- **Priority rule:** The document, desktop, and its typography remain the star.
  Generated art should reveal, react to, or transform that material—not cover
  it with a conventional game background.
- **Intake procedure:** Use
  [`DACK-Generated-Asset-Intake-Runbook.md`](DACK-Generated-Asset-Intake-Runbook.md)
  for parallel OpenArt handoff, alpha verification, quarantine, diagnostics,
  metadata, smoke testing, provenance, and admission.

This is intentionally a wishlist, not a delivery schedule. OpenArt and similar
services provide many specialized models, so DACK should use a small benchmark
set to discover which model is best at each job instead of forcing one model to
make every kind of asset.

## 1. Art Direction

DACK's signature look should combine four visual languages:

1. **Document-native:** actors appear to emerge from letters, words, charts,
   icons, windows, and office controls.
2. **Construction-kit readable:** silhouettes remain legible at 32–64 pixels,
   objects communicate their purpose immediately, and handles/anchors are
   visually distinct from play art.
3. **Textmode spectacle:** ANSI/BBS, terminal, cracktro, typewriter, rubber
   stamp, photocopy, correction-fluid, and office-machine imagery.
4. **Controlled excess:** impacts and rewards may become saturated, kinetic,
   typographic, and joyfully over-the-top while the underlying document remains
   crisp.

The desired result is not one homogeneous art style. It is a family resemblance:
strong silhouettes, deliberate palettes, visible typography, and the sense that
the computer screen itself has become alive.

## 2. Transparency and Master-Asset Strategy

Assume raster generations will **not** contain trustworthy transparency. Never
accept a checkerboard painted into an image as alpha.

### Preferred production routes

| Asset kind | Preferred master | Production route |
| --- | --- | --- |
| Symbols, silhouettes, logos, UI glyphs | SVG | Generate/import SVG, inspect paths, normalize viewbox, rasterize at required sizes |
| Actors and props | Large raster on a flat matte | One subject, one pose, no floor or cast shadow; remove a deliberately chosen matte and manually inspect edges |
| Glows, lasers, fire, particles | Raster on black | Use additive/screen compositing when suitable; keep black out of the color payload |
| Pixel art | High-resolution concept or isolated raster | Curate silhouette first, then deliberately redraw/quantize into DACK's palette and pixel grid |
| Decorative panels and table art | Opaque raster/SVG | Treat as an underlay Card; no alpha required when the rectangular boundary is intentional |
| Text/letter effects | SVG paths plus procedural runtime effects | DACK supplies the actual word/glyph; generated art supplies frames, ornaments, masks, and motifs |

### Matte extraction rules

- Ask for a single flat background color that does not occur in the subject.
- Avoid gradients, texture, floor contact, fog, glow, and cast shadows in an
  extraction master.
- Preserve a high-resolution source; derive game sizes from the admitted master.
- Store the matte color, crop, baseline, pivot, and extraction tolerance in the
  asset recipe.
- Inspect pale fur, smoke, hair, antialiasing, and interior holes manually.
- Generate shadows separately. DACK's runtime light direction and actor baseline
  should control them.

### Baked-checkerboard failure and recovery policy

Some raster generators respond to “transparent background” by painting a gray
checkerboard into a fully opaque RGB image. DACK must inspect the actual alpha
channel; visual resemblance to a transparency preview has no evidentiary value.

- If meaningful alpha exists, retain it and still inspect edge halos.
- If the background is a baked checkerboard, reject it as a transparent master.
  It may be kept as a visual concept, but checkerboard recovery is an emergency
  salvage path rather than the production default.
- Regenerate extraction masters against one deliberately excluded chroma color.
  Require generous padding, no cast shadow, no glow, and no occurrence of the
  matte hue in the subject.
- Remove only matte-colored pixels connected to the outer image border. This
  protects similarly colored interior detail better than deleting every matching
  pixel globally.
- Feather the recovered alpha at the subject boundary and remove matte spill
  from partially transparent pixels.
- Reject the extraction if the connected matte covers suspiciously little of
  the image or consumes most of it; a human previews the result over light,
  dark, and saturated diagnostic backgrounds before admission.
- Store the key color, tolerance, feather, crop, and tool version as the
  reproducible extraction recipe.

The development helper `tools/Extract-GeneratedMatte.ps1` implements this
border-connected chroma-matte experiment. It is an intake fixture, not yet the
final cross-platform asset-compiler contract.

### Optional segmentation providers

An external foreground-segmentation tool may produce a better alpha mask than
chroma recovery, especially around antialiased mechanical edges, hair, fur,
smoke, and pale objects. [OpenArt's background remover](https://openart.ai/highlights/remove-background)
is the first candidate: its published workflow accepts an uploaded image and
returns a transparent result. DACK must treat this as an optional authoring
provider, never a runtime or build dependency.

Evaluate providers against the same quarantined fixture and retain both inputs
and outputs. Admission requires evidence for:

- actual 32-bit alpha rather than another painted checkerboard;
- native dimensions and no unrequested crop, rescale, sharpening, or redesign;
- clean interior holes and pale/dark edges on light, dark, and saturated grounds;
- deterministic enough repeat behavior for authoring, plus clear credit/cost;
- privacy/rights suitability before uploading any third-party or user asset.

For each test, compare the provider mask to the local border-connected chroma
candidate using edge fringe, lost foreground, stray background, alpha bounds,
content bounds, and actual-size 48/64/96 px previews. A provider win changes the
preferred authoring workflow; the local extractor remains the offline fallback.

**OpenArt probe, 2026-08-23/24:** the current Suite Change Background route did
not pass this gate. Given the 1254 px Caret Interceptor false-checkerboard
master and an explicit alpha-only preservation prompt, it spent 40 credits and
returned a 1024 px `Format24bppRgb` PNG whose corner alpha was 255 and whose
checkerboard remained painted into the pixels. The legacy Remove Background
editor did expose the advertised dedicated segmentation action and completed a
background-detection pass, but its PNG export did not reach the automated
download channel, so no alpha claim can be made for that result. The local v2
border-connected chroma candidates therefore remain preferred. Any future
provider test must pass one actor before batch processing the other two.

### Animation rule

Do not ask an image model to author a final packed sprite sheet and assume its
cells are coherent. Prefer one of these paths:

1. generate a character turnaround/model sheet, then animate it in a controlled
   tool;
2. generate isolated key poses with a locked design reference, then normalize
   and interpolate/redraw them;
3. use generated art as concept/reference and build the final animation in
   Sprite Studio, Aseprite, Blender, or a vector workflow.

DACK—not the image model—owns frame numbering, action labels, facing, baseline,
collision, timing, and state transitions.

## 3. First Production Batch: The DACK Visual Foundation

These assets would improve almost every mode and should be attempted before
large themed character collections.

### 3.1 Identity and launch

- Transparent hovering DACK logo for the nearly empty launch screen.
- Compact monochrome logo that remains legible over any desktop.
- Animated “screen waking up” logo treatment: scan, type-on, assemble-from-
  letters, and quiet fade variants.
- QuickLaunch wheel center, segment frames, and game-family glyphs.
- Boss Key vanish/restore punctuation: a tiny closing bracket, cursor blink, or
  document stamp rather than a conventional loading screen.

### 3.2 Universal semantic glyph set

An SVG-first family of symbols that can remain icons, become actors, or be
extruded into effects:

- `@`, `#`, `&`, `*`, `?`, `!`, `%`, `$`, `§`, `¶`, `{}`, `[]`, `<>`, `/`,
  `\\`, `+`, `-`, `=`, `_`, `|`, colon, semicolon, ellipsis, cursor, and caret;
- serif, sans, monospace, stencil, terminal, typewriter, redacted, and rubber-
  stamp variants;
- friendly, neutral, hostile, armored, cracked, electrified, frozen, flaming,
  corrupted, and boss silhouettes;
- readable 16, 24, 32, 48, and 64 pixel rasterizations from the same source.

This is the basis for glyph-born enemies, ASCII tanks and aircraft, compiler
bosses, word power-ups, and terminal/Rogue playsets.

### 3.3 Reusable effects ingredients

- Impact stars, radial spikes, halftone clouds, rings, spirals, shock diamonds,
  speed lines, punctuation showers, letter trails, and vector ribbons.
- Laser cores and halos, muzzle flashes, projectile streaks, ricochet marks,
  shield arcs, gravity wells, and tractor beams.
- Glitter, confetti, ink spray, toner dust, paper scraps, staples, hole-punch
  dots, correction-fluid splashes, and shredded-document particles.
- Shape-completion rewards for puzzles: snap glow, traveling outline, seam
  dissolve, stained-glass pulse, prismatic burst, and satisfying lock flash.
- Reduced-flash alternatives for every strobe or high-contrast effect.

These should be layered ingredients, not baked one-off animations. Runtime
color, scale, rotation, opacity, vector, spline, text, and timing produce the
variety.

### 3.4 Card and shelf language

- Card faces for Player, Enemy, Projectile, Explosion, AI, Sound, Object,
  Trigger, Spawn, Goal, Region, Text Rule, and Playset.
- Compact role badges and provenance/license badges.
- Shelf dividers, empty slots, drag ghosts, compatible-drop glows, invalid-drop
  marks, and selected/default/forked indicators.
- Editor-only visible/invisible-object icons that cannot be mistaken for
  gameplay art.

Kenney remains the practical UI foundation. Generated graphics should supply
DACK-specific identity and semantic illustrations, not replace proven control
widgets gratuitously.

## 4. Desk Toys and Ambient Companions

### 4.1 Cat toy kit

- Laser pointer: precise dot, soft halo, tail/trail, reflection glint, and a
  clearly visible editor target.
- Pounce landing puff, startled punctuation, contented sparkle, sleep bubble,
  paw-print trail, and “caught it” flourish.
- Right-click behavior-menu illustrations matching the cat UI motif.
- Toys that can sit on a document: paper ball, yarn cursor, bouncing staple,
  binder clip, moth, tiny printer mouse, and wandering insertion caret.
- Non-destructive interactions: bat a letter-shaped proxy, chase the pointer,
  nap in whitespace, watch a scrolling region, or sit beside the active line.

### 4.2 Future companions

- Tiny desk dragon that hoards highlighted words.
- Proofreader owl that reacts to punctuation and headings.
- Bookworm/silverfish that tunnels between selected terms.
- Desktop aquarium creatures that swim through whitespace.
- Clockwork office beetles that carry icons or punctuation.
- Helpful tiny workers who collate, stamp, sort, or stack cloned word tokens.

Each companion needs Idle, Walk/Run, Turn, Jump/Fall, React, Sleep, and one
signature action concept. Final animation production waits until the actor
state/capability checklist is stable.

## 5. Brickbat and Literary Arcade Art

### 5.1 Literary power-up sigils

- **EDIT:** paddle reshapes or nudges a bad trajectory.
- **REVISE:** restores or transforms a limited target region.
- **FOOTNOTE:** adds a temporary helper ball or satellite.
- **EM DASH:** becomes a temporary bottom gate.
- **PARENTHESIS:** curved jai-alai catcher/returner.
- **ITALIC:** bends a trajectory.
- **BOLD:** increases ball or laser strength.
- **HIGHLIGHT:** reveals bonus targets.
- **UNDO:** reverses the latest destructive mutation within safe limits.
- **CLOSE ENOUGH:** celebratory near-clear stamp for ten or fewer remaining
  target words.

Each needs a text-first treatment, a small Card icon, a pickup manifestation,
and a large celebratory effect. The real OCR word remains visible whenever
possible; the art should ornament or “brick up” it rather than replace it.

### 5.2 Word-born hazards

- `ICE` / `FREEZE`: cold type, frozen paddle, cracking release.
- `DEADLINE`: advancing red rule, countdown stamp, or pursuing calendar beast.
- `BOSS`: tie-shaped or red-pen enemy.
- `MEETING`: multiplying calendar blocks.
- `HR`: deliberately absurd final-boss treatment.
- `ERROR`, `DENIED`, `OVERDUE`, `SPAM`, `REPLY ALL`, `TLDR`, and `404` enemy
  manifestations.
- `FISH` + microwave icon as a rare office-horror gag.

### 5.3 Table dressing

- Dim ANSI/BBS underlays for blank documents.
- Office-machine borders: copier, typewriter, filing cabinet, legal pad, dot-
  matrix printer, fax, and mailroom.
- Document-native bumpers and gates made from punctuation, paper clips,
  brackets, rulers, and highlight bars.

## 6. Platformer Art

### 6.1 Universal construction parts

- Ladders sized to actor width, plus text/ASCII, office, dungeon, industrial,
  and neon variants.
- Elevators, conveyors, slides, one-way platforms, falling platforms, springs,
  ropes, vines, poles, doors, checkpoints, start/goal flags, and spawn markers.
- Rolling barrel family: wooden, toner cartridge, coffee can, paper roll,
  bowling-ball punctuation, and destructive redaction roller.
- Invisible trigger/region visualization reserved for Edit mode.

### 6.2 Text-derived terrain treatments

- A word becoming stone, ice, tar, lava, ladder, vine, fence, cloud, water,
  conveyor, or crumbling paper while preserving its letter identity.
- Paragraph corner/pivot handles and a subtle selected-plane treatment for
  draggable, rotatable Donkey-Kong-style text ramps.
- Line-spacing visualization for climbable, fence-like, and solid-block text
  interpretations.

### 6.3 Actor concept gaps

- A clean DACK-native stick figure 2.0 covering Idle, Walk/Run, Turn, Jump,
  Fall, Land, Climb, Shoot, Run-Shoot, Jump-Shoot, Dig, Crawl, Punch/Use, Hurt,
  and Death.
- Small office adventurer, tiny astronaut, dungeon runner, and neutral builder
  sharing the same action vocabulary.
- Ground patrol, climber, flyer, turret, defender, tracker, coward, and rolling
  hazard silhouettes designed for obvious behavior at a glance.

## 7. Pinball Art

The [DACK Pinball Component Catalog](DACK-Pinball-Component-Catalog.md) is the
authoritative inventory and art-production gate. Do not generate another
complete table theme until its physical elements map to that vocabulary and the
interchangeable Tier 0 component skins have been produced and reviewed at
actual game scale. A mood board or underlay may explore a theme; it may not hide
undefined table hardware inside one flattened picture.

- A readable physical table frame, drain, lanes, shooter lane, plunger,
  substantial downward-angled flippers, posts, rubbers, bumpers, targets,
  rollovers, spinners, gates, ramps, kickers, scoops, locks, and multiball
  indicators.
- SVG-first component faces that can scale without becoming soft.
- Office-themed backglasses and underlays: **COLLATE**, **REPLY ALL**, **PAPER
  JAM**, **QUARTERLY REVIEW**, **NIGHT SHIFT**, and **THE DEADLINE**.
- BBS/cracktro-style ANSI table art for empty text documents.
- A “document under glass” visual treatment: subtle glow and table lighting
  underneath native-resolution text without degrading it.
- Jackpot/bonus typography that can draw its actual words from OCR.

### 7.1 A table theme is a complete Card family

Do not stop at a decorative table image. Each admitted theme should provide a
coherent but independently swappable set:

- table surround, apron, drain cover, shooter lane, plunger, and ball skin;
- left/right flippers in rest, active, disabled, and powered states;
- round, slingshot, mushroom, pop, and typographic bumpers;
- posts, rubbers, rollovers, lanes, gates, spinners, ramps, kickers, scoops,
  locks, drop targets, stand-up targets, and bonus inserts;
- backglass/underlay, title treatment, score/HUD skin, and attract-mode card;
- jackpot, multiball, ball-save, extra-ball, tilt, lock, and completion effects;
- small sound palette and suggested word/OCR bindings;
- light, dark, muted, and reduced-flash presentation profiles.

Physics geometry belongs to the reusable Pinball component Cards. A theme skins
those components and supplies presentation defaults; it must not silently alter
flipper leverage, bumper impulse, drain size, or collision bounds. Creators can
therefore reskin a proven table, mix compatible components, or intentionally
fork the physics separately.

The large approved table composition becomes the cover/thumbnail for a nested
**Table Recipe Card**. It has two destinations: **Parts** drills into the themed
component shelf, while **Place Table** previews the complete editable recipe over
the current document. Dragging the cover onto the playfield is the direct version
of Place Table. The image communicates theme and layout; after confirmation the
placed machine is still composed of independent geometry, device, rule, light,
sound, and skin Cards. See the normative [Table Recipe Card contract](DACK-Pinball-Component-Catalog.md#10-table-recipe-cards).

### 7.2 Complete table-theme wishlist

| Theme | Visual vocabulary | Signature parts | Document interaction |
| --- | --- | --- | --- |
| **COLLATE!** | Copier glass, sorting trays, cyan/magenta/yellow/black registration marks | Paper-feed ramps, toner-cartridge bumpers, stapler lock, collator lanes | Completing ordered word groups advances pages into the output tray |
| **PAPER JAM** | Wrinkled sheets, warning amber, service-panel diagrams, rollers and gears | Jammed roller spinner, crumpled-paper bumpers, red release lever, shredder drain | Dense paragraphs create jams; clearing highlighted words restores flow |
| **REPLY ALL** | Inbox chrome, notification red, nested message threads, escalating badges | Envelope drop targets, attachment locks, send-button launcher, recipient lanes | OCR names/addresses multiply recipients and trigger chaotic multiball chains |
| **THE DEADLINE** | Calendar grids, red pen, ticking clocks, urgent stamps | Clock-face bumpers, calendar ramp, hourglass spinner, extension gate | Date/time words become hurry-up targets; clearing `DONE` or `SUBMIT` stops the clock |
| **NIGHT SHIFT** | Dark office, green phosphor terminals, copier glow, desk-lamp pools | Coffee bumpers, fluorescent-tube lanes, security-camera spinner, sunrise lock | Sparse words glow as objectives; dark whitespace becomes navigable table space |
| **QUARTERLY REVIEW** | Corporate charts, presentation gradients, badges, gold stars, red annotations | Pie-chart spinner, bar-chart drop bank, promotion elevator, performance lanes | Percentages and chart labels become bonus multipliers or hostile targets |
| **RED TAPE** | Forms, stamps, seals, ribbons, checkboxes, bureaucratic red rules | Approval-stamp bumpers, checkbox bank, routing-slip ramp, denied gate | Required keywords must be struck in sequence to approve and open routes |
| **TYPE ATTACK** | Typewriter mechanics, ink ribbon, metal type slugs, paper platen | Keycap bumpers, carriage-return kicker, ribbon ramps, bell spinner | Letters struck by the ball type bonus words; completed words become jackpots |
| **FOOTNOTE FRENZY** | Academic pages, marginalia, index cards, citation marks | Superscript inserts, bracket bumpers, bibliography lock, margin lanes | Footnote markers open side quests using actual detected references and headings |
| **FORMULA PANIC** | Spreadsheet cells, formula bar, selection outlines, conditional-format colors | Cell-grid drop targets, `Σ` spinner, chart ramps, function-key lanes | Numbers/operators assemble multipliers; error words summon hazards or recovery shots |
| **COMMIT OR DIE** | Branch graph, terminal text, diff red/green, issue and merge symbols | Fork ramps, merge gate, commit bumpers, conflict drop bank | Repository vocabulary forms missions: branch, commit, merge, resolve, ship |
| **THE LAST PAGE** | Library stacks, bookmarks, ink, illuminated capitals, closing covers | Book-spine targets, bookmark gates, chapter ramps, punctuation bumpers | Each page becomes a stage; final headings and concluding words drive the finale |

### 7.3 Theme-generation batches

Generate each table in layers rather than as one inseparable illustration:

1. **Mood board and backglass:** establish palette, typography, material, humor,
   and lighting without promising component geometry.
2. **Component lineup:** orthographic isolated parts on extraction mattes or as
   SVG, all drawn at consistent scale and camera angle.
3. **State variants:** lit/unlit, active/inactive, hit, damaged, locked, and
   editor-selected states derived from the approved component—not reinvented.
4. **Underlay:** deliberately opaque or glow-ready art designed to sit beneath a
   light or dark source document.
5. **Effects and lettering:** separable jackpot words, trails, flashes, and
   particles whose actual text/color can be replaced at runtime.
6. **Assembly proof:** one canonical table using only shared component anchors;
   test that another theme can replace it without moving physics.

The first two full-theme candidates should be **COLLATE!** and **NIGHT SHIFT**.
Together they test bright document-safe office art, dark-mode glow, mechanical
components, text-derived missions, ANSI/terminal influence, and the same table
geometry under radically different presentation.

**First generation fixture (2026-08-23):** COLLATE! now has quarantined concept
masters for a CMYK registration pop bumper, copier-output-tray slingshot,
paper-feed-lever flipper, and an opaque portrait table underlay. The exercise
proved style-reference continuity across separately generated components and
produced the chroma-matte extraction/diagnostic-preview workflow documented
above. Nothing is runtime-admitted until actual-size, Card-geometry, and
packaging review passes.

## 8. Reassembly and Screen-Puzzle Art

- Jigsaw edge families: cardboard, glass, neon outline, torn paper, and clean
  invisible cuts.
- Sliding-puzzle empty-slot frames, movement arrows, legal-move glow, and solved
  borders.
- Tile Swap selection/candidate markers that reveal structure without obscuring
  screen content.
- Completion effects based on the solved silhouette: outline race, corner
  sparks, seam collapse, whole-shape glow, glitter fill, and outward color wave.
- Puzzle “hands”: cursor, drafting compass, magnet, suction cup, and office
  clipboard motifs.

## 9. Overhead, Snake, Maze, Space, and Artillery

### 9.1 Overhead office ecology

- ASCII/vector tanks, aircraft, ships, insects, animals, and tiny workers.
- Heading-aware 8- or 16-direction silhouettes suitable for runtime rotation or
  direction-frame compilation.
- Frogger-style traffic made from toolbar icons, tabs, notifications, files,
  paper clips, and moving window blocks.
- Escort/tower defense units: courier, document packet, guards, red pens,
  staplers, printers, and hostile inbox swarms.

**First generation fixture (2026-08-23):** a quarantined **Document Fleet** now
tests three distinct Overhead actor contracts: the folded-paper/caret **Caret
Interceptor** for inertial space movement, the typewriter/correction-tool
**Correction Tank** for independent hull/turret control, and the envelope-wing
**Courier Plane** for forward air movement and altitude/delivery play. Each has
an original false-checkerboard output, a chroma master, a border-connected alpha
candidate, and a light/dark preview under
`dack/assets/quarantine/generated/document-fleet-overhead-v0.1/`. The visual
direction is promising, but the remaining green fringe and flattened tank
turret make this an importer/architecture fixture rather than admitted art.
The first OpenArt comparison is retained beside it as a negative regression
fixture; it proves why file-level alpha inspection must precede visual approval.

**Second generation fixture (2026-08-24):** the Document Fleet starter library
adds Margin Rock, Binder Barricade, Redaction Drone, Stapler Crawler, Cursor
Mine, and Deadline Kaiju under
`dack/assets/quarantine/generated/document-fleet-overhead-v0.2/`. Deliberate
green-matte masters produced more controllable alpha than false transparency.
The batch exposed enclosed matte islands inside loops and multipart silhouettes,
so the extractor gained an opt-in interior-matte pass while retaining safe
border-only behavior by default. The visual and architecture catalog is
[`DACK-Overhead-Asset-Library.md`](DACK-Overhead-Asset-Library.md).

### 9.2 Snake and maze

- Snake heads/tails built from cursor, cable, highlight, dashed selection,
  paper chain, or typography.
- Collectible desktop icons and word tokens.
- `DEADLINE`, `BOSS`, `COWORKER MUSIC`, `MEETING`, and `FISH MICROWAVE`
  hazards.
- Maze wall families based on paragraph rules, spreadsheet cells, window
  chrome, file trees, and code indentation.

### 9.3 Space/air

- Glyph ships assembled from `A`, `V`, `W`, `X`, brackets, slashes, and carets.
- Letter constellations, document-to-starfield transition masks, word mining
  beams, collectible crystal punctuation, and black-hole typography.
- Space Invaders/Galaga-like document formations whose units detach from words.
- Lunar-lander legs, thrust cones, dust, fuel/altitude glyphs, and localized
  gravity indicators.

### 9.4 Side-view artillery

- Scorched-Earth-style launchers made from office objects and typewriter parts.
- Parabola preview marks, wind arrows, impact craters, ink explosions, and
  destructible paragraph terrain treatments.

## 10. Document and Application Personalities

DACK can eventually carry tailored visual jokes for familiar app families
without requiring app-specific source integration.

- **Word processor:** proofreader monsters, red-pen swords, margins, rulers,
  footnotes, page breaks, track-changes ghosts.
- **Spreadsheet:** cell tanks, formula snakes, chart bosses, pivot-table
  whirlpools, `#VALUE!` and `#DIV/0!` hazards.
- **Code editor/terminal:** semicolon boss, brace gates, compiler errors, cursor
  creatures, regex traps, VI nightmare motifs.
- **Image editor:** layers as floors, selection ants, crop handles, brush and
  eraser weapons, palette pickups—especially suitable for Pinball.
- **Browser:** tab creatures, address-bar runway, bookmarks, scrollbar
  elevators, cookie crumbs, download hazards.
- **Git hosting:** branch vines, merge monsters, issue bugs, pull-request gates,
  commit crystals, fork power-ups.
- **Windows desktop/file manager:** icon-eating Snake, folder dungeons, shortcut
  portals, recycle-bin boss, notification swarms.

These packs should begin as generic app-family motifs. Branded logos require a
separate trademark and packaging review; generated lookalikes are not a shortcut.

## 11. Current Sprite-Creation State of the Art (August 2026)

The useful frontier is no longer plain text-to-image. Current tools combine a
canonical character, reference-guided variations, pose control, masked repair,
directional views, and constrained animation. The creator still has to curate
and normalize the result, but the machine can now provide much more than concept
art.

### What OpenArt can contribute now

OpenArt's current workflow supports a persistent Consistent Character,
character-specific training, pose/reference variations, sketch-to-image,
image-to-image strength control, inpainting, and background removal. Its own
guidance recommends diverse references for difficult characters and says
character training is more specific than broad style/model training. That makes
OpenArt useful as an unusually deep **visual development and repair workbench**:

- establish the canonical design from many cheap still variations;
- train/reference that approved design rather than re-describing it each time;
- pose the same design for action keys and directional references;
- preserve a drawn silhouette or pose through sketch-to-image;
- repair one drifting limb, prop, face, or costume region through inpainting;
- remove the background after generation, then inspect and normalize locally.

The “very expensive Aseprite” metaphor is directionally right if it means we
use OpenArt interactively and iterate until the asset works. It is not literally
an Aseprite replacement: OpenArt does not own DACK's exact pixel grid, timeline,
cel reuse, anchors, tags, or frame timing. Those remain in Sprite Studio and
Aseprite. [OpenArt's current help center](https://openart.ai/help) documents the
character, reference, background-removal, privacy, and credit behavior;
[Sketch to Image](https://openart.ai/generator/sketch/) is especially relevant
because it lets us provide the action silhouette instead of asking the model to
invent both pose and rendering.

### What specialist sprite systems demonstrate

PixelLab currently exposes character/object identity, style references, 4- and
8-direction generation, skeleton- and template-driven animation, text-driven
animation, animation-to-animation, inpainting, tilesets, and adjustable AI
freedom. Its API treats a character as a persistent object that later receives
directional animations or states. Whether or not DACK adopts that service, this
is strong evidence for our own Card model: an approved Actor Card should own a
canonical appearance, then acquire reviewed states and clips incrementally.
[PixelLab's product documentation](https://www.pixellab.ai/) and
[API surface](https://api.pixellab.ai/v2/docs) describe that workflow.

Unity's 2026 beta sprite generator independently confirms the same direction:
references can control style, composition, depth, line art, and features;
post-processing includes removal, pixelation, recoloring, upscaling, and
inpainting. Its automatic 16-frame sheet is sampled from generated video,
however, and Unity explicitly describes the output as prototyping material.
That is useful evidence but not a reason to change engines or make video our
default. [Unity's official overview](https://unity.com/blog/unity-ai-sprite-generator)
describes both the capability and the prototype-first expectation.

### Revised practical conclusion

The frontier supports three increasingly expensive paths:

1. **Still-first production — default.** Generate many canonical designs,
   individual props, variants, UI images, key poses, and effect ingredients.
   Stills are cheap enough to explore freely; curation is the main cost.
2. **Reference-locked strip production — selective.** Begin with one approved
   in-game seed frame, construct a fixed strip canvas, and ask for the entire
   short action in one edit/generation rather than independent frames. Normalize
   every output to one scale and bottom-center anchor; optionally restore the
   exact seed as frame one. This reduces drift and matches the published
   [OpenAI sprite-pipeline workflow](https://github.com/openai/plugins/blob/main/plugins/game-studio/skills/sprite-pipeline/SKILL.md).
3. **Video-derived motion — exceptional.** Spend video credits only when motion
   is difficult to communicate with poses or an existing animation reference:
   a cat pounce, a complex death, cloth/tentacle motion, a turntable, or one
   flagship transformation. Treat the video as motion reference or candidate
   frames—not a final authoritative sheet.

### DACK/OpenArt character pipeline

1. Freeze the Actor Card's action vocabulary, view, target size, palette range,
   baseline, and equipment before generation.
2. Generate a generous still-image casting call. Choose one canonical seed for
   silhouette and personality, not merely the most detailed painting.
3. Build a small reference pack: front/side or required direction, neutral pose,
   color/palette sheet, and any must-not-change details. Avoid near-duplicates.
4. Use Consistent Character or character training for the actor. Use broader
   model/style training only for a whole playset's visual language.
5. Produce action **key poses** cheaply. Reject proportion/costume drift before
   asking for intermediate motion.
6. For short motion, generate or edit the whole strip at once with explicit
   frame count, direction, shared camera, shared scale, and empty background.
7. Remove the background, repair localized defects, and retain the unflattened
   highest-resolution master available.
8. Import into Sprite Studio. Normalize frame boxes, baseline, pivot, facing,
   palette, alpha, and timing; never let trimming move the physics origin.
9. Preview the clip beside its edit frames and test it at actual text-relative
   game scale over light, dark, and busy desktops.
10. Save the admitted clip and recipe to the Actor Card so later creators inherit
    the working default rather than repeating the generation/calibration process.

### Features DACK should borrow, not services it must depend on

- Canonical seed-frame lock.
- “Generate/repair this clip” rather than “make a new character.”
- Whole-strip generation canvas with fixed numbered slots.
- Skeleton or motion-template guidance when available.
- Animation-to-animation transfer from a legally usable motion reference.
- 4/8-direction generation for overhead actors and objects.
- Per-frame silhouette, scale, alpha, baseline, and palette-drift diagnostics.
- Side-by-side loop preview, onion skinning, and localized frame repair.
- Persistent character identity plus separately admitted action states.

Aseprite remains the precision finishing/export path because it provides the
timeline, tags, onion skinning, linked cels, per-frame duration, pivots/slices,
and JSON sprite-sheet export that a runtime pipeline actually needs. See the
official [animation](https://www.aseprite.org/docs/animation),
[slices/pivots](https://www.aseprite.org/docs/slices/), and
[CLI/export](https://www.aseprite.org/docs/cli/) documentation.

## 12. Model Benchmark Set

Before generating large batches, test candidate models against the same compact
briefs. Save model name/version, prompt, seed where available, settings, source
reference IDs, output, selection decision, edits, and final license terms.

### Benchmark prompts/assets

1. **SVG symbol:** a hostile semicolon with a strong 32-pixel silhouette.
2. **UI glyph family:** eight consistent game-family icons in one visual system.
3. **Raster actor:** one side-view office adventurer on a flat extraction matte.
4. **Character consistency:** the same actor in Idle, Run key pose, Jump, and
   Climb without costume or proportion drift.
5. **Effect:** saturated typographic `KABOOM` on black with separable layers.
6. **Underlay:** dim ANSI-inspired office pinball backglass that preserves
   foreground document legibility.
7. **Pixel interpretation:** a letter-born enemy readable at 32×32 without
   becoming generic fantasy pixel art.
8. **Material variation:** the same ladder in office, dungeon, ANSI, and neon
   styles with identical usable geometry.

### Score each model on

- prompt adherence;
- silhouette and small-size readability;
- consistency across variants/poses;
- edge cleanliness and extractability;
- SVG path sanity where applicable;
- absence of unwanted words, logos, signatures, and baked checkerboards;
- ability to preserve DACK's text/document identity;
- amount of manual correction required;
- license and redistribution clarity.

The winning model may differ by category. A superb concept-art model may be a
poor icon or SVG model; a clean vector model may be unsuitable for expressive
actors.

## 13. Admission Checklist

A generated candidate becomes a DACK asset only after it has:

- a recorded generation recipe and rights/provenance entry;
- no unlicensed brand, character, signature, watermark, or suspiciously copied
  design;
- a clean master and derived export, never only a flattened preview;
- verified crop, alpha/matte removal, pivot, baseline, scale, and facing;
- a Card role and shelf category;
- a reduced-motion/non-flash presentation where applicable;
- a readable preview over light, dark, colored, and busy document regions;
- no hidden impact on collision or simulation geometry;
- a packaging status: public, built-in only, project-local, or reference-only.

## 14. Things Not to Generate Yet

- Hundreds of final animation frames before the actor/action contract settles.
- Conventional full-screen fantasy or sci-fi backgrounds that erase the source
  document's identity.
- AI-packed sprite sheets accepted without calibration and frame review.
- Generic UI controls that duplicate the coherent Kenney foundation.
- Huge themed collections without a Card role, game verb, or shelf destination.
- Any “in the style of a living artist/studio/game” request; describe the
  desired visual properties and historical media instead.
- Branded app/game characters or logos as shippable defaults.

## 15. My Preferred Starting Session

If given an open-ended graphics session, start with this small, high-leverage
portfolio:

1. DACK launch logo and monochrome overlay mark.
2. QuickLaunch wheel glyphs for Platformer, Brickbat, Pinball, Reassembly,
   Overhead, Snake/Maze, Space, and Desk Toys.
3. A coherent hostile/friendly SVG punctuation family.
4. Brickbat's **CLOSE ENOUGH**, **EM DASH gate**, **BOLD**, **ITALIC**, and
   **UNDO** manifestations.
5. The Cat laser/pounce/react effect mini-pack.
6. A reusable saturated impact library: `BANG`, `POW`, `ZAP`, `PEW PEW`,
   `BOOM`, `KABOOM`, punctuation bursts, rings, and trails.
7. One **COLLATE** office-pinball underlay/backglass.
8. Shape-completion glows and seam effects for Jigsaw, Sliding Numbers, and
   Tile Swap.

That batch tests SVG, matte extraction, black-background effects, typography,
UI identity, underlay composition, and runtime procedural variation while
producing assets immediately useful across the existing RAD.
