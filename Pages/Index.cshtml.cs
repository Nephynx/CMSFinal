using Microsoft.AspNetCore.Mvc.RazorPages;
using Npgsql;

namespace ChurchOrganizationSystem.Pages;

public class IndexModel : PageModel
{
    private readonly IConfiguration _configuration;

    public IndexModel(IConfiguration configuration) => _configuration = configuration;

    private string ConnectionString => _configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("DefaultConnection was not found.");

    public int TotalMembers { get; set; }
    public int ActiveMembers { get; set; }
    public int TodayActivities { get; set; }
    public int ActivitiesThisMonth { get; set; }
    public int UpcomingEvents { get; set; }
    public int EventParticipants { get; set; }
    public int AttendanceTotal { get; set; }
    public int AttendancePresent { get; set; }
    public decimal TodayContributions { get; set; }
    public decimal MonthlyContributions { get; set; }
    public double AttendanceRate => AttendanceTotal == 0 ? 0 : Math.Round(AttendancePresent * 100.0 / AttendanceTotal, 1);

    public List<ScheduleItem> UpcomingSchedule { get; set; } = [];
    public List<ChartItem> MembersByGroup { get; set; } = [];
    public List<ChartItem> MembersByType { get; set; } = [];
    public List<ChartItem> ActivitiesByMonth { get; set; } = [];
    public List<ChartItem> AttendanceByMonth { get; set; } = [];
    public List<ChartItem> AttendanceByActivity { get; set; } = [];
    public List<ChartItem> ContributionsByType { get; set; } = [];
    public List<ChartItem> ContributionsByMonth { get; set; } = [];
    public List<ChartItem> EventParticipation { get; set; } = [];

    public class ChartItem
    {
        public string Label { get; set; } = "";
        public decimal Value { get; set; }
        public double WidthPercent { get; set; }
    }

    public class ScheduleItem
    {
        public string Kind { get; set; } = "";
        public string Title { get; set; } = "";
        public DateTime StartsAt { get; set; }
        public string? Location { get; set; }
    }

    public async Task OnGetAsync()
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        const string totalsSql = """
            SELECT
                (SELECT COUNT(*) FROM members) AS total_members,
                (SELECT COUNT(*) FROM members WHERE membership_status='Active') AS active_members,
                (SELECT COUNT(*) FROM church_activities WHERE DATE(start_datetime)=CURRENT_DATE AND status <> 'Cancelled') AS today_activities,
                (SELECT COUNT(*) FROM church_activities WHERE start_datetime >= DATE_TRUNC('month', CURRENT_DATE)::date AND start_datetime < DATE_TRUNC('month', CURRENT_DATE + INTERVAL '1 month')::date AND status <> 'Cancelled') AS activities_this_month,
                (SELECT COUNT(*) FROM church_events WHERE start_datetime >= CURRENT_TIMESTAMP AND status='Scheduled') AS upcoming_events,
                (SELECT COUNT(*) FROM event_participants WHERE attendance_status <> 'Cancelled') AS event_participants,
                (SELECT COUNT(*) FROM activity_attendance WHERE attendance_status IN ('Present','Absent','Late')) AS attendance_total,
                (SELECT COUNT(*) FROM activity_attendance WHERE attendance_status = 'Present') AS attendance_present,
                (SELECT COALESCE(SUM(amount),0) FROM contributions WHERE contribution_date >= CURRENT_DATE AND contribution_date < CURRENT_DATE + INTERVAL '1 day') AS today_contributions,
                (SELECT COALESCE(SUM(amount),0) FROM contributions WHERE contribution_date >= DATE_TRUNC('month', CURRENT_DATE)::date AND contribution_date < DATE_TRUNC('month', CURRENT_DATE + INTERVAL '1 month')::date) AS monthly_contributions;
            """;
        await using (var command = new NpgsqlCommand(totalsSql, connection))
        await using (var reader = await command.ExecuteReaderAsync())
        {
            if (await reader.ReadAsync())
            {
                TotalMembers = Convert.ToInt32(reader["total_members"]);
                ActiveMembers = Convert.ToInt32(reader["active_members"]);
                TodayActivities = Convert.ToInt32(reader["today_activities"]);
                ActivitiesThisMonth = Convert.ToInt32(reader["activities_this_month"]);
                UpcomingEvents = Convert.ToInt32(reader["upcoming_events"]);
                EventParticipants = Convert.ToInt32(reader["event_participants"]);
                AttendanceTotal = Convert.ToInt32(reader["attendance_total"]);
                AttendancePresent = Convert.ToInt32(reader["attendance_present"]);
                TodayContributions = Convert.ToDecimal(reader["today_contributions"]);
                MonthlyContributions = Convert.ToDecimal(reader["monthly_contributions"]);
            }
        }

        const string scheduleSql = """
            SELECT kind, title, starts_at, location FROM (
                SELECT 'Activity' AS kind, title, start_datetime AS starts_at, location
                FROM church_activities
                WHERE start_datetime >= CURRENT_TIMESTAMP AND status IN ('Planned','Scheduled','Ongoing')
                UNION ALL
                SELECT 'Event' AS kind, title, start_datetime AS starts_at, location
                FROM church_events WHERE start_datetime >= CURRENT_TIMESTAMP AND status='Scheduled'
            ) AS schedule
            ORDER BY starts_at LIMIT 8;
            """;
        await using (var scheduleCommand = new NpgsqlCommand(scheduleSql, connection))
        await using (var scheduleReader = await scheduleCommand.ExecuteReaderAsync())
        {
            while (await scheduleReader.ReadAsync())
            {
                UpcomingSchedule.Add(new ScheduleItem
                {
                    Kind = scheduleReader.GetString("kind"),
                    Title = scheduleReader.GetString("title"),
                    StartsAt = scheduleReader.GetDateTime("starts_at"),
                    Location = scheduleReader.IsDBNull(scheduleReader.GetOrdinal("location"))
                        ? null
                        : scheduleReader.GetString("location")
                });
            }
        }

        const string groupsSql = """
            SELECT g.group_name, COUNT(mg.member_id) AS member_count
            FROM church_groups g
            LEFT JOIN member_groups mg ON mg.group_id = g.group_id
            GROUP BY g.group_id, g.group_name
            ORDER BY member_count DESC, g.group_name
            LIMIT 8;
            """;
        await LoadChartAsync(connection, groupsSql, "group_name", "member_count", MembersByGroup);

        const string typesSql = """
            SELECT mt.type_name, COUNT(m.member_id) AS member_count
            FROM member_types mt
            LEFT JOIN members m ON m.member_type_id = mt.member_type_id
            GROUP BY mt.member_type_id, mt.type_name
            ORDER BY member_count DESC, mt.type_name
            LIMIT 8;
            """;
        await LoadChartAsync(connection, typesSql, "type_name", "member_count", MembersByType);

        const string activitiesSql = """
            SELECT CAST(DATE_TRUNC('month', start_datetime)::date AS DATE) AS month_start,
                   COUNT(*) AS activity_count
            FROM church_activities
            WHERE start_datetime >= DATE_TRUNC('month', CURRENT_DATE - INTERVAL '5 months')::date
              AND start_datetime < DATE_TRUNC('month', CURRENT_DATE + INTERVAL '1 month')::date
              AND status <> 'Cancelled'
            GROUP BY month_start
            ORDER BY month_start;
            """;
        await LoadMonthChartAsync(connection, activitiesSql, "activity_count", ActivitiesByMonth);

        const string attendanceSql = """
            SELECT CAST(DATE_TRUNC('month', a.start_datetime)::date AS DATE) AS month_start,
                   COUNT(*) FILTER (WHERE aa.attendance_status = 'Present') AS attended,
                   COUNT(*) FILTER (WHERE aa.attendance_status IN ('Present','Absent','Late')) AS eligible
            FROM activity_attendance aa
            INNER JOIN church_activities a ON a.activity_id = aa.activity_id
            WHERE a.start_datetime >= DATE_TRUNC('month', CURRENT_DATE - INTERVAL '5 months')::date
              AND a.start_datetime < DATE_TRUNC('month', CURRENT_DATE + INTERVAL '1 month')::date
            GROUP BY month_start
            ORDER BY month_start;
            """;
        await LoadAttendanceChartAsync(connection, attendanceSql);

        const string activityAttendanceSql = """
            SELECT a.title,
                   COUNT(*) FILTER (WHERE aa.attendance_status IN ('Present','Late')) AS attended
            FROM church_activities a
            INNER JOIN activity_attendance aa ON aa.activity_id = a.activity_id
            WHERE a.status <> 'Cancelled'
            GROUP BY a.activity_id, a.title, a.start_datetime
            ORDER BY a.start_datetime DESC
            LIMIT 8;
            """;
        await LoadChartAsync(
            connection,
            activityAttendanceSql,
            "title",
            "attended",
            AttendanceByActivity);

        if (User.IsInRole("Admin")
            || User.IsInRole("Finance Officer")
            || User.IsInRole("Management"))
        {
            const string contributionTypesSql = """
                SELECT ct.type_name, COALESCE(SUM(c.amount), 0) AS total_amount
                FROM contribution_types ct
                LEFT JOIN contributions c ON c.contribution_type_id = ct.contribution_type_id
                GROUP BY ct.contribution_type_id, ct.type_name
                ORDER BY total_amount DESC, ct.type_name
                LIMIT 8;
                """;
            await LoadChartAsync(connection, contributionTypesSql, "type_name", "total_amount", ContributionsByType);

            const string contributionsByMonthSql = """
                SELECT CAST(DATE_TRUNC('month', contribution_date)::date AS DATE) AS month_start,
                       COALESCE(SUM(amount), 0) AS total_amount
                FROM contributions
                WHERE contribution_date >= DATE_TRUNC('month', CURRENT_DATE - INTERVAL '5 months')::date
                  AND contribution_date < DATE_TRUNC('month', CURRENT_DATE + INTERVAL '1 month')::date
                GROUP BY month_start
                ORDER BY month_start;
                """;
            await LoadMonthChartAsync(
                connection,
                contributionsByMonthSql,
                "total_amount",
                ContributionsByMonth);
        }

        if (User.IsInRole("Admin") || User.IsInRole("Event Coordinator") || User.IsInRole("Management"))
        {
            const string eventParticipantsSql = """
                SELECT e.title, COUNT(p.participant_id) AS participant_count
                FROM church_events e
                LEFT JOIN event_participants p
                  ON p.event_id = e.event_id AND p.attendance_status <> 'Cancelled'
                GROUP BY e.event_id, e.title, e.start_datetime
                ORDER BY e.start_datetime DESC
                LIMIT 8;
                """;
            await LoadChartAsync(connection, eventParticipantsSql, "title", "participant_count", EventParticipation);
        }

        FillMissingMonths(ActivitiesByMonth);
        FillMissingMonths(AttendanceByMonth);
        FillMissingMonths(ContributionsByMonth);
        NormalizeBars(MembersByGroup);
        NormalizeBars(MembersByType);
        NormalizeBars(ActivitiesByMonth);
        NormalizeBars(AttendanceByMonth);
        NormalizeBars(AttendanceByActivity);
        NormalizeBars(ContributionsByType);
        NormalizeBars(ContributionsByMonth);
        NormalizeBars(EventParticipation);
    }

    private static async Task LoadChartAsync(
        NpgsqlConnection connection,
        string sql,
        string labelColumn,
        string valueColumn,
        List<ChartItem> items)
    {
        await using var command = new NpgsqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            items.Add(new ChartItem
            {
                Label = reader.GetString(labelColumn),
                Value = Convert.ToDecimal(reader[valueColumn])
            });
        }
    }

    private static async Task LoadMonthChartAsync(
        NpgsqlConnection connection,
        string sql,
        string valueColumn,
        List<ChartItem> items)
    {
        await using var command = new NpgsqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            var value = Convert.ToDecimal(reader[valueColumn]);
            items.Add(new ChartItem
            {
                Label = reader.GetDateTime("month_start").ToString("MMM yyyy"),
                Value = value
            });
        }
    }

    private async Task LoadAttendanceChartAsync(NpgsqlConnection connection, string sql)
    {
        await using var command = new NpgsqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            var eligible = Convert.ToInt32(reader["eligible"]);
            var attended = Convert.ToInt32(reader["attended"]);
            AttendanceByMonth.Add(new ChartItem
            {
                Label = reader.GetDateTime("month_start").ToString("MMM yyyy"),
                Value = eligible == 0 ? 0 : Math.Round(attended * 100m / eligible, 1)
            });
        }
    }

    private static void NormalizeBars(List<ChartItem> items)
    {
        var maximum = items.Count == 0 ? 0 : items.Max(item => item.Value);
        foreach (var item in items)
            item.WidthPercent = maximum == 0 ? 0 : (double)(item.Value * 100m / maximum);
    }

    private static void FillMissingMonths(List<ChartItem> items)
    {
        var existingMonths = items.Select(item => item.Label).ToHashSet();
        var currentMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        for (var offset = 5; offset >= 0; offset--)
        {
            var month = currentMonth.AddMonths(-offset);
            var label = month.ToString("MMM yyyy");
            if (!existingMonths.Contains(label))
                items.Add(new ChartItem { Label = label, Value = 0 });
        }

        items.Sort((left, right) =>
            DateTime.ParseExact(left.Label, "MMM yyyy", System.Globalization.CultureInfo.CurrentCulture)
                .CompareTo(DateTime.ParseExact(right.Label, "MMM yyyy", System.Globalization.CultureInfo.CurrentCulture)));
    }
}