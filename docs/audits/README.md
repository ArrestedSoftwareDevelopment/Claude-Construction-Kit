# DACK Subsystem Audit Ledger

This directory contains the evidence-backed records required by the
[major-subsystem audit plan](../DACK-Major-Subsystem-Audit-Plan.md).

**2026-08-15 completed sweep, amended from creator testing:** 7 Green, 11
Conditional, 2 Red. Conditional
items have bounded exit criteria and do not imply that the current RAD is
unusable. Red items block accessibility claims and public packaging, not local
development or testing.

| Order | Subsystem | Verdict | Record |
| ---: | --- | --- | --- |
| 1 | Session, commands, selection, Edit/Play | Conditional | [2026-08-15 record](01-session-commands-selection-edit-play.md) |
| 2 | UI shell and surface ownership | Green | [2026-08-15 record](02-ui-shell-and-surface-ownership.md) |
| 3 | Level document and persistence | Green | [2026-08-15 record](03-level-document-and-persistence.md) |
| 4 | Cards, actors, variants, spawners | Green | [2026-08-15 record](04-cards-actors-variants-spawners.md) |
| 5 | World objects, logic, geometry handles | Green | [2026-08-15 record](05-world-objects-logic-geometry.md) |
| 6 | Snapshot/source/refresh safety | Green | [2026-08-15 record](06-snapshot-source-refresh-safety.md) |
| 7 | Analysis, OCR, and Environment Map | Conditional | [2026-08-15 record](07-analysis-ocr-environment-map.md) |
| 8 | Clone mutation and rendering | Conditional | [2026-08-15 record](08-clone-mutation-rendering.md) |
| 9 | Asset catalog and sprite compiler | Conditional | [2026-08-15 record](09-asset-catalog-sprite-compiler.md) |
| 10 | Sprite Studio and live pixel pad | Green | [2026-08-15 record](10-sprite-studio-live-pad.md) |
| 11 | Shared simulation | Conditional | [2026-08-15 record](11-shared-simulation.md) |
| 12 | Platformer family | Green | [2026-08-15 record](12-platformer-family.md) |
| 13 | Brickbat family | Conditional | [2026-08-15 record](13-brickbat-family.md) |
| 14 | Pinball and Ball/Table | Conditional | [2026-08-15 record](14-pinball-ball-table.md) |
| 15 | Overhead, Ambient, future families | Conditional | [2026-08-15 record](15-overhead-ambient-future.md) |
| 16 | Effects, onomatopoeia, shadows, audio | Conditional | [2026-08-15 record](16-effects-audio.md) |
| 17 | Live Desktop and two-monitor presentation | Conditional | [2026-08-15 record](17-live-desktop-two-monitor.md) |
| 18 | Performance, memory, jobs | Conditional | [2026-08-15 record](18-performance-memory-jobs.md) |
| 19 | Accessibility and input profiles | Red | [2026-08-15 record](19-accessibility-input.md) |
| 20 | Licensing, packaging, privacy, recovery | Red | [2026-08-15 record](20-licensing-packaging-privacy-recovery.md) |

`Not yet audited` is not a failure verdict. It means feature work depending on
that subsystem remains gated until its record exists.
