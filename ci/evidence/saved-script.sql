-- ============================================================
-- ICS SQL COMPARE 1.0 - sync script
-- Source  : runnervm97w80\LOCALDB#B6298856 / CompareA
-- Target  : runnervm97w80\LOCALDB#B6298856 / CompareB
-- Created : 2026-12-11 08:43:39 UTC
-- Statements: 9 (3 destructive, 0 manual)
-- Review every line before running. DROP statements destroy data.
-- ============================================================
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO
BEGIN TRANSACTION;
GO

-- [1] drop constraint PK__Customer__3214EC07AA9C672A on dbo.Customers   (DESTRUCTIVE)
ALTER TABLE [dbo].[Customers] DROP CONSTRAINT [PK__Customer__3214EC07AA9C672A];
GO

-- [2] drop constraint PK__Orders__3214EC070B9AF3BE on dbo.Orders   (DESTRUCTIVE)
ALTER TABLE [dbo].[Orders] DROP CONSTRAINT [PK__Orders__3214EC070B9AF3BE];
GO

-- [4] create table dbo.OldTable
CREATE TABLE [dbo].[OldTable] (
    [Id] int NOT NULL,
    CONSTRAINT [PK__OldTable__3214EC078F451F4E] PRIMARY KEY CLUSTERED ([Id] ASC)
);
GO

-- [5] add column City to dbo.Customers
ALTER TABLE [dbo].[Customers] ADD [City] nvarchar(30) NULL;
GO

-- [6] drop column Email from dbo.Customers   (DESTRUCTIVE)
ALTER TABLE [dbo].[Customers] DROP COLUMN [Email];
GO

-- [7] alter column Name to nvarchar(50)
ALTER TABLE [dbo].[Customers] ALTER COLUMN [Name] nvarchar(50) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL;
GO

-- [8] add column Total to dbo.Orders
ALTER TABLE [dbo].[Orders] ADD [Total] money NOT NULL;
GO

-- [9] add primary key PK__Customer__3214EC07A937F633 on dbo.Customers
ALTER TABLE [dbo].[Customers] ADD CONSTRAINT [PK__Customer__3214EC07A937F633] PRIMARY KEY CLUSTERED ([Id] ASC);
GO

-- [10] add primary key PK__Orders__3214EC077BA18ACE on dbo.Orders
ALTER TABLE [dbo].[Orders] ADD CONSTRAINT [PK__Orders__3214EC077BA18ACE] PRIMARY KEY CLUSTERED ([Id] ASC);
GO
COMMIT TRANSACTION;
GO
