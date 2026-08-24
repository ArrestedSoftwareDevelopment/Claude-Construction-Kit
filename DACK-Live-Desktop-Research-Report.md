# DACK Live Desktop Research Report

**Date:** 2026-08-23  
**Repo:** [ArrestedSoftwareDevelopment/Claude-Construction-Kit](https://github.com/ArrestedSoftwareDevelopment/Claude-Construction-Kit)  
**Revision read:** `d8c0eb840906bd25cb4244f872794156ce85a673` (main)  
**Engine:** Godot 4.7 C# (`Godot.NET.Sdk/4.7.1`, `net10.0`)  
**Scope:** How to take DACK from a screenshot Snapshot + experimental overlay to a true live Windows desktop, without collapsing the product into continuous screen capture.  
**Method:** Read-only inspection of the GitHub tree and docs. No clone, no code changes.

This report is an external research pass against the current RAD and the accepted ADRs. It does not supersede ADR-0016. Where it disagrees with a plan, it says so.

---

## 1. Recommendation in one page

Keep ADR-0016. Do not make screenshots faster.

DACK already split the right three axes:

| Axis | Policy | Status in RAD |
| --- | --- | --- |
| **Presentation liveness** | Transparent overlay over the *real* desktop. No fake desktop bitmap. | LO-0 implemented: `DesktopOverlayHost` reconfigures the root window. Hardware exit gate still open. |
| **Interaction liveness** | Read-only pointer / hotkeys. Never inject into other apps. | Global `Ctrl+Alt+B/O/I/R` on a dedicated Win32 thread. Interaction Mode is whole-window, 20 s timeout. |
| **Semantic liveness** | Frozen Snapshot + explicit Refresh. No live OCR loop. | Default source is still a PNG on disk. Refresh is `DisplayServer.ScreenGetImage(0)` after hiding the overlay for two frames, then a full `SnapshotAnalyzer` pass. |

The live-desktop problem is therefore **not** “replace the screenshot with a 60 Hz screenshot.” It is:

1. Finish the see-through overlay as a **dedicated** Godot `Window`, not the root window, and prove cross-process click-through on real hardware.
2. Treat `ScreenGetImage` as a **planner/refresh** API only. It is a full-monitor CPU `Image`. It cannot be the live world.
3. Add a Windows capture adapter (WGC per window, DXGI DDA for dirty rects) behind the already-specified `ISourceProvider`, as a GDExtension or CsWinRT host. Keep analysis on immutable Snapshots.
4. Add geometry tier 2 (live HWND / work-area / WinEvents) **before** continuous pixel capture. Window edges are cheap and enough for perch / retreat / bounds.
5. Do not switch on a 60 Hz desktop texture until the renderer leaves `gl_compatibility`. GLES cannot share DXGI/WGC GPU textures without a CPU round-trip.

If those five hold, Desk Cat on a live Word window and Brickbat on a frozen clone stay one product instead of two engines.

---

## 2. What the RAD actually does today

### 2.1 Screenshot playfield (the original prototype)

`CapturedPageImportModule` still admits a **file**:

- `res://../Screenshot 2026-07-26 174658.png`
- `res://assets/captured/current-page.png`

`CreateFromImage` copies RGBA8, admits a content-addressed `SnapshotBaseline`, runs `SnapshotAnalyzer`, and projects platforms / glyphs / words / lines / bonus anchors for every playset. Mutation goes through `WorkingCloneMutationService` against a clone, not the baseline. That pipeline is the right Snapshot contract. It is not live.

### 2.2 Overlay (LO-0 / LO-1 / partial LO-2)

`DesktopOverlayHost.TryEnter` sets Godot window flags on the **root** window:

- `Transparent` / `TransparentBg`
- `Borderless`
- `AlwaysOnTop`
- `Unfocusable`
- `ExcludeFromCapture`
- `MousePassthrough` enabled last, disabled first

`DesktopOverlaySurface` then draws only DACK-owned content (Mattz cat, pointer crosshair, laser). Pointer comes from `DisplayServer.MouseGetPosition()` minus monitor origin. Frozen word-line surfaces can bind 1:1 from monitor 0’s top-left. No screenshot is required for the cat to run.

`project.godot` already has `window/per_pixel_transparency/allowed=true` and `window/subwindows/embed_subwindows=false`. Both are correct.

### 2.3 Live refresh (the current “live capture”)

`Ctrl+Alt+R` / File → Refresh:

1. Suspend overlay visuals.
2. Wait **two frames**.
3. `Image? capture = DisplayServer.ScreenGetImage(0);`
4. Un-suspend overlay.
5. `CapturedPageImportModule.CreateFromImage(capture, …)` — full analysis.
6. Review dialog; Apply rebinds, cancel keeps the old Snapshot.

That is a correct **manual-refresh** product policy (Live Capture Plan §2.4). The implementation is still a GDI/DXGI full-frame CPU grab of monitor 0, plus a full-image analyzer, plus a two-frame visual hole so DACK is not in its own picture.

### 2.4 Safety

`WindowsGlobalHotkeyService` is the right shape: dedicated message thread, `RegisterHotKey`, queue of immutable commands, Godot only dequeues. Overlay fails closed if Boss/return chords cannot register. `PresentationSafetyService` already owns overlay / interaction / refresh phases separately from Controls. Keep that.

### 2.5 Renderer

```
renderer/rendering_method="gl_compatibility"
```

This is the silent constraint on every “stream the desktop as a GPU texture” idea. See §5.

### 2.6 Architecture debt that will eat live work

`Main.cs` is a several-thousand-line adapter that still owns overlay enter/exit, capture delay, candidate review, cat sync, and Cockpit parking. ADR-0011 already forbids this. New capture providers must not grow `Main`. They belong in a Windows adapter assembly that publishes `SourceFrame` / `RefreshCandidate` into `PresentationSafetyService` and `DackSession`.

ADR-0013 (tile-backed clone) is accepted in principle and **not** implemented. The clone is still one large `Image` / texture. Continuous dirty updates without tiles will blow the 4K memory budget the ADR already calculated (~32 MiB per RGBA layer before baseline, clone, staging, analysis, GPU).

---

## 3. Verdict on DACK’s own plans

| Document | Verdict |
| --- | --- |
| **ADR-0016** | Correct. This is the product. External research agrees: presentation, input, and semantics must not share a clock. |
| **Live Overlay Pipeline** | Correct staging (LO-0…LO-6). LO-0 hardware gate is the real next milestone, not more analysis code. |
| **Live Capture Plan `ISourceProvider`** | Correct contract. `ImageSource` is the only implemented provider. `MonitorSource` / `WindowSource` / `RegionSource` are the missing adapters, not a new product idea. |
| **Manual-refresh as default** | Correct. Do not make continuous semantic refresh the 1.0 path. |
| **Two-frame overlay hide before `ScreenGetImage`** | Acceptable RAD hedge. Should become unnecessary once exclude-from-capture is proven against the *actual* capture API in use. Hiding is a user-visible flicker and a race. |
| **Root window as overlay** | Wrong long-term. Works as a spike. A dedicated overlay `Window` keeps Cockpit / Workshop / playfield alive instead of parking the whole shell. |
| **Godot polygonal mouse-passthrough** | Correctly rejected in the overlay plan. On Windows, the unaccepted polygon is not drawn. Full-screen lights/effects would vanish. |
| **CPU-authoritative tiles first (ADR-0013)** | Correct. Do not jump to shared GPU textures until measurement says tile upload misses budget. |
| **OCR on live frames** | Correctly forbidden. Keep it. |

The gap is implementation of already-accepted contracts, plus a few Windows facts the plans under-specify.

---

## 4. Capture APIs, mapped onto DACK

DACK needs pixels for **Snapshot admission and refresh**, not for the overlay view. Choose APIs by that job.

| Job | Use | Do not use |
| --- | --- | --- |
| Overlay view | Real desktop + Godot transparent window | A captured texture drawn under the cat |
| One-shot Snapshot / Refresh | **Windows.Graphics.Capture** (`CreateForMonitor` / `CreateForWindow`) → CPU `Image` for analysis | `PrintWindow`, `BitBlt`, file PNG as the live path |
| Incremental dirty tiles (tier 4 experiment) | DXGI Desktop Duplication `GetFrameDirtyRects` / `GetFrameMoveRects`, or WGC `DirtyRegionMode` on Win11 | Full `ScreenGetImage` every N ms |
| Live window-as-texture (optional later) | WGC GPU texture + D3D12/Vulkan interop | GLES `gl_compatibility` blit |
| Live window *geometry* | `EnumWindows` + `DwmGetWindowAttribute(DWMWA_EXTENDED_FRAME_BOUNDS)` + `SetWinEventHook` | OCR, YOLO, or recapture |
| Widget geometry UIA missed | TargetFinder-class YOLO on **dirty tiles only** | OmniParser every frame |
| Live preview cards in a picker | DWM thumbnails (`DwmRegisterThumbnail`) — compositor live view, no pixels | A 30 Hz screenshot thumbnail loop |

### 4.1 Why Godot `ScreenGetImage` is the wrong live backend

Godot 4’s Windows `DisplayServer.screen_get_image`:

- Returns a CPU `Image` of a whole monitor.
- Honors `WINDOW_FLAG_EXCLUDE_FROM_CAPTURE` via `SetWindowDisplayAffinity(..., WDA_EXCLUDEFROMCAPTURE)` on Win10 2004+ (build 19041). That is exactly what `root.ExcludeFromCapture = true` already sets.
- Docs: exclude is **not** a security boundary; other apps can still capture DACK.
- Godot docs for `WINDOW_FLAG_MOUSE_PASSTHROUGH` say events pass to “the underlying window **of the same application**.” Cross-process passthrough is a Windows `WS_EX_TRANSPARENT` / layered-window question. That is why LO-0’s hardware gate is still open, and it is the highest-risk flag in the spike.

WGC (`Windows.Graphics.Capture`) is the current Microsoft window/monitor capture API:

- Per-HWND via `IGraphicsCaptureItemInterop::CreateForWindow` (Win10 1903+), no system picker required.
- Frames are `ID3D11Texture2D`.
- Win11: `IsBorderRequired = false` (needs `GraphicsCaptureAccessKind::Borderless`), `IsCursorCaptureEnabled = false`.
- Win11 24H2: `IncludeSecondaryWindows` for menus/tooltips; `DirtyRegionMode` (`ReportOnly` / `ReportAndRender`).
- Cross-GPU (hybrid laptops). DXGI DDA is not.

DXGI Desktop Duplication remains the right **monitor dirty-rect** API (`AcquireNextFrame`, move rects then dirty rects, `DuplicateOutput1` for HDR). Same-GPU only. Mode-change → `DXGI_ERROR_ACCESS_LOST` → recreate.

**DACK mapping:** implement `MonitorSource` and `WindowSource` on WGC. Use DXGI DDA only if/when tier-4 continuous dirty analysis is turned on. Keep `ScreenGetImage` as a fallback for the RAD, not the product path.

### 4.2 Win11 bugs that match DACK’s exact window shape

The overlay is topmost, layered/transparent, click-through, excluded from capture. That is a known-bad combination on recent Windows:

- **24H2 DXGI:** `AcquireNextFrame` can fire when the *excluded overlay* presents, producing false dirty frames and a feedback loop ([Win32CaptureSample #83](https://github.com/robmikh/Win32CaptureSample/issues/83)).
- **25H2 WGC `ReportAndRender`:** dirty rects can drop when a `WS_EX_TOPMOST | WS_EX_LAYERED | WS_EX_TRANSPARENT` overlay sits on the capture. Intel UHD 770 is the reported bad case; vendor GPU driver vs Windows Update driver matters ([Win32CaptureSample #101](https://github.com/robmikh/Win32CaptureSample/issues/101)).

Mitigations for DACK:

- Prefer WGC `ReportOnly` (or no dirty mode) until 25H2 is tested on the target laptop GPU.
- Never let overlay present drive a capture wait.
- Keep exclude-from-capture as defense in depth, not as the only reason the cat is absent from Snapshots.
- Hardware matrix must include Intel iGPU 24H2/25H2, not only NVIDIA.

### 4.3 HDR

WGC and DXGI can deliver `R16G16B16A16_FLOAT`. DACK’s analysis contract is 8-bit sRGB/SDR. The Live Capture Plan already requires an explicit tone-map, not silent clip. `ScreenGetImage` will wash Auto HDR content. When `MonitorSource` lands, record color metadata on `SourceFrame` and normalize once at admission.

---

## 5. Godot-specific constraints

### 5.1 `gl_compatibility` blocks GPU capture interop

Live window textures as playfield backgrounds need shared DXGI/D3D11 handles into Godot. That wants Forward+ (Vulkan on Windows) or a D3D12 RenderingDevice, plus `VK_KHR_external_memory_win32` / similar. GLES will always download to CPU and re-upload. Fine for a 1 Hz refresh. Fatal for 60 Hz 4K.

**Recommendation:** leave `gl_compatibility` until LO-0 hardware is proven (transparency is historically picky). When `WindowSource` textures are actually needed, switch rendering method as a measured milestone, not as a drive-by.

### 5.2 Dedicated overlay window

Today the root window *is* the overlay. Cockpit, Workshop, and playfield are parked. That fights ADR-0010 (session-preserving navigation) and two-monitor Cockpit.

Target shape:

```
Root / Cockpit window     — ordinary Godot UI, not click-through
Overlay Window (monitor 0)— transparent, no-focus, passthrough, exclude-from-capture
Optional playfield window — Snapshot clone only
```

`embed_subwindows=false` already allows this. `IOverlayWindowHost` in the overlay plan is the owner; `DesktopOverlayHost` should attach to a child `Window`, not `GetWindow()`.

### 5.3 Coordinate spaces

`DesktopOverlaySurface` currently scales desktop pixels into the overlay `Control` size (`physical / desktopSize * Size`). ADR-0012/capture plan forbid unqualified `Vector2` across capture / analysis / overlay. Finish `DesktopCoordinateService` before window-source work. Negative monitor origins, per-monitor DPI, and “Snapshot smaller than monitor, top-left, no stretch” are already encoded in the cat’s text-map bind. Promote that rule to a typed transform.

### 5.4 C# / native split

Stay C# for session, analysis, overlay projection. Put Win32/WGC/DXGI in a small native or CsWinRT adapter:

| Option | When |
| --- | --- |
| **CsWinRT + `Microsoft.Windows.CsWin32`** from the Godot C# project | Fastest path for WGC + WinEvents if Godot 4.7 / net10 hosting cooperates |
| **GDExtension (Rust `windows-capture` or C++)** | If CsWinRT + Godot native AOT/dynamic load fights you; also the clean place for DXGI dirty rects |
| **Stay on `ScreenGetImage`** | Only as fallback ImageSource |

Do not P/Invoke DXGI from `Main.cs`.

Useful references to copy, not rewrite: [robmikh/Win32CaptureSample](https://github.com/robmikh/Win32CaptureSample), OBS `libobs-winrt`, WebRTC `wgc_capture_session.cc`, crate `windows-capture`.

---

## 6. Semantic layer: pixels are the last resort

DACK already treats the pixel buffer as visual authority and UIA as evidence. Implement the evidence layer.

**Geometry tier 2 (do this next, before WGC):**

- Top-level windows: `EnumWindows`, `DwmGetWindowAttribute(DWMWA_EXTENDED_FRAME_BOUNDS)` (not `GetWindowRect` — shadows/DPI lie).
- Changes: `SetWinEventHook` for `EVENT_OBJECT_LOCATIONCHANGE`, `SHOW`/`HIDE`, `EVENT_SYSTEM_MOVESIZEEND`, foreground.
- Publish as a separate evidence layer. Never silently rewrite Snapshot region IDs.

That gives “cat perches on the Word chrome” and “retreat when the window moves” with **zero pixels**.

**Widgets:** UI Automation first (`IUIAutomation`). Coverage on Windows is historically ~67–74% of click targets (Hurst 2010, Evans & Wobbrock 2012; restated in TargetFinder 2026). Fill holes with a detector on refresh tiles, not a live 30 Hz YOLO loop.

**TargetFinder** (arXiv:2607.19907, July 2026) is the current desktop-widget detector SOTA: change-gated YOLO, ~10–24 FPS on an M3 Max, beats OmniParser on native desktop. Use it as the *fallback* on dirty Snapshot tiles. Do not make it the world model.

**OCR:** keep lazy, Snapshot-bound, region-ID registered. Never on a live frame. The OCR-Guided Import Revamp remains the text-intake authority.

Identity across refresh: bind to `AutomationId` / HWND / role+name+parent hash, then overlap. Uncertain ladders and routes stay flagged. This is already in the Live Capture Plan; the missing piece is the OS evidence, not another detector.

---

## 7. Research that actually applies to DACK

### Systems

- Microsoft, *Desktop Duplication API* — dirty/move rects, pointer overlay, rotation.
- Microsoft, *New Ways to do Screen Capture* (2019) and `IGraphicsCaptureItemInterop` (1903).
- Kenny Kerr, *High-Performance Window Layering Using the Windows Composition Engine* (2014) — `WS_EX_NOREDIRECTIONBITMAP` + DirectComposition. Godot transparency may or may not hit this path; measure `WS_EX_LAYERED` vs no-redirection on the overlay HWND.
- Godot PR [#88950](https://github.com/godotengine/godot/pull/88950) — `ExcludeFromCapture` → `WDA_EXCLUDEFROMCAPTURE`.
- Godot PR [#65283](https://github.com/godotengine/godot/pull/65283) — per-pixel transparency.

### HCI / “desktop as world”

- Tan, Meyers, Czerwinski, **WinCuts** (CHI 2004, Microsoft Research) — live interactive *regions* of windows. Closest ancestor of “a Word paragraph is a platform.” WinCuts is a compositor relationship, not a bitmap. DACK overlay + frozen map is the Snapshot-safe version of the same idea.
- Agarawala & Balakrishnan, **BumpTop** (2006) — physics desktop. Interaction language, not a capture stack.
- Prefab (Dixon & Fogarty 2010) and Prefab Bubble Cursor (2012) — pixel widget recovery for system-wide pointing. Historical proof that “toys on other apps’ widgets” is an HCI line.

### Screen understanding (planner / refresh only)

- TargetFinder, arXiv:2607.19907 (2026).
- ScreenAI (Baechler et al., 2024).
- ScreenParse / ScreenVLM, arXiv:2602.14276 — dense parse, 316M on-device.
- OmniParser (Lu et al., 2024) — strong on web, weaker on native desktop in TargetFinder’s comparison. Do not pick it as DACK’s desktop detector.
- Screen2AX (2025) — accessibility tree from a screenshot, ~0.2 s. Planner-speed.

### What not to copy

- OmniParser or a VLM every frame.
- DXGI-only on a hybrid laptop.
- Hooking another process’s `IDXGISwapChain::Present` (anti-cheat / stability death).
- Godot `window_set_mouse_passthrough(polygon)` as the overlay hit-test.

---

## 8. Recommended DACK build order

This is ordered to respect existing LO gates and ADR-0016. It is not a new roadmap; it is the research-backed sequence.

### Phase A — prove the overlay (still LO-0)

The docs already say the hardware gate is open. Close it before writing capture code.

On the actual Windows box:

- Twenty minutes of ordinary use: click, type, select, scroll, Alt+Tab, taskbar, UAC, lock/unlock.
- Confirm clicks land in *other processes*, not only in DACK.
- Confirm `ExcludeFromCapture` against `ScreenGetImage` **without** the two-frame hide. If it works, delete the hide.
- Confirm Boss (`Ctrl+Alt+B`) while DACK is unfocusable.
- Mixed DPI and a negative-origin secondary monitor.
- Intel iGPU if that is the machine.

If passthrough fails cross-process, the fix is a Windows adapter that sets `WS_EX_TRANSPARENT` / layered style on the overlay HWND, not more Godot flags.

### Phase B — dedicated overlay `Window` (still presentation)

Move `DesktopOverlayHost` off the root window. Keep Cockpit. This unblocks two-monitor UX and stops overlay mode from being a total UI exile.

### Phase C — geometry tier 2 (no pixels)

`DesktopSignalBroker`: window rects, focus, monitor topology, session lock. Cat can perch/retreat. Overlay still captures nothing. This is the cheapest “live desktop” that will feel real.

### Phase D — `ISourceProvider` for real

| Provider | Backend |
| --- | --- |
| `ImageSource` | Keep (file / existing frame) |
| `MonitorSource` | WGC `CreateForMonitor`, cursor off, borderless, HDR normalized to the analysis contract |
| `WindowSource` | WGC `CreateForWindow` on an explicitly picked HWND |
| `RegionSource` | Crop of either, after picker |

Admission still goes `SourceFrame` → immutable `SnapshotBaseline` → existing analyzer → review. Refresh stays explicit. Run WGC on a worker; never block `_Process`.

Until tiles exist, copy WGC into the current CPU `Image` path. That is already how analysis works.

### Phase E — tiles (ADR-0013) before continuous dirty capture

256 vs 512, half-open rects, copy-on-write clone tiles, one upload per visible tile per frame. Continuous live (tier 4) is undefined without this.

### Phase F — optional continuous experiment (off by default)

DXGI or WGC dirty regions → expand → reanalyze affected tiles → atomic publish. Drop frames rather than mix new pixels with old collision. OCR jobs die with the frame sequence they were born on.

Skip this for 1.0 if A–D ship. Desk Cat does not need it.

---

## 9. What not to do

1. **Do not draw a live desktop texture under the overlay.** That is a 1–2 frame look-behind plus a capture feedback loop. The real desktop is already there.
2. **Do not OCR the live frame.** The plans already forbid it. A VLM planner can look at a downscaled refresh candidate; it is not the 60 Hz loop.
3. **Do not grow `Main.cs` with DXGI.** The file is already the god-object ADR-0011 was written to kill.
4. **Do not treat `ScreenGetImage` + two-frame hide as the product capture stack.** It is a RAD proof of the refresh *policy*.
5. **Do not enable WGC yellow borders** in overlay mode. Request borderless access; if denied, show it in the picker, not on the user’s Word window.
6. **Do not inject input** into Word/Photoshop/Explorer. Ever. Clone-only Bash Text is the product.
7. **Do not assume Godot passthrough is cross-process** until the hardware gate says so.

---

## 10. Suggested acceptance tests (add to the overlay/capture fixtures)

1. Overlay-only session: no desktop `Image` allocated, no Snapshot sidecar written.
2. `ScreenGetImage` / WGC of monitor 0 with overlay active and `ExcludeFromCapture` set: DACK sprites absent. Repeat *without* the two-frame hide.
3. Click-through: Notepad under the overlay receives clicks, selection, and typing. Fail if only DACK-owned windows do.
4. Boss while overlay is unfocusable: all surfaces hidden, passthrough restored, audio stopped, no invisible input sink after crash-restart.
5. Refresh candidate rejected: previous `SnapshotBaseline` id, analysis revision, and cat map unchanged.
6. Window-move signal (once tier 2 exists): cat retreats; no capture, no OCR.
7. 4K refresh: analysis off the game thread; overlay stays at vsync; pointer-to-cat p95 still under 50 ms.
8. Intel 24H2/25H2: no capture feedback loop when the overlay presents.

---

## 11. Sources

**In-repo (authoritative for DACK intent)**

- `docs/adr/ADR-0016-live-overlay-and-semantic-liveness-separation.md`
- `docs/DACK-Live-Desktop-Overlay-Pipeline.md`
- `docs/DACK-Live-Capture-and-Understanding-Plan.md`
- `docs/adr/ADR-0012-snapshot-analysis-clone-state-separation.md`
- `docs/adr/ADR-0013-tile-backed-native-pixel-clone-rendering.md`
- `dack/src/DesktopOverlayHost.cs`
- `dack/src/DesktopOverlaySurface.cs`
- `dack/src/CapturedPageImportModule.cs`
- `dack/src/WindowsGlobalHotkeyService.cs`
- `dack/src/PresentationSafetyService.cs`
- `dack/src/Main.cs` (`EnableDesktopOverlay`, `ProcessLiveSourceRefresh`)
- `dack/project.godot`

**Windows / Godot**

- https://learn.microsoft.com/en-us/windows/win32/direct3ddxgi/desktop-dup-api
- https://learn.microsoft.com/en-us/windows/win32/api/windows.graphics.capture.interop/nn-windows-graphics-capture-interop-igraphicscaptureiteminterop
- https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-setwindowdisplayaffinity
- https://blogs.windows.com/windowsdeveloper/2019/09/16/new-ways-to-do-screen-capture/
- https://github.com/robmikh/Win32CaptureSample
- https://github.com/godotengine/godot/pull/88950
- https://docs.godotengine.org/en/4.3/classes/class_displayserver.html

**Papers**

- Tan, Meyers, Czerwinski. *WinCuts: Manipulating Arbitrary Window Regions…* CHI 2004.
- Agarawala & Balakrishnan. *BumpTop.* 2006.
- Dixon & Fogarty. *Prefab.* 2010.
- Ben Akouche et al. *TargetFinder: Detecting Widgets from Pixels on Desktop Interfaces.* arXiv:2607.19907, 2026.
- Baechler et al. *ScreenAI.* 2024.
- *ScreenParse / ScreenVLM.* arXiv:2602.14276.

---

## 12. Bottom line

DACK’s design already matches the research. The screenshot is a Snapshot, not a renderer. The overlay should stay see-through. The remaining work is Windows-shaped:

1. Prove Godot’s overlay flags on real hardware (especially cross-process passthrough).
2. Stop using the root window as the overlay.
3. Add HWND/WinEvent geometry before any new pixel pipe.
4. Replace `ScreenGetImage` with WGC behind `ISourceProvider` for Refresh/Snapshot only.
5. Tile the clone before anyone turns on continuous dirty capture.
6. Leave `gl_compatibility` until a GPU texture is actually required.

That is the live desktop. It is not a faster PNG.
