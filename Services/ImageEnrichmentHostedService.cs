using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using well_fresh_pharma.Data;

namespace well_fresh_pharma.Services;

public sealed class ImageEnrichmentHostedService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IWebHostEnvironment _env;
    private readonly ILogger<ImageEnrichmentHostedService> _logger;

    public ImageEnrichmentHostedService(
        IServiceScopeFactory scopeFactory,
        IWebHostEnvironment env,
        ILogger<ImageEnrichmentHostedService> logger)
    {
        _scopeFactory = scopeFactory;
        _env = env;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Delay briefly to let the app start listening before doing any network I/O.
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
        }
        catch
        {
            return;
        }

        if (!_env.IsDevelopment())
        {
            return;
        }

        try
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var fetcher = scope.ServiceProvider.GetRequiredService<OpenLicenseImageService>();

            var products = await db.Products
                .Where(p => p.ImageUrl == null || p.ImageUrl == "")
                .OrderBy(p => p.Id)
                .ToListAsync(stoppingToken);

            if (products.Count == 0)
            {
                return;
            }

            var attributions = new List<OpenLicenseAttribution>();

            foreach (var p in products)
            {
                if (stoppingToken.IsCancellationRequested) break;

                var result = await fetcher.TryDownloadImageAsync(p, _env.WebRootPath, stoppingToken);
                if (result == null) continue;

                p.ImageUrl = result.Value.imageUrl;
                p.LastUpdated = DateTime.Now;
                attributions.Add(result.Value.attribution);

                // Small delay to be gentle to the public API.
                try
                {
                    await Task.Delay(200, stoppingToken);
                }
                catch
                {
                    break;
                }
            }

            if (db.ChangeTracker.HasChanges())
            {
                await db.SaveChangesAsync(stoppingToken);
            }

            if (attributions.Count > 0)
            {
                await WriteAttributionsAsync(attributions, _env.WebRootPath, stoppingToken);
            }
        }
        catch (Exception ex)
        {
            // Never bring down the app because of image fetching.
            _logger.LogDebug(ex, "Image enrichment failed");
        }
    }

    private static async Task WriteAttributionsAsync(
        List<OpenLicenseAttribution> newItems,
        string webRootPath,
        CancellationToken ct)
    {
        var autoDir = Path.Combine(webRootPath, "images", "medicines", "auto");
        Directory.CreateDirectory(autoDir);

        var path = Path.Combine(autoDir, "attributions.json");

        var existing = new List<OpenLicenseAttribution>();
        if (File.Exists(path))
        {
            try
            {
                var json = await File.ReadAllTextAsync(path, ct);
                var parsed = JsonSerializer.Deserialize<List<OpenLicenseAttribution>>(json);
                if (parsed != null) existing = parsed;
            }
            catch
            {
                // Ignore read/parse errors; we'll overwrite with what we have.
            }
        }

        // De-dupe by ProductId.
        var byId = existing
            .Concat(newItems)
            .GroupBy(a => a.ProductId)
            .Select(g => g.OrderByDescending(x => x.DownloadedAtUtc).First())
            .OrderBy(a => a.ProductId)
            .ToList();

        var options = new JsonSerializerOptions { WriteIndented = true };
        var output = JsonSerializer.Serialize(byId, options);
        await File.WriteAllTextAsync(path, output, ct);
    }
}
