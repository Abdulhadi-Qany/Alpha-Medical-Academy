using System.Text;
using System.Text.Json;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.DataProtection;
using AlphaMedicalAcademy.Server.Auth;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Common;
using AlphaMedicalAcademy.Server.Middleware;
using AlphaMedicalAcademy.Server.Services.BackgroundJobs;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Extensions.Diagnostics.Metrics;
using System.IO.Compression;
using System.Threading.RateLimiting;
using AlphaMedicalAcademy.Server.Media;
using AlphaMedicalAcademy.Server.Configuration;
using AlphaMedicalAcademy.Server.Recommendations;
using AlphaMedicalAcademy.Server.Services;
using AlphaMedicalAcademy.Server.Services.Caching;
using AlphaMedicalAcademy.Server.Services.ContentManagement;
using AlphaMedicalAcademy.Server.Services.Learning;
using AlphaMedicalAcademy.Server.Services.Storage;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Caching.StackExchangeRedis;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using FluentValidation;
using FluentValidation.AspNetCore;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Increase Kestrel limits to accommodate long JWT tokens in query strings for SignalR
builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestLineSize = 16384; // 16KB
    options.Limits.MaxRequestHeaderCount = 200;
});

// Structured application logging (console + rolling file). Errors are captured via
// UseExceptionHandler + Serilog request logging below. Secrets are never logged.
var logDirectory = Path.Combine(builder.Environment.ContentRootPath, "logs");
Directory.CreateDirectory(logDirectory);
builder.Host.UseSerilog((context, services, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.File(Path.Combine(logDirectory, "academy-.log"), rollingInterval: RollingInterval.Day, retainedFileCountLimit: 14));

// Honor X-Forwarded-* from a trusted reverse proxy so per-IP rate limiting and
// audit IP capture reflect the real client instead of the proxy.
builder.Services.Configure<Microsoft.AspNetCore.Builder.ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders =
        Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedFor
        | Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedProto;
    options.KnownProxies.Clear();
    options.KnownProxies.Add(System.Net.IPAddress.IPv6Loopback);
    options.KnownProxies.Add(System.Net.IPAddress.Loopback);

    foreach (var configuredProxy in builder.Configuration.GetSection("Foundation:KnownProxies").Get<string[]>() ?? [])
    {
        if (System.Net.IPAddress.TryParse(configuredProxy, out var proxyAddress))
            options.KnownProxies.Add(proxyAddress);
        else
            throw new InvalidOperationException($"Foundation:KnownProxies contains an invalid IP address: '{configuredProxy}'.");
    }

    foreach (var configuredNetwork in builder.Configuration.GetSection("Foundation:KnownNetworks").Get<string[]>() ?? [])
    {
        if (System.Net.IPNetwork.TryParse(configuredNetwork, out var network))
            options.KnownIPNetworks.Add(network);
        else
            throw new InvalidOperationException($"Foundation:KnownNetworks contains an invalid CIDR network: '{configuredNetwork}'.");
    }
});

var configuredKeysDirectory = builder.Configuration["Foundation:DataProtectionKeysPath"];
var keysDirectory = string.IsNullOrWhiteSpace(configuredKeysDirectory)
    ? Path.Combine(builder.Environment.ContentRootPath, "..", "data-protection-keys")
    : configuredKeysDirectory;
Directory.CreateDirectory(keysDirectory);
builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo(keysDirectory))
    .SetApplicationName("AlphaMedicalAcademy.Server");

builder.Services.AddOptions<ApplicationFoundationOptions>()
    .Bind(builder.Configuration.GetSection(ApplicationFoundationOptions.SectionName))
    .Validate(options => string.IsNullOrWhiteSpace(options.ClientBaseUrl)
        || Uri.TryCreate(options.ClientBaseUrl, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttps || uri.Host == "localhost" || uri.Host == "127.0.0.1"),
        "Foundation:ClientBaseUrl must be an absolute HTTPS URL or a loopback HTTP URL.")
    .ValidateOnStart();
var connectionString = builder.Configuration.GetConnectionString("Academy")
    ?? throw new InvalidOperationException("Configure the ConnectionStrings:Academy database connection.");
if (!builder.Environment.IsDevelopment()
    && (connectionString.Contains("(localdb)", StringComparison.OrdinalIgnoreCase)
        || connectionString.Contains("localdb;", StringComparison.OrdinalIgnoreCase)))
{
    throw new InvalidOperationException("Production cannot use LocalDB. Configure ConnectionStrings:Academy with a dedicated SQL Server connection.");
}
var jwtSettings = builder.Configuration.GetSection(JwtSettings.SectionName).Get<JwtSettings>() ?? new JwtSettings();
if (Encoding.UTF8.GetByteCount(jwtSettings.SigningKey) < 32)
{
    throw new InvalidOperationException("Configure Authentication:Jwt:SigningKey with at least 32 bytes using user-secrets or a deployment secret store.");
}
if (string.IsNullOrWhiteSpace(jwtSettings.Issuer) || string.IsNullOrWhiteSpace(jwtSettings.Audience)
    || jwtSettings.AccessTokenMinutes is < 1 or > 60 || jwtSettings.RefreshTokenDays is < 1 or > 90)
{
    throw new InvalidOperationException("Configure a JWT issuer and audience, an access-token lifetime between 1 and 60 minutes, and a refresh-token lifetime between 1 and 90 days.");
}

// Production must never use the development placeholder signing key.
if (!builder.Environment.IsDevelopment() && jwtSettings.SigningKey == "Development-only-signing-key-please-change-0123456789")
{
    throw new InvalidOperationException("The 'Authentication:Jwt:SigningKey' for production must be set via environment variables or a secret store; the value below is a development placeholder only.");
}

var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.SigningKey));
builder.Services.AddSingleton(signingKey);

builder.Services.AddDbContext<ApplicationDbContext>(options => options
    .UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure(5, TimeSpan.FromSeconds(10), null))
    .LogTo(
        message => { if (builder.Environment.IsDevelopment()) Console.WriteLine(message); },
        new[] { Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.CommandExecuted },
        Microsoft.Extensions.Logging.LogLevel.Information
    )
    .EnableSensitiveDataLogging(builder.Environment.IsDevelopment())
    .EnableDetailedErrors(builder.Environment.IsDevelopment()));

// OpenTelemetry configuration
builder.Services.AddOpenTelemetry()
    .ConfigureResource(resource => resource.AddService("AlphaMedicalAcademy.Server"))
    .WithTracing(tracing => tracing
        .AddAspNetCoreInstrumentation(options =>
        {
            options.RecordException = true;
            options.Filter = context => !context.Request.Path.StartsWithSegments("/health");
        })
        .AddHttpClientInstrumentation()
        .AddSource("AlphaMedicalAcademy.Server")
        .AddConsoleExporter())
    .WithMetrics(metrics => metrics
        .AddAspNetCoreInstrumentation()
        .AddHttpClientInstrumentation()
        .AddMeter("AlphaMedicalAcademy.Server")
        .AddConsoleExporter());

builder.Services.AddScoped<DatabaseHealthCheck>();
builder.Services.AddHealthChecks()
    .AddCheck<DatabaseHealthCheck>("database", Microsoft.Extensions.Diagnostics.HealthChecks.HealthStatus.Unhealthy, ["ready"]);
builder.Services.AddScoped<Microsoft.AspNetCore.Identity.IPasswordValidator<ApplicationUser>, AlphaMedicalAcademy.Server.Auth.PasswordHistoryValidator>();
builder.Services.AddScoped<SuspiciousLoginDetector>();
builder.Services.AddScoped<AlphaMedicalAcademy.Server.Auth.ICurrentUserService, AlphaMedicalAcademy.Server.Auth.CurrentUserService>();
builder.Services.AddIdentityCore<ApplicationUser>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 12;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireNonAlphanumeric = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        options.Lockout.AllowedForNewUsers = true;
        options.SignIn.RequireConfirmedEmail = true;
    })
    .AddRoles<IdentityRole<Guid>>()
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddSignInManager()
    .AddDefaultTokenProviders();

builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection(JwtSettings.SectionName));
builder.Services.Configure<EmailDeliveryOptions>(builder.Configuration.GetSection(EmailDeliveryOptions.SectionName));
builder.Services.Configure<SmsDeliveryOptions>(builder.Configuration.GetSection(SmsDeliveryOptions.SectionName));
builder.Services.Configure<VideoProviderOptions>(builder.Configuration.GetSection(VideoProviderOptions.SectionName));
builder.Services.AddMemoryCache();
builder.Services.AddDistributedMemoryCache();

// Redis distributed cache (with fallback to in-memory for development)
var redisConnectionString = builder.Configuration.GetConnectionString("Redis");
if (!string.IsNullOrWhiteSpace(redisConnectionString))
{
    builder.Services.AddStackExchangeRedisCache(options =>
    {
        options.Configuration = redisConnectionString;
        options.InstanceName = "Academy:";
    });
}
else
{
    // Development fallback - will be replaced by Redis in production
    builder.Services.AddDistributedMemoryCache();
}

// Hybrid Cache (L1: MemoryCache, L2: Distributed/Redis)
builder.Services.AddHybridCache(options =>
{
    options.DefaultEntryOptions = new HybridCacheEntryOptions
    {
        Expiration = TimeSpan.FromMinutes(5),
        LocalCacheExpiration = TimeSpan.FromMinutes(1),
    };
});

// Response Compression
builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
    options.Providers.Add<BrotliCompressionProvider>();
    options.Providers.Add<GzipCompressionProvider>();
    options.MimeTypes = ResponseCompressionDefaults.MimeTypes.Concat([
        "application/json",
        "application/javascript",
        "text/css",
        "text/html",
        "text/xml",
        "application/xml",
        "font/woff",
        "font/woff2",
        "image/svg+xml",
    ]);
});
builder.Services.Configure<BrotliCompressionProviderOptions>(options => options.Level = CompressionLevel.Fastest);
builder.Services.Configure<GzipCompressionProviderOptions>(options => options.Level = CompressionLevel.Fastest);

// Output Caching (modern replacement for ResponseCaching)
builder.Services.AddOutputCache(options =>
{
    // No base policy: only endpoints that opt in with [OutputCache(PolicyName = ...)]
    // are cached. A base policy would also cache per-user and security endpoints
    // such as GET /api/v1/auth/csrf and /api/v1/auth/me.
    options.AddPolicy("departments", builder =>
        builder.Expire(TimeSpan.FromMinutes(5))
               .Tag("departments"));
    options.AddPolicy("categories", builder =>
        builder.Expire(TimeSpan.FromMinutes(5))
               .Tag("categories"));
    options.AddPolicy("courses-list", builder =>
        builder.Expire(TimeSpan.FromSeconds(30))
               .SetVaryByQuery(new[] { "search", "departmentId", "categoryId", "subcategoryId", "courseTypeId", "academicProgramId", "tagId", "instructorId", "difficulty", "language", "minimumPrice", "maximumPrice", "certificateAvailable", "minimumRating", "publishedFrom", "publishedTo", "minimumDurationMinutes", "maximumDurationMinutes", "freeOnly", "sort", "page", "pageSize" })
               .Tag("courses"));
    options.AddPolicy("course-detail", builder =>
        builder.Expire(TimeSpan.FromMinutes(1))
               .Tag("course-detail"));
});

// Response Caching (legacy - keep for compatibility)
builder.Services.AddResponseCaching(options =>
{
    options.MaximumBodySize = 1024 * 1024; // 1 MB
    options.SizeLimit = 100 * 1024 * 1024; // 100 MB
});
builder.Services.AddSingleton<ICacheInvalidationService, CacheInvalidationService>();
builder.Services.AddHttpClient("Mux", client => client.BaseAddress = new Uri("https://api.mux.com"));
builder.Services.AddHttpClient("CloudflareStream", client => client.BaseAddress = new Uri("https://api.cloudflare.com"));
builder.Services.AddHttpClient("BunnyStream", client => client.BaseAddress = new Uri("https://video.bunnycdn.com"));
builder.Services.AddSingleton<IVideoProvider, MuxVideoProvider>();
builder.Services.AddSingleton<IVideoProvider, CloudflareStreamVideoProvider>();
builder.Services.AddSingleton<IVideoProvider, BunnyStreamVideoProvider>();
builder.Services.AddSingleton<IVideoProvider, LocalVideoProvider>();
builder.Services.AddSingleton<VideoProviderFactory>();
builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "X-CSRF-TOKEN";
    options.Cookie.Name = "alpha_csrf";
    options.Cookie.HttpOnly = false;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    options.Cookie.SameSite = SameSiteMode.Strict;
});
builder.Services.Configure<DataProtectionTokenProviderOptions>(options => options.TokenLifespan = TimeSpan.FromHours(2));
builder.Services.Configure<TransactionalEmailOptions>(builder.Configuration.GetSection(TransactionalEmailOptions.SectionName));
builder.Services.AddHttpClient("transactional-email", client => client.Timeout = TimeSpan.FromSeconds(20));
builder.Services.AddScoped<IEmailSender>(provider =>
{
    var transactional = provider.GetRequiredService<Microsoft.Extensions.Options.IOptions<TransactionalEmailOptions>>().Value;
    if (transactional.IsConfigured)
    {
        return new HttpTransactionalEmailSender(
            provider.GetRequiredService<Microsoft.Extensions.Options.IOptions<TransactionalEmailOptions>>(),
            provider.GetRequiredService<IHttpClientFactory>(),
            provider.GetRequiredService<ILogger<HttpTransactionalEmailSender>>());
    }

    var emailOptions = provider.GetRequiredService<Microsoft.Extensions.Options.IOptions<EmailDeliveryOptions>>().Value;
    if (emailOptions.IsConfigured)
    {
        return new SmtpEmailSender(
            provider.GetRequiredService<Microsoft.Extensions.Options.IOptions<EmailDeliveryOptions>>(),
            provider.GetRequiredService<ILogger<SmtpEmailSender>>());
    }
    return new LoggingEmailSender(
        provider.GetRequiredService<ILogger<LoggingEmailSender>>(),
        provider.GetRequiredService<Microsoft.Extensions.Options.IOptions<EmailDeliveryOptions>>());
});

builder.Services.AddScoped<ISmsSender>(provider =>
{
    var smsOptions = provider.GetRequiredService<Microsoft.Extensions.Options.IOptions<SmsDeliveryOptions>>().Value;
    if (smsOptions.IsConfigured)
    {
        return new TwilioSmsSender(
            provider.GetRequiredService<Microsoft.Extensions.Options.IOptions<SmsDeliveryOptions>>(),
            provider.GetRequiredService<ILogger<TwilioSmsSender>>());
    }
    return new LoggingSmsSender(
        provider.GetRequiredService<ILogger<LoggingSmsSender>>(),
        provider.GetRequiredService<Microsoft.Extensions.Options.IOptions<SmsDeliveryOptions>>());
});
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.Events ??= new JwtBearerEvents();
        options.Events.OnTokenValidated = async context =>
        {
            var subject = context.Principal?.FindFirstValue(JwtRegisteredClaimNames.Sub);
            if (!Guid.TryParse(subject, out var userId))
            {
                context.Fail("The access token is missing a valid subject.");
                return;
            }

            var userManager = context.HttpContext.RequestServices.GetRequiredService<UserManager<ApplicationUser>>();
            var user = await userManager.FindByIdAsync(userId.ToString());
            if (user is null || user.IsSuspended || user.IsDeactivated || !user.EmailConfirmed)
            {
                context.Fail("The account is no longer active.");
                return;
            }
            if (await userManager.IsLockedOutAsync(user))
            {
                context.Fail("The account is locked.");
            }
        };
        options.Events.OnMessageReceived = context =>
        {
            var accessToken = context.Request.Query["access_token"];
            var path = context.HttpContext.Request.Path;
            if (!string.IsNullOrEmpty(accessToken) &&
                (path.StartsWithSegments("/hubs/messaging") ||
                 path.StartsWithSegments("/hubs/notifications") ||
                 path.StartsWithSegments("/hubs/reminders") ||
                 path.StartsWithSegments("/hubs/dashboard")))
            {
                context.Token = accessToken;
            }
            return Task.CompletedTask;
        };
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtSettings.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtSettings.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = signingKey,
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            RequireSignedTokens = true,
            RequireAudience = true,
            RequireExpirationTime = true,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            NameClaimType = "name",
            RoleClaimType = "role"
        };
    });
builder.Services.AddAuthorization(options =>
{
    foreach (var permission in PermissionCatalog.All)
    {
        options.AddPolicy(permission, policy => policy.RequireClaim(PermissionCatalog.ClaimType, permission));
    }
});
var rateLimitOptions = builder.Configuration.GetSection(AlphaMedicalAcademy.Server.Configuration.RateLimitOptions.SectionName)
    .Get<AlphaMedicalAcademy.Server.Configuration.RateLimitOptions>()
    ?? new AlphaMedicalAcademy.Server.Configuration.RateLimitOptions();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, cancellationToken) =>
    {
        context.HttpContext.Response.Headers.RetryAfter = "60";
        context.HttpContext.Response.ContentType = "application/problem+json";
        await context.HttpContext.Response.WriteAsJsonAsync(new
        {
            type = "https://tools.ietf.org/html/rfc6585#section-4",
            title = "Too many requests",
            status = StatusCodes.Status429TooManyRequests,
            traceId = context.HttpContext.TraceIdentifier
        }, cancellationToken);
    };
    // Global per-IP fixed window protects every endpoint from abuse.
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
        RateLimitPartition.GetFixedWindowLimiter(
            "global:" + (context.Connection.RemoteIpAddress?.ToString() ?? "unknown"),
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = Math.Max(1, rateLimitOptions.GlobalPermitPerMinute),
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
    // Stricter per-IP window for authentication endpoints (applied via [EnableRateLimiting("auth")]).
    options.AddPolicy("auth", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = Math.Max(1, rateLimitOptions.AuthPermitPerMinute),
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
            AutoReplenishment = true
        }));
    // Contact form: 3 submissions per 10 minutes per IP.
    options.AddPolicy("contact", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 3,
            Window = TimeSpan.FromMinutes(10),
            QueueLimit = 0,
            AutoReplenishment = true
        }));
    // Instructor announcements: 20 announcements per hour per instructor (identified by user ID).
    options.AddPolicy("announcements", context =>
    {
        var userId = context.User.FindFirst("sub")?.Value ?? context.User.FindFirst("userId")?.Value ?? context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return RateLimitPartition.GetFixedWindowLimiter(
            "announcements:" + userId,
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 20,
                Window = TimeSpan.FromHours(1),
                QueueLimit = 0,
                AutoReplenishment = true
            });
    });
});
builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = context =>
    {
        context.ProblemDetails.Extensions["traceId"] = context.HttpContext.TraceIdentifier;
        context.ProblemDetails.Extensions.Remove("exception");
    };
});

var foundation = builder.Configuration.GetSection(ApplicationFoundationOptions.SectionName).Get<ApplicationFoundationOptions>()
    ?? new ApplicationFoundationOptions();
foreach (var configuredOrigin in foundation.CorsOrigins)
{
    if (!Uri.TryCreate(configuredOrigin, UriKind.Absolute, out var uri)
        || (!builder.Environment.IsDevelopment()
            && uri.Scheme != Uri.UriSchemeHttps)
        || (builder.Environment.IsDevelopment()
            && uri.Scheme is not ("http" or "https")))
    {
        throw new InvalidOperationException($"Foundation:CorsOrigins contains an invalid origin: '{configuredOrigin}'.");
    }
}
var corsOrigins = foundation.CorsOrigins
    .Where(origin => Uri.TryCreate(origin, UriKind.Absolute, out var uri)
        && (builder.Environment.IsDevelopment()
            ? uri.Scheme is "http" or "https"
            : uri.Scheme == Uri.UriSchemeHttps))
    .Distinct(StringComparer.OrdinalIgnoreCase)
    .ToArray();
builder.Services.AddCors(options => options.AddPolicy("academy", policy =>
{
    if (corsOrigins.Length > 0)
    {
        policy.WithOrigins(corsOrigins).AllowAnyHeader().AllowAnyMethod().AllowCredentials();
    }
    else
    {
        policy.SetIsOriginAllowed(origin =>
        {
            if (!Uri.TryCreate(origin, UriKind.Absolute, out var uri)) return false;
            return builder.Environment.IsDevelopment()
                && (uri.Host == "localhost" || uri.Host == "127.0.0.1" || uri.Host.EndsWith(".localhost", StringComparison.OrdinalIgnoreCase));
        }).AllowAnyHeader().AllowAnyMethod().AllowCredentials();
    }
}));

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.JsonSerializerOptions.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
    });

// Production CORS origins must be explicitly configured. Never allow wildcard
// origins with credentials, and never silently fall back to an insecure policy.
if (!builder.Environment.IsDevelopment() && corsOrigins.Length == 0)
{
    throw new InvalidOperationException("Configure Foundation:CorsOrigins for production. Production must not use wildcard origins with credentials.");
}

builder.Services.AddFluentValidationClientsideAdapters()
    .AddValidatorsFromAssemblyContaining<Program>();

builder.Services.AddValidationFilter();
builder.Services.AddOpenApi();
builder.Services.AddScoped<TokenService>();
builder.Services.AddScoped<IRecommendationProvider, RuleBasedRecommendationProvider>();
builder.Services.AddScoped<IEnrollmentAccessService, EnrollmentAccessService>();
builder.Services.AddScoped<IEnrollmentService, EnrollmentService>();
builder.Services.AddScoped<ILearningEligibilityService, LearningEligibilityService>();
builder.Services.AddScoped<IBookmarkService, BookmarkService>();
builder.Services.AddScoped<IAchievementService, AchievementService>();
builder.Services.AddScoped<IGradeCalculationService, GradeCalculationService>();
builder.Services.AddScoped<CertificateEligibilityService>();
builder.Services.AddScoped<IDashboardQueryService, DashboardQueryService>();
builder.Services.AddScoped<CertificatePdfService>();
builder.Services.AddScoped<CertificateIssuanceService>();
builder.Services.AddScoped<AutomaticCertificateIssuanceService>();

builder.Services.AddOptions<AlphaMedicalAcademy.Server.Configuration.PaymentOptions>()
    .Bind(builder.Configuration.GetSection("Payments"));
builder.Services.AddSingleton<AlphaMedicalAcademy.Server.Services.Payments.IPaymentGateway, AlphaMedicalAcademy.Server.Services.Payments.ManualPaymentGateway>();
builder.Services.AddSingleton<AlphaMedicalAcademy.Server.Services.Payments.IPaymentGateway, AlphaMedicalAcademy.Server.Services.Payments.StripePaymentGateway>();
builder.Services.AddSingleton<AlphaMedicalAcademy.Server.Services.Payments.IPaymentGateway, AlphaMedicalAcademy.Server.Services.Payments.PayPalPaymentGateway>();
builder.Services.AddHttpClient("HesabPay", client => client.Timeout = TimeSpan.FromSeconds(30));
builder.Services.AddSingleton<AlphaMedicalAcademy.Server.Services.Payments.IPaymentGateway, AlphaMedicalAcademy.Server.Services.Payments.HesabPayPaymentGateway>();
builder.Services.AddScoped<AlphaMedicalAcademy.Server.Services.Payments.PricingService>();
builder.Services.AddScoped<AlphaMedicalAcademy.Server.Services.Payments.PaymentGatewayFactory>();

builder.Services.AddScoped<AlphaMedicalAcademy.Server.Services.Promotions.DiscountService>();
builder.Services.AddScoped<AlphaMedicalAcademy.Server.Services.Promotions.ScholarshipService>();
builder.Services.AddScoped<AlphaMedicalAcademy.Server.Services.Promotions.OrganizationService>();

builder.Services.Configure<AlphaMedicalAcademy.Server.Configuration.SubscriptionOptions>(
    builder.Configuration.GetSection(AlphaMedicalAcademy.Server.Configuration.SubscriptionOptions.SectionName));
builder.Services.AddScoped<AlphaMedicalAcademy.Server.Services.Subscriptions.SubscriptionService>();
builder.Services.AddScoped<AlphaMedicalAcademy.Server.Services.Subscriptions.IPaymentIntegration>(
    provider => provider.GetRequiredService<AlphaMedicalAcademy.Server.Services.Subscriptions.SubscriptionService>());
builder.Services.AddHostedService<AlphaMedicalAcademy.Server.Services.Subscriptions.SubscriptionBackgroundService>();

builder.Services.AddScoped<AlphaMedicalAcademy.Server.Services.Payments.PaymentProcessingService>();

builder.Services.Configure<AlphaMedicalAcademy.Server.Configuration.FinancialOptions>(
    builder.Configuration.GetSection(AlphaMedicalAcademy.Server.Configuration.FinancialOptions.SectionName));
builder.Services.Configure<AlphaMedicalAcademy.Server.Configuration.RefundPolicyOptions>(
    builder.Configuration.GetSection(AlphaMedicalAcademy.Server.Configuration.RefundPolicyOptions.SectionName));
builder.Services.AddScoped<AlphaMedicalAcademy.Server.Services.Financial.InvoiceService>();
builder.Services.AddScoped<AlphaMedicalAcademy.Server.Services.Financial.ReceiptService>();
builder.Services.AddScoped<AlphaMedicalAcademy.Server.Services.Financial.RefundService>();
builder.Services.AddScoped<AlphaMedicalAcademy.Server.Services.Financial.FinancialDashboardService>();
builder.Services.AddScoped<AlphaMedicalAcademy.Server.Services.Financial.FinancialReportsService>();

builder.Services.AddScoped<AlphaMedicalAcademy.Server.Services.Instructor.InstructorApplicationService>();
builder.Services.AddScoped<AlphaMedicalAcademy.Server.Services.Instructor.InstructorDashboardService>();
builder.Services.AddScoped<AlphaMedicalAcademy.Server.Services.Instructor.InstructorCourseService>();
builder.Services.AddScoped<AlphaMedicalAcademy.Server.Services.Instructor.InstructorStudentService>();
builder.Services.AddScoped<AlphaMedicalAcademy.Server.Services.Instructor.InstructorMarketingService>();
builder.Services.AddScoped<AlphaMedicalAcademy.Server.Services.Instructor.InstructorFeedbackService>();
builder.Services.AddScoped<AlphaMedicalAcademy.Server.Services.Instructor.AnnouncementService>();
builder.Services.AddScoped<AlphaMedicalAcademy.Server.Services.Instructor.LiveClassService>();

// Module 27 — live class meeting providers.
builder.Services.Configure<AlphaMedicalAcademy.Server.Configuration.LiveProvidersOptions>(
    builder.Configuration.GetSection("LiveProviders"));
builder.Services.AddSingleton(sp => sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<AlphaMedicalAcademy.Server.Configuration.LiveProvidersOptions>>().Value);
builder.Services.AddHttpClient("zoom", client => client.Timeout = TimeSpan.FromSeconds(30));
builder.Services.AddHttpClient("teams", client => client.Timeout = TimeSpan.FromSeconds(30));
builder.Services.AddHttpClient("google", client => client.Timeout = TimeSpan.FromSeconds(30));
builder.Services.AddSingleton<AlphaMedicalAcademy.Server.Services.Live.Providers.IMeetingProviderAdapter, AlphaMedicalAcademy.Server.Services.Live.Providers.ZoomMeetingProviderAdapter>();
builder.Services.AddSingleton<AlphaMedicalAcademy.Server.Services.Live.Providers.IMeetingProviderAdapter, AlphaMedicalAcademy.Server.Services.Live.Providers.MicrosoftTeamsMeetingProviderAdapter>();
builder.Services.AddSingleton<AlphaMedicalAcademy.Server.Services.Live.Providers.IMeetingProviderAdapter, AlphaMedicalAcademy.Server.Services.Live.Providers.GoogleMeetMeetingProviderAdapter>();
builder.Services.AddSingleton<AlphaMedicalAcademy.Server.Services.Live.Providers.IMeetingProviderAdapter, AlphaMedicalAcademy.Server.Services.Live.Providers.WebRtcMeetingProviderAdapter>();
builder.Services.AddSingleton<AlphaMedicalAcademy.Server.Services.Live.Providers.MeetingProviderFactory>();
builder.Services.AddHostedService<AlphaMedicalAcademy.Server.Services.Live.LiveClassReminderBackgroundService>();
builder.Services.AddScoped<AlphaMedicalAcademy.Server.Services.Instructor.InstructorResourceService>();
builder.Services.AddScoped<AlphaMedicalAcademy.Server.Services.Instructor.InstructorProfileService>();
builder.Services.AddScoped<AlphaMedicalAcademy.Server.Services.Instructor.EarningsService>();
builder.Services.AddScoped<AlphaMedicalAcademy.Server.Services.Instructor.InstructorSettingsService>();

// Module 28 — discussion forum and learning community.
builder.Services.AddScoped<AlphaMedicalAcademy.Server.Services.Community.ForumAccessService>();
builder.Services.AddScoped<AlphaMedicalAcademy.Server.Services.Community.ForumSpamGuard>();
builder.Services.AddScoped<AlphaMedicalAcademy.Server.Services.Community.ForumNotificationService>();
builder.Services.AddScoped<AlphaMedicalAcademy.Server.Services.Community.ForumService>();
builder.Services.AddScoped<AlphaMedicalAcademy.Server.Services.Community.ForumModerationService>();

// Module 29 — internal messaging system.
builder.Services.Configure<AlphaMedicalAcademy.Server.Configuration.MessagingOptions>(
    builder.Configuration.GetSection(AlphaMedicalAcademy.Server.Configuration.MessagingOptions.SectionName));
builder.Services.AddSignalR();
builder.Services.AddScoped<AlphaMedicalAcademy.Server.Services.Messaging.MessagingAccessService>();
builder.Services.AddScoped<AlphaMedicalAcademy.Server.Services.Messaging.MessagingService>();
builder.Services.AddScoped<AlphaMedicalAcademy.Server.Services.Messaging.MessagingAdministrationService>();
builder.Services.AddHostedService<AlphaMedicalAcademy.Server.Services.Messaging.MessageRetentionBackgroundService>();

// Module 30 — notification and communication management.
builder.Services.Configure<AlphaMedicalAcademy.Server.Configuration.NotificationOptions>(
    builder.Configuration.GetSection(AlphaMedicalAcademy.Server.Configuration.NotificationOptions.SectionName));
builder.Services.AddHttpClient("sms", client => client.Timeout = TimeSpan.FromSeconds(20));
builder.Services.AddHttpClient("webpush", client => client.Timeout = TimeSpan.FromSeconds(20));
builder.Services.AddScoped<AlphaMedicalAcademy.Server.Services.Notifications.EmailTemplateService>();
builder.Services.AddScoped<AlphaMedicalAcademy.Server.Services.Notifications.NotificationPreferenceService>();
builder.Services.AddScoped<AlphaMedicalAcademy.Server.Services.Notifications.INotificationChannelProvider, AlphaMedicalAcademy.Server.Services.Notifications.EmailChannelProvider>();
builder.Services.AddScoped<AlphaMedicalAcademy.Server.Services.Notifications.INotificationChannelProvider, AlphaMedicalAcademy.Server.Services.Notifications.SmsChannelProvider>();
builder.Services.AddScoped<AlphaMedicalAcademy.Server.Services.Notifications.INotificationChannelProvider, AlphaMedicalAcademy.Server.Services.Notifications.WebPushChannelProvider>();
builder.Services.AddScoped<IReadOnlyDictionary<AlphaMedicalAcademy.Server.Data.NotificationChannel, AlphaMedicalAcademy.Server.Services.Notifications.INotificationChannelProvider>>(
    provider => provider.GetServices<AlphaMedicalAcademy.Server.Services.Notifications.INotificationChannelProvider>()
        .ToDictionary(channel => channel.Channel));
builder.Services.AddScoped<AlphaMedicalAcademy.Server.Services.Notifications.INotificationService, AlphaMedicalAcademy.Server.Services.Notifications.NotificationService>();
builder.Services.AddHostedService<AlphaMedicalAcademy.Server.Services.Notifications.NotificationBackgroundService>();

// Module 31 — administrator portal: audit + system/content administration.
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<AlphaMedicalAcademy.Server.Services.IAuditService, AlphaMedicalAcademy.Server.Services.AuditService>();
builder.Services.AddScoped<AlphaMedicalAcademy.Server.Services.Analytics.AnalyticsService>();

builder.Services.AddScoped<Microsoft.AspNetCore.Authorization.IAuthorizationHandler, AlphaMedicalAcademy.Server.Auth.ScopedCourseAuthorizationHandler>();
builder.Services.AddAuthorizationBuilder()
    .AddPolicy("courses.scoped", policy => policy.Requirements.Add(new AlphaMedicalAcademy.Server.Auth.ScopedCourseAuthorizationRequirement("courses.view")))
    .AddPolicy("lessons.scoped", policy => policy.Requirements.Add(new AlphaMedicalAcademy.Server.Auth.ScopedCourseAuthorizationRequirement("lessons.view")))
    .AddPolicy("assessments.scoped", policy => policy.Requirements.Add(new AlphaMedicalAcademy.Server.Auth.ScopedCourseAuthorizationRequirement("assessments.view")))
    .AddPolicy("assignments.scoped", policy => policy.Requirements.Add(new AlphaMedicalAcademy.Server.Auth.ScopedCourseAuthorizationRequirement("assignments.view")))
    .AddPolicy("enrollments.scoped", policy => policy.Requirements.Add(new AlphaMedicalAcademy.Server.Auth.ScopedCourseAuthorizationRequirement("enrollments.view")));

// Module 32 — scheduled content publication (drafts with a past PublishAtUtc auto-publish).
builder.Services.AddScoped<AlphaMedicalAcademy.Server.Services.Content.ScheduledPublishService>();
builder.Services.AddHostedService<AlphaMedicalAcademy.Server.Services.Content.ScheduledPublishBackgroundService>();

// External link validation service
builder.Services.AddExternalLinkValidation();

// Orphan cleanup background service (Module 12 - storage)
builder.Services.AddOptions<AlphaMedicalAcademy.Server.Services.BackgroundJobs.OrphanCleanupOptions>()
    .Bind(builder.Configuration.GetSection(AlphaMedicalAcademy.Server.Services.BackgroundJobs.OrphanCleanupOptions.SectionName))
    .Validate(options => options.CleanupInterval > TimeSpan.Zero,
        "OrphanCleanup:CleanupInterval must be greater than zero.")
    .Validate(options => options.InitialDelay >= TimeSpan.Zero,
        "OrphanCleanup:InitialDelay cannot be negative.")
    .Validate(options => options.MinimumOrphanAge >= TimeSpan.Zero,
        "OrphanCleanup:MinimumOrphanAge cannot be negative.")
    .Validate(options => options.MaxFilesPerRun is > 0 and <= 10000,
        "OrphanCleanup:MaxFilesPerRun must be between 1 and 10000.")
    .ValidateOnStart();
builder.Services.AddStorageServices(builder.Configuration);
builder.Services.AddHostedService<AlphaMedicalAcademy.Server.Services.BackgroundJobs.OrphanCleanupBackgroundService>();

// Module 32 — AI provider architecture (server-side keys, usage/cost tracking, admin availability).
builder.Services.Configure<AlphaMedicalAcademy.Server.Configuration.AiOptions>(
    builder.Configuration.GetSection(AlphaMedicalAcademy.Server.Configuration.AiOptions.SectionName));
builder.Services.AddHttpClient("ai", client => client.Timeout = TimeSpan.FromSeconds(60));
// The built-in heuristic provider is always available as a safe fallback. When an external
// provider id is configured with an endpoint + key (OpenAI, Azure OpenAI, Anthropic, or any
// OpenAI-compatible endpoint), it is registered as the active provider.
builder.Services.AddSingleton<AlphaMedicalAcademy.Server.Services.Ai.HeuristicAiProvider>();
builder.Services.AddSingleton<AlphaMedicalAcademy.Server.Services.Ai.IAiProvider>(provider =>
{
    var options = provider.GetRequiredService<Microsoft.Extensions.Options.IOptions<AlphaMedicalAcademy.Server.Configuration.AiOptions>>().Value;
    if (!string.IsNullOrWhiteSpace(options.Provider)
        && !string.Equals(options.Provider, "heuristic", StringComparison.OrdinalIgnoreCase)
        && !string.IsNullOrWhiteSpace(options.ApiKey)
        && !string.IsNullOrWhiteSpace(options.Endpoint))
    {
        return new AlphaMedicalAcademy.Server.Services.Ai.ConfiguredAiProvider(
            provider.GetRequiredService<IHttpClientFactory>(),
            provider.GetRequiredService<Microsoft.Extensions.Options.IOptions<AlphaMedicalAcademy.Server.Configuration.AiOptions>>());
    }
    return provider.GetRequiredService<AlphaMedicalAcademy.Server.Services.Ai.HeuristicAiProvider>();
});
builder.Services.AddScoped<AlphaMedicalAcademy.Server.Services.Ai.IAiService, AlphaMedicalAcademy.Server.Services.Ai.AiService>();
builder.Services.AddScoped<AlphaMedicalAcademy.Server.Services.Ai.CourseQaService>();

var app = builder.Build();

app.UseCorrelationId();

await RoleSeeder.SeedAsync(app.Services, app.Configuration, app.Logger);
await using (var scope = app.Services.CreateAsyncScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await DepartmentCatalogSeeder.SeedAsync(dbContext);
    await PublicContentSeeder.SeedAsync(dbContext);
    await AlphaMedicalAcademy.Server.Auth.AchievementSeeder.SeedAsync(dbContext, app.Logger);
    await CertificateTemplateSeeder.SeedAsync(dbContext);
    await AlphaMedicalAcademy.Server.Discovery.FullTextSearchSetup.EnsureAsync(dbContext, app.Logger);
    await AlphaMedicalAcademy.Server.Services.Community.CommunitySeeder.SeedAsync(dbContext, CancellationToken.None);
    await AlphaMedicalAcademy.Server.Services.Notifications.NotificationTemplateSeeder.SeedAsync(app.Services, CancellationToken.None);
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseForwardedHeaders();
app.UseDefaultFiles();

// Static files with Cache-Control headers
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = ctx =>
    {
        var path = ctx.File.Name;
        var isImmutable = path.Contains(".", StringComparison.Ordinal) && 
            (path.EndsWith(".js", StringComparison.OrdinalIgnoreCase) ||
             path.EndsWith(".css", StringComparison.OrdinalIgnoreCase) ||
             path.EndsWith(".woff", StringComparison.OrdinalIgnoreCase) ||
             path.EndsWith(".woff2", StringComparison.OrdinalIgnoreCase) ||
             path.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ||
             path.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) ||
             path.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase) ||
             path.EndsWith(".gif", StringComparison.OrdinalIgnoreCase) ||
             path.EndsWith(".svg", StringComparison.OrdinalIgnoreCase) ||
             path.EndsWith(".ico", StringComparison.OrdinalIgnoreCase));

        if (isImmutable)
        {
            // 1 year with immutable for versioned/fingerprinted assets
            ctx.Context.Response.Headers.CacheControl = "public, max-age=31536000, immutable";
        }
        else
        {
            // 1 hour for HTML and other assets
            ctx.Context.Response.Headers.CacheControl = "public, max-age=3600, must-revalidate";
        }
    }
});

app.UseSerilogRequestLogging(options =>
{
    options.GetLevel = (httpContext, elapsed, ex) => ex is not null
        ? Serilog.Events.LogEventLevel.Error
        : httpContext.Response.StatusCode >= 500
            ? Serilog.Events.LogEventLevel.Error
            : Serilog.Events.LogEventLevel.Information;
});
app.UseMiddleware<AlphaMedicalAcademy.Server.Middleware.ApiExceptionMiddleware>();
app.UseMiddleware<AlphaMedicalAcademy.Server.Middleware.SlowRequestMiddleware>();
app.UseCors("academy");

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.UseAuthentication();
app.UseAuthorization();

// Rate limiting is activated after routing has established endpoint metadata so the
// [EnableRateLimiting(...)] policies resolve, and before endpoint execution.
app.UseRateLimiter();

// Response Compression (must be before OutputCache and ResponseCaching)
app.UseResponseCompression();

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

// Output Caching (modern replacement for ResponseCaching)
app.UseOutputCache();

// Legacy Response Caching (required by [ResponseCache] VaryByQueryKeys)
app.UseResponseCaching();

// Content-Security-Policy and related hardening headers. In production, terminate TLS at the
// reverse proxy and keep these headers aligned with the proxy configuration.
app.Use(async (context, next) =>
{
    var headers = context.Response.Headers;
    headers["X-Content-Type-Options"] = "nosniff";
    headers["X-Frame-Options"] = "DENY";
    headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=(), payment=(self)";
    if (!headers.ContainsKey("Content-Security-Policy"))
    {
        headers["Content-Security-Policy"] =
            "default-src 'self'; " +
            "script-src 'self'; " +
            "style-src 'self' 'unsafe-inline' https://fonts.googleapis.com; " +
            "img-src 'self' data: blob: https:; " +
            "font-src 'self' data: https://fonts.gstatic.com; " +
            "connect-src 'self' https: wss:; " +
            "frame-ancestors 'none'; " +
            "base-uri 'self'; " +
            "form-action 'self'";
    }
    await next();
});
app.MapControllers();
app.MapHub<AlphaMedicalAcademy.Server.Hubs.MessagingHub>("/hubs/messaging");
app.MapHub<AlphaMedicalAcademy.Server.Hubs.NotificationHub>("/hubs/notifications");
app.MapHub<AlphaMedicalAcademy.Server.Hubs.ReminderHub>("/hubs/reminders");
app.MapHub<AlphaMedicalAcademy.Server.Hubs.DashboardHub>("/hubs/dashboard");
app.MapHealthChecks("/health", new HealthCheckOptions
{
    Predicate = _ => false,
    ResponseWriter = async (context, report) =>
    {
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsJsonAsync(new { status = "Healthy" });
    }
});
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready"),
    ResponseWriter = async (context, report) =>
    {
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsJsonAsync(new
        {
            status = report.Status.ToString(),
            checks = report.Entries.Select(entry => new
            {
                name = entry.Key,
                status = entry.Value.Status.ToString(),
                description = entry.Value.Description
            }),
            durationMilliseconds = report.TotalDuration.TotalMilliseconds
        });
    }
});
app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false,
    ResponseWriter = async (context, report) =>
    {
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsJsonAsync(new { status = "Healthy" });
    }
});
app.MapFallbackToFile("/client/index.html");

app.Run();

public partial class Program { }
