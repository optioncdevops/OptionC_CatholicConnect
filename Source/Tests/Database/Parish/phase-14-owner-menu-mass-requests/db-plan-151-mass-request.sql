-- Plan check of script 151 (Parish.usp_MassRequest_Manage rewritten for speed): the list (action 5, also the rows of report 75) with every filter and search shape, the role 10
-- list and search, get by id, the duplicate check of an insert and the member lookup (action 8), on ONE fictional parish holding 10,000 families, 100,000 members and 100,000 mass
-- requests (two thirds for members, one third for visitors, spread over three years of request dates), all inserted inside ONE transaction that is rolled back at the end (the
-- last query proves the rows are gone). The data is the data of db-plan-149-mass-request.sql, so the figures compare.
-- Every shape is called 12 times: the first call ("cold") compiles and, on this freshly loaded data, also builds or refreshes the column statistics the statement needs (a
-- synchronous auto update after 100,000 inserts: much of the 149 figures was this one-off cost); the second call prints the logical reads (STATISTICS IO); the next 10 calls
-- give the steady state of a live database ("warm", the average of one call), the figure recorded in the script header. The summary at the end lists both times per shape.
-- Run on the shared development database (connection values only from the user-secrets of the Parish API, the password through SQLCMDPASSWORD, never in a file):
--   sqlcmd -C -I -b -S <server> -U <user> -d optionccom_parish -i db-plan-151-mass-request.sql
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @d int, @p int, @u int, @memberUser int, @firstFamily int, @firstMember int, @ownMember int, @someId int, @t0 datetime2, @n int = 100000;
INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ MassRequest Plan Diocese'); SET @d = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, IsMemberRegistrationEnabled)
VALUES (@d, N'ZMRPLAN', N'ZZ MR Plan Parish', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'1', 0); SET @p = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.mrplan.staff@plan.local', 0x01, N'Plan', N'Staff', 1);
SET @u = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.mrplan.member@plan.local', 0x01, N'Plan', N'Member', 10);
SET @memberUser = SCOPE_IDENTITY();

;WITH k AS (SELECT TOP (10000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects a CROSS JOIN sys.all_objects b)
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId)
SELECT @p, CONCAT(N'ZPF', i), CONCAT(N'PlanFamily', RIGHT(CONCAT(N'0000', (i * 7919) % 10007), 5)), N'1', CONCAT(N'zz.mrplan.f', i, N'@plan.local'), N'1', N'T', N'1', 1 FROM k;
SET @firstFamily = (SELECT MIN(Id) FROM Parish.Family WHERE ParishId = @p);

;WITH k AS (SELECT TOP (@n) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects a CROSS JOIN sys.all_objects b)
INSERT INTO Parish.Member (ParishId, FamilyId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId)
SELECT @p, @firstFamily + (i % 10000), CONCAT(N'ZPM', i), CONCAT(N'First', i % 5000), CONCAT(N'Last', RIGHT(CONCAT(N'0000', (i * 7) % 9973), 4)), '1980-01-01', i % 2, 1, 1, N'5550000', 1 FROM k;
SET @firstMember = (SELECT MIN(Id) FROM Parish.Member WHERE ParishId = @p);
SET @ownMember = @firstMember + 17;
UPDATE Parish.Member SET UserId = @memberUser WHERE Id = @ownMember;

;WITH k AS (SELECT TOP (@n) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i FROM sys.all_objects a CROSS JOIN sys.all_objects b)
INSERT INTO Parish.MassRequest (ParishId, ChurchId, RequesterKind, FamilyId, MemberId, FirstName, LastName, Email, Mobile, DedicatedTo, Intention, FirstChoiceDate, Status, CreatedAt, CreatedBy)
SELECT @p, @p, CASE WHEN i % 3 = 0 THEN 2 ELSE 3 END,
       CASE WHEN i % 3 = 0 THEN NULL ELSE @firstFamily + ((CASE WHEN i % 50 = 1 THEN 17 ELSE i % @n END) % 10000) END,
       CASE WHEN i % 3 = 0 THEN NULL WHEN i % 50 = 1 THEN @ownMember ELSE @firstMember + (i % @n) END,
       CONCAT(N'First', i % 5000), CONCAT(N'Last', RIGHT(CONCAT(N'0000', (i * 7) % 9973), 4)), N'plan@plan.local', N'5550000', N'Dedicated', CONCAT(N'Intention ', i % 100),
       DATEADD(DAY, i % 1100, '2024-01-01'), 1 + (i % 3), DATEADD(MINUTE, -i * 15, SYSUTCDATETIME()), @u
FROM k;
SET @someId = (SELECT MAX(Id) FROM Parish.MassRequest WHERE ParishId = @p) - 500;
DECLARE @all int = (SELECT COUNT(1) FROM Parish.MassRequest WHERE ParishId = @p), @own int = (SELECT COUNT(1) FROM Parish.MassRequest WHERE MemberId = @ownMember);
PRINT CONCAT(N'rows: ', @all, N' requests, ', @own, N' of the role 10 member');
DECLARE @from date = DATEADD(MONTH, -2, CAST(SYSUTCDATETIME() AS date)), @to date = DATEADD(MONTH, -1, CAST(SYSUTCDATETIME() AS date));
DECLARE @dupDate date = (SELECT TOP (1) FirstChoiceDate FROM Parish.MassRequest WHERE MemberId = @ownMember AND Status <> 3 AND IsDeleted = 0);

-- The shapes measured; each is one EXEC run through sp_executesql with the values above.
DECLARE @Shape TABLE (Code char(1) NOT NULL PRIMARY KEY, Label nvarchar(200) NOT NULL, Sql nvarchar(max) NOT NULL);
INSERT INTO @Shape (Code, Label, Sql) VALUES
('A', N'5 list, page 1 of 20, default order (newest first)', N'EXEC Parish.usp_MassRequest_Manage @ActionId = 5, @ParishId = @p, @UserId = @u, @RoleId = 1, @PageNumber = 1, @PageSize = 20;'),
('B', N'5 list, page 5,000 of 20', N'EXEC Parish.usp_MassRequest_Manage @ActionId = 5, @ParishId = @p, @UserId = @u, @RoleId = 1, @PageNumber = 5000, @PageSize = 20;'),
('C', N'5 list, status 1 + request dates of one month (report 75 shape, page of 100)', N'EXEC Parish.usp_MassRequest_Manage @ActionId = 5, @ParishId = @p, @UserId = @u, @RoleId = 1, @Status = 1, @FromDate = @from, @ToDate = @to, @PageNumber = 1, @PageSize = 100;'),
('D', N'5 list, status 2 only, page 1 of 20', N'EXEC Parish.usp_MassRequest_Manage @ActionId = 5, @ParishId = @p, @UserId = @u, @RoleId = 1, @Status = 2, @PageNumber = 1, @PageSize = 20;'),
('E', N'5 list, search "Last12" sorted by firstChoiceDate', N'EXEC Parish.usp_MassRequest_Manage @ActionId = 5, @ParishId = @p, @UserId = @u, @RoleId = 1, @Search = N''Last12'', @SortBy = N''firstChoiceDate'', @PageNumber = 1, @PageSize = 20;'),
('F', N'5 list, search "Intention 7" (11 of 100 intentions), default order', N'EXEC Parish.usp_MassRequest_Manage @ActionId = 5, @ParishId = @p, @UserId = @u, @RoleId = 1, @Search = N''Intention 7'', @PageNumber = 1, @PageSize = 20;'),
('G', N'5 list, search "Last12" + status 1 + one month (report 75 with a search)', N'EXEC Parish.usp_MassRequest_Manage @ActionId = 5, @ParishId = @p, @UserId = @u, @RoleId = 1, @Search = N''Last12'', @Status = 1, @FromDate = @from, @ToDate = @to, @PageNumber = 1, @PageSize = 100;'),
('H', N'5 list, role 10 member (own requests only)', N'EXEC Parish.usp_MassRequest_Manage @ActionId = 5, @ParishId = @p, @UserId = @memberUser, @RoleId = 10, @PageNumber = 1, @PageSize = 20;'),
('I', N'5 list, role 10 member, search "Intention 1"', N'EXEC Parish.usp_MassRequest_Manage @ActionId = 5, @ParishId = @p, @UserId = @memberUser, @RoleId = 10, @Search = N''Intention 1'', @PageNumber = 1, @PageSize = 20;'),
('J', N'4 get by id', N'EXEC Parish.usp_MassRequest_Manage @ActionId = 4, @ParishId = @p, @UserId = @u, @RoleId = 1, @Id = @someId;'),
('K', N'1 insert refused by the duplicate check (-99 expected)', N'EXEC Parish.usp_MassRequest_Manage @ActionId = 1, @ParishId = @p, @UserId = @memberUser, @RoleId = 10, @Intention = N''Plan'', @FirstChoiceDate = @dupDate;'),
('L', N'8 member lookup, page 1, no search', N'EXEC Parish.usp_MassRequest_Manage @ActionId = 8, @ParishId = @p, @UserId = @u, @RoleId = 1, @PageNumber = 1, @PageSize = 20;'),
('M', N'8 member lookup, search "Last123" (last name)', N'EXEC Parish.usp_MassRequest_Manage @ActionId = 8, @ParishId = @p, @UserId = @u, @RoleId = 1, @Search = N''Last123'', @PageNumber = 1, @PageSize = 20;'),
('N', N'8 member lookup, search "PlanFamily0123" (family name)', N'EXEC Parish.usp_MassRequest_Manage @ActionId = 8, @ParishId = @p, @UserId = @u, @RoleId = 1, @Search = N''PlanFamily0123'', @PageNumber = 1, @PageSize = 20;'),
('O', N'8 member lookup, search "ZPM1234" (code)', N'EXEC Parish.usp_MassRequest_Manage @ActionId = 8, @ParishId = @p, @UserId = @u, @RoleId = 1, @Search = N''ZPM1234'', @PageNumber = 1, @PageSize = 20;');

DECLARE @Params nvarchar(400) = N'@p int, @u int, @memberUser int, @someId int, @from date, @to date, @dupDate date';
DECLARE @Code char(1), @Label nvarchar(200), @Sql nvarchar(max), @cold int, @rep int, @Reps int = 10, @Summary nvarchar(max) = N'';
DECLARE shape CURSOR LOCAL FAST_FORWARD FOR SELECT Code, Label, Sql FROM @Shape ORDER BY Code;
OPEN shape;
FETCH NEXT FROM shape INTO @Code, @Label, @Sql;
WHILE @@FETCH_STATUS = 0
BEGIN
    PRINT CONCAT(N'=== ', @Code, N' ', @Label);
    -- the cold call (compile, statistics)
    SET @t0 = SYSDATETIME();
    EXEC sys.sp_executesql @Sql, @Params, @p = @p, @u = @u, @memberUser = @memberUser, @someId = @someId, @from = @from, @to = @to, @dupDate = @dupDate;
    SET @cold = DATEDIFF(MILLISECOND, @t0, SYSDATETIME());
    -- one call with the logical reads
    PRINT CONCAT(N'--- reads ', @Code);
    SET STATISTICS IO ON;
    EXEC sys.sp_executesql @Sql, @Params, @p = @p, @u = @u, @memberUser = @memberUser, @someId = @someId, @from = @from, @to = @to, @dupDate = @dupDate;
    SET STATISTICS IO OFF;
    -- the steady state: the average of @Reps calls (the clock ticks in steps of about 15 ms, so one call alone is not measured)
    SET @rep = 0;
    SET @t0 = SYSDATETIME();
    WHILE @rep < @Reps
    BEGIN
        EXEC sys.sp_executesql @Sql, @Params, @p = @p, @u = @u, @memberUser = @memberUser, @someId = @someId, @from = @from, @to = @to, @dupDate = @dupDate;
        SET @rep += 1;
    END
    SET @Summary += CONCAT(N'ms ', @Code, N': cold ', @cold, N', warm ', CAST(DATEDIFF(MICROSECOND, @t0, SYSDATETIME()) / 1000.0 / @Reps AS decimal(9, 1)), N'   ', @Label, NCHAR(13), NCHAR(10));
    FETCH NEXT FROM shape INTO @Code, @Label, @Sql;
END
CLOSE shape;
DEALLOCATE shape;
PRINT N'################ summary (ms of one call: cold = the first call, warm = the average of the next 10 calls)';
PRINT @Summary;

ROLLBACK TRANSACTION;
SELECT CONCAT(N'Rows left: ', (SELECT COUNT(1) FROM dbo.Diocese WHERE Name = N'ZZ MassRequest Plan Diocese') + (SELECT COUNT(1) FROM dbo.UserDetails WHERE Email LIKE N'zz.mrplan.%@plan.local')) AS Cleanup;
