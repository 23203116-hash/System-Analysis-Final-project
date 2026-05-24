using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using well_fresh_pharma.Data;
using well_fresh_pharma.Models;

namespace well_fresh_pharma.Controllers;

public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;
    private readonly AppDbContext _context;

    public HomeController(ILogger<HomeController> logger, AppDbContext context)
    {
        _logger = logger;
        _context = context;
    }

    public async Task<IActionResult> Index(string? search)
    {
        var query = _context.Products.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            query = query.Where(p =>
                p.Name.ToLower().Contains(s) ||
                p.GenericName.ToLower().Contains(s) ||
                p.Category.ToLower().Contains(s) ||
                p.Manufacturer.ToLower().Contains(s));
        }

        var products = await query
            .OrderByDescending(p => p.CreatedDate)
            .ThenByDescending(p => p.LastUpdated)
            .Take(12)
            .ToListAsync();

        ViewBag.Search = search;
        return View(products);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
