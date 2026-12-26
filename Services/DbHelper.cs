using System.Security.Cryptography;
using System.Text;
using Microsoft.Data.SqlClient;

namespace SmartChargingApp.Services;

public class DbHelper
{
    private readonly string _connectionString;

    private static readonly HashSet<string> AllowedTables = new(StringComparer.OrdinalIgnoreCase)
    {
        "Users", "Vehicle", "ChargingStation", "ChargingPort", "Tariff",
        "Reservation", "ChargingSession", "PaymentTransaction", "Review",
        "SupportTicket", "Technician", "MaintenanceTicket"
    };

    private static readonly HashSet<string> AllowedColumns = new(StringComparer.OrdinalIgnoreCase)
    {
        "User_ID", "Vehicle_ID", "Station_ID", "Port_ID", "Tariff_ID",
        "Res_ID", "Session_ID", "Transaction_ID", "Review_ID",
        "Ticket_ID", "Technician_ID"
    };

    public DbHelper(IConfiguration config)
    {
        _connectionString = config.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Missing DefaultConnection string in appsettings.json.");
    }

    public SqlConnection CreateConnection() => new SqlConnection(_connectionString);

    public int GetNextId(SqlConnection conn, string tableName, string idColumn, SqlTransaction? tx = null)
    {
        if (!AllowedTables.Contains(tableName) || !AllowedColumns.Contains(idColumn))
            throw new ArgumentException("Invalid table or column identifier.");

        string sql = $"SELECT ISNULL(MAX([{idColumn}]), 0) + 1 FROM [{tableName}]";
        using var cmd = new SqlCommand(sql, conn, tx);
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    public static string HashPassword(string plainPassword)
    {
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(plainPassword));
        return "SHA256:" + Convert.ToHexString(hash);
    }

    public static bool VerifyPassword(string enteredPassword, string storedPassword)
    {
        if (string.IsNullOrEmpty(storedPassword)) return false;

        if (storedPassword.StartsWith("SHA256:", StringComparison.Ordinal))
        {
            string computed = HashPassword(enteredPassword);
            return CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(computed),
                Encoding.UTF8.GetBytes(storedPassword));
        }

        // Backward compatibility for plain-text seeded accounts (e.g., Admin@123, Driver@123)
        return string.Equals(enteredPassword, storedPassword, StringComparison.Ordinal);
    }

    public static string StatusBadgeClass(string? status)
    {
        return status switch
        {
            "Pending" or "Open" or "In Progress" or "Occupied"
                => "bg-amber/15 text-amber dark:bg-amber-dark/15 dark:text-amber-dark border border-amber/30 dark:border-amber-dark/30",
            "Suspended" or "Rejected" or "Cancelled" or "Maintenance" or "Failed"
                => "bg-light-error-container/80 text-light-on-error-container dark:bg-dark-error-container/70 dark:text-dark-on-error-container border border-light-error/25 dark:border-dark-error/25",
            _ => "bg-emerald/15 text-emerald dark:bg-emerald-dark/15 dark:text-emerald-dark border border-emerald/30 dark:border-emerald-dark/30"
        };
    }
}
