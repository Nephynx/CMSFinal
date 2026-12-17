
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Npgsql;
using NpgsqlTypes;
using ChurchOrganizationSystem.Services;

namespace ChurchOrganizationSystem.Pages.Activities;

public class AttendanceMemberRow
{
    public int MemberId { get; set; }
    public string MembershipNumber { get; set; } = "";
    public string FullName { get; set; } = "";
    public string AttendanceStatus { get; set; } = "Absent";
    public string? TimeIn { get; set; }
    public string? TimeOut { get; set; }
    public string? Remarks { get; set; }
}

public class AttendanceModel : PageModel
{
    private readonly IConfiguration _configuration;
    private readonly AuditService _audit;

    public AttendanceModel(IConfiguration configuration, AuditService audit)
    {
        _configuration = configuration;
        _audit = audit;
    }

    public int ActivityId { get; set; }
    public string ActivityTitle { get; set; } = "";
    public string ActivityStatus { get; set; } = "";
    public List<AttendanceMemberRow> Members { get; set; } = [];

    [BindProperty]
    public List<AttendanceMemberRow> Entries { get; set; } = [];

    public async Task<IActionResult> OnGetAsync(int id)
    {
        if (!await LoadPageAsync(id))
            return NotFound();

        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        string connectionString =
            _configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "The database connection string is missing.");

        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();

        string? activityStatus;
        await using (var check = new NpgsqlCommand(
            "SELECT title, status FROM church_activities WHERE activity_id = @id;", connection))
        {
            check.Parameters.AddWithValue("@id", id);
            await using var reader = await check.ExecuteReaderAsync();
            if (!await reader.ReadAsync())
                return NotFound();
            ActivityTitle = reader.GetString("title");
            activityStatus = reader.GetString("status");
        }
        if (activityStatus == "Cancelled")
            return BadRequest("Cancelled activities cannot receive attendance.");

        var eligibleMemberIds = new HashSet<int>();
        await using (var command = new NpgsqlCommand(
            "SELECT member_id FROM activity_participants WHERE activity_id = @id AND status = 'Registered';", connection))
        {
            command.Parameters.AddWithValue("@id", id);
            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
                eligibleMemberIds.Add(reader.GetInt32("member_id"));
        }

        if (Entries.Count != eligibleMemberIds.Count ||
            Entries.Select(entry => entry.MemberId).Distinct().Count() != Entries.Count ||
            Entries.Any(entry => !eligibleMemberIds.Contains(entry.MemberId)))
            return BadRequest("Attendance entries do not match registered participants.");

        foreach (var entry in Entries)
        {
            if (entry.AttendanceStatus is not ("Present" or "Absent" or "Late" or "Excused"))
                ModelState.AddModelError("", "Choose a valid attendance status.");
            if (!ValidTime(entry.TimeIn) || !ValidTime(entry.TimeOut))
                ModelState.AddModelError("", "Enter valid time values.");
            if (TimeSpan.TryParse(entry.TimeIn, out var timeIn) &&
                TimeSpan.TryParse(entry.TimeOut, out var timeOut) && timeOut < timeIn)
                ModelState.AddModelError("", "Time out cannot be earlier than time in.");
            if (entry.Remarks?.Length > 500)
                ModelState.AddModelError("", "Remarks must be 500 characters or fewer.");
        }
        if (!ModelState.IsValid)
        {
            if (!await LoadPageAsync(id))
                return NotFound();
            return Page();
        }

        await using var transaction =
            await connection.BeginTransactionAsync();
        var previousAttendance = new List<object>();

        try
        {
            const string snapshotSql = """
                SELECT member_id, attendance_status, time_in, time_out, remarks
                FROM activity_attendance
                WHERE activity_id = @activityId
                ORDER BY member_id;
                """;
            await using (var snapshot = new NpgsqlCommand(snapshotSql, connection, transaction))
            {
                snapshot.Parameters.AddWithValue("@activityId", id);
                await using var reader = await snapshot.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    previousAttendance.Add(new
                    {
                        MemberId = reader.GetInt32("member_id"),
                        Status = reader.GetString("attendance_status"),
                        TimeIn = ReadNullableValue(reader, "time_in"),
                        TimeOut = ReadNullableValue(reader, "time_out"),
                        Remarks = ReadNullableValue(reader, "remarks")
                    });
                }
            }

            const string insertSql = """
                INSERT INTO activity_attendance
                    (activity_id, member_id, attendance_status, time_in, time_out, remarks, recorded_by)
                VALUES
                    (@activityId, @memberId, @status, @timeIn, @timeOut, @remarks, @recordedBy)
                ON CONFLICT (activity_id, member_id) DO UPDATE SET
                    attendance_status = EXCLUDED.attendance_status,
                    time_in = EXCLUDED.time_in,
                    time_out = EXCLUDED.time_out,
                    remarks = EXCLUDED.remarks,
                    recorded_by = EXCLUDED.recorded_by;
                """;

            await using (var insert =
                new NpgsqlCommand(insertSql, connection, transaction))
            {
                insert.Parameters.Add("@activityId", NpgsqlDbType.Integer);
                insert.Parameters.Add("@memberId", NpgsqlDbType.Integer);
                insert.Parameters.Add("@status", NpgsqlDbType.Varchar);
                insert.Parameters.Add("@timeIn", NpgsqlDbType.Time);
                insert.Parameters.Add("@timeOut", NpgsqlDbType.Time);
                insert.Parameters.Add("@remarks", NpgsqlDbType.Varchar);
                insert.Parameters.Add("@recordedBy", NpgsqlDbType.Integer);
                foreach (var entry in Entries)
                {
                    insert.Parameters["@activityId"].Value = id;
                    insert.Parameters["@memberId"].Value = entry.MemberId;
                    insert.Parameters["@status"].Value = entry.AttendanceStatus;
                    insert.Parameters["@timeIn"].Value = ParseTime(entry.TimeIn) ?? (object)DBNull.Value;
                    insert.Parameters["@timeOut"].Value = ParseTime(entry.TimeOut) ?? (object)DBNull.Value;
                    insert.Parameters["@remarks"].Value = (object?)entry.Remarks?.Trim() ?? DBNull.Value;
                    var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                    insert.Parameters["@recordedBy"].Value = int.TryParse(userId, out var parsedUserId)
                        ? parsedUserId : DBNull.Value;

                    await insert.ExecuteNonQueryAsync();
                }
            }

            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }

        await _audit.WriteChangeAsync(
            "Activity Attendance",
            "Update",
            $"Saved attendance for activity '{ActivityTitle}'.",
            id.ToString(),
            previousAttendance,
            Entries.Select(entry => new
            {
                entry.MemberId,
                entry.AttendanceStatus,
                entry.TimeIn,
                entry.TimeOut,
                entry.Remarks
            }).ToList());

        TempData["AttendanceMessage"] = "Attendance saved successfully.";

        return RedirectToPage("/Activities/Events", new { id });
    }

    private async Task<bool> LoadPageAsync(int id)
    {
        Members.Clear();
        Entries.Clear();
        string connectionString =
            _configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "The database connection string is missing.");

        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();

        const string activitySql = """
            SELECT title, status
            FROM church_activities
            WHERE activity_id = @id;
            """;

        await using (var command =
            new NpgsqlCommand(activitySql, connection))
        {
            command.Parameters.AddWithValue("@id", id);
            await using var activityReader = await command.ExecuteReaderAsync();
            if (!await activityReader.ReadAsync())
                return false;
            ActivityTitle = activityReader.GetString("title");
            ActivityStatus = activityReader.GetString("status");
        }

        ActivityId = id;

        const string membersSql = """
            SELECT m.member_id, m.membership_number,
                   m.first_name, m.middle_name, m.last_name,
                   a.attendance_status, a.time_in, a.time_out, a.remarks
            FROM activity_participants AS p
            INNER JOIN members AS m ON m.member_id = p.member_id
            LEFT JOIN activity_attendance AS a ON a.member_id = p.member_id
                AND a.activity_id = p.activity_id
            WHERE p.activity_id = @id AND p.status = 'Registered'
            ORDER BY m.last_name, m.first_name;
            """;

        await using var membersCommand =
            new NpgsqlCommand(membersSql, connection);

        membersCommand.Parameters.AddWithValue("@id", id);

        await using var reader =
            await membersCommand.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            string? middleName = reader["middle_name"] as string;
            string fullName = reader.GetString("first_name");

            if (!string.IsNullOrWhiteSpace(middleName))
                fullName += " " + middleName;

            fullName += " " + reader.GetString("last_name");

            Members.Add(new AttendanceMemberRow
            {
                MemberId = reader.GetInt32("member_id"),
                MembershipNumber =
                    reader.GetString("membership_number"),
                FullName = fullName,
                AttendanceStatus = reader.IsDBNull(reader.GetOrdinal("attendance_status"))
                    ? "Absent" : reader.GetString("attendance_status"),
                TimeIn = reader.IsDBNull(reader.GetOrdinal("time_in"))
                    ? null : reader.GetTimeSpan("time_in").ToString("hh\\:mm"),
                TimeOut = reader.IsDBNull(reader.GetOrdinal("time_out"))
                    ? null : reader.GetTimeSpan("time_out").ToString("hh\\:mm"),
                Remarks = reader.IsDBNull(reader.GetOrdinal("remarks"))
                    ? null : reader.GetString("remarks")
            });
            Entries.Add(Members[^1]);
        }

        return true;
    }

    private static TimeSpan? ParseTime(string? value) =>
        TimeSpan.TryParse(value, out var time) ? time : null;

    private static bool ValidTime(string? value) =>
        string.IsNullOrWhiteSpace(value) || TimeSpan.TryParse(value, out _);

    private static object? ReadNullableValue(
        NpgsqlDataReader reader,
        string columnName)
    {
        var index = reader.GetOrdinal(columnName);
        return reader.IsDBNull(index) ? null : reader.GetValue(index);
    }
}
