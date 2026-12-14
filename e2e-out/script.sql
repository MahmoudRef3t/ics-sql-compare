/* ==============================================================
   Synchronization Script  -  Compare DB
   Generated : 2026-12-14 21:58:53
   Apply To  : runnervm97w80\LOCALDB#F27A1863 / CompareB
   From      : runnervm97w80\LOCALDB#F27A1863 / CompareA
   Objects   : 6  (1 create, 3 alter, 2 drop)
   ============================================================== */

USE [CompareB];
GO
SET ANSI_NULLS ON;
GO
SET QUOTED_IDENTIFIER ON;
GO
SET XACT_ABORT ON;
GO

IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = 'Legacy')
    EXEC('CREATE SCHEMA [Legacy]');
GO


/* ---- 1/6  Table  Sales.CustomerTransactions  (alter) ---- */
BEGIN TRANSACTION;
GO
ALTER TABLE [Sales].[CustomerTransactions] DROP CONSTRAINT [CK_CustomerTransactions_Amount];
ALTER TABLE [Sales].[CustomerTransactions] ALTER COLUMN [TransactionAmount] decimal(18, 2) NOT NULL;
ALTER TABLE [Sales].[CustomerTransactions] ADD [OutstandingBalance] decimal(18, 2) NOT NULL CONSTRAINT [DF_CustomerTransactions_Outstanding] DEFAULT ((0)) WITH VALUES;
ALTER TABLE [Sales].[CustomerTransactions] ADD CONSTRAINT [CK_CustomerTransactions_Amount] CHECK ([TransactionAmount]>(0));
CREATE NONCLUSTERED INDEX [IX_CustomerTransactions_TransactionDate] ON [Sales].[CustomerTransactions] ([TransactionDate] ASC) INCLUDE ([CustomerID], [TransactionAmount]);
GO
IF @@TRANCOUNT > 0 COMMIT;
GO


/* ---- 2/6  View  Website.Customers  (alter) ---- */
BEGIN TRANSACTION;
GO
CREATE OR ALTER VIEW Website.Customers AS
SELECT c.CustomerID, c.CustomerName, c.PhoneNumber
FROM Sales.Customers AS c;
GO
GO
IF @@TRANCOUNT > 0 COMMIT;
GO


/* ---- 3/6  Procedure  Legacy.usp_OldExport  (create) ---- */
BEGIN TRANSACTION;
GO
CREATE PROCEDURE Legacy.usp_OldExport AS
BEGIN
    SELECT COUNT(*) AS Total FROM Sales.Orders;
END;
GO
GO
IF @@TRANCOUNT > 0 COMMIT;
GO


/* ---- 4/6  Procedure  Website.GetCustomerOrders  (alter) ---- */
BEGIN TRANSACTION;
GO
CREATE OR ALTER PROCEDURE Website.GetCustomerOrders @CustomerID int AS
BEGIN
    SET NOCOUNT ON;
    SELECT o.OrderID, o.OrderDate, o.Amount
    FROM Sales.Orders AS o
    WHERE o.CustomerID = @CustomerID
    ORDER BY o.OrderDate DESC;
END;
GO
GO
IF @@TRANCOUNT > 0 COMMIT;
GO


/* ---- 5/6  Procedure  dbo.usp_Legacy  (drop) ---- */
BEGIN TRANSACTION;
GO
IF OBJECT_ID('[dbo].[usp_Legacy]', 'P') IS NOT NULL
    DROP PROCEDURE [dbo].[usp_Legacy];
GO
IF @@TRANCOUNT > 0 COMMIT;
GO


/* ---- 6/6  Table  dbo.OldTable  (drop) ---- */
BEGIN TRANSACTION;
GO
IF OBJECT_ID('[dbo].[OldTable]', 'U') IS NOT NULL
    DROP TABLE [dbo].[OldTable];
GO
IF @@TRANCOUNT > 0 COMMIT;
GO

