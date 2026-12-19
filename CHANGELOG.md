# Changelog

All notable changes to the STAR CITIZEN TELEMETRY plugin for Playnite will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

---

## [Unreleased]

---

## [1.0.1] - 2026-12-19

### Removed
- Removed redundant RSI Server Status button from Playnite's Top Panel (live RSI Server Status remains available directly in the **Flight Log & Tools** sidebar tab).

---

## [1.0.0] - 2026-12-19

### Added
- **Official Star Citizen SDK 5.0.0 Telemetry API Integration (100% `sc.game.telemetry.v1` Coverage)**:
  - Integrated official `sc/game/telemetry/v1/api.proto` and `types.proto` compiled via `Grpc.Tools` + `Google.Protobuf` + `Grpc.Core` for `.NET Framework 4.6.2`.
  - Implemented `TelemetryService` with local gRPC streaming (`127.0.0.1:2942`), `authorization: Bearer <passphrase>` authentication, exponential backoff reconnect, and UI-throttled (`4 Hz`) snapshots.
  - Added **Penumbra-Harmonized 3-Tab MFD Flight Deck** with fixed `#00CCCC` pill navigation inside the Hero Header and live major-alert badge:
    - **Flight Deck Tab**: Top 3-column bento (**Pilot & Bio-Telemetry** with handle, aUEC wallet & session delta, star-map location hierarchy, seat name, jurisdiction, Armistice/CrimeStat/Intoxication badges, vitals, local gravity/pressure/radiation, tracked contract with countdown timer; **Ship MFD** with master mode + spooling state, Speed/Altitude/Heading/G-Force + VSI/Atmo Density/Peak G/Boost Output, Hydrogen & Quantum fuel, Shields with per-face quadrant readout, Hull integrity, all 9 power subsystems, Gear/VTOL/Transformation/Lights/Doors/Boost/Turret NVG, Quantum Travel with Spool & Calibration bars; **Weapons Summary & Quick Ship Actions** via Write API `TriggerGameAction` & `ListTriggerableActions`) plus bottom 2-column **Systems & Avionics** deck (10-indicator Cockpit Annunciator Warning Panel, all 19 IFCS & Flight Settings, Individual Weapons Loadout + 8 Fire-Control Settings, Force Feedback & Haptics with stick-shaker stall warning, and Live Telemetry Events Feed).
    - **Performance & Network Tab**: Client FPS, Frame/Main/Render/GPU timings, VRAM usage, Server FPS/Min/Max frame time & hitch count, Shard ID/name, Universe Clock, frame sequence, Ping RTT, Packet Loss %, and Bandwidth In/Out.
    - **Flight Log & Tools Tab**: Automated persistent flight logging (`flight_sessions.json` + `FlightLog.md`) with live recording banner, 4 Lifetime KPIs, chronological session history, live RSI Server Status, and Maintenance & Verse Tools (Shader Cache Cleaner, `actionmaps.xml` Backup, Screenshots, Log Backups, `Game.log`, Erkul, SC-Trade Tools, Patch Notes).
  - Added step-by-step Star Citizen setup & troubleshooting guide ([docs/SETUP-GUIDE.md](docs/SETUP-GUIDE.md)).
  - Added secure passphrase input (masked `PasswordBox` with Show toggle and ASCII/length validation) and auto-detected Star Citizen install directory with optional override in plugin settings.

### Changed
- Renamed plugin, assembly, and repository from **Star Citizen Companion** (`Playnite-StarCitizen-Companion`) to **Star Citizen Telemetry** (`Playnite-StarCitizen-Telemetry`) while keeping the same Playnite extension GUID (`24a1d01b-6c77-42d6-a16a-428e6216e5be`) so existing settings and flight logs are preserved.
- Excluded `PlayniteSDK` runtime assets in `StarCitizenTelemetry.csproj` and stripped non-Windows gRPC native binaries during `.pext` packaging.
- Replaced hardcoded `J:\StarCitizen\LIVE` fallback with dynamic Playnite library lookup (`ResolveStarCitizenInstallDir`).
- Updated PlayniteSDK dependency to `6.18.0`.

### Fixed
- Fixed `RsiStatusService` returning `Status unknown` by replacing broken regex parsing with typed JSON deserialization (`Playnite.SDK.Data.Serialization`) and initializing the `HttpClient` User-Agent header once.

### Removed
- Removed legacy external log-parser (`SCLogMateBridge.cs`) and `Microsoft.Data.Sqlite` dependency in favor of native Star Citizen SDK 5.0.0 Telemetry API streaming.

## [0.1.0] - 2026-10-02

### Added
- Initial Playnite plugin with RSI Server Status top panel, Sidebar view, Maintenance tools, and CI/CD workflows.
