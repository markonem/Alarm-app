using System.IO;
using System.Text.Json;
using AsemaWindowsApp.Models;

namespace AsemaWindowsApp.Services;

public class AuthService
{
    private const string AdminPassword = "efbk1871";
    private readonly string _deviceIdFilePath;
    private string? _pendingPhone;
    private string? _expectedDemoCode;

    public UserSession? CurrentSession { get; private set; }
    public bool IsAdminEnabled { get; private set; }

    public AuthService()
    {
        var appDataDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "AsemaWindowsApp");
        Directory.CreateDirectory(appDataDir);
        _deviceIdFilePath = Path.Combine(appDataDir, "device_id.txt");
    }

    public bool TrySetAdminMode(bool enable, string? password)
    {
        if (password != AdminPassword)
            return false;

        IsAdminEnabled = enable;
        if (CurrentSession != null)
            CurrentSession.IsAdminMode = enable;

        return true;
    }

    public string GetOrCreateDeviceId()
    {
        if (File.Exists(_deviceIdFilePath))
        {
            var existing = File.ReadAllText(_deviceIdFilePath).Trim();
            if (!string.IsNullOrEmpty(existing))
                return existing;
        }

        var newId = $"win-{Guid.NewGuid():N}";
        File.WriteAllText(_deviceIdFilePath, newId);
        return newId;
    }

    public static string NormalizePhoneNumber(string rawPhone)
    {
        var digits = new string(rawPhone.Where(char.IsDigit).ToArray());
        if (rawPhone.Trim().StartsWith("+"))
            return "+" + digits;

        if (digits.StartsWith("0"))
            return "+358" + digits[1..];

        return "+" + digits;
    }

    public Task<(bool Success, string Message)> RequestVerificationCodeAsync(string rawPhone)
    {
        var normalized = NormalizePhoneNumber(rawPhone);
        if (normalized.Length < 8)
            return Task.FromResult((false, "Syötä kelvollinen puhelinnumero."));

        _pendingPhone = normalized;
        _expectedDemoCode = Random.Shared.Next(100000, 999999).ToString();

        return Task.FromResult((true,
            $"Vahvistuskoodi lähetetty numeroon {normalized}. (Testikoodi: {_expectedDemoCode})"));
    }

    public Task<(bool Success, string Message, UserSession? Session)> VerifyCodeAndLoginAsync(string code)
    {
        if (string.IsNullOrWhiteSpace(_pendingPhone))
            return Task.FromResult((false, "Pyydä ensin vahvistuskoodi puhelinnumerolla.", (UserSession?)null));

        if (code.Trim() != _expectedDemoCode)
            return Task.FromResult((false, "Virheellinen vahvistuskoodi.", (UserSession?)null));

        var deviceId = GetOrCreateDeviceId();

        CurrentSession = new UserSession
        {
            UserId = $"user_{_pendingPhone.TrimStart('+')}",
            PhoneNumber = _pendingPhone,
            IsAdminMode = IsAdminEnabled,
            DeviceId = deviceId,
            Platform = "Windows",
            AccessToken = Convert.ToBase64String(JsonSerializer.SerializeToUtf8Bytes(new
            {
                phone = _pendingPhone,
                admin = IsAdminEnabled,
                device = deviceId,
                issuedAt = DateTime.UtcNow
            })),
            IsAuthenticated = true
        };

        return Task.FromResult((true,
            $"Kirjauduttu numerolla {_pendingPhone}.",
            (UserSession?)CurrentSession));
    }

    public void Logout()
    {
        CurrentSession = null;
        IsAdminEnabled = false;
        _pendingPhone = null;
        _expectedDemoCode = null;
    }
}
