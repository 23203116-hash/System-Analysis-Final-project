namespace well_fresh_pharma.Models
{
    public class Order
    {
        public int Id { get; set; }
        public string OrderNumber { get; set; } = $"ORD-{DateTime.UtcNow:yyyyMMddHHmmss}";
        public int UserId { get; set; }
        public User? User { get; set; }
        public required string CustomerName { get; set; }
        public required string CustomerEmail { get; set; }
        public required string CustomerPhone { get; set; }
        public DateTime OrderDate { get; set; } = DateTime.Now;
        public List<OrderDetail> OrderDetails { get; set; } = new List<OrderDetail>();
        public decimal TotalAmount { get; set; }
        public string Status { get; set; } = "Pending";
        public DateTime? StatusUpdatedAt { get; set; }
        public string? StatusNote { get; set; }
    }

    public class OrderDetail
    {
        public int Id { get; set; }
        public int OrderId { get; set; }
        public int ProductId { get; set; }
        public required string ProductName { get; set; }
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal TotalPrice => Quantity * UnitPrice;
        public Order? Order { get; set; }
    }
}
