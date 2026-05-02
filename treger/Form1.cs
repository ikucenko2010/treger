using System.Collections.Generic;

USE[SportsShop];
GO

IF OBJECT_ID('dbo.Products', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Products (
        ProductID INT IDENTITY(1,1) PRIMARY KEY,
        ProductName NVARCHAR(100) NOT NULL,
        Category NVARCHAR(50) NOT NULL,
        Price DECIMAL(10,2) NOT NULL CHECK (Price >= 0),
        Quantity INT NOT NULL CHECK (Quantity >= 0)
    );
END;
GO

IF OBJECT_ID('dbo.Employees', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Employees (
        EmployeeID INT IDENTITY(1,1) PRIMARY KEY,
        FullName NVARCHAR(100) NOT NULL,
        Position NVARCHAR(50) NOT NULL,
        HireDate DATE NOT NULL DEFAULT CAST(GETDATE() AS DATE)
    );
END;
GO

IF OBJECT_ID('dbo.EmployeeArchive', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.EmployeeArchive (
        EmployeeID INT NOT NULL,
        FullName NVARCHAR(100) NOT NULL,
        Position NVARCHAR(50) NOT NULL,
        HireDate DATE NOT NULL,
        DismissalDate DATETIME NOT NULL DEFAULT GETDATE(),
        CONSTRAINT PK_EmployeeArchive PRIMARY KEY (EmployeeID, DismissalDate)
    );
END;
GO

IF OBJECT_ID('dbo.trg_Products_InsteadInsert', 'TR') IS NOT NULL
    DROP TRIGGER dbo.trg_Products_InsteadInsert;
GO

CREATE TRIGGER dbo.trg_Products_InsteadInsert
ON dbo.Products
INSTEAD OF INSERT
AS
BEGIN
    SET NOCOUNT ON;
UPDATE p
    SET p.Quantity = p.Quantity + i.Quantity
    FROM dbo.Products p
    INNER JOIN inserted i ON p.ProductName = i.ProductName AND p.Category = i.Category;

INSERT INTO dbo.Products (ProductName, Category, Price, Quantity)
    SELECT i.ProductName, i.Category, i.Price, i.Quantity
    FROM inserted i
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.Products p
        WHERE p.ProductName = i.ProductName AND p.Category = i.Category
    );
END;
GO

IF OBJECT_ID('dbo.trg_Employees_AfterDelete', 'TR') IS NOT NULL
    DROP TRIGGER dbo.trg_Employees_AfterDelete;
GO

CREATE TRIGGER dbo.trg_Employees_AfterDelete
ON dbo.Employees
AFTER DELETE
AS
BEGIN
    SET NOCOUNT ON;
INSERT INTO dbo.EmployeeArchive (EmployeeID, FullName, Position, HireDate, DismissalDate)
    SELECT EmployeeID, FullName, Position, HireDate, GETDATE() FROM deleted;
END;
GO

IF OBJECT_ID('dbo.trg_Employees_InsteadInsert_Limit', 'TR') IS NOT NULL
    DROP TRIGGER dbo.trg_Employees_InsteadInsert_Limit;
GO

CREATE TRIGGER dbo.trg_Employees_InsteadInsert_Limit
ON dbo.Employees
INSTEAD OF INSERT
AS
BEGIN
    SET NOCOUNT ON;
DECLARE @CurrentSellers INT = (SELECT COUNT(*) FROM dbo.Employees WHERE Position = N'Продавець');
DECLARE @NewSellers INT = (SELECT COUNT(*) FROM inserted WHERE Position = N'Продавець');
IF(@CurrentSellers + @NewSellers) > 6
        THROW 51000, N'Неможливо додати продавця: перевищено ліміт у 6 осіб.', 1;
INSERT INTO dbo.Employees (FullName, Position, HireDate)
    SELECT FullName, Position, HireDate FROM inserted;
END;
GO
