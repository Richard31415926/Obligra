using FluentAssertions;
using Microsoft.Extensions.Options;
using Obligra.Api.Domain.Entities;
using Obligra.Api.Domain.Enums;
using Obligra.Api.Options;
using Obligra.Api.Services.Risk;

namespace Obligra.Api.Tests.Unit;

// Verify how notice deadlines affect the persisted risk signal.
public sealed class RenewalRiskServiceTests
{
    [Fact]
    public async Task RefreshRenewalRiskFlags_ShouldMarkContractsInNoticeWindow()
    {
        await using var db = TestHelpers.BuildDbContext(nameof(RefreshRenewalRiskFlags_ShouldMarkContractsInNoticeWindow));

        var owner = new User { FullName = "Owner", Email = "owner@risk.com", Department = "Ops", PasswordHash = "hash" };
        var cp = new Counterparty { Name = "Vendor", Type = CounterpartyType.Vendor, Region = "US", RiskRating = "Medium" };
        db.Users.Add(owner);
        db.Counterparties.Add(cp);

        var contract = new Contract
        {
            Title = "Risk Contract",
            ContractNumber = "R-1",
            ContractType = ContractType.MasterServiceAgreement,
            Counterparty = cp,
            CounterpartyId = cp.Id,
            EffectiveDate = new DateOnly(2025, 1, 1),
            ExpirationDate = new DateOnly(2027, 1, 1),
            RenewalTerms = "Auto-renew",
            GoverningRegion = "US",
            Status = ContractStatus.Active,
            OwnerUser = owner,
            OwnerUserId = owner.Id
        };

        db.Contracts.Add(contract);
        db.RenewalRecords.Add(new RenewalRecord
        {
            Contract = contract,
            ContractId = contract.Id,
            RenewalWindowStart = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(10)),
            RenewalWindowEnd = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(100)),
            NoticeDeadline = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(5)),
            RenewalOwnerUserId = owner.Id,
            AutoRenew = true,
            NegotiationStatus = RenewalNegotiationStatus.NotStarted,
            RiskNotes = ""
        });

        await db.SaveChangesAsync();

        var options = Microsoft.Extensions.Options.Options.Create(new RiskOptions { NoticeWindowDays = 30 });
        var service = new RenewalRiskService(db, options);
        var updates = await service.RefreshRenewalRiskFlagsAsync(CancellationToken.None);

        updates.Should().Be(1);
        contract.RenewalRiskNotes.Should().NotBeNullOrWhiteSpace();
    }
}
