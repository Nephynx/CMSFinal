using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Npgsql;

namespace ChurchOrganizationSystem.Pages.Reports;

public class EventReportRow
{
    public int EventId { get; set; }
    public string Title { get; set; } = "";
    public DateTime StartDateTime { get; set; }
    public string Status { get; set; } = "";
    public int Registered { get; set; }
    public int Present { get; set; }
    public int Absent { get; set; }
    public int Cancelled { get; set; }
    public double AttendanceRate => Present + Absent == 0 ? 0 : Math.Round(Present * 100.0 / (Present + Absent), 1);
}

public class EventsModel : PageModel
{
    private readonly IConfiguration _configuration;
    public EventsModel(IConfiguration configuration) => _configuration = configuration;

    private string ConnectionString => _configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("DefaultConnection was not found.");

    [BindProperty(SupportsGet = true)] public DateTime? From { get; set; }
    [BindProperty(SupportsGet = true)] public DateTime? To { get; set; }

    public int TotalEvents { get; set; }
    public int ScheduledEvents { get; set; }
    public int CompletedEvents { get; set; }
    public int CancelledEvents { get; set; }
    public int TotalRegistrations { get; set; }
    public int PresentCount { get; set; }
    public int AbsentCount { get; set; }
    public int CancelledRegistrations { get; set; }
    public double AttendanceRate => PresentCount + AbsentCount == 0 ? 0 :
        Math.Round(PresentCount * 100.0 / (PresentCount + AbsentCount), 1);
    public List<EventReportRow> Events { get; set; } = [];

    public async Task OnGetAsync()
    {
        if (From.HasValue && To.HasValue && From.Value.Date > To.Value.Date)
        {
            ModelState.AddModelError("", "The start date must not be after the end date.");
            return;
        }

        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();

        const string totalsSql = """
            SELECT COUNT(*) AS total_events,
                   COUNT(*) FILTER (WHERE status='Scheduled') AS scheduled_events,
                   COUNT(*) FILTER (WHERE status='Completed') AS completed_events,
                   COUNT(*) FILTER (WHERE status='Cancelled') AS cancelled_events
            FROM church_events
            WHERE (@fromDate IS NULL OR DATE(start_datetime) >= @fromDate)
              AND (@toDate IS NULL OR DATE(start_datetime) <= @toDate);
            """;
        await using (var command = new NpgsqlCommand(totalsSql, connection))
        {
            command.Parameters.AddWithValue("@fromDate", From.HasValue ? From.Value.Date : DBNull.Value);
            command.Parameters.AddWithValue("@toDate", To.HasValue ? To.Value.Date : DBNull.Value);
            await using var reader = await command.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                TotalEvents = Convert.ToInt32(reader["total_events"]);
                ScheduledEvents = reader["scheduled_events"] == DBNull.Value ? 0 : Convert.ToInt32(reader["scheduled_events"]);
                CompletedEvents = reader["completed_events"] == DBNull.Value ? 0 : Convert.ToInt32(reader["completed_events"]);
                CancelledEvents = reader["cancelled_events"] == DBNull.Value ? 0 : Convert.ToInt32(reader["cancelled_events"]);
            }
        }

        const string rowsSql = """
            SELECT e.event_id, e.title, e.start_datetime, e.status,
                   COUNT(*) FILTER (WHERE p.attendance_status='Registered') AS registered_count,
                   COUNT(*) FILTER (WHERE p.attendance_status='Present') AS present_count,
                   COUNT(*) FILTER (WHERE p.attendance_status='Absent') AS absent_count,
                   COUNT(*) FILTER (WHERE p.attendance_status='Cancelled') AS cancelled_count
            FROM church_events e
            LEFT JOIN event_participants p ON p.event_id=e.event_id
            WHERE (@fromDate IS NULL OR DATE(e.start_datetime) >= @fromDate)
              AND (@toDate IS NULL OR DATE(e.start_datetime) <= @toDate)
            GROUP BY e.event_id, e.title, e.start_datetime, e.status
            ORDER BY e.start_datetime DESC;
            """;
        await using (var command = new NpgsqlCommand(rowsSql, connection))
        {
            command.Parameters.AddWithValue("@fromDate", From.HasValue ? From.Value.Date : DBNull.Value);
            command.Parameters.AddWithValue("@toDate", To.HasValue ? To.Value.Date : DBNull.Value);
            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                var row = new EventReportRow
                {
                    EventId = reader.GetInt32("event_id"),
                    Title = reader.GetString("title"),
                    StartDateTime = reader.GetDateTime("start_datetime"),
                    Status = reader.GetString("status"),
                    Registered = Convert.ToInt32(reader["registered_count"] == DBNull.Value ? 0 : reader["registered_count"]),
                    Present = Convert.ToInt32(reader["present_count"] == DBNull.Value ? 0 : reader["present_count"]),
                    Absent = Convert.ToInt32(reader["absent_count"] == DBNull.Value ? 0 : reader["absent_count"]),
                    Cancelled = Convert.ToInt32(reader["cancelled_count"] == DBNull.Value ? 0 : reader["cancelled_count"])
                };
                Events.Add(row);
                TotalRegistrations += row.Registered + row.Present + row.Absent;
                PresentCount += row.Present;
                AbsentCount += row.Absent;
                CancelledRegistrations += row.Cancelled;
            }
        }
    }
}
