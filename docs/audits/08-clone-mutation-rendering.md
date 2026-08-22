# Audit 08: Clone Mutation and Rendering

**Date:** 2026-08-15  
**Verdict:** Conditional

## Finding

Identity-based word/glyph mutation returns bounded dirty rectangles, deactivates
the same regions used by collision, restores locally estimated backgrounds, and
protects active words/visual objects during the tiny-debris sweep. Reset restores
the native working clone. The clearable Brickbat run and generated isolation
fixture demonstrate coherent gameplay behavior.

The remaining performance debt is at the presentation boundary: small mutations
calculate bounded dirty regions but currently call `ImageTexture.Update` on the
entire native-resolution image. Correctness is good; GPU upload granularity does
not yet honor the service contract.

## Conditions

- Introduce a tiled or bounded texture-upload adapter and record upload bytes/
  rectangles for word, laser, and blast mutations.
- Add golden dirty-region hashes for word, laser, explosion, and Pinball plow.
- Verify reset equivalence and tile-seam absence at 1:1 and mixed DPI.

## Exit decision

Conditional. Semantic Brickbat rules that do not increase mutation frequency may
proceed; effects that add repeated area damage or new upload loops remain gated.
