using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MYAcademy_IdentityEmail.Entities;
using MYAcademy_IdentityEmail.Models;
using MYAcademy_IdentityEmail.Services;

namespace MYAcademy_IdentityEmail.Controllers
{
    public class RegisterController : Controller
    {
        private const int CodeLifetimeMinutes = 10;
        private const int ResendWaitSeconds = 60;

        private readonly UserManager<AppUser> _userManager;
        private readonly IEmailService _emailService;

        public RegisterController(UserManager<AppUser> userManager, IEmailService emailService)
        {
            _userManager = userManager;
            _emailService = emailService;
        }

        [HttpGet]
        public IActionResult SignUp()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SignUp(UserRegisterViewModel userRegisterViewModel)
        {
            if (!ModelState.IsValid)
            {
                return View(userRegisterViewModel);
            }

            AppUser appUser = new AppUser()
            {
                Name = userRegisterViewModel.Name,
                Surname = userRegisterViewModel.Surname,
                Email = userRegisterViewModel.Email,
                UserName = userRegisterViewModel.Username
            };

            var result = await _userManager.CreateAsync(appUser, userRegisterViewModel.Password);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
                return View(userRegisterViewModel);
            }

            try
            {
                await SendCodeAsync(appUser);
                TempData["Success"] = "Hesabınız oluşturuldu. E-postanıza gönderdiğimiz kodu girin.";
            }
            catch
            {
                TempData["Error"] = "Doğrulama kodu gönderilemedi. \"Yeniden gönder\" butonunu deneyin.";
            }

            return RedirectToAction("ConfirmEmail", new { email = appUser.Email });
        }

        [HttpGet]
        public async Task<IActionResult> ConfirmEmail(string? email)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                return RedirectToAction("SignUp");
            }

            var user = await _userManager.FindByEmailAsync(email);
            if (user == null)
            {
                return RedirectToAction("SignUp");
            }
            if (user.EmailConfirmed)
            {
                return RedirectToAction("SignIn", "Login");
            }

            return View(new ConfirmEmailViewModel { Email = email });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmEmail(ConfirmEmailViewModel model)
        {
            if (string.IsNullOrWhiteSpace(model.Email))
            {
                return RedirectToAction("SignUp");
            }
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _userManager.FindByEmailAsync(model.Email);
            if (user == null)
            {
                return RedirectToAction("SignUp");
            }
            if (user.EmailConfirmed)
            {
                return RedirectToAction("SignIn", "Login");
            }

            if (await _userManager.IsLockedOutAsync(user))
            {
                ModelState.AddModelError(string.Empty, "Çok fazla hatalı deneme yaptınız. Lütfen birkaç dakika sonra tekrar deneyin.");
                return View(model);
            }

            if (user.ValidCodeExpireDate == null || user.ValidCodeExpireDate < DateTime.UtcNow)
            {
                ModelState.AddModelError(string.Empty, "Kodun süresi dolmuş. Lütfen yeni bir kod isteyin.");
                return View(model);
            }

            if (user.ValidCode?.ToString() != model.Code)
            {
                await _userManager.AccessFailedAsync(user);
                ModelState.AddModelError(string.Empty, "Doğrulama kodu hatalı.");
                return View(model);
            }

            user.EmailConfirmed = true;
            user.ValidCode = null;
            user.ValidCodeExpireDate = null;
            await _userManager.UpdateAsync(user);
            await _userManager.ResetAccessFailedCountAsync(user);

            TempData["Success"] = "E-posta adresiniz doğrulandı. Şimdi giriş yapabilirsiniz.";
            return RedirectToAction("SignIn", "Login");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResendCode(string? email)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                return RedirectToAction("SignUp");
            }

            var user = await _userManager.FindByEmailAsync(email);
            if (user == null)
            {
                return RedirectToAction("SignUp");
            }
            if (user.EmailConfirmed)
            {
                return RedirectToAction("SignIn", "Login");
            }

            if (user.ValidCodeExpireDate.HasValue)
            {
                var sentAt = user.ValidCodeExpireDate.Value.AddMinutes(-CodeLifetimeMinutes);
                var wait = sentAt.AddSeconds(ResendWaitSeconds) - DateTime.UtcNow;
                if (wait > TimeSpan.Zero)
                {
                    TempData["Error"] = $"Yeni kod istemek için {Math.Ceiling(wait.TotalSeconds)} saniye beklemelisiniz.";
                    return RedirectToAction("ConfirmEmail", new { email });
                }
            }

            try
            {
                await SendCodeAsync(user);
                TempData["Success"] = "Yeni doğrulama kodu e-postanıza gönderildi.";
            }
            catch
            {
                TempData["Error"] = "Mail gönderilemedi. Lütfen biraz sonra tekrar deneyin.";
            }

            return RedirectToAction("ConfirmEmail", new { email });
        }

        private async Task SendCodeAsync(AppUser user)
        {
            user.ValidCode = RandomNumberGenerator.GetInt32(100000, 1000000);
            user.ValidCodeExpireDate = DateTime.UtcNow.AddMinutes(CodeLifetimeMinutes);
            await _userManager.UpdateAsync(user);

            await _emailService.SendAsync(
                user.Name + " " + user.Surname,
                user.Email!,
                "Doğrulama Kodu",
                "Doğrulama kodunuz: " + user.ValidCode + "\nBu kod " + CodeLifetimeMinutes + " dakika geçerlidir.");
        }
    }
}