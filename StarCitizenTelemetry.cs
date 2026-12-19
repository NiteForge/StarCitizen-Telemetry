using Playnite.SDK;
using Playnite.SDK.Events;
using Playnite.SDK.Models;
using Playnite.SDK.Plugins;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Controls;

namespace StarCitizenTelemetry
{
    public class StarCitizenTelemetry : GenericPlugin
    {
        private static readonly ILogger logger = LogManager.GetLogger();

        private StarCitizenTelemetrySettingsViewModel settings { get; set; }
        public TelemetryService Telemetry { get; }

        public override Guid Id { get; } = Guid.Parse("24a1d01b-6c77-42d6-a16a-428e6216e5be");

        public StarCitizenTelemetry(IPlayniteAPI api) : base(api)
        {
            settings = new StarCitizenTelemetrySettingsViewModel(this);
            Telemetry = new TelemetryService();
            Telemetry.SessionCheckpointed += OnTelemetrySessionCheckpointed;
            Telemetry.SessionCompleted += OnTelemetrySessionCompleted;

            Properties = new GenericPluginProperties
            {
                HasSettings = true
            };
        }

        public string GetPluginFolder()
        {
            return Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
        }

        public string ResolveStarCitizenInstallDir()
        {
            if (!string.IsNullOrWhiteSpace(settings.Settings.InstallDirectoryOverride) &&
                Directory.Exists(settings.Settings.InstallDirectoryOverride))
            {
                return settings.Settings.InstallDirectoryOverride;
            }

            try
            {
                var scGame = PlayniteApi.Database.Games.FirstOrDefault(g =>
                    IsStarCitizen(g) && !string.IsNullOrWhiteSpace(g.InstallDirectory) && Directory.Exists(g.InstallDirectory));
                if (scGame != null)
                {
                    return scGame.InstallDirectory;
                }
            }
            catch (Exception ex)
            {
                logger.Debug(ex, "Could not resolve Star Citizen install directory from Playnite database.");
            }

            var defaultPath = @"C:\Program Files\Roberts Space Industries\StarCitizen\LIVE";
            return Directory.Exists(defaultPath) ? defaultPath : string.Empty;
        }

        public void ApplyTelemetrySettings()
        {
            if (settings.Settings.AutoConnectTelemetry && !string.IsNullOrWhiteSpace(settings.Settings.TelemetryPassphrase))
            {
                Telemetry.ConfigureAndStart(
                    settings.Settings.TelemetryHost,
                    settings.Settings.TelemetryPort,
                    settings.Settings.TelemetryPassphrase);
            }
            else
            {
                Telemetry.Stop();
            }
        }

        private void OnTelemetrySessionCheckpointed(FlightSessionRecord record)
        {
            if (record == null || !settings.Settings.SaveFlightLog) return;
            FlightLogStorage.UpsertSession(GetPluginUserDataPath(), record, appendMarkdown: false);
        }

        private void OnTelemetrySessionCompleted(FlightSessionRecord record)
        {
            if (record == null || !settings.Settings.SaveFlightLog) return;
            FlightLogStorage.UpsertSession(GetPluginUserDataPath(), record, appendMarkdown: true);
        }

        private bool IsStarCitizen(Game game)
        {
            if (game == null) return false;
            return (!string.IsNullOrEmpty(game.GameId) && game.GameId.StartsWith("RSI_SC_", StringComparison.OrdinalIgnoreCase))
                || (!string.IsNullOrEmpty(game.Name) && game.Name.IndexOf("Star Citizen", StringComparison.OrdinalIgnoreCase) >= 0);
        }

        public override void OnApplicationStarted(OnApplicationStartedEventArgs args)
        {
            ApplyTelemetrySettings();
        }

        public override void OnApplicationStopped(OnApplicationStoppedEventArgs args)
        {
            Telemetry.Dispose();
        }

        public override void OnGameStarting(OnGameStartingEventArgs args)
        {
            if (!IsStarCitizen(args.Game)) return;

            if (settings.Settings.AutoConnectTelemetry &&
                !string.IsNullOrWhiteSpace(settings.Settings.TelemetryPassphrase) &&
                Telemetry.ConnectionState == TelemetryConnectionState.Disconnected)
            {
                Telemetry.ConfigureAndStart(
                    settings.Settings.TelemetryHost,
                    settings.Settings.TelemetryPort,
                    settings.Settings.TelemetryPassphrase);
            }
        }

        public override void OnGameStopped(OnGameStoppedEventArgs args)
        {
            if (!IsStarCitizen(args.Game)) return;
            Telemetry.FinalizeActiveSessionIfMeaningful(args.Game?.Name ?? "Star Citizen");
        }

        public override IEnumerable<SidebarItem> GetSidebarItems()
        {
            var iconPath = Path.Combine(GetPluginFolder(), "icon.png");

            yield return new SidebarItem
            {
                Title = "STAR CITIZEN TELEMETRY",
                Icon = iconPath,
                Type = SiderbarItemType.View,
                Visible = true,
                Opened = () => new StarCitizenTelemetrySidebarView(PlayniteApi, settings, Telemetry)
            };
        }

        public override IEnumerable<TopPanelItem> GetTopPanelItems()
        {
            if (!settings.Settings.ShowRsiStatusTopPanel) yield break;

            var iconPath = Path.Combine(GetPluginFolder(), "icon.png");

            yield return new TopPanelItem
            {
                Icon = iconPath,
                Title = "RSI Status",
                Visible = true,
                Activated = async () =>
                {
                    var status = await RsiStatusService.GetStatusAsync(true);
                    var details = status.GetStatusText();
                    foreach (var sys in status.Systems)
                    {
                        details += $"\n• {sys.Name}: {sys.Status}";
                    }

                    var clicked = PlayniteApi.Dialogs.ShowMessage(
                        $"RSI Server Status:\n\n{details}\n\nOpen the official RSI Status page in your browser?",
                        "RSI Status",
                        System.Windows.MessageBoxButton.YesNo,
                        System.Windows.MessageBoxImage.Information
                    );

                    if (clicked == System.Windows.MessageBoxResult.Yes)
                    {
                        Process.Start(new ProcessStartInfo("https://status.robertsspaceindustries.com/") { UseShellExecute = true });
                    }
                }
            };
        }

        public override IEnumerable<GameMenuItem> GetGameMenuItems(GetGameMenuItemsArgs args)
        {
            var scGames = args.Games.Where(IsStarCitizen).ToList();
            if (scGames.Count == 0) yield break;

            var firstGame = scGames[0];
            var installDir = !string.IsNullOrWhiteSpace(firstGame.InstallDirectory)
                ? firstGame.InstallDirectory
                : ResolveStarCitizenInstallDir();

            yield return new GameMenuItem
            {
                MenuSection = "Star Citizen Tools",
                Description = "Clear Shader Cache",
                Action = (a) =>
                {
                    var count = GameMaintenance.ClearShaderCache();
                    PlayniteApi.Dialogs.ShowMessage(
                        $"Shader cache cleared ({count} items deleted).",
                        "Star Citizen Maintenance",
                        System.Windows.MessageBoxButton.OK,
                        System.Windows.MessageBoxImage.Information
                    );
                }
            };

            yield return new GameMenuItem
            {
                MenuSection = "Star Citizen Tools",
                Description = "Backup Keybinds (actionmaps.xml)",
                Action = (a) =>
                {
                    var ok = GameMaintenance.BackupActionMaps(installDir);
                    PlayniteApi.Dialogs.ShowMessage(
                        ok ? "actionmaps.xml backed up successfully!" : "actionmaps.xml could not be found.",
                        "Star Citizen Backup",
                        System.Windows.MessageBoxButton.OK,
                        ok ? System.Windows.MessageBoxImage.Information : System.Windows.MessageBoxImage.Warning
                    );
                }
            };

            yield return new GameMenuItem
            {
                MenuSection = "Star Citizen Tools",
                Description = "Open Screenshots Folder",
                Action = (a) => GameMaintenance.OpenScreenshotsFolder(installDir)
            };

            yield return new GameMenuItem
            {
                MenuSection = "Star Citizen Tools",
                Description = "Open Log Backups Folder",
                Action = (a) => GameMaintenance.OpenLogBackupsFolder(installDir)
            };

            yield return new GameMenuItem
            {
                MenuSection = "Star Citizen Tools",
                Description = "View Game.log",
                Action = (a) => GameMaintenance.OpenGameLog(installDir)
            };

            yield return new GameMenuItem
            {
                MenuSection = "Star Citizen Tools",
                Description = "Erkul DPS Calculator",
                Action = (a) => Process.Start(new ProcessStartInfo("https://www.erkul.games/live/calculator") { UseShellExecute = true })
            };

            yield return new GameMenuItem
            {
                MenuSection = "Star Citizen Tools",
                Description = "SC-Trade Tools",
                Action = (a) => Process.Start(new ProcessStartInfo("https://sc-trade.tools/") { UseShellExecute = true })
            };

            yield return new GameMenuItem
            {
                MenuSection = "Star Citizen Tools",
                Description = "CIG Patch Notes (Comm-Link)",
                Action = (a) => Process.Start(new ProcessStartInfo("https://robertsspaceindustries.com/comm-link") { UseShellExecute = true })
            };

            yield return new GameMenuItem
            {
                MenuSection = "Star Citizen Tools",
                Description = "Telemetry Settings...",
                Action = (a) => PlayniteApi.MainView.OpenPluginSettings(Id)
            };
        }

        public override ISettings GetSettings(bool firstRunSettings)
        {
            return settings;
        }

        public override UserControl GetSettingsView(bool firstRunSettings)
        {
            return new StarCitizenTelemetrySettingsView();
        }
    }
}
