using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using well_fresh_pharma.Data;
using well_fresh_pharma.Models;

namespace well_fresh_pharma.Controllers
{
    public class CartController : Controller
    {
        private const string CartSessionKey = "CART_ITEMS";
        private readonly AppDbContext _context;

        public CartController(AppDbContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            var items = GetCart();
            return View(items);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(int productId, int quantity = 1)
        {
            var product = await _context.Products.FindAsync(productId);
            if (product == null || !product.IsAvailable)
            {
                return RedirectToAction("Index", "Home");
            }

            var cart = GetCart();
            var item = cart.FirstOrDefault(c => c.ProductId == productId);
            if (item == null)
            {
                cart.Add(new CartItem
                {
                    ProductId = product.Id,
                    ProductName = product.Name,
                    Quantity = Math.Max(1, quantity),
                    UnitPrice = product.UnitPrice
                });
            }
            else
            {
                item.Quantity += Math.Max(1, quantity);
            }

            SaveCart(cart);
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Remove(int productId)
        {
            var cart = GetCart();
            cart.RemoveAll(c => c.ProductId == productId);
            SaveCart(cart);
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateQuantity(int productId, int quantity)
        {
            var cart = GetCart();
            var item = cart.FirstOrDefault(c => c.ProductId == productId);
            if (item == null) return RedirectToAction(nameof(Index));

            if (quantity < 1)
            {
                cart.RemoveAll(c => c.ProductId == productId);
            }
            else
            {
                var product = await _context.Products.FindAsync(productId);
                if (product != null && quantity > product.StockQuantity)
                {
                    TempData["Error"] = $"Only {product.StockQuantity} unit(s) available for '{item.ProductName}'.";
                    quantity = product.StockQuantity;
                }
                item.Quantity = quantity;
            }

            SaveCart(cart);
            return RedirectToAction(nameof(Index));
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Checkout()
        {
            var cart = GetCart();
            if (!cart.Any())
            {
                return RedirectToAction(nameof(Index));
            }

            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var user = await _context.Users.FindAsync(userId);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            await using var tx = await _context.Database.BeginTransactionAsync();

            var order = new Order
            {
                OrderNumber = $"ORD-{DateTime.Now:yyyyMMddHHmmss}",
                UserId = user.Id,
                CustomerName = user.FullName,
                CustomerEmail = user.Email,
                CustomerPhone = user.PhoneNumber ?? "N/A",
                Status = "Pending",
                StatusUpdatedAt = DateTime.Now,
                OrderDate = DateTime.Now,
                OrderDetails = new List<OrderDetail>()
            };

            decimal total = 0m;
            foreach (var cartItem in cart)
            {
                var product = await _context.Products.FirstOrDefaultAsync(p => p.Id == cartItem.ProductId);
                if (product == null || product.StockQuantity < cartItem.Quantity)
                {
                    await tx.RollbackAsync();
                    TempData["Error"] = $"'{cartItem.ProductName}' is out of stock or has insufficient quantity. Available: {product?.StockQuantity ?? 0}.";
                    return RedirectToAction(nameof(Index));
                }

                // NOTE: Stock is NOT deducted here. It is deducted when admin confirms the order.
                order.OrderDetails.Add(new OrderDetail
                {
                    ProductId = product.Id,
                    ProductName = product.Name,
                    Quantity = cartItem.Quantity,
                    UnitPrice = product.UnitPrice
                });

                total += cartItem.TotalPrice;
            }

            order.TotalAmount = total;
            _context.Orders.Add(order);
            await _context.SaveChangesAsync();
            await tx.CommitAsync();

            SaveCart(new List<CartItem>());
            return RedirectToAction("Details", "Orders", new { id = order.Id });
        }

        private List<CartItem> GetCart()
        {
            var cartJson = HttpContext.Session.GetString(CartSessionKey);
            if (string.IsNullOrWhiteSpace(cartJson))
            {
                return new List<CartItem>();
            }

            return JsonSerializer.Deserialize<List<CartItem>>(cartJson) ?? new List<CartItem>();
        }

        private void SaveCart(List<CartItem> items)
        {
            HttpContext.Session.SetString(CartSessionKey, JsonSerializer.Serialize(items));
        }
    }
}
