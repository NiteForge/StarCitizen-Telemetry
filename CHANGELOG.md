# Changelog

All notable changes to the STAR CITIZEN TELEMETRY plugin for Playnite will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

---

## [Unreleased]

### Added
- **Official Star Citizen SDK 5.0.0 Telemetry API Integration**:
  - Added official `sc/game/telemetry/v1/api.proto` and `types.proto` definitions compiled via `Grpc.Tools` + `Google.Protobuf` + `Grpc.Core` for `.NET Framework 4.6.2`.
  - Implemented `TelemetryService` with local gRPC streaming (`127.0.0.1:2942`), `authorization: Bearer <passphrase>` authentication, exponential backoff reconnect, and UI-throttled (`4 Hz`) snapshots.
  - Added **Live Flight Deck** in the Playnite Sidebar displaying Pilot & Character info (handle, aUEC balance & session delta, star-map location hierarchy, jurisdiction, CrimeStat, vitals, tracked contract) and Ship & Flight Instruments (vessel, master mode, speed, altitude/heading, G-force, hydrogen/quantum fuel, shields, hull integrity, gear/lights/doors/boost, quantum travel ETA).
  - Added **Quick Ship Actions** powered by the Telemetry Write API (`TriggerGameAction` & `ListTriggerableActions`) for toggling lights, landing gear, VTOL, doors, master modes, and IFCS coupling.
  - **100% `sc.game.telemetry.v1` API Coverage & Penumbra-Harmonized 3-Tab MFD Layout**:
    - **Fixed Penumbra Pill Navigation Bar**: Sticky `#00CCCC` / translucent Penumbra-styled pill tabs inside the Hero Header (no clipping on scroll) with live major-alert badge.
    - **Flight Deck Tab**: Top 3-column bento (Pilot & Bio-Telemetry with seat/intoxication/gravity/pressure/radiation/contract countdown, Ship MFD with master mode spooling, VSI/Atmo/Peak G/Boost Output, per-face shields, all 9 power subsystems, Gear/VTOL/Transform/Lights/Doors/Boost/Turret NVG, Quantum Spool & Calibration bars, and Weapons Summary + Quick Ship Actions) plus bottom 2-column Avionics Deck (10-indicator Cockpit Annunciator Warning Panel, all 19 IFCS & Flight Settings, Individual Weapons Loadout + 8 Fire-Control Settings, Force Feedback & Haptics with stick-shaker stall warning, and Live Telemetry Events Feed).
    - **Performance & Network Tab**: Client FPS, Frame/Main/Render/GPU timings, VRAM usage, Server FPS/Min/Max frame time & hitch count, Shard ID/name, Universe Clock, frame sequence, Ping RTT, Packet Loss %, and Bandwidth In/Out.
    - **Flight Log & Tools Tab**: Live active flight recording, 4 Lifetime KPIs, chronological flight history (`flight_sessions.json` + `FlightLog.md`), live RSI Server Status, and Maintenance & Verse Tools.
  - Added structured persistent Flight Log (`flight_sessions.json` + `FlightLog.md`) with lifetime flight statistics and chronological session history.
  - Added secure passphrase input (masked `PasswordBox` with Show toggle and ASCII/length validation) and auto-detected Star Citizen install directory with optional override in plugin settings.

### Changed
- Renamed plugin, assembly, and repository from **Star Citizen Companion** (`Playnite-StarCitizen-Companion`) to **Star Citizen Telemetry** (`Playnite-StarCitizen-Telemetry`) while keeping the same Playnite extension GUID (`24a1d01b-6c77-42d6-a16a-428e6216e5be`) so existing settings and flight logs are preserved.
- Excluded `PlayniteSDK` runtime assets in `StarCitizenTelemetry.csproj` and stripped non-Windows gRPC native binaries during `.pext` packaging.
- Replaced hardcoded `J:\StarCitizen\LIVE` fallback with dynamic Playnite library lookup (`ResolveStarCitizenInstallDir`).

### Fixed
- Fixed `RsiStatusService` returning `Status unknown` by replacing broken regex parsing (`s*` instead of `\s*`) with typed JSON deserialization (`Playnite.SDK.Data.Serialization`) and initializing the `HttpClient` User-Agent header once.

### Removed
- Removed legacy external log-parser (`SCLogMateBridge.cs`) and `Microsoft.Data.Sqlite` dependency in favor of native Star Citizen SDK 5.0.0 Telemetry API streaming.

## [1.0.0] - 2026-10-06

### Changed
- Production release 1.0.0 milestone.
- Modernized and optimized flight debriefing storage, sidebar widgets, and telemetry handlers.
- Updated PlayniteSDK dependency to 6.18.0.
- Synchronized package release with playnite.goover.dev ecosystem.

## [0.1.0] - 2026-10-02

### Added
- Initial Playnite Companion plugin with RSI Server Status top panel, Sidebar view, Maintenance tools, and CI/CD workflows.
