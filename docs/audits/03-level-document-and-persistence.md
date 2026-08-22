# Audit 03: Level Document and Persistence

**Date:** 2026-08-15  
**Verdict:** Green

## Finding

`LevelDocument` is the live authored-state owner. Save serializes that owner;
load validates a versioned `dacklevel` manifest. Canonical sparse
`actorInstances` coexist temporarily with expanded legacy actors as a one-way
compatibility projection. Reads prefer the sparse representation, while older
files upgrade in memory without an implicit rewrite.

Atomic save now retains the previous valid file as `.bak`. If the primary is
missing or invalid, load can open that last-known-good backup and reports the
recovery in its status string; it does not silently overwrite the damaged file.

## Evidence

- Generated legacy/expanded and sparse actor round trips pass.
- World geometry, actor identity, animation source, overrides, Snapshot
  reference, and spawn bindings survive serialization.
- A generated file test performs two atomic saves, corrupts the primary, and
  successfully loads the prior valid backup.
- Invalid format/version data is rejected before scene projection.

## Exit decision

Green. Broader Snapshot/working-clone ownership is intentionally evaluated in
Audit 06, and crash-recovery UI presentation is revisited in Audit 20.
