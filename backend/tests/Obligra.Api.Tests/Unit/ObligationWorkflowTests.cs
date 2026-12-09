using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Obligra.Api.Domain.Entities;
using Obligra.Api.Domain.Enums;
using Obligra.Api.DTOs.Evidence;
using Obligra.Api.DTOs.Exceptions;
using Obligra.Api.DTOs.Obligations;
using Obligra.Api.Services.Workflows;

namespace Obligra.Api.Tests.Unit;

// Exercise server-side workflow rules without depending on the browser.
public sealed class ObligationWorkflowTests
{
    [Fact]
    public async Task ActivateContract_ShouldActivateDraftContractAndObligations()
    {
        var dbName = nameof(ActivateContract_ShouldActivateDraftContractAndObligations);
        Guid contractId;
        Guid actorUserId;

        await using (var seedDb = TestHelpers.BuildDbContext(dbName))
        {
            var user = new User { FullName = "Owner", Email = "owner@test.com", Department = "Ops", PasswordHash = "hash" };
            var counterparty = new Counterparty { Name = "Counterparty", Type = CounterpartyType.Vendor, Region = "US", RiskRating = "Medium" };
            seedDb.Users.Add(user);
            seedDb.Counterparties.Add(counterparty);

            var contract = new Contract
            {
                Title = "Contract",
                ContractNumber = "C-1",
                ContractType = ContractType.MasterServiceAgreement,
                Counterparty = counterparty,
                EffectiveDate = new DateOnly(2025, 1, 1),
                ExpirationDate = new DateOnly(2026, 1, 1),
                RenewalTerms = "Annual",
                GoverningRegion = "US",
                Status = ContractStatus.Draft,
                OwnerUser = user,
                OwnerUserId = user.Id,
                CounterpartyId = counterparty.Id
            };

            contract.Obligations.Add(new Obligation
            {
                Title = "Monthly report",
                Description = "desc",
                Category = ObligationCategory.Reporting,
                Status = ObligationStatus.Draft,
                OwnerUser = user,
                OwnerUserId = user.Id,
                RequiresEvidence = true,
                IsRecurring = true,
                RecurrenceRule = "FREQ=MONTHLY",
                DueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(5))
            });

            seedDb.Contracts.Add(contract);
            await seedDb.SaveChangesAsync();

            contractId = contract.Id;
            actorUserId = user.Id;
        }

        await using var db = TestHelpers.BuildDbContext(dbName);
        var audit = TestHelpers.BuildAuditService(db);
        var service = new ObligationWorkflowService(db, audit);

        await service.ActivateContractAsync(contractId, actorUserId, "approved", CancellationToken.None);

        var activated = await db.Contracts
            .Include(x => x.Obligations)
                .ThenInclude(x => x.Cycles)
            .SingleAsync(x => x.Id == contractId);

        activated.Status.Should().Be(ContractStatus.Active);
        activated.Obligations.Single().Status.Should().Be(ObligationStatus.Active);
        activated.Obligations.Single().Cycles.Should().NotBeEmpty();
        (await db.OutboxMessages.SingleAsync()).EventType.Should().Be("contract.activated.v1");
    }

    [Fact]
    public async Task EvidenceApproval_ShouldSatisfyObligation()
    {
        await using var db = TestHelpers.BuildDbContext(nameof(EvidenceApproval_ShouldSatisfyObligation));
        var audit = TestHelpers.BuildAuditService(db);
        var service = new ObligationWorkflowService(db, audit);

        var owner = new User { FullName = "Owner", Email = "owner@demo.com", Department = "Ops", PasswordHash = "hash" };
        var reviewer = new User { FullName = "Reviewer", Email = "reviewer@demo.com", Department = "Comp", PasswordHash = "hash" };
        var counterparty = new Counterparty { Name = "Test Vendor", Type = CounterpartyType.Vendor, Region = "US", RiskRating = "Medium" };
        db.Users.AddRange(owner, reviewer);
        db.Counterparties.Add(counterparty);

        var contract = new Contract
        {
            Title = "Contract",
            ContractNumber = "C-2",
            ContractType = ContractType.MasterServiceAgreement,
            Counterparty = counterparty,
            EffectiveDate = new DateOnly(2025, 1, 1),
            ExpirationDate = new DateOnly(2026, 1, 1),
            RenewalTerms = "Annual",
            GoverningRegion = "US",
            Status = ContractStatus.Active,
            OwnerUser = owner,
            OwnerUserId = owner.Id,
            CounterpartyId = counterparty.Id
        };

        var obligation = new Obligation
        {
            Contract = contract,
            ContractId = contract.Id,
            Title = "Evidence obligation",
            Description = "desc",
            Category = ObligationCategory.Reporting,
            Status = ObligationStatus.Active,
            OwnerUser = owner,
            OwnerUserId = owner.Id,
            ReviewerUser = reviewer,
            ReviewerUserId = reviewer.Id,
            RequiresEvidence = true,
            DueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1))
        };

        db.Contracts.Add(contract);
        db.Obligations.Add(obligation);
        await db.SaveChangesAsync();

        var submission = await service.SubmitEvidenceAsync(new SubmitEvidenceRequest
        {
            ObligationId = obligation.Id,
            Notes = "proof",
            EvidenceUri = "s3://proof",
            FileName = "proof.pdf",
            MimeType = "application/pdf"
        }, owner.Id, CancellationToken.None);

        await service.ReviewEvidenceAsync(submission.Id, new ReviewEvidenceRequest
        {
            Decision = EvidenceReviewStatus.Approved,
            Notes = "looks good"
        }, reviewer.Id, CancellationToken.None);

        obligation.Status.Should().Be(ObligationStatus.Satisfied);
        (await db.OutboxMessages.CountAsync()).Should().Be(2);
    }

    [Fact]
    public async Task ExtensionApproval_ShouldUpdateDueDate()
    {
        await using var db = TestHelpers.BuildDbContext(nameof(ExtensionApproval_ShouldUpdateDueDate));
        var audit = TestHelpers.BuildAuditService(db);
        var service = new ObligationWorkflowService(db, audit);

        var owner = new User { FullName = "Owner", Email = "owner@example.com", Department = "Ops", PasswordHash = "hash" };
        var approver = new User { FullName = "Approver", Email = "approver@example.com", Department = "Legal", PasswordHash = "hash" };
        var cp = new Counterparty { Name = "Vendor", Type = CounterpartyType.Vendor, Region = "US", RiskRating = "Medium" };
        db.Users.AddRange(owner, approver);
        db.Counterparties.Add(cp);

        var contract = new Contract
        {
            Title = "Contract",
            ContractNumber = "C-3",
            ContractType = ContractType.MasterServiceAgreement,
            Counterparty = cp,
            CounterpartyId = cp.Id,
            EffectiveDate = new DateOnly(2025, 1, 1),
            ExpirationDate = new DateOnly(2026, 1, 1),
            RenewalTerms = "Annual",
            GoverningRegion = "US",
            Status = ContractStatus.Active,
            OwnerUser = owner,
            OwnerUserId = owner.Id
        };

        var obligation = new Obligation
        {
            Contract = contract,
            ContractId = contract.Id,
            Title = "Deadline obligation",
            Description = "desc",
            Category = ObligationCategory.Notice,
            Status = ObligationStatus.Active,
            OwnerUser = owner,
            OwnerUserId = owner.Id,
            DueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(2))
        };

        db.Contracts.Add(contract);
        db.Obligations.Add(obligation);
        await db.SaveChangesAsync();

        var expectedDueDate = obligation.DueDate!.Value.AddDays(10);

        var request = await service.CreateExceptionRequestAsync(new CreateExceptionRequest
        {
            ObligationId = obligation.Id,
            Type = ExceptionType.Extension,
            RequestedDueDate = expectedDueDate,
            Justification = "Need counterparty data"
        }, owner.Id, CancellationToken.None);

        await service.ReviewExceptionRequestAsync(request.Id, new ReviewExceptionRequest
        {
            Decision = ExceptionStatus.Approved,
            ApprovedDueDate = expectedDueDate,
            DecisionNotes = "Approved"
        }, approver.Id, CancellationToken.None);

        obligation.DueDate.Should().Be(expectedDueDate);
    }

    [Fact]
    public async Task GenerateRecurringCycles_ShouldCreateFutureCycles()
    {
        await using var db = TestHelpers.BuildDbContext(nameof(GenerateRecurringCycles_ShouldCreateFutureCycles));
        var audit = TestHelpers.BuildAuditService(db);
        var service = new ObligationWorkflowService(db, audit);

        var owner = new User { FullName = "Owner", Email = "owner@recurrence.com", Department = "Ops", PasswordHash = "hash" };
        var cp = new Counterparty { Name = "Vendor", Type = CounterpartyType.Vendor, Region = "US", RiskRating = "Low" };
        db.Users.Add(owner);
        db.Counterparties.Add(cp);

        var contract = new Contract
        {
            Title = "Contract",
            ContractNumber = "C-4",
            ContractType = ContractType.MasterServiceAgreement,
            Counterparty = cp,
            CounterpartyId = cp.Id,
            EffectiveDate = new DateOnly(2025, 1, 1),
            ExpirationDate = new DateOnly(2026, 1, 1),
            RenewalTerms = "Annual",
            GoverningRegion = "US",
            Status = ContractStatus.Active,
            OwnerUser = owner,
            OwnerUserId = owner.Id
        };

        var obligation = new Obligation
        {
            Contract = contract,
            ContractId = contract.Id,
            Title = "Monthly report",
            Description = "desc",
            Category = ObligationCategory.Reporting,
            Status = ObligationStatus.Active,
            OwnerUser = owner,
            OwnerUserId = owner.Id,
            IsRecurring = true,
            RecurrenceRule = "FREQ=MONTHLY",
            StartDate = DateOnly.FromDateTime(DateTime.UtcNow.AddMonths(-1))
        };

        db.Contracts.Add(contract);
        db.Obligations.Add(obligation);
        await db.SaveChangesAsync();

        var created = await service.GenerateRecurringCyclesAsync(DateOnly.FromDateTime(DateTime.UtcNow.AddMonths(3)), CancellationToken.None);
        created.Should().BeGreaterThan(0);
    }
}
