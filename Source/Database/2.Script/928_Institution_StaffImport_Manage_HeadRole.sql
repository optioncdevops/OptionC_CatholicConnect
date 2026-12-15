-- =============================================================================================================
-- Script      : 928_Institution_StaffImport_Manage_HeadRole.sql (re-creates Institution.usp_StaffImport_Manage of 829; as 829 plus the Head role finding -22)
-- Database    : optionccom_parish
-- Schema      : Institution
-- Purpose     : Institutions, phase IN3 item IN3-5 (Doc/Migration/Institution/README.md decision IN28): Institution.usp_StaffImport_Manage, the Import Staff button of the
--               Staff list. Same pattern as dbo.usp_InstitutionImport_Manage (625) and 087_Diocese_StaffImport.sql: the API reads the Excel template and checks its shape
--               (names, lengths, e-mail format, dates, the Can Sign In column, at most 1,000 rows); the rows travel as one JSON array; no staging table and no file is
--               kept. Confirm sends the file again and saves the valid rows in one transaction; Discard drops the upload (nothing to do on the server).
--               Every imported person is a person entered by the institution (dbo.InstitutionStaff with names; no picked person).
--               @Rows: JSON array of { RowNumber, FirstName, LastName, Email, Phone, RoleName, DateFrom (yyyy-MM-dd), CanSignIn (true / false) }.
--               The institution (@InstitutionId) and the caller (@UserId) come from the token.
-- ActionIds   : in order with no gap (DefaultNumber in C#):
--   1 = check (One)    Result set (RowNumber, ResultCode, Severity) of every finding; nothing is changed. Severity 1 = error (the row is not saved).
--   2 = commit (Two)   Re-checks every row, then inserts every row without an error in one transaction; inside it the duplicates against dbo.InstitutionStaff are read
--                      again WITH (UPDLOCK, HOLDLOCK), so a row another session saved meanwhile becomes a -7 finding instead of a unique violation. Result 1: the findings
--                      of the rows not saved; result 2: ImportedRows (-1: a unique violation all the same, nothing saved, the API answers a refusal, never a 500);
--                      result 3: StaffId of every imported row with Can Sign In (the API invites them after the commit, 822 action 1 with @StaffId; at most 50 per file,
--                      StaffImportLimits.MaxSignInRows, so the invitations of one request stay bounded).
-- ResultCode   : -4 the Role is not an active job role of the institution (matched by name, IN32); -7 the person (the e-mail, else the names) already holds that role here,
--                or another row of the file has the same person and role; -10 Can Sign In without an e-mail; -1 Can Sign In asked by a caller who is not the Admin;
--                -22 the Role is a Head role (category 1, script 926) that another person currently holds here, or that an earlier row of the file gives to another
--                person (one current holder per Head role; the first row of the file keeps it).
-- Unknown ActionId: THROW 50001. @Rows not a JSON array: THROW 50003.
-- Indexes     : UX_JobRole_InstitutionId_Name (role by name), UX_InstitutionStaff_Current (duplicates), UX_InstitutionUser_UserId_InstitutionId. At most 1,000 rows per call
--               (enforced by the API); every check is a seek per row. Plan check: not needed.
-- Depends on  : 621, 622, 814.
-- Re-runnable : yes (CREATE OR ALTER). Run with sqlcmd -C -I -b.
-- Status      : 829 written 2026-12-02 and applied; this script written 2026-12-15.
-- Changes in 928 (owner decision 2026-12-15, one current holder per Head role, script 926):
--   - New finding -22 in both actions; action 2 reads the current holders again WITH (UPDLOCK, HOLDLOCK) inside its transaction, so a holder saved by another
--     session since the check becomes a -22 finding (the row is skipped) instead of a unique violation of UX_StaffHeadRole.
-- Changes to this unapplied script (review, IN3):
--   - Finding 5: action 2 re-checks the duplicates against dbo.InstitutionStaff inside the transaction WITH (UPDLOCK, HOLDLOCK) (new -7 findings, those rows skipped)
--     and answers ImportedRows -1 on a unique violation (2601 / 2627) instead of raising it.
-- =============================================================================================================

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Institution.usp_StaffImport_Manage
    @ActionId      int,
    @InstitutionId int,
    @UserId        int,
    @Rows          nvarchar(max) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId NOT IN (1, 2)
        THROW 50001, N'Unknown ActionId.', 1;

    IF @Rows IS NULL OR ISJSON(@Rows) = 0 OR LEFT(LTRIM(@Rows), 1) <> N'['
        THROW 50003, N'Rows must be a JSON array.', 1;

    DECLARE @CallerIsAdmin bit = CASE WHEN EXISTS (SELECT 1 FROM Institution.InstitutionUser
                                                   WHERE UserId = @UserId AND InstitutionId = @InstitutionId AND IsActive = 1 AND PortalRole = 1) THEN 1 ELSE 0 END;

    DECLARE @Row TABLE
    (
        RowNumber int           NOT NULL PRIMARY KEY,
        FirstName nvarchar(100) NOT NULL,
        LastName  nvarchar(100) NOT NULL,
        Email     nvarchar(255) NULL,
        Phone     nvarchar(20)  NULL,
        RoleName  nvarchar(100) NULL,
        JobRoleId int           NULL,
        DateFrom  date          NOT NULL,
        CanSignIn bit           NOT NULL,
        PersonKey nvarchar(260) NULL
    );

    INSERT INTO @Row (RowNumber, FirstName, LastName, Email, Phone, RoleName, DateFrom, CanSignIn)
    SELECT j.RowNumber, LTRIM(RTRIM(j.FirstName)), LTRIM(RTRIM(j.LastName)), NULLIF(LTRIM(RTRIM(j.Email)), N''), NULLIF(LTRIM(RTRIM(j.Phone)), N''),
           NULLIF(LTRIM(RTRIM(j.RoleName)), N''), j.DateFrom, ISNULL(j.CanSignIn, 0)
    FROM OPENJSON(@Rows) WITH (RowNumber int, FirstName nvarchar(100), LastName nvarchar(100), Email nvarchar(255), Phone nvarchar(20), RoleName nvarchar(100),
                               DateFrom date, CanSignIn bit) AS j
    WHERE j.RowNumber IS NOT NULL AND NULLIF(LTRIM(RTRIM(j.FirstName)), N'') IS NOT NULL AND NULLIF(LTRIM(RTRIM(j.LastName)), N'') IS NOT NULL AND j.DateFrom IS NOT NULL;

    -- The job role by name among the active roles of the institution, and the person key of dbo.InstitutionStaff.PersonKey (622) for an entered person.
    UPDATE r
    SET JobRoleId = (SELECT jr.Id FROM Institution.JobRole AS jr WHERE jr.InstitutionId = @InstitutionId AND jr.Name = r.RoleName AND jr.IsDeleted = 0 AND jr.IsActive = 1),
        PersonKey = CASE WHEN r.Email IS NOT NULL THEN N'E' + LOWER(r.Email) ELSE N'N' + LOWER(CONCAT(r.FirstName, N' ', r.LastName)) END
    FROM @Row AS r;

    DECLARE @Finding TABLE (RowNumber int NOT NULL, ResultCode int NOT NULL, Severity tinyint NOT NULL, PRIMARY KEY (RowNumber, ResultCode));

    INSERT INTO @Finding (RowNumber, ResultCode, Severity)
    SELECT RowNumber, -4, 1 FROM @Row WHERE JobRoleId IS NULL
    UNION ALL SELECT RowNumber, -10, 1 FROM @Row WHERE CanSignIn = 1 AND Email IS NULL
    UNION ALL SELECT RowNumber, -1, 1 FROM @Row WHERE CanSignIn = 1 AND @CallerIsAdmin = 0
    UNION ALL SELECT r.RowNumber, -7, 1 FROM @Row AS r
              WHERE r.JobRoleId IS NOT NULL
                AND (EXISTS (SELECT 1 FROM dbo.InstitutionStaff AS s
                             WHERE s.InstitutionId = @InstitutionId AND s.PersonKey = r.PersonKey AND s.JobRoleId = r.JobRoleId AND s.DateTo IS NULL AND s.IsDeleted = 0)
                     OR EXISTS (SELECT 1 FROM @Row AS o WHERE o.PersonKey = r.PersonKey AND o.JobRoleId = r.JobRoleId AND o.RowNumber <> r.RowNumber))
    UNION ALL SELECT r.RowNumber, -22, 1 FROM @Row AS r
              INNER JOIN Institution.JobRole AS jr ON jr.Id = r.JobRoleId AND jr.RoleCategoryId = 1
              WHERE EXISTS (SELECT 1 FROM dbo.InstitutionStaff AS s
                            WHERE s.InstitutionId = @InstitutionId AND s.JobRoleId = r.JobRoleId AND s.DateTo IS NULL AND s.IsDeleted = 0 AND s.PersonKey <> r.PersonKey)
                 OR EXISTS (SELECT 1 FROM @Row AS o WHERE o.JobRoleId = r.JobRoleId AND o.PersonKey <> r.PersonKey AND o.RowNumber < r.RowNumber);

    IF @ActionId = 1        -- check
    BEGIN
        SELECT RowNumber, ResultCode, Severity FROM @Finding ORDER BY RowNumber, ResultCode;
        RETURN;
    END

    -- 2 = commit: every row without an error, in one transaction.
    DECLARE @Map TABLE (RowNumber int NOT NULL PRIMARY KEY, StaffId int NOT NULL, CanSignIn bit NOT NULL);

    BEGIN TRY
        BEGIN TRANSACTION;

        -- The duplicates again, under lock: a current row of the same person and role saved by another session since the check above.
        INSERT INTO @Finding (RowNumber, ResultCode, Severity)
        SELECT r.RowNumber, -7, 1
        FROM @Row AS r
        WHERE r.JobRoleId IS NOT NULL
          AND NOT EXISTS (SELECT 1 FROM @Finding AS f WHERE f.RowNumber = r.RowNumber AND f.ResultCode = -7)
          AND EXISTS (SELECT 1 FROM dbo.InstitutionStaff AS s WITH (UPDLOCK, HOLDLOCK)
                      WHERE s.InstitutionId = @InstitutionId AND s.PersonKey = r.PersonKey AND s.JobRoleId = r.JobRoleId AND s.DateTo IS NULL AND s.IsDeleted = 0);

        -- The current holder of a Head role again, under lock: one saved by another session since the check above (-22, the row is skipped).
        INSERT INTO @Finding (RowNumber, ResultCode, Severity)
        SELECT r.RowNumber, -22, 1
        FROM @Row AS r
        INNER JOIN Institution.JobRole AS jr ON jr.Id = r.JobRoleId AND jr.RoleCategoryId = 1
        WHERE NOT EXISTS (SELECT 1 FROM @Finding AS f WHERE f.RowNumber = r.RowNumber AND f.ResultCode = -22)
          AND EXISTS (SELECT 1 FROM dbo.InstitutionStaff AS s WITH (UPDLOCK, HOLDLOCK)
                      WHERE s.InstitutionId = @InstitutionId AND s.JobRoleId = r.JobRoleId AND s.DateTo IS NULL AND s.IsDeleted = 0 AND s.PersonKey <> r.PersonKey);

        MERGE dbo.InstitutionStaff AS target
        USING (SELECT r.RowNumber, r.FirstName, r.LastName, r.Email, r.Phone, r.JobRoleId, r.DateFrom, r.CanSignIn
               FROM @Row AS r
               WHERE NOT EXISTS (SELECT 1 FROM @Finding AS f WHERE f.RowNumber = r.RowNumber AND f.Severity = 1)) AS source
        ON 1 = 0
        WHEN NOT MATCHED BY TARGET THEN
            INSERT (InstitutionId, FirstName, LastName, Email, Phone, JobRoleId, DateFrom, IsActive, CreatedBy)
            VALUES (@InstitutionId, source.FirstName, source.LastName, source.Email, source.Phone, source.JobRoleId, source.DateFrom, 1, @UserId)
        OUTPUT source.RowNumber, inserted.Id, source.CanSignIn INTO @Map (RowNumber, StaffId, CanSignIn);

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        IF ERROR_NUMBER() IN (2601, 2627)
        BEGIN
            SELECT RowNumber, ResultCode, Severity FROM @Finding WHERE Severity = 1 ORDER BY RowNumber, ResultCode;
            SELECT -1 AS ImportedRows;
            SELECT CAST(NULL AS int) AS StaffId WHERE 1 = 0;
            RETURN;
        END;

        THROW;
    END CATCH

    SELECT RowNumber, ResultCode, Severity FROM @Finding WHERE Severity = 1 ORDER BY RowNumber, ResultCode;

    SELECT COUNT(1) AS ImportedRows FROM @Map;

    SELECT StaffId FROM @Map WHERE CanSignIn = 1 ORDER BY RowNumber;
END
GO
