using System.ComponentModel.DataAnnotations;

namespace LibraryManagementSystem.Models
{
    public class Fine
    {
        [Key]
        public int Id { get; set; }
        
        public int UserId { get; set; }
        
        public int BookRequestId { get; set; }
        
        [Display(Name = "Fine Type")]
        public string FineType { get; set; } = "Late"; // Late, Lost, Damage
        
        [Display(Name = "Fine Amount")]
        [DataType(DataType.Currency)]
        public decimal Amount { get; set; }
        
        [Display(Name = "Days Late")]
        public int? DaysLate { get; set; }
        
        [Display(Name = "Late Fee Per Day")]
        [DataType(DataType.Currency)]
        public decimal? LateFeePerDay { get; set; }
        
        public string Status { get; set; } = "Unpaid"; // Unpaid, Paid, Waived
        
        [Display(Name = "Paid Date")]
        public DateTime? PaidDate { get; set; }
        
        public string? Remarks { get; set; }
        
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        
        // Navigation properties
        public User? User { get; set; }
        public BookRequest? BookRequest { get; set; }
    }
}