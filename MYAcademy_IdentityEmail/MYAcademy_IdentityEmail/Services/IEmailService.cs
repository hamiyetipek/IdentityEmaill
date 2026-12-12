namespace MYAcademy_IdentityEmail.Services
{
    public interface IEmailService
    {
        Task SendAsync(string toName, string toEmail, string subject, string body, string? htmlBody = null);
    }
}