-- D40 (Change Password rejected the correct current password): proves Event.usp_Authentication_ChangePassword (script 674) on optionccom_ed. Everything runs in one transaction that is rolled back.
-- Expected: MatchesDirect 1, then RowsAffected 1 (correct current password), then RowsAffected 0 (wrong current password). Run with sqlcmd -C -I.
SET NOCOUNT ON; SET XACT_ABORT ON;
DECLARE @uid int = (SELECT TOP 1 u.UserId FROM dbo.UserDetails u WHERE (u.IsDeleted=0 OR u.IsDeleted IS NULL) AND EXISTS (SELECT 1 FROM Event.fn_UserMembership(u.UserId, CAST(GETDATE() AS date))) ORDER BY u.UserId DESC);
SELECT @uid AS TestUser;
BEGIN TRAN;
DECLARE @enc varbinary(512);
EXEC dbo.usp_Password_Encrypt @Password = N'Abcd@12345', @PasswordEncrypted = @enc OUTPUT;
UPDATE dbo.UserDetails SET PasswordEncrypted=@enc WHERE UserId=@uid;
SELECT dbo.fn_PasswordMatches(PasswordEncrypted, N'Abcd@12345') AS MatchesDirect FROM dbo.UserDetails WHERE UserId=@uid;
EXEC Event.usp_Authentication_ChangePassword @UserId=@uid, @CurrentPassword=N'Abcd@12345', @NewPassword=N'Zyxw@98765', @UpdatedBy=@uid;
EXEC Event.usp_Authentication_ChangePassword @UserId=@uid, @CurrentPassword=N'Wrong@12345', @NewPassword=N'Zyxw@11111', @UpdatedBy=@uid;
ROLLBACK;
