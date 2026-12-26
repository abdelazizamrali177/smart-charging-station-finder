using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace SmartChargingApp.Services;

public abstract class BasePageModel : PageModel
{
    protected readonly DbHelper _db;

    protected BasePageModel(DbHelper db)
    {
        _db = db;
    }

    public int? CurrentUserId => HttpContext.Session.GetInt32("UserId");
    public string? CurrentUserRole => HttpContext.Session.GetString("UserRole");
    public string? CurrentUserName => HttpContext.Session.GetString("UserName");
    public string? CurrentUserEmail => HttpContext.Session.GetString("UserEmail");

    [TempData]
    public string? ToastMessage { get; set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    protected IActionResult? RequireRole(params string[] allowedRoles)
    {
        if (CurrentUserId == null || string.IsNullOrEmpty(CurrentUserRole))
        {
            return RedirectToPage("/Account/Login");
        }

        if (allowedRoles.Length > 0 && !allowedRoles.Contains(CurrentUserRole, StringComparer.OrdinalIgnoreCase))
        {
            ErrorMessage = "You do not have permission to access that page.";
            return RedirectToPage(GetHomePageForRole(CurrentUserRole));
        }

        return null;
    }

    public static string GetHomePageForRole(string? role) => role switch
    {
        "Driver" => "/Driver/FindStations",
        "StationManager" => "/Manager/StationsTariffs",
        "Admin" => "/Admin/SystemOverview",
        _ => "/Account/Login"
    };
}
