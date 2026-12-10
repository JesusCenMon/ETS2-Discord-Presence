# Changelog

[Español](docs/CHANGELOG.es.md) · [Back to the project](README.md)

## v1.2.0 · 2026-12-10

- **Lightweight Desktop-Native ETS2 Design:** Refined all 50 visual and UX details across the entire app — replacing the bulky bottom dock with a unified `44px` top navigation bar, lighter font weights, Sentence-case labels, `1px` hairline borders, subtle `5px` radius, `4px` Route Advisor progress bars, cockpit graphite neutrals (`#14171c`), calibrated ETS2 amber (`#eab338`), and `Bahnschrift` tabular numerals with dimmed units.
- **Streamlined Navigation & Workflows:** Consolidated redundant status badges into a single top connection pill, made Home cards direct shortcuts to Live Trip / Status Editor / Trip Journal / Themes, moved active demo controls into a slim floating bar, replaced bulky checkboxes with sleek toggle switches, added floating map controls & fuel/rest warning colors on Live Trip, separated Quick Mode vs Custom Templates in Status Editor, and added offline/cached filtering + crisp checkmark indicators in Themes.

## v1.1.0 · 2026-12-10

- **Authentic ETS2 1.50+ UI Language:** Redesigned the entire interface to feel native to modern Euro Truck Simulator 2 rather than a rounded glassmorphism app: Top Status Bar with live connection chip and quick controls, full-width open menu background scene on Home, flat angular cards (`2px` corners) with accent bars, DRIVE-style main control button, Route Advisor telemetry strip, and Bottom Navigation Dock (`Alt+1..5`).
- **ETS2 Trucking Accent Palettes:** Switched Nordic Horizons to classic ETS2 amber (`#f0a828`) over dark Nordic steel and sharpened per-theme color identities across all 13 official SCS expansion backgrounds.

## v1.0.1 · 2026-12-09

- **Cleaner Navigation & Less Clutter:** Renamed **DLC Themes** to **Themes**, removed the **Replays** tab and inline recorder controls from the UI, streamlined Home actions & overview stats, and collapsed custom template inputs cleanly in Status Editor until enabled.
- **Visibly Expressive Themes:** Increased backdrop clarity (`brightness(0.76)`), added per-theme frosted glass atmospheric tinting (`--tint-rgb`) across the scrim, sidebar, topbar, and panels, and strengthened accent contrast so switching between Nordic Horizons, Iceland, Coaches, Iberia, Greece, and other covers transforms the whole client immediately.

## v1.0.0 · 2026-12-09

- **WebView2 Client Migration:** Replaced the legacy WinForms interface with an embedded Microsoft Edge WebView2 shell (`PerMonitorV2` HiDPI, DWM dark titlebar `#0b0d12`, loopback HTTP+SSE `UiServer` with session token, and `TrySuspendAsync()` when minimized to tray).
- **Sober Dark Glass Interface:** Translucent dark panels (`backdrop-filter: blur`), `1px` hairline borders, flat solid controls, zero neon gradients, and official SCS Software ETS2 DLC cover backgrounds.
- **13 Official ETS2 DLC Cover Themes:** Bundled **Nordic Horizons** offline inside the executable as default, plus 12 downloadable and locally cached official expansion covers (*Iceland*, *Isle of Ireland*, *Coaches*, *Greece*, *West Balkans*, *Iberia*, *Road to the Black Sea*, *Beyond the Baltic Sea*, *Italia*, *Vive la France!*, *Scandinavia*, and *Special Transport*) with per-DLC accent palettes.
- **100% Automatic Discord Connection:** Built-in public Discord Application ID (`1568840287428808846`) connects immediately via local IPC with no manual Developer Portal steps.
- **English-First + Instant `EN / ES` Switch:** English is the primary default interface language, with one-click switching to Spanish (`ES`) across UI, tray menu, FAQ, Help, About, and Status Editor.
- **Interactive Canvas Telemetry & Replay Inspector:** Pan/zoom European map rendered directly in HTML5 HiDPI `<canvas>` with live truck location, destination beacon, replay route playback, speed graph, and 14-day analytics.
- **4-Phase Custom Status Editor:** Customize top/bottom lines separately for *Free Roam*, *Freight Delivery*, *Coach Route*, and *Paused*, with clickable tokens, EN/ES presets, middot empty-segment collapsing, and a real-time C# evaluator preview.
- **New Geometric Vector Emblem:** Created `assets/logo.png` and multi-resolution `assets/ets2-presence.ico` replacing the legacy icon and AI README banner.

## v0.9.2 · 2026-11-24

- Fix country artwork being replaced with generic vehicle artwork after an inconclusive network check. Timeouts, rate limits, proxy/server errors and unsupported HEAD requests retain the requested country artwork.
- Only explicit 404/410 responses select fallback artwork. Inconclusive checks retry after 30 seconds.
- Republish the country artwork when a previously missing image recovers.
- Add isolated HTTP regression tests without contacting Discord or reading a live game session. Manual confirmation in the user's session remains pending.

## v0.9.1 · 2026-11-23

- Preserve the established visual style while simplifying Home, reducing large headings and hiding the redundant trip strip on Home/Trip.
- Add explicit demo/replay notices and distinguish prepared, sent and acknowledged Discord activity.
- Protect unsaved Settings edits during navigation and exit with inline keep/discard/save choices; continue to the originally requested destination after saving.
- Add per-section undo, an unsaved-change count, native-theme restart guidance and inline save/startup errors.
- Group less frequent actions under Advanced options; settings search expands the relevant group automatically.
- Add a Journal detail pane, cell tooltips, clearer selection and selection-generation checks against asynchronous refresh.
- Keep replay transport outside the scrolling content and label playing, paused and finished states explicitly.
- Use buffered surfaces, grouped shell layout, unchanged-Home layout checks, short interaction deferral and scroll preservation.
- Make notice/footer layouts adapt to narrow windows and 200% text; retain maximized state after tray restoration.
- Add layout diagnostics and presentation/UI regression checks. Includes the unpublished v0.9.0 foundation below.

See [the 50-point refinement checklist](docs/QUALITY-0.9.1.md). Live game recognition and mixed-monitor DPI still require manual validation; automated fixtures do not establish universal latency guarantees.

## v0.9.0 · 2026-11-23

- Add bounded local navigation timings (cold/warm budgets), queue-stall monitoring and a review-before-save diagnostic report. No automatic upload or route/player/screenshot data is included.
- Prefetch up to 32 recording headers while idle, cancel prefetch on navigation and cache validated metadata.
- Filter/sort large Journals in cancellable background work with virtual cells. Persist filters, sort, selection and scroll in a separate local view-state file.
- Prepare replay graph bitmaps on a worker using immutable snapshots, cancelling superseded renders. Cursor drawing remains lightweight.
- Defer scheduled backup scanning/copying and retention cleanup. Skip hidden vehicle/dashboard rendering and shrink the artwork cache when minimized.
- Add inline Help with connection status, screen scan result/time, performance report, country/coach artwork preview and update controls.
- Confirm screen matches across two observations, tolerate transient misses and expire stale matches. Capture/OCR processing resumes off the UI thread; the photo reticle can work without OCR.
- Check activity artwork availability with bounded retry caching and use generic vehicle artwork when country artwork is unavailable.
- Extend interface/table text controls to 200%, normalize spacing and headings, retain native focus/contrast and reduced-motion behavior, and add recovery actions to empty states.
- Keep verified in-app downloads, previous-executable recovery and desktop Discord reconnection; expose update actions in Settings and Help.

Validation and practical limits are documented in [QUALITY-0.9.0.md](docs/QUALITY-0.9.0.md). Automated fixtures do not replace checking the detector in a live ETS2 session or testing actual mixed-DPI monitors.

## v0.8.8 · 2026-11-21

- Fix remaining delays when opening Settings and switching its tabs.
- Batch layout throughout each incoming control tree and release drawing once the page is ready.
- Prepare Settings styles before attaching native controls and skip repeated width/height measurements.
- Open the requested Settings section directly.
- Replace full-page movement with an atomic page update, retaining sidebar and button animations.
- Batch Trip resizing and reuse its rendered values when navigating with unchanged data.
- Restore keyboard focus after the drawing batch completes.

A visible-window local benchmark measured Settings opening at about 0.4–0.6 seconds, down from 3.3 seconds. Prepared settings tabs painted in approximately 16–30 ms. First Trip display measured 280 ms after fixing a separate resize cascade, with subsequent visits around 20 ms. Timings depend on hardware and content.

## v0.8.7 · 2026-11-21

- Retained Journal and Replays pages preserve selection, filters, scroll position and focus.
- Settings now opens inside the main window. Unvisited settings sections defer native control creation and layout.
- Page transitions use a short movement of the incoming page, replacing full-page bitmap captures.
- Journal cells are provided on demand. Unchanged data skips rebuilding rows, filters and statistics.
- Recording metadata is cached by file size and modification time. Search is delayed briefly while typing.
- Replay loading runs in the background, reports progress and supports cancellation.
- Replay rows, action menus, empty/error states and keyboard feedback are clearer.
- Artwork thumbnails have a bounded cache. Map drawing omits off-screen/subpixel segments, city lookup uses a spatial range, and labels try non-overlapping positions.
- Replay graphs preserve per-pixel extrema and redraw only the cursor strip during playback.
- Narrow settings layouts, large text, resize scheduling and shared animation resource reuse were improved.

Validation used a local 1,800-trip fixture, both interface languages, dark/light themes, 150% text, a narrow window, and 120 consecutive section changes per UI run. Warm Journal returns measured 24–27 ms in the final local benchmark, compared with 342–373 ms before. These timings describe this fixture and machine. Testing during a live ETS2 session and across monitors with different display scales remains pending.

## v0.8.6 · 2026-11-20

### Dashboard and navigation

- Home puts the current route and available distance, arrival, speed and fuel metrics first.
- The Current Trip bar remains visible in Journal, Replays and Settings and opens the Trip page.
- Trip brings the route and progress forward and hides metric tiles without data.
- Journal details, comparisons and replay playback open inside the main window.
- Replay recordings use two-line rows and include a favorites filter.

### Appearance and accessibility

- Shared graphite surfaces, warm text and configurable amber, blue and green accents.
- Rounded action buttons, animated setting switches and a text-size slider.
- Compact Settings search with keyboard focus and highlighted matches.
- Shared navigation, progress and state animations that respect reduced motion.
- Short status messages for settings, recording and marker actions.

### English and Spanish

- Fresh settings choose Spanish on Spanish-language Windows and English on other Windows languages.
- Interface and Discord activity language remain independently selectable.
- English project documentation, a Spanish guide and bilingual contribution templates.

### Changes since the last public release, v0.8.1

- Refined country artwork for truck and coach presence.
- Background loading for the recording library.
- Improved experimental photo recognition, including the controller viewfinder.
- Immediate publishing requests after a confirmed activity change.

### Validation and known limits

The release build and automated tests are checked during packaging. Visual checks use local demonstration data. Live Discord display, actual driving, mixed-DPI monitor transitions and experimental map/photo detection still need coverage across player setups.

## Earlier releases

See the [Spanish release history](docs/CHANGELOG.es.md) for v0.8.5 through earlier versions and the [GitHub releases](https://github.com/JesusCenMon/ETS2-Discord-Presence/releases) for previously published downloads.
