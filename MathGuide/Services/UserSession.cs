using System.Security.Cryptography;
using MathGuide.Localization;
using MathGuide.Models;
using SQLite;

namespace MathGuide.Services;

public static class UserSession
{
    private const string CurrentUserIdKey = "current_user_id";
    private static readonly SemaphoreSlim Gate = new(1, 1);
    private static SQLiteAsyncConnection? _database;
    private static UserAccount? _currentUser;

    public static bool IsAuthenticated => _currentUser is not null;
    /// <summary>0 for a guest.</summary>
    public static int UserId => _currentUser?.Id ?? 0;
    /// <summary>Raised after sign-in, sign-out and profile changes.</summary>
    public static event EventHandler? Changed;
    public static string Name => _currentUser?.Name ?? L.T("Profile_Guest");
    public static string Email => _currentUser?.Email ?? string.Empty;
    public static string AvatarPath => File.Exists(_currentUser?.AvatarPath) ? _currentUser.AvatarPath : "avatar.png";

    public static async Task InitializeAsync()
    {
        await Gate.WaitAsync();
        try
        {
            if (_database is null)
            {
                await AppDatabase.Connection.CreateTableAsync<UserAccount>();
                _database = AppDatabase.Connection;
            }

            if (_currentUser is null)
            {
                var id = Preferences.Default.Get(CurrentUserIdKey, 0);
                if (id > 0)
                {
                    _currentUser = await _database.Table<UserAccount>().FirstOrDefaultAsync(user => user.Id == id);
                }
            }
        }
        finally
        {
            Gate.Release();
        }
    }

    public static async Task RegisterAsync(string name, string email, string password)
    {
        await InitializeAsync();
        ValidateCredentials(name, email, password);

        var normalizedEmail = NormalizeEmail(email);
        if (await FindByEmailAsync(normalizedEmail) is not null)
            throw new InvalidOperationException(L.T("Account_Exists"));

        var salt = RandomNumberGenerator.GetBytes(16);
        var user = new UserAccount
        {
            Name = name.Trim(),
            Email = normalizedEmail,
            PasswordSalt = Convert.ToBase64String(salt),
            PasswordHash = HashPassword(password, salt)
        };

        await _database!.InsertAsync(user);
        await SetCurrentUserAsync(user);
    }

    public static async Task SignInAsync(string email, string password)
    {
        await InitializeAsync();
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            throw new ArgumentException(L.T("Account_FillLogin"));

        var user = await FindByEmailAsync(NormalizeEmail(email));
        if (user is null || !VerifyPassword(password, user.PasswordHash, user.PasswordSalt))
            throw new InvalidOperationException(L.T("Account_WrongLogin"));

        await SetCurrentUserAsync(user);
    }

    public static async Task UpdateProfileAsync(string name, string email)
    {
        await InitializeAsync();
        if (_currentUser is null)
            throw new InvalidOperationException(L.T("Account_NotSignedIn"));
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(email))
            throw new ArgumentException(L.T("Account_FillName"));

        var normalizedEmail = NormalizeEmail(email);
        var owner = await FindByEmailAsync(normalizedEmail);
        if (owner is not null && owner.Id != _currentUser.Id)
            throw new InvalidOperationException(L.T("Account_Exists"));

        _currentUser.Name = name.Trim();
        _currentUser.Email = normalizedEmail;
        await _database!.UpdateAsync(_currentUser);
        Changed?.Invoke(null, EventArgs.Empty);
    }

    public static async Task SetAvatarPathAsync(string path)
    {
        await InitializeAsync();
        if (_currentUser is null)
            throw new InvalidOperationException(L.T("Account_NotSignedIn"));

        _currentUser.AvatarPath = path;
        await _database!.UpdateAsync(_currentUser);
        Changed?.Invoke(null, EventArgs.Empty);
    }

    public static async Task SetPasswordAsync(string password)
    {
        await InitializeAsync();
        if (_currentUser is null)
            throw new InvalidOperationException(L.T("Account_NotSignedIn"));
        if (password.Length < 6)
            throw new ArgumentException(L.T("Account_ShortPassword"));

        var salt = RandomNumberGenerator.GetBytes(16);
        _currentUser.PasswordSalt = Convert.ToBase64String(salt);
        _currentUser.PasswordHash = HashPassword(password, salt);
        await _database!.UpdateAsync(_currentUser);
    }

    public static void SignOut()
    {
        _currentUser = null;
        Preferences.Default.Remove(CurrentUserIdKey);
        Changed?.Invoke(null, EventArgs.Empty);
    }

    private static Task SetCurrentUserAsync(UserAccount user)
    {
        _currentUser = user;
        Preferences.Default.Set(CurrentUserIdKey, user.Id);
        Changed?.Invoke(null, EventArgs.Empty);
        return Task.CompletedTask;
    }

    // Compared in memory: SQLite cannot run NormalizeEmail, and older accounts may differ in letter case.
    private static async Task<UserAccount?> FindByEmailAsync(string normalizedEmail)
    {
        var users = await _database!.Table<UserAccount>().ToListAsync();
        return users.FirstOrDefault(user => string.Equals(user.Email, normalizedEmail, StringComparison.OrdinalIgnoreCase));
    }

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    private static void ValidateCredentials(string name, string email, string password)
    {
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(email))
            throw new ArgumentException(L.T("Account_FillName"));
        if (password.Length < 6)
            throw new ArgumentException(L.T("Account_ShortPassword"));
    }

    private static string HashPassword(string password, byte[] salt) =>
        Convert.ToBase64String(Rfc2898DeriveBytes.Pbkdf2(
            password, salt, 120_000, HashAlgorithmName.SHA256, 32));

    private static bool VerifyPassword(string password, string hash, string salt)
    {
        var expected = Convert.FromBase64String(hash);
        var actual = Convert.FromBase64String(HashPassword(password, Convert.FromBase64String(salt)));
        return CryptographicOperations.FixedTimeEquals(expected, actual);
    }
}
