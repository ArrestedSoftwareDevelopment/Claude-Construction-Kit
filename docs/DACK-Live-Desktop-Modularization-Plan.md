# DACK Live Desktop Modularization Plan

**Status:** Active implementation-control plan  
**Date:** 2026-08-23  
**Scope:** Live Desktop, native windows, safety, desktop signals, explicit Snapshot refresh, capture adapters, and the remaining root-controller seams they depend on  
**Authority:** Subordinate to ADR-0011, ADR-0012, ADR-0013, ADR-0016, and ADR-0017. This document controls implementation order and exit gates; it does not redefine their product decisions.  
**Research input:** [`../DACK-Live-Desktop-Research-Report.md`](../DACK-Live-Desktop-Research-Report.md)

**Implementation record — 2026-08-23:** Phase 0 lifecycle characterization and the first Phase 1 seam are implemented. `OverlaySessionCoordinator` now projects the authoritative `PresentationSafetyService` through named transitions; `IOverlayWindowHost` uses platform-neutral physical-pixel placement records; the existing root-window host implements that contract; and `Main` routes enter, exit, interaction, refresh timing/cancellation, Boss, timeout, and shutdown through the coordinator. The hardware presentation path is intentionally unchanged. Phase 1 remains Conditional until the manual Desk Cat overlay script confirms parity.

## 1. Outcome

DACK will present actors, effects, lights, and small interaction surfaces over the real Windows desktop while preserving one safe, clone-based game engine and one creator session.

The modularized system must support three independent policies:

1. **Presentation liveness:** transparent DACK-owned visuals over the real desktop.
2. **Interaction liveness:** read-only pointer, hotkey, focus, monitor, and window signals; no input injection into another application.
3. **Semantic liveness:** an immutable Snapshot/Analysis remains active until the creator explicitly accepts a refresh candidate. Continuous semantics are optional, experimental, and off by default.

The ordinary Cockpit, Snapshot playfield, dedicated Live Overlay window, and future second-monitor editor are multiple views over one `DackSession` and one simulation. They are not separate applications or engines.

## 2. Why this refactor is required now

The current RAD proves the experience but leaves its live-desktop orchestration concentrated in `Main.cs`. The root controller currently:

- changes the root Godot window into the overlay and restores it;
- parks and restores the editor, workshop, Boss cover, launch surface, and second window;
- binds the cat and frozen text map;
- owns Interaction Mode entry, timeout, and teardown projections;
- delays, captures, analyzes, reviews, accepts, discards, and persists refresh candidates;
- translates global hotkey messages into all of those operations.

This works as a hardware spike. Extending it directly with HWND discovery, WinEvents, WGC, DXGI, DPI transforms, HDR normalization, or device recovery would make `Main` the Windows backend as well as the composition root. ADR-0011 explicitly prohibits that dependency direction.

The refactor is therefore **behavior-preserving extraction before backend expansion**. A smaller `Main.cs` is a useful symptom, not the objective. The objective is one owner per state and an adapter boundary at every OS/Godot edge.

## 3. Binding constraints

### 3.1 Product and safety

- Never edit, close, type into, click, or otherwise control another application.
- Never treat capture exclusion as a security boundary.
- Passive overlay must be click-through and no-focus.
- Interaction Mode is explicit, visibly armed, time-bounded, and released by Esc, Boss, timeout, overlay exit, source loss, or process shutdown.
- Boss preempts ordinary UI, capture, analysis, audio, and interaction work.
- Overlay-only operation performs no capture, OCR, or Snapshot write.
- Refresh creates an immutable candidate. Reject, failure, timeout, and Boss preserve the active baseline, analysis, clone, and semantic map.
- Originals are never mutated. Gameplay remains confined to the DACK-owned working clone.

### 3.2 Architecture

- Core records and policies do not depend on Godot, HWNDs, WinRT, DXGI, or UI controls.
- Godot owns scene-tree nodes, textures, windows, and final presentation on its main thread.
- Windows adapters publish facts and capabilities through interfaces; they do not own gameplay or session state.
- Analysis consumes immutable buffers and emits versioned immutable results.
- Runtime does not capture, OCR, enumerate windows, or call UI Automation during a simulation tick.
- Background results carry session/source/request identity and are discarded when stale.
- Assemblies are not split merely for appearance. Begin with namespaces/folders and extract a project only when a stable platform or deployment boundary warrants it.

### 3.3 Compatibility

- The existing root-window overlay remains available as a temporary adapter until the dedicated window passes the hardware matrix.
- Existing `Ctrl+Alt+B`, `Ctrl+Alt+O`, `Ctrl+Alt+I`, and `Ctrl+Alt+R` behavior remains stable during extraction.
- Snapshot Platformer, Brickbat, Pinball, Overhead, Reassembly, save/load, OCR-off play, and two-monitor editing remain regression gates.
- `gl_compatibility` remains the renderer until transparent-window behavior is proven and a measured zero-copy requirement justifies a renderer spike.

## 4. Target logical architecture

```text
DackApplication / Composition Root
  |- DackSession
  |- LiveDesktopComposition
  |    |- OverlaySessionCoordinator          Application policy/state transitions
  |    |- SnapshotRefreshCoordinator         candidate lifecycle and async jobs
  |    |- DesktopCoordinateService           typed coordinate transforms
  |    |- IOverlayWindowHost                 native-window capability boundary
  |    |- IOverlayRenderProjection           Godot visual projection
  |    |- IOverlayInputRouter                pointer intent and interaction scope
  |    |- IDesktopSignalBroker               window/monitor/session facts
  |    `- ISourceProviderRegistry            explicit capture providers
  |- Snapshot / Analysis / Environment services
  |- SimulationWorld
  `- Editor / Playfield / HUD projections

Dack.Platform.Windows
  |- WindowsOverlayWindowHost
  |- WindowsGlobalHotkeyService
  |- WindowsDesktopSignalBroker
  |- WindowsGraphicsCaptureProvider          after the provider spike
  `- optional DesktopDuplicationProvider     only for measured dirty-region work

Dack.Godot Host
  |- LiveOverlayWindow.tscn
  |- DesktopOverlaySurface
  |- OverlayRenderProjection
  |- SnapshotReviewDialog
  `- ordinary Cockpit / playfield windows
```

This remains a modular monolith. Only the Windows adapter may ultimately merit its own assembly/native extension because it owns Win32/WinRT/DXGI dependencies and device lifetime.

## 5. Module contracts

### 5.1 `OverlaySessionCoordinator`

Owns the application-level state machine, not native windows or Nodes.

```text
Off
  -> Starting
  -> Passive
       -> InteractionArmed -> Passive
       -> RefreshCapturing -> RefreshReview -> Passive
       -> BossSuspended -> Passive or Off
  -> Stopping
  -> Off
```

Responsibilities:

- validate commands against safety state and provider/window capabilities;
- coordinate `PresentationSafetyService` transitions;
- issue platform/view effects through narrow ports;
- retain no `Control`, `Window`, texture, HWND, or mutable actor reference;
- publish immutable `OverlaySessionChanged` records with revision and reason;
- ensure every partial start has a compensating teardown path.

Representative commands:

- `EnterOverlay(screenId)`;
- `ExitOverlay(reason)`;
- `ArmInteraction(timeout)` / `ReleaseInteraction(reason)`;
- `BeginRefresh(sourceRequest)`;
- `AcceptRefreshCandidate(candidateId)` / `DiscardRefreshCandidate(candidateId)`;
- `InvokeBoss(enabled)`;
- `HandleDisplayTopologyChanged()`;
- `Shutdown()`.

### 5.2 `IOverlayWindowHost`

Owns native-window mechanics only:

- create/destroy or attach/detach;
- monitor placement and physical bounds;
- transparency and per-pixel background;
- borderless/topmost/no-focus policy;
- passive passthrough and temporary interaction ownership;
- capture exclusion;
- DPI/device/topology recovery;
- deterministic fail-safe teardown.

It reports capabilities and errors. It never binds the cat, advances simulation, captures pixels, opens review UI, or chooses product policy.

Initial implementations:

1. `RootWindowOverlayHost` — adapter over current behavior; temporary parity/fallback.
2. `GodotOverlayWindowHost` — dedicated `Window`; desired normal path.
3. `WindowsOverlayWindowDecorator` — optional narrowly scoped HWND style enforcement if Godot flags do not achieve cross-process passthrough reliably.

### 5.3 `OverlayRenderProjection`

Projects immutable overlay view state into `DesktopOverlaySurface`:

- actors, effects, lights, status indicators, pointer/laser diagnostics;
- frozen semantic surfaces with explicit map age;
- suspension and visibility;
- no simulation advancement and no session mutation.

The same simulation can project into Snapshot and Live Overlay windows without ticking twice.

### 5.4 `OverlayInputRouter`

- samples read-only global pointer and approved hotkey intent;
- maps desktop coordinates through `DesktopCoordinateService`;
- sends intent to actor controllers only while permitted;
- never injects input or stores raw pointer trails by default;
- owns actor-local hit-test policy when that later becomes available;
- does not own the Interaction Mode timeout or safety state.

### 5.5 `DesktopCoordinateService`

All cross-boundary coordinates use named records:

```text
DesktopPxPoint / DesktopPxRect
MonitorPxPoint / MonitorPxRect
SourcePxPoint / SourcePxRect
SnapshotPxPoint / SnapshotPxRect
OverlayPxPoint / OverlayPxRect
PlayfieldPxPoint / PlayfieldPxRect
EditorUiPoint / EditorUiRect
```

The service owns:

- negative desktop origins;
- monitor-local physical pixels;
- per-monitor DPI and orientation;
- work area versus full monitor;
- Snapshot-to-overlay registration;
- the current no-stretch rule when a Snapshot is smaller than its monitor;
- explicit rounding and half-open rectangle policy.

Unqualified Godot `Vector2` remains permitted inside a single view or simulation subsystem. It may not cross capture/desktop/Snapshot/window boundaries.

### 5.6 `IDesktopSignalBroker`

Publishes read-only facts:

- monitor topology and work-area changes;
- foreground window;
- top-level window show/hide/move/resize/minimize/close;
- extended frame bounds;
- move/size begin and end;
- session lock/unlock and sleep/resume;
- selected source loss or replacement.

The broker does not capture pixels, infer gameplay, or mutate a Snapshot. Application policy decides whether a cat perches, retreats, pauses, or requests a semantic refresh.

### 5.7 `ISourceProvider` and refresh coordination

The accepted source contract remains authoritative:

```text
Describe
Capabilities
CaptureFullAsync
RequestRefreshAsync
CaptureChangesAsync             only when declared
StopAsync
```

Provider sequence:

1. `ImageSource` — existing files/frames.
2. `GodotMonitorCaptureSource` — current `ScreenGetImage` fallback behind the contract.
3. `WindowsMonitorSource` / `WindowsWindowSource` — WGC spike and eventual adapter.
4. `RegionSource` — explicit crop over an admitted monitor/window frame.
5. Dirty/delta provider — experimental only after tile-backed clones.

`SnapshotRefreshCoordinator` owns job identity, cancellation, candidate publication, review outcome, and stale-result rejection. Providers only acquire frames and metadata.

## 6. State ownership matrix

| State | Owner | Explicitly not owned by |
| --- | --- | --- |
| Active Snapshot, Analysis, clone, level dirty state | `DackSession.Workspace` | overlay window, capture provider |
| Overlay/Boss/interaction/refresh phase | `PresentationSafetyService` + `OverlaySessionCoordinator` | `DesktopOverlaySurface`, hotkey thread |
| Native overlay window flags and placement | `IOverlayWindowHost` | `Main`, cat controller |
| Overlay actor/effect view state | `OverlayRenderProjection` | native window host |
| Simulation actor state | `SimulationWorld` / actor runtime | overlay view, Cockpit |
| Coordinate transforms and monitor registration | `DesktopCoordinateService` | individual views/providers |
| Window/focus/session facts | `IDesktopSignalBroker` | gameplay systems |
| Capture device/session lifetime | concrete `ISourceProvider` | Snapshot repository, `Main` |
| Refresh candidate before approval | `SnapshotRefreshCoordinator` | active workspace/playfield |
| Global hotkey registration/thread | `WindowsGlobalHotkeyService` | UI controls |
| Review UI visibility and controls | Snapshot review view | candidate/domain state |

Duplicate ownership is a blocking defect. Temporary adapters may project old fields, but they must not become second writers.

## 7. Threading and publication

### Godot main thread

- Nodes, Controls, Windows, textures, drawing, and final scene commits;
- application command dequeue;
- immutable view-model application;
- bounded texture updates.

### Windows adapter threads

- global hotkey message loop;
- WinEvent callbacks normalized into immutable events;
- WGC/DXGI device and frame acquisition when introduced.

Callbacks never touch Godot objects. They enqueue bounded facts with timestamps and sequence IDs.

### Worker jobs

- frame normalization, hashing, Snapshot admission staging;
- analysis/OCR over immutable buffers;
- candidate summaries and diffs;
- serialization staging.

Every job carries session ID, request ID, source ID/version, content hash, provider/algorithm version, and cancellation token. Publication is atomic. If the active request has changed, the result is discarded.

Back-pressure policy is “keep the last coherent state.” Refresh work may be canceled or dropped; it may not partially update collision, pixels, OCR, or environment identity.

## 8. Scene/window composition

Target hierarchy:

```text
DackApplication
|- PlayfieldHost
|- EditorShell
|- SystemSurfaceHost
|  |- BossOverlay
|  `- SnapshotReviewDialog
|- LiveOverlayWindow             dedicated native Window
|  `- DesktopOverlaySurface
`- optional CockpitWindow        second-monitor view over same session
```

Rules:

- Boss and teardown enumerate every DACK-owned native window.
- The Live Overlay window never contains the Cockpit or Snapshot playfield.
- Closing/hiding a view does not stop or duplicate simulation unless commanded.
- Display removal moves the affected view to a safe primary display or closes only that projection.
- The root window remains ordinary while the dedicated overlay is active.
- Interaction ownership affects only the overlay window, never the entire application.

## 9. Migration sequence and exit gates

### Phase 0 — characterize and freeze the proven behavior

**Purpose:** establish evidence before moving ownership.

Actions:

- record the current overlay state transitions and failure paths;
- add coordinator-level characterization fixtures for enter, exit, Boss, interaction timeout, refresh accept/discard/failure, and shutdown;
- instrument overlay entry/exit time, pointer-to-actor latency, capture time, analysis time, and idle allocations;
- run the current single/dual-monitor manual script;
- verify no capture/OCR occurs during passive overlay use;
- record the current root-window adapter as temporary, not target architecture.

**Exit:** tests describe current behavior closely enough that extraction failures are visible. No product behavior intentionally changes.

### Phase 1 — extract overlay lifecycle from `Main`

**Purpose:** establish the application seam while retaining the current root-window host.

Actions:

- introduce `OverlaySessionState`, commands, events, and `OverlaySessionCoordinator`;
- adapt `PresentationSafetyService` rather than duplicating its state;
- wrap current root-window behavior as `RootWindowOverlayHost`;
- move enter/exit/interaction/Boss orchestration out of `Main`;
- leave `Main` responsible only for composition, command routing, and temporary view adapters;
- make teardown idempotent and test partial-start failure at each step.

**Exit:** `Main` contains no overlay state machine or native flag ordering. Current cat, hotkeys, Interaction Mode, refresh, and Boss behavior pass unchanged using the root adapter.

### Phase 2 — extract refresh workflow and source provider fallback

**Purpose:** remove capture/analyze/review orchestration before adding a new backend.

Actions:

- introduce `SnapshotRefreshCoordinator` and request/candidate identities;
- move two-frame delay, capture request, analysis job, candidate review state, accept/discard, and cancellation out of `Main`;
- wrap `ScreenGetImage` in `GodotMonitorCaptureSource`;
- keep Snapshot admission and analysis contracts unchanged;
- ensure view dismissal, Boss, source change, or newer request cancels/stales old results;
- keep PNG history optional, local, and git-ignored behind a repository interface.

**Exit:** `Main` calls `BeginRefresh` and renders coordinator state; it does not capture or construct a candidate. Apply/discard identity tests pass.

### Phase 3 — typed coordinates and projection boundary

**Purpose:** remove implicit monitor/Snapshot/control scaling before multiple windows and HWND evidence.

Actions:

- introduce coordinate record types and half-open rectangle helpers;
- migrate overlay pointer, desktop bounds, usable work area, frozen text-map registration, and cat target transforms;
- extract `OverlayRenderProjection` from `DesktopOverlaySurface` orchestration;
- retain internal Godot coordinates within views;
- test 100/125/150/200% DPI, negative monitor origin, portrait rotation metadata, and smaller-than-monitor Snapshot without stretch.

**Exit:** no unqualified vector crosses the live desktop/Snapshot/window boundary; transform fixtures round-trip within documented tolerance.

### Phase 4 — dedicated Live Overlay window

**Purpose:** stop transforming the root application window into the overlay.

Actions:

- create `LiveOverlayWindow.tscn` with `embed_subwindows=false` behavior;
- implement `GodotOverlayWindowHost`;
- keep the root adapter selectable as a diagnostic fallback;
- keep Cockpit/playfield alive while overlay presentation runs;
- bind one simulation/view model to both Snapshot and overlay projections;
- enumerate every native DACK window in Boss and shutdown teardown;
- validate passive passthrough against unrelated processes.

**Exit:** ordinary DACK UI remains a normal window; overlay can enter/exit without parking the root; one versus two projections produces one simulation trace; Boss neutralizes all windows.

### Phase 5 — Windows desktop signal broker, no new pixels

**Purpose:** make the desktop materially live through cheap geometry and events.

Actions:

- implement monitor/work-area/focus/session facts;
- add top-level HWND enumeration and extended frame bounds;
- add reviewed WinEvent subscriptions for show/hide/location/move-size/foreground;
- debounce noisy move/resize events and bound the queue;
- publish source/window identity without storing titles or content by default;
- expose gameplay-neutral window surfaces/occluders to the environment adapter;
- add first behaviors: remain inside selected window, retreat on move, optional edge perch.

**Exit:** cat reacts to window movement/focus with zero capture and zero OCR. Source loss and session lock fail safely.

### Phase 6 — WGC provider spike

**Purpose:** determine the smallest maintainable Windows capture adapter for explicit Snapshot/refresh.

Spike options:

1. CsWinRT + generated Win32 bindings in a separate platform namespace/project.
2. Small GDExtension/native host if Godot/.NET loading or device ownership proves fragile.

Measure:

- monitor and explicit HWND capture;
- border/cursor exclusion and permission behavior;
- SDR/HDR normalization metadata;
- capture latency and allocation at 1080p/4K;
- minimized/protected/source-closed/device-lost behavior;
- hybrid-GPU behavior;
- cancellation and shutdown;
- packaging complexity.

**Decision gate:** select an adapter only after a written spike result. `ScreenGetImage` remains fallback. No WGC/DXGI code enters `Main`.

### Phase 7 — productize monitor/window/region providers

**Purpose:** make explicit refresh flexible without making semantics continuous.

Actions:

- implement selected provider behind `ISourceProvider`;
- add explicit monitor/window/region source picker and capability display;
- normalize frames to the analysis contract once at admission;
- review candidate identity, bounds, cursor/color policy, and source availability;
- test exclude-from-capture without the two-frame hide; remove the hide only after the active backend/hardware matrix proves it;
- preserve manual approval before rebinding Snapshot semantics.

**Exit:** monitor and window refresh are asynchronous, cancelable, reviewed, and source-safe. Ordinary overlay presentation still captures nothing.

### Phase 8 — tile-backed clone implementation

**Purpose:** satisfy ADR-0013 before any continuous dirty-region experiment.

Actions:

- choose 256/512 tile size from measured fixtures;
- introduce copy-on-write native-pixel clone tiles;
- bound dirty uploads and collision/mutation updates to affected tiles;
- preserve exact 1:1 display and reset equivalence;
- measure CPU/GPU memory and upload cost at 1080p/4K/multi-page sizes.

**Exit:** mutations, collision, pixels, undo/variant state, and uploads agree on tile identity with no visible seams.

### Phase 9 — optional continuous dirty experiment

**Purpose:** research incremental visual/semantic updates without committing them to 1.0.

Prerequisites: Phases 0–8 green, explicit creator opt-in, and a measured use case that geometry/UIA/manual refresh cannot satisfy.

Actions:

- test WGC dirty reporting and/or DXGI dirty/move rectangles behind a separate provider;
- normalize changed tiles and publish complete frame revisions atomically;
- cancel OCR/analysis born against superseded sequences;
- drop frames rather than mix revisions;
- test Intel 24H2/25H2 and overlay-present feedback cases;
- measure privacy, power, thermals, memory, latency, and false-change rate.

**Exit:** experiment remains off by default unless it meets an explicit product gate. DACK 1.0 does not depend on this phase.

## 10. First implementation slice

Implementation begins with **Phase 0 and Phase 1 only**:

1. Add pure overlay lifecycle records and characterization tests.
2. Introduce `IOverlayWindowHost` and adapt the existing root host without changing hardware behavior.
3. Introduce `OverlaySessionCoordinator` around `PresentationSafetyService`.
4. Route existing global commands through the coordinator.
5. Move root-window and view side effects behind narrow projection ports.
6. Delete duplicate overlay phase fields only after parity tests and a manual cat session pass.

This slice deliberately does not create a dedicated window, add WinEvents, install packages, change renderer, or introduce WGC. It creates the seam those changes require.

## 11. Test and hardware matrix

### Automated characterization

- enter/passive/exit state transitions;
- partial startup failure restores passthrough and prior window state;
- interaction arms only while overlay active and expires deterministically;
- Boss cancels interaction and refresh and suspends presentation/audio projections;
- repeated teardown is safe;
- refresh rejection/failure leaves baseline, analysis, clone, and text map IDs unchanged;
- stale capture/analysis result cannot publish;
- overlay-only operation allocates no desktop frame and writes no Snapshot;
- one simulation drives one/two presentation windows;
- coordinate transforms round-trip across monitor/DPI/origin fixtures.

### Manual Windows matrix

- underlying Notepad/Word/browser receives click, drag, selection, scroll, typing, and context menus while passive;
- Alt+Tab, taskbar, Start, notification area, and ordinary window controls remain usable;
- Boss and return work while DACK is unfocusable;
- Interaction Mode visibly owns and reliably releases pointer input;
- one monitor and two monitors;
- mixed DPI and negative-origin secondary monitor;
- portrait/landscape where hardware permits;
- Intel integrated and available discrete GPU;
- lock/unlock, sleep/resume, display hot-plug, explorer restart;
- capture with overlay active, with and without temporary suspension;
- 1080p and 4K explicit refresh;
- source minimized, closed, protected, moved, or placed across monitors.

Every hardware result records Windows build, GPU/driver, monitor topology, DPI, renderer, capture provider, and whether the behavior is pass/fail/conditional.

## 12. Performance and privacy budgets

Initial budgets are measurement targets, not claims:

- passive overlay: no capture/OCR/analysis jobs and negligible idle allocation;
- pointer-to-actor reaction p95 below 50 ms;
- no simulation double-tick with multiple views;
- main-thread work for desktop signals bounded and coalesced;
- explicit capture and analysis off the gameplay thread;
- one accepted normalized frame plus bounded staging, not unbounded frame queues;
- capture queues drop/cancel work rather than grow;
- no raw window titles, document text, screenshots, or pointer trails logged by default;
- accepted Snapshot history remains local, explicit, and git-ignored.

Measured baselines belong in the audit ledger, not hard-coded into this plan.

## 13. Decision log required during implementation

Record bounded decisions when evidence is available:

1. Does Godot passive passthrough work across unrelated processes on the target matrix?
2. Can the dedicated Godot `Window` satisfy transparency, focus, capture exclusion, and teardown without native decoration?
3. Does capture exclusion permit deleting the two-frame hide for each active capture provider?
4. CsWinRT or GDExtension for WGC/WinEvents?
5. Is UI Automation admitted in the Windows adapter or a separate evidence provider?
6. Which HDR-to-analysis normalization is previewed and serialized?
7. 256 or 512 native-pixel clone tiles?
8. Is any continuous dirty mode valuable enough to justify its privacy/power/device complexity?

Each decision cites a fixture, trace, hardware record, or spike—not preference alone.

## 14. Explicit non-goals

- continuous OCR or VLM inference over the desktop;
- a captured desktop texture rendered beneath the overlay;
- input injection, application automation, Office add-ins, or process hooks;
- DXGI/WGC calls from gameplay or `Main`;
- renderer migration before a measured need;
- a plugin ecosystem for untrusted capture modules;
- app-specific semantic training during this extraction;
- rewriting working playsets or effects as part of window modularization;
- making TargetFinder, OmniParser, or another detector a required runtime dependency;
- completing Phase 9 for DACK 1.0.

## 15. Completion criteria

The live-desktop modularization plateau is complete when:

- `Main` composes live services and routes commands but owns no overlay state machine, native flag ordering, capture API, candidate lifecycle, or desktop coordinate math;
- root/Cockpit and Live Overlay are separate native windows over one session;
- passive overlay and Boss safety pass the Windows hardware matrix;
- window geometry and focus events make actors react without capture;
- explicit monitor/window/region refresh runs behind `ISourceProvider`, off the gameplay thread, with atomic review/apply/discard;
- no passive session captures, analyzes, persists, or logs desktop content;
- Snapshot semantics remain coherent and creator-approved;
- clone tiling satisfies ADR-0013 before any continuous experiment;
- Platformer, Brickbat, Pinball, Overhead, Reassembly, Desk Cat, save/load, OCR-off play, single monitor, and two-monitor editing retain their regression evidence;
- the Live Desktop subsystem audit changes from Conditional to Green with linked automated and hardware records.

At that point DACK has one modular engine with several presentation modes—not a screenshot program bolted to a desktop pet.
