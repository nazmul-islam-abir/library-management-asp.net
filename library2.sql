
-- Users Table (Simple password storage)
CREATE TABLE "Users" (
    "Id" SERIAL PRIMARY KEY,
    "FullName" VARCHAR(200) NOT NULL,
    "Email" VARCHAR(200) UNIQUE NOT NULL,
    "Password" VARCHAR(100) NOT NULL,
    "Role" VARCHAR(50) NOT NULL DEFAULT 'User',
    "Phone" VARCHAR(20),
    "Address" TEXT,
    "CreatedAt" TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);

-- Books Table
CREATE TABLE "Books" (
    "Id" SERIAL PRIMARY KEY,
    "Title" VARCHAR(500) NOT NULL,
    "Author" VARCHAR(300) NOT NULL,
    "ISBN" VARCHAR(50) UNIQUE,
    "Category" VARCHAR(100),
    "Publisher" VARCHAR(200),
    "Year" INTEGER,
    "Edition" VARCHAR(50),
    "TotalCopies" INTEGER DEFAULT 1,
    "AvailableCopies" INTEGER DEFAULT 1,
    "Location" VARCHAR(100),
    "Description" TEXT,
    "CoverImage" VARCHAR(500),
    "CreatedAt" TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);

-- Book Requests Table
CREATE TABLE "BookRequests" (
    "Id" SERIAL PRIMARY KEY,
    "UserId" INTEGER NOT NULL REFERENCES "Users"("Id") ON DELETE CASCADE,
    "BookId" INTEGER NOT NULL REFERENCES "Books"("Id") ON DELETE CASCADE,
    "RequestType" VARCHAR(20) NOT NULL,
    "Status" VARCHAR(20) DEFAULT 'Pending',
    "RequestDate" TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    "IssueDate" TIMESTAMP,
    "DueDate" TIMESTAMP,
    "ReturnDate" TIMESTAMP,
    "AdminRemarks" TEXT,
    "CreatedAt" TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);

-- Fines Table
CREATE TABLE "Fines" (
    "Id" SERIAL PRIMARY KEY,
    "UserId" INTEGER NOT NULL REFERENCES "Users"("Id") ON DELETE CASCADE,
    "BookRequestId" INTEGER NOT NULL REFERENCES "BookRequests"("Id") ON DELETE CASCADE,
    "Amount" DECIMAL(10,2) NOT NULL,
    "DaysLate" INTEGER NOT NULL,
    "Status" VARCHAR(20) DEFAULT 'Unpaid',
    "PaidDate" TIMESTAMP,
    "CreatedAt" TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);

-- Insert Sample Books
INSERT INTO "Books" ("Title", "Author", "ISBN", "Category", "Publisher", "Year", "TotalCopies", "AvailableCopies", "Description") VALUES
('The Great Gatsby', 'F. Scott Fitzgerald', '978-0-7432-7356-5', 'Fiction', 'Scribner', 1925, 3, 3, 'A story of the mysteriously wealthy Jay Gatsby.'),
('To Kill a Mockingbird', 'Harper Lee', '978-0-06-112008-4', 'Fiction', 'HarperCollins', 1960, 2, 2, 'The story of racial injustice in a small Southern town.'),
('1984', 'George Orwell', '978-0-452-28423-4', 'Dystopian', 'Signet Classics', 1949, 4, 4, 'A dystopian social science fiction novel.'),
('Pride and Prejudice', 'Jane Austen', '978-0-14-143951-8', 'Romance', 'Penguin Classics', 1813, 2, 2, 'The romantic clash between Elizabeth Bennet and Mr. Darcy.'),
('The Catcher in the Rye', 'J.D. Salinger', '978-0-316-76948-0', 'Fiction', 'Little, Brown', 1951, 3, 3, 'Story of Holden Caulfield and teenage angst.'),
('Moby-Dick', 'Herman Melville', '978-0-14-243724-7', 'Adventure', 'Penguin Classics', 1851, 2, 2, 'Captain Ahab''s quest to kill the white whale.'),
('The Hobbit', 'J.R.R. Tolkien', '978-0-547-92822-7', 'Fantasy', 'Houghton Mifflin', 1937, 5, 5, 'A hobbit''s journey to reclaim treasure.'),
('The Da Vinci Code', 'Dan Brown', '978-0-385-50420-5', 'Mystery', 'Doubleday', 2003, 3, 3, 'A murder mystery about the Holy Grail.'),
('Harry Potter', 'J.K. Rowling', '978-0-439-70818-8', 'Fantasy', 'Scholastic', 1997, 6, 6, 'A young wizard discovers his magical heritage.'),
('The Alchemist', 'Paulo Coelho', '978-0-06-250217-4', 'Philosophical', 'HarperOne', 1988, 4, 4, 'A shepherd boy''s journey to find his legend.');

-- Insert Sample Admin User (Password: admin123)
INSERT INTO "Users" ("FullName", "Email", "Password", "Role") VALUES 
('Admin User', 'admin@library.com', 'admin123', 'Admin');

-- Insert Sample Regular User (Password: user123)
INSERT INTO "Users" ("FullName", "Email", "Password", "Role", "Phone") VALUES 
('John Doe', 'john@example.com', 'user123', 'User', '+1234567890');