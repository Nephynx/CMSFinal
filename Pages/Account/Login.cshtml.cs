
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Npgsql;
using ChurchOrganizationSystem.Services;

namespace ChurchOrganizationSystem.Pages.Account;

public class LoginModel : PageModel
{
    private readonly IConfiguration _configuration;
    private readonly AuditService _audit;
    private readonly IWebHostEnvironment _environment;

    public LoginModel(
        IConfiguration configuration,
        AuditService audit,
        IWebHostEnvironment environment)
    {
        _configuration = configuration;
        _audit = audit;
        _environment = environment;
    }

    [BindProperty] public string Username { get; set; } = "";
    [BindProperty] public string Password { get; set; } = "";
    [BindProperty] public bool RememberMe { get; set; }

    public string? ErrorMessage { get; set; }
    public string? DemoPassword { get; set; }

    public List<DemoAccountInfo> DemoAccounts { get; set; } = [];
    public List<LoginAccountInfo> LoginAccounts { get; set; } = [];

    public class DemoAccountInfo
    {
        public string Username { get; set; } = "";
        public string FullName { get; set; } = "";
        public string Role { get; set; } = "";
    }

    public class LoginAccountInfo
    {
        public string Username { get; set; } = "";
        public string Role { get; set; } = "";
        public string? DemoPassword { get; set; }
    }

    private static readonly DemoAccountInfo[] BuiltInDemoAccounts =
    [
        new() { Username = "demo.admin", FullName = "Demo Administrator", Role = "Admin" },
        new() { Username = "demo.membership", FullName = "Demo Membership Officer", Role = "Membership Officer" },
        new() { Username = "demo.activity", FullName = "Demo Activity Coordinator", Role = "Activity Coordinator" },
        new() { Username = "demo.attendance", FullName = "Demo Attendance Officer", Role = "Attendance Officer" },
        new() { Username = "demo.finance", FullName = "Demo Finance Officer", Role = "Finance Officer" },
        new() { Username = "demo.event", FullName = "Demo Event Coordinator", Role = "Event Coordinator" },
        new() { Username = "demo.management", FullName = "Demo Management", Role = "Management" }
    ];

    private bool DemoAccountsEnabled =>
        _environment.IsDevelopment()
        || _configuration.GetValue<bool>("DemoAccounts:Enabled");

    private string ConnectionString =>
        _configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException(
            "ConnectionStrings:DefaultConnection was not found.");

    private bool HasConnectionString =>
        !string.IsNullOrWhiteSpace(
            _configuration.GetConnectionString("DefaultConnection"));

    public async Task<IActionResult> OnGetAsync()
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToPage("/Index");

        if (!HasConnectionString)
        {
            ErrorMessage = "Sign-in is temporarily unavailable. Please try again later.";
            return Page();
        }

        await LoadDemoAccountsAsync();
        await LoadActiveLoginAccountsAsync();

        if (await UserCountAsync() == 0)
            return RedirectToPage("/Account/SetupAdmin");

        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!HasConnectionString)
        {
            ErrorMessage = "Sign-in is temporarily unavailable. Please try again later.";
            return Page();
        }

        await LoadDemoAccountsAsync();
        await LoadActiveLoginAccountsAsync();

        Username = Username.Trim();

        if (string.IsNullOrWhiteSpace(Username)
            || string.IsNullOrWhiteSpace(Password))
        {
            ErrorMessage = "Enter both username and password.";
            return Page();
        }

        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();

        const string sql = """
            SELECT user_id, username, full_name, password_hash,
                   role, security_stamp, is_active
            FROM users
            WHERE username = @username
            LIMIT 1;
            """;

        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("@username", Username);

        await using var reader = await command.ExecuteReaderAsync();

        if (!await reader.ReadAsync() || !reader.GetBoolean("is_active"))
        {
            ErrorMessage = "Invalid username or password.";
            return Page();
        }

        var userId = reader.GetInt32("user_id");
        var username = reader.GetString("username");
        var fullName = reader.IsDBNull(reader.GetOrdinal("full_name"))
            ? username
            : reader.GetString("full_name");

        var hash = reader.GetString("password_hash");
        var role = reader.GetString("role");
        var securityStamp = reader.GetString("security_stamp");

        await reader.DisposeAsync();

        var hasher = new PasswordHasher<LoginModel>();

        var verification = hasher.VerifyHashedPassword(
            this, hash, Password);

        if (verification == PasswordVerificationResult.Failed)
        {
            ErrorMessage = "Invalid username or password.";
            return Page();
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, userId.ToString()),
            new(ClaimTypes.Name, username),
            new("FullName", fullName),
            new(ClaimTypes.Role, role),
            new("SecurityStamp", securityStamp)
        };

        var identity = new ClaimsIdentity(
            claims,
            CookieAuthenticationDefaults.AuthenticationScheme);

        var authProperties = new AuthenticationProperties
        {
            IsPersistent = RememberMe,
            AllowRefresh = true
        };

        if (RememberMe)
            authProperties.ExpiresUtc = DateTimeOffset.UtcNow.AddDays(14);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity),
            authProperties);

        await _audit.WriteAsync(
            "Account",
            "Login",
            $"User '{username}' logged in.");

        return RedirectToPage("/Index");
    }

    private async Task LoadDemoAccountsAsync()
    {
        if (!DemoAccountsEnabled)
            return;

        var configuredPassword = _configuration["DemoAccounts:Password"];

        if (string.IsNullOrWhiteSpace(configuredPassword))
        {
            throw new InvalidOperationException(
                "DemoAccounts:Password must be configured when demo accounts are enabled.");
        }

        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();

        await using var transaction =
            await connection.BeginTransactionAsync();

        var hasher = new PasswordHasher<LoginModel>();

        foreach (var account in BuiltInDemoAccounts)
        {
            var passwordHash = hasher.HashPassword(
                this, configuredPassword);

            const string insertSql = """
                INSERT INTO users
                    (username, full_name, password_hash, role,
                     security_stamp, is_active, created_at)
                VALUES
                    (@username, @fullName, @passwordHash, @role,
                     @securityStamp, TRUE, CURRENT_TIMESTAMP)
                ON CONFLICT (username)
                DO UPDATE SET
                    full_name = EXCLUDED.full_name,
                    role = EXCLUDED.role,
                    is_active = TRUE,
                    security_stamp = CASE
                        WHEN users.is_active IS DISTINCT FROM TRUE
                          OR users.role IS DISTINCT FROM EXCLUDED.role
                        THEN @securityStamp
                        ELSE users.security_stamp
                    END;
                """;

            var newSecurityStamp = Guid.NewGuid().ToString("N");

            await using (var insertCommand =
                new NpgsqlCommand(insertSql, connection, transaction))
            {
                insertCommand.Parameters.AddWithValue(
                    "@username", account.Username);
                insertCommand.Parameters.AddWithValue(
                    "@fullName", account.FullName);
                insertCommand.Parameters.AddWithValue(
                    "@passwordHash", passwordHash);
                insertCommand.Parameters.AddWithValue(
                    "@role", account.Role);
                insertCommand.Parameters.AddWithValue(
                    "@securityStamp", newSecurityStamp);

                await insertCommand.ExecuteNonQueryAsync();
            }

            // Preserve the existing password if it already matches.
            // Reset it only when it differs from the configured demo password.
            const string lookupSql = """
                SELECT password_hash
                FROM users
                WHERE username = @username;
                """;

            string? existingHash;

            await using (var lookupCommand =
                new NpgsqlCommand(lookupSql, connection, transaction))
            {
                lookupCommand.Parameters.AddWithValue(
                    "@username", account.Username);

                existingHash = (string?)await lookupCommand.ExecuteScalarAsync();
            }

            var passwordIsValid = existingHash is not null
                && hasher.VerifyHashedPassword(
                    this, existingHash, configuredPassword)
                    != PasswordVerificationResult.Failed;

            if (!passwordIsValid)
            {
                const string updateSql = """
                    UPDATE users
                    SET password_hash = @passwordHash,
                        security_stamp = @securityStamp
                    WHERE username = @username;
                    """;

                await using var updateCommand =
                    new NpgsqlCommand(updateSql, connection, transaction);

                updateCommand.Parameters.AddWithValue(
                    "@passwordHash", passwordHash);
                updateCommand.Parameters.AddWithValue(
                    "@securityStamp", Guid.NewGuid().ToString("N"));
                updateCommand.Parameters.AddWithValue(
                    "@username", account.Username);

                await updateCommand.ExecuteNonQueryAsync();
            }
        }

        await transaction.CommitAsync();

        DemoAccounts = BuiltInDemoAccounts.ToList();
        DemoPassword = configuredPassword;
    }
    public static bool IsBuiltInDemoAccount(string username) =>
    BuiltInDemoAccounts.Any(account =>
        string.Equals(
            account.Username,
            username,
            StringComparison.OrdinalIgnoreCase));

    private async Task LoadActiveLoginAccountsAsync()
    {
        LoginAccounts.Clear();

        if (!DemoAccountsEnabled)
            return;

        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();

        const string sql = """
            SELECT username, role
            FROM users
            WHERE is_active = TRUE
            ORDER BY username;
            """;

        await using var command = new NpgsqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            var username = reader.GetString("username");

            var demoAccount = DemoAccounts.FirstOrDefault(
                account => string.Equals(
                    account.Username,
                    username,
                    StringComparison.OrdinalIgnoreCase));

            LoginAccounts.Add(new LoginAccountInfo
            {
                Username = username,
                Role = reader.GetString("role"),
                DemoPassword = demoAccount is null
                    ? null
                    : DemoPassword
            });
        }
    }

    private async Task<int> UserCountAsync()
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();

        await using var command =
            new NpgsqlCommand("SELECT COUNT(*) FROM users;", connection);

        return Convert.ToInt32(await command.ExecuteScalarAsync());
    }
}
