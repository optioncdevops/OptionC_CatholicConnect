-- =============================================================================================================
-- Script      : 931_Parish_SignInThrottle.sql
-- Database    : optionccom_parish
-- Schema      : Parish
-- Purpose     : The sign-in attempt limit (QA DEF-070): repeated wrong passwords were not limited. This script counts them per typed e-mail address and locks the address for a while.
-- Objects     : Parish.SignInThrottle (EmailKey PK, FailedCount, WindowStartedAt, LockedUntil): one row per e-mail address that failed a sign-in. The key is the typed address
--               trimmed and in lower case, so an unknown address is counted as well and the answer never tells whether an account exists. A successful sign-in removes
--               the row, and every counted attempt removes up to 500 rows of other addresses that are older than a day.
--               Parish.usp_SignInThrottle_Manage, selected by @ActionId (DefaultNumber One to Three), no gap:
--                 1 attempt  counts one sign-in BEFORE its password is checked and returns LockSeconds: 0 = go on, otherwise the seconds the address is still locked. The attempt that
--                            reaches @MaxFailures inside the window may still go on, and locks the address for @LockMinutes at once, so many sign-ins sent at the same moment
--                            never get more than @MaxFailures passwords checked. An attempt during a lock does not extend it; after a lock the count starts again.
--                 2 read     returns LockSeconds without counting (asked after a wrong password, so the last attempt already answers the lock).
--                 3 clear    deletes the row (after a successful sign-in). Returns Result 1.
--               The limits are passed by the API (AuthenticationLimits), so the rule is written once, there.
-- Indexes     : PK_SignInThrottle (every action), IX_SignInThrottle_WindowStartedAt (the clean-up).
-- Deploy      : run BEFORE the Parish API that uses it is deployed; without the procedure that API answers every sign-in with an internal error.
-- Depends on  : 001_dbo_Schemas.sql
-- Re-runnable : yes (the table and index are created once, CREATE OR ALTER replaces the procedure). Run with sqlcmd -C -I -b.
-- =============================================================================================================

SET NOCOUNT ON;
GO

IF OBJECT_ID(N'Parish.SignInThrottle', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.SignInThrottle
    (
        EmailKey        nvarchar(255) NOT NULL,
        FailedCount     int           NOT NULL CONSTRAINT DF_SignInThrottle_FailedCount DEFAULT (0),
        WindowStartedAt datetime2(0)  NOT NULL,
        LockedUntil     datetime2(0)  NULL,
        CONSTRAINT PK_SignInThrottle PRIMARY KEY CLUSTERED (EmailKey)
    );
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.SignInThrottle') AND name = N'IX_SignInThrottle_WindowStartedAt')
    CREATE INDEX IX_SignInThrottle_WindowStartedAt ON Parish.SignInThrottle (WindowStartedAt);
GO

CREATE OR ALTER PROCEDURE Parish.usp_SignInThrottle_Manage
    @ActionId      int,
    @Email         nvarchar(255),
    @MaxFailures   int = 5,
    @WindowMinutes int = 15,
    @LockMinutes   int = 15
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Key nvarchar(255) = LOWER(LTRIM(RTRIM(@Email)));
    DECLARE @Now datetime2(0) = SYSUTCDATETIME();

    IF @ActionId = 1        -- one attempt, before the password is checked
    BEGIN
        DELETE TOP (500) FROM Parish.SignInThrottle WHERE WindowStartedAt < DATEADD(DAY, -1, @Now) AND EmailKey <> @Key;

        DECLARE @LockSeconds int = 0;
        BEGIN TRY
            BEGIN TRANSACTION;

            -- The row is locked first, so attempts at the same moment are counted one after the other.
            DECLARE @Count int, @Started datetime2(0), @LockedUntil datetime2(0);
            SELECT @Count = t.FailedCount, @Started = t.WindowStartedAt, @LockedUntil = t.LockedUntil
            FROM Parish.SignInThrottle AS t WITH (UPDLOCK, HOLDLOCK)
            WHERE t.EmailKey = @Key;

            IF @Count IS NULL
            BEGIN
                INSERT INTO Parish.SignInThrottle (EmailKey, FailedCount, WindowStartedAt, LockedUntil)
                VALUES (@Key, 1, @Now, CASE WHEN 1 >= @MaxFailures THEN DATEADD(MINUTE, @LockMinutes, @Now) END);
            END
            ELSE IF @LockedUntil > @Now
                SET @LockSeconds = DATEDIFF(SECOND, @Now, @LockedUntil);
            ELSE
            BEGIN
                -- A finished lock or an old window starts the count again.
                IF @LockedUntil IS NOT NULL OR @Started < DATEADD(MINUTE, -@WindowMinutes, @Now)
                    SELECT @Count = 0, @Started = @Now;

                SET @Count += 1;
                UPDATE Parish.SignInThrottle
                SET FailedCount = @Count, WindowStartedAt = @Started, LockedUntil = CASE WHEN @Count >= @MaxFailures THEN DATEADD(MINUTE, @LockMinutes, @Now) END
                WHERE EmailKey = @Key;
            END;

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH;

        SELECT @LockSeconds AS LockSeconds;
    END
    ELSE IF @ActionId = 2   -- read
    BEGIN
        SELECT ISNULL((SELECT DATEDIFF(SECOND, @Now, t.LockedUntil) FROM Parish.SignInThrottle AS t WHERE t.EmailKey = @Key AND t.LockedUntil > @Now), 0) AS LockSeconds;
    END
    ELSE IF @ActionId = 3   -- clear
    BEGIN
        DELETE FROM Parish.SignInThrottle WHERE EmailKey = @Key;
        SELECT CAST(1 AS int) AS Result;
    END
    ELSE
        THROW 50001, N'Unknown @ActionId.', 1;
END;
GO
