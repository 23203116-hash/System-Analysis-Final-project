using Microsoft.AspNetCore.Mvc;

namespace well_fresh_pharma.Controllers.Api;

[ApiController]
[Route("api/suppliers")]
public class SuppliersApiController : ControllerBase
{
    [HttpGet]
    public ActionResult<List<SupplierDto>> Get()
    {
        // Note: Supplier is not yet persisted in the current database schema.
        // This endpoint provides a consistent API surface for the React UI.
        var suppliers = new List<SupplierDto>
        {
            new(1, "Fresh Farms", "fresh@farms.com", "1–2 days", "Active"),
            new(2, "Dairy Direct", "orders@dairydirect.com", "Same day", "Active"),
            new(3, "Grain House", "sales@grainhouse.com", "2–4 days", "On hold"),
        };

        return Ok(suppliers);
    }
}

public record SupplierDto(int Id, string Name, string Contact, string LeadTime, string Status);
