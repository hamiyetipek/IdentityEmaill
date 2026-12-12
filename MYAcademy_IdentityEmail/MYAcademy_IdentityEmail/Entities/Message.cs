namespace MYAcademy_IdentityEmail.Entities
{
    public class Message
    {
        public int MessageId { get; set; }
        public string ReceiverEmail { get; set; } = null!;
        public string SenderEmail { get; set; } = null!;
        public string Subject { get; set; } = null!;
        public DateTime SendDate { get; set; }
        public string MessageDetail { get; set; } = null!;
        public bool IsRead { get; set; }
        public bool IsDraft { get; set; }
        public bool IsStarredBySender { get; set; }
        public bool IsStarredByReceiver { get; set; }
        public bool IsDeletedBySender { get; set; }
        public bool IsDeletedByReceiver { get; set; }
        public bool IsPermanentlyDeletedBySender { get; set; }
        public bool IsPermanentlyDeletedByReceiver { get; set; }
        public int? SenderCategoryId { get; set; }
        public Category? SenderCategory { get; set; }

        public int? ReceiverCategoryId { get; set; }
        public Category? ReceiverCategory { get; set; }
    }
}