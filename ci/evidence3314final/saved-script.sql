-- ============================================================
-- ICS COMPARE 3.3.14 - sync script
-- Source  : runnervm97w80\LOCALDB#2990FCA2 / Rig3314Source
-- Target  : runnervm97w80\LOCALDB#2990FCA2 / Rig3314Apply
-- Created : 2026-12-12 23:40:15 UTC
-- Statements: 5 (1 destructive, 0 manual)
-- Review every line before running. DROP statements destroy data.
-- ============================================================
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO
BEGIN TRANSACTION;
GO

-- [1] rename dbo.TargetOnlyObject to SourceOnlyObject
EXEC sp_rename N'dbo.TargetOnlyObject', N'SourceOnlyObject';
GO

-- [2] drop index IX_ProbeIndexes on dbo.ProbeIndexes   (DESTRUCTIVE)
DROP INDEX [IX_ProbeIndexes] ON [dbo].[ProbeIndexes];
GO

-- [3] alter column Name to nvarchar(80)
ALTER TABLE [dbo].[ProbeColumns] ALTER COLUMN [Name] nvarchar(80) COLLATE SQL_Latin1_General_CP1_CI_AS NULL;
GO

-- [4] create index IX_ProbeIndexes on dbo.ProbeIndexes
CREATE NONCLUSTERED INDEX [IX_ProbeIndexes] ON [dbo].[ProbeIndexes] ([Code] ASC, [State] ASC);
GO

-- [5] create or alter stored procedure dbo.ProbeProcedure
GO
CREATE OR ALTER PROCEDURE dbo.ProbeProcedure AS SELECT 11 AS Marker; -- 0123456789 0123456789 0123456789 0123456789 0123456789 0123456789 0123456789 0123456789 0123456789 0123456789 0123456789 0123456789 0123456789 0123456789 0123456789 0123456789 0123456789 0123456789 0123456789 0123456789 0123456789 0123456789 0123456789 0123456789 0123456789 0123456789 0123456789 0123456789 0123456789 0123456789 0123456789 0123456789 0123456789 0123456789 0123456789 0123456789 0123456789 0123456789 0123456789 0123456789 0123456789 0123456789 0123456789 0123456789 0123456789 FAR_RIGHT_SENTINEL
GO
COMMIT TRANSACTION;
GO
