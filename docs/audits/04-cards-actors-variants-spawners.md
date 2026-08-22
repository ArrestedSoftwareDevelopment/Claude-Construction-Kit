# Audit 04: Cards, Actors, Variants, and Spawners

**Date:** 2026-08-15  
**Verdict:** Green

## Finding

Authored actors use stable identities, an immutable source/Card reference, and
sparse instance overrides. `ActorLevelAdapter` is the sole Godot projection
boundary. Create, duplicate, delete, rename, placement, Inspector properties,
projectile/effect bindings, and spawn-marker relationships are command-backed.
Runtime spawn copies are pooled transients and never enter authored persistence.

Derived variants are bounded to the base plus five authored alternatives for a
source. The requested ability to promote a preferred variant to a source default
remains feature inventory; it is not currently represented as an accidental
mutation of the base asset.

## Evidence

- Adapter fixtures cover expanded and sparse source projection.
- UI smoke verifies placement and Inspector Undo/Redo, duplicate/delete identity,
  the variant ceiling, spawn binding, and dependent binding restoration.
- Foundation fixtures verify deterministic spawn scheduling and omission of
  runtime copies from the level document.

## Exit decision

Green. Character-default promotion may now be designed as an explicit catalog
operation rather than a repair to actor ownership.
