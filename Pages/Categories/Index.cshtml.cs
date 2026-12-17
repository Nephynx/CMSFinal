
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Npgsql;

namespace ChurchOrganizationSystem.Pages.Categories;

public class IndexModel : PageModel
{
    private readonly IConfiguration _configuration;

    public IndexModel(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public class CategoryRow
    {
        public int CategoryId { get; set; }
        public string CategoryName { get; set; } = "";
        public string? Description { get; set; }
    }

    public class MemberChoice
    {
        public int MemberId { get; set; }
        public string MembershipNumber { get; set; } = "";
        public string FirstName { get; set; } = "";
        public string? MiddleName { get; set; }
        public string LastName { get; set; } = "";
        public bool IsAssigned { get; set; }

        public string FullName =>
            string.Join(" ", new[] { FirstName, MiddleName, LastName }
                .Where(part => !string.IsNullOrWhiteSpace(part)));
    }

    public List<CategoryRow> Categories { get; set; } = new();
    public List<MemberChoice> Members { get; set; } = new();

    public int? SelectedCategoryId { get; set; }
    public int AssignedCount => Members.Count(m => m.IsAssigned);
    public int TotalMemberCount => Members.Count;

    [BindProperty]
    public List<int>? SelectedMemberIds { get; set; } = new();

    [BindProperty]
    public string NewCategoryName { get; set; } = "";

    [BindProperty]
    public string? NewCategoryDescription { get; set; }

    public async Task OnGetAsync(int? categoryId)
    {
        await LoadPageDataAsync(categoryId);
    }

    private async Task LoadPageDataAsync(int? requestedCategoryId)
    {
        string connectionString =
            _configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "The database connection string is missing.");

        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();

        Categories.Clear();

        const string categoriesSql = """
            SELECT category_id, category_name, description
            FROM member_categories
            ORDER BY category_name;
            """;

        await using (var command = new NpgsqlCommand(categoriesSql, connection))
        await using (var reader = await command.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                Categories.Add(new CategoryRow
                {
                    CategoryId = reader.GetInt32("category_id"),
                    CategoryName = reader.GetString("category_name"),
                    Description = reader["description"] as string
                });
            }
        }

        if (Categories.Count == 0)
        {
            SelectedCategoryId = null;
            Members.Clear();
            return;
        }

        int selectedCategoryId =
            requestedCategoryId is int requestedId
            && Categories.Any(c => c.CategoryId == requestedId)
                ? requestedId
                : Categories[0].CategoryId;
        SelectedCategoryId = selectedCategoryId;

        var assignedIds = new HashSet<int>();

        const string assignedSql = """
            SELECT member_id
            FROM member_category_assignments
            WHERE category_id = @categoryId;
            """;

        await using (var command = new NpgsqlCommand(assignedSql, connection))
        {
            command.Parameters.AddWithValue(
                "@categoryId", selectedCategoryId);

            await using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
                assignedIds.Add(reader.GetInt32("member_id"));
        }

        Members.Clear();

        const string membersSql = """
            SELECT member_id, membership_number, first_name,
                   middle_name, last_name
            FROM members
            ORDER BY last_name, first_name, membership_number;
            """;

        await using (var command = new NpgsqlCommand(membersSql, connection))
        await using (var reader = await command.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                int memberId = reader.GetInt32("member_id");

                Members.Add(new MemberChoice
                {
                    MemberId = memberId,
                    MembershipNumber = reader.GetString("membership_number"),
                    FirstName = reader.GetString("first_name"),
                    MiddleName = reader["middle_name"] as string,
                    LastName = reader.GetString("last_name"),
                    IsAssigned = assignedIds.Contains(memberId)
                });
            }
        }
    }

    public async Task<IActionResult> OnPostCreateCategoryAsync(int? categoryId)
    {
        string name = (NewCategoryName ?? "").Trim();
        string? description = string.IsNullOrWhiteSpace(NewCategoryDescription)
            ? null
            : NewCategoryDescription.Trim();

        if (string.IsNullOrWhiteSpace(name) || name.Length > 100)
        {
            TempData["CategoryError"] =
                "Enter a category name between 1 and 100 characters.";
            return RedirectToPage("/Categories/Index",
                new { categoryId });
        }

        if (description?.Length > 255)
        {
            TempData["CategoryError"] =
                "The description cannot exceed 255 characters.";
            return RedirectToPage("/Categories/Index",
                new { categoryId });
        }

        string connectionString =
            _configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "The database connection string is missing.");

        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();

        const string sql = """
            INSERT INTO member_categories (category_name, description)
            VALUES (@name, @description)
            RETURNING category_id;
            """;

        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("@name", name);
        command.Parameters.AddWithValue(
            "@description", (object?)description ?? DBNull.Value);

        try
        {
            int newCategoryId = Convert.ToInt32(await command.ExecuteScalarAsync());

            TempData["CategoryMessage"] = "Category created successfully.";

            return RedirectToPage("/Categories/Index",
                new { categoryId = newCategoryId });
        }
        catch (PostgresException ex) when (ex.SqlState == "23505")
        {
            TempData["CategoryError"] =
                "That category name already exists.";

            return RedirectToPage("/Categories/Index",
                new { categoryId });
        }
    }

    public async Task<IActionResult> OnPostSaveAssignmentsAsync(int categoryId)
    {
        string connectionString =
            _configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "The database connection string is missing.");

        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();

        const string categorySql = """
            SELECT COUNT(*)
            FROM member_categories
            WHERE category_id = @categoryId;
            """;

        await using (var checkCommand =
            new NpgsqlCommand(categorySql, connection))
        {
            checkCommand.Parameters.AddWithValue("@categoryId", categoryId);

            if (Convert.ToInt32(await checkCommand.ExecuteScalarAsync()) == 0)
                return NotFound();
        }

        await using var transaction =
            await connection.BeginTransactionAsync();

        try
        {
            const string deleteSql = """
                DELETE FROM member_category_assignments
                WHERE category_id = @categoryId;
                """;

            await using (var deleteCommand =
                new NpgsqlCommand(deleteSql, connection, transaction))
            {
                deleteCommand.Parameters.AddWithValue(
                    "@categoryId", categoryId);

                await deleteCommand.ExecuteNonQueryAsync();
            }

            const string insertSql = """
                INSERT INTO member_category_assignments
                    (member_id, category_id)
                SELECT member_id, @categoryId
                FROM members
                WHERE member_id = @memberId;
                """;

            int savedCount = 0;

            foreach (int memberId in
                (SelectedMemberIds ?? new List<int>()).Distinct())
            {
                await using var insertCommand =
                    new NpgsqlCommand(insertSql, connection, transaction);

                insertCommand.Parameters.AddWithValue("@memberId", memberId);
                insertCommand.Parameters.AddWithValue("@categoryId", categoryId);

                savedCount += await insertCommand.ExecuteNonQueryAsync();
            }

            await transaction.CommitAsync();

            TempData["CategoryMessage"] =
                $"Assignments saved successfully. {savedCount} member(s) assigned.";

            return RedirectToPage("/Categories/Index",
                new { categoryId });
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }
}
