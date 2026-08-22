# Audit 11: Shared Simulation

**Date:** 2026-08-15  
**Verdict:** Conditional

Platformer input intent, locomotion, world query, enemy intent, damage/runtime,
spawn scheduling, and route planning have pure contracts with generated tests.
Players and enemies share environment rules rather than copying collision code.

The application does not yet have one fixed simulation clock. Platformer,
Brickbat, Overhead, and ambient motion advance from render-frame delta, while
Pinball alone bounds/substeps its delta. Several visible systems randomize from
wall-clock entropy, preventing replayable traces.

**Green condition:** introduce a bounded fixed-step clock and injected seeded
RNG streams, then compare identical input traces at multiple render rates.
Presentation interpolation may remain frame-rate based.
