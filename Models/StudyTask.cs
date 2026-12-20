using System;

namespace ColdBlocker.Models
{
    public class StudyTask
    {
        public long Id { get; set; }

        public string Subject { get; set; } =
            string.Empty;

        public string Objective { get; set; } =
            string.Empty;

        public DateTime ScheduledAt { get; set; }

        public int DurationMinutes { get; set; }

        public string Priority { get; set; } =
            "Medium";

        public bool IsHardBlock { get; set; }

        public bool IsCompleted { get; set; }

        public string ModeText =>
            IsHardBlock ? "HARD" : "SOFT";

        public string TimeText =>
            ScheduledAt.ToString("HH:mm");

        public string DateText =>
            ScheduledAt.ToString("dd MMM");

        public string DurationText =>
            $"{DurationMinutes} min";

        public string StatusText =>
            IsCompleted
                ? "Completed"
                : "Pending";

        public string PriorityColor =>
            Priority switch
            {
                "High" => "#FF6262",
                "Medium" => "#FBBF24",
                "Low" => "#86EFAC",
                _ => "#888888"
            };
    }
}