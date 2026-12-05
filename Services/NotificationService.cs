using JavaMaster.Api.Data;
using JavaMaster.Api.Entities;

namespace JavaMaster.Api.Services;

public static class NotificationService
{
    public static void Add(AppDbContext db, int userId, string message, string icon, string type)
    {
        db.Notifications.Add(new Notification
        {
            UserId = userId,
            Message = message,
            Icon = icon,
            Type = type
        });
    }
}
