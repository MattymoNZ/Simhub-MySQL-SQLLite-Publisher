using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Windows.Media;
using GameReaderCommon;
using SimHub.LapLogger.Database;
using SimHub.LapLogger.Models;
using SimHub.Plugins;

namespace SimHub.LapLogger
{
    [PluginDescription("Records SimHub session and lap summaries to MySQL or SQLite")]
    [PluginAuthor("Matty")]
    [PluginName("Lap Logger")]
    public class SimHubLapLoggerPlugin : IPlugin, IDataPlugin, IWPFSettingsV2
    {
        public SimHubLapLoggerPluginSettings Settings;

        public PluginManager PluginManager { get; set; }

        public ImageSource PictureIcon => this.ToIcon(Properties.Resources.sdkmenuicon);

        public string LeftMenuTitle => "Lap Logger";

        private ILapLoggerDatabase _database;
        private readonly object _databaseLock = new object();

        private int? _currentSessionId;
        private int _lastCompletedLaps;
        private double _currentBestLap;
        private DateTime _lastValidTelemetryAt;
        private bool _hadValidTelemetry;
        private bool _schemaReady;

        private BlockingCollection<Action> _workQueue;
        private Thread _workerThread;
        private CancellationTokenSource _cancellation;
        private Thread _timeoutThread;

        public void Init(PluginManager pluginManager)
        {
            SimHub.Logging.Current.Info("Lap Logger: starting plugin");

            Settings = this.ReadCommonSettings("GeneralSettings", () => new SimHubLapLoggerPluginSettings());

            _cancellation = new CancellationTokenSource();
            _workQueue = new BlockingCollection<Action>();
            _workerThread = new Thread(WorkerLoop) { IsBackground = true, Name = "LapLogger.Worker" };
            _workerThread.Start();

            _timeoutThread = new Thread(TimeoutLoop) { IsBackground = true, Name = "LapLogger.Timeout" };
            _timeoutThread.Start();

            ReloadDatabase();
        }

        public void DataUpdate(PluginManager pluginManager, ref GameData data)
        {
            if (!Settings.Enabled || !data.GameRunning || data.NewData == null)
            {
                return;
            }

            var newData = data.NewData;

            var trackId = newData.TrackId;
            var carModel = newData.CarModel;
            var game = data.GameName;

            if (string.IsNullOrEmpty(trackId) || string.IsNullOrEmpty(carModel))
            {
                return;
            }

            var speed = newData.SpeedKmh;
            var completedLaps = newData.CompletedLaps;
            var bestLap = newData.BestLapTime.TotalSeconds;
            var lastLap = newData.LastLapTime.TotalSeconds;

            _hadValidTelemetry = true;
            _lastValidTelemetryAt = DateTime.UtcNow;
            _currentBestLap = bestLap;

            if (!_currentSessionId.HasValue)
            {
                if (speed <= 0.0)
                {
                    return;
                }

                var session = new LapLoggerSession
                {
                    StartedAt = DateTime.Now,
                    Game = game,
                    TrackId = trackId,
                    TrackConfig = newData.TrackConfig,
                    TrackLength = newData.TrackLength,
                    CarId = newData.CarId,
                    CarModel = carModel,
                    CarClass = newData.CarClass,
                    BestLap = bestLap,
                    TotalLaps = completedLaps
                };

                _lastCompletedLaps = completedLaps;
                StartSession(session);
                return;
            }

            if (completedLaps > _lastCompletedLaps)
            {
                var lapDelta = completedLaps - _lastCompletedLaps;
                _lastCompletedLaps = completedLaps;

                if (lastLap >= Settings.MinimumLapTimeSeconds)
                {
                    var lap = new LapLoggerLap
                    {
                        SessionId = _currentSessionId.Value,
                        LapNumber = completedLaps,
                        LapTime = lastLap,
                        BestLapTime = bestLap,
                        FuelRemaining = newData.Fuel,
                        Position = newData.Position,
                        AbsLevel = newData.ABSLevel,
                        TcLevel = newData.TCLevel,
                        TyreTempFl = newData.TyreTemperatureFrontLeft,
                        TyreTempFr = newData.TyreTemperatureFrontRight,
                        TyreTempRl = newData.TyreTemperatureRearLeft,
                        TyreTempRr = newData.TyreTemperatureRearRight,
                        TyreWearFl = newData.TyreWearFrontLeft,
                        TyreWearFr = newData.TyreWearFrontRight,
                        TyreWearRl = newData.TyreWearRearLeft,
                        TyreWearRr = newData.TyreWearRearRight,
                        CreatedAt = DateTime.Now
                    };
                    QueueInsertLap(lap, bestLap, completedLaps);
                }
                else
                {
                    SimHub.Logging.Current.Info("Lap Logger: skipped lap " + completedLaps + " (" + lastLap.ToString("0.000") + "s < min " + Settings.MinimumLapTimeSeconds + "s); delta=" + lapDelta);
                    QueueUpdateSummary(_currentSessionId.Value, bestLap, completedLaps);
                }
            }
        }

        public void End(PluginManager pluginManager)
        {
            SimHub.Logging.Current.Info("Lap Logger: stopping plugin");

            try
            {
                if (_currentSessionId.HasValue)
                {
                    var sid = _currentSessionId.Value;
                    var bestLap = _currentBestLap;
                    var totalLaps = _lastCompletedLaps;
                    QueueAction(() =>
                    {
                        try
                        {
                            lock (_databaseLock)
                            {
                                _database?.CloseSession(sid, DateTime.Now, bestLap, totalLaps);
                            }
                        }
                        catch (Exception ex)
                        {
                            SimHub.Logging.Current.Error("Lap Logger: failed to close session on shutdown: " + ex.Message);
                        }
                    });
                }
            }
            finally
            {
                _cancellation?.Cancel();
                _workQueue?.CompleteAdding();

                try
                {
                    _workerThread?.Join(TimeSpan.FromSeconds(5));
                }
                catch { }

                this.SaveCommonSettings("GeneralSettings", Settings);
            }
        }

        public System.Windows.Controls.Control GetWPFSettingsControl(PluginManager pluginManager)
        {
            return new Settings.SimHubLapLoggerPluginUI(this);
        }

        /// <summary>
        /// Rebuilds the active database backend from current settings and
        /// (when AutoCreateTables) ensures schema exists. Safe to call from the UI thread.
        /// </summary>
        public void ReloadDatabase()
        {
            ILapLoggerDatabase newDb;
            try
            {
                if (string.Equals(Settings.DatabaseType, "SQLite", StringComparison.OrdinalIgnoreCase))
                {
                    newDb = new SqliteLapLoggerDatabase(Settings);
                }
                else
                {
                    newDb = new MySqlLapLoggerDatabase(Settings);
                }
            }
            catch (Exception ex)
            {
                SimHub.Logging.Current.Error("Lap Logger: failed to instantiate database backend: " + ex.Message);
                return;
            }

            lock (_databaseLock)
            {
                _database = newDb;
                _schemaReady = false;
            }

            if (Settings.AutoCreateTables)
            {
                QueueAction(() =>
                {
                    try
                    {
                        lock (_databaseLock)
                        {
                            _database?.EnsureSchema();
                            _schemaReady = true;
                        }
                        SimHub.Logging.Current.Info("Lap Logger: schema ready (" + Settings.DatabaseType + ")");
                    }
                    catch (Exception ex)
                    {
                        SimHub.Logging.Current.Error("Lap Logger: EnsureSchema failed: " + ex.Message);
                    }
                });
            }
            else
            {
                _schemaReady = true;
            }
        }

        private void StartSession(LapLoggerSession session)
        {
            _currentSessionId = -1;

            QueueAction(() =>
            {
                try
                {
                    lock (_databaseLock)
                    {
                        if (_database == null)
                        {
                            return;
                        }
                        if (!_schemaReady && Settings.AutoCreateTables)
                        {
                            _database.EnsureSchema();
                            _schemaReady = true;
                        }
                        var id = _database.CreateSession(session);
                        _currentSessionId = id;
                        SimHub.Logging.Current.Info("Lap Logger: started session #" + id + " (" + session.Game + " / " + session.TrackId + " / " + session.CarModel + ")");
                    }
                }
                catch (Exception ex)
                {
                    SimHub.Logging.Current.Error("Lap Logger: CreateSession failed: " + ex.Message);
                    _currentSessionId = null;
                }
            });
        }

        private void QueueInsertLap(LapLoggerLap lap, double bestLap, int totalLaps)
        {
            QueueAction(() =>
            {
                try
                {
                    lock (_databaseLock)
                    {
                        if (_database == null)
                        {
                            return;
                        }
                        if (lap.SessionId <= 0)
                        {
                            return;
                        }
                        _database.InsertLap(lap);
                        _database.UpdateSessionSummary(lap.SessionId, bestLap, totalLaps);
                    }
                    SimHub.Logging.Current.Info("Lap Logger: saved lap " + lap.LapNumber + " (" + lap.LapTime.ToString("0.000") + "s)");
                }
                catch (Exception ex)
                {
                    SimHub.Logging.Current.Error("Lap Logger: InsertLap failed: " + ex.Message);
                }
            });
        }

        private void QueueUpdateSummary(int sessionId, double bestLap, int totalLaps)
        {
            QueueAction(() =>
            {
                try
                {
                    lock (_databaseLock)
                    {
                        _database?.UpdateSessionSummary(sessionId, bestLap, totalLaps);
                    }
                }
                catch (Exception ex)
                {
                    SimHub.Logging.Current.Error("Lap Logger: UpdateSessionSummary failed: " + ex.Message);
                }
            });
        }

        private void QueueAction(Action action)
        {
            try
            {
                _workQueue?.Add(action);
            }
            catch (InvalidOperationException)
            {
                // Queue completed adding; we're shutting down.
            }
        }

        private void WorkerLoop()
        {
            try
            {
                foreach (var action in _workQueue.GetConsumingEnumerable(_cancellation.Token))
                {
                    try
                    {
                        action();
                    }
                    catch (Exception ex)
                    {
                        SimHub.Logging.Current.Error("Lap Logger: worker action threw: " + ex.Message);
                    }
                }
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                SimHub.Logging.Current.Error("Lap Logger: worker loop crashed: " + ex.Message);
            }
        }

        private void TimeoutLoop()
        {
            var token = _cancellation.Token;
            try
            {
                while (!token.IsCancellationRequested)
                {
                    Thread.Sleep(2000);

                    if (!_currentSessionId.HasValue || !_hadValidTelemetry)
                    {
                        continue;
                    }

                    var elapsed = (DateTime.UtcNow - _lastValidTelemetryAt).TotalSeconds;
                    if (elapsed >= Settings.SessionTimeoutSeconds)
                    {
                        var sid = _currentSessionId.Value;
                        var bestLap = _currentBestLap;
                        var totalLaps = _lastCompletedLaps;

                        _currentSessionId = null;
                        _lastCompletedLaps = 0;
                        _currentBestLap = 0;
                        _hadValidTelemetry = false;

                        if (sid > 0)
                        {
                            QueueAction(() =>
                            {
                                try
                                {
                                    lock (_databaseLock)
                                    {
                                        _database?.CloseSession(sid, DateTime.Now, bestLap, totalLaps);
                                    }
                                    SimHub.Logging.Current.Info("Lap Logger: closed session #" + sid + " after " + (int)elapsed + "s of inactivity");
                                }
                                catch (Exception ex)
                                {
                                    SimHub.Logging.Current.Error("Lap Logger: CloseSession failed: " + ex.Message);
                                }
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                SimHub.Logging.Current.Error("Lap Logger: timeout loop crashed: " + ex.Message);
            }
        }
    }
}
