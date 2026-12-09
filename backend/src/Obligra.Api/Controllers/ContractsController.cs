using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Obligra.Api.Data;
using Obligra.Api.Domain.Entities;
using Obligra.Api.Domain.Enums;
using Obligra.Api.DTOs.Common;
using Obligra.Api.DTOs.Contracts;
using Obligra.Api.Security;
using Obligra.Api.Services.Messaging;
using Obligra.Api.Services.Workflows;

namespace Obligra.Api.Controllers;

[ApiController]
[Route("api/contracts")]
[Authorize(Policy = PermissionCatalog.ContractsRead)]
public sealed class ContractsController(
    ObligraDbContext dbContext,
    ICurrentUserAccessor currentUserAccessor,
    IObligationWorkflowService obligationWorkflowService,
    IAuditService auditService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResponse<ContractListItemResponse>>> GetContracts(
        [FromQuery] ContractListQuery query,
        CancellationToken cancellationToken)
    {
        // Keep filters in the EF query so PostgreSQL applies them before pagination.
        var contracts = dbContext.Contracts
            .AsNoTracking()
            .Where(x => x.DeletedAt == null)
            .Include(x => x.Counterparty)
            .Include(x => x.OwnerUser)
            .Include(x => x.Obligations)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim().ToLowerInvariant();
            contracts = contracts.Where(x =>
                x.Title.ToLower().Contains(search) ||
                x.ContractNumber.ToLower().Contains(search) ||
                x.Counterparty.Name.ToLower().Contains(search));
        }

        if (query.Status.HasValue)
        {
            contracts = contracts.Where(x => x.Status == query.Status.Value);
        }

        if (query.RiskTier.HasValue)
        {
            contracts = contracts.Where(x => x.RiskTier == query.RiskTier.Value);
        }

        if (query.OwnerUserId.HasValue)
        {
            contracts = contracts.Where(x => x.OwnerUserId == query.OwnerUserId.Value);
        }

        if (query.CounterpartyId.HasValue)
        {
            contracts = contracts.Where(x => x.CounterpartyId == query.CounterpartyId.Value);
        }

        if (query.ExpiringAfter.HasValue)
        {
            contracts = contracts.Where(x => x.ExpirationDate >= query.ExpiringAfter.Value);
        }

        if (query.ExpiringBefore.HasValue)
        {
            contracts = contracts.Where(x => x.ExpirationDate <= query.ExpiringBefore.Value);
        }

        contracts = (query.SortBy?.ToLowerInvariant(), query.SortDirection?.ToLowerInvariant()) switch
        {
            ("title", "asc") => contracts.OrderBy(x => x.Title),
            ("title", _) => contracts.OrderByDescending(x => x.Title),
            ("expirationdate", "asc") => contracts.OrderBy(x => x.ExpirationDate),
            ("expirationdate", _) => contracts.OrderByDescending(x => x.ExpirationDate),
            ("risktier", "asc") => contracts.OrderBy(x => x.RiskTier),
            ("risktier", _) => contracts.OrderByDescending(x => x.RiskTier),
            _ => contracts.OrderByDescending(x => x.UpdatedAt)
        };

        var total = await contracts.CountAsync(cancellationToken);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        // Project the list DTO here; the detail route serves the larger contract record.
        var items = await contracts
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(x => new ContractListItemResponse
            {
                Id = x.Id,
                ContractNumber = x.ContractNumber,
                Title = x.Title,
                CounterpartyName = x.Counterparty.Name,
                ContractType = x.ContractType,
                Status = x.Status,
                RiskTier = x.RiskTier,
                EffectiveDate = x.EffectiveDate,
                ExpirationDate = x.ExpirationDate,
                OwnerName = x.OwnerUser.FullName,
                OpenObligations = x.Obligations.Count(o => o.Status != ObligationStatus.Satisfied && o.Status != ObligationStatus.Closed),
                OverdueObligations = x.Obligations.Count(o => o.DueDate < today && o.Status != ObligationStatus.Satisfied),
                UpdatedAt = x.UpdatedAt
            })
            .ToArrayAsync(cancellationToken);

        return Ok(new PagedResponse<ContractListItemResponse>
        {
            Items = items,
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = total
        });
    }

    [HttpGet("export")]
    public async Task<IActionResult> ExportContracts([FromQuery] ContractListQuery query, CancellationToken cancellationToken)
    {
        query.Page = 1;
        query.PageSize = 5000;
        var result = await GetContracts(query, cancellationToken);
        var payload = (result.Result as OkObjectResult)?.Value as PagedResponse<ContractListItemResponse>;

        var csv = new StringBuilder();
        csv.AppendLine("ContractNumber,Title,Counterparty,Status,RiskTier,EffectiveDate,ExpirationDate,Owner,OpenObligations,OverdueObligations");

        foreach (var item in payload?.Items ?? Array.Empty<ContractListItemResponse>())
        {
            csv.AppendLine(string.Join(",",
                Escape(item.ContractNumber),
                Escape(item.Title),
                Escape(item.CounterpartyName),
                item.Status,
                item.RiskTier,
                item.EffectiveDate,
                item.ExpirationDate,
                Escape(item.OwnerName),
                item.OpenObligations,
                item.OverdueObligations));
        }

        return File(Encoding.UTF8.GetBytes(csv.ToString()), "text/csv", "contracts-export.csv");
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ContractDetailResponse>> GetContract(Guid id, CancellationToken cancellationToken)
    {
        var contract = await dbContext.Contracts
            .AsNoTracking()
            .Include(x => x.Counterparty)
            .Include(x => x.OwnerUser)
            .Include(x => x.ContractTags)
                .ThenInclude(x => x.Tag)
            .Include(x => x.Versions)
            .Include(x => x.Documents)
            .Include(x => x.Obligations)
                .ThenInclude(x => x.OwnerUser)
            .Include(x => x.ServiceCreditEvents)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (contract is null)
        {
            return NotFound();
        }

        var obligationIds = contract.Obligations.Select(x => x.Id.ToString()).ToArray();
        var timeline = await dbContext.AuditLogs
            .AsNoTracking()
            .Include(x => x.ActorUser)
            .Where(x =>
                (x.TargetResourceType == "Contract" && x.TargetResourceId == id.ToString()) ||
                (x.TargetResourceType == "Obligation" && obligationIds.Contains(x.TargetResourceId)))
            .OrderByDescending(x => x.OccurredAt)
            .Take(80)
            .Select(x => new ContractTimelineItemDto
            {
                Timestamp = x.OccurredAt,
                Type = x.ActionType.ToString(),
                ActorName = x.ActorUser != null ? x.ActorUser.FullName : "System",
                Description = x.MetadataJson
            })
            .ToArrayAsync(cancellationToken);

        var response = new ContractDetailResponse
        {
            Id = contract.Id,
            ContractNumber = contract.ContractNumber,
            Title = contract.Title,
            ContractType = contract.ContractType,
            Status = contract.Status,
            RiskTier = contract.RiskTier,
            CounterpartyName = contract.Counterparty.Name,
            OwnerUserId = contract.OwnerUserId,
            GoverningRegion = contract.GoverningRegion,
            EffectiveDate = contract.EffectiveDate,
            ExpirationDate = contract.ExpirationDate,
            AutoRenew = contract.AutoRenew,
            NoticePeriodDays = contract.NoticePeriodDays,
            RenewalTerms = contract.RenewalTerms,
            OwnerName = contract.OwnerUser.FullName,
            Summary = contract.Summary,
            RenewalRiskNotes = contract.RenewalRiskNotes,
            Tags = contract.ContractTags
                .Select(x => new ContractTagDto
                {
                    Name = x.Tag.Name,
                    Category = x.Tag.Category,
                    ColorHex = x.Tag.ColorHex
                })
                .ToArray(),
            Versions = contract.Versions
                .OrderByDescending(x => x.VersionNumber)
                .Select(x => new ContractVersionDto
                {
                    VersionNumber = x.VersionNumber,
                    IsCurrent = x.IsCurrent,
                    ChangeSummary = x.ChangeSummary,
                    CreatedAt = x.CreatedAt
                })
                .ToArray(),
            Documents = contract.Documents
                .OrderByDescending(x => x.UploadedAt)
                .Select(x => new ContractDocumentDto
                {
                    Id = x.Id,
                    FileName = x.FileName,
                    DocumentType = x.DocumentType,
                    MimeType = x.MimeType,
                    UploadedAt = x.UploadedAt
                })
                .ToArray(),
            Timeline = timeline,
            Obligations = contract.Obligations
                .OrderBy(x => x.DueDate)
                .Select(x => new ContractLinkedObligationDto
                {
                    Id = x.Id,
                    Title = x.Title,
                    Status = x.Status,
                    DueDate = x.DueDate,
                    OwnerName = x.OwnerUser.FullName
                })
                .ToArray(),
            ServiceCreditEvents = contract.ServiceCreditEvents
                .OrderByDescending(x => x.EventDate)
                .Select(x => new ContractServiceCreditDto
                {
                    Id = x.Id,
                    EventDate = x.EventDate,
                    Amount = x.Amount,
                    IsBreachExposure = x.IsBreachExposure,
                    Severity = x.Severity,
                    Description = x.Description
                })
                .ToArray()
        };

        return Ok(response);
    }

    [HttpPost]
    [Authorize(Policy = PermissionCatalog.ContractsWrite)]
    public async Task<ActionResult<object>> Create(
        [FromBody] CreateContractRequest request,
        CancellationToken cancellationToken)
    {
        if (!await dbContext.Counterparties.AnyAsync(x => x.Id == request.CounterpartyId && x.DeletedAt == null, cancellationToken) ||
            !await dbContext.Users.AnyAsync(x => x.Id == request.OwnerUserId && x.IsActive && x.DeletedAt == null, cancellationToken))
            return BadRequest(new { title = "Select an existing counterparty and active owner." });
        if (await dbContext.Contracts.AnyAsync(x => x.ContractNumber == request.ContractNumber, cancellationToken))
            return Conflict(new { title = "This contract number already exists." });
        var contract = new Contract
        {
            Title = request.Title,
            ContractNumber = request.ContractNumber,
            ContractType = request.ContractType,
            CounterpartyId = request.CounterpartyId,
            EffectiveDate = request.EffectiveDate,
            ExpirationDate = request.ExpirationDate,
            RenewalTerms = request.RenewalTerms,
            GoverningRegion = request.GoverningRegion,
            Status = ContractStatus.Draft,
            RiskTier = request.RiskTier,
            OwnerUserId = request.OwnerUserId,
            AutoRenew = request.AutoRenew,
            NoticePeriodDays = request.NoticePeriodDays,
            Summary = request.Summary
        };

        dbContext.Contracts.Add(contract);

        dbContext.ContractVersions.Add(new ContractVersion
        {
            ContractId = contract.Id,
            VersionNumber = 1,
            IsCurrent = true,
            ChangeSummary = "Initial draft created.",
            SnapshotJson = "{}"
        });

        dbContext.EnqueueIntegrationEvent(
            IntegrationEventTypes.ContractCreated,
            "Contract",
            contract.Id,
            new
            {
                contract.Id,
                contract.ContractNumber,
                contract.Title,
                contract.CounterpartyId,
                contract.OwnerUserId,
                contract.RiskTier
            });

        await dbContext.SaveChangesAsync(cancellationToken);

        await auditService.WriteAsync(
            currentUserAccessor.UserId,
            AuditActionType.Create,
            "Contract",
            contract.Id.ToString(),
            new { contract.ContractNumber, contract.Title },
            cancellationToken);

        return CreatedAtAction(nameof(GetContract), new { id = contract.Id }, new { contract.Id });
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = PermissionCatalog.ContractsWrite)]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateContractRequest request,
        CancellationToken cancellationToken)
    {
        var contract = await dbContext.Contracts.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (contract is null)
        {
            return NotFound();
        }

        if (contract.Status != ContractStatus.Active && request.Status == ContractStatus.Active)
            return BadRequest(new { title = "Use the activation workflow to activate a contract." });
        if (request.EffectiveDate >= request.ExpirationDate || string.IsNullOrWhiteSpace(request.Title) ||
            !await dbContext.Users.AnyAsync(x => x.Id == request.OwnerUserId && x.IsActive, cancellationToken))
            return BadRequest(new { title = "A title, valid date range and active owner are required." });

        contract.Title = request.Title;
        contract.Status = request.Status;
        contract.RiskTier = request.RiskTier;
        contract.EffectiveDate = request.EffectiveDate;
        contract.ExpirationDate = request.ExpirationDate;
        contract.RenewalTerms = request.RenewalTerms;
        contract.GoverningRegion = request.GoverningRegion;
        contract.OwnerUserId = request.OwnerUserId;
        contract.AutoRenew = request.AutoRenew;
        contract.NoticePeriodDays = request.NoticePeriodDays;
        contract.Summary = request.Summary;
        contract.RenewalRiskNotes = request.RenewalRiskNotes;

        dbContext.EnqueueIntegrationEvent(
            IntegrationEventTypes.ContractUpdated,
            "Contract",
            contract.Id,
            new
            {
                contract.Id,
                contract.ContractNumber,
                contract.Status,
                contract.RiskTier,
                contract.OwnerUserId,
                UpdatedByUserId = currentUserAccessor.UserId
            });

        await dbContext.SaveChangesAsync(cancellationToken);

        await auditService.WriteAsync(
            currentUserAccessor.UserId,
            AuditActionType.Update,
            "Contract",
            contract.Id.ToString(),
            request,
            cancellationToken);

        return NoContent();
    }

    [HttpPost("{id:guid}/activate")]
    [Authorize(Policy = PermissionCatalog.ContractsActivate)]
    public async Task<IActionResult> Activate(
        Guid id,
        [FromBody] ActivateContractRequest request,
        CancellationToken cancellationToken)
    {
        var actor = currentUserAccessor.UserId
            ?? throw new UnauthorizedAccessException("Authentication required.");

        await obligationWorkflowService.ActivateContractAsync(id, actor, request.ApprovalNotes, cancellationToken);
        return NoContent();
    }

    private static string Escape(string value)
    {
        if (value.TrimStart().FirstOrDefault() is '=' or '+' or '-' or '@')
            value = "'" + value;
        var escaped = value.Replace("\"", "\"\"");
        return $"\"{escaped}\"";
    }
}
