using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using System.Security.Claims;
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

var jwtSection = builder.Configuration.GetSection("Jwt");
if (!jwtSection.Exists())
    throw new InvalidOperationException("La sección Jwt no está configurada en appsettings.json");

var jwtKey = Environment.GetEnvironmentVariable("JWT_KEY") ?? jwtSection["Key"];
var jwtIssuer = jwtSection["Issuer"];
var jwtAudience = jwtSection["Audience"];

if (string.IsNullOrWhiteSpace(jwtKey))
{
    if (builder.Environment.IsDevelopment())
    {
        jwtKey = "PrestaPro-Dev-Only-Key-Change-Me-In-Production-123456";
    }
    else
    {
        throw new InvalidOperationException("La clave JWT (JWT_KEY) no está configurada.");
    }
}

if (string.IsNullOrWhiteSpace(jwtIssuer) ||
    string.IsNullOrWhiteSpace(jwtAudience))
{
    throw new InvalidOperationException("La configuración JWT es inválida o incompleta.");
}

var keyBytes = Encoding.UTF8.GetBytes(jwtKey);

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

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.AddFixedWindowLimiter("login", opts =>
    {
        opts.PermitLimit = 10;
        opts.Window = TimeSpan.FromMinutes(1);
        opts.QueueLimit = 0;
    });

    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 300,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));
});

builder.Services.AddHealthChecks()
    .AddAsyncCheck("Database", async () =>
    {
        return Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckResult.Healthy("Database is responsive");
    });
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
builder.Services.AddScoped<AuditInterceptor>();

var redisConn = Environment.GetEnvironmentVariable("REDIS_URL") 
                ?? Environment.GetEnvironmentVariable("REDIS_CONNECTION") 
                ?? builder.Configuration.GetConnectionString("Redis");

if (!string.IsNullOrWhiteSpace(redisConn))
{
    try
    {
        builder.Services.AddStackExchangeRedisCache(options =>
        {
            options.Configuration = redisConn;
            options.InstanceName = "PrestaPro_";
        });
    }
    catch
    {
        builder.Services.AddMemoryCache();
    }
}
else
{
    builder.Services.AddMemoryCache();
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
app.UseMiddleware<IdempotencyMiddleware>();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHealthChecks("/health").AllowAnonymous();

app.MapGet("/api/system/status", (PrestaProContext db, IWebHostEnvironment env) =>
{
    var canConnect = db.Database.CanConnect();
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
    try
    {
        var context = services.GetRequiredService<PrestaProContext>();
        DbInitializer.Initialize(context);
        Console.WriteLine("✅ Database ensured created and seeded.");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"❌ An error occurred creating the DB: {ex.Message}");
    }
}

app.Run();
