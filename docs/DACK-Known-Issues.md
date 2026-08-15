# DACK Known Issues and Focused Fix List

This is the short operational bug list for reproducible RAD defects. Broader
design work remains in the architecture and toolkit plans; entries here should
describe observable behavior, the expected result, and the likely subsystem.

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
- **Expected:** Until explicit refresh/rebinding is implemented, expose the map
  identity, capture dimensions, origin, and alignment status clearly. Do not
  imply that enabling text-aware movement performs live OCR.
- **Area:** Live Overlay source binding and diagnostics.
- **Status:** Known limitation.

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
