-- Event security review 2026-11-17, finding M1: resending a verification code reset the wrong-try counter (Attempts = 0), so a signed-in participant could alternate "resend" and "verify" and guess a 6-digit code without limit.
-- Event.usp_Participant_Manage ActionId 5 (save a verification code) now keeps Attempts and CreatedAt while the current window is younger than 60 minutes; only when the window is older it starts a new one (Attempts = 0, CreatedAt = now).
-- A participant who used all tries (ActionId 6 answers -7) stays locked for the rest of the window even after asking for a new code; at most MaxAttempts guesses per participant per hour.
-- Re-runnable: the procedure is re-created with CREATE OR ALTER from the text of 092 plus the changed MERGE clause. No table change, no new ActionId, no new result code.
-- Plan: unchanged (one MERGE on the clustered key ParticipantId of Event.ParticipantCode).
-- Run ONLY against optionccom_ed, after 111 (this is the text of 111 plus the changed MERGE clause).
GO

CREATE OR ALTER PROCEDURE Event.usp_Participant_Manage
    @ActionId        int,
    @ParticipantId   int            = NULL,
    @Email           nvarchar(255)  = NULL,
    @Password        nvarchar(40)   = NULL,
    @NewPassword     nvarchar(40)   = NULL,
    @FirstName       nvarchar(50)   = NULL,
    @MiddleName      nvarchar(50)   = NULL,
    @LastName        nvarchar(50)   = NULL,
    @DateOfBirth     date           = NULL,
    @Gender          tinyint        = NULL,
    @Phone           nvarchar(20)   = NULL,
    @AddressLine1    nvarchar(100)  = NULL,
    @AddressLine2    nvarchar(100)  = NULL,
    @City            nvarchar(50)   = NULL,
    @StateId         int            = NULL,
    @ZipCode         nvarchar(10)   = NULL,
    @CountryId       int            = NULL,
    @Code            nvarchar(6)    = NULL,
    @CodeMinutes     int            = NULL,
    @MaxAttempts     int            = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @GivenPassword nvarchar(40), @PasswordEncrypted varbinary(512), @NewId int, @Hash varbinary(32), @Attempts int, @ExpiresAtUtc datetime2(0);
    SET @GivenPassword = @Password;
    SET @Email = LTRIM(RTRIM(@Email));

    IF @ActionId = 1   -- sign up
    BEGIN
        IF EXISTS (SELECT 1 FROM Event.Participant AS p WITH (UPDLOCK, HOLDLOCK) WHERE p.Email = @Email)
        BEGIN
            SELECT -1 AS Result;
            RETURN;
        END

        EXEC dbo.usp_Password_Encrypt @Password = @GivenPassword, @PasswordEncrypted = @PasswordEncrypted OUTPUT;
        BEGIN TRY
            INSERT INTO Event.Participant (Email, PasswordEncrypted, FirstName, MiddleName, LastName, DateOfBirth, Gender, Phone, AddressLine1, AddressLine2, City, StateId,
                                           ZipCode, CountryId)
            VALUES (@Email, @PasswordEncrypted, LTRIM(RTRIM(@FirstName)), NULLIF(LTRIM(RTRIM(@MiddleName)), N''), LTRIM(RTRIM(@LastName)), @DateOfBirth, @Gender,
                    LTRIM(RTRIM(@Phone)), LTRIM(RTRIM(@AddressLine1)), NULLIF(LTRIM(RTRIM(@AddressLine2)), N''), LTRIM(RTRIM(@City)), @StateId, LTRIM(RTRIM(@ZipCode)), @CountryId);
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);
        END TRY
        BEGIN CATCH
            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT -1 AS Result;
                RETURN;
            END;
            THROW;
        END CATCH

        SELECT @NewId AS Result;
    END
    ELSE IF @ActionId = 2   -- sign-in read: the account of the e-mail and whether the password matches
    BEGIN
        SELECT p.Id, p.Email, p.FirstName, p.LastName, p.IsEmailVerified, p.IsActive, dbo.fn_PasswordMatches(p.PasswordEncrypted, @GivenPassword) AS PasswordMatches
        FROM Event.Participant AS p
        WHERE p.Email = @Email;
    END
    ELSE IF @ActionId = 3   -- profile
    BEGIN
        SELECT p.Id, p.Email, p.FirstName, p.MiddleName, p.LastName, p.DateOfBirth, p.Gender, p.Phone, p.AddressLine1, p.AddressLine2, p.City, p.StateId,
               s.Name AS StateName, p.ZipCode, p.CountryId, c.Name AS CountryName, p.IsEmailVerified
        FROM Event.Participant AS p
        LEFT JOIN dbo.State AS s ON s.Id = p.StateId
        LEFT JOIN dbo.Country AS c ON c.Id = p.CountryId
        WHERE p.Id = @ParticipantId AND p.IsActive = 1;
    END
    ELSE IF @ActionId = 4   -- change password (the current password is checked here)
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Event.Participant AS p WHERE p.Id = @ParticipantId AND p.IsActive = 1)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        EXEC dbo.usp_Password_Encrypt @Password = @NewPassword, @PasswordEncrypted = @PasswordEncrypted OUTPUT;
        UPDATE p
        SET PasswordEncrypted = @PasswordEncrypted, UpdatedAt = SYSUTCDATETIME()
        FROM Event.Participant AS p
        WHERE p.Id = @ParticipantId AND p.IsActive = 1 AND dbo.fn_PasswordMatches(p.PasswordEncrypted, @GivenPassword) = 1;

        SELECT CASE WHEN @@ROWCOUNT = 1 THEN 1 ELSE -3 END AS Result;
    END
    ELSE IF @ActionId = 5   -- save a verification code (replaces the previous one)
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Event.Participant AS p WHERE p.Id = @ParticipantId AND p.IsActive = 1)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        SET @Hash = HASHBYTES('SHA2_256', CONCAT(CAST(@ParticipantId AS nvarchar(12)), N':', @Code));
        SET @ExpiresAtUtc = DATEADD(MINUTE, @CodeMinutes, SYSUTCDATETIME());
        MERGE Event.ParticipantCode WITH (HOLDLOCK) AS target
        USING (SELECT @ParticipantId AS ParticipantId) AS source ON target.ParticipantId = source.ParticipantId
        WHEN MATCHED THEN UPDATE SET CodeHash = @Hash, ExpiresAtUtc = @ExpiresAtUtc,
            Attempts = CASE WHEN target.CreatedAt <= DATEADD(MINUTE, -60, SYSUTCDATETIME()) THEN 0 ELSE target.Attempts END,
            CreatedAt = CASE WHEN target.CreatedAt <= DATEADD(MINUTE, -60, SYSUTCDATETIME()) THEN SYSUTCDATETIME() ELSE target.CreatedAt END
        WHEN NOT MATCHED THEN INSERT (ParticipantId, CodeHash, ExpiresAtUtc) VALUES (@ParticipantId, @Hash, @ExpiresAtUtc);

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 6   -- verify a code
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Event.Participant AS p WHERE p.Id = @ParticipantId AND p.IsActive = 1)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        BEGIN TRANSACTION;
        SELECT @Hash = c.CodeHash, @ExpiresAtUtc = c.ExpiresAtUtc, @Attempts = c.Attempts
        FROM Event.ParticipantCode AS c WITH (UPDLOCK)
        WHERE c.ParticipantId = @ParticipantId;

        IF @Hash IS NULL OR @ExpiresAtUtc <= SYSUTCDATETIME()
        BEGIN
            COMMIT TRANSACTION;
            SELECT -4 AS Result;
            RETURN;
        END

        IF @Attempts >= @MaxAttempts
        BEGIN
            COMMIT TRANSACTION;
            SELECT -7 AS Result;
            RETURN;
        END

        IF @Hash <> HASHBYTES('SHA2_256', CONCAT(CAST(@ParticipantId AS nvarchar(12)), N':', @Code))
        BEGIN
            UPDATE Event.ParticipantCode SET Attempts = Attempts + 1 WHERE ParticipantId = @ParticipantId;
            COMMIT TRANSACTION;
            SELECT CASE WHEN @Attempts + 1 >= @MaxAttempts THEN -7 ELSE -5 END AS Result;
            RETURN;
        END

        DELETE FROM Event.ParticipantCode WHERE ParticipantId = @ParticipantId;
        UPDATE Event.Participant SET IsEmailVerified = 1, UpdatedAt = SYSUTCDATETIME() WHERE Id = @ParticipantId;
        COMMIT TRANSACTION;
        SELECT 1 AS Result;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
