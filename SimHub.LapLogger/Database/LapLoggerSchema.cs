namespace SimHub.LapLogger.Database
{
    /// <summary>
    /// Centralised DDL strings so MySQL and SQLite implementations stay in sync.
    /// </summary>
    internal static class LapLoggerSchema
    {
        public const string MySqlSessions = @"
CREATE TABLE IF NOT EXISTS sessions (
    id INT AUTO_INCREMENT PRIMARY KEY,
    started_at DATETIME NOT NULL,
    ended_at DATETIME NULL,
    game VARCHAR(100) NULL,
    track_id VARCHAR(255) NULL,
    track_config VARCHAR(255) NULL,
    track_length DOUBLE NULL,
    car_id VARCHAR(255) NULL,
    car_model VARCHAR(255) NULL,
    car_class VARCHAR(255) NULL,
    best_lap DOUBLE NOT NULL DEFAULT 0,
    total_laps INT NOT NULL DEFAULT 0
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;";

        public const string MySqlLaps = @"
CREATE TABLE IF NOT EXISTS laps (
    id INT AUTO_INCREMENT PRIMARY KEY,
    session_id INT NOT NULL,
    lap_number INT NOT NULL,
    lap_time DOUBLE NULL,
    best_lap_time DOUBLE NULL,
    fuel_remaining DOUBLE NULL,
    position_num INT NULL,
    abs_level INT NULL,
    tc_level INT NULL,
    tyre_temp_fl DOUBLE NULL,
    tyre_temp_fr DOUBLE NULL,
    tyre_temp_rl DOUBLE NULL,
    tyre_temp_rr DOUBLE NULL,
    tyre_wear_fl DOUBLE NULL,
    tyre_wear_fr DOUBLE NULL,
    tyre_wear_rl DOUBLE NULL,
    tyre_wear_rr DOUBLE NULL,
    created_at DATETIME NOT NULL,
    INDEX idx_laps_session_id (session_id),
    CONSTRAINT fk_laps_session FOREIGN KEY (session_id) REFERENCES sessions(id) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;";

        public const string SqliteSessions = @"
CREATE TABLE IF NOT EXISTS sessions (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    started_at TEXT NOT NULL,
    ended_at TEXT NULL,
    game TEXT NULL,
    track_id TEXT NULL,
    track_config TEXT NULL,
    track_length REAL NULL,
    car_id TEXT NULL,
    car_model TEXT NULL,
    car_class TEXT NULL,
    best_lap REAL NOT NULL DEFAULT 0,
    total_laps INTEGER NOT NULL DEFAULT 0
);";

        public const string SqliteLaps = @"
CREATE TABLE IF NOT EXISTS laps (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    session_id INTEGER NOT NULL,
    lap_number INTEGER NOT NULL,
    lap_time REAL NULL,
    best_lap_time REAL NULL,
    fuel_remaining REAL NULL,
    position_num INTEGER NULL,
    abs_level INTEGER NULL,
    tc_level INTEGER NULL,
    tyre_temp_fl REAL NULL,
    tyre_temp_fr REAL NULL,
    tyre_temp_rl REAL NULL,
    tyre_temp_rr REAL NULL,
    tyre_wear_fl REAL NULL,
    tyre_wear_fr REAL NULL,
    tyre_wear_rl REAL NULL,
    tyre_wear_rr REAL NULL,
    created_at TEXT NOT NULL,
    FOREIGN KEY (session_id) REFERENCES sessions(id) ON DELETE CASCADE
);";

        public const string SqliteLapsIndex = @"
CREATE INDEX IF NOT EXISTS idx_laps_session_id ON laps(session_id);";
    }
}
