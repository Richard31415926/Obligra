using Obligra.Api.Domain.Enums;
using Obligra.Api.DTOs.Common;

namespace Obligra.Api.DTOs.Renewals;

// Allow renewal filters and pagination to run on the server.
public sealed class RenewalListQuery : PagedRequest
{
    public RenewalNegotiationStatus? NegotiationStatus { get; set; }
    public bool? AutoRenew { get; set; }
    public DateOnly? NoticeBefore { get; set; }
    public Guid? RenewalOwnerUserId { get; set; }
}
