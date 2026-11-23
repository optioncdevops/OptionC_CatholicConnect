-- Religious Congregations, phase RC7 (Doc/Migration/ReligiousCongregation/README.md section 10, decision RC19): the approval columns of the diocesan posts and the parish links
-- proposed from the Congregation portal. RC7 owns the columns (the portal writes Pending); RC8 builds the Diocese Approvals inbox on them (approve / decline with a note).
-- Columns added to dbo.CongregationAssignment and dbo.CongregationParish (all NULL, no default, so every existing row and every row the Diocese pages write keeps NULL):
--   ApprovalStatus tinyint NULL      1 Pending, 2 Approved, 3 Declined; NULL = no approval needed (residence, work, other / external, every Diocese entry). CHECK 1 to 3.
--                                    On dbo.CongregationAssignment only kinds 3 Parish Institution, 4 Parish Ministry and 5 Diocesan Institution Or Office may carry a status (CHECK).
--   ApprovalNote nvarchar(1000) NULL the diocese's note of the decision (RC8)
--   ApprovedBy int NULL              the diocese user who approved or declined (dbo.UserDetails, FK)
--   ApprovedAt datetime2 NULL        when (UTC)
-- "Current" rule (RC7): a row whose ApprovalStatus is 1 Pending or 3 Declined is not current for the Parish view (script 400) and the presence parish count (script 401);
-- ISNULL(ApprovalStatus, 2) = 2 is the "approved or no approval needed" test.
-- Indexes: IX_CongregationAssignment_Pending and IX_CongregationParish_Pending (filtered on ApprovalStatus = 1 AND IsDeleted = 0) for the RC8 inbox and the dashboard count.
-- Depends on: 302_dbo_CongregationAssignment.sql, 149_dbo_CongregationHouse.sql (dbo.CongregationParish). Safe to run more than once. Run with sqlcmd -C -I -b.

IF COL_LENGTH('dbo.CongregationAssignment', 'ApprovalStatus') IS NULL
    ALTER TABLE dbo.CongregationAssignment ADD ApprovalStatus tinyint NULL, ApprovalNote nvarchar(1000) NULL, ApprovedBy int NULL, ApprovedAt datetime2 NULL;
GO

IF COL_LENGTH('dbo.CongregationParish', 'ApprovalStatus') IS NULL
    ALTER TABLE dbo.CongregationParish ADD ApprovalStatus tinyint NULL, ApprovalNote nvarchar(1000) NULL, ApprovedBy int NULL, ApprovedAt datetime2 NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_CongregationAssignment_ApprovalStatus')
    ALTER TABLE dbo.CongregationAssignment ADD CONSTRAINT CK_CongregationAssignment_ApprovalStatus
        CHECK (ApprovalStatus IS NULL OR (ApprovalStatus BETWEEN 1 AND 3 AND AssignmentKind IN (3, 4, 5)));
GO

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_CongregationParish_ApprovalStatus')
    ALTER TABLE dbo.CongregationParish ADD CONSTRAINT CK_CongregationParish_ApprovalStatus CHECK (ApprovalStatus IS NULL OR ApprovalStatus BETWEEN 1 AND 3);
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_CongregationAssignment_ApprovedBy')
    ALTER TABLE dbo.CongregationAssignment ADD CONSTRAINT FK_CongregationAssignment_ApprovedBy FOREIGN KEY (ApprovedBy) REFERENCES dbo.UserDetails (Id);
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_CongregationParish_ApprovedBy')
    ALTER TABLE dbo.CongregationParish ADD CONSTRAINT FK_CongregationParish_ApprovedBy FOREIGN KEY (ApprovedBy) REFERENCES dbo.UserDetails (Id);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_CongregationAssignment_Pending' AND object_id = OBJECT_ID('dbo.CongregationAssignment'))
    CREATE INDEX IX_CongregationAssignment_Pending ON dbo.CongregationAssignment (MemberId) INCLUDE (AssignmentKind, StartDate) WHERE ApprovalStatus = 1 AND IsDeleted = 0;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_CongregationParish_Pending' AND object_id = OBJECT_ID('dbo.CongregationParish'))
    CREATE INDEX IX_CongregationParish_Pending ON dbo.CongregationParish (PresenceId) INCLUDE (ParishId, LinkKind, StartedOn) WHERE ApprovalStatus = 1 AND IsDeleted = 0;
GO
