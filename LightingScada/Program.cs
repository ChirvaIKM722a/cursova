using LightingScada.Data;
using LightingScada.Models;
using LightingScada.Notifications;
using LightingScada.Security;
using LightingScada.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

builder.Services.AddAntiforgery(options => options.HeaderName = "X-CSRF-TOKEN");
builder.Services.Configure<MqttSettings>(builder.Configuration.GetSection("Mqtt"));
builder.Services.AddSingleton<SensorDataStore>();
builder.Services.AddSingleton<ActuatorStateCache>();
builder.Services.AddSingleton<MqttCommandPublisher>();
builder.Services.AddSingleton<SchemeConfigService>();
builder.Services.AddSingleton<AlarmSettingsService>();

// Сповіщення: Telegram + резервний канал у лог
builder.Services.Configure<TelegramOptions>(
    builder.Configuration.GetSection("Telegram"));
builder.Services.AddHttpClient();
builder.Services.AddSingleton<INotificationChannel, TelegramChannel>();
builder.Services.AddSingleton<INotificationChannel, LogChannel>();
builder.Services.AddSingleton<NotificationService>();
builder.Services.AddSingleton<AlarmMonitor>();

builder.Services.AddHostedService<MqttSubscriberService>();

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// ASP.NET Core Identity: політика паролів і блокування облікового запису
builder.Services.AddIdentity<IdentityUser, IdentityRole>(options =>
{
    options.SignIn.RequireConfirmedAccount = false;

    // Вимоги до пароля
    options.Password.RequiredLength = 8;
    options.Password.RequireDigit = true;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;

    // Блокування: 3 невдалі спроби → 5 хвилин
    options.Lockout.MaxFailedAccessAttempts = 3;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    options.Lockout.AllowedForNewUsers = true;
})
.AddEntityFrameworkStores<ApplicationDbContext>();

// Cookie сеансу: 20 хвилин бездіяльності, недоступна для JavaScript
builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = "LightingScada.Auth";
    options.Cookie.HttpOnly = true;
    options.ExpireTimeSpan = TimeSpan.FromMinutes(20);
    options.SlidingExpiration = true;
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
});

builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();

    options.AddPolicy("CanSaveReadings", policy =>
    {
        policy.RequireRole(AppRoles.Operator, AppRoles.Technician, AppRoles.Admin);
    });


    options.AddPolicy("CanControl", policy =>
    {
        policy.RequireRole(AppRoles.Operator, AppRoles.Technician, AppRoles.Admin);
    });

    options.AddPolicy("CanConfigure", policy =>
    {
        policy.RequireRole(AppRoles.Technician, AppRoles.Admin);
    });
});


builder.Services.Configure<SecurityStampValidatorOptions>(options =>
{
    options.ValidationInterval = TimeSpan.FromMinutes(1);
});

var app = builder.Build();


using (IServiceScope scope = app.Services.CreateScope())
{
    await IdentitySeeder.SeedAsync(scope.ServiceProvider);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}

app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
