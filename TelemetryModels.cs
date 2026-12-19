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

    public class TelemetrySnapshot
    {
        public DateTime TimestampUtc { get; set; } = DateTime.UtcNow;
        public ulong Sequence { get; set; }

        // Game
        public string GameState { get; set; } = "Offline";
        public string GameMode { get; set; } = string.Empty;
        public bool MenuOpen { get; set; }
        public float? ClientFps { get; set; }
        public float? ServerFps { get; set; }
        public float? PingMs { get; set; }
        public string ShardName { get; set; } = string.Empty;
        public uint? VramUsedMb { get; set; }
        public uint? VramBudgetMb { get; set; }

        // Actor
        public bool HasActor { get; set; }
        public string PlayerName { get; set; } = string.Empty;
        public long UecBalance { get; set; }
        public string Locomotion { get; set; } = string.Empty;
        public string CrewRole { get; set; } = string.Empty;
        public string OperatorMode { get; set; } = string.Empty;
        public uint CrimeStat { get; set; }
        public string LocationPath { get; set; } = string.Empty;
        public string Jurisdiction { get; set; } = string.Empty;
        public bool ArmisticeZone { get; set; }

        // Actor Vitals
        public float HealthPct { get; set; }
        public float OxygenPct { get; set; }
        public float HungerPct { get; set; }
        public float ThirstPct { get; set; }
        public float BodyTempC { get; set; }
        public float HeartRate { get; set; }
        public float ExternalTempC { get; set; }
        public bool BreathableAtmosphere { get; set; }

        // Tracked Contract
        public string TrackedContractTitle { get; set; } = string.Empty;
        public string TrackedContractGiver { get; set; } = string.Empty;
        public string TrackedContractObjective { get; set; } = string.Empty;
        public uint TrackedContractCompleted { get; set; }
        public uint TrackedContractTotal { get; set; }

        // Vehicle
        public bool HasVehicle { get; set; }
        public string VehicleName { get; set; } = string.Empty;
        public string VehicleManufacturer { get; set; } = string.Empty;
        public string VehicleType { get; set; } = string.Empty;
        public float SpeedMs { get; set; }
        public float HeadingDeg { get; set; }
        public float? AltitudeM { get; set; }
        public float RadarAltitudeM { get; set; }
        public float HydrogenFuelPct { get; set; }
        public float? QuantumFuelPct { get; set; }
        public float? ShieldLevelPct { get; set; }
        public float? HullHealthPct { get; set; }
        public float? CurrentG { get; set; }
        public float? PeakG { get; set; }
        public bool BoostEngaged { get; set; }
        public float BoostReservesPct { get; set; }
        public string MasterMode { get; set; } = string.Empty;
        public bool IsLanded { get; set; }
        public string LandingGearState { get; set; } = string.Empty;
        public string VtolState { get; set; } = string.Empty;
        public bool LightsEnabled { get; set; }
        public string DoorsOpenState { get; set; } = string.Empty;
        public string DoorsLockState { get; set; } = string.Empty;

        // Quantum Travel
        public string QuantumState { get; set; } = string.Empty;
        public string QuantumDestination { get; set; } = string.Empty;
        public float? QuantumEtaSeconds { get; set; }
        public double? QuantumRemainingKm { get; set; }

        // Vehicle Power Systems
        public bool HasPowerState { get; set; }
        public bool PowerPlantsOn { get; set; }
        public bool EnginesOn { get; set; }
        public bool WeaponsPowerOn { get; set; }
        public bool ShieldsPowerOn { get; set; }
        public bool CoolersOn { get; set; }

        // Weapons & Countermeasures
        public bool HasWeapons { get; set; }
        public string WeaponPresetName { get; set; } = string.Empty;
        public int WeaponsReadyCount { get; set; }
        public int WeaponsTotalCount { get; set; }
        public uint? DecoyCount { get; set; }
        public uint? NoiseCount { get; set; }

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
