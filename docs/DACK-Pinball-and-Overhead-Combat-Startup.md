# DACK Pinball and Overhead Toolkit Startup Plan

- **Status:** Active domain blueprint; first Pinball and Overhead RAD slices exist
- **Execution authority:** [DACK Optimization and Refactoring Plan](DACK-Optimization-and-Refactoring-Plan.md)
- **Physics authority:** [ADR-0015](adr/ADR-0015-simulation-clock-and-physics-authority.md)
- **Component vocabulary authority:** [DACK Pinball Component Catalog](DACK-Pinball-Component-Catalog.md)
- **Scope:** Toolkit behavior, physics vocabulary, editor handles, and acceptance criteria—not a competing implementation schedule

## Why These Two Matter

Pinball and the Overhead toolkit are good next reaches because they stress different parts of the same emerging engine.

Pinball proves curved/rotating handles, continuous ball physics, bouncy surfaces, scoring inserts, and spectacular reusable effects. It wants canvas-like sources: image editors, drawing apps, PowerPoint/Draw, desktop layouts, and opaque BBS/textmode boards.

Source-fit default: a blank or nearly blank text file is an excellent Pinball canvas because the ANSI board skin can establish the color, logo, and table mood without competing with dense source content. On a busy document, DACK should recommend a quieter blend, smaller art card, or text-protected margins instead of forcing a full-bleed skin.

The Overhead toolkit is a camera/control family, not one game. Its first preset can be Combat, but the same foundation also supports driving, planes, spaceships, RPG/adventure actors, animals, insects, office creatures, and swarm systems. It proves directional actors, rotation, steering, shooting or interacting, cover, line of sight, route following, flocking/swarming, and desktop/window geometry as rooms/roads/terrain.

The first playable slices have now served their purpose: Pinball has a ball/flipper/plunger/text-clearing loop, and Overhead has begun proving its actor family. Further work follows the stabilization, profiling, and extraction gates in the optimization plan. The phases below remain capability checklists and acceptance tests, not an independent coding order.

## Shared services both need

Do not build Pinball and Combat as separate games. They should consume the same DACK services:

- source clone / Snapshot image;
- environmental awareness map;
- placed objects with direct handles;
- visible/invisible editor-only logic;
- collision regions from text, icons, windows, pillboxes, and painted zones;
- mutation events against the working clone;
- reusable effects;
- Word Sense / OCR labels;
- HUD placement/fade;
- saveable level Snapshot/package format.

## Pinball module: minimum playable proof

The first Pinball pass should prove one small table, not a full construction kit.

### PinballOverlay

Create a `PinballOverlay` sibling to `BrickbatOverlay`.

Responsibilities:

- own balls;
- own flipper input;
- query table parts from the playfield;
- run ball physics while in `PlaysetMode.Pinball`;
- emit score/effect events;
- publish mutation events later.

### Pinball first controls

- Left flipper: `A` or Left arrow.
- Right flipper: `D` or Right arrow.
- Plunger / launch: Space.
- Nudge: light keyboard/mouse nudge later.

### Pinball first parts

Start with procedural/debug parts before imported art:

- ball spawn;
- plunger lane;
- left flipper;
- right flipper;
- bumper;
- drain;
- rollover / lit insert;
- wall/rail;
- jackpot target.

### Explicit Starter Table Shell Recipe

Selecting Ball/Table, choosing the Pinball preset, or opening a Pinball-related
workspace must never create or change level content. Navigation is inert.

The creator starts from an explicit **New Pinball Level** recipe or **Create Starter
Table** action. Before applying it, DACK shows a ghost preview and a short inventory
of the objects it will add. Applying the action creates a playable **Starter Table
Shell** so an empty source document does not require hand-built containment before
the ball can be tested.

If the level already contains authored objects, the action offers **Add**, **Replace
Generated Shell**, and **Cancel**. It never replaces creator-authored objects
silently. Switching away from Pinball and returning does not rerun the recipe.

The shell is procedural, native-resolution, and stored as ordinary level objects
with a `starterGenerated` flag:

- left and right side rails following the usable playfield bounds;
- short inward-sloping lower returns that guide the ball toward the flippers;
- a bottom apron and centered drain mouth; the drain is a sensor, not a solid wall;
- a clearly separated plunger/launch lane with a launch lock and ball spawn point;
- a left/right flipper pair resting with their inner tips lower and pointed toward the drain;
- two lower posts, one or two bumpers, and one rollover/insert so the table has physical feedback immediately;
- a short launch ball-save grace period and a stuck-ball rescue default;
- debug labels/handles in Build mode, hidden anchors and editor guides in Play mode.

The shell adapts to the native playfield rectangle without scaling or cropping the source document. Its side rails and apron are the exterior containment; the document remains visible inside them and retains the default Pinball destructive text-plow behavior. If the creator chooses **Clear Starter Shell**, only generated shell objects are removed; source pixels, placed creator objects, and mutations remain untouched. Reopening a saved level, switching family/preset, or revisiting a workspace never silently regenerates deleted shell parts.

**Acceptance:** invoking and applying **Create Starter Table** on a fresh source
produces a contained ball, a working launch lane, two correctly sloped flippers, a
bottom drain, at least one rebound target, and a playable first launch without the
creator placing a physical part. Merely selecting Pinball leaves the level byte-for-
byte unchanged and does not dirty the session.

The same recipe contract supports themed **Table Recipe Cards**. A large COLLATE
composition serves as the Card thumbnail and entry point: **Parts** opens a shelf
filtered to the COLLATE family, while **Place Table** or dragging the cover onto
the playfield previews a complete COLLATE table over the current source. Applying
it creates individually editable component/rule Cards, not a flattened table
image. See the [Pinball Component Catalog](DACK-Pinball-Component-Catalog.md#10-table-recipe-cards)
for placement, replacement, refresh, and detach behavior.

These can initially draw as clean debug shapes. The VerzatileDev pinball asset pack should enter through a batch prep/scaler before it becomes runtime art:

- originals stay untouched in `raw base assets/`;
- scaled local candidates go to ignored `dack/assets/quarantine/pinball-verzatiledev-prep`;
- sheets/backgrounds get `preview-1024` and `thumb-256` tiers;
- individual parts get `candidate-512` and `thumb-128` tiers;
- the prep script writes a manifest so we can see source size, output size, tier, and scale;
- only a hand-picked subset graduates into `dack/assets/third_party/` after provenance and gameplay roles are recorded.

Do not write a full pinball importer until the first playable table tells us what metadata the parts actually need. The likely importer boundary later is not “scale image into Godot,” but “admit this source into the editor shelf with pivots, collision shapes, flipper arcs, bumper radii, insert states, sound/effect hooks, license/source badges, and object defaults.” Until then, batch scaling is the safer and faster route.

### Pinball defaults that define the DACK feel

- The document-native default is **destructive pass-through / plow**: the ball travels through detected letters and words, scores them, clears their clone pixels, and updates shared collision/mutation state.
- Bounce is an authored exception. A table, zone, promoted text region, word, letter, icon, or placed object can override the default to `bounce`, `sensor`, or `ignore`.
- Imported and procedural solid table parts—rails, bumpers, flippers, gates, and walls—retain their normal material collision unless explicitly configured otherwise.
- Left and right flippers rest with their inner tips sloping downward toward the table center/drain. Their outer pivot ends sit higher; activation sweeps the tips upward and inward.
- A flipper preset may override its rest/active angles, but a newly placed pair must already read visually as conventional opposing pinball flippers without manual correction.

This default distinguishes Pinball from Brickbat: Pinball cuts a kinetic route through the document, while authored table hardware supplies the primary rebound geometry.

### First physics

Keep it arcade-simple:

- circle ball collision against lines/rects/circles;
- gravity/table tilt vector;
- elasticity;
- friction/max speed clamp;
- flipper impulse from sweep angle;
- bumper impulse from center;
- drain detection;
- stuck-ball rescue.

The table should feel readable before it feels realistic.

## Pinball physics blueprint

Pinball should begin with an intentionally arcade-tuned **Godot 2D physics configuration**, not a realism simulator and not a second hand-written engine. [ADR-0015](adr/ADR-0015-simulation-clock-and-physics-authority.md) makes Godot the first collision authority and the shared session clock the only place gameplay advances. A custom solver is considered only after measured Godot fixtures demonstrate a specific failure and a narrow superseding decision defines ownership.

### Core simulation model

`PinballOverlay` is a presentation/input adapter; it does not own another accumulator. The shared `SimulationWorld` evaluates Pinball in the fixed physics policy selected by measurement:

1. Consume buffered input and evaluate flipper/plunger commands.
2. Apply table tilt, authored forces, impulses, and active-part motion.
3. Advance one Godot physics tick using the ball body's configured continuous-collision/contact policy.
4. Resolve contact/sensor events and perform a swept, spatially indexed text-plow query for source-derived targets.
5. Commit score, sound, effect, damage, and clone/region-state mutations in deterministic event order.
6. Enforce max-speed/stuck-ball/drain-save policy and publish the tick state.

The baseline semantic clock is 60 Hz. The Pinball spike compares 60 Hz and 120 Hz fixed physics on identical traces; rate is never expressed as a number of substeps per rendered frame, and catch-up is bounded.

The ball state should be small and inspectable:

- position
- previous position
- velocity
- radius
- spin, later
- live / captured / draining / launching state
- last touched object
- grace timers: drain save, gate debounce, rollover debounce, bumper cooldown

Default first-pass values:

- ball radius: `TextUnitPixels * 1.0` to `1.25`
- gravity / table tilt: downward vector, tunable per table
- max speed: high but clamped for legibility
- restitution:
  - rails/text: medium-high
  - rubber/bumper: high
  - flippers: high + active impulse
  - gates/rollovers: low/no bounce unless specified
- damping: tiny per tick so the ball eventually settles

### Contact and event priority

Godot remains the solid-contact solver. When several contact/sensor events are reported in the same tick, DACK applies gameplay consequences in this priority so the result feels intentional:

1. Drains / outlanes / capture zones.
2. Plunger lane walls and launch lock.
3. Active flippers.
4. Bumpers / circular pop targets.
5. Gates / one-way guides.
6. Ramps / rails / line walls.
7. Rollovers / inserts / sensors.
8. Text, icons, actors, and source-derived targets.
9. Table bounds.

The priority governs drain, score, trigger, effect, and mutation consequences; it does not make DACK re-solve the same solid contact with a second physics implementation. A ball in the drain should not also score a rollover on the same tick unless the table explicitly allows it. A flipper strike and nearby wall may both be Godot contacts, while the authored flipper impulse/event receives the declared gameplay priority.

### Godot collision shapes and contact policy

Minimum useful Godot shape vocabulary:

- a circle shape for the ball;
- segment, capsule-style, or narrow convex/static shapes for rails and line walls;
- circle shapes for solid bumpers;
- rectangle or convex/polygon shapes for authored parts and later imported silhouettes;
- `Area2D`-style sensor regions for rollovers, drains, gates, and capture zones.

For lines and flippers, use capsule-style collision geometry: a line segment plus radius. This is more forgiving and closer to pinball rails than strict infinitely thin lines.

Godot owns separation, contact normals, restitution, and friction for solid contacts. DACK consumes the reported contacts after the physics step to publish scoring, sound, effects, triggers, and clone mutations. A flipper, bumper, kicker, or plunger may add one authored force/impulse through the Godot body API, but toolkit code does not push the ball out, reflect/replace its velocity, or resolve the same contact a second time.

### Flippers

Flippers are the heart of the module and need special treatment.

Data:

- pivot point
- rest angle
- active angle
- length
- thickness
- side: left / right / freeform
- activation key
- sweep speed
- return speed
- strength
- elasticity
- cooldown / hit debounce

First geometry:

- Existing A/B handles map naturally to pivot and tip-at-rest.
- Add arc handles later for rest/active angle.
- In play, compute the current tip from pivot + length + animated angle.
- Collision uses a capsule from pivot to current tip.

Flipper hit response:

- let the moving Godot flipper body and its configured material provide the base contact response;
- optionally add one authored impulse based on sweep direction and how close the contact is to the tip;
- tip hits should be stronger than root hits;
- clamp final speed to keep the ball readable.

Do not chase simulation purity here. Good pinball feel is mostly impulse tuning, not realism.

### Bumpers

Bumpers are circular impulse objects.

Data:

- center
- radius
- score value
- strength
- cooldown
- lit/unlit state
- sound/effect profile

Behavior:

- when Godot reports the ball/bumper contact or sensor event, apply one cooldown-gated outward bumper impulse;
- tune that impulse toward the desired `minKickSpeed` without replacing velocity or performing manual penetration correction;
- add score;
- trigger comic/electric burst;
- optionally light or advance a mission word.

Source-derived bumpers:

- icons, app buttons, pillboxes, bullets, badges, and selected OCR words can become bumpers.
- The editor should allow “promote detected object to bumper.”

### Plunger lane

The plunger is a capture-and-release mechanic.

Data:

- lane rectangle or capsule
- ball spawn/capture point
- launch direction
- charge amount
- max charge
- release strength
- auto-launch toggle

Behavior:

- at serve, ball rests in the lane;
- holding Space charges;
- releasing Space launches along the lane direction;
- if no plunger object exists, use a default lower-right launch lane.

Editor handles:

- A/B defines lane direction;
- width/thickness defines lane width;
- speed/force slider defines max launch power.

### Drains and ball save

Drain is a sensor, not a wall.

Data:

- sensor line/region
- ball lost policy
- ball-save seconds
- score penalty, optional
- reset/serve target

Behavior:

- when ball enters drain and ball save is inactive, remove ball and serve next.
- if ball save is active, relaunch from plunger lane or nearest safe launch point.
- first playable demo can use one bottom drain object plus table-bottom fallback.

### Rollovers and inserts

Rollovers are low-profile sensors. They should often be invisible-ish in play but clear in edit mode.

Data:

- region / line / capsule
- lit state
- score value
- mission group
- one-shot or repeatable
- reset condition
- effect style

Behavior:

- crossing the sensor scores and toggles state;
- lit groups can spell words like `DACK`, `WORD`, `LOCK`, `BONUS`, `JACKPOT`;
- completed groups trigger bonus, multiball, ball save, gate opening, or jackpot.

### Gates

Gates are one-way or conditional barriers.

Data:

- A/B line segment
- allowed direction
- bounce/stop/pass-through policy
- open/closed state
- trigger source

Behavior:

- if ball approaches from allowed side, pass through;
- if it approaches from the blocked side, enable the authored Godot collision/material response; DACK does not reflect or stop it separately;
- can open when a rollover bank or word mission completes.

### Ramps, rails, and wireforms

First pass: ramps are line/capsule guides with special z-state later.

Data:

- polyline/spline path
- entrance direction
- exit point
- speed boost / drag
- elevated flag, later
- lock/capture flag, later

Behavior:

- simple ramp: acts like a rail/guide line and nudges ball along path.
- later ramp: changes ball layer to “raised,” allowing it to pass over lower targets and land at the exit.

This will eventually share the visible spline editor planned for patrol paths, vines, racing tracks, and motion arcs.

### Text, actors, and document-derived targets

Pinball should reuse Brickbat’s target logic without inheriting Brickbat’s paddle rules.

Modes:

- text as rubber wall;
- text as scoring ink / pass-through sensor;
- text as destructible target;
- selected words as missions;
- icons/pillboxes as bumpers or inserts;
- enemies/actors as animated toy targets.

Actor targets:

- animated enemies can be placed on a pinball table as toys, guards, bosses, or jackpot targets.
- hits can damage them using the same shot toughness model, or use a simpler `pinballHitsToDestroy` value later.
- destruction should call the same explosion + random letter shrapnel routine used by combat explosions.

Word missions:

- `LOCK`: starts ball lock / multiball prep.
- `SAVE`: lights ball save.
- `JACKPOT`: lights jackpot.
- `BONUS`: advances bonus multiplier.
- `TILT`: nudge warning or danger word.
- `DRAIN`: dangerous word / drain lane theme.

OCR can stay lazy and opportunistic: prioritize targets near the ball, lit inserts, and rollover banks.

### Table parts as DACK objects

Existing placed objects are enough for the first pass, but the inspector should grow pinball-specific meanings:

- **Flipper**
  - Speed = sweep speed.
  - Range = sweep angle.
  - Thickness = rubber width.
  - Direction/reverse = handedness or activation side.
- **Bumper**
  - Radius = distance A→B.
  - Speed = impulse strength.
  - Range = cooldown or score tier later.
- **Plunger**
  - Speed = max launch strength.
  - Range = lane/capture length.
  - A/B = launch direction.
- **Drain**
  - A/B = drain mouth.
  - Visible in play can be off for invisible fail zones.
- **Rollover**
  - A/B = sensor width.
  - Speed/Range can become score or reset behavior later.
- **Gate**
  - A/B = gate segment and direction arrow.
  - Reverse flips allowed direction.

Eventually these should become named presets rather than raw object kinds: `Left Flipper`, `Right Flipper`, `Pop Bumper`, `Slingshot`, `Outlane`, `Inlane`, `Ball Lock`, `Kicker`, `Spinner`, `Drop Target`, `Standup Target`, `Saucer`, `Magnet`, `Gate`.

### Pinball component roadmap

#### Phase PB-1: rolling ball

- Add `PinballOverlay`.
- One ball, gravity/tilt, table bounds, drain.
- Space serves/relaunches.
- Draw debug ball and velocity trail.
- HUD: score, balls, status.

Success test: ball rolls, bounces off table bounds, drains, and relaunches predictably.

#### Phase PB-2: flipper feel

- Query placed flippers.
- Animate flipper angle from rest to active.
- Add capsule collision.
- Tune impulse until it feels arcade-good.
- Add left/right inputs.

Success test: player can keep the ball alive with two debug flippers.

#### Phase PB-3: scoring table parts

- Add bumper collision/scoring/effects.
- Add rollovers as sensors.
- Add drain/ball-save.
- Add basic sounds using existing CC pool or new pinball picks.

Success test: table is a tiny playable pinball toy with score events.

#### Phase PB-4: DACK document magic

- Text collision policy: destructive pass-through/plow by default, with bounce / sensor / ignore overrides per table, zone, or object.
- Icons/pillboxes can be promoted to bumpers/inserts.
- Animated enemies act as destructible table targets.
- Word missions begin with fallback text, then lazy OCR.

Success test: a screenshot/document table produces meaningful pinball targets without custom art.

#### Phase PB-5: construction kit depth

- Flipper arc handles.
- Bumper radius handles.
- Plunger lane handles.
- Gate direction handles.
- Rollover groups and mission words.
- Serialize all pinball object attributes through the shared level format; the global
  File/Level commands own save and load.

Success test: a small table built from shelf parts survives a round trip through the
global level persistence workflow.

#### Phase PB-6: assets and polish

- Curate VerzatileDev pieces into a runtime-safe sheet.
- Add pinball-specific sound deck.
- Add backglass/score-reel effects.
- Add table themes: office document, BBS/ANSI, Photoshop canvas, desktop icons.
- Add multiball with a hard cap and clear visual tracking.

Success test: the table feels like a deliberate DACK pinball kit, not just debug circles.

### ANSI / BBS office underlays

Pinball can use dim, glowing ANSI-style underlays as table art, especially for funny office-themed boards. The preferred Document Pinball stack is:

1. full-color ANSI/table base rendered from terminal cells at its authored/native aspect;
2. captured/source document background, blended or masked according to background confidence;
3. readable native-looking document text, icons, and mutable terrain;
4. promoted physics parts: flippers, bumpers, rails, drains, inserts, gates;
5. actors, balls, effects, HUD, and editor handles.

The important rule: ANSI table art should support the document text, not bury it. The source document remains the legibility anchor. Board Skin mode uses the cached background mask to let the ANSI image sit visibly beneath the playfield while the source text and promoted objects remain crisp above it. If background confidence is weak, use a blend mode and warn rather than erasing or hiding source pixels.

The target feel is old BBS / cracktro / ANSI art: chunky CP437 blocks, neon gradients, fake chrome, scroll-text attitude, and absurdly serious office words.

The new `KingDiamongANSIFile.ANS` fixture is the first visual benchmark for this mode. Its composition should be treated as a **board skin**: the art establishes the table's mood, color language, and implied zones, while the generated Starter Table Shell and creator-placed physics parts establish what the ball actually collides with. A colored block or apparent border may suggest a bumper, rail, insert, or drain, but it is never promoted automatically without creator confirmation.

Board Skin mode keeps three coordinate-aligned layers visible in Build mode:

1. ANSI cell art and color state;
2. optional guide/selection overlay showing the native cell grid and suggested regions;
3. physical table geometry and sensors.

The creator can fade each layer independently, promote a selected ANSI region into a physical part, and preserve the underlying art when that part is moved or deleted. This gives the finished table the authored look of the ANSI board while keeping physics editable and legible.

Candidate table themes:

- **COLLATE!** — paper trays, copier glass, staplers as slingshots, toner clouds, `SORT / STACK / STAPLE` rollover bank.
- **TPS MULTIBALL** — memo lanes, approval gates, `COVER SHEET` jackpot, red-stamp bumpers.
- **TONER LOW** — black-powder drain lanes, cyan/magenta/yellow bumpers, printer-error hurry-up mode.
- **FAX WIZARD 3000** — modem squeal lanes, thermal-paper ramps, `SEND / RECEIVE / JAM` targets.
- **MEETING CANCELED** — calendar-grid inserts, coffee-ring bumpers, `AGENDA` word bank.
- **INBOX ZERO** — envelope bumpers, unread-count rollovers, spam drains, `REPLY ALL` danger lane.

Underlay rules:

- Treat the ANSI layer as art first, collision second.
- Default opacity should be low, roughly 12-28%, with separate glow strength. In dark mode it can glow a little more; in light mode it must stay quieter.
- Use blend/additive glow around ANSI strokes, but avoid washing document text. If the document text contrast drops below a legibility threshold, auto-dim or mask the underlay behind text.
- Allow per-table controls: `ansiComposition` (`opaque`, `blend`, or `background-mask`), `underlayOpacity`, `glowStrength`, `scanlineStrength`, `textProtection`, and `themeFollowsSystem`.
- Creators can promote visual regions from the underlay into bumpers, rails, drains, gates, or inserts.
- A table can still use a live/captured office document as the playfield, but ANSI underlays provide authored “toy table” themes when a screenshot is too plain.
- Boss Key must hide any flashy underlay instantly.
- Licensing/provenance must be stored with imported ANSI art; built-in DACK originals can be generated as project assets.

### Pinball art cards

Pinball should have a dedicated art-card shelf so a creator can assemble a table's look without editing raw images in the physics inspector. Art cards are reusable, versioned definitions; placing one creates an instance with transform, opacity, blend, and source-region overrides.

Starter card families:

- **Board Skin:** ANSI/ASCII render, generated terminal board, gradient field, or licensed raster background.
- **Logo / Marquee:** title, band/theme mark, table name, or large semantic word treatment.
- **Backglass / Score Reel:** decorative panel, mission banner, score frame, or animated word display.
- **Rail / Wall Skin:** visual treatment for side rails, lower returns, aprons, and launch lanes; collision remains a separate part card.
- **Bumper / Insert Skin:** color, glyph, icon, logo, glow, lit/unlit state, and hit animation for an existing bumper or insert.
- **Target / Drop Bank:** letter, word, icon, or graphic target appearance with optional destruction/effect profile.
- **Apron / Drain Art:** lower-table framing, drain mouth, ball-save indicator, and outlane markings.
- **Effects / Typography:** jackpot, multiball, tilt, hurry-up, and score-reel treatments shared with the reusable effects library.

Each card records native dimensions/cell geometry, intended layer, anchor/pivot, palette or color policy, opacity/glow defaults, safe text-contrast behavior, source hash, provenance tier, and an optional physical-part binding. A visual card never silently creates collision; the creator explicitly links it to a rail, bumper, insert, target, or drain card.

The first internal shelf should include generated/open cards for `COLLATE`, `INBOX ZERO`, `TONER LOW`, `MEETING CANCELED`, and a neutral `KING DIAMOND` test board. The last is a local development fixture until its redistribution rights are known.

This is also a good home for animated score/reel text: large, rotating, strobing words that feel like the Brickbat haiku ticker grew a backglass.

### Open decisions to test empirically

- Godot fixed-rate/CCD/contact configuration: compare 60 Hz and 120 Hz with identical launch/flipper traces, high-speed tunneling cases, dense-text spatial queries, CPU/catch-up cost, and repeatability. A custom solver is not an ordinary tuning option; it requires the evidence and decision gate in ADR-0015.
- Ball count cap: likely 3 for readability, same as Brickbat.
- Text collision tuning: destructive pass-through/plow is fixed as the default; test how zones and promoted objects communicate optional bounce/sensor overrides.
- Flipper input: keyboard-only first; mouse/touch later if it proves helpful.
- Nudge: delayed until basic ball survival works, then add light nudges with tilt warnings.
- Raised ramp layers: later; fake it with guided paths first.

### First editor handles

Pinball needs richer handles than Platformer:

- flipper pivot handle;
- flipper length handle;
- flipper min/max sweep arc handles;
- bumper center/radius;
- plunger lane rectangle and launch direction;
- drain width;
- gate direction arrow;
- ramp/rail spline handles.

Pinball is the stress test that graduates the proven A/B endpoint grammar into pivots, arcs, radii, one-way gates, and curved rails without inventing another selection system.

## Pinball and text/document features

Pinball should reuse DACK's document-native tricks:

- headings, icons, pillboxes, and bullets become bumpers/inserts/targets;
- gutters become lanes;
- words become missions: `JACKPOT`, `LOCK`, `MULTIBALL`, `BONUS`, `SAVE`, `TILT`, `RAMP`, `DRAIN`;
- word hits can use the same PsychedelicEffects word-shard/explosion vocabulary;
- text collision can be per-table, per-zone, or per-object: solid/bouncy text, pass-through scoring ink, temporary ghost-ball/pierce states, or conditional regions where only specific words become solid;
- OCR should prioritize lit lanes, rollover banks, and ball-near targets.

## Overhead toolkit: movement families

Overhead should expose movement models as presets:

- **Tank / Combat:** rotate left/right, drive forward/back, fire, ricochet, hide behind cover.
- **Driving:** steer, accelerate, brake/reverse, drift/traction, collide with rails/roads.
- **Plane / spaceship:** rotate, thrust, coast/inertia, wrap or bounce at bounds, shoot, avoid hazards.
- **RPG / adventure:** click-to-move or 8-way walk, interact, talk, pick up, open, fight, pathfind around document objects.
- **Animal / insect:** crawl, wander, forage, flee, swarm, follow scent/trails, climb over/around text and UI shapes.
- **Office creatures / workers:** inspect, patrol, carry, build, repair, attack, emote, respond to live desktop/document events.

These should share one top-down actor model with different movement components and AI capability flags.

## Overhead Combat preset: minimum playable proof

Overhead should begin with a Combat preset: an Atari Combat-like / office-commando arena rather than a full shooter.

### OverheadActorController

Create a controller that can drive the existing scout or a new top-down debug actor.

Responsibilities:

- position;
- rotation;
- velocity;
- aim direction;
- weapon cooldown;
- health/lives later;
- collision against the environmental awareness map.

### Overhead first controls

Three useful modes:

- **Tank mode:** left/right rotate, up/down drive, fire.
- **Office shooter mode:** WASD move, mouse aim, click/J fire.
- **Creature/RPG mode:** click-to-move or 8-way walk, interact/fire as contextual action.

Start with Tank mode because it proves Combat's identity and keeps keyboard-only office play intact. Mouse aim can follow.

### Overhead first parts

- player spawn;
- enemy spawn;
- cover region;
- ricochet wall;
- destructible text/object rule;
- pickup;
- patrol route;
- objective/safe zone;
- door/gate;
- invisible trigger.

Most can reuse existing placed-object infrastructure, with new kinds as needed.

### First projectile rules

Combat projectiles should reuse Platformer shot ideas but add:

- direction/rotation;
- lifetime;
- ricochet count;
- collision material;
- pierce/bounce/explode;
- whether text is destroyed, ignored, or treated as cover;
- per-actor/per-projectile capability flags.

### First enemy AI

Use small behavior presets:

- direct chaser;
- ambusher;
- flanker/pincer;
- patrol/erratic;
- turret/guard.
- wanderer/forager;
- flee-from-player;
- swarm/follow-leader.

These are the same seeds that will later serve Snake/Maze, RPG, Tower Defense, and Action kits.

## Execution Status and Next Gate

The old “what to implement first” list has been retired because its initial Pinball and Overhead milestones are already partially proven and it competed with the project-wide refactoring sequence.

Use the [DACK Optimization and Refactoring Plan](DACK-Optimization-and-Refactoring-Plan.md) as the single ordering authority. This document supplies domain acceptance tests to pull into that plan when their prerequisites are ready. In particular:

- preserve and profile the existing Pinball and Overhead smoke paths before expanding them;
- move their shared environment, mutation, actor, effect, persistence, and UI needs through the common service boundaries;
- resume deeper table parts, advanced handles, richer Combat AI, and asset polish only behind the relevant performance and architecture gates;
- treat the PB phases above as capability status (`not started`, `RAD`, `stable`, `optimized`) rather than a parallel numbered backlog.
