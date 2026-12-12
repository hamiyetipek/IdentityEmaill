using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MYAcademy_IdentityEmail.Context;
using MYAcademy_IdentityEmail.Entities;
using MYAcademy_IdentityEmail.Models;

namespace MYAcademy_IdentityEmail.ViewComponents.MessageLayoutViewComponents
{
    public class _MessageLayoutSidebarComponentPartial : ViewComponent
    {
        private static readonly string[] CategoryOrder = { "İş", "Kişisel", "Önemli", "Eğitim", "Finans", "Diğer" };

        private readonly UserManager<AppUser> _userManager;
        private readonly EmailContext _context;

        public _MessageLayoutSidebarComponentPartial(UserManager<AppUser> userManager, EmailContext context)
        {
            _userManager = userManager;
            _context = context;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var model = new SidebarViewModel
            {
                CurrentAction = RouteData.Values["action"]?.ToString() ?? ""
            };

            if (int.TryParse(RouteData.Values["id"]?.ToString(), out var labelId))
            {
                model.CurrentLabelId = labelId;
            }

            var user = await _userManager.GetUserAsync(UserClaimsPrincipal);
            if (user == null)
            {
                return View(model);
            }

            var email = user.Email ?? "";

            model.UnreadCount = await _context.Messages.CountAsync(x =>
                x.ReceiverEmail == email && !x.IsDeletedByReceiver && !x.IsDraft && !x.IsRead);

            model.DraftCount = await _context.Messages.CountAsync(x =>
                x.SenderEmail == email && x.IsDraft);

            var starredReceived = await _context.Messages.CountAsync(x =>
                x.ReceiverEmail == email && x.IsStarredByReceiver && !x.IsDeletedByReceiver && !x.IsDraft);
            var starredSent = await _context.Messages.CountAsync(x =>
                x.SenderEmail == email && x.ReceiverEmail != email && x.IsStarredBySender && !x.IsDeletedBySender && !x.IsDraft);
            model.StarredCount = starredReceived + starredSent;

            var receivedCounts = await _context.Messages
                .Where(x => x.ReceiverEmail == email && !x.IsDeletedByReceiver && !x.IsDraft && x.ReceiverCategoryId != null)
                .GroupBy(x => x.ReceiverCategoryId)
                .Select(g => new { Id = g.Key, Count = g.Count() })
                .ToListAsync();

            var sentCounts = await _context.Messages
                .Where(x => x.SenderEmail == email && x.ReceiverEmail != email && !x.IsDeletedBySender && !x.IsDraft && x.SenderCategoryId != null)
                .GroupBy(x => x.SenderCategoryId)
                .Select(g => new { Id = g.Key, Count = g.Count() })
                .ToListAsync();

            var categories = await _context.Categories.ToListAsync();
            model.Labels = categories
                .OrderBy(c => Array.IndexOf(CategoryOrder, c.CategoryName))
                .Select(c => new SidebarLabelItem
                {
                    Id = c.CategoryId,
                    Name = c.CategoryName,
                    Count = receivedCounts.Where(r => r.Id == c.CategoryId).Sum(r => r.Count)
                          + sentCounts.Where(r => r.Id == c.CategoryId).Sum(r => r.Count)
                })
                .ToList();

            return View(model);
        }
    }
}