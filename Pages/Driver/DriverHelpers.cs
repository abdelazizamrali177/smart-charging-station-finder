using Microsoft.Data.SqlClient;

namespace SmartChargingApp.Pages.Driver;

// Small shared helper for the Driver pages (Person 2). Keeps every query parameterized.
public static class DriverHelpers
{
    public static SqlCommand Cmd(SqlConnection conn, SqlTransaction? tx, string sql, params (string Name, object? Value)[] ps)
    {
        var cmd = new SqlCommand(sql, conn, tx);
        foreach (var (name, value) in ps)
            cmd.Parameters.AddWithValue(name, value ?? DBNull.Value);
        return cmd;
    }

    public static string Str(SqlDataReader r, int i) => r.IsDBNull(i) ? "" : r.GetString(i);
}
