-- =============================================================================================================
-- Script      : 743_Institution_SafeEnvironment_Manage.sql
-- Database    : optionccom_parish
-- Schema      : Institution
-- Purpose     : Institutions, phase IN5 item IN5-2 (Doc/Migration/Institution/README.md decisions IN29, IN30, section 5.5; phase decisions T2, T3, T6):
--               Institution.usp_SafeEnvironment_Manage, the Safe Environment tab of Staff Details (feature 11) on dbo.InstitutionSafeEnvironment (740).
--               The institution (@InstitutionId) and the caller (@UserId) come from the token (UserContextData), never from the request; a staff row or record of another
--               institution answers 0 (not found). @StaffId is any live staff row of the person here (current or past); the record belongs to the person (PersonKey), so
--               every row of the person finds it. One live record per person (T3): a second insert answers -2 (checked inside the transaction under UPDLOCK, HOLDLOCK).
--               The copy is stored by the API under a server-chosen name below the service's Doc_BasePath (PDF, JPEG or PNG up to 5 MB, checked by the API and by
--               CK_InstitutionSafeEnvironment_File); a replaced or removed copy and the copy of a deleted record are answered (FileName) for the API to delete.
--               The status of action 4 is the rule of dbo.fn_InstitutionSafeEnvironmentStatus (740) applied to the person whether current or not (the function lists current
--               persons only); keep the two CASE expressions equal.
-- ActionIds   : in order with no gap (DefaultNumber in C#). There is no list action: the institution-wide view of the dates is the Compliance Renewals list (747).
--   1 = insert (One)       @StaffId, BackgroundCheckOn, BackgroundCheckResult (1 Cleared, 2 Pending, 3 Not Cleared), TrainingProgram, TrainingCompletedOn, RenewalDueOn,
--                          Notes and the copy (FileName, OriginalFileName, ContentType, SizeBytes, or none). CreatedBy = @UserId.
--                          Result: the new Id; 0 the staff row is not found here; -2 the person already has a record; -7 RenewalDueOn before TrainingCompletedOn.
--   2 = update (Two)       @Id and the same fields; a new copy (@FileName given) replaces the old one, @RemoveFile = 1 clears it, otherwise it is kept. UpdatedBy = @UserId.
--                          One row: Result (1 done, 0 not found, -7) and FileName (the replaced or removed copy, or NULL).
--   3 = delete (Three)     @Id: soft delete. One row: Result (1, 0) and FileName (the copy, or NULL).
--   4 = get (Four)         @StaffId: one row for the person (none when the staff row is not found here): Id (NULL when no record yet), the fields, OriginalFileName,
--                          ContentType, SizeBytes (no stored name), UpdatedAt (the last change: UpdatedAt, else CreatedAt), Status (1 Compliant, 2 Due Soon, 3 Expired,
--                          4 Not Cleared), IsCurrent (the person has a current staff row here).
--   5 = file (Five)        @Id: one row FileName, OriginalFileName, ContentType of the record's copy; none when not found or without a copy.
--   Any other @ActionId: THROW 50001.
-- Indexes     : PK_InstitutionStaff, IX_InstitutionStaff_PersonKey (740), IX_InstitutionSafeEnvironment_StaffId, PK_InstitutionSafeEnvironment. A person has one record
--               and a few staff rows: every action is a handful of seeks.
-- Depends on  : 622, 738.
-- Re-runnable : yes (CREATE OR ALTER). Run with sqlcmd -C -I -b.
-- Status      : written 2026-12-02, NOT applied (no database in the session).
-- =============================================================================================================

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Institution.usp_SafeEnvironment_Manage
    @ActionId              int,
    @InstitutionId         int,
    @UserId                int           = NULL,
    @Id                    int           = NULL,
    @StaffId               int           = NULL,
    @BackgroundCheckOn     date          = NULL,
    @BackgroundCheckResult tinyint       = NULL,
    @TrainingProgram       nvarchar(200) = NULL,
    @TrainingCompletedOn   date          = NULL,
    @RenewalDueOn          date          = NULL,
    @Notes                 nvarchar(500) = NULL,
    @FileName              nvarchar(255) = NULL,
    @OriginalFileName      nvarchar(255) = NULL,
    @ContentType           nvarchar(100) = NULL,
    @SizeBytes             int           = NULL,
    @RemoveFile            bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Today date = CAST(SYSUTCDATETIME() AS date);
    DECLARE @Key nvarchar(260);

    IF @ActionId IN (1, 2) AND @RenewalDueOn IS NOT NULL AND @TrainingCompletedOn IS NOT NULL AND @RenewalDueOn < @TrainingCompletedOn
    BEGIN
        IF @ActionId = 1
            SELECT -7 AS Result;
        ELSE
            SELECT -7 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
        RETURN;
    END

    IF @ActionId = 1        -- insert
    BEGIN
        SELECT @Key = PersonKey FROM dbo.InstitutionStaff WHERE Id = @StaffId AND InstitutionId = @InstitutionId AND IsDeleted = 0;
        IF @Key IS NULL
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            IF EXISTS (SELECT 1
                       FROM dbo.InstitutionStaff AS es WITH (UPDLOCK, HOLDLOCK)
                       INNER JOIN dbo.InstitutionSafeEnvironment AS e WITH (UPDLOCK, HOLDLOCK) ON e.StaffId = es.Id AND e.IsDeleted = 0
                       WHERE es.InstitutionId = @InstitutionId AND es.PersonKey = @Key AND es.IsDeleted = 0)
            BEGIN
                COMMIT TRANSACTION;     -- nothing was written
                SELECT -2 AS Result;
                RETURN;
            END

            INSERT INTO dbo.InstitutionSafeEnvironment (InstitutionId, StaffId, BackgroundCheckOn, BackgroundCheckResult, TrainingProgram, TrainingCompletedOn, RenewalDueOn,
                                                        Notes, FileName, OriginalFileName, ContentType, SizeBytes, CreatedBy)
            VALUES (@InstitutionId, @StaffId, @BackgroundCheckOn, @BackgroundCheckResult, NULLIF(LTRIM(RTRIM(@TrainingProgram)), N''), @TrainingCompletedOn, @RenewalDueOn,
                    NULLIF(LTRIM(RTRIM(@Notes)), N''), @FileName, @OriginalFileName, @ContentType, @SizeBytes, @UserId);

            DECLARE @NewId int = CAST(SCOPE_IDENTITY() AS int);
            COMMIT TRANSACTION;
            SELECT @NewId AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- update; the replaced or removed copy is answered
    BEGIN
        DECLARE @Old TABLE (FileName nvarchar(255) NULL);

        UPDATE dbo.InstitutionSafeEnvironment
        SET BackgroundCheckOn = @BackgroundCheckOn, BackgroundCheckResult = @BackgroundCheckResult, TrainingProgram = NULLIF(LTRIM(RTRIM(@TrainingProgram)), N''),
            TrainingCompletedOn = @TrainingCompletedOn, RenewalDueOn = @RenewalDueOn, Notes = NULLIF(LTRIM(RTRIM(@Notes)), N''),
            FileName = CASE WHEN @FileName IS NOT NULL THEN @FileName WHEN @RemoveFile = 1 THEN NULL ELSE FileName END,
            OriginalFileName = CASE WHEN @FileName IS NOT NULL THEN @OriginalFileName WHEN @RemoveFile = 1 THEN NULL ELSE OriginalFileName END,
            ContentType = CASE WHEN @FileName IS NOT NULL THEN @ContentType WHEN @RemoveFile = 1 THEN NULL ELSE ContentType END,
            SizeBytes = CASE WHEN @FileName IS NOT NULL THEN @SizeBytes WHEN @RemoveFile = 1 THEN NULL ELSE SizeBytes END,
            UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
        OUTPUT CASE WHEN @FileName IS NOT NULL OR @RemoveFile = 1 THEN deleted.FileName END INTO @Old (FileName)
        WHERE Id = @Id AND InstitutionId = @InstitutionId AND IsDeleted = 0;

        IF NOT EXISTS (SELECT 1 FROM @Old)
            SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
        ELSE
            SELECT 1 AS Result, FileName FROM @Old;
    END
    ELSE IF @ActionId = 3   -- delete (soft); the copy is answered for the API to remove
    BEGIN
        DECLARE @Deleted TABLE (FileName nvarchar(255) NULL);

        UPDATE dbo.InstitutionSafeEnvironment
        SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
        OUTPUT inserted.FileName INTO @Deleted (FileName)
        WHERE Id = @Id AND InstitutionId = @InstitutionId AND IsDeleted = 0;

        IF NOT EXISTS (SELECT 1 FROM @Deleted)
            SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
        ELSE
            SELECT 1 AS Result, FileName FROM @Deleted;
    END
    ELSE IF @ActionId = 4   -- get the person's record and status
    BEGIN
        SELECT @Key = PersonKey FROM dbo.InstitutionStaff WHERE Id = @StaffId AND InstitutionId = @InstitutionId AND IsDeleted = 0;

        SELECT TOP (1) e.Id, e.BackgroundCheckOn, e.BackgroundCheckResult, e.TrainingProgram, e.TrainingCompletedOn, e.RenewalDueOn, e.Notes,
               e.OriginalFileName, e.ContentType, e.SizeBytes, ISNULL(e.UpdatedAt, e.CreatedAt) AS UpdatedAt,
               CAST(CASE WHEN e.Id IS NULL OR e.BackgroundCheckResult IS NULL OR e.BackgroundCheckResult <> 1 OR e.TrainingCompletedOn IS NULL THEN 4
                         WHEN e.RenewalDueOn < @Today THEN 3
                         WHEN e.RenewalDueOn <= DATEADD(DAY, 90, @Today) THEN 2
                         ELSE 1 END AS tinyint) AS Status,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.InstitutionStaff AS c
                                      WHERE c.InstitutionId = @InstitutionId AND c.PersonKey = @Key AND c.IsDeleted = 0 AND c.DateTo IS NULL) THEN 1 ELSE 0 END AS bit) AS IsCurrent
        FROM (SELECT 1 AS One) AS d
        LEFT JOIN (dbo.InstitutionStaff AS es
                   INNER JOIN dbo.InstitutionSafeEnvironment AS e ON e.StaffId = es.Id AND e.IsDeleted = 0)
               ON es.InstitutionId = @InstitutionId AND es.PersonKey = @Key AND es.IsDeleted = 0
        WHERE @Key IS NOT NULL
        ORDER BY e.Id DESC;
    END
    ELSE IF @ActionId = 5   -- the copy of one record
    BEGIN
        SELECT FileName, OriginalFileName, ContentType
        FROM dbo.InstitutionSafeEnvironment
        WHERE Id = @Id AND InstitutionId = @InstitutionId AND IsDeleted = 0 AND FileName IS NOT NULL;
    END
    ELSE
        THROW 50001, N'Unknown ActionId.', 1;
END
GO
