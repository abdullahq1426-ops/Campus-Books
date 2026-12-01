PRAGMA journal_mode = WAL;

CREATE TABLE IF NOT EXISTS Users (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    FullName TEXT NOT NULL,
    Email TEXT NOT NULL UNIQUE COLLATE NOCASE,
    PasswordHash TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS Books (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    OwnerId INTEGER REFERENCES Users(Id),
    Title TEXT NOT NULL,
    Course TEXT NOT NULL,
    Condition TEXT NOT NULL CHECK (Condition IN ('Like new', 'Good', 'Fair')),
    PriceHalalas INTEGER NOT NULL CHECK (PriceHalalas BETWEEN 1 AND 1000000),
    Cover TEXT NOT NULL
);

-- The five sample listings do not belong to a registered account.
INSERT OR IGNORE INTO Books (Id, OwnerId, Title, Course, Condition, PriceHalalas, Cover) VALUES
(1, NULL, 'Web Design Basics', 'CPIS 358', 'Like new', 4500, 'web-design'),
(2, NULL, 'HTML & CSS Essentials', 'CPIS 358', 'Good', 3500, 'html-css'),
(3, NULL, 'Java Programming', 'CPCS 203', 'Good', 5500, 'java-programming'),
(4, NULL, 'Database Essentials', 'Database Systems', 'Like new', 5000, 'database'),
(5, NULL, 'Systems Analysis', 'CPIS 351', 'Fair', 3000, 'systems-analysis');
