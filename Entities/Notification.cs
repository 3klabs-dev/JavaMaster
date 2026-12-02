namespace JavaMaster.Api.Entities;

/// <summary>
/// One message shown in the bell/notifications page. Notifications belong to
/// the account, so they follow the player to another browser.
/// </summary>
public class Notification
{
    public int Id { get; set; }

    public int UserId { get; set; }
    public User? User { get; set; }

    public string Message { get; set; } = "";
    public string Icon { get; set; } = "🔔";
    public string Type { get; set; } = "general";
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
