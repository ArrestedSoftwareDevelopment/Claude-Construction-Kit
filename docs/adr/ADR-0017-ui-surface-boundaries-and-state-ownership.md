# ADR-0017: UI Surface Boundaries and State Ownership

**Status:** Accepted for incremental extraction  
**Date:** 2026-08-14

## Context

The RAD proved the interaction model quickly, but its composition root has also
become the implementation site for nearly every interface. `Main.cs` currently
builds and coordinates the Cockpit, contextual family pages, shelves, floating
Inspector, Sprite Studio, live sprite pad, quick strip, mode HUDs, Boss UI,
Live Overlay 0, Snapshot review, persistence, and substantial simulation logic.
It also holds direct references to selected actor Controls and mutable playset
state. This makes a visual adjustment capable of disturbing gameplay ownership,
and makes it difficult to tell whether closing one surface should discard,
commit, pause, or preserve its work.

The prototype surfaces prove useful attention levels, but they are not all
permanent peer applications. DACK's existing product specification names eight
stable task workspaces: **Overview, Player, Actors, World, Logic, Effects,
Assets, and Understand**. Game families contribute content to those workspaces;
they do not create parallel shells. The architectural problem is that the RAD's
scene hierarchy, contribution contract, state owner, and undo participation are
still implicit in one mega-controller.

## Decision

DACK will regroup the prototype surfaces beneath one session and one editor
shell. The shell exposes the eight stable task workspaces and lets registered
family descriptors contribute shelves, rules, effects, diagnostics, and
property schemas inside them. The Inspector follows the single selection.
Focused tools such as Sprite Studio may occupy a whole monitor or detached
window, but remain owned projections of a task workspace rather than separate
state authorities. `Main` becomes a composition root: it creates services,
loads root scenes, connects typed contracts, and performs no domain editing.

### Canonical scene hierarchy

```text
DackApplication.tscn
|- PlayfieldHost.tscn
|  |- SnapshotRenderer
|  |- WorldActorLayer
|  |- PlaysetRuntimeHost
|  `- PlaysetHudHost
|- EditorShell.tscn
|  |- AppMenuBar
|  |- StableWorkspaceTabs (Overview/Player/Actors/World/Logic/Effects/Assets/Understand)
|  |- FamilyPresetSwitcher
|  |- WorkspaceContributionHost
|  |- SelectionInspector
|  `- OwnedFocusHost
|     |- SpriteStudioView (Assets projection; may detach/full-screen)
|     |- LiveSpritePad (Assets quick-edit section)
|     `- RadQuickStrip (development command projection)
`- SystemSurfaceHost
   |- BossOverlay.tscn
   |- SnapshotReviewDialog.tscn
   `- LiveOverlayWindow (separate native window/monitor)
```

Mode HUDs are separate children of `PlaysetHudHost`, not conditionals that
construct one another: `BrickbatHud.tscn`, `PinballHud.tscn`,
`PlatformerHud.tscn`, and later HUDs following the same `IPlaysetHud` contract.

### State owners

| State | Authoritative owner | UI consumers |
|---|---|---|
| Whole product transaction boundary | `DackSession` | editor shell, playfield, services |
| Active level, Snapshot/Analysis identity, dirty flag | `DackSession.Workspace` | shell, review dialog, playfield |
| Active playset and editor/play/frozen phase | `DackSession.Play` | all windows, HUD host, transport bar |
| Selected entity/object/region by stable ID | `DackSession.Selection` | workspaces, Inspector, Studio, sprite pad |
| Level objects and actor definitions | `LevelDocument` | playfield, cards, Inspector, Studio |
| Runtime actor bodies, score, balls, projectiles | playset runtime | HUDs and playfield only |
| Animation edit draft and preview clock | `SpriteStudioSession` | Sprite Studio only until commit |
| Live pixel-pad transaction | `SpritePadSession` | pad and linked preview until commit/cancel |
| Open/closed/focused surface and panel layout | `UiWorkspaceState` | UI shell only; user preference persistence |
| Undo/redo history | `DackSession.History` over document commands | shell, Inspector, Studio, sprite pad |
| Capture candidate before approval | `SnapshotCandidateSession` | refresh summary only |
| Boss/overlay safety and pointer ownership | `PresentationSafetyService` | all top-level surfaces |

Selection is an ID plus kind and revision—not an `ActorView` reference. Views
resolve an ID through `LevelDocument` or runtime projection and tolerate the
selection disappearing.

### Event contract

UI scenes do not call one another. They issue typed commands to services and
subscribe to immutable state-change records.

Representative commands include `SelectObject`, `SetPlayset`,
`SetSessionPhase`, `OpenSurface`, `ApplyPropertyChange`,
`CommitAnimationDraft`, `BeginSnapshotRefresh`, `AcceptSnapshotCandidate`, and
`InvokeBossSafety`. Representative notifications include `WorkspaceChanged`,
`SelectionChanged`, `PlaySessionChanged`, `DocumentObjectChanged`,
`RuntimeTelemetryChanged`, and `PresentationSafetyChanged`.

Commands are narrow and intentional. Notifications contain identity/revision
and do not expose mutable Controls. High-frequency gameplay telemetry uses a
direct playset-to-HUD projection rather than a general global event bus.

### Undo and transaction boundaries

- Level/document changes are commands and participate in undo/redo.
- Dragging, scaling, rotating, card assignment, property edits, animation
  commits, and pixel-pad commits each create one coalesced history entry.
- Pointer hover, active tab, window position, preview frame, camera position,
  and HUD animation are transient and never enter document history.
- Sprite Studio and the live pad edit private drafts. **Apply** commits one
  command; **Cancel** leaves the document untouched.
- Runtime destruction, score, balls, deaths, and projectiles belong to the play
  session. They become document history only through an explicit creator
  command such as **Keep Mutated Playfield**.
- A Snapshot refresh candidate owns no workspace state until accepted. Reject,
  timeout, Boss, or capture failure cannot create an undo entry or dirty level.
- Undo commands store stable asset/object IDs and values, never Node references.

### Surface contracts

- **Editor shell:** presents the eight stable task workspaces, family/preset
  switcher, navigation, Esc ownership, and commands. Workspace contribution
  sections are lazy scene instances. The shell does not own the selected actor.
- **Inspector:** resolves a selection schema and commits property commands. It
  floats beside other pages but never stores the selected object itself.
- **Sprite Studio:** is the focused Assets-workspace projection. Its session owns
  an isolated animation draft, preview clock, sequence selection, and attachment
  slots. Full-screen/detached presentation does not create another selection or
  document owner. Close prompts only for a changed draft.
- **Live sprite pad:** owns a tiny pixel transaction with immediate preview;
  Apply/Cancel is explicit and source artwork remains immutable.
- **RAD quick strip:** is a replaceable command palette with no domain state and
  may disappear from release builds without removing capabilities.
- **Mode HUDs:** render compact runtime telemetry and issue permitted runtime
  commands. They do not inspect the level document or manipulate selection.
- **Diagnostic/safety surfaces:** Boss, Live Overlay, capture review, and
  diagnostics are coordinated by `PresentationSafetyService`. Safety outranks
  modal/edit state; diagnostics are read-only projections.

## Migration plan

Extraction proceeds without a big-bang rewrite:

1. Introduce one `DackSession` aggregate containing stable selection records,
   workspace/play state, and `CommandHistory`; retain temporary resolved-view
   adapters while controls migrate to IDs.
2. Move the floating Inspector into `InspectorModal.tscn`; retain adapters into
   current methods while property commands are introduced.
3. Extract mode HUDs and compact telemetry records. This is low-risk and removes
   playset conditionals from the UI composition root immediately.
4. Extract Sprite Studio's draft session and mount its view as the focused Assets
   workspace; then extract the live pad into the same ownership path.
5. Replace Cockpit family pages with the eight workspace descriptors and move
   `FamilyPageShell` content into registered family contributions one group at a time.
6. Move Boss/refresh/overlay coordination behind `PresentationSafetyService`.
7. Move simulation systems out of `Main`; reduce it to startup, service wiring,
   scene mounting, and shutdown.

Each extraction requires a parity fixture or manual acceptance script before
the old path is removed. Temporary adapters are acceptable; duplicate ownership
is not.

## Acceptance criteria

- No UI surface directly reads or mutates another surface's controls.
- Closing or hiding a surface cannot erase domain state accidentally.
- One authoritative owner exists for selection, playset phase, document state,
  runtime state, and each edit draft.
- All document mutations are undoable commands or explicitly confirmed imports.
- A HUD can be replaced without modifying a playset simulation.
- Sprite Studio opens in a test scene with a supplied actor definition,
  independent of Cockpit and playfield.
- `Main` contains composition/lifecycle wiring, not individual page builders or
  game rules.

## Consequences

There will be more scene and contract files, but each becomes independently
previewable, testable, and replaceable. The separation makes dual-monitor
presentation natural: Cockpit and playfield/overlay windows consume the same
services without sharing a scene tree or mutable selected-Control pointer.

The Card metaphor remains the visible language. This ADR changes ownership and
wiring beneath it, not the interaction model the RAD has validated.

## RAD implementation checkpoint (2026-08-14)

The first extraction is now executable rather than aspirational:

- `DackSession` owns workspace/play state, stable selection, and command history.
- `EditorShell.tscn` owns the menu, transport, family selector, eight stable
  workspace tabs, and Inspector mount point.
- `InspectorModal.tscn` owns its window chrome, movement, close behavior, and
  content host; `Main` no longer implements modal dragging.
- Family choice is orthogonal to workspace choice. Platformer, Brickbat,
  Pinball, and Overhead register contributions inside the fixed workspaces.
- Actors and World have stable-ID outliners for selecting obscured instances.
- Actor rename is the first document command and supports Undo/Redo. The same
  command boundary will be extended to placement and property edits.
- `UiSmokeAudit.tscn` asserts scene ownership, exact workspace order, family
  selector presence, and both outliners in a headless run.
- `PlatformerHud.tscn` is the first extracted mode HUD. It owns formatting,
  drag/clamp behavior, and presentation caching while `Main` publishes only a
  compact `PlatformerHudTelemetry` value plus editability. Brickbat and Pinball
  should follow this boundary as their simulation/rendering classes are split.
- `BrickbatHud.tscn` now owns its whitespace-aware/manual placement, edit
  chrome, score/ball/cooldown presentation, OCR status, and found-word poem
  layout. `BrickbatOverlay` retains ball, paddle, target, laser, and effects
  simulation and publishes a compact `BrickbatHudTelemetry` projection.
- `PinballHud.tscn` owns the movable score/ball/status panel. `PinballOverlay`
  retains ball physics, flippers, plungers, rollovers, text impacts, and sound
  events while publishing `PinballHudTelemetry`.
- `DackSession.SpriteStudio` now owns the selected animation source identity,
  target actor ID, imported frame set, focused clip frames, scrub position, and
  dirty/commit state. Existing Godot clip rows remain temporary view adapters;
  they no longer own the focused frame or draft status.
- `SpriteStudioView.tscn` now owns Studio chrome, scrolling, close lifecycle,
  content mounting, and the session-backed clean/unsaved indicator. `Main`
  mounts current frame/sequence controls into its `ContentHost` as migration
  adapters instead of constructing another application shell.
- `DackSession.SpriteStudio.PixelPad` now owns the live-linked pixel draft and
  its exact baseline. Pixel strokes still update every actor bound to the
  working model immediately, while **Cancel Pixels** restores the baseline and
  **Apply Pixels** produces one undoable workspace command. A dirty pad cannot
  silently retarget itself when selection changes, and its command retains the
  original model identity so later Undo/Redo cannot alter a newly selected
  actor. Imported/source artwork remains immutable.
- The foundation fixture now verifies immediate preview, exact cancel, Apply,
  Undo, and Redo for pixel drafts. The UI smoke audit verifies that the focused
  Sprite Studio surface mounts the Apply/Cancel transaction controls.
- `DackSession.PresentationSafety` now exclusively owns Boss state, native
  overlay activity, temporary desktop interaction and its timeout, plus the
  Snapshot refresh/candidate lifecycle. Invalid combinations are structurally
  prevented: Boss releases pointer ownership and cancels pending refresh work;
  refresh releases interaction before capture; candidates remain detached until
  explicitly accepted. `Main` retains only native-window and view side effects.
- `BossOverlay.tscn` is now an independent safety surface projected from that
  state. The foundation audit exercises overlay, interaction, refresh-delay,
  Boss, timeout, and exit transitions; the UI smoke audit verifies the scene is
  mounted.
- Simulation extraction has begun with `PlatformerLocomotion`. Human keyboard
  bindings now emit a compact `PlatformerIntent`; deterministic locomotion rules
  consume that intent plus a playfield context without polling input or touching
  actors. Existing acceleration, friction, gravity, ladder/text climbing,
  slides, conveyors, facing, and bounds tuning are preserved. This gives AI,
  replay, attract-mode demos, and accessibility adapters the same movement
  contract while collision resolution remains correctly owned by the playfield.
  Ladder and opted-in text climbing are capabilities of every side-view preset;
  the old Vertical/Climber choice now affects layout/tuning rather than silently
  disabling placed ladders in horizontal levels.
- Ground enemies now consume the same locomotion service with an enemy tuning
  profile that preserves their slower, direct arcade patrol response. Their AI
  supplies horizontal intent and may supply vertical intent when a tracking
  enemy reaches a ladder with the player above or below. Placed ladders remain
  available without special artwork; text climbing still respects the actor's
  text-aware rule. Flyers and stationary actors retain distinct policies.
- `GroundEnemyIntentPlanner` now owns the pure decision layer for Default,
  Patrol, Track, Defend, Flee, and Horde ground roles. It emits the same
  `PlatformerIntent` consumed by locomotion plus role tuning; it cannot mutate
  actors or query scene geometry. Edge/support reversal remains a collision-map
  decision after proposed motion. Foundation fixtures cover pursuit, ladder
  direction, fleeing, defend radius, and horde speed.
- Level persistence is now separated into `DackLevelManifest`, actor/world DTOs,
  and `DackLevelCodec`. The codec validates format/version, normalizes missing
  legacy collections, supports in-memory tests, and writes through a temporary
  file before atomically replacing the destination. `Main` only projects the
  current session to/from the DTO. A generated Office-style fixture verifies
  stable IDs, ladder geometry/appearance, rolling-barrel speed, player source,
  and enemy AI/weapon/toughness across JSON round trips; the user's authored
  level is never modified by the audit.
- An explicit level save now freezes the current native-resolution working clone
  to a uniquely named project Snapshot and stores its resource path/source name
  in the manifest. Load restores that image before world objects and actors.
  Older v1 files without these optional fields remain valid and report their
  legacy external-source behavior. Re-saving upgrades them; originals are never
  edited and a failed image write cannot be referenced by the JSON.
- `DackSession.Level` now binds an immutable `LevelDocument` rather than treating
  JSON DTOs as product state. It owns typed playset/platformer and frozen-source
  identity plus stable actor/world indexes. Serialization objects are defensively
  copied at both boundaries and are never exposed as the document's mutable
  collections; lookups return immutable domain records/identity values. Duplicate
  stable IDs are rejected. `LevelRepository` is now the persistence boundary,
  while `Main` remains a temporary capture/restore projector during migration.
- `DackSession.PlatformerRuntime` now owns transient player position, velocity,
  grounded state, score, lives, health, deaths, goal completion, status, and
  gameplay countdowns. Frame-rate motion and timers deliberately remain outside
  document history and do not broadcast aggregate changes; meaningful progress
  changes publish compact runtime snapshots. The Platformer HUD now projects
  from this snapshot instead of reading controller fields. Temporary properties
  in `Main` preserve existing game rules while scene-dependent geometry migrates.
  Damage/death, invulnerability, one-time goal awards, score/status awards,
  new-run reset, entering Play, death-preview timing, and last-life recovery are
  already deterministic runtime transitions. `Main` reacts to their explicit
  outcomes with animation, sound, projectiles, and comic effects; it no longer
  edits the related counters itself.
- `PlatformerWorldQuery` is now the immutable per-frame contract between scene
  geometry and simulation rules. Player and ground enemies share one captured
  view of play bounds, text/solid surfaces, ramps/conveyors/elevators, goals,
  start identity, hostile hit bounds, and spawn-marker rules. It owns landing,
  ceiling clamping, minimum support, edge look-ahead, significant actor overlap,
  and goal intersection. This removes duplicate player/enemy collision rules and
  the old double scan used to identify contact deaths. Enemy-spawn markers are
  normalized to the existing 1-10 interval/burst/max-active contract but remain
  inert until a marker is explicitly bound to an enemy Card; the refactor does
  not invent authoring intent or change current placement behavior.
- Enemy Spawn Points can now bind to an authored enemy Card by stable IDs from
  the Inspector. The optional binding is part of `LevelDocument`, round-trips in
  v1 files, rejects duplicates/dangling markers/player templates, and remains
  backward compatible with unbound older levels. `EnemySpawnScheduler` converts
  each bound marker's 1-10 interval, burst, and max-active values into ordered,
  deterministic requests. `Main` realizes those requests through a reserved
  actor pool: runtime copies inherit animation, AI, projectile, toughness,
  appearance, text-awareness, and size from the template; pooled copies are
  reclaimed on Edit/Reset/load and are never serialized as authored actors.
- Editor visibility is now independent from Edit/Play authority. `E` enters Edit
  and exposes the editor, `P` enters Play and hides it, and `Esc` toggles all
  editor surfaces without changing the active authority. Dragging Cards, actors,
  world objects, endpoints, or source regions must never hide or restore the UI.
  The sole Esc priority exception is releasing live-desktop pointer ownership so
  the creator cannot be trapped in an interactive overlay.
- Completed placement gestures now enter `DackSession.History` without replaying
  their already-visible preview. Actor drags capture position, home position,
  and manual-placement state by stable actor ID; world-object body, endpoint,
  and elevator-range drags capture immutable `WorldObject` values by stable
  instance ID. Releasing the pointer produces one Undo entry regardless of how
  many preview updates occurred during the drag. Undo/Redo resolves the ID back
  through the current scene adapter and updates the live `LevelDocument`.
- Inspector edits now use the same preview/commit boundary. World speed,
  thickness, range, tint, opacity, direction, rotation, and slope normalization
  resolve immutable objects by stable instance ID. Actor AI, projectile ability,
  text awareness, radar, toughness, scale, tint, opacity, visibility, shadow,
  facing, name, and projectile/effect bindings resolve stable actor IDs. Slider
  and color-picker gestures preview continuously and create one history entry on
  release/close; keyboard and discrete changes create one intentional command.
  Actor commands retain the complete affected Card-instance state so scale and
  binding Undo cannot leave partial side effects behind. Actor movement,
  Inspector edits, and rename now synchronize the same immutable document used
  by Save rather than waiting for a later scene recapture.
- World Card placement, duplication, deletion, and bulk clear now use commands
  over immutable values and stable instance IDs. Undo restores the original
  identity and attributes; deleting a bound Enemy Spawn Point also captures and
  restores its enemy Card binding, while permanent removal prunes that dependent
  relationship from `LevelDocument`. The initial scene is bound as a live
  document at launch, and Save remains an atomic serialization of that owner.
- Enemy Card placement, duplication, and deletion now use the same stable-ID
  command boundary. New authored actors receive fresh identities instead of
  inheriting a recycled pool slot ID; Undo/Redo restores source art references,
  overrides, placement, and dependent Spawn Point bindings. Duplicate Instance
  is bounded to five derived variants per animation/Card source (plus the base
  placement). Runtime spawner copies remain pooled transients and do not enter
  the authored document or consume this budget.
- RAD v1 level persistence now records canonical `actorInstances`: stable ID,
  base Card/source version, placement, and a null-free sparse override patch.
  The resolved expanded `actors` list is emitted beside it temporarily as a
  compatibility projection for the existing scene adapter. New reads prefer
  the sparse instance if the two disagree; legacy files with only expanded
  actors are upgraded in memory and are not rewritten until an explicit Save.
  Generated fixtures verify both directions and confirm unchanged Blue Guard
  defaults do not appear as fake overrides.
- `ActorLevelAdapter` is now the only Godot projection boundary for saved actor
  properties. Level load consumes canonical sparse `actorInstances` directly;
  legacy expanded actors are upgraded by the codec before projection. Actor
  Undo/Redo and level restoration share the same application rules and
  `ActorAnimationCatalog`, eliminating duplicate source-switch and property-copy
  blocks from `Main`. A generated adapter fixture covers identity, source,
  hunting AI, home/placement, size, radar, toughness, appearance, and projectile/
  effect bindings through expanded and sparse inputs.
- `WorldObjectLevelAdapter` is now the matching persistence projection boundary
  for world geometry and logic objects. Persistence DTOs remain data-only, while
  the adapter owns conversion to and from the immutable runtime value.
- `AuthoringGestureCoordinator<T>` now owns the shared preview-to-command
  transaction for actor placement, actor Inspector gestures, and world-object
  body/endpoint/property editing. It accepts stable IDs and immutable before/
  after values, emits one command on completion, and discards duplicate or no-op
  gestures. `Main` retains only scene lookup, preview, projection, and refresh
  callbacks; the three formerly duplicated gesture state machines are gone.

The legacy family-page builders remain unmounted migration scaffolds while
their specialized controls are moved into contribution factories. They are not
allowed to regain navigation or state authority and can be deleted once parity
fixtures cover their remaining controls.
