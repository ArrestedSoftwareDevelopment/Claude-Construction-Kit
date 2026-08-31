# DACK Division Wall

> **Seat:** Tessera (`DACK`) · **Brain:** [`TESSERA.md`](TESSERA.md)
>
> DACK turns a safe clone of an ordinary Windows screen, document, or desktop
> into a construction-kit playfield. The source remains the hero. The tools get
> out of its way.

## Start every session here

1. Read [`TESSERA.md`](TESSERA.md), especially the resurrection checklist.
2. Inspect `git status` and the last five commits. Preserve every unfamiliar
   change; this is a long-running, human-tested workspace.
3. Read [`dack/README.md`](dack/README.md) for the executable state and controls.
4. Read [`docs/README.md`](docs/README.md) to route product questions to the
   authoritative design note instead of inventing a second plan.
5. If working from the Perfection Labs spine, also read its root `AGENTS.md`,
   `perfection-labs/office/ORIENTATION.md`, and current workboard.

## Truth paths

| Surface | Authority |
|---|---|
| Product intent and history | [`Desktop-Arena-Design-Doc.md`](Desktop-Arena-Design-Doc.md) |
| Current run/test handoff | [`dack/README.md`](dack/README.md) |
| Documentation routing | [`docs/README.md`](docs/README.md) |
| Active engineering order | [`docs/DACK-Optimization-and-Refactoring-Plan.md`](docs/DACK-Optimization-and-Refactoring-Plan.md) |
| GUI ownership and contracts | [`docs/DACK-GUI-Architecture.md`](docs/DACK-GUI-Architecture.md) |
| Live capture architecture | [`docs/DACK-Live-Capture-and-Understanding-Plan.md`](docs/DACK-Live-Capture-and-Understanding-Plan.md) |
| Level/snapshot format | [`docs/DACK-Level-Snapshot-Format.md`](docs/DACK-Level-Snapshot-Format.md) |
| Known defects | [`docs/DACK-Known-Issues.md`](docs/DACK-Known-Issues.md) |
| Asset rights | [`dack/assets/ASSET_PROVENANCE.md`](dack/assets/ASSET_PROVENANCE.md) |

When documents disagree, preserve the conflict and reconcile it explicitly.
Do not silently make the newest-looking prose authoritative.

## Product invariants

- **Never edit the user's original.** Capture or import creates a DACK-owned
  clone and immutable Snapshot baseline.
- **One session, one simulation.** Multiple monitors and windows are bound
  views and tools, never duplicate game states.
- **Native pixels first.** Scaling may be a derived view; source geometry and
  collision remain registered to native Snapshot coordinates.
- **Explicit refresh.** Ordinary play does not repeatedly rediscover a source
  already mapped. Recapture is a user-requested transaction with review,
  rebind, and rollback.
- **Document-first aesthetics.** Game mechanics should reveal, transform, or
  converse with text and desktop geometry—not bury them beneath a generic game.
- **Keyboard and mouse first.** DACK targets the casual office-PC user.
  Controller support is optional, never the design center.
- **The Boss Key is a safety contract.** Pointer, focus, click-through state,
  overlays, menus, and audio must always have a deterministic recovery path.
- **Cards hold authored data; systems supply behavior.** Artwork suggests a
  role but never hard-wires it.
- **Asset rights are runtime rules.** Local/reference/project-use assets must
  not leak into public builds, hubs, or editable asset packs.

## Architecture boundaries

Input becomes intent; intent is routed; motors and mechanics execute it. The
same control contracts should drive players, enemies, toys, recordings, and
AI. UI surfaces own presentation and publish commands; the session owns active
playset, selection, simulation, source, and undoable state. OCR, capture,
analysis, and texture work never block the gameplay/input frame.

Keep the established subsystem seams moving forward:

- capture/source ownership;
- Snapshot and working-clone mutation;
- environment/text/region analysis;
- session and mode commands;
- actors, routes, motors, and perception;
- playsets and reusable mechanics;
- cards, shelves, inspectors, and Sprite Studio;
- persistence and export admission.

## Build and verification

From the repository root:

```powershell
dotnet build .\dack\DACK.csproj
.\tools\run-godot-headless.cmd -Scene res://FoundationAudit.tscn
```

Use the wrapper for headless Godot. It redirects logs away from an unreliable
AppData path and works around a known Godot 4.7.1 native-crash condition.
Add a focused audit scene when a subsystem needs a repeatable headless bar;
do not turn the full interactive editor into the only test.

## Hazards and fences

- `raw base assets/`, `dack/assets/quarantine/`, snapshots, `.godot/`, build
  products, and local engine binaries are not source-enumeration targets.
- Use `rg` and `git ls-files`; do not recursively dump asset vaults or generated
  imports into a context window.
- Never infer permission from a filename, folder, purchase, or public URL.
- Headless Godot crashes are evidence to retain and isolate, not a reason to
  repeatedly launch the same failing command.
- The live `F:\FreeModels\GameHaus\Claude Construction Kit` checkout is shared
  and may contain another seat's uncommitted work. Prefer a clean branch/clone
  for independent changes and never stage unknown files.

## Commit identity

FreeModels authorship lives in the cast line. DACK commits from this seat use:

```text
cast: Tessera (OpenAI GPT-5.6 Sol) DACK YYYY-MM-DD HH:MM
```

The seat is responsible for crediting the Principal's design direction and
every external creator, model, critic, or tool whose work materially shaped a
change.
