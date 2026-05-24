using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using well_fresh_pharma.Data;

namespace well_fresh_pharma.Controllers.Api;

[ApiController]
[Route("api/notifications")]
public class NotificationsApiController : ControllerBase
{
    private readonly AppDbContext _context;

    public NotificationsApiController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<List<NotificationDto>>> Get()
    {
        const int lowStockThreshold = 10;

        var lowStock = await _context.Products
            .AsNoTracking()
            .Where(p => p.StockQuantity <= lowStockThreshold)
            .OrderBy(p => p.StockQuantity)
            .Select(p => new NotificationDto(
                $"Low stock: {p.Name}",
                $"Only {p.StockQuantity} left (threshold {lowStockThreshold}).",
                "warning",
                "Today"
            ))
            .Take(5)
            .ToListAsync();

        var lastSale = await _context.Sales
            .AsNoTracking()
            .OrderByDescending(s => s.SaleDate)
            .Select(s => new { s.InvoiceNumber, s.SaleDate })
            .FirstOrDefaultAsync();

        var items = new List<NotificationDto>();
        items.AddRange(lowStock);

        if (lastSale != null)
        {
            items.Add(new NotificationDto(
                "Latest sale created",
                $"Invoice {lastSale.InvoiceNumber} generated.",
                "info",
                "Recent"
            ));
        }

        if (items.Count == 0)
        {
            items.Add(new NotificationDto(
                "All clear",
                "No alerts right now.",
                "success",
                "Now"
            ));
        }

        return Ok(items);
    }
}

public record NotificationDto(string Title, string Detail, string Tone, string Time);
