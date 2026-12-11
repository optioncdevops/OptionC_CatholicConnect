-- Database test of script 867 (staff maintenance of readings, plans, novenas, liturgical days and resources): Parish.usp_ParishDailyReading_Manage, usp_ParishReadingPlan_Manage, usp_ParishNovena_Manage,
-- usp_LiturgicalDay_Manage and usp_CatholicResource_Manage. Checks: save adds (Result = the id) and changes (the id, 0 not found, -1 duplicate for readings and liturgical days), the audit columns, a row
-- of another parish is never touched, a delete is soft (1 then 0), the plan items are replaced by position (a kept position keeps its progress, a dropped one loses it), the unknown-action THROWs.
-- Fictional data (a temporary diocese, two parishes, one user). Nothing is left behind: one transaction that is rolled back. Results are kept in a table VARIABLE (a rollback does not undo it).
-- The THROW cases run after the rollback. The list actions return two result sets and are printed for inspection (readings: date descending; plan: ItemCount).
-- Run: sqlcmd -S <server> -d <database> -U <user> -C -I -b -i db-test-867-prayer-content2.sql      (password through SQLCMDPASSWORD; prints Seq, CaseName, Expected, Actual, Pass)
SET NOCOUNT ON;
SET XACT_ABORT OFF;
GO

DECLARE @r TABLE (Seq int IDENTITY (1, 1), CaseName nvarchar(200), Expected nvarchar(200), Actual nvarchar(200), Pass AS (CASE WHEN Expected = Actual THEN 'Pass' ELSE 'FAIL' END));
DECLARE @x TABLE (Result int);
DECLARE @far8 date = DATEADD(DAY, 8, DATEADD(YEAR, 5, CAST(SYSUTCDATETIME() AS date))), @d int, @p int, @p2 int, @u int, @today date = CAST(SYSUTCDATETIME() AS date), @far date = DATEADD(YEAR, 5, CAST(SYSUTCDATETIME() AS date)),
        @a int, @b int, @pl int, @n int, @l int, @c int;

BEGIN TRANSACTION;

INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ Content2 Test Diocese'); SET @d = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, IsMemberRegistrationEnabled)
VALUES (@d, N'ZT2P1', N'ZZ Content2 Parish', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'1', 0); SET @p = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, IsMemberRegistrationEnabled)
VALUES (@d, N'ZT2P2', N'ZZ Content2 Other Parish', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'1', 0); SET @p2 = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.pc2.staff@test.local', 0x01, N'Sam', N'Staff', 7);
SET @u = SCOPE_IDENTITY();

-- Daily readings ----------------------------------------------------------------------------------------------------------------------------------------------------
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_ParishDailyReading_Manage @ActionId = 2, @ParishId = @p, @UserId = @u, @Id = 0, @ReadingDate = @far, @Kind = 5, @Reference = N'ZZ Luke 1', @Summary = NULL, @Text = N'Text', @TextNote = NULL;
SELECT @a = Result FROM @x;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'reading add: Result is the id, values stored, creator stamped', N'1 | ZZ Luke 1 | 5 | 1', CONCAT(CASE WHEN @a > 0 THEN 1 ELSE 0 END, N' | ', Reference, N' | ', Kind, N' | ', CASE WHEN CreatedBy = @u AND UpdatedBy IS NULL THEN 1 ELSE 0 END)
FROM Parish.MassReading WHERE Id = @a AND ParishId = @p;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_ParishDailyReading_Manage @ActionId = 2, @ParishId = @p, @UserId = @u, @Id = 0, @ReadingDate = @far, @Kind = 5, @Reference = N'ZZ Dup';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'reading add: same date and kind again -> -1', N'-1', CAST(Result AS nvarchar(10)) FROM @x;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_ParishDailyReading_Manage @ActionId = 2, @ParishId = @p2, @UserId = @u, @Id = 0, @ReadingDate = @far, @Kind = 5, @Reference = N'ZZ Other';
SELECT @b = Result FROM @x;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'reading add: another parish may use the same date and kind', N'1', CAST(CASE WHEN @b > 0 THEN 1 ELSE 0 END AS nvarchar(10));
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_ParishDailyReading_Manage @ActionId = 2, @ParishId = @p, @UserId = @u, @Id = @a, @ReadingDate = @far, @Kind = 5, @Reference = N'ZZ Luke 1 Changed', @Text = N'New';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'reading change: Result is the id, values replaced, updater stamped', N'1 | ZZ Luke 1 Changed | 1', CONCAT(CASE WHEN (SELECT Result FROM @x) = @a THEN 1 ELSE 0 END, N' | ', Reference, N' | ', CASE WHEN UpdatedBy = @u AND UpdatedAt IS NOT NULL THEN 1 ELSE 0 END)
FROM Parish.MassReading WHERE Id = @a;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_ParishDailyReading_Manage @ActionId = 2, @ParishId = @p, @UserId = @u, @Id = @b, @ReadingDate = @far, @Kind = 5, @Reference = N'Hijacked';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'reading change: a row of another parish -> 0, unchanged', N'0 | ZZ Other', CONCAT((SELECT Result FROM @x), N' | ', Reference) FROM Parish.MassReading WHERE Id = @b;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_ParishDailyReading_Manage @ActionId = 3, @ParishId = @p, @UserId = @u, @Id = @a;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'reading delete: soft -> 1', N'1 | 1', CONCAT((SELECT Result FROM @x), N' | ', IsDeleted) FROM Parish.MassReading WHERE Id = @a;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_ParishDailyReading_Manage @ActionId = 3, @ParishId = @p, @UserId = @u, @Id = @a;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'reading delete: again -> 0', N'0', CAST(Result AS nvarchar(10)) FROM @x;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_ParishDailyReading_Manage @ActionId = 2, @ParishId = @p, @UserId = @u, @Id = 0, @ReadingDate = @far, @Kind = 5, @Reference = N'ZZ Again';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'reading add: a deleted slot can be added again', N'1', CAST(CASE WHEN Result > 0 THEN 1 ELSE 0 END AS nvarchar(10)) FROM @x;
PRINT N'-- readings of the parish, date descending (expected: one row, ZZ Again; then TotalCount 1)';
EXEC Parish.usp_ParishDailyReading_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @PageNumber = 1, @PageSize = 10, @Search = N'ZZ', @SortBy = N'date', @SortDescending = 1;

-- Reading plans -----------------------------------------------------------------------------------------------------------------------------------------------------
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_ParishReadingPlan_Manage @ActionId = 2, @ParishId = @p, @UserId = @u, @Id = 0, @Title = N'ZZ Plan', @Description = NULL, @StartDate = @far, @EndDate = @far, @IsActive = 1,
    @ItemsJson = N'[{"Reference":"Mark 1","Title":"One"},{"Reference":"Mark 2","Title":null},{"Reference":"Mark 3","Title":"Three"}]';
SELECT @pl = Result FROM @x;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'plan add: Result is the id, three items in order', N'1 | 3 | Mark 1,Mark 2,Mark 3',
    CONCAT(CASE WHEN @pl > 0 THEN 1 ELSE 0 END, N' | ', COUNT(1), N' | ', STRING_AGG(Reference, N',') WITHIN GROUP (ORDER BY Position)) FROM Parish.ReadingPlanItem WHERE PlanId = @pl;
INSERT INTO Parish.ReadingPlanProgress (PlanId, UserId, Position) VALUES (@pl, @u, 1), (@pl, @u, 3);
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_ParishReadingPlan_Manage @ActionId = 2, @ParishId = @p, @UserId = @u, @Id = @pl, @Title = N'ZZ Plan Changed', @StartDate = @far, @EndDate = @far, @IsActive = 1,
    @ItemsJson = N'[{"Reference":"Mark 1 edited","Title":"One"},{"Reference":"Mark 2","Title":null}]';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'plan change: items replaced by position, the dropped third item and its progress are gone, the kept first progress stays', N'1 | 2 | Mark 1 edited,Mark 2 | 1',
    CONCAT(CASE WHEN (SELECT Result FROM @x) = @pl THEN 1 ELSE 0 END, N' | ', COUNT(1), N' | ', STRING_AGG(Reference, N',') WITHIN GROUP (ORDER BY Position), N' | ', (SELECT COUNT(1) FROM Parish.ReadingPlanProgress WHERE PlanId = @pl))
FROM Parish.ReadingPlanItem WHERE PlanId = @pl;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_ParishReadingPlan_Manage @ActionId = 2, @ParishId = @p2, @UserId = @u, @Id = @pl, @Title = N'Hijacked', @StartDate = @far, @EndDate = @far, @IsActive = 1, @ItemsJson = N'[{"Reference":"x","Title":null}]';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'plan change: through another parish -> 0, title and items stay', N'0 | ZZ Plan Changed | 2', CONCAT((SELECT Result FROM @x), N' | ', Title, N' | ', (SELECT COUNT(1) FROM Parish.ReadingPlanItem WHERE PlanId = @pl)) FROM Parish.ReadingPlan WHERE Id = @pl;
PRINT N'-- plan get one (expected: header ZZ Plan Changed, then two items) and list (ItemCount 2)';
EXEC Parish.usp_ParishReadingPlan_Manage @ActionId = 4, @ParishId = @p, @UserId = @u, @Id = @pl;
EXEC Parish.usp_ParishReadingPlan_Manage @ActionId = 1, @ParishId = @p, @UserId = @u, @PageNumber = 1, @PageSize = 10, @Search = N'ZZ', @SortBy = N'title', @SortDescending = 0;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_ParishReadingPlan_Manage @ActionId = 3, @ParishId = @p, @UserId = @u, @Id = @pl;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'plan delete: soft -> 1', N'1 | 1', CONCAT((SELECT Result FROM @x), N' | ', IsDeleted) FROM Parish.ReadingPlan WHERE Id = @pl;

-- Novenas -----------------------------------------------------------------------------------------------------------------------------------------------------------
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_ParishNovena_Manage @ActionId = 2, @ParishId = @p, @UserId = @u, @Id = 0, @Title = N'ZZ Novena', @StartDate = @far, @EndDate = @far8, @Prayer = N'Prayer', @Note = NULL, @FeastNote = NULL, @IsActive = 1;
SELECT @n = Result FROM @x;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'novena add: Result is the id, values stored, creator stamped', N'1 | ZZ Novena | 1', CONCAT(CASE WHEN @n > 0 THEN 1 ELSE 0 END, N' | ', Title, N' | ', CASE WHEN CreatedBy = @u THEN 1 ELSE 0 END) FROM Parish.Novena WHERE Id = @n AND ParishId = @p;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_ParishNovena_Manage @ActionId = 2, @ParishId = @p, @UserId = @u, @Id = @n, @Title = N'ZZ Novena Changed', @StartDate = @far, @EndDate = @far8, @Prayer = N'Prayer 2', @IsActive = 0;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'novena change: values replaced, switched off, updater stamped', N'1 | ZZ Novena Changed | 0 | 1', CONCAT(CASE WHEN (SELECT Result FROM @x) = @n THEN 1 ELSE 0 END, N' | ', Title, N' | ', IsActive, N' | ', CASE WHEN UpdatedBy = @u THEN 1 ELSE 0 END) FROM Parish.Novena WHERE Id = @n;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_ParishNovena_Manage @ActionId = 3, @ParishId = @p2, @UserId = @u, @Id = @n;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'novena delete: through another parish -> 0, still there', N'0 | 0', CONCAT((SELECT Result FROM @x), N' | ', IsDeleted) FROM Parish.Novena WHERE Id = @n;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_ParishNovena_Manage @ActionId = 3, @ParishId = @p, @UserId = @u, @Id = @n;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'novena delete: soft -> 1', N'1 | 1', CONCAT((SELECT Result FROM @x), N' | ', IsDeleted) FROM Parish.Novena WHERE Id = @n;

-- Liturgical days ---------------------------------------------------------------------------------------------------------------------------------------------------
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_LiturgicalDay_Manage @ActionId = 2, @ParishId = @p, @UserId = @u, @Id = 0, @DayDate = @far, @Title = N'ZZ Feast', @ShortName = NULL, @Season = N'Advent', @Colour = N'Violet', @Quote = NULL, @QuoteSource = NULL, @Details = NULL;
SELECT @l = Result FROM @x;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'day add: Result is the id, values stored', N'1 | ZZ Feast | Violet', CONCAT(CASE WHEN @l > 0 THEN 1 ELSE 0 END, N' | ', Title, N' | ', Colour) FROM Parish.LiturgicalDay WHERE Id = @l AND ParishId = @p;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_LiturgicalDay_Manage @ActionId = 2, @ParishId = @p, @UserId = @u, @Id = 0, @DayDate = @far, @Title = N'ZZ Dup';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'day add: the same date again -> -1', N'-1', CAST(Result AS nvarchar(10)) FROM @x;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_LiturgicalDay_Manage @ActionId = 2, @ParishId = @p, @UserId = @u, @Id = @l, @DayDate = @far, @Title = N'ZZ Feast Changed', @Season = N'Advent';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'day change: values replaced, updater stamped', N'1 | ZZ Feast Changed | 1', CONCAT(CASE WHEN (SELECT Result FROM @x) = @l THEN 1 ELSE 0 END, N' | ', Title, N' | ', CASE WHEN UpdatedBy = @u THEN 1 ELSE 0 END) FROM Parish.LiturgicalDay WHERE Id = @l;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_LiturgicalDay_Manage @ActionId = 2, @ParishId = @p2, @UserId = @u, @Id = @l, @DayDate = @far, @Title = N'Hijacked';
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'day change: through another parish -> 0', N'0 | ZZ Feast Changed', CONCAT((SELECT Result FROM @x), N' | ', Title) FROM Parish.LiturgicalDay WHERE Id = @l;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_LiturgicalDay_Manage @ActionId = 3, @ParishId = @p, @UserId = @u, @Id = @l;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'day delete: soft -> 1', N'1 | 1', CONCAT((SELECT Result FROM @x), N' | ', IsDeleted) FROM Parish.LiturgicalDay WHERE Id = @l;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_LiturgicalDay_Manage @ActionId = 3, @ParishId = @p, @UserId = @u, @Id = @l;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'day delete: again -> 0', N'0', CAST(Result AS nvarchar(10)) FROM @x;

-- Resources ---------------------------------------------------------------------------------------------------------------------------------------------------------
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_CatholicResource_Manage @ActionId = 2, @ParishId = @p, @UserId = @u, @Id = 0, @Kind = 1, @Title = N'ZZ Link', @Description = NULL, @Url = N'https://example.test', @SortOrder = 3;
SELECT @c = Result FROM @x;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'resource add: Result is the id, values stored, creator stamped', N'1 | ZZ Link | 3 | 1', CONCAT(CASE WHEN @c > 0 THEN 1 ELSE 0 END, N' | ', Title, N' | ', SortOrder, N' | ', CASE WHEN CreatedBy = @u THEN 1 ELSE 0 END) FROM Parish.CatholicResource WHERE Id = @c AND ParishId = @p;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_CatholicResource_Manage @ActionId = 2, @ParishId = @p, @UserId = @u, @Id = @c, @Kind = 2, @Title = N'ZZ Item', @Url = NULL, @SortOrder = 1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'resource change: values replaced, updater stamped', N'1 | ZZ Item | 2 | 1', CONCAT(CASE WHEN (SELECT Result FROM @x) = @c THEN 1 ELSE 0 END, N' | ', Title, N' | ', Kind, N' | ', CASE WHEN UpdatedBy = @u THEN 1 ELSE 0 END) FROM Parish.CatholicResource WHERE Id = @c;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_CatholicResource_Manage @ActionId = 2, @ParishId = @p2, @UserId = @u, @Id = @c, @Kind = 1, @Title = N'Hijacked', @SortOrder = 1;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'resource change: through another parish -> 0', N'0 | ZZ Item', CONCAT((SELECT Result FROM @x), N' | ', Title) FROM Parish.CatholicResource WHERE Id = @c;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_CatholicResource_Manage @ActionId = 3, @ParishId = @p, @UserId = @u, @Id = @c;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'resource delete: soft -> 1', N'1 | 1', CONCAT((SELECT Result FROM @x), N' | ', IsDeleted) FROM Parish.CatholicResource WHERE Id = @c;
DELETE FROM @x; INSERT INTO @x EXEC Parish.usp_CatholicResource_Manage @ActionId = 3, @ParishId = @p, @UserId = @u, @Id = @c;
INSERT INTO @r (CaseName, Expected, Actual) SELECT N'resource delete: again -> 0', N'0', CAST(Result AS nvarchar(10)) FROM @x;

ROLLBACK TRANSACTION;

-- Unknown actions (outside the transaction: a THROW is caught here and recorded) ---------------------------------------------------------------------------------------
DECLARE @t TABLE (ProcName nvarchar(100));
INSERT INTO @t VALUES (N'Parish.usp_ParishDailyReading_Manage'), (N'Parish.usp_ParishReadingPlan_Manage'), (N'Parish.usp_ParishNovena_Manage'), (N'Parish.usp_LiturgicalDay_Manage'), (N'Parish.usp_CatholicResource_Manage');
DECLARE @proc nvarchar(100), @sql nvarchar(400);
DECLARE cur CURSOR LOCAL FAST_FORWARD FOR SELECT ProcName FROM @t;
OPEN cur; FETCH NEXT FROM cur INTO @proc;
WHILE @@FETCH_STATUS = 0
BEGIN
    SET @sql = N'EXEC ' + @proc + N' @ActionId = 99, @ParishId = 1, @UserId = 1;';
    BEGIN TRY EXEC (@sql); INSERT INTO @r (CaseName, Expected, Actual) VALUES (@proc + N': unknown ActionId throws 50001', N'50001', N'no error'); END TRY
    BEGIN CATCH INSERT INTO @r (CaseName, Expected, Actual) VALUES (@proc + N': unknown ActionId throws 50001', N'50001', CAST(ERROR_NUMBER() AS nvarchar(10))); END CATCH
    FETCH NEXT FROM cur INTO @proc;
END
CLOSE cur; DEALLOCATE cur;

SELECT Seq, CaseName, Expected, Actual, Pass FROM @r ORDER BY Seq;
GO
