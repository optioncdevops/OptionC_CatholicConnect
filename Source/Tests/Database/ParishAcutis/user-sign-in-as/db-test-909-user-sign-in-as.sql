-- Checks of script 909 (dbo.usp_LoginTransfer_Manage ActionId 4 and 5: "Sign In As" any user of a diocese or a parish). Run AFTER the script, with
--   sqlcmd -C -I -b -i Source/Tests/Database/ParishAcutis/user-sign-in-as/db-test-909-user-sign-in-as.sql
-- (server, database and login from SQLCMDSERVER / SQLCMDDBNAME / SQLCMDUSER / SQLCMDPASSWORD of the shell; nothing is stored here).
-- Everything runs inside ONE transaction that is rolled back at the end: the users it changes and the transfers it makes are never kept. It picks existing rows
-- (a diocese, a parish and their users); a case without suitable data prints SKIP. Output: one PASS / FAIL / SKIP line per case and the count of failures.
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @Fail int = 0, @Acutis int = -90909;
DECLARE @R TABLE (TransferId uniqueidentifier NULL, StatusCode int NOT NULL);
DECLARE @Diocese int, @OtherDiocese int, @DioUser int, @Parish int, @Admin int, @ParUser int, @OtherParish int, @Mission int, @Status int, @Tid uniqueidentifier, @Row nvarchar(200);

BEGIN TRANSACTION;

-- an open diocese with a Diocese Users row, a second diocese, a main parish with a non-administrator user, a second main parish, a mission parish
SELECT TOP (1) @Diocese = d.Id, @DioUser = u.Id
FROM dbo.Diocese AS d INNER JOIN dbo.UserDetails AS u ON u.DioceseId = d.Id AND u.ParishId IS NULL AND u.HasDiocesePortalAccess = 1 AND u.IsDeleted = 0
WHERE d.IsDeleted = 0 AND d.IsClosed = 0 ORDER BY d.Id, u.Id;
SELECT TOP (1) @OtherDiocese = d.Id FROM dbo.Diocese AS d WHERE d.IsDeleted = 0 AND d.Id <> ISNULL(@Diocese, 0) ORDER BY d.Id;
SELECT TOP (1) @Parish = p.Id, @Admin = p.AdminUserId, @ParUser = u.Id
FROM dbo.Parish AS p INNER JOIN dbo.UserDetails AS u ON u.ParishId = p.Id AND u.IsDeleted = 0 AND u.Id <> ISNULL(p.AdminUserId, 0)
WHERE p.IsDeleted = 0 AND p.MainParishId IS NULL ORDER BY p.Id, u.Id;
SELECT TOP (1) @OtherParish = p.Id FROM dbo.Parish AS p WHERE p.IsDeleted = 0 AND p.MainParishId IS NULL AND p.Id <> ISNULL(@Parish, 0) ORDER BY p.Id;
SELECT TOP (1) @Mission = p.Id FROM dbo.Parish AS p WHERE p.IsDeleted = 0 AND p.MainParishId IS NOT NULL ORDER BY p.Id;

IF @DioUser IS NULL
    PRINT 'SKIP  DB-909.1 to .6  no open diocese with a Diocese Users row';
ELSE
BEGIN
    UPDATE dbo.UserDetails SET IsActive = 1, IsLocked = 0 WHERE Id = @DioUser;

    -- DB-909.1 a user of the diocese: created, portal 2, the chosen user, the Acutis creator, two minutes, unused
    INSERT INTO @R EXEC dbo.usp_LoginTransfer_Manage @ActionId = 4, @TargetId = @Diocese, @TargetUserId = @DioUser, @CreatedBy = @Acutis, @ExpiryMinutes = 2;
    SELECT @Status = StatusCode, @Tid = TransferId FROM @R; DELETE FROM @R;
    SELECT @Row = CONCAT(TargetPortal, '|', TargetUserId, '|', CreatedBy, '|', DATEDIFF(SECOND, CreatedAt, ExpiresAt), '|', IIF(UsedAt IS NULL, 1, 0)) FROM dbo.LoginTransfer WHERE Id = @Tid;
    IF @Status = 0 AND @Tid IS NOT NULL AND @Row = CONCAT(2, '|', @DioUser, '|', @Acutis, '|120|1') PRINT 'PASS  DB-909.1  diocese user: transfer created for portal 2 and the chosen user';
    ELSE BEGIN SET @Fail += 1; PRINT CONCAT('FAIL  DB-909.1  status=', @Status, ' row=', @Row); END

    -- DB-909.2 the transfer is consumed once by the Diocese portal (ActionId 3) and gives the chosen user
    DECLARE @C TABLE (TargetUserId int);
    INSERT INTO @C EXEC dbo.usp_LoginTransfer_Manage @ActionId = 3, @TransferId = @Tid, @TargetPortal = 2;
    INSERT INTO @C EXEC dbo.usp_LoginTransfer_Manage @ActionId = 3, @TransferId = @Tid, @TargetPortal = 2;
    IF (SELECT COUNT(1) FROM @C) = 1 AND (SELECT TOP (1) TargetUserId FROM @C) = @DioUser PRINT 'PASS  DB-909.2  consumed once, as the chosen user';
    ELSE BEGIN SET @Fail += 1; PRINT 'FAIL  DB-909.2'; END

    -- DB-909.3 the user asked through another diocese: status 5, nothing made
    IF @OtherDiocese IS NULL PRINT 'SKIP  DB-909.3  no second diocese';
    ELSE
    BEGIN
        INSERT INTO @R EXEC dbo.usp_LoginTransfer_Manage @ActionId = 4, @TargetId = @OtherDiocese, @TargetUserId = @DioUser, @CreatedBy = @Acutis;
        SELECT @Status = StatusCode, @Tid = TransferId FROM @R; DELETE FROM @R;
        IF @Status IN (2, 5) AND @Tid IS NULL PRINT CONCAT('PASS  DB-909.3  user of another diocese refused (status ', @Status, ')');
        ELSE BEGIN SET @Fail += 1; PRINT CONCAT('FAIL  DB-909.3  status=', @Status); END
    END

    -- DB-909.4 an inactive and then a locked user: status 6
    UPDATE dbo.UserDetails SET IsActive = 0 WHERE Id = @DioUser;
    INSERT INTO @R EXEC dbo.usp_LoginTransfer_Manage @ActionId = 4, @TargetId = @Diocese, @TargetUserId = @DioUser, @CreatedBy = @Acutis;
    UPDATE dbo.UserDetails SET IsActive = 1, IsLocked = 1 WHERE Id = @DioUser;
    INSERT INTO @R EXEC dbo.usp_LoginTransfer_Manage @ActionId = 4, @TargetId = @Diocese, @TargetUserId = @DioUser, @CreatedBy = @Acutis;
    IF (SELECT COUNT(1) FROM @R WHERE StatusCode = 6 AND TransferId IS NULL) = 2 PRINT 'PASS  DB-909.4  inactive and locked users refused with status 6';
    ELSE BEGIN SET @Fail += 1; PRINT 'FAIL  DB-909.4'; END
    DELETE FROM @R;
    UPDATE dbo.UserDetails SET IsLocked = 0 WHERE Id = @DioUser;

    -- DB-909.5 a closed diocese: status 2
    UPDATE dbo.Diocese SET IsClosed = 1 WHERE Id = @Diocese;
    INSERT INTO @R EXEC dbo.usp_LoginTransfer_Manage @ActionId = 4, @TargetId = @Diocese, @TargetUserId = @DioUser, @CreatedBy = @Acutis;
    SELECT @Status = StatusCode, @Tid = TransferId FROM @R; DELETE FROM @R;
    IF @Status = 2 AND @Tid IS NULL PRINT 'PASS  DB-909.5  closed diocese refused with status 2';
    ELSE BEGIN SET @Fail += 1; PRINT CONCAT('FAIL  DB-909.5  status=', @Status); END
    UPDATE dbo.Diocese SET IsClosed = 0 WHERE Id = @Diocese;

    -- DB-909.6 an unknown diocese: status 1; an unknown user: status 5
    INSERT INTO @R EXEC dbo.usp_LoginTransfer_Manage @ActionId = 4, @TargetId = -1, @TargetUserId = @DioUser, @CreatedBy = @Acutis;
    INSERT INTO @R EXEC dbo.usp_LoginTransfer_Manage @ActionId = 4, @TargetId = @Diocese, @TargetUserId = -1, @CreatedBy = @Acutis;
    IF (SELECT COUNT(1) FROM @R WHERE StatusCode = 1) = 1 AND (SELECT COUNT(1) FROM @R WHERE StatusCode = 5) = 1 AND NOT EXISTS (SELECT 1 FROM @R WHERE TransferId IS NOT NULL) PRINT 'PASS  DB-909.6  unknown diocese 1, unknown user 5';
    ELSE BEGIN SET @Fail += 1; PRINT 'FAIL  DB-909.6'; END
    DELETE FROM @R;
END

IF @ParUser IS NULL
    PRINT 'SKIP  DB-909.7 to .10  no main parish with a user other than its administrator';
ELSE
BEGIN
    UPDATE dbo.UserDetails SET IsActive = 1, IsLocked = 0, HasParishPortalAccess = 1 WHERE Id = @ParUser;

    -- DB-909.7 a user of the parish: created, portal 3, the chosen user
    INSERT INTO @R EXEC dbo.usp_LoginTransfer_Manage @ActionId = 5, @TargetId = @Parish, @TargetUserId = @ParUser, @CreatedBy = @Acutis, @ExpiryMinutes = 2;
    SELECT @Status = StatusCode, @Tid = TransferId FROM @R; DELETE FROM @R;
    SELECT @Row = CONCAT(TargetPortal, '|', TargetUserId, '|', CreatedBy) FROM dbo.LoginTransfer WHERE Id = @Tid;
    IF @Status = 0 AND @Row = CONCAT(3, '|', @ParUser, '|', @Acutis) PRINT 'PASS  DB-909.7  parish user: transfer created for portal 3 and the chosen user';
    ELSE BEGIN SET @Fail += 1; PRINT CONCAT('FAIL  DB-909.7  status=', @Status, ' row=', @Row); END

    -- DB-909.8 a parish transfer is not consumed by the Diocese portal
    DECLARE @C2 TABLE (TargetUserId int);
    INSERT INTO @C2 EXEC dbo.usp_LoginTransfer_Manage @ActionId = 3, @TransferId = @Tid, @TargetPortal = 2;
    IF NOT EXISTS (SELECT 1 FROM @C2) AND EXISTS (SELECT 1 FROM dbo.LoginTransfer WHERE Id = @Tid AND UsedAt IS NULL) PRINT 'PASS  DB-909.8  not consumed by the other portal';
    ELSE BEGIN SET @Fail += 1; PRINT 'FAIL  DB-909.8'; END

    -- DB-909.9 no Parish portal access (and not the administrator): status 6; the administrator without the flag is still allowed
    UPDATE dbo.UserDetails SET HasParishPortalAccess = 0 WHERE Id = @ParUser;
    INSERT INTO @R EXEC dbo.usp_LoginTransfer_Manage @ActionId = 5, @TargetId = @Parish, @TargetUserId = @ParUser, @CreatedBy = @Acutis;
    SELECT @Status = StatusCode FROM @R; DELETE FROM @R;
    IF @Status = 6 PRINT 'PASS  DB-909.9  user without Parish portal access refused with status 6';
    ELSE BEGIN SET @Fail += 1; PRINT CONCAT('FAIL  DB-909.9  status=', @Status); END
    IF @Admin IS NOT NULL AND EXISTS (SELECT 1 FROM dbo.UserDetails WHERE Id = @Admin AND ParishId = @Parish AND IsDeleted = 0)
    BEGIN
        UPDATE dbo.UserDetails SET IsActive = 1, IsLocked = 0, HasParishPortalAccess = 0 WHERE Id = @Admin;
        INSERT INTO @R EXEC dbo.usp_LoginTransfer_Manage @ActionId = 5, @TargetId = @Parish, @TargetUserId = @Admin, @CreatedBy = @Acutis;
        SELECT @Status = StatusCode FROM @R; DELETE FROM @R;
        IF @Status = 0 PRINT 'PASS  DB-909.9b the administrator signs in without the portal flag (rule of script 906)';
        ELSE BEGIN SET @Fail += 1; PRINT CONCAT('FAIL  DB-909.9b status=', @Status); END
    END

    -- DB-909.10 a user of another parish (5), a mission parish (1), an unknown parish (1)
    IF @OtherParish IS NOT NULL INSERT INTO @R EXEC dbo.usp_LoginTransfer_Manage @ActionId = 5, @TargetId = @OtherParish, @TargetUserId = @ParUser, @CreatedBy = @Acutis;
    IF @Mission IS NOT NULL INSERT INTO @R EXEC dbo.usp_LoginTransfer_Manage @ActionId = 5, @TargetId = @Mission, @TargetUserId = @ParUser, @CreatedBy = @Acutis;
    INSERT INTO @R EXEC dbo.usp_LoginTransfer_Manage @ActionId = 5, @TargetId = -1, @TargetUserId = @ParUser, @CreatedBy = @Acutis;
    SELECT @Row = STRING_AGG(CAST(StatusCode AS varchar(3)), ',') FROM @R;
    IF NOT EXISTS (SELECT 1 FROM @R WHERE TransferId IS NOT NULL OR StatusCode NOT IN (1, 5)) PRINT CONCAT('PASS  DB-909.10 other parish / mission / unknown refused (', @Row, ')');
    ELSE BEGIN SET @Fail += 1; PRINT 'FAIL  DB-909.10'; END
    DELETE FROM @R;
END

-- DB-909.11 ActionId 1 and 2 still answer (unchanged), an unknown ActionId is raised
BEGIN TRY
    INSERT INTO @R EXEC dbo.usp_LoginTransfer_Manage @ActionId = 1, @TargetId = -1, @CreatedBy = @Acutis;
    INSERT INTO @R EXEC dbo.usp_LoginTransfer_Manage @ActionId = 2, @TargetId = -1, @CreatedBy = @Acutis;
    IF (SELECT STRING_AGG(CAST(StatusCode AS varchar(3)), ',') FROM @R) = '1,1' PRINT 'PASS  DB-909.11 ActionId 1 and 2 unchanged for an unknown id';
    ELSE BEGIN SET @Fail += 1; PRINT 'FAIL  DB-909.11'; END
    DELETE FROM @R;
    EXEC dbo.usp_LoginTransfer_Manage @ActionId = 6;
    SET @Fail += 1; PRINT 'FAIL  DB-909.12 ActionId 6 was not refused';
END TRY
BEGIN CATCH
    IF ERROR_NUMBER() = 50001 PRINT 'PASS  DB-909.12 unknown ActionId raised 50001';
    ELSE BEGIN SET @Fail += 1; PRINT CONCAT('FAIL  DB-909.12 error ', ERROR_NUMBER()); END
END CATCH

IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
PRINT CONCAT('Failures: ', @Fail);
