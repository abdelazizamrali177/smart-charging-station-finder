using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using SmartChargingApp.Services;

namespace SmartChargingApp.Pages.Manager;

// Screen 13 — Detailed Statistical Report: Station Revenue, Energy & Port Utilization
public class RevenueReportModel : BasePageModel
{
    public RevenueReportModel(DbHelper db) : base(db) { }

    public class Option { public int Id { get; set; } public string Name { get; set; } = ""; }

    public class StationStatRow
    {
        public int StationId { get; set; }
        public string StationName { get; set; } = "";
        public string Location { get; set; } = "";
        public int TotalSessions { get; set; }
        public decimal TotalKwh { get; set; }
        public decimal TotalRevenue { get; set; }
        public decimal? AvgRating { get; set; }
    }

    public class PortStatRow
    {
        public string StationName { get; set; } = "";
        public int PortNumber { get; set; }
        public string ConnectorType { get; set; } = "";
        public string Status { get; set; } = "";
        public int SessionCount { get; set; }
        public decimal TotalKwh { get; set; }
        public decimal TotalRevenue { get; set; }
    }

    [BindProperty(SupportsGet = true)] public int? StationId { get; set; }
    [BindProperty(SupportsGet = true)] public DateTime? FromDate { get; set; }
    [BindProperty(SupportsGet = true)] public DateTime? ToDate { get; set; }

    public List<Option> Stations { get; set; } = new();
    public List<StationStatRow> StationStats { get; set; } = new();
    public List<PortStatRow> PortStats { get; set; } = new();

    public int GrandTotalSessions { get; set; }
    public decimal GrandTotalKwh { get; set; }
    public decimal GrandTotalRevenue { get; set; }
    public decimal? OverallAvgRating { get; set; }

    private void Load()
    {
        using var conn = _db.CreateConnection();
        conn.Open();
        int mid = CurrentUserId!.Value;

        using (var c0 = new SqlCommand("SELECT Station_ID, Name FROM ChargingStation WHERE MID = @Mid ORDER BY Name", conn))
        {
            c0.Parameters.AddWithValue("@Mid", mid);
            using var r = c0.ExecuteReader();
            while (r.Read()) Stations.Add(new Option { Id = r.GetInt32(0), Name = r.GetString(1) });
        }

        if (StationId.HasValue && !Stations.Any(s => s.Id == StationId.Value)) StationId = null;

        DateTime? toInclusive = ToDate.HasValue ? ToDate.Value.Date.AddDays(1).AddSeconds(-1) : null;

        // Detailed GROUP BY per Station (Sessions, kWh, Revenue, Avg Rating)
        const string stationSql = @"
            SELECT cs.Station_ID, cs.Name, cs.Location,
                   COUNT(DISTINCT s.Session_ID) AS TotalSessions,
                   ISNULL(SUM(s.Energy_Consumed), 0) AS TotalKwh,
                   ISNULL(SUM(s.Total_Cost), 0) AS TotalRevenue,
                   AVG(CAST(r.Rating AS DECIMAL(4,2))) AS AvgRating
            FROM ChargingStation cs
            LEFT JOIN ChargingPort cp ON cs.Station_ID = cp.SID
            LEFT JOIN ChargingSession s ON cp.Port_ID = s.PID
                 AND (@From IS NULL OR s.Start_Time >= @From)
                 AND (@To IS NULL OR s.Start_Time <= @To)
            LEFT JOIN Review r ON s.Session_ID = r.SessID
            WHERE cs.MID = @Mid
              AND (@Sid IS NULL OR cs.Station_ID = @Sid)
            GROUP BY cs.Station_ID, cs.Name, cs.Location
            ORDER BY TotalRevenue DESC, cs.Name ASC";

        using (var c1 = new SqlCommand(stationSql, conn))
        {
            c1.Parameters.AddWithValue("@Mid", mid);
            c1.Parameters.AddWithValue("@Sid", (object?)StationId ?? DBNull.Value);
            c1.Parameters.AddWithValue("@From", (object?)FromDate ?? DBNull.Value);
            c1.Parameters.AddWithValue("@To", (object?)toInclusive ?? DBNull.Value);
            using var rd = c1.ExecuteReader();
            while (rd.Read())
            {
                StationStats.Add(new StationStatRow
                {
                    StationId = rd.GetInt32(0),
                    StationName = rd.GetString(1),
                    Location = rd.GetString(2),
                    TotalSessions = rd.GetInt32(3),
                    TotalKwh = rd.GetDecimal(4),
                    TotalRevenue = rd.GetDecimal(5),
                    AvgRating = rd.IsDBNull(6) ? null : rd.GetDecimal(6)
                });
            }
        }

        // Port Utilization Breakdown (GROUP BY Port)
        const string portSql = @"
            SELECT cs.Name, cp.Port_Number, pt.Type_Name, cp.Status,
                   COUNT(s.Session_ID) AS SessionCount,
                   ISNULL(SUM(s.Energy_Consumed), 0) AS TotalKwh,
                   ISNULL(SUM(s.Total_Cost), 0) AS TotalRevenue
            FROM ChargingPort cp
            INNER JOIN ChargingStation cs ON cp.SID = cs.Station_ID
            INNER JOIN PortType pt ON cp.PTID = pt.PortType_ID
            LEFT JOIN ChargingSession s ON cp.Port_ID = s.PID
                 AND (@From IS NULL OR s.Start_Time >= @From)
                 AND (@To IS NULL OR s.Start_Time <= @To)
            WHERE cs.MID = @Mid
              AND (@Sid IS NULL OR cs.Station_ID = @Sid)
            GROUP BY cs.Name, cp.Port_Number, pt.Type_Name, cp.Status
            ORDER BY SessionCount DESC, TotalRevenue DESC";

        using (var c2 = new SqlCommand(portSql, conn))
        {
            c2.Parameters.AddWithValue("@Mid", mid);
            c2.Parameters.AddWithValue("@Sid", (object?)StationId ?? DBNull.Value);
            c2.Parameters.AddWithValue("@From", (object?)FromDate ?? DBNull.Value);
            c2.Parameters.AddWithValue("@To", (object?)toInclusive ?? DBNull.Value);
            using var rd = c2.ExecuteReader();
            while (rd.Read())
            {
                PortStats.Add(new PortStatRow
                {
                    StationName = rd.GetString(0),
                    PortNumber = rd.GetInt32(1),
                    ConnectorType = rd.GetString(2),
                    Status = rd.GetString(3),
                    SessionCount = rd.GetInt32(4),
                    TotalKwh = rd.GetDecimal(5),
                    TotalRevenue = rd.GetDecimal(6)
                });
            }
        }

        GrandTotalSessions = StationStats.Sum(x => x.TotalSessions);
        GrandTotalKwh = StationStats.Sum(x => x.TotalKwh);
        GrandTotalRevenue = StationStats.Sum(x => x.TotalRevenue);
        var rated = StationStats.Where(x => x.AvgRating.HasValue).ToList();
        OverallAvgRating = rated.Count > 0 ? Math.Round(rated.Average(x => x.AvgRating!.Value), 2) : null;
    }

    public IActionResult OnGet()
    {
        var guard = RequireRole("StationManager");
        if (guard != null) return guard;
        Load();
        return Page();
    }
}
