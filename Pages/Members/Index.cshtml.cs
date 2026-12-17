
using Microsoft.AspNetCore.Mvc.RazorPages;
using Npgsql;

namespace ChurchOrganizationSystem.Pages.Members;
public class IndexModel : PageModel
{
    private readonly IConfiguration _configuration;

    public IndexModel(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public List<MemberRow> Members { get; set; } = new();
    [Microsoft.AspNetCore.Mvc.BindProperty(SupportsGet = true)]
    public string SearchTerm { get; set; } = "";
    [Microsoft.AspNetCore.Mvc.BindProperty(SupportsGet = true)]
    public string StatusFilter { get; set; } = "";
    public string? ErrorMessage { get; set; }

    public async Task OnGetAsync()
    {
        try
        {
            string connectionString =
                _configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException(
                    "The database connection string is missing.");

            await using var connection =
                new NpgsqlConnection(connectionString);

            await connection.OpenAsync();

            const string sql = """
                  SELECT m.member_id, m.membership_number,
                       first_name, middle_name, last_name,
                       contact_number, email, address,
                      date_joined, membership_status, mt.type_name AS member_type_name
                  FROM members m
                  LEFT JOIN member_types mt ON mt.member_type_id = m.member_type_id
                  WHERE (@search = '' OR membership_number ILIKE @search
                     OR contact_number ILIKE @search
                     OR middle_name ILIKE @search
                     OR CONCAT_WS(' ', first_name, middle_name, last_name) ILIKE @search)
                    AND (@status = '' OR membership_status = @status)
                  ORDER BY membership_number, member_id;
                """;

            await using var command = new NpgsqlCommand(sql, connection);

            command.Parameters.AddWithValue(
                "@search",
                $"%{SearchTerm.Trim()}%"
            );
            command.Parameters.AddWithValue("@status", StatusFilter);

            await using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                Members.Add(new MemberRow
                {
                    MemberId = reader.GetInt32("member_id"),
                    MembershipNumber = reader.GetString("membership_number"),
                    MemberTypeName = reader.IsDBNull(reader.GetOrdinal("member_type_name"))
                        ? null : reader.GetString("member_type_name"),
                    FirstName = reader.GetString("first_name"),
                    MiddleName = reader["middle_name"] as string,
                    LastName = reader.GetString("last_name"),
                    ContactNumber = reader["contact_number"] as string,
                    Email = reader["email"] as string,
                    Address = reader["address"] as string,
                    DateJoined = reader.GetDateTime("date_joined"),
                    MembershipStatus = reader.GetString("membership_status")
                });
            }
        }
        catch (Exception)
        {
            ErrorMessage =
                "Could not load members. Check your MySQL server, " +
                "connection settings, and database table.";
        }
    }
}
