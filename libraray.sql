-- Drop existing tables (WARNING: This will delete all data)
DROP TABLE IF EXISTS "Fines" CASCADE;
DROP TABLE IF EXISTS "BookRequests" CASCADE;
DROP TABLE IF EXISTS "Books" CASCADE;
DROP TABLE IF EXISTS "Users" CASCADE;

-- Create Users table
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

-- Create Books table with all columns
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
    "CoverImageUrl" TEXT,
    "Price" DECIMAL(10,2),
    "LostBookFine" DECIMAL(10,2) DEFAULT 20.00,
    "CreatedAt" TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);

-- Create BookRequests table with all columns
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
    "LateFine" DECIMAL(10,2),
    "DaysLate" INTEGER,
    "IsLost" BOOLEAN DEFAULT FALSE,
    "LostFineAmount" DECIMAL(10,2),
    "CreatedAt" TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);

-- Create Fines table with all columns
CREATE TABLE "Fines" (
    "Id" SERIAL PRIMARY KEY,
    "UserId" INTEGER NOT NULL REFERENCES "Users"("Id") ON DELETE CASCADE,
    "BookRequestId" INTEGER NOT NULL REFERENCES "BookRequests"("Id") ON DELETE CASCADE,
    "FineType" VARCHAR(50) DEFAULT 'Late',
    "Amount" DECIMAL(10,2) NOT NULL,
    "DaysLate" INTEGER,
    "LateFeePerDay" DECIMAL(10,2),
    "Status" VARCHAR(20) DEFAULT 'Unpaid',
    "PaidDate" TIMESTAMP,
    "Remarks" TEXT,
    "CreatedAt" TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);

-- Insert sample admin user (password: admin123)
INSERT INTO "Users" ("FullName", "Email", "Password", "Role") VALUES 
('Admin User', 'admin@library.com', 'admin123', 'Admin');

-- Insert sample regular user (password: user123)
INSERT INTO "Users" ("FullName", "Email", "Password", "Role", "Phone") VALUES 
('John Doe', 'john@example.com', 'user123', 'User', '+1234567890');

-- Insert sample books with cover images
INSERT INTO "Books" ("Title", "Author", "ISBN", "Category", "Publisher", "Year", "TotalCopies", "AvailableCopies", "Description", "CoverImageUrl", "Price", "LostBookFine") VALUES
('The Great Gatsby', 'F. Scott Fitzgerald', '978-0-7432-7356-5', 'Fiction', 'Scribner', 1925, 3, 3, 'A story of the mysteriously wealthy Jay Gatsby and his love for the beautiful Daisy Buchanan.', 'https://covers.openlibrary.org/b/id/7221193-L.jpg', 12.99, 25.98),
('To Kill a Mockingbird', 'Harper Lee', '978-0-06-112008-4', 'Fiction', 'HarperCollins', 1960, 2, 2, 'The story of racial injustice and the loss of innocence in a small Southern town.', 'https://covers.openlibrary.org/b/id/8225268-L.jpg', 14.99, 29.98),
('1984', 'George Orwell', '978-0-452-28423-4', 'Dystopian', 'Signet Classics', 1949, 4, 4, 'A dystopian social science fiction novel and cautionary tale.', 'https://covers.openlibrary.org/b/id/8911111-L.jpg', 9.99, 19.98),
('Pride and Prejudice', 'Jane Austen', '978-0-14-143951-8', 'Romance', 'Penguin Classics', 1813, 2, 2, 'The romantic clash between the opinionated Elizabeth Bennet and her proud beau, Mr. Darcy.', 'https://covers.openlibrary.org/b/id/8280246-L.jpg', 11.99, 23.98),
('The Hobbit', 'J.R.R. Tolkien', '978-0-547-92822-7', 'Fantasy', 'Houghton Mifflin', 1937, 5, 5, 'A hobbit''s journey to reclaim a treasure guarded by a dragon.', 'https://covers.openlibrary.org/b/id/10422867-L.jpg', 15.99, 31.98),
('Harry Potter', 'J.K. Rowling', '978-0-439-70818-8', 'Fantasy', 'Scholastic', 1997, 6, 6, 'A young wizard discovers his magical heritage.', 'https://covers.openlibrary.org/b/id/7984916-L.jpg', 19.99, 39.98),
('The Alchemist', 'Paulo Coelho', '978-0-06-250217-4', 'Philosophical', 'HarperOne', 1988, 4, 4, 'A shepherd boy''s journey to find his personal legend.', 'https://covers.openlibrary.org/b/id/8094391-L.jpg', 13.99, 27.98),
('The Da Vinci Code', 'Dan Brown', '978-0-385-50420-5', 'Mystery', 'Doubleday', 2003, 3, 3, 'A murder mystery that uncovers secrets about the Holy Grail.', 'https://covers.openlibrary.org/b/id/8211498-L.jpg', 16.99, 33.98),
('Moby-Dick', 'Herman Melville', '978-0-14-243724-7', 'Adventure', 'Penguin Classics', 1851, 2, 2, 'The saga of Captain Ahab''s obsessive quest to kill the white whale.', 'https://covers.openlibrary.org/b/id/10422861-L.jpg', 10.99, 21.98),
('The Catcher in the Rye', 'J.D. Salinger', '978-0-316-76948-0', 'Fiction', 'Little, Brown', 1951, 3, 3, 'Story of Holden Caulfield and his teenage angst and alienation.', 'https://covers.openlibrary.org/b/id/8255918-L.jpg', 11.99, 23.98);