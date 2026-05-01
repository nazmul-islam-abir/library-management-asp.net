using System.ComponentModel.DataAnnotations;

namespace LibraryManagementSystem.Models
{
    public class BookRequest
    {
        [Key]
        public int Id { get; set; }
        
        public int UserId { get; set; }
        
        public int BookId { get; set; }
        
        [Required]
        [Display(Name = "Request Type")]
        public string RequestType { get; set; } = string.Empty; // Issue, Return
        
        public string Status { get; set; } = "Pending"; // Pending, Approved, Rejected, Returned
        
        public DateTime RequestDate { get; set; } = DateTime.UtcNow;
        
        public DateTime? IssueDate { get; set; }
        
        [Display(Name = "Due Date")]
        public DateTime? DueDate { get; set; }
        
        public DateTime? ReturnDate { get; set; }
        
        [Display(Name = "Admin Remarks")]
        public string? AdminRemarks { get; set; }
        
        // Fine related fields
        [Display(Name = "Late Fine")]
        [DataType(DataType.Currency)]
        public decimal? LateFine { get; set; }
        
        public int? DaysLate { get; set; }
        
        [Display(Name = "Is Lost")]
        public bool IsLost { get; set; } = false;
        
        [Display(Name = "Lost Fine")]
        [DataType(DataType.Currency)]
        public decimal? LostFineAmount { get; set; }
        
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        
        // Navigation properties
        public User? User { get; set; }
        public Book? Book { get; set; }
        public Fine? Fine { get; set; }
    }
}