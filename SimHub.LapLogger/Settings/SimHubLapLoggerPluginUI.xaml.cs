using System;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using SimHub.LapLogger.Database;
using SimHub.LapLogger.ViewModels;

namespace SimHub.LapLogger.Settings
{
    public partial class SimHubLapLoggerPluginUI : UserControl
    {
        private readonly SimHubLapLoggerPlugin _plugin;
        private readonly SimHubLapLoggerPluginUIModel _model;

        public SimHubLapLoggerPluginUI(SimHubLapLoggerPlugin plugin)
        {
            InitializeComponent();
            _plugin = plugin;

            var s = plugin.Settings;
            _model = new SimHubLapLoggerPluginUIModel
            {
                Enabled = s.Enabled,
                DatabaseType = string.IsNullOrEmpty(s.DatabaseType) ? "MySQL" : s.DatabaseType,
                MySqlHost = s.MySqlHost,
                MySqlPort = s.MySqlPort,
                MySqlDatabase = s.MySqlDatabase,
                MySqlUsername = s.MySqlUsername,
                MySqlPassword = s.MySqlPassword,
                SqliteFilePath = s.SqliteFilePath,
                SessionTimeoutSeconds = s.SessionTimeoutSeconds,
                MinimumLapTimeSeconds = s.MinimumLapTimeSeconds,
                AutoCreateTables = s.AutoCreateTables,
                StatusMessage = string.Empty
            };

            DataContext = _model;
            MySqlPasswordBox.Password = s.MySqlPassword ?? string.Empty;
        }

        private void MySqlPasswordBox_OnPasswordChanged(object sender, RoutedEventArgs e)
        {
            if (_model != null && sender is PasswordBox pb)
            {
                _model.MySqlPassword = pb.Password;
            }
        }

        private void BrowseSqlite_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new SaveFileDialog
            {
                Title = "Select or create SQLite database file",
                Filter = "SQLite database (*.db;*.sqlite)|*.db;*.sqlite|All files (*.*)|*.*",
                FileName = string.IsNullOrEmpty(_model.SqliteFilePath) ? "simhub_tracker.db" : System.IO.Path.GetFileName(_model.SqliteFilePath),
                OverwritePrompt = false,
                CheckFileExists = false,
                AddExtension = true,
                DefaultExt = ".db"
            };

            try
            {
                var initialDir = string.IsNullOrEmpty(_model.SqliteFilePath)
                    ? null
                    : System.IO.Path.GetDirectoryName(_model.SqliteFilePath);
                if (!string.IsNullOrEmpty(initialDir) && System.IO.Directory.Exists(initialDir))
                {
                    dialog.InitialDirectory = initialDir;
                }
            }
            catch
            {
            }

            if (dialog.ShowDialog() == true)
            {
                _model.SqliteFilePath = dialog.FileName;
            }
        }

        private void TestConnection_Click(object sender, RoutedEventArgs e)
        {
            CommitModelToSettings();

            ILapLoggerDatabase db;
            if (string.Equals(_plugin.Settings.DatabaseType, "SQLite", StringComparison.OrdinalIgnoreCase))
            {
                db = new SqliteLapLoggerDatabase(_plugin.Settings);
            }
            else
            {
                db = new MySqlLapLoggerDatabase(_plugin.Settings);
            }

            _model.StatusMessage = "Testing connection...";

            try
            {
                if (db.TestConnection(out var message))
                {
                    _model.StatusMessage = "OK: " + message;
                }
                else
                {
                    _model.StatusMessage = "FAIL: " + message;
                }
            }
            catch (Exception ex)
            {
                _model.StatusMessage = "FAIL: " + ex.Message;
            }
        }

        private void ApplySettings_Click(object sender, RoutedEventArgs e)
        {
            CommitModelToSettings();
            _plugin.ReloadDatabase();
            _model.StatusMessage = "Settings applied. Database backend reloaded (" + _plugin.Settings.DatabaseType + ").";
        }

        private void CommitModelToSettings()
        {
            var s = _plugin.Settings;
            s.Enabled = _model.Enabled;
            s.DatabaseType = _model.DatabaseType;
            s.MySqlHost = _model.MySqlHost;
            s.MySqlPort = _model.MySqlPort;
            s.MySqlDatabase = _model.MySqlDatabase;
            s.MySqlUsername = _model.MySqlUsername;
            s.MySqlPassword = _model.MySqlPassword;
            s.SqliteFilePath = _model.SqliteFilePath;
            s.SessionTimeoutSeconds = _model.SessionTimeoutSeconds;
            s.MinimumLapTimeSeconds = _model.MinimumLapTimeSeconds;
            s.AutoCreateTables = _model.AutoCreateTables;
        }
    }
}
