# Audit 02: UI Shell and Surface Ownership

**Date:** 2026-08-15  
**Verdict:** Green

## Finding

The Cockpit shell, floating Inspector, Sprite Studio, Boss cover, playset HUDs,
and combat-effects overlay are separate scenes with explicit mounting points.
`EditorShellController` owns shell visibility and workspace selection;
`PlaySessionService` separately owns Edit/Play. HUDs implement one telemetry
contract and do not own gameplay state. The draw-only effects layer cannot
intercept input.

The root `Main` composition file remains large (10,688 lines), but it is no
longer the sole visual surface or durable-state owner. Its remaining page
builders and scene adapters are technical-debt inventory for incremental
extraction, not parallel navigation authorities. Legacy family pages are
unmounted and may not regain authority.

## Evidence

- UI smoke mounts every owned surface and verifies stable workspace tabs.
- Actor drag no longer hides the shell.
- `P`, `E`, and `Esc` independently establish Play, Edit, and shell visibility.
- Boss cover remains a separately mounted safety surface.
- Actor selection tooltips and pointer interception are Build-only; the
  `Select Scout 8` play-mode leak is now a fixture regression.
- Inspector contextual controls, Card binding, HUD projections, and Sprite
  Studio draft controls are located by stable scene identity in the smoke run.

## Exit decision

Green for continued modular work. Window-size, high-DPI, keyboard-focus, and
mixed-monitor presentation checks remain assigned to Audits 17 and 19 rather
than being falsely duplicated here.
