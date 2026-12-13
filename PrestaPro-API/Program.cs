using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using System.Text;
using System.Threading.RateLimiting;
using PrestaPro.Core;
using PrestaPro.Data;
using PrestaPro.Interceptors;
using PrestaPro.Storage;
using PrestaPro.Models;
using PrestaPro.Security;
using PrestaPro.Services.Implementations;
using PrestaPro.Services.Implementations.Clients;
using PrestaPro.Services.Interfaces;
using PrestaPro.Services.Interfaces.Clients;

var builder = WebApplication.CreateBuilder(args);

const string DevOnlyJwtKey = "PrestaPro-Dev-Only-Key-Change-Me-In-Production-123456";

var jwtSection = builder.Configuration.GetSection("Jwt");
if (!jwtSection.Exists())
    throw new InvalidOperationException("La sección Jwt no está configurada en appsettings.json");

var jwtKey = Environment.GetEnvironmentVariable("JWT_KEY") ?? jwtSection["Key"];
var jwtIssuer = jwtSection["Issuer"];
var jwtAudience = jwtSection["Audience"];

if (builder.Environment.IsDevelopment())
{
    if (string.IsNullOrWhiteSpace(jwtKey))
        jwtKey = DevOnlyJwtKey;
}
else if (string.IsNullOrWhiteSpace(jwtKey) || jwtKey == DevOnlyJwtKey || Encoding.UTF8.GetByteCount(jwtKey) < 32)
{
    throw new InvalidOperationException(
        "Configure la variable de entorno JWT_KEY con una clave secreta propia de al menos 32 caracteres. " +
        "La clave de desarrollo incluida en appsettings.json no puede utilizarse fuera del entorno Development.");
}

if (string.IsNullOrWhiteSpace(jwtIssuer) ||
    string.IsNullOrWhiteSpace(jwtAudience))
{
    throw new InvalidOperationException("La configuración JWT es inválida o incompleta.");
}

builder.Configuration["Jwt:Key"] = jwtKey;
var keyBytes = Encoding.UTF8.GetBytes(jwtKey);

var demoMode = bool.TryParse(Environment.GetEnvironmentVariable("DEMO_MODE") ?? builder.Configuration["DemoMode"], out var demoModeFlag)
    ? demoModeFlag
    : builder.Environment.IsDevelopment();

var trialDays = int.TryParse(Environment.GetEnvironmentVariable("SaaS_TRIAL_DAYS") ?? builder.Configuration["Trial:Days"], out var trialDaysValue)
    ? Math.Max(0, trialDaysValue)
    : 14;

builder.Services.AddSingleton(new PlatformSettings
{
    DemoMode = demoMode,
    PaymentsWebhookSecret = Environment.GetEnvironmentVariable("PAYMENTS_WEBHOOK_SECRET") ?? builder.Configuration["Payments:WebhookSecret"],
    TrialDays = trialDays
});

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,
            IssuerSigningKey = new SymmetricSecurityKey(keyBytes),
            ClockSkew = TimeSpan.Zero
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});

static string ClientPartitionKey(HttpContext context) => context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

static FixedWindowRateLimiterOptions FixedWindow(int permitLimit) => new()
{
    PermitLimit = permitLimit,
    Window = TimeSpan.FromMinutes(1),
    QueueLimit = 0
};

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (rejectedContext, cancellationToken) =>
    {
        rejectedContext.HttpContext.Response.ContentType = "application/json; charset=utf-8";
        await rejectedContext.HttpContext.Response.WriteAsync(
            "{\"message\":\"Demasiadas solicitudes. Espere un minuto e intente nuevamente.\"}", cancellationToken);
    };

    options.AddPolicy("login", context => RateLimitPartition.GetFixedWindowLimiter(ClientPartitionKey(context), _ => FixedWindow(10)));
    options.AddPolicy("public", context => RateLimitPartition.GetFixedWindowLimiter(ClientPartitionKey(context), _ => FixedWindow(20)));
    options.AddPolicy("simulator", context => RateLimitPartition.GetFixedWindowLimiter(ClientPartitionKey(context), _ => FixedWindow(120)));

    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
        RateLimitPartition.GetFixedWindowLimiter(ClientPartitionKey(context), _ => FixedWindow(300)));
});

builder.Services.AddHealthChecks()
    .AddCheck<DatabaseHealthCheck>("Database");
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
builder.Services.AddScoped<AuditInterceptor>();

var redisConn = Environment.GetEnvironmentVariable("REDIS_URL") 
                ?? Environment.GetEnvironmentVariable("REDIS_CONNECTION") 
                ?? builder.Configuration.GetConnectionString("Redis");

builder.Services.AddMemoryCache();
if (!string.IsNullOrWhiteSpace(redisConn))
{
    builder.Services.AddStackExchangeRedisCache(options =>
    {
        options.Configuration = redisConn;
        options.InstanceName = "PrestaPro_";
    });
}

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        if (builder.Environment.IsDevelopment())
        {
            policy.AllowAnyOrigin()
                  .AllowAnyHeader()
                  .AllowAnyMethod();
        }
        else
        {
            var frontendUrl = Environment.GetEnvironmentVariable("FRONTEND_URL") ?? "https://prestapro.vercel.app";
            var allowedOrigins = new List<string> { frontendUrl, "https://prestapro.vercel.app", "https://prestapro-front.vercel.app", "https://tu-credito.vercel.app" };
            policy.WithOrigins(allowedOrigins.Distinct().ToArray()) 
                  .AllowAnyHeader()
                  .AllowAnyMethod();
        }
    });
});

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
        options.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
    })
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var problem = new Microsoft.AspNetCore.Mvc.ValidationProblemDetails(context.ModelState)
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Datos inválidos"
            };
            problem.Extensions["message"] = context.ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => string.IsNullOrWhiteSpace(e.ErrorMessage) ? "Formato de datos inválido." : e.ErrorMessage)
                .FirstOrDefault() ?? "Datos inválidos.";
            return new Microsoft.AspNetCore.Mvc.BadRequestObjectResult(problem);
        };
    });
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddSwaggerGen(options =>
{

options.SwaggerDoc("v1", new OpenApiInfo
{
    Title = "PrestaPro API",
    Version = "v1"
});

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Bearer {token}"
    });

    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = new List<string>()
    });
});

builder.Services.AddDbContext<PrestaProContext>((sp, options) =>
{
    var interceptor = sp.GetRequiredService<AuditInterceptor>();
    
    var connectionString = Environment.GetEnvironmentVariable("DATABASE_URL") 
                           ?? builder.Configuration.GetConnectionString("DefaultConnection")
                           ?? "Data Source=prestapro.db";

    var dbProvider = Environment.GetEnvironmentVariable("DB_PROVIDER") 
                     ?? builder.Configuration["DbProvider"] 
                     ?? "Sqlite";

    if (dbProvider.Equals("Postgres", StringComparison.OrdinalIgnoreCase))
    {
        options.UseNpgsql(connectionString)
               .AddInterceptors(interceptor);
    }
    else if (dbProvider.Equals("SqlServer", StringComparison.OrdinalIgnoreCase))
    {
        options.UseSqlServer(connectionString)
               .AddInterceptors(interceptor);
    }
    else
    {
        var sqliteConnection = connectionString.Contains("Data Source=") ? connectionString : "Data Source=prestapro.db";
        options.UseSqlite(sqliteConnection)
               .AddInterceptors(interceptor);
    }
});

builder.Services.AddScoped<IPrestamoService, PrestamoService>();
builder.Services.AddScoped<IPrestatarioService, PrestatarioService>();
builder.Services.AddScoped<IPrestamistaService, PrestamistaService>();
builder.Services.AddScoped<ICuotaService, CuotaService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddScoped<IPagoService, PagoService>();
builder.Services.AddScoped<ICalculadoraService, CalculadoraService>();
builder.Services.AddScoped<IEvaluacionCrediticiaService, EvaluacionCrediticiaService>();
builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddScoped<ICajaService, CajaService>();
builder.Services.AddScoped<ICheckoutService, CheckoutService>();
builder.Services.AddScoped<IPortalService, PortalService>();
builder.Services.AddScoped<IRutaCobranzaService, RutaCobranzaService>();
builder.Services.AddScoped<IAnalyticsService, AnalyticsService>();
builder.Services.AddScoped<INotificationDispatcherService, NotificationDispatcherService>();
builder.Services.AddScoped<IPagoOnlineService, PagoOnlineService>();
builder.Services.AddScoped<ISuperAdminService, SuperAdminService>();
builder.Services.AddHostedService<CuotasBackgroundWorker>();

builder.Services.AddHttpClient<IBcraDeudoresService, BcraDeudoresService>((sp, client) =>
{
    var configuration = sp.GetRequiredService<IConfiguration>();
    var baseUrl = configuration["BcraApi:BaseUrl"];
    if (string.IsNullOrEmpty(baseUrl))
    {
        throw new InvalidOperationException("La URL base de la API del BCRA no está configurada.");
    }
    client.BaseAddress = new Uri(baseUrl);
});

builder.Services.AddHttpClient<IDolarService, DolarService>((sp, client) =>
{
    var configuration = sp.GetRequiredService<IConfiguration>();
    var baseUrl = configuration["DolarApi:BaseUrl"];
    client.BaseAddress = new Uri(string.IsNullOrEmpty(baseUrl) ? "https://dolarapi.com/v1/" : baseUrl);
});

builder.Services.AddScoped<JwtTokenGenerator>();

builder.Services.AddAutoMapper(cfg => { }, AppDomain.CurrentDomain.GetAssemblies());

builder.Services.AddScoped<IExportService, ExportService>();

var storageProvider = Environment.GetEnvironmentVariable("STORAGE_PROVIDER") 
                      ?? builder.Configuration["StorageProvider"] 
                      ?? "Local";

if (storageProvider.Equals("S3", StringComparison.OrdinalIgnoreCase) || 
    storageProvider.Equals("Minio", StringComparison.OrdinalIgnoreCase))
{
    builder.Services.AddScoped<IFileStorage, MinioFileStorage>();
}
else
{
    builder.Services.AddScoped<IFileStorage, LocalFileStorage>();
}
builder.Services.AddScoped<IDocumentoService, DocumentoService>();


var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.Use(async (context, next) =>
{
    context.Response.Headers.Append("X-Content-Type-Options", "nosniff");
    context.Response.Headers.Append("X-Frame-Options", "SAMEORIGIN");
    context.Response.Headers.Append("X-XSS-Protection", "1; mode=block");
    context.Response.Headers.Append("Referrer-Policy", "strict-origin-when-cross-origin");
    await next();
});

app.UseCors("AllowFrontend");
app.UseExceptionHandler();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<SubscriptionEnforcementMiddleware>();
app.UseMiddleware<IdempotencyMiddleware>();
app.MapControllers();
app.MapHealthChecks("/health").AllowAnonymous();

app.MapGet("/api/system/status", async (PrestaProContext db, IWebHostEnvironment env, CancellationToken cancellationToken) =>
{
    var canConnect = await db.Database.CanConnectAsync(cancellationToken);
    var provider = db.Database.ProviderName ?? "Unknown";
    var memoryMb = Math.Round(GC.GetTotalMemory(false) / (1024.0 * 1024.0), 2);

    return Results.Ok(new
    {
        status = canConnect ? "Healthy" : "Degraded",
        database = new
        {
            connected = canConnect,
            provider
        },
        system = new
        {
            environment = env.EnvironmentName,
            memoryAllocatedMb = memoryMb,
            serverUtcTime = DateTime.UtcNow,
            version = "PrestaPro v2.0 Enterprise Financial Engine"
        }
    });
}).AllowAnonymous();

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var logger = services.GetRequiredService<ILogger<Program>>();
    try
    {
        var context = services.GetRequiredService<PrestaProContext>();
        var cambiosEsquema = DbInitializer.Initialize(context, seedDemoData: demoMode);
        foreach (var cambio in cambiosEsquema)
        {
            logger.LogWarning("Esquema actualizado automáticamente: {Sql}", cambio);
        }
        DbInitializer.EnsureSuperAdmin(
            context,
            Environment.GetEnvironmentVariable("SUPERADMIN_USER"),
            Environment.GetEnvironmentVariable("SUPERADMIN_PASSWORD"),
            Environment.GetEnvironmentVariable("SUPERADMIN_EMAIL"));
        logger.LogInformation("Base de datos verificada. Modo demo: {DemoMode}", demoMode);
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Error inicializando la base de datos");
    }
}

app.Run();
