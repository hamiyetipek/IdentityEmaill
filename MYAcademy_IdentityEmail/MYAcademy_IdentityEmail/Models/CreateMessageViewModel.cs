using System.ComponentModel.DataAnnotations;

namespace MYAcademy_IdentityEmail.Models
{
    public class CreateMessageViewModel
    {
        // Taslak düzenleniyorsa taslağın numarası
        public int? DraftId { get; set; }

        [Required(ErrorMessage = "Alıcı e-posta adresi zorunludur.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
        public string ReceiverEmail { get; set; } = null!;

        [Required(ErrorMessage = "Konu zorunludur.")]
        [StringLength(200, ErrorMessage = "Konu en fazla 200 karakter olabilir.")]
        public string Subject { get; set; } = null!;

        [Required(ErrorMessage = "Mesaj içeriği zorunludur.")]
        [StringLength(5000, ErrorMessage = "Mesaj en fazla 5000 karakter olabilir.")]
        public string MessageDetail { get; set; } = null!;
    }
}