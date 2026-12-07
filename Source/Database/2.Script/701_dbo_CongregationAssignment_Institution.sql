-- Institutions, phase IN1 (the switch-over, items IN1-4 and IN1-5; Doc/Migration/Institution/README.md decisions IN1, IN25, IN29, IN32 and section 5.4): an assignment of a
-- congregation member points at the institution register. Kind 2 "Congregation Work" (dbo.CongregationWork) and kind 3 "Parish Institution" (Parish.Institution) become one kind
-- 2 "Institution" (dbo.Institution, any live institution of the diocese, whoever owns it); kind 3 is retired. Kinds 1, 4, 5 and 6 keep their numbers and rules.
--   dbo.CongregationAssignment.InstitutionId         int NULL, FK_CongregationAssignment_RegisterInstitution -> dbo.Institution (kind 2 only).
--   dbo.CongregationAssignment.InstitutionJobRoleId  int NULL, FK_CongregationAssignment_JobRole -> Institution.JobRole (kind 2 only: a job role of THAT institution, IN32; the
--                                                    procedures check that the role belongs to the institution). RoleId stays NOT NULL: for kind 2 the procedures derive it
--                                                    from the job role (the nearest Ministry role, script 703), so every reader that joins dbo.CongregationRole keeps working.
--   CK_CongregationAssignment_Kind                   replaced: AssignmentKind IN (1, 2, 4, 5, 6) (was BETWEEN 1 AND 6).
--   CK_CongregationAssignment_Target                 replaced: kind 2 has InstitutionId and InstitutionJobRoleId and no other target; every other kind has neither. The new CHECK
--                                                    no longer names WorkId or ParishInstitutionId, so the drop script at the end of IN1 can drop those columns.
--   IX_CongregationAssignment_InstitutionId          filtered on InstitutionId IS NOT NULL (the staff and parish views: script 712, the report: script 715, the assignment
--                                                    procedures 703 and 704), and IX_CongregationAssignment_InstitutionJobRoleId (the foreign key).
--   UX_InstitutionStaff_CongregationAssignmentId     replaced (script 622 made it unique over every live row of an assignment): now one CURRENT row per assignment
--                                                    (DateTo IS NULL), so a role or institution change can end the row and add a new one (IN29 role history).
-- Test data (owner, 2026-11-25: nothing is copied): the rows of kind 3, and the rows of kind 2 that still point at a work (no InstitutionId), are deleted, with the staff rows
-- that hang off them (dbo.InstitutionStaff.CongregationAssignmentId is the only foreign key that references dbo.CongregationAssignment). The approval columns are on the row
-- itself. A re-run deletes nothing new: every kind 2 row written by script 703 carries an InstitutionId.
-- Not touched here (the drop script at the end of IN1): WorkId, ParishInstitutionId, FK_CongregationAssignment_CongregationWork, FK_CongregationAssignment_Institution,
-- IX_CongregationAssignment_WorkId, IX_CongregationAssignment_ParishInstitutionId. Nothing reads or writes those columns after scripts 703, 704 and 703.
-- Depends on: 302_dbo_CongregationAssignment.sql, 390 / 403 (approval columns), 620_dbo_Institution.sql, 621_Institution_JobRole.sql, 622_dbo_InstitutionStaff.sql.
-- Run before 712 and 715 (they read dbo.CongregationAssignment.InstitutionId). Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
GO

IF COL_LENGTH('dbo.CongregationAssignment', 'InstitutionId') IS NULL
    ALTER TABLE dbo.CongregationAssignment ADD InstitutionId int NULL;
GO

IF COL_LENGTH('dbo.CongregationAssignment', 'InstitutionJobRoleId') IS NULL
    ALTER TABLE dbo.CongregationAssignment ADD InstitutionJobRoleId int NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_CongregationAssignment_RegisterInstitution')
    ALTER TABLE dbo.CongregationAssignment WITH CHECK ADD CONSTRAINT FK_CongregationAssignment_RegisterInstitution FOREIGN KEY (InstitutionId) REFERENCES dbo.Institution (Id);
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_CongregationAssignment_JobRole')
    ALTER TABLE dbo.CongregationAssignment WITH CHECK ADD CONSTRAINT FK_CongregationAssignment_JobRole FOREIGN KEY (InstitutionJobRoleId) REFERENCES Institution.JobRole (Id);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_CongregationAssignment_InstitutionId' AND object_id = OBJECT_ID('dbo.CongregationAssignment'))
    CREATE INDEX IX_CongregationAssignment_InstitutionId ON dbo.CongregationAssignment (InstitutionId)
        INCLUDE (MemberId, AssignmentKind, InstitutionJobRoleId, RoleId, StartDate, EndDate, ApprovalStatus, IsDeleted) WHERE InstitutionId IS NOT NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_CongregationAssignment_InstitutionJobRoleId' AND object_id = OBJECT_ID('dbo.CongregationAssignment'))
    CREATE INDEX IX_CongregationAssignment_InstitutionJobRoleId ON dbo.CongregationAssignment (InstitutionJobRoleId) WHERE InstitutionJobRoleId IS NOT NULL;
GO

-- The test rows of the retired kinds (kind 3, and kind 2 rows of the old work kind), and the staff rows that reference them.
BEGIN TRANSACTION;

DECLARE @Retired TABLE (Id int NOT NULL PRIMARY KEY);

INSERT INTO @Retired (Id)
SELECT Id FROM dbo.CongregationAssignment WHERE AssignmentKind = 3 OR (AssignmentKind = 2 AND InstitutionId IS NULL);

DELETE st FROM dbo.InstitutionStaff AS st INNER JOIN @Retired AS r ON r.Id = st.CongregationAssignmentId;
DELETE a FROM dbo.CongregationAssignment AS a INNER JOIN @Retired AS r ON r.Id = a.Id;

COMMIT TRANSACTION;
GO

-- The kinds: 3 is retired.
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_CongregationAssignment_Kind' AND definition LIKE '%BETWEEN%')
    ALTER TABLE dbo.CongregationAssignment DROP CONSTRAINT CK_CongregationAssignment_Kind;
GO

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_CongregationAssignment_Kind')
    ALTER TABLE dbo.CongregationAssignment WITH CHECK ADD CONSTRAINT CK_CongregationAssignment_Kind CHECK (AssignmentKind IN (1, 2, 4, 5, 6));
GO

-- The target columns of each kind; the old work and parish institution columns are no longer named (they are NULL on every remaining row).
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_CongregationAssignment_Target' AND definition NOT LIKE '%InstitutionJobRoleId%')
    ALTER TABLE dbo.CongregationAssignment DROP CONSTRAINT CK_CongregationAssignment_Target;
GO

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_CongregationAssignment_Target')
    ALTER TABLE dbo.CongregationAssignment WITH CHECK ADD CONSTRAINT CK_CongregationAssignment_Target CHECK (
           (AssignmentKind = 1 AND HouseId IS NOT NULL AND InstitutionId IS NULL AND InstitutionJobRoleId IS NULL AND ParishId IS NULL AND PlaceName IS NULL AND PlaceCity IS NULL AND PlaceCountryId IS NULL)
        OR (AssignmentKind = 2 AND HouseId IS NULL AND InstitutionId IS NOT NULL AND InstitutionJobRoleId IS NOT NULL AND ParishId IS NULL AND PlaceName IS NULL AND PlaceCity IS NULL AND PlaceCountryId IS NULL)
        OR (AssignmentKind = 4 AND HouseId IS NULL AND InstitutionId IS NULL AND InstitutionJobRoleId IS NULL AND ParishId IS NOT NULL AND PlaceName IS NULL AND PlaceCity IS NULL AND PlaceCountryId IS NULL)
        OR (AssignmentKind = 5 AND HouseId IS NULL AND InstitutionId IS NULL AND InstitutionJobRoleId IS NULL AND ParishId IS NULL AND PlaceName IS NOT NULL AND PlaceCountryId IS NULL)
        OR (AssignmentKind = 6 AND HouseId IS NULL AND InstitutionId IS NULL AND InstitutionJobRoleId IS NULL AND ParishId IS NULL AND PlaceName IS NOT NULL));
GO

-- One current staff row per congregation assignment (ended rows stay as the role history, IN29).
IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_InstitutionStaff_CongregationAssignmentId' AND object_id = OBJECT_ID('dbo.InstitutionStaff')
           AND filter_definition NOT LIKE '%DateTo%')
    DROP INDEX UX_InstitutionStaff_CongregationAssignmentId ON dbo.InstitutionStaff;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_InstitutionStaff_CongregationAssignmentId' AND object_id = OBJECT_ID('dbo.InstitutionStaff'))
    CREATE UNIQUE INDEX UX_InstitutionStaff_CongregationAssignmentId ON dbo.InstitutionStaff (CongregationAssignmentId) INCLUDE (InstitutionId, JobRoleId, DateFrom)
        WHERE CongregationAssignmentId IS NOT NULL AND DateTo IS NULL AND IsDeleted = 0;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_InstitutionStaff_CongregationAssignmentId' AND object_id = OBJECT_ID('dbo.InstitutionStaff'))
    CREATE INDEX IX_InstitutionStaff_CongregationAssignmentId ON dbo.InstitutionStaff (CongregationAssignmentId) WHERE CongregationAssignmentId IS NOT NULL;
GO
