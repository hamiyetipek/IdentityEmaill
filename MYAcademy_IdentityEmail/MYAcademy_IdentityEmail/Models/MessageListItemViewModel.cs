namespace MYAcademy_IdentityEmail.Models
{
    public class MessageListItemViewModel
    {
        public int MessageId { get; set; }
        public string PersonName { get; set; } = "";
        public string PersonEmail { get; set; } = "";
        public string Subject { get; set; } = "";
        public string Preview { get; set; } = "";
        public DateTime SendDate { get; set; }
        public bool IsRead { get; set; }
        public bool IsStarred { get; set; }
        public bool IsSent { get; set; }
        public int? CategoryId { get; set; }
        public string? CategoryName { get; set; }
    }
}