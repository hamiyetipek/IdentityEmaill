using System.ComponentModel.DataAnnotations;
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
    public class MessageController : Controller
    {
        private static readonly string[] CategoryOrder = { "İş", "Kişisel", "Önemli", "Eğitim", "Finans", "Diğer" };

        private readonly EmailContext _context;
        private readonly UserManager<AppUser> _userManager;

        public MessageController(EmailContext context, UserManager<AppUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // ---------- Listeler ----------

        public async Task<IActionResult> Inbox(string? q)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();
            var email = user.Email ?? "";

            var source = FilterReceived(
                _context.Messages.Where(m => m.ReceiverEmail == email && !m.IsDeletedByReceiver && !m.IsDraft), q);

            var messages = await ProjectReceived(source)
                .OrderByDescending(x => x.SendDate)
                .ToListAsync();

            ViewData["Query"] = q;
            return View(messages);
        }

        public async Task<IActionResult> Sendbox(string? q)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();
            var email = user.Email ?? "";

            var source = FilterSent(
                _context.Messages.Where(m => m.SenderEmail == email && !m.IsDeletedBySender && !m.IsDraft), q);

            var messages = await ProjectSent(source)
                .OrderByDescending(x => x.SendDate)
                .ToListAsync();

            ViewData["Query"] = q;
            return View(messages);
        }

        // Navbar'daki arama: gelen ve giden mesajların tamamında (gönderen, alıcı, konu, içerik) arar
        public async Task<IActionResult> Search(string? q)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();
            var email = user.Email ?? "";

            q = q?.Trim();
            if (string.IsNullOrEmpty(q)) return RedirectToAction("Inbox");
            if (q.Length > 100) q = q.Substring(0, 100);

            var received = await ProjectReceived(FilterReceived(
                _context.Messages.Where(m => m.ReceiverEmail == email && !m.IsDeletedByReceiver && !m.IsDraft), q)).ToListAsync();

            var sent = await ProjectSent(FilterSent(
                _context.Messages.Where(m => m.SenderEmail == email && !m.IsDeletedBySender && !m.IsDraft), q)).ToListAsync();

            // Kendine gönderilen mesaj iki kez görünmesin
            var items = received.Concat(sent)
                .GroupBy(x => x.MessageId)
                .Select(g => g.First())
                .OrderByDescending(x => x.SendDate)
                .Take(200)
                .ToList();

            var model = new MessageListPageViewModel
            {
                Title = "Arama sonuçları",
                Subtitle = "“" + q + "” için sonuçlar",
                Icon = "bi-search",
                EmptyText = "Aramanızla eşleşen bir mesaj bulunamadı.",
                Items = items
            };

            return View("MessageList", model);
        }

        public async Task<IActionResult> Starred()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();
            var email = user.Email ?? "";

            var received = await ReceivedItems(email).Where(x => x.IsStarred).ToListAsync();
            var sent = await SentItems(email).Where(x => x.IsStarred && x.PersonEmail != email).ToListAsync();

            var model = new MessageListPageViewModel
            {
                Title = "Yıldızlı Mesajlar",
                Subtitle = "Yıldızladığınız mesajlar burada toplanır.",
                Icon = "bi-star",
                EmptyText = "Henüz yıldızladığınız bir mesaj yok.",
                Items = received.Concat(sent).OrderByDescending(x => x.SendDate).ToList()
            };

            return View("MessageList", model);
        }

        public async Task<IActionResult> Label(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();
            var email = user.Email ?? "";

            var category = await _context.Categories.FirstOrDefaultAsync(c => c.CategoryId == id);
            if (category == null) return NotFound();

            var received = await ReceivedItems(email).Where(x => x.CategoryId == id).ToListAsync();
            var sent = await SentItems(email).Where(x => x.CategoryId == id && x.PersonEmail != email).ToListAsync();

            var model = new MessageListPageViewModel
            {
                Title = category.CategoryName,
                Subtitle = "Bu etiketi verdiğiniz mesajlar.",
                Icon = "bi-tag",
                EmptyText = "Bu etikete sahip bir mesajınız yok.",
                Items = received.Concat(sent).OrderByDescending(x => x.SendDate).ToList()
            };

            return View("MessageList", model);
        }

        // ---------- Taslaklar ----------

        public async Task<IActionResult> Drafts()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();
            var email = user.Email ?? "";

            var drafts = await _context.Messages
                .Where(x => x.SenderEmail == email && x.IsDraft)
                .OrderByDescending(x => x.SendDate)
                .Select(x => new MessageListItemViewModel
                {
                    MessageId = x.MessageId,
                    PersonName = x.ReceiverEmail,
                    PersonEmail = x.ReceiverEmail,
                    Subject = x.Subject,
                    Preview = x.MessageDetail.Length > 200 ? x.MessageDetail.Substring(0, 200) : x.MessageDetail,
                    SendDate = x.SendDate,
                    IsRead = true,
                    IsSent = true
                })
                .ToListAsync();

            var model = new MessageListPageViewModel
            {
                Title = "Taslaklar",
                Subtitle = "Göndermediğiniz mesajlar burada saklanır. Düzenlemek için bir taslağa tıklayın.",
                Icon = "bi-file-earmark-text",
                EmptyText = "Kayıtlı taslağınız yok.",
                Items = drafts
            };

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> EditDraft(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();
            var email = user.Email ?? "";

            var draft = await _context.Messages
                .FirstOrDefaultAsync(x => x.MessageId == id && x.IsDraft && x.SenderEmail == email);
            if (draft == null) return NotFound();

            var model = new CreateMessageViewModel
            {
                DraftId = draft.MessageId,
                ReceiverEmail = draft.ReceiverEmail,
                Subject = draft.Subject,
                MessageDetail = draft.MessageDetail
            };

            return View("CreateMessage", model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveDraft(CreateMessageViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();
            var email = user.Email ?? "";

            var receiverEmail = (model.ReceiverEmail ?? "").Trim();
            var subject = (model.Subject ?? "").Trim();
            var body = (model.MessageDetail ?? "").Trim();

            // Taslakta zorunlu alan yok, kendi kontrollerimizi yapıyoruz
            ModelState.Clear();

            if (receiverEmail == "" && subject == "" && body == "")
            {
                ModelState.AddModelError(string.Empty, "Boş bir taslak kaydedilemez.");
            }
            if (receiverEmail != "" && !new EmailAddressAttribute().IsValid(receiverEmail))
            {
                ModelState.AddModelError(nameof(model.ReceiverEmail), "Geçerli bir e-posta adresi giriniz.");
            }
            if (subject.Length > 200)
            {
                ModelState.AddModelError(nameof(model.Subject), "Konu en fazla 200 karakter olabilir.");
            }
            if (body.Length > 5000)
            {
                ModelState.AddModelError(nameof(model.MessageDetail), "Mesaj en fazla 5000 karakter olabilir.");
            }

            if (!ModelState.IsValid)
            {
                return View("CreateMessage", model);
            }

            Message? draft = null;
            if (model.DraftId.HasValue)
            {
                draft = await _context.Messages
                    .FirstOrDefaultAsync(x => x.MessageId == model.DraftId.Value && x.IsDraft && x.SenderEmail == email);
            }

            if (draft == null)
            {
                draft = new Message { SenderEmail = email, IsDraft = true };
                _context.Messages.Add(draft);
            }

            draft.ReceiverEmail = receiverEmail;
            draft.Subject = subject;
            draft.MessageDetail = body;
            draft.SendDate = DateTime.Now;

            await _context.SaveChangesAsync();

            TempData["Success"] = "Taslak kaydedildi.";
            return RedirectToAction("Drafts");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteDrafts(int[] ids)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();
            var email = user.Email ?? "";

            if (ids == null || ids.Length == 0) return RedirectToAction("Drafts");

            var drafts = await _context.Messages
                .Where(x => ids.Contains(x.MessageId) && x.IsDraft && x.SenderEmail == email)
                .ToListAsync();

            _context.Messages.RemoveRange(drafts);
            await _context.SaveChangesAsync();

            TempData["Success"] = drafts.Count + " taslak silindi.";
            return RedirectToAction("Drafts");
        }

        // ---------- Çöp kutusu ----------

        public async Task<IActionResult> Trash()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();
            var email = user.Email ?? "";

            var received = await ProjectReceived(TrashReceivedMessages(email)).ToListAsync();
            var sent = await ProjectSent(TrashSentMessages(email)).ToListAsync();

            // Kendine gönderilen mesaj iki kez görünmesin
            var items = received.Concat(sent)
                .GroupBy(x => x.MessageId)
                .Select(g => g.First())
                .OrderByDescending(x => x.SendDate)
                .ToList();

            var model = new MessageListPageViewModel
            {
                Title = "Çöp Kutusu",
                Subtitle = "Sildiğiniz mesajlar burada durur. Kalıcı olarak silinenler geri alınamaz.",
                Icon = "bi-trash3",
                EmptyText = "Çöp kutunuz boş.",
                Items = items
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int[] ids, string? box, string? returnUrl)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();
            var email = user.Email ?? "";
            var fallback = box == "sendbox" ? "Sendbox" : "Inbox";

            if (ids == null || ids.Length == 0) return RedirectBack(returnUrl, fallback);

            var messages = await _context.Messages
                .Where(x => ids.Contains(x.MessageId) && !x.IsDraft)
                .ToListAsync();

            // Sadece kendi tarafını siler, karşı tarafın mesajı etkilenmez
            int count = 0;
            foreach (var m in messages)
            {
                bool changed = false;

                if (box != "sendbox" && SameEmail(m.ReceiverEmail, email) && !m.IsDeletedByReceiver)
                {
                    m.IsDeletedByReceiver = true;
                    changed = true;
                }
                if (box != "inbox" && SameEmail(m.SenderEmail, email) && !m.IsDeletedBySender)
                {
                    m.IsDeletedBySender = true;
                    changed = true;
                }
                if (changed) count++;
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = count + " mesaj Çöp Kutusu'na taşındı.";
            return RedirectBack(returnUrl, fallback);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RestoreMessages(int[] ids)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();
            var email = user.Email ?? "";

            if (ids == null || ids.Length == 0) return RedirectToAction("Trash");

            var messages = await _context.Messages
                .Where(x => ids.Contains(x.MessageId) && !x.IsDraft)
                .ToListAsync();

            int count = 0;
            foreach (var m in messages)
            {
                bool changed = false;

                if (SameEmail(m.ReceiverEmail, email) && m.IsDeletedByReceiver && !m.IsPermanentlyDeletedByReceiver)
                {
                    m.IsDeletedByReceiver = false;
                    changed = true;
                }
                if (SameEmail(m.SenderEmail, email) && m.IsDeletedBySender && !m.IsPermanentlyDeletedBySender)
                {
                    m.IsDeletedBySender = false;
                    changed = true;
                }
                if (changed) count++;
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = count + " mesaj geri yüklendi.";
            return RedirectToAction("Trash");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeletePermanently(int[] ids)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            if (ids == null || ids.Length == 0) return RedirectToAction("Trash");

            var messages = await _context.Messages
                .Where(x => ids.Contains(x.MessageId) && !x.IsDraft)
                .ToListAsync();

            int count = PermanentlyDeleteForUser(messages, user.Email ?? "");
            await _context.SaveChangesAsync();

            TempData["Success"] = count + " mesaj kalıcı olarak silindi.";
            return RedirectToAction("Trash");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EmptyTrash()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();
            var email = user.Email ?? "";

            var received = await TrashReceivedMessages(email).ToListAsync();
            var sent = await TrashSentMessages(email).ToListAsync();

            var messages = received.Concat(sent).GroupBy(x => x.MessageId).Select(g => g.First()).ToList();

            int count = PermanentlyDeleteForUser(messages, email);
            await _context.SaveChangesAsync();

            TempData["Success"] = count + " mesaj kalıcı olarak silindi.";
            return RedirectToAction("Trash");
        }

        // ---------- Okundu / okunmadı ----------

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetReadState(int[] ids, bool isRead, string? returnUrl)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();
            var email = user.Email ?? "";

            if (ids == null || ids.Length == 0) return RedirectBack(returnUrl, "Inbox");

            // Okunma durumu sadece alıcının tarafında değişir
            var messages = await _context.Messages
                .Where(x => ids.Contains(x.MessageId) && x.ReceiverEmail == email && !x.IsDeletedByReceiver && !x.IsDraft)
                .ToListAsync();

            foreach (var m in messages)
            {
                m.IsRead = isRead;
            }
            await _context.SaveChangesAsync();

            TempData["Success"] = messages.Count + (isRead
                ? " mesaj okundu olarak işaretlendi."
                : " mesaj okunmadı olarak işaretlendi.");

            return RedirectBack(returnUrl, "Inbox");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkUnread(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            var (msg, isReceiver, _) = await GetAccessibleMessageAsync(id, user.Email ?? "");
            if (msg == null || !isReceiver) return NotFound();

            msg.IsRead = false;
            await _context.SaveChangesAsync();

            TempData["Success"] = "Mesaj okunmadı olarak işaretlendi.";
            return RedirectToAction("Inbox");
        }

        // ---------- Detay, yıldız, etiket, yanıt, ilet ----------

        [HttpGet]
        public async Task<IActionResult> MessageDetail(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            var (msg, isReceiver, isSender) = await GetAccessibleMessageAsync(id, user.Email ?? "");
            if (msg == null) return NotFound();

            // Alıcı açtığında okundu olarak işaretle (gönderen açınca değişmez)
            if (isReceiver && !msg.IsRead)
            {
                msg.IsRead = true;
                await _context.SaveChangesAsync();
            }

            var sender = await _userManager.FindByEmailAsync(msg.SenderEmail);
            var receiver = await _userManager.FindByEmailAsync(msg.ReceiverEmail);
            var category = isReceiver ? msg.ReceiverCategory : msg.SenderCategory;

            var model = new MessageDetailViewModel
            {
                MessageId = msg.MessageId,
                Subject = msg.Subject,
                MessageDetail = msg.MessageDetail,
                SenderName = sender != null ? sender.Name + " " + sender.Surname : msg.SenderEmail,
                SenderEmail = msg.SenderEmail,
                ReceiverName = receiver != null ? receiver.Name + " " + receiver.Surname : msg.ReceiverEmail,
                ReceiverEmail = msg.ReceiverEmail,
                SendDate = msg.SendDate,
                IsRead = msg.IsRead,
                IsReceiver = isReceiver,
                IsSender = isSender,
                IsStarred = isReceiver ? msg.IsStarredByReceiver : msg.IsStarredBySender,
                CategoryId = category?.CategoryId,
                CategoryName = category?.CategoryName,
                AllCategories = await GetOrderedCategoriesAsync()
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStar(int id, string? returnUrl)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            var (msg, isReceiver, isSender) = await GetAccessibleMessageAsync(id, user.Email ?? "");
            if (msg == null) return NotFound();

            if (isReceiver)
            {
                var value = !msg.IsStarredByReceiver;
                msg.IsStarredByReceiver = value;
                if (isSender) msg.IsStarredBySender = value;
            }
            else
            {
                msg.IsStarredBySender = !msg.IsStarredBySender;
            }

            await _context.SaveChangesAsync();
            return RedirectBack(returnUrl, "Inbox");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetCategory(int id, int? categoryId)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            var (msg, isReceiver, isSender) = await GetAccessibleMessageAsync(id, user.Email ?? "");
            if (msg == null) return NotFound();

            if (categoryId.HasValue && !await _context.Categories.AnyAsync(c => c.CategoryId == categoryId.Value))
            {
                return BadRequest();
            }

            // Etiket kullanıcıya özel: sadece kendi tarafını günceller
            if (isReceiver) msg.ReceiverCategoryId = categoryId;
            if (isSender) msg.SenderCategoryId = categoryId;

            await _context.SaveChangesAsync();

            TempData["Success"] = categoryId.HasValue ? "Etiket güncellendi." : "Etiket kaldırıldı.";
            return RedirectToAction("MessageDetail", new { id });
        }

        [HttpGet]
        public async Task<IActionResult> Reply(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            var (msg, isReceiver, _) = await GetAccessibleMessageAsync(id, user.Email ?? "");
            if (msg == null || !isReceiver) return NotFound();

            var subject = msg.Subject.StartsWith("Yan:", StringComparison.OrdinalIgnoreCase)
                ? msg.Subject
                : "Yan: " + msg.Subject;

            var model = new CreateMessageViewModel
            {
                ReceiverEmail = msg.SenderEmail,
                Subject = Truncate(subject, 200)
            };

            return View("CreateMessage", model);
        }

        [HttpGet]
        public async Task<IActionResult> Forward(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            var (msg, _, _) = await GetAccessibleMessageAsync(id, user.Email ?? "");
            if (msg == null) return NotFound();

            var subject = msg.Subject.StartsWith("İlt:")
                ? msg.Subject
                : "İlt: " + msg.Subject;

            var quoted = "\n\n---------- İletilen mesaj ----------\n"
                + "Kimden: " + msg.SenderEmail + "\n"
                + "Kime: " + msg.ReceiverEmail + "\n"
                + "Tarih: " + msg.SendDate.ToString("dd.MM.yyyy HH:mm") + "\n"
                + "Konu: " + msg.Subject + "\n\n"
                + Truncate(msg.MessageDetail, 4000);

            var model = new CreateMessageViewModel
            {
                ReceiverEmail = "",
                Subject = Truncate(subject, 200),
                MessageDetail = quoted
            };

            return View("CreateMessage", model);
        }

        // ---------- Yeni mesaj ----------

        [HttpGet]
        public IActionResult CreateMessage()
        {
            return View(new CreateMessageViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateMessage(CreateMessageViewModel model)
        {
            var sender = await _userManager.GetUserAsync(User);
            if (sender == null) return Challenge();

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var receiver = await _userManager.FindByEmailAsync(model.ReceiverEmail.Trim());
            if (receiver == null)
            {
                ModelState.AddModelError(nameof(model.ReceiverEmail), "Bu e-posta adresiyle kayıtlı bir kullanıcı bulunamadı.");
                return View(model);
            }

            // Taslaktan gönderiliyorsa aynı kaydı gönderilen mesaja çevir (kopya oluşmasın)
            Message? message = null;
            if (model.DraftId.HasValue)
            {
                message = await _context.Messages.FirstOrDefaultAsync(x =>
                    x.MessageId == model.DraftId.Value && x.IsDraft && x.SenderEmail == sender.Email);
            }

            if (message == null)
            {
                message = new Message();
                _context.Messages.Add(message);
            }

            message.SenderEmail = sender.Email!;
            message.ReceiverEmail = receiver.Email!;
            message.Subject = model.Subject.Trim();
            message.MessageDetail = model.MessageDetail.Trim();
            message.SendDate = DateTime.Now;
            message.IsRead = false;
            message.IsDraft = false;

            await _context.SaveChangesAsync();

            TempData["Success"] = "Mesajınız " + receiver.Email + " adresine gönderildi.";
            return RedirectToAction("Sendbox");
        }

        // ---------- Yardımcı metotlar ----------

        // Gelen mesajlarda arama: konu, tam içerik, gönderen e-postası ve gönderen ad-soyadı
        private IQueryable<Message> FilterReceived(IQueryable<Message> source, string? q)
        {
            q = q?.Trim();
            if (string.IsNullOrEmpty(q)) return source;

            return source.Where(m =>
                m.Subject.Contains(q) ||
                m.MessageDetail.Contains(q) ||
                m.SenderEmail.Contains(q) ||
                _context.Users.Any(u => u.Email == m.SenderEmail && (u.Name + " " + u.Surname).Contains(q)));
        }

        // Giden mesajlarda arama: konu, tam içerik, alıcı e-postası ve alıcı ad-soyadı
        private IQueryable<Message> FilterSent(IQueryable<Message> source, string? q)
        {
            q = q?.Trim();
            if (string.IsNullOrEmpty(q)) return source;

            return source.Where(m =>
                m.Subject.Contains(q) ||
                m.MessageDetail.Contains(q) ||
                m.ReceiverEmail.Contains(q) ||
                _context.Users.Any(u => u.Email == m.ReceiverEmail && (u.Name + " " + u.Surname).Contains(q)));
        }

        private IQueryable<MessageListItemViewModel> ReceivedItems(string email)
        {
            return ProjectReceived(_context.Messages
                .Where(m => m.ReceiverEmail == email && !m.IsDeletedByReceiver && !m.IsDraft));
        }

        private IQueryable<MessageListItemViewModel> SentItems(string email)
        {
            return ProjectSent(_context.Messages
                .Where(m => m.SenderEmail == email && !m.IsDeletedBySender && !m.IsDraft));
        }

        private IQueryable<Message> TrashReceivedMessages(string email)
        {
            return _context.Messages.Where(m => m.ReceiverEmail == email
                && m.IsDeletedByReceiver && !m.IsPermanentlyDeletedByReceiver && !m.IsDraft);
        }

        private IQueryable<Message> TrashSentMessages(string email)
        {
            return _context.Messages.Where(m => m.SenderEmail == email
                && m.IsDeletedBySender && !m.IsPermanentlyDeletedBySender && !m.IsDraft);
        }

        // Alıcı gözüyle liste öğesi (karşı taraf = gönderen)
        private IQueryable<MessageListItemViewModel> ProjectReceived(IQueryable<Message> source)
        {
            return from m in source
                   join u in _context.Users on m.SenderEmail equals u.Email into senders
                   from s in senders.DefaultIfEmpty()
                   select new MessageListItemViewModel
                   {
                       MessageId = m.MessageId,
                       PersonName = s != null ? s.Name + " " + s.Surname : m.SenderEmail,
                       PersonEmail = m.SenderEmail,
                       Subject = m.Subject,
                       Preview = m.MessageDetail.Length > 200 ? m.MessageDetail.Substring(0, 200) : m.MessageDetail,
                       SendDate = m.SendDate,
                       IsRead = m.IsRead,
                       IsStarred = m.IsStarredByReceiver,
                       IsSent = false,
                       CategoryId = m.ReceiverCategoryId,
                       CategoryName = m.ReceiverCategory != null ? m.ReceiverCategory.CategoryName : null
                   };
        }

        // Gönderen gözüyle liste öğesi (karşı taraf = alıcı)
        private IQueryable<MessageListItemViewModel> ProjectSent(IQueryable<Message> source)
        {
            return from m in source
                   join u in _context.Users on m.ReceiverEmail equals u.Email into receivers
                   from r in receivers.DefaultIfEmpty()
                   select new MessageListItemViewModel
                   {
                       MessageId = m.MessageId,
                       PersonName = r != null ? r.Name + " " + r.Surname : m.ReceiverEmail,
                       PersonEmail = m.ReceiverEmail,
                       Subject = m.Subject,
                       Preview = m.MessageDetail.Length > 200 ? m.MessageDetail.Substring(0, 200) : m.MessageDetail,
                       SendDate = m.SendDate,
                       IsRead = m.IsRead,
                       IsStarred = m.IsStarredBySender,
                       IsSent = true,
                       CategoryId = m.SenderCategoryId,
                       CategoryName = m.SenderCategory != null ? m.SenderCategory.CategoryName : null
                   };
        }

        // Kullanıcının kendi tarafını kalıcı siler. İki taraf da kalıcı sildiyse satır veritabanından kalkar.
        private int PermanentlyDeleteForUser(IEnumerable<Message> messages, string email)
        {
            int count = 0;
            foreach (var m in messages)
            {
                bool changed = false;

                if (SameEmail(m.ReceiverEmail, email) && m.IsDeletedByReceiver && !m.IsPermanentlyDeletedByReceiver)
                {
                    m.IsPermanentlyDeletedByReceiver = true;
                    changed = true;
                }
                if (SameEmail(m.SenderEmail, email) && m.IsDeletedBySender && !m.IsPermanentlyDeletedBySender)
                {
                    m.IsPermanentlyDeletedBySender = true;
                    changed = true;
                }

                if (!changed) continue;
                count++;

                if (m.IsPermanentlyDeletedByReceiver && m.IsPermanentlyDeletedBySender)
                {
                    _context.Messages.Remove(m);
                }
            }
            return count;
        }

        // Mesaj var mı ve bu kullanıcı gönderen ya da alıcı mı? (silmediyse ve taslak değilse)
        private async Task<(Message? Msg, bool IsReceiver, bool IsSender)> GetAccessibleMessageAsync(int id, string userEmail)
        {
            var message = await _context.Messages
                .Include(x => x.SenderCategory)
                .Include(x => x.ReceiverCategory)
                .FirstOrDefaultAsync(x => x.MessageId == id && !x.IsDraft);

            if (message == null) return (null, false, false);

            bool isReceiver = SameEmail(message.ReceiverEmail, userEmail) && !message.IsDeletedByReceiver;
            bool isSender = SameEmail(message.SenderEmail, userEmail) && !message.IsDeletedBySender;

            if (!isReceiver && !isSender) return (null, false, false);
            return (message, isReceiver, isSender);
        }

        private async Task<List<Category>> GetOrderedCategoriesAsync()
        {
            var list = await _context.Categories.ToListAsync();
            return list.OrderBy(c => Array.IndexOf(CategoryOrder, c.CategoryName)).ToList();
        }

        private IActionResult RedirectBack(string? returnUrl, string fallbackAction)
        {
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return LocalRedirect(returnUrl);
            }
            return RedirectToAction(fallbackAction);
        }

        private static bool SameEmail(string a, string b)
        {
            return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
        }

        private static string Truncate(string text, int max)
        {
            return text.Length <= max ? text : text.Substring(0, max);
        }
    }
}