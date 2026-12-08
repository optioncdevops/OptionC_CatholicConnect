-- 705_JobPortal_Resume_Manage.sql
-- Job Portal, phase JP3 seeker profile (2026-12-04, .claude/phases/JobPortal/phase-3-seeker-profile/PHASE.md D3-7; README JP-D11, JP-D21): My Résumés.
--
-- JobPortal.usp_Resume_Manage, @ActionId in ascending order with no gap, the default meanings of rule 0.25 (1 insert, 2 update, 3 delete, 4 get by id, 5 list)
-- and one feature-specific action. Every action is scoped to the account (JobPortal.Resume.AccountId = @AccountId) and starts with JobPortal.fn_SeekerAccount
-- (704): not a current Job Seeker = -2 (the reads return empty result sets). A résumé of another account answers -1 (not found), never its data.
--   1 (DefaultNumber.One)    insert: @Name (1 to 100), @FileName (the server-chosen stored name, 1 to 100), @FileType ('pdf', 'doc', 'docx'), @SizeBytes (1 to
--                            5,242,880). The count of 5 is checked inside the transaction after a lock on the account row (UPDLOCK, HOLDLOCK on PK_Account), so two
--                            uploads at once cannot make a sixth (D3-7, no race); the first résumé of the account becomes the default. Result the new id, or -3
--                            a value breaks a rule, -5 the account already has 5
--   2 (DefaultNumber.Two)    rename: @Id, @Name (1 to 100). Result 1, -1 not the account's, -3 the name breaks a rule
--   3 (DefaultNumber.Three)  delete: @Id. Result 1 with OldFileName (the stored name, for the API to remove the file after the commit), -1 not the account's. When the
--                            default is deleted, the newest remaining résumé (UploadedAt, then Id) becomes the default, in the same transaction
--   4 (DefaultNumber.Four)   get one: @Id -> Id, Name, FileName, FileType (the download; no row = not found or not the account's)
--   5 (DefaultNumber.Five)   list: Id, Name, FileType, SizeBytes, IsDefault, UploadedAt, the default first, then the newest. Bounded and tiny (at most 5 rows of one
--                            account, rule 0.28.2): the whole list, no paging
--   6 (DefaultNumber.Six)    set the default: @Id. Result 1, -1 not the account's. One UPDATE turns the old default off and the new one on (UX_Resume_Default is
--                            checked at the end of the statement), under the account lock
--   any other value: THROW 50001.
-- Result codes (JobPortal Infrastructure enum SeekerStatus): a positive id or 1 done, -1 not found, -2 not a current Job Seeker, -3 a value breaks a rule, -5 the
-- account already has 5 résumés. A refusal inside the transaction COMMITs its own empty transaction and never ROLLBACKs (safe under INSERT ... EXEC, Msg 3915).
-- The API stores the file before action 1 and removes it again when the result is not an id (the JP1a file order); it removes the file of action 3 only after
-- the commit. Stored names never leave the API (action 5 does not return them).
-- Indexes relied on: PK_Account (the lock), PK_Resume (actions 2, 3, 4, 6 by id, then the account is compared), IX_Resume_AccountId (the list, the count, the
-- newest remaining; covering), UX_Resume_Default (one default per account). No list beyond 5 rows of one account: the 100,000-row check does not apply.
-- Depends on: 703_JobPortal_SeekerProfile_Tables.sql, 704_JobPortal_Profile_Manage.sql (fn_SeekerAccount).
-- Check: Source/Tests/Database/JobPortal/phase-3-seeker-profile/db-test-705-resume.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

CREATE OR ALTER PROCEDURE JobPortal.usp_Resume_Manage
    @ActionId  int,
    @AccountId int,
    @Id        int           = NULL,
    @Name      nvarchar(max) = NULL,
    @FileName  nvarchar(100) = NULL,
    @FileType  varchar(4)    = NULL,
    @SizeBytes int           = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @SeekerId int, @Locked int, @NewId int, @WasDefault bit, @OldFile nvarchar(100),
            @ResumesMax int = 5,                 -- API ResumeLimits.ResumesMax
            @MaxBytes int = 5242880,             -- API ResumeLimits.MaxBytes (5 MB)
            @Ws nvarchar(4) = NCHAR(9) + NCHAR(10) + NCHAR(13) + N' ',
            @Now datetime2(3) = SYSUTCDATETIME();
    SELECT @SeekerId = AccountId FROM JobPortal.fn_SeekerAccount(@AccountId);
    SET @Name = NULLIF(TRIM(@Ws FROM @Name), N'');

    IF @ActionId IN (1, 2, 3, 6) AND @SeekerId IS NULL
    BEGIN
        SELECT -2 AS Result, CAST(NULL AS nvarchar(100)) AS OldFileName;
        RETURN;
    END

    IF @ActionId = 1        -- insert, at most 5 per account
    BEGIN
        IF @Name IS NULL OR LEN(@Name) > 100 OR NULLIF(@FileName, N'') IS NULL OR ISNULL(@FileType, '') NOT IN ('pdf', 'doc', 'docx')
           OR @SizeBytes IS NULL OR @SizeBytes NOT BETWEEN 1 AND @MaxBytes
        BEGIN
            SELECT -3 AS Result, CAST(NULL AS nvarchar(100)) AS OldFileName;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;
            SELECT @Locked = Id FROM JobPortal.Account WITH (UPDLOCK, HOLDLOCK) WHERE Id = @SeekerId;        -- one résumé write of an account at a time
            IF (SELECT COUNT(1) FROM JobPortal.Resume WHERE AccountId = @SeekerId) >= @ResumesMax
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written: ending the own transaction leaves a caller's transaction intact
                SELECT -5 AS Result, CAST(NULL AS nvarchar(100)) AS OldFileName;
                RETURN;
            END

            INSERT INTO JobPortal.Resume (AccountId, Name, FileName, FileType, SizeBytes, IsDefault, UploadedAt)
            VALUES (@SeekerId, @Name, @FileName, @FileType, @SizeBytes,
                    CASE WHEN EXISTS (SELECT 1 FROM JobPortal.Resume WHERE AccountId = @SeekerId AND IsDefault = 1) THEN 0 ELSE 1 END, @Now);
            SET @NewId = SCOPE_IDENTITY();
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT @NewId AS Result, CAST(NULL AS nvarchar(100)) AS OldFileName;
    END
    ELSE IF @ActionId = 2        -- rename
    BEGIN
        IF @Name IS NULL OR LEN(@Name) > 100
        BEGIN
            SELECT -3 AS Result, CAST(NULL AS nvarchar(100)) AS OldFileName;
            RETURN;
        END

        UPDATE JobPortal.Resume SET Name = @Name, UpdatedAt = @Now WHERE Id = @Id AND AccountId = @SeekerId;
        SELECT CASE WHEN @@ROWCOUNT = 1 THEN 1 ELSE -1 END AS Result, CAST(NULL AS nvarchar(100)) AS OldFileName;
    END
    ELSE IF @ActionId = 3        -- delete; the newest remaining becomes the default when the default goes
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            SELECT @Locked = Id FROM JobPortal.Account WITH (UPDLOCK, HOLDLOCK) WHERE Id = @SeekerId;
            SELECT @OldFile = FileName, @WasDefault = IsDefault FROM JobPortal.Resume WHERE Id = @Id AND AccountId = @SeekerId;
            IF @OldFile IS NULL
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written
                SELECT -1 AS Result, CAST(NULL AS nvarchar(100)) AS OldFileName;
                RETURN;
            END

            DELETE FROM JobPortal.Resume WHERE Id = @Id AND AccountId = @SeekerId;
            IF @WasDefault = 1
                WITH Newest AS
                (
                    SELECT TOP (1) r.IsDefault, r.UpdatedAt FROM JobPortal.Resume AS r WHERE r.AccountId = @SeekerId ORDER BY r.UploadedAt DESC, r.Id DESC
                )
                UPDATE Newest SET IsDefault = 1, UpdatedAt = @Now;
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result, @OldFile AS OldFileName;
    END
    ELSE IF @ActionId = 4        -- one résumé of the account, for the download
    BEGIN
        SELECT r.Id, r.Name, r.FileName, r.FileType FROM JobPortal.Resume AS r WHERE r.Id = @Id AND r.AccountId = @SeekerId;
    END
    ELSE IF @ActionId = 5        -- the list (at most 5 rows)
    BEGIN
        SELECT r.Id, r.Name, r.FileType, r.SizeBytes, r.IsDefault, r.UploadedAt
        FROM JobPortal.Resume AS r
        WHERE r.AccountId = @SeekerId
        ORDER BY r.IsDefault DESC, r.UploadedAt DESC, r.Id DESC;
    END
    ELSE IF @ActionId = 6        -- set the default
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            SELECT @Locked = Id FROM JobPortal.Account WITH (UPDLOCK, HOLDLOCK) WHERE Id = @SeekerId;
            IF NOT EXISTS (SELECT 1 FROM JobPortal.Resume WHERE Id = @Id AND AccountId = @SeekerId)
            BEGIN
                COMMIT TRANSACTION;        -- nothing was written
                SELECT -1 AS Result, CAST(NULL AS nvarchar(100)) AS OldFileName;
                RETURN;
            END

            UPDATE JobPortal.Resume
            SET IsDefault = CASE WHEN Id = @Id THEN 1 ELSE 0 END, UpdatedAt = @Now
            WHERE AccountId = @SeekerId AND (IsDefault = 1 OR Id = @Id);
            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result, CAST(NULL AS nvarchar(100)) AS OldFileName;
    END
    ELSE
        THROW 50001, N'JobPortal.usp_Resume_Manage: unknown @ActionId.', 1;
END
GO
