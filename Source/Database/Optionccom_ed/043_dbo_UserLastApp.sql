-- ED (Event + Donor): which of the two apps a person signed in to last, so a launch from the CFR app hub can open that app.
-- Both services call dbo.usp_UserLastApp_Manage after a successful sign-in (password or CFR launch) to record the app, and read it at a CFR
-- launch (the code is in the EDCommon library, CfrLaunchRouter). One account (dbo.UserDetails) serves both apps, so the value lives on it.
--
-- Objects:
--   dbo.UserDetails.LastAppId (tinyint NULL) and dbo.UserDetails.LastAppSignedInAt (datetime NULL): 1 Event, 2 Donor; NULL = never recorded.
--       Added only when missing; both are nullable with no default, so the add is a metadata-only change on the legacy table.
--   dbo.usp_UserLastApp_Manage(@ActionId, @UserId, @AppId), @ActionId in ascending order with no gap:
--       1 = last app (DefaultNumber.One): one row, LastAppId (0 when the account never recorded one or does not exist).
--       2 = record a sign-in (DefaultNumber.Two): sets LastAppId = @AppId and LastAppSignedInAt = now for @UserId; one row, RowsAffected.
--           @AppId must be 1 or 2, otherwise nothing changes (RowsAffected 0).
--       Any other @ActionId is raised with THROW 50001.
-- Indexes relied on: the primary key of dbo.UserDetails (a seek by UserId). No list, no paging.
-- Plan check: both actions are a seek on the primary key of dbo.UserDetails by UserId; the update touches one row.
-- Depends on: dbo.UserDetails (legacy table of optionccom_ed). Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_ed.
-- Run ONLY against optionccom_ed. No secrets, no personal data.
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

IF COL_LENGTH(N'dbo.UserDetails', N'LastAppId') IS NULL
    ALTER TABLE dbo.UserDetails ADD LastAppId tinyint NULL;
GO

IF COL_LENGTH(N'dbo.UserDetails', N'LastAppSignedInAt') IS NULL
    ALTER TABLE dbo.UserDetails ADD LastAppSignedInAt datetime NULL;
GO

CREATE OR ALTER PROCEDURE dbo.usp_UserLastApp_Manage
    @ActionId int,
    @UserId   int = NULL,
    @AppId    int = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF @ActionId = 1
    BEGIN
        SELECT ISNULL((SELECT u.LastAppId FROM dbo.UserDetails AS u WHERE u.UserId = @UserId), 0) AS LastAppId;
    END
    ELSE IF @ActionId = 2
    BEGIN
        UPDATE dbo.UserDetails
        SET LastAppId = CAST(@AppId AS tinyint), LastAppSignedInAt = GETDATE()
        WHERE UserId = @UserId AND @AppId IN (1, 2);

        SELECT @@ROWCOUNT AS RowsAffected;
    END
    ELSE
        THROW 50001, N'Unknown @ActionId for dbo.usp_UserLastApp_Manage.', 1;
END
GO
