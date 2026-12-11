-- ============================================================
-- ICS COMPARE 3.0.19 - sync script
-- Source  : runnervm97w80\LOCALDB#EC4145B2 / CompareA
-- Target  : runnervm97w80\LOCALDB#EC4145B2 / CompareB
-- Created : 2026-12-11 18:01:38 UTC
-- Statements: 9 (3 destructive, 0 manual)
-- Review every line before running. DROP statements destroy data.
-- ============================================================
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO
BEGIN TRANSACTION;
GO

-- [1] drop constraint PK__Customer__3214EC071BE8965B on dbo.Customers   (DESTRUCTIVE)
ALTER TABLE [dbo].[Customers] DROP CONSTRAINT [PK__Customer__3214EC071BE8965B];
GO

-- [2] drop constraint PK__Orders__3214EC07EC5DF4EB on dbo.Orders   (DESTRUCTIVE)
ALTER TABLE [dbo].[Orders] DROP CONSTRAINT [PK__Orders__3214EC07EC5DF4EB];
GO

-- [3] create table dbo.OldTable
CREATE TABLE [dbo].[OldTable] (
    [Id] int NOT NULL,
    CONSTRAINT [PK__OldTable__3214EC078610058C] PRIMARY KEY CLUSTERED ([Id] ASC)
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

-- [8] add primary key PK__Customer__3214EC07B5379E07 on dbo.Customers
ALTER TABLE [dbo].[Customers] ADD CONSTRAINT [PK__Customer__3214EC07B5379E07] PRIMARY KEY CLUSTERED ([Id] ASC);
GO

-- [9] add primary key PK__Orders__3214EC07BCDA6B3F on dbo.Orders
ALTER TABLE [dbo].[Orders] ADD CONSTRAINT [PK__Orders__3214EC07BCDA6B3F] PRIMARY KEY CLUSTERED ([Id] ASC);
GO
COMMIT TRANSACTION;
GO
