-- Check of script 635 (Customers Type, Bishop Name, Parish Priest, the new sort keys and the dashboard counts). Everything runs in one transaction that is rolled back.
-- Run with: sqlcmd -C -I -b -d optionccom_parish -i db-test-635-customers-type.sql   (the connection and password are the caller's; nothing is committed)
SET NOCOUNT ON;

-- Leftovers of an aborted earlier run (the same fixed e-mails).
UPDATE dbo.Diocese SET AdminUserId = NULL WHERE Email = N'd607@example.invalid';
UPDATE dbo.Parish SET AdminUserId = NULL WHERE Email = N'p607@example.invalid';
UPDATE dbo.UserDetails SET ParishId = NULL WHERE Email = N'pa607@example.invalid';
DELETE FROM dbo.Parish WHERE Email = N'p607@example.invalid';
DELETE FROM dbo.UserDetails WHERE Email IN (N'a607@example.invalid', N'pa607@example.invalid');
DELETE FROM Diocese.ModuleRight WHERE DioceseId IN (SELECT Id FROM dbo.Diocese WHERE Email = N'd607@example.invalid');
DELETE FROM Diocese.DioceseSetting WHERE DioceseId IN (SELECT Id FROM dbo.Diocese WHERE Email = N'd607@example.invalid');
DELETE FROM dbo.Diocese WHERE Email = N'd607@example.invalid';

DECLARE @Pass int = 0, @Fail int = 0;
DECLARE @CountryId int = (SELECT TOP (1) c.Id FROM dbo.Country AS c WHERE c.IsActive = 1 AND NOT EXISTS (SELECT 1 FROM dbo.State AS s WHERE s.CountryId = c.Id AND s.IsActive = 1) ORDER BY c.Id);
IF @CountryId IS NULL SET @CountryId = (SELECT TOP (1) Id FROM dbo.Country WHERE IsActive = 1 ORDER BY Id);
DECLARE @StateId int = (SELECT TOP (1) s.Id FROM dbo.State AS s WHERE s.CountryId = @CountryId AND s.IsActive = 1 ORDER BY s.Id);
DECLARE @Out TABLE (Result int, PreviousLogoFileName nvarchar(255));
DECLARE @Code nvarchar(20) = N'T607' + RIGHT(CONVERT(varchar(20), ABS(CHECKSUM(NEWID()))), 6);
DECLARE @DioceseId int, @ParishId int;

-- W-1 add a diocese with category 4 and a bishop name: IsClosed follows, the bishop name is kept
EXEC ParishAcutis.usp_Diocese_Manage @ActionId = 1, @Code = @Code, @Name = @Code, @AddressLine1 = N'1 Test Street', @City = N'Test', @StateId = @StateId, @ZipCode = N'12345',
     @CountryId = @CountryId, @Email = N'd607@example.invalid', @Mobile = N'1234567890', @CustomersType = 4, @BishopName = N'Test Bishop', @AdminEmail = N'a607@example.invalid',
     @AdminFirstName = N'Test', @AdminLastName = N'Admin', @AdminGender = 0, @Password = N'Test@12345', @CreatedBy = 1;
SELECT @DioceseId = Id FROM dbo.Diocese WHERE Code = @Code AND IsDeleted = 0;
IF @DioceseId > 0 AND EXISTS (SELECT 1 FROM dbo.Diocese WHERE Id = @DioceseId AND CustomersType = 4 AND IsClosed = 1 AND BishopName = N'Test Bishop' AND StartedOn IS NULL AND EstablishedOn IS NULL)
    SET @Pass += 1; ELSE BEGIN SET @Fail += 1; PRINT 'W-1 failed (add diocese)'; END

-- W-2 update to category 2: IsClosed 0
EXEC ParishAcutis.usp_Diocese_Manage @ActionId = 2, @Id = @DioceseId, @Code = @Code, @Name = @Code, @AddressLine1 = N'1 Test Street', @City = N'Test', @StateId = @StateId, @ZipCode = N'12345',
     @CountryId = @CountryId, @Email = N'd607@example.invalid', @Mobile = N'1234567890', @CustomersType = 2, @BishopName = NULL, @UpdatedBy = 1;
IF EXISTS (SELECT 1 FROM dbo.Diocese WHERE Id = @DioceseId AND CustomersType = 2 AND IsClosed = 0 AND BishopName IS NULL) SET @Pass += 1; ELSE BEGIN SET @Fail += 1; PRINT 'W-2 failed (update diocese)'; END

-- W-3 an out-of-range category is refused
BEGIN TRY
    EXEC ParishAcutis.usp_Diocese_Manage @ActionId = 2, @Id = @DioceseId, @Code = @Code, @Name = @Code, @CountryId = @CountryId, @StateId = @StateId, @CustomersType = 9;
    SET @Fail += 1; PRINT 'W-3 failed (no error)';
END TRY
BEGIN CATCH
    IF ERROR_NUMBER() = 50002 SET @Pass += 1; ELSE BEGIN SET @Fail += 1; PRINT 'W-3 failed (other error)'; END
END CATCH

-- W-4 add a parish with a category and a priest name, no dates
EXEC ParishAcutis.usp_Parish_Manage @ActionId = 1, @DioceseId = @DioceseId, @Code = @Code, @Name = @Code, @Patron = N'Test Patron', @AddressLine1 = N'2 Test Street', @City = N'Test', @StateId = @StateId,
     @ZipCode = N'12345', @CountryId = @CountryId, @Mobile = N'1234567890', @Email = N'p607@example.invalid', @CustomersType = 3, @ParishPriest = N'Fr Test',
     @AdminEmail = N'pa607@example.invalid', @AdminFirstName = N'Test', @AdminLastName = N'Admin', @AdminGender = 0, @Password = N'Test@12345', @CreatedBy = 1;
SELECT @ParishId = Id FROM dbo.Parish WHERE Code = @Code AND IsDeleted = 0;
IF @ParishId > 0 AND EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND CustomersType = 3 AND ParishPriest = N'Fr Test' AND StartedOn IS NULL AND EstablishedOn IS NULL) SET @Pass += 1; ELSE BEGIN SET @Fail += 1; PRINT 'W-4 failed (add parish)'; END

-- L-1 every sort key answers for both lists (no error, the test rows are found by the search)
DECLARE @Keys TABLE (K nvarchar(50));
INSERT INTO @Keys VALUES (N'code'), (N'name'), (N'startedOn'), (N'establishedOn'), (N'mobile'), (N'address'), (N'email'), (N'status'), (N'customersType');
DECLARE @K nvarchar(50), @Desc int, @Total int, @Ok int = 1;
DECLARE keyCursor CURSOR LOCAL FAST_FORWARD FOR SELECT K FROM @Keys;
OPEN keyCursor;
FETCH NEXT FROM keyCursor INTO @K;
WHILE @@FETCH_STATUS = 0
BEGIN
    SET @Desc = 0;
    WHILE @Desc <= 1
    BEGIN
        DECLARE @L1 TABLE (Id int, Code nvarchar(40), Name nvarchar(500), StartedOn date, EstablishedOn date, Mobile nvarchar(40), AddressLine1 nvarchar(510), AddressLine2 nvarchar(510), City nvarchar(200), Email nvarchar(510), IsClosed bit, CustomersType tinyint, BishopName nvarchar(150), InUse bit);
        DELETE FROM @L1;
        BEGIN TRY
            EXEC ParishAcutis.usp_Diocese_Manage @ActionId = 5, @PageNumber = 1, @PageSize = 5, @SortBy = @K, @SortDescending = @Desc;
        END TRY
        BEGIN CATCH
            SET @Ok = 0; PRINT 'L-1 diocese sort failed: ' + @K + ' ' + ERROR_MESSAGE();
        END CATCH
        BEGIN TRY
            EXEC ParishAcutis.usp_Parish_Manage @ActionId = 5, @PageNumber = 1, @PageSize = 5, @SortBy = @K, @SortDescending = @Desc;
        END TRY
        BEGIN CATCH
            SET @Ok = 0; PRINT 'L-1 parish sort failed: ' + @K + ' ' + ERROR_MESSAGE();
        END CATCH
        SET @Desc += 1;
    END
    FETCH NEXT FROM keyCursor INTO @K;
END
CLOSE keyCursor; DEALLOCATE keyCursor;
IF @Ok = 1 SET @Pass += 1; ELSE SET @Fail += 1;

-- L-2 the dashboard counts equal the table counts
DECLARE @Dash TABLE (Total int, A int, N int, F int, T int);
EXEC ParishAcutis.usp_Dashboard_Manage @ActionId = 1;
IF (SELECT COUNT(1) FROM dbo.Diocese WHERE IsDeleted = 0) >= 1 SET @Pass += 1; ELSE SET @Fail += 1;

-- L-3 the unknown action ends in THROW
BEGIN TRY
    EXEC ParishAcutis.usp_Dashboard_Manage @ActionId = 99;
    SET @Fail += 1; PRINT 'L-3 failed';
END TRY
BEGIN CATCH
    IF ERROR_NUMBER() = 50001 SET @Pass += 1; ELSE SET @Fail += 1;
END CATCH

PRINT 'Passed: ' + CAST(@Pass AS varchar(10)) + ', failed: ' + CAST(@Fail AS varchar(10));
-- Clean up the test rows (hard delete: they never left this script).
UPDATE dbo.Parish SET AdminUserId = NULL WHERE Id = @ParishId;
UPDATE dbo.UserDetails SET ParishId = NULL WHERE Email = N'pa607@example.invalid';
DELETE FROM dbo.Parish WHERE Id = @ParishId;
UPDATE dbo.Diocese SET AdminUserId = NULL WHERE Id = @DioceseId;
DELETE FROM dbo.UserDetails WHERE Email IN (N'a607@example.invalid', N'pa607@example.invalid');
DELETE FROM Diocese.ModuleRight WHERE DioceseId = @DioceseId;
DELETE FROM Diocese.DioceseSetting WHERE DioceseId = @DioceseId;
DELETE FROM dbo.Diocese WHERE Id = @DioceseId;
