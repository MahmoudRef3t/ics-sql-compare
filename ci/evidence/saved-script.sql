-- ============================================================
-- ICS COMPARE 3.0.12 - sync script
-- Source  : runnervm97w80\LOCALDB#05064A34 / CompareA
-- Target  : runnervm97w80\LOCALDB#05064A34 / CompareB
-- Created : 2026-12-11 14:22:57 UTC
-- Statements: 9 (3 destructive, 0 manual)
-- Review every line before running. DROP statements destroy data.
-- ============================================================
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO
BEGIN TRANSACTION;
GO

-- [1] drop constraint PK__Customer__3214EC07297BEA5B on dbo.Customers   (DESTRUCTIVE)
ALTER TABLE [dbo].[Customers] DROP CONSTRAINT [PK__Customer__3214EC07297BEA5B];
GO

-- [2] drop constraint PK__Orders__3214EC0730E66A09 on dbo.Orders   (DESTRUCTIVE)
ALTER TABLE [dbo].[Orders] DROP CONSTRAINT [PK__Orders__3214EC0730E66A09];
GO

-- [3] create table dbo.OldTable
CREATE TABLE [dbo].[OldTable] (
    [Id] int NOT NULL,
    CONSTRAINT [PK__OldTable__3214EC0722DA511B] PRIMARY KEY CLUSTERED ([Id] ASC)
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

-- [8] add primary key PK__Customer__3214EC0709874211 on dbo.Customers
ALTER TABLE [dbo].[Customers] ADD CONSTRAINT [PK__Customer__3214EC0709874211] PRIMARY KEY CLUSTERED ([Id] ASC);
GO

-- [9] add primary key PK__Orders__3214EC075D809AB9 on dbo.Orders
ALTER TABLE [dbo].[Orders] ADD CONSTRAINT [PK__Orders__3214EC075D809AB9] PRIMARY KEY CLUSTERED ([Id] ASC);
GO
COMMIT TRANSACTION;
GO
