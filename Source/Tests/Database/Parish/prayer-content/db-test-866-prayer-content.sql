-- Database test of script 866 (the staff Prayer Content page): Parish.usp_LivestreamEvent_Manage, Parish.usp_ParishVideo_Manage and Parish.usp_AdorationHour_Manage, actions 1 to 3 each: save
-- adds (Result = the id, or the number of hours added) and changes (Result = the id, 0 not found, -1 slot taken), the audit columns, a row of another parish is never touched, a delete is soft (1 then 0),
-- an adoration range skips the hours that exist, a deleted slot can be added again, and the unknown-action THROWs. Menu feature 132 and its default rights are checked at the end.
-- Fictional data (a temporary diocese, two parishes, two users). Nothing is left behind: one transaction that is rolled back. The results are kept in a table VARIABLE (a rollback does not undo it).
-- The THROW cases run after the rollback. The list actions return two result sets, so they are printed for inspection (events: sorted by title, page 2 of size 1; videos: search "ZZ Mass"; adoration:
-- latest day first with Adorers); every other check goes through the tables and the Result codes.
-- Run: sqlcmd -S <server> -d <database> -U <user> -C -I -b -i db-test-866-prayer-content.sql      (password through SQLCMDPASSWORD; prints Seq, CaseName, Expected, Actual, Pass)
SET NOCOUNT ON;
SET XACT_ABORT OFF;
GO

DECLARE @r TABLE (Seq int IDENTITY (1, 1), CaseName nvarchar(200), Expected nvarchar(200), Actual nvarchar(200), Pass AS (CASE WHEN Expected = Actual THEN 'Pass' ELSE 'FAIL' END));
DECLARE @x TABLE (Result int);
DECLARE @nowP1 datetime2(0) = DATEADD(HOUR, 1, SYSUTCDATETIME()), @dayP1 date = DATEADD(DAY, 4, CAST(SYSUTCDATETIME() AS date)), @d int, @p int, @p2 int, @uS int, @now datetime2(0) = SYSUTCDATETIME(), @today date = CAST(SYSUTCDATETIME() AS date), @day date = DATEADD(DAY, 3, CAST(SYSUTCDATETIME() AS date)),
        @e1 int, @e2 int, @v1 int, @h1 int, @hTaken int, @res int;

BEGIN TRANSACTION;

INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ Content Test Diocese'); SET @d = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, IsMemberRegistrationEnabled)
VALUES (@d, N'ZTCP1', N'ZZ Content Parish', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'1', 0); SET @p = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, IsMemberRegistrationEnabled)
VALUES (@d, N'ZTCP2', N'ZZ Content Other Parish', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'1', 0); SET @p2 = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.pc.staff@test.local', 0x01, N'Sam', N'Staff', 7);
SET @uS = SCOPE_IDENTITY();

-- Livestream events -------------------------------------------------------------------------------------------------------------------------------------------------
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_LivestreamEvent_Manage @ActionId = 2, @ParishId = @p, @UserId = @uS, @Id = 0, @Title = N'ZZ Sunday Mass', @Presider = N'Fr. A',
    @StartsAt = @now, @EndsAt = @now, @WhenText = N'Every Sunday', @Tag = N'Weekly', @StreamUrl = N'https://example.test/live', @ReplayUrl = NULL;
SELECT @e1 = Result FROM @x;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'event add: Result is the new id, the row holds the values, the creator and an empty replay', N'1 | Fr. A | Weekly |  | 1',
    CONCAT(CASE WHEN @e1 > 0 THEN 1 ELSE 0 END, N' | ', Presider, N' | ', Tag, N' | ', ReplayUrl, N' | ', CASE WHEN CreatedBy = @uS AND UpdatedBy IS NULL THEN 1 ELSE 0 END)
FROM Parish.LivestreamEvent WHERE Id = @e1 AND ParishId = @p;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_LivestreamEvent_Manage @ActionId = 2, @ParishId = @p, @UserId = @uS, @Id = 0, @Title = N'ZZ Advent Mass', @StartsAt = @now, @EndsAt = @nowP1;
SELECT @e2 = Result FROM @x;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_LivestreamEvent_Manage @ActionId = 2, @ParishId = @p, @UserId = @uS, @Id = @e1, @Title = N'ZZ Sunday Mass Changed', @Presider = N'Fr. B',
    @StartsAt = @now, @EndsAt = @nowP1, @WhenText = N'Weekly', @Tag = N'Tag', @StreamUrl = N'', @ReplayUrl = N'https://example.test/replay';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'event change: Result is the id, values replaced, updater stamped, creator kept', N'1 | ZZ Sunday Mass Changed | Fr. B | https://example.test/replay | 1',
    CONCAT(CASE WHEN (SELECT Result FROM @x) = @e1 THEN 1 ELSE 0 END, N' | ', Title, N' | ', Presider, N' | ', ReplayUrl, N' | ', CASE WHEN CreatedBy = @uS AND UpdatedBy = @uS AND UpdatedAt IS NOT NULL THEN 1 ELSE 0 END)
FROM Parish.LivestreamEvent WHERE Id = @e1;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_LivestreamEvent_Manage @ActionId = 2, @ParishId = @p, @UserId = @uS, @Id = -5, @Title = N'x', @StartsAt = @now, @EndsAt = @now;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'event change: a negative id updates nothing -> 0', N'0', CAST(Result AS nvarchar(10)) FROM @x;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_LivestreamEvent_Manage @ActionId = 2, @ParishId = @p2, @UserId = @uS, @Id = @e1, @Title = N'Hijacked', @StartsAt = @now, @EndsAt = @now;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'event change: through another parish -> 0, the title stays', N'0 | ZZ Sunday Mass Changed', CONCAT((SELECT Result FROM @x), N' | ', Title) FROM Parish.LivestreamEvent WHERE Id = @e1;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_LivestreamEvent_Manage @ActionId = 3, @ParishId = @p2, @UserId = @uS, @Id = @e2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'event delete: through another parish -> 0, still there', N'0 | 0', CONCAT((SELECT Result FROM @x), N' | ', IsDeleted) FROM Parish.LivestreamEvent WHERE Id = @e2;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_LivestreamEvent_Manage @ActionId = 3, @ParishId = @p, @UserId = @uS, @Id = @e2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'event delete: soft, the updater stamped -> 1', N'1 | 1 | 1', CONCAT((SELECT Result FROM @x), N' | ', IsDeleted, N' | ', CASE WHEN UpdatedBy = @uS THEN 1 ELSE 0 END) FROM Parish.LivestreamEvent WHERE Id = @e2;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_LivestreamEvent_Manage @ActionId = 3, @ParishId = @p, @UserId = @uS, @Id = @e2;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'event delete: again -> 0', N'0', CAST(Result AS nvarchar(10)) FROM @x;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_LivestreamEvent_Manage @ActionId = 2, @ParishId = @p, @UserId = @uS, @Id = @e2, @Title = N'Back', @StartsAt = @now, @EndsAt = @now;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'event change: a deleted event cannot be changed -> 0', N'0', CAST(Result AS nvarchar(10)) FROM @x;
PRINT N'-- events, search ZZ, sorted by title ascending (expected: one row, ZZ Sunday Mass Changed; then TotalCount 1; the deleted Advent Mass is not listed)';
EXEC Parish.usp_LivestreamEvent_Manage @ActionId = 1, @ParishId = @p, @UserId = @uS, @PageNumber = 1, @PageSize = 10, @Search = N'ZZ', @SortBy = N'title', @SortDescending = 0;

-- Videos ------------------------------------------------------------------------------------------------------------------------------------------------------------
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_ParishVideo_Manage @ActionId = 2, @ParishId = @p, @UserId = @uS, @Id = 0, @Kind = 2, @Title = N'ZZ Mass Video', @Subtitle = NULL, @Category = N'The Mass',
    @DurationSeconds = 750, @VideoUrl = N'https://example.test/v', @PublishedOn = @today, @SortOrder = 2;
SELECT @v1 = Result FROM @x;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'video add: Result is the new id, the row holds the values, the creator and an empty subtitle', N'1 | 2 | The Mass | 750 |  | 1',
    CONCAT(CASE WHEN @v1 > 0 THEN 1 ELSE 0 END, N' | ', Kind, N' | ', Category, N' | ', DurationSeconds, N' | ', Subtitle, N' | ', CASE WHEN CreatedBy = @uS AND UpdatedBy IS NULL THEN 1 ELSE 0 END)
FROM Parish.ParishVideo WHERE Id = @v1 AND ParishId = @p;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_ParishVideo_Manage @ActionId = 2, @ParishId = @p, @UserId = @uS, @Id = @v1, @Kind = 1, @Title = N'ZZ Mass Homily', @Subtitle = N'Dec 6', @Category = NULL,
    @DurationSeconds = 702, @VideoUrl = NULL, @PublishedOn = @today, @SortOrder = NULL;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'video change: Result is the id, kind and texts replaced, the updater stamped, a null sort order is 0', N'1 | 1 | Dec 6 |  | 0 | 1',
    CONCAT(CASE WHEN (SELECT Result FROM @x) = @v1 THEN 1 ELSE 0 END, N' | ', Kind, N' | ', Subtitle, N' | ', Category, N' | ', SortOrder, N' | ', CASE WHEN UpdatedBy = @uS THEN 1 ELSE 0 END)
FROM Parish.ParishVideo WHERE Id = @v1;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_ParishVideo_Manage @ActionId = 2, @ParishId = @p2, @UserId = @uS, @Id = @v1, @Kind = 2, @Title = N'Hijacked', @PublishedOn = @today;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'video change: through another parish -> 0, the title stays', N'0 | ZZ Mass Homily', CONCAT((SELECT Result FROM @x), N' | ', Title) FROM Parish.ParishVideo WHERE Id = @v1;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_ParishVideo_Manage @ActionId = 3, @ParishId = @p2, @UserId = @uS, @Id = @v1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'video delete: through another parish -> 0', N'0 | 0', CONCAT((SELECT Result FROM @x), N' | ', IsDeleted) FROM Parish.ParishVideo WHERE Id = @v1;
BEGIN TRY
    INSERT INTO Parish.ParishVideo (ParishId, Kind, Title, PublishedOn) VALUES (@p, 3, N'Bad kind', @today);
    INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'video add: a kind other than 1 and 2 is refused by the table (a direct insert: the procedure sets XACT_ABORT)', N'refused', N'accepted');
END TRY
BEGIN CATCH
    INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'video add: a kind other than 1 and 2 is refused by the table (a direct insert: the procedure sets XACT_ABORT)', N'refused', N'refused');
END CATCH
PRINT N'-- videos, search "ZZ Mass" (expected: one row, the homily; TotalCount 1)';
EXEC Parish.usp_ParishVideo_Manage @ActionId = 1, @ParishId = @p, @UserId = @uS, @PageNumber = 1, @PageSize = 10, @Search = N'ZZ Mass', @SortBy = N'publishedOn', @SortDescending = 1;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_ParishVideo_Manage @ActionId = 3, @ParishId = @p, @UserId = @uS, @Id = @v1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'video delete: soft -> 1', N'1 | 1', CONCAT((SELECT Result FROM @x), N' | ', IsDeleted) FROM Parish.ParishVideo WHERE Id = @v1;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_ParishVideo_Manage @ActionId = 3, @ParishId = @p, @UserId = @uS, @Id = @v1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'video delete: again -> 0', N'0', CAST(Result AS nvarchar(10)) FROM @x;

-- Adoration hours ---------------------------------------------------------------------------------------------------------------------------------------------------
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_AdorationHour_Manage @ActionId = 2, @ParishId = @p, @UserId = @uS, @Id = 0, @DayDate = @day, @StartHour = 9, @EndHour = 11, @Location = N'ZZ Chapel';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'hours add: 9 to 11 adds three hours -> 3, hours 9 10 11 with the location and the creator', N'3 | 9,10,11 | ZZ Chapel | 1',
    CONCAT((SELECT Result FROM @x), N' | ', (SELECT STRING_AGG(CAST(StartHour AS nvarchar(2)), N',') WITHIN GROUP (ORDER BY StartHour) FROM Parish.AdorationHour WHERE ParishId = @p AND AdorationDate = @day), N' | ',
           MIN(Location), N' | ', MIN(CASE WHEN CreatedBy = @uS THEN 1 ELSE 0 END))
FROM Parish.AdorationHour WHERE ParishId = @p AND AdorationDate = @day;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_AdorationHour_Manage @ActionId = 2, @ParishId = @p, @UserId = @uS, @Id = 0, @DayDate = @day, @StartHour = 9, @EndHour = 11, @Location = N'ZZ Chapel';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'hours add: the same range again -> 0 added', N'0 | 3', CONCAT((SELECT Result FROM @x), N' | ', COUNT(1)) FROM Parish.AdorationHour WHERE ParishId = @p AND AdorationDate = @day;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_AdorationHour_Manage @ActionId = 2, @ParishId = @p, @UserId = @uS, @Id = 0, @DayDate = @day, @StartHour = 11, @EndHour = 13, @Location = N'ZZ Chapel';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'hours add: 11 to 13 skips the existing 11 -> 2 added, five in all', N'2 | 5', CONCAT((SELECT Result FROM @x), N' | ', COUNT(1)) FROM Parish.AdorationHour WHERE ParishId = @p AND AdorationDate = @day;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_AdorationHour_Manage @ActionId = 2, @ParishId = @p, @UserId = @uS, @Id = 0, @DayDate = @day, @StartHour = 15, @EndHour = NULL, @Location = NULL;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'hours add: no end hour adds only the start hour, an empty location -> 1', N'1 | 1 | ', CONCAT((SELECT Result FROM @x), N' | ', COUNT(1), N' | ', MIN(Location)) FROM Parish.AdorationHour WHERE ParishId = @p AND AdorationDate = @day AND StartHour = 15;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_AdorationHour_Manage @ActionId = 2, @ParishId = @p, @UserId = @uS, @Id = 0, @DayDate = @day, @StartHour = 20, @EndHour = 18, @Location = NULL;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'hours add: an end hour before the start adds nothing -> 0', N'0', CAST(Result AS nvarchar(10)) FROM @x;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_AdorationHour_Manage @ActionId = 2, @ParishId = @p2, @UserId = @uS, @Id = 0, @DayDate = @day, @StartHour = 9, @EndHour = 9, @Location = N'Other';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'hours add: another parish may hold the same slot -> 1', N'1', CAST(Result AS nvarchar(10)) FROM @x;

SELECT @h1 = Id FROM Parish.AdorationHour WHERE ParishId = @p AND AdorationDate = @day AND StartHour = 9;
SELECT @hTaken = Id FROM Parish.AdorationHour WHERE ParishId = @p AND AdorationDate = @day AND StartHour = 10;
INSERT INTO Parish.AdorationSignup (AdorationHourId, UserId) VALUES (@h1, @uS);
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_AdorationHour_Manage @ActionId = 2, @ParishId = @p, @UserId = @uS, @Id = @h1, @DayDate = @day, @StartHour = 10, @EndHour = NULL, @Location = N'ZZ Chapel';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'hour change: onto a slot another hour holds -> -1, unchanged', N'-1 | 9', CONCAT((SELECT Result FROM @x), N' | ', StartHour) FROM Parish.AdorationHour WHERE Id = @h1;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_AdorationHour_Manage @ActionId = 2, @ParishId = @p, @UserId = @uS, @Id = @h1, @DayDate = @day, @StartHour = 9, @EndHour = 23, @Location = N'ZZ Church';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'hour change: its own slot with a new location -> the id, only that hour changed, updater stamped, sign-up kept', N'1 | ZZ Church | 1 | 1 | ZZ Chapel',
    CONCAT(CASE WHEN (SELECT Result FROM @x) = @h1 THEN 1 ELSE 0 END, N' | ', h.Location, N' | ', CASE WHEN h.UpdatedBy = @uS THEN 1 ELSE 0 END, N' | ', (SELECT COUNT(1) FROM Parish.AdorationSignup WHERE AdorationHourId = @h1), N' | ',
           (SELECT Location FROM Parish.AdorationHour WHERE Id = @hTaken))
FROM Parish.AdorationHour AS h WHERE h.Id = @h1;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_AdorationHour_Manage @ActionId = 2, @ParishId = @p, @UserId = @uS, @Id = @h1, @DayDate = @dayP1, @StartHour = 9, @EndHour = NULL, @Location = N'ZZ Church';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'hour change: moved to the next day -> the id', N'1 | 1', CONCAT(CASE WHEN (SELECT Result FROM @x) = @h1 THEN 1 ELSE 0 END, N' | ', CASE WHEN AdorationDate = DATEADD(DAY, 1, @day) THEN 1 ELSE 0 END) FROM Parish.AdorationHour WHERE Id = @h1;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_AdorationHour_Manage @ActionId = 2, @ParishId = @p2, @UserId = @uS, @Id = @h1, @DayDate = @day, @StartHour = 9, @EndHour = NULL, @Location = N'Hijacked';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'hour change: through another parish -> 0, the location stays', N'0 | ZZ Church', CONCAT((SELECT Result FROM @x), N' | ', Location) FROM Parish.AdorationHour WHERE Id = @h1;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_AdorationHour_Manage @ActionId = 2, @ParishId = @p, @UserId = @uS, @Id = -3, @DayDate = @day, @StartHour = 9, @EndHour = NULL, @Location = NULL;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'hour change: an unknown id -> 0', N'0', CAST(Result AS nvarchar(10)) FROM @x;
PRINT N'-- adoration hours, latest day first (expected: the next day with hour 9 and 1 adorer first, then hours 10 to 13 and 15 of the day)';
EXEC Parish.usp_AdorationHour_Manage @ActionId = 1, @ParishId = @p, @UserId = @uS, @PageNumber = 1, @PageSize = 20, @Search = NULL, @SortBy = NULL, @SortDescending = 1;

DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_AdorationHour_Manage @ActionId = 3, @ParishId = @p2, @UserId = @uS, @Id = @h1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'hour delete: through another parish -> 0', N'0 | 0', CONCAT((SELECT Result FROM @x), N' | ', IsDeleted) FROM Parish.AdorationHour WHERE Id = @h1;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_AdorationHour_Manage @ActionId = 3, @ParishId = @p, @UserId = @uS, @Id = @h1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'hour delete: soft -> 1, the sign-up row stays', N'1 | 1 | 1', CONCAT((SELECT Result FROM @x), N' | ', IsDeleted, N' | ', (SELECT COUNT(1) FROM Parish.AdorationSignup WHERE AdorationHourId = @h1)) FROM Parish.AdorationHour WHERE Id = @h1;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_AdorationHour_Manage @ActionId = 3, @ParishId = @p, @UserId = @uS, @Id = @h1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'hour delete: again -> 0', N'0', CAST(Result AS nvarchar(10)) FROM @x;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_AdorationHour_Manage @ActionId = 2, @ParishId = @p, @UserId = @uS, @Id = 0, @DayDate = @dayP1, @StartHour = 9, @EndHour = NULL, @Location = N'Again';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'hours add: a deleted slot can be added again -> 1', N'1', CAST(Result AS nvarchar(10)) FROM @x;

-- Menu feature 132 ---------------------------------------------------------------------------------------------------------------------------------------------------
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'menu: feature 132 is the hidden child of Prayer (131), route /prayer-content', N'131 | 2 | /prayer-content', CONCAT(ParentId, N' | ', Kind, N' | ', RoutePath) FROM Parish.ModuleFeature WHERE Id = 132;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'menu: default rights on 132 are Read/Write for roles 1, 6, 7, 11, 12 and nobody else', N'1,6,7,11,12 | 1',
    CONCAT((SELECT STRING_AGG(CAST(RoleId AS nvarchar(5)), N',') WITHIN GROUP (ORDER BY RoleId) FROM Parish.ModuleRight WHERE ParishId IS NULL AND FeatureId = 132), N' | ',
           (SELECT COUNT(DISTINCT AccessRight) FROM Parish.ModuleRight WHERE ParishId IS NULL AND FeatureId = 132 AND AccessRight = 1));

ROLLBACK TRANSACTION;

-- The THROW cases run after the rollback (a THROW dooms an open transaction).
BEGIN TRY
    EXEC Parish.usp_LivestreamEvent_Manage @ActionId = 99, @ParishId = 1, @UserId = 1;
    INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'event: unknown ActionId throws 50001', N'50001', N'no error');
END TRY
BEGIN CATCH
    INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'event: unknown ActionId throws 50001', N'50001', CAST(ERROR_NUMBER() AS nvarchar(10)));
END CATCH
BEGIN TRY
    EXEC Parish.usp_ParishVideo_Manage @ActionId = 99, @ParishId = 1, @UserId = 1;
    INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'video: unknown ActionId throws 50001', N'50001', N'no error');
END TRY
BEGIN CATCH
    INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'video: unknown ActionId throws 50001', N'50001', CAST(ERROR_NUMBER() AS nvarchar(10)));
END CATCH
BEGIN TRY
    EXEC Parish.usp_AdorationHour_Manage @ActionId = 99, @ParishId = 1, @UserId = 1;
    INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'hours: unknown ActionId throws 50001', N'50001', N'no error');
END TRY
BEGIN CATCH
    INSERT INTO @r (CaseName, Expected, Actual) VALUES (N'hours: unknown ActionId throws 50001', N'50001', CAST(ERROR_NUMBER() AS nvarchar(10)));
END CATCH

INSERT INTO @r (CaseName, Expected, Actual) SELECT N'nothing is left behind', N'0', CAST(COUNT(1) AS nvarchar(10)) FROM dbo.Diocese WHERE Name = N'ZZ Content Test Diocese';

SELECT Seq, CaseName, Expected, Actual, Pass FROM @r ORDER BY Seq;
GO
