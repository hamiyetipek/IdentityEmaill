using MYAcademy_IdentityEmail.Entities;

namespace MYAcademy_IdentityEmail.Models
{
    public class MessageDetailViewModel
    {
        public int MessageId { get; set; }
        public string Subject { get; set; } = "";
        public string MessageDetail { get; set; } = "";
        public string SenderName { get; set; } = "";
        public string SenderEmail { get; set; } = "";
        public string ReceiverName { get; set; } = "";
        public string ReceiverEmail { get; set; } = "";
        public DateTime SendDate { get; set; }
        public bool IsRead { get; set; }
        public bool IsReceiver { get; set; }
        public bool IsSender { get; set; }
        public bool IsStarred { get; set; }
        public int? CategoryId { get; set; }
        public string? CategoryName { get; set; }
        public List<Category> AllCategories { get; set; } = new();
    }
}