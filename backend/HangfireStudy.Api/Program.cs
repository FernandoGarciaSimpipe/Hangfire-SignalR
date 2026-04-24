using System.Reflection;
using System.Text;
using System.Text.Json.Serialization;
using HangfireStudy.Api.Common;
using HangfireStudy.Api.Features.Auth;
using HangfireStudy.Api.Features.Jobs;
using HangfireStudy.Api.Features.Processing;
using HangfireStudy.Api.Features.Reports;
using HangfireStudy.Api.Infrastructure.Auth;
using HangfireStudy.Api.Infrastructure.Data;
using HangfireStudy.Api.Infrastructure.Hangfire;
using HangfireStudy.Api.Infrastructure.SignalR;
using HangfireStudy.Api.Infrastructure.Storage;
using Hangfire;
using Hangfire.Storage.SQLite;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// ---------- Configuração ----------
builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection("Jwt"));
var jwtOptions = builder.Configuration.GetSection("Jwt").Get<JwtOptions>()
                 ?? throw new InvalidOperationException("Seção Jwt ausente no appsettings.");

// ---------- EF Core (SQLite) ----------
var appDbPath = builder.Configuration["Database:AppDbPath"] ?? "app.db";
var hangfireDbPath = builder.Configuration["Database:HangfireDbPath"] ?? "hangfire.db";

builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseSqlite($"Data Source={appDbPath}"));

// ---------- Serviços de aplicação ----------
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();
builder.Services.AddScoped<IPasswordHasher, BCryptPasswordHasher>();
builder.Services.AddScoped<IJwtTokenService, JwtTokenService>();
builder.Services.AddScoped<IFileStorage, LocalFileStorage>();
builder.Services.AddScoped<IJobsNotifier, JobsNotifier>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<JobsService>();
builder.Services.AddScoped<ReportProcessingJob>();
builder.Services.AddSingleton<ReportGenerator>();

// ---------- Autenticação JWT ----------
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(opt =>
    {
        opt.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidAudience = jwtOptions.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.Key)),
            ClockSkew = TimeSpan.FromSeconds(30)
        };

        // SignalR precisa do token via query string porque WebSockets não
        // suportam headers customizados de forma universal.
        opt.Events = new JwtBearerEvents
        {
            OnMessageReceived = ctx =>
            {
                var token = ctx.Request.Query["access_token"];
                var path = ctx.HttpContext.Request.Path;
                if (!string.IsNullOrEmpty(token) && path.StartsWithSegments("/hubs"))
                    ctx.Token = token;
                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization();

// ---------- Hangfire ----------
builder.Services.AddHangfire(cfg => cfg
    .UseSimpleAssemblyNameTypeSerializer()
    .UseRecommendedSerializerSettings()
    .UseSQLiteStorage(hangfireDbPath));

builder.Services.AddHangfireServer(options =>
{
    // A ORDEM aqui é a prioridade: o worker sempre tenta "critical" antes de "default" antes de "low".
    options.Queues = new[] { "critical", "default", "low" };
    options.WorkerCount = Math.Max(2, Environment.ProcessorCount);
});

builder.Services.AddScoped<AdminDashboardAuthFilter>();

// ---------- SignalR ----------
builder.Services.AddSignalR();

// ---------- CORS ----------
const string CorsPolicy = "frontend";
builder.Services.AddCors(o => o.AddPolicy(CorsPolicy, p =>
{
    var origins = builder.Configuration.GetSection("Cors:Origins").Get<string[]>()
                  ?? new[] { "http://localhost:5173" };
    p.WithOrigins(origins)
     .AllowAnyHeader()
     .AllowAnyMethod()
     .AllowCredentials();
}));

// ---------- Controllers / OpenAPI ----------
builder.Services
    .AddControllers()
    .AddJsonOptions(o =>
    {
        // Serializa/deserializa enums como strings ("Critical", "Default", ...).
        o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Hangfire + SignalR Study API",
        Version = "v1",
        Description =
            "API de estudo demonstrando filas com prioridade (Hangfire) e progresso em tempo real (SignalR). " +
            "Consulte também **docs/API.md** para o contrato do Hub SignalR."
    });

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Cole apenas o token (sem o prefixo 'Bearer ')."
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });

    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath)) c.IncludeXmlComments(xmlPath, includeControllerXmlComments: true);
});

// ---------- Build & pipeline ----------
var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
    await DatabaseSeeder.SeedAsync(db, hasher);
}

app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "Hangfire Study API v1"));
}

app.UseCors(CorsPolicy);
app.UseAuthentication();
app.UseAuthorization();

app.UseHangfireDashboard("/hangfire", new DashboardOptions
{
    Authorization = new[] { new AdminDashboardAuthFilter(app.Environment) },
    DashboardTitle = "Hangfire Study Dashboard"
});

app.MapControllers();
app.MapHub<JobsHub>("/hubs/jobs");

app.Run();

/// <summary>Entry point exposto para facilitar testes de integração futuros.</summary>
public partial class Program { }
