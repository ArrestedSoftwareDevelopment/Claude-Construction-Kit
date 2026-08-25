# DACK Generated Asset Intake Runbook

- **Status:** Active working procedure
- **Established:** 2026-08-24
- **Scope:** OpenArt and other project-directed generative-art outputs
- **Safety rule:** Generation creates a candidate. Only reviewed admission creates a DACK asset.

## 1. Purpose

This runbook preserves the repeatable path that produced the COLLATE! pinball
experiments and the Document Fleet Overhead library. It supports several people
or AI sessions generating in parallel without losing visual continuity,
provenance, alpha quality, authoring metadata, or packaging safety.

The pipeline is deliberately asymmetric:

1. **Generation may be fast, broad, and exploratory.**
2. **Intake is conservative and reproducible.**
3. **Runtime admission is explicit and allowlisted.**

Generated pictures never enter a shipping shelf merely because they look good
in a browser preview. DACK retains the original output, creates derived files
without overwriting it, and records every judgment needed to reproduce or
reject the result.

## 2. Guiding visual rules

DACK artwork should support rather than replace the document or desktop.

- Prefer clear silhouettes, compact color blocks, readable directional facing,
  and strong identity at 32–96 native pixels.
- Preserve the office/document motif: punctuation, cursors, margin marks,
  staples, correction marks, paper, typography, and interface geometry can
  become machinery, creatures, terrain, weapons, and effects.
- Keep behavior independent of artwork. A picture suggests roles; Cards provide
  movement, AI, weapons, health, effects, sounds, and document interaction.
- Request one isolated subject per master unless deliberately testing a
  component sheet or animation strip.
- Avoid floor planes, cast shadows, atmospheric backgrounds, captions, frames,
  and decorative particles in extraction masters. DACK adds these consistently
  at runtime.
- Do not request a painted checkerboard. It resembles transparency but remains
  opaque image data. Prefer verified alpha or a deliberately chosen flat matte.

## 3. Parallel-generation handoff

Each OpenArt session should deliver one batch folder:

```text
<family>-v<version>/
  PROMPTS.md
  README.md
  <asset-id>-original.png
  <asset-id>-matte-master.png       # when generated separately
  source/                           # optional downloads/evidence
```

`PROMPTS.md` records, per asset:

- stable proposed ID, display name, family, theme, and view;
- complete positive and negative prompts;
- model, style/preset, reference image, seed, and exposed settings;
- generation date, provider, result URL or generation ID when available;
- original filename, dimensions, and any background removal, inpainting,
  expansion, or other provider-side edit;
- intended facing, baseline, pivot, and attachment points;
- observed defects and suggested next iteration.

`README.md` states the batch brief, common palette/motif, strongest results, and
intentional rejects. It records the available account/license evidence without
assuming that a provider preview proves distribution rights.

Never rename a download and discard its source mapping. The mapping from the
original filename or generation ID to the DACK ID is provenance.

## 4. Intake stages

### A. Preserve the source

Place the batch under:

```text
dack/assets/quarantine/generated/<family>-v<version>/
```

Quarantine is local, ignored, and never a shipping source. Do not overwrite the
original. Calculate hashes before destructive editing when a batch may advance.
Record it in `dack/assets/ASSET_PROVENANCE.md` as **Quarantine / not admitted**.

### B. Inspect the actual file

Do not infer transparency from appearance. Inspect the format, dimensions,
color depth, actual alpha, corner/border alpha, padding, checkerboard pixels,
subject/matte color overlap, halos, holes, stray components, and lost regions.
An output that looks transparent online may be fully opaque RGB. It can remain
as a useful negative importer fixture.

### C. Extract a controlled matte

For a flat chroma master, use the local border-connected extractor:

```powershell
.\tools\Extract-GeneratedMatte.ps1 `
  -InputPath '<asset>-green-master.png' `
  -OutputPath '<asset>-alpha-candidate.png' `
  -KeyRed 0 -KeyGreen 255 -KeyBlue 0 `
  -Tolerance 105 -Feather 42
```

The default flood fill removes only matte pixels connected to the outside
border, protecting similarly colored enclosed details. Extraction refuses cases
where less than 1% or more than 92% matches the background.

Use `-IncludeInteriorMatte` only for intentional enclosed matte islands, such as
holes in multipart silhouettes. It may remove legitimate foreground colors.
Record the exact key, tolerance, feather, and interior-matte choice. Never
overwrite the master; `*-matte-master.png` and `*-alpha-candidate.png` are
different evidence levels.

### D. Make diagnostic views

Composite the candidate at full size and intended runtime sizes over white,
near-black, saturated magenta, a representative document, and a busy desktop.
Inspect nearest-neighbor and intended Godot filtering. A 1024 px source may
collapse at 48 px; spill invisible on white may glow in dark mode. A preview is
derived evidence, not the admitted runtime image.

### E. Normalize authoring metadata

Before shelf admission, define:

- view, native facing, visible bounds, trim policy, and retained source rect;
- physics pivot/origin, baseline, ground contact, selection and collision bounds;
- shadow anchor and default text-relative scale, including allowed 0.5x/1x/2x;
- muzzle, turret, engine, effect, weak-point, cargo, or interaction anchors;
- directional frames, clips, rate, looping, ping-pong, and timeline events;
- palette/tint safety and light/dark-mode behavior;
- suggested Card roles without hard-wiring behavior to the picture.

Split multipart objects when independent rotation or damage matters—for example
a tank hull/turret, pinball mechanism/light, or boss body/weak points.

### F. Runtime smoke test

Use a small fixture to prove actual-size readability, stable pivots under
animation/scaling/flipping/rotation, collision and selection bounds, shadow and
facing, shared player/AI compatibility, attachment points, effects, and memory/
frame-time safety. Test white, dark, and busy captures. No runtime object may
depend on a raw or quarantine path.

### G. Admit or retain

- **Reject:** discard derived candidates if desired; keep useful negative tests.
- **Quarantine:** unresolved alpha, rights, metadata, or runtime behavior.
- **REPO/DEV-TEST:** internal fixtures only; never creator export.
- **PUBLIC-BUILD / HUB-EXPORT:** reviewed, allowlisted, credited, and paired
  with explicit packaging capabilities.

Admission copies only the reviewed derivative into a curated runtime folder and
updates provenance, credits, hashes, transformations, Card metadata, and export
capabilities. Raw/quarantine sources remain outside Git and packages.

## 5. Batch review worksheet

| Field | Result |
| --- | --- |
| Asset ID / display name |  |
| Family / version |  |
| Provider / model / generation ID |  |
| Prompt and reference recorded | Yes / No |
| Original preserved and hashed | Yes / No |
| Dimensions / format / actual alpha |  |
| Matte key / tolerance / feather / interior pass |  |
| Edges on white / dark / saturated / document |  |
| Readable at intended 32 / 48 / 64 / 96 px |  |
| Pivot / baseline / facing |  |
| Collision / selection / shadow anchors |  |
| Muzzle / effect / weak-point anchors |  |
| Card roles and reusable behavior profiles |  |
| Rights/provenance evidence |  |
| Packaging tier and export capabilities |  |
| Verdict / remaining defects |  |

## 6. Proven lessons so far

- False checkerboards are useful concepts but poor extraction masters.
- Deliberate green mattes are more controllable when green is not foreground.
- Border-connected removal is the safe default; interior removal is opt-in.
- Unspill and feathering matter most on dark and busy backgrounds.
- Large generated art must be judged again at text-relative runtime size.
- Attractive art can still fail through unstable pivots, unusable facing,
  inseparable moving parts, missing anchors, or unclear packaging rights.
- Quarantine is productive evidence. Negative fixtures make future automation
  and importer checks stronger.

## 7. Next automation hook

A future non-destructive batch command should inventory originals and hashes,
read a small manifest, verify alpha, apply per-asset extraction settings, create
standard composites and actual-size contact sheets, and emit a machine-readable
candidate report. It must refuse to copy anything into runtime shelves without
a separate admission manifest. Automation produces evidence; it does not make
the legal, aesthetic, or packaging verdict.
