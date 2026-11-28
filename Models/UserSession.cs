namespace AsemaWindowsApp.Models;

public class UserSession
{
    public string UserId { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public bool IsAdminMode { get; set; }
    public string DeviceId { get; set; } = string.Empty;
    public string Platform { get; set; } = "Windows";
    public string AccessToken { get; set; } = string.Empty;
    public bool IsAuthenticated { get; set; }
}
