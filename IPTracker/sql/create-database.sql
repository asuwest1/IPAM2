-- IP Address Tracker Database Setup Script
-- Compatible with SQL Server 2019
-- Run as sa or DBA with CREATE DATABASE permissions

USE master;
GO

IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = 'IPTracker')
BEGIN
    CREATE DATABASE IPTracker
    COLLATE SQL_Latin1_General_CP1_CI_AS;
    PRINT 'Database IPTracker created.';
END
ELSE
    PRINT 'Database IPTracker already exists.';
GO

USE IPTracker;
GO

-- The application uses EF Core migrations which will create all tables on first run.
-- Run this script to create the database, then start the application.

-- Optional: Create a dedicated SQL login for the app (not needed if using Windows Auth)
-- CREATE LOGIN iptracker_app WITH PASSWORD = 'StrongPassword123!';
-- CREATE USER iptracker_app FOR LOGIN iptracker_app;
-- ALTER ROLE db_datareader ADD MEMBER iptracker_app;
-- ALTER ROLE db_datawriter ADD MEMBER iptracker_app;
-- GRANT CREATE TABLE TO iptracker_app;
-- GRANT ALTER ON SCHEMA::dbo TO iptracker_app;
-- GO

PRINT 'Database setup complete. Start the application to apply EF Core migrations.';
GO
