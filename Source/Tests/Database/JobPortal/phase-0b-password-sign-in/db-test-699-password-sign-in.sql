-- SUPERSEDED by db-test-701-review-fixes.sql: script 701 changed the contract this file checks (usp_Authentication_SignIn returns Outcome and UserId; a new reset
-- token no longer cancels the earlier ones), so K1 and K9 fail after 701. Kept as the record of the 699 run (TEST.md of JP0b); do not run it after 701.
-- Database test of script 699 (JobPortal.usp_Authentication_SignIn, JobPortal.usp_PasswordReset_Manage 1 and 2), phase JP0b. Fictional users only (e-mails at
-- example.invalid). Not one outer transaction: written when usp_PasswordReset_Manage 2 rolled back its own transaction on a refused token, which would end an outer
-- one (script 700 made it commit an empty transaction instead; the test still makes and removes its own rows). The rows are created by the test and removed at the end, also after a failure (the CATCH cleans up, then re-raises).
-- Each case prints PASS or raises an error naming the case (sqlcmd -b then exits 1). The last part times both procedures against 100,000 rows (removed afterwards).
-- Run after script 699: sqlcmd -S <server> -d <database> -C -I -b -i db-test-699-password-sign-in.sql (the password in SQLCMDPASSWORD).
SET NOCOUNT ON;

DECLARE @parish int, @diocese int;
SELECT TOP (1) @parish = p.Id, @diocese = p.DioceseId FROM dbo.Parish AS p WHERE p.IsDeleted = 0 ORDER BY p.Id;
IF @parish IS NULL THROW 50100, 'Setup: no parish.', 1;

DECLARE @pw varbinary(512), @user int, @locked int;
DECLARE @o TABLE (Outcome int);
DECLARE @u TABLE (UserId int, FirstName nvarchar(100), Email nvarchar(255));
DECLARE @rows TABLE (RowsAffected int);
DECLARE @outcome int, @n int, @i int, @t0 datetime2(7), @ms int;
DECLARE @tokenA char(64) = REPLICATE('a', 64), @tokenB char(64) = REPLICATE('b', 64), @tokenC char(64) = REPLICATE('c', 64), @tokenD char(64) = REPLICATE('d', 64);
DECLARE @hashUser char(64) = LOWER(CONVERT(char(64), HASHBYTES('SHA2_256', N'jp0b-user@example.invalid'), 2));
DECLARE @hashUnknown char(64) = LOWER(CONVERT(char(64), HASHBYTES('SHA2_256', N'jp0b-nobody@example.invalid'), 2));
DECLARE @hashLocked char(64) = LOWER(CONVERT(char(64), HASHBYTES('SHA2_256', N'jp0b-locked@example.invalid'), 2));
CREATE TABLE #plan (EmailHash char(64) NOT NULL PRIMARY KEY);   -- the fictional e-mail hashes of the plan check, joined by the clean-up

BEGIN TRY
    EXEC dbo.usp_Password_Encrypt @Password = N'Right#Pass1', @PasswordEncrypted = @pw OUTPUT;
    INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, IsDeleted)
    VALUES (@diocese, @parish, N'jp0b-user@example.invalid', @pw, N'Test', N'User', 7, 1, 0, 0);
    SET @user = SCOPE_IDENTITY();
    INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, IsDeleted)
    VALUES (@diocese, @parish, N'jp0b-locked@example.invalid', @pw, N'Test', N'Locked', 7, 1, 1, 0);
    SET @locked = SCOPE_IDENTITY();

    -- K1 the right password answers 1 and leaves no throttle row.
    INSERT INTO @o EXEC JobPortal.usp_Authentication_SignIn @Email = N'jp0b-user@example.invalid', @Password = N'Right#Pass1';
    SELECT @outcome = Outcome FROM @o; DELETE FROM @o;
    IF @outcome <> 1 OR EXISTS (SELECT 1 FROM JobPortal.SignInThrottle WHERE EmailHash = @hashUser) THROW 50101, 'K1 the right password did not answer 1.', 1;
    PRINT 'K1 PASS';

    -- K2 a wrong password answers 0 and counts one failure; the e-mail is matched without case or outer spaces in the hash.
    INSERT INTO @o EXEC JobPortal.usp_Authentication_SignIn @Email = N' JP0B-User@example.invalid ', @Password = N'Wrong#Pass1';
    SELECT @outcome = Outcome FROM @o; DELETE FROM @o;
    IF @outcome <> 0 OR NOT EXISTS (SELECT 1 FROM JobPortal.SignInThrottle WHERE EmailHash = @hashUser AND FailedCount = 1) THROW 50102, 'K2 a wrong password was not counted.', 1;
    PRINT 'K2 PASS';

    -- K3 the right password after a failure answers 1 and clears the count.
    INSERT INTO @o EXEC JobPortal.usp_Authentication_SignIn @Email = N'jp0b-user@example.invalid', @Password = N'Right#Pass1';
    SELECT @outcome = Outcome FROM @o; DELETE FROM @o;
    IF @outcome <> 1 OR EXISTS (SELECT 1 FROM JobPortal.SignInThrottle WHERE EmailHash = @hashUser) THROW 50103, 'K3 the count was not cleared.', 1;
    PRINT 'K3 PASS';

    -- K4 the fifth wrong password answers -1 (locked); then even the right password answers -1.
    SET @i = 1;
    WHILE @i <= 5
    BEGIN
        INSERT INTO @o EXEC JobPortal.usp_Authentication_SignIn @Email = N'jp0b-user@example.invalid', @Password = N'Wrong#Pass1';
        SELECT @outcome = Outcome FROM @o; DELETE FROM @o;
        IF (@i < 5 AND @outcome <> 0) OR (@i = 5 AND @outcome <> -1) THROW 50104, 'K4 the lockout did not start at the fifth failure.', 1;
        SET @i += 1;
    END;
    INSERT INTO @o EXEC JobPortal.usp_Authentication_SignIn @Email = N'jp0b-user@example.invalid', @Password = N'Right#Pass1';
    SELECT @outcome = Outcome FROM @o; DELETE FROM @o;
    IF @outcome <> -1 THROW 50105, 'K4 a locked e-mail accepted the right password.', 1;
    PRINT 'K4 PASS';

    -- K5 the lock ends after @LockMinutes: moved into the past, the right password answers 1.
    UPDATE JobPortal.SignInThrottle SET LockedUntil = DATEADD(MINUTE, -1, SYSUTCDATETIME()), WindowStartedAt = DATEADD(MINUTE, -16, SYSUTCDATETIME()) WHERE EmailHash = @hashUser;
    INSERT INTO @o EXEC JobPortal.usp_Authentication_SignIn @Email = N'jp0b-user@example.invalid', @Password = N'Right#Pass1';
    SELECT @outcome = Outcome FROM @o; DELETE FROM @o;
    IF @outcome <> 1 THROW 50106, 'K5 the lock did not end.', 1;
    PRINT 'K5 PASS';

    -- K6 an unknown e-mail answers 0 and is locked after five failures, like a known one.
    SET @i = 1;
    WHILE @i <= 5
    BEGIN
        INSERT INTO @o EXEC JobPortal.usp_Authentication_SignIn @Email = N'jp0b-nobody@example.invalid', @Password = N'Wrong#Pass1';
        SELECT @outcome = Outcome FROM @o; DELETE FROM @o;
        IF (@i < 5 AND @outcome <> 0) OR (@i = 5 AND @outcome <> -1) THROW 50107, 'K6 an unknown e-mail was not counted like a known one.', 1;
        SET @i += 1;
    END;
    PRINT 'K6 PASS';

    -- K7 a locked dbo.UserDetails user (IsLocked = 1) with the right password answers 0.
    INSERT INTO @o EXEC JobPortal.usp_Authentication_SignIn @Email = N'jp0b-locked@example.invalid', @Password = N'Right#Pass1';
    SELECT @outcome = Outcome FROM @o; DELETE FROM @o;
    IF @outcome <> 0 THROW 50108, 'K7 a locked user signed in.', 1;
    PRINT 'K7 PASS';

    -- K8 a reset token for a live user returns the user; for an unknown or locked user no row.
    INSERT INTO @u EXEC JobPortal.usp_PasswordReset_Manage @ActionId = 1, @Email = N'jp0b-user@example.invalid', @TokenHash = @tokenA;
    IF NOT EXISTS (SELECT 1 FROM @u WHERE UserId = @user) THROW 50109, 'K8 no token for a live user.', 1;
    DELETE FROM @u;
    INSERT INTO @u EXEC JobPortal.usp_PasswordReset_Manage @ActionId = 1, @Email = N'jp0b-nobody@example.invalid', @TokenHash = @tokenD;
    INSERT INTO @u EXEC JobPortal.usp_PasswordReset_Manage @ActionId = 1, @Email = N'jp0b-locked@example.invalid', @TokenHash = @tokenD;
    IF EXISTS (SELECT 1 FROM @u) OR EXISTS (SELECT 1 FROM JobPortal.PasswordReset WHERE TokenHash = @tokenD) THROW 50110, 'K8 a token was made for an unknown or locked user.', 1;
    PRINT 'K8 PASS';

    -- K9 a second token marks the first used; the fourth request within the window makes nothing.
    INSERT INTO @u EXEC JobPortal.usp_PasswordReset_Manage @ActionId = 1, @Email = N'jp0b-user@example.invalid', @TokenHash = @tokenB;
    IF NOT EXISTS (SELECT 1 FROM JobPortal.PasswordReset WHERE TokenHash = @tokenA AND UsedAt IS NOT NULL) THROW 50111, 'K9 the earlier token stayed usable.', 1;
    INSERT INTO @u EXEC JobPortal.usp_PasswordReset_Manage @ActionId = 1, @Email = N'jp0b-user@example.invalid', @TokenHash = @tokenC;
    DELETE FROM @u;
    INSERT INTO @u EXEC JobPortal.usp_PasswordReset_Manage @ActionId = 1, @Email = N'jp0b-user@example.invalid', @TokenHash = @tokenD;
    IF EXISTS (SELECT 1 FROM @u) OR EXISTS (SELECT 1 FROM JobPortal.PasswordReset WHERE TokenHash = @tokenD) THROW 50112, 'K9 the request limit was not applied.', 1;
    PRINT 'K9 PASS';

    -- K10 the used token A is refused (0).
    INSERT INTO @rows EXEC JobPortal.usp_PasswordReset_Manage @ActionId = 2, @TokenHash = @tokenA, @NewPassword = N'New#Pass22';
    SELECT @n = RowsAffected FROM @rows; DELETE FROM @rows;
    IF @n <> 0 THROW 50113, 'K10 a used token was accepted.', 1;
    PRINT 'K10 PASS';

    -- K11 an expired token is refused (0).
    UPDATE JobPortal.PasswordReset SET ExpiresAt = DATEADD(MINUTE, -1, SYSUTCDATETIME()) WHERE TokenHash = @tokenC;
    INSERT INTO @rows EXEC JobPortal.usp_PasswordReset_Manage @ActionId = 2, @TokenHash = @tokenC, @NewPassword = N'New#Pass22';
    SELECT @n = RowsAffected FROM @rows; DELETE FROM @rows;
    IF @n <> 0 THROW 50114, 'K11 an expired token was accepted.', 1;
    PRINT 'K11 PASS';

    -- K12 a fresh token (the request window moved back), the e-mail locked, then a reset: 1, the new password matches, the lock is removed, the old password fails.
    UPDATE JobPortal.PasswordReset SET CreatedAt = DATEADD(HOUR, -2, CreatedAt) WHERE UserId = @user;
    INSERT INTO @u EXEC JobPortal.usp_PasswordReset_Manage @ActionId = 1, @Email = N'jp0b-user@example.invalid', @TokenHash = @tokenD;
    DELETE FROM @u;
    SET @i = 1;
    WHILE @i <= 5
    BEGIN
        INSERT INTO @o EXEC JobPortal.usp_Authentication_SignIn @Email = N'jp0b-user@example.invalid', @Password = N'Wrong#Pass1';
        DELETE FROM @o;
        SET @i += 1;
    END;
    INSERT INTO @rows EXEC JobPortal.usp_PasswordReset_Manage @ActionId = 2, @TokenHash = @tokenD, @NewPassword = N'New#Pass22';
    SELECT @n = RowsAffected FROM @rows; DELETE FROM @rows;
    IF @n <> 1 THROW 50115, 'K12 a live token was refused.', 1;
    IF (SELECT dbo.fn_PasswordMatches(PasswordEncrypted, N'New#Pass22') FROM dbo.UserDetails WHERE Id = @user) <> 1 THROW 50116, 'K12 the password was not replaced.', 1;
    IF EXISTS (SELECT 1 FROM JobPortal.SignInThrottle WHERE EmailHash = @hashUser) THROW 50117, 'K12 the lockout was not removed.', 1;
    INSERT INTO @o EXEC JobPortal.usp_Authentication_SignIn @Email = N'jp0b-user@example.invalid', @Password = N'New#Pass22';
    SELECT @outcome = Outcome FROM @o; DELETE FROM @o;
    IF @outcome <> 1 THROW 50118, 'K12 the new password did not sign in.', 1;
    INSERT INTO @o EXEC JobPortal.usp_Authentication_SignIn @Email = N'jp0b-user@example.invalid', @Password = N'Right#Pass1';
    SELECT @outcome = Outcome FROM @o; DELETE FROM @o;
    IF @outcome <> 0 THROW 50119, 'K12 the old password still signed in.', 1;
    PRINT 'K12 PASS';

    -- K13 the same token works once.
    INSERT INTO @rows EXEC JobPortal.usp_PasswordReset_Manage @ActionId = 2, @TokenHash = @tokenD, @NewPassword = N'Other#Pass3';
    SELECT @n = RowsAffected FROM @rows; DELETE FROM @rows;
    IF @n <> 0 THROW 50120, 'K13 a token worked twice.', 1;
    PRINT 'K13 PASS';

    -- K14 an unknown ActionId ends in THROW 50001.
    BEGIN TRY
        EXEC JobPortal.usp_PasswordReset_Manage @ActionId = 99;
        THROW 50121, 'K14 an unknown ActionId did not throw.', 1;
    END TRY
    BEGIN CATCH
        IF ERROR_NUMBER() <> 50001 THROW;
    END CATCH;
    PRINT 'K14 PASS';

    -- P1 plan check on 100,000 throttle rows and 100,000 token rows (fictional hashes), removed afterwards.
    INSERT INTO #plan (EmailHash)
    SELECT LOWER(CONVERT(char(64), HASHBYTES('SHA2_256', CONCAT(N'jp0b-plan-', v.n, N'@example.invalid')), 2))
    FROM (SELECT TOP (100000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS n FROM sys.all_objects AS a CROSS JOIN sys.all_objects AS b) AS v;
    INSERT INTO JobPortal.SignInThrottle (EmailHash, FailedCount, WindowStartedAt, LockedUntil)
    SELECT p.EmailHash, 1, SYSUTCDATETIME(), NULL FROM #plan AS p;
    INSERT INTO JobPortal.PasswordReset (UserId, TokenHash, ExpiresAt, UsedAt, CreatedAt)
    SELECT @locked, LOWER(CONVERT(char(64), HASHBYTES('SHA2_256', CONCAT(N'jp0b-plan-token-', v.n)), 2)), SYSUTCDATETIME(), SYSUTCDATETIME(), DATEADD(DAY, -2, SYSUTCDATETIME())
    FROM (SELECT TOP (100000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS n FROM sys.all_objects AS a CROSS JOIN sys.all_objects AS b) AS v;

    SET @t0 = SYSDATETIME();
    INSERT INTO @o EXEC JobPortal.usp_Authentication_SignIn @Email = N'jp0b-user@example.invalid', @Password = N'Wrong#Pass1';
    INSERT INTO @o EXEC JobPortal.usp_Authentication_SignIn @Email = N'jp0b-user@example.invalid', @Password = N'New#Pass22';
    SET @ms = DATEDIFF(MILLISECOND, @t0, SYSDATETIME());
    DELETE FROM @o;
    PRINT CONCAT('P1 two sign-ins against 100,000 throttle rows: ', @ms, ' ms');
    SET @t0 = SYSDATETIME();
    INSERT INTO @rows EXEC JobPortal.usp_PasswordReset_Manage @ActionId = 2, @TokenHash = @tokenA, @NewPassword = N'New#Pass22';
    SET @ms = DATEDIFF(MILLISECOND, @t0, SYSDATETIME());
    DELETE FROM @rows;
    PRINT CONCAT('P1 a token look-up against 100,000 token rows: ', @ms, ' ms');
    IF @ms > 500 THROW 50122, 'P1 the token look-up took more than 500 ms.', 1;
    PRINT 'P1 PASS';
END TRY
BEGIN CATCH
    DELETE t FROM JobPortal.SignInThrottle AS t JOIN #plan AS p ON p.EmailHash = t.EmailHash;
    DELETE FROM JobPortal.SignInThrottle WHERE EmailHash IN (@hashUser, @hashUnknown, @hashLocked);
    DELETE FROM dbo.UserDetails WHERE Email IN (N'jp0b-user@example.invalid', N'jp0b-locked@example.invalid');
    THROW;
END CATCH;

-- clean-up (the token rows go with their users: ON DELETE CASCADE)
DELETE t FROM JobPortal.SignInThrottle AS t JOIN #plan AS p ON p.EmailHash = t.EmailHash;
DELETE FROM JobPortal.SignInThrottle WHERE EmailHash IN (@hashUser, @hashUnknown, @hashLocked);
DELETE FROM dbo.UserDetails WHERE Email IN (N'jp0b-user@example.invalid', N'jp0b-locked@example.invalid');
IF EXISTS (SELECT 1 FROM dbo.UserDetails WHERE Email LIKE N'jp0b-%@example.invalid') OR EXISTS (SELECT 1 FROM JobPortal.SignInThrottle WHERE EmailHash IN (@hashUser, @hashUnknown, @hashLocked))
    THROW 50123, 'Cleanup: test rows were left behind.', 1;
PRINT 'ALL PASS (test rows removed)';
