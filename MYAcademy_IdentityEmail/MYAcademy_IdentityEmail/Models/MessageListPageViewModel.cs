namespace MYAcademy_IdentityEmail.Models
{
    public class MessageListPageViewModel
    {
        public string Title { get; set; } = "";
        public string Subtitle { get; set; } = "";
        public string Icon { get; set; } = "bi-inbox";
        public string EmptyText { get; set; } = "";
        public List<MessageListItemViewModel> Items { get; set; } = new();
    }
}