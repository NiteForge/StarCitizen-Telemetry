# STAR CITIZEN TELEMETRY for Playnite

[![GitHub release (latest by date)](https://img.shields.io/github/v/release/gOOvER/Playnite-StarCitizen-Telemetry?style=flat-square)](https://github.com/gOOvER/Playnite-StarCitizen-Telemetry/releases)
[![Website](https://img.shields.io/badge/playnite.goover.dev-Showcase%20%26%20Downloads-ea8024?style=flat-square&logo=googlechrome&logoColor=white)](https://playnite.goover.dev)
[![SDK 5.0.0](https://img.shields.io/badge/Star%20Citizen%20SDK-5.0.0%20Telemetry%20API-4fc3f7?style=flat-square)](https://developers.robertsspaceindustries.com/sc/sdk/5.0.0/telemetry/)
[![License: AGPL-3.0](https://img.shields.io/badge/License-AGPL--3.0-blue.svg?style=flat-square)](LICENSE)
[![Support](https://img.shields.io/badge/Support-donate.goover.dev-ff69b4?style=flat-square&logo=ko-fi&logoColor=white)](https://donate.goover.dev)
[![Discord](https://img.shields.io/badge/Discord-Join%20Community-5865F2?style=flat-square&logo=discord&logoColor=white)](https://dsc.gg/goover)

A Playnite generic plugin powered by the official **RSI Star Citizen SDK 5.0.0 Telemetry API** (`gRPC` on `127.0.0.1:2942`). Stream live flight instruments, character vitals, aUEC balance, location hierarchy, and tracked contracts directly into Playnite — with automated flight logging, Write-API Quick Ship Actions, live RSI Server Status, and maintenance tools.

[Official Showcase & Downloads](https://playnite.goover.dev/) | [GitHub Repository](https://github.com/gOOvER/Playnite-StarCitizen-Telemetry) | [Issue Tracker](https://github.com/gOOvER/Playnite-StarCitizen-Telemetry/issues) | [Contributors](CONTRIBUTORS.md) | [Discord](https://dsc.gg/goover)

---

## Features

- **Official Star Citizen SDK 5.0.0 Telemetry API (Local gRPC)**:
  - Connects directly to Star Citizen's built-in local gRPC telemetry server (`127.0.0.1:2942`) with `Bearer` passphrase authentication — no external log scrapers required.
  - Auto-connects on Playnite or game launch with exponential backoff and clean reconnect handling.
- **4-Tab Glass-Cockpit MFD Flight Deck (100% `sc.game.telemetry.v1` Coverage)**:
  - **Flight Deck**: Pilot & Bio-Telemetry (handle, aUEC wallet & session delta, star-map location hierarchy, seat name, jurisdiction, Armistice/CrimeStat/Intoxication badges, vitals + gravity/pressure/radiation, tracked contract with deadline countdown), Ship MFD (vessel, Master Mode + spooling state, Speed/Altitude/Heading/G-Force + VSI/Atmo Density/Peak G/Boost Output, Hydrogen & Quantum fuel, Shields with per-face quadrant readout, Hull integrity, all 9 power subsystems, Gear/VTOL/Transformation/Lights/Doors/Boost/Turret NVG, Quantum Travel with Spool & Calibration bars), and Weapons Summary + Quick Ship Actions.
  - **Systems & Avionics**: Full 10-indicator Cockpit Annunciator Warning Panel (`PWR`, `WPN`, `THR`, `SHLD`, `COOL`, `QDRV`, `RADR`, `PROX`, `HIT`, `MISL` with live Hero Alert banner), all 19 IFCS & Flight Control settings, individual Weapons Loadout list + 8 Fire-Control settings, Force Feedback & Haptics (angular/linear axes, gunfire recoil, stick-shaker stall warning), and a Live Discrete Events Feed.
  - **Performance & Network**: Client FPS, Frame/Main/Render/GPU timings, VRAM budget, Server FPS/Min/Max frame time & hitches, Shard ID/Name, Universe Clock, Ping RTT, Packet Loss %, and Bandwidth In/Out.
  - **Flight Log & Tools**: Automated session logging (`flight_sessions.json` + `FlightLog.md`), 4 Lifetime KPIs, live RSI Server Status, and Maintenance & Verse Tools.
- **Quick Ship Actions (Telemetry Write API)**:
  - Trigger direct in-game vehicle actions from Playnite (Lights, Landing Gear, VTOL, Lock/Unlock/Open/Close Doors, Master Modes, Coupled/Decoupled) plus an action inspector powered by `ListTriggerableActions`.
- **Automatic Flight Log & Lifetime Stats**:
  - Automatically records every session to `flight_sessions.json` and `FlightLog.md` (ships flown, duration, aUEC delta, peak speed & max G, visited locations, tracked contracts, deaths/downed count).
- **Live RSI Server Status & Maintenance Tools**:
  - Top-panel RSI Server Status indicator (Platform, Persistent Universe, Arena Commander).
  - 1-click Shader Cache Cleaner, timestamped `actionmaps.xml` Controls Backup, Screenshots/Log Backups/`Game.log` shortcuts, and quick links to Erkul, SC-Trade Tools, and CIG Patch Notes.

---

## Telemetry Setup (1 Minute)

1. Launch **Star Citizen** and open **Options → Comms, FOIP, VR & Head Tracking**.
2. Copy your **Game Telemetry Passphrase**.
3. In Playnite, open **Settings → Extensions → STAR CITIZEN TELEMETRY**, paste the passphrase, and click **Save**.
4. Open the **STAR CITIZEN TELEMETRY** sidebar view — live telemetry connects automatically!

> **License & Compliance Notice:** This plugin uses the official Star Citizen SDK 5.0.0 Telemetry API strictly in a **non-commercial**, **local-only** manner in accordance with the Cloud Imperium Games Star Citizen Developer Terms and Licence.

---

## Installation

1. Download the latest `.pext` package from the [Releases](https://github.com/gOOvER/Playnite-StarCitizen-Telemetry/releases) page.
2. Double-click the `.pext` file to install it into Playnite.
3. Restart Playnite.

---

## Building from Source

```powershell
.\build.ps1 -Configuration Release
```

---

## Support & Donate

If you enjoy this plugin and want to support my ongoing development, feel free to support me:

[![Support](https://img.shields.io/badge/Support-donate.goover.dev-ff69b4?style=for-the-badge&logo=ko-fi&logoColor=white)](https://donate.goover.dev)
[![Discord](https://img.shields.io/badge/Discord-Join%20Community-5865F2?style=for-the-badge&logo=discord&logoColor=white)](https://dsc.gg/goover)

Direct link: [https://donate.goover.dev](https://donate.goover.dev)

---

## License

This project is licensed under the **GNU Affero General Public License v3.0 (AGPL-3.0)**. See [LICENSE](LICENSE) for details.
