using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using SmartChargingApp.Services;

namespace SmartChargingApp.Pages.Admin;

// Screen 15 — Admin: Support Tickets (FULL OUTER JOIN) & Create Admin Account
public class TicketsAdminsModel : BasePageModel
{
    public TicketsAdminsModel(DbHelper db) : base(db) { }

    public class TicketRow
    {
        public int TicketId { get; set; }
        public string Subject { get; set; } = "";
        public string Description { get; set; } = "";
        public string Status { get; set; } = "";
        public DateTime? CreatedDate { get; set; }
        public DateTime? SolveDate { get; set; }
        public string DriverName { get; set; } = "";
        public string? RelatedEntity { get; set; }
        public int? AdminId { get; set; }
        public string? AdminName { get; set; }
        public string? AdminRole { get; set; }
    }

    public class AdminSummaryRow
    {
        public int AdminId { get; set; }
        public string FullName { get; set; } = "";
        public string Email { get; set; } = "";
        public string AdminRole { get; set; } = "";
        public string Status { get; set; } = "";
        public int AssignedTickets { get; set; }
        public int ResolvedTickets { get; set; }
    }

    [BindProperty(SupportsGet = true)] public string TicketFilter { get; set; } = "All";

    public List<TicketRow> Tickets { get; set; } = new();
    public List<AdminSummaryRow> Admins { get; set; } = new();

    public int OpenTicketsCount { get; set; }
    public int InProgressTicketsCount { get; set; }
    public int ResolvedTicketsCount { get; set; }

    private void Load()
    {
        using var conn = _db.CreateConnection();
        conn.Open();

        // FULL OUTER JOIN between SupportTicket and Admin (captures unassigned tickets AND admins with zero tickets)
        const string fullSql = @"
            SELECT st.Ticket_ID, st.Subject, st.Description, st.Status, st.Created_Date, st.Solve_Date,
                   uDrv.F_name + ' ' + uDrv.Last_name AS DriverName,
                   cs.Name AS StationName,
                   csPort.Name AS PortStationName, cp.Port_Number,
                   pt.Amount, pt.Status AS PayStatus,
                   a.UID AS AdminId,
                   uAdm.F_name + ' ' + uAdm.Last_name AS AdminName,
                   ISNULL(uAdm.Email, '') AS AdminEmail,
                   ISNULL(a.Admin_Role, 'Administrator') AS AdminRole,
                   ISNULL(uAdm.Status, 'Active') AS AdminStatus
            FROM SupportTicket st
            FULL OUTER JOIN Admin a ON st.AID = a.UID
            LEFT JOIN Users uDrv ON st.DID = uDrv.User_ID
            LEFT JOIN Users uAdm ON a.UID = uAdm.User_ID
            LEFT JOIN ChargingStation cs ON st.SID = cs.Station_ID
            LEFT JOIN ChargingPort cp ON st.PID = cp.Port_ID
            LEFT JOIN ChargingStation csPort ON cp.SID = csPort.Station_ID
            LEFT JOIN PaymentTransaction pt ON st.TransID = pt.Transaction_ID
            ORDER BY CASE WHEN st.Status = 'Open' THEN 0 WHEN st.Status = 'In Progress' THEN 1 WHEN st.Status = 'Resolved' THEN 2 ELSE 3 END,
                     st.Created_Date DESC";

        var allTickets = new List<TicketRow>();
        var adminMap = new Dictionary<int, AdminSummaryRow>();

        using (var cmd = new SqlCommand(fullSql, conn))
        using (var r = cmd.ExecuteReader())
        {
            while (r.Read())
            {
                int? ticketId = r.IsDBNull(0) ? null : r.GetInt32(0);
                int? adminId = r.IsDBNull(12) ? null : r.GetInt32(12);

                if (adminId.HasValue)
                {
                    if (!adminMap.TryGetValue(adminId.Value, out var adm))
                    {
                        adm = new AdminSummaryRow
                        {
                            AdminId = adminId.Value,
                            FullName = r.IsDBNull(13) ? "Admin" : r.GetString(13),
                            Email = r.IsDBNull(14) ? "" : r.GetString(14),
                            AdminRole = r.IsDBNull(15) ? "Administrator" : r.GetString(15),
                            Status = r.IsDBNull(16) ? "Active" : r.GetString(16)
                        };
                        adminMap[adminId.Value] = adm;
                    }
                    if (ticketId.HasValue)
                    {
                        string stStatus = r.GetString(3);
                        adm.AssignedTickets++;
                        if (stStatus == "Resolved") adm.ResolvedTickets++;
                    }
                }

                if (ticketId.HasValue)
                {
                    string? related = null;
                    if (!r.IsDBNull(7)) related = $"Station: {r.GetString(7)}";
                    else if (!r.IsDBNull(8) && !r.IsDBNull(9)) related = $"Port: {r.GetString(8)} · #{r.GetInt32(9)}";
                    else if (!r.IsDBNull(10)) related = $"Payment: {r.GetDecimal(10):0.00} EGP ({(r.IsDBNull(11) ? "" : r.GetString(11))})";

                    allTickets.Add(new TicketRow
                    {
                        TicketId = ticketId.Value,
                        Subject = r.GetString(1),
                        Description = r.IsDBNull(2) ? "" : r.GetString(2),
                        Status = r.GetString(3),
                        CreatedDate = r.IsDBNull(4) ? null : r.GetDateTime(4),
                        SolveDate = r.IsDBNull(5) ? null : r.GetDateTime(5),
                        DriverName = r.IsDBNull(6) ? "Driver" : r.GetString(6),
                        RelatedEntity = related,
                        AdminId = adminId,
                        AdminName = r.IsDBNull(13) ? null : r.GetString(13),
                        AdminRole = r.IsDBNull(15) ? null : r.GetString(15)
                    });
                }
            }
        }

        OpenTicketsCount = allTickets.Count(t => t.Status == "Open");
        InProgressTicketsCount = allTickets.Count(t => t.Status == "In Progress");
        ResolvedTicketsCount = allTickets.Count(t => t.Status == "Resolved");

        Tickets = TicketFilter == "All"
            ? allTickets
            : allTickets.Where(t => t.Status.Equals(TicketFilter, StringComparison.OrdinalIgnoreCase)).ToList();

        Admins = adminMap.Values.OrderBy(a => a.AdminId).ToList();
    }

    public IActionResult OnGet()
    {
        var guard = RequireRole("Admin");
        if (guard != null) return guard;
        Load();
        return Page();
    }

    public IActionResult OnPostAssignTicket(int ticketId)
    {
        var guard = RequireRole("Admin");
        if (guard != null) return guard;

        using var conn = _db.CreateConnection();
        conn.Open();
        using var cmd = new SqlCommand(@"
            UPDATE SupportTicket
            SET Status = 'In Progress', AID = @Aid
            WHERE Ticket_ID = @Tid AND Status <> 'Resolved'", conn);
        cmd.Parameters.AddWithValue("@Aid", CurrentUserId!.Value);
        cmd.Parameters.AddWithValue("@Tid", ticketId);

        if (cmd.ExecuteNonQuery() == 1) ToastMessage = $"Ticket #{ticketId} assigned to you (In Progress).";
        else ErrorMessage = "Ticket could not be assigned.";

        return RedirectToPage(new { TicketFilter });
    }

    public IActionResult OnPostResolveTicket(int ticketId)
    {
        var guard = RequireRole("Admin");
        if (guard != null) return guard;

        using var conn = _db.CreateConnection();
        conn.Open();
        using var cmd = new SqlCommand(@"
            UPDATE SupportTicket
            SET Status = 'Resolved', AID = @Aid, Solve_Date = GETDATE()
            WHERE Ticket_ID = @Tid AND Status <> 'Resolved'", conn);
        cmd.Parameters.AddWithValue("@Aid", CurrentUserId!.Value);
        cmd.Parameters.AddWithValue("@Tid", ticketId);

        if (cmd.ExecuteNonQuery() == 1) ToastMessage = $"Support ticket #{ticketId} resolved.";
        else ErrorMessage = "Ticket was already resolved or not found.";

        return RedirectToPage(new { TicketFilter });
    }

    public IActionResult OnPostCreateAdmin(string? firstName, string? secondName, string? lastName, string? email, string? phoneNumber, string? adminRole, string? password)
    {
        var guard = RequireRole("Admin");
        if (guard != null) return guard;

        string fn = (firstName ?? "").Trim();
        string sn = (secondName ?? "").Trim();
        string ln = (lastName ?? "").Trim();
        string em = (email ?? "").Trim().ToLowerInvariant();
        string ph = (phoneNumber ?? "").Trim();
        string roleTitle = string.IsNullOrWhiteSpace(adminRole) ? "Operations Admin" : adminRole.Trim();
        string pw = password ?? "";

        if (fn.Length == 0 || ln.Length == 0) { ErrorMessage = "First and last names are required."; return RedirectToPage(new { TicketFilter }); }
        if (!new EmailAddressAttribute().IsValid(em)) { ErrorMessage = "Please enter a valid email address."; return RedirectToPage(new { TicketFilter }); }
        if (ph.Length != 11 || !ph.All(char.IsDigit)) { ErrorMessage = "Phone number must be exactly 11 digits."; return RedirectToPage(new { TicketFilter }); }
        if (pw.Length < 8) { ErrorMessage = "Password must be at least 8 characters."; return RedirectToPage(new { TicketFilter }); }

        using var conn = _db.CreateConnection();
        conn.Open();

        using (var dup = new SqlCommand("SELECT COUNT(*) FROM Users WHERE LOWER(Email) = LOWER(@Email)", conn))
        {
            dup.Parameters.AddWithValue("@Email", em);
            if (Convert.ToInt32(dup.ExecuteScalar()) > 0)
            {
                ErrorMessage = "An account with that email already exists.";
                return RedirectToPage(new { TicketFilter });
            }
        }

        using var tx = conn.BeginTransaction();
        try
        {
            int newUid = _db.GetNextId(conn, "Users", "User_ID", tx);
            using (var c1 = new SqlCommand(@"
                INSERT INTO Users (User_ID, F_name, Sec_Name, Last_name, Email, Password, Phone_Number, Status, Created_At)
                VALUES (@Id, @Fn, @Sn, @Ln, @Em, @Pw, @Ph, 'Active', GETDATE())", conn, tx))
            {
                c1.Parameters.AddWithValue("@Id", newUid);
                c1.Parameters.AddWithValue("@Fn", fn);
                c1.Parameters.AddWithValue("@Sn", string.IsNullOrEmpty(sn) ? (object)DBNull.Value : sn);
                c1.Parameters.AddWithValue("@Ln", ln);
                c1.Parameters.AddWithValue("@Em", em);
                c1.Parameters.AddWithValue("@Pw", DbHelper.HashPassword(pw));
                c1.Parameters.AddWithValue("@Ph", ph);
                c1.ExecuteNonQuery();
            }

            using (var c2 = new SqlCommand("INSERT INTO Admin (UID, Admin_Role) VALUES (@Id, @Role)", conn, tx))
            {
                c2.Parameters.AddWithValue("@Id", newUid);
                c2.Parameters.AddWithValue("@Role", roleTitle);
                c2.ExecuteNonQuery();
            }

            tx.Commit();
            ToastMessage = $"Admin account created for {fn} {ln} ({roleTitle}).";
        }
        catch (Exception ex)
        {
            try { tx.Rollback(); } catch { }
            ErrorMessage = "Could not create Admin account: " + ex.Message;
        }
        return RedirectToPage(new { TicketFilter });
    }
}
