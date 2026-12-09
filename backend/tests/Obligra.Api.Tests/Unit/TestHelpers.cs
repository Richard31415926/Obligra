// Centralize test context construction and fixture setup for workflow tests.
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Obligra.Api.Data;
using Obligra.Api.Domain.Enums;
using Obligra.Api.Services.Workflows;

namespace Obligra.Api.Tests.Unit;

internal static class TestHelpers
{
    public static ObligraDbContext BuildDbContext(string name)
    {
        var options = new DbContextOptionsBuilder<ObligraDbContext>()
            .UseInMemoryDatabase(name)
            .Options;

        return new ObligraDbContext(options);
    }

    public static IAuditService BuildAuditService(ObligraDbContext dbContext)
    {
        var accessor = new HttpContextAccessor
        {
            HttpContext = new DefaultHttpContext { TraceIdentifier = Guid.NewGuid().ToString("N") }
        };

        return new AuditService(dbContext, accessor);
    }
}

internal static class RoleCodes
{
    public const string PlatformAdmin = "PLATFORM_ADMIN";
}
