using Microsoft.AspNetCore.Identity;

namespace ServiceDesk.Data;

/// <summary>Користувач системи: логін і пароль зберігає Identity, тут додаткове поле з ім'ям для показу.</summary>
public class ApplicationUser : IdentityUser
{
    public string DisplayName { get; set; } = "";
}
