# Security, Privacy & Code Signing Policy

## Privacy Policy

**ETS2 Discord Presence** does **not** collect, transmit, store remotely, or share any personal user data, analytics, or telemetry:

- All settings, trip journals, recorded replays, and cached DLC theme artwork are stored strictly locally on your device under `%LOCALAPPDATA%\ETS2DiscordPresence` (or adjacent `ETS2PresenceData` when Portable Mode is enabled).
- The application only communicates with Discord's local IPC pipe (`\\.\pipe\discord-ipc-*`), optional local loopback OBS Browser Source (`127.0.0.1`), and public static CDN hosts (`shared.akamai.steamstatic.com`, `store.akamai.steamstatic.com`, `shared.fastly.steamstatic.com`) when fetching selected ETS2 DLC cover artwork.

## Code Signing Policy

Free code signing is provided by [SignPath.io](https://signpath.io/), using a certificate from the [SignPath Foundation](https://signpath.org/).

- **Committers and Reviewers:** `JesusCenMon` (sole maintainer).
- **Approvers:** `JesusCenMon`.
- Signed release artifacts are built reproducibly from source in this public repository via automated GitHub Actions workflows.

## Local-Only Telemetry & Security Controls

- **Telemetry reading:** ETS2 shared memory (`RenCloud scs-sdk-plugin V.1.12.1` + `coach-telemetry.dll`) is read strictly on the local Windows machine.
- **Screen recognition (optional):** World Map and Photo Mode detection runs exclusively via Windows local OCR (`Windows.Media.Ocr`) in memory; no screenshots are ever uploaded or saved.
- **Embedded WebView2 UI Server:** Binds strictly to loopback `127.0.0.1` on an ephemeral port and requires a per-session cryptographic `X-ETS2-Token` on every `/api/*` endpoint.
- **Domain allowlist:** DLC theme artwork downloads enforce HTTPS without credentials and restrict hosts to official Steam static artwork CDNs (`shared.akamai.steamstatic.com`, `store.akamai.steamstatic.com`, `shared.fastly.steamstatic.com`).

## Windows SmartScreen & Checksum Verification

If Windows SmartScreen warns on a newly downloaded unsigned build, verify the exact binary digest against the published `SHA256SUMS.txt` asset in the release:

```powershell
Get-FileHash .\ETS2DiscordPresence.exe -Algorithm SHA256
```

## Reporting a Vulnerability

Use [GitHub's private vulnerability reporting](https://github.com/JesusCenMon/ETS2-Discord-Presence/security/advisories/new). Include the affected version, steps to reproduce, and expected impact, without posting personal paths or sensitive files publicly. For regular UI or telemetry compatibility issues, please use the [bug report form](https://github.com/JesusCenMon/ETS2-Discord-Presence/issues/new/choose).

## En español

Informa cualquier vulnerabilidad de seguridad de forma privada mediante el enlace superior. No se recopila ni transmite telemetría ni datos de conducción fuera del equipo local. Toda actualización de firma de código gestionada con SignPath.io / SignPath Foundation y los hashes publicados en `SHA256SUMS.txt` permiten verificar la integridad exacta de `ETS2DiscordPresence.exe`.
