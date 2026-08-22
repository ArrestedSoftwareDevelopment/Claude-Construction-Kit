# Audit 17: Live Desktop and Two-Monitor Presentation

**Date:** 2026-08-15  
**Verdict:** Conditional

The monitor-0 proof captures and displays a native live desktop, separates
interaction arming from presentation, expires pointer ownership, supports a
Boss cover/global return path, and can place editor and playfield on separate
displays. The creator has manually demonstrated both live Desk Cat and the
two-monitor editing workflow.

The proof is monitor-oriented, Windows-specific, and not yet a provider-backed
monitor/window/region pipeline. Mixed DPI, negative origins, rotated displays,
hot unplug, device loss, secure/protected surfaces, Alt-Tab, recursive capture,
and overlay teardown are not represented by a repeatable matrix.

**Green condition:** implement the documented capture-provider contract and run
the complete single/two-monitor recovery matrix with one simulation authority.
