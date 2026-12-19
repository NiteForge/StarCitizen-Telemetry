using System.Windows;
using System.Windows.Controls;

namespace StarCitizenCompanion
{
    public partial class StarCitizenCompanionSettingsView : UserControl
    {
        private bool _updatingPassword;

        public StarCitizenCompanionSettingsView()
        {
            InitializeComponent();
            DataContextChanged += OnDataContextChanged;
            Loaded += OnLoaded;
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            SyncPasswordBoxFromViewModel();
        }

        private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            SyncPasswordBoxFromViewModel();
        }

        private void SyncPasswordBoxFromViewModel()
        {
            if (DataContext is StarCitizenCompanionSettingsViewModel vm && vm.Settings != null)
            {
                _updatingPassword = true;
                try
                {
                    var current = vm.Settings.TelemetryPassphrase ?? string.Empty;
                    if (PwdPassphrase.Password != current)
                    {
                        PwdPassphrase.Password = current;
                    }
                }
                finally
                {
                    _updatingPassword = false;
                }
            }
        }

        private void PwdPassphrase_PasswordChanged(object sender, RoutedEventArgs e)
        {
            if (_updatingPassword) return;
            if (DataContext is StarCitizenCompanionSettingsViewModel vm && vm.Settings != null)
            {
                vm.Settings.TelemetryPassphrase = PwdPassphrase.Password;
            }
        }

        private void ChkShowPassphrase_Changed(object sender, RoutedEventArgs e)
        {
            var show = ChkShowPassphrase.IsChecked == true;
            if (show)
            {
                TxtPassphrasePlain.Visibility = Visibility.Visible;
                PwdPassphrase.Visibility = Visibility.Collapsed;
            }
            else
            {
                SyncPasswordBoxFromViewModel();
                TxtPassphrasePlain.Visibility = Visibility.Collapsed;
                PwdPassphrase.Visibility = Visibility.Visible;
            }
        }

        private void BtnBrowseInstallDir_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is StarCitizenCompanionSettingsViewModel vm && vm.Plugin != null)
            {
                var selected = vm.Plugin.PlayniteApi.Dialogs.SelectFolder();
                if (!string.IsNullOrWhiteSpace(selected))
                {
                    vm.Settings.InstallDirectoryOverride = selected;
                }
            }
        }
    }
}
