namespace ColdBlocker.Models
{
    public class BlockedApplication
    {
        public long Id { get; set; }

        public string AppName { get; set; } = string.Empty;

        public string ExecutablePath { get; set; } = string.Empty;
    }
}