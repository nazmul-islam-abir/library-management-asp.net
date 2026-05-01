using System.ComponentModel.DataAnnotations;

namespace LibraryManagementSystem.Models
{
    public class Book
    {
        [Key]
        public int Id { get; set; }
        
        [Required]
        [Display(Name = "Book Title")]
        public string Title { get; set; } = string.Empty;
        
        [Required]
        public string Author { get; set; } = string.Empty;
        
        [Display(Name = "ISBN")]
        public string? ISBN { get; set; }
        
        public string? Category { get; set; }
        
        public string? Publisher { get; set; }
        
        public int? Year { get; set; }
        
        public string? Edition { get; set; }
        
        [Display(Name = "Total Copies")]
        public int TotalCopies { get; set; } = 1;
        
        [Display(Name = "Available Copies")]
        public int AvailableCopies { get; set; } = 1;
        
        public string? Location { get; set; }
        
        public string? Description { get; set; }
        
        [Display(Name = "Cover Image URL")]
        [DataType(DataType.ImageUrl)]
        public string? CoverImageUrl { get; set; }
        
        [Display(Name = "Book Price")]
        [DataType(DataType.Currency)]
        public decimal? Price { get; set; }
        
        [Display(Name = "Lost Book Fine")]
        [DataType(DataType.Currency)]
        public decimal? LostBookFine { get; set; }
        
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        
        // Navigation properties
        public ICollection<BookRequest> BookRequests { get; set; } = new List<BookRequest>();
    }
}