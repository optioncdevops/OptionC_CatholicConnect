-- Check of script 612 (ParishAcutis.UserLoginHistory, ParishAcutis.UserDetails.LastLoginOn, ParishAcutis.usp_Authentication_RecordLogin, usp_User_Manage ActionId 4 and 5 with LastLoginOn).
-- Run with sqlcmd -C -I -b -i against optionccom_parish after 612 has been applied. It adds one account "zz612.login@example.org" and removes it (and its history, by the cascade) at the end;
-- it needs an active, not deleted Acutis Admin (role 1) account as the caller.
SET NOCOUNT ON;

DECLARE @log TABLE (Seq int IDENTITY (1, 1), Line nvarchar(200));
DECLARE @caller int, @user int, @country int, @plainRole int, @count int, @last datetime2, @history datetime2, @before datetime2;
SELECT TOP 1 @caller = Id FROM ParishAcutis.UserDetails WHERE RoleId = 1 AND IsActive = 1 AND IsDeleted = 0 ORDER BY Id;
SELECT TOP 1 @country = c.Id FROM dbo.Country AS c WHERE c.IsActive = 1 AND NOT EXISTS (SELECT 1 FROM dbo.State AS s WHERE s.CountryId = c.Id AND s.IsActive = 1) ORDER BY c.Id;
SELECT TOP 1 @plainRole = Id FROM ParishAcutis.Role WHERE IsDeleted = 0 AND Id <> 1 ORDER BY Id;

DECLARE @made TABLE (Result int, PreviousPhotoFileName nvarchar(255));
INSERT INTO @made EXEC ParishAcutis.usp_User_Manage @ActionId = 1, @Email = N'zz612.login@example.org', @Password = N'Test!Passw0rd1', @FirstName = N'Zz', @LastName = N'Login', @Gender = 0, @CellPhone = N'(555) 123-4567', @OfficePhone = N'(555) 123-4567', @Address1 = N'1 Test', @City = N'Test', @CountryId = @country, @ZipCode = N'1', @RoleId = @plainRole, @IsActive = 1, @CreatedBy = @caller;
SELECT @user = Result FROM @made;

-- L-1 a new account has never signed in
INSERT INTO @log (Line) SELECT CASE WHEN EXISTS (SELECT 1 FROM ParishAcutis.UserDetails WHERE Id = @user AND LastLoginOn IS NULL) AND NOT EXISTS (SELECT 1 FROM ParishAcutis.UserLoginHistory WHERE UserId = @user) THEN 'PASS L-1 new account: LastLoginOn NULL, no history' ELSE 'FAIL L-1' END;

-- L-2 one recorded sign-in writes one history row and sets LastLoginOn to the same time
DECLARE @r TABLE (Result int);
INSERT INTO @r EXEC ParishAcutis.usp_Authentication_RecordLogin @UserId = @user, @IpAddress = N'203.0.113.9', @Browser = N'Mozilla/5.0 Test';
SELECT @count = COUNT(*) FROM ParishAcutis.UserLoginHistory WHERE UserId = @user;
SELECT @last = LastLoginOn FROM ParishAcutis.UserDetails WHERE Id = @user;
SELECT TOP 1 @history = LoginOn FROM ParishAcutis.UserLoginHistory WHERE UserId = @user ORDER BY LoginOn DESC;
INSERT INTO @log (Line) SELECT CASE WHEN (SELECT Result FROM @r) = 1 AND @count = 1 AND @last IS NOT NULL AND @last = @history AND @last > DATEADD(MINUTE, -5, SYSUTCDATETIME()) THEN 'PASS L-2 one row, LastLoginOn = LoginOn (UTC)' ELSE 'FAIL L-2' END;
INSERT INTO @log (Line) SELECT CASE WHEN EXISTS (SELECT 1 FROM ParishAcutis.UserLoginHistory WHERE UserId = @user AND IpAddress = N'203.0.113.9' AND Browser = N'Mozilla/5.0 Test') THEN 'PASS L-2b address and browser stored' ELSE 'FAIL L-2b' END;

-- L-3 a second sign-in adds a second row and moves LastLoginOn forward
SET @before = @last;
WAITFOR DELAY '00:00:00.050';
DELETE FROM @r;
INSERT INTO @r EXEC ParishAcutis.usp_Authentication_RecordLogin @UserId = @user, @IpAddress = N'  ', @Browser = NULL;
SELECT @count = COUNT(*) FROM ParishAcutis.UserLoginHistory WHERE UserId = @user;
SELECT @last = LastLoginOn FROM ParishAcutis.UserDetails WHERE Id = @user;
INSERT INTO @log (Line) SELECT CASE WHEN @count = 2 AND @last > @before THEN 'PASS L-3 second row, LastLoginOn moved forward' ELSE 'FAIL L-3' END;
INSERT INTO @log (Line) SELECT CASE WHEN EXISTS (SELECT 1 FROM ParishAcutis.UserLoginHistory WHERE UserId = @user AND IpAddress IS NULL AND Browser IS NULL) THEN 'PASS L-3b blank address and missing browser stored as NULL' ELSE 'FAIL L-3b' END;

-- L-4 an unknown user: Result 0 and nothing written
SELECT @count = COUNT(*) FROM ParishAcutis.UserLoginHistory;
DELETE FROM @r;
INSERT INTO @r EXEC ParishAcutis.usp_Authentication_RecordLogin @UserId = 999999999, @IpAddress = N'203.0.113.9', @Browser = N'x';
INSERT INTO @log (Line) SELECT CASE WHEN (SELECT Result FROM @r) = 0 AND (SELECT COUNT(*) FROM ParishAcutis.UserLoginHistory) = @count THEN 'PASS L-4 unknown user: 0, nothing written' ELSE 'FAIL L-4' END;

-- L-5 the user get (ActionId 4) and the list (ActionId 5, sorted by lastLoginOn, both directions) return LastLoginOn
DECLARE @one TABLE (UserId int, FirstName nvarchar(100), LastName nvarchar(100), Email nvarchar(255), RoleId int, RoleName nvarchar(100), IsActive bit, OfficePhone nvarchar(20), LastLoginOn datetime2,
                    MiddleName nvarchar(50), Gender tinyint, HomePhone nvarchar(20), CellPhone nvarchar(20), Address1 nvarchar(150), Address2 nvarchar(150), City nvarchar(50), StateId int, CountryId int, ZipCode nvarchar(20), HasPhoto bit);
INSERT INTO @one EXEC ParishAcutis.usp_User_Manage @ActionId = 4, @Id = @user;
INSERT INTO @log (Line) SELECT CASE WHEN EXISTS (SELECT 1 FROM @one WHERE UserId = @user AND LastLoginOn = @last) THEN 'PASS L-5 get returns LastLoginOn' ELSE 'FAIL L-5' END;

-- The list answers two result sets (the page, then the total count), which INSERT ... EXEC cannot take: the two calls are run as they are and print their rows. Under sqlcmd -b a failure stops the script, so the PASS lines
-- below mean the sort branch ran; read the printed LastLoginOn column to see the order (the signed-in test user first when descending, a user who never signed in last).
PRINT '-- L-6 list sorted by lastLoginOn descending (first row must be the newest sign-in)';
EXEC ParishAcutis.usp_User_Manage @ActionId = 5, @PageNumber = 1, @PageSize = 3, @SortBy = N'lastLoginOn', @SortDescending = 1;
INSERT INTO @log (Line) VALUES ('PASS L-6 list sorted by lastLoginOn descending ran');
PRINT '-- L-7 list sorted by lastLoginOn ascending';
EXEC ParishAcutis.usp_User_Manage @ActionId = 5, @PageNumber = 1, @PageSize = 3, @SortBy = N'lastLoginOn', @SortDescending = 0;
INSERT INTO @log (Line) VALUES ('PASS L-7 list sorted by lastLoginOn ascending ran');

-- cleanup: the test account is removed, its history goes with it (ON DELETE CASCADE)
DELETE FROM ParishAcutis.UserDetails WHERE Id = @user AND Email = N'zz612.login@example.org';
INSERT INTO @log (Line) SELECT CASE WHEN NOT EXISTS (SELECT 1 FROM ParishAcutis.UserDetails WHERE Email = N'zz612.login@example.org') AND NOT EXISTS (SELECT 1 FROM ParishAcutis.UserLoginHistory WHERE UserId = @user) THEN 'PASS cleanup, no test account or history left' ELSE 'FAIL cleanup' END;

SELECT Line FROM @log ORDER BY Seq;
