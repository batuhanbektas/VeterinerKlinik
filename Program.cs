using System.Globalization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.Mcp;
using VetClinic.Models.Entities;
using VetClinic.Services;

var builder = WebApplication.CreateBuilder(args);

// bağlantı dizesi user secrets'ta, appsettings'e koymadım
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Bağlantı dizesi bulunamadı, user-secrets ile ekle.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

// identity: kullanıcı + rol yönetimi
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        // admin şifresi "sau" olacağı için parola kurallarını gevşettim
        options.Password.RequiredLength = 3;
        options.Password.RequireDigit = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;
        options.Password.RequiredUniqueChars = 1;

        options.User.RequireUniqueEmail = true;
        options.SignIn.RequireConfirmedAccount = false; // e-posta onayı yok
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders()
    .AddErrorDescriber<TurkishIdentityErrorDescriber>();

// giriş yapmamış biri yetkili sayfaya girerse login'e, yetkisi yoksa erişim engellendi sayfasına
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";

    options.Events.OnRedirectToLogin = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        else
            context.Response.Redirect(context.RedirectUri);

        return Task.CompletedTask;
    };

    options.Events.OnRedirectToAccessDenied = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
        else
            context.Response.Redirect(context.RedirectUri);

        return Task.CompletedTask;
    };
});

builder.Services.AddAuthentication()
    .AddScheme<AuthenticationSchemeOptions, McpTokenHandler>(McpTokenHandler.SchemeName, null);

builder.Services.AddControllersWithViews(options =>
{
    // model binding hata mesajları varsayılanda ingilizce, türkçeye çevirdim
    options.ModelBindingMessageProvider.SetValueMustBeANumberAccessor(field => $"{field} alanına sayı girilmeli.");
    options.ModelBindingMessageProvider.SetAttemptedValueIsInvalidAccessor((value, field) => $"'{value}' değeri {field} için geçerli değil.");
    options.ModelBindingMessageProvider.SetValueMustNotBeNullAccessor(value => "Bu alan boş bırakılamaz.");
});

builder.Services.AddScoped<IAvailabilityService, AvailabilityService>();
builder.Services.AddScoped<IPetService, PetService>();
builder.Services.AddScoped<IVaccinationService, VaccinationService>();
builder.Services.AddScoped<IAppointmentService, AppointmentService>();
builder.Services.AddScoped<IVeterinarianService, VeterinarianService>();
builder.Services.AddScoped<IReportService, ReportService>();
builder.Services.AddScoped<IApiTokenService, ApiTokenService>();

builder.Services.AddHttpContextAccessor();
builder.Services.AddMcpServer()
    .WithHttpTransport(options => options.Stateless = true)
    .WithTools<VetClinicTools>();

var app = builder.Build();

// açılışta migration + roller + admin + örnek veri
using (var scope = app.Services.CreateScope())
{
    await DbSeeder.SeedAsync(scope.ServiceProvider);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

// 404/403 gibi hatalarda tarayıcıda boş sayfa yerine kendi hata sayfamızı gösteriyorum.
// API ve MCP uçları kendi cevaplarını döndürsün diye onları hariç tuttum.
app.UseWhen(ctx => !ctx.Request.Path.StartsWithSegments("/api") && !ctx.Request.Path.StartsWithSegments("/mcp"),
    branch => branch.UseStatusCodePagesWithReExecute("/Home/StatusCode/{0}"));

// uygulama türkçe kültürde çalışsın: ücret "₺450,00" gibi görünsün, formda ondalık virgülle girilsin
var trCulture = new CultureInfo("tr-TR");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(trCulture),
    SupportedCultures = new[] { trCulture },
    SupportedUICultures = new[] { trCulture }
});

app.UseRouting();

// sıra önemli: önce kimlik (kim bu?), sonra yetki (buna izni var mı?)
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapMcp("/mcp")
    .RequireAuthorization(new AuthorizeAttribute { AuthenticationSchemes = McpTokenHandler.SchemeName });

app.Run();
