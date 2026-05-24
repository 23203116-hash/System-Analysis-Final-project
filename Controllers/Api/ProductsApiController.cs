using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using well_fresh_pharma.Data;

namespace well_fresh_pharma.Controllers.Api;

[ApiController]
[Route("api/products")]
public class ProductsApiController : ControllerBase
{
    private readonly AppDbContext _context;

    public ProductsApiController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<List<ProductListItemDto>>> Get([FromQuery] string? search, [FromQuery] int take = 200)
    {
        if (take is < 1 or > 1000) take = 200;

        var query = _context.Products.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            query = query.Where(p => p.Name.Contains(s) || p.GenericName.Contains(s) || p.Category.Contains(s));
        }

        var results = await query
            .OrderBy(p => p.Name)
            .Take(take)
            .Select(p => new ProductListItemDto(
                p.Id,
                p.Name,
                p.Category,
                p.UnitPrice,
                p.StockQuantity,
                p.LastUpdated
            ))
            .ToListAsync();

        return Ok(results);
    }
}

public record ProductListItemDto(
    int Id,
    string Name,
    string Category,
    decimal UnitPrice,
    int StockQuantity,
    DateTime LastUpdated
);
