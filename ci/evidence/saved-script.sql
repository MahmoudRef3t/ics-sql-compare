-- ============================================================
-- ICS COMPARE 3.0.24 - sync script
-- Source  : runnervm97w80\LOCALDB#3E1FAD21 / CompareA
-- Target  : runnervm97w80\LOCALDB#3E1FAD21 / CompareB
-- Created : 2026-12-11 21:13:19 UTC
-- Statements: 27 (5 destructive, 0 manual)
-- Review every line before running. DROP statements destroy data.
-- ============================================================
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO
BEGIN TRANSACTION;
GO

-- [1] drop constraint PK__Customer__3214EC07F6648B9C on dbo.Customers   (DESTRUCTIVE)
ALTER TABLE [dbo].[Customers] DROP CONSTRAINT [PK__Customer__3214EC07F6648B9C];
GO

-- [2] drop constraint PK__Orders__3214EC07C4275F0C on dbo.Orders   (DESTRUCTIVE)
ALTER TABLE [dbo].[Orders] DROP CONSTRAINT [PK__Orders__3214EC07C4275F0C];
GO

-- [3] drop constraint PK__Wide__3214EC07E90EE2A7 on dbo.Wide   (DESTRUCTIVE)
ALTER TABLE [dbo].[Wide] DROP CONSTRAINT [PK__Wide__3214EC07E90EE2A7];
GO

-- [4] create table dbo.OldTable
CREATE TABLE [dbo].[OldTable] (
    [Id] int NOT NULL,
    CONSTRAINT [PK__OldTable__3214EC074A4F8702] PRIMARY KEY CLUSTERED ([Id] ASC)
);
GO

-- [5] alter column City to nvarchar(30)
ALTER TABLE [dbo].[Customers] ALTER COLUMN [City] nvarchar(30) COLLATE SQL_Latin1_General_CP1_CI_AS NULL;
GO

-- [6] drop column Email from dbo.Customers   (DESTRUCTIVE)
ALTER TABLE [dbo].[Customers] DROP COLUMN [Email];
GO

-- [7] alter column Name to nvarchar(50)
ALTER TABLE [dbo].[Customers] ALTER COLUMN [Name] nvarchar(50) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL;
GO

-- [8] drop column Phone from dbo.Customers   (DESTRUCTIVE)
ALTER TABLE [dbo].[Customers] DROP COLUMN [Phone];
GO

-- [9] add column Total to dbo.Orders
ALTER TABLE [dbo].[Orders] ADD [Total] money NOT NULL;
GO

-- [10] alter column c01 to int
ALTER TABLE [dbo].[Wide] ALTER COLUMN [c01] int NULL;
GO

-- [11] alter column c02 to int
ALTER TABLE [dbo].[Wide] ALTER COLUMN [c02] int NULL;
GO

-- [12] alter column c03 to int
ALTER TABLE [dbo].[Wide] ALTER COLUMN [c03] int NULL;
GO

-- [13] alter column c04 to int
ALTER TABLE [dbo].[Wide] ALTER COLUMN [c04] int NULL;
GO

-- [14] alter column c05 to int
ALTER TABLE [dbo].[Wide] ALTER COLUMN [c05] int NULL;
GO

-- [15] alter column c06 to int
ALTER TABLE [dbo].[Wide] ALTER COLUMN [c06] int NULL;
GO

-- [16] alter column c07 to int
ALTER TABLE [dbo].[Wide] ALTER COLUMN [c07] int NULL;
GO

-- [17] alter column c08 to int
ALTER TABLE [dbo].[Wide] ALTER COLUMN [c08] int NULL;
GO

-- [18] alter column c09 to int
ALTER TABLE [dbo].[Wide] ALTER COLUMN [c09] int NULL;
GO

-- [19] alter column c10 to int
ALTER TABLE [dbo].[Wide] ALTER COLUMN [c10] int NULL;
GO

-- [20] alter column c11 to int
ALTER TABLE [dbo].[Wide] ALTER COLUMN [c11] int NULL;
GO

-- [21] alter column c12 to int
ALTER TABLE [dbo].[Wide] ALTER COLUMN [c12] int NULL;
GO

-- [22] alter column c13 to int
ALTER TABLE [dbo].[Wide] ALTER COLUMN [c13] int NULL;
GO

-- [23] alter column c14 to int
ALTER TABLE [dbo].[Wide] ALTER COLUMN [c14] int NULL;
GO

-- [24] alter column c15 to int
ALTER TABLE [dbo].[Wide] ALTER COLUMN [c15] int NULL;
GO

-- [25] add primary key PK__Customer__3214EC07594B6455 on dbo.Customers
ALTER TABLE [dbo].[Customers] ADD CONSTRAINT [PK__Customer__3214EC07594B6455] PRIMARY KEY CLUSTERED ([Id] ASC);
GO

-- [26] add primary key PK__Orders__3214EC078CB4F072 on dbo.Orders
ALTER TABLE [dbo].[Orders] ADD CONSTRAINT [PK__Orders__3214EC078CB4F072] PRIMARY KEY CLUSTERED ([Id] ASC);
GO

-- [27] add primary key PK__Wide__3214EC07DCE4E2AF on dbo.Wide
ALTER TABLE [dbo].[Wide] ADD CONSTRAINT [PK__Wide__3214EC07DCE4E2AF] PRIMARY KEY CLUSTERED ([Id] ASC);
GO
COMMIT TRANSACTION;
GO
