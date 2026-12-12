namespace MYAcademy_IdentityEmail.Models
{
    public class SidebarViewModel
    {
        public int UnreadCount { get; set; }
        public int StarredCount { get; set; }
        public int DraftCount { get; set; }
        public string CurrentAction { get; set; } = "";
        public int? CurrentLabelId { get; set; }
        public List<SidebarLabelItem> Labels { get; set; } = new();
    }

    public class SidebarLabelItem
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public int Count { get; set; }
    }
}