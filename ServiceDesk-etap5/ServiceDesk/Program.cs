using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ServiceDesk.Data;
using ServiceDesk.Services;

var builder = WebApplication.CreateBuilder(args);

// Локальні налаштування (пароль адміна тощо). Файл не потрапляє в Git.
builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: false);

// Текст і реквізити акта. reloadOnChange: правки файлу підхоплюються без перезапуску.
builder.Configuration.AddJsonFile("actsettings.json", optional: true, reloadOnChange: true);

// База SQLite — один файл у папці App_Data поруч із програмою.
var dataDir = Path.Combine(builder.Environment.ContentRootPath, "App_Data");
Directory.CreateDirectory(dataDir);
var dbPath = Path.Combine(dataDir, "servicedesk.db");

builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlite($"Data Source={dbPath}"));

builder.Services
    .AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;

        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(10);

        options.User.RequireUniqueEmail = false;
    })
    .AddEntityFrameworkStores<AppDbContext>()
    .AddClaimsPrincipalFactory<AppClaimsPrincipalFactory>();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.ExpireTimeSpan = TimeSpan.FromHours(12);
    options.SlidingExpiration = true;
    options.Cookie.Name = "ServiceDesk.Auth";
    options.Cookie.HttpOnly = true;
});

builder.Services.AddRazorPages(options =>
{
    // Усі сторінки закриті логіном, крім перелічених нижче.
    options.Conventions.AuthorizeFolder("/");
    options.Conventions.AllowAnonymousToPage("/Account/Login");
    options.Conventions.AllowAnonymousToPage("/Account/AccessDenied");
    options.Conventions.AllowAnonymousToPage("/Error");
});

// Реквізити та текст акта (файл actsettings.json) і сервіс збереження фото.
builder.Services.Configure<ActSettings>(builder.Configuration.GetSection("Act"));
builder.Services.AddSingleton<PhotoService>();

// Дозволяємо завантажувати до ~64 МБ за один запит (два фото з телефону).
builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = 64L * 1024 * 1024;
});

var app = builder.Build();

// Створення/оновлення бази та початкових даних при кожному запуску.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

    if (!db.Database.GetMigrations().Any())
    {
        throw new InvalidOperationException(
            "У проєкті немає міграцій бази даних. Виконайте у папці проєкту команду: dotnet ef migrations add InitialCreate");
    }

    await db.Database.MigrateAsync();
    await DbSeeder.SeedAsync(scope.ServiceProvider, app.Configuration);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
}

app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapRazorPages();

// Фото віддаються лише авторизованим користувачам (папка App_Data не є публічною).
app.MapGet("/photos/{id:int}", async (int id, AppDbContext db, PhotoService photos, HttpContext http) =>
{
    var photo = await db.RecordPhotos.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);
    if (photo == null)
    {
        return Results.NotFound();
    }

    var path = photos.GetFullPath(photo.FileName);
    if (!File.Exists(path))
    {
        return Results.NotFound();
    }

    http.Response.Headers.CacheControl = "private, max-age=86400";
    return Results.File(path, "image/jpeg");
}).RequireAuthorization();

app.Run();
