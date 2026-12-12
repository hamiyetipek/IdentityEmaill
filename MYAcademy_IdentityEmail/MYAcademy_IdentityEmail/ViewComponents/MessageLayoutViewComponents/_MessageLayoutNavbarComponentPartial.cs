using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MYAcademy_IdentityEmail.Context;
using MYAcademy_IdentityEmail.Entities;
using MYAcademy_IdentityEmail.Models;

namespace MYAcademy_IdentityEmail.ViewComponents.MessageLayoutViewComponents
{
    public class _MessageLayoutNavbarComponentPartial : ViewComponent
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly EmailContext _context;

        public _MessageLayoutNavbarComponentPartial(UserManager<AppUser> userManager, EmailContext context)
        {
            _userManager = userManager;
            _context = context;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var user = await _userManager.GetUserAsync(UserClaimsPrincipal);
            if (user == null)
            {
                return Content(string.Empty);
            }

            var model = new NavbarViewModel
            {
                FullName = ((user.Name ?? "") + " " + (user.Surname ?? "")).Trim(),
                Email = user.Email ?? "",
                ImageUrl = user.ImageUrl,
                Initials = GetInitials(user.Name, user.Surname),
                UnreadCount = await _context.Messages
                    .CountAsync(x => x.ReceiverEmail == user.Email && !x.IsRead)
            };

            return View(model);
        }

        private static string GetInitials(string? name, string? surname)
        {
            var tr = new CultureInfo("tr-TR");
            var first = string.IsNullOrWhiteSpace(name) ? "" : name.Trim().Substring(0, 1);
            var second = string.IsNullOrWhiteSpace(surname) ? "" : surname.Trim().Substring(0, 1);
            var result = (first + second).ToUpper(tr);
            return result == "" ? "?" : result;
        }
    }
}