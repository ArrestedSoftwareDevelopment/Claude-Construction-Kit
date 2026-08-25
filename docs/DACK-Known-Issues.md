# DACK Known Issues and Focused Fix List

This is the short operational bug list for reproducible RAD defects. Broader
design work remains in the architecture and toolkit plans; entries here should
describe observable behavior, the expected result, and the likely subsystem.

## Interface / Pointer Safety

### POINTER-001 — Pointer can remain hidden after leaving keyboard Play

- **Observed:** The Windows pointer was lost twice across Play/Edit-oriented
  operations and did not return with the visible interface.
- **Cause:** Pointer authority considered the Play/Edit flag but not the actual
  interactive surface. Esc could expose the Cockpit during Play and Return to
  Desktop could expose the parked/launch surface while still inheriting Play's
  hidden pointer. Snapshot Workshop also wrote mouse mode outside that policy.
- **Expected:** Only focused, unobstructed, keyboard-driven gameplay may hide
  the pointer. Build, Cockpit, Inspector, Sprite Studio, Snapshot Workshop,
  dialogs, launch/parked state, Boss safety, pointer-driven playsets, Live
  Overlay interaction, focus loss, and shutdown force it visible.
- **Fix:** Added one fail-visible `PointerVisibilityPolicy`, removed Workshop's
  independent assignments, reconciled the desired mode each frame, and added
  focus-loss/shutdown emergency restoration plus deterministic policy fixtures.
- **Area:** Global presentation/input ownership.
- **Status:** Fixed in working tree; awaiting manual Play → Esc/Cockpit → Edit →
  Play and Return to Desktop verification.

## Ambient / Desk Cat

### CAT-001 — Chase locomotion does not visibly use the Run sequence

- **Observed:** The Desk Cat moves toward the pointer or autonomous laser, but
  does not visibly play its imported Run cycle.
- **Expected:** Grounded chase motion uses the eight-frame Run sequence. Idle,
  jump/fall, and pounce states should take authority only during their actual
  state intervals.
- **Evidence:** The Mattz Cat manifest contains eight Run frames and the live
  overlay requests `ActorMotionState.Run`; investigate animation-state
  authority after locomotion updates rather than re-importing the strip.
- **Area:** `DesktopOverlaySurface` to `ActorView` animation-state handoff.
- **Status:** Open.

### CAT-002 — Text-aware chase can route across empty desktop space

- **Observed:** With Godot as the live backdrop, the cat can run across empty
  regions instead of remaining on detected text/UI surfaces.
- **Expected:** Add an explicit navigation policy with at least
  **Desktop Floor Allowed** (current permissive behavior) and
  **Text Surfaces Only** (do not cross an unsupported gap unless a valid
  jump/climb route exists).
- **Current behavior:** **Use frozen text surfaces** enables semantic support,
  landing, climbing, and route planning, but it is not a strict confinement
  switch. When planning has no route, pursuit falls back to the target and the
  desktop floor remains valid support.
- **Diagnostic distinction:** A stale or differently positioned Snapshot is a
  map-alignment problem. Crossing a correctly mapped empty region is a route
  policy problem. The interaction banner's map status should make these cases
  distinguishable.
- **Area:** `TextSurfaceRoutePlanner`, `DesktopOverlaySurface`, and the Desk Cat
  behavior card/context menu.
- **Status:** Open.

### CAT-003 — Live semantic map is frozen, not continuously synchronized

- **Observed limitation:** Moving, resizing, or changing the live Godot window
  after the semantic map is bound can make surfaces disagree with the backdrop.
- **Expected:** Explicit **Refresh** is the supported synchronization boundary:
  it recaptures and reanalyzes the desktop, then rebinds the cat to the new
  frozen semantic map. Continue to expose map identity, capture dimensions,
  origin, and alignment status clearly. Do not imply that enabling text-aware
  movement performs continuous live OCR.
- **Manual result:** Refresh has successfully reanalyzed a changed desktop and
  adapted the cat to the replacement map. Continuous synchronization remains
  deliberately out of scope for this mode.
- **Area:** Live Overlay source binding and diagnostics.
- **Status:** Known limitation.

### CAT-004 — Text-aware routes cannot intentionally descend

- **Observed:** The Desk Cat can reach a high text or UI surface but cannot
  plan a route back down, leaving it stranded above lower pointer targets.
- **Expected:** Route planning recognizes safe downward transitions: short
  drops, walk-off edges, descending surface links, and—when an actor supports
  it—climb-down actions. Fall tolerance and deliberate drop behavior should be
  actor-policy settings rather than an accidental consequence of pursuit.
- **Design guardrail:** A descent must target a known landing surface or an
  explicitly permitted desktop floor. Do not solve this by making all empty
  space universally walkable.
- **Area:** `TextSurfaceRoutePlanner`, Desk Cat locomotion state machine, and
  actor navigation capabilities.
- **Status:** Open.

### CAT-005 — Elevated pointer causes repetitive no-progress jumping

- **Observed:** When the pointer remains above the cat, the cat repeatedly
  jumps even when successive jumps do not improve its route or elevation.
- **Expected:** Jump pursuit uses landing-aware hysteresis, a short cooldown,
  and a progress test. After a failed or unreachable attempt, the cat should
  pause, replan, choose another route, or resume an ambient behavior instead of
  immediately repeating the same jump.
- **Design note:** Preserve occasional eager leaps—the behavior is charming—
  while preventing a held-high cursor from becoming a permanent jump command.
- **Area:** Desk Cat pursuit policy, locomotion state machine, and
  `TextSurfaceRoutePlanner` feedback.
- **Status:** Open.

## Platformer / Spawning

### SPAWN-001 — Rolling barrels cannot be bound to Spawn Points

- **Observed:** Enemy Cards can be bound to an Enemy Spawn Point, but rolling
  barrels are not offered as a bindable source.
- **Expected:** A rolling-barrel object/Card can be assigned to a Spawn Point
  and uses the same small-number controls for interval, burst size, and maximum
  active copies. Spawned barrels retain their gravity, rolling, and text/ramp
  interaction rules.
- **Design note:** Generalize the binding target from enemy-only to a typed
  spawnable Card contract; do not disguise barrels as enemies or duplicate the
  scheduler.
- **Area:** Spawn Point Inspector, Card binding, persistence, spawn scheduler,
  and rolling-barrel runtime pool.
- **Status:** Open.
