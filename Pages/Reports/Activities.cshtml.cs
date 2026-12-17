using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Npgsql;

namespace ChurchOrganizationSystem.Pages.Reports;

public class ActivityReportRow
{
    public string Title { get; set; } = "";
    public string? ActivityNumber { get; set; }
    public string? TypeName { get; set; }
    public DateTime StartDateTime { get; set; }
    public string? Organizer { get; set; }
    public string Status { get; set; } = "";
    public int Present { get; set; }
    public int Absent { get; set; }
    public int Late { get; set; }
}

public class ActivitiesReportModel : PageModel
{
    private readonly IConfiguration _configuration;
    public ActivitiesReportModel(IConfiguration configuration) => _configuration = configuration;

    [BindProperty(SupportsGet = true)] public DateTime? From { get; set; }
    [BindProperty(SupportsGet = true)] public DateTime? To { get; set; }
    [BindProperty(SupportsGet = true)] public int? ActivityTypeId { get; set; }
    [BindProperty(SupportsGet = true)] public string Status { get; set; } = "";
    [BindProperty(SupportsGet = true)] public string Organizer { get; set; } = "";

    public List<SelectListItem> ActivityTypes { get; set; } = [];
    public List<ActivityReportRow> Activities { get; set; } = [];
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

        if (Status.Length > 0 && Status is not ("Planned" or "Scheduled" or "Ongoing" or "Completed" or "Cancelled"))
        {
            ErrorMessage = "Select a valid activity status.";
            return;
        }

        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();

        const string typeSql = "SELECT activity_type_id, type_name FROM activity_types ORDER BY type_name;";
        await using (var command = new NpgsqlCommand(typeSql, connection))
        await using (var reader = await command.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
                ActivityTypes.Add(new SelectListItem(reader.GetString("type_name"), reader.GetInt32("activity_type_id").ToString()));
        }

        const string sql = """
            SELECT a.title, a.activity_number, t.type_name, a.start_datetime,
                   a.organizer, a.status,
                   COUNT(*) FILTER (WHERE aa.attendance_status = 'Present') AS present_count,
                   COUNT(*) FILTER (WHERE aa.attendance_status = 'Absent') AS absent_count,
                   COUNT(*) FILTER (WHERE aa.attendance_status = 'Late') AS late_count
            FROM church_activities a
            LEFT JOIN activity_types t ON t.activity_type_id = a.activity_type_id
            LEFT JOIN activity_attendance aa ON aa.activity_id = a.activity_id
            WHERE (@fromDate IS NULL OR DATE(a.start_datetime) >= @fromDate)
              AND (@toDate IS NULL OR DATE(a.start_datetime) <= @toDate)
              AND (@activityTypeId IS NULL OR a.activity_type_id = @activityTypeId)
              AND (@status = '' OR a.status = @status)
              AND (@organizer = '' OR COALESCE(a.organizer, '') ILIKE @organizerPattern)
            GROUP BY a.activity_id, a.title, a.activity_number, t.type_name,
                     a.start_datetime, a.organizer, a.status
            ORDER BY a.start_datetime DESC;
            """;
        await using var reportCommand = new NpgsqlCommand(sql, connection);
        reportCommand.Parameters.AddWithValue("@fromDate", From.HasValue ? From.Value.Date : DBNull.Value);
        reportCommand.Parameters.AddWithValue("@toDate", To.HasValue ? To.Value.Date : DBNull.Value);
        reportCommand.Parameters.AddWithValue("@activityTypeId", ActivityTypeId.HasValue ? ActivityTypeId.Value : DBNull.Value);
        reportCommand.Parameters.AddWithValue("@status", Status);
        reportCommand.Parameters.AddWithValue("@organizer", Organizer.Trim());
        reportCommand.Parameters.AddWithValue("@organizerPattern", $"%{Organizer.Trim()}%");

        await using var rows = await reportCommand.ExecuteReaderAsync();
        while (await rows.ReadAsync())
        {
            Activities.Add(new ActivityReportRow
            {
                Title = rows.GetString("title"),
                ActivityNumber = rows.IsDBNull(rows.GetOrdinal("activity_number")) ? null : rows.GetString("activity_number"),
                TypeName = rows.IsDBNull(rows.GetOrdinal("type_name")) ? null : rows.GetString("type_name"),
                StartDateTime = rows.GetDateTime("start_datetime"),
                Organizer = rows.IsDBNull(rows.GetOrdinal("organizer")) ? null : rows.GetString("organizer"),
                Status = rows.GetString("status"),
                Present = Convert.ToInt32(rows["present_count"] == DBNull.Value ? 0 : rows["present_count"]),
                Absent = Convert.ToInt32(rows["absent_count"] == DBNull.Value ? 0 : rows["absent_count"]),
                Late = Convert.ToInt32(rows["late_count"] == DBNull.Value ? 0 : rows["late_count"])
            });
        }
    }
}
