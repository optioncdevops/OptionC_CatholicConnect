-- The online registration of the Parish portal and its approval (Doc/Migration/ParishPortal/MAPPING.md rows 6.2 and 6.4, phase 6 step B; decisions P35 to P37).
-- Replaces the legacy Parish.TempFamiliesRegistration / Parish.TempMemberRegistration drafts (readable and writable anonymously by sequential ids),
-- [Parish].[FamilyRegistration], [ManageRegistration], [GetRegisterParishDetails], [GetFamilyAndMemberRegistrationDetails], [ManageOnlineRegistered] and
-- [AprroveorRejectFamilyRegistration] (a cursor, no transaction, member codes from a count, a random password mailed in clear text, no role row).
--
-- Parish.ParishSetting.RegistrationKey  a random key per parish (NEWID), the only public handle of the registration link (the legacy used the encrypted parish id).
-- Parish.Registration        one submitted request: Kind 1 a family with its members, 2 one member who joins a family the approver chooses; Status 1 submitted,
--                            2 approved, 3 rejected; the family columns for kind 1; Name, Email and HomePhone hold the member's name, e-mail and mobile for kind 2
--                            (the grid and the search use one column); who decided, when, the reason of a rejection, and the family it created or joined.
-- Parish.RegistrationMember  the people of a registration (the member columns of the Add Member dialog of phase 3), keyed by (RegistrationId, RowNo).
-- Parish.RegistrationMemberType  the table type of the people of one submission.
-- There is no draft: the public form is filled in the browser and sent once, so nothing of a registration is ever readable without signing in.
--
-- Parish.usp_Registration_Manage, @ActionId in ascending order with no gaps:
--   1 = submit (DefaultNumber.One)    public: @RegistrationKey, @Kind and the rows of @Members (kind 2: one row); Result the new Id, 0 the key is unknown, -2 the
--                                     parish's registration switch is off, -6 a state not in its country, -8 a state required, -10 no member (kind 1) or not one
--                                     (kind 2), -15 a lookup value not valid, -97 a live family or a waiting registration has the e-mail. The parish pastor is notified
--   2 = approve (Two)                 staff: @Id of the parish; kind 1 creates the family, its members (no sign-in account, P35), their sacrament rows and the head;
--                                     kind 2 adds the member to @FamilyId; the codes come from Parish.CodeCounter with the prefixes (kinds 1 and 2) in every parish
--                                     (the legacy generated them too); Result the family Id, 0 not found, -98 already decided, -97 a live family has the e-mail,
--                                     -99 the generated family code or -13 a generated member code is already used (the number stays used, so the next approval
--                                     takes the next one; the baptism register does the same), -1 the family is not of the parish, -9 it is inactive. A refusal
--                                     commits what was read (never a ROLLBACK), so a caller's own transaction is left alone
--   3 = reject (Three)                staff: @Id, @Reason; Result 1, 0 not found, -98 already decided
--   4 = get (Four)                    staff: the registration with the names of its lookups, then its people
--   5 = list (Five)                   staff: one page (filters @Kind and @Status; search prefix of the name or the e-mail; sort submittedAt (default, newest first)
--                                     or name), then the count
--   6 = public form (Six)             public: the parish card of @RegistrationKey (name, address, pastor name, whether registration is open; no e-mail or phone),
--                                     then the countries, states, prefixes, ethnicities, blood groups and relationship types; only the empty card for an unknown key
--   7 = link (Seven)                  staff: the parish's RegistrationKey (the setting row is created with its defaults when missing) and the switch
--   8 = family search (Eight)         staff: one page of the live families of the parish by prefix of the name or code (the family of a member registration), then the count
-- Depends on: 033 (IsMemberRegistrationEnabled), 059 (Parish.ParishSetting), 063 (lookups), 064 (Parish.Family, Parish.Member, Parish.CodeCounter), 081
-- (Parish.Notification). Safe to run more than once. Run with sqlcmd -I.
-- Indexes: UX_ParishSetting_RegistrationKey (the public lookup), IX_Registration_List (ParishId, Status, SubmittedAt DESC, Id DESC), IX_Registration_Name,
-- IX_Registration_Email (the duplicate check of a submission).
-- Plan check (2026-11-13, 100,000 registrations of one parish with 200,000 people inserted and rolled back): the waiting page 1 1,157 reads for the page plus
-- 1,157 for the count (652 ms with the first compile), a name prefix search 1,157 + 1,157 (151 ms), page 500 of the families by name 1,157 + 1,157 (270 ms);
-- the optional filters keep one scan of IX_Registration_List / IX_Registration_Name, which a parish (a few registrations a month) never comes near. The
-- duplicate check of a submission 3 reads on IX_Registration_Email and 3 on the family e-mail (16 ms).

IF COL_LENGTH(N'Parish.ParishSetting', N'RegistrationKey') IS NULL
BEGIN
    ALTER TABLE Parish.ParishSetting ADD RegistrationKey uniqueidentifier NOT NULL CONSTRAINT DF_ParishSetting_RegistrationKey DEFAULT (NEWID());
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_ParishSetting_RegistrationKey' AND object_id = OBJECT_ID(N'Parish.ParishSetting'))
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX UX_ParishSetting_RegistrationKey ON Parish.ParishSetting (RegistrationKey);
END
GO

IF OBJECT_ID(N'Parish.Registration', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.Registration
    (
        Id                      int            IDENTITY (1, 1) NOT NULL,
        ParishId                int            NOT NULL,
        Kind                    tinyint        NOT NULL,
        Status                  tinyint        NOT NULL CONSTRAINT DF_Registration_Status DEFAULT (1),
        Name                    nvarchar(210)  NOT NULL,
        HomePhone               nvarchar(20)   NULL,
        Email                   nvarchar(255)  NULL,
        AddressLine1            nvarchar(255)  NULL,
        AddressLine2            nvarchar(255)  NULL,
        City                    nvarchar(100)  NULL,
        StateId                 int            NULL,
        ZipCode                 nvarchar(10)   NULL,
        CountryId               int            NULL,
        IsMailingSameAsPhysical bit            NOT NULL CONSTRAINT DF_Registration_IsMailingSameAsPhysical DEFAULT (1),
        MailingAddressLine1     nvarchar(255)  NULL,
        MailingAddressLine2     nvarchar(255)  NULL,
        MailingCity             nvarchar(100)  NULL,
        MailingStateId          int            NULL,
        MailingZipCode          nvarchar(10)   NULL,
        MailingCountryId        int            NULL,
        SubmittedAt             datetime2(3)   NOT NULL CONSTRAINT DF_Registration_SubmittedAt DEFAULT (SYSUTCDATETIME()),
        DecidedBy               int            NULL,
        DecidedAt               datetime2(3)   NULL,
        Reason                  nvarchar(500)  NULL,
        FamilyId                int            NULL,
        CONSTRAINT PK_Registration PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Registration_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_Registration_State FOREIGN KEY (StateId) REFERENCES dbo.State (Id),
        CONSTRAINT FK_Registration_Country FOREIGN KEY (CountryId) REFERENCES dbo.Country (Id),
        CONSTRAINT FK_Registration_MailingState FOREIGN KEY (MailingStateId) REFERENCES dbo.State (Id),
        CONSTRAINT FK_Registration_MailingCountry FOREIGN KEY (MailingCountryId) REFERENCES dbo.Country (Id),
        CONSTRAINT FK_Registration_DecidedBy FOREIGN KEY (DecidedBy) REFERENCES dbo.UserDetails (Id),
        CONSTRAINT FK_Registration_Family FOREIGN KEY (FamilyId) REFERENCES Parish.Family (Id),
        CONSTRAINT CK_Registration_Kind CHECK (Kind IN (1, 2)),
        CONSTRAINT CK_Registration_Status CHECK (Status IN (1, 2, 3))
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Registration_List' AND object_id = OBJECT_ID(N'Parish.Registration'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_Registration_List ON Parish.Registration (ParishId, Status, SubmittedAt DESC, Id DESC) INCLUDE (Kind, Name, Email);
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Registration_Name' AND object_id = OBJECT_ID(N'Parish.Registration'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_Registration_Name ON Parish.Registration (ParishId, Name) INCLUDE (Kind, Status, SubmittedAt);
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Registration_Email' AND object_id = OBJECT_ID(N'Parish.Registration'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_Registration_Email ON Parish.Registration (ParishId, Email) INCLUDE (Kind, Status);
END
GO

IF OBJECT_ID(N'Parish.RegistrationMember', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.RegistrationMember
    (
        RegistrationId     int            NOT NULL,
        RowNo              int            NOT NULL,
        IsHead             bit            NOT NULL CONSTRAINT DF_RegistrationMember_IsHead DEFAULT (0),
        PrefixId           int            NULL,
        FirstName          nvarchar(100)  NOT NULL,
        MiddleName         nvarchar(100)  NULL,
        LastName           nvarchar(100)  NOT NULL,
        DateOfBirth        date           NOT NULL,
        Gender             tinyint        NOT NULL,
        IsHispanic         bit            NULL,
        EthnicityId        int            NOT NULL,
        RelationshipTypeId int            NOT NULL,
        Email              nvarchar(255)  NULL,
        Mobile             nvarchar(20)   NOT NULL,
        BloodGroupId       int            NOT NULL,
        MaritalStatus      tinyint        NULL,
        MemberId           int            NULL,
        CONSTRAINT PK_RegistrationMember PRIMARY KEY CLUSTERED (RegistrationId, RowNo),
        CONSTRAINT FK_RegistrationMember_Registration FOREIGN KEY (RegistrationId) REFERENCES Parish.Registration (Id) ON DELETE CASCADE,
        CONSTRAINT FK_RegistrationMember_Prefix FOREIGN KEY (PrefixId) REFERENCES dbo.Prefix (Id),
        CONSTRAINT FK_RegistrationMember_Ethnicity FOREIGN KEY (EthnicityId) REFERENCES dbo.Ethnicity (Id),
        CONSTRAINT FK_RegistrationMember_RelationshipType FOREIGN KEY (RelationshipTypeId) REFERENCES Parish.RelationshipType (Id),
        CONSTRAINT FK_RegistrationMember_BloodGroup FOREIGN KEY (BloodGroupId) REFERENCES dbo.BloodGroup (Id),
        CONSTRAINT FK_RegistrationMember_Member FOREIGN KEY (MemberId) REFERENCES Parish.Member (Id),
        CONSTRAINT CK_RegistrationMember_Gender CHECK (Gender IN (0, 1))
    );
END
GO

IF TYPE_ID(N'Parish.RegistrationMemberType') IS NULL
BEGIN
    CREATE TYPE Parish.RegistrationMemberType AS TABLE
    (
        RowNo              int            NOT NULL PRIMARY KEY,
        PrefixId           int            NULL,
        FirstName          nvarchar(100)  NOT NULL,
        MiddleName         nvarchar(100)  NULL,
        LastName           nvarchar(100)  NOT NULL,
        DateOfBirth        date           NOT NULL,
        Gender             tinyint        NOT NULL,
        IsHispanic         bit            NULL,
        EthnicityId        int            NOT NULL,
        RelationshipTypeId int            NOT NULL,
        Email              nvarchar(255)  NULL,
        Mobile             nvarchar(20)   NOT NULL,
        BloodGroupId       int            NOT NULL,
        MaritalStatus      tinyint        NULL,
        IsHead             bit            NOT NULL
    );
END
GO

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
    SET XACT_ABORT ON;

    DECLARE @FamilyKind tinyint = 1, @MemberKind tinyint = 2, @MaxMembers int = 50;
    DECLARE @Like nvarchar(101) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE LTRIM(RTRIM(@Search)) + N'%' END;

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
                      OR NOT EXISTS (SELECT 1 FROM dbo.BloodGroup WHERE Id = m.BloodGroupId AND IsActive = 1))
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
            -- A member registration keeps the member's name, e-mail and mobile in the registration row (the grid and the search read one column); no address.
            SELECT @Name = LEFT(m.LastName + N', ' + m.FirstName, 210), @Email = NULLIF(m.Email, N''), @HomePhone = m.Mobile FROM @Members AS m;
            SELECT @AddressLine1 = NULL, @AddressLine2 = NULL, @City = NULL, @StateId = NULL, @ZipCode = NULL, @CountryId = NULL, @IsMailingSameAsPhysical = 1,
                   @MailingAddressLine1 = NULL, @MailingAddressLine2 = NULL, @MailingCity = NULL, @MailingStateId = NULL, @MailingZipCode = NULL, @MailingCountryId = NULL;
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
                                                   RelationshipTypeId, Email, Mobile, BloodGroupId, MaritalStatus)
            SELECT @NewId, m.RowNo,
                   CASE WHEN @Kind = @FamilyKind AND m.RowNo = (SELECT TOP (1) h.RowNo FROM @Members AS h ORDER BY h.IsHead DESC, h.RowNo) THEN 1 ELSE 0 END,
                   m.PrefixId, m.FirstName, NULLIF(m.MiddleName, N''), m.LastName, m.DateOfBirth, m.Gender, m.IsHispanic, m.EthnicityId, m.RelationshipTypeId,
                   NULLIF(m.Email, N''), m.Mobile, m.BloodGroupId, m.MaritalStatus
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
        DECLARE @RegKind tinyint, @RegStatus tinyint, @RegEmail nvarchar(255), @DioceseId int, @FamilyPrefix nvarchar(15), @MemberPrefix nvarchar(15);
        DECLARE @FamilyCode nvarchar(20), @NextNumber int, @People int, @LastMemberNumber int, @NewFamilyId int;
        DECLARE @Inserted TABLE (RowNo int NOT NULL PRIMARY KEY, MemberId int NOT NULL, IsHead bit NOT NULL);

        SELECT @DioceseId = p.DioceseId, @FamilyPrefix = ps.FamilyCodePrefix, @MemberPrefix = ps.MemberCodePrefix
        FROM dbo.Parish AS p
             LEFT JOIN Parish.ParishSetting AS ps ON ps.ParishId = p.Id
        WHERE p.Id = @ParishId AND p.MainParishId IS NULL AND p.IsDeleted = 0;

        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @RegKind = Kind, @RegStatus = Status, @RegEmail = Email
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

            SET @People = (SELECT COUNT(1) FROM Parish.RegistrationMember WHERE RegistrationId = @Id);

            IF @RegKind = @FamilyKind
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

            IF @RegKind = @FamilyKind
            BEGIN
                INSERT INTO Parish.Family (ParishId, MissionParishId, Code, Name, HomePhone, Email, AddressLine1, AddressLine2, City, StateId, ZipCode, CountryId,
                                           IsMailingSameAsPhysical, MailingAddressLine1, MailingAddressLine2, MailingCity, MailingStateId, MailingZipCode, MailingCountryId,
                                           IsActive, CreatedBy)
                SELECT ParishId, NULL, @FamilyCode, Name, ISNULL(HomePhone, N''), Email, AddressLine1, AddressLine2, City, StateId, ZipCode, CountryId,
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
                          r.RelationshipTypeId, r.Email, r.Mobile, r.BloodGroupId, r.MaritalStatus
                   FROM Parish.RegistrationMember AS r
                        INNER JOIN @Codes AS c ON c.RowNo = r.RowNo
                   WHERE r.RegistrationId = @Id) AS source
            ON 1 = 0
            WHEN NOT MATCHED BY TARGET THEN
                INSERT (ParishId, FamilyId, UserId, Code, PrefixId, FirstName, MiddleName, LastName, DateOfBirth, Gender, IsHispanic, EthnicityId, RelationshipTypeId, Email, Mobile,
                        BloodGroupId, MaritalStatus, HasPortalAccess, IsActive, CreatedBy)
                VALUES (@ParishId, @NewFamilyId, NULL, source.Code, source.PrefixId, source.FirstName, source.MiddleName, source.LastName, source.DateOfBirth, source.Gender,
                        source.IsHispanic, source.EthnicityId, source.RelationshipTypeId, source.Email, source.Mobile, source.BloodGroupId, source.MaritalStatus, 0, 1, @UserId)
            OUTPUT source.RowNo, inserted.Id, source.IsHead INTO @Inserted (RowNo, MemberId, IsHead);

            INSERT INTO Parish.MemberSacrament (MemberId, UpdatedBy)
            SELECT MemberId, @UserId FROM @Inserted;

            UPDATE r
            SET r.MemberId = i.MemberId
            FROM Parish.RegistrationMember AS r
                 INNER JOIN @Inserted AS i ON i.RowNo = r.RowNo
            WHERE r.RegistrationId = @Id;

            IF @RegKind = @FamilyKind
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
               f.Name AS FamilyName
        FROM Parish.Registration AS r
             LEFT JOIN dbo.State AS s ON s.Id = r.StateId
             LEFT JOIN dbo.Country AS c ON c.Id = r.CountryId
             LEFT JOIN dbo.State AS ms ON ms.Id = r.MailingStateId
             LEFT JOIN dbo.Country AS mc ON mc.Id = r.MailingCountryId
             LEFT JOIN dbo.UserDetails AS d ON d.Id = r.DecidedBy
             LEFT JOIN Parish.Family AS f ON f.Id = r.FamilyId
        WHERE r.Id = @Id AND r.ParishId = @ParishId;

        SELECT m.RowNo, m.IsHead, p.Name AS PrefixName, m.FirstName, m.MiddleName, m.LastName, m.DateOfBirth, m.Gender, m.IsHispanic, e.Name AS EthnicityName,
               t.Name AS RelationshipName, m.Email, m.Mobile, b.Code AS BloodGroupCode, m.MaritalStatus, m.MemberId, x.Code AS MemberCode
        FROM Parish.RegistrationMember AS m
             INNER JOIN Parish.Registration AS r ON r.Id = m.RegistrationId
             LEFT JOIN dbo.Prefix AS p ON p.Id = m.PrefixId
             LEFT JOIN dbo.Ethnicity AS e ON e.Id = m.EthnicityId
             LEFT JOIN Parish.RelationshipType AS t ON t.Id = m.RelationshipTypeId
             LEFT JOIN dbo.BloodGroup AS b ON b.Id = m.BloodGroupId
             LEFT JOIN Parish.Member AS x ON x.Id = m.MemberId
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
          AND (@Like IS NULL OR r.Name LIKE @Like OR r.Email LIKE @Like)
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
               f.Code AS FamilyCode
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
          AND (@Like IS NULL OR r.Name LIKE @Like OR r.Email LIKE @Like);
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
          AND (@Like IS NULL OR f.Name LIKE @Like OR f.Code LIKE @Like)
        ORDER BY f.Name, f.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT f.Id, f.Code, f.Name, f.IsActive
        FROM @Families AS x
             INNER JOIN Parish.Family AS f ON f.Id = x.Id
        ORDER BY x.RowNo;

        SELECT COUNT(1)
        FROM Parish.Family AS f
        WHERE f.ParishId = @ParishId AND f.IsDeleted = 0
          AND (@Like IS NULL OR f.Name LIKE @Like OR f.Code LIKE @Like);
        RETURN;
    END
END
GO
