using System.ComponentModel.DataAnnotations;

namespace MYAcademy_IdentityEmail.Models
{
    public class ConfirmEmailViewModel
    {
        public string Email { get; set; } = null!;

        [Required(ErrorMessage = "Doğrulama kodu zorunludur.")]
        [RegularExpression(@"^\d{6}$", ErrorMessage = "Kod 6 haneli bir sayı olmalıdır.")]
        public string Code { get; set; } = null!;
    }
}