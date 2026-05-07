using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace SimHub.LapLogger.ViewModels
{
    internal class SimHubLapLoggerPluginUIModel : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;

        public List<string> DatabaseTypes { get; } = new List<string> { "MySQL", "SQLite" };

        private bool _enabled;
        public bool Enabled
        {
            get => _enabled;
            set { _enabled = value; OnPropertyChanged(); }
        }

        private string _databaseType;
        public string DatabaseType
        {
            get => _databaseType;
            set
            {
                _databaseType = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsMySqlSelected));
                OnPropertyChanged(nameof(IsSqliteSelected));
            }
        }

        public bool IsMySqlSelected => string.Equals(_databaseType, "MySQL", System.StringComparison.OrdinalIgnoreCase);

        public bool IsSqliteSelected => string.Equals(_databaseType, "SQLite", System.StringComparison.OrdinalIgnoreCase);

        private string _mySqlHost;
        public string MySqlHost
        {
            get => _mySqlHost;
            set { _mySqlHost = value; OnPropertyChanged(); }
        }

        private int _mySqlPort;
        public int MySqlPort
        {
            get => _mySqlPort;
            set { _mySqlPort = value; OnPropertyChanged(); }
        }

        private string _mySqlDatabase;
        public string MySqlDatabase
        {
            get => _mySqlDatabase;
            set { _mySqlDatabase = value; OnPropertyChanged(); }
        }

        private string _mySqlUsername;
        public string MySqlUsername
        {
            get => _mySqlUsername;
            set { _mySqlUsername = value; OnPropertyChanged(); }
        }

        private string _mySqlPassword;
        public string MySqlPassword
        {
            get => _mySqlPassword;
            set { _mySqlPassword = value; OnPropertyChanged(); }
        }

        private string _sqliteFilePath;
        public string SqliteFilePath
        {
            get => _sqliteFilePath;
            set { _sqliteFilePath = value; OnPropertyChanged(); }
        }

        private int _sessionTimeoutSeconds;
        public int SessionTimeoutSeconds
        {
            get => _sessionTimeoutSeconds;
            set { _sessionTimeoutSeconds = value; OnPropertyChanged(); }
        }

        private double _minimumLapTimeSeconds;
        public double MinimumLapTimeSeconds
        {
            get => _minimumLapTimeSeconds;
            set { _minimumLapTimeSeconds = value; OnPropertyChanged(); }
        }

        private bool _autoCreateTables;
        public bool AutoCreateTables
        {
            get => _autoCreateTables;
            set { _autoCreateTables = value; OnPropertyChanged(); }
        }

        private string _statusMessage;
        public string StatusMessage
        {
            get => _statusMessage;
            set { _statusMessage = value; OnPropertyChanged(); }
        }

        protected void OnPropertyChanged([CallerMemberName] string propertyName = "")
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
