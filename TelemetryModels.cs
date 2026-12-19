using System;
using System.Collections.Generic;

namespace StarCitizenTelemetry
{
    public enum TelemetryConnectionState
    {
        Disconnected,
        Connecting,
        Connected,
        AuthFailed,
        RateLimited,
        Unavailable
    }

    public enum AnnunciatorLevel
    {
        Unspecified,
        Nominal,
        Off,
        MinorFlashing,
        MinorOn,
        MajorFlashing,
        MajorOn
    }

    public class AvailabilitySnapshot
    {
        public bool Enabled { get; set; }
        public bool Active { get; set; }
    }

    public class VehicleAnnunciatorSnapshot
    {
        public AnnunciatorLevel Pwr { get; set; }
        public AnnunciatorLevel Wpn { get; set; }
        public AnnunciatorLevel Thr { get; set; }
        public AnnunciatorLevel Shld { get; set; }
        public AnnunciatorLevel Cool { get; set; }
        public AnnunciatorLevel Qdrv { get; set; }
        public AnnunciatorLevel Radr { get; set; }
        public AnnunciatorLevel Prox { get; set; }
        public AnnunciatorLevel Hit { get; set; }
        public AnnunciatorLevel Misl { get; set; }
    }

    public class VehicleFlightSettingsSnapshot
    {
        public AvailabilitySnapshot IfcsCoupled { get; set; }
        public AvailabilitySnapshot IfcsEsp { get; set; }
        public AvailabilitySnapshot IfcsGravityComp { get; set; }
        public AvailabilitySnapshot IfcsGSafe { get; set; }
        public AvailabilitySnapshot IfcsCruiseMode { get; set; }
        public bool SpacebrakeEnablesBoost { get; set; }
        public AvailabilitySnapshot IfcsSpeedLimiter { get; set; }
        public AvailabilitySnapshot IfcsProximityAssist { get; set; }
        public AvailabilitySnapshot IfcsProximityAssistLanding { get; set; }
        public AvailabilitySnapshot IfcsStability { get; set; }
        public AvailabilitySnapshot IfcsCore { get; set; }
        public bool AdvancedHudScm { get; set; }
        public bool AdvancedHudNav { get; set; }
        public bool AdvancedHudLabels { get; set; }
        public bool CoursePrediction { get; set; }
        public AvailabilitySnapshot IfcsWindComp { get; set; }
        public bool GSafeDisabledByBoost { get; set; }
        public AvailabilitySnapshot IfcsCommandBehaviour { get; set; }
        public bool FlightLightAmplification { get; set; }
    }

    public class WeaponItemSnapshot
    {
        public string Name { get; set; } = string.Empty;
        public bool IsPowered { get; set; }
        public bool ReadyToFire { get; set; }
        public bool ContainedInPreset { get; set; }
    }

    public class WeaponsSettingsSnapshot
    {
        public bool FallbackConvergenceDistance { get; set; }
        public bool MagnifiedUi { get; set; }
        public bool PrecisionLines { get; set; }
        public bool StaggeredFire { get; set; }
        public bool UseLagPips { get; set; }
        public bool UseSinglePips { get; set; }
        public bool UseFadingPips { get; set; }
        public bool GimbalsLocked { get; set; }
    }

    public class ForceFeedbackSnapshot
    {
        public float PitchResistance { get; set; }
        public float PitchDamping { get; set; }
        public float RollResistance { get; set; }
        public float RollDamping { get; set; }
        public float YawResistance { get; set; }
        public float YawDamping { get; set; }

        public float LateralResistance { get; set; }
        public float LateralDamping { get; set; }
        public float LongitudinalResistance { get; set; }
        public float LongitudinalDamping { get; set; }
        public float VerticalResistance { get; set; }
        public float VerticalDamping { get; set; }

        public float Gunfire { get; set; }
        public float StickShaker { get; set; }
    }

    public class TelemetryEventEntry
    {
        public DateTime TimestampUtc { get; set; } = DateTime.UtcNow;
        public string EventType { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
    }

    public class TelemetrySnapshot
    {
        public DateTime TimestampUtc { get; set; } = DateTime.UtcNow;
        public ulong Sequence { get; set; }
        public long? GameTimeUnixMs { get; set; }

        // Game & Debug Performance
        public string GameState { get; set; } = "Offline";
        public string GameMode { get; set; } = string.Empty;
        public bool MenuOpen { get; set; }
        public float? ClientFps { get; set; }
        public float? FrameTimeMs { get; set; }
        public float? MainThreadMs { get; set; }
        public float? RenderThreadMs { get; set; }
        public float? GpuMs { get; set; }
        public float? ServerFps { get; set; }
        public float? ServerMinFrameTimeMs { get; set; }
        public float? ServerMaxFrameTimeMs { get; set; }
        public uint? ServerHitchCount { get; set; }
        public float? PingMs { get; set; }
        public float? PacketLossPercent { get; set; }
        public uint? BitsPerSecondIn { get; set; }
        public uint? BitsPerSecondOut { get; set; }
        public long? UniverseTimeUnixMs { get; set; }
        public string ShardId { get; set; } = string.Empty;
        public string ShardName { get; set; } = string.Empty;
        public uint? VramUsedMb { get; set; }
        public uint? VramBudgetMb { get; set; }

        // Actor
        public bool HasActor { get; set; }
        public string PlayerName { get; set; } = string.Empty;
        public long UecBalance { get; set; }
        public string Locomotion { get; set; } = string.Empty;
        public string CrewRole { get; set; } = string.Empty;
        public string SeatName { get; set; } = string.Empty;
        public string OperatorMode { get; set; } = string.Empty;
        public uint CrimeStat { get; set; }
        public string LocationPath { get; set; } = string.Empty;
        public string Jurisdiction { get; set; } = string.Empty;
        public bool ArmisticeZone { get; set; }

        // Actor Vitals & Environment
        public float HealthPct { get; set; }
        public float OxygenPct { get; set; }
        public float HungerPct { get; set; }
        public float ThirstPct { get; set; }
        public float BodyTempC { get; set; }
        public float HeartRate { get; set; }
        public float GravityG { get; set; }
        public float PressureAtm { get; set; }
        public int IntoxicationLevel { get; set; }
        public float ExternalTempC { get; set; }
        public float AmbientRadiationRate { get; set; }
        public bool BreathableAtmosphere { get; set; }

        // Tracked Contract
        public string TrackedContractId { get; set; } = string.Empty;
        public string TrackedContractTitle { get; set; } = string.Empty;
        public string TrackedContractGiver { get; set; } = string.Empty;
        public string TrackedContractObjective { get; set; } = string.Empty;
        public uint TrackedContractCompleted { get; set; }
        public uint TrackedContractTotal { get; set; }
        public long? TrackedContractEndsAtUnixMs { get; set; }

        // Vehicle
        public bool HasVehicle { get; set; }
        public string VehicleName { get; set; } = string.Empty;
        public string VehicleClassName { get; set; } = string.Empty;
        public string VehicleManufacturer { get; set; } = string.Empty;
        public string VehicleType { get; set; } = string.Empty;
        public float SpeedMs { get; set; }
        public float VerticalSpeedMs { get; set; }
        public float AtmosphericDensity { get; set; }
        public float HeadingDeg { get; set; }
        public float? AltitudeM { get; set; }
        public float RadarAltitudeM { get; set; }
        public float HydrogenFuelPct { get; set; }
        public float? QuantumFuelPct { get; set; }
        public float? ShieldLevelPct { get; set; }
        public List<float> ShieldFacesPct { get; set; } = new List<float>();
        public float? HullHealthPct { get; set; }
        public float? CurrentG { get; set; }
        public float? PeakG { get; set; }
        public bool BoostEngaged { get; set; }
        public float BoostOutputPct { get; set; }
        public float BoostReservesPct { get; set; }
        public bool BoostCritical { get; set; }
        public string MasterMode { get; set; } = string.Empty;
        public bool MasterModeSpooled { get; set; }
        public bool IsLanded { get; set; }
        public string LandingGearState { get; set; } = string.Empty;
        public string VtolState { get; set; } = string.Empty;
        public string TransformationState { get; set; } = string.Empty;
        public bool LightsEnabled { get; set; }
        public string DoorsOpenState { get; set; } = string.Empty;
        public string DoorsLockState { get; set; } = string.Empty;

        // Quantum Travel
        public string QuantumState { get; set; } = string.Empty;
        public float QuantumSpoolPct { get; set; }
        public float QuantumCalibrationPct { get; set; }
        public string QuantumDestination { get; set; } = string.Empty;
        public float? QuantumEtaSeconds { get; set; }
        public double? QuantumRemainingKm { get; set; }

        // Vehicle Power Systems (all 9 subsystems)
        public bool HasPowerState { get; set; }
        public bool PowerPlantsOn { get; set; }
        public bool EnginesOn { get; set; }
        public bool WeaponsPowerOn { get; set; }
        public bool ShieldsPowerOn { get; set; }
        public bool ShieldEmittersOn { get; set; }
        public bool CoolersOn { get; set; }
        public bool LifeSupportOn { get; set; }
        public bool GravityGeneratorsOn { get; set; }
        public bool SensorsOn { get; set; }

        // Annunciator Warning Panel & IFCS Flight Settings
        public VehicleAnnunciatorSnapshot Annunciators { get; set; }
        public VehicleFlightSettingsSnapshot FlightSettings { get; set; }

        // Weapons & Countermeasures
        public bool HasWeapons { get; set; }
        public uint WeaponPresetIndex { get; set; }
        public string WeaponPresetName { get; set; } = string.Empty;
        public int WeaponsReadyCount { get; set; }
        public int WeaponsTotalCount { get; set; }
        public List<WeaponItemSnapshot> WeaponsList { get; set; } = new List<WeaponItemSnapshot>();
        public WeaponsSettingsSnapshot WeaponsSettings { get; set; }
        public uint? DecoyCount { get; set; }
        public uint? NoiseCount { get; set; }

        // Turret
        public bool HasTurret { get; set; }
        public bool TurretLightAmplification { get; set; }

        // Force Feedback & Haptics
        public ForceFeedbackSnapshot ForceFeedback { get; set; }

        // Recent Discrete Game Events
        public List<TelemetryEventEntry> RecentEvents { get; set; } = new List<TelemetryEventEntry>();

        // Session live stats
        public TimeSpan SessionDuration { get; set; }
        public long? SessionUecDelta { get; set; }
        public float SessionPeakSpeedMs { get; set; }
        public float SessionPeakG { get; set; }
        public int SessionDeaths { get; set; }
    }

    public class FlightSessionRecord
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        public string GameName { get; set; } = "Star Citizen";
        public string PlayerName { get; set; } = string.Empty;
        public string ShardName { get; set; } = string.Empty;
        public DateTime StartTimeUtc { get; set; } = DateTime.UtcNow;
        public DateTime EndTimeUtc { get; set; } = DateTime.UtcNow;
        public double DurationSeconds { get; set; }

        public bool HasUecData { get; set; }
        public long StartUec { get; set; }
        public long EndUec { get; set; }
        public long UecDelta => HasUecData ? EndUec - StartUec : 0;

        public List<string> ShipsFlown { get; set; } = new List<string>();
        public string PrimaryShip { get; set; } = string.Empty;
        public float PeakSpeedMs { get; set; }
        public float PeakGForce { get; set; }

        public List<string> LocationsVisited { get; set; } = new List<string>();
        public string LastLocation { get; set; } = string.Empty;
        public List<string> ContractsTracked { get; set; } = new List<string>();

        public int Deaths { get; set; }
        public int DownedCount { get; set; }

        public TimeSpan Duration => TimeSpan.FromSeconds(Math.Max(0, DurationSeconds));
    }

    public class ActionResultInfo
    {
        public bool Success { get; set; }
        public string Status { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
    }

    public class TriggerableActionInfo
    {
        public string ActionName { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public bool Holdable { get; set; }
    }
}
