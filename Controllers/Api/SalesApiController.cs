using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using well_fresh_pharma.Data;

namespace well_fresh_pharma.Controllers.Api;

[ApiController]
[Route("api/sales")]
public class SalesApiController : ControllerBase
{
    private readonly AppDbContext _context;

    public SalesApiController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet("recent")]
    public async Task<ActionResult<List<SaleListItemDto>>> Recent([FromQuery] int take = 10)
    {
        if (take is < 1 or > 200) take = 10;

        var results = await _context.Sales
            .AsNoTracking()
            .OrderByDescending(s => s.SaleDate)
            .Take(take)
            .Select(s => new SaleListItemDto(
                s.Id,
                s.InvoiceNumber,
                s.CustomerName,
                s.PaymentMethod,
                s.GrandTotal,
                s.SaleDate
            ))
            .ToListAsync();

        return Ok(results);
    }

    [HttpGet("revenue-weeks")]
    public async Task<ActionResult<RevenueSeriesDto>> RevenueWeeks([FromQuery] int weeks = 4)
    {
        if (weeks is < 1 or > 12) weeks = 4;

        var today = DateTime.Today;
        var weekStart = StartOfWeekMonday(today);
        var start = weekStart.AddDays(-7 * (weeks - 1));

        var sales = await _context.Sales
            .AsNoTracking()
            .Where(s => s.SaleDate >= start)
            .Select(s => new { s.SaleDate, s.GrandTotal })
            .ToListAsync();

        var buckets = Enumerable.Range(0, weeks)
            .Select(i => start.AddDays(7 * i).Date)
            .ToList();

        var totals = buckets
            .Select(b => sales
                .Where(s => s.SaleDate.Date >= b && s.SaleDate.Date < b.AddDays(7))
                .Sum(x => x.GrandTotal))
            .ToList();

        var labels = buckets.Select(d => d.ToString("MMM d")).ToList();

        return Ok(new RevenueSeriesDto(labels, totals));
    }

    private static DateTime StartOfWeekMonday(DateTime date)
    {
        var diff = ((int)date.DayOfWeek + 6) % 7; // Monday=0
        return date.AddDays(-diff).Date;
    }
}

public record SaleListItemDto(
    int Id,
    string InvoiceNumber,
    string CustomerName,
    string PaymentMethod,
    decimal GrandTotal,
    DateTime SaleDate
);

public record RevenueSeriesDto(List<string> Labels, List<decimal> Values);
