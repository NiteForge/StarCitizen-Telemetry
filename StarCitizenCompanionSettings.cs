using Playnite.SDK;
using Playnite.SDK.Data;
using System.Collections.Generic;

namespace StarCitizenCompanion
{
    public class StarCitizenCompanionSettings : ObservableObject
    {
        private string telemetryHost = "127.0.0.1";
        private int telemetryPort = 2942;
        private string telemetryPassphrase = string.Empty;
        private bool autoConnectTelemetry = true;
        private bool saveFlightLog = true;
        private bool enableQuickActions = true;
        private bool showRsiStatusTopPanel = true;
        private string installDirectoryOverride = string.Empty;

        public string TelemetryHost
        {
            get => telemetryHost;
            set => SetValue(ref telemetryHost, value);
        }

        public int TelemetryPort
        {
            get => telemetryPort;
            set => SetValue(ref telemetryPort, value);
        }

        public string TelemetryPassphrase
        {
            get => telemetryPassphrase;
            set => SetValue(ref telemetryPassphrase, value);
        }

        public bool AutoConnectTelemetry
        {
            get => autoConnectTelemetry;
            set => SetValue(ref autoConnectTelemetry, value);
        }

        public bool SaveFlightLog
        {
            get => saveFlightLog;
            set => SetValue(ref saveFlightLog, value);
        }

        public bool EnableQuickActions
        {
            get => enableQuickActions;
            set => SetValue(ref enableQuickActions, value);
        }

        public bool ShowRsiStatusTopPanel
        {
            get => showRsiStatusTopPanel;
            set => SetValue(ref showRsiStatusTopPanel, value);
        }

        public string InstallDirectoryOverride
        {
            get => installDirectoryOverride;
            set => SetValue(ref installDirectoryOverride, value);
        }
    }

    public class StarCitizenCompanionSettingsViewModel : ObservableObject, ISettings
    {
        public readonly StarCitizenCompanion Plugin;
        private StarCitizenCompanionSettings editingClone;

        private StarCitizenCompanionSettings settings;
        public StarCitizenCompanionSettings Settings
        {
            get => settings;
            set
            {
                settings = value;
                OnPropertyChanged();
            }
        }

        public StarCitizenCompanionSettingsViewModel(StarCitizenCompanion plugin)
        {
            Plugin = plugin;
            var savedSettings = plugin.LoadPluginSettings<StarCitizenCompanionSettings>();
            Settings = savedSettings ?? new StarCitizenCompanionSettings();
        }

        public void BeginEdit()
        {
            editingClone = Serialization.GetClone(Settings);
        }

        public void CancelEdit()
        {
            Settings = editingClone;
        }

        public void EndEdit()
        {
            if (Settings.TelemetryPassphrase != null)
            {
                Settings.TelemetryPassphrase = Settings.TelemetryPassphrase.Trim();
            }
            Plugin.SavePluginSettings(Settings);
            Plugin.ApplyTelemetrySettings();
        }

        public bool VerifySettings(out List<string> errors)
        {
            errors = new List<string>();

            if (Settings.TelemetryPort < 1 || Settings.TelemetryPort > 65535)
            {
                errors.Add("Telemetry port must be between 1 and 65535 (default: 2942).");
            }

            if (!TelemetryService.ValidatePassphrase(Settings.TelemetryPassphrase, out _, out var passphraseError))
            {
                errors.Add(passphraseError);
            }

            return errors.Count == 0;
        }
    }
}
