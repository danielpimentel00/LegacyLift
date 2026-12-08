using LegacyLift.Api;
using LegacyLift.Application;
using LegacyLift.Infrastructure;
using Microsoft.FeatureManagement;
using System.Diagnostics;
using System.Runtime;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

var useAppConfig = builder.Configuration.GetConnectionString("config") is not null;
if (useAppConfig)
{
    builder.AddAzureAppConfiguration("config", configureOptions: options =>
        options.ConfigureRefresh(refresh => refresh
            .Register("Sentinel", refreshAll: true)
            .SetRefreshInterval(TimeSpan.FromSeconds(30)))
        .UseFeatureFlags(flags => flags.SetRefreshInterval(TimeSpan.FromSeconds(30))));
    builder.Services.AddAzureAppConfiguration();
}

if (builder.Configuration.GetConnectionString("secrets") is not null)
{
    builder.Configuration.AddAzureKeyVaultSecrets("secrets");
}

builder.Services.AddFeatureManagement();
builder.Services.AddApplication();
builder.AddInfrastructure();

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<DomainExceptionHandler>();

var app = builder.Build();

if (useAppConfig)
{
    app.UseAzureAppConfiguration();
}

app.MapGet("/diag/runtime", () =>
{
    var gc = GC.GetGCMemoryInfo();
    return new
    {
        Environment.ProcessorCount,
        GCSettings.IsServerGC,
        HeapLimitMB = gc.TotalAvailableMemoryBytes / 1024 / 1024,
        HeapSizeMB = gc.HeapSizeBytes / 1024 / 1024
    };
});

app.MapGet("/diag/cpu", () =>
{
    var sw = Stopwatch.StartNew();
    double x = 0;
    while (sw.ElapsedMilliseconds < 50) x += Math.Sqrt(sw.ElapsedTicks);
    return Results.Ok(x);
});

app.UseExceptionHandler();
app.MapDefaultEndpoints();
app.MapProductEndpoints();

app.Run();

public partial class Program { }
