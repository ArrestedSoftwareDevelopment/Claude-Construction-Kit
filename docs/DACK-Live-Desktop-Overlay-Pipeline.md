# DACK Live Desktop Overlay Pipeline

**Status:** LO-0 implemented as an experimental vertical slice; hardware exit gate pending
**Reviewed:** 2026-08-14
**Scope:** Windows-first transparent desktop presentation, live pointer/window signals, input routing, semantic alignment, safety, and staged integration with Snapshot playfields
**Related:** [Live Capture and Scene Understanding](DACK-Live-Capture-and-Understanding-Plan.md), [Ambient Toys and Desk Pets](DACK-Ambient-Toys-and-Desk-Pets.md), [GUI Architecture](DACK-GUI-Architecture.md), [ADR-0012](adr/ADR-0012-snapshot-analysis-clone-state-separation.md)

## 1. Product decision

The static Screenshot RAD proved native-pixel interpretation, OCR, text terrain,
clone mutation, and cross-playset gameplay. It cannot by itself support a true
desktop toy. A cat that watches the real pointer, a focus spotlight that follows
the current work area, or a disco layer over a document needs a transparent live
presentation surface above the actual desktop.

DACK therefore treats these as independent axes:

| Axis | Meaning | Default policy |
| --- | --- | --- |
| **Presentation liveness** | DACK actors, lights, effects, and HUD render over the real desktop through a transparent overlay. | Live in Desktop Toy mode. No screen capture is required. |
| **Interaction liveness** | Pointer position, approved buttons/hotkeys, focus, monitor geometry, and window events feed intent/perception. | Live but read-only and bounded. Never inject input into another app. |
| **Semantic liveness** | Text, icons, paragraphs, OCR labels, backgrounds, and collision geometry are rediscovered from pixels/UIA. | Frozen Snapshot plus explicit Refresh. Continuous semantic refresh is experimental and off by default. |

This separation is normative. “Live Desktop” must never imply continuous OCR,
continuous full-screen capture, or permission to manipulate the source desktop.
A toy-only session can operate without capturing or storing a single desktop
pixel.

## 2. Two complementary runtime surfaces

### 2.1 Snapshot Playfield

The existing playfield remains a DACK-owned native-resolution clone. It supports
destruction, text mutation, paragraph transforms, authored collision, packaged
levels, deterministic tests, reset, and variants. Brickbat, Platformer, Pinball,
and authored combat continue to use it.

### 2.2 Live Overlay Surface

The overlay is a borderless, transparent, monitor-aligned Godot window that
draws only DACK-owned content:

- actors, shadows, particles, virtual laser dots, lights, focus masks, and HUD;
- optional Build/Understand handles only while explicitly engaged;
- no screenshot background and no opaque fake desktop;
- no second simulation or duplicated level state.

The real application remains visible beneath it. The passive overlay does not
take keyboard focus and does not prevent ordinary clicks, scrolling, selection,
dragging, or typing in the underlying application.

The same session may project to:

1. one transparent overlay on source monitor 0;
2. the Cockpit on monitor 1 when available;
3. the existing single-monitor editor fallback;
4. a Snapshot Playfield window when the creator freezes/captures the desktop.

All are views of one `DackSession` and one simulation clock.

## 3. Overlay composition

Back to front:

1. the real Windows desktop/application, owned by Windows and never drawn by DACK;
2. optional full-monitor shader masks: focus dimmer, flashlight darkness, color wash;
3. grounded DACK decoration and actor shadows;
4. desktop toys, actors, props, projectiles, and virtual targets;
5. transient effects, word/letter presentation, and lighting accents;
6. compact HUD/status indicators;
7. interaction handles or the toy context card while Interaction Mode is armed;
8. the safety indicator when required.

Snapshot pixels and clone-only mutations are absent unless the user explicitly
switches to or composites a captured playfield. A focus spotlight and Disco mode
are overlay effects; they do not require a screenshot.

## 4. Window architecture

### 4.1 Godot-first spike

Create one native `Window`/DisplayServer-backed overlay using:

- transparent background/per-pixel transparency;
- borderless and always-on-top flags;
- no-focus behavior while passive;
- whole-window mouse passthrough while passive;
- exclusion from DACK's own capture path where supported;
- the physical position and dimensions of source monitor 0;
- a transparent viewport clear color and only DACK-owned CanvasItems.

Godot exposes transparent, borderless, always-on-top, no-focus,
mouse-passthrough, and exclude-from-capture window flags. It also exposes the
global mouse position in screen coordinates. The spike must verify actual
Windows behavior on the target hardware rather than assuming the flags compose
perfectly across drivers and multiple displays.

Godot's polygonal mouse-passthrough API is not the primary plan: on Windows the
portion outside the accepted polygon is not drawn, which conflicts with a
full-screen visual overlay containing distant lights/effects. Keep visual
presentation and temporary interaction ownership separable.

### 4.2 Interaction surface strategy

Use two stages:

**R0 — explicit Interaction Mode.** The passive overlay is entirely
click-through. A global command temporarily arms DACK interaction, shows the
pointer/indicator, and allows selection/right-click behavior cards. Escape,
Boss Key, timeout, or finishing the action returns immediately to passthrough.
This is simple, visible, reversible, and testable.

**R1 — actor-local native hit testing.** After the overlay is stable, evaluate a
small Windows adapter that accepts clicks only over current interactive actor/UI
bounds and passes all other points to the underlying application. This may use a
dedicated small interaction window per active cluster or reviewed native window
hit testing. It must be validated across process boundaries; returning
`HTTRANSPARENT` alone is not assumed to guarantee the desired behavior for
unrelated underlying applications.

The right-click Cat behavior card remains the desired direct experience, but it
must never create a monitor-sized invisible input blocker.

## 5. Platform services and ownership

```text
DackSession (single authority)
  -> OverlayCoordinator
       -> IOverlayWindowHost
       -> DesktopCoordinateService
       -> OverlayInputRouter
       -> DesktopSignalBroker
       -> OverlayRenderProjection
       -> OverlaySafetyController
  -> Snapshot/Analysis/Environment services (optional frozen semantic map)
  -> Simulation + Actor Motors + Behavior Cards
```

### `IOverlayWindowHost`

Owns creation, monitor placement, transparency, z-order, passthrough, focus
policy, visibility, capture exclusion, DPI/device recovery, and teardown. It
does not own actor AI or source analysis.

### `DesktopCoordinateService`

Converts explicitly among `DesktopPx`, monitor-local physical pixels,
`SourcePx`, `SnapshotPx`, overlay viewport coordinates, and Godot logical/UI
coordinates. It owns negative monitor origins, independent DPI, rotation,
usable bounds, and taskbar/work-area policy. No unqualified `Vector2` crosses
this boundary.

### `OverlayInputRouter`

Samples global pointer position and button state only for enabled interactions,
converts them to immutable intent events, and arbitrates Passive versus
Interaction Mode. It never sends clicks, keystrokes, or pointer movement to the
underlying application.

### `DesktopSignalBroker`

Publishes event-driven, read-only signals such as foreground-window changes,
window move/resize/minimize/close, monitor topology, session lock/unlock,
sleep/resume, and source availability. Signals are facts, not gameplay
commands. Raw app titles, pointer trails, and document content are not logged by
default.

### `OverlayRenderProjection`

Projects the one session's actors/effects/lights to the overlay and enforces the
desktop composition policy. It does not advance simulation.

### `OverlaySafetyController`

Owns the global Boss/Return-to-Desktop hotkey, emergency hide, passthrough
restoration, audio suspension, provider parking, and crash recovery marker. The
current in-focus shortcut is insufficient for a no-focus desktop overlay; the
Windows spike must register and test a true process-global safety hotkey.

## 6. Semantic alignment without continuous capture

Desktop toys should gain capability gradually:

### Geometry tier 0 — monitor world

No desktop pixels are captured. Actors understand monitor bounds, selected
usable work area, optional creator-authored floor, and DACK props. This is enough
for idle, walking, pointer watching, chasing a virtual laser, and Disco/focus
effects.

### Geometry tier 1 — frozen semantic map

The creator captures once. DACK aligns the approved Snapshot/Analysis to the
same `DesktopPx` transform and lets actors use its text floors, words, icons,
paragraphs, and whitespace. The map is explicitly marked with capture age.
Underlying application changes do not silently rewrite it.

### Geometry tier 2 — live window rectangles

Read-only Windows window/focus/location events update coarse surfaces and
occluders without recapturing pixels or rerunning OCR. A cat may perch on a
window edge, retreat when a window moves, or remain within the selected app
bounds. These OS rectangles are a separate evidence layer from Snapshot text.

### Geometry tier 3 — explicit semantic refresh

`Refresh Source` creates a candidate Snapshot/Analysis, displays a diff, and
applies/rebinds only after approval. Until committed, the actor continues using
the last coherent map.

### Geometry tier 4 — continuous experiment

Only after profiling and identity/rebinding tests may changed tiles be captured
and analyzed incrementally. Visual frames and semantic revisions publish
atomically; stale OCR can never overwrite a newer environment. This tier is not
required for the first Desk Cat.

## 7. State machine

```text
Off
  -> Starting
  -> Passive Overlay
       -> Interaction Armed -> Interacting -> Passive Overlay
       -> Semantic Refresh Pending -> Review -> Passive Overlay
       -> Suspended (Boss, lock, sleep, secure desktop, failure)
  -> Stopping -> Off

Any state -> Faulted Safe -> overlay hidden + input passthrough restored
```

Entering Passive succeeds only after transparency and passthrough are confirmed.
If either cannot be confirmed, DACK falls back to Snapshot/single-window mode and
explains why. The application must never leave an invisible input-capturing
window after a handled exception or normal shutdown.

## 8. Timing and performance model

The overlay has independent cadences:

- visual interpolation/render: normally 60 Hz; adaptive 30 Hz or suspended when
  nothing visible changes;
- pointer target sampling: at render cadence while relevant, otherwise stopped;
- ambient decisions/perception: low fixed cadence, typically 5–10 Hz;
- window/monitor signals: event-driven and coalesced;
- semantic capture/analysis: none while idle; explicit job by default;
- OCR: only against a selected frozen Snapshot and never a live frame loop.

Initial targets on the recorded baseline hardware:

- passive sleeping toy: under 1% average CPU, measured rather than promised;
- no full-monitor CPU pixel buffer or GPU texture allocated in overlay-only mode;
- pointer-to-visible-reaction p95 below 50 ms;
- Interaction Mode arm/disarm below 100 ms with no stolen underlying click;
- zero whole-image capture, OCR, or analysis during ten minutes of passive use;
- bounded actor/effect counts and graceful reduction before input or actor motion
  becomes irregular.

## 9. Privacy and safety invariants

1. Overlay-only mode captures and persists no desktop pixels.
2. DACK never injects input, edits documents, moves real windows, or closes apps.
3. Pointer positions are transient intent data and are not persisted as a trail.
4. Source-app identity/title collection is minimized and local; visible UI
   clearly identifies any selected capture target.
5. Boss Key hides every DACK surface and suspends sound/simulation immediately.
6. Session lock, secure desktop, sleep, monitor removal, or device loss produces
   a safe hidden/passthrough state.
7. DACK-owned overlay/editor windows are excluded from DACK capture when the OS
   supports it; exclusion is defense in depth, not a security guarantee.
8. Reduced Motion, No Strobe, high-contrast, opacity, and light-intensity limits
   apply to focus, flashlight, laser, and Disco effects.
9. The live desktop is never publishable. Only an explicitly reviewed,
   cloned, metadata-scrubbed Snapshot can enter a level/package.

## 10. Implementation milestones

### LO-0 — transparent overlay proof

- Open a transparent, borderless, always-on-top, passive click-through window on
  desktop/source monitor 0.
- Render a stationary Desk Cat and a moving diagnostic dot with no screenshot.
- Read global pointer coordinates and display a non-persistent debug crosshair.
- Put the Cockpit on monitor 1 when available; retain the current single-monitor
  fallback.
- Verify desktop clicks, typing, selection, scrolling, Alt+Tab, and taskbar use
  are unaffected.
- Implement a true global Boss hotkey and guaranteed teardown.

**Exit gate:** twenty minutes of ordinary desktop use with the overlay active,
no blocked click/focus, no recursive capture, clean monitor/DPI transforms, and
reliable emergency hide.

**Implementation checkpoint (2026-08-14):** The RAD now reconfigures its root
window as the monitor-0 overlay, preserves the separate monitor-1 Cockpit,
renders the Mattz Desk Cat and a global-pointer diagnostic without a screenshot,
and restores the prior window state on exit. Windows-global `Ctrl+Alt+B` Boss and
`Ctrl+Alt+O` overlay-return shortcuts run on a dedicated message thread and are
delivered to Godot on its main thread. Overlay activation fails closed if those
safety shortcuts or transparent-window support are unavailable. The root window
uses borderless, always-on-top, unfocusable, exclude-from-capture, and full mouse
passthrough flags; passthrough is enabled last on entry and disabled first on
teardown. Compilation and headless foundation/asset audits pass. The exit gate
remains deliberately open until real Windows hardware confirms cross-process
click-through, DPI/monitor alignment, Boss behavior while DACK lacks focus, and
twenty-minute ordinary desktop use.

### LO-1 — interaction and toy shell

- Add visible Interaction Mode with arm/disarm hotkey and timeout.
- Reuse the Cat right-click behavior card in the overlay.
- Add actor placement, scale, and monitor-bound floor without semantic capture.
- Persist overlay placement/behavior policy separately from transient position.

**Exit gate:** select, right-click, configure, and release the cat without
leaking focus or leaving an invisible blocker.

**Implementation checkpoint (2026-08-14):** The experimental overlay now has a
Windows-global `Ctrl+Alt+I` Interaction command. It explicitly disables whole-
window passthrough, makes the overlay focusable, displays a prominent armed
banner, and enables direct cat dragging/right-click inspection for at most 20
seconds. Esc, the same chord, timeout, Boss, or overlay teardown closes the cat
card and restores passive passthrough. Failure to register the optional
Interaction chord does not disable safe LO-0 presentation; it simply leaves
interaction unavailable. Hardware testing must still prove there is no leaked
focus or invisible blocker across the release paths.

### LO-2 — first real cat loop

- Separate pointer intent from the actor Motor.
- Implement Watch Pointer, Chase Pointer, and virtual Laser Pointer states.
- Use existing Idle/Walk/Run/Pounce animations and conservative cooldowns.
- Add Wander/Nap with a low-cost decision scheduler.
- Keep Bash Text disabled until a coherent semantic map is bound.

**Exit gate:** the cat remains responsive and charming while the underlying app
remains fully usable, and Boss/suspend/recovery paths remain reliable.

**Early implementation checkpoint:** Observe, Watch Pointer, Chase Pointer,
Pointer-Offset Laser, and Autonomous Laser pursuit now run on the live overlay.
The distinct laser dot either follows a stored distance/direction from the real
pointer or glides among bounded randomized destinations. Watch changes facing
without movement; pursuit remains on the usable desktop floor, stops near the
target, and selects Idle/Run presentation. The Mattz source's native left-facing
orientation is now explicit actor metadata rather than inverted chase logic.
Pounce, anticipation, cooldown variation, complete environment collision, and
the extracted reusable Motor remain later LO-2 work.

The first Snapshot-aligned locomotion slice is now present behind the cat's
**Use frozen text surfaces** toggle. A committed analysis exports immutable,
word-bounded line segments with Snapshot/revision identity; the overlay registers them 1:1 from
monitor 0's top-left without stretching and displays its map status while Interaction
Mode is armed. Pursuit can land/fall on line tops, jump toward nearby higher
lines, and crawl through tightly spaced overlapping lines. Desktop-floor fallback
remains authoritative when the map is absent or incompatible. This does not yet
close LO-3: source identity/staleness review, creator ladders, paragraph sides,
and robust route planning still require the frozen-document alignment pass.

Broad analysis-line and UI-container rectangles are not collision surfaces when
an authoritative text mesh is available. Word cells are joined only across
ordinary local spacing and split at large gaps, preserving short labels and
separate controls as short surfaces. Watch Pointer is gaze-only; direct pointer
pursuit rejects implausibly distant upward intent, while virtual-laser play may
deliberately route farther vertically.

The first route mapper consumes those same word-bounded segments as immutable
nodes. It admits only locally plausible walk, jump, close-climb, and drop edges,
uses a bounded best-first search, and hands the Motor one waypoint rather than a
whole behavioral script. Routes are recomputed at five-to-six Hz or after a
material target change, so pointer pursuit reacts quickly without searching the
screen graph every rendered frame. Failure is harmless: the existing direct
movement and desktop-floor rules remain the fallback.

### LO-3 — frozen document alignment

- Bind an explicitly captured Snapshot/Analysis to Desktop coordinates.
- Let the cat stand on text/regions and target OCR words from that frozen map.
- Display map age/staleness and provide `Refresh Source` review.
- Enable clone-only Bash Text presentation; never alter the live application.

**Exit gate:** text interaction and visual effects align at native resolution,
and rejecting a refresh leaves the active map/session unchanged.

**Experimental refresh checkpoint (2026-08-14):** Windows-global
`Ctrl+Alt+R` now requests one monitor-0 capture through Godot's screen-image
API. The excluded overlay is suspended for two frames first. The captured pixels
are copied into a new immutable `SnapshotBaseline`, analyzed through the existing
OCR-guided pipeline, and retained as a candidate while the prior Snapshot/map
remain authoritative. A focused review dialog reports native dimensions and
word/line/paragraph/visual counts. Apply commits the candidate to
`PlayfieldSurface`, resets its clone/runtime region state, rebuilds the profile,
and atomically rebinds the overlay text map; Keep Current, timeout, Boss, or
overlay teardown discards it. Accepted PNG history is local and git-ignored.
This is a proof implementation: analysis currently completes on the main thread,
the review is a summary rather than a visual diff, and window/region source
selection plus lineage-assisted rebind remain later LO-3 work.

### LO-4 — window-aware toys and lights

- Add event-driven top-level window bounds/focus evidence.
- Add Focus Spotlight, reading strip, flashlight, and Disco Light Cards.
- Test occluder/geometry choices without requiring live OCR.
- Establish app-type presets without embedding app-specific manipulation.

### LO-5 — capture-provider productization

- Add reviewed monitor/window/region providers and selection UI.
- Measure Windows Graphics Capture versus Desktop Duplication by capability.
- Add resize/access-loss/device recovery and candidate refresh/rebind.
- Consider native shared textures only if measured copies/uploads are a real
  bottleneck.

### LO-6 — optional incremental semantics

- Tile/dirty-region capture, bounded analysis, stable-ID reconciliation, atomic
  publication, stale-job rejection, and creator-visible diagnostics.
- Ship only if it materially improves a playset without violating idle cost,
  predictability, or creator trust.

## 11. Test matrix

- Windows 10 20H1+ and Windows 11 supported builds;
- 100%, 125%, 150%, and mixed-DPI displays;
- source monitor at positive and negative desktop origins;
- monitor 0 only, monitor 0 + editor monitor 1, hot unplug/reconnect;
- taskbar on each edge, auto-hide, multiple taskbars;
- Word/LibreOffice, browser, text editor, GIMP/Krita, File Explorer, desktop;
- windowed/maximized/full-screen apps and virtual desktops;
- Alt+Tab, Win key, snapping, drag/resize, scrolling, text selection, context menus;
- sleep/resume, lock/unlock, UAC/secure desktop, RDP change, GPU reset/device loss;
- transparency unavailable, capture exclusion unavailable, source closed/minimized;
- Boss Key from an underlying app while DACK has no focus;
- clean process exit and forced-failure recovery with passthrough restored.

## 12. First implementation recommendation

Begin with **LO-0 only**. Do not implement Windows Graphics Capture, Desktop
Duplication, UIA, OCR refresh, cat pathfinding, or lighting in the same spike.
The first question is narrower and more important:

> Can DACK render one crisp animated cat over monitor 0, follow the real pointer
> as a diagnostic signal, never interfere with the underlying application, and
> disappear safely every time?

Once that answer is yes, the existing cat animations and behavior card make
LO-1/LO-2 comparatively small. If the overlay/input contract is wrong, adding
behavior first would merely hide the architectural failure beneath charming
animation.

## 13. Primary technical references

- Godot `DisplayServer`: <https://docs.godotengine.org/en/stable/classes/class_displayserver.html>
- Windows Graphics Capture: <https://learn.microsoft.com/en-us/windows/apps/develop/media-authoring-processing/screen-capture>
- Desktop Duplication API: <https://learn.microsoft.com/en-us/windows-hardware/drivers/display/desktop-duplication-api>
- `WM_NCHITTEST`: <https://learn.microsoft.com/en-us/windows/win32/inputdev/wm-nchittest>
- `SetWindowDisplayAffinity`: <https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-setwindowdisplayaffinity>
