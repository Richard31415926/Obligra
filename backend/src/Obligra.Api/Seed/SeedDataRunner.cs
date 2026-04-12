using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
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
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("SeedData");

        if (!seedOptions.Value.RunOnStartup)
        {
            logger.LogInformation("Seed data skipped (RunOnStartup=false).");
            return;
        }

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

        var users = new[]
        {
            new User { FullName = "Avery Sloan", Email = "admin@obligra.demo", Department = "Platform", PasswordHash = BCrypt.Net.BCrypt.HashPassword(DemoPassword) },
            new User { FullName = "Maya Patel", Email = "legal.manager@obligra.demo", Department = "Legal", PasswordHash = BCrypt.Net.BCrypt.HashPassword(DemoPassword) },
            new User { FullName = "Jonas Kim", Email = "procurement.manager@obligra.demo", Department = "Procurement", PasswordHash = BCrypt.Net.BCrypt.HashPassword(DemoPassword) },
            new User { FullName = "Leah Romero", Email = "contract.owner@obligra.demo", Department = "Vendor Ops", PasswordHash = BCrypt.Net.BCrypt.HashPassword(DemoPassword) },
            new User { FullName = "Noah Sinclair", Email = "obligation.owner@obligra.demo", Department = "Operations", PasswordHash = BCrypt.Net.BCrypt.HashPassword(DemoPassword) },
            new User { FullName = "Priya Nwosu", Email = "reviewer@obligra.demo", Department = "Compliance", PasswordHash = BCrypt.Net.BCrypt.HashPassword(DemoPassword) },
            new User { FullName = "Ethan Brooks", Email = "auditor@obligra.demo", Department = "Internal Audit", PasswordHash = BCrypt.Net.BCrypt.HashPassword(DemoPassword) }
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
            new Counterparty { Name = "Regal Compliance Labs", Type = CounterpartyType.Customer, Region = "UK", RiskRating = "High", IsStrategic = false }
        };
        dbContext.Counterparties.AddRange(counterparties);

        var tags = new[]
        {
            new Tag { Name = "Critical SLA", Category = "Risk", ColorHex = "#dc2626" },
            new Tag { Name = "Financial Controls", Category = "Compliance", ColorHex = "#0f766e" },
            new Tag { Name = "Auto-Renew", Category = "Renewal", ColorHex = "#7c3aed" },
            new Tag { Name = "Data Residency", Category = "Legal", ColorHex = "#2563eb" }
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

        dbContext.ContractTags.AddRange(
            new ContractTag { ContractId = contracts[0].Id, TagId = tags[0].Id },
            new ContractTag { ContractId = contracts[0].Id, TagId = tags[2].Id },
            new ContractTag { ContractId = contracts[1].Id, TagId = tags[0].Id },
            new ContractTag { ContractId = contracts[1].Id, TagId = tags[1].Id },
            new ContractTag { ContractId = contracts[4].Id, TagId = tags[3].Id }
        );

        dbContext.ContractVersions.AddRange(
            new ContractVersion { ContractId = contracts[0].Id, VersionNumber = 1, IsCurrent = true, ChangeSummary = "Activated baseline version.", SnapshotJson = "{}", ActivatedAt = DateTimeOffset.UtcNow.AddMonths(-14), ActivatedByUserId = users[1].Id },
            new ContractVersion { ContractId = contracts[1].Id, VersionNumber = 3, IsCurrent = true, ChangeSummary = "Updated service credit schedule.", SnapshotJson = "{}", ActivatedAt = DateTimeOffset.UtcNow.AddMonths(-5), ActivatedByUserId = users[2].Id },
            new ContractVersion { ContractId = contracts[2].Id, VersionNumber = 1, IsCurrent = true, ChangeSummary = "Awaiting legal approval.", SnapshotJson = "{}" },
            new ContractVersion { ContractId = contracts[3].Id, VersionNumber = 2, IsCurrent = true, ChangeSummary = "Annual pricing addendum.", SnapshotJson = "{}", ActivatedAt = DateTimeOffset.UtcNow.AddMonths(-9), ActivatedByUserId = users[3].Id },
            new ContractVersion { ContractId = contracts[4].Id, VersionNumber = 1, IsCurrent = true, ChangeSummary = "Initial draft.", SnapshotJson = "{}" }
        );

        dbContext.ContractDocuments.AddRange(
            new ContractDocument { ContractId = contracts[0].Id, FileName = "msa-nimbus-v1.pdf", DocumentType = "Master Agreement", MimeType = "application/pdf", StorageKey = "docs/msa-nimbus-v1.pdf", UploadedByUserId = users[1].Id },
            new ContractDocument { ContractId = contracts[1].Id, FileName = "payment-services-amendment.pdf", DocumentType = "Amendment", MimeType = "application/pdf", StorageKey = "docs/payment-services-amendment.pdf", UploadedByUserId = users[2].Id },
            new ContractDocument { ContractId = contracts[2].Id, FileName = "sow-q3-framework.docx", DocumentType = "SOW", MimeType = "application/vnd.openxmlformats-officedocument.wordprocessingml.document", StorageKey = "docs/sow-q3-framework.docx", UploadedByUserId = users[3].Id }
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
                Status = ObligationStatus.InProgress,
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
                Status = ObligationStatus.UnderReview,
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

        dbContext.ObligationDependencies.Add(
            new ObligationDependency
            {
                PredecessorObligationId = obligations[0].Id,
                DependentObligationId = obligations[1].Id,
                DependencyType = DependencyType.FinishToStart,
                IsHardBlock = true
            });

        dbContext.ObligationAssignments.AddRange(
            new ObligationAssignment { ObligationId = obligations[0].Id, AssignedUserId = users[4].Id, AssignedByUserId = users[3].Id, AssignmentRole = "Owner", IsPrimary = true },
            new ObligationAssignment { ObligationId = obligations[2].Id, AssignedUserId = users[4].Id, AssignedByUserId = users[2].Id, AssignmentRole = "Owner", IsPrimary = true },
            new ObligationAssignment { ObligationId = obligations[3].Id, AssignedUserId = users[2].Id, AssignedByUserId = users[3].Id, AssignmentRole = "Owner", IsPrimary = true }
        );

        var now = DateOnly.FromDateTime(DateTime.UtcNow);
        dbContext.ObligationCycles.AddRange(
            new ObligationCycle { ObligationId = obligations[0].Id, CycleLabel = "Current Month", PeriodStart = now.AddMonths(-1), PeriodEnd = now, DueDate = now.AddDays(5), Status = ObligationStatus.Active, RiskScore = 24 },
            new ObligationCycle { ObligationId = obligations[1].Id, CycleLabel = "Q1", PeriodStart = now.AddMonths(-3), PeriodEnd = now, DueDate = now.AddDays(-2), Status = ObligationStatus.AtRisk, RiskScore = 72 },
            new ObligationCycle { ObligationId = obligations[3].Id, CycleLabel = "Current Month", PeriodStart = now.AddMonths(-1), PeriodEnd = now, DueDate = now.AddDays(7), Status = ObligationStatus.InProgress, RiskScore = 41 },
            new ObligationCycle { ObligationId = obligations[5].Id, CycleLabel = "Current Month", PeriodStart = now.AddMonths(-1), PeriodEnd = now, DueDate = now.AddDays(3), Status = ObligationStatus.UnderReview, RiskScore = 21 }
        );

        await dbContext.SaveChangesAsync(cancellationToken);

        var activeCycles = await dbContext.ObligationCycles.ToListAsync(cancellationToken);
        dbContext.EvidenceSubmissions.AddRange(
            new EvidenceSubmission
            {
                ObligationId = obligations[0].Id,
                ObligationCycleId = activeCycles[0].Id,
                SubmittedByUserId = users[4].Id,
                Notes = "SLA report package with signed PDF.",
                EvidenceUri = "s3://demo/evidence/sla-report-march.pdf",
                FileName = "sla-report-march.pdf",
                MimeType = "application/pdf",
                ReviewStatus = EvidenceReviewStatus.Pending,
                CurrentReviewerUserId = users[5].Id
            },
            new EvidenceSubmission
            {
                ObligationId = obligations[5].Id,
                ObligationCycleId = activeCycles[3].Id,
                SubmittedByUserId = users[4].Id,
                Notes = "Maintenance logs complete.",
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
                ObligationCycleId = activeCycles[1].Id,
                SubmittedByUserId = users[4].Id,
                Notes = "Certification package missing appendix.",
                EvidenceUri = "s3://demo/evidence/cert-q1.zip",
                FileName = "cert-q1.zip",
                MimeType = "application/zip",
                ReviewStatus = EvidenceReviewStatus.Rejected,
                CurrentReviewerUserId = users[5].Id,
                ReviewedAt = DateTimeOffset.UtcNow.AddDays(-2),
                RejectionReason = "Appendix B (vulnerability treatment status) missing."
            }
        );

        dbContext.ExceptionRequests.AddRange(
            new ExceptionRequest
            {
                ObligationId = obligations[1].Id,
                ObligationCycleId = activeCycles[1].Id,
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
            }
        );

        dbContext.ServiceCreditEvents.AddRange(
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
            }
        );

        dbContext.RenewalRecords.AddRange(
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
            }
        );

        await dbContext.SaveChangesAsync(cancellationToken);

        var renewalRecords = await dbContext.RenewalRecords.ToListAsync(cancellationToken);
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
            }
        );

        dbContext.Comments.AddRange(
            new Comment { ResourceType = "Obligation", ResourceId = obligations[1].Id.ToString(), CreatedByUserId = users[5].Id, Body = "Security appendix incomplete; awaiting counterparty response." },
            new Comment { ResourceType = "Obligation", ResourceId = obligations[2].Id.ToString(), CreatedByUserId = users[2].Id, Body = "Daily reconciliation backlog reached 4-day threshold." },
            new Comment { ResourceType = "Contract", ResourceId = contracts[1].Id.ToString(), CreatedByUserId = users[1].Id, Body = "Escalated renewal risk to legal steering committee." }
        );

        dbContext.Notifications.AddRange(
            new Notification { UserId = users[4].Id, Type = NotificationType.Overdue, Title = "Overdue obligation", Message = "T+1 settlement reconciliation is overdue.", ResourceType = "Obligation", ResourceId = obligations[2].Id.ToString(), DueAt = now.AddDays(-4).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc) },
            new Notification { UserId = users[5].Id, Type = NotificationType.EvidenceReviewRequest, Title = "Evidence pending review", Message = "New SLA report evidence awaiting review.", ResourceType = "EvidenceSubmission", ResourceId = dbContext.EvidenceSubmissions.Local.First().Id.ToString(), DueAt = now.AddDays(2).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc) },
            new Notification { UserId = users[3].Id, Type = NotificationType.RenewalNotice, Title = "Notice window approaching", Message = "Global Cloud Hosting enters notice window in 45 days.", ResourceType = "Contract", ResourceId = contracts[0].Id.ToString(), DueAt = now.AddDays(45).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc) }
        );

        dbContext.AuditLogs.AddRange(
            new AuditLog { ActorUserId = users[1].Id, ActionType = AuditActionType.Activate, TargetResourceType = "Contract", TargetResourceId = contracts[0].Id.ToString(), MetadataJson = "{\"event\":\"activated\"}", OccurredAt = DateTimeOffset.UtcNow.AddMonths(-14), CorrelationId = Guid.NewGuid().ToString("N") },
            new AuditLog { ActorUserId = users[4].Id, ActionType = AuditActionType.StatusChange, TargetResourceType = "Obligation", TargetResourceId = obligations[2].Id.ToString(), MetadataJson = "{\"status\":\"Overdue\"}", OccurredAt = DateTimeOffset.UtcNow.AddDays(-4), CorrelationId = Guid.NewGuid().ToString("N") },
            new AuditLog { ActorUserId = users[5].Id, ActionType = AuditActionType.Reject, TargetResourceType = "EvidenceSubmission", TargetResourceId = dbContext.EvidenceSubmissions.Local.Last().Id.ToString(), MetadataJson = "{\"reason\":\"Missing appendix\"}", OccurredAt = DateTimeOffset.UtcNow.AddDays(-2), CorrelationId = Guid.NewGuid().ToString("N") }
        );

        await dbContext.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Seed completed. Demo password for all demo users: {Password}", DemoPassword);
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
}
