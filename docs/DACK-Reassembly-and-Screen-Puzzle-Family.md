# DACK Reassembly and Screen-Puzzle Family

**Status:** First playable family slice implemented, August 2026.

## Product Identity

Reassembly turns the user's captured screen itself into the game piece. It is a low-friction family beside Brickbat, Platformer, Pinball, and Overhead—not a collection of unrelated puzzle scenes. The implemented presets are **Tile Swap**, **Sliding Numbers**, and **Jigsaw**. Rotation, folding, tangram, mosaic, and region-authored variants can reuse the same model later.

The source is always DACK's working clone. Originals are never edited. The puzzle preserves native pixel resolution and uses source rectangles into one texture rather than generating and rescaling a separate texture for every piece. If another playset has already scarred the clone, Reassembly sees those scars.

## Shared Slice / Slot Contract

A recipe contains:

- preset identity;
- rows and columns;
- deterministic shuffle seed;
- ordered source pieces;
- ordered destination slots;
- an optional vacancy;
- later: piece shapes, rotation, flip, lock state, and authored region IDs.

Rules mutate only the mapping from slots to pieces. Rendering owns geometry. Effects listen for placement events. This keeps puzzle rules testable without Godot and lets the same slot contract apply to image fragments, paragraph regions, icons, cards, and arbitrary creator-drawn shapes.

Tile Swap selects one piece and then another and exchanges them. Sliding Numbers maintains one vacancy and shuffles by legal moves, so every generated layout remains solvable. Grid divisions use integer boundary interpolation; the union of all pieces exactly covers the selected source boundary without cumulative rounding seams.

Jigsaw gives each source piece deterministic complementary tabs and sockets. Pieces drag directly rather than using Tile Swap's two-click interaction. A correct drop snaps and locks; an incorrect drop returns or exchanges only with another unlocked position. Quiet home silhouettes provide registration without replacing the captured image with a second guide image. The piece polygon also supplies texture coordinates outside the rectangular source cell for protruding tabs, allowing the restored puzzle to reconstruct continuous native pixels.

## Shape-Placement Effects Contract

Correct placement publishes a shape and an event, not an instruction to a hard-coded particle routine. The first reusable effects are:

- **Glow:** expanding outlines derived from the slot perimeter;
- **Glitter:** colored points moving around and away from the perimeter;
- **Explosion:** a shape-centered arcade burst;
- **Laser Trace:** a bright head tracing the shape boundary.

A normal correct placement combines Glow with one randomized accent. Completion chains all four and a large completion banner. The palette is deliberately saturated so effects read against black-and-white office documents. This service is intended for later use by card sockets, target regions, inventory slots, word transformations, and construction-kit placement—not only puzzles.

## Current Interaction

Choose **Reassembly / Screen Puzzles** in the family selector. Its Overview contribution offers Tile Swap, Sliding Numbers, Jigsaw, 3x3, 4x3, 4x4, and Shuffle Again. Enter Play with **P**; this family deliberately keeps the pointer visible. **R** reshuffles the current recipe. Edit mode and simulation freeze disable puzzle input.

The current slice draws a compact status strip over the puzzle. It does not yet serialize the active recipe/layout into the level format, support undo for moves, or allow arbitrary piece boundaries. Those are explicit next contracts rather than hidden state.

## Expansion Order

1. Persist recipe, seed, and optional in-progress layout with the level.
2. Add rotation and flip as orthogonal piece transforms.
3. Let creator-authored regions become irregular pieces while rectangular auto-slicing remains one-click.
4. Add semantic goals: reconstruct a particular paragraph, logo, keyword, or UI region.
5. Add co-operative/time/limited-move rules as cards, without forking the board model.

Live Desktop remains a separate safety boundary. A real-time view may supply pointer/window signals, but a puzzle round operates on an explicitly captured clone so moving applications cannot invalidate piece identity midway through play.
