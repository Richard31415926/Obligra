using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Obligra.Api.Extensions;
using Obligra.Api.Middleware;
using Obligra.Api.Seed;
using Serilog;

var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddCloudConnectionStrings();

builder.Host.UseSerilog((context, configuration) =>
{
    configuration.ReadFrom.Configuration(context.Configuration);
});

builder.Services.AddObligraCore(builder.Configuration);

var app = builder.Build();

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseSerilogRequestLogging();
app.UseMiddleware<GlobalExceptionMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("ClientApps");
app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false
}).AllowAnonymous();
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = registration => registration.Tags.Contains("ready")
}).AllowAnonymous();
app.MapHealthChecks("/health").AllowAnonymous();
app.MapControllers();

await SeedDataRunner.RunAsync(app.Services, CancellationToken.None);

app.Run();

public partial class Program;
