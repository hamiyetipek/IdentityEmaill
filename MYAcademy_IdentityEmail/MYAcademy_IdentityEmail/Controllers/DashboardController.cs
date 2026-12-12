using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MYAcademy_IdentityEmail.Context;
using MYAcademy_IdentityEmail.Entities;
using MYAcademy_IdentityEmail.Models;

namespace MYAcademy_IdentityEmail.Controllers
{
    [Authorize]
    public class DashboardController : Controller
    {
        private readonly EmailContext _context;
        private readonly UserManager<AppUser> _userManager;

        public DashboardController(EmailContext context, UserManager<AppUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();
            var email = user.Email ?? "";

            var inbox = _context.Messages
                .Where(m => m.ReceiverEmail == email && !m.IsDeletedByReceiver && !m.IsDraft);
            var sent = _context.Messages
                .Where(m => m.SenderEmail == email && !m.IsDeletedBySender && !m.IsDraft);

            var model = new DashboardViewModel
            {
                FullName = (user.Name + " " + user.Surname).Trim(),
                InboxCount = await inbox.CountAsync(),
                SentCount = await sent.CountAsync(),
                UnreadCount = await inbox.CountAsync(m => !m.IsRead),
                DraftCount = await _context.Messages.CountAsync(m => m.SenderEmail == email && m.IsDraft)
            };

            // Yıldızlı: gelenlerden yıldızladıkları + gönderilenlerden yıldızladıkları (kendine gönderilen iki kez sayılmaz)
            model.StarredCount =
                await inbox.CountAsync(m => m.IsStarredByReceiver)
                + await sent.CountAsync(m => m.ReceiverEmail != email && m.IsStarredBySender);

            // Çöp kutusu: kendi tarafında silip kalıcı silmediği mesajlar (tek sorguda, her mesaj bir kez)
            model.TrashCount = await _context.Messages.CountAsync(m => !m.IsDraft &&
                ((m.ReceiverEmail == email && m.IsDeletedByReceiver && !m.IsPermanentlyDeletedByReceiver)
              || (m.SenderEmail == email && m.IsDeletedBySender && !m.IsPermanentlyDeletedBySender)));

            // Son 7 gün (bugün dahil). Çöpe atılan mesajlar trafikten düşmez, kalıcı silinenler düşer.
            var start = DateTime.Today.AddDays(-6);

            var receivedDates = await _context.Messages
                .Where(m => m.ReceiverEmail == email && !m.IsDraft && !m.IsPermanentlyDeletedByReceiver && m.SendDate >= start)
                .Select(m => m.SendDate)
                .ToListAsync();

            var sentDates = await _context.Messages
                .Where(m => m.SenderEmail == email && !m.IsDraft && !m.IsPermanentlyDeletedBySender && m.SendDate >= start)
                .Select(m => m.SendDate)
                .ToListAsync();

            var tr = new CultureInfo("tr-TR");
            for (int i = 0; i < 7; i++)
            {
                var day = start.AddDays(i);
                model.ChartLabels.Add(day.ToString("d MMM", tr));
                model.ReceivedSeries.Add(receivedDates.Count(d => d.Date == day));
                model.SentSeries.Add(sentDates.Count(d => d.Date == day));
            }

            // Son 5 gelen mesaj
            model.RecentMessages = await (
                from m in inbox
                join u in _context.Users on m.SenderEmail equals u.Email into senders
                from s in senders.DefaultIfEmpty()
                orderby m.SendDate descending
                select new MessageListItemViewModel
                {
                    MessageId = m.MessageId,
                    PersonName = s != null ? s.Name + " " + s.Surname : m.SenderEmail,
                    PersonEmail = m.SenderEmail,
                    Subject = m.Subject,
                    SendDate = m.SendDate,
                    IsRead = m.IsRead
                }).Take(5).ToListAsync();

            return View(model);
        }
    }
}