# Audit 12: Platformer Family

**Date:** 2026-08-15  
**Verdict:** Green

The current Office level demonstrates text terrain and gaps, line-spacing-aware
climbing, ladders, ramps/slides, conveyors, elevators, rolling barrels, start and
goal markers, ground/flying/shooting enemies, damage/death causes, projectiles,
score, Edit/Play continuity, and save/load. Invisible markers hide in Play.

Generated fixtures cover locomotion, support ratios, text-surface routing,
enemy intent, world queries, damage/invulnerability, goals, and spawn scheduling.
The shared environment query now serves player and ground enemies.

Green for focused Platformer iteration. Deterministic cross-frame replay remains
the shared Audit 11 condition rather than a Platformer-specific ownership flaw.

Creator observation to retain: the 8-bit Dungeon Runner currently resumes
gravity when climb input stops, so it slips/falls from a ladder. This is a useful
anti-camping rule, not merely a defect. Add an authored **Ladder Rest** policy:
`Grip` holds position without input; `Slip` resumes gravity. It may be a level
default with per-actor override, and enemies may intentionally use either rule.
