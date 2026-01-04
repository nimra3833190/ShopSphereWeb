-- SQL Script to update Customer table schema
-- Run this script in SQL Server Management Studio if automatic update doesn't work

USE ShopSphereDB;
GO

-- Update password column to Varchar(100)
IF EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS 
           WHERE TABLE_NAME = 'Customer' AND COLUMN_NAME = 'password' 
           AND CHARACTER_MAXIMUM_LENGTH < 100)
BEGIN
    ALTER TABLE Customer ALTER COLUMN password Varchar(100) NOT NULL;
    PRINT 'Password column updated to Varchar(100)';
END
ELSE
BEGIN
    PRINT 'Password column is already Varchar(100) or larger';
END
GO

-- Update CNPass column to Varchar(100)
IF EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS 
           WHERE TABLE_NAME = 'Customer' AND COLUMN_NAME = 'CNPass' 
           AND CHARACTER_MAXIMUM_LENGTH < 100)
BEGIN
    ALTER TABLE Customer ALTER COLUMN CNPass Varchar(100) NOT NULL;
    PRINT 'CNPass column updated to Varchar(100)';
END
ELSE
BEGIN
    PRINT 'CNPass column is already Varchar(100) or larger';
END
GO

-- Make Address column nullable
IF EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS 
           WHERE TABLE_NAME = 'Customer' AND COLUMN_NAME = 'Address' 
           AND IS_NULLABLE = 'NO')
BEGIN
    ALTER TABLE Customer ALTER COLUMN Address Varchar(50) NULL;
    PRINT 'Address column is now nullable';
END
ELSE
BEGIN
    PRINT 'Address column is already nullable';
END
GO

PRINT 'Database schema update completed!';
GO

