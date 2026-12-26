using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using SmartChargingApp.Services;

namespace SmartChargingApp.Pages.Admin;

// Screen 16 — Managerial Statistical Report: Executive System Overview
public class SystemOverviewModel : BasePageModel
{
    public SystemOverviewModel(DbHelper db) : base(db) { }

    public class TopStationRow
    {
        public string Name { get; set; } = "";
        public string Location { get; set; } = "";
        public int Sessions { get; set; }
        public decimal EnergyKwh { get; set; }
        public decimal Revenue { get; set; }
    }

    public class LabelCountRow
    {
        public string Label { get; set; } = "";
        public int Count { get; set; }
        public decimal Amount { get; set; }
    }

    public int TotalDrivers { get; set; }
    public int TotalManagers { get; set; }
    public int TotalAdmins { get; set; }
    public int ApprovedStations { get; set; }
    public int PendingStations { get; set; }
    public int TotalPorts { get; set; }
    public int AvailablePorts { get; set; }
    public int TotalSessions { get; set; }
    public decimal TotalEnergyKwh { get; set; }
    public decimal TotalPaidRevenue { get; set; }
    public int OpenSupportTickets { get; set; }
    public int OpenMaintenanceTickets { get; set; }

    public List<TopStationRow> TopStations { get; set; } = new();
    public List<LabelCountRow> PaymentBreakdown { get; set; } = new();
    public List<LabelCountRow> SupportSummary { get; set; } = new();
    public List<LabelCountRow> MaintenanceSummary { get; set; } = new();
    public List<LabelCountRow> ConnectorDemand { get; set; } = new();

    private void Load()
    {
        using var conn = _db.CreateConnection();
        conn.Open();

        // 1. Overall System KPIs
        const string kpiSql = @"
            SELECT
                (SELECT COUNT(*) FROM Driver),
                (SELECT COUNT(*) FROM StationManager),
                (SELECT COUNT(*) FROM Admin),
                (SELECT COUNT(*) FROM ChargingStation WHERE Status = 'Approved'),
                (SELECT COUNT(*) FROM ChargingStation WHERE Status = 'Pending'),
                (SELECT COUNT(*) FROM ChargingPort),
                (SELECT COUNT(*) FROM ChargingPort WHERE Status = 'Available'),
                (SELECT COUNT(*) FROM ChargingSession),
                (SELECT ISNULL(SUM(Energy_Consumed), 0) FROM ChargingSession),
                (SELECT ISNULL(SUM(Amount), 0) FROM PaymentTransaction WHERE Status = 'Paid'),
                (SELECT COUNT(*) FROM SupportTicket WHERE Status <> 'Resolved'),
                (SELECT COUNT(*) FROM MaintenanceTicket WHERE Status <> 'Fixed')";

        using (var c1 = new SqlCommand(kpiSql, conn))
        using (var r = c1.ExecuteReader())
        {
            if (r.Read())
            {
                TotalDrivers = r.GetInt32(0);
                TotalManagers = r.GetInt32(1);
                TotalAdmins = r.GetInt32(2);
                ApprovedStations = r.GetInt32(3);
                PendingStations = r.GetInt32(4);
                TotalPorts = r.GetInt32(5);
                AvailablePorts = r.GetInt32(6);
                TotalSessions = r.GetInt32(7);
                TotalEnergyKwh = r.GetDecimal(8);
                TotalPaidRevenue = r.GetDecimal(9);
                OpenSupportTickets = r.GetInt32(10);
                OpenMaintenanceTickets = r.GetInt32(11);
            }
        }

        // 2. Top 6 Highest-Earning Stations (GROUP BY)
        const string topSql = @"
            SELECT TOP 6 cs.Name, cs.Location,
                   COUNT(s.Session_ID) AS TotalSessions,
                   ISNULL(SUM(s.Energy_Consumed), 0) AS TotalKwh,
                   ISNULL(SUM(s.Total_Cost), 0) AS TotalRevenue
            FROM ChargingStation cs
            INNER JOIN ChargingPort cp ON cs.Station_ID = cp.SID
            INNER JOIN ChargingSession s ON cp.Port_ID = s.PID
            GROUP BY cs.Name, cs.Location
            ORDER BY TotalRevenue DESC";
        using (var c2 = new SqlCommand(topSql, conn))
        using (var r = c2.ExecuteReader())
        {
            while (r.Read())
            {
                TopStations.Add(new TopStationRow
                {
                    Name = r.GetString(0),
                    Location = r.GetString(1),
                    Sessions = r.GetInt32(2),
                    EnergyKwh = r.GetDecimal(3),
                    Revenue = r.GetDecimal(4)
                });
            }
        }

        // 3. Payment Method Breakdown (GROUP BY)
        const string paySql = @"
            SELECT ISNULL(Method, 'Other') AS Method, COUNT(*) AS Cnt, ISNULL(SUM(Amount), 0) AS Amt
            FROM PaymentTransaction
            WHERE Status = 'Paid'
            GROUP BY ISNULL(Method, 'Other')
            ORDER BY Amt DESC";
        using (var c3 = new SqlCommand(paySql, conn))
        using (var r = c3.ExecuteReader())
        {
            while (r.Read())
                PaymentBreakdown.Add(new LabelCountRow { Label = r.GetString(0), Count = r.GetInt32(1), Amount = r.GetDecimal(2) });
        }

        // 4. Support Ticket Summary
        using (var c4 = new SqlCommand("SELECT Status, COUNT(*) FROM SupportTicket GROUP BY Status ORDER BY COUNT(*) DESC", conn))
        using (var r = c4.ExecuteReader())
        {
            while (r.Read())
                SupportSummary.Add(new LabelCountRow { Label = r.GetString(0), Count = r.GetInt32(1) });
        }

        // 5. Maintenance Ticket Summary
        using (var c5 = new SqlCommand("SELECT Status, COUNT(*) FROM MaintenanceTicket GROUP BY Status ORDER BY COUNT(*) DESC", conn))
        using (var r = c5.ExecuteReader())
        {
            while (r.Read())
                MaintenanceSummary.Add(new LabelCountRow { Label = r.GetString(0), Count = r.GetInt32(1) });
        }

        // 6. Connector Type Demand (Sessions per PortType)
        const string connSql = @"
            SELECT pt.Type_Name, COUNT(s.Session_ID) AS Sessions, ISNULL(SUM(s.Energy_Consumed), 0) AS Energy
            FROM PortType pt
            LEFT JOIN ChargingPort cp ON pt.PortType_ID = cp.PTID
            LEFT JOIN ChargingSession s ON cp.Port_ID = s.PID
            GROUP BY pt.Type_Name
            ORDER BY Sessions DESC";
        using (var c6 = new SqlCommand(connSql, conn))
        using (var r = c6.ExecuteReader())
        {
            while (r.Read())
                ConnectorDemand.Add(new LabelCountRow { Label = r.GetString(0), Count = r.GetInt32(1), Amount = r.GetDecimal(2) });
        }
    }

    public IActionResult OnGet()
    {
        var guard = RequireRole("Admin");
        if (guard != null) return guard;
        Load();
        return Page();
    }
}
