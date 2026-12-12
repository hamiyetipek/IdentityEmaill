<div align="center">

# 📬 Postane: Identity Email

**ASP.NET Core 9 MVC ve Identity ile geliştirilmiş, Gmail/Outlook benzeri kurumsal mesaj yönetim sistemi.**

[🇬🇧 English](README.md) · 🇹🇷 Türkçe

![.NET](https://img.shields.io/badge/.NET-9.0-512BD4?logo=dotnet&logoColor=white)
![C#](https://img.shields.io/badge/C%23-239120?logo=csharp&logoColor=white)
![SQL Server](https://img.shields.io/badge/SQL%20Server-CC2927?logo=microsoftsqlserver&logoColor=white)
![Bootstrap](https://img.shields.io/badge/Bootstrap-5-7952B3?logo=bootstrap&logoColor=white)

</div>

## Genel Bakış

Postane, uçtan uca bir kurumsal mesajlaşma sistemidir. Kullanıcılar kayıt olur, e-postalarını süreli 6 haneli kodla doğrular ve sistem içinde birbirine mesaj gönderir. Her kullanıcının kendi gelen kutusu, etiketleri, yıldızlı mesajları ve çöp kutusu vardır: bir mesajı silmek karşı tarafın kopyasını etkilemez. Gerçek e-posta yalnızca hesap doğrulama ve şifre sıfırlama için gönderilir.

**M&Y Yazılım Eğitim Akademi Danışmanlık** 12. Dönem Bootcamp (Proje 02) kapsamında, **Murat Yücedağ** rehberliğinde geliştirilmiştir.

## Özellikler

**Kimlik doğrulama ve güvenlik**
- Identity şifre politikası ve anlaşılır, Türkçe hata mesajlarıyla kayıt
- 6 haneli kodla e-posta doğrulama (10 dakika süre, bekleme süreli yeniden gönderim); doğrulanmamış hesap giriş yapamaz
- Giriş, "beni hatırla", güvenli çıkış, 5 hatalı denemede hesap kilitleme
- Identity sıfırlama token'ı ile şifremi unuttum (1 saat geçerli, tek kullanımlık); hesabın var olup olmadığı belli edilmez
- Tüm POST isteklerinde CSRF koruması, sunucu taraflı doğrulama, kullanıcıya özel erişim kontrolü
- SMTP bilgileri kaynak kodda değil, User Secrets'ta

**Mesajlaşma**
- Gelen kutusu, gönderilenler, mesaj detayı, yanıtlama ve iletme
- Taslaklar: kaydetme, düzenleme, gönderme, silme
- Yıldızlı mesajlar, kullanıcıya özel dinamik sayılar
- Soft delete'li çöp kutusu: geri yükleme ve kalıcı silme (kullanıcıya özel)
- Kullanıcıya özel 6 etiket: İş, Kişisel, Önemli, Eğitim, Finans, Diğer
- Gönderen, konu ve tüm mesaj içeriğinde arama

**Profil ve dashboard**
- Profil görüntüleme ve güncelleme, profil fotoğrafı yükleme (tür, boyut ve dosya imzası kontrolü), şifre değiştirme
- Kullanıcıya özel dashboard: gelen, gönderilen, okunmamış, yıldızlı, taslak ve silinen sayıları
- Chart.js ile son 7 günlük mesaj trafiği grafiği
- Özel 401, 403, 404 ve 500 hata sayfaları
- Küçük bir sürpriz: giriş ekranındaki panda, şifre yazarken patileriyle gözlerini kapatır 🐼

## Ekran Görüntüleri

<!-- Görselleri docs/screenshots klasörüne ekleyin; dosya adlarını koruyun ya da yolları değiştirin. -->

| Giriş | Dashboard |
| --- | --- |
| ![Giriş](docs/screenshots/login.png) | ![Dashboard](docs/screenshots/dashboard.png) |

| Gelen Kutusu | Mesaj Detayı |
| --- | --- |
| ![Gelen Kutusu](docs/screenshots/inbox.png) | ![Detay](docs/screenshots/detail.png) |

| Profil | Hata Sayfası |
| --- | --- |
| ![Profil](docs/screenshots/profile.png) | ![404](docs/screenshots/404.png) |

## Kullanılan Teknolojiler

| Katman | Araç ve Teknolojiler |
| --- | --- |
| Uygulama Çatısı | ASP.NET Core 9 MVC, C# |
| Kimlik Yönetimi | ASP.NET Core Identity (UserManager, SignInManager, token sağlayıcıları) |
| Veri Erişimi | Entity Framework Core 9 (Code First, Migrations), LINQ |
| Veritabanı | Microsoft SQL Server |
| E-posta | MailKit, MimeKit (SMTP) |
| Ön Yüz | Razor, ViewComponents, Bootstrap 5, Bootstrap Icons, JavaScript, Chart.js |

## Kurulum

### Ön Koşullar
- .NET 9 SDK
- Visual Studio 2022 (veya uyumlu bir editör) ve bir SQL Server / SQL Server Express örneği
- 2 Adımlı Doğrulama açık bir Gmail hesabı ve [Uygulama Şifresi](https://myaccount.google.com/apppasswords) (başka bir SMTP sunucusu da kullanılabilir)

### Çalıştırma

1. Depoyu klonlayın
   ```bash
   git clone https://github.com/hamiyetipek/MYAcademy_IdentityEmail.git
   cd MYAcademy_IdentityEmail
   ```
2. `appsettings.json` içindeki `ConnectionStrings:DefaultConnection` değerini kendi SQL Server örneğinize göre düzenleyin.
3. Gönderen adresi `appsettings.json` içindeki `MailSettings:SenderEmail` alanına yazın, SMTP şifresini User Secrets'a kaydedin (depoya asla eklemeyin):
   ```bash
   dotnet user-secrets set "MailSettings:Password" "UYGULAMA_SIFRENIZ"
   ```
4. Projeyi çalıştırın
   ```bash
   dotnet run
   ```
   Uygulama açılışta veritabanını (yoksa) oluşturur, migration'ları uygular ve 6 etiketi ekler.
5. Kayıt olun, e-postanıza gelen 6 haneli kodu girin ve giriş yapın.

> Şifreleri ve bağlantı bilgilerini kaynak kod içinde açık bırakmayın.

## Klasör Yapısı

```text
MYAcademy_IdentityEmail/
├── Context/            EmailContext (Identity + EF Core)
├── Controllers/        Login, Register, Password, Profile, Message, Dashboard, ErrorPages, Home
├── Entities/           AppUser, Message, Category
├── Helpers/            Görünüm yardımcıları, Türkçe Identity hata mesajları
├── Migrations/
├── Models/             ViewModel'ler
├── Services/           IEmailService / EmailService (MailKit)
├── ViewComponents/     Navbar, Sidebar, Style, Scripts
├── Views/              Login, Register, Password, Profile, Message, Dashboard, ErrorPages, Shared
├── wwwroot/
└── Program.cs
```

## Tasarım Kararları

- **Kullanıcıya özel silme:** `IsDeletedBySender` / `IsDeletedByReceiver` (ve kalıcı silme bayrakları) aynı mesaj satırında tutulur, böylece her taraf kendi kopyasını yönetir. Satır, yalnızca iki taraf da kalıcı sildiğinde veritabanından kalkar.
- **Kullanıcıya özel etiket ve yıldız:** Gönderen ve alıcı için ayrı alanlar vardır; aynı mesaj biri için "İş", diğeri için "Kişisel" olabilir.
- **Hesap sızdırmama:** Şifremi unuttum her zaman aynı mesajı gösterir; başkasının mesajına erişim 403 yerine 404 döner.
- **Yükleme güvenliği:** Profil fotoğrafları uzantı, boyut ve dosya imzasıyla doğrulanır, sunucunun ürettiği adla saklanır.
- **Güvenli migration:** Şema değişiklikleri veriyi koruyan migration'larla yapıldı; uygulama açılışta kendi veritabanını da hazırlar.

