using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using LibraryManagementSystem.Data;
using LibraryManagementSystem.Models;

namespace LibraryManagementSystem.Controllers
{
    public class LibraryController : Controller
    {
        private readonly ApplicationDbContext _context;
        
        public LibraryController(ApplicationDbContext context)
        {
            _context = context;
        }
        
        private bool IsLoggedIn()
        {
            return HttpContext.Session.GetInt32("UserId") != null;
        }
        
        private bool IsUser()
        {
            var role = HttpContext.Session.GetString("UserRole");
            return role == "User";
        }
        
        // GET: Library/Dashboard
        public async Task<IActionResult> Dashboard()
        {
            if (!IsLoggedIn() || !IsUser())
                return RedirectToAction("Login", "Account");
            
            var userId = HttpContext.Session.GetInt32("UserId").Value;
            
            var issuedBooks = await _context.BookRequests
                .Where(br => br.UserId == userId && br.Status == "Approved" && br.ReturnDate == null)
                .CountAsync();
            
            var dueSoonCount = await _context.BookRequests
                .Where(br => br.UserId == userId && 
                             br.Status == "Approved" && 
                             br.ReturnDate == null &&
                             br.DueDate < DateTime.UtcNow.AddDays(3))
                .CountAsync();
            
            var pendingRequests = await _context.BookRequests
                .Where(br => br.UserId == userId && br.Status == "Pending")
                .CountAsync();
            
            var totalFines = await _context.Fines
                .Where(f => f.UserId == userId && f.Status == "Unpaid")
                .SumAsync(f => f.Amount);
            
            var totalBooksRead = await _context.BookRequests
                .Where(br => br.UserId == userId && br.Status == "Returned")
                .CountAsync();
            
            var recentBooks = await _context.Books
                .OrderByDescending(b => b.CreatedAt)
                .Take(8)
                .ToListAsync();
            
            ViewBag.IssuedBooks = issuedBooks;
            ViewBag.DueSoonCount = dueSoonCount;
            ViewBag.PendingRequests = pendingRequests;
            ViewBag.TotalFines = totalFines;
            ViewBag.TotalBooksRead = totalBooksRead;
            
            return View(recentBooks);
        }
        
        // GET: Library/Books
        public async Task<IActionResult> Books(string search, string category)
        {
            if (!IsLoggedIn() || !IsUser())
                return RedirectToAction("Login", "Account");
            
            var query = _context.Books.AsQueryable();
            
            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(b => b.Title.Contains(search) || 
                                         b.Author.Contains(search) ||
                                         (b.ISBN != null && b.ISBN.Contains(search)));
            }
            
            if (!string.IsNullOrEmpty(category) && category != "All")
            {
                query = query.Where(b => b.Category == category);
            }
            
            var books = await query.OrderBy(b => b.Title).ToListAsync();
            var categories = await _context.Books
                .Where(b => b.Category != null)
                .Select(b => b.Category)
                .Distinct()
                .ToListAsync();
            
            ViewBag.Categories = categories;
            ViewBag.CurrentSearch = search;
            ViewBag.CurrentCategory = category;
            
            return View(books);
        }
        
        // POST: Library/RequestBook
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RequestBook(int bookId)
        {
            if (!IsLoggedIn() || !IsUser())
                return RedirectToAction("Login", "Account");
            
            var book = await _context.Books.FindAsync(bookId);
            if (book == null)
            {
                TempData["Error"] = "Book not found";
                return RedirectToAction("Books");
            }
            
            if (book.AvailableCopies <= 0)
            {
                TempData["Error"] = "Book is currently not available";
                return RedirectToAction("Books");
            }
            
            var userId = HttpContext.Session.GetInt32("UserId").Value;
            
            var existingRequest = await _context.BookRequests
                .FirstOrDefaultAsync(br => br.UserId == userId && 
                                           br.BookId == bookId && 
                                           br.Status == "Pending");
            
            if (existingRequest != null)
            {
                TempData["Error"] = "You already have a pending request for this book";
                return RedirectToAction("Books");
            }
            
            var existingIssued = await _context.BookRequests
                .FirstOrDefaultAsync(br => br.UserId == userId && 
                                           br.BookId == bookId && 
                                           br.Status == "Approved" && 
                                           br.ReturnDate == null);
            
            if (existingIssued != null)
            {
                TempData["Error"] = "You already have this book issued. Please return it first.";
                return RedirectToAction("Books");
            }
            
            var request = new BookRequest
            {
                UserId = userId,
                BookId = bookId,
                RequestType = "Issue",
                Status = "Pending",
                RequestDate = DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow
            };
            
            _context.BookRequests.Add(request);
            await _context.SaveChangesAsync();
            
            TempData["Success"] = "Book request submitted successfully! Waiting for admin approval.";
            return RedirectToAction("Books");
        }
        
        // GET: Library/MyRequests
        public async Task<IActionResult> MyRequests()
        {
            if (!IsLoggedIn() || !IsUser())
                return RedirectToAction("Login", "Account");
            
            var userId = HttpContext.Session.GetInt32("UserId").Value;
            
            var requests = await _context.BookRequests
                .Include(br => br.Book)
                .Where(br => br.UserId == userId)
                .OrderByDescending(br => br.RequestDate)
                .ToListAsync();
            
            return View(requests);
        }
        
        // POST: Library/ReturnBook
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ReturnBook(int requestId)
        {
            if (!IsLoggedIn() || !IsUser())
                return RedirectToAction("Login", "Account");
            
            var userId = HttpContext.Session.GetInt32("UserId").Value;
            
            var existingRequest = await _context.BookRequests
                .FirstOrDefaultAsync(br => br.Id == requestId && 
                                           br.UserId == userId && 
                                           br.Status == "Approved");
            
            if (existingRequest == null)
            {
                TempData["Error"] = "Request not found or book not issued to you";
                return RedirectToAction("MyRequests");
            }
            
            var existingReturn = await _context.BookRequests
                .FirstOrDefaultAsync(br => br.UserId == userId && 
                                           br.BookId == existingRequest.BookId && 
                                           br.RequestType == "Return" && 
                                           br.Status == "Pending");
            
            if (existingReturn != null)
            {
                TempData["Error"] = "You already have a pending return request for this book";
                return RedirectToAction("MyRequests");
            }
            
            var returnRequest = new BookRequest
            {
                UserId = userId,
                BookId = existingRequest.BookId,
                RequestType = "Return",
                Status = "Pending",
                RequestDate = DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow
            };
            
            _context.BookRequests.Add(returnRequest);
            await _context.SaveChangesAsync();
            
            TempData["Success"] = "Return request submitted successfully! Waiting for admin approval.";
            return RedirectToAction("MyRequests");
        }
        
        // POST: Library/CancelRequest
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelRequest(int requestId)
        {
            if (!IsLoggedIn() || !IsUser())
                return RedirectToAction("Login", "Account");
            
            var userId = HttpContext.Session.GetInt32("UserId").Value;
            
            var request = await _context.BookRequests
                .FirstOrDefaultAsync(br => br.Id == requestId && br.UserId == userId && br.Status == "Pending");
            
            if (request == null)
            {
                TempData["Error"] = "Request not found or cannot be cancelled";
                return RedirectToAction("MyRequests");
            }
            
            _context.BookRequests.Remove(request);
            await _context.SaveChangesAsync();
            
            TempData["Success"] = "Request cancelled successfully";
            return RedirectToAction("MyRequests");
        }
        
        // GET: Library/MyFines
        public async Task<IActionResult> MyFines()
        {
            if (!IsLoggedIn() || !IsUser())
                return RedirectToAction("Login", "Account");
            
            var userId = HttpContext.Session.GetInt32("UserId").Value;
            
            var fines = await _context.Fines
                .Include(f => f.BookRequest)
                    .ThenInclude(br => br.Book)
                .Where(f => f.UserId == userId)
                .OrderByDescending(f => f.CreatedAt)
                .ToListAsync();
            
            return View(fines);
        }
        
        // GET: Library/MyIssuedBooks
        public async Task<IActionResult> MyIssuedBooks()
        {
            if (!IsLoggedIn() || !IsUser())
                return RedirectToAction("Login", "Account");
            
            var userId = HttpContext.Session.GetInt32("UserId").Value;
            
            var issuedBooks = await _context.BookRequests
                .Include(br => br.Book)
                .Where(br => br.UserId == userId && 
                            br.Status == "Approved" && 
                            br.ReturnDate == null)
                .OrderByDescending(br => br.IssueDate)
                .ToListAsync();
            
            return View(issuedBooks);
        }
        
        // GET: Library/BookHistory
        public async Task<IActionResult> BookHistory()
        {
            if (!IsLoggedIn() || !IsUser())
                return RedirectToAction("Login", "Account");
            
            var userId = HttpContext.Session.GetInt32("UserId").Value;
            
            var history = await _context.BookRequests
                .Include(br => br.Book)
                .Where(br => br.UserId == userId && 
                            (br.Status == "Returned" || br.Status == "Rejected"))
                .OrderByDescending(br => br.CreatedAt)
                .ToListAsync();
            
            return View(history);
        }
    }
}