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
  - Redesigned the Sidebar into a widescreen **Glass-Cockpit MFD Flight Deck** (`MaxWidth=1520`) with gradient accent header, live session timer, VRAM telemetry, 3-column bento layout (Pilot & Bio-Telemetry, Ship MFD with 4-tile HUD & `PWR/ENG/SHLD/WPN/COOL` annunciators, Weapons & Countermeasures + state-aware Quick Ship Actions), rounded capsule progress bars, 4 Flight Log KPI tiles, and live colored RSI system status cards.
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
