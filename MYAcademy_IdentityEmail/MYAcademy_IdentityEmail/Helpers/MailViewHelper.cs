using System.Globalization;

namespace MYAcademy_IdentityEmail.Helpers
{
    public static class MailViewHelper
    {
        private static readonly CultureInfo Tr = new CultureInfo("tr-TR");
        private static readonly string[] AvatarClasses =
            { "avatar-sage", "avatar-mist", "avatar-sand", "avatar-peach", "avatar-stone", "avatar-rose" };
        public static string Initials(string name)
        {
            var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return "?";
            if (parts.Length == 1) return parts[0].Substring(0, Math.Min(2, parts[0].Length)).ToUpper(Tr);
            return (parts[0][0].ToString() + parts[^1][0]).ToUpper(Tr);
        }

        public static string AvatarClass(string? email)
        {
            var sum = (email ?? "").Sum(c => (int)c);
            return AvatarClasses[sum % AvatarClasses.Length];
        }

        public static string FormatDate(DateTime date)
        {
            var today = DateTime.Today;
            if (date.Date == today) return date.ToString("HH:mm", Tr);
            if (date.Date == today.AddDays(-1)) return "Dün";
            if (date.Year == today.Year) return date.ToString("d MMM", Tr);
            return date.ToString("d MMM yyyy", Tr);
        }

        public static string LabelClass(string? categoryName) => categoryName?.Trim().ToLower(Tr) switch
        {
            "iş" => "label-work",
            "kişisel" => "label-personal",
            "önemli" => "label-important",
            "finans" => "label-invoice",
            "eğitim" => "label-support",
            _ => "label-other"
        };
    }
}