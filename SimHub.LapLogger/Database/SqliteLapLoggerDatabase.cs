using System;
using System.Data.SQLite;
using System.IO;
using SimHub.LapLogger.Models;

namespace SimHub.LapLogger.Database
{
    public class SqliteLapLoggerDatabase : ILapLoggerDatabase
    {
        private readonly SimHubLapLoggerPluginSettings _settings;

        public SqliteLapLoggerDatabase(SimHubLapLoggerPluginSettings settings)
        {
            _settings = settings;
        }

        private string ConnectionString
        {
            get
            {
                var builder = new SQLiteConnectionStringBuilder
                {
                    DataSource = _settings.SqliteFilePath,
                    ForeignKeys = true,
                    Pooling = false
                };
                return builder.ConnectionString;
            }
        }

        private void EnsureDirectory()
        {
            var dir = Path.GetDirectoryName(_settings.SqliteFilePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }
        }

        public bool TestConnection(out string message)
        {
            try
            {
                EnsureDirectory();
                using (var conn = new SQLiteConnection(ConnectionString))
                {
                    conn.Open();
                    using (var cmd = conn.CreateCommand())
                    {
                        cmd.CommandText = "SELECT sqlite_version();";
                        var version = cmd.ExecuteScalar()?.ToString();
                        message = "Connected to SQLite " + version + " at '" + _settings.SqliteFilePath + "'.";
                    }
                }
                return true;
            }
            catch (Exception ex)
            {
                message = "SQLite connection failed: " + ex.Message;
                return false;
            }
        }

        public void EnsureSchema()
        {
            EnsureDirectory();
            using (var conn = new SQLiteConnection(ConnectionString))
            {
                conn.Open();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = LapLoggerSchema.SqliteSessions;
                    cmd.ExecuteNonQuery();
                }
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = LapLoggerSchema.SqliteLaps;
                    cmd.ExecuteNonQuery();
                }
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = LapLoggerSchema.SqliteLapsIndex;
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public int CreateSession(LapLoggerSession session)
        {
            using (var conn = new SQLiteConnection(ConnectionString))
            {
                conn.Open();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = @"
INSERT INTO sessions (started_at, ended_at, game, track_id, track_config, track_length, car_id, car_model, car_class, best_lap, total_laps)
VALUES (@started_at, NULL, @game, @track_id, @track_config, @track_length, @car_id, @car_model, @car_class, @best_lap, @total_laps);
SELECT last_insert_rowid();";
                    cmd.Parameters.AddWithValue("@started_at", FormatDate(session.StartedAt));
                    cmd.Parameters.AddWithValue("@game", (object)session.Game ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@track_id", (object)session.TrackId ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@track_config", (object)session.TrackConfig ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@track_length", session.TrackLength);
                    cmd.Parameters.AddWithValue("@car_id", (object)session.CarId ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@car_model", (object)session.CarModel ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@car_class", (object)session.CarClass ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@best_lap", session.BestLap);
                    cmd.Parameters.AddWithValue("@total_laps", session.TotalLaps);

                    var id = cmd.ExecuteScalar();
                    return Convert.ToInt32(id);
                }
            }
        }

        public void UpdateSessionSummary(int sessionId, double bestLap, int totalLaps)
        {
            using (var conn = new SQLiteConnection(ConnectionString))
            {
                conn.Open();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "UPDATE sessions SET best_lap = @best_lap, total_laps = @total_laps WHERE id = @id;";
                    cmd.Parameters.AddWithValue("@best_lap", bestLap);
                    cmd.Parameters.AddWithValue("@total_laps", totalLaps);
                    cmd.Parameters.AddWithValue("@id", sessionId);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public void CloseSession(int sessionId, DateTime endedAt, double bestLap, int totalLaps)
        {
            using (var conn = new SQLiteConnection(ConnectionString))
            {
                conn.Open();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "UPDATE sessions SET ended_at = @ended_at, best_lap = @best_lap, total_laps = @total_laps WHERE id = @id AND ended_at IS NULL;";
                    cmd.Parameters.AddWithValue("@ended_at", FormatDate(endedAt));
                    cmd.Parameters.AddWithValue("@best_lap", bestLap);
                    cmd.Parameters.AddWithValue("@total_laps", totalLaps);
                    cmd.Parameters.AddWithValue("@id", sessionId);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public void InsertLap(LapLoggerLap lap)
        {
            using (var conn = new SQLiteConnection(ConnectionString))
            {
                conn.Open();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = @"
INSERT INTO laps (session_id, lap_number, lap_time, best_lap_time, fuel_remaining, position_num, abs_level, tc_level,
                  tyre_temp_fl, tyre_temp_fr, tyre_temp_rl, tyre_temp_rr,
                  tyre_wear_fl, tyre_wear_fr, tyre_wear_rl, tyre_wear_rr, created_at)
VALUES (@session_id, @lap_number, @lap_time, @best_lap_time, @fuel_remaining, @position_num, @abs_level, @tc_level,
        @tyre_temp_fl, @tyre_temp_fr, @tyre_temp_rl, @tyre_temp_rr,
        @tyre_wear_fl, @tyre_wear_fr, @tyre_wear_rl, @tyre_wear_rr, @created_at);";

                    cmd.Parameters.AddWithValue("@session_id", lap.SessionId);
                    cmd.Parameters.AddWithValue("@lap_number", lap.LapNumber);
                    cmd.Parameters.AddWithValue("@lap_time", lap.LapTime);
                    cmd.Parameters.AddWithValue("@best_lap_time", lap.BestLapTime);
                    cmd.Parameters.AddWithValue("@fuel_remaining", lap.FuelRemaining);
                    cmd.Parameters.AddWithValue("@position_num", lap.Position);
                    cmd.Parameters.AddWithValue("@abs_level", lap.AbsLevel);
                    cmd.Parameters.AddWithValue("@tc_level", lap.TcLevel);
                    cmd.Parameters.AddWithValue("@tyre_temp_fl", lap.TyreTempFl);
                    cmd.Parameters.AddWithValue("@tyre_temp_fr", lap.TyreTempFr);
                    cmd.Parameters.AddWithValue("@tyre_temp_rl", lap.TyreTempRl);
                    cmd.Parameters.AddWithValue("@tyre_temp_rr", lap.TyreTempRr);
                    cmd.Parameters.AddWithValue("@tyre_wear_fl", lap.TyreWearFl);
                    cmd.Parameters.AddWithValue("@tyre_wear_fr", lap.TyreWearFr);
                    cmd.Parameters.AddWithValue("@tyre_wear_rl", lap.TyreWearRl);
                    cmd.Parameters.AddWithValue("@tyre_wear_rr", lap.TyreWearRr);
                    cmd.Parameters.AddWithValue("@created_at", FormatDate(lap.CreatedAt));
                    cmd.ExecuteNonQuery();
                }
            }
        }

        private static string FormatDate(DateTime value)
        {
            return value.ToString("yyyy-MM-dd HH:mm:ss");
        }
    }
}
