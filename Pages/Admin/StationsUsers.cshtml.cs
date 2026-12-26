using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using SmartChargingApp.Services;

namespace SmartChargingApp.Pages.Admin;

// Screen 14 — Admin: Approve/Reject Stations & Manage User Accounts
public class StationsUsersModel : BasePageModel
{
    public StationsUsersModel(DbHelper db) : base(db) { }

    public class StationRow
    {
        public int StationId { get; set; }
        public string Name { get; set; } = "";
        public string Location { get; set; } = "";
        public string Status { get; set; } = "";
        public string ManagerName { get; set; } = "";
        public string ManagerEmail { get; set; } = "";
        public string? ReviewedBy { get; set; }
        public DateTime? ApproveDate { get; set; }
        public int PortCount { get; set; }
    }

    public class UserRow
    {
        public int UserId { get; set; }
        public string FullName { get; set; } = "";
        public string Email { get; set; } = "";
        public string Phone { get; set; } = "";
        public string Role { get; set; } = "";
        public string Status { get; set; } = "";
        public DateTime? CreatedAt { get; set; }
    }

    [BindProperty(SupportsGet = true)] public string StationStatus { get; set; } = "All";
    [BindProperty(SupportsGet = true)] public string? UserSearch { get; set; }
    [BindProperty(SupportsGet = true)] public string UserRoleFilter { get; set; } = "All";

    public List<StationRow> Stations { get; set; } = new();
    public List<UserRow> UsersList { get; set; } = new();

    public int PendingStationsCount { get; set; }
    public int ApprovedStationsCount { get; set; }
    public int ActiveUsersCount { get; set; }
    public int SuspendedUsersCount { get; set; }

    private void Load()
    {
        using var conn = _db.CreateConnection();
        conn.Open();

        const string stSql = @"
            SELECT cs.Station_ID, cs.Name, cs.Location, cs.Status,
                   uMgr.F_name + ' ' + uMgr.Last_name AS ManagerName,
                   ISNULL(uMgr.Email, '') AS ManagerEmail,
                   CASE WHEN uAdm.User_ID IS NOT NULL THEN uAdm.F_name + ' ' + uAdm.Last_name ELSE NULL END AS ReviewedBy,
                   cs.Approve_Date,
                   (SELECT COUNT(*) FROM ChargingPort cp WHERE cp.SID = cs.Station_ID) AS PortCount
            FROM ChargingStation cs
            INNER JOIN StationManager sm ON cs.MID = sm.UID
            INNER JOIN Users uMgr ON sm.UID = uMgr.User_ID
            LEFT JOIN Users uAdm ON cs.AID = uAdm.User_ID
            ORDER BY CASE WHEN cs.Status = 'Pending' THEN 0 WHEN cs.Status = 'Approved' THEN 1 ELSE 2 END, cs.Station_ID DESC";

        var allStations = new List<StationRow>();
        using (var c1 = new SqlCommand(stSql, conn))
        using (var r = c1.ExecuteReader())
        {
            while (r.Read())
            {
                allStations.Add(new StationRow
                {
                    StationId = r.GetInt32(0),
                    Name = r.GetString(1),
                    Location = r.GetString(2),
                    Status = r.GetString(3),
                    ManagerName = r.GetString(4),
                    ManagerEmail = r.GetString(5),
                    ReviewedBy = r.IsDBNull(6) ? null : r.GetString(6),
                    ApproveDate = r.IsDBNull(7) ? null : r.GetDateTime(7),
                    PortCount = r.GetInt32(8)
                });
            }
        }

        PendingStationsCount = allStations.Count(s => s.Status == "Pending");
        ApprovedStationsCount = allStations.Count(s => s.Status == "Approved");
        Stations = StationStatus == "All"
            ? allStations
            : allStations.Where(s => s.Status.Equals(StationStatus, StringComparison.OrdinalIgnoreCase)).ToList();

        const string usrSql = @"
            SELECT u.User_ID, u.F_name + ' ' + u.Last_name AS FullName,
                   ISNULL(u.Email, '') AS Email, u.Phone_Number, u.Status, u.Created_At,
                   CASE
                       WHEN a.UID IS NOT NULL THEN 'Admin'
                       WHEN sm.UID IS NOT NULL THEN 'StationManager'
                       WHEN d.UID IS NOT NULL THEN 'Driver'
                       ELSE 'User'
                   END AS UserRole
            FROM Users u
            LEFT JOIN Admin a ON u.User_ID = a.UID
            LEFT JOIN StationManager sm ON u.User_ID = sm.UID
            LEFT JOIN Driver d ON u.User_ID = d.UID
            ORDER BY u.Created_At DESC, u.User_ID DESC";

        var allUsers = new List<UserRow>();
        using (var c2 = new SqlCommand(usrSql, conn))
        using (var r = c2.ExecuteReader())
        {
            while (r.Read())
            {
                allUsers.Add(new UserRow
                {
                    UserId = r.GetInt32(0),
                    FullName = r.GetString(1),
                    Email = r.GetString(2),
                    Phone = r.GetString(3).Trim(),
                    Status = r.GetString(4),
                    CreatedAt = r.IsDBNull(5) ? null : r.GetDateTime(5),
                    Role = r.GetString(6)
                });
            }
        }

        ActiveUsersCount = allUsers.Count(u => u.Status == "Active");
        SuspendedUsersCount = allUsers.Count(u => u.Status == "Suspended");

        IEnumerable<UserRow> filtered = allUsers;
        if (!string.IsNullOrWhiteSpace(UserSearch))
        {
            string q = UserSearch.Trim();
            filtered = filtered.Where(u =>
                u.FullName.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                u.Email.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                u.Phone.Contains(q, StringComparison.OrdinalIgnoreCase));
        }
        if (UserRoleFilter != "All")
        {
            filtered = filtered.Where(u => u.Role.Equals(UserRoleFilter, StringComparison.OrdinalIgnoreCase));
        }
        UsersList = filtered.ToList();
    }

    public IActionResult OnGet()
    {
        var guard = RequireRole("Admin");
        if (guard != null) return guard;
        Load();
        return Page();
    }

    public IActionResult OnPostDecideStation(int stationId, string decision)
    {
        var guard = RequireRole("Admin");
        if (guard != null) return guard;

        if (decision != "Approved" && decision != "Rejected")
        {
            ErrorMessage = "Decision must be Approved or Rejected.";
            return RedirectToPage(new { StationStatus, UserSearch, UserRoleFilter });
        }

        using var conn = _db.CreateConnection();
        conn.Open();

        const string sql = @"
            UPDATE ChargingStation
            SET Status = @Decision,
                AID = @AdminId,
                Approve_Date = CASE WHEN @Decision = 'Approved' THEN GETDATE() ELSE NULL END
            WHERE Station_ID = @Sid";

        using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Decision", decision);
        cmd.Parameters.AddWithValue("@AdminId", CurrentUserId!.Value);
        cmd.Parameters.AddWithValue("@Sid", stationId);

        if (cmd.ExecuteNonQuery() == 1)
            ToastMessage = $"Station #{stationId} has been {decision.ToLowerInvariant()}.";
        else
            ErrorMessage = "Station was not found.";

        return RedirectToPage(new { StationStatus, UserSearch, UserRoleFilter });
    }

    public IActionResult OnPostToggleUserStatus(int userId, string newStatus)
    {
        var guard = RequireRole("Admin");
        if (guard != null) return guard;

        if (newStatus != "Active" && newStatus != "Suspended")
        {
            ErrorMessage = "Invalid account status.";
            return RedirectToPage(new { StationStatus, UserSearch, UserRoleFilter });
        }
        if (userId == CurrentUserId!.Value && newStatus == "Suspended")
        {
            ErrorMessage = "You cannot suspend your own Admin account.";
            return RedirectToPage(new { StationStatus, UserSearch, UserRoleFilter });
        }

        using var conn = _db.CreateConnection();
        conn.Open();
        using var cmd = new SqlCommand("UPDATE Users SET Status = @St WHERE User_ID = @Uid", conn);
        cmd.Parameters.AddWithValue("@St", newStatus);
        cmd.Parameters.AddWithValue("@Uid", userId);

        if (cmd.ExecuteNonQuery() == 1)
            ToastMessage = $"Account status updated to {newStatus}.";
        else
            ErrorMessage = "User account was not found.";

        return RedirectToPage(new { StationStatus, UserSearch, UserRoleFilter });
    }
}
