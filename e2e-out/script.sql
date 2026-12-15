/* ==============================================================
   Synchronization Script  -  Compare DB
   Generated : 2026-12-15 09:16:53
   Apply To  : runnervm97w80\LOCALDB#F5C61AB3 / CompareB
   From      : runnervm97w80\LOCALDB#F5C61AB3 / CompareA
   Objects   : 11  (2 create, 7 alter, 2 drop)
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


/* ---- Foreign key  Sales.Orders  (drop) ---- */
BEGIN TRANSACTION;
GO
ALTER TABLE [Sales].[Orders] DROP CONSTRAINT [FK_Sales_Orders_Customers];
GO
IF @@TRANCOUNT > 0 COMMIT;
GO


/* ---- 2/11  Table  Sales.Customers  (alter) ---- */
BEGIN TRANSACTION;
GO
ALTER TABLE [Sales].[Customers] DROP CONSTRAINT [CK_Customers_Balance];
ALTER TABLE [Sales].[Customers] DROP CONSTRAINT [PK_Sales_Customers];
ALTER TABLE [Sales].[Customers] ALTER COLUMN [PhoneNumber] nvarchar(20) COLLATE SQL_Latin1_General_CP1_CI_AS NULL;
ALTER TABLE [Sales].[Customers] ALTER COLUMN [Region] nvarchar(30) COLLATE Latin1_General_CI_AS NULL;
ALTER TABLE [Sales].[Customers] DROP CONSTRAINT [DF_Customers_Status];
ALTER TABLE [Sales].[Customers] ADD CONSTRAINT [DF_Customers_Status] DEFAULT ('new') FOR [Status];
ALTER TABLE [Sales].[Customers] ADD CONSTRAINT [PK_Sales_Customers] PRIMARY KEY CLUSTERED ([CustomerID] ASC);
ALTER TABLE [Sales].[Customers] ADD CONSTRAINT [CK_Customers_Balance] CHECK ([Balance]>=(0));
GO
IF @@TRANCOUNT > 0 COMMIT;
GO


/* ---- 3/11  Table  Sales.CustomerTransactions  (alter) ---- */
BEGIN TRANSACTION;
GO
ALTER TABLE [Sales].[CustomerTransactions] ALTER COLUMN [TransactionAmount] decimal(18, 2) NOT NULL;
ALTER TABLE [Sales].[CustomerTransactions] ADD [OutstandingBalance] decimal(18, 2) NOT NULL CONSTRAINT [DF_CustomerTransactions_Outstanding] DEFAULT ((0)) WITH VALUES;
CREATE NONCLUSTERED INDEX [IX_CustomerTransactions_TransactionDate] ON [Sales].[CustomerTransactions] ([TransactionDate] ASC) INCLUDE ([CustomerID], [TransactionAmount]);
GO
IF @@TRANCOUNT > 0 COMMIT;
GO


/* ---- 4/11  Table  Sales.Orders  (alter) ---- */
BEGIN TRANSACTION;
GO
ALTER TABLE [Sales].[Orders] ADD [Note] nvarchar(200) COLLATE SQL_Latin1_General_CP1_CI_AS NULL;
ALTER TABLE [Sales].[Orders] DROP COLUMN [LegacyCode];
GO
IF @@TRANCOUNT > 0 COMMIT;
GO


/* ---- Table  Sales.Orders  (alter) ---- */
BEGIN TRANSACTION;
GO
ALTER TABLE [Sales].[Orders] ADD CONSTRAINT [FK_Sales_Orders_Customers] FOREIGN KEY ([CustomerID]) REFERENCES [Sales].[Customers] ([CustomerID]) ON DELETE CASCADE;
GO
IF @@TRANCOUNT > 0 COMMIT;
GO


/* ---- 6/11  View  Website.Customers  (alter) ---- */
BEGIN TRANSACTION;
GO
CREATE OR ALTER VIEW Website.Customers AS
SELECT c.CustomerID, c.CustomerName, c.PhoneNumber
FROM Sales.Customers AS c;
GO
GO
IF @@TRANCOUNT > 0 COMMIT;
GO


/* ---- 7/11  Function  dbo.fnOrderTotal  (alter) ---- */
BEGIN TRANSACTION;
GO
CREATE OR ALTER FUNCTION dbo.fnOrderTotal (@CustomerID int) RETURNS decimal(18,2) AS
BEGIN
    RETURN (SELECT ISNULL(SUM(Amount),0) FROM Sales.Orders WHERE CustomerID = @CustomerID);
END;
GO
GO
IF @@TRANCOUNT > 0 COMMIT;
GO


/* ---- 8/11  Procedure  Legacy.usp_OldExport  (create) ---- */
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


/* ---- 9/11  Procedure  Website.GetCustomerOrders  (alter) ---- */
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


/* ---- 10/11  Trigger  Sales.trgOrdersAudit  (create) ---- */
BEGIN TRANSACTION;
GO
CREATE TRIGGER Sales.trgOrdersAudit ON Sales.Orders AFTER INSERT AS
BEGIN
    SET NOCOUNT ON;
END;
GO
GO
IF @@TRANCOUNT > 0 COMMIT;
GO


/* ---- 11/11  Sequence  dbo.OrderSeq  (alter) ---- */
BEGIN TRANSACTION;
GO
ALTER SEQUENCE [dbo].[OrderSeq] INCREMENT BY 1 MINVALUE 1 MAXVALUE 999999 NO CYCLE;
GO
IF @@TRANCOUNT > 0 COMMIT;
GO


/* ---- 12/11  Procedure  dbo.usp_Legacy  (drop) ---- */
BEGIN TRANSACTION;
GO
IF OBJECT_ID('[dbo].[usp_Legacy]', 'P') IS NOT NULL
    DROP PROCEDURE [dbo].[usp_Legacy];
GO
IF @@TRANCOUNT > 0 COMMIT;
GO


/* ---- 13/11  Table  dbo.OldTable  (drop) ---- */
BEGIN TRANSACTION;
GO
IF OBJECT_ID('[dbo].[OldTable]', 'U') IS NOT NULL
    DROP TABLE [dbo].[OldTable];
GO
IF @@TRANCOUNT > 0 COMMIT;
GO

