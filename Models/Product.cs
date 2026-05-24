namespace well_fresh_pharma.Models
{
    public class Product
    {
        public int Id { get; set; }
        public required string Name { get; set; }
        public string GenericName { get; set; } = string.Empty;
        public required string Description { get; set; }
        public required string Category { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal PacketPrice { get; set; }
        public int UnitsPerPacket { get; set; }
        public required string Manufacturer { get; set; }
        public string? ImageUrl { get; set; }
        public int StockQuantity { get; set; }
        public bool IsAvailable => StockQuantity > 0;
        public DateTime CreatedDate { get; set; }
        public DateTime LastUpdated { get; set; }
    }
}
