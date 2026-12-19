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

namespace StarCitizenTelemetry
{
    public partial class StarCitizenTelemetrySidebarView : UserControl
    {
        private readonly IPlayniteAPI _api;
        private readonly StarCitizenTelemetrySettingsViewModel _settings;
        private readonly TelemetryService _telemetry;

        private static readonly Brush GreenBrush = CreateFrozenBrush("#78ffa0");
        private static readonly Brush AmberBrush = CreateFrozenBrush("#fbbf24");
        private static readonly Brush RedBrush = CreateFrozenBrush("#ff6b6b");
        private static readonly Brush CyanBrush = CreateFrozenBrush("#00CCCC");
        private static readonly Brush PurpleBrush = CreateFrozenBrush("#c084fc");
        private static readonly Brush GrayBrush = CreateFrozenBrush("#8899aa");

        private static readonly Brush IndOnBg = CreateFrozenBrush("#2278ffa0");
        private static readonly Brush IndOnBorder = CreateFrozenBrush("#78ffa0");
        private static readonly Brush IndOffBg = CreateFrozenBrush("#14ffffff");
        private static readonly Brush IndOffBorder = CreateFrozenBrush("#26ffffff");
        private static readonly Brush IndWarnBg = CreateFrozenBrush("#33fbbf24");
        private static readonly Brush IndWarnBorder = CreateFrozenBrush("#fbbf24");
        private static readonly Brush IndCritBg = CreateFrozenBrush("#44ff6b6b");
        private static readonly Brush IndCritBorder = CreateFrozenBrush("#ff6b6b");

        private static readonly Brush ActionActiveBg = CreateFrozenBrush("#4000CCCC");
        private static readonly Brush ActionActiveBorder = CreateFrozenBrush("#00CCCC");
        private static readonly Brush ActionDefaultBg = CreateFrozenBrush("#19ffffff");
        private static readonly Brush ActionDefaultBorder = CreateFrozenBrush("#2effffff");

        private static Brush CreateFrozenBrush(string hex)
        {
            var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            b.Freeze();
            return b;
        }

        public StarCitizenTelemetrySidebarView(
            IPlayniteAPI api,
            StarCitizenTelemetrySettingsViewModel settings,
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
                    BdrHeroAlert.Visibility = Visibility.Collapsed;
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

                if (!string.IsNullOrWhiteSpace(s.SeatName))
                {
                    BdrSeatName.Visibility = Visibility.Visible;
                    TxtSeatName.Text = $"Seat: {s.SeatName}";
                }
                else
                {
                    BdrSeatName.Visibility = Visibility.Collapsed;
                }

                TxtJurisdiction.Text = !string.IsNullOrWhiteSpace(s.Jurisdiction) ? s.Jurisdiction : "Unmonitored";
                TxtCrimeStat.Text = $"CS {s.CrimeStat}";
                TxtCrimeStat.Foreground = s.CrimeStat > 0 ? RedBrush : GreenBrush;

                if (s.IntoxicationLevel > 0)
                {
                    BdrIntoxication.Visibility = Visibility.Visible;
                    TxtIntoxication.Text = s.IntoxicationLevel == 1 ? "Mild Intox"
                        : (s.IntoxicationLevel == 2 ? "Intoxicated" : "OVERDOSED");
                    TxtIntoxication.Foreground = s.IntoxicationLevel >= 3 ? RedBrush : AmberBrush;
                }
                else
                {
                    BdrIntoxication.Visibility = Visibility.Collapsed;
                }

                BarHealth.Value = s.HealthPct; TxtHealthPct.Text = $"{s.HealthPct:F0}%";
                BarOxygen.Value = s.OxygenPct; TxtOxygenPct.Text = $"{s.OxygenPct:F0}%";
                BarHunger.Value = s.HungerPct; TxtHungerPct.Text = $"{s.HungerPct:F0}%";
                BarThirst.Value = s.ThirstPct; TxtThirstPct.Text = $"{s.ThirstPct:F0}%";

                var atmo = s.BreathableAtmosphere ? "Breathable" : "Suit Req.";
                TxtVitalsExtra.Text = $"HR {s.HeartRate:F0} BPM · Body {s.BodyTempC:F1}°C · Ext {s.ExternalTempC:F1}°C ({atmo})";
                TxtEnvironmentExtra.Text = $"Gravity {s.GravityG:F2} G · Pressure {s.PressureAtm:F2} atm · Radiation {s.AmbientRadiationRate:F2}";

                if (!string.IsNullOrWhiteSpace(s.TrackedContractTitle))
                {
                    BdrContract.Visibility = Visibility.Visible;
                    TxtContractTitle.Text = s.TrackedContractTitle +
                        (s.TrackedContractTotal > 0 ? $" ({s.TrackedContractCompleted}/{s.TrackedContractTotal})" : string.Empty);
                    TxtContractObjective.Text = !string.IsNullOrWhiteSpace(s.TrackedContractObjective)
                        ? s.TrackedContractObjective
                        : (string.IsNullOrWhiteSpace(s.TrackedContractGiver) ? "Active Contract" : $"Giver: {s.TrackedContractGiver}");

                    if (s.TrackedContractEndsAtUnixMs.HasValue)
                    {
                        var nowMs = s.GameTimeUnixMs ?? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                        var rem = TimeSpan.FromMilliseconds(Math.Max(0, s.TrackedContractEndsAtUnixMs.Value - nowMs));
                        TxtContractTimer.Text = rem.TotalHours >= 1
                            ? $"ENDS IN {(int)rem.TotalHours:D2}:{rem.Minutes:D2}:{rem.Seconds:D2}"
                            : $"ENDS IN {rem.Minutes:D2}:{rem.Seconds:D2}";
                    }
                    else
                    {
                        TxtContractTimer.Text = string.Empty;
                    }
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
                TxtMasterMode.Text = s.MasterModeSpooled || string.IsNullOrWhiteSpace(s.MasterMode) ? mm : $"{mm} (SPOOLING)";
                if (mm == "NAV") { TxtMasterMode.Foreground = CyanBrush; BdrMasterMode.BorderBrush = CyanBrush; }
                else if (mm == "STEALTH") { TxtMasterMode.Foreground = PurpleBrush; BdrMasterMode.BorderBrush = PurpleBrush; }
                else { TxtMasterMode.Foreground = AmberBrush; BdrMasterMode.BorderBrush = AmberBrush; }

                TxtSpeed.Text = $"{s.SpeedMs:N0} m/s";
                TxtAltitude.Text = s.AltitudeM.HasValue ? $"{s.AltitudeM.Value:N0} m" : $"{s.RadarAltitudeM:N0} m";
                TxtHeading.Text = $"{s.HeadingDeg:F0}°";
                TxtGForce.Text = s.CurrentG.HasValue ? $"{s.CurrentG.Value:F1} G" : "— G";

                var peakGText = s.PeakG.HasValue ? $"{s.PeakG.Value:F1} G" : "—";
                var boostWarn = s.BoostCritical ? " [CRITICAL]" : string.Empty;
                TxtFlightInstrumentsExtra.Text = $"VSI {s.VerticalSpeedMs:+0.0;-0.0;0.0} m/s · Atmo {s.AtmosphericDensity:F2} kg/m³ · Peak G {peakGText} · Boost Out {s.BoostOutputPct:F0}%{boostWarn}";

                BarHydrogen.Value = s.HydrogenFuelPct; TxtHydrogenPct.Text = $"{s.HydrogenFuelPct:F0}%";
                BarQuantum.Value = s.QuantumFuelPct ?? 0; TxtQuantumPct.Text = s.QuantumFuelPct.HasValue ? $"{s.QuantumFuelPct.Value:F0}%" : "N/A";
                BarShields.Value = s.ShieldLevelPct ?? 0; TxtShieldsPct.Text = s.ShieldLevelPct.HasValue ? $"{s.ShieldLevelPct.Value:F0}%" : "N/A";
                BarHull.Value = s.HullHealthPct ?? 0; TxtHullPct.Text = s.HullHealthPct.HasValue ? $"{s.HullHealthPct.Value:F0}%" : "N/A";

                if (s.ShieldFacesPct != null && s.ShieldFacesPct.Count > 0)
                {
                    TxtShieldFaces.Visibility = Visibility.Visible;
                    if (s.ShieldFacesPct.Count == 1)
                        TxtShieldFaces.Text = $"Bubble: {s.ShieldFacesPct[0]:F0}%";
                    else if (s.ShieldFacesPct.Count == 2)
                        TxtShieldFaces.Text = $"F {s.ShieldFacesPct[0]:F0}% · B {s.ShieldFacesPct[1]:F0}%";
                    else if (s.ShieldFacesPct.Count >= 4)
                        TxtShieldFaces.Text = $"F {s.ShieldFacesPct[0]:F0}% · B {s.ShieldFacesPct[1]:F0}% · L {s.ShieldFacesPct[2]:F0}% · R {s.ShieldFacesPct[3]:F0}%";
                }
                else
                {
                    TxtShieldFaces.Visibility = Visibility.Collapsed;
                }

                SetPowerIndicator(IndPwr, TxtIndPwr, s.HasPowerState && s.PowerPlantsOn);
                SetPowerIndicator(IndEng, TxtIndEng, s.HasPowerState && s.EnginesOn);
                SetPowerIndicator(IndShld, TxtIndShld, s.HasPowerState && s.ShieldsPowerOn);
                SetPowerIndicator(IndEmit, TxtIndEmit, s.HasPowerState && s.ShieldEmittersOn);
                SetPowerIndicator(IndWpn, TxtIndWpn, s.HasPowerState && s.WeaponsPowerOn);
                SetPowerIndicator(IndCool, TxtIndCool, s.HasPowerState && s.CoolersOn);
                SetPowerIndicator(IndLife, TxtIndLife, s.HasPowerState && s.LifeSupportOn);
                SetPowerIndicator(IndGrav, TxtIndGrav, s.HasPowerState && s.GravityGeneratorsOn);
                SetPowerIndicator(IndSens, TxtIndSens, s.HasPowerState && s.SensorsOn);

                TxtGearState.Text = !string.IsNullOrWhiteSpace(s.LandingGearState) ? $"Gear: {s.LandingGearState}" : "Gear: —";
                if (!string.IsNullOrWhiteSpace(s.VtolState))
                {
                    BdrVtolState.Visibility = Visibility.Visible;
                    TxtVtolState.Text = $"VTOL: {s.VtolState}";
                }
                else BdrVtolState.Visibility = Visibility.Collapsed;

                if (!string.IsNullOrWhiteSpace(s.TransformationState))
                {
                    BdrTransformState.Visibility = Visibility.Visible;
                    TxtTransformState.Text = $"Config: {s.TransformationState}";
                }
                else BdrTransformState.Visibility = Visibility.Collapsed;

                TxtLightsState.Text = s.LightsEnabled ? "Lights: On" : "Lights: Off";
                TxtDoorsState.Text = !string.IsNullOrWhiteSpace(s.DoorsOpenState) ? $"Doors: {s.DoorsOpenState} ({s.DoorsLockState})" : "Doors: —";
                TxtBoostState.Text = s.BoostEngaged
                    ? $"Boost: ACTIVE ({s.BoostReservesPct:F0}%)"
                    : (s.BoostCritical ? $"Boost: CRITICAL ({s.BoostReservesPct:F0}%)" : $"Boost: {s.BoostReservesPct:F0}%");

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
                    BarQtSpool.Value = s.QuantumSpoolPct;
                    TxtQtSpoolPct.Text = $"{s.QuantumSpoolPct:F0}%";
                    BarQtCalib.Value = s.QuantumCalibrationPct;
                    TxtQtCalibPct.Text = $"{s.QuantumCalibrationPct:F0}%";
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
                TxtFlightInstrumentsExtra.Text = "VSI: — m/s · Atmo: — kg/m³ · Peak G: — · Boost Out: —%";
                BarHydrogen.Value = 0; TxtHydrogenPct.Text = "—";
                BarQuantum.Value = 0; TxtQuantumPct.Text = "—";
                BarShields.Value = 0; TxtShieldsPct.Text = "—";
                TxtShieldFaces.Visibility = Visibility.Collapsed;
                BarHull.Value = 0; TxtHullPct.Text = "—";
                SetPowerIndicator(IndPwr, TxtIndPwr, false);
                SetPowerIndicator(IndEng, TxtIndEng, false);
                SetPowerIndicator(IndShld, TxtIndShld, false);
                SetPowerIndicator(IndEmit, TxtIndEmit, false);
                SetPowerIndicator(IndWpn, TxtIndWpn, false);
                SetPowerIndicator(IndCool, TxtIndCool, false);
                SetPowerIndicator(IndLife, TxtIndLife, false);
                SetPowerIndicator(IndGrav, TxtIndGrav, false);
                SetPowerIndicator(IndSens, TxtIndSens, false);
                BdrVtolState.Visibility = Visibility.Collapsed;
                BdrTransformState.Visibility = Visibility.Collapsed;
                BdrQuantum.Visibility = Visibility.Collapsed;
            }

            // Turret NVG
            if (s.HasTurret)
            {
                BdrTurretNvg.Visibility = Visibility.Visible;
                TxtTurretNvg.Text = s.TurretLightAmplification ? "Turret NVG: ON" : "Turret NVG: OFF";
                TxtTurretNvg.Foreground = s.TurretLightAmplification ? GreenBrush : GrayBrush;
            }
            else
            {
                BdrTurretNvg.Visibility = Visibility.Collapsed;
            }

            // Weapons & Countermeasures (Flight Deck + Systems Tab)
            if (s.HasWeapons)
            {
                var presetText = !string.IsNullOrWhiteSpace(s.WeaponPresetName)
                    ? $"{s.WeaponPresetName} (#{s.WeaponPresetIndex + 1})"
                    : $"Preset #{s.WeaponPresetIndex + 1}";
                TxtWeaponsPreset.Text = presetText;
                TxtWeaponsPresetDetail.Text = $"{presetText} · {s.WeaponsReadyCount}/{s.WeaponsTotalCount} Ready";
                TxtWeaponsReady.Text = $"{s.WeaponsReadyCount} / {s.WeaponsTotalCount} Weapons Ready";
                TxtDecoys.Text = s.DecoyCount.HasValue ? $"DECOY: {s.DecoyCount.Value}" : "DECOY: —";
                TxtNoise.Text = s.NoiseCount.HasValue ? $"NOISE: {s.NoiseCount.Value}" : "NOISE: —";

                if (s.WeaponsSettings != null)
                {
                    var ws = s.WeaponsSettings;
                    LstWeaponSettings.ItemsSource = new List<StatusChipRow>
                    {
                        BuildBoolChip("GIMBAL LOCK", ws.GimbalsLocked),
                        BuildBoolChip("STAGGER", ws.StaggeredFire),
                        BuildBoolChip("LAG PIP", ws.UseLagPips),
                        BuildBoolChip("SINGLE PIP", ws.UseSinglePips),
                        BuildBoolChip("FADE PIP", ws.UseFadingPips),
                        BuildBoolChip("PRECISION", ws.PrecisionLines),
                        BuildBoolChip("MAG UI", ws.MagnifiedUi),
                        BuildBoolChip("FALLBACK CONV", ws.FallbackConvergenceDistance)
                    };
                }
                else
                {
                    LstWeaponSettings.ItemsSource = null;
                }

                if (s.WeaponsList != null && s.WeaponsList.Count > 0)
                {
                    TxtWeaponsEmpty.Visibility = Visibility.Collapsed;
                    LstWeapons.ItemsSource = s.WeaponsList.Select(w => new WeaponItemRow
                    {
                        Name = string.IsNullOrWhiteSpace(w.Name) ? "Weapon" : w.Name,
                        StateTag = !w.IsPowered ? "OFF" : (w.ReadyToFire ? (w.ContainedInPreset ? "READY · GRP" : "READY") : "SAFE"),
                        StatusBrush = !w.IsPowered ? GrayBrush : (w.ReadyToFire ? GreenBrush : AmberBrush)
                    }).ToList();
                }
                else
                {
                    TxtWeaponsEmpty.Visibility = Visibility.Visible;
                    LstWeapons.ItemsSource = null;
                }
            }
            else
            {
                TxtWeaponsPreset.Text = "Standby";
                TxtWeaponsPresetDetail.Text = "Standby";
                TxtWeaponsReady.Text = "No weapon controls";
                TxtDecoys.Text = "DECOY: —";
                TxtNoise.Text = "NOISE: —";
                LstWeaponSettings.ItemsSource = null;
                TxtWeaponsEmpty.Visibility = Visibility.Visible;
                LstWeapons.ItemsSource = null;
            }

            // Tab 2: Cockpit Annunciators + Hero Alert Badge
            ApplyAnnunciators(s.Annunciators);

            // Tab 2: IFCS & Flight Settings (19 flags)
            ApplyFlightSettings(s.FlightSettings);

            // Tab 2: Force Feedback & Haptics
            if (s.ForceFeedback != null)
            {
                var ffb = s.ForceFeedback;
                TxtFfbStallWarning.Visibility = ffb.StickShaker > 0.05f ? Visibility.Visible : Visibility.Collapsed;
                TxtFfbSummary.Text =
                    $"Gunfire Recoil: {ffb.Gunfire * 100f:F0}% · Stick Shaker: {ffb.StickShaker * 100f:F0}%\n" +
                    $"Angular (Res/Damp) — Pitch {ffb.PitchResistance:F2}/{ffb.PitchDamping:F2} · Roll {ffb.RollResistance:F2}/{ffb.RollDamping:F2} · Yaw {ffb.YawResistance:F2}/{ffb.YawDamping:F2}\n" +
                    $"Linear (Res/Damp) — Lat {ffb.LateralResistance:F2}/{ffb.LateralDamping:F2} · Long {ffb.LongitudinalResistance:F2}/{ffb.LongitudinalDamping:F2} · Vert {ffb.VerticalResistance:F2}/{ffb.VerticalDamping:F2}";
            }
            else
            {
                TxtFfbStallWarning.Visibility = Visibility.Collapsed;
                TxtFfbSummary.Text = "No force feedback frame received yet.";
            }

            // Tab 2: Live Discrete Events Feed
            if (s.RecentEvents != null && s.RecentEvents.Count > 0)
            {
                TxtLiveEventsEmpty.Visibility = Visibility.Collapsed;
                LstLiveEvents.ItemsSource = s.RecentEvents.Select(ev => new LiveEventRow
                {
                    TimeText = ev.TimestampUtc.ToLocalTime().ToString("HH:mm:ss"),
                    TagText = ev.EventType,
                    Description = ev.Description,
                    TagBrush = (ev.EventType == "DEAD" || ev.EventType == "DOWNED") ? RedBrush
                        : (ev.EventType == "SEAT IN" || ev.EventType == "SPAWN" || ev.EventType == "RESPAWN") ? GreenBrush
                        : CyanBrush
                }).ToList();
            }
            else
            {
                TxtLiveEventsEmpty.Visibility = Visibility.Visible;
                LstLiveEvents.ItemsSource = null;
            }

            // Tab 3: Detailed Performance & Network
            ApplyPerformanceDebug(s);
        }

        private void ApplyAnnunciators(VehicleAnnunciatorSnapshot ann)
        {
            if (ann == null)
            {
                TxtAnnunciatorSummary.Text = "No vehicle data";
                BdrHeroAlert.Visibility = Visibility.Collapsed;
                SetAnnunciatorTile(AnnPwr, TxtAnnPwr, SubAnnPwr, AnnunciatorLevel.Unspecified);
                SetAnnunciatorTile(AnnWpn, TxtAnnWpn, SubAnnWpn, AnnunciatorLevel.Unspecified);
                SetAnnunciatorTile(AnnThr, TxtAnnThr, SubAnnThr, AnnunciatorLevel.Unspecified);
                SetAnnunciatorTile(AnnShld, TxtAnnShld, SubAnnShld, AnnunciatorLevel.Unspecified);
                SetAnnunciatorTile(AnnCool, TxtAnnCool, SubAnnCool, AnnunciatorLevel.Unspecified);
                SetAnnunciatorTile(AnnQdrv, TxtAnnQdrv, SubAnnQdrv, AnnunciatorLevel.Unspecified);
                SetAnnunciatorTile(AnnRadr, TxtAnnRadr, SubAnnRadr, AnnunciatorLevel.Unspecified);
                SetAnnunciatorTile(AnnProx, TxtAnnProx, SubAnnProx, AnnunciatorLevel.Unspecified);
                SetAnnunciatorTile(AnnHit, TxtAnnHit, SubAnnHit, AnnunciatorLevel.Unspecified);
                SetAnnunciatorTile(AnnMisl, TxtAnnMisl, SubAnnMisl, AnnunciatorLevel.Unspecified);
                return;
            }

            SetAnnunciatorTile(AnnPwr, TxtAnnPwr, SubAnnPwr, ann.Pwr);
            SetAnnunciatorTile(AnnWpn, TxtAnnWpn, SubAnnWpn, ann.Wpn);
            SetAnnunciatorTile(AnnThr, TxtAnnThr, SubAnnThr, ann.Thr);
            SetAnnunciatorTile(AnnShld, TxtAnnShld, SubAnnShld, ann.Shld);
            SetAnnunciatorTile(AnnCool, TxtAnnCool, SubAnnCool, ann.Cool);
            SetAnnunciatorTile(AnnQdrv, TxtAnnQdrv, SubAnnQdrv, ann.Qdrv);
            SetAnnunciatorTile(AnnRadr, TxtAnnRadr, SubAnnRadr, ann.Radr);
            SetAnnunciatorTile(AnnProx, TxtAnnProx, SubAnnProx, ann.Prox);
            SetAnnunciatorTile(AnnHit, TxtAnnHit, SubAnnHit, ann.Hit);
            SetAnnunciatorTile(AnnMisl, TxtAnnMisl, SubAnnMisl, ann.Misl);

            var alerts = new List<string>();
            void CheckAlert(string name, AnnunciatorLevel lvl)
            {
                if (lvl == AnnunciatorLevel.MajorFlashing || lvl == AnnunciatorLevel.MajorOn)
                    alerts.Add(name);
            }
            CheckAlert("MISSILE", ann.Misl);
            CheckAlert("HIT", ann.Hit);
            CheckAlert("PROX", ann.Prox);
            CheckAlert("SHLD", ann.Shld);
            CheckAlert("PWR", ann.Pwr);
            CheckAlert("THR", ann.Thr);
            CheckAlert("COOL", ann.Cool);
            CheckAlert("WPN", ann.Wpn);
            CheckAlert("QDRV", ann.Qdrv);
            CheckAlert("RADR", ann.Radr);

            if (alerts.Count > 0)
            {
                TxtAnnunciatorSummary.Text = $"MAJOR ALERT: {string.Join(", ", alerts)}";
                TxtAnnunciatorSummary.Foreground = RedBrush;
                BdrHeroAlert.Visibility = Visibility.Visible;
                TxtHeroAlert.Text = "ALERT: " + string.Join(" · ", alerts.Take(3));
            }
            else
            {
                TxtAnnunciatorSummary.Text = "All systems nominal";
                TxtAnnunciatorSummary.Foreground = GreenBrush;
                BdrHeroAlert.Visibility = Visibility.Collapsed;
            }
        }

        private static void SetAnnunciatorTile(Border border, TextBlock title, TextBlock sub, AnnunciatorLevel level)
        {
            switch (level)
            {
                case AnnunciatorLevel.Nominal:
                    border.Background = IndOnBg; border.BorderBrush = IndOnBorder;
                    title.Foreground = GreenBrush; sub.Foreground = GreenBrush; sub.Text = "NOMINAL";
                    break;
                case AnnunciatorLevel.MinorOn:
                case AnnunciatorLevel.MinorFlashing:
                    border.Background = IndWarnBg; border.BorderBrush = IndWarnBorder;
                    title.Foreground = AmberBrush; sub.Foreground = AmberBrush;
                    sub.Text = level == AnnunciatorLevel.MinorFlashing ? "WARN !" : "MINOR";
                    break;
                case AnnunciatorLevel.MajorOn:
                case AnnunciatorLevel.MajorFlashing:
                    border.Background = IndCritBg; border.BorderBrush = IndCritBorder;
                    title.Foreground = RedBrush; sub.Foreground = RedBrush;
                    sub.Text = level == AnnunciatorLevel.MajorFlashing ? "CRIT !!" : "MAJOR";
                    break;
                case AnnunciatorLevel.Off:
                    border.Background = IndOffBg; border.BorderBrush = IndOffBorder;
                    title.Foreground = GrayBrush; sub.Foreground = GrayBrush; sub.Text = "OFF";
                    break;
                default:
                    border.Background = IndOffBg; border.BorderBrush = IndOffBorder;
                    title.Foreground = GrayBrush; sub.Foreground = GrayBrush; sub.Text = "—";
                    break;
            }
        }

        private void ApplyFlightSettings(VehicleFlightSettingsSnapshot fs)
        {
            if (fs == null)
            {
                TxtIfcsEmpty.Visibility = Visibility.Visible;
                LstIfcsChips.ItemsSource = null;
                return;
            }

            TxtIfcsEmpty.Visibility = Visibility.Collapsed;
            LstIfcsChips.ItemsSource = new List<StatusChipRow>
            {
                BuildAvailChip(fs.IfcsCoupled != null && fs.IfcsCoupled.Active ? "COUPLED" : "DECOUPLED", fs.IfcsCoupled),
                BuildAvailChip("IFCS CORE", fs.IfcsCore),
                BuildAvailChip("CRUISE", fs.IfcsCruiseMode),
                BuildAvailChip("SPD LIMITER", fs.IfcsSpeedLimiter),
                BuildAvailChip("G-SAFE", fs.IfcsGSafe),
                BuildAvailChip("ESP", fs.IfcsEsp),
                BuildAvailChip("STABILITY", fs.IfcsStability),
                BuildAvailChip("GRAV COMP", fs.IfcsGravityComp),
                BuildAvailChip("WIND COMP", fs.IfcsWindComp),
                BuildAvailChip("PROX ASSIST", fs.IfcsProximityAssist),
                BuildAvailChip("PROX LAND", fs.IfcsProximityAssistLanding),
                BuildAvailChip("CMD BEHAV", fs.IfcsCommandBehaviour),
                BuildBoolChip("NIGHT VISION", fs.FlightLightAmplification),
                BuildBoolChip("SPACEBRK BOOST", fs.SpacebrakeEnablesBoost),
                BuildBoolChip("G-SAFE OFF BOOST", fs.GSafeDisabledByBoost),
                BuildBoolChip("ADV HUD SCM", fs.AdvancedHudScm),
                BuildBoolChip("ADV HUD NAV", fs.AdvancedHudNav),
                BuildBoolChip("HUD LABELS", fs.AdvancedHudLabels),
                BuildBoolChip("COURSE PRED", fs.CoursePrediction)
            };
        }

        private static StatusChipRow BuildAvailChip(string label, AvailabilitySnapshot a)
        {
            if (a == null || !a.Enabled)
                return new StatusChipRow { Label = label + " (N/A)", BgBrush = IndOffBg, BorderBrush = IndOffBorder, TextBrush = GrayBrush };
            return a.Active
                ? new StatusChipRow { Label = label, BgBrush = ActionActiveBg, BorderBrush = ActionActiveBorder, TextBrush = CyanBrush }
                : new StatusChipRow { Label = label, BgBrush = IndOffBg, BorderBrush = IndOffBorder, TextBrush = GrayBrush };
        }

        private static StatusChipRow BuildBoolChip(string label, bool active)
        {
            return active
                ? new StatusChipRow { Label = label, BgBrush = IndOnBg, BorderBrush = IndOnBorder, TextBrush = GreenBrush }
                : new StatusChipRow { Label = label, BgBrush = IndOffBg, BorderBrush = IndOffBorder, TextBrush = GrayBrush };
        }

        private void ApplyPerformanceDebug(TelemetrySnapshot s)
        {
            TxtDbgClientFps.Text = s.ClientFps.HasValue ? $"{s.ClientFps.Value:F1}" : "—";
            TxtDbgFrameTime.Text = s.FrameTimeMs.HasValue ? $"{s.FrameTimeMs.Value:F1} ms" : "— ms";
            TxtDbgMainThread.Text = s.MainThreadMs.HasValue ? $"{s.MainThreadMs.Value:F1} ms" : "— ms";
            TxtDbgRenderThread.Text = s.RenderThreadMs.HasValue ? $"{s.RenderThreadMs.Value:F1} ms" : "— ms";
            TxtDbgGpuMs.Text = s.GpuMs.HasValue ? $"{s.GpuMs.Value:F1} ms" : "— ms";
            TxtDbgVram.Text = (s.VramUsedMb.HasValue && s.VramBudgetMb.HasValue)
                ? $"{s.VramUsedMb.Value / 1024.0:F1} / {s.VramBudgetMb.Value / 1024.0:F1} GB"
                : "—";

            TxtDbgServerFps.Text = s.ServerFps.HasValue ? $"{s.ServerFps.Value:F1}" : "—";
            TxtDbgServerHitches.Text = s.ServerHitchCount.HasValue ? s.ServerHitchCount.Value.ToString("N0") : "—";
            TxtDbgServerMin.Text = s.ServerMinFrameTimeMs.HasValue ? $"{s.ServerMinFrameTimeMs.Value:F1} ms" : "— ms";
            TxtDbgServerMax.Text = s.ServerMaxFrameTimeMs.HasValue ? $"{s.ServerMaxFrameTimeMs.Value:F1} ms" : "— ms";

            var shard = !string.IsNullOrWhiteSpace(s.ShardName) ? s.ShardName : "—";
            var shardId = !string.IsNullOrWhiteSpace(s.ShardId) && s.ShardId != s.ShardName ? $" ({s.ShardId})" : string.Empty;
            var mode = !string.IsNullOrWhiteSpace(s.GameMode) ? s.GameMode : "—";
            var menu = s.MenuOpen ? " · Menu Open" : string.Empty;
            TxtDbgShardInfo.Text = $"Shard: {shard}{shardId} · Mode: {mode}{menu}";

            var uClock = s.UniverseTimeUnixMs.HasValue
                ? DateTimeOffset.FromUnixTimeMilliseconds(s.UniverseTimeUnixMs.Value).UtcDateTime.ToString("yyyy-MM-dd HH:mm:ss 'UTC'")
                : "—";
            TxtDbgClocks.Text = $"Universe Clock: {uClock} · Frame Seq: #{s.Sequence:N0}";

            TxtDbgPing.Text = s.PingMs.HasValue ? $"{s.PingMs.Value:F0} ms" : "— ms";
            TxtDbgPacketLoss.Text = s.PacketLossPercent.HasValue ? $"{s.PacketLossPercent.Value:F1}%" : "— %";
            TxtDbgPacketLoss.Foreground = (s.PacketLossPercent ?? 0f) > 1f ? RedBrush : GreenBrush;
            TxtDbgBwIn.Text = s.BitsPerSecondIn.HasValue ? $"{s.BitsPerSecondIn.Value / 1000.0:F0} kbps" : "— kbps";
            TxtDbgBwOut.Text = s.BitsPerSecondOut.HasValue ? $"{s.BitsPerSecondOut.Value / 1000.0:F0} kbps" : "— kbps";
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

        private void NavTab_Checked(object sender, RoutedEventArgs e)
        {
            if (PageFlightDeck == null || PagePerformance == null || PageFlightLog == null)
            {
                return;
            }

            PageFlightDeck.Visibility = NavFlightDeck?.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
            PagePerformance.Visibility = NavPerformance?.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
            PageFlightLog.Visibility = NavFlightLog?.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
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

        private class StatusChipRow
        {
            public string Label { get; set; }
            public Brush BgBrush { get; set; }
            public Brush BorderBrush { get; set; }
            public Brush TextBrush { get; set; }
        }

        private class WeaponItemRow
        {
            public string Name { get; set; }
            public string StateTag { get; set; }
            public Brush StatusBrush { get; set; }
        }

        private class LiveEventRow
        {
            public string TimeText { get; set; }
            public string TagText { get; set; }
            public string Description { get; set; }
            public Brush TagBrush { get; set; }
        }
    }
}
