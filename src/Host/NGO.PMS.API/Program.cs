using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.OpenApi;
using NGO.PMS.API.Services;
using NGO.PMS.Monitoring.Application.Behaviors;
using NGO.PMS.Monitoring.Infrastructure.Extensions;
using NGO.PMS.Monitoring.API.Middleware;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using OpenTelemetry.Metrics;
using NGO.PMS.SharedKernel.Audit;
using NGO.PMS.SharedKernel.Services;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using System.Text;
using FluentValidation;
using Hangfire;
using Hangfire.PostgreSql;
using MediatR;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using NGO.PMS.API.Audit;
using NGO.PMS.API.DbUp;
using NGO.PMS.API.HealthChecks;
using NGO.PMS.API.Jobs;
using NGO.PMS.API.Middleware;
using NGO.PMS.Identity.API;
using NGO.PMS.PlatformAdmin.API;
using NGO.PMS.Projects.API;
using NGO.PMS.Planning.API;
using NGO.PMS.Reporting.API;
using NGO.PMS.MEAL.API;
using NGO.PMS.Participants.API;
using NGO.PMS.Procurement.API;
using NGO.PMS.FundAccounting.API;
using NGO.PMS.CashBank.API;
using NGO.PMS.Governance.API;
using NGO.PMS.HR.API;
using NGO.PMS.Administration.API;
using NGO.PMS.Assets.API;
using NGO.PMS.Training.API;
using NGO.PMS.Travel.API;
using NGO.PMS.FieldOps.API;
using NGO.PMS.Tasks.API;
using NGO.PMS.Risk.API;
using NGO.PMS.Donors.API;
using NGO.PMS.Chat.API;
using NGO.PMS.Notifications.API;
using NGO.PMS.Documents.API;
using NGO.PMS.Feedback.API;
using NGO.PMS.Dashboards.API;
using NGO.PMS.Settings.API;
using NGO.PMS.KnowledgeMgmt.API;
using NGO.PMS.Partnerships.API;
using NGO.PMS.SystemReports.API;
using NGO.PMS.ImportExport.API;
using NGO.PMS.SharedKernel.Authorization;
using NGO.PMS.SharedKernel.Behaviors;
using NGO.PMS.SharedKernel.Domain;
using NGO.PMS.SharedKernel.MultiTenancy;
using NGO.PMS.SharedKernel.Persistence;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("DefaultConnection not configured.");

// ── Serilog ──────────────────────────────────────────────
builder.Host.UseSerilog((context, config) => config
    .ReadFrom.Configuration(context.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.File("logs/ethelpms-.log", rollingInterval: RollingInterval.Day));

// ── Controllers & Swagger ────────────────────────────────
builder.Services.AddControllers(options =>
    {
        // Apply JSON content-type to all endpoints globally (no per-controller attributes needed)
        options.Filters.Add(new Microsoft.AspNetCore.Mvc.ProducesAttribute("application/json"));
        options.Filters.Add(new Microsoft.AspNetCore.Mvc.ConsumesAttribute("application/json"));
    })
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
        // FlexibleGuidJsonConverter removed from global registration — it silently coerced
        // malformed GUIDs to DefaultCurrencyId, masking validation errors. Apply it explicitly
        // on specific DTO properties with [JsonConverter(typeof(FlexibleGuidJsonConverter))] where needed.
        // NullableGuidJsonConverter removed — System.Text.Json handles Guid? correctly by default.
    });
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new() { Title = "EthelPMS API", Version = "v1" });
    options.CustomSchemaIds(type => type.FullName?.Replace('+', '.') ?? type.Name);

    // ── JWT Bearer auth in Swagger UI ────────────────────────────────────
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name         = "Authorization",
        Type         = SecuritySchemeType.Http,
        Scheme       = "bearer",
        BearerFormat = "JWT",
        In           = ParameterLocation.Header,
        Description  = "Enter your JWT access token (without the 'Bearer ' prefix)."
    });

    // ── Automatic per-operation response & security documentation ────────
    options.OperationFilter<NGO.PMS.API.Swagger.SecurityRequirementOperationFilter>();
    options.OperationFilter<NGO.PMS.API.Swagger.ErrorResponseOperationFilter>();
});

// ── CORS ─────────────────────────────────────────────────
var corsOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? ["http://localhost:4200", "http://localhost:4201"];
builder.Services.AddCors(options =>
{
    options.AddPolicy("default", policy =>
    {
        policy.WithOrigins(corsOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

// ── Health Checks ────────────────────────────────────────
builder.Services.AddHealthChecks()
    .AddCheck<DatabaseHealthCheck>("database", tags: ["ready"])
    .AddNpgSql(connectionString, name: "postgresql", tags: ["ready"]);

// ── OpenTelemetry ─────────────────────────────────────────
builder.Services.AddOpenTelemetry()
    .ConfigureResource(resource => resource.AddService("EthelPMS.API"))
    .WithTracing(tracing => tracing
        .AddAspNetCoreInstrumentation(options =>
        {
            options.RecordException = true;
            options.Filter = ctx =>
                !ctx.Request.Path.StartsWithSegments("/health") &&
                !ctx.Request.Path.StartsWithSegments("/hangfire");
        })
        .AddEntityFrameworkCoreInstrumentation(options =>
        {
            options.SetDbStatementForText = false;
        })
        .AddHttpClientInstrumentation()
        .AddMonitoringInstrumentation())
    .WithMetrics(metrics => metrics
        .AddAspNetCoreInstrumentation());

// ── MediatR + Pipeline Behaviors ─────────────────────────
builder.Services.AddMediatR(cfg =>
{
    // Scan all loaded module assemblies for handlers
    cfg.RegisterServicesFromAssemblies(
        AppDomain.CurrentDomain.GetAssemblies()
            .Where(a => a.FullName?.StartsWith("NGO.PMS.", StringComparison.Ordinal) == true)
            .ToArray());

    // Pipeline order: Logging → Validation → Retry → Performance → Handler
    cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));
    cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
    cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(RetryBehavior<,>));
    cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(PerformanceBehavior<,>));
    cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(MonitoringBehavior<,>));
});

// ── FluentValidation ─────────────────────────────────────
builder.Services.AddValidatorsFromAssemblies(
    AppDomain.CurrentDomain.GetAssemblies()
        .Where(a => a.FullName?.StartsWith("NGO.PMS.", StringComparison.Ordinal) == true)
        .ToArray());

// ── AutoMapper ───────────────────────────────────────────
var mapperAssemblies = AppDomain.CurrentDomain.GetAssemblies()
    .Where(a => a.FullName?.StartsWith("NGO.PMS.", StringComparison.Ordinal) == true)
    .ToArray();
builder.Services.AddAutoMapper(cfg => cfg.AddMaps(mapperAssemblies));

// ── Multi-Tenancy (Custom) ───────────────────────────────
// Scoped accessor holds the resolved tenant for the current request.
// TenantResolutionMiddleware resolves tenant from JWT claims + configuration.
builder.Services.AddScoped<ITenantContextAccessor, TenantContextAccessor>();

// ── EF Core Interceptors (global, applied to all DbContexts) ──
builder.Services.AddScoped<AuditableEntityInterceptor>();
builder.Services.AddScoped<SoftDeleteInterceptor>();
builder.Services.AddScoped<TenantConnectionInterceptor>();
builder.Services.AddScoped<DomainEventDispatchInterceptor>();

// ── Audit Trail DbContext ────────────────────────────────
builder.Services.AddDbContext<AuditDbContext>(options =>
    options.UseNpgsql(connectionString, npgsql =>
        npgsql.MigrationsHistoryTable("__EFMigrationsHistory_Audit", "audit"))
    .UseSnakeCaseNamingConvention());
builder.Services.AddScoped<AuditSaveChangesInterceptor>();
builder.Services.AddScoped<IAuditInterceptor>(sp => sp.GetRequiredService<AuditSaveChangesInterceptor>());
builder.Services.AddMemoryCache();
builder.Services.AddScoped<IReferenceDataService, ReferenceDataService>();


// ── Rate Limiting (Global 100 req/min, Auth 10 req/min per IP) ──
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, cancellationToken) =>
    {
        context.HttpContext.Response.Headers["Retry-After"] = "60";
        context.HttpContext.Response.Headers["X-RateLimit-Remaining"] = "0";
        await context.HttpContext.Response.WriteAsJsonAsync(new
        {
            success = false,
            code = "RATE_LIMITED",
            message = "Too many requests. Please try again later.",
            detail = "Too many requests. Please try again later."
        }, cancellationToken);
    };

    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 100,
                Window = TimeSpan.FromMinutes(1),
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                QueueLimit = 0
            }));

    options.AddPolicy("auth", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                QueueLimit = 0
            }));

    options.AddPolicy("onboarding", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(1),
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                QueueLimit = 0
            }));
});

// ── Antiforgery (XSRF token for HttpOnly cookie auth) ───
builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "X-XSRF-TOKEN";
    options.Cookie.Name = "XSRF-TOKEN";
    options.Cookie.HttpOnly = false;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
});

// ── Global Services ──────────────────────────────────────
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddHttpContextAccessor();

// ── Authentication (JWT Bearer) ─────────────────────────
var jwtSettings = builder.Configuration.GetSection("JwtSettings");
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        // CRITICAL: Disable default claim type mapping so JWT claim names
        // ("sub", "roles", "permissions", "email", "tenant_id") are preserved as-is.
        // Without this, .NET maps "sub" → long URI, breaking FindFirstValue("sub")
        // in PermissionAuthorizationHandler, CurrentUserService, TenantResolutionMiddleware, etc.
        options.MapInboundClaims = false;

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtSettings["Issuer"],
            ValidateAudience = true,
            ValidAudience = jwtSettings["Audience"],
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtSettings["SecretKey"]!)),
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero,
            RoleClaimType = "roles",
            NameClaimType = "name",
        };

        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                if (string.IsNullOrEmpty(context.Token) &&
                    context.Request.Cookies.TryGetValue("__Host-access-token", out var cookieToken))
                {
                    context.Token = cookieToken;
                }
                return Task.CompletedTask;
            }
        };
    });

// ── Authorization (Hybrid RBAC + ABAC) ──────────────────
builder.Services.AddAuthorization();
builder.Services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
builder.Services.AddScoped<IAuthorizationHandler, PermissionAuthorizationHandler>();

// ── DbUp Runner ──────────────────────────────────────────
builder.Services.AddScoped<IDbUpRunner, DbUpRunner>();

// ── Module Registration (one call per module) ────────────
builder.Services.AddIdentityModule(builder.Configuration);
builder.Services.AddPlatformAdminModule(builder.Configuration);

// Phase 2 — Projects + ResultsFramework + InterventionAreas
builder.Services.AddProjectsModule(builder.Configuration);
builder.Services.AddPlanningModule(builder.Configuration);
builder.Services.AddReportingModule(builder.Configuration);
builder.Services.AddMealModule(builder.Configuration);
builder.Services.AddParticipantsModule(builder.Configuration);
builder.Services.AddProcurementModule(builder.Configuration);
builder.Services.AddFundAccountingModule(builder.Configuration);
builder.Services.AddCashBankModule(builder.Configuration);
builder.Services.AddGovernanceModule(builder.Configuration);
builder.Services.AddHrModule(builder.Configuration);
builder.Services.AddAdministrationModule(builder.Configuration);
builder.Services.AddAssetsModule(builder.Configuration);
builder.Services.AddTrainingModule(builder.Configuration);
builder.Services.AddTravelModule(builder.Configuration);
builder.Services.AddFieldOpsModule(builder.Configuration);
builder.Services.AddTasksModule(builder.Configuration);
builder.Services.AddRiskModule(builder.Configuration);
builder.Services.AddDonorsModule(builder.Configuration);
builder.Services.AddChatModule(builder.Configuration);
builder.Services.AddNotificationsModule(builder.Configuration);
builder.Services.AddDocumentsModule(builder.Configuration);
builder.Services.AddFeedbackModule(builder.Configuration);
builder.Services.AddDashboardsModule(builder.Configuration);
builder.Services.AddSettingsModule(builder.Configuration);
builder.Services.AddKnowledgeMgmtModule(builder.Configuration);
builder.Services.AddPartnershipsModule(builder.Configuration);
builder.Services.AddSystemReportsModule(builder.Configuration);
builder.Services.AddImportExportModule(builder.Configuration);
builder.Services.AddMonitoringModule(builder.Configuration);

// ── Hangfire ─────────────────────────────────────────────
builder.Services.AddHangfire(config => config
    .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
    .UseSimpleAssemblyNameTypeSerializer()
    .UseRecommendedSerializerSettings()
    .UsePostgreSqlStorage(options =>
        options.UseNpgsqlConnection(connectionString)));
builder.Services.AddHangfireServer(options =>
{
    options.WorkerCount = builder.Configuration.GetValue("Hangfire:WorkerCount", 2);
});

var app = builder.Build();

// ── Development: Run DbUp + Migrations ───────────────────
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var sp = scope.ServiceProvider;
    var startupLogger = sp.GetRequiredService<ILoggerFactory>().CreateLogger("Startup");

    try
    {
        if (args.Contains("--reset-db"))
        {
            startupLogger.LogWarning("Resetting database schemas (--reset-db flag detected)...");
            await using var resetConn = new Npgsql.NpgsqlConnection(connectionString);
            await resetConn.OpenAsync();
            var dropSql = @"
                DROP SCHEMA IF EXISTS identity CASCADE;
                DROP SCHEMA IF EXISTS platform CASCADE;
                DROP SCHEMA IF EXISTS projects CASCADE;
                DROP SCHEMA IF EXISTS planning CASCADE;
                DROP SCHEMA IF EXISTS reporting CASCADE;
                DROP SCHEMA IF EXISTS meal CASCADE;
                DROP SCHEMA IF EXISTS participants CASCADE;
                DROP SCHEMA IF EXISTS procurement CASCADE;
                DROP SCHEMA IF EXISTS fundacct CASCADE;
                DROP SCHEMA IF EXISTS cashbank CASCADE;
                DROP SCHEMA IF EXISTS governance CASCADE;
                DROP SCHEMA IF EXISTS hr CASCADE;
                DROP SCHEMA IF EXISTS admin CASCADE;
                DROP SCHEMA IF EXISTS assets CASCADE;
                DROP SCHEMA IF EXISTS training CASCADE;
                DROP SCHEMA IF EXISTS travel CASCADE;
                DROP SCHEMA IF EXISTS tasks CASCADE;
                DROP SCHEMA IF EXISTS risk CASCADE;
                DROP SCHEMA IF EXISTS donors CASCADE;
                DROP SCHEMA IF EXISTS collab CASCADE;
                DROP SCHEMA IF EXISTS content CASCADE;
                DROP SCHEMA IF EXISTS reference CASCADE;
                DROP SCHEMA IF EXISTS audit CASCADE;
                DROP SCHEMA IF EXISTS outbox CASCADE;
                DROP SCHEMA IF EXISTS dashboards CASCADE;
                DROP SCHEMA IF EXISTS partnerships CASCADE;
                DROP SCHEMA IF EXISTS reports CASCADE;
                DROP SCHEMA IF EXISTS importexport CASCADE;
                DROP SCHEMA IF EXISTS feedback CASCADE;
                DROP SCHEMA IF EXISTS settings CASCADE;
                DROP SCHEMA IF EXISTS knowledge CASCADE;
                DROP SCHEMA IF EXISTS notifications CASCADE;
                DROP SCHEMA IF EXISTS fieldops CASCADE;
                DROP SCHEMA IF EXISTS monitoring CASCADE;
                DROP SCHEMA IF EXISTS hangfire CASCADE;
                DROP TABLE IF EXISTS schemaversions;
                DROP TABLE IF EXISTS ""__EFMigrationsHistory_Identity"";
                DROP TABLE IF EXISTS ""__EFMigrationsHistory_Audit"";";
            await using var cmd = new Npgsql.NpgsqlCommand(dropSql, resetConn);
            await cmd.ExecuteNonQueryAsync();
            startupLogger.LogInformation("Database schemas successfully dropped.");
        }

        var dbUpRunner = sp.GetRequiredService<IDbUpRunner>();

    // ── Phase 1: DbUp infrastructure (schemas, roles, extensions, functions) ──
    startupLogger.LogInformation("Phase 1: Running DbUp infrastructure scripts...");
    await dbUpRunner.RunInfrastructureAsync();

    // ── Phase 2: EF Core — create tables from DbContext models ──
    // No migration files exist. EnsureCreatedAsync is a no-op when any tables exist,
    // so we use CreateTablesAsync via the IRelationalDatabaseCreator directly.
    startupLogger.LogInformation("Phase 2: Creating module tables via EF Core...");

    async Task CreateModuleTables<TInterface>(IServiceProvider s, Microsoft.Extensions.Logging.ILogger log) where TInterface : notnull
    {
        await using var moduleScope = s.CreateAsyncScope();
        var ctx = moduleScope.ServiceProvider.GetRequiredService<TInterface>();
        if (ctx is DbContext db)
        {
            var conn = db.Database.GetDbConnection();
            try
            {
                if (conn.State != System.Data.ConnectionState.Open)
                    await conn.OpenAsync();

                async Task<bool> TableExistsAsync(string tableSchema, string tableName)
                {
                    await using var cmd = conn.CreateCommand();
                    cmd.CommandText = "SELECT 1 FROM information_schema.tables WHERE table_schema = @schema AND table_name = @table LIMIT 1;";

                    var pSchema = cmd.CreateParameter();
                    pSchema.ParameterName = "@schema";
                    pSchema.Value = tableSchema;
                    cmd.Parameters.Add(pSchema);

                    var pTable = cmd.CreateParameter();
                    pTable.ParameterName = "@table";
                    pTable.Value = tableName;
                    cmd.Parameters.Add(pTable);

                    return await cmd.ExecuteScalarAsync() is not null;
                }

                var designTimeModel = db.GetService<Microsoft.EntityFrameworkCore.Metadata.IDesignTimeModel>().Model;

                async Task EnsureOutboxTableAsync()
                {
                    var outboxEntity = designTimeModel.FindEntityType(typeof(NGO.PMS.SharedKernel.Outbox.OutboxMessage));
                    if (outboxEntity is null || outboxEntity.IsTableExcludedFromMigrations())
                        return;

                    var outboxTable = outboxEntity.GetTableName();
                    var outboxSchema = outboxEntity.GetSchema() ?? designTimeModel.GetDefaultSchema() ?? "public";
                    if (!string.IsNullOrEmpty(outboxTable) && !await TableExistsAsync(outboxSchema, outboxTable))
                    {
#pragma warning disable EF1002 // schema/table names come from EF model metadata, not user input
                        await db.Database.ExecuteSqlRawAsync($@"
                            CREATE SCHEMA IF NOT EXISTS ""{outboxSchema}"";
                            CREATE TABLE IF NOT EXISTS ""{outboxSchema}"".""{outboxTable}"" (
                                id uuid NOT NULL,
                                organization_id uuid NOT NULL,
                                event_type character varying(500) NOT NULL,
                                payload text NOT NULL,
                                created_at timestamp with time zone NOT NULL,
                                processed_at timestamp with time zone,
                                error character varying(2000),
                                retry_count integer NOT NULL,
                                CONSTRAINT ""pk_{outboxTable}"" PRIMARY KEY (id)
                            );
                            CREATE INDEX IF NOT EXISTS ""ix_{outboxTable}_organization_id_processed_at""
                                ON ""{outboxSchema}"".""{outboxTable}"" (organization_id, processed_at)
                                WHERE processed_at IS NULL;
                            CREATE INDEX IF NOT EXISTS ""ix_{outboxTable}_processed_at""
                                ON ""{outboxSchema}"".""{outboxTable}"" (processed_at)
                                WHERE processed_at IS NULL;");
#pragma warning restore EF1002
                        log.LogInformation("Created missing outbox table {Schema}.{Table} for {Context}", outboxSchema, outboxTable, typeof(TInterface).Name);
                    }
                }

                var entity = designTimeModel.GetEntityTypes()
                    .FirstOrDefault(e => e.FindPrimaryKey() != null && e.GetTableName() != null && !e.IsTableExcludedFromMigrations());

                var tableExists = false;
                if (entity is not null)
                {
                    var tableName = entity.GetTableName()!;
                    var tableSchema = entity.GetSchema() ?? designTimeModel.GetDefaultSchema() ?? "public";
                    tableExists = await TableExistsAsync(tableSchema, tableName);
                }

                if (!tableExists)
                {
                    var schema = entity?.GetSchema() ?? designTimeModel.GetDefaultSchema();
                    if (!string.IsNullOrEmpty(schema))
                    {
#pragma warning disable EF1002 // schema name comes from EF model metadata, not user input
                        await db.Database.ExecuteSqlRawAsync($"CREATE SCHEMA IF NOT EXISTS \"{schema}\";");
#pragma warning restore EF1002
                    }
                    try
                    {
                        var creator = db.Database
                            .GetService<Microsoft.EntityFrameworkCore.Storage.IRelationalDatabaseCreator>();
                        await creator.CreateTablesAsync();
                        log.LogInformation("Created tables for {Context}", typeof(TInterface).Name);
                    }
                    catch (Npgsql.PostgresException ex) when (ex.SqlState is "42P07" or "42710")
                    {
                        log.LogDebug("Tables for {Context} already exist, skipping", typeof(TInterface).Name);
                    }
                }
                else
                {
                    log.LogDebug("Tables for {Context} already exist, skipping", typeof(TInterface).Name);
                }

                await EnsureOutboxTableAsync();
            }
            catch (Npgsql.PostgresException ex) when (ex.SqlState is "42P07" or "42710")
            {
                log.LogDebug("Tables for {Context} already exist, skipping", typeof(TInterface).Name);
            }
            finally
            {
                await db.Database.CloseConnectionAsync();
            }
        }
    }

    await CreateModuleTables<NGO.PMS.Identity.Application.IIdentityDbContext>(sp, startupLogger);
    await CreateModuleTables<NGO.PMS.PlatformAdmin.Application.IPlatformDbContext>(sp, startupLogger);
    await CreateModuleTables<NGO.PMS.Projects.Application.IProjectsDbContext>(sp, startupLogger);
    await CreateModuleTables<NGO.PMS.Planning.Application.IPlanningDbContext>(sp, startupLogger);
    await CreateModuleTables<NGO.PMS.Reporting.Application.Abstractions.IReportingDbContext>(sp, startupLogger);
    await CreateModuleTables<NGO.PMS.MEAL.Application.Abstractions.IMealDbContext>(sp, startupLogger);
    await CreateModuleTables<NGO.PMS.Participants.Application.Abstractions.IParticipantsDbContext>(sp, startupLogger);
    await CreateModuleTables<NGO.PMS.Procurement.Application.Abstractions.IProcurementDbContext>(sp, startupLogger);
    await CreateModuleTables<NGO.PMS.FundAccounting.Application.Abstractions.IFundAccountingDbContext>(sp, startupLogger);
    await CreateModuleTables<NGO.PMS.CashBank.Application.Abstractions.ICashBankDbContext>(sp, startupLogger);
    await CreateModuleTables<NGO.PMS.Governance.Application.Abstractions.IGovernanceDbContext>(sp, startupLogger);
    await CreateModuleTables<NGO.PMS.HR.Application.Abstractions.IHrDbContext>(sp, startupLogger);
    await CreateModuleTables<NGO.PMS.Administration.Application.Abstractions.IAdministrationDbContext>(sp, startupLogger);
    await CreateModuleTables<NGO.PMS.Assets.Application.Abstractions.IAssetsDbContext>(sp, startupLogger);
    await CreateModuleTables<NGO.PMS.Training.Application.Abstractions.ITrainingDbContext>(sp, startupLogger);
    await CreateModuleTables<NGO.PMS.Travel.Application.Contracts.ITravelDbContext>(sp, startupLogger);
    await CreateModuleTables<NGO.PMS.FieldOps.Application.Contracts.IFieldOpsDbContext>(sp, startupLogger);
    await CreateModuleTables<NGO.PMS.Tasks.Application.Abstractions.ITasksDbContext>(sp, startupLogger);
    await CreateModuleTables<NGO.PMS.Risk.Application.Abstractions.IRiskDbContext>(sp, startupLogger);
    await CreateModuleTables<NGO.PMS.Donors.Application.Abstractions.IDonorsDbContext>(sp, startupLogger);
    await CreateModuleTables<NGO.PMS.Chat.Application.Abstractions.IChatDbContext>(sp, startupLogger);
    await CreateModuleTables<NGO.PMS.Notifications.Application.Abstractions.INotificationsDbContext>(sp, startupLogger);
    await CreateModuleTables<NGO.PMS.Documents.Application.Abstractions.IDocumentsDbContext>(sp, startupLogger);
    await CreateModuleTables<NGO.PMS.Feedback.Application.Abstractions.IFeedbackDbContext>(sp, startupLogger);
    await CreateModuleTables<NGO.PMS.Dashboards.Application.Abstractions.IDashboardsDbContext>(sp, startupLogger);
    await CreateModuleTables<NGO.PMS.Settings.Application.Abstractions.ISettingsDbContext>(sp, startupLogger);
    await CreateModuleTables<NGO.PMS.KnowledgeMgmt.Application.Abstractions.IKnowledgeMgmtDbContext>(sp, startupLogger);
    await CreateModuleTables<NGO.PMS.Partnerships.Application.Abstractions.IPartnershipsDbContext>(sp, startupLogger);
    await CreateModuleTables<NGO.PMS.SystemReports.Application.Abstractions.ISystemReportsDbContext>(sp, startupLogger);
    await CreateModuleTables<NGO.PMS.ImportExport.Application.Abstractions.IImportExportDbContext>(sp, startupLogger);

    // Audit context — tables may already exist from DbUp script 0005
    try {
        var auditCreator = sp.GetRequiredService<AuditDbContext>().Database
            .GetService<Microsoft.EntityFrameworkCore.Storage.IRelationalDatabaseCreator>();
        if (!await auditCreator.HasTablesAsync())
            await auditCreator.CreateTablesAsync();
    }
    catch (Npgsql.PostgresException ex) when (ex.SqlState is "42P07" or "42710") { }

    // ── Phase 3: DbUp RLS policies + seed data (tables now exist) ──
    startupLogger.LogInformation("Phase 3: Running DbUp RLS policies and seed data...");
    await dbUpRunner.RunPostMigrationAsync();

    // ── Phase 4: Development data seed (admin user) ──
    if (app.Environment.IsDevelopment())
    {
        startupLogger.LogInformation("Phase 4: Seeding development data...");
        await NGO.PMS.API.DevelopmentDataSeeder.SeedAsync(sp, startupLogger);
    }

    startupLogger.LogInformation("All database initialization completed successfully");
    }
    catch (Exception ex) when (ex is Npgsql.NpgsqlException or Npgsql.PostgresException or System.Net.Sockets.SocketException or InvalidOperationException)
    {
        startupLogger.LogWarning(ex, "Database initialization failed — skipping. The API will start without full database setup. Fix the issue and restart.");
    }
}

// ── Middleware Pipeline (order matters!) ──────────────────

// Trust X-Forwarded-For / X-Forwarded-Proto from reverse proxy (nginx, AWS ALB).
// Must come before UseHttpsRedirection so that the scheme is correct before redirect logic.
app.UseForwardedHeaders(new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
});

if (!app.Environment.IsDevelopment())
{
    // HSTS: tell browsers to use HTTPS for 1 year, include subdomains.
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseExceptionHandler();
app.UseSerilogRequestLogging();
app.UseMiddleware<CorrelationIdMiddleware>();

// Security response headers (OWASP recommended baseline)
app.Use(async (ctx, next) =>
{
    ctx.Response.Headers["X-Content-Type-Options"]   = "nosniff";
    ctx.Response.Headers["X-Frame-Options"]          = "DENY";
    ctx.Response.Headers["Referrer-Policy"]          = "strict-origin-when-cross-origin";
    ctx.Response.Headers["X-Permitted-Cross-Domain-Policies"] = "none";
    ctx.Response.Headers["Permissions-Policy"]       = "geolocation=(), microphone=(), camera=()";
    ctx.Response.Headers["Cross-Origin-Opener-Policy"] = "same-origin";
    // CSP: API-only service, no HTML rendering needed; restrict to same-origin.
    ctx.Response.Headers["Content-Security-Policy"]  = "default-src 'self'";
    await next(ctx);
});

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "EthelPMS API v1"));
}

app.UseCors("default");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAntiforgery();
app.UseMiddleware<TenantResolutionMiddleware>();   // Resolves tenant from JWT claim + DB
app.UseMiddleware<MonitoringEnrichmentMiddleware>(); // Enriches OTel with tenant.id
app.UseMiddleware<TenantContextMiddleware>();      // Sets PostgreSQL RLS session variable
app.UseMiddleware<ModuleAccessMiddleware>();       // Checks tenant module access before authorization
app.UseAuthorization();

// ── Hangfire Dashboard ───────────────────────────────────
app.UseHangfireDashboard(
    builder.Configuration.GetValue("Hangfire:DashboardPath", "/hangfire"),
    new DashboardOptions
    {
        Authorization = [new HangfireAuthFilter()]
    });

// Register recurring outbox relay (every 10 seconds) and daily cleanup jobs
try
{
    RecurringJob.AddOrUpdate<OutboxRelayJob>(
        "outbox-relay",
        job => job.ProcessOutboxAsync(),
        "*/10 * * * * *");

    RecurringJob.AddOrUpdate<OutboxCleanupJob>(
        "outbox-cleanup",
        job => job.CleanupAsync(),
        Cron.Daily(2));

    RecurringJob.AddOrUpdate<DatabaseMaintenanceJob>(
        "db-purge-expired-tokens",
        job => job.PurgeExpiredTokensAsync(),
        Cron.Daily(3));

    RecurringJob.AddOrUpdate<DatabaseMaintenanceJob>(
        "db-weekly-analyze",
        job => job.RunAnalyzeAsync(),
        Cron.Weekly(DayOfWeek.Sunday, 4));

    RecurringJob.AddOrUpdate<NGO.PMS.Monitoring.Infrastructure.Jobs.CorrelateEventsJob>(
        "monitoring-correlate",
        job => job.ExecuteAsync(CancellationToken.None),
        Cron.Minutely());

    RecurringJob.AddOrUpdate<NGO.PMS.Monitoring.Infrastructure.Jobs.HealthCheckPollerJob>(
        "monitoring-healthcheck",
        job => job.ExecuteAsync(CancellationToken.None),
        Cron.Minutely());

    RecurringJob.AddOrUpdate<NGO.PMS.Monitoring.Infrastructure.Jobs.ThresholdEvaluatorJob>(
        "monitoring-thresholds",
        job => job.ExecuteAsync(CancellationToken.None),
        "*/5 * * * *");

    RecurringJob.AddOrUpdate<NGO.PMS.Monitoring.Infrastructure.Jobs.PurgeOldSystemEventsJob>(
        "monitoring-purge-events",
        job => job.ExecuteAsync(CancellationToken.None),
        Cron.Daily(4));

    RecurringJob.AddOrUpdate<NGO.PMS.PlatformAdmin.Infrastructure.Jobs.TrialExpirationJob>(
        "platform-trial-expiration",
        job => job.ExecuteAsync(CancellationToken.None),
        Cron.Daily(1));

    RecurringJob.AddOrUpdate<NGO.PMS.PlatformAdmin.Infrastructure.Jobs.PurgeAbandonedRegistrationsJob>(
        "platform-purge-abandoned-onboarding",
        job => job.ExecuteAsync(CancellationToken.None),
        Cron.Daily(3, 30));

    RecurringJob.AddOrUpdate<NGO.PMS.PlatformAdmin.Infrastructure.Jobs.TenantDailyUsageSnapshotJob>(
        "platform-tenant-daily-usage-snapshot",
        job => job.ExecuteAsync(CancellationToken.None),
        Cron.Daily(2, 15));

    RecurringJob.AddOrUpdate<KoboSyncJob>(
        "kobo-data-sync",
        job => job.ExecuteAsync(),
        "*/5 * * * *");
}
catch (Exception ex) when (ex is Hangfire.PostgreSql.PostgreSqlDistributedLockException
                               or Npgsql.NpgsqlException
                               or System.Net.Sockets.SocketException)
{
    Log.Warning(ex, "Could not register Hangfire recurring jobs (database unavailable). They will be retried on next startup.");
}

app.MapGet("/", () => Results.Redirect("/swagger"));
app.MapControllers();
app.MapHealthChecks("/health");
app.MapHealthChecks("/health/ready", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready")
});
app.MapHealthChecks("/health/live", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
{
    Predicate = _ => false
});

app.Run();

// Make Program class accessible for integration tests (WebApplicationFactory)
#pragma warning disable CA1050
public partial class Program { }
#pragma warning restore CA1050
