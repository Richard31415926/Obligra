using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Obligra.Api.Data;
using Obligra.Api.DTOs.Common;
using Obligra.Api.DTOs.Notifications;
using Obligra.Api.Security;

namespace Obligra.Api.Controllers;

[ApiController]
[Route("api/notifications")]
[Authorize(Policy = PermissionCatalog.NotificationsRead)]
public sealed class NotificationsController(
    ObligraDbContext dbContext,
    ICurrentUserAccessor currentUserAccessor) : ControllerBase
{
    // Keep the notification feed scoped to the signed-in user.
    [HttpGet]
    public async Task<ActionResult<PagedResponse<NotificationResponse>>> GetMyNotifications(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 30,
        [FromQuery] bool unreadOnly = false,
        CancellationToken cancellationToken = default)
    {
        var userId = currentUserAccessor.UserId
            ?? throw new UnauthorizedAccessException("Authentication required.");

        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 200);

        var notifications = dbContext.Notifications
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .AsQueryable();

        if (unreadOnly)
        {
            notifications = notifications.Where(x => x.IsRead == false);
        }

        var total = await notifications.CountAsync(cancellationToken);
        var items = await notifications
            .OrderByDescending(x => x.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new NotificationResponse
            {
                Id = x.Id,
                Type = x.Type,
                Title = x.Title,
                Message = x.Message,
                ResourceType = x.ResourceType,
                ResourceId = x.ResourceId,
                IsRead = x.IsRead,
                CreatedAt = x.CreatedAt,
                DueAt = x.DueAt
            })
            .ToArrayAsync(cancellationToken);

        return Ok(new PagedResponse<NotificationResponse>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = total
        });
    }

    [HttpPost("{id:guid}/read")]
    [Authorize(Policy = PermissionCatalog.NotificationsWrite)]
    public async Task<IActionResult> MarkRead(Guid id, CancellationToken cancellationToken)
    {
        var userId = currentUserAccessor.UserId
            ?? throw new UnauthorizedAccessException("Authentication required.");

        var notification = await dbContext.Notifications
            .SingleOrDefaultAsync(x => x.Id == id && x.UserId == userId, cancellationToken);

        if (notification is null)
        {
            return NotFound();
        }

        notification.IsRead = true;
        notification.ReadAt = DateTimeOffset.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPost("mark-all-read")]
    [Authorize(Policy = PermissionCatalog.NotificationsWrite)]
    public async Task<IActionResult> MarkAllRead(CancellationToken cancellationToken)
    {
        var userId = currentUserAccessor.UserId
            ?? throw new UnauthorizedAccessException("Authentication required.");

        var notifications = await dbContext.Notifications
            .Where(x => x.UserId == userId && x.IsRead == false)
            .ToListAsync(cancellationToken);

        foreach (var item in notifications)
        {
            item.IsRead = true;
            item.ReadAt = DateTimeOffset.UtcNow;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }
}
