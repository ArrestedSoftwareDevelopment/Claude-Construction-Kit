# ADR-0016: Live Overlay, Input, and Semantic Liveness Separation

- **Status:** Accepted
- **Date:** 2026-08-14
- **Decision owners:** DACK project
- **Related:** ADR-0010; ADR-0011; ADR-0012; ADR-0015; `DACK-Live-Desktop-Overlay-Pipeline.md`; `DACK-Live-Capture-and-Understanding-Plan.md`

## Context

The static Snapshot RAD proved document interpretation and clone-only gameplay,
but the Desk Cat demonstrated that a true desktop toy must see the current
pointer and render over the real application. Treating “Live Desktop” as one
feature would incorrectly couple a transparent visual overlay to continuous
screen capture, OCR, geometry rebuilding, and input interception. That would
increase cost, latency, privacy exposure, and failure modes before the simplest
toy interaction can work.

## Decision

DACK separates three independently selected policies:

1. **Presentation liveness:** a transparent DACK-owned overlay renders actors,
   lighting, effects, and HUD over the real desktop.
2. **Interaction liveness:** read-only pointer, hotkey, focus, monitor, and
   window signals become intent/evidence. DACK never injects input into another
   application.
3. **Semantic liveness:** Snapshot pixels, text, OCR, icons, regions, and
   collision remain frozen until an explicit refresh by default. Continuous
   incremental semantic updates are a later opt-in experiment.

Overlay-only mode requires no desktop capture. It begins with monitor/work-area
geometry and can later bind an explicitly captured, age-marked Snapshot map.
The overlay is click-through and no-focus while passive. Durable interaction is
initially reached through an explicit global Interaction Mode; actor-local
native hit testing is a later measured enhancement.

One `DackSession` and one simulation clock drive every overlay, Snapshot view,
and editor window. A true global Boss command must hide all surfaces, suspend
sound/simulation, restore passthrough, and park providers even while DACK lacks
focus.

## Consequences

### Positive

- The first Desk Cat can watch/chase the pointer without live OCR or capture.
- Focus/flashlight/Disco overlays become inexpensive presentation Cards.
- Passive desktop use has a small, measurable privacy and performance surface.
- Snapshot gameplay remains deterministic, destructible, and packageable.
- Semantic refresh retains explicit review and stable creator authority.

### Tradeoffs

- Overlay placement, native desktop coordinates, input routing, and Snapshot
  analysis are separate services that must be composed deliberately.
- Direct right-click on a passive toy may require platform-specific hit testing;
  the safe first implementation uses an explicit Interaction Mode.
- A visually live desktop can temporarily use an older semantic map. DACK must
  show map age/staleness rather than implying perfect alignment.

## Validation

1. An overlay-only session renders a toy without allocating or persisting a
   desktop capture buffer.
2. Underlying applications retain ordinary click, scroll, selection, typing,
   focus, Alt+Tab, and taskbar behavior while the overlay is passive.
3. Pointer reaction works from screen-coordinate intent without moving or
   clicking the real pointer.
4. Ten minutes of passive use performs no capture, OCR, or whole-image analysis.
5. Rejecting a semantic refresh leaves the active Snapshot map and toy session
   unchanged.
6. Boss works while another application has focus and cannot leave an invisible
   input-blocking window behind.
7. One versus two presentation windows advances the same simulation ticks and
   actor state.
