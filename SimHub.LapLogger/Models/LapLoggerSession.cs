using System;

namespace SimHub.LapLogger.Models
{
    public class LapLoggerSession
    {
        public DateTime StartedAt { get; set; }

        public DateTime? EndedAt { get; set; }

        public string Game { get; set; }

        public string TrackId { get; set; }

        public string TrackConfig { get; set; }

        public double TrackLength { get; set; }

        public string CarId { get; set; }

        public string CarModel { get; set; }

        public string CarClass { get; set; }

        public double BestLap { get; set; }

        public int TotalLaps { get; set; }
    }
}
