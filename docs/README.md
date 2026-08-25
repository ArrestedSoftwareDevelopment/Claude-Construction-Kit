# DACK Documentation Map

- **Review baseline:** 2026-08-14
- **Purpose:** separate product intent, binding decisions, data contracts, implementation order, current RAD behavior, and idea banks so every note does not become an equal-priority promise.

DACK is now large enough that “the docs” are a small system. Read them by authority and responsibility rather than chronology. A document may be accurate but non-normative; a toolkit inventory does not schedule itself merely by containing a compelling feature.

## Authority Order

When two documents disagree, use this order:

1. An accepted ADR controls the narrow decision it records. A later ADR must explicitly supersede an earlier one.
2. [`../Desktop-Arena-Design-Doc.md`](../Desktop-Arena-Design-Doc.md) controls enduring product intent, safety, historical positioning, top-level architecture, and release phases.
3. A focused document explicitly labeled **Normative contract** controls its own schema or interaction boundary—for example level coordinates, card resolution, or capture state.
4. [`DACK-Optimization-and-Refactoring-Plan.md`](DACK-Optimization-and-Refactoring-Plan.md) controls current engineering order, provisional budgets, and exit gates. It does not silently redefine the product or a serialized contract.
5. Active UI/tool documents elaborate their assigned responsibility. The ownership table below resolves overlaps.
6. Toolkit and genre notes are design inventories and stress tests, not delivery commitments.
7. [`../dack/README.md`](../dack/README.md) describes what a tester should be able to run in the current RAD build; it does not define the target architecture.

When implementation and target design differ, keep both statements but label them **Implemented RAD** and **Target contract**. Do not use an unqualified “currently” for either.

## Decision Ownership

| Concern | Authoritative owner | Supporting detail |
| --- | --- | --- |
| Product identity, safety, historical niche, phase gates | [Primary Design Document](../Desktop-Arena-Design-Doc.md) | Construction-kit inspiration note |
| Session/navigation invariants and draw-layer ownership | [ADR-0010](adr/ADR-0010-session-preserving-ui-navigation.md) | GUI Architecture and UI Redesign |
| Module dependencies, command ownership, threading, asynchronous publication | [ADR-0011](adr/ADR-0011-core-adapters-and-session-command-model.md) | Optimization/Refactoring Plan |
| Source/baseline/intake/analysis/level/clone/run/variant ownership | [ADR-0012](adr/ADR-0012-snapshot-analysis-clone-state-separation.md) | Level Format and Live Capture Plan |
| Native-pixel clone rendering, dirty updates, and large-page memory bounds | [ADR-0013](adr/ADR-0013-tile-backed-native-pixel-clone-rendering.md) | Live Capture and Optimization Plan |
| Current implementation order and performance budgets | [Optimization/Refactoring Plan](DACK-Optimization-and-Refactoring-Plan.md) | RAD README and benchmark fixtures |
| Shell anatomy, menus, workspaces, modals, cards/shelves, two-monitor UX | [UI Redesign](DACK-UI-Redesign-Proposal.md) | GUI Architecture |
| View-family and preset taxonomy | [Top-Level Menu Plan](DACK-Top-Level-Menu-Plan.md) | UI Redesign renders that taxonomy |
| Play/Build/Understand behavior, responsive rules, compositing, HUD | [GUI Architecture](DACK-GUI-Architecture.md) | ADR-0010 |
| Source/capture lifecycle and scene-understanding pipeline | [Live Capture and Understanding Plan](DACK-Live-Capture-and-Understanding-Plan.md) | ADR-0009 and fixture matrix |
| Level/Snapshot/package serialization and coordinates | [Level Snapshot Format](DACK-Level-Snapshot-Format.md) | Object Attribute Model |
| Card definition/instance/override/dependency resolution | [ADR-0014](adr/ADR-0014-card-definition-instance-and-dependency-contract.md) | Object Attribute Model and UI Redesign Inspector rules |
| Object units and family-specific attributes | [Object Attribute Model](DACK-Object-Attribute-Model.md) | Card contract and toolkit notes |
| Pinball physical/logical component vocabulary and art gate | [Pinball Component Catalog](DACK-Pinball-Component-Catalog.md) | Pinball/Overhead startup plan and Generative Art Wishlist |
| Overhead actors, vehicles, terrain, hazards, bosses, shelf taxonomy, and first logic slice | [Overhead Asset Library](DACK-Overhead-Asset-Library.md) | Space/Air/Tank concepts and Pinball/Overhead startup plan |
| Simulation clock, mode semantics, and physics authority | [ADR-0015](adr/ADR-0015-simulation-clock-and-physics-authority.md) | Optimization Plan and toolkit physics notes |
| Transparent overlay, live input signals, and semantic-refresh separation | [ADR-0016](adr/ADR-0016-live-overlay-and-semantic-liveness-separation.md) | Live Desktop Overlay and Live Capture plans |
| Live Desktop modularization order and implementation gates | [Live Desktop Modularization Plan](DACK-Live-Desktop-Modularization-Plan.md) | Research Report, ADR-0011, ADR-0016, and subsystem audit 17 |
| Asset rights and shipping eligibility | [`dack/assets/ASSET_PROVENANCE.md`](../dack/assets/ASSET_PROVENANCE.md) | Asset intake/audit documents |
| Consolidated creator acknowledgements | [`dack/assets/ASSET_CREDITS.md`](../dack/assets/ASSET_CREDITS.md) | Generated/reconciled from the same provenance records; includes required and courtesy credits |
| Runnable controls, known limitations, smoke test | [`dack/README.md`](../dack/README.md) | Current source tree |

## Status Language

Every substantial future documentation pass should use these labels consistently:

- **Implemented:** present in the current prototype and expected to run.
- **Proven:** demonstrated in the RAD, but not yet productized or generalized.
- **In progress:** actively being consolidated or completed.
- **Planned:** accepted direction with a place in the roadmap.
- **Exploratory:** a useful idea that has not earned a delivery commitment.
- **Deferred:** intentionally outside the current phase.
- **Normative:** binding for its stated boundary even when implementation is incomplete.
- **Historical / superseded:** retained as rationale or evidence but no longer directs new work.

“Current” should be paired with a date or milestone when it might become stale. “Next” should appear primarily in the optimization/refactoring plan rather than being repeated differently across several files.

## Core Documents

| Document | Role | Current emphasis |
| --- | --- | --- |
| [DACK-UI-Redesign-Proposal.md](DACK-UI-Redesign-Proposal.md) | Accepted unified shell specification; implementation in progress | File menu, stable task workspaces, family contributions, Cards/Shelves, modeless Inspector, session/window ownership |
| [`../Desktop-Arena-Design-Doc.md`](../Desktop-Arena-Design-Doc.md) | Primary product design | Safe clone, office-native construction kits, semantic text, live desktop, delivery phases |
| [`DACK-Major-Subsystem-Audit-Plan.md`](DACK-Major-Subsystem-Audit-Plan.md) | Refactor-to-feature audit gate | Ordered subsystem verdicts, evidence requirements, and selective feature-resumption rules |
| [`audits/README.md`](audits/README.md) | Subsystem audit ledger | Current verdicts and links to dated evidence records |
| [`DACK-Optimization-and-Refactoring-Plan.md`](DACK-Optimization-and-Refactoring-Plan.md) | Engineering control document | Stabilization, UI shoring, profiling, decomposition, performance gates |
| [`DACK-GUI-Architecture.md`](DACK-GUI-Architecture.md) | Product UI architecture | Play/Build/Understand, tabbed cockpit, shelf, inspector, responsive layout |
| [`DACK-Top-Level-Menu-Plan.md`](DACK-Top-Level-Menu-Plan.md) | Game taxonomy | View/control families, presets, and the Cards/tools they contribute to stable task workspaces |
| [`DACK-Sprite-Studio-Mini-App.md`](DACK-Sprite-Studio-Mini-App.md) | Character/asset authoring UX | Pick, slice, animate, bind, attack, effects, sounds, boxes |
| [`DACK-Ambient-Toys-and-Desk-Pets.md`](DACK-Ambient-Toys-and-Desk-Pets.md) | Ambient actor and desk-pet contract | Non-demanding activity, document reactions, laser-pointer chase, performance, safety, and restricted-asset fallback |
| [`DACK-Brickbat-Builder.md`](DACK-Brickbat-Builder.md) | Brickbat rules/builder contract | Three-ball state, targets, mutation, bonuses, laser, HUD |
| [`DACK-Pinball-Component-Catalog.md`](DACK-Pinball-Component-Catalog.md) | Normative Pinball vocabulary and art-production gate | Physical parts, sensors, actuators, ball devices, rules, document semantics, shelf taxonomy, and component tiers |
| [`DACK-Reassembly-and-Screen-Puzzle-Family.md`](DACK-Reassembly-and-Screen-Puzzle-Family.md) | Screen-as-piece puzzle family | Shared slice/slot model, Tile Swap, Sliding Numbers, and shape-placement effects |
| [`DACK-Asset-Audit-and-Sprite-Animator.md`](DACK-Asset-Audit-and-Sprite-Animator.md) | Asset intake and importer plan | Provenance, source-specific import profiles, curated defaults |
| [`DACK-Generative-Art-Wishlist.md`](DACK-Generative-Art-Wishlist.md) | Exploratory generative-art production inventory | DACK visual language, transparency-safe master workflows, model benchmark set, and prioritized asset families |
| [`DACK-Generated-Asset-Intake-Runbook.md`](DACK-Generated-Asset-Intake-Runbook.md) | Active generated-art handoff and admission procedure | Parallel OpenArt batches, source preservation, matte extraction, diagnostics, metadata, smoke tests, provenance, and packaging gates |
| [`DACK-Kenney-All-in-One-Intake.md`](DACK-Kenney-All-in-One-Intake.md) | Kenney bundle intake and priority map | Audio-first curation, non-isometric queue, Sound Card contract, CC0 packaging policy |
| [`DACK-Purchased-Asset-Intake-2026-08-11.md`](DACK-Purchased-Asset-Intake-2026-08-11.md) | Purchased-vault audit | PixelLevel generators, PixelMob animation schema, PixelItem grid fixture, alternate UI assets, and license boundaries |
| [`DACK-New-Asset-Intake-2026-08-11.md`](DACK-New-Asset-Intake-2026-08-11.md) | New-vault intake and disposition | Urizen/cat grid fixtures, direct-ZIP Tiny RPG intake, Godot cache filtering, legal/export boundaries, and prioritized curation |
| [`DACK-Importer-Animation-and-Grid-Foundations.md`](DACK-Importer-Animation-and-Grid-Foundations.md) | Implemented reusable foundations | Shared deterministic sprite cells, arbitrary clip sequences/events, seeded maze service, and generated regression audit |
| [`DACK-Document-Analysis-Fixture-Matrix.md`](DACK-Document-Analysis-Fixture-Matrix.md) | Screenshot/text/video analysis fixtures | Rectangle, icon, grid, background, OCR, mutation, and temporal test expectations |
| [`DACK-Live-Capture-and-Understanding-Plan.md`](DACK-Live-Capture-and-Understanding-Plan.md) | Live Desktop and scene-understanding plan | Capture contracts, coordinate spaces, incremental updates, geometry/text passes, and safety gates |
| [`DACK-Live-Desktop-Overlay-Pipeline.md`](DACK-Live-Desktop-Overlay-Pipeline.md) | True desktop-toy overlay plan | Transparent presentation, pointer/window signals, click-through input, semantic refresh separation, Boss safety, and LO-0 through LO-6 gates |
| [`DACK-Live-Desktop-Modularization-Plan.md`](DACK-Live-Desktop-Modularization-Plan.md) | Active Live Desktop implementation-control plan | Behavior-preserving extraction, dedicated overlay window, coordinate/signal/provider seams, Windows hardware gates, and phased delivery |
| [`DACK-Document-Geometry-and-Pagination-Plan.md`](DACK-Document-Geometry-and-Pagination-Plan.md) | Document-native transforms and page flow | Rotated/slanted text blocks, attached ladders and spawn routes, multi-page Word levels, scroll capture and reconciliation |
| [`DACK-Level-Snapshot-Format.md`](DACK-Level-Snapshot-Format.md) | Level/package contract | Immutable baselines and analyses, authored level data, mutation variants, recovery, safe packs |
| [`DACK-Object-Attribute-Model.md`](DACK-Object-Attribute-Model.md) | Shared object vocabulary | Cards, common attributes, actor/enemy/toolkit extensions |
| [`DACK-Actor-Control-and-Perception-Architecture.md`](DACK-Actor-Control-and-Perception-Architecture.md) | Actor simulation boundary | Intent/controllers, reusable Motors, Capabilities, Gameplay Map, FOV/perception, stealth and deterministic updates |
| [`DACK-Construction-Kit-Inspiration.md`](DACK-Construction-Kit-Inspiration.md) | Reference analysis and design guardrails | SEUCK/ACS lessons, document-native mechanics, definitions vs placed instances |
| [`DACK-Known-Issues.md`](DACK-Known-Issues.md) | Reproducible RAD defects | Observable behavior, expected results, subsystem, and status |

## Toolkit and Concept Notes

These documents are design inventories. They help identify shared mechanics and stress the core architecture, but their individual features do not outrank the staged roadmap.

| Document | Scope |
| --- | --- |
| [`DACK-Pinball-and-Overhead-Combat-Startup.md`](DACK-Pinball-and-Overhead-Combat-Startup.md) | Pinball behavior/physics and first overhead combat family; uses the normative Pinball Component Catalog |
| [`DACK-Space-Air-Tank-Artillery-Concepts.md`](DACK-Space-Air-Tank-Artillery-Concepts.md) | Space, air, tank, artillery, harvesting, gravity, and invasion ideas |

## Architecture Decision Records

| ADR | Decision |
| --- | --- |
| [`adr/ADR-0007-live-linked-sprite-pad.md`](adr/ADR-0007-live-linked-sprite-pad.md) | Keep a constrained, live-linked in-context pixel pad |
| [`adr/ADR-0008-captured-text-platforms.md`](adr/ADR-0008-captured-text-platforms.md) | Captured text is baseline platform terrain |
| [`adr/ADR-0009-shared-snapshot-environment-map.md`](adr/ADR-0009-shared-snapshot-environment-map.md) | Generalize captured-page analysis into one stable, indexed environmental model |
| [`adr/ADR-0010-session-preserving-ui-navigation.md`](adr/ADR-0010-session-preserving-ui-navigation.md) | Keep playset/source/mutations intact across Play/Build/Cockpit/Studio/Boss navigation |
| [`adr/ADR-0011-core-adapters-and-session-command-model.md`](adr/ADR-0011-core-adapters-and-session-command-model.md) | Keep domain state and analysis independent of Godot/Windows; mutate one session through commands and versioned transactions |
| [`adr/ADR-0012-snapshot-analysis-clone-state-separation.md`](adr/ADR-0012-snapshot-analysis-clone-state-separation.md) | Give source, baseline, intake recipe, analysis, level, clone, region/run state, variants, and packs distinct ownership |
| [`adr/ADR-0013-tile-backed-native-pixel-clone-rendering.md`](adr/ADR-0013-tile-backed-native-pixel-clone-rendering.md) | Bound mutation/upload/memory cost with a tile-backed 1:1 clone renderer |
| [`adr/ADR-0014-card-definition-instance-and-dependency-contract.md`](adr/ADR-0014-card-definition-instance-and-dependency-contract.md) | Separate immutable/project definitions from placed overrides and make nested Card resolution deterministic |
| [`adr/ADR-0015-simulation-clock-and-physics-authority.md`](adr/ADR-0015-simulation-clock-and-physics-authority.md) | Advance one world on one bounded fixed clock and use Godot-first physics with a measured Pinball rate |
| [`adr/ADR-0016-live-overlay-and-semantic-liveness-separation.md`](adr/ADR-0016-live-overlay-and-semantic-liveness-separation.md) | Keep transparent presentation continuously live while semantic understanding changes through explicit clone-safe refresh transactions |
| [`adr/ADR-0017-ui-surface-boundaries-and-state-ownership.md`](adr/ADR-0017-ui-surface-boundaries-and-state-ownership.md) | Separate Cockpit, Studio, sprite pad, quick strip, HUDs, Inspector, and safety surfaces with typed commands, authoritative state owners, and undo boundaries |

## Documentation Maintenance Rules

- Put enduring product intent in the primary design document.
- Put implementation order, performance findings, and refactoring gates in the optimization plan.
- Put detailed fields and UI behavior in the focused architecture documents.
- Put a feature’s live controls in the RAD README only after the feature is implemented.
- Record exact asset rights and shipping status in `dack/assets/ASSET_PROVENANCE.md`; design notes are not license evidence.
- Prefer one link to the authoritative section over copying the same roadmap into multiple files.
- Preserve useful experiments, but label them **Exploratory** when they are not part of the current release path.
- Update the “prototype baseline” tables after a meaningful milestone rather than appending an unbounded diary of every tweak.
- When a defect named in an ADR or plan is fixed, preserve it as historical rationale and mark the resolution date; do not continue describing it as present tense.
- New architecture claims must state ownership, thread/loop affinity, persistence boundary, invalidation/version rule, and failure behavior—not just a class name.
- Every mouse-only durable action needs a keyboard/menu route in the UI specification. Every new animated or flashing effect needs reduced-motion/strobe behavior.
