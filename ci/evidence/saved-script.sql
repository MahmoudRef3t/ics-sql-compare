-- ============================================================
-- ICS COMPARE 3.0.29 - sync script
-- Source  : runnervm97w80\LOCALDB#42AAE1BB / CompareA
-- Target  : runnervm97w80\LOCALDB#42AAE1BB / CompareB
-- Created : 2026-12-11 23:51:27 UTC
-- Statements: 65 (5 destructive, 0 manual)
-- Review every line before running. DROP statements destroy data.
-- ============================================================
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO
BEGIN TRANSACTION;
GO

-- [1] drop constraint PK__Customer__3214EC075355F519 on dbo.Customers   (DESTRUCTIVE)
ALTER TABLE [dbo].[Customers] DROP CONSTRAINT [PK__Customer__3214EC075355F519];
GO

-- [2] drop constraint PK__Orders__3214EC0744B96EBE on dbo.Orders   (DESTRUCTIVE)
ALTER TABLE [dbo].[Orders] DROP CONSTRAINT [PK__Orders__3214EC0744B96EBE];
GO

-- [3] drop constraint PK__Wide__3214EC07E7AFB07E on dbo.Wide   (DESTRUCTIVE)
ALTER TABLE [dbo].[Wide] DROP CONSTRAINT [PK__Wide__3214EC07E7AFB07E];
GO

-- [4] create table dbo.OldTable
CREATE TABLE [dbo].[OldTable] (
    [Id] int NOT NULL,
    CONSTRAINT [PK__OldTable__3214EC07C95F21BF] PRIMARY KEY CLUSTERED ([Id] ASC)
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

-- [25] alter column c16 to int
ALTER TABLE [dbo].[Wide] ALTER COLUMN [c16] int NULL;
GO

-- [26] alter column c17 to int
ALTER TABLE [dbo].[Wide] ALTER COLUMN [c17] int NULL;
GO

-- [27] alter column c18 to int
ALTER TABLE [dbo].[Wide] ALTER COLUMN [c18] int NULL;
GO

-- [28] alter column c19 to int
ALTER TABLE [dbo].[Wide] ALTER COLUMN [c19] int NULL;
GO

-- [29] alter column c20 to int
ALTER TABLE [dbo].[Wide] ALTER COLUMN [c20] int NULL;
GO

-- [30] alter column c21 to int
ALTER TABLE [dbo].[Wide] ALTER COLUMN [c21] int NULL;
GO

-- [31] alter column c22 to int
ALTER TABLE [dbo].[Wide] ALTER COLUMN [c22] int NULL;
GO

-- [32] alter column c23 to int
ALTER TABLE [dbo].[Wide] ALTER COLUMN [c23] int NULL;
GO

-- [33] alter column c24 to int
ALTER TABLE [dbo].[Wide] ALTER COLUMN [c24] int NULL;
GO

-- [34] alter column c25 to int
ALTER TABLE [dbo].[Wide] ALTER COLUMN [c25] int NULL;
GO

-- [35] alter column c26 to int
ALTER TABLE [dbo].[Wide] ALTER COLUMN [c26] int NULL;
GO

-- [36] alter column c27 to int
ALTER TABLE [dbo].[Wide] ALTER COLUMN [c27] int NULL;
GO

-- [37] alter column c28 to int
ALTER TABLE [dbo].[Wide] ALTER COLUMN [c28] int NULL;
GO

-- [38] alter column c29 to int
ALTER TABLE [dbo].[Wide] ALTER COLUMN [c29] int NULL;
GO

-- [39] alter column c30 to int
ALTER TABLE [dbo].[Wide] ALTER COLUMN [c30] int NULL;
GO

-- [40] alter column c31 to int
ALTER TABLE [dbo].[Wide] ALTER COLUMN [c31] int NULL;
GO

-- [41] alter column c32 to int
ALTER TABLE [dbo].[Wide] ALTER COLUMN [c32] int NULL;
GO

-- [42] alter column c33 to int
ALTER TABLE [dbo].[Wide] ALTER COLUMN [c33] int NULL;
GO

-- [43] alter column c34 to int
ALTER TABLE [dbo].[Wide] ALTER COLUMN [c34] int NULL;
GO

-- [44] alter column c35 to int
ALTER TABLE [dbo].[Wide] ALTER COLUMN [c35] int NULL;
GO

-- [45] alter column c36 to int
ALTER TABLE [dbo].[Wide] ALTER COLUMN [c36] int NULL;
GO

-- [46] alter column c37 to int
ALTER TABLE [dbo].[Wide] ALTER COLUMN [c37] int NULL;
GO

-- [47] alter column c38 to int
ALTER TABLE [dbo].[Wide] ALTER COLUMN [c38] int NULL;
GO

-- [48] alter column c39 to int
ALTER TABLE [dbo].[Wide] ALTER COLUMN [c39] int NULL;
GO

-- [49] alter column c40 to int
ALTER TABLE [dbo].[Wide] ALTER COLUMN [c40] int NULL;
GO

-- [50] alter column c41 to int
ALTER TABLE [dbo].[Wide] ALTER COLUMN [c41] int NULL;
GO

-- [51] alter column c42 to int
ALTER TABLE [dbo].[Wide] ALTER COLUMN [c42] int NULL;
GO

-- [52] alter column c43 to int
ALTER TABLE [dbo].[Wide] ALTER COLUMN [c43] int NULL;
GO

-- [53] alter column c44 to int
ALTER TABLE [dbo].[Wide] ALTER COLUMN [c44] int NULL;
GO

-- [54] alter column c45 to int
ALTER TABLE [dbo].[Wide] ALTER COLUMN [c45] int NULL;
GO

-- [55] alter column c46 to int
ALTER TABLE [dbo].[Wide] ALTER COLUMN [c46] int NULL;
GO

-- [56] alter column c47 to int
ALTER TABLE [dbo].[Wide] ALTER COLUMN [c47] int NULL;
GO

-- [57] alter column c48 to int
ALTER TABLE [dbo].[Wide] ALTER COLUMN [c48] int NULL;
GO

-- [58] alter column c49 to int
ALTER TABLE [dbo].[Wide] ALTER COLUMN [c49] int NULL;
GO

-- [59] alter column c50 to int
ALTER TABLE [dbo].[Wide] ALTER COLUMN [c50] int NULL;
GO

-- [60] alter column c51 to int
ALTER TABLE [dbo].[Wide] ALTER COLUMN [c51] int NULL;
GO

-- [61] alter column c52 to int
ALTER TABLE [dbo].[Wide] ALTER COLUMN [c52] int NULL;
GO

-- [62] alter column c53 to int
ALTER TABLE [dbo].[Wide] ALTER COLUMN [c53] int NULL;
GO

-- [63] add primary key PK__Customer__3214EC0724ABF98A on dbo.Customers
ALTER TABLE [dbo].[Customers] ADD CONSTRAINT [PK__Customer__3214EC0724ABF98A] PRIMARY KEY CLUSTERED ([Id] ASC);
GO

-- [64] add primary key PK__Orders__3214EC0717B3D135 on dbo.Orders
ALTER TABLE [dbo].[Orders] ADD CONSTRAINT [PK__Orders__3214EC0717B3D135] PRIMARY KEY CLUSTERED ([Id] ASC);
GO

-- [65] add primary key PK__Wide__3214EC07363F733D on dbo.Wide
ALTER TABLE [dbo].[Wide] ADD CONSTRAINT [PK__Wide__3214EC07363F733D] PRIMARY KEY CLUSTERED ([Id] ASC);
GO
COMMIT TRANSACTION;
GO
