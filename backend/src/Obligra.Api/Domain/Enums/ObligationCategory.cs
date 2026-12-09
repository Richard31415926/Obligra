namespace Obligra.Api.Domain.Enums;

// Group obligations by the kind of contractual commitment they represent.
public enum ObligationCategory
{
    Sla = 1,
    Reporting = 2,
    Payment = 3,
    Notice = 4,
    Certification = 5,
    Insurance = 6,
    ServiceLevel = 7,
    Security = 8,
    Governance = 9,
    Regulatory = 10
}
