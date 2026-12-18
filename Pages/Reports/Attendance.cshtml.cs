using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Npgsql;

namespace ChurchOrganizationSystem.Pages.Reports;

public class AttendanceReportRow
{
    public string Activity { get; set; } = "";
    public DateTime ActivityDate { get; set; }
    public string MembershipNumber { get; set; } = "";
    public string MemberName { get; set; } = "";
    public string Groups { get; set; } = "";
    public string Status { get; set; } = "";
}

public class MonthlyAttendanceRow
{
    public DateTime Month { get; set; }
    public int Present { get; set; }
    public int Absent { get; set; }
    public int Late { get; set; }
    public int Excused { get; set; }
    public double Rate => Present + Absent + Late == 0
        ? 0
        : Math.Round(Present * 100.0 / (Present + Absent + Late), 1);
}

public class AttendanceReportModel : PageModel
{
    private readonly IConfiguration _configuration;

    public AttendanceReportModel(IConfiguration configuration) => _configuration = configuration;

    [BindProperty(SupportsGet = true)] public string Search { get; set; } = "";
    [BindProperty(SupportsGet = true)] public string Status { get; set; } = "";
    [BindProperty(SupportsGet = true)] public int? ActivityId { get; set; }
    [BindProperty(SupportsGet = true)] public int? GroupId { get; set; }
    [BindProperty(SupportsGet = true)] public DateTime? From { get; set; }
    [BindProperty(SupportsGet = true)] public DateTime? To { get; set; }

    public List<SelectListItem> Activities { get; set; } = [];
    public List<SelectListItem> Groups { get; set; } = [];
    public List<AttendanceReportRow> Records { get; set; } = [];
    public List<MonthlyAttendanceRow> MonthlySummary { get; set; } = [];
    public int TotalRecords => Records.Count;
    public int PresentCount => Records.Count(row => row.Status == "Present");
    public int AbsentCount => Records.Count(row => row.Status == "Absent");
    public int LateCount => Records.Count(row => row.Status == "Late");
    public int ExcusedCount => Records.Count(row => row.Status == "Excused");
    public double AttendanceRate => PresentCount + AbsentCount + LateCount == 0
        ? 0
        : Math.Round(PresentCount * 100.0 / (PresentCount + AbsentCount + LateCount), 1);
    public string? ErrorMessage { get; set; }

    private string ConnectionString => _configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("DefaultConnection was not found.");

    public async Task OnGetAsync()
    {
        if (From.HasValue && To.HasValue && From.Value.Date > To.Value.Date)
        {
            ErrorMessage = "The start date must not be after the end date.";
            return;
        }

        if (Status.Length > 0 && Status is not ("Present" or "Absent" or "Late" or "Excused"))
        {
            ErrorMessage = "Select a valid attendance status.";
            return;
        }

        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        await LoadOptionsAsync(connection);

        const string sql = """
            SELECT a.title, a.start_datetime, m.membership_number,
                   CONCAT_WS(' ', m.first_name, m.middle_name, m.last_name) AS member_name,
                   COALESCE(STRING_AGG(DISTINCT g.group_name, ', ' ORDER BY g.group_name), '') AS assigned_groups,
                   aa.attendance_status
            FROM activity_attendance aa
            INNER JOIN church_activities a ON a.activity_id = aa.activity_id
            INNER JOIN members m ON m.member_id = aa.member_id
            LEFT JOIN member_groups mg ON mg.member_id = m.member_id
            LEFT JOIN church_groups g ON g.group_id = mg.group_id
            WHERE (@search = '' OR m.membership_number ILIKE @pattern
                   OR CONCAT_WS(' ', m.first_name, m.middle_name, m.last_name) ILIKE @pattern
                   OR a.title ILIKE @pattern)
              AND (@status = '' OR aa.attendance_status = @status)
              AND (@activityId IS NULL OR a.activity_id = @activityId)
              AND (@groupId IS NULL OR EXISTS (
                    SELECT 1 FROM member_groups filter_group
                    WHERE filter_group.member_id = m.member_id
                      AND filter_group.group_id = @groupId))
              AND (@fromDate IS NULL OR DATE(a.start_datetime) >= @fromDate)
              AND (@toDate IS NULL OR DATE(a.start_datetime) <= @toDate)
            GROUP BY a.activity_id, a.title, a.start_datetime, m.member_id,
                     m.membership_number, m.first_name, m.middle_name, m.last_name,
                     aa.attendance_status
            ORDER BY a.start_datetime DESC, m.last_name, m.first_name;
            """;

        await using (var command = new NpgsqlCommand(sql, connection))
        {
            AddFilters(command);
            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                Records.Add(new AttendanceReportRow
                {
                    Activity = reader.GetString("title"),
                    ActivityDate = reader.GetDateTime("start_datetime"),
                    MembershipNumber = reader.GetString("membership_number"),
                    MemberName = reader.GetString("member_name"),
                    Groups = reader.GetString("assigned_groups"),
                    Status = reader.GetString("attendance_status")
                });
            }
        }

        const string monthlySql = """
            SELECT CAST(DATE_TRUNC('month', a.start_datetime)::date AS DATE) AS month_start,
                   COUNT(*) FILTER (WHERE aa.attendance_status = 'Present') AS present_count,
                   COUNT(*) FILTER (WHERE aa.attendance_status = 'Absent') AS absent_count,
                   COUNT(*) FILTER (WHERE aa.attendance_status = 'Late') AS late_count,
                   COUNT(*) FILTER (WHERE aa.attendance_status = 'Excused') AS excused_count
            FROM activity_attendance aa
            INNER JOIN church_activities a ON a.activity_id = aa.activity_id
            INNER JOIN members m ON m.member_id = aa.member_id
            WHERE (@search = '' OR m.membership_number ILIKE @pattern
                   OR CONCAT_WS(' ', m.first_name, m.middle_name, m.last_name) ILIKE @pattern
                   OR a.title ILIKE @pattern)
              AND (@status = '' OR aa.attendance_status = @status)
              AND (@activityId IS NULL OR a.activity_id = @activityId)
              AND (@groupId IS NULL OR EXISTS (
                    SELECT 1 FROM member_groups filter_group
                    WHERE filter_group.member_id = m.member_id
                      AND filter_group.group_id = @groupId))
              AND (@fromDate IS NULL OR DATE(a.start_datetime) >= @fromDate)
              AND (@toDate IS NULL OR DATE(a.start_datetime) <= @toDate)
            GROUP BY month_start
            ORDER BY month_start DESC
            LIMIT 12;
            """;
        await using (var command = new NpgsqlCommand(monthlySql, connection))
        {
            AddFilters(command);
            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                MonthlySummary.Add(new MonthlyAttendanceRow
                {
                    Month = reader.GetDateTime("month_start"),
                    Present = Convert.ToInt32(reader["present_count"]),
                    Absent = Convert.ToInt32(reader["absent_count"]),
                    Late = Convert.ToInt32(reader["late_count"]),
                    Excused = Convert.ToInt32(reader["excused_count"])
                });
            }
        }
    }

    private void AddFilters(NpgsqlCommand command)
    {
        var search = Search.Trim();
        command.Parameters.AddWithValue("@search", search);
        command.Parameters.AddWithValue("@pattern", $"%{search}%");
        command.Parameters.AddWithValue("@status", Status);
        command.Parameters.AddWithValue("@activityId", ActivityId.HasValue ? ActivityId.Value : DBNull.Value);
        command.Parameters.AddWithValue("@groupId", GroupId.HasValue ? GroupId.Value : DBNull.Value);
        command.Parameters.AddWithValue("@fromDate", From.HasValue ? From.Value.Date : DBNull.Value);
        command.Parameters.AddWithValue("@toDate", To.HasValue ? To.Value.Date : DBNull.Value);
    }

    private async Task LoadOptionsAsync(NpgsqlConnection connection)
    {
        const string activitySql = "SELECT activity_id, title FROM church_activities ORDER BY start_datetime DESC;";
        await using (var command = new NpgsqlCommand(activitySql, connection))
        await using (var reader = await command.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                Activities.Add(new SelectListItem(
                    $"{reader.GetString("title")} ({reader.GetInt32("activity_id")})",
                    reader.GetInt32("activity_id").ToString()));
            }
        }

        const string groupSql = "SELECT group_id, group_name FROM church_groups ORDER BY group_name;";
        await using (var command = new NpgsqlCommand(groupSql, connection))
        await using (var reader = await command.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
                Groups.Add(new SelectListItem(reader.GetString("group_name"), reader.GetInt32("group_id").ToString()));
        }
    }
}
