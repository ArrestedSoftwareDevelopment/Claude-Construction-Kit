# DACK Pinball Component Catalog

- **Status:** Normative vocabulary and art-production gate; implementation remains staged
- **Scope:** Physical parts, logical devices, editor representations, document-native extensions, and reusable Card contracts
- **Execution authority:** [DACK Optimization and Refactoring Plan](DACK-Optimization-and-Refactoring-Plan.md)
- **Physics authority:** [ADR-0015](adr/ADR-0015-simulation-clock-and-physics-authority.md)
- **Card authority:** [ADR-0014](adr/ADR-0014-card-definition-instance-and-dependency-contract.md)

## 1. Purpose

DACK needs a stable pinball vocabulary before it generates more complete table
art. A table is not one illustration. It is a composition of geometry, sensors,
actuators, ball-routing devices, rule Cards, lights, sound, effects, and skins.
The same physical scoop may serve as a temporary hold, a multiball lock, a
mission start, or a simple kickout depending on the logic bound to it.

This catalog is the authoritative answer to **“what parts can a DACK pinball
table contain?”** It is deliberately broader than the first playable release.
Inclusion here defines a reusable name and architectural home; it does not put
every part on the immediate implementation schedule.

**Production gate:** do not generate another finished table theme until its
physical elements map to this catalog and the required Tier 0 component skins
exist independently. Theme art may establish mood, but it may not become the
only representation of collision-critical hardware.

## 2. The Composition Rule

Every pinball object is assembled from some subset of seven layers:

| Layer | Owns | Examples |
| --- | --- | --- |
| **Geometry/material** | Shape, elevation, collision, friction, elasticity | rail, rubber, ramp, post, playfield |
| **Sensor** | Observation and events; never applies force by itself | rollover, opto beam, target hit, lane entry |
| **Actuator** | Force or movement | flipper coil, pop impulse, kicker, motor, servo |
| **Ball device/routing** | Capture, capacity, storage, eject, destination | trough, scoop, VUK, lock, plunger lane |
| **Rule** | Meaning across events and time | shot, combo, hold, lock, ball save, multiball |
| **Presentation** | Lights, display, audio, particles, text callouts | insert lamp, flasher, bell, `JACKPOT` burst |
| **Skin** | Replaceable art states without hidden physics changes | COLLATE bumper face, office flipper, ANSI underlay |

Composition prevents misleading names from turning into special-case code. A
“mission scoop” is a scoop Card plus a shot/mission binding. A “word lock” is a
capture device plus lock logic plus an OCR condition. A “spinner lane” is a path
containing a spinner sensor, not a unique physics class.

## 3. Terms That Must Not Be Conflated

| Term | DACK meaning |
| --- | --- |
| **Path** | Editor-authored route or spline. It may guide geometry, motion, lights, or validation and need not collide. |
| **Lane** | A constrained passage with an entry, an exit, or one or more sensors. |
| **Orbit** | A long lane that carries the ball around a major portion of the table and usually returns it to the lower playfield. |
| **Loop** | A path whose successful traversal is recognized by ordered sensors; it may be a full physical loop or a repeatable orbit shot. |
| **Ramp** | An elevated solid path that changes ball elevation. |
| **Wireform / habitrail** | An elevated open rail path; same routing idea, different geometry and skin. |
| **Subway / tunnel** | A hidden or under-playfield route between ball devices. |
| **Target** | A physical thing the ball can strike or pass. |
| **Shot** | A logical scoring/rule opportunity bound to one target or a sequence of sensors. |
| **Rollover** | A sensor activated by a ball passing over it. |
| **Insert** | A light/lens in the playfield. An insert may indicate a rollover, shot, lock, or mode but is not itself the sensor. |
| **Gate** | A passive one-way or conditional barrier. |
| **Diverter** | An actuator that changes a ball's route. |
| **Kicker** | A device that applies an impulse to a captured or nearby ball. |
| **Kickback** | A kicker placed in an outlane to return a draining ball to play. |
| **Scoop / saucer** | A visible capture-and-eject device; a saucer generally leaves the ball visible. |
| **VUK / popper** | A vertical up-kicker that ejects a captured ball upward or onto another level. |
| **Hold** | Temporary rule state: keep an in-play ball while a show or event occurs, then release it. |
| **Lock** | Rule state that counts a ball toward multiball or another progression. It may be physical or virtual. |
| **Ball save** | Rule that replaces a recently drained ball; it does not require a kickback or physical lock. |
| **Drain** | Region in which a ball leaves the active playfield. |
| **Outhole** | Capture/eject point immediately after the drain on many physical layouts. |
| **Trough** | Storage and feed device for balls not currently on the playfield. |

## 4. Definitive Physical Component Inventory

### 4.1 Table structure and containment

| Component | Contract and common variants |
| --- | --- |
| **Playfield surface** | Base collision plane, slope/gravity frame, material, source-document bounds, and one or more elevation layers. |
| **Table shell / cabinet bounds** | Exterior containment recipe; adapts to the native source rectangle without scaling it. |
| **Wall / rail / guide** | Straight, curved, or spline-defined boundary. May be visible, invisible, one-sided, or source-derived. |
| **Post / peg** | Small circular obstacle; may carry a rubber, light, or editor anchor. |
| **Rubber / ring / band** | Elastic collision skin stretched between posts or wrapped around an object. |
| **Plastic / cover** | Raised visual or protective layer; collision and shadow are explicit rather than inferred from art. |
| **Apron** | Lower table cover around the drain/trough; may host instructions, ball count, or document-aware status. |
| **Lane divider / guide blade** | Narrow structure separating lanes, especially inlanes and outlanes. |
| **Inlane** | Lower return lane feeding a flipper. |
| **Outlane** | Lower side lane leading toward the drain, optionally containing a kickback. |
| **Shooter / plunger lane** | Launch channel with a serve point, plunger or auto-launch actuator, and exit routing. |
| **Upper or mini playfield** | Secondary elevation with explicit entrances, exits, fall edges, and camera/readability rules. |
| **Bridge / crossover** | One path crossing another at a different elevation without accidental collision. |

### 4.2 Ball and player controls

| Component | Contract and common variants |
| --- | --- |
| **Ball** | Radius, mass, material, skin, trail/readability aid, ownership, and optional semantic state. |
| **Flipper** | Pivot, rest/end angles, handedness, length, face/rubber geometry, strength, return, hold, and end-of-stroke event. Includes upper/mini flippers. |
| **Plunger** | Pull range, spring/launch curve, lane binding, visible handle, and optional analog charge. |
| **Auto-launcher** | Discrete launch actuator used without or alongside a manual plunger. |
| **Nudge** | Table-wide impulse with strength, cooldown, tilt contribution, and input binding. It is a control/rule, not a movable table part. |
| **Tilt bob / tilt meter** | Accumulates nudge or motion warnings and can disable scoring/flippers. Include slam-tilt only as an explicit preset rule. |
| **Center post / ball saver post** | Retractable blocker above the drain. Distinct from logical ball save. |
| **Magna-save control** | Player-triggered magnet region; optional advanced control. |

### 4.3 Rebound and impulse devices

| Component | Contract and common variants |
| --- | --- |
| **Pop bumper** | Circular collision plus hit sensor, powered radial impulse, light, sound, and score. Mushroom/thumper skins are variants. |
| **Passive bumper** | Bouncy geometry without a powered impulse. |
| **Slingshot** | Angled rubber surface with one or more hit sensors and directed impulse. |
| **Rebound rubber/post** | Passive elastic surface used for predictable grazing and lane shaping. |
| **Kicker / autofire coil** | Sensor-triggered impulse with direction, force, delay, cooldown, and optional capture. |
| **Kickback** | Outlane-specific kicker that returns a threatened ball to play; pairs cleanly with, but is not, ball-save logic. |
| **Rebound/kicking target** | A target that actively returns force when hit. |

### 4.4 Targets and sensors

| Component | Contract and common variants |
| --- | --- |
| **Stand-up target** | Fixed impact face; hit signal, score, light/effect binding, health or reset state if desired. |
| **Drop target** | Target with up/down state, drop animation, reset actuator, and bank membership. |
| **Drop-target bank** | Ordered or collective rule group with completion/reset behavior. |
| **Vari-target** | Travel or pressure-sensitive target reporting a value rather than only a hit. |
| **Kicking target** | Target face with an active return impulse. |
| **Bash toy / bash target** | Larger thematic object with health, stages, motion, and hit regions. |
| **Captive ball / Newton ball** | Ball constrained to a small area that transfers impulse to a target or another ball. |
| **Spinner** | Rotating plate or vane that reports rotation pulses, speed, and direction; physics and scoring remain separate. |
| **Rollover** | Contact sensor in a path; button, star, wire, or invisible region variants. |
| **Rollunder** | Passage sensor beneath a visible guide or sign. |
| **Opto / beam switch** | Non-contact crossing sensor with explicit direction and debounce. |
| **Region / proximity trigger** | Invisible editor-visible area emitting enter, exit, dwell, or directional events. |
| **Lane switch** | Rollover/opto assigned to lane state, lane-change logic, or shot recognition. |
| **Moving / rotating target** | Target geometry driven by a motor/servo while retaining ordinary target events. |

### 4.5 Paths and routing geometry

| Component | Contract and common variants |
| --- | --- |
| **Lane** | Bounded path with optional entry, success, exit, and occupancy sensors. |
| **Lane group** | Logical grouping for completion, cycling, lane change, or bonus. |
| **Orbit** | Long return lane, usually defined by ordered entry/success sensors. |
| **Loop** | Repeatable ordered traversal; may count speed, repeats, or combo timing. |
| **Solid ramp** | Spline or segmented elevated surface with width, grade, side rails, entrance, exit, and fall policy. |
| **Wireform / habitrail** | Spline-driven rail pair/tube with supports, junction rules, and elevation. |
| **Return lane** | Path delivering a captured or elevated ball back toward a known table region. |
| **Subway / tunnel** | Hidden route linking capture and eject devices; shown clearly in Build mode. |
| **One-way gate** | Passive directional barrier with hinge, damping, and allowed direction. |
| **Diverter** | Stateful actuator selecting between route targets. |
| **Up/down ramp** | Actuated ramp switching path topology and elevation. |
| **Transfer / crossover** | Explicit link between playfield levels or remote table regions. |
| **Procedural path light** | Non-colliding light chain bound to a path; useful for “shoot here” and progress feedback. |

### 4.6 Capture, storage, and ejection

| Component | Contract and common variants |
| --- | --- |
| **Scoop** | Visible capture region plus eject actuator; may route to the same or another device. |
| **Saucer / kickout hole** | Visible resting capture with a directed kickout. |
| **VUK / popper** | Capture plus vertical eject, commonly feeding a ramp or upper playfield. |
| **Ball cup / cradle** | Visible holding geometry with controlled release. |
| **Hold post / stop gate** | Retractable post or gate temporarily preventing onward travel. |
| **Physical lock** | Device with capacity and release routing used by lock logic; its storage function is physical, its multiball meaning is logical. |
| **Trough** | Multi-ball storage, inventory, serve routing, jam detection, and recovery. |
| **Drain / outhole assembly** | Exit detection followed by storage/eject routing. DACK may simulate the hidden portion while exposing its state. |
| **Ball elevator** | Motor/servo transport between elevations or devices. |
| **Magnet hold** | Timed or rule-controlled capture using a magnet actuator and release behavior. |

### 4.7 Mechanical toys and moving geometry

| Component | Contract and common variants |
| --- | --- |
| **Motor / rotating shaft** | Continuous or positioned rotation driving a toy, target, gate, or disk. |
| **Servo** | Bounded position actuator with speed, easing, and named poses. |
| **Stepper** | Discrete indexed movement for reels, toys, or mechanical counters. |
| **Rotating/spinning disk** | Surface changing ball direction through motion/friction. |
| **Turntable** | Larger route-changing rotating platform. |
| **Moving ramp / bridge** | Geometry with named poses and topology changes. |
| **Trapdoor / collapsing bridge** | Timed or rule-triggered path removal with safe ball-state handling. |
| **Rising post / blocker** | Retractable collision element used for saves, routing, or challenge. |
| **Crane / grabber** | Motor/servo/magnet composition that transports or releases a ball. |
| **Shaker / vibration toy** | Presentation/force effect with strict intensity and accessibility limits. |
| **Fan / airflow region** | Directed continuous force; primarily a DACK-friendly digital mechanism. |

### 4.8 Lights and displays

| Component | Contract and common variants |
| --- | --- |
| **General illumination (GI)** | Ambient table lighting grouped by region; never the only carrier of game state. |
| **Insert lamp** | Playfield lens/light in round, arrow, bar, letter, icon, or custom shape. |
| **Spot lamp** | Directional illumination of a physical target or document region. |
| **Flasher** | High-energy feedback light with rate/intensity limits and reduced-flash substitute. |
| **RGB light** | Color-addressable light with palette, intensity, and semantic role. |
| **Light ring / strip / matrix** | Ordered light group used for progress, direction, countdowns, or spectacle. |
| **Lane/path chase** | Procedural ordered animation along a path or shot. |
| **Status indicator** | Lock, jackpot, multiball, extra ball, shoot-again, mode, or player state indicator. |
| **Backglass/backbox light** | Presentation light independent of playfield collision. |
| **Score reel** | Mechanical-style numeric display driven by score events. |
| **Segment display** | Numeric/alphanumeric status display. |
| **DMD / LCD / message panel** | Rich display surface for words, missions, poems, OCR finds, and effects. |
| **Topper / beacon** | Optional spectacle layer; must have quiet and reduced-motion/flash profiles. |

## 5. Logical Cards: Meaning Without New Physics

These are reusable logic Cards, not physical shelf parts. They bind to devices,
sensors, lights, sounds, effects, source regions, or other rules.

| Logic Card | Responsibility |
| --- | --- |
| **Shot** | Recognize one target/sensor or an ordered entry-success traversal. |
| **Sequence shot** | Recognize an ordered series with reset and timeout rules. |
| **Shot group / bank** | Aggregate shots for completion, cycling, or shared state. |
| **Combo** | Reward named shots completed within timing/order constraints. |
| **Mode / mission** | Activate a bounded ruleset with start/end conditions and presentation. |
| **Counter / timer** | Reusable bounded state with events and display bindings. |
| **Multiplier / bonus** | Transform scoring or end-of-ball awards. |
| **Jackpot / super jackpot** | High-value qualified award with reset/escalation policy. |
| **Skill shot / super skill shot** | Launch-phase target opportunity. |
| **Mystery award** | Seeded selection from an inspectable allowed reward set. |
| **Extra ball** | Award an additional ball under explicit limits. |
| **Ball save** | Replace a drained ball during a visible time/ball allowance. |
| **Ball hold** | Temporarily retain an in-play ball during a show or rule; then release it. |
| **Ball lock** | Count physical or virtual locked balls toward progression. |
| **Multiball** | Start/add balls, track balls in play, end at a defined condition, and coordinate locks. |
| **Ball routing** | Choose or queue eject destinations and confirm successful transfer. |
| **Hurry-up** | Decaying timed value attached to one or more shots. |
| **Ball search / stuck rescue** | Safely pulse eligible devices or restore a known ball state after timeout. |
| **Tilt warning / tilt** | Accumulate warnings and apply a clear penalty/state transition. |
| **End-of-ball bonus** | Summarize and award collected values when active balls are gone. |
| **Achievement / completion** | Persistent or session-scoped milestone with explicit reset policy. |

## 6. DACK-Native Document Components

These make the table belong to DACK rather than merely recreating a traditional
simulator.

| Component/Card | DACK behavior |
| --- | --- |
| **Text-plow zone** | Ball passes through mapped text and mutates the safe clone. |
| **Text-bounce zone** | Text geometry behaves as collision, optionally by word, region, or confidence. |
| **Conditional material zone** | Bounce, pass, slow, accelerate, recolor, or destroy based on word, style, state, or rule. |
| **OCR/word shot** | A detected word becomes a named shot without changing its source appearance. |
| **Semantic insert** | A source word/icon is lit or recolored as a rule indicator. |
| **Word lock / word hold** | A qualified word or region controls capture/lock progression. |
| **Paragraph ramp / rail** | A detected or creator-drawn region supplies a transformable path or surface. |
| **Icon bumper / UI target** | Confirmed icon, pillbox, logo, or control becomes a target or skin anchor. |
| **Keyword hazard / power-up** | Words such as `FREEZE`, `MULTI`, or `DEADLINE` inherit authored behaviors. |
| **Document mission** | Ordered words, headings, dates, names, or app vocabulary define shots and goals. |
| **Source-bound light** | Glow/recolor follows a registered source object without degrading native pixels. |
| **Mutation gate** | A rule reacts to holes/scars created by Brickbat, Platformer, projectiles, or Pinball. |
| **Fallback word token** | Uses an authored or seeded fallback such as `WUT`, `TLDR`, or `TEXT` when semantics are unavailable. |

## 7. Editor-Only Construction Components

These appear in Build/Understand views and vanish completely in Play unless a
creator deliberately exposes a diagnostic overlay.

- ball spawn, serve point, and player start;
- drain, out-of-bounds, floor, and rescue regions;
- pivot, rotation arc, resting pose, and travel limits;
- spline path with width, grade, elevation, endpoints, caps, and junctions;
- entry, success, exit, dwell, and direction sensors;
- capture point, capacity, eject point, direction, strength, and destination;
- ball-routing graph and device occupancy view;
- collision hull/material and one-way-normal preview;
- elevation/Z-layer and crossover preview;
- light group, show timeline, and reduced-flash preview;
- source-region/OCR binding confidence and mutation mask;
- hidden trigger, logical link, Card dependency, and event trace;
- flipper reach, bumper impulse, plunger trajectory, and stuck-ball heatmap;
- table validator with launch-to-drain and rescue-path checks.

## 8. Common Card Contract

Every placed pinball component receives the shared DACK instance fields plus
only the applicable component facets.

### 8.1 Shared instance fields

- stable definition ID, instance ID, version, and creator-visible name;
- transform, native-pixel bounds, pivot, elevation, draw/collision layers;
- enabled, visible-in-play, editor-only, locked, opacity, tint, and shadow;
- collision material, tags, family compatibility, and source-region binding;
- definition defaults, project variant, placed overrides, and reset policy;
- sound/effect/light bindings and accessibility presentation profile.

### 8.2 Sensor facet

- event type: enter, exit, hit, release, pulse, spin, position, or value;
- directionality, debounce, cooldown, repeat/one-shot, and enabled conditions;
- actor/ball filters and event payload.

### 8.3 Actuator facet

- actuator type, impulse/torque/position, angle, speed, return, hold, delay;
- cooldown, power curve, active pose, disabled behavior, and event bindings;
- deterministic simulation-clock ownership.

### 8.4 Ball-device facet

- capacity, capture region, entrance confirmation, occupancy, and jam timeout;
- eject point, direction, strength, retry, success confirmation, and targets;
- ball tags/ownership, routing priority, release queue, and rescue behavior.

### 8.5 Path facet

- spline/segments, width, surface, grade, elevation, side containment, direction;
- entrances, success points, exits, branches, fall policy, and procedural skin;
- editor handles that remain usable at native resolution.

### 8.6 Light/display facet

- type, color/palette, intensity, blend, group, state, animation, and priority;
- source-binding, visibility contrast, reduced-flash/reduced-motion substitute;
- unlit state that remains identifiable when it carries essential information.

## 9. Art-State Requirements

Component art is a skin over stable geometry. The minimum reusable state set is:

1. unlit/idle;
2. lit/qualified;
3. active/hit;
4. disabled, depleted, or broken where applicable;
5. editor-selected and editor-invalid overlays generated by DACK, not baked in;
6. shadow as an independent transformable layer where a shadow is useful.

Not every state needs a separate bitmap. A spinner should rotate one clean
asset; a procedural flipper should rotate around its Card pivot; an insert may
change material/color; rails and wireforms should use straight, curve, cap,
support, and junction pieces along splines. Runtime state must never be encoded
only by inaccessible strobing or color.

## 10. Table Recipe Cards

A complete themed table is represented by a **Table Recipe Card**, a nested Card
whose cover may use the large table composition as its thumbnail. The COLLATE
underlay/concept image is therefore useful even though it is not collision art:
it becomes the recognizable cover for the COLLATE recipe and component family.

The Card exposes two equal, compact actions:

- **Parts** opens the component shelf already filtered to the theme's compatible
  flippers, bumpers, targets, paths, lights, displays, effects, and sounds.
- **Place Table** opens a ghost preview of the complete authored recipe over the
  current document or screen. Dragging the Card cover onto the playfield invokes
  this same preview; it never bypasses confirmation.

The recipe may offer **Starter**, **Full**, and later creator-authored variants.
Placement follows the existing Add/Replace/Cancel safety contract:

- **Add** places the recipe without deleting existing authored objects;
- **Replace Generated Table** removes only objects belonging to the previously
  generated recipe instance;
- **Cancel** leaves the level byte-for-byte unchanged.

The preview shows native-pixel bounds, the document-safe interior, drain,
shooter lane, flipper reach, and any source regions that would be covered or
mutated. The recipe scales/reflows its *table hardware* to the usable source
rectangle; it never scales the captured document to fit the artwork.

Applying a recipe instantiates ordinary editable Cards rather than one flattened
machine. Every rail, bumper, light, shot, sound, and rule retains its own identity
and can be moved, deleted, replaced, or overridden immediately. Instances retain
their recipe origin so DACK can later offer **Refresh Unmodified Parts**, **Open
Theme Parts**, or **Detach From Recipe** without overwriting creator changes.

A Table Recipe Card contains references to:

- shell/layout recipe and responsive anchor constraints;
- compatible component definitions and their selected skins;
- optional opaque/glowing underlay and backglass/HUD presentation;
- rule, shot, light-show, sound, semantic, and accessibility profiles;
- thumbnail/preview tiers, provenance, version, and required dependencies.

Thumbnail requirements:

- use a legible cached still rather than a continuously animated table;
- preserve the theme title and overall silhouette at compact Card size;
- use a `256 px` shelf preview and smaller density-aware cache tiers;
- show badges for `Starter`, `Full Table`, source compatibility, missing
  dependencies, and local/quarantined status outside the artwork itself;
- never imply that the thumbnail's visible geometry is the collision authority.

This yields both desired workflows without creating separate asset systems:
**browse inward** from the COLLATE cover to hand-build from its parts, or **place
outward** from the same cover to begin with a complete, editable table.

## 11. Shelf Taxonomy

The Pinball shelf uses compact card-shaped tiles and the same category grammar
as the rest of DACK:

1. **Essentials** — ball, shell recipe, playfield, flippers, plunger, drain,
   trough/serve, rails, posts, rubbers, apron.
2. **Control** — nudge, tilt, magna-save, center post, auto-launch.
3. **Rebound** — pop/passive bumpers, slingshots, kickers, kickbacks.
4. **Targets & Sensors** — stand-up/drop/vari targets, banks, spinners,
   rollovers, optos, captive balls, bash toys.
5. **Paths** — lanes, orbits, loops, ramps, wireforms, gates, diverters,
   subways, crossovers, upper playfields.
6. **Capture & Routing** — scoops, saucers, VUKs, cups, locks, elevators,
   magnet holds, routing links.
7. **Motion & Toys** — motors, servos, steppers, disks, bridges, trapdoors,
   cranes, blockers, shakers, fans.
8. **Lights & Displays** — GI, inserts, spots, flashers, strips, matrices,
   reels, segment displays, DMD/LCD panels.
9. **Rules** — shots, combos, modes, timers, bonuses, saves, holds, locks,
   multiball, routing, hurry-ups, achievements.
10. **Document & Semantic** — text materials, OCR shots, word missions,
    paragraph paths, icon targets, semantic inserts, mutation gates.
11. **Art & Sound** — table skins, backglass/underlays, part skins, HUDs,
    light shows, effects, music, and sound Cards.

The Inspector may show facets from several categories at once. The shelves do
not duplicate an object merely because it can participate in several rules.

## 12. Capability Tiers

### Tier 0 — honest starter table

- shell/playfield, ball, two flippers, plunger or auto-launch;
- shooter lane, rails/walls, posts/rubbers, apron, drain, trough/serve;
- slingshots, pop bumpers, basic stand-up targets, rollovers, inserts;
- score, ball count, nudge/tilt, ball save, and stuck-ball recovery;
- text-plow material and safe-clone mutation.

### Tier 1 — complete construction-kit vocabulary

- spinners, lane groups, orbits/loops, ramps/wireforms, gates/diverters;
- scoops, saucers, VUKs, drop banks, kickbacks, captures, routing;
- holds, physical/virtual locks, multiball, combos, missions, jackpots;
- magnets and coherent light/sound/show bindings.

### Tier 2 — advanced mechanisms and toys

- upper playfields, subways, moving ramps, captive balls, vari-targets;
- motors, servos, steppers, rotating disks, cranes, elevators, trapdoors;
- multi-playfield routing visualization and authorable mechanical sequences.

### Tier 3 — spectacle and simulation depth

- backglass mechanisms, score reels, DMD/LCD composition, toppers;
- richer ball/material profiles, measured high-rate physics options;
- accessibility-safe show authoring and advanced diagnostics.

Tier 0 is the art-production priority. Tier 1 defines the first genuinely broad
builder. Tiers 2 and 3 remain vocabulary-compatible without delaying either.

## 13. Validation Invariants

- Every visible collision-critical part has explicit geometry; art is never the
  sole physics definition.
- Every ball device declares capacity, capture confirmation, eject behavior,
  target routing, timeout, and recovery.
- A hold cannot silently become a lock, and a lock cannot silently remove a
  ball from play without declaring its logical/physical model.
- Every elevation transition has a declared entrance, exit, and failure/fall
  policy. Crossovers do not collide merely because their art overlaps.
- Gates show their allowed direction in Build mode; diverters expose all poses
  and routes.
- No authored configuration may permanently trap every active ball without a
  ball-search or reset path.
- Flipper reach, drain width, plunger trajectory, and ball radius are validated
  at the actual native-pixel playfield size.
- All editor handles, invisible sensors, paths, and routing lines disappear in
  Play mode.
- Essential state is conveyed by shape/text as well as color; flashing devices
  have reduced-flash and quiet alternatives.
- Document mutation affects the safe clone only and participates in undo/reset,
  save/load, and cross-playset persistence.
- A generated theme may skin components and set presentation defaults, but it
  may not conceal unreviewed changes to physics or rule values.

## 14. First Component-Art Production Queue

Before another complete table, finish a small interchangeable **COLLATE! Tier 0
kit** at actual game scale:

1. ball, left/right flipper, plunger/auto-launch face, apron and drain cover;
2. rail straight/curve/cap, post, rubber, lane divider, and shooter-lane pieces;
3. pop bumper, slingshot, stand-up target, drop target, and spinner;
4. round, arrow, bar, and letter inserts plus a flasher and path-light segment;
5. one gate, one scoop/saucer face, and one VUK opening as Tier 1 previews;
6. every item shown unlit, lit, active, and disabled where meaningful, with
   shadows separated and physics anchors documented.

The existing COLLATE underlay remains a mood/assembly reference. It is not a
substitute for this inventory.

## 15. Research Basis and Further Reading

- [Mission Pinball Framework: Pinball Mechanisms](https://missionpinball.org/latest/mechs/)
  is the primary modern vocabulary check. Its mechanism catalog separates
  flippers, bumpers, spinners, targets, ramps, magnets, ball devices, lights,
  motors, switches, troughs, and related hardware.
- [MPF Ball Devices](https://missionpinball.org/latest/mechs/ball_devices/),
  [Ball Holds](https://missionpinball.org/latest/game_logic/ball_holds/), and
  [Ball Locks](https://missionpinball.org/latest/game_logic/ball_locks/) support
  DACK's distinction between capture hardware, temporary holds, and multiball
  lock logic.
- [Visual Pinball Engine Switch Manager](https://docs.visualpinball.org/creators-guide/editor/switch-manager.html)
  demonstrates why collisions and mechanisms should emit events rather than
  own scoring rules; it distinguishes bumper, gate, target, kicker, spinner,
  flipper, and trigger switch semantics.
- [Visual Pinball](https://github.com/vpinball/vpinball) is a useful open-source
  reference for live table editing and simulator/editor separation.
- The [Stern Deadpool Premium/LE manual](https://sternpinball.com/wp-content/uploads/2018/12/Deadpool_LE_Pre_web.pdf)
  provides a real production-machine parts/assembly cross-check for flippers,
  bumpers, spinners, ramps, troughs, VUKs, and other devices.
- Bill Budge's historic [Pinball Construction Set overview/manual artifact](https://smalltalkzoo.computerhistory.org/users/Dan/uploads/PinballConstructionSet.pdf)
  is the conceptual ancestor: a graphical parts box in which creators change
  layout, physical laws, scoring, and sound relationships. DACK extends that
  construction-set idea into Cards and a document-native playfield compiler.
