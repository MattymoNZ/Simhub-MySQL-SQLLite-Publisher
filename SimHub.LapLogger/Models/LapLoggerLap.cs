using System;

namespace SimHub.LapLogger.Models
{
    public class LapLoggerLap
    {
        public int SessionId { get; set; }

        public int LapNumber { get; set; }

        public double LapTime { get; set; }

        public double BestLapTime { get; set; }

        public double FuelRemaining { get; set; }

        public int Position { get; set; }

        public int AbsLevel { get; set; }

        public int TcLevel { get; set; }

        public double TyreTempFl { get; set; }

        public double TyreTempFr { get; set; }

        public double TyreTempRl { get; set; }

        public double TyreTempRr { get; set; }

        public double TyreWearFl { get; set; }

        public double TyreWearFr { get; set; }

        public double TyreWearRl { get; set; }

        public double TyreWearRr { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}
