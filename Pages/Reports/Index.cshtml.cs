
using Microsoft.AspNetCore.Mvc.RazorPages;
using Npgsql;
using Microsoft.AspNetCore.Mvc;

namespace ChurchOrganizationSystem.Pages.Reports;

public class IndexModel : PageModel
{
    private readonly IConfiguration _configuration;

    public IndexModel(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    private string ConnectionString =>
        _configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException(
            "Connection string 'DefaultConnection' was not found.");

    public int TotalMembers { get; set; }
    public int ActiveMembers { get; set; }
    public int InactiveMembers { get; set; }
    public int TotalCategories { get; set; }
    public int TotalGroups { get; set; }
    public int TotalActivities { get; set; }
    public int ScheduledActivities { get; set; }
    public int CompletedActivities { get; set; }
    public int CancelledActivities { get; set; }
    public int ActivitiesThisMonth { get; set; }
    public int EventsThisMonth { get; set; }
    public int EventParticipantsThisMonth { get; set; }
    public int TotalAttendanceRecords { get; set; }
    public int PresentCount { get; set; }
    public int AbsentCount { get; set; }
    public int LateCount { get; set; }
    public int ExcusedCount { get; set; }
    public decimal TotalContributions { get; set; }
    public int TotalContributionTransactions { get; set; }

    public double AttendanceRate =>
        TotalAttendanceRecords == 0
            ? 0
            : Math.Round(PresentCount * 100.0 / TotalAttendanceRecords, 1);

    public class GroupSummaryRow
    {
        public string GroupName { get; set; } = "";
        public string? LeaderName { get; set; }
        public int MemberCount { get; set; }
    }

    public class ActivitySummaryRow
    {
        public int ActivityId { get; set; }
        public string Title { get; set; } = "";
        public DateTime StartDateTime { get; set; }
        public string Status { get; set; } = "";
        public int PresentCount { get; set; }
        public int AbsentCount { get; set; }
        public int LateCount { get; set; }
    }

    public class ContributionTypeSummaryRow
    {
        public string TypeName { get; set; } = "";
        public int TransactionCount { get; set; }
        public decimal TotalAmount { get; set; }
    }

    public class ContributionDateSummaryRow
    {
        public DateTime ContributionDate { get; set; }
        public int TransactionCount { get; set; }
        public decimal TotalAmount { get; set; }
    }

    public class ContributionMethodSummaryRow
    {
        public string PaymentMethod { get; set; } = "";
        public int TransactionCount { get; set; }
        public decimal TotalAmount { get; set; }
    }

    public class ContributionByMemberRow
    {
        public string MembershipNumber { get; set; } = "";
        public string MemberName { get; set; } = "";
        public int TransactionCount { get; set; }
        public decimal TotalAmount { get; set; }
    }

    public class MonthlyContributionSummaryRow
    {
        public DateTime Month { get; set; }
        public int TransactionCount { get; set; }
        public decimal TotalAmount { get; set; }
    }

    public class MemberTypeSummaryRow
    {
        public string TypeName { get; set; } = "";
        public int MemberCount { get; set; }
    }

    public class NewMemberRow
    {
        public string MembershipNumber { get; set; } = "";
        public string FullName { get; set; } = "";
        public string? MemberType { get; set; }
        public DateTime DateJoined { get; set; }
    }

    [BindProperty(SupportsGet = true)]
    public DateTime? NewMembersFrom { get; set; }

    [BindProperty(SupportsGet = true)]
    public DateTime? NewMembersTo { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? ContributionMemberSearch { get; set; } = "";

    public List<GroupSummaryRow> GroupSummaries { get; set; } = [];
    public List<ActivitySummaryRow> ActivitySummaries { get; set; } = [];
    public List<ContributionTypeSummaryRow> ContributionTypeSummaries { get; set; } = [];
    public List<ContributionDateSummaryRow> ContributionDateSummaries { get; set; } = [];
    public List<ContributionMethodSummaryRow> ContributionMethodSummaries { get; set; } = [];
    public List<ContributionByMemberRow> ContributionByMemberSummaries { get; set; } = [];
    public List<MonthlyContributionSummaryRow> MonthlyContributionSummaries { get; set; } = [];
    public List<MemberTypeSummaryRow> MemberTypeSummaries { get; set; } = [];
    public List<NewMemberRow> NewMembers { get; set; } = [];
    public int NewMemberCount { get; set; }

    public async Task OnGetAsync()
    {
        NewMembersFrom ??= new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        NewMembersTo ??= DateTime.Today;
        if (NewMembersFrom.Value.Date > NewMembersTo.Value.Date)
        {
            ModelState.AddModelError(nameof(NewMembersFrom), "The start date must not be after the end date.");
            return;
        }

        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();

        const string totalsSql = """
            SELECT
                (SELECT COUNT(*) FROM members) AS total_members,
                (SELECT COUNT(*) FROM members
                    WHERE membership_status = 'Active') AS active_members,
                (SELECT COUNT(*) FROM members
                    WHERE membership_status = 'Inactive') AS inactive_members,
                (SELECT COUNT(*) FROM member_categories) AS total_categories,
                (SELECT COUNT(*) FROM church_groups) AS total_groups,
                (SELECT COUNT(*) FROM church_activities) AS total_activities,
                (SELECT COUNT(*) FROM church_activities
                    WHERE status = 'Scheduled') AS scheduled_activities,
                (SELECT COUNT(*) FROM church_activities
                    WHERE status = 'Completed') AS completed_activities,
                (SELECT COUNT(*) FROM church_activities
                    WHERE status = 'Cancelled') AS cancelled_activities,
                (SELECT COUNT(*) FROM activity_attendance
                    WHERE attendance_status IN ('Present','Absent','Late'))
                    AS total_attendance,
                (SELECT COUNT(*) FROM activity_attendance
                    WHERE attendance_status = 'Present') AS present_count,
                (SELECT COUNT(*) FROM activity_attendance
                    WHERE attendance_status = 'Absent') AS absent_count,
                (SELECT COUNT(*) FROM activity_attendance
                    WHERE attendance_status = 'Late') AS late_count,
                (SELECT COUNT(*) FROM activity_attendance
                    WHERE attendance_status = 'Excused') AS excused_count;
            """;

        await using (var command = new NpgsqlCommand(totalsSql, connection))
        await using (var reader = await command.ExecuteReaderAsync())
        {
            if (await reader.ReadAsync())
            {
                TotalMembers = reader.GetInt32("total_members");
                ActiveMembers = reader.GetInt32("active_members");
                InactiveMembers = reader.GetInt32("inactive_members");
                TotalCategories = reader.GetInt32("total_categories");
                TotalGroups = reader.GetInt32("total_groups");
                TotalActivities = reader.GetInt32("total_activities");
                ScheduledActivities = reader.GetInt32("scheduled_activities");
                CompletedActivities = reader.GetInt32("completed_activities");
                CancelledActivities = reader.GetInt32("cancelled_activities");
                TotalAttendanceRecords = reader.GetInt32("total_attendance");
                PresentCount = reader.GetInt32("present_count");
                AbsentCount = reader.GetInt32("absent_count");
                LateCount = reader.GetInt32("late_count");
                ExcusedCount = reader.GetInt32("excused_count");
            }
        }

        const string monthlyOperationsSql = """
            SELECT
                (SELECT COUNT(*) FROM church_activities
                 WHERE start_datetime >= DATE_TRUNC('month', CURRENT_DATE)::date
                   AND start_datetime < DATE_TRUNC('month', CURRENT_DATE + INTERVAL '1 month')::date
                   AND status <> 'Cancelled') AS activities_this_month,
                (SELECT COUNT(*) FROM church_events
                 WHERE start_datetime >= DATE_TRUNC('month', CURRENT_DATE)::date
                   AND start_datetime < DATE_TRUNC('month', CURRENT_DATE + INTERVAL '1 month')::date
                   AND status <> 'Cancelled') AS events_this_month,
                (SELECT COUNT(*) FROM event_participants p
                 INNER JOIN church_events e ON e.event_id = p.event_id
                 WHERE e.start_datetime >= DATE_TRUNC('month', CURRENT_DATE)::date
                   AND e.start_datetime < DATE_TRUNC('month', CURRENT_DATE + INTERVAL '1 month')::date
                   AND e.status <> 'Cancelled'
                   AND p.attendance_status <> 'Cancelled') AS event_participants_this_month;
            """;
        await using (var command = new NpgsqlCommand(monthlyOperationsSql, connection))
        await using (var reader = await command.ExecuteReaderAsync())
        {
            if (await reader.ReadAsync())
            {
                ActivitiesThisMonth = reader.GetInt32("activities_this_month");
                EventsThisMonth = reader.GetInt32("events_this_month");
                EventParticipantsThisMonth = reader.GetInt32("event_participants_this_month");
            }
        }

        const string memberTypesSql = """
            SELECT mt.type_name, COUNT(m.member_id) AS member_count
            FROM member_types mt
            LEFT JOIN members m ON m.member_type_id=mt.member_type_id
            GROUP BY mt.member_type_id, mt.type_name
            ORDER BY mt.type_name;
            """;
        await using (var command = new NpgsqlCommand(memberTypesSql, connection))
        await using (var reader = await command.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
                MemberTypeSummaries.Add(new MemberTypeSummaryRow
                {
                    TypeName = reader.GetString("type_name"),
                    MemberCount = Convert.ToInt32(reader["member_count"])
                });
        }

        const string newMembersSql = """
            SELECT m.membership_number,
                   CONCAT_WS(' ', m.first_name, m.middle_name, m.last_name) AS full_name,
                   mt.type_name, m.date_joined
            FROM members m
            LEFT JOIN member_types mt ON mt.member_type_id = m.member_type_id
            WHERE DATE(m.date_joined) >= @fromDate
              AND DATE(m.date_joined) <= @toDate
            ORDER BY m.date_joined DESC, m.last_name, m.first_name;
            """;
        await using (var command = new NpgsqlCommand(newMembersSql, connection))
        {
            command.Parameters.AddWithValue("@fromDate", NewMembersFrom.Value.Date);
            command.Parameters.AddWithValue("@toDate", NewMembersTo.Value.Date);
            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                NewMembers.Add(new NewMemberRow
                {
                    MembershipNumber = reader.GetString("membership_number"),
                    FullName = reader.GetString("full_name"),
                    MemberType = reader.IsDBNull(reader.GetOrdinal("type_name")) ? null : reader.GetString("type_name"),
                    DateJoined = reader.GetDateTime("date_joined")
                });
            }
        }
        NewMemberCount = NewMembers.Count;

        const string contributionByMemberSql = """
            SELECT m.membership_number,
                   CONCAT_WS(' ', m.first_name, m.middle_name, m.last_name) AS member_name,
                   COUNT(c.contribution_id) AS transaction_count,
                   COALESCE(SUM(c.amount), 0) AS total_amount
            FROM contributions c
            INNER JOIN members m ON m.member_id = c.member_id
            WHERE @search <> ''
              AND (m.membership_number ILIKE @pattern
                   OR CONCAT_WS(' ', m.first_name, m.middle_name, m.last_name) ILIKE @pattern)
            GROUP BY m.member_id, m.membership_number,
                     m.first_name, m.middle_name, m.last_name
            ORDER BY total_amount DESC, m.last_name, m.first_name
            LIMIT 50;
            """;
        await using (var command = new NpgsqlCommand(contributionByMemberSql, connection))
        {
            var search = (ContributionMemberSearch ?? "").Trim();
            command.Parameters.AddWithValue("@search", search);
            command.Parameters.AddWithValue("@pattern", $"%{search}%");
            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                ContributionByMemberSummaries.Add(new ContributionByMemberRow
                {
                    MembershipNumber = reader.GetString("membership_number"),
                    MemberName = reader.GetString("member_name"),
                    TransactionCount = reader.GetInt32("transaction_count"),
                    TotalAmount = reader.GetDecimal("total_amount")
                });
            }
        }

        const string contributionTotalsSql = """
            SELECT
                COUNT(*) AS transaction_count,
                COALESCE(SUM(amount), 0) AS total_amount
            FROM contributions;
            """;

        await using (var command =
            new NpgsqlCommand(contributionTotalsSql, connection))
        await using (var reader = await command.ExecuteReaderAsync())
        {
            if (await reader.ReadAsync())
            {
                TotalContributionTransactions =
                    reader.GetInt32("transaction_count");

                TotalContributions =
                    reader.GetDecimal("total_amount");
            }
        }

        const string contributionTypesSql = """
            SELECT
                ct.type_name,
                COUNT(c.contribution_id) AS transaction_count,
                COALESCE(SUM(c.amount), 0) AS total_amount
            FROM contribution_types ct
            LEFT JOIN contributions c
                ON c.contribution_type_id = ct.contribution_type_id
            GROUP BY ct.contribution_type_id, ct.type_name
            ORDER BY total_amount DESC, ct.type_name;
            """;

        await using (var command =
            new NpgsqlCommand(contributionTypesSql, connection))
        await using (var reader = await command.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                ContributionTypeSummaries.Add(new ContributionTypeSummaryRow
                {
                    TypeName = reader.GetString("type_name"),
                    TransactionCount = Convert.ToInt32(
                        reader["transaction_count"]),
                    TotalAmount = reader.GetDecimal("total_amount")
                });
            }
        }

        const string contributionDatesSql = """
            SELECT
                DATE(contribution_date) AS contribution_day,
                COUNT(*) AS transaction_count,
                COALESCE(SUM(amount), 0) AS total_amount
            FROM contributions
            GROUP BY DATE(contribution_date)
            ORDER BY contribution_day DESC
            LIMIT 10;
            """;

        await using (var command =
            new NpgsqlCommand(contributionDatesSql, connection))
        await using (var reader = await command.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                ContributionDateSummaries.Add(new ContributionDateSummaryRow
                {
                    ContributionDate = reader.GetDateTime("contribution_day"),
                    TransactionCount = Convert.ToInt32(
                        reader["transaction_count"]),
                    TotalAmount = reader.GetDecimal("total_amount")
                });
            }
        }

        const string contributionMethodsSql = """
            SELECT payment_method, COUNT(*) AS transaction_count,
                   COALESCE(SUM(amount),0) AS total_amount
            FROM contributions
            GROUP BY payment_method
            ORDER BY total_amount DESC, payment_method;
            """;
        await using (var command = new NpgsqlCommand(contributionMethodsSql, connection))
        await using (var reader = await command.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
                ContributionMethodSummaries.Add(new ContributionMethodSummaryRow
                {
                    PaymentMethod = reader.GetString("payment_method"),
                    TransactionCount = Convert.ToInt32(reader["transaction_count"]),
                    TotalAmount = reader.GetDecimal("total_amount")
                });
        }

        const string monthlyContributionsSql = """
            SELECT CAST(DATE_TRUNC('month', contribution_date)::date AS DATE) AS month_start,
                   COUNT(*) AS transaction_count, COALESCE(SUM(amount),0) AS total_amount
            FROM contributions
            WHERE contribution_date >= DATE_TRUNC('month', CURRENT_DATE - INTERVAL '11 months')::date
            GROUP BY month_start
            ORDER BY month_start DESC;
            """;
        await using (var command = new NpgsqlCommand(monthlyContributionsSql, connection))
        await using (var reader = await command.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
                MonthlyContributionSummaries.Add(new MonthlyContributionSummaryRow
                {
                    Month = reader.GetDateTime("month_start"),
                    TransactionCount = Convert.ToInt32(reader["transaction_count"]),
                    TotalAmount = reader.GetDecimal("total_amount")
                });
        }

        const string groupsSql = """
            SELECT g.group_name, g.leader_name,
                   COUNT(mg.member_id) AS member_count
            FROM church_groups g
            LEFT JOIN member_groups mg ON mg.group_id = g.group_id
            GROUP BY g.group_id, g.group_name, g.leader_name
            ORDER BY g.group_name;
            """;

        await using (var command = new NpgsqlCommand(groupsSql, connection))
        await using (var reader = await command.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                GroupSummaries.Add(new GroupSummaryRow
                {
                    GroupName = reader.GetString("group_name"),
                    LeaderName = reader.IsDBNull(reader.GetOrdinal("leader_name"))
                        ? null : reader.GetString("leader_name"),
                    MemberCount = reader.GetInt32("member_count")
                });
            }
        }

        const string activitiesSql = """
            SELECT a.activity_id, a.title, a.start_datetime, a.status,
                   COALESCE(SUM(
                       CASE WHEN aa.attendance_status = 'Present'
                       THEN 1 ELSE 0 END), 0) AS present_count,
                   COALESCE(SUM(
                       CASE WHEN aa.attendance_status = 'Absent'
                       THEN 1 ELSE 0 END), 0) AS absent_count
                   ,COALESCE(SUM(
                       CASE WHEN aa.attendance_status = 'Late'
                       THEN 1 ELSE 0 END), 0) AS late_count
            FROM church_activities a
            LEFT JOIN activity_attendance aa
                ON aa.activity_id = a.activity_id
            GROUP BY a.activity_id, a.title, a.start_datetime, a.status
            ORDER BY a.start_datetime DESC
            LIMIT 10;
            """;

        await using (var command = new NpgsqlCommand(activitiesSql, connection))
        await using (var reader = await command.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                ActivitySummaries.Add(new ActivitySummaryRow
                {
                    ActivityId = reader.GetInt32("activity_id"),
                    Title = reader.GetString("title"),
                    StartDateTime = reader.GetDateTime("start_datetime"),
                    Status = reader.GetString("status"),
                    PresentCount = Convert.ToInt32(reader["present_count"]),
                    AbsentCount = Convert.ToInt32(reader["absent_count"])
                    ,
                    LateCount = Convert.ToInt32(reader["late_count"])
                });
            }
        }
    }
}
