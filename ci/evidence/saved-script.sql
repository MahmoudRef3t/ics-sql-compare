-- ============================================================
-- ICS SQL COMPARE 3.0.6 - sync script
-- Source  : runnervmadfh8\LOCALDB#2805CC87 / CompareA
-- Target  : runnervmadfh8\LOCALDB#2805CC87 / CompareB
-- Created : 2026-12-11 10:23:13 UTC
-- Statements: 9 (3 destructive, 0 manual)
-- Review every line before running. DROP statements destroy data.
-- ============================================================
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO
BEGIN TRANSACTION;
GO

-- [1] drop constraint PK__Customer__3214EC073AFBA008 on dbo.Customers   (DESTRUCTIVE)
ALTER TABLE [dbo].[Customers] DROP CONSTRAINT [PK__Customer__3214EC073AFBA008];
GO

-- [2] drop constraint PK__Orders__3214EC0767C6487B on dbo.Orders   (DESTRUCTIVE)
ALTER TABLE [dbo].[Orders] DROP CONSTRAINT [PK__Orders__3214EC0767C6487B];
GO

-- [3] create table dbo.OldTable
CREATE TABLE [dbo].[OldTable] (
    [Id] int NOT NULL,
    CONSTRAINT [PK__OldTable__3214EC07E426EB81] PRIMARY KEY CLUSTERED ([Id] ASC)
);
GO

-- [4] add column City to dbo.Customers
ALTER TABLE [dbo].[Customers] ADD [City] nvarchar(30) NULL;
GO

-- [5] drop column Email from dbo.Customers   (DESTRUCTIVE)
ALTER TABLE [dbo].[Customers] DROP COLUMN [Email];
GO

-- [6] alter column Name to nvarchar(50)
ALTER TABLE [dbo].[Customers] ALTER COLUMN [Name] nvarchar(50) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL;
GO

-- [7] add column Total to dbo.Orders
ALTER TABLE [dbo].[Orders] ADD [Total] money NOT NULL;
GO

-- [8] add primary key PK__Customer__3214EC07B759B068 on dbo.Customers
ALTER TABLE [dbo].[Customers] ADD CONSTRAINT [PK__Customer__3214EC07B759B068] PRIMARY KEY CLUSTERED ([Id] ASC);
GO

-- [9] add primary key PK__Orders__3214EC0752D4C99E on dbo.Orders
ALTER TABLE [dbo].[Orders] ADD CONSTRAINT [PK__Orders__3214EC0752D4C99E] PRIMARY KEY CLUSTERED ([Id] ASC);
GO
COMMIT TRANSACTION;
GO
