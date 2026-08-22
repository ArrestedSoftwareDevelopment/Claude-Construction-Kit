# DACK OCR-Guided Snapshot Import Revamp

**Status:** replacement architecture and implementation plan  
**Decision date:** 2026-08-09  
**Scope:** static Snapshot intake first; explicit-refresh and live sources later

## Implementation checkpoint — 2026-08-09

The first end-to-end replacement path is now implemented in the RAD:

- Tesseract page-layout TSV supplies word labels, reading order, line identity, confidence, and native-coordinate proposals behind `IOcrLayoutProvider`.
- The admitted native pixels remain immutable; OCR receives only a temporary derived analysis view of the adjustable application boundary.
- DACK's color/background-aware ink field independently validates every proposal. A proposal with no supported ink cannot become a word object.
- `TextMeshRevision` and `TextMeshWord` carry stable word identity, cell bounds, tight ink bounds/runs, label authority, OCR confidence, occupancy, reading order, and validation results.
- Automatic normalization admits only pairwise non-overlapping word faces. Commit and fixture gates require zero overlaps and zero blank word objects.
- Snapshot Workshop displays the application boundary separately, provides draggable boundary corners and word-grid intersection points, moves shared row edges together, and blocks overlapping commits.
- Intake recipe version 4 persists the application boundary, creator-confirmed word cells, retained trusted labels, label authority, and the chosen Fast/Balanced/Thorough OCR import profile. Small geometry corrections retain their OCR label; splits or major reshapes become explicitly unknown.
- Structured labels seed the gameplay-facing Word Sense cache immediately, avoiding a second OCR round trip for Brickbat and other text consumers.
- Whole-word mutation restores only the word's owned ink runs plus a bounded one-pixel antialias envelope. It no longer clears every ink-like pixel in a loose rectangle.
- OCR layout is cached by Snapshot content hash and application boundary. Cache failure is non-fatal and never blocks the legacy/manual fallback.
- The legacy pixel detector remains available for coarse OCR-free terrain, glyphs, icons, and rollback while the replacement matures.

Current verification: the four `OCR IMPORT TEST 2` failure fixtures pass the hard topology gates, the `ANALYSIS SCREENSHOT 10` creator-map smoke test passes, and the mutation audit proves that deleting one authoritative word changes no pixels outside its face. On the primary 1679×1012 RAD capture, Fast commits 649 non-overlapping pixel-supported words in 3.22 seconds, Balanced commits 654 in roughly 3.0 seconds during the uncached matrix run, and Thorough commits 658 in 4.84 seconds. All three report zero duplicate word faces. The complete Balanced matrix analyzes 29/29 screenshots without a topology failure in 85.01 seconds. Cached results remain substantially faster. The root-certificate warning printed by headless Godot is unrelated to import analysis.

Still deliberately pending: replace the development CLI provider with LibTesseract packaging, add creator text-label editing/re-read controls, make application-boundary changes optionally request fresh OCR proposals before commit, and profile the Workshop interactively on a 4K/two-monitor layout. Paragraph/region authoring remains a separate optional layer and does not participate in word-mesh topology.

## 1. Decision

DACK will replace the current detector-first, rectangle-producing import routine with an **OCR-guided, pixel-validated, creator-correctable text mesh**.

The importer will no longer guess independent word rectangles and then ask OCR to name those guesses. A page-layout OCR pass will propose blocks, lines, words, bounds, confidence, and reading order. Native-pixel analysis will validate that evidence, recover missed ink, reject empty or non-text proposals, refine mutation masks, and locate reliable line gaps. The reconciler will publish one orthogonal line-and-point mesh inside an adjustable application boundary. Word cells are inferred faces of that mesh; they are never competing drawable rectangles.

The central contract is:

```text
Application boundary
  + OCR layout evidence
  + native-pixel ink/background evidence
  + creator corrections
  -> one planar text mesh
  -> occupied word records
  -> OCR labels + collision + deletion masks
```

Paragraphs, panels, icons, windows, charts, and creator-defined gameplay regions remain separate optional layers. They cannot contribute edges to the word grid implicitly.

## 2. Why the current routine is being replaced

The `OCR IMPORT TEST 2` evidence demonstrates architectural failures rather than one bad threshold:

- `Overlapping Boxes and Missed Words.png` shows independent proposals contributing incompatible vertical separators to the same visible word.
- `Words in Lower Left of screen split vertically.png` shows repeated subdivisions inside words, inconsistent row heights, and partial coverage.
- `Missed Words and Blank Words plus Vertical Overlaps.png` shows a large blank corridor rendered as if it were an object, UI icons mixed with words, gray text missed, and competing row interpretations.
- `Lower Right Region - Many Missed Words.png` shows alternating admitted and missing baselines, overlapping rows, and horizontal boundaries crossing glyph ink.

The current routine uses fixed horizontal lanes and binary foreground-row activity to propose bands, derives words from vertical ink projection, and retains multiple rectangle observations until late normalization. This produces four systemic errors:

1. **Line gaps are not authoritative.** A few antialias/noise pixels can bridge adjacent baselines; over-tall bands are then rejected or disagree across lanes.
2. **Words are inferred without language/layout evidence.** Proportional kerning and large/bold type can look like word spaces; faint true spaces can disappear.
3. **Rectangles are independent objects.** Partial intersections survive even when exact duplicates are removed, so the editor can draw contradictory geometry.
4. **Geometry is mistaken for occupancy.** A visually closed region or bridged row can become target-like despite containing no word ink.

Further tuning of global thresholds cannot enforce non-overlap, prevent blank objects, establish reading order, or reconcile multi-column layouts. Those properties must follow from the new data model.

## 3. Non-negotiable invariants

### 3.1 Source and boundary

- The original desktop, document, file, and admitted Snapshot pixels are read-only.
- One creator-adjustable application rectangle defines the default interpretation boundary.
- Moving the boundary changes analysis scope, never crops or rescales the immutable Snapshot.
- Space outside the boundary has no gameplay behavior unless the creator assigns an explicit exterior policy.
- A word crossing the boundary is flagged for review; it is never silently clipped into a different word.

### 3.2 Mesh topology

- The word overlay contains only horizontal/vertical edges and explicit intersection or T-junction points.
- Duplicate collinear edges collapse into one edge.
- An edge crossing creates one shared vertex.
- Row interiors are vertically ordered and non-overlapping.
- A word face belongs to exactly one row.
- Cells are inferred from mesh faces; independent word rectangles are not a render or authority layer.
- Separate panes/columns may have local edge segments joined through the same mesh topology. A literal full-width line must not cross text in an unrelated pane.

### 3.3 Occupancy

- A geometric face is not automatically an object.
- An automatic word requires nonempty source-ink support.
- Blank faces are `Void`; they receive no word/object identity, OCR job, collision, score, deletion state, or exported gameplay object.
- OCR cannot turn blank pixels into an object.
- Large internal whitespace corridors split or invalidate a proposal instead of creating a blank-spanning word.
- Icons and controls are routed to a separate visual/UI evidence layer, never admitted as words solely because OCR returned a character.

### 3.4 Shared word authority

Each committed word has one stable identity connecting:

```text
mesh face
  -> source bounds and ink mask
  -> OCR label/confidence/order
  -> collision target
  -> score/semantic rules
  -> clone-only deletion mask
  -> runtime active/deleted state
```

One hit can resolve only one word ID. Deleting it cannot deactivate, repaint, or score a neighboring word.

## 4. Replacement data model

### `ApplicationBoundary`

- Snapshot ID and native-coordinate rectangle
- creator authority and revision
- exterior policy (`visible-inert`, `hidden`, `HUD/toolkit`, `solid`, `hazard`, `wrap`, or authored play space)
- optional pane/column partitions added later

### `OcrLayoutRevision`

- provider ID/version, languages, segmentation mode, preprocessing recipe, and source hash
- blocks, paragraphs, lines, and words with provider-local IDs
- native-mapped bounds, confidence, text, and provider reading order
- unresolved or discarded proposal reasons
- immutable and cacheable; never runtime state

### `PixelEvidenceField`

- local background field and confidence
- definite/probable ink confidence
- connected components and antialias color envelope
- horizontal/vertical density profiles
- whitespace corridors and structural-line evidence
- immutable analysis evidence, not gameplay objects

### `TextMeshRevision`

- application-boundary ID
- vertices in native coordinates
- horizontal and vertical edges with source/evidence/authority
- row bands and pane ownership
- inferred faces with `Void`, `TextCandidate`, `ConfirmedWord`, `UnresolvedInk`, or `Rejected`
- topology validation result and correction history

### `WordRecord`

- stable word ID and face ID
- line/block/order membership
- OCR text, confidence, provider proposal ID, and optional creator correction
- tight ink bounds plus row/cell bounds
- exact/expanded mutation mask and local background model
- gameplay policies: collidable, destructible, semantic, protected, ignored

### `ImportRecipeRevision`

- Snapshot/application-boundary binding
- OCR provider/settings and preprocessing choice
- accepted/rejected/split/joined OCR proposals
- creator edge/point edits
- occupancy overrides
- selected OCR, pixel-evidence, and mesh revision IDs
- format/algorithm versions and deterministic content hash

## 5. New import pipeline

### Stage 0 — admit immutable pixels

1. Capture or load the native-resolution image.
2. Normalize the analysis view to known RGBA/color-space metadata without rewriting the admitted pixels.
3. Hash and store the immutable `SnapshotBaseline`.
4. Create a separate mutable Working Clone only after admission.

### Stage 1 — establish the application boundary

1. Propose the captured window/display rectangle.
2. Show the boundary as the only initial editable rectangle.
3. Let the creator move/resize it and select an exterior policy.
4. Persist it before expensive analysis so every provider uses the same crop and coordinate transform.

The boundary is a scope contract, not a destructive crop. Later multi-window levels may own several explicitly named boundaries, but R1 starts with one.

### Stage 2 — create OCR and pixel analysis views

- Native pixels remain authoritative and byte-stable.
- OCR may use a temporary 1×/2×/3× derived view, contrast normalization, alpha flattening, or grayscale variant.
- Every derived transform records an exact inverse mapping to native coordinates.
- Upscaling may improve recognition; it never changes playfield pixels or mutation geometry.
- Preprocessing variants are bounded and chosen by evidence, not launched combinatorially.
- Keep the native-color crop as the first/default provider input while it remains
  fast and accurate. Tesseract already performs internal normalization; an
  unconditional pure black/white threshold can erase light gray type, colored
  headings, antialias edges, and dark-mode text—the exact cases DACK must retain.
- Treat grayscale/contrast normalization and adaptive binarization as measured
  fallback variants for colorful or low-confidence regions. Downscaling is
  allowed only when the smallest probable glyph remains comfortably readable;
  otherwise it trades a small OCR-time saving for lost office text.
- Every variant records its scale and crop transform. TSV word rectangles are
  inverse-mapped to native pixels before pixel validation and become proposals
  for the authoritative word face/collision shape, never unchecked physics
  rectangles by themselves.

### Stage 3 — run page-layout OCR first

Creator-facing quality profiles are now executable:

- **Fast:** one native-color page-layout TSV pass followed by native-pixel validation.
- **Balanced (default):** Fast plus at most four high-contrast grayscale sparse-text checks in tiles containing supported ink that the primary OCR boxes did not cover.
- **Thorough:** the same conservative recovery rule with smaller tiles and at most ten checks.

Recovery is additive. A recovered proposal may not overlap or displace a native-pass word, and every recovered word must still pass the authoritative native-pixel test. Profile-specific caches prevent a Fast result from masquerading as a Balanced or Thorough result. Re-reading is an explicit creator action because it refreshes automatic word registration and current mutation state; subsequent play uses the cache and performs no full-page OCR.

The initial provider pass analyzes the full application boundary and returns structured layout, not plain text. The installed Tesseract 5.2 test confirms TSV output supplies:

```text
level, page_num, block_num, par_num, line_num, word_num,
left, top, width, height, confidence, text
```

Initial strategy:

- `PSM 3` automatic page segmentation for ordinary documents/app panes.
- `PSM 11` sparse-text fallback only in uncovered high-ink regions or sparse desktop/UI sources.
- `PSM 7`/`13` for a creator-selected or low-confidence single row.
- `PSM 8` only for an already isolated word, never for page layout.

The importer preserves OCR block/line order rather than globally re-sorting all words top-to-bottom/left-to-right. Words are ordered left-to-right within a reconciled line; independent panes retain independent block order.

### Stage 4 — build independent pixel evidence

In parallel with OCR where practical:

1. Estimate connected local backgrounds, including gray, tinted, dark-mode, translucent, and gradient surfaces.
2. Build definite/probable ink confidence from local luminance and chroma contrast.
3. Find text-scale connected components without promoting long rules, dividers, grids, or empty fills.
4. Build horizontal density profiles per application pane/text-block proposal.
5. Detect sustained low-density valleys between text peaks; a gap need not contain zero ink.
6. Record unassigned text-like ink for recall auditing.

Whitespace is negative evidence and separator evidence only. It is never positive object evidence.

### Stage 5 — reconcile OCR lines with pixel line gaps

OCR line boxes seed row membership. Pixel valleys refine and validate the separators:

- Snap a proposed horizontal separator toward the lowest-ink valley between neighboring OCR lines.
- Reject any separator that crosses substantial definite glyph ink.
- Merge duplicate OCR line observations that share baseline, block, and ink components.
- Split an OCR line when a strong horizontal whitespace corridor and separate baseline evidence disagree with it.
- Create `UnresolvedInk` rows for visible text-like components OCR missed.
- Flag OCR lines with insufficient physical support instead of publishing them.

The output is an ordered, non-overlapping set of row interiors. The word pass cannot begin until row topology validates.

### Stage 6 — reconcile OCR words inside each row

For each accepted row:

1. Insert OCR word left/right bounds as vertical separator proposals.
2. Snap boundaries toward local interword whitespace without crossing definite glyph ink.
3. Merge nested same-word OCR/pixel proposals when the enclosing candidate has continuous word-scale support.
4. Split a proposal containing a sustained internal whitespace corridor or multiple OCR words.
5. Create `UnresolvedInk` intervals for text-like pixels with no OCR word.
6. Discard OCR word proposals with no supporting ink.
7. Classify icon/gutter/control evidence separately.

Language knowledge resolves ambiguous proportional spacing; pixels prove that the word physically exists and supply its mask.

### Stage 7 — normalize one planar mesh

The reconciler emits edges and points, then derives faces:

- application boundary supplies the outer loop;
- row separators supply horizontal edges;
- word separators supply row-local vertical edges and T-junctions;
- collinear duplicates are unioned;
- crossings are split into shared vertices;
- zero-area, inverted, overlapping, or non-planar faces fail validation;
- large blank gaps remain `Void`, even though the mesh geometrically covers them.

No OCR box or detector rectangle is drawn as part of the authoritative word-grid view.

### Stage 8 — creator correction in Snapshot Workshop

The Workshop becomes a narrow line-and-point editor:

- full-screen immutable Snapshot with one adjustable application boundary;
- one text mesh layer at a time;
- points at intersections/T-junctions;
- drag a horizontal line to correct a row boundary;
- drag a vertical segment to correct a word boundary;
- click/double-click to add a separator;
- delete a separator to join neighboring faces;
- undo/redo every recipe edit;
- toggle OCR text/confidence and ink-support diagnostics without drawing their original rectangles;
- highlight `UnresolvedInk`, unsupported OCR, boundary crossings, and blank-object violations;
- optional structural/paragraph review opens as a different layer/tool, never simultaneously contributes to the word mesh.

Shift-selection and general vector-editing features are deferred. The primary correction vocabulary is move boundary, split, join, accept, reject, and undo.

### Stage 9 — commit and publish

`Commit Text Mesh` performs an atomic transaction:

1. Validate topology, occupancy, ink coverage, and Snapshot binding.
2. Freeze a new `ImportRecipeRevision`, `OcrLayoutRevision`, `PixelEvidenceField`, and `TextMeshRevision` reference set.
3. Create stable `WordRecord` identities.
4. Clear or migrate stale OCR/runtime keys by stable lineage rules.
5. Rebuild playfield profile and spatial indexes off the gameplay thread.
6. Reset the Working Clone from the immutable Snapshot for the newly admitted level revision.
7. Publish one coherent environment revision to every playset.

Gameplay never observes new pixels with old word geometry or vice versa.

## 6. OCR provider architecture

Define a provider-neutral interface before expanding integration:

```text
IOcrLayoutProvider
  AnalyzePage(derivedImage, boundary, options, cancellation)
  AnalyzeRegion(derivedImage, region, mode, options, cancellation)
  ProviderId / Version / Languages / Capabilities
```

### Development provider

Use the installed Tesseract executable for the first structured-layout spike. Capture stdout directly; do not require persistent temporary output files. Process execution remains off the main thread, cancelable, time-bounded, and source-version-bound.

### Shipping provider

Move to LibTesseract after the layout/reconciliation contract stabilizes. The provider change must not alter mesh, word, or level schemas. Bundled runtime/license packaging, language data selection, and platform deployment are independent tasks.

### Disabled/unavailable OCR

The importer still supports manual mesh authoring and pixel-supported `UNREAD-####` cells. OCR improves line/word proposals and semantics; its absence cannot disable geometry editing, collision, or clone mutation.

### Unknown-word fallback vocabulary

When a physically validated word face has no trustworthy label, effects and score displays may substitute a clearly fictional fallback instead of repeatedly showing `TEXT`. The starter pool should include office, terminal, and Internet shorthand such as `LOL`, `WUT`, `TLDR`, `IDK`, `404`, `???`, `REDACTED`, `MEMO`, `ERROR`, and `WORDS`.

Fallbacks are presentation, not recognition:

- preserve the stable word ID and mark the displayed label as `Fallback`, never `OCR` or `CreatorCorrected`;
- never use a fallback to infer geometry, semantics, bonuses, hazards, or app-specific meaning;
- choose from toolkit-appropriate, creator-editable vocabularies with optional deterministic selection from the word ID;
- allow quiet presets to use neutral `???`/`UNREAD`, while spectacle presets may use comic or absurd terms;
- replace the fallback immediately when OCR or the creator supplies an accepted label;
- exclude fictional fallback labels from approved OCR transcripts and searchable source-text exports.

## 7. Deletion and background restoration

The revamped importer must finish the text-deletion loop, not merely improve OCR:

1. Resolve collision to one committed word ID.
2. Retrieve that word's exact ink runs and antialias envelope.
3. Estimate the owning surface/background from the word interior and surrounding connected surface—not a ring that can cross into another panel.
4. Restore only supported ink/antialias pixels in the Working Clone.
5. Deactivate exactly that word ID and its owned glyph/component evidence.
6. Update the texture only for affected tiles.
7. Record mutation, score, OCR label, and effect origin under the same word ID.

The mutation mask may be slightly larger than tight black pixels, but it cannot include unrelated neighboring words, icons, borders, or an entire blank mesh face. A preview/debug view must show `collision bounds`, `owned ink`, `expanded antialias mask`, and `restored background` separately.

## 8. Persistence and sharing

Local Snapshot packages may cache recognized text because semantic gameplay depends on it. The cache records source hash, provider/version, language, preprocessing, and mesh/word IDs.

Hub/public sharing follows the established clone-and-scrub policy:

- never package or edit the creator's original source;
- scrub capture metadata and private OCR caches by default;
- warn that visible pixels themselves may contain sensitive information;
- semantic levels may explicitly include only creator-approved word labels or replace them with fallback IDs;
- publishing creates a sanitized clone/package and never mutates the local level or Snapshot.

## 9. Performance and scheduling

Initial provisional gates on the recorded development machine:

- Native pixel/background evidence: under 1.5 s at 1080p; progressive/cancelable.
- First structured OCR layout proposal: under 3 s at 1080p and under 8 s at 4K.
- Cached Snapshot reopen: under 300 ms before texture decode/upload costs.
- Mesh normalization/validation: under 200 ms for 5,000 word proposals.
- Workshop line/point dragging: 60 fps; no OCR or full-page analysis per pointer movement.
- Regional reanalysis after an edit: debounce 150–250 ms, cancel superseded work, and limit it to affected rows/tiles.
- Gameplay: zero full-page OCR/analysis; only cached queries and optional bounded lazy regional OCR.

One bounded scheduler owns capture, pixel evidence, OCR, reconciliation, thumbnails, and save publication. Every job carries Snapshot ID, candidate revision, cancellation token, priority, and maximum work limits. Late results for obsolete revisions are discarded.

## 10. Failure states and recovery

| Condition | Required behavior |
| --- | --- |
| OCR unavailable | Preserve pixel evidence and manual mesh workflow; create no guessed labels |
| OCR proposal has no ink | Reject as unsupported; never create blank object |
| Ink has no OCR word | Mark `UnresolvedInk`; offer regional OCR/manual split |
| Lines overlap | Block commit and identify conflicting edges/components |
| Separator crosses glyph ink | Highlight crossing; snap/refine or require creator decision |
| Multiple panes disagree on baseline | Keep pane-local row segments/T-junctions; never force global full-width line |
| Dark/tinted/gray text | Use local background contrast and OCR evidence; report uncovered ink |
| App boundary moves | Invalidate/re-run boundary-dependent evidence; preserve prior revision until commit |
| Source changes | Create refresh candidate; never silently rebind active mesh/OCR |
| OCR provider/version changes | Create new candidate cache/revision; retain prior accepted result for comparison |

## 11. Implementation phases

### IR-0 — freeze legacy and introduce the seam

- Keep `SnapshotAnalyzer`/current Workshop behind `legacy-import-v9` for regression comparison.
- Add provider-neutral OCR layout records and native-coordinate transforms.
- Add format versions for application boundary, OCR layout, pixel evidence, mesh, and word records.
- Add a feature flag selecting legacy versus `ocr-mesh-v1`.

**Exit:** both importers can analyze the same immutable fixture without sharing mutable state.

### IR-1 — structured OCR layout cache

- Parse Tesseract TSV page/block/paragraph/line/word output.
- Run PSM 3 on the application boundary and bounded PSM 11 fallback on uncovered high-ink areas.
- Render OCR boxes only in a diagnostic view, never as committed grid geometry.
- Save/load a Snapshot-bound OCR cache.

**Exit:** `1. Executive Summary` is represented as three ordered OCR words on one OCR line; the lower-right paragraphs expose their provider lines/words and confidence.

### IR-2 — application boundary and pixel evidence

- Add the adjustable outer boundary and exterior policy.
- Replace fixed binary lane gaps with block-local density valleys and connected-component evidence.
- Produce uncovered-ink and unsupported-OCR diagnostics.

**Exit:** no horizontal separator crosses definite glyph ink in the reviewed fixtures; gray/dark/tinted text contributes evidence.

### IR-3 — planar text mesh core

- Implement vertices, edges, T-junctions, row bands, inferred faces, and topology validator.
- Reconcile OCR lines/words with pixel valleys/components.
- Enforce non-overlap and blank-object invariants structurally.

**Exit:** zero overlapping word faces and zero automatic blank objects across the golden suite.

### IR-4 — Snapshot Workshop rewrite

- Replace rectangle editing with application-boundary plus line/point editing.
- Add split/join, drag, accept/reject, undo/redo, unresolved coverage, and diagnostics.
- Keep structural/paragraph region authoring in a separate layer.

**Exit:** a creator can correct every word in the primary RAD screenshot without selecting or managing overlapping boxes.

### IR-5 — word authority and deletion

- Publish `WordRecord` identities and use them for Brickbat collision, platformer projectiles, OCR labels, score, and mutation.
- Rebuild clone mutation around exact ink ownership plus antialias envelope.
- Add deletion previews and target-state invariants.

**Exit:** one hit removes one confirmed word, leaves no cruft, restores the owning background, and changes no unrelated word/object pixels.

### IR-6 — provider packaging and caching

- Integrate LibTesseract behind the provider interface.
- Package selected language data and licenses.
- Add cache invalidation, performance telemetry, bounded regional refinement, and OCR-off testing.

**Exit:** end users need no separate Tesseract installation; disabling OCR leaves a functional manual/pixel-supported importer.

### IR-7 — explicit refresh and live-source lineage

- Reconcile mesh/word identities against a manually refreshed Snapshot candidate.
- Preserve accepted creator edges where source evidence still matches.
- Cancel stale OCR and publish only coherent source+mesh revisions.

**Exit:** refresh never mixes old collision/OCR with new pixels and never edits the live application.

## 12. Migration

Existing `.dackintake.json` creator-confirmed rectangles are legacy evidence, not authoritative mesh data.

- Convert non-overlapping rectangle rows into horizontal/vertical edge proposals.
- Union exact shared edges and create intersection points.
- Mark overlaps, blank cells, inverted bounds, and cross-row conflicts for review.
- Preserve creator labels/acceptance history where lineage is unambiguous.
- Never silently migrate a conflicting rectangle set into committed words.
- Keep legacy recipes loadable/read-only until the new mesh format has shipped through at least one compatibility release.

## 13. Measurement and golden tests

Every fixture records more than counts:

- application-boundary coordinate round trip;
- OCR word/line precision, recall, confidence, and reading-order agreement;
- definite text ink assigned to exactly one row/word;
- unassigned text-like ink ratio;
- unsupported OCR proposal count;
- overlapping face count (**must be zero**);
- automatic blank-object count (**must be zero**);
- separator/glyph crossing count;
- median and p95 word-edge error;
- row-gap accuracy and row overlap count;
- analysis and cached-reopen time;
- deletion changed-pixel set, remaining antialias specks, and local background error;
- neighboring-word/object pixels changed (**must be zero**).

The first mandatory reviewed fixtures are:

1. Original RAD screenshot — mixed panes, proportional text, headings, UI controls.
2. All four `OCR IMPORT TEST 2` screenshots — overlap, blank-object, row-gap, and missed-word failures.
3. `ANALYSIS SCREENSHOT 5/6/8/9/10` — mutation/background and late destruction states.
4. `Office Game.png` — sparse Word page.
5. `Codex.png` and dark web screenshots — dense/dark/muted UI text.
6. `Raw Spreadsheet.png` and `Gantt Chart.png` — gridlines must not become words.
7. ASCII/ANSI sources — parser-owned fixed cells, OCR bypassed unless explicitly requested.

## 14. Immediate engineering sequence

1. Add `IOcrLayoutProvider` and TSV records without changing gameplay.
2. Run/cache a PSM 3 layout on the original RAD Snapshot and export a diagnostic overlay/report.
3. Add the adjustable application boundary and native/derived coordinate tests.
4. Build the pixel evidence coverage report: supported OCR, unsupported OCR, and uncovered ink.
5. Implement row reconciliation and validate line gaps on `Lower Right Region - Many Missed Words.png`.
6. Implement the planar mesh/topology validator before building another editor UI.
7. Replace the Workshop canvas with line/point editing.
8. Bind committed mesh words to OCR, collision, and clone mutation.

The editor rewrite comes after the topology core. Rendering another intermediate set of boxes would recreate the problem this plan is intended to remove.

## 15. Success definition

The revamped importer is successful when the creator can capture an ordinary Windows application, adjust one application boundary, review a coherent non-overlapping line/point grid, correct only uncertain separators, and commit a level where every visible word is either a physically supported word object or an explicit unresolved/ignored item. Blank space never becomes an object. OCR, collision, scoring, semantics, and deletion all address the same stable word identity, and the original application/document is never modified.
