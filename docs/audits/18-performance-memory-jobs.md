# Audit 18: Performance, Memory, and Jobs

**Date:** 2026-08-15  
**Verdict:** Conditional

Representative 1680x1050 Snapshot analysis completes in approximately 1.2-1.8
seconds as an explicit intake operation, and ordinary imported play can use the
cached revision. Lazy OCR is bounded but should remain opt-in. Pinball substeps
large frame deltas, and text/world queries have reusable analysis products.

No published 1080p/4K p95/p99 frame baseline exists. Small clone mutations still
upload the complete native texture. `Main` (10,688 lines) and
`PlayfieldSurface` (3,048 lines) remain broad composition/adaptation hotspots.
The UI smoke exits with four ObjectDB and two resource-in-use warnings. Background
job cancellation, allocation counts, memory ownership, and idle-office CPU are
not yet measured.

**Green condition:** benchmark scenes and counters for frame/input/job latency,
memory, OCR/import, dirty uploads, idle CPU, and mixed-DPI presentation; remove
the smoke-test leaks and add bounded cancellation/back-pressure evidence.
