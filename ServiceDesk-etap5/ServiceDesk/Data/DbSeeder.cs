using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ServiceDesk.Data;

public class SeedUser
{
    public string UserName { get; set; } = "";
    public string Password { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string Role { get; set; } = Roles.ExpertPc;
}

/// <summary>Створює ролі, шаблони видів робіт та початкових користувачів з appsettings.Local.json.</summary>
public static class DbSeeder
{
    // Початковий перелік видів робіт. Редагування через адмінку з'явиться на етапі адмінки.
    private static readonly string[] DefaultWorkTypes =
    {
        "Діагностика",
        "Чистка",
        "Апгрейд",
        "Гарантійний ремонт",
        "Ремонт",
        "Встановлення ОС / ПЗ"
    };

    public static async Task SeedAsync(IServiceProvider services, IConfiguration config)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var db = services.GetRequiredService<AppDbContext>();

        foreach (var role in Roles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        // Шаблони видів робіт: наповнюємо лише порожню таблицю.
        if (!await db.WorkTypeTemplates.AnyAsync())
        {
            for (var i = 0; i < DefaultWorkTypes.Length; i++)
            {
                db.WorkTypeTemplates.Add(new WorkTypeTemplate
                {
                    Name = DefaultWorkTypes[i],
                    SortOrder = (i + 1) * 10,
                    IsActive = true
                });
            }

            await db.SaveChangesAsync();
        }

        // Головний адмін створюється лише тоді, коли в базі ще немає жодного користувача.
        if (!userManager.Users.Any())
        {
            var section = config.GetSection("SeedAdmin");
            var userName = section["UserName"];
            var password = section["Password"];

            if (string.IsNullOrWhiteSpace(userName) || string.IsNullOrWhiteSpace(password))
            {
                throw new InvalidOperationException(
                    "Не задано логін або пароль головного адміна. " +
                    "Відкрийте файл appsettings.Local.json і впишіть пароль у розділ SeedAdmin (мінімум 8 символів, є хоча б одна цифра і мала літера).");
            }

            await CreateUserAsync(userManager, userName.Trim(), password,
                section["DisplayName"] ?? userName, Roles.HeadAdmin);
        }

        // Додаткові користувачі (тимчасово, до появи адмінки).
        var extraUsers = config.GetSection("SeedUsers").Get<List<SeedUser>>() ?? new List<SeedUser>();
        foreach (var u in extraUsers)
        {
            if (!Roles.All.Contains(u.Role))
            {
                throw new InvalidOperationException(
                    $"Невідома роль '{u.Role}' у користувача '{u.UserName}'. Допустимо: {string.Join(", ", Roles.All)}.");
            }

            if (await userManager.FindByNameAsync(u.UserName.Trim()) == null)
            {
                await CreateUserAsync(userManager, u.UserName.Trim(), u.Password,
                    string.IsNullOrWhiteSpace(u.DisplayName) ? u.UserName : u.DisplayName, u.Role);
            }
        }
    }

    private static async Task CreateUserAsync(
        UserManager<ApplicationUser> userManager,
        string userName, string password, string displayName, string role)
    {
        var user = new ApplicationUser
        {
            UserName = userName,
            DisplayName = displayName,
            EmailConfirmed = true
        };

        var result = await userManager.CreateAsync(user, password);
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                $"Не вдалося створити користувача '{userName}': " +
                string.Join("; ", result.Errors.Select(e => e.Description)));
        }

        await userManager.AddToRoleAsync(user, role);
    }
}
