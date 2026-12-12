using System.Net;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MYAcademy_IdentityEmail.Entities;
using MYAcademy_IdentityEmail.Models;
using MYAcademy_IdentityEmail.Services;

namespace MYAcademy_IdentityEmail.Controllers
{
    [AllowAnonymous]
    public class PasswordController : Controller
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly IEmailService _emailService;
        private readonly ILogger<PasswordController> _logger;

        public PasswordController(UserManager<AppUser> userManager, IEmailService emailService, ILogger<PasswordController> logger)
        {
            _userManager = userManager;
            _emailService = emailService;
            _logger = logger;
        }

        [HttpGet]
        public IActionResult ForgotPassword()
        {
            return View(new ForgotPasswordViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _userManager.FindByEmailAsync(model.Email.Trim());

            
            if (user != null && user.EmailConfirmed)
            {
                try
                {
                    var token = await _userManager.GeneratePasswordResetTokenAsync(user);
                    var link = Url.Action("ResetPassword", "Password", new { email = user.Email, token }, Request.Scheme)!;

                    var textBody = "Merhaba " + user.Name + ",\n\n"
                        + "Şifrenizi sıfırlamak için aşağıdaki bağlantıyı açın. Bağlantı 1 saat geçerlidir.\n\n"
                        + link + "\n\n"
                        + "Bu isteği siz yapmadıysanız bu e-postayı yok sayabilirsiniz.";

                    var htmlBody = "<p>Merhaba " + WebUtility.HtmlEncode(user.Name) + ",</p>"
                        + "<p>Şifrenizi sıfırlamak için aşağıdaki bağlantıya tıklayın. Bağlantı 1 saat geçerlidir.</p>"
                        + "<p><a href=\"" + WebUtility.HtmlEncode(link) + "\">Şifremi sıfırla</a></p>"
                        + "<p>Bu isteği siz yapmadıysanız bu e-postayı yok sayabilirsiniz.</p>";

                    await _emailService.SendAsync(user.Name + " " + user.Surname, user.Email!, "Şifre Sıfırlama", textBody, htmlBody);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Şifre sıfırlama e-postası gönderilemedi.");
                }
            }

            TempData["Success"] = "Bu e-posta adresiyle kayıtlı bir hesap varsa, şifre sıfırlama bağlantısı gönderildi. Lütfen e-postanızı kontrol edin.";
            return RedirectToAction("ForgotPassword");
        }

        [HttpGet]
        public IActionResult ResetPassword(string? email, string? token)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(token))
            {
                TempData["Error"] = "Şifre sıfırlama bağlantısı geçersiz. Lütfen yeni bir bağlantı isteyin.";
                return RedirectToAction("ForgotPassword");
            }

            return View(new ResetPasswordViewModel { Email = email, Token = token });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _userManager.FindByEmailAsync(model.Email);
            if (user == null)
            {
                TempData["Error"] = "Şifre sıfırlama bağlantısı geçersiz. Lütfen yeni bir bağlantı isteyin.";
                return RedirectToAction("ForgotPassword");
            }

            var result = await _userManager.ResetPasswordAsync(user, model.Token, model.Password);
            if (!result.Succeeded)
            {
                if (result.Errors.Any(e => e.Code == "InvalidToken"))
                {
                    TempData["Error"] = "Bağlantı geçersiz ya da süresi dolmuş. Lütfen yeni bir bağlantı isteyin.";
                    return RedirectToAction("ForgotPassword");
                }

                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(nameof(model.Password), error.Description);
                }
                return View(model);
            }

            // Hesap kilitliyse kilidi aç: kullanıcı e-postasına erişimini kanıtladı
            await _userManager.SetLockoutEndDateAsync(user, null);
            await _userManager.ResetAccessFailedCountAsync(user);

            TempData["Success"] = "Şifreniz güncellendi. Yeni şifrenizle giriş yapabilirsiniz.";
            return RedirectToAction("SignIn", "Login");
        }
    }
}