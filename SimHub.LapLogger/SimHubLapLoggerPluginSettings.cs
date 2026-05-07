namespace SimHub.LapLogger
{
    /// <summary>
    /// Plugin settings persisted via SimHub's common settings store.
    /// Keep simple/serializable so SimHub's JSON.NET round-trip works cleanly.
    /// </summary>
    public class SimHubLapLoggerPluginSettings
    {
        public bool Enabled { get; set; } = true;

        public string DatabaseType { get; set; } = "MySQL";

        public string MySqlHost { get; set; } = "localhost";

        public int MySqlPort { get; set; } = 3306;

        public string MySqlDatabase { get; set; } = "simhub_tracker";

        public string MySqlUsername { get; set; } = "root";

        public string MySqlPassword { get; set; } = "";

        public string SqliteFilePath { get; set; } = @"C:\SimHubLapLogger\simhub_tracker.db";

        public int SessionTimeoutSeconds { get; set; } = 60;

        public double MinimumLapTimeSeconds { get; set; } = 15.0;

        public bool AutoCreateTables { get; set; } = true;
    }
}
