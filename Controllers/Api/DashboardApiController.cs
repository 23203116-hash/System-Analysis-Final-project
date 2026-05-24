using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using well_fresh_pharma.Data;

namespace well_fresh_pharma.Controllers.Api;

[ApiController]
[Route("api/dashboard")]
public class DashboardApiController : ControllerBase
{
    private readonly AppDbContext _context;

    public DashboardApiController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet("summary")]
    public async Task<ActionResult<DashboardSummaryDto>> Summary()
    {
        const int lowStockThreshold = 10;

        var totalProducts = await _context.Products.CountAsync();
        var lowStockCount = await _context.Products.CountAsync(p => p.StockQuantity <= lowStockThreshold);

        var stockValue = await _context.Products
            .Select(p => (decimal?)(p.UnitPrice * p.StockQuantity))
            .SumAsync() ?? 0m;

        var fromDate = DateTime.Today.AddDays(-6);
        var sales = await _context.Sales
            .AsNoTracking()
            .Where(s => s.SaleDate >= fromDate)
            .Select(s => new { s.SaleDate, s.GrandTotal, s.InvoiceNumber })
            .ToListAsync();

        var totalsByDay = sales
            .GroupBy(s => s.SaleDate.Date)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.GrandTotal));

        var labels = Enumerable.Range(0, 7)
            .Select(i => fromDate.AddDays(i).ToString("ddd"))
            .ToList();

        var series = Enumerable.Range(0, 7)
            .Select(i => totalsByDay.GetValueOrDefault(fromDate.AddDays(i).Date, 0m))
            .ToList();

        var recentSales = await _context.Sales
            .AsNoTracking()
            .OrderByDescending(s => s.SaleDate)
            .Select(s => new RecentSaleDto(s.InvoiceNumber, s.CustomerName, s.PaymentMethod, s.GrandTotal, s.SaleDate))
            .Take(5)
            .ToListAsync();

        var lowStockItems = await _context.Products
            .AsNoTracking()
            .Where(p => p.StockQuantity <= lowStockThreshold)
            .OrderBy(p => p.StockQuantity)
            .Select(p => new LowStockItemDto(p.Id, p.Name, p.StockQuantity, lowStockThreshold))
            .Take(5)
            .ToListAsync();

        return Ok(new DashboardSummaryDto(
            TotalProducts: totalProducts,
            StockValue: stockValue,
            LowStockCount: lowStockCount,
            SalesLabels: labels,
            SalesSeries: series,
            RecentSales: recentSales,
            LowStockItems: lowStockItems
        ));
    }
}

public record DashboardSummaryDto(
    int TotalProducts,
    decimal StockValue,
    int LowStockCount,
    List<string> SalesLabels,
    List<decimal> SalesSeries,
    List<RecentSaleDto> RecentSales,
    List<LowStockItemDto> LowStockItems
);

public record RecentSaleDto(string InvoiceNumber, string CustomerName, string PaymentMethod, decimal GrandTotal, DateTime SaleDate);

public record LowStockItemDto(int ProductId, string ProductName, int StockQuantity, int Threshold);
