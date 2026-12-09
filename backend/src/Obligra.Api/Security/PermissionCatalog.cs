using Obligra.Api.Domain.Enums;

namespace Obligra.Api.Security;

public static class PermissionCatalog
{
    public const string UsersRead = "users.read";
    public const string UsersWrite = "users.write";
    public const string ContractsRead = "contracts.read";
    public const string ContractsWrite = "contracts.write";
    public const string ContractsActivate = "contracts.activate";
    public const string ObligationsRead = "obligations.read";
    public const string ObligationsWrite = "obligations.write";
    public const string ObligationsAssign = "obligations.assign";
    public const string EvidenceSubmit = "evidence.submit";
    public const string EvidenceReview = "evidence.review";
    public const string ExceptionsRequest = "exceptions.request";
    public const string ExceptionsReview = "exceptions.review";
    public const string RenewalsRead = "renewals.read";
    public const string RenewalsWrite = "renewals.write";
    public const string NotificationsRead = "notifications.read";
    public const string NotificationsWrite = "notifications.write";
    public const string AuditRead = "audit.read";
    public const string DashboardRead = "dashboard.read";
    public const string FeatureFlagsWrite = "featureflags.write";

    public static readonly string[] All =
    [
        UsersRead,
        UsersWrite,
        ContractsRead,
        ContractsWrite,
        ContractsActivate,
        ObligationsRead,
        ObligationsWrite,
        ObligationsAssign,
        EvidenceSubmit,
        EvidenceReview,
        ExceptionsRequest,
        ExceptionsReview,
        RenewalsRead,
        RenewalsWrite,
        NotificationsRead,
        NotificationsWrite,
        AuditRead,
        DashboardRead,
        FeatureFlagsWrite
    ];

    // Roles bundle permissions; API policies check the capability needed for each operation.
    public static readonly IReadOnlyDictionary<RoleName, string[]> RoleMap = new Dictionary<RoleName, string[]>
    {
        [RoleName.PlatformAdmin] = All,
        [RoleName.LegalManager] =
        [
            ContractsRead, ContractsWrite, ContractsActivate,
            ObligationsRead, ObligationsWrite, ObligationsAssign,
            EvidenceReview,
            ExceptionsReview,
            RenewalsRead, RenewalsWrite,
            NotificationsRead, NotificationsWrite,
            AuditRead,
            DashboardRead
        ],
        [RoleName.ProcurementManager] =
        [
            ContractsRead, ContractsWrite,
            ObligationsRead, ObligationsWrite, ObligationsAssign,
            EvidenceReview,
            ExceptionsReview,
            RenewalsRead, RenewalsWrite,
            NotificationsRead, NotificationsWrite,
            DashboardRead
        ],
        [RoleName.ContractOwner] =
        [
            ContractsRead, ContractsWrite,
            ObligationsRead, ObligationsWrite, ObligationsAssign,
            EvidenceReview,
            ExceptionsReview,
            RenewalsRead, RenewalsWrite,
            NotificationsRead, NotificationsWrite,
            DashboardRead
        ],
        [RoleName.ObligationOwner] =
        [
            ContractsRead,
            ObligationsRead, ObligationsWrite,
            EvidenceSubmit,
            ExceptionsRequest,
            NotificationsRead, NotificationsWrite
        ],
        [RoleName.Reviewer] =
        [
            ContractsRead,
            ObligationsRead,
            EvidenceReview,
            ExceptionsReview,
            NotificationsRead, NotificationsWrite
        ],
        [RoleName.ReadOnlyAuditor] =
        [
            ContractsRead,
            ObligationsRead,
            RenewalsRead,
            NotificationsRead,
            AuditRead,
            DashboardRead
        ]
    };
}
