using System;
using SimHub.LapLogger.Models;

namespace SimHub.LapLogger.Database
{
    public interface ILapLoggerDatabase
    {
        void EnsureSchema();

        bool TestConnection(out string message);

        int CreateSession(LapLoggerSession session);

        void UpdateSessionSummary(int sessionId, double bestLap, int totalLaps);

        void CloseSession(int sessionId, DateTime endedAt, double bestLap, int totalLaps);

        void InsertLap(LapLoggerLap lap);
    }
}
