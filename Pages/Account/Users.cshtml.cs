using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Hosting;
using Npgsql;
using ChurchOrganizationSystem.Services;

namespace ChurchOrganizationSystem.Pages.Account;

public class UserAccountRow
{
    public int UserId { get; set; }
    public string Username { get; set; } = "";
    public string FullName { get; set; } = "";
    public string Role { get; set; } = "";
    public bool IsActive { get; set; }
    public bool IsBuiltInDemoAccount { get; set; }
}

[Authorize(Policy = "AdminOnly")]
public class UsersModel : PageModel
{
    public static readonly string[] AllowedRoles =
    [
        "Admin", "Membership Officer", "Activity Coordinator",
        "Attendance Officer", "Finance Officer", "Event Coordinator",
        "Management"
    ];

    private readonly IConfiguration _configuration;
    private readonly AuditService _audit;
    private readonly IWebHostEnvironment _environment;

    public UsersModel(
        IConfiguration configuration,
        AuditService audit,
        IWebHostEnvironment environment)
    {
        _configuration = configuration;
        _audit = audit;
        _environment = environment;
    }

    public List<UserAccountRow> Users { get; set; } = [];
    public bool PreserveDemoAccounts =>
        _environment.IsDevelopment()
        || (_environment.IsEnvironment("Demo")
            && _configuration.GetValue<bool>("DemoAccounts:Enabled"));
    [BindProperty] public string FullName { get; set; } = "";
    [BindProperty] public string Username { get; set; } = "";
    [BindProperty] public string Password { get; set; } = "";
    [BindProperty] public string Role { get; set; } = "Membership Officer";

    private string ConnectionString => _configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("DefaultConnection was not found.");

    public async Task OnGetAsync() => await LoadUsersAsync();

    public async Task<IActionResult> OnPostCreateAsync()
    {
        FullName = FullName.Trim();
        Username = Username.Trim();
        var roles = AllowedRoles;

        if (FullName.Length is < 2 or > 150)
            ModelState.AddModelError(nameof(FullName), "Enter a valid full name.");
        if (Username.Length is < 4 or > 50 || Username.Any(char.IsWhiteSpace))
            ModelState.AddModelError(nameof(Username), "Username must be 4–50 characters without spaces.");
        if (Password.Length < 10)
            ModelState.AddModelError(nameof(Password), "Password must be at least 10 characters.");
        if (!roles.Contains(Role))
            ModelState.AddModelError(nameof(Role), "Choose a valid role.");

        if (!ModelState.IsValid)
        {
            await LoadUsersAsync();
            return Page();
        }

        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using (var check = new NpgsqlCommand("SELECT COUNT(*) FROM users WHERE username=@u;", connection))
        {
            check.Parameters.AddWithValue("@u", Username);
            if (Convert.ToInt32(await check.ExecuteScalarAsync()) > 0)
            {
                ModelState.AddModelError(nameof(Username), "Username already exists.");
                await LoadUsersAsync();
                return Page();
            }
        }

        var hash = new PasswordHasher<UsersModel>().HashPassword(this, Password);
        const string sql = """
            INSERT INTO users (username, full_name, password_hash, role, is_active, created_at)
            VALUES (@username, @name, @hash, @role, TRUE, CURRENT_TIMESTAMP)
            RETURNING user_id;
            """;
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("@username", Username);
        command.Parameters.AddWithValue("@name", FullName);
        command.Parameters.AddWithValue("@hash", hash);
        command.Parameters.AddWithValue("@role", Role);
        var userId = Convert.ToInt32(await command.ExecuteScalarAsync());
        await _audit.WriteChangeAsync(
            "User Management",
            "Create User",
            $"Created {Role} account '{Username}'.",
            userId.ToString(),
            null,
            new
            {
                Username,
                FullName,
                Role,
                IsActive = true
            });
        TempData["Message"] = "User account created.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostUpdateRoleAsync(int id, string role)
    {
        var roles = AllowedRoles;
        if (!roles.Contains(role)) return BadRequest("Invalid role.");

        if (id.ToString() == User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
            && role != "Admin")
        {
            TempData["Message"] = "You cannot remove your own administrator role.";
            return RedirectToPage();
        }

        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        string? previousRole;
        await using (var read = new NpgsqlCommand("SELECT role FROM users WHERE user_id=@id;", connection))
        {
            read.Parameters.AddWithValue("@id", id);
            previousRole = Convert.ToString(await read.ExecuteScalarAsync());
            if (previousRole is null)
                return NotFound();
        }
        if (previousRole == role)
            return RedirectToPage();

        const string sql = """
            UPDATE users
            SET role = @role, security_stamp = @securityStamp
            WHERE user_id = @id;
            """;
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("@role", role);
        command.Parameters.AddWithValue("@securityStamp", Guid.NewGuid().ToString("N"));
        command.Parameters.AddWithValue("@id", id);
        await command.ExecuteNonQueryAsync();
        await _audit.WriteChangeAsync(
            "User Management",
            "Change Role",
            $"Changed user ID {id} role to {role}.",
            id.ToString(),
            new { Role = previousRole },
            new { Role = role });
        TempData["Message"] = "User role updated.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostEditAsync(
        int id,
        string editFullName,
        string editUsername,
        string? editPassword)
    {
        ModelState.Remove(nameof(FullName));
        ModelState.Remove(nameof(Username));
        ModelState.Remove(nameof(Password));
        ModelState.Remove(nameof(Role));

        editFullName = editFullName.Trim();
        editUsername = editUsername.Trim();

        if (editFullName.Length is < 2 or > 150)
            ModelState.AddModelError(nameof(editFullName), "Enter a valid full name.");
        if (editUsername.Length is < 4 or > 50 || editUsername.Any(char.IsWhiteSpace))
            ModelState.AddModelError(nameof(editUsername), "Username must be 4–50 characters without spaces.");
        if (!string.IsNullOrEmpty(editPassword) && editPassword.Length < 10)
            ModelState.AddModelError(nameof(editPassword), "Password must be at least 10 characters.");

        if (!ModelState.IsValid)
        {
            await LoadUsersAsync();
            return Page();
        }

        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();

        string previousUsername;
        string previousFullName;
        await using (var read = new NpgsqlCommand(
            "SELECT username, full_name FROM users WHERE user_id=@id;",
            connection))
        {
            read.Parameters.AddWithValue("@id", id);
            await using var reader = await read.ExecuteReaderAsync();
            if (!await reader.ReadAsync())
                return NotFound();
            previousUsername = reader.GetString("username");
            previousFullName = reader.GetString("full_name");
        }

        await using (var check = new NpgsqlCommand(
            "SELECT COUNT(*) FROM users WHERE username=@username AND user_id<>@id;",
            connection))
        {
            check.Parameters.AddWithValue("@username", editUsername);
            check.Parameters.AddWithValue("@id", id);
            if (Convert.ToInt32(await check.ExecuteScalarAsync()) > 0)
            {
                ModelState.AddModelError(nameof(editUsername), "Username already exists.");
                await LoadUsersAsync();
                return Page();
            }
        }

        string? passwordHash = null;
        if (!string.IsNullOrEmpty(editPassword))
        {
            passwordHash = new PasswordHasher<UsersModel>()
                .HashPassword(this, editPassword);
        }

        const string updateSql = """
            UPDATE users
            SET username=@username,
                full_name=@fullName,
                password_hash=COALESCE(@passwordHash, password_hash),
                security_stamp=@securityStamp
            WHERE user_id=@id;
            """;
        await using var update = new NpgsqlCommand(updateSql, connection);
        update.Parameters.AddWithValue("@username", editUsername);
        update.Parameters.AddWithValue("@fullName", editFullName);
        update.Parameters.AddWithValue("@passwordHash",
            (object?)passwordHash ?? DBNull.Value);
        update.Parameters.AddWithValue("@securityStamp", Guid.NewGuid().ToString("N"));
        update.Parameters.AddWithValue("@id", id);
        await update.ExecuteNonQueryAsync();

        await _audit.WriteChangeAsync(
            "User Management",
            "Edit User",
            $"Updated account details for user ID {id}.",
            id.ToString(),
            new
            {
                Username = previousUsername,
                FullName = previousFullName
            },
            new
            {
                Username = editUsername,
                FullName = editFullName,
                PasswordChanged = passwordHash is not null
            });

        TempData["Message"] = passwordHash is null
            ? "Account details updated."
            : "Account details and password updated.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostToggleAsync(int id)
    {
        if (id.ToString() == User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value)
        {
            TempData["Message"] = "You cannot deactivate your own account.";
            return RedirectToPage();
        }

        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        string username;
        bool wasActive;
        await using (var read = new NpgsqlCommand(
            "SELECT username, is_active FROM users WHERE user_id=@id;",
            connection))
        {
            read.Parameters.AddWithValue("@id", id);
            await using var reader = await read.ExecuteReaderAsync();
            if (!await reader.ReadAsync())
                return NotFound();
            username = reader.GetString("username");
            wasActive = reader.GetBoolean("is_active");
        }

        if (PreserveDemoAccounts
            && wasActive
            && LoginModel.IsBuiltInDemoAccount(username))
        {
            TempData["Message"] = "Demo accounts must remain active.";
            return RedirectToPage();
        }

        const string updateSql = """
            UPDATE users
            SET is_active = CASE WHEN is_active THEN FALSE ELSE TRUE END,
                security_stamp = @securityStamp
            WHERE user_id = @id;
            """;
        await using var update = new NpgsqlCommand(updateSql, connection);
        update.Parameters.AddWithValue("@securityStamp", Guid.NewGuid().ToString("N"));
        update.Parameters.AddWithValue("@id", id);
        await update.ExecuteNonQueryAsync();
        await _audit.WriteChangeAsync(
            "User Management",
            "Toggle Account",
            $"Toggled active status for user ID {id}.",
            id.ToString(),
            new { IsActive = wasActive },
            new { IsActive = !wasActive });
        TempData["Message"] = "Account status updated.";
        return RedirectToPage();
    }

    private async Task LoadUsersAsync()
    {
        Users.Clear();
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        const string sql = """
            SELECT user_id, username, full_name, role, is_active
            FROM users ORDER BY username;
            """;
        await using var command = new NpgsqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            var username = reader.GetString("username");
            Users.Add(new UserAccountRow
            {
                UserId = reader.GetInt32("user_id"),
                Username = username,
                FullName = reader.GetString("full_name"),
                Role = reader.GetString("role"),
                IsActive = reader.GetBoolean("is_active"),
                IsBuiltInDemoAccount = LoginModel.IsBuiltInDemoAccount(username)
            });
        }
    }
}
