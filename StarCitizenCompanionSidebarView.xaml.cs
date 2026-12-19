using Playnite.SDK;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace StarCitizenCompanion
{
    public partial class StarCitizenCompanionSidebarView : UserControl
    {
        private readonly IPlayniteAPI _api;
        private readonly StarCitizenCompanionSettingsViewModel _settings;
        private readonly TelemetryService _telemetry;

        private static readonly Brush GreenBrush = CreateFrozenBrush("#4ade80");
        private static readonly Brush AmberBrush = CreateFrozenBrush("#fbbf24");
        private static readonly Brush RedBrush = CreateFrozenBrush("#f87171");
        private static readonly Brush CyanBrush = CreateFrozenBrush("#38bdf8");
        private static readonly Brush PurpleBrush = CreateFrozenBrush("#c084fc");
        private static readonly Brush GrayBrush = CreateFrozenBrush("#64748b");

        private static readonly Brush IndOnBg = CreateFrozenBrush("#102c22");
        private static readonly Brush IndOnBorder = CreateFrozenBrush("#22c55e");
        private static readonly Brush IndOffBg = CreateFrozenBrush("#141c29");
        private static readonly Brush IndOffBorder = CreateFrozenBrush("#263348");

        private static readonly Brush ActionActiveBg = CreateFrozenBrush("#10324a");
        private static readonly Brush ActionActiveBorder = CreateFrozenBrush("#38bdf8");
        private static readonly Brush ActionDefaultBg = CreateFrozenBrush("#1a2434");
        private static readonly Brush ActionDefaultBorder = CreateFrozenBrush("#2d3e56");

        private static Brush CreateFrozenBrush(string hex)
        {
            var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            b.Freeze();
            return b;
        }

        public StarCitizenCompanionSidebarView(
            IPlayniteAPI api,
            StarCitizenCompanionSettingsViewModel settings,
            TelemetryService telemetry)
        {
            InitializeComponent();
            _api = api;
            _settings = settings;
            _telemetry = telemetry;

            Loaded += OnLoaded;
            Unloaded += OnUnloaded;
        }

        private async void OnLoaded(object sender, RoutedEventArgs e)
        {
            _telemetry.ConnectionStateChanged += OnTelemetryConnectionStateChanged;
            _telemetry.SnapshotUpdated += OnTelemetrySnapshotUpdated;
            _telemetry.SessionCheckpointed += OnTelemetrySessionUpdated;
            _telemetry.SessionCompleted += OnTelemetrySessionUpdated;

            CardQuickActions.Visibility = _settings.Settings.EnableQuickActions ? Visibility.Visible : Visibility.Collapsed;

            ApplyConnectionState(_telemetry.ConnectionState, _telemetry.StatusMessage);
            if (_telemetry.LatestSnapshot != null)
            {
                ApplySnapshot(_telemetry.LatestSnapshot);
            }

            LoadFlightLogHistory();
            await LoadRsiStatusAsync();
        }

        private void OnUnloaded(object sender, RoutedEventArgs e)
        {
            _telemetry.ConnectionStateChanged -= OnTelemetryConnectionStateChanged;
            _telemetry.SnapshotUpdated -= OnTelemetrySnapshotUpdated;
            _telemetry.SessionCheckpointed -= OnTelemetrySessionUpdated;
            _telemetry.SessionCompleted -= OnTelemetrySessionUpdated;
        }

        private void OnTelemetryConnectionStateChanged(TelemetryConnectionState state, string message)
        {
            Dispatcher.BeginInvoke(new Action(() => ApplyConnectionState(state, message)));
        }

        private void OnTelemetrySnapshotUpdated(TelemetrySnapshot snap)
        {
            Dispatcher.BeginInvoke(new Action(() => ApplySnapshot(snap)));
        }

        private void OnTelemetrySessionUpdated(FlightSessionRecord record)
        {
            Dispatcher.BeginInvoke(new Action(LoadFlightLogHistory));
        }

        private void ApplyConnectionState(TelemetryConnectionState state, string message)
        {
            TxtTelemetrySubStatus.Text = message ?? string.Empty;

            switch (state)
            {
                case TelemetryConnectionState.Connected:
                    DotTelemetryStatus.Fill = GreenBrush;
                    TxtTelemetryStatus.Text = "LIVE TELEMETRY";
                    BtnToggleConnect.Content = "Disconnect";
                    break;
                case TelemetryConnectionState.Connecting:
                case TelemetryConnectionState.Unavailable:
                    DotTelemetryStatus.Fill = AmberBrush;
                    TxtTelemetryStatus.Text = "WAITING FOR GAME";
                    BtnToggleConnect.Content = "Disconnect";
                    break;
                case TelemetryConnectionState.AuthFailed:
                    DotTelemetryStatus.Fill = RedBrush;
                    TxtTelemetryStatus.Text = "AUTH FAILED";
                    BtnToggleConnect.Content = "Retry Connect";
                    break;
                case TelemetryConnectionState.RateLimited:
                    DotTelemetryStatus.Fill = RedBrush;
                    TxtTelemetryStatus.Text = "RATE LIMITED";
                    BtnToggleConnect.Content = "Disconnect";
                    break;
                default:
                    DotTelemetryStatus.Fill = GrayBrush;
                    TxtTelemetryStatus.Text = "DISCONNECTED";
                    TxtGameStateBadge.Text = "OFFLINE";
                    BdrPerfBadge.Visibility = Visibility.Collapsed;
                    BdrSessionTimer.Visibility = Visibility.Collapsed;
                    BtnToggleConnect.Content = "Connect Telemetry";
                    break;
            }
        }

        private void ApplySnapshot(TelemetrySnapshot s)
        {
            if (s == null) return;

            var shardSuffix = !string.IsNullOrWhiteSpace(s.ShardName) ? $" · {s.ShardName}" : string.Empty;
            TxtGameStateBadge.Text = (s.GameState ?? "ONLINE").ToUpperInvariant() + shardSuffix;

            if (s.SessionDuration.TotalSeconds > 0)
            {
                BdrSessionTimer.Visibility = Visibility.Visible;
                TxtSessionTimer.Text = $"SESSION {(int)s.SessionDuration.TotalHours:D2}:{s.SessionDuration.Minutes:D2}:{s.SessionDuration.Seconds:D2}";

                var active = _telemetry.GetActiveSessionPreview();
                if (active != null)
                {
                    BdrActiveFlight.Visibility = Visibility.Visible;
                    var ship = !string.IsNullOrWhiteSpace(active.PrimaryShip) ? active.PrimaryShip : "On Foot";
                    TxtActiveFlightHeader.Text = $"RECORDING LIVE — {ship} ({(int)active.Duration.TotalHours:D2}:{active.Duration.Minutes:D2}:{active.Duration.Seconds:D2})";
                    var loc = !string.IsNullOrWhiteSpace(active.LastLocation) ? $" · {active.LastLocation}" : string.Empty;
                    TxtActiveFlightDetails.Text = $"Peak {active.PeakSpeedMs:N0} m/s · {active.PeakGForce:F1} G · Deaths: {active.Deaths}{loc}";
                    TxtActiveFlightDelta.Text = active.HasUecData
                        ? (active.UecDelta >= 0 ? $"+{active.UecDelta:N0} aUEC" : $"{active.UecDelta:N0} aUEC")
                        : "—";
                    TxtActiveFlightDelta.Foreground = !active.HasUecData ? GrayBrush : (active.UecDelta >= 0 ? GreenBrush : RedBrush);
                }
            }
            else
            {
                BdrSessionTimer.Visibility = Visibility.Collapsed;
                BdrActiveFlight.Visibility = Visibility.Collapsed;
            }

            if (s.ClientFps.HasValue)
            {
                BdrPerfBadge.Visibility = Visibility.Visible;
                var srv = s.ServerFps.HasValue ? $"{s.ServerFps.Value:F0}" : "—";
                var ping = s.PingMs.HasValue ? $"{s.PingMs.Value:F0}ms" : "—";
                var vram = (s.VramUsedMb.HasValue && s.VramBudgetMb.HasValue && s.VramBudgetMb.Value > 0)
                    ? $" | VRAM {s.VramUsedMb.Value / 1024.0:F1}/{s.VramBudgetMb.Value / 1024.0:F1}G"
                    : string.Empty;
                TxtPerfBadge.Text = $"FPS {s.ClientFps.Value:F0} | SRV {srv} | {ping}{vram}";
            }
            else
            {
                BdrPerfBadge.Visibility = Visibility.Collapsed;
            }

            // Pilot & Bio-Telemetry
            if (s.HasActor)
            {
                TxtPlayerHandle.Text = !string.IsNullOrWhiteSpace(s.PlayerName) ? s.PlayerName : "Local Pilot";
                TxtWalletBalance.Text = s.UecBalance > 0 ? $"{s.UecBalance:N0} aUEC" : "— aUEC";

                if (s.SessionUecDelta.HasValue)
                {
                    var d = s.SessionUecDelta.Value;
                    TxtSessionDelta.Text = d >= 0 ? $"+{d:N0}" : $"{d:N0}";
                    TxtSessionDelta.Foreground = d >= 0 ? GreenBrush : RedBrush;
                }
                else
                {
                    TxtSessionDelta.Text = "—";
                    TxtSessionDelta.Foreground = GrayBrush;
                }

                TxtLocationPath.Text = !string.IsNullOrWhiteSpace(s.LocationPath)
                    ? s.LocationPath + (s.ArmisticeZone ? " (Armistice)" : string.Empty)
                    : "Deep Space / Unknown Location";

                var modeText = s.Locomotion;
                if (!string.IsNullOrWhiteSpace(s.CrewRole)) modeText += $" ({s.CrewRole})";
                if (!string.IsNullOrWhiteSpace(s.OperatorMode)) modeText += $" · {s.OperatorMode}";
                TxtLocomotion.Text = modeText;

                TxtJurisdiction.Text = !string.IsNullOrWhiteSpace(s.Jurisdiction) ? s.Jurisdiction : "Unmonitored";
                TxtCrimeStat.Text = $"CS {s.CrimeStat}";
                TxtCrimeStat.Foreground = s.CrimeStat > 0 ? RedBrush : GreenBrush;

                BarHealth.Value = s.HealthPct; TxtHealthPct.Text = $"{s.HealthPct:F0}%";
                BarOxygen.Value = s.OxygenPct; TxtOxygenPct.Text = $"{s.OxygenPct:F0}%";
                BarHunger.Value = s.HungerPct; TxtHungerPct.Text = $"{s.HungerPct:F0}%";
                BarThirst.Value = s.ThirstPct; TxtThirstPct.Text = $"{s.ThirstPct:F0}%";

                var atmo = s.BreathableAtmosphere ? "Breathable" : "Suit Req.";
                TxtVitalsExtra.Text = $"HR {s.HeartRate:F0} BPM · Body {s.BodyTempC:F1}°C · Ext {s.ExternalTempC:F1}°C ({atmo})";

                if (!string.IsNullOrWhiteSpace(s.TrackedContractTitle))
                {
                    BdrContract.Visibility = Visibility.Visible;
                    TxtContractTitle.Text = s.TrackedContractTitle +
                        (s.TrackedContractTotal > 0 ? $" ({s.TrackedContractCompleted}/{s.TrackedContractTotal})" : string.Empty);
                    TxtContractObjective.Text = !string.IsNullOrWhiteSpace(s.TrackedContractObjective)
                        ? s.TrackedContractObjective
                        : (string.IsNullOrWhiteSpace(s.TrackedContractGiver) ? "Active Contract" : $"Giver: {s.TrackedContractGiver}");
                }
                else
                {
                    BdrContract.Visibility = Visibility.Collapsed;
                }
            }

            // Ship MFD & Flight Instruments
            if (s.HasVehicle)
            {
                TxtVehicleName.Text = s.VehicleName;
                TxtVehicleSub.Text = string.IsNullOrWhiteSpace(s.VehicleManufacturer)
                    ? s.VehicleType
                    : $"{s.VehicleManufacturer} · {s.VehicleType}" + (s.IsLanded ? " · Landed" : " · In Flight");

                var mm = !string.IsNullOrWhiteSpace(s.MasterMode) ? s.MasterMode : "ACTIVE";
                TxtMasterMode.Text = mm;
                if (mm == "NAV") { TxtMasterMode.Foreground = CyanBrush; BdrMasterMode.BorderBrush = CyanBrush; }
                else if (mm == "STEALTH") { TxtMasterMode.Foreground = PurpleBrush; BdrMasterMode.BorderBrush = PurpleBrush; }
                else { TxtMasterMode.Foreground = AmberBrush; BdrMasterMode.BorderBrush = AmberBrush; }

                TxtSpeed.Text = $"{s.SpeedMs:N0} m/s";
                TxtAltitude.Text = s.AltitudeM.HasValue ? $"{s.AltitudeM.Value:N0} m" : $"{s.RadarAltitudeM:N0} m";
                TxtHeading.Text = $"{s.HeadingDeg:F0}°";
                TxtGForce.Text = s.CurrentG.HasValue ? $"{s.CurrentG.Value:F1} G" : "— G";

                BarHydrogen.Value = s.HydrogenFuelPct; TxtHydrogenPct.Text = $"{s.HydrogenFuelPct:F0}%";
                BarQuantum.Value = s.QuantumFuelPct ?? 0; TxtQuantumPct.Text = s.QuantumFuelPct.HasValue ? $"{s.QuantumFuelPct.Value:F0}%" : "N/A";
                BarShields.Value = s.ShieldLevelPct ?? 0; TxtShieldsPct.Text = s.ShieldLevelPct.HasValue ? $"{s.ShieldLevelPct.Value:F0}%" : "N/A";
                BarHull.Value = s.HullHealthPct ?? 0; TxtHullPct.Text = s.HullHealthPct.HasValue ? $"{s.HullHealthPct.Value:F0}%" : "N/A";

                SetPowerIndicator(IndPwr, TxtIndPwr, s.HasPowerState && s.PowerPlantsOn);
                SetPowerIndicator(IndEng, TxtIndEng, s.HasPowerState && s.EnginesOn);
                SetPowerIndicator(IndShld, TxtIndShld, s.HasPowerState && s.ShieldsPowerOn);
                SetPowerIndicator(IndWpn, TxtIndWpn, s.HasPowerState && s.WeaponsPowerOn);
                SetPowerIndicator(IndCool, TxtIndCool, s.HasPowerState && s.CoolersOn);

                TxtGearState.Text = !string.IsNullOrWhiteSpace(s.LandingGearState) ? $"Gear: {s.LandingGearState}" : "Gear: —";
                TxtLightsState.Text = s.LightsEnabled ? "Lights: On" : "Lights: Off";
                TxtDoorsState.Text = !string.IsNullOrWhiteSpace(s.DoorsOpenState) ? $"Doors: {s.DoorsOpenState} ({s.DoorsLockState})" : "Doors: —";
                TxtBoostState.Text = s.BoostEngaged ? $"Boost: ACTIVE ({s.BoostReservesPct:F0}%)" : $"Boost: {s.BoostReservesPct:F0}%";

                // State-aware action buttons
                BtnActLights.Content = s.LightsEnabled ? "Lights: ON" : "Lights: OFF";
                BtnActLights.Background = s.LightsEnabled ? ActionActiveBg : ActionDefaultBg;
                BtnActLights.BorderBrush = s.LightsEnabled ? ActionActiveBorder : ActionDefaultBorder;

                var gearDown = string.Equals(s.LandingGearState, "Down", StringComparison.OrdinalIgnoreCase);
                BtnActGear.Content = gearDown ? "Gear: DOWN" : "Landing Gear";
                BtnActGear.Background = gearDown ? ActionActiveBg : ActionDefaultBg;
                BtnActGear.BorderBrush = gearDown ? ActionActiveBorder : ActionDefaultBorder;

                if (!string.IsNullOrWhiteSpace(s.QuantumState) && s.QuantumState != "Off" && s.QuantumState != "Idle")
                {
                    BdrQuantum.Visibility = Visibility.Visible;
                    TxtQuantumStatus.Text = $"QUANTUM DRIVE — {s.QuantumState.ToUpperInvariant()}";
                    var parts = new List<string>();
                    if (!string.IsNullOrWhiteSpace(s.QuantumDestination)) parts.Add(s.QuantumDestination);
                    if (s.QuantumRemainingKm.HasValue) parts.Add($"{s.QuantumRemainingKm.Value:N0} km");
                    if (s.QuantumEtaSeconds.HasValue) parts.Add($"ETA {s.QuantumEtaSeconds.Value:F0}s");
                    TxtQuantumDetails.Text = parts.Count > 0 ? string.Join(" · ", parts) : "Spooling quantum drive...";
                }
                else
                {
                    BdrQuantum.Visibility = Visibility.Collapsed;
                }
            }
            else
            {
                TxtVehicleName.Text = "Not piloting a vehicle";
                TxtVehicleSub.Text = "Enter a ship or ground vehicle to stream live flight instruments.";
                TxtMasterMode.Text = "ON FOOT";
                TxtMasterMode.Foreground = GrayBrush;
                BdrMasterMode.BorderBrush = GrayBrush;
                TxtSpeed.Text = "— m/s"; TxtAltitude.Text = "— m"; TxtHeading.Text = "—°"; TxtGForce.Text = "— G";
                BarHydrogen.Value = 0; TxtHydrogenPct.Text = "—";
                BarQuantum.Value = 0; TxtQuantumPct.Text = "—";
                BarShields.Value = 0; TxtShieldsPct.Text = "—";
                BarHull.Value = 0; TxtHullPct.Text = "—";
                SetPowerIndicator(IndPwr, TxtIndPwr, false);
                SetPowerIndicator(IndEng, TxtIndEng, false);
                SetPowerIndicator(IndShld, TxtIndShld, false);
                SetPowerIndicator(IndWpn, TxtIndWpn, false);
                SetPowerIndicator(IndCool, TxtIndCool, false);
                BdrQuantum.Visibility = Visibility.Collapsed;
            }

            // Weapons & Countermeasures
            if (s.HasWeapons)
            {
                TxtWeaponsPreset.Text = !string.IsNullOrWhiteSpace(s.WeaponPresetName) ? s.WeaponPresetName : "Active";
                TxtWeaponsReady.Text = $"{s.WeaponsReadyCount} / {s.WeaponsTotalCount} Weapons Ready";
                TxtDecoys.Text = s.DecoyCount.HasValue ? $"DECOY: {s.DecoyCount.Value}" : "DECOY: —";
                TxtNoise.Text = s.NoiseCount.HasValue ? $"NOISE: {s.NoiseCount.Value}" : "NOISE: —";
            }
            else
            {
                TxtWeaponsPreset.Text = "Standby";
                TxtWeaponsReady.Text = "No weapon controls";
                TxtDecoys.Text = "DECOY: —";
                TxtNoise.Text = "NOISE: —";
            }
        }

        private static void SetPowerIndicator(Border border, TextBlock label, bool isOn)
        {
            border.Background = isOn ? IndOnBg : IndOffBg;
            border.BorderBrush = isOn ? IndOnBorder : IndOffBorder;
            label.Foreground = isOn ? GreenBrush : GrayBrush;
        }

        private void LoadFlightLogHistory()
        {
            var sessions = FlightLogStorage.LoadSessions(_settings.Plugin.GetPluginUserDataPath());
            if (sessions.Count == 0)
            {
                TxtKpiFlights.Text = "0";
                TxtKpiTime.Text = "0h 0m";
                TxtKpiUec.Text = "0";
                TxtKpiSpeed.Text = "0 m/s";
                TxtFlightLogEmpty.Visibility = Visibility.Visible;
                LstFlightSessions.ItemsSource = null;
                return;
            }

            TxtFlightLogEmpty.Visibility = Visibility.Collapsed;
            var totalTime = TimeSpan.FromSeconds(sessions.Sum(x => x.DurationSeconds));
            var netUec = sessions.Where(x => x.HasUecData).Sum(x => x.UecDelta);
            var maxSpeed = sessions.Max(x => x.PeakSpeedMs);

            TxtKpiFlights.Text = sessions.Count.ToString();
            TxtKpiTime.Text = $"{(int)totalTime.TotalHours}h {totalTime.Minutes}m";
            TxtKpiUec.Text = netUec >= 0 ? $"+{netUec:N0}" : $"{netUec:N0}";
            TxtKpiUec.Foreground = netUec >= 0 ? AmberBrush : RedBrush;
            TxtKpiSpeed.Text = $"{maxSpeed:N0} m/s";

            var rows = sessions.Take(8).Select(s =>
            {
                var dateStr = s.EndTimeUtc.ToLocalTime().ToString("dd.MM.yyyy HH:mm");
                var dur = $"{(int)s.Duration.TotalHours:D2}h {s.Duration.Minutes:D2}m";
                var ship = !string.IsNullOrWhiteSpace(s.PrimaryShip) ? s.PrimaryShip : "On Foot / Unknown";
                var loc = !string.IsNullOrWhiteSpace(s.LastLocation) ? $" · {s.LastLocation}" : string.Empty;
                var deltaText = s.HasUecData ? (s.UecDelta >= 0 ? $"+{s.UecDelta:N0} aUEC" : $"{s.UecDelta:N0} aUEC") : "—";
                var brush = !s.HasUecData ? GrayBrush : (s.UecDelta >= 0 ? GreenBrush : RedBrush);

                return new FlightSessionRow
                {
                    HeaderText = $"{dateStr} — {ship} ({dur})",
                    DetailsText = $"Peak {s.PeakSpeedMs:N0} m/s · {s.PeakGForce:F1} G · Deaths: {s.Deaths}{loc}",
                    DeltaText = deltaText,
                    DeltaBrush = brush
                };
            }).ToList();

            LstFlightSessions.ItemsSource = rows;
        }

        private void BtnToggleConnect_Click(object sender, RoutedEventArgs e)
        {
            if (_telemetry.ConnectionState == TelemetryConnectionState.Disconnected ||
                _telemetry.ConnectionState == TelemetryConnectionState.AuthFailed)
            {
                _telemetry.ConfigureAndStart(
                    _settings.Settings.TelemetryHost,
                    _settings.Settings.TelemetryPort,
                    _settings.Settings.TelemetryPassphrase);
            }
            else
            {
                _telemetry.Stop();
            }
        }

        private async void BtnQuickAction_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is string actionName)
            {
                TxtActionFeedback.Text = $"Sending '{actionName}'...";
                var result = await _telemetry.TriggerActionAsync(actionName);
                TxtActionFeedback.Text = result.Success
                    ? $"Executed '{actionName}' ({result.Status})."
                    : $"Action '{actionName}' failed: {result.Message}";
                TxtActionFeedback.Foreground = result.Success ? GreenBrush : AmberBrush;
            }
        }

        private async void BtnListActions_Click(object sender, RoutedEventArgs e)
        {
            var actions = await _telemetry.ListTriggerableActionsAsync();
            if (actions.Count == 0)
            {
                _api.Dialogs.ShowMessage(
                    "No triggerable actions returned. Make sure Star Citizen is running and Telemetry is connected.",
                    "Star Citizen Telemetry Actions",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                return;
            }

            var preview = string.Join("\n", actions.Take(40).Select(a => $"• [{a.Category}] {a.ActionName}" + (a.Holdable ? " (holdable)" : "")));
            if (actions.Count > 40)
            {
                preview += $"\n... and {actions.Count - 40} more actions.";
            }

            _api.Dialogs.ShowMessage(
                $"Available Telemetry Write-API Actions ({actions.Count} total):\n\n{preview}",
                "Star Citizen Telemetry Actions",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }

        private void BtnSaveFlightNow_Click(object sender, RoutedEventArgs e)
        {
            var saved = _telemetry.FinalizeActiveSessionIfMeaningful("Star Citizen");
            if (saved != null)
            {
                LoadFlightLogHistory();
                TxtActionFeedback.Text = $"Flight saved to Flight Log ({saved.PrimaryShip}, {(int)saved.Duration.TotalMinutes}m).";
                TxtActionFeedback.Foreground = GreenBrush;
            }
            else
            {
                _api.Dialogs.ShowMessage(
                    "No active flight data to save yet. Connect telemetry while in-game first.",
                    "Flight Log",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
        }

        private void BtnOpenFlightLog_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var logPath = FlightLogStorage.GetFlightLogPath(_settings.Plugin.GetPluginUserDataPath());
                if (!File.Exists(logPath))
                {
                    File.WriteAllText(logPath, "# Star Citizen Flight Log (Playnite Companion)\n\n*No flight reports recorded yet.*\n", Encoding.UTF8);
                }
                Process.Start(new ProcessStartInfo(logPath) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                _api.Dialogs.ShowErrorMessage("Failed to open FlightLog.md: " + ex.Message, "Flight Log Error");
            }
        }

        private async Task LoadRsiStatusAsync()
        {
            TxtRsiStatus.Text = "Checking RSI server status...";
            LstRsiSystems.ItemsSource = null;

            try
            {
                var status = await RsiStatusService.GetStatusAsync(true);
                TxtRsiStatus.Text = status.GetStatusText();
                TxtRsiStatus.Foreground = status.SummaryStatus == RsiSystemStatus.Operational
                    ? GreenBrush
                    : (status.SummaryStatus == RsiSystemStatus.Degraded ? AmberBrush : RedBrush);

                LstRsiSystems.ItemsSource = status.Systems.Select(s => new RsiSystemRow
                {
                    Name = s.Name,
                    StatusText = s.Status.ToString().ToUpperInvariant(),
                    StatusBrush = s.Status == RsiSystemStatus.Operational
                        ? GreenBrush
                        : (s.Status == RsiSystemStatus.Degraded ? AmberBrush : RedBrush)
                }).ToList();
            }
            catch (Exception ex)
            {
                TxtRsiStatus.Text = "Failed to load RSI server status: " + ex.Message;
                TxtRsiStatus.Foreground = RedBrush;
            }
        }

        private async void BtnRefreshStatus_Click(object sender, RoutedEventArgs e)
        {
            await LoadRsiStatusAsync();
            LoadFlightLogHistory();
        }

        private string GetInstallDir() => _settings.Plugin.ResolveStarCitizenInstallDir();

        private void BtnOpenRsiStatus_Click(object sender, RoutedEventArgs e)
            => Process.Start(new ProcessStartInfo("https://status.robertsspaceindustries.com/") { UseShellExecute = true });

        private void BtnClearShader_Click(object sender, RoutedEventArgs e)
        {
            var count = GameMaintenance.ClearShaderCache();
            _api.Dialogs.ShowMessage($"Shader cache cleared ({count} items deleted).", "Star Citizen Maintenance", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void BtnBackupKeybinds_Click(object sender, RoutedEventArgs e)
        {
            var ok = GameMaintenance.BackupActionMaps(GetInstallDir());
            _api.Dialogs.ShowMessage(
                ok ? "actionmaps.xml backed up successfully!" : "actionmaps.xml not found. Check your Star Citizen LIVE folder in Settings.",
                "Star Citizen Backup",
                MessageBoxButton.OK,
                ok ? MessageBoxImage.Information : MessageBoxImage.Warning);
        }

        private void BtnOpenScreenshots_Click(object sender, RoutedEventArgs e) => GameMaintenance.OpenScreenshotsFolder(GetInstallDir());
        private void BtnOpenLogBackups_Click(object sender, RoutedEventArgs e) => GameMaintenance.OpenLogBackupsFolder(GetInstallDir());
        private void BtnOpenGameLog_Click(object sender, RoutedEventArgs e) => GameMaintenance.OpenGameLog(GetInstallDir());
        private void BtnOpenSettings_Click(object sender, RoutedEventArgs e) => _api.MainView.OpenPluginSettings(_settings.Plugin.Id);
        private void BtnOpenErkul_Click(object sender, RoutedEventArgs e) => Process.Start(new ProcessStartInfo("https://www.erkul.games/live/calculator") { UseShellExecute = true });
        private void BtnOpenSCTrade_Click(object sender, RoutedEventArgs e) => Process.Start(new ProcessStartInfo("https://sc-trade.tools/") { UseShellExecute = true });
        private void BtnOpenCommLink_Click(object sender, RoutedEventArgs e) => Process.Start(new ProcessStartInfo("https://robertsspaceindustries.com/comm-link") { UseShellExecute = true });
        private void BtnOpenSdkDocs_Click(object sender, RoutedEventArgs e) => Process.Start(new ProcessStartInfo("https://developers.robertsspaceindustries.com/sc/sdk/5.0.0/telemetry/") { UseShellExecute = true });

        private class FlightSessionRow
        {
            public string HeaderText { get; set; }
            public string DetailsText { get; set; }
            public string DeltaText { get; set; }
            public Brush DeltaBrush { get; set; }
        }

        private class RsiSystemRow
        {
            public string Name { get; set; }
            public string StatusText { get; set; }
            public Brush StatusBrush { get; set; }
        }
    }
}
