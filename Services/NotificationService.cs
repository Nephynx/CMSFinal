using Npgsql;

namespace ChurchOrganizationSystem.Services;

public static class NotificationService
{
    public static async Task CreateForActiveUsersAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string title,
        string message)
    {
        const string sql = """
            INSERT INTO notifications (user_id, title, message)
            SELECT user_id, @title, @message
            FROM users
            WHERE is_active = TRUE;
            """;

        await using var command = new NpgsqlCommand(sql, connection, transaction);
        command.Parameters.AddWithValue("@title", title);
        command.Parameters.AddWithValue("@message", message);
        await command.ExecuteNonQueryAsync();
    }
}
