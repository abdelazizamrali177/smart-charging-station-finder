using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using SmartChargingApp.Services;
using static SmartChargingApp.Pages.Driver.DriverHelpers;

namespace SmartChargingApp.Pages.Driver;

// Screen 7 — Sessions, Payments & Reviews (Person 2)
public class SessionsReviewsModel : BasePageModel
{
    public SessionsReviewsModel(DbHelper db) : base(db) { }

    public class SessionRow
    {
        public int SessionId { get; set; }
        public string Station { get; set; } = "";
        public int PortNumber { get; set; }
        public DateTime Start { get; set; }
        public DateTime? End { get; set; }
        public decimal? Energy { get; set; }
        public decimal? Cost { get; set; }
        public int? TransactionId { get; set; }
        public string? Method { get; set; }
        public string? PayStatus { get; set; }
        public int? ReviewId { get; set; }
        public int? Rating { get; set; }
        public string? Comment { get; set; }
    }

    public List<SessionRow> Sessions { get; set; } = new();
    public static readonly string[] PaymentMethods = { "Credit Card", "Debit Card", "Mobile Wallet", "Cash" };

    public IActionResult OnGet()
    {
        var guard = RequireRole("Driver");
        if (guard != null) return guard;

        using var conn = _db.CreateConnection();
        conn.Open();
        const string sql = @"
            SELECT s.Session_ID, cs.Name, cp.Port_Number, s.Start_Time, s.End_Time, s.Energy_Consumed, s.Total_Cost,
                   p.Transaction_ID, p.Method, p.Status, rv.Review_ID, rv.Rating, rv.Comment
            FROM ChargingSession s
            INNER JOIN Reservation res ON s.RID = res.Res_ID
            INNER JOIN ChargingPort cp ON s.PID = cp.Port_ID
            INNER JOIN ChargingStation cs ON cp.SID = cs.Station_ID
            LEFT JOIN PaymentTransaction p ON s.Session_ID = p.SessID
            LEFT JOIN Review rv ON s.Session_ID = rv.SessID
            WHERE res.DID = @U
            ORDER BY s.Start_Time DESC";
        using var cmd = Cmd(conn, null, sql, ("@U", CurrentUserId!.Value));
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            Sessions.Add(new SessionRow
            {
                SessionId = r.GetInt32(0),
                Station = r.GetString(1),
                PortNumber = r.GetInt32(2),
                Start = r.GetDateTime(3),
                End = r.IsDBNull(4) ? null : r.GetDateTime(4),
                Energy = r.IsDBNull(5) ? null : r.GetDecimal(5),
                Cost = r.IsDBNull(6) ? null : r.GetDecimal(6),
                TransactionId = r.IsDBNull(7) ? null : r.GetInt32(7),
                Method = r.IsDBNull(8) ? null : r.GetString(8),
                PayStatus = r.IsDBNull(9) ? null : r.GetString(9),
                ReviewId = r.IsDBNull(10) ? null : r.GetInt32(10),
                Rating = r.IsDBNull(11) ? null : r.GetInt32(11),
                Comment = r.IsDBNull(12) ? null : r.GetString(12)
            });
        }
        return Page();
    }

    public IActionResult OnPostPay(int transactionId, string? method)
    {
        var guard = RequireRole("Driver");
        if (guard != null) return guard;

        string pay = PaymentMethods.Contains(method) ? method! : "Credit Card";
        using var conn = _db.CreateConnection();
        conn.Open();
        using var cmd = Cmd(conn, null, @"UPDATE PaymentTransaction SET Status = 'Paid', Method = @M
                                          WHERE Transaction_ID = @T AND DID = @U AND Status IN ('Pending', 'Failed')",
            ("@M", pay), ("@T", transactionId), ("@U", CurrentUserId!.Value));
        if (cmd.ExecuteNonQuery() == 1) ToastMessage = "Payment completed.";
        else ErrorMessage = "That payment could not be completed (not found or already paid).";
        return RedirectToPage();
    }

    public IActionResult OnPostSubmitReview(int sessionId, int rating, string? comment)
    {
        var guard = RequireRole("Driver");
        if (guard != null) return guard;

        if (rating < 1 || rating > 5) { ErrorMessage = "Rating must be between 1 and 5."; return RedirectToPage(); }
        string? text = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();
        if (text != null && text.Length > 500) { ErrorMessage = "Comment is limited to 500 characters."; return RedirectToPage(); }

        using var conn = _db.CreateConnection();
        conn.Open();
        using var tx = conn.BeginTransaction(System.Data.IsolationLevel.Serializable);
        try
        {
            using (var c = Cmd(conn, tx, @"SELECT COUNT(*) FROM ChargingSession s INNER JOIN Reservation r ON s.RID = r.Res_ID
                                           WHERE s.Session_ID = @S AND r.DID = @U AND s.End_Time IS NOT NULL",
                       ("@S", sessionId), ("@U", CurrentUserId!.Value)))
                if (Convert.ToInt32(c.ExecuteScalar()) == 0) { tx.Rollback(); ErrorMessage = "Only your finished sessions can be reviewed."; return RedirectToPage(); }

            using (var d = Cmd(conn, tx, "SELECT COUNT(*) FROM Review WHERE SessID = @S", ("@S", sessionId)))
                if (Convert.ToInt32(d.ExecuteScalar()) > 0) { tx.Rollback(); ErrorMessage = "This session already has a review."; return RedirectToPage(); }

            int id = _db.GetNextId(conn, "Review", "Review_ID", tx);
            using (var ins = Cmd(conn, tx, "INSERT INTO Review (Review_ID, Rating, Comment, Review_Date, SessID) VALUES (@Id, @R, @C, @D, @S)",
                       ("@Id", id), ("@R", rating), ("@C", text), ("@D", DateTime.Now), ("@S", sessionId)))
                ins.ExecuteNonQuery();

            tx.Commit();
            ToastMessage = "Thanks, your review was submitted.";
        }
        catch (Exception ex)
        {
            try { tx.Rollback(); } catch { }
            ErrorMessage = "Could not submit the review: " + ex.Message;
        }
        return RedirectToPage();
    }
}
