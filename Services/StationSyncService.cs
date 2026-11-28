using System.Collections.ObjectModel;
using AsemaWindowsApp.Models;
using Supabase;
using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace AsemaWindowsApp.Services;

[Table("station_items")]
public class StationItemRow : BaseModel
{
    [PrimaryKey("id", false)]
    public string Id { get; set; } = string.Empty;

    [Column("account_phone")]
    public string AccountPhone { get; set; } = string.Empty;

    [Column("title")]
    public string Title { get; set; } = string.Empty;

    [Column("details")]
    public string Details { get; set; } = string.Empty;

    [Column("status")]
    public string Status { get; set; } = "Odottaa";

    [Column("updated_by")]
    public string UpdatedBy { get; set; } = string.Empty;

    [Column("updated_at")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public class StationSyncService
{
    private readonly Client _client;
    public ObservableCollection<StationItem> Items { get; } = new();

    public StationSyncService(string supabaseUrl, string supabaseAnonKey)
    {
        var options = new SupabaseOptions { AutoConnectRealtime = true };
        _client = new Client(supabaseUrl, supabaseAnonKey, options);
    }

    public async Task InitializeAsync()
    {
        await _client.InitializeAsync();
    }

    public async Task LoadItemsAsync(string phoneNumber)
    {
        var response = await _client
            .From<StationItemRow>()
            .Where(x => x.AccountPhone == phoneNumber)
            .Order("updated_at", Supabase.Postgrest.Constants.Ordering.Descending)
            .Get();

        var fresh = response.Models.Select(row => new StationItem
        {
            Id = row.Id,
            Title = row.Title,
            Details = row.Details,
            Status = row.Status,
            UpdatedByDevice = row.UpdatedBy,
            UpdatedAt = row.UpdatedAt.ToLocalTime()
        }).ToList();

        Items.Clear();
        foreach (var item in fresh)
        {
            Items.Add(item);
        }
    }

    public async Task AddItemAsync(string phoneNumber, string title, string details, string actorLabel)
    {
        var row = new StationItemRow
        {
            AccountPhone = phoneNumber,
            Title = title.Trim(),
            Details = details.Trim(),
            Status = "Odottaa",
            UpdatedBy = actorLabel,
            UpdatedAt = DateTime.UtcNow
        };

        var inserted = await _client.From<StationItemRow>().Insert(row);
        if (inserted.Models.FirstOrDefault() is { } created)
        {
            Items.Insert(0, new StationItem
            {
                Id = created.Id,
                Title = created.Title,
                Details = created.Details,
                Status = created.Status,
                UpdatedByDevice = created.UpdatedBy,
                UpdatedAt = created.UpdatedAt.ToLocalTime()
            });
        }
    }

    public async Task UpdateStatusAsync(StationItem item, string newStatus, string actorLabel)
    {
        var nowUtc = DateTime.UtcNow;
        await _client
            .From<StationItemRow>()
            .Where(x => x.Id == item.Id)
            .Set(x => x.Status, newStatus)
            .Set(x => x.UpdatedBy, actorLabel)
            .Set(x => x.UpdatedAt, nowUtc)
            .Update();

        item.Status = newStatus;
        item.UpdatedByDevice = actorLabel;
        item.UpdatedAt = nowUtc.ToLocalTime();
    }

    public async Task RemoveItemAsync(StationItem item)
    {
        await _client
            .From<StationItemRow>()
            .Where(x => x.Id == item.Id)
            .Delete();

        Items.Remove(item);
    }
}
