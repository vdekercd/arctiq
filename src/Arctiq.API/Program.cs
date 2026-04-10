using Arctiq.API.Data;
using Arctiq.API.Data.Entities;
using Arctiq.API.Services.Crypto;
using Arctiq.API.Services.Git;
using Arctiq.API.Services.Parsing;
using Arctiq.API.Services.Eval;
using Arctiq.API.Services.Providers;
using Arctiq.API.Services.Scanning;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.Services.AddFastEndpoints();
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? ["http://localhost:5173"];
builder.Services.AddCors(options =>
    options.AddDefaultPolicy(policy => policy
        .WithOrigins(allowedOrigins)
        .AllowAnyHeader()
        .AllowAnyMethod()));

// Data
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? $"Data Source={Path.Combine(builder.Environment.ContentRootPath, "arctiq.db")}";
builder.Services.AddDbContext<ArctiqDbContext>(opt => opt.UseSqlite(connectionString));

// Services
builder.Services.AddSingleton<EncryptionService>();
builder.Services.AddScoped<GitProviderService>();
builder.Services.AddScoped<SkillParserService>();
builder.Services.AddScoped<RepositoryScanService>();
builder.Services.AddHttpClient();
#pragma warning disable EXTEXP0001
builder.Services.AddHttpClient("llm")
    .RemoveAllResilienceHandlers()
    .ConfigureHttpClient(c => c.Timeout = TimeSpan.FromMinutes(10));
#pragma warning restore EXTEXP0001
builder.Services.AddScoped<ProviderConnectivityService>();
builder.Services.AddScoped<LlmProviderClient>();
builder.Services.AddSingleton<EvalExecutionService>();
builder.Services.AddSingleton<RunExecutionQueue>();
builder.Services.AddHostedService<RunExecutionWorker>();

var app = builder.Build();

// Auto-migrate on startup (dev convenience)
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ArctiqDbContext>();
    if (db.Database.IsRelational())
        db.Database.Migrate();
    else
        db.Database.EnsureCreated();

    // Re-enqueue any runs that were in progress when the app last stopped
    var queue = app.Services.GetRequiredService<RunExecutionQueue>();
    var stuckRuns = await db.Runs
        .Where(r => r.Status == RunStatus.Running)
        .Select(r => r.Id)
        .ToListAsync();

    foreach (var runId in stuckRuns)
    {
        app.Logger.LogInformation("Recovering stuck run {RunId}", runId);
        queue.Enqueue(runId);
    }
}

app.MapDefaultEndpoints();
app.UseCors();
app.UseFastEndpoints();

app.Run();

// Enables WebApplicationFactory<Program> in tests
public partial class Program { }
