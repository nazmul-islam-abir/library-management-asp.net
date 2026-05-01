using Microsoft.EntityFrameworkCore;
using LibraryManagementSystem.Models;

namespace LibraryManagementSystem.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }
        
        public DbSet<User> Users { get; set; }
        public DbSet<Book> Books { get; set; }
        public DbSet<BookRequest> BookRequests { get; set; }
        public DbSet<Fine> Fines { get; set; }
        
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            
            // Unique constraints
            modelBuilder.Entity<User>()
                .HasIndex(u => u.Email)
                .IsUnique();
            
            modelBuilder.Entity<Book>()
                .HasIndex(b => b.ISBN)
                .IsUnique();
            
            // Relationships
            modelBuilder.Entity<BookRequest>()
                .HasOne(br => br.User)
                .WithMany(u => u.BookRequests)
                .HasForeignKey(br => br.UserId)
                .OnDelete(DeleteBehavior.Restrict);
            
            modelBuilder.Entity<BookRequest>()
                .HasOne(br => br.Book)
                .WithMany(b => b.BookRequests)
                .HasForeignKey(br => br.BookId)
                .OnDelete(DeleteBehavior.Restrict);
            
            modelBuilder.Entity<Fine>()
                .HasOne(f => f.User)
                .WithMany(u => u.Fines)
                .HasForeignKey(f => f.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}