using Playnite.SDK;
using Playnite.SDK.Data;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace StarCitizenTelemetry
{
    public static class FlightLogStorage
    {
        private static readonly ILogger logger = LogManager.GetLogger();
        private static readonly object _fileLock = new object();
        private const int MaxStoredSessions = 200;

        private static string EnsureDir(string pluginUserDataPath)
        {
            var dir = !string.IsNullOrEmpty(pluginUserDataPath)
                ? pluginUserDataPath
                : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Playnite", "StarCitizenTelemetry");

            if (!Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }
            return dir;
        }

        public static string GetFlightLogPath(string pluginUserDataPath)
        {
            return Path.Combine(EnsureDir(pluginUserDataPath), "FlightLog.md");
        }

        public static string GetSessionsJsonPath(string pluginUserDataPath)
        {
            return Path.Combine(EnsureDir(pluginUserDataPath), "flight_sessions.json");
        }

        public static List<FlightSessionRecord> LoadSessions(string pluginUserDataPath)
        {
            lock (_fileLock)
            {
                try
                {
                    var jsonPath = GetSessionsJsonPath(pluginUserDataPath);
                    if (!File.Exists(jsonPath))
                    {
                        return new List<FlightSessionRecord>();
                    }

                    var list = Serialization.FromJsonFile<List<FlightSessionRecord>>(jsonPath);
                    return list ?? new List<FlightSessionRecord>();
                }
                catch (Exception ex)
                {
                    logger.Warn(ex, "Failed to load flight sessions JSON.");
                    return new List<FlightSessionRecord>();
                }
            }
        }

        public static void SaveSession(string pluginUserDataPath, FlightSessionRecord session)
        {
            UpsertSession(pluginUserDataPath, session, appendMarkdown: true);
        }

        public static void UpsertSession(string pluginUserDataPath, FlightSessionRecord session, bool appendMarkdown)
        {
            if (session == null) return;

            lock (_fileLock)
            {
                try
                {
                    var sessions = LoadSessions(pluginUserDataPath);
                    var existingIdx = sessions.FindIndex(s => string.Equals(s.Id, session.Id, StringComparison.OrdinalIgnoreCase));
                    if (existingIdx >= 0)
                    {
                        sessions[existingIdx] = session;
                    }
                    else
                    {
                        sessions.Insert(0, session);
                    }

                    if (sessions.Count > MaxStoredSessions)
                    {
                        sessions = sessions.Take(MaxStoredSessions).ToList();
                    }

                    var jsonPath = GetSessionsJsonPath(pluginUserDataPath);
                    File.WriteAllText(jsonPath, Serialization.ToJson(sessions, true), Encoding.UTF8);

                    if (appendMarkdown)
                    {
                        AppendMarkdown(pluginUserDataPath, session);
                    }
                }
                catch (Exception ex)
                {
                    logger.Warn(ex, "Failed to save flight session.");
                }
            }
        }

        private static void AppendMarkdown(string pluginUserDataPath, FlightSessionRecord session)
        {
            var filePath = GetFlightLogPath(pluginUserDataPath);
            var durationStr = string.Format("{0:D2}h {1:D2}m", (int)session.Duration.TotalHours, session.Duration.Minutes);
            var deltaStr = session.HasUecData
                ? (session.UecDelta >= 0 ? $"+{session.UecDelta:N0} aUEC" : $"{session.UecDelta:N0} aUEC")
                : "N/A";
            var shipStr = session.ShipsFlown.Count > 0 ? string.Join(", ", session.ShipsFlown) : "On Foot / Unknown";
            var timeStamp = session.EndTimeUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm");

            var isNewFile = !File.Exists(filePath) || new FileInfo(filePath).Length < 120;
            var sb = new StringBuilder();

            if (isNewFile)
            {
                sb.AppendLine("# Star Citizen Flight Log (Playnite Companion)");
                sb.AppendLine("*Automatically recorded via the official RSI Star Citizen SDK 5.0.0 Telemetry API*");
                sb.AppendLine();
            }

            sb.AppendLine($"## Flight Report — {timeStamp} ({session.GameName})");
            if (!string.IsNullOrWhiteSpace(session.PlayerName))
                sb.AppendLine($"- **Pilot**: {session.PlayerName}");
            if (!string.IsNullOrWhiteSpace(session.ShardName))
                sb.AppendLine($"- **Shard**: `{session.ShardName}`");
            sb.AppendLine($"- **Ships Flown**: {shipStr}");
            sb.AppendLine($"- **Flight Time**: {durationStr}");
            sb.AppendLine($"- **aUEC Delta**: **{deltaStr}**" + (session.HasUecData ? $" (End Balance: {session.EndUec:N0} aUEC)" : string.Empty));
            if (session.PeakSpeedMs > 0)
                sb.AppendLine($"- **Peak Speed / Max G**: {session.PeakSpeedMs:N0} m/s | {session.PeakGForce:F1} G");
            if (!string.IsNullOrWhiteSpace(session.LastLocation))
                sb.AppendLine($"- **Last Location**: {session.LastLocation}");
            if (session.ContractsTracked.Count > 0)
                sb.AppendLine($"- **Contracts Tracked**: {string.Join(", ", session.ContractsTracked)}");
            sb.AppendLine($"- **Deaths / Downed**: {session.Deaths} / {session.DownedCount}");
            sb.AppendLine();
            sb.AppendLine("---");
            sb.AppendLine();

            if (isNewFile)
            {
                File.WriteAllText(filePath, sb.ToString(), Encoding.UTF8);
            }
            else
            {
                File.AppendAllText(filePath, sb.ToString(), Encoding.UTF8);
            }
        }
    }
}
