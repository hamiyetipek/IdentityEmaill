namespace MYAcademy_IdentityEmail.Models
{
    public class NavbarViewModel
    {
        public string FullName { get; set; } = "";
        public string Email { get; set; } = "";
        public string Initials { get; set; } = "";
        public string? ImageUrl { get; set; }
        public int UnreadCount { get; set; }
    }
}