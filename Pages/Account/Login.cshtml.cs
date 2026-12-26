using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using SmartChargingApp.Services;

namespace SmartChargingApp.Pages.Account;

public class LoginModel : BasePageModel
{
    public LoginModel(DbHelper db) : base(db) { }

    [BindProperty, Required(ErrorMessage = "Email is required."), EmailAddress]
    public string Email { get; set; } = "";

    [BindProperty, Required(ErrorMessage = "Password is required.")]
    public string Password { get; set; } = "";

    public string? LoginError { get; set; }

    public IActionResult OnGet()
    {
        if (CurrentUserId != null && !string.IsNullOrEmpty(CurrentUserRole))
            return RedirectToPage(GetHomePageForRole(CurrentUserRole));
        return Page();
    }

    public IActionResult OnPost()
    {
        if (!ModelState.IsValid) return Page();

        using var conn = _db.CreateConnection();
        conn.Open();

        const string sql = @"
            SELECT u.User_ID, u.F_name, u.Last_name, u.Email, u.Password, u.Status,
                   CASE
                       WHEN a.UID IS NOT NULL THEN 'Admin'
                       WHEN sm.UID IS NOT NULL THEN 'StationManager'
                       WHEN d.UID IS NOT NULL THEN 'Driver'
                       ELSE 'Unknown'
                   END AS UserRole
            FROM Users u
            LEFT OUTER JOIN Admin a ON u.User_ID = a.UID
            LEFT OUTER JOIN StationManager sm ON u.User_ID = sm.UID
            LEFT OUTER JOIN Driver d ON u.User_ID = d.UID
            WHERE LOWER(u.Email) = LOWER(@Email)";

        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Email", Email.Trim());

        using var r = cmd.ExecuteReader();
        if (!r.Read())
        {
            LoginError = "Invalid email or password.";
            return Page();
        }

        int userId = r.GetInt32(0);
        string fullName = $"{r.GetString(1)} {r.GetString(2)}";
        string emailDb = r.IsDBNull(3) ? Email.Trim() : r.GetString(3);
        string storedPassword = r.GetString(4);
        string status = r.GetString(5);
        string role = r.GetString(6);

        if (!DbHelper.VerifyPassword(Password, storedPassword))
        {
            LoginError = "Invalid email or password.";
            return Page();
        }

        if (!string.Equals(status, "Active", StringComparison.OrdinalIgnoreCase))
        {
            LoginError = "This account is suspended. Contact an Administrator.";
            return Page();
        }

        if (role == "Unknown")
        {
            LoginError = "Account has no assigned role.";
            return Page();
        }

        HttpContext.Session.SetInt32("UserId", userId);
        HttpContext.Session.SetString("UserRole", role);
        HttpContext.Session.SetString("UserName", fullName);
        HttpContext.Session.SetString("UserEmail", emailDb);

        ToastMessage = $"Welcome back, {fullName}.";
        return RedirectToPage(GetHomePageForRole(role));
    }

    public IActionResult OnPostLogout()
    {
        HttpContext.Session.Clear();
        ToastMessage = "You have been signed out.";
        return RedirectToPage("/Account/Login");
    }

    public IActionResult OnGetLogout()
    {
        HttpContext.Session.Clear();
        ToastMessage = "You have been signed out.";
        return RedirectToPage("/Account/Login");
    }
}
