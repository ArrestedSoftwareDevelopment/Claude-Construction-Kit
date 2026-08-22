# Audit 14: Pinball and Ball/Table

**Date:** 2026-08-15  
**Verdict:** Conditional

Pinball owns a bounded 120 Hz substep, ball state, table boundary, plunger,
flippers, drain, bumpers/targets, text-plow mutation, sounds, and an independent
HUD. The playable RAD launch/flipper/text-plow loop exists and the common shell
can enter and leave it safely.

It lacks a deterministic table fixture and physics trace. Ball state remains
inside the scene node, and there is no automated evidence for launch energy,
flipper impulse, high-speed collision, drain/reserve order, or default-table
containment. Table art and imported pack pieces are not yet a compiled playset.

**Green condition:** extract/test the ball-table runtime with fixed launch,
flipper, bumper, drain, and text-plow traces; add the safe default lower table
boundary before expanding construction parts.
