-- Communication Center: the signed-in user changes only their mobile number (Parish.UserProfile.Mobile), without the address the Contact Details dialog requires.
-- New procedure Parish.usp_Profile_UpdateMobile (Parish.usp_Profile_Manage is unchanged). A user without a profile row gets one holding only the mobile number
-- (every other column of Parish.UserProfile is nullable, as the photo upload of script 060 already relies on).
-- Result: 1 saved, 0 user not found.
-- Depends on: 060_Parish_UserProfile.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

CREATE OR ALTER PROCEDURE Parish.usp_Profile_UpdateMobile
    @UserId    int,
    @Mobile    nvarchar(20),
    @UpdatedBy int
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.UserDetails WHERE Id = @UserId AND IsDeleted = 0)
    BEGIN
        SELECT 0 AS Result;
        RETURN;
    END

    BEGIN TRANSACTION;

    UPDATE Parish.UserProfile WITH (UPDLOCK, HOLDLOCK)
    SET Mobile = LTRIM(RTRIM(@Mobile)), UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
    WHERE UserId = @UserId;

    IF @@ROWCOUNT = 0
        INSERT INTO Parish.UserProfile (UserId, Mobile, CreatedBy) VALUES (@UserId, LTRIM(RTRIM(@Mobile)), @UpdatedBy);

    COMMIT TRANSACTION;
    SELECT 1 AS Result;
END
GO
