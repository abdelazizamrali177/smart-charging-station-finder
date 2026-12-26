using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using SmartChargingApp.Services;

namespace SmartChargingApp.Pages.Account;

public class SignUpModel : BasePageModel
{
    public SignUpModel(DbHelper db) : base(db) { }

    [BindProperty, Required, StringLength(50)]
    public string FirstName { get; set; } = "";

    [BindProperty, StringLength(50)]
    public string? SecondName { get; set; }

    [BindProperty, Required, StringLength(50)]
    public string LastName { get; set; } = "";

    [BindProperty, Required, EmailAddress, StringLength(100)]
    public string Email { get; set; } = "";

    [BindProperty, Required, RegularExpression(@"^\d{11}$", ErrorMessage = "Phone number must be exactly 11 digits (e.g., 01012345678).")]
    public string PhoneNumber { get; set; } = "";

    [BindProperty, Required]
    public string AccountRole { get; set; } = "Driver";

    [BindProperty, Required, MinLength(8, ErrorMessage = "Password must be at least 8 characters.")]
    public string Password { get; set; } = "";

    [BindProperty, Required, Compare(nameof(Password), ErrorMessage = "Passwords do not match.")]
    public string ConfirmPassword { get; set; } = "";

    public string? SignUpError { get; set; }

    public IActionResult OnGet()
    {
        if (CurrentUserId != null)
            return RedirectToPage(GetHomePageForRole(CurrentUserRole));
        return Page();
    }

    public IActionResult OnPost()
    {
        if (AccountRole != "Driver" && AccountRole != "StationManager")
        {
            ModelState.AddModelError(nameof(AccountRole), "Select Driver or Station Manager.");
        }

        if (!ModelState.IsValid) return Page();

        using var conn = _db.CreateConnection();
        conn.Open();

        // Check duplicate email
        using (var checkCmd = new SqlCommand("SELECT COUNT(*) FROM Users WHERE LOWER(Email) = LOWER(@Email)", conn))
        {
            checkCmd.Parameters.AddWithValue("@Email", Email.Trim());
            if (Convert.ToInt32(checkCmd.ExecuteScalar()) > 0)
            {
                SignUpError = "This email address is already registered.";
                return Page();
            }
        }

        using var tx = conn.BeginTransaction();
        try
        {
            int newUserId = _db.GetNextId(conn, "Users", "User_ID", tx);
            string hashedPassword = DbHelper.HashPassword(Password);

            const string insertUserSql = @"
                INSERT INTO Users (User_ID, F_name, Sec_Name, Last_name, Email, Password, Phone_Number, Status, Created_At)
                VALUES (@UserId, @FName, @SecName, @LName, @Email, @Password, @Phone, 'Active', GETDATE())";

            using (var userCmd = new SqlCommand(insertUserSql, conn, tx))
            {
                userCmd.Parameters.AddWithValue("@UserId", newUserId);
                userCmd.Parameters.AddWithValue("@FName", FirstName.Trim());
                userCmd.Parameters.AddWithValue("@SecName", string.IsNullOrWhiteSpace(SecondName) ? (object)DBNull.Value : SecondName.Trim());
                userCmd.Parameters.AddWithValue("@LName", LastName.Trim());
                userCmd.Parameters.AddWithValue("@Email", Email.Trim().ToLowerInvariant());
                userCmd.Parameters.AddWithValue("@Password", hashedPassword);
                userCmd.Parameters.AddWithValue("@Phone", PhoneNumber.Trim());
                userCmd.ExecuteNonQuery();
            }

            string roleSql = AccountRole == "StationManager"
                ? "INSERT INTO StationManager (UID) VALUES (@UserId)"
                : "INSERT INTO Driver (UID) VALUES (@UserId)";

            using (var roleCmd = new SqlCommand(roleSql, conn, tx))
            {
                roleCmd.Parameters.AddWithValue("@UserId", newUserId);
                roleCmd.ExecuteNonQuery();
            }

            tx.Commit();

            string fullName = $"{FirstName.Trim()} {LastName.Trim()}";
            HttpContext.Session.SetInt32("UserId", newUserId);
            HttpContext.Session.SetString("UserRole", AccountRole);
            HttpContext.Session.SetString("UserName", fullName);
            HttpContext.Session.SetString("UserEmail", Email.Trim().ToLowerInvariant());

            ToastMessage = "Account created successfully!";
            return RedirectToPage(GetHomePageForRole(AccountRole));
        }
        catch (Exception ex)
        {
            tx.Rollback();
            SignUpError = "Could not create account: " + ex.Message;
            return Page();
        }
    }
}
