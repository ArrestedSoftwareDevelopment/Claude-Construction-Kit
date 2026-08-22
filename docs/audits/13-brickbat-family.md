# Audit 13: Brickbat Family

**Date:** 2026-08-15  
**Verdict:** Conditional

Brickbat is clearable and its target counter follows active imported regions.
It implements one-live-ball plus three-ball stock, three-ball multiball ceiling,
cooldown, paddle-relative deflection, side/bottom layouts, cached word labels,
movable whitespace-aware HUD, found-word poem, enemies, laser, native clone
mutation, debris cleanup, translucent loss apron, sound, and retained playfield
deformation when switching families.

The 2026-08-15 polish pass adds deterministic semantic power-ups. Imported words
are outlined/recolored without altering source pixels: COPY/CLONE/DUPLICATE
duplicates the ball; DELETE/EDIT/REDACT/LASER arms the beam; DEADLINE/DUE/
EXTENSION temporarily seals the loss edge; RETURN/CURVE/ARC grants curved
jai-alai-like returns; and MARGIN/WIDE/EXPAND widens the paddle. Unknown prose is
unchanged. The semantic resolver has generated fixtures and the full UI/build
regressions pass.

Imported/corrected labels are the default semantic authority. Speculative
near-ball/projectile OCR is off by default and can be explicitly enabled under
Understand → Word Sense for experimental live recognition.

Conditions: extract a deterministic Brickbat runtime/clock trace; add direct
tests for three-ball stock, semantic effect durations, gate bounce, curved
returns, clear-at-zero, and restart; replace full-image mutation uploads per
Audit 08. Gantt bar bricks remain gated by Audit 07.

Creator playtest additions: imported-document completion should default to
**Close Enough** at ten or fewer required words, because the remaining fragments
often function as organic decoys. Exact zero remains a builder option. Semantic
seeding should analyze the admitted vocabulary for more mappings and, when a
document has too few eligible labels, deterministically scatter a small number
of synthetic DACK power-up words as overlay targets. Synthetic words must be
visibly DACK-authored, excluded from OCR truth, and never baked into the source.
Effects should use a substantially higher-chroma palette against monochrome
documents. Destroying the Office application's menu/button strip was unusually
compelling evidence that accepted UI elements should participate beside words.

Planned semantic extension: some struck words should detach as bounded overlay
actors rather than resolving only as immediate power-ups. `ICE` and `FREEZE` are
the first hostile case: the cloned word falls toward the active paddle and, on
contact, visibly freezes movement for about 1.5 seconds without pausing the
balls. The timer refreshes only to a short cap, the effect is strongly
telegraphed, and the source/OCR record remains immutable. This is not yet an
implemented or regression-tested capability and does not change this audit's
Conditional verdict.
