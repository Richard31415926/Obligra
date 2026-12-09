using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Obligra.Api.Data;
using Obligra.Api.Domain.Entities;
using Obligra.Api.Domain.Enums;
using Obligra.Api.Security;
using Obligra.Api.Services.Workflows;

namespace Obligra.Api.Controllers;

[ApiController]
[Route("api/workflow-catalog")]
[Authorize(Policy = PermissionCatalog.ContractsWrite)]
public sealed class WorkflowCatalogController(
    ObligraDbContext db, ICurrentUserAccessor currentUser, IAuditService audit) : ControllerBase
{
    public sealed record DraftObligationRequest(
        [Required, StringLength(200)] string Title, [Required, StringLength(4000)] string Description,
        ObligationCategory Category, Guid OwnerUserId, DateOnly DueDate, bool RequiresEvidence,
        [MaxLength(40)] string? Frequency);

    [HttpGet]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var owners = await db.Users.AsNoTracking().Where(x => x.IsActive && x.DeletedAt == null)
            .OrderBy(x => x.FullName).Take(200).Select(x => new { x.Id, Name = x.FullName }).ToArrayAsync(cancellationToken);
        var counterparties = await db.Counterparties.AsNoTracking().Where(x => x.DeletedAt == null)
            .OrderBy(x => x.Name).Take(200).Select(x => new { x.Id, x.Name }).ToArrayAsync(cancellationToken);
        return Ok(new { owners, counterparties });
    }

    [HttpPost("contracts/{contractId:guid}/obligations")]
    [Authorize(Policy = PermissionCatalog.ObligationsAssign)]
    public async Task<IActionResult> AddObligation(Guid contractId, DraftObligationRequest request,
        CancellationToken cancellationToken)
    {
        var contract = await db.Contracts.SingleOrDefaultAsync(x => x.Id == contractId && x.DeletedAt == null, cancellationToken);
        if (contract is null) return NotFound();
        if (contract.Status is not (ContractStatus.Draft or ContractStatus.PendingApproval))
            return Conflict(new { title = "Only draft or pending contracts accept new draft obligations." });
        if (!Enum.IsDefined(request.Category) || request.DueDate < contract.EffectiveDate ||
            request.DueDate > contract.ExpirationDate ||
            request.Frequency is not (null or "" or "Monthly" or "Quarterly" or "Annual") ||
            !await db.Users.AnyAsync(x => x.Id == request.OwnerUserId && x.IsActive && x.DeletedAt == null, cancellationToken))
            return BadRequest(new { title = "Select a valid owner, category and due date within the contract term." });

        var obligation = new Obligation
        {
            ContractId = contractId, Title = request.Title.Trim(), Description = request.Description.Trim(),
            Category = request.Category, OwnerUserId = request.OwnerUserId, DueDate = request.DueDate,
            StartDate = request.DueDate, RequiresEvidence = request.RequiresEvidence, SeverityScore = 5, ImpactScore = 5,
            IsRecurring = !string.IsNullOrEmpty(request.Frequency),
            RecurrenceRule = string.IsNullOrEmpty(request.Frequency) ? null : $"FREQ={request.Frequency.ToUpperInvariant()}"
        };
        // Touch the parent under its concurrency token to serialize against activation.
        db.Entry(contract).Property(x => x.UpdatedAt).IsModified = true;
        db.Obligations.Add(obligation);
        await audit.WriteAsync(currentUser.UserId, AuditActionType.Create, "Obligation", obligation.Id.ToString(),
            new { obligation.ContractId, obligation.Title }, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, new { obligation.Id });
    }
}
