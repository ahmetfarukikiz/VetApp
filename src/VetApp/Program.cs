using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;
using VetApp.Authentication;
using VetApp.Data;
using VetApp.Endpoints;
using VetApp.Entities;
using VetApp.Enums;
using VetApp.Helpers;
using VetApp.Mcp;
using VetApp.Services;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "Veritabanı bağlantı dizesi ('ConnectionStrings:DefaultConnection') tanımlı değil. " +
        "Lütfen appsettings.Development.json veya User Secrets içinde PostgreSQL bağlantınızı yapılandırın.");
}

// Veritabanı
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(connectionString));

// ASP.NET Core Identity ve Güvenlik Kuralları
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.Password.RequiredLength = 6;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireNonAlphanumeric = false;

        options.User.RequireUniqueEmail = true;

        options.Lockout.AllowedForNewUsers = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(1);
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders()
    .AddClaimsPrincipalFactory<ApplicationUserClaimsPrincipalFactory>();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.SlidingExpiration = true;
    options.ExpireTimeSpan = TimeSpan.FromHours(8);


    options.Events.OnRedirectToLogin = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        }

        context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };

    options.Events.OnRedirectToAccessDenied = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        }

        context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
});

// Soft Delete / Şifre değişiminde SecurityStamp değiştiğinde aktif oturumun kısa sürede düşmesi için
// (TimeSpan.Zero her istekte DB sorgusu attığı için 15 sn aralıkla dengelenir):
builder.Services.Configure<SecurityStampValidatorOptions>(options =>
{
    options.ValidationInterval = TimeSpan.FromSeconds(15);
});

// MCP sunucusu için Bearer Kişisel Erişim Anahtarı (PAT) kimlik doğrulama şeması
builder.Services.AddAuthentication()
    .AddScheme<AuthenticationSchemeOptions, PatAuthenticationHandler>(
        PatAuthenticationDefaults.AuthenticationScheme,
        _ => { });

// İş Mantığı Servisleri
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<FileUploadService>();
builder.Services.AddScoped<UserDeactivationService>();
builder.Services.AddScoped<HomeService>();
builder.Services.AddScoped<ClinicSettingsService>();
builder.Services.AddScoped<ServiceCatalogService>();
builder.Services.AddScoped<VeterinarianAdminService>();
builder.Services.AddScoped<MemberAdminService>();
builder.Services.AddScoped<PublicVetService>();
builder.Services.AddScoped<PetService>();
builder.Services.AddScoped<AppointmentService>();
builder.Services.AddScoped<VetProfileService>();
builder.Services.AddScoped<VaccinationService>();
builder.Services.AddScoped<ReportService>();
builder.Services.AddScoped<TokenService>();

builder.Services.AddControllersWithViews(options =>
{
    options.ModelBinderProviders.Insert(0, new FlexibleDecimalModelBinderProvider());
});

builder.Services.AddOpenApi();

builder.Services.AddCors(options =>
{
    options.AddPolicy("McpInspectorDev", policy =>
    {
        policy.SetIsOriginAllowed(origin =>
                Uri.TryCreate(origin, UriKind.Absolute, out var uri) &&
                (uri.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase) || uri.Host == "127.0.0.1"))
            .AllowAnyHeader()
            .AllowAnyMethod()
            .WithExposedHeaders("Mcp-Session-Id");
    });
});

builder.Services.AddMcpServer(options =>
    {
        options.ServerInfo = new()
        {
            Name = "ikizler-veteriner-mcp",
            Version = "1.0.0"
        };
    })
    .WithHttpTransport(options =>
    {
        // Her MCP araç çağrısı kendi HTTP DI kapsamını (DbContext + ClaimsPrincipal) kullanır;
        // iptal edilen anahtarlar anında reddedilir ve yeniden başlatmalarda oturum hatası oluşmaz.
        options.Stateless = true;
    })
    .WithTools<VetMcpTools>();

var app = builder.Build();

// Başlangıç verilerini (Roller, Admin, Klinik, Örnek Veteriner/Üye/Randevu) yükle
if (!EF.IsDesignTime)
{
    await DbInitializer.SeedAsync(app.Services);
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

// Geliştirme ortamında MCP Inspector'ın http://localhost:5012/mcp üzerinden sertifika hatası almadan bağlanabilmesi için
app.UseWhen(
    ctx => !app.Environment.IsDevelopment() || !ctx.Request.Path.StartsWithSegments("/mcp"),
    branch => branch.UseHttpsRedirection());

// MVC sayfalarında 404/403 gibi durum kodları için kurumsal Türkçe hata ekranı göster (API ve MCP JSON yanıtlarını bozma)
app.UseWhen(
    ctx => !ctx.Request.Path.StartsWithSegments("/api")
        && !ctx.Request.Path.StartsWithSegments("/mcp")
        && !ctx.Request.Path.StartsWithSegments("/openapi")
        && !ctx.Request.Path.StartsWithSegments("/scalar"),
    branch => branch.UseStatusCodePagesWithReExecute("/Home/StatusCode", "?code={0}"));

app.UseStaticFiles();
app.UseRouting();

if (app.Environment.IsDevelopment())
{
    app.UseCors("McpInspectorDev");
}

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

// OpenAPI JSON (/openapi/v1.json) ve Scalar etkileşimli API arayüzü (/scalar/v1)
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(options =>
    {
        options.WithTitle("İkizler Veteriner Kliniği — REST API");
    });
}

// REST API (Minimal API) Uçları
app.MapVetEndpoints();
app.MapAppointmentApiEndpoints();
app.MapPetApiEndpoints();
app.MapReportEndpoints();

// MCP Sunucusu (/mcp — yalnızca Bearer PAT ile doğrulanmış Hayvan Sahibi hesapları)
var mcpEndpoint = app.MapMcp("/mcp")
    .RequireAuthorization(policy =>
        policy.AddAuthenticationSchemes(PatAuthenticationDefaults.AuthenticationScheme)
              .RequireRole(Roles.Member));

if (app.Environment.IsDevelopment())
{
    mcpEndpoint.RequireCors("McpInspectorDev");
}

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
