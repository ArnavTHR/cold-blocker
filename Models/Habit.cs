namespace ColdBlocker.Models
{
    public class Habit
    {
        public long Id { get; set; }

        public string Name { get; set; } = "";

        public bool CompletedToday { get; set; }

        public int Streak { get; set; }

        public int TotalCompletions { get; set; }

        public string StreakText =>
            $"{Streak} day streak";

        public string CompletionText =>
            $"{TotalCompletions} total completions";
    }
}