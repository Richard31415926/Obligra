namespace Obligra.Api.Domain.Enums;

// Distinguish deadline extensions from temporary or permanent waivers.
public enum ExceptionType
{
    Extension = 1,
    TemporaryWaiver = 2,
    PermanentWaiver = 3
}
