using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;
using VetApp.Authentication;
using VetApp.Data;
using VetApp.Endpoints;
using VetApp.Entities;
using VetApp.Helpers;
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

// İş Mantığı Servisleri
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

builder.Services.AddControllersWithViews(options =>
{
    options.ModelBinderProviders.Insert(0, new FlexibleDecimalModelBinderProvider());
});

builder.Services.AddOpenApi();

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

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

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

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
