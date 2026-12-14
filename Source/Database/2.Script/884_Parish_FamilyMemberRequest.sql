-- Family member requests of the member portal (owner request 2026-12-14): the Head of Family asks from the Family Profile page for a new member of the family;
-- the request goes to the parish's New Registrations page (Member Requests) and, once approved, the person is a member of that family. Every registration
-- also says where it came from (owner choice: two values, shown on the New Registrations page only): Application or Public Registration.
--
-- Parish.Registration.IsFromApplication   new bit NOT NULL, default 0: 1 = sent from inside the application (a Head of Family's request), 0 = the public
--                                         registration link. Rows already there came from the public link, so the default is right for them (no backfill).
-- Parish.Registration.SubmittedBy         new int NULL, FK to dbo.UserDetails: the account that sent an application request; NULL for the public link.
-- IX_Registration_Family                  new (FamilyId) INCLUDE (IsFromApplication, Status, SubmittedAt): the requests of one family (ActionId 10).
-- Parish.usp_Registration_Manage          re-created from the text of script 869 with these changes:
--   ActionId 2 (approve)  a request with IsFromApplication 1 joins the family kept on the request; the @FamilyId sent by the page is ignored for it.
--   ActionId 4 (get)      adds IsFromApplication and SubmittedByName to the first result set.
--   ActionId 5 (list)     adds IsFromApplication to the rows; the search also matches the words Application and Public Registration.
--   ActionId 9 (new)      a Head of Family's request (@ParishId, @UserId, @Members with one person). Results: the new registration id; 0 the account is not a
--                         member of a live family of the parish; -3 not the Head of Family; -9 the family is inactive; -10 not exactly one person; -15 a
--                         lookup is not valid; -96 the person is a member of the family already or has a waiting request (same names and date of birth);
--                         -97 a waiting member registration has the e-mail. The pastor gets a notification, as for the public link.
--   ActionId 10 (new)     the caller's requests: IsHead, then (head only) the family's application requests, newest first.
--   ActionId 11 (new)     the lists of the request dialog: prefixes, ethnicities, blood groups, relationship types.
--   An unknown ActionId now ends in THROW 50001 (it returned nothing before).
-- Every other ActionId and result code is the text of script 869 unchanged.
-- Depends on: 082, 099, 516, 869. Order rule: do not run 082, 099, 516 or 869 after this script without running this script again.
-- Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
GO

IF COL_LENGTH(N'Parish.Registration', N'IsFromApplication') IS NULL
    ALTER TABLE Parish.Registration ADD IsFromApplication bit NOT NULL CONSTRAINT DF_Registration_IsFromApplication DEFAULT (0);
GO

IF COL_LENGTH(N'Parish.Registration', N'SubmittedBy') IS NULL
    ALTER TABLE Parish.Registration ADD SubmittedBy int NULL CONSTRAINT FK_Registration_SubmittedBy FOREIGN KEY REFERENCES dbo.UserDetails (Id);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.Registration') AND name = N'IX_Registration_Family')
    CREATE NONCLUSTERED INDEX IX_Registration_Family ON Parish.Registration (FamilyId) INCLUDE (IsFromApplication, Status, SubmittedAt);
GO

-- Parish.usp_Registration_Manage: the text of script 869 plus the changes listed above.

CREATE OR ALTER PROCEDURE Parish.usp_Registration_Manage
    @ActionId                int,
    @ParishId                int                           = NULL,
    @UserId                  int                           = NULL,
    @RegistrationKey         uniqueidentifier              = NULL,
    @Id                      int                           = NULL,
    @Kind                    tinyint                       = NULL,
    @Status                  tinyint                       = NULL,
    @Name                    nvarchar(100)                 = NULL,
    @HomePhone               nvarchar(20)                  = NULL,
    @Email                   nvarchar(255)                 = NULL,
    @AddressLine1            nvarchar(255)                 = NULL,
    @AddressLine2            nvarchar(255)                 = NULL,
    @City                    nvarchar(100)                 = NULL,
    @StateId                 int                           = NULL,
    @ZipCode                 nvarchar(10)                  = NULL,
    @CountryId               int                           = NULL,
    @IsMailingSameAsPhysical bit                           = 1,
    @MailingAddressLine1     nvarchar(255)                 = NULL,
    @MailingAddressLine2     nvarchar(255)                 = NULL,
    @MailingCity             nvarchar(100)                 = NULL,
    @MailingStateId          int                           = NULL,
    @MailingZipCode          nvarchar(10)                  = NULL,
    @MailingCountryId        int                           = NULL,
    @Members                 Parish.RegistrationMemberType READONLY,
    @FamilyId                int                           = NULL,
    @Reason                  nvarchar(500)                 = NULL,
    @PageNumber              int                           = 1,
    @PageSize                int                           = 10,
    @Search                  nvarchar(100)                 = NULL,
    @SortBy                  nvarchar(50)                  = NULL,
    @SortDescending          bit                           = 0
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @SearchPattern nvarchar(402) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    DECLARE @FamilyKind tinyint = 1, @MemberKind tinyint = 2, @MaxMembers int = 50;

    IF @ActionId = 1
    BEGIN
        DECLARE @IsOpen bit, @PastorId int;
        SELECT @ParishId = p.Id, @IsOpen = p.IsMemberRegistrationEnabled, @PastorId = p.PastorId
        FROM Parish.ParishSetting AS ps
             INNER JOIN dbo.Parish AS p ON p.Id = ps.ParishId
        WHERE ps.RegistrationKey = @RegistrationKey AND p.MainParishId IS NULL AND p.IsDeleted = 0;

        IF @ParishId IS NULL
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF @IsOpen = 0
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END

        DECLARE @MemberCount int = (SELECT COUNT(1) FROM @Members);
        IF @Kind IS NULL OR @Kind NOT IN (1, 2) OR @MemberCount = 0 OR @MemberCount > @MaxMembers OR (@Kind = @MemberKind AND @MemberCount <> 1)
        BEGIN
            SELECT -10 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM @Members AS m
                   WHERE (m.PrefixId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Prefix WHERE Id = m.PrefixId AND IsActive = 1))
                      OR NOT EXISTS (SELECT 1 FROM dbo.Ethnicity WHERE Id = m.EthnicityId AND IsActive = 1)
                      OR NOT EXISTS (SELECT 1 FROM Parish.RelationshipType WHERE Id = m.RelationshipTypeId AND IsActive = 1)
                      OR (m.BloodGroupId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.BloodGroup WHERE Id = m.BloodGroupId AND IsActive = 1))
                      OR (m.StudyLevelId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Parish.StudyLevel WHERE Id = m.StudyLevelId AND ParishId = @ParishId))
                      OR (m.ProgramId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Parish.Program WHERE Id = m.ProgramId AND ParishId = @ParishId
                                                                   AND (m.StudyLevelId IS NULL OR StudyLevelId IS NULL OR StudyLevelId = m.StudyLevelId)))
                      OR (m.OccupationId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Parish.Occupation WHERE Id = m.OccupationId AND ParishId = @ParishId))
                      OR m.AnnualIncome < 0)
        BEGIN
            SELECT -15 AS Result;
            RETURN;
        END

        IF @Kind = @FamilyKind
        BEGIN
            IF NOT EXISTS (SELECT 1 FROM dbo.Country WHERE Id = @CountryId AND IsActive = 1)
               OR (@IsMailingSameAsPhysical = 0 AND NOT EXISTS (SELECT 1 FROM dbo.Country WHERE Id = @MailingCountryId AND IsActive = 1))
            BEGIN
                SELECT -15 AS Result;
                RETURN;
            END

            IF (@StateId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.State WHERE Id = @StateId AND CountryId = @CountryId AND IsActive = 1))
               OR (@IsMailingSameAsPhysical = 0 AND @MailingStateId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.State WHERE Id = @MailingStateId AND CountryId = @MailingCountryId AND IsActive = 1))
            BEGIN
                SELECT -6 AS Result;
                RETURN;
            END

            IF (@StateId IS NULL AND EXISTS (SELECT 1 FROM dbo.State WHERE CountryId = @CountryId AND IsActive = 1))
               OR (@IsMailingSameAsPhysical = 0 AND @MailingStateId IS NULL AND EXISTS (SELECT 1 FROM dbo.State WHERE CountryId = @MailingCountryId AND IsActive = 1))
            BEGIN
                SELECT -8 AS Result;
                RETURN;
            END

            IF @IsMailingSameAsPhysical = 1
            BEGIN
                SELECT @MailingAddressLine1 = NULL, @MailingAddressLine2 = NULL, @MailingCity = NULL, @MailingStateId = NULL, @MailingZipCode = NULL, @MailingCountryId = NULL;
            END
        END
        ELSE
        BEGIN
            -- A member registration keeps the member's name, e-mail and mobile in the registration row (the grid and the search read one column) and, since script
            -- 099 (P62), the member's own address: one address, no mailing address, checked like a family's; it is the address of the one-person family (P61).
            SELECT @Name = LEFT(m.LastName + N', ' + m.FirstName, 210), @Email = NULLIF(m.Email, N''), @HomePhone = m.Mobile FROM @Members AS m;

            IF NOT EXISTS (SELECT 1 FROM dbo.Country WHERE Id = @CountryId AND IsActive = 1)
            BEGIN
                SELECT -15 AS Result;
                RETURN;
            END

            IF @StateId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.State WHERE Id = @StateId AND CountryId = @CountryId AND IsActive = 1)
            BEGIN
                SELECT -6 AS Result;
                RETURN;
            END

            IF @StateId IS NULL AND EXISTS (SELECT 1 FROM dbo.State WHERE CountryId = @CountryId AND IsActive = 1)
            BEGIN
                SELECT -8 AS Result;
                RETURN;
            END

            SELECT @IsMailingSameAsPhysical = 1, @MailingAddressLine1 = NULL, @MailingAddressLine2 = NULL, @MailingCity = NULL, @MailingStateId = NULL,
                   @MailingZipCode = NULL, @MailingCountryId = NULL;
        END

        IF @Email IS NOT NULL
           AND ((@Kind = @FamilyKind AND EXISTS (SELECT 1 FROM Parish.Family WHERE Email = @Email AND IsDeleted = 0))
                OR EXISTS (SELECT 1 FROM Parish.Registration WHERE ParishId = @ParishId AND Email = @Email AND Kind = @Kind AND Status = 1))
        BEGIN
            SELECT -97 AS Result;
            RETURN;
        END

        DECLARE @NewId int;
        BEGIN TRY
            BEGIN TRANSACTION;

            INSERT INTO Parish.Registration (ParishId, Kind, Name, HomePhone, Email, AddressLine1, AddressLine2, City, StateId, ZipCode, CountryId, IsMailingSameAsPhysical,
                                             MailingAddressLine1, MailingAddressLine2, MailingCity, MailingStateId, MailingZipCode, MailingCountryId)
            VALUES (@ParishId, @Kind, @Name, NULLIF(@HomePhone, N''), @Email, @AddressLine1, NULLIF(@AddressLine2, N''), @City, @StateId, @ZipCode, @CountryId, @IsMailingSameAsPhysical,
                    @MailingAddressLine1, NULLIF(@MailingAddressLine2, N''), @MailingCity, @MailingStateId, @MailingZipCode, @MailingCountryId);
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            -- The head is the member marked head, else the first row (the rule of the family form).
            INSERT INTO Parish.RegistrationMember (RegistrationId, RowNo, IsHead, PrefixId, FirstName, MiddleName, LastName, DateOfBirth, Gender, IsHispanic, EthnicityId,
                                                   RelationshipTypeId, Email, Mobile, BloodGroupId, MaritalStatus, StudyLevelId, ProgramId, OccupationId, AnnualIncome)
            SELECT @NewId, m.RowNo,
                   CASE WHEN @Kind = @FamilyKind AND m.RowNo = (SELECT TOP (1) h.RowNo FROM @Members AS h ORDER BY h.IsHead DESC, h.RowNo) THEN 1 ELSE 0 END,
                   m.PrefixId, m.FirstName, NULLIF(m.MiddleName, N''), m.LastName, m.DateOfBirth, m.Gender, m.IsHispanic, m.EthnicityId, m.RelationshipTypeId,
                   NULLIF(m.Email, N''), m.Mobile, m.BloodGroupId, m.MaritalStatus, m.StudyLevelId, m.ProgramId, m.OccupationId, m.AnnualIncome
            FROM @Members AS m;

            IF @PastorId IS NOT NULL
            BEGIN
                INSERT INTO Parish.Notification (ParishId, ToUserId, FromUserId, Title, Content, LinkPath)
                VALUES (@ParishId, @PastorId, NULL, LEFT(CASE @Kind WHEN @FamilyKind THEN N'New Family Registration: ' ELSE N'New Member Registration: ' END + @Name, 200), NULL, N'/registrations');
            END

            COMMIT TRANSACTION;
            SELECT @NewId AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        DECLARE @RegKind tinyint, @RegStatus tinyint, @RegEmail nvarchar(255), @RegFamilyId int, @RegFromApplication bit, @DioceseId int, @FamilyPrefix nvarchar(15), @MemberPrefix nvarchar(15);
        DECLARE @FamilyCode nvarchar(20), @NextNumber int, @People int, @LastMemberNumber int, @NewFamilyId int;
        DECLARE @Inserted TABLE (RowNo int NOT NULL PRIMARY KEY, MemberId int NOT NULL, IsHead bit NOT NULL);

        SELECT @DioceseId = p.DioceseId, @FamilyPrefix = ps.FamilyCodePrefix, @MemberPrefix = ps.MemberCodePrefix
        FROM dbo.Parish AS p
             LEFT JOIN Parish.ParishSetting AS ps ON ps.ParishId = p.Id
        WHERE p.Id = @ParishId AND p.MainParishId IS NULL AND p.IsDeleted = 0;

        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @RegKind = Kind, @RegStatus = Status, @RegEmail = Email, @RegFamilyId = FamilyId, @RegFromApplication = IsFromApplication
            FROM Parish.Registration WITH (UPDLOCK, HOLDLOCK)
            WHERE Id = @Id AND ParishId = @ParishId;

            IF @RegKind IS NULL OR @DioceseId IS NULL
            BEGIN
                COMMIT TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            IF @RegStatus <> 1
            BEGIN
                COMMIT TRANSACTION;
                SELECT -98 AS Result;
                RETURN;
            END

            -- A Head of Family's request (script 884) joins the head's family, kept on the request: a family chosen on the page is ignored.
            IF @RegFromApplication = 1 AND @RegFamilyId IS NOT NULL
                SET @FamilyId = @RegFamilyId;

            SET @People = (SELECT COUNT(1) FROM Parish.RegistrationMember WHERE RegistrationId = @Id);

            -- A member approved without a family (P61) needs the address the member gave (registrations sent before script 099 have none).
            IF @RegKind = @MemberKind AND @FamilyId IS NULL
               AND NOT EXISTS (SELECT 1 FROM Parish.Registration WHERE Id = @Id AND AddressLine1 IS NOT NULL AND City IS NOT NULL AND ZipCode IS NOT NULL AND CountryId IS NOT NULL)
            BEGIN
                COMMIT TRANSACTION;
                SELECT -16 AS Result;
                RETURN;
            END

            IF @RegKind = @FamilyKind OR @FamilyId IS NULL
            BEGIN
                IF @RegEmail IS NOT NULL AND EXISTS (SELECT 1 FROM Parish.Family WHERE Email = @RegEmail AND IsDeleted = 0)
                BEGIN
                    COMMIT TRANSACTION;
                    SELECT -97 AS Result;
                    RETURN;
                END

                UPDATE Parish.CodeCounter WITH (UPDLOCK, HOLDLOCK)
                SET @NextNumber = LastNumber = LastNumber + 1
                WHERE ParishId = @ParishId AND CodeKind = @FamilyKind;
                IF @@ROWCOUNT = 0
                BEGIN
                    SET @NextNumber = 1;
                    INSERT INTO Parish.CodeCounter (ParishId, CodeKind, LastNumber) VALUES (@ParishId, @FamilyKind, @NextNumber);
                END
                SET @FamilyCode = ISNULL(@FamilyPrefix, N'') + CAST(@NextNumber AS nvarchar(10));

                IF EXISTS (SELECT 1 FROM Parish.Family WHERE ParishId = @ParishId AND Code = @FamilyCode AND IsDeleted = 0)
                BEGIN
                    COMMIT TRANSACTION;
                    SELECT -99 AS Result;
                    RETURN;
                END
            END
            ELSE
            BEGIN
                IF NOT EXISTS (SELECT 1 FROM Parish.Family WHERE Id = @FamilyId AND ParishId = @ParishId AND IsDeleted = 0)
                BEGIN
                    COMMIT TRANSACTION;
                    SELECT -1 AS Result;
                    RETURN;
                END

                IF EXISTS (SELECT 1 FROM Parish.Family WHERE Id = @FamilyId AND IsActive = 0)
                BEGIN
                    COMMIT TRANSACTION;
                    SELECT -9 AS Result;
                    RETURN;
                END
            END

            UPDATE Parish.CodeCounter WITH (UPDLOCK, HOLDLOCK)
            SET @LastMemberNumber = LastNumber = LastNumber + @People
            WHERE ParishId = @ParishId AND CodeKind = @MemberKind;
            IF @@ROWCOUNT = 0
            BEGIN
                SET @LastMemberNumber = @People;
                INSERT INTO Parish.CodeCounter (ParishId, CodeKind, LastNumber) VALUES (@ParishId, @MemberKind, @LastMemberNumber);
            END

            DECLARE @Codes TABLE (RowNo int NOT NULL PRIMARY KEY, Code nvarchar(20) NOT NULL);
            INSERT INTO @Codes (RowNo, Code)
            SELECT r.RowNo, ISNULL(@MemberPrefix, N'') + CAST(@LastMemberNumber - @People + ROW_NUMBER() OVER (ORDER BY r.RowNo) AS nvarchar(10))
            FROM Parish.RegistrationMember AS r
            WHERE r.RegistrationId = @Id;

            IF EXISTS (SELECT 1 FROM @Codes AS c INNER JOIN Parish.Member AS x ON x.ParishId = @ParishId AND x.Code = c.Code AND x.IsDeleted = 0)
            BEGIN
                COMMIT TRANSACTION;
                SELECT -13 AS Result;
                RETURN;
            END

            IF @RegKind = @FamilyKind OR @FamilyId IS NULL
            BEGIN
                -- A family registration's family, or the one-person family of a member (named after the member's last name, the member's mobile and e-mail).
                INSERT INTO Parish.Family (ParishId, MissionParishId, Code, Name, HomePhone, Email, AddressLine1, AddressLine2, City, StateId, ZipCode, CountryId,
                                           IsMailingSameAsPhysical, MailingAddressLine1, MailingAddressLine2, MailingCity, MailingStateId, MailingZipCode, MailingCountryId,
                                           IsActive, CreatedBy)
                SELECT ParishId, NULL, @FamilyCode,
                       CASE WHEN Kind = @MemberKind THEN (SELECT TOP (1) rm.LastName FROM Parish.RegistrationMember AS rm WHERE rm.RegistrationId = @Id ORDER BY rm.RowNo) ELSE Name END,
                       ISNULL(HomePhone, N''), Email, AddressLine1, AddressLine2, City, StateId, ZipCode, CountryId,
                       IsMailingSameAsPhysical, MailingAddressLine1, MailingAddressLine2, MailingCity, MailingStateId, MailingZipCode, MailingCountryId, 1, @UserId
                FROM Parish.Registration
                WHERE Id = @Id;
                SET @NewFamilyId = CAST(SCOPE_IDENTITY() AS int);
            END
            ELSE
            BEGIN
                SET @NewFamilyId = @FamilyId;
            END

            MERGE Parish.Member AS target
            USING (SELECT r.RowNo, r.IsHead, c.Code, r.PrefixId, r.FirstName, r.MiddleName, r.LastName, r.DateOfBirth, r.Gender, r.IsHispanic, r.EthnicityId,
                          r.RelationshipTypeId, r.Email, r.Mobile, r.BloodGroupId, r.MaritalStatus, r.StudyLevelId, r.ProgramId, r.OccupationId, r.AnnualIncome
                   FROM Parish.RegistrationMember AS r
                        INNER JOIN @Codes AS c ON c.RowNo = r.RowNo
                   WHERE r.RegistrationId = @Id) AS source
            ON 1 = 0
            WHEN NOT MATCHED BY TARGET THEN
                INSERT (ParishId, FamilyId, UserId, Code, PrefixId, FirstName, MiddleName, LastName, DateOfBirth, Gender, IsHispanic, EthnicityId, RelationshipTypeId, Email, Mobile,
                        BloodGroupId, MaritalStatus, StudyLevelId, ProgramId, OccupationId, AnnualIncome, HasPortalAccess, IsActive, CreatedBy)
                VALUES (@ParishId, @NewFamilyId, NULL, source.Code, source.PrefixId, source.FirstName, source.MiddleName, source.LastName, source.DateOfBirth, source.Gender,
                        source.IsHispanic, source.EthnicityId, source.RelationshipTypeId, source.Email, source.Mobile, source.BloodGroupId, source.MaritalStatus,
                        source.StudyLevelId, source.ProgramId, source.OccupationId, source.AnnualIncome, 0, 1, @UserId)
            OUTPUT source.RowNo, inserted.Id, source.IsHead INTO @Inserted (RowNo, MemberId, IsHead);

            INSERT INTO Parish.MemberSacrament (MemberId, UpdatedBy)
            SELECT MemberId, @UserId FROM @Inserted;

            UPDATE r
            SET r.MemberId = i.MemberId
            FROM Parish.RegistrationMember AS r
                 INNER JOIN @Inserted AS i ON i.RowNo = r.RowNo
            WHERE r.RegistrationId = @Id;

            IF @RegKind = @FamilyKind OR @FamilyId IS NULL
            BEGIN
                UPDATE Parish.Family
                SET HeadMemberId = (SELECT TOP (1) MemberId FROM @Inserted ORDER BY IsHead DESC, RowNo)
                WHERE Id = @NewFamilyId;
            END

            UPDATE Parish.Registration
            SET Status = 2, DecidedBy = @UserId, DecidedAt = SYSUTCDATETIME(), FamilyId = @NewFamilyId
            WHERE Id = @Id;

            COMMIT TRANSACTION;
            SELECT @NewFamilyId AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        DECLARE @Current tinyint;
        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @Current = Status FROM Parish.Registration WITH (UPDLOCK) WHERE Id = @Id AND ParishId = @ParishId;

            IF @Current IS NULL
            BEGIN
                COMMIT TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            IF @Current <> 1
            BEGIN
                COMMIT TRANSACTION;
                SELECT -98 AS Result;
                RETURN;
            END

            UPDATE Parish.Registration
            SET Status = 3, Reason = @Reason, DecidedBy = @UserId, DecidedAt = SYSUTCDATETIME()
            WHERE Id = @Id;

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        SELECT r.Id, r.Kind, r.Status, r.Name, r.HomePhone, r.Email, r.AddressLine1, r.AddressLine2, r.City, r.StateId, s.Name AS StateName, r.ZipCode, r.CountryId,
               c.Name AS CountryName, r.IsMailingSameAsPhysical, r.MailingAddressLine1, r.MailingAddressLine2, r.MailingCity, r.MailingStateId, ms.Name AS MailingStateName,
               r.MailingZipCode, r.MailingCountryId, mc.Name AS MailingCountryName, r.SubmittedAt, r.DecidedAt,
               NULLIF(LTRIM(RTRIM(ISNULL(d.FirstName, N'') + N' ' + ISNULL(d.LastName, N''))), N'') AS DecidedByName, r.Reason, r.FamilyId, f.Code AS FamilyCode,
               f.Name AS FamilyName, r.IsFromApplication,
               NULLIF(LTRIM(RTRIM(ISNULL(sb.FirstName, N'') + N' ' + ISNULL(sb.LastName, N''))), N'') AS SubmittedByName
        FROM Parish.Registration AS r
             LEFT JOIN dbo.UserDetails AS sb ON sb.Id = r.SubmittedBy
             LEFT JOIN dbo.State AS s ON s.Id = r.StateId
             LEFT JOIN dbo.Country AS c ON c.Id = r.CountryId
             LEFT JOIN dbo.State AS ms ON ms.Id = r.MailingStateId
             LEFT JOIN dbo.Country AS mc ON mc.Id = r.MailingCountryId
             LEFT JOIN dbo.UserDetails AS d ON d.Id = r.DecidedBy
             LEFT JOIN Parish.Family AS f ON f.Id = r.FamilyId
        WHERE r.Id = @Id AND r.ParishId = @ParishId;

        SELECT m.RowNo, m.IsHead, p.Name AS PrefixName, m.FirstName, m.MiddleName, m.LastName, m.DateOfBirth, m.Gender, m.IsHispanic, e.Name AS EthnicityName,
               t.Name AS RelationshipName, m.Email, m.Mobile, b.Code AS BloodGroupCode, m.MaritalStatus, m.MemberId, x.Code AS MemberCode,
               sl.Name AS StudyLevelName, pg.Name AS ProgramName, oc.Name AS OccupationName, m.AnnualIncome
        FROM Parish.RegistrationMember AS m
             INNER JOIN Parish.Registration AS r ON r.Id = m.RegistrationId
             LEFT JOIN dbo.Prefix AS p ON p.Id = m.PrefixId
             LEFT JOIN dbo.Ethnicity AS e ON e.Id = m.EthnicityId
             LEFT JOIN Parish.RelationshipType AS t ON t.Id = m.RelationshipTypeId
             LEFT JOIN dbo.BloodGroup AS b ON b.Id = m.BloodGroupId
             LEFT JOIN Parish.Member AS x ON x.Id = m.MemberId
             LEFT JOIN Parish.StudyLevel AS sl ON sl.Id = m.StudyLevelId
             LEFT JOIN Parish.Program AS pg ON pg.Id = m.ProgramId
             LEFT JOIN Parish.Occupation AS oc ON oc.Id = m.OccupationId
        WHERE m.RegistrationId = @Id AND r.ParishId = @ParishId
        ORDER BY m.IsHead DESC, m.RowNo;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);
        DECLARE @SortKey nvarchar(50) = CASE WHEN @SortBy = N'name' THEN N'name' ELSE N'submittedAt' END;
        -- The default order is the newest first: submittedAt ascending on request reverses it.
        DECLARE @Descending bit = CASE WHEN @SortKey = N'submittedAt' THEN CASE WHEN @SortBy = N'submittedAt' THEN ISNULL(@SortDescending, 0) ELSE 1 END ELSE ISNULL(@SortDescending, 0) END;

        INSERT INTO @Page (Id)
        SELECT r.Id
        FROM Parish.Registration AS r
        WHERE r.ParishId = @ParishId
          AND (@Kind IS NULL OR r.Kind = @Kind)
          AND (@Status IS NULL OR r.Status = @Status)
          AND (@SearchPattern IS NULL OR r.Name LIKE @SearchPattern OR r.Email LIKE @SearchPattern OR r.HomePhone LIKE @SearchPattern OR CONVERT(varchar(10), r.SubmittedAt, 101) + N' ' + CAST(CASE WHEN DATEPART(hour, r.SubmittedAt) % 12 = 0 THEN 12 ELSE DATEPART(hour, r.SubmittedAt) % 12 END AS varchar(2)) + N':' + RIGHT(N'0' + CAST(DATEPART(minute, r.SubmittedAt) AS varchar(2)), 2) + CASE WHEN DATEPART(hour, r.SubmittedAt) < 12 THEN N' AM' ELSE N' PM' END LIKE @SearchPattern
               OR CASE r.Status WHEN 1 THEN N'Waiting' WHEN 2 THEN N'Approved' WHEN 3 THEN N'Rejected' END LIKE @SearchPattern
               OR CASE r.IsFromApplication WHEN 1 THEN N'Application' ELSE N'Public Registration' END LIKE @SearchPattern
               OR (r.Kind = 1 AND ((SELECT TOP (1) m.LastName + N', ' + m.FirstName FROM Parish.RegistrationMember AS m WHERE m.RegistrationId = r.Id ORDER BY m.IsHead DESC, m.RowNo) LIKE @SearchPattern
                                   OR CAST((SELECT COUNT(1) FROM Parish.RegistrationMember AS m WHERE m.RegistrationId = r.Id) AS nvarchar(20)) LIKE @SearchPattern))
               OR EXISTS (SELECT 1 FROM Parish.Family AS sf WHERE sf.Id = r.FamilyId AND sf.Code LIKE @SearchPattern))
        ORDER BY
            CASE WHEN @SortKey = N'name' AND @Descending = 0 THEN r.Name END ASC,
            CASE WHEN @SortKey = N'name' AND @Descending = 1 THEN r.Name END DESC,
            CASE WHEN @SortKey = N'submittedAt' AND @Descending = 0 THEN r.SubmittedAt END ASC,
            CASE WHEN @SortKey = N'submittedAt' AND @Descending = 1 THEN r.SubmittedAt END DESC,
            CASE WHEN @Descending = 0 THEN r.Id END ASC,
            CASE WHEN @Descending = 1 THEN r.Id END DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT r.Id, r.Kind, r.Status, r.Name, r.Email, r.HomePhone,
               (SELECT COUNT(1) FROM Parish.RegistrationMember AS m WHERE m.RegistrationId = r.Id) AS MemberCount,
               (SELECT TOP (1) m.LastName + N', ' + m.FirstName FROM Parish.RegistrationMember AS m WHERE m.RegistrationId = r.Id ORDER BY m.IsHead DESC, m.RowNo) AS HeadName,
               r.SubmittedAt, r.DecidedAt, NULLIF(LTRIM(RTRIM(ISNULL(d.FirstName, N'') + N' ' + ISNULL(d.LastName, N''))), N'') AS DecidedByName, r.Reason, r.FamilyId,
               f.Code AS FamilyCode, r.IsFromApplication
        FROM @Page AS pg
             INNER JOIN Parish.Registration AS r ON r.Id = pg.Id
             LEFT JOIN dbo.UserDetails AS d ON d.Id = r.DecidedBy
             LEFT JOIN Parish.Family AS f ON f.Id = r.FamilyId
        ORDER BY pg.RowNo;

        SELECT COUNT(1)
        FROM Parish.Registration AS r
        WHERE r.ParishId = @ParishId
          AND (@Kind IS NULL OR r.Kind = @Kind)
          AND (@Status IS NULL OR r.Status = @Status)
          AND (@SearchPattern IS NULL OR r.Name LIKE @SearchPattern OR r.Email LIKE @SearchPattern OR r.HomePhone LIKE @SearchPattern OR CONVERT(varchar(10), r.SubmittedAt, 101) + N' ' + CAST(CASE WHEN DATEPART(hour, r.SubmittedAt) % 12 = 0 THEN 12 ELSE DATEPART(hour, r.SubmittedAt) % 12 END AS varchar(2)) + N':' + RIGHT(N'0' + CAST(DATEPART(minute, r.SubmittedAt) AS varchar(2)), 2) + CASE WHEN DATEPART(hour, r.SubmittedAt) < 12 THEN N' AM' ELSE N' PM' END LIKE @SearchPattern
               OR CASE r.Status WHEN 1 THEN N'Waiting' WHEN 2 THEN N'Approved' WHEN 3 THEN N'Rejected' END LIKE @SearchPattern
               OR CASE r.IsFromApplication WHEN 1 THEN N'Application' ELSE N'Public Registration' END LIKE @SearchPattern
               OR (r.Kind = 1 AND ((SELECT TOP (1) m.LastName + N', ' + m.FirstName FROM Parish.RegistrationMember AS m WHERE m.RegistrationId = r.Id ORDER BY m.IsHead DESC, m.RowNo) LIKE @SearchPattern
                                   OR CAST((SELECT COUNT(1) FROM Parish.RegistrationMember AS m WHERE m.RegistrationId = r.Id) AS nvarchar(20)) LIKE @SearchPattern))
               OR EXISTS (SELECT 1 FROM Parish.Family AS sf WHERE sf.Id = r.FamilyId AND sf.Code LIKE @SearchPattern));
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        DECLARE @FormParishId int, @FormCountryId int, @FormStateId int;
        SELECT @FormParishId = p.Id, @FormCountryId = p.CountryId, @FormStateId = p.StateId
        FROM Parish.ParishSetting AS ps
             INNER JOIN dbo.Parish AS p ON p.Id = ps.ParishId
        WHERE ps.RegistrationKey = @RegistrationKey AND p.MainParishId IS NULL AND p.IsDeleted = 0;

        SELECT p.Name AS ParishName, p.AddressLine1, p.AddressLine2, p.City, s.Name AS StateName, p.ZipCode, c.Name AS CountryName,
               NULLIF(LTRIM(RTRIM(ISNULL(u.FirstName, N'') + N' ' + ISNULL(u.LastName, N''))), N'') AS PastorName, p.IsMemberRegistrationEnabled AS IsOpen,
               p.CountryId AS ParishCountryId, p.StateId AS ParishStateId
        FROM dbo.Parish AS p
             LEFT JOIN dbo.State AS s ON s.Id = p.StateId
             LEFT JOIN dbo.Country AS c ON c.Id = p.CountryId
             LEFT JOIN dbo.UserDetails AS u ON u.Id = p.PastorId AND u.IsDeleted = 0
        WHERE p.Id = @FormParishId;

        IF @FormParishId IS NULL
            RETURN;

        SELECT c.Id AS CountryId, c.Name AS CountryName,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.State AS s WHERE s.CountryId = c.Id AND s.IsActive = 1) THEN 1 ELSE 0 END AS bit) AS HasStates
        FROM dbo.Country AS c
        WHERE c.IsActive = 1
        ORDER BY c.Name, c.Id;

        SELECT s.Id AS StateId, s.CountryId, s.Name AS StateName FROM dbo.State AS s WHERE s.IsActive = 1 ORDER BY s.Name, s.Id;
        SELECT Id, Name FROM dbo.Prefix WHERE IsActive = 1 ORDER BY Id;
        SELECT Id, Name FROM dbo.Ethnicity WHERE IsActive = 1 ORDER BY Name, Id;
        SELECT Id, Code, Name FROM dbo.BloodGroup WHERE IsActive = 1 ORDER BY Id;
        SELECT Id, Name FROM Parish.RelationshipType WHERE IsActive = 1 ORDER BY Id;
        SELECT Id, Name FROM Parish.StudyLevel WHERE ParishId = @FormParishId ORDER BY Name, Id;
        SELECT Id, Name, StudyLevelId FROM Parish.Program WHERE ParishId = @FormParishId ORDER BY Name, Id;
        SELECT Id, Name FROM Parish.Occupation WHERE ParishId = @FormParishId ORDER BY Name, Id;
        RETURN;
    END

    IF @ActionId = 7
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND MainParishId IS NULL AND IsDeleted = 0)
            RETURN;

        IF NOT EXISTS (SELECT 1 FROM Parish.ParishSetting WHERE ParishId = @ParishId)
        BEGIN
            BEGIN TRY
                INSERT INTO Parish.ParishSetting (ParishId, CreatedBy) VALUES (@ParishId, @UserId);
            END TRY
            BEGIN CATCH
                -- Another caller created the row first (2627 / 2601): its key is read below.
                IF ERROR_NUMBER() NOT IN (2601, 2627)
                    THROW;
            END CATCH
        END

        SELECT ps.RegistrationKey, p.IsMemberRegistrationEnabled AS IsOpen
        FROM Parish.ParishSetting AS ps
             INNER JOIN dbo.Parish AS p ON p.Id = ps.ParishId
        WHERE ps.ParishId = @ParishId;
        RETURN;
    END

    IF @ActionId = 8
    BEGIN
        DECLARE @Families TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Families (Id)
        SELECT f.Id
        FROM Parish.Family AS f
        WHERE f.ParishId = @ParishId AND f.IsDeleted = 0
          AND (@SearchPattern IS NULL OR f.Name + N' (' + f.Code + CASE WHEN f.IsActive = 1 THEN N'' ELSE N', Inactive' END + N')' LIKE @SearchPattern)
        ORDER BY f.Name, f.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT f.Id, f.Code, f.Name, f.IsActive
        FROM @Families AS x
             INNER JOIN Parish.Family AS f ON f.Id = x.Id
        ORDER BY x.RowNo;

        SELECT COUNT(1)
        FROM Parish.Family AS f
        WHERE f.ParishId = @ParishId AND f.IsDeleted = 0
          AND (@SearchPattern IS NULL OR f.Name + N' (' + f.Code + CASE WHEN f.IsActive = 1 THEN N'' ELSE N', Inactive' END + N')' LIKE @SearchPattern);
        RETURN;
    END
    IF @ActionId = 9
    BEGIN
        -- A Head of Family's request for a new member of the family (member portal, script 884): kind 2, the head's family kept on the request, the family's
        -- address, IsFromApplication 1 and SubmittedBy the head's account. The parish's registration switch does not apply (it governs the public link only).
        DECLARE @ReqMemberId int, @ReqFamilyId int, @ReqFamilyActive bit, @ReqIsHead bit = 0, @ReqPastorId int, @ReqNewId int;
        DECLARE @ReqCount int = (SELECT COUNT(1) FROM @Members);

        SELECT TOP (1) @ReqMemberId = m.Id
        FROM Parish.Member AS m
        WHERE m.UserId = @UserId AND m.ParishId = @ParishId AND m.IsDeleted = 0 AND m.IsArchived = 0
        ORDER BY m.Id;

        SELECT @ReqFamilyId = f.Id, @ReqFamilyActive = f.IsActive, @ReqIsHead = CASE WHEN f.HeadMemberId = @ReqMemberId THEN 1 ELSE 0 END
        FROM Parish.Member AS m
             INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId AND f.ParishId = @ParishId AND f.IsDeleted = 0
        WHERE m.Id = @ReqMemberId;

        IF @ReqFamilyId IS NULL
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF @ReqIsHead = 0
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        IF @ReqFamilyActive = 0
        BEGIN
            SELECT -9 AS Result;
            RETURN;
        END

        IF @ReqCount <> 1
        BEGIN
            SELECT -10 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM @Members AS m
                   WHERE (m.PrefixId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Prefix WHERE Id = m.PrefixId AND IsActive = 1))
                      OR NOT EXISTS (SELECT 1 FROM dbo.Ethnicity WHERE Id = m.EthnicityId AND IsActive = 1)
                      OR NOT EXISTS (SELECT 1 FROM Parish.RelationshipType WHERE Id = m.RelationshipTypeId AND IsActive = 1)
                      OR (m.BloodGroupId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.BloodGroup WHERE Id = m.BloodGroupId AND IsActive = 1)))
        BEGIN
            SELECT -15 AS Result;
            RETURN;
        END

        -- The person is a live member of the family already, or the family has a waiting request for the same person (same names and date of birth).
        IF EXISTS (SELECT 1 FROM @Members AS n
                        INNER JOIN Parish.Member AS x ON x.FamilyId = @ReqFamilyId AND x.IsDeleted = 0 AND x.IsArchived = 0
                                                     AND x.FirstName = n.FirstName AND x.LastName = n.LastName AND x.DateOfBirth = n.DateOfBirth)
           OR EXISTS (SELECT 1 FROM @Members AS n
                           INNER JOIN Parish.Registration AS r ON r.FamilyId = @ReqFamilyId AND r.Status = 1
                           INNER JOIN Parish.RegistrationMember AS rm ON rm.RegistrationId = r.Id
                                                                    AND rm.FirstName = n.FirstName AND rm.LastName = n.LastName AND rm.DateOfBirth = n.DateOfBirth)
        BEGIN
            SELECT -96 AS Result;
            RETURN;
        END

        SELECT @Name = LEFT(m.LastName + N', ' + m.FirstName, 210), @Email = NULLIF(m.Email, N''), @HomePhone = m.Mobile FROM @Members AS m;

        IF @Email IS NOT NULL AND EXISTS (SELECT 1 FROM Parish.Registration WHERE ParishId = @ParishId AND Email = @Email AND Kind = @MemberKind AND Status = 1)
        BEGIN
            SELECT -97 AS Result;
            RETURN;
        END

        SELECT @ReqPastorId = PastorId FROM dbo.Parish WHERE Id = @ParishId;

        BEGIN TRY
            BEGIN TRANSACTION;

            INSERT INTO Parish.Registration (ParishId, Kind, Name, HomePhone, Email, AddressLine1, AddressLine2, City, StateId, ZipCode, CountryId, IsMailingSameAsPhysical,
                                             FamilyId, IsFromApplication, SubmittedBy)
            SELECT @ParishId, @MemberKind, @Name, NULLIF(@HomePhone, N''), @Email, f.AddressLine1, f.AddressLine2, f.City, f.StateId, f.ZipCode, f.CountryId, 1,
                   f.Id, 1, @UserId
            FROM Parish.Family AS f
            WHERE f.Id = @ReqFamilyId;
            SET @ReqNewId = CAST(SCOPE_IDENTITY() AS int);

            INSERT INTO Parish.RegistrationMember (RegistrationId, RowNo, IsHead, PrefixId, FirstName, MiddleName, LastName, DateOfBirth, Gender, IsHispanic, EthnicityId,
                                                   RelationshipTypeId, Email, Mobile, BloodGroupId, MaritalStatus)
            SELECT @ReqNewId, 1, 0, m.PrefixId, m.FirstName, NULLIF(m.MiddleName, N''), m.LastName, m.DateOfBirth, m.Gender, m.IsHispanic, m.EthnicityId, m.RelationshipTypeId,
                   NULLIF(m.Email, N''), m.Mobile, m.BloodGroupId, m.MaritalStatus
            FROM @Members AS m;

            IF @ReqPastorId IS NOT NULL
            BEGIN
                INSERT INTO Parish.Notification (ParishId, ToUserId, FromUserId, Title, Content, LinkPath)
                VALUES (@ParishId, @ReqPastorId, @UserId, LEFT(N'New Family Member Request: ' + @Name, 200), NULL, N'/registrations');
            END

            COMMIT TRANSACTION;
            SELECT @ReqNewId AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH
        RETURN;
    END

    IF @ActionId = 10
    BEGIN
        -- The requests of the caller's family (member portal, script 884): the first result set says whether the caller is the Head of Family; only then the
        -- second lists the family's requests made in the application, newest first (one family's requests: a short list, not paged).
        DECLARE @OwnMemberId int, @OwnFamilyId int, @OwnIsHead bit = 0;

        SELECT TOP (1) @OwnMemberId = m.Id
        FROM Parish.Member AS m
        WHERE m.UserId = @UserId AND m.ParishId = @ParishId AND m.IsDeleted = 0 AND m.IsArchived = 0
        ORDER BY m.Id;

        SELECT @OwnFamilyId = f.Id, @OwnIsHead = CASE WHEN f.HeadMemberId = @OwnMemberId THEN 1 ELSE 0 END
        FROM Parish.Member AS m
             INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId AND f.ParishId = @ParishId AND f.IsDeleted = 0
        WHERE m.Id = @OwnMemberId;

        SELECT @OwnIsHead AS IsHead;

        IF @OwnIsHead = 1
        BEGIN
            SELECT r.Id, r.Status, rm.FirstName, rm.MiddleName, rm.LastName, rm.DateOfBirth, rm.Gender, t.Name AS RelationshipName, r.SubmittedAt, r.DecidedAt, r.Reason,
                   x.Code AS MemberCode
            FROM Parish.Registration AS r
                 INNER JOIN Parish.RegistrationMember AS rm ON rm.RegistrationId = r.Id
                 LEFT JOIN Parish.RelationshipType AS t ON t.Id = rm.RelationshipTypeId
                 LEFT JOIN Parish.Member AS x ON x.Id = rm.MemberId
            WHERE r.FamilyId = @OwnFamilyId AND r.ParishId = @ParishId AND r.IsFromApplication = 1
            ORDER BY r.SubmittedAt DESC, r.Id DESC;
        END
        RETURN;
    END

    IF @ActionId = 11
    BEGIN
        -- The lists of the Add Family Member dialog of the member portal (script 884).
        SELECT Id, Name FROM dbo.Prefix WHERE IsActive = 1 ORDER BY Id;
        SELECT Id, Name FROM dbo.Ethnicity WHERE IsActive = 1 ORDER BY Name, Id;
        SELECT Id, Code, Name FROM dbo.BloodGroup WHERE IsActive = 1 ORDER BY Id;
        SELECT Id, Name FROM Parish.RelationshipType WHERE IsActive = 1 ORDER BY Id;
        RETURN;
    END;

    THROW 50001, 'Unknown ActionId.', 1;
END
GO
