namespace Obligra.Api.Domain.Enums;

// Give the permission catalog a stable identifier for each supported role.
public enum RoleName
{
    PlatformAdmin = 1,
    LegalManager = 2,
    ProcurementManager = 3,
    ContractOwner = 4,
    ObligationOwner = 5,
    Reviewer = 6,
    ReadOnlyAuditor = 7
}
