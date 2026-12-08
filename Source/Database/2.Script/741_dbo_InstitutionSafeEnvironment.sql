-- =============================================================================================================
-- Script      : 741_dbo_InstitutionSafeEnvironment.sql
-- Database    : optionccom_parish
-- Schema      : dbo
-- Purpose     : Institutions, phase IN5 items IN5-1 / IN5-2 (Doc/Migration/Institution/README.md decisions IN11, IN29, IN30, section 5.5, section 9 item 3): the
--               safe-environment record of a staff person and its status. In dbo (IN11) because the Diocese, Parish and Congregation services read the status for their
--               safe-environment compliance report (IN5-10: the status only, never the record or its copy); written only by the Institution portal (744).
--   dbo.InstitutionSafeEnvironment   one live record per person in an institution (phase decision T3: the last background check and training; a renewal edits it and
--                                    replaces the copy; checked by 744 under UPDLOCK, HOLDLOCK, because the person spans several staff rows). StaffId is the staff row
--                                    the record was entered on; the record belongs to the person of that row (dbo.InstitutionStaff.PersonKey, decision T2), so a role
--                                    change (730 ends the row and adds a new one) keeps it. BackgroundCheckResult 1 Cleared, 2 Pending, 3 Not Cleared. The copy
--                                    (PDF, JPEG or PNG up to 5 MB) follows dbo.InstitutionDocument: server-chosen FileName, the client's OriginalFileName (shown
--                                    only), the checked ContentType and SizeBytes, all four set or all NULL.
--   dbo.fn_InstitutionSafeEnvironmentStatus(@Today)   inline table function: one row per person with a current staff row (DateTo NULL, live) in every institution:
--                                    InstitutionId, PersonKey, StaffId (the newest current row), FirstName, LastName, RecordId, BackgroundCheckResult,
--                                    TrainingCompletedOn, RenewalDueOn and Status, computed in SQL (T3):
--                                      4 Not Cleared  no record, or the check is not Cleared, or no training date;
--                                      3 Expired      RenewalDueOn before @Today;
--                                      2 Due Soon     RenewalDueOn from @Today to @Today + 90 days;
--                                      1 Compliant    otherwise (a cleared, trained person with no renewal date is Compliant).
--                                    Callers filter on InstitutionId (an inline function: the predicate is pushed into the seek of IX_InstitutionStaff_PersonKey).
--                                    Shared by 744 (Safe Environment tab), 748 (Compliance Renewals) and the owner report (IN5-10). @Today is the caller's UTC date.
--   dbo.InstitutionStaff             new index IX_InstitutionStaff_PersonKey (InstitutionId, PersonKey) INCLUDE (DateTo) WHERE IsDeleted = 0: every tracking read joins
--                                    the rows of one person (T2).
-- Indexes     : PK; IX_InstitutionSafeEnvironment_StaffId (StaffId) WHERE IsDeleted = 0 (the person's record through its rows, FK);
--               IX_InstitutionSafeEnvironment_InstitutionId (InstitutionId) INCLUDE (StaffId, RenewalDueOn) WHERE IsDeleted = 0 (FK, the Compliance Renewals list of one
--               institution); IX_InstitutionSafeEnvironment_RenewalDueOn (RenewalDueOn) INCLUDE (InstitutionId, StaffId) WHERE IsDeleted = 0 AND RenewalDueOn IS NOT NULL
--               (the daily reminder job across institutions, 749).
-- Depends on  : 620 (dbo.Institution), 622 (dbo.InstitutionStaff), 064 (Parish.Member), 072 (dbo.ReligiousPerson).
-- Re-runnable : yes (IF OBJECT_ID ... IS NULL, guarded index, CREATE OR ALTER FUNCTION). Run with sqlcmd -C -I -b.
-- Status      : written 2026-12-02, NOT applied (no database in the session).
-- =============================================================================================================

SET NOCOUNT ON;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_InstitutionStaff_PersonKey' AND object_id = OBJECT_ID(N'dbo.InstitutionStaff'))
    CREATE INDEX IX_InstitutionStaff_PersonKey ON dbo.InstitutionStaff (InstitutionId, PersonKey) INCLUDE (DateTo) WHERE IsDeleted = 0;
GO

IF OBJECT_ID(N'dbo.InstitutionSafeEnvironment', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.InstitutionSafeEnvironment
    (
        Id                    int           IDENTITY (1, 1) NOT NULL,
        InstitutionId         int           NOT NULL,
        StaffId               int           NOT NULL,
        BackgroundCheckOn     date          NULL,
        BackgroundCheckResult tinyint       NULL,
        TrainingProgram       nvarchar(200) NULL,
        TrainingCompletedOn   date          NULL,
        RenewalDueOn          date          NULL,
        Notes                 nvarchar(500) NULL,
        FileName              nvarchar(255) NULL,
        OriginalFileName      nvarchar(255) NULL,
        ContentType           nvarchar(100) NULL,
        SizeBytes             int           NULL,
        IsDeleted             bit           NOT NULL CONSTRAINT DF_InstitutionSafeEnvironment_IsDeleted DEFAULT (0),
        CreatedBy             int           NULL,
        CreatedAt             datetime2(3)  NOT NULL CONSTRAINT DF_InstitutionSafeEnvironment_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy             int           NULL,
        UpdatedAt             datetime2(3)  NULL,
        CONSTRAINT PK_InstitutionSafeEnvironment PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_InstitutionSafeEnvironment_Institution FOREIGN KEY (InstitutionId) REFERENCES dbo.Institution (Id),
        CONSTRAINT FK_InstitutionSafeEnvironment_InstitutionStaff FOREIGN KEY (StaffId) REFERENCES dbo.InstitutionStaff (Id),
        CONSTRAINT CK_InstitutionSafeEnvironment_BackgroundCheckResult CHECK (BackgroundCheckResult IS NULL OR BackgroundCheckResult IN (1, 2, 3)),
        CONSTRAINT CK_InstitutionSafeEnvironment_File CHECK ((FileName IS NULL AND OriginalFileName IS NULL AND ContentType IS NULL AND SizeBytes IS NULL)
                                                          OR (FileName IS NOT NULL AND OriginalFileName IS NOT NULL AND ContentType IS NOT NULL AND SizeBytes > 0 AND SizeBytes <= 5242880))
    );
    CREATE INDEX IX_InstitutionSafeEnvironment_StaffId ON dbo.InstitutionSafeEnvironment (StaffId) WHERE IsDeleted = 0;
    CREATE INDEX IX_InstitutionSafeEnvironment_InstitutionId ON dbo.InstitutionSafeEnvironment (InstitutionId) INCLUDE (StaffId, RenewalDueOn) WHERE IsDeleted = 0;
    CREATE INDEX IX_InstitutionSafeEnvironment_RenewalDueOn ON dbo.InstitutionSafeEnvironment (RenewalDueOn) INCLUDE (InstitutionId, StaffId)
        WHERE IsDeleted = 0 AND RenewalDueOn IS NOT NULL;
END
GO

CREATE OR ALTER FUNCTION dbo.fn_InstitutionSafeEnvironmentStatus (@Today date)
RETURNS TABLE
AS
RETURN
    WITH Person AS
    (
        SELECT s.InstitutionId, s.PersonKey, MAX(s.Id) AS StaffId
        FROM dbo.InstitutionStaff AS s
        WHERE s.IsDeleted = 0 AND s.DateTo IS NULL
        GROUP BY s.InstitutionId, s.PersonKey
    )
    SELECT p.InstitutionId, p.PersonKey, p.StaffId,
           COALESCE(s.FirstName, rp.FirstName, ud.FirstName, m.FirstName) AS FirstName,
           COALESCE(s.LastName, rp.LastName, ud.LastName, m.LastName) AS LastName,
           r.Id AS RecordId, r.BackgroundCheckResult, r.TrainingCompletedOn, r.RenewalDueOn,
           CAST(CASE WHEN r.Id IS NULL OR r.BackgroundCheckResult IS NULL OR r.BackgroundCheckResult <> 1 OR r.TrainingCompletedOn IS NULL THEN 4
                     WHEN r.RenewalDueOn < @Today THEN 3
                     WHEN r.RenewalDueOn <= DATEADD(DAY, 90, @Today) THEN 2
                     ELSE 1 END AS tinyint) AS Status
    FROM Person AS p
    INNER JOIN dbo.InstitutionStaff AS s ON s.Id = p.StaffId
    LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = s.ReligiousPersonId
    LEFT JOIN dbo.UserDetails AS ud ON ud.Id = s.UserId
    LEFT JOIN Parish.Member AS m ON m.Id = s.MemberId
    OUTER APPLY (SELECT TOP (1) e.Id, e.BackgroundCheckResult, e.TrainingCompletedOn, e.RenewalDueOn
                 FROM dbo.InstitutionStaff AS es
                 INNER JOIN dbo.InstitutionSafeEnvironment AS e ON e.StaffId = es.Id AND e.IsDeleted = 0
                 WHERE es.InstitutionId = p.InstitutionId AND es.PersonKey = p.PersonKey AND es.IsDeleted = 0
                 ORDER BY e.Id DESC) AS r;
GO
