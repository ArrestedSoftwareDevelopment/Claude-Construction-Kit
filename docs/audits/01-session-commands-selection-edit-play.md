# Audit 01: Session, Commands, Selection, and Edit/Play

**Date:** 2026-08-15  
**Verdict:** Conditional (amended after creator playtest)  
**Scope:** Authored command history, stable selection identity, continuous edit
transactions, runtime separation, and keyboard authority.

## Owners and boundaries

- `DackSession` owns level, workspace, selection, play-session, runtime, and
  command-history services.
- `LevelDocument` owns the live authored level state.
- `PlaySessionService` owns Edit/Play phase; editor visibility is a separate
  presentation choice.
- Commands contain stable actor/world IDs and immutable values, never Godot node
  references.
- `AuthoringGestureCoordinator<T>` turns continuous previews into one completed
  command. Scene lookup and visual preview remain adapter responsibilities.
- Runtime-spawned actors and moment-to-moment Platformer state do not enter
  authored history or level persistence.

## Evidence run

- .NET build: passed with 0 warnings and 0 errors.
- Foundation fixture audit: passed. It covers command-history semantics,
  selection/session state, actor and world-object projections, sparse level
  persistence, runtime separation, and presentation safety.
- Godot UI smoke audit: passed. It exercises actor dragging; actor Inspector
  editing; world-object Inspector editing; actor/world creation, duplication,
  deletion, and bounded variants; spawn binding preservation; Undo/Redo; and
  independent `P`, `E`, and `Esc` authority.
- New coordinator fixture proves duplicate starts are rejected, one completed
  gesture creates one history entry, Undo/Redo restores the immutable endpoints,
  and a no-op gesture creates no entry.

## Duplicate ownership removed during audit

- Actor placement, actor Inspector gestures, and world-object manipulation no
  longer maintain three separate before/after/active transaction mechanisms.
- Saved world-object conversion no longer lives as behavior on persistence DTOs;
  `WorldObjectLevelAdapter` is the sole projection boundary.

## Residual observations

- The root controller still supplies scene-specific lookup and refresh callbacks.
  These are adapters, not competing command/session owners, and may migrate as
  individual UI surfaces are extracted in Audit 02.
- Cancel-to-baseline behavior should be exercised from every future modal that
  adds a live preview. The coordinator exposes cancellation, but current audited
  sliders commit on release and discrete edits commit immediately.

## Exit decision

Command, selection, and authored-history ownership remain proven. The overall
audit is Conditional because entering Play currently calls the same scene path
that snaps the player to Start and clears transient shots, enemy motion/patrol,
health, defeated-enemy, and spawn-lifecycle collections. Creator testing reports
this as an unwanted level/run reset.

Green requires three explicit commands: **Play/Resume** changes authority and UI
without resetting the run; **Edit** freezes and exposes authoring without
reconstructing gameplay; **Relaunch** deliberately restores the configured start
and run state. Regression coverage must prove that `P`, `E`, Esc, Cockpit
visibility, and second-monitor UI do not change score, balls, actor positions,
mutations, enemy state, or active power-ups unless Relaunch/Reset is invoked.
