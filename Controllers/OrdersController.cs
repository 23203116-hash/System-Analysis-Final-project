using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using well_fresh_pharma.Data;
using well_fresh_pharma.Models;

namespace well_fresh_pharma.Controllers
{
    [Authorize]
    public class OrdersController : Controller
    {
        private readonly AppDbContext _context;

        private static readonly string[] StatusFlow = ["Pending", "Processing", "Confirmed", "Shipped", "Delivered"];

        public OrdersController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> MyOrders()
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var orders = await _context.Orders
                .Include(o => o.OrderDetails)
                .Where(o => o.UserId == userId)
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();

            return View(orders);
        }

        public async Task<IActionResult> Details(int id)
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var isAdmin = User.IsInRole("Admin");

            var order = await _context.Orders
                .Include(o => o.OrderDetails)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null) return NotFound();
            if (!isAdmin && order.UserId != userId) return Forbid();

            // Pass linked invoice sale id if exists
            var linkedSale = await _context.Sales
                .FirstOrDefaultAsync(s => s.InvoiceNumber == "ORD-INV-" + order.OrderNumber);
            ViewBag.LinkedSaleId = linkedSale?.Id;

            return View(order);
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Manage()
        {
            var orders = await _context.Orders
                .Include(o => o.OrderDetails)
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();

            // Build lookup: InvoiceNumber -> SaleId for all online order invoices
            var invoiceSales = await _context.Sales
                .Where(s => s.InvoiceNumber.StartsWith("ORD-INV-"))
                .Select(s => new { s.InvoiceNumber, s.Id })
                .ToListAsync();

            ViewBag.InvoicedOrderNumbers = invoiceSales.Select(s => s.InvoiceNumber).ToHashSet();
            ViewBag.InvoiceSaleIds = invoiceSales.ToDictionary(s => s.InvoiceNumber, s => s.Id);
            return View(orders);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int id, string status, string? statusNote, bool force = false)
        {
            var order = await _context.Orders.FindAsync(id);
            if (order == null) return NotFound();

            var requestedStatus = (status ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(requestedStatus))
            {
                TempData["Error"] = "Status is required.";
                return RedirectToAction(nameof(Manage));
            }

            // Special-case: cancellation (still block cancelling delivered orders).
            if (requestedStatus.Equals("Cancelled", StringComparison.OrdinalIgnoreCase))
            {
                if (order.Status == "Delivered")
                {
                    TempData["Error"] = $"Order {order.OrderNumber} is Delivered and cannot be cancelled.";
                    return RedirectToAction(nameof(Manage));
                }

                order.Status = "Cancelled";
                if (!string.IsNullOrWhiteSpace(statusNote))
                {
                    order.StatusNote = statusNote.Trim();
                }
                order.StatusUpdatedAt = DateTime.Now;
                await _context.SaveChangesAsync();
                TempData["Success"] = $"Order {order.OrderNumber} status updated to Cancelled.";
                return RedirectToAction(nameof(Manage));
            }

            var currentIndex = Array.IndexOf(StatusFlow, order.Status);
            var requestedIndex = Array.IndexOf(StatusFlow, requestedStatus);

            if (currentIndex < 0)
            {
                TempData["Error"] = $"Order {order.OrderNumber} has an unknown current status '{order.Status}'.";
                return RedirectToAction(nameof(Manage));
            }
            if (requestedIndex < 0)
            {
                TempData["Error"] = $"'{requestedStatus}' is not a valid status.";
                return RedirectToAction(nameof(Manage));
            }

            // Prevent moving backwards in the flow.
            if (requestedIndex < currentIndex)
            {
                TempData["Error"] = $"Cannot move order {order.OrderNumber} backwards ({order.Status} → {requestedStatus}).";
                return RedirectToAction(nameof(Manage));
            }

            // Require explicit confirmation for skipping one or more steps.
            var stepDelta = requestedIndex - currentIndex;
            if (stepDelta > 1 && !force)
            {
                var vm = new OrderStatusSkipConfirmViewModel
                {
                    Id = order.Id,
                    OrderNumber = order.OrderNumber,
                    CurrentStatus = order.Status,
                    RequestedStatus = requestedStatus,
                    StatusNote = string.IsNullOrWhiteSpace(statusNote) ? null : statusNote.Trim(),
                    SkippedSteps = StatusFlow.Skip(currentIndex + 1).Take(stepDelta - 1).ToList()
                };

                return View("ConfirmStatusSkip", vm);
            }

            // Apply update
            order.Status = requestedStatus;
            if (!string.IsNullOrWhiteSpace(statusNote))
            {
                order.StatusNote = statusNote.Trim();
            }
            order.StatusUpdatedAt = DateTime.Now;
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Order {order.OrderNumber} status updated to {order.Status}.";

            return RedirectToAction(nameof(Manage));
        }

        /// <summary>
        /// Confirms an order: deducts stock, creates a Sale/Invoice record, sets status to Confirmed.
        /// </summary>
        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmOrder(int id)
        {
            var order = await _context.Orders
                .Include(o => o.OrderDetails)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null) return NotFound();

            if (order.Status != "Pending")
            {
                TempData["Error"] = $"Order {order.OrderNumber} is already {order.Status} and cannot be confirmed again.";
                return RedirectToAction(nameof(Manage));
            }

            // Check if invoice already exists
            var existingInvoice = await _context.Sales
                .AnyAsync(s => s.InvoiceNumber == "ORD-INV-" + order.OrderNumber);
            if (existingInvoice)
            {
                TempData["Error"] = "Invoice already generated for this order.";
                return RedirectToAction(nameof(Manage));
            }

            var adminId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

            await using var tx = await _context.Database.BeginTransactionAsync();

            // Deduct stock for each item
            foreach (var detail in order.OrderDetails)
            {
                var product = await _context.Products.FirstOrDefaultAsync(p => p.Id == detail.ProductId);
                if (product == null || product.StockQuantity < detail.Quantity)
                {
                    await tx.RollbackAsync();
                    TempData["Error"] = $"Insufficient stock for '{detail.ProductName}'. Available: {product?.StockQuantity ?? 0}, Required: {detail.Quantity}.";
                    return RedirectToAction(nameof(Manage));
                }
                product.StockQuantity -= detail.Quantity;
                product.LastUpdated = DateTime.Now;
            }

            // Create a Sale record as the invoice
            var sale = new Sale
            {
                InvoiceNumber = "ORD-INV-" + order.OrderNumber,
                CustomerName = order.CustomerName,
                CustomerPhone = order.CustomerPhone,
                PaymentMethod = "Online Order",
                Subtotal = order.TotalAmount,
                DiscountAmount = 0,
                TaxAmount = 0,
                GrandTotal = order.TotalAmount,
                AdminUserId = adminId,
                SaleDate = DateTime.Now,
                Items = order.OrderDetails.Select(d => new SaleItem
                {
                    ProductId = d.ProductId,
                    ProductName = d.ProductName,
                    Quantity = d.Quantity,
                    UnitPrice = d.UnitPrice
                }).ToList()
            };

            _context.Sales.Add(sale);

            // Start the operational flow after invoicing/stock deduction
            order.Status = "Processing";
            order.StatusUpdatedAt = DateTime.Now;
            order.StatusNote = "Order is being processed by admin. Stock deducted.";

            await _context.SaveChangesAsync();
            await tx.CommitAsync();

            TempData["Success"] = $"Order {order.OrderNumber} confirmed. Stock updated.";
            return RedirectToAction("OrderInvoice", new { id = sale.Id });
        }

        /// <summary>
        /// Printable invoice for an online order (linked Sale record).
        /// </summary>
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> OrderInvoice(int id)
        {
            var sale = await _context.Sales
                .Include(s => s.Items)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (sale == null) return NotFound();
            return View(sale);
        }

        /// <summary>
        /// Look up invoice by order number (used from Manage view).
        /// </summary>
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> InvoiceByOrder(string id)
        {
            var sale = await _context.Sales
                .Include(s => s.Items)
                .FirstOrDefaultAsync(s => s.InvoiceNumber == "ORD-INV-" + id);

            if (sale == null) return NotFound();
            return View("OrderInvoice", sale);
        }

        /// <summary>
        /// Allows a customer to cancel their own Pending order.
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelOrder(int id, string? reason)
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var order = await _context.Orders.FirstOrDefaultAsync(o => o.Id == id && o.UserId == userId);

            if (order == null) return NotFound();

            if (order.Status != "Pending")
            {
                TempData["Error"] = $"Only Pending orders can be cancelled. This order is '{order.Status}'.";
                return RedirectToAction(nameof(Details), new { id });
            }

            order.Status = "Cancelled";
            order.StatusNote = string.IsNullOrWhiteSpace(reason) ? "Cancelled by customer." : $"Cancelled by customer: {reason}";
            order.StatusUpdatedAt = DateTime.Now;
            await _context.SaveChangesAsync();

            TempData["Success"] = "Your order has been cancelled.";
            return RedirectToAction(nameof(MyOrders));
        }
    }
}
