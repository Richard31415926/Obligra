using System.Text;
using Amazon;
using Amazon.SQS;
using Azure.Identity;
using Azure.Messaging.ServiceBus;
using FluentValidation;
using FluentValidation.AspNetCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Obligra.Api.Data;
using Obligra.Api.Options;
using Obligra.Api.Policies;
using Obligra.Api.Security;
using Obligra.Api.Services.Auth;
using Obligra.Api.Services.Messaging;
using Obligra.Api.Services.Risk;
using Obligra.Api.Services.Workflows;

namespace Obligra.Api.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddObligraCore(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.Configure<RiskOptions>(configuration.GetSection(RiskOptions.SectionName));
        services.Configure<SeedOptions>(configuration.GetSection(SeedOptions.SectionName));
        services.Configure<CorsOptions>(configuration.GetSection(CorsOptions.SectionName));
        services.AddOptions<MessagingOptions>()
            .Bind(configuration.GetSection(MessagingOptions.SectionName))
            .Validate(options => options.BatchSize is > 0 and <= 100, "Messaging BatchSize must be between 1 and 100.")
            .Validate(options => options.MaxAttempts is > 0 and <= 20, "Messaging MaxAttempts must be between 1 and 20.")
            .ValidateOnStart();

        var postgres = configuration.GetConnectionString("Postgres")
            ?? throw new InvalidOperationException("Postgres connection string missing.");
        var redis = configuration.GetConnectionString("Redis")
            ?? throw new InvalidOperationException("Redis connection string missing.");

        services.AddDbContext<ObligraDbContext>(options => options.UseNpgsql(postgres));

        services.AddStackExchangeRedisCache(options => { options.Configuration = redis; });

        var corsOptions = configuration.GetSection(CorsOptions.SectionName).Get<CorsOptions>() ?? new CorsOptions();
        services.AddCors(options =>
        {
            options.AddPolicy("ClientApps", policy =>
            {
                policy.WithOrigins(corsOptions.AllowedOrigins)
                    .AllowAnyHeader()
                    .AllowAnyMethod();
            });
        });

        // Keep the database, cache and outbox checks on the readiness path.
        var healthChecks = services.AddHealthChecks()
            .AddNpgSql(postgres, tags: ["ready"])
            .AddRedis(redis, tags: ["ready"])
            .AddCheck<OutboxHealthCheck>("outbox", tags: ["ready"]);

        services.AddHttpContextAccessor();
        services.AddSingleton<IAuthorizationHandler, PermissionAuthorizationHandler>();

        services
            .AddControllers()
            .AddJsonOptions(options =>
            {
                options.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
            });

        services.AddFluentValidationAutoValidation();
        services.AddValidatorsFromAssemblyContaining<Program>();

        services.AddScoped<ICurrentUserAccessor, CurrentUserAccessor>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddSingleton<AccountInvitation>();
        services.AddScoped<IAuditService, AuditService>();
        services.AddScoped<IObligationWorkflowService, ObligationWorkflowService>();
        services.AddScoped<IRenewalRiskService, RenewalRiskService>();
        services.AddScoped<IDashboardService, DashboardService>();

        var messagingOptions = configuration.GetSection(MessagingOptions.SectionName).Get<MessagingOptions>()
            ?? new MessagingOptions();

        // Select the delivery transport at startup so business workflows do not depend on a cloud SDK.
        if (messagingOptions.Transport.Equals("AwsSqs", StringComparison.OrdinalIgnoreCase))
        {
            if (string.IsNullOrWhiteSpace(messagingOptions.QueueUrl))
            {
                throw new InvalidOperationException(
                    "Messaging QueueUrl is required when AwsSqs transport is selected.");
            }

            var sqsConfiguration = new AmazonSQSConfig
            {
                RegionEndpoint = RegionEndpoint.GetBySystemName(messagingOptions.Region)
            };

            if (!string.IsNullOrWhiteSpace(messagingOptions.ServiceUrl))
            {
                sqsConfiguration.ServiceURL = messagingOptions.ServiceUrl;
                sqsConfiguration.AuthenticationRegion = messagingOptions.Region;
            }

            services.AddSingleton<IAmazonSQS>(_ => new AmazonSQSClient(sqsConfiguration));
            services.AddSingleton<IMessageBusPublisher, AwsSqsMessagePublisher>();
            healthChecks.AddCheck<AwsSqsHealthCheck>("aws-sqs", tags: ["ready"]);
        }
        else if (messagingOptions.Transport.Equals("AzureServiceBus", StringComparison.OrdinalIgnoreCase))
        {
            if (!string.IsNullOrWhiteSpace(messagingOptions.ConnectionString))
            {
                services.AddSingleton(new ServiceBusClient(messagingOptions.ConnectionString));
            }
            else if (!string.IsNullOrWhiteSpace(messagingOptions.FullyQualifiedNamespace))
            {
                services.AddSingleton(new ServiceBusClient(
                    messagingOptions.FullyQualifiedNamespace,
                    new DefaultAzureCredential()));
            }
            else
            {
                throw new InvalidOperationException(
                    "Messaging requires ConnectionString or FullyQualifiedNamespace when AzureServiceBus transport is selected.");
            }

            services.AddSingleton<IMessageBusPublisher, AzureServiceBusMessagePublisher>();
        }
        else
        {
            services.AddSingleton<IMessageBusPublisher, LoggingMessageBusPublisher>();
        }

        services.AddHostedService<OutboxPublisherBackgroundService>();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                var jwtOptions = configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>()
                    ?? throw new InvalidOperationException("JWT options are not configured.");

                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = jwtOptions.Issuer,
                    ValidAudience = jwtOptions.Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.SigningKey)),
                    ClockSkew = TimeSpan.FromSeconds(30)
                };
            });

        services.AddAuthorization(options =>
        {
            options.FallbackPolicy = new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .Build();

            foreach (var permission in PermissionCatalog.All)
            {
                options.AddPolicy(permission, policy =>
                {
                    policy.Requirements.Add(new PermissionRequirement(permission));
                });
            }
        });

        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "Obligra API",
                Version = "v1",
                Description = "Enterprise contract obligation operations platform API"
            });

            var jwtSecurityScheme = new OpenApiSecurityScheme
            {
                Scheme = "bearer",
                BearerFormat = "JWT",
                Name = "Authorization",
                In = ParameterLocation.Header,
                Type = SecuritySchemeType.Http,
                Description = "JWT Authorization header using the Bearer scheme.",
                Reference = new OpenApiReference
                {
                    Id = JwtBearerDefaults.AuthenticationScheme,
                    Type = ReferenceType.SecurityScheme
                }
            };

            options.AddSecurityDefinition(jwtSecurityScheme.Reference.Id, jwtSecurityScheme);
            options.AddSecurityRequirement(new OpenApiSecurityRequirement
            {
                { jwtSecurityScheme, Array.Empty<string>() }
            });
        });

        return services;
    }
}
