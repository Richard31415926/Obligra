using Microsoft.EntityFrameworkCore;
using Obligra.Api.Domain.Entities;

namespace Obligra.Api.Data;

public sealed class ObligraDbContext(DbContextOptions<ObligraDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Counterparty> Counterparties => Set<Counterparty>();
    public DbSet<Contract> Contracts => Set<Contract>();
    public DbSet<ContractVersion> ContractVersions => Set<ContractVersion>();
    public DbSet<ContractDocument> ContractDocuments => Set<ContractDocument>();
    public DbSet<ContractParty> ContractParties => Set<ContractParty>();
    public DbSet<Obligation> Obligations => Set<Obligation>();
    public DbSet<ObligationDependency> ObligationDependencies => Set<ObligationDependency>();
    public DbSet<ObligationAssignment> ObligationAssignments => Set<ObligationAssignment>();
    public DbSet<ObligationCycle> ObligationCycles => Set<ObligationCycle>();
    public DbSet<Milestone> Milestones => Set<Milestone>();
    public DbSet<EvidenceSubmission> EvidenceSubmissions => Set<EvidenceSubmission>();
    public DbSet<EvidenceReview> EvidenceReviews => Set<EvidenceReview>();
    public DbSet<ExceptionRequest> ExceptionRequests => Set<ExceptionRequest>();
    public DbSet<ServiceCreditEvent> ServiceCreditEvents => Set<ServiceCreditEvent>();
    public DbSet<RenewalRecord> RenewalRecords => Set<RenewalRecord>();
    public DbSet<RenewalReview> RenewalReviews => Set<RenewalReview>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<Comment> Comments => Set<Comment>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<Tag> Tags => Set<Tag>();
    public DbSet<ContractTag> ContractTags => Set<ContractTag>();
    public DbSet<FeatureFlag> FeatureFlags => Set<FeatureFlag>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    // Define relational constraints and indexes for the API's lookup and queue access patterns.
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasPostgresExtension("uuid-ossp");

        modelBuilder.Entity<UserRole>().HasKey(x => new { x.UserId, x.RoleId });
        modelBuilder.Entity<RolePermission>().HasKey(x => new { x.RoleId, x.PermissionId });
        modelBuilder.Entity<ContractTag>().HasKey(x => new { x.ContractId, x.TagId });

        modelBuilder.Entity<User>()
            .HasIndex(x => x.Email)
            .IsUnique();
        modelBuilder.Entity<Role>()
            .HasIndex(x => x.Name)
            .IsUnique();
        modelBuilder.Entity<Permission>()
            .HasIndex(x => x.Code)
            .IsUnique();

        modelBuilder.Entity<Contract>()
            .HasIndex(x => x.ContractNumber)
            .IsUnique();
        modelBuilder.Entity<Contract>()
            .HasIndex(x => new { x.Status, x.RiskTier });
        modelBuilder.Entity<Contract>()
            .HasIndex(x => new { x.CounterpartyId, x.ExpirationDate });
        modelBuilder.Entity<Contract>()
            .HasIndex(x => new { x.OwnerUserId, x.Status });

        modelBuilder.Entity<ContractVersion>()
            .HasIndex(x => new { x.ContractId, x.VersionNumber })
            .IsUnique();
        modelBuilder.Entity<ContractVersion>()
            .Property(x => x.SnapshotJson)
            .HasColumnType("jsonb");

        modelBuilder.Entity<Obligation>()
            .HasIndex(x => new { x.ContractId, x.Status });
        modelBuilder.Entity<Obligation>()
            .HasIndex(x => new { x.OwnerUserId, x.Status, x.DueDate });
        modelBuilder.Entity<Obligation>()
            .HasIndex(x => new { x.Category, x.Status });

        modelBuilder.Entity<ObligationDependency>()
            .HasIndex(x => new { x.PredecessorObligationId, x.DependentObligationId })
            .IsUnique();

        modelBuilder.Entity<ObligationCycle>()
            .HasIndex(x => new { x.ObligationId, x.PeriodStart, x.PeriodEnd })
            .IsUnique();
        modelBuilder.Entity<ObligationCycle>()
            .HasIndex(x => new { x.DueDate, x.Status });

        modelBuilder.Entity<EvidenceSubmission>()
            .HasIndex(x => new { x.ReviewStatus, x.CurrentReviewerUserId, x.CreatedAt });

        modelBuilder.Entity<ExceptionRequest>()
            .HasIndex(x => new { x.Status, x.Type, x.CreatedAt });

        modelBuilder.Entity<RenewalRecord>()
            .HasIndex(x => new { x.NoticeDeadline, x.NegotiationStatus });

        modelBuilder.Entity<ServiceCreditEvent>()
            .HasIndex(x => new { x.EventDate, x.Severity, x.IsBreachExposure });

        modelBuilder.Entity<Notification>()
            .HasIndex(x => new { x.UserId, x.IsRead, x.CreatedAt });

        modelBuilder.Entity<Comment>()
            .HasIndex(x => new { x.ResourceType, x.ResourceId, x.CreatedAt });

        modelBuilder.Entity<AuditLog>()
            .HasIndex(x => new { x.TargetResourceType, x.TargetResourceId, x.OccurredAt });
        modelBuilder.Entity<AuditLog>()
            .HasIndex(x => new { x.ActorUserId, x.OccurredAt });
        modelBuilder.Entity<AuditLog>()
            .Property(x => x.MetadataJson)
            .HasColumnType("jsonb");

        modelBuilder.Entity<Tag>()
            .HasIndex(x => new { x.Name, x.Category })
            .IsUnique();

        modelBuilder.Entity<FeatureFlag>()
            .HasIndex(x => x.Key)
            .IsUnique();

        modelBuilder.Entity<OutboxMessage>()
            .HasIndex(x => new { x.Status, x.NextAttemptAt, x.OccurredAt });
        modelBuilder.Entity<OutboxMessage>()
            .HasIndex(x => new { x.AggregateType, x.AggregateId, x.OccurredAt });
        modelBuilder.Entity<OutboxMessage>()
            .Property(x => x.PayloadJson)
            .HasColumnType("jsonb");

        modelBuilder.Entity<Contract>()
            .HasOne(x => x.Counterparty)
            .WithMany(x => x.Contracts)
            .HasForeignKey(x => x.CounterpartyId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Contract>()
            .HasOne(x => x.OwnerUser)
            .WithMany()
            .HasForeignKey(x => x.OwnerUserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<ObligationDependency>()
            .HasOne(x => x.PredecessorObligation)
            .WithMany(x => x.DependencyDependents)
            .HasForeignKey(x => x.PredecessorObligationId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<ObligationDependency>()
            .HasOne(x => x.DependentObligation)
            .WithMany(x => x.DependencyPredecessors)
            .HasForeignKey(x => x.DependentObligationId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Obligation>()
            .HasOne(x => x.OwnerUser)
            .WithMany()
            .HasForeignKey(x => x.OwnerUserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Obligation>()
            .HasOne(x => x.ReviewerUser)
            .WithMany()
            .HasForeignKey(x => x.ReviewerUserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<EvidenceSubmission>()
            .HasOne(x => x.SubmittedByUser)
            .WithMany()
            .HasForeignKey(x => x.SubmittedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<EvidenceSubmission>()
            .HasOne(x => x.CurrentReviewerUser)
            .WithMany()
            .HasForeignKey(x => x.CurrentReviewerUserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<RefreshToken>()
            .HasIndex(x => x.TokenHash)
            .IsUnique();

        modelBuilder.Entity<RefreshToken>()
            .HasOne(x => x.User)
            .WithMany(x => x.RefreshTokens)
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // Use application-generated row versions so EF can detect stale writes.
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (!typeof(EntityBase).IsAssignableFrom(entityType.ClrType))
            {
                continue;
            }

            modelBuilder.Entity(entityType.ClrType)
                .Property(nameof(EntityBase.RowVersion))
                .IsConcurrencyToken()
                .ValueGeneratedNever();
        }
    }

    // Apply tracked-entity metadata before persisting workflow changes.
    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        ApplyTimestamps();
        return await base.SaveChangesAsync(cancellationToken);
    }

    public override int SaveChanges()
    {
        ApplyTimestamps();
        return base.SaveChanges();
    }

    private void ApplyTimestamps()
    {
        var entries = ChangeTracker
            .Entries<EntityBase>()
            .Where(x => x.State is EntityState.Added or EntityState.Modified);

        foreach (var entry in entries)
        {
            entry.Entity.UpdatedAt = DateTimeOffset.UtcNow;
            // Replace the concurrency token on each change so stale writers can be detected without a database-generated value.
            entry.Entity.RowVersion = Guid.NewGuid().ToByteArray();
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedAt = DateTimeOffset.UtcNow;
            }
        }
    }
}
