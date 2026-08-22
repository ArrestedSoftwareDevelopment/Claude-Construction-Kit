# DACK Major-Subsystem Audit Plan

**Status:** Required gate between the current architecture refactor and renewed
feature implementation  
**Scope:** Current RAD behavior, product architecture, creator workflow,
performance, persistence, safety, and test evidence  
**Rule:** Advanced refactoring may continue when an audit exposes duplicate
ownership, unsafe coupling, or a clean extraction opportunity. New gameplay
features remain inventory until the relevant subsystem audit is green.

## Purpose

DACK's rapid prototype proved the product idea. The next review is not a hunt
for reasons to rewrite working code. It establishes which behavior is trusted,
which owner is authoritative, which adapters are temporary, and what evidence
must exist before feature work resumes.

Every subsystem receives four independent verdicts:

1. **Behavior:** the creator/player loop works and its edge cases are named.
2. **Ownership:** one service/document/runtime owns each durable or transient
   state; views and Godot nodes project it rather than competing with it.
3. **Evidence:** generated fixtures, UI smoke, golden images, manual scripts, or
   measurements detect regressions.
4. **Readiness:** persistence, performance, accessibility, safety, and failure
   recovery are proportionate to the subsystem's risk.

Verdicts are `Green`, `Conditional`, or `Red`. A subsystem cannot be Green from
visual success alone. A Conditional result names the bounded follow-up and may
permit unrelated work. A Red result blocks features that depend on it.

## Audit Order

| Order | Subsystem | Primary questions | Minimum evidence / exit gate |
| ---: | --- | --- | --- |
| 1 | Session, commands, selection, Edit/Play | Are durable edits command-backed? Are runtime changes separate? Can every surface resolve stable IDs after Undo/Redo? | Generated history fixtures plus UI drag/property/create/delete/binding smoke; no Node references as command identity |
| 2 | UI shell and surface ownership | Do Cockpit, Inspector, Sprite Studio, HUDs, Boss cover, launch surface, and diagnostics have one owner and explicit event contracts? | Resize/DPI/tab/modal/keyboard manual matrix; no offscreen essential control; P/E/Esc/Boss recovery smoke |
| 3 | Level document and persistence | Does the live document own authored state? Do legacy levels migrate without implicit rewrite? Are saves atomic and source-safe? | Sparse/legacy semantic round trips, unknown/missing dependency cases, save/load manual level, last-good-file recovery |
| 4 | Cards, actors, variants, spawners | Are source definitions immutable, instance patches sparse, identities stable, and variant/runtime-copy limits enforced? | Actor adapter and command fixtures; rename/AI/projectile/spawn binding save/load; base-plus-five variant guard |
| 5 | World objects, logic, geometry handles | Do placement, endpoints, range, transforms, hidden markers, and dependencies use one immutable model and command path? | Object create/duplicate/delete/clear/drag/property/binding Undo; save/load geometry hash; play hides editor-only objects |
| 6 | Snapshot/source/refresh safety | Are SourceFrame, immutable Snapshot, Intake Recipe, candidate refresh, and Working Clone distinct? Does idle play avoid recapture? | Hash/identity tests, explicit Apply/Discard refresh script, source-close/loss recovery, zero write-back to originals |
| 7 | Analysis, OCR, and Environment Map | Do OCR, collision, erasure, semantics, icons, bars, and whitespace resolve one stable geometry revision? | Fixture matrix precision/recall and mask agreement; OCR-off play; no blank targets; Gantt bars remain planned until this gate |
| 8 | Clone mutation and rendering | Are mutations bounded, reversible, collision-immediate, and visually faithful at native resolution? | Word/laser/blast/pinball dirty-region hashes, reset equivalence, texture-upload counters, no seams/fringe outside tolerance |
| 9 | Asset catalog and sprite compiler | Can an admitted actor load from compiled data without runtime sheet discovery? Are origins/baselines/shadows/palettes consistent? | Mixed-sheet ambiguity fixture, contact sheets, animation/action round trip, Knight jump and Dragon shadow smoke |
| 10 | Sprite Studio and live pixel pad | Are draft/apply/cancel, clip editing, numbering, unavailable actions, naming, and shared-versus-forked authority unambiguous? | Focused sequence/frame tests, pixel transaction Undo, close ownership, selected-sprite preview and save/reload script |
| 11 | Shared simulation | Is input separate from intent/motion? Do fixed-clock physics, perception, damage, projectiles, spawns, goals, and RNG remain deterministic? | Fixed-seed traces at multiple render rates; bounded catch-up; player/enemy shared locomotion/world-query fixtures |
| 12 | Platformer family | Do text terrain, gaps, ladders, ramps, slides, conveyors, elevators, barrels, enemies, goal, floor, and projectiles form one complete loop? | Office level manual script plus generated locomotion/world-query tests; load/save and Edit/Play continuity |
| 13 | Brickbat family | Are word targets, reserve balls, deflection, power-ups, HUD/poem, clearing, OCR cache, mutation, actors, and completion coherent? | Clearable-board golden run, three-ball state trace, target counter agreement, effects visibility, save/switch-playset/reset script |
| 14 | Pinball and Ball/Table | Are table boundary, plunger, flippers, drain, ball physics, text plow, targets, and HUD owned by a module rather than incidental branches? | Deterministic launch/drain/flipper scene, collision-rate measurement, play/edit recovery; feature expansion waits for Green |
| 15 | Overhead, Ambient, and future families | Do current actors animate and move under shared systems without family-specific ownership leaks? | Overhead movement smoke, Desk Cat live-overlay behavior script, family switch without duplicate simulation |
| 16 | Effects, onomatopoeia, shadows, audio | Are invocation/profile data separate from rendering/playback? Do spectacle budgets preserve balls/projectiles and safety settings? | Deterministic effect seed, reduced-motion/no-flash pass, audio missing-file fallback, maximum-effects frame trace |
| 17 | Live Desktop and two-monitor presentation | Is there one simulation and explicit presentation/input/semantic liveness? Are transforms and Boss teardown safe? | Single/two-monitor, mixed DPI, negative coordinates, hot-unplug, Alt-Tab, pointer passthrough, overlay teardown matrix |
| 18 | Performance, memory, jobs | Are hot queries indexed/allocation-free, background jobs bounded/cancelable, and idle office cost low? | Published 1080p/4K benchmark snapshots with p95/p99, memory owners, queue/cancellation, dirty uploads, and idle CPU |
| 19 | Accessibility and input profiles | Can durable actions be reached without pointer precision? Are bindings remappable and effects safely represented? | Keyboard-only, Shift+F10, focus order, scaling/high contrast, Reduced Motion/No Flash, remap persistence checks |
| 20 | Licensing, packaging, privacy, recovery | Are provenance and export permissions enforced? Are hub artifacts cloned, previewed, and scrubbed? | Package manifest audit, forbidden raw-asset export tests, mandatory metadata scrub, crash recovery, safe archive extraction |

## Audit Deliverables

Each audit produces a short record under `docs/audits/` containing:

- date, commit/worktree identity, machine/display configuration where relevant;
- current owner and adapters;
- proven workflows and exact reproduction steps;
- automated/manual evidence and measured numbers;
- duplicate state/code discovered;
- defects classified as blocking, bounded follow-up, or feature inventory;
- verdict and the condition for changing it.

The audit should patch an obvious safe defect or duplicate boundary when doing so
clarifies the evidence. It should not grow a new feature merely because the
review suggests one.

## Feature-Work Resumption Gate

Feature implementation may resume selectively when:

1. subsystems 1–5 are Green;
2. the feature's source/analysis/mutation dependencies among 6–8 are Green or
   explicitly not involved;
3. the relevant family audit is Green;
4. persistence and Undo expectations are named before implementation;
5. the change has an automated fixture or a repeatable manual acceptance script;
6. performance, accessibility, source safety, and licensing risks have owners.

This permits polished Brickbat power-ups once Brickbat and its shared effects,
mutation, persistence, and UI dependencies pass, without requiring unrelated
future families to be complete. The planned Gantt-bar recipe remains blocked on
the Analysis/Environment Map audit as well as Brickbat.

## Immediate Sequence

1. Finish world-object projection and shared Inspector command extraction.
2. Complete the current refactor regression pass and remove verified-dead UI
   scaffolding.
3. Run audits 1–5 and patch bounded architectural defects they expose.
4. Continue through source, analysis, mutation, assets, and simulation in
   dependency order.
5. Audit each playable family, then resume feature work only inside Green seams.

