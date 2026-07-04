DROP DATABASE IF EXISTS STUDENTSAVERDB;
CREATE DATABASE STUDENTSAVERDB;
USE STUDENTSAVERDB;

CREATE TABLE Users (
    UserID INT AUTO_INCREMENT PRIMARY KEY,
    FullName VARCHAR(100) NOT NULL,
    Email VARCHAR(100) NOT NULL UNIQUE,
    Occupation ENUM('Student', 'Student Assistant', 'Working Student') NOT NULL,
    PasswordHash VARCHAR(255) NOT NULL,
    Role ENUM('Admin', 'Student') NOT NULL DEFAULT 'Student',
    CreatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    UpdatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP
);

CREATE TABLE Allowances (
    AllowanceID INT AUTO_INCREMENT PRIMARY KEY,
    UserID INT NOT NULL,
    AllowanceName VARCHAR(50) NOT NULL,
    Frequency ENUM('Daily', 'Weekly', 'Monthly') NOT NULL,
    BudgetLimit DECIMAL(10,2) NOT NULL,
    CreatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    UpdatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
    FOREIGN KEY (UserID) REFERENCES Users(UserID) ON DELETE CASCADE
);

CREATE TABLE Savings (
    SavingsID INT AUTO_INCREMENT PRIMARY KEY,
    UserID INT NOT NULL UNIQUE,
    Balance DECIMAL(10,2) NOT NULL DEFAULT 0.00,
    CreatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    UpdatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
    FOREIGN KEY (UserID) REFERENCES Users(UserID) ON DELETE CASCADE
);

CREATE TABLE Income (
    IncomeID INT AUTO_INCREMENT PRIMARY KEY,
    UserID INT NOT NULL,
    IncomeName VARCHAR(100) NOT NULL,
    Category VARCHAR(50) NOT NULL,
    Amount DECIMAL(10,2) NOT NULL,
    IncomeDateTime DATETIME NOT NULL,
    Note VARCHAR(255),
    CreatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    UpdatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
    FOREIGN KEY (UserID) REFERENCES Users(UserID) ON DELETE CASCADE
);

CREATE TABLE Expense (
    ExpenseID INT AUTO_INCREMENT PRIMARY KEY,
    UserID INT NOT NULL,
    ExpenseName VARCHAR(100) NOT NULL,
    Category VARCHAR(50) NOT NULL,
    Amount DECIMAL(10,2) NOT NULL,
    ExpenseDateTime DATETIME NOT NULL,
    SourceType ENUM('Allowance', 'Savings') NOT NULL,
    SourceID INT NOT NULL,
    Note VARCHAR(255),
    CreatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    UpdatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
    FOREIGN KEY (UserID) REFERENCES Users(UserID) ON DELETE CASCADE
);

CREATE TABLE Missions (
    MissionID INT AUTO_INCREMENT PRIMARY KEY,
    Title VARCHAR(100) NOT NULL,
    Description VARCHAR(255),
    DropletsReward INT NOT NULL DEFAULT 10,
    IsActive BOOLEAN NOT NULL DEFAULT TRUE,
    CreatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    UpdatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP
);

CREATE TABLE MissionCompletions (
    CompletionID INT AUTO_INCREMENT PRIMARY KEY,
    MissionID INT NOT NULL,
    UserID INT NOT NULL,
    CompletionDateTime DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    DropletsAwarded INT NOT NULL,
    FOREIGN KEY (MissionID) REFERENCES Missions(MissionID) ON DELETE CASCADE,
    FOREIGN KEY (UserID) REFERENCES Users(UserID) ON DELETE CASCADE
);

CREATE TABLE Clover (
    CloverID INT AUTO_INCREMENT PRIMARY KEY,
    UserID INT NOT NULL UNIQUE,
    DropletBalance INT NOT NULL DEFAULT 0,
    CurrentProgress INT NOT NULL DEFAULT 0,
    GrowthLevel INT NOT NULL DEFAULT 1,
    UpdatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
    FOREIGN KEY (UserID) REFERENCES Users(UserID) ON DELETE CASCADE
);

CREATE TABLE CloverLevels (
    LevelID INT AUTO_INCREMENT PRIMARY KEY,
    LevelNumber INT NOT NULL UNIQUE,
    LevelName VARCHAR(50) NOT NULL,
    RequiredDroplets INT NOT NULL,
    ImagePath VARCHAR(255)
);

CREATE TABLE Notifications (
    NotificationID INT AUTO_INCREMENT PRIMARY KEY,
    UserID INT NOT NULL,
    Title VARCHAR(100) NOT NULL,
    Message VARCHAR(255) NOT NULL,
    IsRead BOOLEAN NOT NULL DEFAULT FALSE,
    CreatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    FOREIGN KEY (UserID) REFERENCES Users(UserID) ON DELETE CASCADE
);

CREATE TABLE AdminLogs (
    LogID INT AUTO_INCREMENT PRIMARY KEY,
    AdminID INT NOT NULL,
    ActionType VARCHAR(100) NOT NULL,
    Description VARCHAR(255),
    CreatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    FOREIGN KEY (AdminID) REFERENCES Users(UserID) ON DELETE CASCADE
);

INSERT INTO Users 
(FullName, Email, Occupation, PasswordHash, Role)
VALUES
('Admin User', 'admin@studentsaver.com', 'Student', 'admin123', 'Admin'),
('James De Guzman', 'james@student.com', 'Student', 'test123', 'Student'),
('Franco Penalosa', 'franco@student.com', 'Student Assistant', 'test123', 'Student'),
('Mhica Barretta', 'mhica@student.com', 'Working Student', 'test123', 'Student'),
('Marian Gabriel', 'marian@student.com', 'Student', 'test123', 'Student'),
('Danielle Samson', 'danielle@student.com', 'Student Assistant', 'test123', 'Student');

INSERT INTO Allowances
(UserID, AllowanceName, Frequency, BudgetLimit)
VALUES
(2, 'Weekly School Allowance', 'Weekly', 750.00),
(3, 'Weekly School Allowance', 'Weekly', 750.00),
(4, 'Monthly Work Allowance', 'Monthly', 3000.00),
(5, 'Daily Allowance', 'Daily', 150.00),
(6, 'Weekly Assistant Allowance', 'Weekly', 1000.00);

INSERT INTO Savings
(UserID, Balance)
VALUES
(2, 500.00),
(3, 750.00),
(4, 1200.00),
(5, 300.00),
(6, 900.00);

INSERT INTO Income
(UserID, IncomeName, Category, Amount, IncomeDateTime, Note)
VALUES
(2, 'Allowance Received', 'Allowance', 750.00, NOW(), 'Weekly allowance'),
(3, 'Allowance Received', 'Allowance', 750.00, NOW(), 'Weekly allowance'),
(4, 'Part-time Pay', 'Salary', 1500.00, NOW(), 'Work income'),
(5, 'Daily Allowance', 'Allowance', 150.00, NOW(), 'Daily allowance'),
(6, 'Assistant Pay', 'Salary', 1000.00, NOW(), 'Student assistant income');

INSERT INTO Expense
(UserID, ExpenseName, Category, Amount, ExpenseDateTime, SourceType, SourceID, Note)
VALUES
(2, 'Lunch', 'Food', 120.00, NOW(), 'Allowance', 1, 'Canteen'),
(2, 'Jeepney Fare', 'Transportation', 50.00, NOW(), 'Allowance', 1, 'Commute'),
(3, 'Snack', 'Food', 80.00, NOW(), 'Allowance', 2, 'Break time'),
(4, 'Notebook', 'School Supplies', 90.00, NOW(), 'Allowance', 3, 'School item'),
(5, 'Lunch', 'Food', 100.00, NOW(), 'Allowance', 4, 'Canteen'),
(6, 'Coffee', 'Food', 70.00, NOW(), 'Allowance', 5, 'Study drink');

INSERT INTO Missions
(Title, Description, DropletsReward, IsActive)
VALUES
('Add your first transaction', 'Record one income or expense transaction.', 10, TRUE),
('Save at least ₱50 today', 'Keep at least ₱50 from your allowance.', 15, TRUE),
('Track expenses for 3 days', 'Record your expenses for three straight days.', 25, TRUE),
('Stay within budget', 'Do not exceed your allowance budget.', 20, TRUE);

INSERT INTO MissionCompletions
(MissionID, UserID, DropletsAwarded)
VALUES
(1, 2, 10),
(1, 3, 10),
(2, 3, 15),
(1, 4, 10),
(3, 6, 25);

INSERT INTO Clover
(UserID, DropletBalance, CurrentProgress, GrowthLevel)
VALUES
(2, 10, 10, 1),
(3, 25, 25, 1),
(4, 10, 10, 1),
(5, 0, 0, 1),
(6, 25, 25, 1);

INSERT INTO CloverLevels
(LevelNumber, LevelName, RequiredDroplets, ImagePath)
VALUES
(1, 'Seed', 0, '/ASSET/Clover/seed.png'),
(2, 'Sprout', 50, '/ASSET/Clover/sprout.png'),
(3, 'Small Clover', 100, '/ASSET/Clover/small_clover.png'),
(4, 'Growing Clover', 200, '/ASSET/Clover/growing_clover.png'),
(5, 'Full Clover', 350, '/ASSET/Clover/full_clover.png');