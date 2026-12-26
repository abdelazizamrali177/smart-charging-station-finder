using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using SmartChargingApp.Services;
using static SmartChargingApp.Pages.Driver.DriverHelpers;

namespace SmartChargingApp.Pages.Driver;

// Screen 6 — Reservations & Live Charge (Person 2)
public class ReservationsModel : BasePageModel
{
    public ReservationsModel(DbHelper db) : base(db) { }

    public class Option { public int Id { get; set; } public string Name { get; set; } = ""; }

    public class ReservationRow
    {
        public int ResId { get; set; }
        public string Station { get; set; } = "";
        public int PortNumber { get; set; }
        public int PortTypeId { get; set; }
        public string TypeName { get; set; } = "";
        public DateTime Start { get; set; }
        public DateTime? End { get; set; }
        public string Status { get; set; } = "";
        public int? SessionId { get; set; }
        public DateTime? SessionStart { get; set; }
        public DateTime? SessionEnd { get; set; }
        public decimal? Price { get; set; }
        public bool IsActive => SessionId.HasValue && !SessionEnd.HasValue;
        public List<Option> CompatibleVehicles { get; set; } = new();
    }

    public List<Option> Vehicles { get; set; } = new();
    public List<Option> BookablePorts { get; set; } = new();
    public List<ReservationRow> Reservations { get; set; } = new();

    public static readonly string[] PaymentMethods = { "Credit Card", "Debit Card", "Mobile Wallet", "Cash" };

    private void Load()
    {
        using var conn = _db.CreateConnection();
        conn.Open();
        int uid = CurrentUserId!.Value;

        var vehicleTypes = new List<(int Vid, int Ptid)>();
        using (var c1 = Cmd(conn, null, "SELECT Vehicle_ID, Plate_Number + ' - ' + ISNULL(Model, '') FROM Vehicle WHERE DID = @U ORDER BY Vehicle_ID", ("@U", uid)))
        using (var r = c1.ExecuteReader())
            while (r.Read()) Vehicles.Add(new Option { Id = r.GetInt32(0), Name = r.GetString(1) });

        using (var c2 = Cmd(conn, null, @"SELECT vpc.VID, vpc.PTID FROM Vehicle_Port_Compatibility vpc
                                          INNER JOIN Vehicle v ON v.Vehicle_ID = vpc.VID WHERE v.DID = @U", ("@U", uid)))
        using (var r = c2.ExecuteReader())
            while (r.Read()) vehicleTypes.Add((r.GetInt32(0), r.GetInt32(1)));

        using (var c3 = Cmd(conn, null, @"
            SELECT cp.Port_ID, cs.Name + ' - Port ' + CAST(cp.Port_Number AS VARCHAR(10)) + ' (' + pt.Type_Name + ', ' + cp.Status + ')'
            FROM ChargingPort cp
            INNER JOIN ChargingStation cs ON cp.SID = cs.Station_ID
            INNER JOIN PortType pt ON cp.PTID = pt.PortType_ID
            WHERE cs.Status = 'Approved' AND cp.Status <> 'Maintenance'
            ORDER BY cs.Name, cp.Port_Number"))
        using (var r = c3.ExecuteReader())
            while (r.Read()) BookablePorts.Add(new Option { Id = r.GetInt32(0), Name = r.GetString(1) });

        const string sql = @"
            SELECT r.Res_ID, cs.Name, cp.Port_Number, pt.PortType_ID, pt.Type_Name, r.Start_Time, r.End_Time, r.Status,
                   s.Session_ID, s.Start_Time, s.End_Time,
                   (SELECT TOP 1 t.Price_Per_kWh FROM Tariff t WHERE t.SID = cs.Station_ID AND t.Effective_To IS NULL ORDER BY t.Effective_From DESC)
            FROM Reservation r
            INNER JOIN ChargingPort cp ON r.PID = cp.Port_ID
            INNER JOIN ChargingStation cs ON cp.SID = cs.Station_ID
            INNER JOIN PortType pt ON cp.PTID = pt.PortType_ID
            LEFT JOIN ChargingSession s ON s.RID = r.Res_ID
            WHERE r.DID = @U
            ORDER BY r.Start_Time DESC";
        using (var c4 = Cmd(conn, null, sql, ("@U", uid)))
        using (var r = c4.ExecuteReader())
        {
            while (r.Read())
            {
                var row = new ReservationRow
                {
                    ResId = r.GetInt32(0),
                    Station = r.GetString(1),
                    PortNumber = r.GetInt32(2),
                    PortTypeId = r.GetInt32(3),
                    TypeName = r.GetString(4),
                    Start = r.GetDateTime(5),
                    End = r.IsDBNull(6) ? null : r.GetDateTime(6),
                    Status = r.GetString(7),
                    SessionId = r.IsDBNull(8) ? null : r.GetInt32(8),
                    SessionStart = r.IsDBNull(9) ? null : r.GetDateTime(9),
                    SessionEnd = r.IsDBNull(10) ? null : r.GetDateTime(10),
                    Price = r.IsDBNull(11) ? null : r.GetDecimal(11)
                };
                Reservations.Add(row);
            }
        }
        foreach (var row in Reservations)
            row.CompatibleVehicles = Vehicles.Where(v => vehicleTypes.Any(x => x.Vid == v.Id && x.Ptid == row.PortTypeId)).ToList();
    }

    public IActionResult OnGet()
    {
        var guard = RequireRole("Driver");
        if (guard != null) return guard;
        Load();
        return Page();
    }

    // ---- Book ----
    public IActionResult OnPostBook(int vehicleId, int portId, DateTime startTime, int durationMinutes)
    {
        var guard = RequireRole("Driver");
        if (guard != null) return guard;

        if (durationMinutes < 15 || durationMinutes > 480) { ErrorMessage = "Duration must be between 15 and 480 minutes."; return RedirectToPage(); }
        if (startTime < DateTime.Now.AddMinutes(-5)) { ErrorMessage = "Start time cannot be in the past."; return RedirectToPage(); }
        DateTime endTime = startTime.AddMinutes(durationMinutes);

        using var conn = _db.CreateConnection();
        conn.Open();
        using var tx = conn.BeginTransaction(System.Data.IsolationLevel.Serializable);
        try
        {
            using (var own = Cmd(conn, tx, "SELECT COUNT(*) FROM Vehicle WHERE Vehicle_ID = @V AND DID = @U", ("@V", vehicleId), ("@U", CurrentUserId!.Value)))
                if (Convert.ToInt32(own.ExecuteScalar()) == 0) { tx.Rollback(); ErrorMessage = "Choose one of your own vehicles."; return RedirectToPage(); }

            int? ptid = null;
            using (var p = Cmd(conn, tx, @"SELECT cp.PTID FROM ChargingPort cp INNER JOIN ChargingStation cs ON cp.SID = cs.Station_ID
                                           WHERE cp.Port_ID = @P AND cs.Status = 'Approved' AND cp.Status <> 'Maintenance'", ("@P", portId)))
            {
                var o = p.ExecuteScalar();
                if (o != null && o != DBNull.Value) ptid = Convert.ToInt32(o);
            }
            if (ptid == null) { tx.Rollback(); ErrorMessage = "That port is not available for booking."; return RedirectToPage(); }

            using (var comp = Cmd(conn, tx, "SELECT COUNT(*) FROM Vehicle_Port_Compatibility WHERE VID = @V AND PTID = @T", ("@V", vehicleId), ("@T", ptid.Value)))
                if (Convert.ToInt32(comp.ExecuteScalar()) == 0) { tx.Rollback(); ErrorMessage = "Your vehicle is not compatible with that port's connector."; return RedirectToPage(); }

            using (var ov = Cmd(conn, tx, @"SELECT COUNT(*) FROM Reservation
                                            WHERE PID = @P AND Status <> 'Cancelled'
                                              AND Start_Time < @E AND ISNULL(End_Time, DATEADD(HOUR, 1, Start_Time)) > @S",
                       ("@P", portId), ("@S", startTime), ("@E", endTime)))
                if (Convert.ToInt32(ov.ExecuteScalar()) > 0) { tx.Rollback(); ErrorMessage = "That port is already booked during this time window."; return RedirectToPage(); }

            int resId = _db.GetNextId(conn, "Reservation", "Res_ID", tx);
            using (var ins = Cmd(conn, tx, @"INSERT INTO Reservation (Res_ID, Booking_Time, Start_Time, End_Time, Status, DID, PID)
                                             VALUES (@Id, @B, @S, @E, 'Confirmed', @U, @P)",
                       ("@Id", resId), ("@B", DateTime.Now), ("@S", startTime), ("@E", endTime), ("@U", CurrentUserId.Value), ("@P", portId)))
                ins.ExecuteNonQuery();

            tx.Commit();
            ToastMessage = $"Reservation #{resId} confirmed.";
        }
        catch (Exception ex)
        {
            try { tx.Rollback(); } catch { }
            ErrorMessage = "Could not book the reservation: " + ex.Message;
        }
        return RedirectToPage();
    }

    // ---- Start session ----
    public IActionResult OnPostStartSession(int resId, int vehicleId)
    {
        var guard = RequireRole("Driver");
        if (guard != null) return guard;

        using var conn = _db.CreateConnection();
        conn.Open();
        using var tx = conn.BeginTransaction();
        try
        {
            int portId, ptid, stationId;
            using (var c = Cmd(conn, tx, @"SELECT r.PID, cp.PTID, cp.SID, cp.Status, r.Status, cs.Status
                                           FROM Reservation r
                                           INNER JOIN ChargingPort cp WITH (UPDLOCK) ON r.PID = cp.Port_ID
                                           INNER JOIN ChargingStation cs ON cp.SID = cs.Station_ID
                                           WHERE r.Res_ID = @R AND r.DID = @U", ("@R", resId), ("@U", CurrentUserId!.Value)))
            using (var rd = c.ExecuteReader())
            {
                if (!rd.Read()) { rd.Close(); tx.Rollback(); ErrorMessage = "Reservation not found."; return RedirectToPage(); }
                portId = rd.GetInt32(0); ptid = rd.GetInt32(1); stationId = rd.GetInt32(2);
                string portStatus = rd.GetString(3), resStatus = rd.GetString(4), stStatus = rd.GetString(5);
                rd.Close();
                if (resStatus != "Confirmed") { tx.Rollback(); ErrorMessage = "Only confirmed reservations can be started."; return RedirectToPage(); }
                if (stStatus != "Approved") { tx.Rollback(); ErrorMessage = "This station is not currently approved."; return RedirectToPage(); }
                if (portStatus != "Available") { tx.Rollback(); ErrorMessage = $"The port is currently {portStatus} and cannot start a session."; return RedirectToPage(); }
            }

            using (var dupS = Cmd(conn, tx, "SELECT COUNT(*) FROM ChargingSession WHERE RID = @R", ("@R", resId)))
                if (Convert.ToInt32(dupS.ExecuteScalar()) > 0) { tx.Rollback(); ErrorMessage = "A session already exists for this reservation."; return RedirectToPage(); }

            using (var own = Cmd(conn, tx, @"SELECT COUNT(*) FROM Vehicle v
                                             INNER JOIN Vehicle_Port_Compatibility vpc ON v.Vehicle_ID = vpc.VID
                                             WHERE v.Vehicle_ID = @V AND v.DID = @U AND vpc.PTID = @T",
                       ("@V", vehicleId), ("@U", CurrentUserId.Value), ("@T", ptid)))
                if (Convert.ToInt32(own.ExecuteScalar()) == 0) { tx.Rollback(); ErrorMessage = "Choose one of your vehicles that is compatible with this port."; return RedirectToPage(); }

            int tariffId;
            using (var t = Cmd(conn, tx, "SELECT TOP 1 Tariff_ID FROM Tariff WHERE SID = @S AND Effective_To IS NULL ORDER BY Effective_From DESC", ("@S", stationId)))
            {
                var o = t.ExecuteScalar();
                if (o == null || o == DBNull.Value) { tx.Rollback(); ErrorMessage = "This station has no active tariff."; return RedirectToPage(); }
                tariffId = Convert.ToInt32(o);
            }

            int sessionId = _db.GetNextId(conn, "ChargingSession", "Session_ID", tx);
            using (var ins = Cmd(conn, tx, @"INSERT INTO ChargingSession (Session_ID, Start_Time, End_Time, Energy_Consumed, Total_Cost, RID, PID, VID, TID)
                                             VALUES (@Id, @S, NULL, NULL, NULL, @R, @P, @V, @T)",
                       ("@Id", sessionId), ("@S", DateTime.Now), ("@R", resId), ("@P", portId), ("@V", vehicleId), ("@T", tariffId)))
                ins.ExecuteNonQuery();

            using (var up = Cmd(conn, tx, "UPDATE ChargingPort SET Status = 'Occupied' WHERE Port_ID = @P AND Status = 'Available'", ("@P", portId)))
                if (up.ExecuteNonQuery() != 1) { tx.Rollback(); ErrorMessage = "The port was taken by someone else."; return RedirectToPage(); }

            tx.Commit();
            ToastMessage = $"Charging session #{sessionId} started.";
        }
        catch (Exception ex)
        {
            try { tx.Rollback(); } catch { }
            ErrorMessage = "Could not start the session: " + ex.Message;
        }
        return RedirectToPage();
    }

    // ---- Complete session ----
    public IActionResult OnPostCompleteSession(int sessionId, decimal energyKwh, string? method)
    {
        var guard = RequireRole("Driver");
        if (guard != null) return guard;

        if (energyKwh <= 0 || energyKwh > 500) { ErrorMessage = "Energy must be between 0.01 and 500 kWh."; return RedirectToPage(); }
        string pay = PaymentMethods.Contains(method) ? method! : "Credit Card";

        using var conn = _db.CreateConnection();
        conn.Open();
        using var tx = conn.BeginTransaction();
        try
        {
            int resId, portId; decimal price;
            using (var c = Cmd(conn, tx, @"SELECT s.RID, s.PID, t.Price_Per_kWh
                                           FROM ChargingSession s
                                           INNER JOIN Reservation r ON s.RID = r.Res_ID
                                           INNER JOIN Tariff t ON s.TID = t.Tariff_ID
                                           WHERE s.Session_ID = @S AND r.DID = @U AND s.End_Time IS NULL",
                       ("@S", sessionId), ("@U", CurrentUserId!.Value)))
            using (var rd = c.ExecuteReader())
            {
                if (!rd.Read()) { rd.Close(); tx.Rollback(); ErrorMessage = "Active session not found."; return RedirectToPage(); }
                resId = rd.GetInt32(0); portId = rd.GetInt32(1); price = rd.GetDecimal(2);
            }

            decimal total = Math.Round(energyKwh * price, 2);
            DateTime now = DateTime.Now;

            using (var u1 = Cmd(conn, tx, "UPDATE ChargingSession SET End_Time = @E, Energy_Consumed = @K, Total_Cost = @C WHERE Session_ID = @S AND End_Time IS NULL",
                       ("@E", now), ("@K", energyKwh), ("@C", total), ("@S", sessionId)))
                if (u1.ExecuteNonQuery() != 1) { tx.Rollback(); ErrorMessage = "Session was already closed."; return RedirectToPage(); }

            using (var u2 = Cmd(conn, tx, "UPDATE Reservation SET Status = 'Completed' WHERE Res_ID = @R", ("@R", resId))) u2.ExecuteNonQuery();
            using (var u3 = Cmd(conn, tx, "UPDATE ChargingPort SET Status = 'Available' WHERE Port_ID = @P AND Status = 'Occupied'", ("@P", portId))) u3.ExecuteNonQuery();

            int payId = _db.GetNextId(conn, "PaymentTransaction", "Transaction_ID", tx);
            using (var ins = Cmd(conn, tx, @"INSERT INTO PaymentTransaction (Transaction_ID, Amount, Method, Status, Created_At, SessID, DID)
                                             VALUES (@Id, @A, @M, 'Paid', @N, @S, @U)",
                       ("@Id", payId), ("@A", total), ("@M", pay), ("@N", now), ("@S", sessionId), ("@U", CurrentUserId.Value)))
                ins.ExecuteNonQuery();

            tx.Commit();
            ToastMessage = $"Session completed. {energyKwh:0.##} kWh, {total:0.00} EGP paid by {pay}.";
        }
        catch (Exception ex)
        {
            try { tx.Rollback(); } catch { }
            ErrorMessage = "Could not complete the session: " + ex.Message;
        }
        return RedirectToPage();
    }

    // ---- Cancel ----
    public IActionResult OnPostCancel(int resId)
    {
        var guard = RequireRole("Driver");
        if (guard != null) return guard;

        using var conn = _db.CreateConnection();
        conn.Open();
        using var cmd = Cmd(conn, null, @"UPDATE Reservation SET Status = 'Cancelled'
                                          WHERE Res_ID = @R AND DID = @U AND Status = 'Confirmed'
                                            AND NOT EXISTS (SELECT 1 FROM ChargingSession s WHERE s.RID = Reservation.Res_ID)",
            ("@R", resId), ("@U", CurrentUserId!.Value));
        if (cmd.ExecuteNonQuery() == 1) ToastMessage = "Reservation cancelled.";
        else ErrorMessage = "Only confirmed reservations without a session can be cancelled.";
        return RedirectToPage();
    }
}
