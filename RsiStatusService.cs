using Playnite.SDK;
using Playnite.SDK.Data;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading.Tasks;

namespace StarCitizenCompanion
{
    public enum RsiSystemStatus
    {
        Operational,
        Degraded,
        Down,
        Unknown
    }

    public class RsiSystemInfo
    {
        public string Name { get; set; }
        public RsiSystemStatus Status { get; set; }
    }

    public class RsiStatusResult
    {
        public RsiSystemStatus SummaryStatus { get; set; } = RsiSystemStatus.Unknown;
        public string Title { get; set; } = "RSI Status";
        public List<RsiSystemInfo> Systems { get; set; } = new List<RsiSystemInfo>();
        public DateTime LastChecked { get; set; } = DateTime.MinValue;

        public string GetStatusText()
        {
            switch (SummaryStatus)
            {
                case RsiSystemStatus.Operational: return "Operational (All systems online)";
                case RsiSystemStatus.Degraded: return "Degraded (Partial disruption)";
                case RsiSystemStatus.Down: return "Outage / Maintenance";
                default: return "Status unknown";
            }
        }
    }

    public static class RsiStatusService
    {
        private static readonly ILogger logger = LogManager.GetLogger();
        private static readonly HttpClient httpClient;
        private const string StatusJsonUrl = "https://status.robertsspaceindustries.com/index.json";

        private static RsiStatusResult cachedStatus;
        private static DateTime lastFetch = DateTime.MinValue;

        static RsiStatusService()
        {
            httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(8) };
            httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("Playnite-StarCitizen-Companion/1.0");
        }

        private class RsiStatusPayload
        {
            public string title { get; set; }
            public string summaryStatus { get; set; }
            public List<RsiSystemPayload> systems { get; set; }
        }

        private class RsiSystemPayload
        {
            public string name { get; set; }
            public string status { get; set; }
        }

        public static async Task<RsiStatusResult> GetStatusAsync(bool forceRefresh = false)
        {
            if (!forceRefresh && cachedStatus != null && (DateTime.UtcNow - lastFetch).TotalMinutes < 10)
            {
                return cachedStatus;
            }

            try
            {
                var json = await httpClient.GetStringAsync(StatusJsonUrl).ConfigureAwait(false);
                var payload = Serialization.FromJson<RsiStatusPayload>(json);

                var result = new RsiStatusResult
                {
                    Title = !string.IsNullOrWhiteSpace(payload?.title) ? payload.title : "RSI Status",
                    SummaryStatus = ParseStatus(payload?.summaryStatus),
                    LastChecked = DateTime.Now
                };

                if (payload?.systems != null)
                {
                    foreach (var sys in payload.systems)
                    {
                        if (!string.IsNullOrWhiteSpace(sys?.name))
                        {
                            result.Systems.Add(new RsiSystemInfo
                            {
                                Name = sys.name,
                                Status = ParseStatus(sys.status)
                            });
                        }
                    }
                }

                cachedStatus = result;
                lastFetch = DateTime.UtcNow;
                return result;
            }
            catch (Exception ex)
            {
                logger.Warn(ex, "Failed to fetch RSI server status from " + StatusJsonUrl);
                return cachedStatus ?? new RsiStatusResult { SummaryStatus = RsiSystemStatus.Unknown };
            }
        }

        private static RsiSystemStatus ParseStatus(string val)
        {
            if (string.IsNullOrEmpty(val)) return RsiSystemStatus.Unknown;
            switch (val.Trim().ToLowerInvariant())
            {
                case "operational": return RsiSystemStatus.Operational;
                case "degraded":
                case "disrupted": return RsiSystemStatus.Degraded;
                case "down":
                case "maintenance":
                case "outage": return RsiSystemStatus.Down;
                default: return RsiSystemStatus.Unknown;
            }
        }
    }
}
