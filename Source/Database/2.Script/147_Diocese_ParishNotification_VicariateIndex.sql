-- Index for the foreign key FK_ParishNotification_Vicariate of Diocese.ParishNotification (script 146), backend rule 0.28.7 "every foreign-key
-- column gets an index" (standards review of Diocese phase 11, 2026-11-19). It serves a delete or key change of a dbo.Vicariate row (the check of
-- the referencing rows seeks instead of scanning) and a later filter by vicariate. Filtered on VicariateId IS NOT NULL: only scope 2 rows carry one.
-- No procedure, no list changed: no plan check. Depends on 146. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ParishNotification_VicariateId' AND object_id = OBJECT_ID(N'Diocese.ParishNotification'))
    CREATE INDEX IX_ParishNotification_VicariateId ON Diocese.ParishNotification (VicariateId) WHERE VicariateId IS NOT NULL;
GO
