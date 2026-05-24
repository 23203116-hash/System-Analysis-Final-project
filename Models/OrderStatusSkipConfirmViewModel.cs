namespace well_fresh_pharma.Models
{
    public class OrderStatusSkipConfirmViewModel
    {
        public int Id { get; set; }
        public string OrderNumber { get; set; } = string.Empty;
        public string CurrentStatus { get; set; } = string.Empty;
        public string RequestedStatus { get; set; } = string.Empty;
        public string? StatusNote { get; set; }
        public List<string> SkippedSteps { get; set; } = new();
    }
}
