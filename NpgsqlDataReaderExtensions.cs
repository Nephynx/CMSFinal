using Npgsql;

namespace ChurchOrganizationSystem;

public static class NpgsqlDataReaderExtensions
{
    public static bool GetBoolean(this NpgsqlDataReader reader, string columnName) =>
        reader.GetBoolean(reader.GetOrdinal(columnName));

    public static DateTime GetDateTime(this NpgsqlDataReader reader, string columnName) =>
        reader.GetDateTime(reader.GetOrdinal(columnName));

    public static decimal GetDecimal(this NpgsqlDataReader reader, string columnName) =>
        reader.GetDecimal(reader.GetOrdinal(columnName));

    public static int GetInt32(this NpgsqlDataReader reader, string columnName) =>
        reader.GetInt32(reader.GetOrdinal(columnName));

    public static long GetInt64(this NpgsqlDataReader reader, string columnName) =>
        reader.GetInt64(reader.GetOrdinal(columnName));

    public static string GetString(this NpgsqlDataReader reader, string columnName) =>
        reader.GetString(reader.GetOrdinal(columnName));

    public static TimeSpan GetTimeSpan(this NpgsqlDataReader reader, string columnName) =>
        reader.GetTimeSpan(reader.GetOrdinal(columnName));
}
