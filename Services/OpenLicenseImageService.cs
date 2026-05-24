using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using well_fresh_pharma.Models;

namespace well_fresh_pharma.Services;

public sealed record OpenLicenseAttribution(
    int ProductId,
    string ProductName,
    string Source,
    string PageUrl,
    string? Author,
    string? License,
    string? LicenseUrl,
    DateTime DownloadedAtUtc,
    string LocalPath
);

public sealed class OpenLicenseImageService
{
    private readonly HttpClient _http;
    private readonly ILogger<OpenLicenseImageService> _logger;

    public OpenLicenseImageService(HttpClient http, ILogger<OpenLicenseImageService> logger)
    {
        _http = http;
        _logger = logger;

        // Wikimedia recommends setting a descriptive User-Agent.
        if (_http.DefaultRequestHeaders.UserAgent.Count == 0)
        {
            _http.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("WellFreshPharma", "1.0"));
        }
    }

    public async Task<(string imageUrl, OpenLicenseAttribution attribution)?> TryDownloadImageAsync(
        Product product,
        string webRootPath,
        CancellationToken ct)
    {
        if (product.Id <= 0) return null;
        if (string.IsNullOrWhiteSpace(webRootPath)) return null;

        var query = BuildSearchQuery(product);
        if (string.IsNullOrWhiteSpace(query)) return null;

        var apiUrl = BuildCommonsApiUrl(query);

        CommonsImageCandidate? candidate;
        try
        {
            using var resp = await _http.GetAsync(apiUrl, ct);
            if (!resp.IsSuccessStatusCode) return null;

            await using var stream = await resp.Content.ReadAsStreamAsync(ct);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
            candidate = ParseCandidate(doc);
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Commons API lookup failed for {Name}", product.Name);
            return null;
        }

        if (candidate == null || string.IsNullOrWhiteSpace(candidate.ThumbUrl) || string.IsNullOrWhiteSpace(candidate.PageUrl))
        {
            return null;
        }

        var autoDir = Path.Combine(webRootPath, "images", "medicines", "auto");
        Directory.CreateDirectory(autoDir);

        var ext = GuessFileExtension(candidate.ThumbUrl);
        var fileName = $"p{product.Id}{ext}";
        var filePath = Path.Combine(autoDir, fileName);

        // If already downloaded, just return the existing path (no network required).
        if (File.Exists(filePath))
        {
            var existingUrl = $"/images/medicines/auto/{fileName}";
            var existingAttr = new OpenLicenseAttribution(
                product.Id,
                product.Name,
                "Wikimedia Commons",
                candidate.PageUrl,
                candidate.Author,
                candidate.License,
                candidate.LicenseUrl,
                DateTime.UtcNow,
                existingUrl
            );
            return (existingUrl, existingAttr);
        }

        try
        {
            using var imgResp = await _http.GetAsync(candidate.ThumbUrl, ct);
            if (!imgResp.IsSuccessStatusCode) return null;

            var bytes = await imgResp.Content.ReadAsByteArrayAsync(ct);
            if (bytes.Length == 0) return null;

            await File.WriteAllBytesAsync(filePath, bytes, ct);

            var imageUrl = $"/images/medicines/auto/{fileName}";
            var attribution = new OpenLicenseAttribution(
                product.Id,
                product.Name,
                "Wikimedia Commons",
                candidate.PageUrl,
                candidate.Author,
                candidate.License,
                candidate.LicenseUrl,
                DateTime.UtcNow,
                imageUrl
            );

            return (imageUrl, attribution);
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Image download failed for {Name}", product.Name);
            return null;
        }
    }

    private static string BuildSearchQuery(Product product)
    {
        var generic = (product.GenericName ?? string.Empty).Trim();
        if (!string.IsNullOrWhiteSpace(generic))
        {
            return $"{generic} tablet";
        }

        var name = (product.Name ?? string.Empty).Trim();
        if (!string.IsNullOrWhiteSpace(name))
        {
            return $"{name} tablet";
        }

        return string.Empty;
    }

    private static string BuildCommonsApiUrl(string search)
    {
        var q = Uri.EscapeDataString(search + " filetype:bitmap");
        return "https://commons.wikimedia.org/w/api.php" +
               "?action=query" +
               "&format=json" +
               "&generator=search" +
               "&gsrnamespace=6" +
               $"&gsrsearch={q}" +
               "&gsrlimit=1" +
               "&prop=imageinfo" +
               "&iiprop=url|extmetadata" +
               "&iiurlwidth=800";
    }

    private sealed record CommonsImageCandidate(string ThumbUrl, string PageUrl, string? Author, string? License, string? LicenseUrl);

    private static CommonsImageCandidate? ParseCandidate(JsonDocument doc)
    {
        if (!doc.RootElement.TryGetProperty("query", out var query)) return null;
        if (!query.TryGetProperty("pages", out var pages)) return null;

        foreach (var pageProp in pages.EnumerateObject())
        {
            var page = pageProp.Value;

            var title = page.TryGetProperty("title", out var t) ? t.GetString() : null;
            if (string.IsNullOrWhiteSpace(title)) continue;

            var pageUrl = "https://commons.wikimedia.org/wiki/" + Uri.EscapeDataString(title.Replace(' ', '_'));

            if (!page.TryGetProperty("imageinfo", out var imageInfoArr)) continue;
            if (imageInfoArr.ValueKind != JsonValueKind.Array || imageInfoArr.GetArrayLength() == 0) continue;

            var info = imageInfoArr[0];

            var thumbUrl = info.TryGetProperty("thumburl", out var tu) ? tu.GetString() : null;
            if (string.IsNullOrWhiteSpace(thumbUrl))
            {
                thumbUrl = info.TryGetProperty("url", out var u) ? u.GetString() : null;
            }

            string? author = null;
            string? license = null;
            string? licenseUrl = null;

            if (info.TryGetProperty("extmetadata", out var meta))
            {
                author = ReadMetaValue(meta, "Artist") ?? ReadMetaValue(meta, "Author");
                license = ReadMetaValue(meta, "LicenseShortName") ?? ReadMetaValue(meta, "UsageTerms");
                licenseUrl = ReadMetaValue(meta, "LicenseUrl");
            }

            if (string.IsNullOrWhiteSpace(thumbUrl)) return null;
            return new CommonsImageCandidate(thumbUrl, pageUrl, author, license, licenseUrl);
        }

        return null;
    }

    private static string? ReadMetaValue(JsonElement meta, string key)
    {
        if (!meta.TryGetProperty(key, out var item)) return null;
        if (!item.TryGetProperty("value", out var v)) return null;
        return v.GetString();
    }

    private static string GuessFileExtension(string url)
    {
        try
        {
            var uri = new Uri(url);
            var ext = Path.GetExtension(uri.AbsolutePath);
            if (string.IsNullOrWhiteSpace(ext)) return ".jpg";
            ext = ext.ToLowerInvariant();
            return ext is ".jpg" or ".jpeg" or ".png" or ".webp" ? ext : ".jpg";
        }
        catch
        {
            return ".jpg";
        }
    }
}
