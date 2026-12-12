namespace MYAcademy_IdentityEmail.Models
{
    public class MailSettings
    {
        public string SenderName { get; set; } = null!;
        public string SenderEmail { get; set; } = null!;
        public string SmtpHost { get; set; } = null!;
        public int SmtpPort { get; set; }
        public string Password { get; set; } = null!;
    }
}