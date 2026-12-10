<div align="center">
  <img src="assets/logo.png" alt="ETS2 Discord Presence Emblem" width="88" height="88" />
  <h1>ETS2 Discord Presence</h1>
  <p><strong>Share your Euro Truck Simulator 2 journeys automatically on Discord.</strong><br/>Live freight routes, Coaches passenger trips, country flag covers, European telemetry map, trip logbook, OBS overlay, and 13 official ETS2 cover themes — in a single portable Windows executable.</p>

  <p>
    <a href="https://github.com/JesusCenMon/ETS2-Discord-Presence/releases/latest/download/ETS2DiscordPresence.exe">
      <img src="https://img.shields.io/github/v/release/JesusCenMon/ETS2-Discord-Presence?style=for-the-badge&logo=github&color=7baee0&label=Download" alt="Latest Release" />
    </a>
    <img src="https://img.shields.io/badge/Windows-10%20%2F%2011%20x64-151923?style=for-the-badge&logo=windows" alt="Windows 10/11 x64" />
    <img src="https://img.shields.io/badge/.NET%2010-WebView2-151923?style=for-the-badge&logo=dotnet" alt=".NET 10 WebView2" />
    <a href="https://github.com/JesusCenMon/ETS2-Discord-Presence/actions/workflows/ci.yml">
      <img src="https://img.shields.io/github/actions/workflow/status/JesusCenMon/ETS2-Discord-Presence/ci.yml?style=for-the-badge&label=Windows%20CI" alt="Windows CI" />
    </a>
    <a href="LICENSE">
      <img src="https://img.shields.io/badge/License-MIT-3e6b58?style=for-the-badge" alt="MIT License" />
    </a>
  </p>

  <p>
    <strong>English</strong> · <a href="docs/README.es.md">Español</a>
    &nbsp;|&nbsp;
    <a href="https://github.com/JesusCenMon/ETS2-Discord-Presence/releases/latest"><strong>Download ETS2DiscordPresence.exe</strong></a>
    &nbsp;·&nbsp;
    <a href="#screenshots">Screenshots</a>
    &nbsp;·&nbsp;
    <a href="#features">Features</a>
    &nbsp;·&nbsp;
    <a href="#security--smartscreen">Security &amp; SmartScreen</a>
    &nbsp;·&nbsp;
    <a href="#build-from-source">Build</a>
  </p>
</div>

<br/>

<p align="center">
  <img src="assets/screenshots/home.png" alt="ETS2 Discord Presence — Home Dashboard with Nordic Horizons Backdrop" width="100%" />
</p>

---

## Why ETS2 Discord Presence?

- **100% Automatic Discord Connection** — Ships with its public Discord Application ID (`1568840287428808846`) built in. Open Discord Desktop and **ETS2**, and Rich Presence goes live automatically over local IPC with zero manual setup.
- **Native ETS2 1.50+ Game-Style Interface** — Modeled directly after Euro Truck Simulator 2's modern flat desktop UI: persistent Top Status Bar, full-width open menu background scene, crisp angular cards (`2px` corners) with accent strips, Route Advisor progress bars, DRIVE-style primary control, and Bottom Navigation Dock — zero mobile/glassmorphism clutter. Minimizes cleanly to the Windows tray and suspends WebView2 while driving.
- **13 Official ETS2 Cover Themes** — **Nordic Horizons** is embedded offline inside the `.exe` as default, alongside locally cached official key artwork for *Iceland*, *Isle of Ireland*, *Coaches*, *Greece*, *West Balkans*, *Iberia*, *Road to the Black Sea*, *Beyond the Baltic Sea*, *Italia*, *Vive la France!*, *Scandinavia*, and *Special Transport* — each shifting the backdrop, frosted glass atmosphere, and accent color across the app.
- **Freight Deliveries & Coaches Support** — Automatically reads live telemetry via [RenCloud scs-sdk-plugin](https://github.com/RenCloud/scs-sdk-plugin/releases/tag/V.1.12.1) and bundled `coach-telemetry.dll`: cargo, origin → destination, remaining distance, ETA, speed, fuel, truck/coach model, and localized country/flag covers.
- **Interactive European Map & Trip Analytics** — Pan/zoom `<canvas>` map showing live truck position and planned destination, searchable trip logbook with CSV export, and 14-day distance & route analytics.
- **Custom 4-Phase Status Editor** — Fine-tune Discord top and bottom lines independently for *Free Roam*, *Freight Delivery*, *Coach Route*, and *Paused*, with clickable variables, *Normal / Streamer / Discreet* privacy modes, and instant **EN / ES** language switching.

---

## Screenshots

<table>
  <tr>
    <td width="50%">
      <strong>13 Official ETS2 Themes Gallery</strong><br/>
      <img src="assets/screenshots/themes.png" alt="ETS2 Official Themes Gallery" />
    </td>
    <td width="50%">
      <strong>Trip Journal &amp; Analytics</strong><br/>
      <img src="assets/screenshots/trip-journal.png" alt="Trip Journal and Logbook" />
    </td>
  </tr>
  <tr>
    <td width="50%">
      <strong>4-Phase Status Editor &amp; Live Evaluator</strong><br/>
      <img src="assets/screenshots/status-editor.png" alt="Status Editor and Live Discord Card Preview" />
    </td>
    <td width="50%">
      <strong>Example Country &amp; Coach Discord Artwork</strong><br/><br/>
      <table>
        <tr>
          <td><img src="assets/discord/countries/no-en.jpg" alt="Norway Truck Cover" width="120" /><br/><sub>Norway · Freight</sub></td>
          <td><img src="assets/discord/countries/es-en.jpg" alt="Spain Truck Cover" width="120" /><br/><sub>Spain · Freight</sub></td>
          <td><img src="assets/discord/coaches/fr-en.jpg" alt="France Coach Cover" width="120" /><br/><sub>France · Coach</sub></td>
        </tr>
      </table>
      <sub>Country and coach covers follow a unified frame with automatic offline fallback checks. Switch between English (`en`) and Spanish (`es`) artwork independently from Discord settings.</sub>
    </td>
  </tr>
</table>

---

## Features

| Area | Capabilities |
| --- | --- |
| **Discord Rich Presence** | Automatic IPC connection, country/flag covers, *Normal*, *Streamer (No city)* and *Discreet ("Playing Euro Truck Simulator 2")* modes, timed pauses (`15m` / `1h`), `Hide Destination` privacy hotkey |
| **Telemetry & Game Screens** | Freight cargo, passenger Coach routes, nearby cities & country border estimation, optional Windows local OCR detection for World Map and Photo Mode |
| **Live Trip & Map** | Interactive HiDPI `<canvas>` Europe map with zoom/pan, live truck dot, destination line, speed, fuel, rest stop timer, and revenue |
| **Trip Journal & Analytics** | Searchable multi-driver logbook, notes/tags/favorites, 30-day Trash recovery, CSV export, and 14-day distance bar chart & top routes |
| **OBS Overlay** | Loopback `127.0.0.1` OBS Studio Browser Source with customizable route, distance, font, scale, alignment, opacity, and corner radius |
| **Storage & Backups** | Instant toggle between `%LOCALAPPDATA%` / `%APPDATA%` and adjacent Portable Mode (`ETS2PresenceData`), verified `.ets2backup` archives with rollback snapshots |

---

## Quick Start

1. Download **`ETS2DiscordPresence.exe`** from the [**Latest Release**](https://github.com/JesusCenMon/ETS2-Discord-Presence/releases/latest).
2. Run **`ETS2DiscordPresence.exe`** (single portable binary — no `.NET` installer or manual Discord setup needed).
3. Launch **Discord Desktop** (ensure *User Settings → Activity Privacy → Share my detected activity* is enabled) and open **Euro Truck Simulator 2**.
4. When closing the main window, the app minimizes cleanly to the **Windows system tray** and suspends WebView2 while you drive.

| Requirement | Supported environment |
| --- | --- |
| OS | Windows 10 (2004+) or Windows 11, 64-bit |
| Runtime | Microsoft Edge WebView2 (preinstalled on modern Windows 10/11) |
| Game | Euro Truck Simulator 2 on Steam, Windows 64-bit |
| Discord | Desktop client running on the same Windows session |

---

## Security & SmartScreen

- **Local-only telemetry:** All shared memory reading, trip logging, replay recordings, and optional screen OCR happen strictly on your PC. Nothing is uploaded.
- **Checksums:** Every release includes [`SHA256SUMS.txt`](https://github.com/JesusCenMon/ETS2-Discord-Presence/releases/latest) to verify binary integrity:
  ```powershell
  Get-FileHash .\ETS2DiscordPresence.exe -Algorithm SHA256
  ```
- **Code signing policy:** Free open-source code signing policy with [SignPath.io](https://signpath.io/) / [SignPath Foundation](https://signpath.org/) is documented in [`SECURITY.md`](SECURITY.md). Until a signed certificate is attached to a release, Windows SmartScreen may prompt **"Windows protected your PC"** on newly published builds.

---

## Build from Source

Requires Windows and the **.NET 10 SDK**:

```powershell
git clone https://github.com/JesusCenMon/ETS2-Discord-Presence.git
cd ETS2-Discord-Presence
dotnet test tests/Ets2DiscordPresence.Tests/Ets2DiscordPresence.Tests.csproj -c Release
./scripts/build-release.ps1 -Tag v1.2.0
```

Outputs a self-contained single-file executable under `dist/standalone/ETS2DiscordPresence.exe`, verifies embedded resources via `--self-test --diagnostics-json`, and writes the SHA-256 digest.

---

## Latest release · v1.2.0

- **Refined Desktop Companion UX with ETS2 Identity:** Replaced the heavy bottom console dock with a unified `44px` top navigation bar (`Home`, `Live Trip`, `Trip Journal`, `Status Editor`, `Themes` + compact `Settings`, `FAQ`, `Help`, `About`, `EN/ES`, `Tray`, `Quit` controls), lighter typography weights, Sentence-case labels, `1px` hairline surfaces, `5px` subtle corners, and `Bahnschrift` tabular road numerals with dimmed units.
- **Cleaner Home & Faster Workflows:** Eliminated duplicate status badges into a single top connection pill, added clickable Home cards (`Current session` → Live Trip, Discord card → Status Editor, Logbook → Trip Journal, Theme chip → Themes), introduced a slim floating Demo bar when active, sleek toggle switches across Quick Controls/Status Editor/Settings, floating map controls on Live Trip, Quick vs Custom tabs in Status Editor, and offline/cached filtering in Themes.
- See [`CHANGELOG.md`](CHANGELOG.md) for the full version history.

---

## Credits & Legal

Created by **[JesusCenMon](https://github.com/JesusCenMon)** under the [MIT License](LICENSE). Includes [RenCloud's scs-sdk-plugin V.1.12.1](https://github.com/RenCloud/scs-sdk-plugin/releases/tag/V.1.12.1), SCS SDK components, city coordinates via [Koenvh1](https://github.com/Koenvh1/ETS2-City-Coordinate-Retriever) & [Trucker Mudgeon](https://github.com/truckermudgeon/truckermudgeon.github.io), and country flags from [Flagpedia](https://flagpedia.net/download). See [`docs/THIRD_PARTY_NOTICES.md`](docs/THIRD_PARTY_NOTICES.md).

Euro Truck Simulator 2, SCS Software, Steam, and Discord are trademarks of their respective owners. This community tool is unaffiliated with SCS Software, Valve, Microsoft, or Discord.
