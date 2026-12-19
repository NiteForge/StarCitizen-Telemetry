# Star Citizen Telemetry — Setup Guide

This guide explains where to find and enable all **Star Citizen SDK 5.0.0 Game Telemetry** settings in-game so every tab of **STAR CITIZEN TELEMETRY for Playnite** streams live data.

---

## 1. Find Your Game Telemetry Passphrase (Required)

Star Citizen's built-in gRPC Telemetry server runs locally on `127.0.0.1:2942` and requires a **Bearer Passphrase** for authentication.

1. Launch **Star Citizen** (Main Menu or In-Game).
2. Open **Options** (`ESC` → **Options**).
3. Select the **Comms, FOIP, VR & Head Tracking** tab.
4. Scroll to the **Game Telemetry** section:
   - Ensure **Game Telemetry** is **enabled**.
   - Click **Copy Passphrase** (or generate a new passphrase if none is shown yet).
5. Switch to **Playnite**:
   - Open **Main Menu → Add-ons → Extension Settings → Generic → STAR CITIZEN TELEMETRY**.
   - Paste your passphrase into the **Telemetry Passphrase** field (use the **Show** button to verify there are no stray spaces).
   - Keep **Telemetry Host** at `127.0.0.1` and **Telemetry Port** at `2942` (default).
   - Click **Save**.
6. Open the **STAR CITIZEN TELEMETRY** sidebar view in Playnite and click **Connect Telemetry** (or let Auto-Connect handle it automatically when the game starts).

> **Note on regenerating the passphrase:** If you generate a new passphrase in Star Citizen while Playnite is connected, the active stream closes with `UNAUTHENTICATED` (`AUTH FAILED`). Simply paste the new passphrase into Playnite Settings and click **Retry Connect**.

---

## 2. Enable Detailed Performance & Network Telemetry (Optional)

The **Performance & Network** tab (Client FPS, Frame/Main/Render/GPU timings, VRAM usage, Server FPS, Server Hitches, Ping RTT, Packet Loss, Bandwidth In/Out, Shard Name/ID, and Universe Clock) uses Star Citizen's `GameDebugInfo` frame.

By default, Star Citizen only includes `GameDebugInfo` in telemetry frames when `server.game.telemetry.debug.displayinfo` is enabled.

### Option A — In-Game Console (Per Session)
1. Press the **Console key** (`~` on US keyboards, `^` on German keyboards) while in Star Citizen.
2. Enter:
   ```text
   server.game.telemetry.debug.displayinfo 1
   ```
3. Press **Enter**. The **Performance & Network** tab and the top **FPS / SRV / PING / VRAM** badge in Playnite will populate within ~1 second.

### Option B — Persistent via `USER.cfg` (Recommended)
1. Navigate to your Star Citizen `LIVE` folder (for example `C:\Program Files\Roberts Space Industries\StarCitizen\LIVE\`).
2. Open or create a plain text file named **`USER.cfg`**.
3. Add the following line and save:
   ```ini
   server.game.telemetry.debug.displayinfo = 1
   ```
4. Restart Star Citizen — detailed performance and network metrics will now stream automatically in every session.

---

## 3. Configure Star Citizen Install Folder (Maintenance Tools)

The **Flight Log & Tools** tab includes quick actions for **Backup `actionmaps.xml`**, **Screenshots**, **Log Backups**, and **View `Game.log`**.

- By default, the plugin **auto-detects** your Star Citizen `LIVE` installation directory from your Playnite library.
- If you have a custom installation path (e.g., PTU/EPTU or a separate drive), open **Playnite → Add-ons → Extension Settings → Generic → STAR CITIZEN TELEMETRY** and set the **Star Citizen LIVE Folder Override** path manually (e.g., `D:\StarCitizen\LIVE`).

---

## 4. Using Quick Ship Actions (Telemetry Write API)

Quick Ship Actions (`Lights`, `Landing Gear`, `VTOL`, `Coupled / Dec.`, `Doors`, `SCM / Stealth Mode`) execute directly in Star Citizen via the official `TriggerGameAction` gRPC endpoint.

- You must be **in-game** and **seated in a vehicle** for ship actions to execute (`MAP_INACTIVE` means the corresponding control map is not currently active, e.g., you are on foot).
- Actions are temporarily blocked (`FILTERED`) during cutscenes, menus, or when incapacitated.
- Click **Inspect** in the **Weapons & Controls** card to query Star Citizen's live `ListTriggerableActions` endpoint and see every action currently supported by your game client.

---

## 5. Troubleshooting

| Status / Symptom | Cause | Fix |
| :--- | :--- | :--- |
| **WAITING FOR GAME (`UNAVAILABLE`)** | Star Citizen is not running yet, or Game Telemetry is not enabled / has no passphrase yet. | Start Star Citizen and verify Game Telemetry is enabled in **Options → Comms, FOIP, VR & Head Tracking**. |
| **AUTH FAILED (`UNAUTHENTICATED`)** | Missing, mistyped, or regenerated passphrase. | Copy the current passphrase again from Star Citizen and save it in Playnite Settings, then click **Retry Connect**. |
| **RATE LIMITED (`RESOURCE_EXHAUSTED`)** | Multiple failed passphrase attempts triggered Star Citizen's 1-second cooldown. | Verify your passphrase in Settings; the plugin automatically retries after a short backoff. |
| **Performance & Network tab shows `—`** | `server.game.telemetry.debug.displayinfo` is off. | Enable `server.game.telemetry.debug.displayinfo = 1` via console or `USER.cfg` (see Section 2). |
| **Annunciators / IFCS / Weapons show no data** | Player is on foot or in the main menu. | Enter a ship or ground vehicle seat — vehicle, annunciator, IFCS, and weapons frames stream whenever you control a vehicle. |
| **Flight Log is empty** | Sessions shorter than 10 seconds without ship or aUEC data are skipped. | Play for at least 10 seconds in-game (auto-checkpoints save every 30s) or click **Save Flight Now** in the **Flight Log & Tools** tab. |
