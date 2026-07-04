CREATE DATABASE STUDENTSAVERDB;
USE STUDENTSAVERDB;

-- =========================
-- USERS
-- =========================
CREATE TABLE Users (
    UserID INT AUTO_INCREMENT PRIMARY KEY,
    FullName VARCHAR(100) NOT NULL,
    Username VARCHAR(50) NOT NULL UNIQUE,
    Email VARCHAR(100) NOT NULL UNIQUE,
    Occupation ENUM('Student','Student Assistant','Working Student') NOT NULL,
    PasswordHash VARCHAR(255) NOT NULL,
    Role ENUM('Student','Admin') DEFAULT 'Student',
    IsEmailVerified BOOLEAN DEFAULT FALSE,
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP,
    UpdatedAt DATETIME DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP
);

-- =========================
-- ALLOWANCES
-- =========================
CREATE TABLE Allowances (
    AllowanceID INT AUTO_INCREMENT PRIMARY KEY,
    UserID INT NOT NULL,
    AllowanceName VARCHAR(100) NOT NULL,
    Frequency ENUM('Daily','Weekly','Monthly') NOT NULL,
    BudgetLimit DECIMAL(10,2) NOT NULL,
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP,
    FOREIGN KEY (UserID) REFERENCES Users(UserID) ON DELETE CASCADE
);

-- =========================
-- SAVINGS
-- =========================
CREATE TABLE Savings (
    SavingsID INT AUTO_INCREMENT PRIMARY KEY,
    UserID INT NOT NULL UNIQUE,
    Balance DECIMAL(10,2) DEFAULT 0,
    UpdatedAt DATETIME DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
    FOREIGN KEY (UserID) REFERENCES Users(UserID) ON DELETE CASCADE
);

-- =========================
-- INCOME
-- Needed for weekly graph
-- =========================
CREATE TABLE Income (
    IncomeID INT AUTO_INCREMENT PRIMARY KEY,
    UserID INT NOT NULL,
    IncomeName VARCHAR(100) NOT NULL,
    Category VARCHAR(100),
    Amount DECIMAL(10,2) NOT NULL,
    IncomeDateTime DATETIME DEFAULT CURRENT_TIMESTAMP,
    Note VARCHAR(255),
    FOREIGN KEY (UserID) REFERENCES Users(UserID) ON DELETE CASCADE
);

-- =========================
-- EXPENSES
-- Needed for weekly graph
-- =========================
CREATE TABLE Expenses (
    ExpenseID INT AUTO_INCREMENT PRIMARY KEY,
    UserID INT NOT NULL,
    ExpenseName VARCHAR(100) NOT NULL,
    Category VARCHAR(100),
    Amount DECIMAL(10,2) NOT NULL,
    ExpenseDateTime DATETIME DEFAULT CURRENT_TIMESTAMP,
    SourceType ENUM('Allowance','Savings') DEFAULT 'Savings',
    SourceID INT NULL,
    Note VARCHAR(255),
    FOREIGN KEY (UserID) REFERENCES Users(UserID) ON DELETE CASCADE
);

-- =========================
-- MISSIONS
-- =========================
CREATE TABLE Missions (
    MissionID INT AUTO_INCREMENT PRIMARY KEY,
    Title VARCHAR(100) NOT NULL,
    Description VARCHAR(255),
    DropletsReward INT NOT NULL DEFAULT 1,
    IsActive BOOLEAN DEFAULT TRUE,
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP,
    UpdatedAt DATETIME DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP
);

-- =========================
-- CLOVER LEVELS
-- =========================
CREATE TABLE CloverLevels (
    LevelID INT PRIMARY KEY,
    LevelName VARCHAR(50) NOT NULL,
    RequiredDroplets INT NOT NULL,
    ImagePath VARCHAR(255)
);


INSERT INTO CloverLevels
(LevelID, LevelName, RequiredDroplets, ImagePath)
VALUES
(1, 'Seed', 0, '/Assets/Clover/seed.png'),
(2, 'Sprout', 10, '/Assets/Clover/sprout.png'),
(3, 'Clover', 50, '/Assets/Clover/clover.png'),
(4, 'Blooming Clover', 100, '/Assets/Clover/blooming_clover.png'),
(5, 'Flourishing Clover', 150, '/Assets/Clover/flourishing_clover.png');

-- =========================
-- CLOVER 
-- =========================
DROP TABLE IF EXISTS Clover;

CREATE TABLE Clover (
    CloverID INT AUTO_INCREMENT PRIMARY KEY,
    UserID INT NOT NULL UNIQUE,

    TotalDroplets INT NOT NULL DEFAULT 0,
    CurrentProgress INT NOT NULL DEFAULT 0,
    GrowthLevel INT NOT NULL DEFAULT 1,

    UpdatedAt DATETIME DEFAULT CURRENT_TIMESTAMP
        ON UPDATE CURRENT_TIMESTAMP,

    FOREIGN KEY (UserID) REFERENCES Users(UserID) ON DELETE CASCADE,
    FOREIGN KEY (GrowthLevel) REFERENCES CloverLevels(LevelID)
);

-- =========================
-- MISSION COMPLETIONS
-- =========================
CREATE TABLE MissionCompletions (
    CompletionID INT AUTO_INCREMENT PRIMARY KEY,
    MissionID INT NOT NULL,
    UserID INT NOT NULL,
    DropletsEarned INT NOT NULL DEFAULT 0,
    CompletionDateTime DATETIME DEFAULT CURRENT_TIMESTAMP,

    FOREIGN KEY (MissionID) REFERENCES Missions(MissionID) ON DELETE CASCADE,
    FOREIGN KEY (UserID) REFERENCES Users(UserID) ON DELETE CASCADE
);

-- =========================
-- USER NOTIFICATIONS
-- =========================
CREATE TABLE Notifications (
    NotificationID INT AUTO_INCREMENT PRIMARY KEY,
    UserID INT NOT NULL,
    Title VARCHAR(100) NOT NULL,
    Message VARCHAR(255) NOT NULL,
    Type VARCHAR(50) DEFAULT 'Info',
    IsRead BOOLEAN DEFAULT FALSE,
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP,
    FOREIGN KEY (UserID) REFERENCES Users(UserID) ON DELETE CASCADE
);

-- =========================
-- ADMIN ALERTS
-- =========================
CREATE TABLE AdminNotifications (
    AdminNotificationID INT AUTO_INCREMENT PRIMARY KEY,
    UserID INT NOT NULL,
    Title VARCHAR(100) NOT NULL,
    Message VARCHAR(255) NOT NULL,
    Type VARCHAR(50) DEFAULT 'Warning',
    IsRead BOOLEAN DEFAULT FALSE,
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP,
    FOREIGN KEY (UserID) REFERENCES Users(UserID) ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS otpverifications (
    OtpID INT AUTO_INCREMENT PRIMARY KEY,
    UserID INT NOT NULL,
    Email VARCHAR(100) NOT NULL,
    OtpCode VARCHAR(10) NOT NULL,
    Purpose VARCHAR(30) NOT NULL,
    IsUsed BOOLEAN DEFAULT FALSE,
    ExpiresAt DATETIME NOT NULL,
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP,
    FOREIGN KEY (UserID) REFERENCES Users(UserID) ON DELETE CASCADE
);
-- =========================
-- TEST ADMIN
-- =========================
INSERT INTO Users
(FullName, Username, Email, Occupation, PasswordHash, Role, IsEmailVerified)
VALUES
(
'Franco Penalosa',
'admin',
'admin@gmail.com',
'Student',
'admin123',
'Admin',
TRUE
);
CREATE TABLE IF NOT EXISTS Clover (
    CloverID INT AUTO_INCREMENT PRIMARY KEY,
    UserID INT NOT NULL UNIQUE,
    DropletBalance INT NOT NULL DEFAULT 0,
    GrowthLevel INT NOT NULL DEFAULT 1,
    UpdatedAt DATETIME DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
    FOREIGN KEY (UserID) REFERENCES Users(UserID) ON DELETE CASCADE
);

-- =========================
-- TEST STUDENT
-- =========================
INSERT INTO Users
(FullName, Username, Email, Occupation, PasswordHash, Role, IsEmailVerified)
VALUES
(
'James De Guzman',
'james',
'james@gmail.com',
'Student',
'123456',
'Student',
TRUE
);