using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Security.Cryptography;
using System.Text.Json;
using Obligra.Api.Data;
using Obligra.Api.Domain.Entities;
using Obligra.Api.Domain.Enums;
using Obligra.Api.Options;
using Obligra.Api.Security;

namespace Obligra.Api.Seed;

public static class SeedDataRunner
{
    private const string DemoPassword = "Obligra!2026";

    private static readonly Dictionary<RoleName, string> RoleCodes = new()
    {
        [RoleName.PlatformAdmin] = "PLATFORM_ADMIN",
        [RoleName.LegalManager] = "LEGAL_MANAGER",
        [RoleName.ProcurementManager] = "PROCUREMENT_MANAGER",
        [RoleName.ContractOwner] = "CONTRACT_OWNER",
        [RoleName.ObligationOwner] = "OBLIGATION_OWNER",
        [RoleName.Reviewer] = "REVIEWER",
        [RoleName.ReadOnlyAuditor] = "READ_ONLY_AUDITOR"
    };

    public static async Task RunAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        await using var scope = services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ObligraDbContext>();
        var seedOptions = scope.ServiceProvider.GetRequiredService<IOptions<SeedOptions>>();
        var development = scope.ServiceProvider.GetRequiredService<IHostEnvironment>().IsDevelopment();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("SeedData");

        var hasMigrations = dbContext.Database.GetMigrations().Any();
        if (hasMigrations)
        {
            await dbContext.Database.MigrateAsync(cancellationToken);
        }
        else
        {
            await dbContext.Database.EnsureCreatedAsync(cancellationToken);
            logger.LogWarning("No EF migrations found. Database created via EnsureCreated.");
        }

        await EnsureRowVersionDefaultsAsync(dbContext, cancellationToken);

        if (!seedOptions.Value.RunOnStartup)
        {
            logger.LogInformation("Database migrations applied; demo seed data skipped (RunOnStartup=false).");
            return;
        }

        if (await dbContext.Users.AnyAsync(cancellationToken))
        {
            logger.LogInformation("Seed data already present, skipping.");
            return;
        }

        var permissions = PermissionCatalog.All
            .Select(code => new Permission
            {
                Code = code,
                Description = code.Replace('.', ' ')
            })
            .ToArray();
        dbContext.Permissions.AddRange(permissions);

        var roles = RoleCodes
            .Select(x => new Role
            {
                Name = x.Value,
                DisplayName = x.Value.Replace('_', ' ')
            })
            .ToArray();
        dbContext.Roles.AddRange(roles);

        await dbContext.SaveChangesAsync(cancellationToken);

        foreach (var role in roles)
        {
            var roleName = RoleCodes.Single(x => x.Value == role.Name).Key;
            var permissionCodes = PermissionCatalog.RoleMap[roleName];
            var rolePermissions = permissions
                .Where(p => permissionCodes.Contains(p.Code))
                .Select(permission => new RolePermission
                {
                    RoleId = role.Id,
                    PermissionId = permission.Id
                });
            dbContext.RolePermissions.AddRange(rolePermissions);
        }

        // Only Development uses the fixture password; other environments seed random passwords.
        string SeedPasswordHash() => BCrypt.Net.BCrypt.HashPassword(
            development ? DemoPassword : Convert.ToHexString(RandomNumberGenerator.GetBytes(24)));

        var users = new[]
        {
            new User { FullName = "Avery Sloan", Email = "admin@obligra.demo", Department = "Platform", PasswordHash = SeedPasswordHash() },
            new User { FullName = "Maya Patel", Email = "legal.manager@obligra.demo", Department = "Legal", PasswordHash = SeedPasswordHash() },
            new User { FullName = "Jonas Kim", Email = "procurement.manager@obligra.demo", Department = "Procurement", PasswordHash = SeedPasswordHash() },
            new User { FullName = "Leah Romero", Email = "contract.owner@obligra.demo", Department = "Vendor Ops", PasswordHash = SeedPasswordHash() },
            new User { FullName = "Noah Sinclair", Email = "obligation.owner@obligra.demo", Department = "Operations", PasswordHash = SeedPasswordHash() },
            new User { FullName = "Priya Nwosu", Email = "reviewer@obligra.demo", Department = "Compliance", PasswordHash = SeedPasswordHash() },
            new User { FullName = "Ethan Brooks", Email = "auditor@obligra.demo", Department = "Internal Audit", PasswordHash = SeedPasswordHash() }
        };
        dbContext.Users.AddRange(users);

        await dbContext.SaveChangesAsync(cancellationToken);

        var roleLookup = roles.ToDictionary(x => x.Name, x => x.Id);
        dbContext.UserRoles.AddRange(
            new UserRole { UserId = users[0].Id, RoleId = roleLookup[RoleCodes[RoleName.PlatformAdmin]] },
            new UserRole { UserId = users[1].Id, RoleId = roleLookup[RoleCodes[RoleName.LegalManager]] },
            new UserRole { UserId = users[2].Id, RoleId = roleLookup[RoleCodes[RoleName.ProcurementManager]] },
            new UserRole { UserId = users[3].Id, RoleId = roleLookup[RoleCodes[RoleName.ContractOwner]] },
            new UserRole { UserId = users[4].Id, RoleId = roleLookup[RoleCodes[RoleName.ObligationOwner]] },
            new UserRole { UserId = users[5].Id, RoleId = roleLookup[RoleCodes[RoleName.Reviewer]] },
            new UserRole { UserId = users[6].Id, RoleId = roleLookup[RoleCodes[RoleName.ReadOnlyAuditor]] }
        );

        var counterparties = new[]
        {
            new Counterparty { Name = "Nimbus Cloud Services", Type = CounterpartyType.Vendor, Region = "US", RiskRating = "Medium", IsStrategic = true },
            new Counterparty { Name = "Helio Payments", Type = CounterpartyType.Vendor, Region = "EU", RiskRating = "High", IsStrategic = true },
            new Counterparty { Name = "Quantum Data Logistics", Type = CounterpartyType.Partner, Region = "APAC", RiskRating = "Medium", IsStrategic = false },
            new Counterparty { Name = "Northline Facilities Group", Type = CounterpartyType.Vendor, Region = "US", RiskRating = "Low", IsStrategic = false },
            new Counterparty { Name = "Regal Compliance Labs", Type = CounterpartyType.Customer, Region = "UK", RiskRating = "High", IsStrategic = false },
            new Counterparty { Name = "Veridian Workforce Screening", Type = CounterpartyType.Vendor, Region = "APAC", RiskRating = "Medium", IsStrategic = false },
            new Counterparty { Name = "Orion Telecom Networks", Type = CounterpartyType.Vendor, Region = "US", RiskRating = "High", IsStrategic = true },
            new Counterparty { Name = "BluePeak Analytics", Type = CounterpartyType.Customer, Region = "EU", RiskRating = "Medium", IsStrategic = true },
            new Counterparty { Name = "Aster Payroll Solutions", Type = CounterpartyType.Vendor, Region = "APAC", RiskRating = "High", IsStrategic = true },
            new Counterparty { Name = "Harbor Compliance Services", Type = CounterpartyType.Vendor, Region = "US", RiskRating = "Low", IsStrategic = false }
        };
        dbContext.Counterparties.AddRange(counterparties);

        var tags = new[]
        {
            new Tag { Name = "Critical SLA", Category = "Risk", ColorHex = "#dc2626" },
            new Tag { Name = "Financial Controls", Category = "Compliance", ColorHex = "#0f766e" },
            new Tag { Name = "Auto-Renew", Category = "Renewal", ColorHex = "#7c3aed" },
            new Tag { Name = "Data Residency", Category = "Legal", ColorHex = "#2563eb" },
            new Tag { Name = "Business Critical", Category = "Risk", ColorHex = "#b91c1c" },
            new Tag { Name = "Cyber Control", Category = "Compliance", ColorHex = "#1d4ed8" },
            new Tag { Name = "Board Reviewed", Category = "Governance", ColorHex = "#0f766e" },
            new Tag { Name = "Termination Notice", Category = "Renewal", ColorHex = "#d97706" }
        };
        dbContext.Tags.AddRange(tags);

        dbContext.FeatureFlags.AddRange(
            new FeatureFlag { Key = "risk_dashboard_v2", Description = "Enable enhanced management risk dashboard", IsEnabled = true, Audience = "all" },
            new FeatureFlag { Key = "exception_waiver_workflow", Description = "Enable waiver review path", IsEnabled = true, Audience = "all" },
            new FeatureFlag { Key = "smart_recurrence_projection", Description = "Enable projected recurring cycle generation", IsEnabled = true, Audience = "pilot" }
        );

        await dbContext.SaveChangesAsync(cancellationToken);

        var contracts = new[]
        {
            new Contract
            {
                Title = "Global Cloud Hosting and Support Agreement",
                ContractNumber = "OBG-CSA-2025-001",
                ContractType = ContractType.MasterServiceAgreement,
                CounterpartyId = counterparties[0].Id,
                EffectiveDate = new DateOnly(2025, 1, 1),
                ExpirationDate = new DateOnly(2027, 12, 31),
                RenewalTerms = "Auto-renew annually unless 90-day notice is served.",
                GoverningRegion = "New York, US",
                Status = ContractStatus.Active,
                RiskTier = RiskTier.High,
                OwnerUserId = users[3].Id,
                Summary = "Enterprise hosting, support SLAs, and quarterly governance reviews.",
                AutoRenew = true,
                NoticePeriodDays = 90
            },
            new Contract
            {
                Title = "Payment Processing and Settlement Services",
                ContractNumber = "OBG-FIN-2024-117",
                ContractType = ContractType.SupportAgreement,
                CounterpartyId = counterparties[1].Id,
                EffectiveDate = new DateOnly(2024, 7, 1),
                ExpirationDate = new DateOnly(2026, 7, 1),
                RenewalTerms = "Renegotiate six months before expiration.",
                GoverningRegion = "London, UK",
                Status = ContractStatus.Active,
                RiskTier = RiskTier.Critical,
                OwnerUserId = users[2].Id,
                Summary = "Payment processing services with service credits on SLA breaches.",
                AutoRenew = false,
                NoticePeriodDays = 120
            },
            new Contract
            {
                Title = "Data Logistics Quarterly Service Framework",
                ContractNumber = "OBG-OPS-2025-044",
                ContractType = ContractType.StatementOfWork,
                CounterpartyId = counterparties[2].Id,
                EffectiveDate = new DateOnly(2025, 4, 1),
                ExpirationDate = new DateOnly(2026, 10, 1),
                RenewalTerms = "One optional 12-month extension.",
                GoverningRegion = "Sydney, AU",
                Status = ContractStatus.PendingApproval,
                RiskTier = RiskTier.Medium,
                OwnerUserId = users[3].Id,
                Summary = "Operational reporting and delivery assurance obligations.",
                AutoRenew = false,
                NoticePeriodDays = 60
            },
            new Contract
            {
                Title = "Facilities and Site Operations Maintenance",
                ContractNumber = "OBG-OPS-2023-212",
                ContractType = ContractType.PurchaseAgreement,
                CounterpartyId = counterparties[3].Id,
                EffectiveDate = new DateOnly(2023, 1, 1),
                ExpirationDate = new DateOnly(2026, 12, 31),
                RenewalTerms = "Annual review with price adjustment.",
                GoverningRegion = "Texas, US",
                Status = ContractStatus.Active,
                RiskTier = RiskTier.Low,
                OwnerUserId = users[3].Id,
                Summary = "Facilities maintenance with monthly KPI reporting.",
                AutoRenew = true,
                NoticePeriodDays = 30
            },
            new Contract
            {
                Title = "Regulatory Certification and Audit Support",
                ContractNumber = "OBG-COMP-2026-011",
                ContractType = ContractType.LicensingAgreement,
                CounterpartyId = counterparties[4].Id,
                EffectiveDate = new DateOnly(2026, 1, 15),
                ExpirationDate = new DateOnly(2027, 1, 15),
                RenewalTerms = "Requires explicit renewal board decision.",
                GoverningRegion = "Dublin, IE",
                Status = ContractStatus.Draft,
                RiskTier = RiskTier.High,
                OwnerUserId = users[1].Id,
                Summary = "Certification, annual evidence packs, and compliance attestations.",
                AutoRenew = false,
                NoticePeriodDays = 45
            }
        };
        dbContext.Contracts.AddRange(contracts);

        await dbContext.SaveChangesAsync(cancellationToken);

        var expansionContracts = new[]
        {
            new Contract
            {
                Title = "Enterprise Workforce Screening Services",
                ContractNumber = "OBG-HR-2025-019",
                ContractType = ContractType.SupportAgreement,
                CounterpartyId = counterparties[5].Id,
                EffectiveDate = new DateOnly(2025, 2, 1),
                ExpirationDate = new DateOnly(2027, 2, 1),
                RenewalTerms = "Auto-renew for 12 months unless 60-day notice is served.",
                GoverningRegion = "Singapore, SG",
                Status = ContractStatus.Active,
                RiskTier = RiskTier.Medium,
                OwnerUserId = users[0].Id,
                Summary = "Background screening, adverse action handling, and monthly compliance attestation obligations.",
                AutoRenew = true,
                NoticePeriodDays = 60
            },
            new Contract
            {
                Title = "Customer Data Processing Addendum",
                ContractNumber = "OBG-DPA-2025-233",
                ContractType = ContractType.DataProcessingAgreement,
                CounterpartyId = counterparties[7].Id,
                EffectiveDate = new DateOnly(2025, 8, 15),
                ExpirationDate = new DateOnly(2027, 8, 15),
                RenewalTerms = "Requires legal review 45 days before expiry.",
                GoverningRegion = "Frankfurt, DE",
                Status = ContractStatus.Active,
                RiskTier = RiskTier.High,
                OwnerUserId = users[1].Id,
                Summary = "Customer data transfer, incident notification, and quarterly access review commitments.",
                AutoRenew = false,
                NoticePeriodDays = 45
            },
            new Contract
            {
                Title = "Network Backbone Managed Services",
                ContractNumber = "OBG-NET-2024-062",
                ContractType = ContractType.MasterServiceAgreement,
                CounterpartyId = counterparties[6].Id,
                EffectiveDate = new DateOnly(2024, 9, 1),
                ExpirationDate = new DateOnly(2027, 9, 1),
                RenewalTerms = "Annual benchmark review with 120-day non-renewal notice.",
                GoverningRegion = "Virginia, US",
                Status = ContractStatus.Active,
                RiskTier = RiskTier.Critical,
                OwnerUserId = users[0].Id,
                Summary = "Backbone network availability, packet-loss reporting, resilience drills, and service credit exposure tracking.",
                AutoRenew = true,
                NoticePeriodDays = 120
            },
            new Contract
            {
                Title = "APAC Payroll Processing Framework",
                ContractNumber = "OBG-PAY-2025-088",
                ContractType = ContractType.SupportAgreement,
                CounterpartyId = counterparties[8].Id,
                EffectiveDate = new DateOnly(2025, 5, 1),
                ExpirationDate = new DateOnly(2027, 5, 1),
                RenewalTerms = "Renewal decision tied to annual controls review.",
                GoverningRegion = "Melbourne, AU",
                Status = ContractStatus.Active,
                RiskTier = RiskTier.High,
                OwnerUserId = users[2].Id,
                Summary = "Payroll exception resolution, bridge letter collection, and monthly reconciliation commitments.",
                AutoRenew = false,
                NoticePeriodDays = 75
            },
            new Contract
            {
                Title = "Regional Safety Compliance Program",
                ContractNumber = "OBG-FAC-2025-143",
                ContractType = ContractType.StatementOfWork,
                CounterpartyId = counterparties[9].Id,
                EffectiveDate = new DateOnly(2025, 6, 1),
                ExpirationDate = new DateOnly(2026, 12, 31),
                RenewalTerms = "Quarterly review gates with optional extension.",
                GoverningRegion = "California, US",
                Status = ContractStatus.Active,
                RiskTier = RiskTier.Medium,
                OwnerUserId = users[3].Id,
                Summary = "Regional site safety certifications, remediation notices, and monthly completion evidence.",
                AutoRenew = false,
                NoticePeriodDays = 30
            }
        };
        dbContext.Contracts.AddRange(expansionContracts);

        await dbContext.SaveChangesAsync(cancellationToken);

        dbContext.ContractTags.AddRange(
            new ContractTag { ContractId = contracts[0].Id, TagId = tags[0].Id },
            new ContractTag { ContractId = contracts[0].Id, TagId = tags[2].Id },
            new ContractTag { ContractId = contracts[1].Id, TagId = tags[0].Id },
            new ContractTag { ContractId = contracts[1].Id, TagId = tags[1].Id },
            new ContractTag { ContractId = contracts[4].Id, TagId = tags[3].Id },
            new ContractTag { ContractId = expansionContracts[0].Id, TagId = tags[6].Id },
            new ContractTag { ContractId = expansionContracts[0].Id, TagId = tags[7].Id },
            new ContractTag { ContractId = expansionContracts[1].Id, TagId = tags[3].Id },
            new ContractTag { ContractId = expansionContracts[1].Id, TagId = tags[5].Id },
            new ContractTag { ContractId = expansionContracts[2].Id, TagId = tags[0].Id },
            new ContractTag { ContractId = expansionContracts[2].Id, TagId = tags[4].Id },
            new ContractTag { ContractId = expansionContracts[3].Id, TagId = tags[1].Id },
            new ContractTag { ContractId = expansionContracts[3].Id, TagId = tags[7].Id },
            new ContractTag { ContractId = expansionContracts[4].Id, TagId = tags[6].Id }
        );

        dbContext.ContractVersions.AddRange(
            new ContractVersion { ContractId = contracts[0].Id, VersionNumber = 1, IsCurrent = true, ChangeSummary = "Activated baseline version.", SnapshotJson = "{}", ActivatedAt = DateTimeOffset.UtcNow.AddMonths(-14), ActivatedByUserId = users[1].Id },
            new ContractVersion { ContractId = contracts[1].Id, VersionNumber = 3, IsCurrent = true, ChangeSummary = "Updated service credit schedule.", SnapshotJson = "{}", ActivatedAt = DateTimeOffset.UtcNow.AddMonths(-5), ActivatedByUserId = users[2].Id },
            new ContractVersion { ContractId = contracts[2].Id, VersionNumber = 1, IsCurrent = true, ChangeSummary = "Awaiting legal approval.", SnapshotJson = "{}" },
            new ContractVersion { ContractId = contracts[3].Id, VersionNumber = 2, IsCurrent = true, ChangeSummary = "Annual pricing addendum.", SnapshotJson = "{}", ActivatedAt = DateTimeOffset.UtcNow.AddMonths(-9), ActivatedByUserId = users[3].Id },
            new ContractVersion { ContractId = contracts[4].Id, VersionNumber = 1, IsCurrent = true, ChangeSummary = "Initial draft.", SnapshotJson = "{}" },
            new ContractVersion { ContractId = expansionContracts[0].Id, VersionNumber = 2, IsCurrent = true, ChangeSummary = "Added APAC compliance annex.", SnapshotJson = "{}", ActivatedAt = DateTimeOffset.UtcNow.AddMonths(-7), ActivatedByUserId = users[0].Id },
            new ContractVersion { ContractId = expansionContracts[1].Id, VersionNumber = 1, IsCurrent = true, ChangeSummary = "Executed DPA with SCC appendix.", SnapshotJson = "{}", ActivatedAt = DateTimeOffset.UtcNow.AddMonths(-8), ActivatedByUserId = users[1].Id },
            new ContractVersion { ContractId = expansionContracts[2].Id, VersionNumber = 4, IsCurrent = true, ChangeSummary = "Updated resilience testing schedule and credit annex.", SnapshotJson = "{}", ActivatedAt = DateTimeOffset.UtcNow.AddMonths(-3), ActivatedByUserId = users[0].Id },
            new ContractVersion { ContractId = expansionContracts[3].Id, VersionNumber = 2, IsCurrent = true, ChangeSummary = "Expanded monthly reconciliation controls.", SnapshotJson = "{}", ActivatedAt = DateTimeOffset.UtcNow.AddMonths(-4), ActivatedByUserId = users[2].Id },
            new ContractVersion { ContractId = expansionContracts[4].Id, VersionNumber = 1, IsCurrent = true, ChangeSummary = "Regional compliance scope confirmed.", SnapshotJson = "{}", ActivatedAt = DateTimeOffset.UtcNow.AddMonths(-6), ActivatedByUserId = users[3].Id }
        );

        dbContext.ContractDocuments.AddRange(
            new ContractDocument { ContractId = contracts[0].Id, FileName = "msa-nimbus-v1.pdf", DocumentType = "Master Agreement", MimeType = "application/pdf", StorageKey = "docs/msa-nimbus-v1.pdf", UploadedByUserId = users[1].Id },
            new ContractDocument { ContractId = contracts[1].Id, FileName = "payment-services-amendment.pdf", DocumentType = "Amendment", MimeType = "application/pdf", StorageKey = "docs/payment-services-amendment.pdf", UploadedByUserId = users[2].Id },
            new ContractDocument { ContractId = contracts[2].Id, FileName = "sow-q3-framework.docx", DocumentType = "SOW", MimeType = "application/vnd.openxmlformats-officedocument.wordprocessingml.document", StorageKey = "docs/sow-q3-framework.docx", UploadedByUserId = users[3].Id },
            new ContractDocument { ContractId = expansionContracts[0].Id, FileName = "screening-services-addendum.pdf", DocumentType = "Compliance Annex", MimeType = "application/pdf", StorageKey = "docs/screening-services-addendum.pdf", UploadedByUserId = users[0].Id },
            new ContractDocument { ContractId = expansionContracts[1].Id, FileName = "customer-dpa-executed.pdf", DocumentType = "DPA", MimeType = "application/pdf", StorageKey = "docs/customer-dpa-executed.pdf", UploadedByUserId = users[1].Id },
            new ContractDocument { ContractId = expansionContracts[2].Id, FileName = "backbone-service-credit-schedule.pdf", DocumentType = "Service Credit Schedule", MimeType = "application/pdf", StorageKey = "docs/backbone-service-credit-schedule.pdf", UploadedByUserId = users[0].Id },
            new ContractDocument { ContractId = expansionContracts[3].Id, FileName = "payroll-controls-matrix.xlsx", DocumentType = "Controls Matrix", MimeType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", StorageKey = "docs/payroll-controls-matrix.xlsx", UploadedByUserId = users[2].Id },
            new ContractDocument { ContractId = expansionContracts[4].Id, FileName = "regional-safety-scope.pdf", DocumentType = "Statement of Work", MimeType = "application/pdf", StorageKey = "docs/regional-safety-scope.pdf", UploadedByUserId = users[3].Id }
        );

        var obligations = new[]
        {
            new Obligation
            {
                ContractId = contracts[0].Id,
                Title = "Monthly uptime SLA report delivery",
                Description = "Vendor must provide signed uptime report by 5th business day each month.",
                Category = ObligationCategory.Reporting,
                Status = ObligationStatus.Active,
                OwnerUserId = users[4].Id,
                ReviewerUserId = users[5].Id,
                RequiresEvidence = true,
                IsRecurring = true,
                RecurrenceRule = "FREQ=MONTHLY;INTERVAL=1",
                StartDate = DateOnly.FromDateTime(DateTime.UtcNow.AddMonths(-3)),
                DueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(5)),
                SeverityScore = 80,
                ImpactScore = 78,
                FailureImpact = "Customer-facing outage credits may apply.",
                SuccessCriteria = "Signed monthly uptime report approved by reviewer."
            },
            new Obligation
            {
                ContractId = contracts[0].Id,
                Title = "Quarterly security certification",
                Description = "Quarterly SOC and vulnerability management attestations.",
                Category = ObligationCategory.Certification,
                Status = ObligationStatus.AtRisk,
                OwnerUserId = users[4].Id,
                ReviewerUserId = users[5].Id,
                RequiresEvidence = true,
                IsRecurring = true,
                RecurrenceRule = "FREQ=QUARTERLY",
                StartDate = DateOnly.FromDateTime(DateTime.UtcNow.AddMonths(-6)),
                DueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-2)),
                SeverityScore = 92,
                ImpactScore = 88,
                FailureImpact = "Security non-compliance exposure.",
                SuccessCriteria = "Signed certification package accepted by Compliance."
            },
            new Obligation
            {
                ContractId = contracts[1].Id,
                Title = "T+1 settlement reconciliation",
                Description = "Daily settlement discrepancy file must be resolved within T+1.",
                Category = ObligationCategory.ServiceLevel,
                Status = ObligationStatus.Overdue,
                OwnerUserId = users[4].Id,
                ReviewerUserId = users[2].Id,
                RequiresEvidence = false,
                IsRecurring = false,
                DueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-4)),
                SeverityScore = 95,
                ImpactScore = 97,
                FailureImpact = "Direct financial exposure and breach risk.",
                SuccessCriteria = "Daily reconciliation completed and signed off."
            },
            new Obligation
            {
                ContractId = contracts[1].Id,
                Title = "Service credit claim review",
                Description = "Validate monthly service credit eligibility against SLA metrics.",
                Category = ObligationCategory.Payment,
                Status = ObligationStatus.Satisfied,
                OwnerUserId = users[2].Id,
                ReviewerUserId = users[5].Id,
                RequiresEvidence = true,
                IsRecurring = true,
                RecurrenceRule = "FREQ=MONTHLY",
                StartDate = DateOnly.FromDateTime(DateTime.UtcNow.AddMonths(-4)),
                DueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(7)),
                SeverityScore = 82,
                ImpactScore = 90,
                SuccessCriteria = "Monthly service credit decision documented."
            },
            new Obligation
            {
                ContractId = contracts[2].Id,
                Title = "Quarterly operational KPI pack",
                Description = "Deliver KPI and backlog trend pack to governance committee.",
                Category = ObligationCategory.Governance,
                Status = ObligationStatus.Draft,
                OwnerUserId = users[3].Id,
                ReviewerUserId = users[1].Id,
                RequiresEvidence = true,
                IsRecurring = true,
                RecurrenceRule = "FREQ=QUARTERLY",
                StartDate = DateOnly.FromDateTime(DateTime.UtcNow.AddMonths(1)),
                DueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddMonths(1).AddDays(10)),
                SeverityScore = 58,
                ImpactScore = 65
            },
            new Obligation
            {
                ContractId = contracts[3].Id,
                Title = "Monthly maintenance completion evidence",
                Description = "Submit maintenance logs and sign-off for each site.",
                Category = ObligationCategory.Reporting,
                Status = ObligationStatus.Satisfied,
                OwnerUserId = users[4].Id,
                ReviewerUserId = users[5].Id,
                RequiresEvidence = true,
                IsRecurring = true,
                RecurrenceRule = "FREQ=MONTHLY",
                StartDate = DateOnly.FromDateTime(DateTime.UtcNow.AddMonths(-8)),
                DueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(3)),
                SeverityScore = 40,
                ImpactScore = 45
            },
            new Obligation
            {
                ContractId = contracts[4].Id,
                Title = "Annual insurance certificate",
                Description = "Provide annual insurance certificate before activation.",
                Category = ObligationCategory.Insurance,
                Status = ObligationStatus.Draft,
                OwnerUserId = users[1].Id,
                ReviewerUserId = users[5].Id,
                RequiresEvidence = true,
                IsRecurring = true,
                RecurrenceRule = "FREQ=YEARLY",
                StartDate = new DateOnly(2026, 1, 20),
                DueDate = new DateOnly(2026, 12, 1),
                SeverityScore = 76,
                ImpactScore = 71
            }
        };
        dbContext.Obligations.AddRange(obligations);

        await dbContext.SaveChangesAsync(cancellationToken);
        var now = DateOnly.FromDateTime(DateTime.UtcNow);

        var expansionObligations = new[]
        {
            new Obligation
            {
                ContractId = contracts[0].Id,
                Title = "Annual disaster recovery test attestation",
                Description = "Submit signed resilience test results and corrective action log after annual failover exercise.",
                Category = ObligationCategory.Security,
                Status = ObligationStatus.AwaitingEvidence,
                OwnerUserId = users[0].Id,
                ReviewerUserId = users[5].Id,
                RequiresEvidence = true,
                IsRecurring = true,
                RecurrenceRule = "FREQ=YEARLY",
                StartDate = now.AddYears(-1),
                DueDate = now.AddDays(6),
                SeverityScore = 89,
                ImpactScore = 91,
                FailureImpact = "Business continuity assurance gap against critical infrastructure controls.",
                SuccessCriteria = "Reviewer-approved continuity test package on file."
            },
            new Obligation
            {
                ContractId = contracts[0].Id,
                Title = "72-hour security incident notification readiness review",
                Description = "Validate breach notification runbook and contact roster against contractual notice terms.",
                Category = ObligationCategory.Notice,
                Status = ObligationStatus.Active,
                OwnerUserId = users[1].Id,
                ReviewerUserId = users[5].Id,
                RequiresEvidence = false,
                IsRecurring = false,
                DueDate = now.AddDays(14),
                SeverityScore = 84,
                ImpactScore = 86,
                SuccessCriteria = "Readiness review documented with legal sign-off."
            },
            new Obligation
            {
                ContractId = contracts[1].Id,
                Title = "Weekly fraud exception report",
                Description = "Provide summary of payment rule overrides, fraud exception volume, and remediation actions.",
                Category = ObligationCategory.Reporting,
                Status = ObligationStatus.Active,
                OwnerUserId = users[2].Id,
                ReviewerUserId = users[5].Id,
                RequiresEvidence = true,
                IsRecurring = true,
                RecurrenceRule = "FREQ=MONTHLY",
                StartDate = now.AddMonths(-2),
                DueDate = now.AddDays(5),
                SeverityScore = 74,
                ImpactScore = 83
            },
            new Obligation
            {
                ContractId = expansionContracts[0].Id,
                Title = "Monthly screening compliance attestation",
                Description = "Vendor must attest monthly that all screening files met contractual turnaround and retention controls.",
                Category = ObligationCategory.Regulatory,
                Status = ObligationStatus.AwaitingEvidence,
                OwnerUserId = users[0].Id,
                ReviewerUserId = users[0].Id,
                RequiresEvidence = true,
                IsRecurring = true,
                RecurrenceRule = "FREQ=MONTHLY",
                StartDate = now.AddMonths(-4),
                DueDate = now.AddDays(4),
                SeverityScore = 68,
                ImpactScore = 70
            },
            new Obligation
            {
                ContractId = expansionContracts[0].Id,
                Title = "Annual screening policy review",
                Description = "Review adverse action policy alignment and country-specific consent controls.",
                Category = ObligationCategory.Governance,
                Status = ObligationStatus.InProgress,
                OwnerUserId = users[1].Id,
                ReviewerUserId = users[0].Id,
                RequiresEvidence = true,
                IsRecurring = true,
                RecurrenceRule = "FREQ=YEARLY",
                StartDate = now.AddMonths(-10),
                DueDate = now.AddDays(32),
                SeverityScore = 63,
                ImpactScore = 66
            },
            new Obligation
            {
                ContractId = expansionContracts[1].Id,
                Title = "Quarterly privileged access review evidence",
                Description = "Provide reviewer-approved access review output for regulated customer data systems.",
                Category = ObligationCategory.Security,
                Status = ObligationStatus.UnderReview,
                OwnerUserId = users[3].Id,
                ReviewerUserId = users[5].Id,
                RequiresEvidence = true,
                IsRecurring = true,
                RecurrenceRule = "FREQ=QUARTERLY",
                StartDate = now.AddMonths(-6),
                DueDate = now.AddDays(9),
                SeverityScore = 85,
                ImpactScore = 84
            },
            new Obligation
            {
                ContractId = expansionContracts[1].Id,
                Title = "24-hour incident notification drill",
                Description = "Run tabletop to validate incident escalation inside the contractual notice window.",
                Category = ObligationCategory.Notice,
                Status = ObligationStatus.Active,
                OwnerUserId = users[1].Id,
                ReviewerUserId = users[5].Id,
                RequiresEvidence = false,
                IsRecurring = false,
                DueDate = now.AddDays(2),
                SeverityScore = 88,
                ImpactScore = 87
            },
            new Obligation
            {
                ContractId = expansionContracts[2].Id,
                Title = "Weekly latency and packet-loss report",
                Description = "Submit weekly backbone performance pack with packet-loss and failover annotations.",
                Category = ObligationCategory.Sla,
                Status = ObligationStatus.Active,
                OwnerUserId = users[0].Id,
                ReviewerUserId = users[0].Id,
                RequiresEvidence = true,
                IsRecurring = true,
                RecurrenceRule = "FREQ=MONTHLY",
                StartDate = now.AddMonths(-5),
                DueDate = now.AddDays(2),
                SeverityScore = 93,
                ImpactScore = 95,
                FailureImpact = "Network degradation would trigger material customer-facing exposure."
            },
            new Obligation
            {
                ContractId = expansionContracts[2].Id,
                Title = "Quarterly resilience failover drill",
                Description = "Document recovery exercise execution, issue log, and restoration timing against the resilience annex.",
                Category = ObligationCategory.Governance,
                Status = ObligationStatus.InProgress,
                OwnerUserId = users[3].Id,
                ReviewerUserId = users[0].Id,
                RequiresEvidence = true,
                IsRecurring = true,
                RecurrenceRule = "FREQ=QUARTERLY",
                StartDate = now.AddMonths(-8),
                DueDate = now.AddDays(11),
                SeverityScore = 90,
                ImpactScore = 94
            },
            new Obligation
            {
                ContractId = expansionContracts[3].Id,
                Title = "Monthly payroll exception reconciliation",
                Description = "Clear payroll exception queue and attach approval artifacts before monthly processing close.",
                Category = ObligationCategory.Payment,
                Status = ObligationStatus.Overdue,
                OwnerUserId = users[2].Id,
                ReviewerUserId = users[5].Id,
                RequiresEvidence = true,
                IsRecurring = true,
                RecurrenceRule = "FREQ=MONTHLY",
                StartDate = now.AddMonths(-5),
                DueDate = now.AddDays(-3),
                SeverityScore = 86,
                ImpactScore = 88
            },
            new Obligation
            {
                ContractId = expansionContracts[3].Id,
                Title = "Annual SOC 2 bridge letter review",
                Description = "Validate bridge letter coverage for payroll platform controls and exceptions.",
                Category = ObligationCategory.Certification,
                Status = ObligationStatus.AtRisk,
                OwnerUserId = users[1].Id,
                ReviewerUserId = users[5].Id,
                RequiresEvidence = true,
                IsRecurring = true,
                RecurrenceRule = "FREQ=YEARLY",
                StartDate = now.AddMonths(-11),
                DueDate = now.AddDays(13),
                SeverityScore = 81,
                ImpactScore = 85
            },
            new Obligation
            {
                ContractId = expansionContracts[4].Id,
                Title = "Regional safety certification pack",
                Description = "Upload site-level certifications, remediation evidence, and sign-off by region.",
                Category = ObligationCategory.Regulatory,
                Status = ObligationStatus.Overdue,
                OwnerUserId = users[0].Id,
                ReviewerUserId = users[0].Id,
                RequiresEvidence = true,
                IsRecurring = true,
                RecurrenceRule = "FREQ=QUARTERLY",
                StartDate = now.AddMonths(-4),
                DueDate = now.AddDays(-1),
                SeverityScore = 71,
                ImpactScore = 74
            },
            new Obligation
            {
                ContractId = expansionContracts[4].Id,
                Title = "Remediation notice closure memo",
                Description = "Issue closure memo for open site safety findings and contractual notice actions.",
                Category = ObligationCategory.Notice,
                Status = ObligationStatus.Active,
                OwnerUserId = users[3].Id,
                ReviewerUserId = users[0].Id,
                RequiresEvidence = false,
                IsRecurring = false,
                DueDate = now.AddDays(8),
                SeverityScore = 60,
                ImpactScore = 64
            },
            new Obligation
            {
                ContractId = contracts[3].Id,
                Title = "Insurance endorsement renewal",
                Description = "Collect updated site operations endorsement before the current insurance appendix lapses.",
                Category = ObligationCategory.Insurance,
                Status = ObligationStatus.AtRisk,
                OwnerUserId = users[0].Id,
                ReviewerUserId = users[5].Id,
                RequiresEvidence = true,
                IsRecurring = true,
                RecurrenceRule = "FREQ=YEARLY",
                StartDate = now.AddYears(-1),
                DueDate = now.AddDays(8),
                SeverityScore = 69,
                ImpactScore = 73
            }
        };
        dbContext.Obligations.AddRange(expansionObligations);

        await dbContext.SaveChangesAsync(cancellationToken);

        dbContext.ObligationDependencies.AddRange(
            new ObligationDependency
            {
                PredecessorObligationId = obligations[0].Id,
                DependentObligationId = obligations[1].Id,
                DependencyType = DependencyType.FinishToStart,
                IsHardBlock = true
            },
            new ObligationDependency
            {
                PredecessorObligationId = expansionObligations[7].Id,
                DependentObligationId = expansionObligations[8].Id,
                DependencyType = DependencyType.FinishToStart,
                IsHardBlock = false
            },
            new ObligationDependency
            {
                PredecessorObligationId = expansionObligations[3].Id,
                DependentObligationId = expansionObligations[4].Id,
                DependencyType = DependencyType.FinishToStart,
                IsHardBlock = false
            }
        );

        dbContext.ObligationAssignments.AddRange(
            new ObligationAssignment { ObligationId = obligations[0].Id, AssignedUserId = users[4].Id, AssignedByUserId = users[3].Id, AssignmentRole = "Owner", IsPrimary = true },
            new ObligationAssignment { ObligationId = obligations[2].Id, AssignedUserId = users[4].Id, AssignedByUserId = users[2].Id, AssignmentRole = "Owner", IsPrimary = true },
            new ObligationAssignment { ObligationId = obligations[3].Id, AssignedUserId = users[2].Id, AssignedByUserId = users[3].Id, AssignmentRole = "Owner", IsPrimary = true },
            new ObligationAssignment { ObligationId = expansionObligations[0].Id, AssignedUserId = users[0].Id, AssignedByUserId = users[1].Id, AssignmentRole = "Owner", IsPrimary = true },
            new ObligationAssignment { ObligationId = expansionObligations[3].Id, AssignedUserId = users[0].Id, AssignedByUserId = users[0].Id, AssignmentRole = "Owner", IsPrimary = true },
            new ObligationAssignment { ObligationId = expansionObligations[5].Id, AssignedUserId = users[3].Id, AssignedByUserId = users[1].Id, AssignmentRole = "Owner", IsPrimary = true },
            new ObligationAssignment { ObligationId = expansionObligations[7].Id, AssignedUserId = users[0].Id, AssignedByUserId = users[0].Id, AssignmentRole = "Owner", IsPrimary = true },
            new ObligationAssignment { ObligationId = expansionObligations[8].Id, AssignedUserId = users[3].Id, AssignedByUserId = users[0].Id, AssignmentRole = "Owner", IsPrimary = true },
            new ObligationAssignment { ObligationId = expansionObligations[9].Id, AssignedUserId = users[2].Id, AssignedByUserId = users[2].Id, AssignmentRole = "Owner", IsPrimary = true },
            new ObligationAssignment { ObligationId = expansionObligations[11].Id, AssignedUserId = users[0].Id, AssignedByUserId = users[3].Id, AssignmentRole = "Owner", IsPrimary = true },
            new ObligationAssignment { ObligationId = expansionObligations[13].Id, AssignedUserId = users[0].Id, AssignedByUserId = users[3].Id, AssignmentRole = "Owner", IsPrimary = true }
        );

        var baseCycles = new[]
        {
            new ObligationCycle { ObligationId = obligations[0].Id, CycleLabel = "Apr 2026 reporting cycle", PeriodStart = now.AddMonths(-1), PeriodEnd = now, DueDate = now.AddDays(5), Status = ObligationStatus.Active, RiskScore = 24 },
            new ObligationCycle { ObligationId = obligations[1].Id, CycleLabel = "Q1 2026 security cycle", PeriodStart = now.AddMonths(-3), PeriodEnd = now, DueDate = now.AddDays(-2), Status = ObligationStatus.AtRisk, RiskScore = 72 },
            new ObligationCycle { ObligationId = obligations[3].Id, CycleLabel = "Apr 2026 service credit cycle", PeriodStart = now.AddMonths(-1), PeriodEnd = now, DueDate = now.AddDays(7), Status = ObligationStatus.Satisfied, RiskScore = 12 },
            new ObligationCycle { ObligationId = obligations[5].Id, CycleLabel = "Apr 2026 maintenance cycle", PeriodStart = now.AddMonths(-1), PeriodEnd = now, DueDate = now.AddDays(3), Status = ObligationStatus.Satisfied, RiskScore = 8 }
        };

        var expansionCycles = new[]
        {
            new ObligationCycle { ObligationId = expansionObligations[0].Id, CycleLabel = "2026 continuity test", PeriodStart = now.AddYears(-1), PeriodEnd = now, DueDate = now.AddDays(6), Status = ObligationStatus.AwaitingEvidence, RiskScore = 67 },
            new ObligationCycle { ObligationId = expansionObligations[3].Id, CycleLabel = "Apr 2026 screening cycle", PeriodStart = now.AddMonths(-1), PeriodEnd = now, DueDate = now.AddDays(4), Status = ObligationStatus.AwaitingEvidence, RiskScore = 49 },
            new ObligationCycle { ObligationId = expansionObligations[5].Id, CycleLabel = "Q2 2026 access review", PeriodStart = now.AddMonths(-3), PeriodEnd = now, DueDate = now.AddDays(9), Status = ObligationStatus.UnderReview, RiskScore = 58 },
            new ObligationCycle { ObligationId = expansionObligations[7].Id, CycleLabel = "Apr 2026 backbone reporting", PeriodStart = now.AddMonths(-1), PeriodEnd = now, DueDate = now.AddDays(2), Status = ObligationStatus.Active, RiskScore = 63 },
            new ObligationCycle { ObligationId = expansionObligations[8].Id, CycleLabel = "Q2 2026 resilience drill", PeriodStart = now.AddMonths(-3), PeriodEnd = now, DueDate = now.AddDays(11), Status = ObligationStatus.InProgress, RiskScore = 61 },
            new ObligationCycle { ObligationId = expansionObligations[9].Id, CycleLabel = "Mar 2026 payroll cycle", PeriodStart = now.AddMonths(-1), PeriodEnd = now, DueDate = now.AddDays(-3), Status = ObligationStatus.Overdue, RiskScore = 78 },
            new ObligationCycle { ObligationId = expansionObligations[10].Id, CycleLabel = "2026 bridge letter", PeriodStart = now.AddYears(-1), PeriodEnd = now, DueDate = now.AddDays(13), Status = ObligationStatus.AtRisk, RiskScore = 66 },
            new ObligationCycle { ObligationId = expansionObligations[11].Id, CycleLabel = "Q2 2026 site safety cycle", PeriodStart = now.AddMonths(-3), PeriodEnd = now, DueDate = now.AddDays(-1), Status = ObligationStatus.Overdue, RiskScore = 73 },
            new ObligationCycle { ObligationId = expansionObligations[13].Id, CycleLabel = "2026 insurance renewal", PeriodStart = now.AddYears(-1), PeriodEnd = now, DueDate = now.AddDays(8), Status = ObligationStatus.AtRisk, RiskScore = 54 }
        };

        dbContext.ObligationCycles.AddRange(baseCycles);
        dbContext.ObligationCycles.AddRange(expansionCycles);

        await dbContext.SaveChangesAsync(cancellationToken);

        var evidenceSubmissions = new[]
        {
            new EvidenceSubmission
            {
                ObligationId = obligations[0].Id,
                ObligationCycleId = baseCycles[0].Id,
                SubmittedByUserId = users[4].Id,
                Notes = "SLA report package with signed PDF and monthly service summary.",
                EvidenceUri = "s3://demo/evidence/sla-report-march.pdf",
                FileName = "sla-report-march.pdf",
                MimeType = "application/pdf",
                ReviewStatus = EvidenceReviewStatus.Pending,
                CurrentReviewerUserId = users[5].Id
            },
            new EvidenceSubmission
            {
                ObligationId = obligations[5].Id,
                ObligationCycleId = baseCycles[3].Id,
                SubmittedByUserId = users[4].Id,
                Notes = "Maintenance logs complete with regional sign-off.",
                EvidenceUri = "s3://demo/evidence/maintenance-log-0326.xlsx",
                FileName = "maintenance-log-0326.xlsx",
                MimeType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                ReviewStatus = EvidenceReviewStatus.Approved,
                CurrentReviewerUserId = users[5].Id,
                ReviewedAt = DateTimeOffset.UtcNow.AddDays(-1)
            },
            new EvidenceSubmission
            {
                ObligationId = obligations[1].Id,
                ObligationCycleId = baseCycles[1].Id,
                SubmittedByUserId = users[4].Id,
                Notes = "Certification package missing vulnerability remediation appendix.",
                EvidenceUri = "s3://demo/evidence/cert-q1.zip",
                FileName = "cert-q1.zip",
                MimeType = "application/zip",
                ReviewStatus = EvidenceReviewStatus.Rejected,
                CurrentReviewerUserId = users[5].Id,
                ReviewedAt = DateTimeOffset.UtcNow.AddDays(-2),
                RejectionReason = "Appendix B (vulnerability treatment status) missing."
            },
            new EvidenceSubmission
            {
                ObligationId = expansionObligations[3].Id,
                ObligationCycleId = expansionCycles[1].Id,
                SubmittedByUserId = users[0].Id,
                Notes = "Monthly attestation signed by Veridian compliance lead.",
                EvidenceUri = "s3://demo/evidence/screening-attestation-apr-2026.pdf",
                FileName = "screening-attestation-apr-2026.pdf",
                MimeType = "application/pdf",
                ReviewStatus = EvidenceReviewStatus.Pending,
                CurrentReviewerUserId = users[0].Id
            },
            new EvidenceSubmission
            {
                ObligationId = expansionObligations[7].Id,
                ObligationCycleId = expansionCycles[3].Id,
                SubmittedByUserId = users[0].Id,
                Notes = "Backbone latency report with packet-loss drilldown.",
                EvidenceUri = "s3://demo/evidence/backbone-latency-week-15.xlsx",
                FileName = "backbone-latency-week-15.xlsx",
                MimeType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                ReviewStatus = EvidenceReviewStatus.Pending,
                CurrentReviewerUserId = users[0].Id
            },
            new EvidenceSubmission
            {
                ObligationId = expansionObligations[5].Id,
                ObligationCycleId = expansionCycles[2].Id,
                SubmittedByUserId = users[3].Id,
                Notes = "Access review export and sign-off log attached.",
                EvidenceUri = "s3://demo/evidence/access-review-q2.csv",
                FileName = "access-review-q2.csv",
                MimeType = "text/csv",
                ReviewStatus = EvidenceReviewStatus.Pending,
                CurrentReviewerUserId = users[5].Id
            },
            new EvidenceSubmission
            {
                ObligationId = expansionObligations[8].Id,
                ObligationCycleId = expansionCycles[4].Id,
                SubmittedByUserId = users[3].Id,
                Notes = "Failover drill evidence bundle awaiting leadership review.",
                EvidenceUri = "s3://demo/evidence/failover-drill-q2.zip",
                FileName = "failover-drill-q2.zip",
                MimeType = "application/zip",
                ReviewStatus = EvidenceReviewStatus.Pending,
                CurrentReviewerUserId = users[0].Id
            },
            new EvidenceSubmission
            {
                ObligationId = obligations[3].Id,
                ObligationCycleId = baseCycles[2].Id,
                SubmittedByUserId = users[2].Id,
                Notes = "Service credit review memo and finance approval attached.",
                EvidenceUri = "s3://demo/evidence/service-credit-memo-apr.pdf",
                FileName = "service-credit-memo-apr.pdf",
                MimeType = "application/pdf",
                ReviewStatus = EvidenceReviewStatus.Approved,
                CurrentReviewerUserId = users[5].Id,
                ReviewedAt = DateTimeOffset.UtcNow.AddDays(-3)
            },
            new EvidenceSubmission
            {
                ObligationId = expansionObligations[9].Id,
                ObligationCycleId = expansionCycles[5].Id,
                SubmittedByUserId = users[2].Id,
                Notes = "Payroll exception register missing approver initials for two entries.",
                EvidenceUri = "s3://demo/evidence/payroll-exception-mar.xlsx",
                FileName = "payroll-exception-mar.xlsx",
                MimeType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                ReviewStatus = EvidenceReviewStatus.Rejected,
                CurrentReviewerUserId = users[5].Id,
                ReviewedAt = DateTimeOffset.UtcNow.AddDays(-4),
                RejectionReason = "Two payroll exceptions do not include approver initials."
            },
            new EvidenceSubmission
            {
                ObligationId = expansionObligations[11].Id,
                ObligationCycleId = expansionCycles[7].Id,
                SubmittedByUserId = users[0].Id,
                Notes = "Regional safety certification pack resubmitted after remediation follow-up.",
                EvidenceUri = "s3://demo/evidence/regional-safety-q2-pack.pdf",
                FileName = "regional-safety-q2-pack.pdf",
                MimeType = "application/pdf",
                ReviewStatus = EvidenceReviewStatus.Pending,
                CurrentReviewerUserId = users[0].Id
            }
        };
        dbContext.EvidenceSubmissions.AddRange(evidenceSubmissions);

        await dbContext.SaveChangesAsync(cancellationToken);

        dbContext.EvidenceReviews.AddRange(
            new EvidenceReview
            {
                EvidenceSubmissionId = evidenceSubmissions[1].Id,
                ReviewerUserId = users[5].Id,
                Decision = EvidenceReviewStatus.Approved,
                Notes = "Site evidence package complete and reviewer-approved."
            },
            new EvidenceReview
            {
                EvidenceSubmissionId = evidenceSubmissions[2].Id,
                ReviewerUserId = users[5].Id,
                Decision = EvidenceReviewStatus.Rejected,
                Notes = "Certification package requires a corrected appendix before closure.",
                RejectionReason = "Appendix B (vulnerability treatment status) missing."
            },
            new EvidenceReview
            {
                EvidenceSubmissionId = evidenceSubmissions[7].Id,
                ReviewerUserId = users[5].Id,
                Decision = EvidenceReviewStatus.Approved,
                Notes = "Finance memo includes reconciliation and approved service credit amount."
            },
            new EvidenceReview
            {
                EvidenceSubmissionId = evidenceSubmissions[8].Id,
                ReviewerUserId = users[5].Id,
                Decision = EvidenceReviewStatus.Rejected,
                Notes = "Supporting payroll exception worksheet requires signature remediation.",
                RejectionReason = "Missing approver initials on two exception records."
            },
            new EvidenceReview
            {
                EvidenceSubmissionId = evidenceSubmissions[9].Id,
                ReviewerUserId = users[0].Id,
                Decision = EvidenceReviewStatus.Rejected,
                Notes = "Previous regional submission was returned for incomplete remediation closure.",
                RejectionReason = "Region West annex did not include the updated inspection closure memo."
            }
        );

        dbContext.ExceptionRequests.AddRange(
            new ExceptionRequest
            {
                ObligationId = obligations[1].Id,
                ObligationCycleId = baseCycles[1].Id,
                RequestedByUserId = users[4].Id,
                Type = ExceptionType.Extension,
                Status = ExceptionStatus.Pending,
                OriginalDueDate = now.AddDays(-2),
                RequestedDueDate = now.AddDays(10),
                Justification = "Counterparty delayed SOC annex delivery."
            },
            new ExceptionRequest
            {
                ObligationId = obligations[2].Id,
                RequestedByUserId = users[2].Id,
                Type = ExceptionType.TemporaryWaiver,
                Status = ExceptionStatus.Approved,
                OriginalDueDate = now.AddDays(-4),
                NewDueDate = now.AddDays(14),
                Justification = "Incident response remediation underway.",
                ApproverUserId = users[1].Id,
                ApprovedAt = DateTimeOffset.UtcNow.AddDays(-1),
                ExpiresAt = DateTimeOffset.UtcNow.AddDays(14),
                DecisionNotes = "Approved with temporary waiver and weekly checkpoints."
            },
            new ExceptionRequest
            {
                ObligationId = expansionObligations[7].Id,
                ObligationCycleId = expansionCycles[3].Id,
                RequestedByUserId = users[0].Id,
                Type = ExceptionType.Extension,
                Status = ExceptionStatus.Pending,
                OriginalDueDate = now.AddDays(2),
                RequestedDueDate = now.AddDays(12),
                Justification = "Backbone telemetry appendix from counterparty is delayed by one review cycle."
            },
            new ExceptionRequest
            {
                ObligationId = expansionObligations[3].Id,
                ObligationCycleId = expansionCycles[1].Id,
                RequestedByUserId = users[0].Id,
                Type = ExceptionType.Extension,
                Status = ExceptionStatus.Approved,
                OriginalDueDate = now.AddDays(4),
                RequestedDueDate = now.AddDays(11),
                NewDueDate = now.AddDays(11),
                Justification = "Veridian attestation signatory changed mid-cycle.",
                ApproverUserId = users[1].Id,
                ApprovedAt = DateTimeOffset.UtcNow.AddDays(-2),
                DecisionNotes = "Extension approved with no downstream reporting delay accepted."
            },
            new ExceptionRequest
            {
                ObligationId = expansionObligations[9].Id,
                ObligationCycleId = expansionCycles[5].Id,
                RequestedByUserId = users[2].Id,
                Type = ExceptionType.TemporaryWaiver,
                Status = ExceptionStatus.Rejected,
                OriginalDueDate = now.AddDays(-3),
                Justification = "Payroll approver was unavailable during processing close.",
                ApproverUserId = users[1].Id,
                ApprovedAt = DateTimeOffset.UtcNow.AddDays(-1),
                DecisionNotes = "Rejected because alternate approver controls exist and evidence was still incomplete."
            },
            new ExceptionRequest
            {
                ObligationId = expansionObligations[13].Id,
                ObligationCycleId = expansionCycles[8].Id,
                RequestedByUserId = users[0].Id,
                Type = ExceptionType.TemporaryWaiver,
                Status = ExceptionStatus.Pending,
                OriginalDueDate = now.AddDays(8),
                Justification = "Carrier endorsement rider will not be countersigned until next week.",
                ExpiresAt = DateTimeOffset.UtcNow.AddDays(21)
            }
        );

        var serviceCreditEvents = new[]
        {
            new ServiceCreditEvent
            {
                ContractId = contracts[1].Id,
                ObligationId = obligations[2].Id,
                EventDate = now.AddDays(-6),
                Description = "Settlement window breach - April week 1",
                Amount = 18000,
                Severity = ServiceCreditSeverity.Critical,
                Status = ServiceCreditStatus.Open,
                IsBreachExposure = true,
                ReportedByUserId = users[2].Id
            },
            new ServiceCreditEvent
            {
                ContractId = contracts[0].Id,
                ObligationId = obligations[0].Id,
                EventDate = now.AddDays(-28),
                Description = "Minor latency threshold miss",
                Amount = 2500,
                Severity = ServiceCreditSeverity.Moderate,
                Status = ServiceCreditStatus.Credited,
                IsBreachExposure = false,
                ReportedByUserId = users[3].Id
            },
            new ServiceCreditEvent
            {
                ContractId = contracts[1].Id,
                ObligationId = obligations[2].Id,
                EventDate = now.AddMonths(-5).AddDays(6),
                Description = "Holiday settlement backlog credit",
                Amount = 6400,
                Severity = ServiceCreditSeverity.Major,
                Status = ServiceCreditStatus.Closed,
                IsBreachExposure = false,
                ReportedByUserId = users[2].Id
            },
            new ServiceCreditEvent
            {
                ContractId = expansionContracts[2].Id,
                ObligationId = expansionObligations[7].Id,
                EventDate = now.AddMonths(-4).AddDays(5),
                Description = "Packet-loss breach during backbone maintenance window",
                Amount = 8200,
                Severity = ServiceCreditSeverity.Major,
                Status = ServiceCreditStatus.Credited,
                IsBreachExposure = true,
                ReportedByUserId = users[0].Id
            },
            new ServiceCreditEvent
            {
                ContractId = expansionContracts[3].Id,
                ObligationId = expansionObligations[9].Id,
                EventDate = now.AddMonths(-3).AddDays(8),
                Description = "Payroll exception remediation service credit",
                Amount = 4600,
                Severity = ServiceCreditSeverity.Moderate,
                Status = ServiceCreditStatus.Credited,
                IsBreachExposure = false,
                ReportedByUserId = users[2].Id
            },
            new ServiceCreditEvent
            {
                ContractId = expansionContracts[1].Id,
                ObligationId = expansionObligations[6].Id,
                EventDate = now.AddMonths(-2).AddDays(10),
                Description = "Incident notification tabletop escalation variance",
                Amount = 7100,
                Severity = ServiceCreditSeverity.Major,
                Status = ServiceCreditStatus.Investigating,
                IsBreachExposure = true,
                ReportedByUserId = users[1].Id
            },
            new ServiceCreditEvent
            {
                ContractId = expansionContracts[2].Id,
                ObligationId = expansionObligations[8].Id,
                EventDate = now.AddMonths(-1).AddDays(4),
                Description = "Failover rehearsal timing exceeded resilience threshold",
                Amount = 9800,
                Severity = ServiceCreditSeverity.Critical,
                Status = ServiceCreditStatus.Disputed,
                IsBreachExposure = true,
                ReportedByUserId = users[0].Id
            },
            new ServiceCreditEvent
            {
                ContractId = expansionContracts[4].Id,
                ObligationId = expansionObligations[11].Id,
                EventDate = now.AddMonths(-1).AddDays(12),
                Description = "Regional remediation closure delay",
                Amount = 2400,
                Severity = ServiceCreditSeverity.Minor,
                Status = ServiceCreditStatus.Open,
                IsBreachExposure = false,
                ReportedByUserId = users[3].Id
            }
        };
        dbContext.ServiceCreditEvents.AddRange(serviceCreditEvents);

        await dbContext.SaveChangesAsync(cancellationToken);

        var renewalRecords = new[]
        {
            new RenewalRecord
            {
                ContractId = contracts[0].Id,
                RenewalWindowStart = now.AddDays(30),
                RenewalWindowEnd = now.AddDays(120),
                NoticeDeadline = now.AddDays(45),
                AutoRenew = true,
                RenewalOwnerUserId = users[3].Id,
                NegotiationStatus = RenewalNegotiationStatus.Planned,
                RiskNotes = "Auto-renew risk if notice process slips.",
                NextAction = "Schedule legal/procurement planning review.",
                LastReviewedAt = DateTimeOffset.UtcNow.AddDays(-3)
            },
            new RenewalRecord
            {
                ContractId = contracts[1].Id,
                RenewalWindowStart = now.AddDays(5),
                RenewalWindowEnd = now.AddDays(75),
                NoticeDeadline = now.AddDays(12),
                AutoRenew = false,
                RenewalOwnerUserId = users[2].Id,
                NegotiationStatus = RenewalNegotiationStatus.InNegotiation,
                RiskNotes = "Critical payment services; no fallback provider ready.",
                NextAction = "Escalate commercial terms to finance committee.",
                LastReviewedAt = DateTimeOffset.UtcNow.AddDays(-1)
            },
            new RenewalRecord
            {
                ContractId = contracts[3].Id,
                RenewalWindowStart = now.AddDays(90),
                RenewalWindowEnd = now.AddDays(180),
                NoticeDeadline = now.AddDays(100),
                AutoRenew = true,
                RenewalOwnerUserId = users[3].Id,
                NegotiationStatus = RenewalNegotiationStatus.NotStarted,
                RiskNotes = "Low renewal risk.",
                LastReviewedAt = DateTimeOffset.UtcNow.AddDays(-10)
            },
            new RenewalRecord
            {
                ContractId = expansionContracts[0].Id,
                RenewalWindowStart = now.AddDays(14),
                RenewalWindowEnd = now.AddDays(74),
                NoticeDeadline = now.AddDays(28),
                AutoRenew = true,
                RenewalOwnerUserId = users[0].Id,
                NegotiationStatus = RenewalNegotiationStatus.Planned,
                RiskNotes = "Need APAC legal sign-off before auto-renew decision.",
                NextAction = "Confirm local law update impacts with Veridian counsel.",
                LastReviewedAt = DateTimeOffset.UtcNow.AddDays(-2)
            },
            new RenewalRecord
            {
                ContractId = expansionContracts[1].Id,
                RenewalWindowStart = now.AddDays(10),
                RenewalWindowEnd = now.AddDays(55),
                NoticeDeadline = now.AddDays(18),
                AutoRenew = false,
                RenewalOwnerUserId = users[1].Id,
                NegotiationStatus = RenewalNegotiationStatus.Escalated,
                RiskNotes = "Customer is requesting enhanced processor liability language.",
                NextAction = "Prepare fallback SCC position and executive brief.",
                LastReviewedAt = DateTimeOffset.UtcNow.AddDays(-1)
            },
            new RenewalRecord
            {
                ContractId = expansionContracts[2].Id,
                RenewalWindowStart = now.AddDays(35),
                RenewalWindowEnd = now.AddDays(110),
                NoticeDeadline = now.AddDays(55),
                AutoRenew = true,
                RenewalOwnerUserId = users[0].Id,
                NegotiationStatus = RenewalNegotiationStatus.InNegotiation,
                RiskNotes = "Service credit cap and resilience annex require benchmark review.",
                NextAction = "Finalize telecom benchmark and target credit revisions.",
                LastReviewedAt = DateTimeOffset.UtcNow.AddDays(-4)
            },
            new RenewalRecord
            {
                ContractId = expansionContracts[3].Id,
                RenewalWindowStart = now.AddDays(20),
                RenewalWindowEnd = now.AddDays(80),
                NoticeDeadline = now.AddDays(33),
                AutoRenew = false,
                RenewalOwnerUserId = users[2].Id,
                NegotiationStatus = RenewalNegotiationStatus.Planned,
                RiskNotes = "Bridge letter timing remains a dependency for renewal confidence.",
                NextAction = "Confirm controls review completion before pricing review.",
                LastReviewedAt = DateTimeOffset.UtcNow.AddDays(-2)
            },
            new RenewalRecord
            {
                ContractId = expansionContracts[4].Id,
                RenewalWindowStart = now.AddDays(2),
                RenewalWindowEnd = now.AddDays(45),
                NoticeDeadline = now.AddDays(9),
                AutoRenew = false,
                RenewalOwnerUserId = users[3].Id,
                NegotiationStatus = RenewalNegotiationStatus.NotStarted,
                RiskNotes = "Regional remediation backlog must be cleared before extension discussion.",
                NextAction = "Prepare remediation closure memo for renewal board.",
                LastReviewedAt = DateTimeOffset.UtcNow.AddDays(-1)
            }
        };
        dbContext.RenewalRecords.AddRange(renewalRecords);

        await dbContext.SaveChangesAsync(cancellationToken);

        dbContext.RenewalReviews.AddRange(
            new RenewalReview
            {
                RenewalRecordId = renewalRecords[0].Id,
                ReviewerUserId = users[1].Id,
                Outcome = "Proceed",
                Notes = "Prepare non-renew fallback scenario for resilience."
            },
            new RenewalReview
            {
                RenewalRecordId = renewalRecords[1].Id,
                ReviewerUserId = users[2].Id,
                Outcome = "Escalate",
                Notes = "Commercial terms outside approved margin."
            },
            new RenewalReview
            {
                RenewalRecordId = renewalRecords[3].Id,
                ReviewerUserId = users[0].Id,
                Outcome = "Proceed with conditions",
                Notes = "Need counsel confirmation on jurisdiction update before final notice path."
            },
            new RenewalReview
            {
                RenewalRecordId = renewalRecords[4].Id,
                ReviewerUserId = users[1].Id,
                Outcome = "Escalate",
                Notes = "Customer liability language exceeds current approval thresholds."
            },
            new RenewalReview
            {
                RenewalRecordId = renewalRecords[7].Id,
                ReviewerUserId = users[3].Id,
                Outcome = "Hold",
                Notes = "Remediation backlog must close before any extension recommendation."
            }
        );

        dbContext.Comments.AddRange(
            new Comment { ResourceType = "Obligation", ResourceId = obligations[1].Id.ToString(), CreatedByUserId = users[5].Id, Body = "Security appendix incomplete; awaiting counterparty response." },
            new Comment { ResourceType = "Obligation", ResourceId = obligations[2].Id.ToString(), CreatedByUserId = users[2].Id, Body = "Daily reconciliation backlog reached 4-day threshold." },
            new Comment { ResourceType = "Contract", ResourceId = contracts[1].Id.ToString(), CreatedByUserId = users[1].Id, Body = "Escalated renewal risk to legal steering committee." },
            new Comment { ResourceType = "Obligation", ResourceId = expansionObligations[7].Id.ToString(), CreatedByUserId = users[0].Id, Body = "Latency spike is linked to maintenance reroute on corridor 3." },
            new Comment { ResourceType = "Obligation", ResourceId = expansionObligations[11].Id.ToString(), CreatedByUserId = users[3].Id, Body = "West region package resubmitted after inspection closure verification." },
            new Comment { ResourceType = "Contract", ResourceId = expansionContracts[2].Id.ToString(), CreatedByUserId = users[0].Id, Body = "Benchmarking deck prepared ahead of resilience annex negotiations." },
            new Comment { ResourceType = "Obligation", ResourceId = expansionObligations[9].Id.ToString(), CreatedByUserId = users[5].Id, Body = "Payroll support team must reattach signed exception register." },
            new Comment { ResourceType = "Contract", ResourceId = expansionContracts[0].Id.ToString(), CreatedByUserId = users[1].Id, Body = "Monthly screening attestation volume elevated after regional onboarding surge." }
        );

        dbContext.Notifications.AddRange(
            new Notification { UserId = users[4].Id, Type = NotificationType.Overdue, Title = "Overdue obligation", Message = "T+1 settlement reconciliation is overdue.", ResourceType = "Obligation", ResourceId = obligations[2].Id.ToString(), DueAt = now.AddDays(-4).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc) },
            new Notification { UserId = users[5].Id, Type = NotificationType.EvidenceReviewRequest, Title = "Evidence pending review", Message = "New SLA report evidence awaiting review.", ResourceType = "EvidenceSubmission", ResourceId = evidenceSubmissions[0].Id.ToString(), DueAt = now.AddDays(2).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc) },
            new Notification { UserId = users[3].Id, Type = NotificationType.RenewalNotice, Title = "Notice window approaching", Message = "Global Cloud Hosting enters notice window in 45 days.", ResourceType = "Contract", ResourceId = contracts[0].Id.ToString(), DueAt = now.AddDays(45).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc) },
            new Notification { UserId = users[0].Id, Type = NotificationType.EvidenceReviewRequest, Title = "Evidence review queue assigned", Message = "Three evidence submissions are pending your review decision.", ResourceType = "EvidenceSubmission", ResourceId = evidenceSubmissions[9].Id.ToString(), DueAt = now.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc) },
            new Notification { UserId = users[0].Id, Type = NotificationType.ExceptionDecision, Title = "Extension request submitted", Message = "Backbone latency report extension is awaiting review.", ResourceType = "ExceptionRequest", ResourceId = expansionObligations[7].Id.ToString(), DueAt = now.AddDays(2).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc) },
            new Notification { UserId = users[2].Id, Type = NotificationType.RiskEscalation, Title = "Payroll control breach exposure", Message = "Payroll reconciliation remains overdue and requires management attention.", ResourceType = "Obligation", ResourceId = expansionObligations[9].Id.ToString(), DueAt = now.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc) },
            new Notification { UserId = users[1].Id, Type = NotificationType.RenewalNotice, Title = "Customer DPA notice window", Message = "Customer Data Processing Addendum enters notice window in 18 days.", ResourceType = "Contract", ResourceId = expansionContracts[1].Id.ToString(), DueAt = now.AddDays(18).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc) },
            new Notification { UserId = users[3].Id, Type = NotificationType.Assignment, Title = "New resilience drill assignment", Message = "Quarterly resilience failover drill assigned to you.", ResourceType = "Obligation", ResourceId = expansionObligations[8].Id.ToString(), DueAt = now.AddDays(11).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc) }
        );

        dbContext.AuditLogs.AddRange(
            new AuditLog { ActorUserId = users[1].Id, ActionType = AuditActionType.Activate, TargetResourceType = "Contract", TargetResourceId = contracts[0].Id.ToString(), MetadataJson = SummaryJson("Activated baseline contract version after legal sign-off."), OccurredAt = DateTimeOffset.UtcNow.AddMonths(-14), CorrelationId = Guid.NewGuid().ToString("N") },
            new AuditLog { ActorUserId = users[3].Id, ActionType = AuditActionType.Assign, TargetResourceType = "Obligation", TargetResourceId = obligations[0].Id.ToString(), MetadataJson = SummaryJson("Assigned Noah Sinclair as primary owner for monthly uptime reporting."), OccurredAt = DateTimeOffset.UtcNow.AddMonths(-3), CorrelationId = Guid.NewGuid().ToString("N") },
            new AuditLog { ActorUserId = users[5].Id, ActionType = AuditActionType.Reject, TargetResourceType = "Obligation", TargetResourceId = obligations[1].Id.ToString(), MetadataJson = SummaryJson("Rejected certification package pending vulnerability appendix remediation."), OccurredAt = DateTimeOffset.UtcNow.AddDays(-2), CorrelationId = Guid.NewGuid().ToString("N") },
            new AuditLog { ActorUserId = users[4].Id, ActionType = AuditActionType.StatusChange, TargetResourceType = "Obligation", TargetResourceId = obligations[2].Id.ToString(), MetadataJson = SummaryJson("Marked overdue after T+1 settlement reconciliation missed contractual close."), OccurredAt = DateTimeOffset.UtcNow.AddDays(-4), CorrelationId = Guid.NewGuid().ToString("N") },
            new AuditLog { ActorUserId = users[0].Id, ActionType = AuditActionType.Review, TargetResourceType = "Obligation", TargetResourceId = expansionObligations[11].Id.ToString(), MetadataJson = SummaryJson("Requested corrected Region West remediation annex before safety pack approval."), OccurredAt = DateTimeOffset.UtcNow.AddDays(-1), CorrelationId = Guid.NewGuid().ToString("N") },
            new AuditLog { ActorUserId = users[0].Id, ActionType = AuditActionType.Create, TargetResourceType = "Contract", TargetResourceId = expansionContracts[2].Id.ToString(), MetadataJson = SummaryJson("Loaded resilience annex and service credit schedule for managed backbone services."), OccurredAt = DateTimeOffset.UtcNow.AddMonths(-7), CorrelationId = Guid.NewGuid().ToString("N") },
            new AuditLog { ActorUserId = users[0].Id, ActionType = AuditActionType.Update, TargetResourceType = "Contract", TargetResourceId = expansionContracts[2].Id.ToString(), MetadataJson = SummaryJson("Updated telecom benchmark assumptions and renewal prep notes."), OccurredAt = DateTimeOffset.UtcNow.AddDays(-6), CorrelationId = Guid.NewGuid().ToString("N") },
            new AuditLog { ActorUserId = users[0].Id, ActionType = AuditActionType.Assign, TargetResourceType = "Obligation", TargetResourceId = expansionObligations[7].Id.ToString(), MetadataJson = SummaryJson("Platform admin assumed direct ownership of weekly backbone reporting until vendor operations lead is onboarded."), OccurredAt = DateTimeOffset.UtcNow.AddDays(-12), CorrelationId = Guid.NewGuid().ToString("N") },
            new AuditLog { ActorUserId = users[3].Id, ActionType = AuditActionType.Review, TargetResourceType = "Obligation", TargetResourceId = expansionObligations[8].Id.ToString(), MetadataJson = SummaryJson("Resilience drill package submitted to review with corrective actions attached."), OccurredAt = DateTimeOffset.UtcNow.AddDays(-3), CorrelationId = Guid.NewGuid().ToString("N") },
            new AuditLog { ActorUserId = users[2].Id, ActionType = AuditActionType.Reject, TargetResourceType = "EvidenceSubmission", TargetResourceId = evidenceSubmissions[8].Id.ToString(), MetadataJson = SummaryJson("Rejected payroll reconciliation evidence due to missing approver initials."), OccurredAt = DateTimeOffset.UtcNow.AddDays(-4), CorrelationId = Guid.NewGuid().ToString("N") },
            new AuditLog { ActorUserId = users[0].Id, ActionType = AuditActionType.Create, TargetResourceType = "Obligation", TargetResourceId = expansionObligations[0].Id.ToString(), MetadataJson = SummaryJson("Created annual disaster recovery attestation obligation for 2026 continuity cycle."), OccurredAt = DateTimeOffset.UtcNow.AddMonths(-2), CorrelationId = Guid.NewGuid().ToString("N") },
            new AuditLog { ActorUserId = users[1].Id, ActionType = AuditActionType.Review, TargetResourceType = "Contract", TargetResourceId = expansionContracts[1].Id.ToString(), MetadataJson = SummaryJson("Escalated DPA renewal language to legal leadership for liability review."), OccurredAt = DateTimeOffset.UtcNow.AddDays(-2), CorrelationId = Guid.NewGuid().ToString("N") },
            new AuditLog { ActorUserId = users[0].Id, ActionType = AuditActionType.StatusChange, TargetResourceType = "Obligation", TargetResourceId = expansionObligations[13].Id.ToString(), MetadataJson = SummaryJson("Moved insurance endorsement renewal to at-risk after carrier rider delay."), OccurredAt = DateTimeOffset.UtcNow.AddDays(-1), CorrelationId = Guid.NewGuid().ToString("N") }
        );

        await dbContext.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Demo seed completed.");
    }

    private static async Task EnsureRowVersionDefaultsAsync(ObligraDbContext dbContext, CancellationToken cancellationToken)
    {
        if (!dbContext.Database.IsNpgsql())
        {
            return;
        }

        var tableNames = dbContext.Model.GetEntityTypes()
            .Where(entityType => typeof(EntityBase).IsAssignableFrom(entityType.ClrType))
            .Select(entityType => entityType.GetTableName())
            .Where(tableName => !string.IsNullOrWhiteSpace(tableName))
            .Distinct()
            .ToArray();

        foreach (var tableName in tableNames)
        {
            var quotedTableName = "\"" + tableName!.Replace("\"", "\"\"") + "\"";
            var sql = "ALTER TABLE " + quotedTableName + " ALTER COLUMN \"RowVersion\" SET DEFAULT '\\x'::bytea;";

            await dbContext.Database.ExecuteSqlRawAsync(
                sql,
                cancellationToken);
        }
    }

    private static string SummaryJson(string summary)
    {
        return JsonSerializer.Serialize(new { summary });
    }
}
