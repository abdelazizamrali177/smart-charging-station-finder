using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using SmartChargingApp.Services;

namespace SmartChargingApp.Pages.Account;

public class ProfileModel : BasePageModel
{
    public ProfileModel(DbHelper db) : base(db) { }

    public string FullName { get; set; } = "";
    public string Status { get; set; } = "";
    public DateTime? CreatedAt { get; set; }

    [BindProperty, EmailAddress]
    public string Email { get; set; } = "";

    [BindProperty, RegularExpression(@"^\d{11}$", ErrorMessage = "Phone must be exactly 11 digits.")]
    public string PhoneNumber { get; set; } = "";

    [BindProperty]
    public string? CurrentPassword { get; set; }

    [BindProperty]
    public string? NewPassword { get; set; }

    [BindProperty]
    public string? ConfirmNewPassword { get; set; }

    private void LoadProfile()
    {
        using var conn = _db.CreateConnection();
        conn.Open();

        const string sql = @"
            SELECT F_name, Sec_Name, Last_name, Email, Phone_Number, Status, Created_At
            FROM Users
            WHERE User_ID = @UserId";

        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@UserId", CurrentUserId!.Value);

        using var r = cmd.ExecuteReader();
        if (r.Read())
        {
            string sec = r.IsDBNull(1) ? "" : " " + r.GetString(1);
            FullName = $"{r.GetString(0)}{sec} {r.GetString(2)}";
            Email = r.IsDBNull(3) ? "" : r.GetString(3);
            PhoneNumber = r.GetString(4).Trim();
            Status = r.GetString(5);
            CreatedAt = r.IsDBNull(6) ? null : r.GetDateTime(6);
        }
    }

    public IActionResult OnGet()
    {
        var guard = RequireRole();
        if (guard != null) return guard;

        LoadProfile();
        return Page();
    }

    public IActionResult OnPostUpdateProfile()
    {
        var guard = RequireRole();
        if (guard != null) return guard;

        if (string.IsNullOrWhiteSpace(Email) || !new EmailAddressAttribute().IsValid(Email))
        {
            ErrorMessage = "Please enter a valid email address.";
            return RedirectToPage();
        }
        if (string.IsNullOrWhiteSpace(PhoneNumber) || PhoneNumber.Trim().Length != 11 || !PhoneNumber.Trim().All(char.IsDigit))
        {
            ErrorMessage = "Phone number must be exactly 11 digits.";
            return RedirectToPage();
        }

        using var conn = _db.CreateConnection();
        conn.Open();

        using (var dupCmd = new SqlCommand("SELECT COUNT(*) FROM Users WHERE LOWER(Email) = LOWER(@Email) AND User_ID <> @UserId", conn))
        {
            dupCmd.Parameters.AddWithValue("@Email", Email.Trim());
            dupCmd.Parameters.AddWithValue("@UserId", CurrentUserId!.Value);
            if (Convert.ToInt32(dupCmd.ExecuteScalar()) > 0)
            {
                ErrorMessage = "Another account is already using that email.";
                return RedirectToPage();
            }
        }

        const string sql = "UPDATE Users SET Email = @Email, Phone_Number = @Phone WHERE User_ID = @UserId";
        using (var cmd = new SqlCommand(sql, conn))
        {
            cmd.Parameters.AddWithValue("@Email", Email.Trim().ToLowerInvariant());
            cmd.Parameters.AddWithValue("@Phone", PhoneNumber.Trim());
            cmd.Parameters.AddWithValue("@UserId", CurrentUserId!.Value);
            cmd.ExecuteNonQuery();
        }

        HttpContext.Session.SetString("UserEmail", Email.Trim().ToLowerInvariant());
        ToastMessage = "Profile contact info updated.";
        return RedirectToPage();
    }

    public IActionResult OnPostChangePassword()
    {
        var guard = RequireRole();
        if (guard != null) return guard;

        if (string.IsNullOrEmpty(CurrentPassword) || string.IsNullOrEmpty(NewPassword) || string.IsNullOrEmpty(ConfirmNewPassword))
        {
            ErrorMessage = "All password fields are required.";
            return RedirectToPage();
        }
        if (NewPassword.Length < 8)
        {
            ErrorMessage = "New password must be at least 8 characters.";
            return RedirectToPage();
        }
        if (NewPassword != ConfirmNewPassword)
        {
            ErrorMessage = "New password and confirmation do not match.";
            return RedirectToPage();
        }

        using var conn = _db.CreateConnection();
        conn.Open();

        string? storedPass;
        using (var getCmd = new SqlCommand("SELECT Password FROM Users WHERE User_ID = @UserId", conn))
        {
            getCmd.Parameters.AddWithValue("@UserId", CurrentUserId!.Value);
            storedPass = getCmd.ExecuteScalar() as string;
        }

        if (storedPass == null || !DbHelper.VerifyPassword(CurrentPassword, storedPass))
        {
            ErrorMessage = "Current password is incorrect.";
            return RedirectToPage();
        }

        using (var updCmd = new SqlCommand("UPDATE Users SET Password = @NewPass WHERE User_ID = @UserId", conn))
        {
            updCmd.Parameters.AddWithValue("@NewPass", DbHelper.HashPassword(NewPassword));
            updCmd.Parameters.AddWithValue("@UserId", CurrentUserId!.Value);
            updCmd.ExecuteNonQuery();
        }

        ToastMessage = "Password updated and encrypted successfully.";
        return RedirectToPage();
    }
}
