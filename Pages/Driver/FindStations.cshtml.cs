using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using SmartChargingApp.Services;
using static SmartChargingApp.Pages.Driver.DriverHelpers;

namespace SmartChargingApp.Pages.Driver;

// Screen 4 — Find Charging Stations
public class FindStationsModel : BasePageModel
{
    public FindStationsModel(DbHelper db) : base(db) { }

    public class PortRow
    {
        public int StationId { get; set; }
        public int PortId { get; set; }
        public string StationName { get; set; } = "";
        public string Location { get; set; } = "";
        public int PortNumber { get; set; }
        public string TypeName { get; set; } = "";
        public decimal MaxPowerKw { get; set; }
        public decimal PricePerKwh { get; set; }
    }

    public class Option
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
    }

    public class MapPoint
    {
        public string Name { get; set; } = "";
        public double Lat { get; set; }
        public double Lng { get; set; }
        public int Ports { get; set; }
        public decimal MinPrice { get; set; }
    }

    [BindProperty(SupportsGet = true)] public string? Search { get; set; }
    [BindProperty(SupportsGet = true)] public int? PortTypeId { get; set; }
    [BindProperty(SupportsGet = true)] public int? VehicleId { get; set; }

    public List<PortRow> Results { get; set; } = new();
    public List<Option> PortTypes { get; set; } = new();
    public List<Option> Vehicles { get; set; } = new();
    public List<MapPoint> MapPoints { get; set; } = new();
    public int UnmappedStations { get; set; }
    public bool IsDriver => string.Equals(CurrentUserRole, "Driver", StringComparison.OrdinalIgnoreCase);

    private static readonly (string Key, double Lat, double Lng)[] Districts =
    {
        ("New Administrative Capital", 30.0200, 31.7500),
        ("New Cairo", 30.0300, 31.4700),
        ("Maadi", 29.9600, 31.2500),
        ("Sheikh Zayed", 30.0200, 30.9700),
        ("6th of October", 29.9500, 30.9200),
        ("Nasr City", 30.0600, 31.3400),
        ("Heliopolis", 30.0900, 31.3300),
        ("Dokki", 30.0380, 31.2000),
        ("Zamalek", 30.0600, 31.2200),
        ("Giza", 30.0130, 31.2090),
        ("Cairo", 30.0444, 31.2357),
    };

    private void Load()
    {
        using var conn = _db.CreateConnection();
        conn.Open();

        using (var c1 = Cmd(conn, null, "SELECT PortType_ID, Type_Name FROM PortType ORDER BY Type_Name"))
        using (var r = c1.ExecuteReader())
            while (r.Read()) PortTypes.Add(new Option { Id = r.GetInt32(0), Name = r.GetString(1) });

        if (IsDriver)
        {
            using (var c2 = Cmd(conn, null, "SELECT Vehicle_ID, Plate_Number + ' - ' + ISNULL(Model, '') FROM Vehicle WHERE DID = @Uid ORDER BY Vehicle_ID",
                       ("@Uid", CurrentUserId!.Value)))
            using (var r = c2.ExecuteReader())
                while (r.Read()) Vehicles.Add(new Option { Id = r.GetInt32(0), Name = r.GetString(1) });

            if (VehicleId.HasValue && !Vehicles.Any(v => v.Id == VehicleId.Value)) VehicleId = null;
        }
        else
        {
            VehicleId = null;
        }

        var sql = new System.Text.StringBuilder(@"
            SELECT cs.Station_ID, cp.Port_ID, cs.Name, cs.Location, cp.Port_Number, pt.Type_Name, cp.Max_Power_kW, t.Price_Per_kWh
            FROM ChargingStation cs
            INNER JOIN ChargingPort cp ON cs.Station_ID = cp.SID
            INNER JOIN PortType pt ON cp.PTID = pt.PortType_ID
            INNER JOIN Tariff t ON cs.Station_ID = t.SID
            WHERE cs.Status = 'Approved'
              AND cp.Status = 'Available'
              AND t.Effective_To IS NULL");
        var ps = new List<(string, object?)>();

        if (!string.IsNullOrWhiteSpace(Search))
        {
            sql.Append(" AND (cs.Name LIKE @Like OR cs.Location LIKE @Like)");
            ps.Add(("@Like", "%" + Search.Trim() + "%"));
        }
        if (PortTypeId.HasValue)
        {
            sql.Append(" AND pt.PortType_ID = @PT");
            ps.Add(("@PT", PortTypeId.Value));
        }
        if (VehicleId.HasValue)
        {
            sql.Append(" AND EXISTS (SELECT 1 FROM Vehicle_Port_Compatibility vpc WHERE vpc.VID = @VID AND vpc.PTID = pt.PortType_ID)");
            ps.Add(("@VID", VehicleId.Value));
        }
        sql.Append(" ORDER BY t.Price_Per_kWh ASC, cs.Name, cp.Port_Number");

        using (var cmd = Cmd(conn, null, sql.ToString(), ps.ToArray()))
        using (var r = cmd.ExecuteReader())
        {
            while (r.Read())
            {
                Results.Add(new PortRow
                {
                    StationId = r.GetInt32(0),
                    PortId = r.GetInt32(1),
                    StationName = r.GetString(2),
                    Location = r.GetString(3),
                    PortNumber = r.GetInt32(4),
                    TypeName = r.GetString(5),
                    MaxPowerKw = r.IsDBNull(6) ? 0 : r.GetDecimal(6),
                    PricePerKwh = r.GetDecimal(7)
                });
            }
        }

        foreach (var g in Results.GroupBy(x => x.StationId))
        {
            var first = g.First();
            var d = Districts.FirstOrDefault(x => first.Location.Contains(x.Key, StringComparison.OrdinalIgnoreCase));
            bool inGreaterCairo = d.Key != null && !first.Location.Contains("Alexandria", StringComparison.OrdinalIgnoreCase);
            if (inGreaterCairo)
                MapPoints.Add(new MapPoint { Name = first.StationName, Lat = d.Lat, Lng = d.Lng, Ports = g.Count(), MinPrice = g.Min(x => x.PricePerKwh) });
            else
                UnmappedStations++;
        }
    }

    public IActionResult OnGet()
    {
        var guard = RequireRole("Driver", "StationManager", "Admin");
        if (guard != null) return guard;
        Load();
        return Page();
    }
}
