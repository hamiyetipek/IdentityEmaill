using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MYAcademy_IdentityEmail.Context;
using MYAcademy_IdentityEmail.Entities;
using MYAcademy_IdentityEmail.Helpers;
using MYAcademy_IdentityEmail.Models;
using MYAcademy_IdentityEmail.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<EmailContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.Configure<MailSettings>(builder.Configuration.GetSection("MailSettings"));
builder.Services.AddScoped<IEmailService, EmailService>();

builder.Services.AddIdentity<AppUser, IdentityRole>(options =>
{
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequiredLength = 6;
    options.User.RequireUniqueEmail = true;

    options.Lockout.AllowedForNewUsers = true;
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
})
.AddEntityFrameworkStores<EmailContext>()
.AddErrorDescriber<TurkishIdentityErrorDescriber>()
.AddDefaultTokenProviders();

// Þifre sýfýrlama baðlantýsý 1 saat geçerli
builder.Services.Configure<DataProtectionTokenProviderOptions>(options =>
{
    options.TokenLifespan = TimeSpan.FromHours(1);
});

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Login/SignIn";
    options.AccessDeniedPath = "/ErrorPages/Page403";
});

builder.Services.AddControllersWithViews();

var app = builder.Build();

// Veritabanýný hazýrla: yoksa oluþtur, migration'larý uygula, 6 etiketi garanti et
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<EmailContext>();
    await context.Database.MigrateAsync();

    var requiredCategories = new[] { "Ýþ", "Kiþisel", "Önemli", "Eðitim", "Finans", "Diðer" };
    var existingCategories = await context.Categories.Select(c => c.CategoryName).ToListAsync();

    foreach (var name in requiredCategories.Where(n => !existingCategories.Contains(n)))
    {
        context.Categories.Add(new Category { CategoryName = name });
    }
    await context.SaveChangesAsync();
}

// Beklenmeyen hatalar (500) özel sayfaya yönlenir. Hata ayrýntýsý kullanýcýya gösterilmez,
// geliþtirici ayrýntýyý Visual Studio Output penceresindeki log'dan görür.
app.UseExceptionHandler("/ErrorPages/Page500");

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseStatusCodePagesWithReExecute("/ErrorPages/Page{0}", "?statusCode={0}");
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();