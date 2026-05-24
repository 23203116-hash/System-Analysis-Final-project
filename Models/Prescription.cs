namespace well_fresh_pharma.Models
{
    public class Prescription
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public User? User { get; set; }
        public string FilePath { get; set; } = string.Empty;
        public string Status { get; set; } = "Pending";
        public string? AdminNote { get; set; }
        public DateTime UploadDate { get; set; } = DateTime.Now;
        public DateTime? ReviewedDate { get; set; }
    }
}