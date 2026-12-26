using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using SmartChargingApp.Services;
using static SmartChargingApp.Pages.Driver.DriverHelpers;

namespace SmartChargingApp.Pages.Driver;

// Screen 5 — My Vehicles (Person 2)
public class MyVehiclesModel : BasePageModel
{
    public MyVehiclesModel(DbHelper db) : base(db) { }

    public class VehicleRow
    {
        public int Id { get; set; }
        public string Plate { get; set; } = "";
        public string Model { get; set; } = "";
        public List<string> Connectors { get; } = new();
        public int SessionCount { get; set; }
    }

    public class PortTypeOption
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
    }

    public List<VehicleRow> Vehicles { get; set; } = new();
    public List<PortTypeOption> PortTypes { get; set; } = new();

    [BindProperty] public string? Plate { get; set; }
    [BindProperty] public string? VehicleModel { get; set; }
    [BindProperty] public List<int> SelectedPortTypes { get; set; } = new();

    private void Load()
    {
        using var conn = _db.CreateConnection();
        conn.Open();

        // LEFT OUTER JOIN: vehicles with no compatible connector still appear.
        const string sql = @"
            SELECT v.Vehicle_ID, v.Plate_Number, v.Model, pt.Type_Name,
                   (SELECT COUNT(*) FROM ChargingSession s WHERE s.VID = v.Vehicle_ID) AS SessionCount
            FROM Vehicle v
            LEFT JOIN Vehicle_Port_Compatibility vpc ON v.Vehicle_ID = vpc.VID
            LEFT JOIN PortType pt ON vpc.PTID = pt.PortType_ID
            WHERE v.DID = @Uid
            ORDER BY v.Vehicle_ID, pt.Type_Name";
        using (var cmd = Cmd(conn, null, sql, ("@Uid", CurrentUserId!.Value)))
        using (var r = cmd.ExecuteReader())
        {
            VehicleRow? cur = null;
            while (r.Read())
            {
                int id = r.GetInt32(0);
                if (cur == null || cur.Id != id)
                {
                    cur = new VehicleRow { Id = id, Plate = Str(r, 1), Model = Str(r, 2), SessionCount = r.GetInt32(4) };
                    Vehicles.Add(cur);
                }
                if (!r.IsDBNull(3)) cur.Connectors.Add(r.GetString(3));
            }
        }

        using var cmd2 = Cmd(conn, null, "SELECT PortType_ID, Type_Name FROM PortType ORDER BY Type_Name");
        using var r2 = cmd2.ExecuteReader();
        while (r2.Read())
            PortTypes.Add(new PortTypeOption { Id = r2.GetInt32(0), Name = r2.GetString(1) });
    }

    public IActionResult OnGet()
    {
        var guard = RequireRole("Driver");
        if (guard != null) return guard;
        Load();
        return Page();
    }

    public IActionResult OnPostAdd()
    {
        var guard = RequireRole("Driver");
        if (guard != null) return guard;

        string plate = (Plate ?? "").Trim();
        string model = (VehicleModel ?? "").Trim();
        var types = (SelectedPortTypes ?? new List<int>()).Distinct().ToList();

        if (plate.Length == 0 || plate.Length > 20) { ErrorMessage = "Plate number is required (max 20 characters)."; return RedirectToPage(); }
        if (model.Length == 0 || model.Length > 100) { ErrorMessage = "Model is required (max 100 characters)."; return RedirectToPage(); }
        if (types.Count == 0) { ErrorMessage = "Select at least one compatible connector type."; return RedirectToPage(); }

        using var conn = _db.CreateConnection();
        conn.Open();
        using var tx = conn.BeginTransaction();
        try
        {
            using (var dup = Cmd(conn, tx, "SELECT COUNT(*) FROM Vehicle WHERE DID = @Uid AND UPPER(Plate_Number) = UPPER(@Plate)",
                       ("@Uid", CurrentUserId!.Value), ("@Plate", plate)))
            {
                if (Convert.ToInt32(dup.ExecuteScalar()) > 0)
                {
                    tx.Rollback();
                    ErrorMessage = "You already registered a vehicle with that plate number.";
                    return RedirectToPage();
                }
            }

            foreach (int ptid in types)
            {
                using var chk = Cmd(conn, tx, "SELECT COUNT(*) FROM PortType WHERE PortType_ID = @P", ("@P", ptid));
                if (Convert.ToInt32(chk.ExecuteScalar()) == 0)
                {
                    tx.Rollback();
                    ErrorMessage = "Invalid connector type selected.";
                    return RedirectToPage();
                }
            }

            int vid = _db.GetNextId(conn, "Vehicle", "Vehicle_ID", tx);
            using (var ins = Cmd(conn, tx, "INSERT INTO Vehicle (Vehicle_ID, Plate_Number, Model, DID) VALUES (@Id, @Plate, @Model, @Uid)",
                       ("@Id", vid), ("@Plate", plate), ("@Model", model), ("@Uid", CurrentUserId.Value)))
                ins.ExecuteNonQuery();

            foreach (int ptid in types)
            {
                using var insC = Cmd(conn, tx, "INSERT INTO Vehicle_Port_Compatibility (VID, PTID) VALUES (@V, @P)", ("@V", vid), ("@P", ptid));
                insC.ExecuteNonQuery();
            }

            tx.Commit();
            ToastMessage = $"Vehicle {plate} added.";
        }
        catch (Exception ex)
        {
            try { tx.Rollback(); } catch { }
            ErrorMessage = "Could not add the vehicle: " + ex.Message;
        }
        return RedirectToPage();
    }

    public IActionResult OnPostDelete(int id)
    {
        var guard = RequireRole("Driver");
        if (guard != null) return guard;

        using var conn = _db.CreateConnection();
        conn.Open();
        using var tx = conn.BeginTransaction();
        try
        {
            using (var own = Cmd(conn, tx, "SELECT COUNT(*) FROM Vehicle WHERE Vehicle_ID = @V AND DID = @Uid", ("@V", id), ("@Uid", CurrentUserId!.Value)))
            {
                if (Convert.ToInt32(own.ExecuteScalar()) == 0)
                {
                    tx.Rollback();
                    ErrorMessage = "Vehicle not found.";
                    return RedirectToPage();
                }
            }

            using (var past = Cmd(conn, tx, "SELECT COUNT(*) FROM ChargingSession WHERE VID = @V", ("@V", id)))
            {
                if (Convert.ToInt32(past.ExecuteScalar()) > 0)
                {
                    tx.Rollback();
                    ErrorMessage = "This vehicle has charging sessions on record and cannot be deleted.";
                    return RedirectToPage();
                }
            }

            using (var d1 = Cmd(conn, tx, "DELETE FROM Vehicle_Port_Compatibility WHERE VID = @V", ("@V", id))) d1.ExecuteNonQuery();
            using (var d2 = Cmd(conn, tx, "DELETE FROM Vehicle WHERE Vehicle_ID = @V AND DID = @Uid", ("@V", id), ("@Uid", CurrentUserId.Value))) d2.ExecuteNonQuery();

            tx.Commit();
            ToastMessage = "Vehicle deleted.";
        }
        catch (Exception ex)
        {
            try { tx.Rollback(); } catch { }
            ErrorMessage = "Could not delete the vehicle: " + ex.Message;
        }
        return RedirectToPage();
    }
}
