using JavaMaster.Api.Data;
using JavaMaster.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JavaMaster.Api.Controllers;

[ApiController]
[Route("api/notifications")]
public class NotificationsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ICurrentUserService _me;

    public NotificationsController(AppDbContext db, ICurrentUserService me)
    {
        _db = db;
        _me = me;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var user = await _me.GetAsync();
        var notifications = await _db.Notifications
            .AsNoTracking()
            .Where(n => n.UserId == user.Id)
            .OrderByDescending(n => n.CreatedAt)
            .Take(50)
            .Select(n => new
            {
                n.Id,
                n.Message,
                n.Icon,
                n.Type,
                n.IsRead,
                n.CreatedAt
            })
            .ToListAsync();

        return Ok(new
        {
            unread = notifications.Count(n => !n.IsRead),
            notifications
        });
    }

    [HttpPost("read")]
    public async Task<IActionResult> MarkAllRead()
    {
        var user = await _me.GetAsync();
        var unread = await _db.Notifications
            .Where(n => n.UserId == user.Id && !n.IsRead)
            .ToListAsync();

        foreach (var notification in unread)
            notification.IsRead = true;

        await _db.SaveChangesAsync();
        return Ok(new { unread = 0 });
    }

    [HttpDelete]
    public async Task<IActionResult> ClearAll()
    {
        var user = await _me.GetAsync();
        var notifications = await _db.Notifications
            .Where(n => n.UserId == user.Id)
            .ToListAsync();

        _db.Notifications.RemoveRange(notifications);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
