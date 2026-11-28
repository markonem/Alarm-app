namespace AsemaWindowsApp.Models;

public class StationItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Title { get; set; } = string.Empty;
    public string Details { get; set; } = string.Empty;
    public string Status { get; set; } = "Odottaa";
    public string UpdatedByDevice { get; set; } = "Windows";
    public DateTime UpdatedAt { get; set; } = DateTime.Now;
}
