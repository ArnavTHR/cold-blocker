namespace ColdBlocker.Models
{
    public class SessionState
    {
        public bool IsHardBlock { get; set; }

        public string Objective { get; set; } =
            string.Empty;

        public int DurationSeconds { get; set; }

        public long EndsAt { get; set; }

        public long? RecoveryEndsAt { get; set; }

        public int? PausedSeconds { get; set; }
    }
}