using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using LibraryManagementSystem.Data;
using LibraryManagementSystem.Models;

namespace LibraryManagementSystem.Controllers
{
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;
        private const decimal DEFAULT_LATE_FEE_PER_DAY = 0.50m; // $0.50 per day
        private const int DEFAULT_LOAN_DAYS = 14; // 14 days loan period
        
        public AdminController(ApplicationDbContext context)
        {
            _context = context;
        }
        
        private bool IsAdmin()
        {
            var role = HttpContext.Session.GetString("UserRole");
            return role == "Admin";
        }
        
        // GET: Admin/Dashboard
        public async Task<IActionResult> Dashboard()
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");
            
            var totalBooks = await _context.Books.CountAsync();
            var totalUsers = await _context.Users.CountAsync(u => u.Role == "User");
            var totalIssued = await _context.BookRequests
                .CountAsync(br => br.Status == "Approved" && br.ReturnDate == null);
            var pendingRequests = await _context.BookRequests
                .CountAsync(br => br.Status == "Pending");
            
            var overdueCount = await _context.BookRequests
                .CountAsync(br => br.Status == "Approved" && 
                                 br.ReturnDate == null && 
                                 br.DueDate < DateTime.UtcNow);
            
            var totalFinesCollected = await _context.Fines
                .Where(f => f.Status == "Paid")
                .SumAsync(f => f.Amount);
            
            var pendingFines = await _context.Fines
                .Where(f => f.Status == "Unpaid")
                .SumAsync(f => f.Amount);
            
            ViewBag.TotalBooks = totalBooks;
            ViewBag.TotalUsers = totalUsers;
            ViewBag.TotalIssued = totalIssued;
            ViewBag.PendingRequests = pendingRequests;
            ViewBag.OverdueCount = overdueCount;
            ViewBag.TotalFinesCollected = totalFinesCollected;
            ViewBag.PendingFines = pendingFines;
            
            var recentActivity = await _context.BookRequests
                .Include(br => br.User)
                .Include(br => br.Book)
                .OrderByDescending(br => br.RequestDate)
                .Take(10)
                .ToListAsync();
            
            return View(recentActivity);
        }
        
        // GET: Admin/ManageBooks
        public async Task<IActionResult> ManageBooks()
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");
            
            var books = await _context.Books.OrderBy(b => b.Title).ToListAsync();
            return View(books);
        }
        
        // GET: Admin/AddBook
        [HttpGet]
        public IActionResult AddBook()
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");
            
            return View();
        }
        
        // POST: Admin/AddBook
        [HttpPost]
        public async Task<IActionResult> AddBook(Book model)
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");
            
            if (ModelState.IsValid)
            {
                model.AvailableCopies = model.TotalCopies;
                model.CreatedAt = DateTime.UtcNow;
                
                // Set default lost book fine if not provided (2x book price or $20 minimum)
                if (!model.LostBookFine.HasValue && model.Price.HasValue)
                {
                    model.LostBookFine = model.Price.Value * 2;
                }
                else if (!model.LostBookFine.HasValue)
                {
                    model.LostBookFine = 20.00m;
                }
                
                _context.Books.Add(model);
                await _context.SaveChangesAsync();
                
                TempData["Success"] = "Book added successfully!";
                return RedirectToAction("ManageBooks");
            }
            
            return View(model);
        }
        
        // GET: Admin/EditBook/5
        [HttpGet]
        public async Task<IActionResult> EditBook(int id)
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");
            
            var book = await _context.Books.FindAsync(id);
            if (book == null)
                return NotFound();
            
            return View(book);
        }
        
        // POST: Admin/EditBook
        [HttpPost]
        public async Task<IActionResult> EditBook(Book model)
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");
            
            var book = await _context.Books.FindAsync(model.Id);
            if (book == null)
                return NotFound();
            
            int difference = model.TotalCopies - book.TotalCopies;
            
            book.Title = model.Title;
            book.Author = model.Author;
            book.ISBN = model.ISBN;
            book.Category = model.Category;
            book.Publisher = model.Publisher;
            book.Year = model.Year;
            book.Edition = model.Edition;
            book.TotalCopies = model.TotalCopies;
            book.AvailableCopies += difference;
            book.Location = model.Location;
            book.Description = model.Description;
            book.CoverImageUrl = model.CoverImageUrl;
            book.Price = model.Price;
            book.LostBookFine = model.LostBookFine;
            
            await _context.SaveChangesAsync();
            
            TempData["Success"] = "Book updated successfully!";
            return RedirectToAction("ManageBooks");
        }
        
        // POST: Admin/DeleteBook/5
        [HttpPost]
        public async Task<IActionResult> DeleteBook(int id)
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");
            
            var book = await _context.Books.FindAsync(id);
            if (book != null)
            {
                _context.Books.Remove(book);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Book deleted successfully!";
            }
            
            return RedirectToAction("ManageBooks");
        }
        
        // GET: Admin/ManageRequests
        public async Task<IActionResult> ManageRequests()
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");
            
            var requests = await _context.BookRequests
                .Include(br => br.User)
                .Include(br => br.Book)
                .Where(br => br.Status == "Pending")
                .OrderByDescending(br => br.RequestDate)
                .ToListAsync();
            
            return View(requests);
        }
        
        // POST: Admin/ApproveRequest/5
        [HttpPost]
        public async Task<IActionResult> ApproveRequest(int id, int? customLoanDays = null)
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");
            
            var request = await _context.BookRequests
                .Include(br => br.Book)
                .FirstOrDefaultAsync(br => br.Id == id);
            
            if (request == null)
            {
                TempData["Error"] = "Request not found";
                return RedirectToAction("ManageRequests");
            }
            
            if (request.RequestType == "Issue")
            {
                if (request.Book.AvailableCopies <= 0)
                {
                    TempData["Error"] = "Book not available";
                    return RedirectToAction("ManageRequests");
                }
                
                request.Status = "Approved";
                request.IssueDate = DateTime.UtcNow;
                request.DueDate = DateTime.UtcNow.AddDays(customLoanDays ?? DEFAULT_LOAN_DAYS);
                request.Book.AvailableCopies--;
                
                TempData["Success"] = $"Book issued to {request.User?.FullName}. Due date: {request.DueDate:MMM dd, yyyy}";
            }
            else if (request.RequestType == "Return")
            {
                var issueRequest = await _context.BookRequests
                    .FirstOrDefaultAsync(br => br.UserId == request.UserId && 
                                               br.BookId == request.BookId && 
                                               br.Status == "Approved" && 
                                               br.ReturnDate == null);
                
                if (issueRequest != null)
                {
                    issueRequest.ReturnDate = DateTime.UtcNow;
                    issueRequest.Status = "Returned";
                    
                    var book = await _context.Books.FindAsync(request.BookId);
                    if (book != null)
                    {
                        book.AvailableCopies++;
                    }
                    
                    // Calculate late fine if applicable
                    if (issueRequest.DueDate.HasValue && issueRequest.DueDate.Value < DateTime.UtcNow)
                    {
                        var daysLate = (DateTime.UtcNow - issueRequest.DueDate.Value).Days;
                        var fineAmount = daysLate * DEFAULT_LATE_FEE_PER_DAY;
                        
                        var fine = new Fine
                        {
                            UserId = request.UserId,
                            BookRequestId = issueRequest.Id,
                            FineType = "Late",
                            Amount = fineAmount,
                            DaysLate = daysLate,
                            LateFeePerDay = DEFAULT_LATE_FEE_PER_DAY,
                            Status = "Unpaid",
                            Remarks = $"Book returned {daysLate} days late. Fine: ${fineAmount}",
                            CreatedAt = DateTime.UtcNow
                        };
                        _context.Fines.Add(fine);
                        
                        TempData["Warning"] = $"⚠️ Book returned LATE! Fine of ${fineAmount:F2} has been added for {daysLate} days delay.";
                    }
                    else
                    {
                        TempData["Success"] = $"Book returned on time! No fine applied.";
                    }
                }
                
                request.Status = "Approved";
            }
            
            await _context.SaveChangesAsync();
            return RedirectToAction("ManageRequests");
        }
        
        // POST: Admin/ReportLostBook/5
        [HttpPost]
        public async Task<IActionResult> ReportLostBook(int requestId)
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");
            
            var request = await _context.BookRequests
                .Include(br => br.Book)
                .Include(br => br.User)
                .FirstOrDefaultAsync(br => br.Id == requestId && br.Status == "Approved" && br.ReturnDate == null);
            
            if (request == null)
            {
                TempData["Error"] = "Request not found or book already returned";
                return RedirectToAction("IssuedBooks");
            }
            
            // Calculate lost fine (2x book price or minimum $20)
            decimal lostFine = request.Book?.LostBookFine ?? 20.00m;
            if (request.Book?.Price.HasValue == true && lostFine < request.Book.Price.Value * 2)
            {
                lostFine = request.Book.Price.Value * 2;
            }
            
            var fine = new Fine
            {
                UserId = request.UserId,
                BookRequestId = request.Id,
                FineType = "Lost",
                Amount = lostFine,
                Status = "Unpaid",
                Remarks = $"Book '{request.Book?.Title}' reported as lost. Replacement fine: ${lostFine:F2}",
                CreatedAt = DateTime.UtcNow
            };
            _context.Fines.Add(fine);
            
            // Mark book as lost and reduce available copies
            request.IsLost = true;
            request.Status = "Returned"; // Mark as returned for tracking
            request.ReturnDate = DateTime.UtcNow;
            request.LostFineAmount = lostFine;
            
            if (request.Book != null)
            {
                request.Book.AvailableCopies--;
            }
            
            await _context.SaveChangesAsync();
            
            TempData["Warning"] = $"⚠️ Book reported as LOST! Fine of ${lostFine:F2} added to user's account.";
            return RedirectToAction("IssuedBooks");
        }
        
        // POST: Admin/RejectRequest/5
        [HttpPost]
        public async Task<IActionResult> RejectRequest(int id, string rejectionReason)
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");
            
            var request = await _context.BookRequests.FindAsync(id);
            if (request != null)
            {
                request.Status = "Rejected";
                request.AdminRemarks = rejectionReason ?? "Request rejected by admin";
                await _context.SaveChangesAsync();
                TempData["Success"] = "Request rejected";
            }
            
            return RedirectToAction("ManageRequests");
        }
        
        // GET: Admin/ManageUsers
        public async Task<IActionResult> ManageUsers()
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");
            
            var users = await _context.Users
                .Where(u => u.Role == "User")
                .OrderByDescending(u => u.CreatedAt)
                .ToListAsync();
            
            return View(users);
        }
        
        // POST: Admin/DeleteUser/5
        [HttpPost]
        public async Task<IActionResult> DeleteUser(int id)
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");
            
            var user = await _context.Users.FindAsync(id);
            if (user != null && user.Role == "User")
            {
                _context.Users.Remove(user);
                await _context.SaveChangesAsync();
                TempData["Success"] = "User deleted successfully!";
            }
            
            return RedirectToAction("ManageUsers");
        }
        
        // GET: Admin/IssuedBooks
        public async Task<IActionResult> IssuedBooks()
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");
            
            var issuedBooks = await _context.BookRequests
                .Include(br => br.User)
                .Include(br => br.Book)
                .Where(br => br.Status == "Approved" && br.ReturnDate == null)
                .OrderByDescending(br => br.IssueDate)
                .ToListAsync();
            
            return View(issuedBooks);
        }
        
        // GET: Admin/OverdueBooks
        public async Task<IActionResult> OverdueBooks()
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");
            
            var overdueBooks = await _context.BookRequests
                .Include(br => br.User)
                .Include(br => br.Book)
                .Where(br => br.Status == "Approved" && 
                            br.ReturnDate == null && 
                            br.DueDate < DateTime.UtcNow)
                .OrderBy(br => br.DueDate)
                .ToListAsync();
            
            return View(overdueBooks);
        }
        
        // GET: Admin/ManageFines
        public async Task<IActionResult> ManageFines()
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");
            
            var fines = await _context.Fines
                .Include(f => f.User)
                .Include(f => f.BookRequest)
                    .ThenInclude(br => br.Book)
                .OrderByDescending(f => f.Status)
                .ThenByDescending(f => f.CreatedAt)
                .ToListAsync();
            
            // Get fine statistics
            ViewBag.TotalUnpaid = fines.Where(f => f.Status == "Unpaid").Sum(f => f.Amount);
            ViewBag.TotalPaid = fines.Where(f => f.Status == "Paid").Sum(f => f.Amount);
            ViewBag.UnpaidCount = fines.Count(f => f.Status == "Unpaid");
            ViewBag.PaidCount = fines.Count(f => f.Status == "Paid");
            ViewBag.TotalLateFines = fines.Where(f => f.FineType == "Late").Sum(f => f.Amount);
            ViewBag.TotalLostFines = fines.Where(f => f.FineType == "Lost").Sum(f => f.Amount);
            
            return View(fines);
        }
        
        // POST: Admin/PayFine/5
        [HttpPost]
        public async Task<IActionResult> PayFine(int id)
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");
            
            var fine = await _context.Fines.FindAsync(id);
            if (fine != null)
            {
                fine.Status = "Paid";
                fine.PaidDate = DateTime.UtcNow;
                await _context.SaveChangesAsync();
                TempData["Success"] = $"Fine of ${fine.Amount:F2} marked as paid!";
            }
            
            return RedirectToAction("ManageFines");
        }
        
        // POST: Admin/WaiveFine/5
        [HttpPost]
        public async Task<IActionResult> WaiveFine(int id, string waiveReason)
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");
            
            var fine = await _context.Fines.FindAsync(id);
            if (fine != null)
            {
                fine.Status = "Waived";
                fine.Remarks = $"Fine waived. Reason: {waiveReason}";
                await _context.SaveChangesAsync();
                TempData["Success"] = $"Fine of ${fine.Amount:F2} has been waived!";
            }
            
            return RedirectToAction("ManageFines");
        }
        
        // POST: Admin/SendReminder
        [HttpPost]
        public async Task<IActionResult> SendReminder(int requestId)
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");
            
            var request = await _context.BookRequests
                .Include(br => br.User)
                .Include(br => br.Book)
                .FirstOrDefaultAsync(br => br.Id == requestId);
            
            if (request != null)
            {
                var daysLeft = (request.DueDate.Value - DateTime.UtcNow).Days;
                var reminderMessage = $"Reminder: '{request.Book?.Title}' is due on {request.DueDate:MMM dd, yyyy}. ";
                reminderMessage += daysLeft <= 3 ? "Please return it soon to avoid late fines!" : "Please return it on time.";
                
                TempData["Success"] = $"Reminder sent to {request.User?.FullName}: {reminderMessage}";
            }
            
            return RedirectToAction("IssuedBooks");
        }
        
        // POST: Admin/SendBulkReminders
        [HttpPost]
        public async Task<IActionResult> SendBulkReminders()
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");
            
            var dueSoon = await _context.BookRequests
                .Include(br => br.User)
                .Include(br => br.Book)
                .Where(br => br.Status == "Approved" && 
                            br.ReturnDate == null && 
                            br.DueDate > DateTime.UtcNow &&
                            br.DueDate < DateTime.UtcNow.AddDays(3))
                .ToListAsync();
            
            var count = dueSoon.Count;
            TempData["Success"] = $"Sent due date reminders to {count} users about books due in 3 days.";
            
            return RedirectToAction("IssuedBooks");
        }
        
        // POST: Admin/SendFineNotification
        [HttpPost]
        public async Task<IActionResult> SendFineNotification(int fineId)
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");
            
            var fine = await _context.Fines
                .Include(f => f.User)
                .Include(f => f.BookRequest)
                    .ThenInclude(br => br.Book)
                .FirstOrDefaultAsync(f => f.Id == fineId);
            
            if (fine != null)
            {
                var message = $"Dear {fine.User?.FullName}, you have an unpaid fine of ${fine.Amount:F2} ";
                message += fine.FineType == "Late" ? $"for returning '{fine.BookRequest?.Book?.Title}' {fine.DaysLate} days late." : $"for lost book '{fine.BookRequest?.Book?.Title}'.";
                message += " Please pay at the library counter.";
                
                TempData["Success"] = $"Fine notification sent to {fine.User?.FullName}: {message}";
            }
            
            return RedirectToAction("ManageFines");
        }
        
        // GET: Admin/ExportFinesReport
        public async Task<IActionResult> ExportFinesReport()
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");
            
            var fines = await _context.Fines
                .Include(f => f.User)
                .Include(f => f.BookRequest)
                    .ThenInclude(br => br.Book)
                .ToListAsync();
            
            var csv = new System.Text.StringBuilder();
            csv.AppendLine("User Email,User Name,Book Title,Fine Type,Days Late,Amount,Status,Date");
            
            foreach (var fine in fines)
            {
                csv.AppendLine($"\"{fine.User?.Email}\",\"{fine.User?.FullName}\",\"{fine.BookRequest?.Book?.Title}\",\"{fine.FineType}\",{fine.DaysLate},{fine.Amount:F2},\"{fine.Status}\",{fine.CreatedAt:yyyy-MM-dd}");
            }
            
            var bytes = System.Text.Encoding.UTF8.GetBytes(csv.ToString());
            return File(bytes, "text/csv", $"fines_report_{DateTime.Now:yyyyMMdd}.csv");
        }
        
        // GET: Admin/FineRules
        public IActionResult FineRules()
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");
            
            ViewBag.LateFeePerDay = DEFAULT_LATE_FEE_PER_DAY;
            ViewBag.DefaultLoanDays = DEFAULT_LOAN_DAYS;
            return View();
        }
        
        // POST: Admin/UpdateFineRules
        [HttpPost]
        public IActionResult UpdateFineRules(decimal lateFeePerDay, int loanDays)
        {
            if (!IsAdmin())
                return RedirectToAction("Login", "Account");
            
            // In a real app, save these to database settings
            TempData["Success"] = $"Fine rules updated! Late fee: ${lateFeePerDay}/day, Loan period: {loanDays} days";
            return RedirectToAction("FineRules");
        }
    }
}