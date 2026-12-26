using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using SmartChargingApp.Services;
using static SmartChargingApp.Pages.Driver.DriverHelpers;

namespace SmartChargingApp.Pages.Driver;

// Screen 8 — Driver Support Tickets
public class SupportTicketsModel : BasePageModel
{
    public SupportTicketsModel(DbHelper db) : base(db) { }

    public class Option
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
    }

    public class TicketRow
    {
        public int TicketId { get; set; }
        public string Subject { get; set; } = "";
        public string Description { get; set; } = "";
        public string Status { get; set; } = "";
        public DateTime? CreatedDate { get; set; }
        public DateTime? SolveDate { get; set; }
        public string? RelatedEntity { get; set; }
        public string? HandledByAdmin { get; set; }
    }

    public List<TicketRow> Tickets { get; set; } = new();
    public List<Option> Stations { get; set; } = new();
    public List<Option> Ports { get; set; } = new();
    public List<Option> Transactions { get; set; } = new();

    [BindProperty, Required(ErrorMessage = "Subject is required."), StringLength(150)]
    public string Subject { get; set; } = "";

    [BindProperty, Required(ErrorMessage = "Please describe your issue."), StringLength(500)]
    public string Description { get; set; } = "";

    [BindProperty] public string ReferenceType { get; set; } = "None";
    [BindProperty] public int? StationId { get; set; }
    [BindProperty] public int? PortId { get; set; }
    [BindProperty] public int? TransactionId { get; set; }

    private void Load()
    {
        using var conn = _db.CreateConnection();
        conn.Open();
        int uid = CurrentUserId!.Value;

        const string ticketSql = @"
            SELECT st.Ticket_ID, st.Subject, st.Description, st.Status, st.Created_Date, st.Solve_Date,
                   cs.Name AS StationName,
                   csPort.Name AS PortStationName, cp.Port_Number,
                   pt.Amount, pt.Status AS PayStatus,
                   CASE WHEN uAdmin.User_ID IS NOT NULL THEN uAdmin.F_name + ' ' + uAdmin.Last_name ELSE NULL END AS AdminName
            FROM SupportTicket st
            LEFT JOIN ChargingStation cs ON st.SID = cs.Station_ID
            LEFT JOIN ChargingPort cp ON st.PID = cp.Port_ID
            LEFT JOIN ChargingStation csPort ON cp.SID = csPort.Station_ID
            LEFT JOIN PaymentTransaction pt ON st.TransID = pt.Transaction_ID
            LEFT JOIN Users uAdmin ON st.AID = uAdmin.User_ID
            WHERE st.DID = @Uid
            ORDER BY st.Created_Date DESC, st.Ticket_ID DESC";

        using (var cmd = Cmd(conn, null, ticketSql, ("@Uid", uid)))
        using (var r = cmd.ExecuteReader())
        {
            while (r.Read())
            {
                string? related = null;
                if (!r.IsDBNull(6))
                    related = $"Station: {r.GetString(6)}";
                else if (!r.IsDBNull(7) && !r.IsDBNull(8))
                    related = $"Port: {r.GetString(7)} · Port #{r.GetInt32(8)}";
                else if (!r.IsDBNull(9))
                    related = $"Payment: {r.GetDecimal(9):0.00} EGP ({(r.IsDBNull(10) ? "" : r.GetString(10))})";

                Tickets.Add(new TicketRow
                {
                    TicketId = r.GetInt32(0),
                    Subject = r.GetString(1),
                    Description = r.IsDBNull(2) ? "" : r.GetString(2),
                    Status = r.GetString(3),
                    CreatedDate = r.IsDBNull(4) ? null : r.GetDateTime(4),
                    SolveDate = r.IsDBNull(5) ? null : r.GetDateTime(5),
                    RelatedEntity = related,
                    HandledByAdmin = r.IsDBNull(11) ? null : r.GetString(11)
                });
            }
        }

        using (var c1 = Cmd(conn, null, "SELECT Station_ID, Name + ' (' + Location + ')' FROM ChargingStation WHERE Status = 'Approved' ORDER BY Name"))
        using (var r = c1.ExecuteReader())
            while (r.Read()) Stations.Add(new Option { Id = r.GetInt32(0), Name = r.GetString(1) });

        const string portSql = @"
            SELECT cp.Port_ID, cs.Name + ' — Port #' + CAST(cp.Port_Number AS VARCHAR(10)) + ' (' + pt.Type_Name + ')'
            FROM ChargingPort cp
            INNER JOIN ChargingStation cs ON cp.SID = cs.Station_ID
            INNER JOIN PortType pt ON cp.PTID = pt.PortType_ID
            WHERE cs.Status = 'Approved'
            ORDER BY cs.Name, cp.Port_Number";
        using (var c2 = Cmd(conn, null, portSql))
        using (var r = c2.ExecuteReader())
            while (r.Read()) Ports.Add(new Option { Id = r.GetInt32(0), Name = r.GetString(1) });

        const string txSql = @"
            SELECT pt.Transaction_ID,
                   cs.Name + ' — ' + CAST(pt.Amount AS VARCHAR(20)) + ' EGP (' + pt.Status + ', ' + CONVERT(VARCHAR(10), ISNULL(pt.Created_At, GETDATE()), 120) + ')'
            FROM PaymentTransaction pt
            INNER JOIN ChargingSession s ON pt.SessID = s.Session_ID
            INNER JOIN ChargingPort cp ON s.PID = cp.Port_ID
            INNER JOIN ChargingStation cs ON cp.SID = cs.Station_ID
            WHERE pt.DID = @Uid
            ORDER BY pt.Created_At DESC";
        using (var c3 = Cmd(conn, null, txSql, ("@Uid", uid)))
        using (var r = c3.ExecuteReader())
            while (r.Read()) Transactions.Add(new Option { Id = r.GetInt32(0), Name = r.GetString(1) });
    }

    public IActionResult OnGet()
    {
        var guard = RequireRole("Driver");
        if (guard != null) return guard;
        Load();
        return Page();
    }

    public IActionResult OnPostSubmit()
    {
        var guard = RequireRole("Driver");
        if (guard != null) return guard;

        if (string.IsNullOrWhiteSpace(Subject) || Subject.Trim().Length > 150)
        {
            ErrorMessage = "Subject is required (maximum 150 characters).";
            return RedirectToPage();
        }
        if (string.IsNullOrWhiteSpace(Description) || Description.Trim().Length > 500)
        {
            ErrorMessage = "Description is required (maximum 500 characters).";
            return RedirectToPage();
        }

        int? sid = ReferenceType == "Station" ? StationId : null;
        int? pid = ReferenceType == "Port" ? PortId : null;
        int? transId = ReferenceType == "Payment" ? TransactionId : null;

        using var conn = _db.CreateConnection();
        conn.Open();
        int uid = CurrentUserId!.Value;

        if (sid.HasValue)
        {
            using var chk = Cmd(conn, null, "SELECT COUNT(*) FROM ChargingStation WHERE Station_ID = @Id", ("@Id", sid.Value));
            if (Convert.ToInt32(chk.ExecuteScalar()) == 0) { ErrorMessage = "Selected station was not found."; return RedirectToPage(); }
        }
        if (pid.HasValue)
        {
            using var chk = Cmd(conn, null, "SELECT COUNT(*) FROM ChargingPort WHERE Port_ID = @Id", ("@Id", pid.Value));
            if (Convert.ToInt32(chk.ExecuteScalar()) == 0) { ErrorMessage = "Selected charging port was not found."; return RedirectToPage(); }
        }
        if (transId.HasValue)
        {
            using var chk = Cmd(conn, null, "SELECT COUNT(*) FROM PaymentTransaction WHERE Transaction_ID = @Id AND DID = @Uid", ("@Id", transId.Value), ("@Uid", uid));
            if (Convert.ToInt32(chk.ExecuteScalar()) == 0) { ErrorMessage = "Selected payment transaction does not belong to your account."; return RedirectToPage(); }
        }

        int newId = _db.GetNextId(conn, "SupportTicket", "Ticket_ID");
        const string insSql = @"
            INSERT INTO SupportTicket (Ticket_ID, Subject, Description, Status, Created_Date, DID, AID, Solve_Date, SID, PID, TransID)
            VALUES (@Id, @Subj, @Desc, 'Open', GETDATE(), @Did, NULL, NULL, @Sid, @Pid, @TransId)";

        using var ins = Cmd(conn, null, insSql,
            ("@Id", newId),
            ("@Subj", Subject.Trim()),
            ("@Desc", Description.Trim()),
            ("@Did", uid),
            ("@Sid", sid),
            ("@Pid", pid),
            ("@TransId", transId));
        ins.ExecuteNonQuery();

        ToastMessage = $"Support ticket #{newId} submitted. Our support team will review it shortly.";
        return RedirectToPage();
    }
}
