using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MYAcademy_IdentityEmail.Entities;
using MYAcademy_IdentityEmail.Models;

namespace MYAcademy_IdentityEmail.Controllers
{
    [Authorize]
    public class ProfileController : Controller
    {
        private const long MaxPhotoBytes = 2 * 1024 * 1024;
        private const string PhotoFolderUrl = "/uploads/profiles/";
        private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp" };

        private readonly UserManager<AppUser> _userManager;
        private readonly SignInManager<AppUser> _signInManager;
        private readonly IWebHostEnvironment _environment;

        public ProfileController(UserManager<AppUser> userManager, SignInManager<AppUser> signInManager, IWebHostEnvironment environment)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _environment = environment;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            return View(BuildPageModel(user));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateInfo([Bind(Prefix = "Info")] ProfileInfoViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            if (!ModelState.IsValid)
            {
                return View("Index", BuildPageModel(user, model, null));
            }

            user.Name = model.Name.Trim();
            user.Surname = model.Surname.Trim();

            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
            {
                TempData["Error"] = "Bilgileriniz güncellenemedi. Lütfen tekrar deneyin.";
                return RedirectToAction("Index");
            }

            TempData["Success"] = "Bilgileriniz güncellendi.";
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(3 * 1024 * 1024)]
        public async Task<IActionResult> UploadPhoto(IFormFile? photo)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            if (photo == null || photo.Length == 0)
            {
                TempData["Error"] = "Lütfen bir fotoğraf seçin.";
                return RedirectToAction("Index");
            }

            if (photo.Length > MaxPhotoBytes)
            {
                TempData["Error"] = "Fotoğraf en fazla 2 MB olabilir.";
                return RedirectToAction("Index");
            }

            var extension = Path.GetExtension(photo.FileName).ToLowerInvariant();
            if (!AllowedExtensions.Contains(extension))
            {
                TempData["Error"] = "Yalnızca JPG, PNG veya WEBP dosyaları yüklenebilir.";
                return RedirectToAction("Index");
            }

            if (!await IsValidImageAsync(photo, extension))
            {
                TempData["Error"] = "Seçilen dosya geçerli bir resim değil.";
                return RedirectToAction("Index");
            }

            var folder = Path.Combine(_environment.WebRootPath, "uploads", "profiles");
            Directory.CreateDirectory(folder);

          
            var fileName = user.Id + "_" + Guid.NewGuid().ToString("N") + extension;
            var fullPath = Path.Combine(folder, fileName);

            await using (var stream = System.IO.File.Create(fullPath))
            {
                await photo.CopyToAsync(stream);
            }

            DeleteOldPhoto(user.ImageUrl);

            user.ImageUrl = PhotoFolderUrl + fileName;
            await _userManager.UpdateAsync(user);

            TempData["Success"] = "Profil fotoğrafınız güncellendi.";
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemovePhoto()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            DeleteOldPhoto(user.ImageUrl);
            user.ImageUrl = null;
            await _userManager.UpdateAsync(user);

            TempData["Success"] = "Profil fotoğrafınız kaldırıldı.";
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword([Bind(Prefix = "Password")] ChangePasswordViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            if (!ModelState.IsValid)
            {
                return View("Index", BuildPageModel(user, null, model));
            }

            var result = await _userManager.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    var key = error.Code == "PasswordMismatch" ? "Password.CurrentPassword" : "Password.NewPassword";
                    ModelState.AddModelError(key, error.Description);
                }
                return View("Index", BuildPageModel(user, null, model));
            }

            await _signInManager.RefreshSignInAsync(user);

            TempData["Success"] = "Şifreniz değiştirildi.";
            return RedirectToAction("Index");
        }

 

        private static ProfilePageViewModel BuildPageModel(AppUser user, ProfileInfoViewModel? info = null, ChangePasswordViewModel? password = null)
        {
            return new ProfilePageViewModel
            {
                UserName = user.UserName ?? "",
                Email = user.Email ?? "",
                FullName = (user.Name + " " + user.Surname).Trim(),
                ImageUrl = user.ImageUrl,
                Info = info ?? new ProfileInfoViewModel { Name = user.Name, Surname = user.Surname },
                Password = password ?? new ChangePasswordViewModel()
            };
        }

        
        private static async Task<bool> IsValidImageAsync(IFormFile file, string extension)
        {
            var header = new byte[12];
            await using var stream = file.OpenReadStream();
            var read = await stream.ReadAsync(header, 0, header.Length);
            if (read < header.Length) return false;

            bool isJpeg = header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF;
            bool isPng = header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47;
            bool isWebp = header[0] == 'R' && header[1] == 'I' && header[2] == 'F' && header[3] == 'F'
                       && header[8] == 'W' && header[9] == 'E' && header[10] == 'B' && header[11] == 'P';

            return extension switch
            {
                ".jpg" or ".jpeg" => isJpeg,
                ".png" => isPng,
                ".webp" => isWebp,
                _ => false
            };
        }

       
        private void DeleteOldPhoto(string? imageUrl)
        {
            if (string.IsNullOrEmpty(imageUrl) || !imageUrl.StartsWith(PhotoFolderUrl)) return;

            var fileName = Path.GetFileName(imageUrl);
            var fullPath = Path.Combine(_environment.WebRootPath, "uploads", "profiles", fileName);
            if (System.IO.File.Exists(fullPath))
            {
                System.IO.File.Delete(fullPath);
            }
        }
    }
}