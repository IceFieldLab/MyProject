using System.Security.Claims;

namespace ServiceDesk.Data;

/// <summary>Ролі системи. Імена ролей у базі — латиницею, на екрані — через Display().</summary>
public static class Roles
{
    public const string HeadAdmin = "HeadAdmin";
    public const string Admin = "Admin";
    public const string ExpertPc = "ExpertPc";

    public static readonly string[] All = { HeadAdmin, Admin, ExpertPc };

    public static string Display(string role) => role switch
    {
        HeadAdmin => "Head admin",
        Admin => "Admin",
        ExpertPc => "Expert PC",
        _ => role
    };

    public static string DisplayFor(ClaimsPrincipal user)
    {
        foreach (var role in All)
        {
            if (user.IsInRole(role))
            {
                return Display(role);
            }
        }
        return "Без ролі";
    }
}
