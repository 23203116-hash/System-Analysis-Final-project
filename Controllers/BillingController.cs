using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using well_fresh_pharma.Data;
using well_fresh_pharma.Models;

namespace well_fresh_pharma.Controllers
{
    [Authorize(Roles = "Admin")]
    public class BillingController : Controller
    {
        private readonly AppDbContext _context;

        public BillingController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Pos()
        {
            var products = await _context.Products
                .Where(p => p.StockQuantity > 0)
                .OrderBy(p => p.Name)
                .ToListAsync();
            return View(products);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateSale(
            string customerName,
            string customerPhone,
            string paymentMethod,
            decimal discountAmount,
            decimal taxAmount,
            List<int>? productIds,
            List<int>? quantities)
        {
            if (productIds == null || quantities == null || productIds.Count != quantities.Count || !productIds.Any())
            {
                TempData["Error"] = "Please add at least one medicine to the bill.";
                return RedirectToAction(nameof(Pos));
            }

            if (discountAmount < 0 || taxAmount < 0)
            {
                TempData["Error"] = "Discount and tax cannot be negative.";
                return RedirectToAction(nameof(Pos));
            }

            var adminIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(adminIdClaim, out var adminId))
            {
                TempData["Error"] = "Unable to identify logged-in admin.";
                return RedirectToAction(nameof(Pos));
            }

            await using var tx = await _context.Database.BeginTransactionAsync();

            var sale = new Sale
            {
                InvoiceNumber = $"INV-{DateTime.Now:yyyyMMddHHmmss}",
                CustomerName = string.IsNullOrWhiteSpace(customerName) ? "Walk-in Customer" : customerName,
                CustomerPhone = customerPhone ?? string.Empty,
                PaymentMethod = string.IsNullOrWhiteSpace(paymentMethod) ? "Cash" : paymentMethod,
                DiscountAmount = discountAmount,
                TaxAmount = taxAmount,
                AdminUserId = adminId,
                SaleDate = DateTime.Now,
                Items = new List<SaleItem>()
            };

            decimal subtotal = 0m;
            for (int i = 0; i < productIds.Count; i++)
            {
                var product = await _context.Products.FirstOrDefaultAsync(p => p.Id == productIds[i]);
                var quantity = quantities[i];
                if (product == null || quantity <= 0 || product.StockQuantity < quantity)
                {
                    await tx.RollbackAsync();
                    TempData["Error"] = "Invalid billing line item or insufficient stock.";
                    return RedirectToAction(nameof(Pos));
                }

                product.StockQuantity -= quantity;
                product.LastUpdated = DateTime.Now;

                sale.Items.Add(new SaleItem
                {
                    ProductId = product.Id,
                    ProductName = product.Name,
                    Quantity = quantity,
                    UnitPrice = product.UnitPrice
                });

                subtotal += product.UnitPrice * quantity;
            }

            sale.Subtotal = subtotal;
            sale.GrandTotal = subtotal - discountAmount + taxAmount;

            if (sale.GrandTotal < 0)
            {
                await tx.RollbackAsync();
                TempData["Error"] = "Grand total cannot be negative.";
                return RedirectToAction(nameof(Pos));
            }

            _context.Sales.Add(sale);
            await _context.SaveChangesAsync();
            await tx.CommitAsync();

            return RedirectToAction(nameof(Invoice), new { id = sale.Id });
        }

        public async Task<IActionResult> Invoice(int id)
        {
            var sale = await _context.Sales
                .Include(s => s.Items)
                .FirstOrDefaultAsync(s => s.Id == id);
            if (sale == null) return NotFound();
            return View(sale);
        }

        public async Task<IActionResult> History()
        {
            var sales = await _context.Sales
                .Include(s => s.Items)
                .OrderByDescending(s => s.SaleDate)
                .ToListAsync();
            return View(sales);
        }
    }
}
