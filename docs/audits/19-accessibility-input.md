# Audit 19: Accessibility and Input Profiles

**Date:** 2026-08-15  
**Verdict:** Red

Recovery keys are simple and proven (`P`, `E`, `Esc`, `R`, Boss/desktop paths),
and the target model is keyboard/mouse office play without controller
requirements. However, gameplay bindings are not yet creator-remappable and
several durable editor operations still assume pointer precision. There is no
complete focus-order/keyboard-only audit, high-contrast profile, UI scale test,
Reduced Motion, or No Flash preference.

This blocks a usability claim, not internal RAD work.

**Green condition:** persistent action profiles with conflict detection;
keyboard/context-menu access to every durable operation; focus and scaling
matrix; high-contrast, Reduced Motion, and No Flash settings consumed by every
surface/effect family.
