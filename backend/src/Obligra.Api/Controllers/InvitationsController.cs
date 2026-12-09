using System.ComponentModel.DataAnnotations;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Obligra.Api.Data;
using Obligra.Api.Domain.Entities;
using Obligra.Api.Domain.Enums;
using Obligra.Api.Security;
using Obligra.Api.Services.Workflows;

namespace Obligra.Api.Controllers;

[ApiController]
[Route("api/invitations")]
public sealed class InvitationsController(
    ObligraDbContext db,
    AccountInvitation invitations,
    ICurrentUserAccessor currentUser,
    IAuditService audit) : ControllerBase
{
    public sealed record IssueRequest([Required, EmailAddress, MaxLength(250)] string Email,
        [Required, MaxLength(40)] string Role);
    public sealed record AcceptRequest([Required, MaxLength(1024)] string Token,
        [Required, StringLength(100, MinimumLength = 2)] string FullName,
        [Required, StringLength(72, MinimumLength = 14)] string Password);

    [HttpPost]
    [Authorize(Policy = PermissionCatalog.UsersWrite)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Issue(IssueRequest request, CancellationToken cancellationToken)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        if (!AccountInvitation.AllowsRole(request.Role)) return BadRequest();
        if (await db.Users.AnyAsync(x => x.Email == email, cancellationToken)) return Conflict();

        var token = invitations.Issue(email, request.Role, DateTimeOffset.UtcNow);
        await audit.WriteAsync(currentUser.UserId, AuditActionType.Create, "Invitation", email,
            new { request.Role }, cancellationToken);
        return Ok(new { token });
    }

    [AllowAnonymous]
    [HttpPost("accept")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Accept(AcceptRequest request, CancellationToken cancellationToken)
    {
        var grant = invitations.Read(request.Token, DateTimeOffset.UtcNow);
        if (grant is null || Encoding.UTF8.GetByteCount(request.Password) > 72 ||
            request.FullName.Trim().Length < 2)
            return BadRequest(new { title = "Invalid or expired invitation, or invalid account details." });

        if (await db.Users.AnyAsync(x => x.Email == grant.Email, cancellationToken))
            return Conflict(new { title = "Invitation already used." });

        var role = await db.Roles.SingleOrDefaultAsync(x => x.Name == grant.Role, cancellationToken);
        if (role is null) return BadRequest();

        var user = new User
        {
            Email = grant.Email,
            FullName = request.FullName.Trim(),
            Department = "Invited",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password, 12)
        };
        user.UserRoles.Add(new UserRole { UserId = user.Id, RoleId = role.Id });
        db.Users.Add(user);
        try
        {
            // The existing unique email constraint makes acceptance single-use, including concurrent requests.
            await audit.WriteAsync(user.Id, AuditActionType.Create, "User", user.Id.ToString(),
                new { source = "Invitation", grant.Role }, cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return Conflict(new { title = "Invitation already used." });
        }

        return StatusCode(StatusCodes.Status201Created);
    }
}
