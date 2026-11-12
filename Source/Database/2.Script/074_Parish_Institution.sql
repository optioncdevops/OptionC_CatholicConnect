-- The Institutions screens of the Parish portal (Doc/Migration/ParishPortal/MAPPING.md rows 4.9 and 4.10, phase 4 step C; decisions P23 and P27): the schools,
-- hospitals and similar bodies of the signed-in parish and their office bearers. Replaces the legacy [Parish].[GetInstitutionDetails],
-- [GetInstitutionDetailsById], [SaveInstitutionDetails], [DeleteInstitutionDetails] (anonymous endpoints, deletes by bare id with no parish check, members left
-- behind), [SaveCouncilMemberDetails] (refused an edit of the dates or status of the same row and the re-adding of a removed member) and [FilterByUserType]
-- (CONCAT LIKE '%text%', ordered by id).
--
-- Tables
--   Parish.Institution        one row per institution of a parish: code unique per parish and e-mail unique per parish among the live rows, the managed-by flag,
--                             the dates, motto, vision, mission, the place and contact columns, notes, soft delete, audit. The legacy InstituteId link waits for
--                             the institutes (P23, deferred): the column comes with that table.
--   Parish.InstitutionMember  an office bearer: the institution, the person (one of MemberId (Parish.Member, type 10), UserId (a pastor, type 6) or
--                             ReligiousPersonId (dbo.ReligiousPerson, types 8 and 9)), the management role, the dates, the status, soft delete, audit. One row
--                             per institution, role and person among the live rows (UX_InstitutionMember_Live over the computed PersonId).
--
-- Parish.usp_Institution_Manage, @ActionId in ascending order with no gaps:
--   1 = insert (DefaultNumber.One)    Result: the new Id, or 0 parish gone, -6 state not in the country, -8 state required, -97 e-mail used by another live institution
--                                     of the parish, -99 code exists among the live institutions of the parish
--   2 = update (Two)                  Result: 1, 0 not found in the parish, -6, -8, -97, -99
--   3 = delete (Three)                soft delete of the institution and its office bearers in one transaction; Result: 1, 0 not found
--   4 = get by id (Four)              one row with the state and country names, or none
--   5 = get list (Five)               one page (search: prefix of the name or the code; sort code / managedBy / establishedOn / city, default name), then the count
--   6 = options (Six)                 1 countries with HasStates, 2 states, 3 the management roles, 4 the person types of a member (dbo.Role 6, 8, 9, 10), 5 the
--                                     parish's country and state (the defaults of a new form)
-- Parish.usp_InstitutionMember_Manage, @ActionId in ascending order with no gaps:
--   1 = insert (One)                  Result: the new Id, or 0 institution not found in the parish, -2 the person is not of the type in the parish (a pastor: in the
--                                     diocese), -3 management role not valid, -4 Date From before the establishment date, -5 Date To before Date From, -99 the person
--                                     already holds this role in the institution
--   2 = update (Two)                  Result: 1, 0 not found, -2, -3, -4, -5, -99 (the row itself excluded: the dates and the status can change)
--   3 = delete (Three)                soft delete; Result: 1, 0 not found
--   4 = get by id (Four)              one row with the person and role names, or none
--   5 = list (Five)                   the office bearers of one institution (bounded), the active first, by role order and name
-- Parish.usp_Person_Search (a distinct job, no @ActionId): one page of the people of one type the parish may choose (10 the live, not archived members of the
--   parish; 8 and 9 the religious people of the parish; 6 the active pastors of the diocese), searched by the prefix of the last or the first name, sorted by
--   name, then the count.
-- Depends on: 013_dbo_Parish.sql, 064_Parish_People.sql, 072_dbo_ReligiousPerson.sql, 073_dbo_ManagementRole.sql. Safe to run more than once. Run with sqlcmd -I.
-- Indexes: UX_Institution_ParishId_Code, UX_Institution_ParishId_Email, IX_Institution_List (the list and the count), UX_InstitutionMember_Live (the duplicate
-- rule), IX_InstitutionMember_InstitutionId (the list and the cascade); the search uses IX_Member_List, IX_ReligiousPerson_Parish and
-- IX_UserDetails_DioceseId_PrimaryRoleId.
-- Plan check (2026-11-12, 100,000 institutions of one parish inserted and rolled back): page 1 by name 3 logical reads plus 448 for the count (about 330 ms
-- with the recompile), a prefix search 1,563 reads (about 550 ms: the OR of the name and the code reads the parish range of IX_Institution_List), page 2,500
-- sorted by city 3,034 reads (about 500 ms); the member search of usp_Person_Search 3 reads. A parish holds a handful of institutions, so this is far above
-- real volume.

IF OBJECT_ID(N'Parish.Institution', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.Institution
    (
        Id                int           IDENTITY (1, 1) NOT NULL,
        ParishId          int           NOT NULL,
        Code              nvarchar(20)  NOT NULL,
        Name              nvarchar(200) NOT NULL,
        IsManagedByParish bit           NOT NULL CONSTRAINT DF_Institution_IsManagedByParish DEFAULT (1),
        StartedOn         date          NOT NULL,
        EstablishedOn     date          NOT NULL,
        Motto             nvarchar(200) NULL,
        Vision            nvarchar(500) NULL,
        Mission           nvarchar(500) NULL,
        AddressLine1      nvarchar(255) NOT NULL,
        AddressLine2      nvarchar(255) NULL,
        City              nvarchar(100) NOT NULL,
        StateId           int           NULL,
        ZipCode           nvarchar(20)  NOT NULL,
        CountryId         int           NOT NULL,
        Mobile            nvarchar(20)  NOT NULL,
        Landline          nvarchar(20)  NULL,
        Email             nvarchar(255) NOT NULL,
        Website           nvarchar(255) NULL,
        Notes             nvarchar(max) NULL,
        IsDeleted         bit           NOT NULL CONSTRAINT DF_Institution_IsDeleted DEFAULT (0),
        CreatedBy         int           NULL,
        CreatedAt         datetime2(3)  NOT NULL CONSTRAINT DF_Institution_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy         int           NULL,
        UpdatedAt         datetime2(3)  NULL,
        CONSTRAINT PK_Institution PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Institution_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_Institution_State FOREIGN KEY (StateId) REFERENCES dbo.State (Id),
        CONSTRAINT FK_Institution_Country FOREIGN KEY (CountryId) REFERENCES dbo.Country (Id)
    );
    CREATE UNIQUE INDEX UX_Institution_ParishId_Code ON Parish.Institution (ParishId, Code) WHERE IsDeleted = 0;
    CREATE UNIQUE INDEX UX_Institution_ParishId_Email ON Parish.Institution (ParishId, Email) WHERE IsDeleted = 0;
    CREATE INDEX IX_Institution_List ON Parish.Institution (ParishId, Name) INCLUDE (Code, IsManagedByParish, EstablishedOn, City, Mobile) WHERE IsDeleted = 0;
END
GO

IF OBJECT_ID(N'Parish.InstitutionMember', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.InstitutionMember
    (
        Id                int          IDENTITY (1, 1) NOT NULL,
        InstitutionId     int          NOT NULL,
        PersonType        int          NOT NULL,
        MemberId          int          NULL,
        UserId            int          NULL,
        ReligiousPersonId int          NULL,
        PersonId          AS COALESCE(MemberId, UserId, ReligiousPersonId) PERSISTED,
        ManagementRoleId  int          NOT NULL,
        DateFrom          date         NOT NULL,
        DateTo            date         NULL,
        IsActive          bit          NOT NULL CONSTRAINT DF_InstitutionMember_IsActive DEFAULT (1),
        IsDeleted         bit          NOT NULL CONSTRAINT DF_InstitutionMember_IsDeleted DEFAULT (0),
        CreatedBy         int          NULL,
        CreatedAt         datetime2(3) NOT NULL CONSTRAINT DF_InstitutionMember_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy         int          NULL,
        UpdatedAt         datetime2(3) NULL,
        CONSTRAINT PK_InstitutionMember PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_InstitutionMember_Institution FOREIGN KEY (InstitutionId) REFERENCES Parish.Institution (Id),
        CONSTRAINT FK_InstitutionMember_Member FOREIGN KEY (MemberId) REFERENCES Parish.Member (Id),
        CONSTRAINT FK_InstitutionMember_User FOREIGN KEY (UserId) REFERENCES dbo.UserDetails (Id),
        CONSTRAINT FK_InstitutionMember_ReligiousPerson FOREIGN KEY (ReligiousPersonId) REFERENCES dbo.ReligiousPerson (Id),
        CONSTRAINT FK_InstitutionMember_ManagementRole FOREIGN KEY (ManagementRoleId) REFERENCES dbo.ManagementRole (Id),
        CONSTRAINT CK_InstitutionMember_Person CHECK ((PersonType = 10 AND MemberId IS NOT NULL AND UserId IS NULL AND ReligiousPersonId IS NULL)
                                                   OR (PersonType = 6 AND UserId IS NOT NULL AND MemberId IS NULL AND ReligiousPersonId IS NULL)
                                                   OR (PersonType IN (8, 9) AND ReligiousPersonId IS NOT NULL AND MemberId IS NULL AND UserId IS NULL)),
        CONSTRAINT CK_InstitutionMember_Dates CHECK (DateTo IS NULL OR DateTo >= DateFrom)
    );
    CREATE UNIQUE INDEX UX_InstitutionMember_Live ON Parish.InstitutionMember (InstitutionId, ManagementRoleId, PersonType, PersonId) WHERE IsDeleted = 0;
    CREATE INDEX IX_InstitutionMember_InstitutionId ON Parish.InstitutionMember (InstitutionId) INCLUDE (PersonType, MemberId, UserId, ReligiousPersonId, ManagementRoleId, DateFrom, DateTo, IsActive) WHERE IsDeleted = 0;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_Institution_Manage
    @ActionId          int,
    @ParishId          int,
    @Id                int           = NULL,
    @Code              nvarchar(20)  = NULL,
    @Name              nvarchar(200) = NULL,
    @IsManagedByParish bit           = 1,
    @StartedOn         date          = NULL,
    @EstablishedOn     date          = NULL,
    @Motto             nvarchar(200) = NULL,
    @Vision            nvarchar(500) = NULL,
    @Mission           nvarchar(500) = NULL,
    @AddressLine1      nvarchar(255) = NULL,
    @AddressLine2      nvarchar(255) = NULL,
    @City              nvarchar(100) = NULL,
    @StateId           int           = NULL,
    @ZipCode           nvarchar(20)  = NULL,
    @CountryId         int           = NULL,
    @Mobile            nvarchar(20)  = NULL,
    @Landline          nvarchar(20)  = NULL,
    @Email             nvarchar(255) = NULL,
    @Website           nvarchar(255) = NULL,
    @Notes             nvarchar(max) = NULL,
    @CreatedBy         int           = NULL,
    @UpdatedBy         int           = NULL,
    @PageNumber        int           = 1,
    @PageSize          int           = 10,
    @Search            nvarchar(100) = NULL,
    @SortBy            nvarchar(50)  = NULL,
    @SortDescending    bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1 OR @ActionId = 2
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0)
           OR (@ActionId = 2 AND NOT EXISTS (SELECT 1 FROM Parish.Institution WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0))
        BEGIN
            SELECT 0 AS Result;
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

        IF EXISTS (SELECT 1 FROM Parish.Institution WHERE ParishId = @ParishId AND Code = @Code AND IsDeleted = 0 AND (@ActionId = 1 OR Id <> @Id))
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.Institution WHERE ParishId = @ParishId AND Email = @Email AND IsDeleted = 0 AND (@ActionId = 1 OR Id <> @Id))
        BEGIN
            SELECT -97 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1
    BEGIN
        INSERT INTO Parish.Institution (ParishId, Code, Name, IsManagedByParish, StartedOn, EstablishedOn, Motto, Vision, Mission, AddressLine1, AddressLine2, City, StateId,
                                        ZipCode, CountryId, Mobile, Landline, Email, Website, Notes, CreatedBy)
        VALUES (@ParishId, @Code, @Name, @IsManagedByParish, @StartedOn, @EstablishedOn, @Motto, @Vision, @Mission, @AddressLine1, @AddressLine2, @City, @StateId,
                @ZipCode, @CountryId, @Mobile, @Landline, @Email, @Website, @Notes, @CreatedBy);

        SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        UPDATE Parish.Institution
        SET Code = @Code, Name = @Name, IsManagedByParish = @IsManagedByParish, StartedOn = @StartedOn, EstablishedOn = @EstablishedOn, Motto = @Motto, Vision = @Vision,
            Mission = @Mission, AddressLine1 = @AddressLine1, AddressLine2 = @AddressLine2, City = @City, StateId = @StateId, ZipCode = @ZipCode, CountryId = @CountryId,
            Mobile = @Mobile, Landline = @Landline, Email = @Email, Website = @Website, Notes = @Notes, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Parish.Institution WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            UPDATE Parish.InstitutionMember
            SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE InstitutionId = @Id AND IsDeleted = 0;

            UPDATE Parish.Institution
            SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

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
        SELECT i.Id, i.Code, i.Name, i.IsManagedByParish, i.StartedOn, i.EstablishedOn, i.Motto, i.Vision, i.Mission, i.AddressLine1, i.AddressLine2, i.City, i.StateId,
               s.Name AS StateName, i.ZipCode, i.CountryId, c.Name AS CountryName, i.Mobile, i.Landline, i.Email, i.Website, i.Notes
        FROM Parish.Institution AS i
             LEFT JOIN dbo.State AS s ON s.Id = i.StateId
             INNER JOIN dbo.Country AS c ON c.Id = i.CountryId
        WHERE i.Id = @Id AND i.ParishId = @ParishId AND i.IsDeleted = 0;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT i.Id
        FROM Parish.Institution AS i
        WHERE i.ParishId = @ParishId AND i.IsDeleted = 0
          AND (@Search IS NULL OR i.Name LIKE @Search + N'%' OR i.Code LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'code' AND @SortDescending = 0 THEN i.Code END ASC,
                 CASE WHEN @SortBy = N'code' AND @SortDescending = 1 THEN i.Code END DESC,
                 CASE WHEN @SortBy = N'managedBy' AND @SortDescending = 0 THEN i.IsManagedByParish END ASC,
                 CASE WHEN @SortBy = N'managedBy' AND @SortDescending = 1 THEN i.IsManagedByParish END DESC,
                 CASE WHEN @SortBy = N'establishedOn' AND @SortDescending = 0 THEN i.EstablishedOn END ASC,
                 CASE WHEN @SortBy = N'establishedOn' AND @SortDescending = 1 THEN i.EstablishedOn END DESC,
                 CASE WHEN @SortBy = N'city' AND @SortDescending = 0 THEN i.City END ASC,
                 CASE WHEN @SortBy = N'city' AND @SortDescending = 1 THEN i.City END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN i.Name END DESC,
                 i.Name ASC,
                 i.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT i.Id, i.Code, i.Name, i.IsManagedByParish, i.EstablishedOn, i.City, i.Mobile,
               (SELECT COUNT(1) FROM Parish.InstitutionMember AS m WHERE m.InstitutionId = i.Id AND m.IsDeleted = 0 AND m.IsActive = 1) AS ActiveMemberCount
        FROM @Page AS pg
             INNER JOIN Parish.Institution AS i ON i.Id = pg.Id
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Institution AS i
        WHERE i.ParishId = @ParishId AND i.IsDeleted = 0
          AND (@Search IS NULL OR i.Name LIKE @Search + N'%' OR i.Code LIKE @Search + N'%')
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        SELECT c.Id AS CountryId, c.Name AS CountryName,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.State AS s WHERE s.CountryId = c.Id AND s.IsActive = 1) THEN 1 ELSE 0 END AS bit) AS HasStates
        FROM dbo.Country AS c
        WHERE c.IsActive = 1
        ORDER BY c.Name, c.Id;

        SELECT s.Id AS StateId, s.CountryId, s.Name AS StateName FROM dbo.State AS s WHERE s.IsActive = 1 ORDER BY s.Name, s.Id;

        SELECT Id, Name FROM dbo.ManagementRole WHERE IsActive = 1 ORDER BY SortOrder, Id;

        SELECT r.Id, r.Name FROM dbo.Role AS r WHERE r.Id IN (6, 8, 9, 10) ORDER BY CASE r.Id WHEN 10 THEN 1 WHEN 6 THEN 2 WHEN 8 THEN 3 ELSE 4 END;

        SELECT p.CountryId AS ParishCountryId, p.StateId AS ParishStateId FROM dbo.Parish AS p WHERE p.Id = @ParishId AND p.IsDeleted = 0;
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_Institution_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_InstitutionMember_Manage
    @ActionId         int,
    @ParishId         int,
    @InstitutionId    int  = NULL,
    @Id               int  = NULL,
    @PersonType       int  = NULL,
    @PersonId         int  = NULL,
    @ManagementRoleId int  = NULL,
    @DateFrom         date = NULL,
    @DateTo           date = NULL,
    @IsActive         bit  = 1,
    @CreatedBy        int  = NULL,
    @UpdatedBy        int  = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @DioceseId int = (SELECT DioceseId FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0);

    IF @ActionId = 2 OR @ActionId = 3 OR @ActionId = 4
    BEGIN
        -- The row must belong to a live institution of the parish; its institution is taken from the row, never from the request.
        SELECT @InstitutionId = m.InstitutionId
        FROM Parish.InstitutionMember AS m
             INNER JOIN Parish.Institution AS i ON i.Id = m.InstitutionId
        WHERE m.Id = @Id AND m.IsDeleted = 0 AND i.ParishId = @ParishId AND i.IsDeleted = 0;

        IF @@ROWCOUNT = 0
        BEGIN
            IF @ActionId <> 4
                SELECT 0 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1 OR @ActionId = 2
    BEGIN
        DECLARE @EstablishedOn date;
        SELECT @EstablishedOn = EstablishedOn FROM Parish.Institution WHERE Id = @InstitutionId AND ParishId = @ParishId AND IsDeleted = 0;

        IF @@ROWCOUNT = 0
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF NOT (   (@PersonType = 10 AND EXISTS (SELECT 1 FROM Parish.Member WHERE Id = @PersonId AND ParishId = @ParishId AND IsDeleted = 0 AND IsArchived = 0))
                OR (@PersonType IN (8, 9) AND EXISTS (SELECT 1 FROM dbo.ReligiousPerson WHERE Id = @PersonId AND RoleId = @PersonType AND ParishId = @ParishId AND IsDeleted = 0))
                OR (@PersonType = 6 AND EXISTS (SELECT 1 FROM dbo.UserDetails AS u
                                                WHERE u.Id = @PersonId AND u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.IsActive = 1
                                                  AND (u.PrimaryRoleId = 6 OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.UserId = u.Id AND ur.RoleId = 6)))))
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM dbo.ManagementRole WHERE Id = @ManagementRoleId AND IsActive = 1)
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        IF @DateFrom < @EstablishedOn
        BEGIN
            SELECT -4 AS Result;
            RETURN;
        END

        IF @DateTo IS NOT NULL AND @DateTo < @DateFrom
        BEGIN
            SELECT -5 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.InstitutionMember
                   WHERE InstitutionId = @InstitutionId AND ManagementRoleId = @ManagementRoleId AND PersonType = @PersonType AND PersonId = @PersonId AND IsDeleted = 0
                     AND (@ActionId = 1 OR Id <> @Id))
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1
    BEGIN
        INSERT INTO Parish.InstitutionMember (InstitutionId, PersonType, MemberId, UserId, ReligiousPersonId, ManagementRoleId, DateFrom, DateTo, IsActive, CreatedBy)
        VALUES (@InstitutionId, @PersonType,
                CASE WHEN @PersonType = 10 THEN @PersonId END,
                CASE WHEN @PersonType = 6 THEN @PersonId END,
                CASE WHEN @PersonType IN (8, 9) THEN @PersonId END,
                @ManagementRoleId, @DateFrom, @DateTo, @IsActive, @CreatedBy);

        SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        UPDATE Parish.InstitutionMember
        SET PersonType = @PersonType,
            MemberId = CASE WHEN @PersonType = 10 THEN @PersonId END,
            UserId = CASE WHEN @PersonType = 6 THEN @PersonId END,
            ReligiousPersonId = CASE WHEN @PersonType IN (8, 9) THEN @PersonId END,
            ManagementRoleId = @ManagementRoleId, DateFrom = @DateFrom, DateTo = @DateTo, IsActive = @IsActive, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND IsDeleted = 0;

        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        UPDATE Parish.InstitutionMember
        SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND IsDeleted = 0;

        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    IF @ActionId = 4 OR @ActionId = 5
    BEGIN
        IF @ActionId = 5 AND NOT EXISTS (SELECT 1 FROM Parish.Institution WHERE Id = @InstitutionId AND ParishId = @ParishId AND IsDeleted = 0)
            RETURN;

        SELECT m.Id, m.InstitutionId, m.PersonType, r.Name AS PersonTypeName, m.PersonId,
               COALESCE(pm.LastName + N', ' + pm.FirstName, rp.LastName + N', ' + rp.FirstName, u.LastName + N', ' + u.FirstName) AS PersonName,
               m.ManagementRoleId, mr.Name AS ManagementRoleName, m.DateFrom, m.DateTo, m.IsActive
        FROM Parish.InstitutionMember AS m
             INNER JOIN dbo.ManagementRole AS mr ON mr.Id = m.ManagementRoleId
             INNER JOIN dbo.Role AS r ON r.Id = m.PersonType
             LEFT JOIN Parish.Member AS pm ON pm.Id = m.MemberId
             LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = m.ReligiousPersonId
             LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId
        WHERE m.IsDeleted = 0
          AND ((@ActionId = 4 AND m.Id = @Id) OR (@ActionId = 5 AND m.InstitutionId = @InstitutionId))
        ORDER BY m.IsActive DESC, mr.SortOrder, PersonName, m.Id;
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_InstitutionMember_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_Person_Search
    @ParishId   int,
    @PersonType int,
    @Search     nvarchar(100) = NULL,
    @PageNumber int           = 1,
    @PageSize   int           = 20
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @DioceseId int = (SELECT DioceseId FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0);

    IF @PersonType = 10
    BEGIN
        SELECT m.Id, m.LastName + N', ' + m.FirstName AS Name, m.Code AS Detail
        FROM Parish.Member AS m
        WHERE m.ParishId = @ParishId AND m.IsDeleted = 0 AND m.IsArchived = 0
          AND (@Search IS NULL OR m.LastName LIKE @Search + N'%' OR m.FirstName LIKE @Search + N'%')
        ORDER BY m.LastName, m.FirstName, m.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Member AS m
        WHERE m.ParishId = @ParishId AND m.IsDeleted = 0 AND m.IsArchived = 0
          AND (@Search IS NULL OR m.LastName LIKE @Search + N'%' OR m.FirstName LIKE @Search + N'%')
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @PersonType IN (8, 9)
    BEGIN
        SELECT p.Id, p.LastName + N', ' + p.FirstName AS Name, p.Email AS Detail
        FROM dbo.ReligiousPerson AS p
        WHERE p.ParishId = @ParishId AND p.RoleId = @PersonType AND p.IsDeleted = 0
          AND (@Search IS NULL OR p.LastName LIKE @Search + N'%' OR p.FirstName LIKE @Search + N'%')
        ORDER BY p.LastName, p.FirstName, p.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM dbo.ReligiousPerson AS p
        WHERE p.ParishId = @ParishId AND p.RoleId = @PersonType AND p.IsDeleted = 0
          AND (@Search IS NULL OR p.LastName LIKE @Search + N'%' OR p.FirstName LIKE @Search + N'%')
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @PersonType = 6
    BEGIN
        SELECT u.Id, u.LastName + N', ' + u.FirstName AS Name, u.Email AS Detail
        FROM dbo.UserDetails AS u
        WHERE u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.IsActive = 1
          AND (u.PrimaryRoleId = 6 OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.UserId = u.Id AND ur.RoleId = 6))
          AND (@Search IS NULL OR u.LastName LIKE @Search + N'%' OR u.FirstName LIKE @Search + N'%')
        ORDER BY u.LastName, u.FirstName, u.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM dbo.UserDetails AS u
        WHERE u.DioceseId = @DioceseId AND u.IsDeleted = 0 AND u.IsActive = 1
          AND (u.PrimaryRoleId = 6 OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.UserId = u.Id AND ur.RoleId = 6))
          AND (@Search IS NULL OR u.LastName LIKE @Search + N'%' OR u.FirstName LIKE @Search + N'%')
        OPTION (RECOMPILE);
        RETURN;
    END

    -- An unknown type finds nobody: an empty page and a zero count.
    SELECT CAST(NULL AS int) AS Id, CAST(NULL AS nvarchar(202)) AS Name, CAST(NULL AS nvarchar(255)) AS Detail WHERE 1 = 0;
    SELECT 0 AS TotalCount;
END
GO
