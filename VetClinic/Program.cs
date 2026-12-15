using System.Text.Encodings.Web;
using System.Text.Unicode;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.Extensions.WebEncoders;
using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.Helpers;
using VetClinic.Models.Entities;
using VetClinic.Services;
using VetClinic.Mcp;

var builder = WebApplication.CreateBuilder(args);

// ---------- Veritabanı (SQLite + EF Core) ----------
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Default")));

// ---------- Kimlik doğrulama (ASP.NET Core Identity) ----------
builder.Services
    .AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        // Ödevde admin şifresi "sau" olarak istendiği için varsayılan şifre kuralları gevşetildi.
        options.Password.RequiredLength = 3;
        options.Password.RequireDigit = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;
        options.Password.RequiredUniqueChars = 1;

        options.User.RequireUniqueEmail = true;
        options.SignIn.RequireConfirmedAccount = false;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
});

builder.Services.AddControllersWithViews();
builder.Services.AddAuthentication().AddBearerToken("ClinicMcp");
builder.Services.AddHttpContextAccessor();
builder.Services.AddMcpServer()
    .WithHttpTransport(options => options.Stateless = true)
    .WithTools<ClinicTools>();

// Türkçe karakterlerin (ç, ğ, ı, ö, ş, ü) HTML çıktısında &#xF6; gibi kodlanmadan yazılması için
builder.Services.Configure<WebEncoderOptions>(options =>
    options.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All));

// ---------- Uygulama servis katmanı ----------
// MVC, REST API ve MCP araçları aynı servisleri kullanır; iş kuralları yalnızca burada yazılır.
builder.Services.AddScoped<IServiceManager, ServiceManager>();
builder.Services.AddScoped<IReportManager, ReportManager>();
builder.Services.AddScoped<IClinicManager, ClinicManager>();
builder.Services.AddScoped<ISpecialtyManager, SpecialtyManager>();
builder.Services.AddScoped<IVeterinarianManager, VeterinarianManager>();
builder.Services.AddScoped<IScheduleManager, ScheduleManager>();
builder.Services.AddScoped<IPetManager, PetManager>();
builder.Services.AddScoped<IAppointmentManager, AppointmentManager>();
builder.Services.AddScoped<IVisitManager, VisitManager>();

var app = builder.Build();

// Veritabanını oluştur/güncelle ve başlangıç verilerini ekle
await DbSeeder.SeedAsync(app.Services);

// Türkçe kültür: tarih ve gün adları Türkçe görünür.
// Ondalık ayırıcı nokta bırakılır; çünkü <input type="number"> ve jQuery Validation sayıları noktayla gönderir.
var culture = AppCulture.Create();
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(culture),
    SupportedCultures = [culture],
    SupportedUICultures = [culture]
});

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapControllers();
app.MapMcp("/mcp").RequireAuthorization(policy => policy
    .AddAuthenticationSchemes("ClinicMcp")
    .RequireAuthenticatedUser()
    .RequireRole(Roles.Member));

app.MapControllerRoute(
        name: "areas",
        pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapControllerRoute(
        name: "default",
        pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
