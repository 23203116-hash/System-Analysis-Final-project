using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security;
using System.Text;
using well_fresh_pharma.Data;
using well_fresh_pharma.Models;

namespace well_fresh_pharma.Controllers
{
    public class ProductsController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _environment;

        public ProductsController(AppDbContext context, IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
        }

        public async Task<IActionResult> Index(string? search)
        {
            var query = _context.Products.AsQueryable();
            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim().ToLower();
                query = query.Where(p =>
                    p.Name.ToLower().Contains(s) ||
                    p.GenericName.ToLower().Contains(s) ||
                    p.Category.ToLower().Contains(s) ||
                    p.Manufacturer.ToLower().Contains(s));
            }

            var products = await query.OrderBy(p => p.Name).ToListAsync();
            ViewBag.Search = search;
            return View(products);
        }

        [HttpGet]
        public async Task<IActionResult> Image(int id)
        {
            var product = await _context.Products
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == id);

            if (product == null)
            {
                return NotFound();
            }

            var ariaLabel = XmlEscape(product.Name);
            var category = XmlEscape(product.Category);

            var nameLines = WrapWords(product.Name, 22, 3).Select(XmlEscape).ToList();
            var genericLines = WrapWords(product.GenericName ?? string.Empty, 26, 2).Select(XmlEscape).ToList();

            var sb = new StringBuilder();

            sb.AppendLine("""<?xml version="1.0" encoding="UTF-8"?>""");
            sb.AppendLine($"""<svg xmlns="http://www.w3.org/2000/svg" width="800" height="800" viewBox="0 0 800 800" role="img" aria-label="{ariaLabel}">""");
            sb.AppendLine("""  <defs>""");
            sb.AppendLine("""    <linearGradient id="bg" x1="0" y1="0" x2="1" y2="1">""");
            sb.AppendLine("""      <stop offset="0" stop-color="#ffffff"/>""");
            sb.AppendLine("""      <stop offset="1" stop-color="#f3f4f6"/>""");
            sb.AppendLine("""    </linearGradient>""");
            sb.AppendLine("""  </defs>""");
            sb.AppendLine("""  <rect x="0" y="0" width="800" height="800" fill="url(#bg)"/>""");
            sb.AppendLine("""  <rect x="64" y="64" width="672" height="672" rx="24" fill="#ffffff" stroke="#e5e7eb" stroke-width="4"/>""");
            sb.AppendLine();
            sb.AppendLine("""  <text x="120" y="170" font-family="Arial, Helvetica, sans-serif" font-size="22" fill="#6b7280">Well Fresh Pharma</text>""");
            sb.AppendLine();

            var y = 250;
            for (var i = 0; i < nameLines.Count; i++)
            {
                var line = nameLines[i];
                if (string.IsNullOrWhiteSpace(line)) continue;
                sb.AppendLine($"""  <text x="120" y="{y}" font-family="Arial, Helvetica, sans-serif" font-size="42" font-weight="700" fill="#111827">{line}</text>""");
                y += 54;
            }

            sb.AppendLine();

            y = 430;
            for (var i = 0; i < genericLines.Count; i++)
            {
                var line = genericLines[i];
                if (string.IsNullOrWhiteSpace(line)) continue;
                sb.AppendLine($"""  <text x="120" y="{y}" font-family="Arial, Helvetica, sans-serif" font-size="26" fill="#374151">{line}</text>""");
                y += 38;
            }

            sb.AppendLine();
            sb.AppendLine("""  <rect x="120" y="520" width="560" height="64" rx="14" fill="#f3f4f6" stroke="#e5e7eb"/>""");
            sb.AppendLine("""  <text x="140" y="562" font-family="Arial, Helvetica, sans-serif" font-size="22" fill="#111827">Category:</text>""");
            sb.AppendLine($"""  <text x="250" y="562" font-family="Arial, Helvetica, sans-serif" font-size="22" fill="#374151">{category}</text>""");
            sb.AppendLine();
            sb.AppendLine("""  <text x="120" y="660" font-family="Arial, Helvetica, sans-serif" font-size="20" fill="#9ca3af">Upload a real photo in Admin → Manage Medicines → Edit</text>""");
            sb.AppendLine("""</svg>""");

            Response.Headers.CacheControl = "no-store";
            return Content(sb.ToString(), "image/svg+xml; charset=utf-8");
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Manage()
        {
            return View(await _context.Products.OrderByDescending(p => p.LastUpdated).ToListAsync());
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SeedDefault()
        {
            var result = await DbSeeder.SeedDefaultProductsAsync(_context);

            if (result.Added > 0 && result.UpdatedImages > 0)
            {
                TempData["Success"] = $"Seeded {result.Added} medicines and added images for {result.UpdatedImages} existing item(s).";
            }
            else if (result.Added > 0)
            {
                TempData["Success"] = $"Seeded {result.Added} medicines into the database.";
            }
            else if (result.UpdatedImages > 0)
            {
                TempData["Success"] = $"Added images for {result.UpdatedImages} existing item(s).";
            }
            else
            {
                TempData["Success"] = "Default medicines are already present (nothing to add).";
            }
            return RedirectToAction(nameof(Manage));
        }

        [Authorize(Roles = "Admin")]
        public IActionResult Create()
        {
            return View(new Product { Name = string.Empty, GenericName = string.Empty, Description = string.Empty, Category = string.Empty, Manufacturer = string.Empty, CreatedDate = DateTime.Now, LastUpdated = DateTime.Now });
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Product model, IFormFile? imageFile)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            model.CreatedDate = DateTime.Now;
            model.LastUpdated = DateTime.Now;
            model.ImageUrl = await SaveImage(imageFile, model.ImageUrl);

            _context.Products.Add(model);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Manage));
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null) return NotFound();
            return View(product);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Product model, IFormFile? imageFile)
        {
            if (id != model.Id) return NotFound();
            if (!ModelState.IsValid) return View(model);

            var existing = await _context.Products.FindAsync(id);
            if (existing == null) return NotFound();

            existing.Name = model.Name;
            existing.GenericName = model.GenericName;
            existing.Description = model.Description;
            existing.Category = model.Category;
            existing.UnitPrice = model.UnitPrice;
            existing.PacketPrice = model.PacketPrice;
            existing.UnitsPerPacket = model.UnitsPerPacket;
            existing.Manufacturer = model.Manufacturer;
            existing.StockQuantity = model.StockQuantity;
            existing.LastUpdated = DateTime.Now;

            if (imageFile != null)
            {
                existing.ImageUrl = await SaveImage(imageFile, existing.ImageUrl);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Manage));
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null) return NotFound();

            _context.Products.Remove(product);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Manage));
        }

        private async Task<string?> SaveImage(IFormFile? imageFile, string? existingPath)
        {
            if (imageFile == null || imageFile.Length == 0)
            {
                return existingPath;
            }

            var allowed = new[] { ".jpg", ".jpeg", ".png", ".webp" };
            var extension = Path.GetExtension(imageFile.FileName).ToLowerInvariant();
            if (!allowed.Contains(extension) || imageFile.Length > 5 * 1024 * 1024)
            {
                return existingPath;
            }

            var folder = Path.Combine(_environment.WebRootPath, "images", "medicines");
            Directory.CreateDirectory(folder);
            var fileName = $"{Guid.NewGuid()}{extension}";
            var filePath = Path.Combine(folder, fileName);

            await using var stream = new FileStream(filePath, FileMode.Create);
            await imageFile.CopyToAsync(stream);

            return $"/images/medicines/{fileName}";
        }

        private static IReadOnlyList<string> WrapWords(string value, int maxCharsPerLine, int maxLines)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return Array.Empty<string>();
            }

            var words = value.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var lines = new List<string>(capacity: maxLines);
            var current = string.Empty;

            foreach (var w in words)
            {
                var candidate = string.IsNullOrEmpty(current) ? w : current + " " + w;
                if (candidate.Length <= maxCharsPerLine)
                {
                    current = candidate;
                    continue;
                }

                if (!string.IsNullOrEmpty(current))
                {
                    lines.Add(current);
                    if (lines.Count >= maxLines)
                    {
                        return lines;
                    }
                }

                current = w.Length <= maxCharsPerLine ? w : w[..Math.Min(w.Length, maxCharsPerLine)];
            }

            if (!string.IsNullOrEmpty(current) && lines.Count < maxLines)
            {
                lines.Add(current);
            }

            return lines;
        }

        private static string XmlEscape(string? value)
        {
            return SecurityElement.Escape(value ?? string.Empty) ?? string.Empty;
        }
    }
}
