# Audit 20: Licensing, Packaging, Privacy, and Recovery

**Date:** 2026-08-15  
**Verdict:** Red for public packaging; Green for local RAD containment

The raw vault, quarantine, screenshots, Godot state, and local Snapshots are
ignored by Git. Asset tiers fail closed: RAW-LOCAL, REPO/DEV-TEST, PUBLIC-BUILD,
and HUB-EXPORT are distinct. The intake audit verifies embedded/no-loose-art
policies. Credits are maintained even when optional. Hub design requires an
always-scrubbed clone, an explicit visible-content warning, and no edits to the
creator's original. Level recovery now retains a last-known-good backup.

Public packaging remains blocked because several currently integrated sounds,
Legacy/TGC effects/actors, explosions, and Knight art are explicitly
REPO/DEV-TEST pending exact provenance or subset mapping. There is no executable
allowlist packager, portable-level rights check, metadata scrubber, archive
extraction sandbox, or end-to-end recovery/export test.

**Green condition:** machine-readable provenance for every shipped file, a
fail-closed allowlist build, forbidden-loose-art and metadata tests, clone preview
and scrub verification, safe archive intake, generated credits, and crash/export
recovery fixtures.
