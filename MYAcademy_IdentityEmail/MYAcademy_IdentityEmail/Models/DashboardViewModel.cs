namespace MYAcademy_IdentityEmail.Models
{
    public class DashboardViewModel
    {
        public string FullName { get; set; } = "";

        public int InboxCount { get; set; }
        public int SentCount { get; set; }
        public int UnreadCount { get; set; }
        public int StarredCount { get; set; }
        public int DraftCount { get; set; }
        public int TrashCount { get; set; }

        // Son 7 günlük grafik verisi
        public List<string> ChartLabels { get; set; } = new();
        public List<int> ReceivedSeries { get; set; } = new();
        public List<int> SentSeries { get; set; } = new();

        public List<MessageListItemViewModel> RecentMessages { get; set; } = new();
    }
}