# Audit 09: Asset Catalog and Sprite Compiler

**Date:** 2026-08-15  
**Verdict:** Conditional

The intake boundary correctly distinguishes admitted project assets, raw/local
sources, quarantined bundles, and non-exportable loose art. The asset audit
passes mixed cat grids, named strips, UI atlases, gutter grids, and direct ZIP
sources. Runtime profiles preserve frame grids, explicit clips, origins, and
source IDs, and the Blue Guard/snake-blob regressions have dedicated import
knowledge.

The remaining compiler debt is structural: several actor source switches and
default clip maps still live as explicit branches in `Main` and
`SpriteAnimationSet`, rather than loading one compiled actor manifest. A new
admitted actor therefore still requires code edits.

**Green condition:** compiled manifests must own frame rectangles, baseline,
native facing, clips/events, palette/shadow profile, and license/export policy;
mixed-sheet ambiguity must require creator acceptance before admission.
