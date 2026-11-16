-- The base communities and the programs of the Parish portal (Doc/Migration/ParishPortal/MAPPING.md rows 7.6 and 7.8, phase 7 step B; decision P20 settled: the
-- family form chooses the base community). Replaces the legacy Parish.BasicEcclesialCommunity with [Parish].[BasicEcclesialCommunityDetails],
-- [SaveBasicEcclesialCommunityDetails], [BasicEcclesialCommunitySupportData] (the president any text, the name 50 / 100 and the description 250 / 500 characters
-- between the page and the procedure, the delete checked only dbo.UserDetails.BEC and let families point at a deleted community, the list joined the activities and
-- repeated a community per activity) and dbo.ProgramDetails with [dbo].[ManageProgramDetails] (the delete by bare id, the parish filter commented out).
--
-- Tables
--   Parish.BaseCommunity   one base community of a parish: the name unique per parish among the live rows, the area covered, the president (the head of one of its
--                          families), the establishment date, the status and the description, soft delete, audit.
--   Parish.Family          + BaseCommunityId (NULL, a base community of the family's parish; chosen on the family form, cleared by a transfer to another parish).
--   Parish.ParishProgram   one program of a parish (the name Parish.Program is the study program of the Data Acquisition lists): the name unique per parish among
--                          the live rows, the establishment date, the status (1 Pending, 2 In Progress, 3 Completed), vision, mission and description.
--
-- Parish.usp_BaseCommunity_Manage, @ActionId in ascending order with no gaps; every action is scoped to the parish:
--   1 = insert (DefaultNumber.One)    Result: the new Id, or 0 parish gone, -99 the name exists in the parish, -2 a president is given (a new community has no family)
--   2 = update (Two)                  Result: 1, 0 not found, -99, -2 the president is not the head of a live family of the community
--   3 = delete (Three)                soft delete; Result: 1, 0 not found, -4 live families belong to it
--   4 = get by id (Four)              one row with the president's name and the family and member counts, or none
--   5 = get list (Five)               one page (search: prefix of the name; sort name (default) / areaCovered / establishedOn / status) with the president's name and
--                                     the family count, then the count
--   6 = families (Six)                the live families of a community (bounded: a community holds tens), by name
--   7 = members (Seven)               one page of the live, not archived members of its live families (search: prefix of the last or first name; sort name (default) /
--                                     familyName), then the count
--   8 = presidents (Eight)            the heads of its live families (the choices of the president)
-- Parish.usp_ParishProgram_Manage, @ActionId in ascending order with no gaps:
--   1 = insert (One)                  Result: the new Id, or 0 parish gone, -99 the name exists in the parish
--   2 = update (Two)                  Result: 1, 0 not found, -99
--   3 = delete (Three)                soft delete; Result: 1, 0 not found
--   4 = get by id (Four)              one row, or none
--   5 = get list (Five)               one page (search: prefix of the name; sort name (default) / establishedOn / status), then the count
-- Parish.usp_Family_Manage (version 2 of script 065): + @BaseCommunityId on insert and update (-16 when it is not a live community of the parish, or an inactive one
--                                   that the family did not already have); a family leaving a community gives up its presidency there; the get returns the community;
--                                   the options end with a ninth result set, the active base communities.
-- Parish.usp_FamilyTransfer_Manage (version 2 of script 065): a transfer to another parish clears the base community and the family's presidency.
-- Depends on: 064_Parish_People.sql, 065_Parish_Family.sql. Safe to run more than once. Run with sqlcmd -I.
-- Indexes: UX_BaseCommunity_Name, IX_BaseCommunity_List, IX_Family_BaseCommunityId (the families, the counts, the delete rule, the members and the presidents through
-- IX_Member_FamilyId), UX_ParishProgram_Name, IX_ParishProgram_List.
-- Plan check (2026-11-13, one parish with 100,000 base communities, 100,000 programs and one community of 5,000 families and 20,000 members, inserted and rolled
-- back): base communities page 1 by name 3 reads plus 38 for the family counts and 502 for the total (635 ms with the first compile), a prefix search 3 + 38 + 5
-- (32 ms), page 2,500 by the area 1,140 + 38 + 502 (339 ms); the get of the large community 3 + 76 + 15,358 (one seek per family for the member count, 78 ms);
-- its members page 1 465 + 257 + 150 (109 ms), page 1,000 by family 257 + 38 + 257 + 150 (125 ms), a name search 188 ms; programs page 1 3 + 577 (630 ms with
-- the first compile), a prefix search 3 + 5 (16 ms), page 2,500 by status 958 + 577 (328 ms).

IF OBJECT_ID(N'Parish.BaseCommunity', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.BaseCommunity
    (
        Id                int           IDENTITY (1, 1) NOT NULL,
        ParishId          int           NOT NULL,
        Name              nvarchar(100) NOT NULL,
        AreaCovered       nvarchar(250) NOT NULL,
        PresidentMemberId int           NULL,
        EstablishedOn     date          NOT NULL,
        IsActive          bit           NOT NULL CONSTRAINT DF_BaseCommunity_IsActive DEFAULT (1),
        Description       nvarchar(500) NULL,
        IsDeleted         bit           NOT NULL CONSTRAINT DF_BaseCommunity_IsDeleted DEFAULT (0),
        CreatedBy         int           NULL,
        CreatedAt         datetime2(3)  NOT NULL CONSTRAINT DF_BaseCommunity_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy         int           NULL,
        UpdatedAt         datetime2(3)  NULL,
        CONSTRAINT PK_BaseCommunity PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_BaseCommunity_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_BaseCommunity_President FOREIGN KEY (PresidentMemberId) REFERENCES Parish.Member (Id)
    );
    CREATE UNIQUE INDEX UX_BaseCommunity_Name ON Parish.BaseCommunity (ParishId, Name) WHERE IsDeleted = 0;
    CREATE INDEX IX_BaseCommunity_List ON Parish.BaseCommunity (ParishId, Name) INCLUDE (AreaCovered, PresidentMemberId, EstablishedOn, IsActive) WHERE IsDeleted = 0;
END
GO

IF COL_LENGTH(N'Parish.Family', N'BaseCommunityId') IS NULL
BEGIN
    ALTER TABLE Parish.Family ADD BaseCommunityId int NULL CONSTRAINT FK_Family_BaseCommunity REFERENCES Parish.BaseCommunity (Id);
END
GO

-- Filtered on IsDeleted only: a filter with "BaseCommunityId IS NOT NULL" is not matched by the correlated "f.BaseCommunityId = b.Id" of the counts (the first
-- version of this script on the development database had it and scanned the index once per row; it is replaced here).
IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Family_BaseCommunityId' AND object_id = OBJECT_ID(N'Parish.Family') AND filter_definition LIKE N'%IS NOT NULL%')
BEGIN
    DROP INDEX IX_Family_BaseCommunityId ON Parish.Family;
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Family_BaseCommunityId' AND object_id = OBJECT_ID(N'Parish.Family'))
BEGIN
    CREATE INDEX IX_Family_BaseCommunityId ON Parish.Family (BaseCommunityId) INCLUDE (Code, Name, HeadMemberId, IsActive) WHERE IsDeleted = 0;
END
GO

IF OBJECT_ID(N'Parish.ParishProgram', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.ParishProgram
    (
        Id            int           IDENTITY (1, 1) NOT NULL,
        ParishId      int           NOT NULL,
        Name          nvarchar(100) NOT NULL,
        EstablishedOn date          NOT NULL,
        Status        tinyint       NOT NULL CONSTRAINT DF_ParishProgram_Status DEFAULT (1),
        Vision        nvarchar(500) NULL,
        Mission       nvarchar(500) NULL,
        Description   nvarchar(500) NULL,
        IsDeleted     bit           NOT NULL CONSTRAINT DF_ParishProgram_IsDeleted DEFAULT (0),
        CreatedBy     int           NULL,
        CreatedAt     datetime2(3)  NOT NULL CONSTRAINT DF_ParishProgram_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy     int           NULL,
        UpdatedAt     datetime2(3)  NULL,
        CONSTRAINT PK_ParishProgram PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_ParishProgram_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT CK_ParishProgram_Status CHECK (Status IN (1, 2, 3))
    );
    CREATE UNIQUE INDEX UX_ParishProgram_Name ON Parish.ParishProgram (ParishId, Name) WHERE IsDeleted = 0;
    CREATE INDEX IX_ParishProgram_List ON Parish.ParishProgram (ParishId, Name) INCLUDE (EstablishedOn, Status) WHERE IsDeleted = 0;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_BaseCommunity_Manage
    @ActionId          int,
    @ParishId          int,
    @Id                int           = NULL,
    @Name              nvarchar(100) = NULL,
    @AreaCovered       nvarchar(250) = NULL,
    @PresidentMemberId int           = NULL,
    @EstablishedOn     date          = NULL,
    @IsActive          bit           = 1,
    @Description       nvarchar(500) = NULL,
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
           OR (@ActionId = 2 AND NOT EXISTS (SELECT 1 FROM Parish.BaseCommunity WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0))
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.BaseCommunity WHERE ParishId = @ParishId AND Name = @Name AND IsDeleted = 0 AND (@ActionId = 1 OR Id <> @Id))
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END

        -- The president is the head of a live family of the community and a live, not archived member (a new community has no family yet).
        IF @PresidentMemberId IS NOT NULL
           AND (@ActionId = 1
                OR NOT EXISTS (SELECT 1
                               FROM Parish.Family AS f
                                    INNER JOIN Parish.Member AS m ON m.Id = f.HeadMemberId
                               WHERE f.BaseCommunityId = @Id AND f.IsDeleted = 0 AND f.HeadMemberId = @PresidentMemberId AND m.IsDeleted = 0 AND m.IsArchived = 0))
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1
    BEGIN
        INSERT INTO Parish.BaseCommunity (ParishId, Name, AreaCovered, PresidentMemberId, EstablishedOn, IsActive, Description, CreatedBy)
        VALUES (@ParishId, @Name, @AreaCovered, NULL, @EstablishedOn, @IsActive, @Description, @CreatedBy);

        SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        UPDATE Parish.BaseCommunity
        SET Name = @Name, AreaCovered = @AreaCovered, PresidentMemberId = @PresidentMemberId, EstablishedOn = @EstablishedOn, IsActive = @IsActive,
            Description = @Description, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Parish.BaseCommunity WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.Family WHERE BaseCommunityId = @Id AND IsDeleted = 0)
        BEGIN
            SELECT -4 AS Result;
            RETURN;
        END

        UPDATE Parish.BaseCommunity
        SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

        SELECT 1 AS Result;
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        SELECT b.Id, b.Name, b.AreaCovered, b.PresidentMemberId, p.LastName + N', ' + p.FirstName AS PresidentName, b.EstablishedOn, b.IsActive, b.Description,
               (SELECT COUNT(1) FROM Parish.Family AS f WHERE f.BaseCommunityId = b.Id AND f.IsDeleted = 0) AS FamilyCount,
               (SELECT COUNT(1)
                FROM Parish.Family AS f
                     INNER JOIN Parish.Member AS m ON m.FamilyId = f.Id
                WHERE f.BaseCommunityId = b.Id AND f.IsDeleted = 0 AND m.IsDeleted = 0 AND m.IsArchived = 0) AS MemberCount
        FROM Parish.BaseCommunity AS b
             LEFT JOIN Parish.Member AS p ON p.Id = b.PresidentMemberId AND p.IsDeleted = 0 AND p.IsArchived = 0
        WHERE b.Id = @Id AND b.ParishId = @ParishId AND b.IsDeleted = 0;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT b.Id
        FROM Parish.BaseCommunity AS b
        WHERE b.ParishId = @ParishId AND b.IsDeleted = 0
          AND (@Search IS NULL OR b.Name LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'areaCovered' AND @SortDescending = 0 THEN b.AreaCovered END ASC,
                 CASE WHEN @SortBy = N'areaCovered' AND @SortDescending = 1 THEN b.AreaCovered END DESC,
                 CASE WHEN @SortBy = N'establishedOn' AND @SortDescending = 0 THEN b.EstablishedOn END ASC,
                 CASE WHEN @SortBy = N'establishedOn' AND @SortDescending = 1 THEN b.EstablishedOn END DESC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN b.IsActive END ASC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN b.IsActive END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN b.Name END DESC,
                 b.Name ASC,
                 b.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT b.Id, b.Name, b.AreaCovered, p.LastName + N', ' + p.FirstName AS PresidentName, b.EstablishedOn, b.IsActive,
               (SELECT COUNT(1) FROM Parish.Family AS f WHERE f.BaseCommunityId = b.Id AND f.IsDeleted = 0) AS FamilyCount
        FROM @Page AS pg
             INNER JOIN Parish.BaseCommunity AS b ON b.Id = pg.Id
             LEFT JOIN Parish.Member AS p ON p.Id = b.PresidentMemberId AND p.IsDeleted = 0 AND p.IsArchived = 0
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.BaseCommunity AS b
        WHERE b.ParishId = @ParishId AND b.IsDeleted = 0
          AND (@Search IS NULL OR b.Name LIKE @Search + N'%')
        OPTION (RECOMPILE);
        RETURN;
    END

    -- A community that is not a live one of the parish has no family: the lists below answer empty, in their usual shape.
    IF (@ActionId = 6 OR @ActionId = 7 OR @ActionId = 8)
       AND NOT EXISTS (SELECT 1 FROM Parish.BaseCommunity WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0)
    BEGIN
        SET @Id = NULL;
    END

    IF @ActionId = 6
    BEGIN
        SELECT f.Id, f.Code, f.Name, LTRIM(RTRIM(ISNULL(h.LastName, N'') + N', ' + ISNULL(h.FirstName, N''))) AS HeadName,
               (SELECT COUNT(1) FROM Parish.Member AS m WHERE m.FamilyId = f.Id AND m.IsDeleted = 0 AND m.IsArchived = 0) AS MemberCount, f.IsActive
        FROM Parish.Family AS f
             LEFT JOIN Parish.Member AS h ON h.Id = f.HeadMemberId
        WHERE f.BaseCommunityId = @Id AND f.IsDeleted = 0
        ORDER BY f.Name, f.Id;
        RETURN;
    END

    IF @ActionId = 7
    BEGIN
        DECLARE @MemberPage TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @MemberPage (Id)
        SELECT m.Id
        FROM Parish.Family AS f
             INNER JOIN Parish.Member AS m ON m.FamilyId = f.Id
        WHERE f.BaseCommunityId = @Id AND f.IsDeleted = 0 AND m.IsDeleted = 0 AND m.IsArchived = 0
          AND (@Search IS NULL OR m.LastName LIKE @Search + N'%' OR m.FirstName LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'familyName' AND @SortDescending = 0 THEN f.Name END ASC,
                 CASE WHEN @SortBy = N'familyName' AND @SortDescending = 1 THEN f.Name END DESC,
                 CASE WHEN (@SortBy IS NULL OR @SortBy = N'name') AND @SortDescending = 1 THEN m.LastName END DESC,
                 CASE WHEN (@SortBy IS NULL OR @SortBy = N'name') AND @SortDescending = 1 THEN m.FirstName END DESC,
                 m.LastName ASC,
                 m.FirstName ASC,
                 m.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT m.Id, m.Code, m.LastName + N', ' + m.FirstName AS Name, f.Id AS FamilyId, f.Name AS FamilyName, m.Gender, m.MaritalStatus
        FROM @MemberPage AS pg
             INNER JOIN Parish.Member AS m ON m.Id = pg.Id
             INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Family AS f
             INNER JOIN Parish.Member AS m ON m.FamilyId = f.Id
        WHERE f.BaseCommunityId = @Id AND f.IsDeleted = 0 AND m.IsDeleted = 0 AND m.IsArchived = 0
          AND (@Search IS NULL OR m.LastName LIKE @Search + N'%' OR m.FirstName LIKE @Search + N'%')
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 8
    BEGIN
        SELECT h.Id, h.LastName + N', ' + h.FirstName AS Name, f.Name AS Detail
        FROM Parish.Family AS f
             INNER JOIN Parish.Member AS h ON h.Id = f.HeadMemberId
        WHERE f.BaseCommunityId = @Id AND f.IsDeleted = 0 AND h.IsDeleted = 0 AND h.IsArchived = 0
        ORDER BY h.LastName, h.FirstName, h.Id;
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_BaseCommunity_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_ParishProgram_Manage
    @ActionId       int,
    @ParishId       int,
    @Id             int           = NULL,
    @Name           nvarchar(100) = NULL,
    @EstablishedOn  date          = NULL,
    @Status         tinyint       = 1,
    @Vision         nvarchar(500) = NULL,
    @Mission        nvarchar(500) = NULL,
    @Description    nvarchar(500) = NULL,
    @CreatedBy      int           = NULL,
    @UpdatedBy      int           = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1 OR @ActionId = 2
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0)
           OR (@ActionId = 2 AND NOT EXISTS (SELECT 1 FROM Parish.ParishProgram WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0))
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.ParishProgram WHERE ParishId = @ParishId AND Name = @Name AND IsDeleted = 0 AND (@ActionId = 1 OR Id <> @Id))
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1
    BEGIN
        INSERT INTO Parish.ParishProgram (ParishId, Name, EstablishedOn, Status, Vision, Mission, Description, CreatedBy)
        VALUES (@ParishId, @Name, @EstablishedOn, @Status, @Vision, @Mission, @Description, @CreatedBy);

        SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        UPDATE Parish.ParishProgram
        SET Name = @Name, EstablishedOn = @EstablishedOn, Status = @Status, Vision = @Vision, Mission = @Mission, Description = @Description,
            UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        UPDATE Parish.ParishProgram
        SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;

        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        SELECT p.Id, p.Name, p.EstablishedOn, p.Status, p.Vision, p.Mission, p.Description
        FROM Parish.ParishProgram AS p
        WHERE p.Id = @Id AND p.ParishId = @ParishId AND p.IsDeleted = 0;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT p.Id
        FROM Parish.ParishProgram AS p
        WHERE p.ParishId = @ParishId AND p.IsDeleted = 0
          AND (@Search IS NULL OR p.Name LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'establishedOn' AND @SortDescending = 0 THEN p.EstablishedOn END ASC,
                 CASE WHEN @SortBy = N'establishedOn' AND @SortDescending = 1 THEN p.EstablishedOn END DESC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN p.Status END ASC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN p.Status END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN p.Name END DESC,
                 p.Name ASC,
                 p.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT p.Id, p.Name, p.EstablishedOn, p.Status, p.Vision, p.Mission
        FROM @Page AS pg
             INNER JOIN Parish.ParishProgram AS p ON p.Id = pg.Id
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.ParishProgram AS p
        WHERE p.ParishId = @ParishId AND p.IsDeleted = 0
          AND (@Search IS NULL OR p.Name LIKE @Search + N'%')
        OPTION (RECOMPILE);
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_ParishProgram_Manage: unknown @ActionId.', 1;
END
GO

-- Parish.usp_Family_Manage, version 2 (script 065 with the base community, decision P20).
CREATE OR ALTER PROCEDURE Parish.usp_Family_Manage
    @ActionId                int,
    @ParishId                int,
    @UserId                  int                     = NULL,
    @RoleId                  int                     = NULL,
    @Id                      int                     = NULL,
    @Code                    nvarchar(20)            = NULL,
    @Name                    nvarchar(100)           = NULL,
    @HomePhone               nvarchar(20)            = NULL,
    @Email                   nvarchar(255)           = NULL,
    @HeadMemberId            int                     = NULL,
    @MissionParishId         int                     = NULL,
    @BaseCommunityId         int                     = NULL,
    @AddressLine1            nvarchar(255)           = NULL,
    @AddressLine2            nvarchar(255)           = NULL,
    @City                    nvarchar(100)           = NULL,
    @StateId                 int                     = NULL,
    @ZipCode                 nvarchar(10)            = NULL,
    @CountryId               int                     = NULL,
    @IsMailingSameAsPhysical bit                     = 1,
    @MailingAddressLine1     nvarchar(255)           = NULL,
    @MailingAddressLine2     nvarchar(255)           = NULL,
    @MailingCity             nvarchar(100)           = NULL,
    @MailingStateId          int                     = NULL,
    @MailingZipCode          nvarchar(10)            = NULL,
    @MailingCountryId        int                     = NULL,
    @IsActive                bit                     = 1,
    @Members                 Parish.FamilyMemberType READONLY,
    @CreatedBy               int                     = NULL,
    @UpdatedBy               int                     = NULL,
    @PageNumber              int                     = 1,
    @PageSize                int                     = 10,
    @Search                  nvarchar(100)           = NULL,
    @SortBy                  nvarchar(50)            = NULL,
    @SortDescending          bit                     = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @MemberRoleId int = 10, @FamilyKind tinyint = 1, @MemberKind tinyint = 2;
    DECLARE @DioceseId int, @ParishCountryId int, @ParishStateId int, @IsAutoCode bit, @FamilyPrefix nvarchar(15), @MemberPrefix nvarchar(15);

    SELECT @DioceseId = p.DioceseId, @ParishCountryId = p.CountryId, @ParishStateId = p.StateId, @IsAutoCode = ISNULL(ps.IsAutomaticCode, 1),
           @FamilyPrefix = ps.FamilyCodePrefix, @MemberPrefix = ps.MemberCodePrefix
    FROM dbo.Parish AS p
         LEFT JOIN Parish.ParishSetting AS ps ON ps.ParishId = p.Id
    WHERE p.Id = @ParishId AND p.MainParishId IS NULL AND p.IsDeleted = 0;

    IF @ActionId = 1 OR @ActionId = 2
    BEGIN
        IF @DioceseId IS NULL
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF @ActionId = 2 AND NOT EXISTS (SELECT 1 FROM Parish.Family WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF @MissionParishId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @MissionParishId AND MainParishId = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT -5 AS Result;
            RETURN;
        END

        -- A live base community of the parish; an inactive one only when the family already belongs to it.
        IF @BaseCommunityId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Parish.BaseCommunity AS b
                                                        WHERE b.Id = @BaseCommunityId AND b.ParishId = @ParishId AND b.IsDeleted = 0
                                                          AND (b.IsActive = 1 OR EXISTS (SELECT 1 FROM Parish.Family WHERE Id = @Id AND BaseCommunityId = @BaseCommunityId)))
        BEGIN
            SELECT -16 AS Result;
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

        IF EXISTS (SELECT 1 FROM Parish.Family WHERE Email = @Email AND IsDeleted = 0 AND (@Id IS NULL OR Id <> @Id))
        BEGIN
            SELECT -97 AS Result;
            RETURN;
        END

        IF @IsMailingSameAsPhysical = 1
        BEGIN
            SELECT @MailingAddressLine1 = NULL, @MailingAddressLine2 = NULL, @MailingCity = NULL, @MailingStateId = NULL, @MailingZipCode = NULL, @MailingCountryId = NULL;
        END
    END

    IF @ActionId = 1
    BEGIN
        IF @IsAutoCode = 0 AND (@Code IS NULL OR LTRIM(RTRIM(@Code)) = N'')
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        IF @IsAutoCode = 0 AND EXISTS (SELECT 1 FROM Parish.Family WHERE ParishId = @ParishId AND Code = @Code AND IsDeleted = 0)
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM @Members)
        BEGIN
            SELECT -10 AS Result;
            RETURN;
        END

        IF @IsAutoCode = 0 AND EXISTS (SELECT 1 FROM @Members WHERE Code IS NULL OR LTRIM(RTRIM(Code)) = N'')
        BEGIN
            SELECT -12 AS Result;
            RETURN;
        END

        IF @IsAutoCode = 0 AND (EXISTS (SELECT 1 FROM @Members GROUP BY Code HAVING COUNT(1) > 1)
                                OR EXISTS (SELECT 1 FROM @Members AS m INNER JOIN Parish.Member AS x ON x.ParishId = @ParishId AND x.Code = m.Code AND x.IsDeleted = 0))
        BEGIN
            SELECT -13 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM @Members WHERE HasPortalAccess = 1 AND (LoginEmail IS NULL OR LTRIM(RTRIM(LoginEmail)) = N'' OR Password IS NULL OR LTRIM(RTRIM(Password)) = N''))
        BEGIN
            SELECT -11 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM @Members WHERE HasPortalAccess = 1 GROUP BY LoginEmail HAVING COUNT(1) > 1)
           OR EXISTS (SELECT 1 FROM @Members AS m INNER JOIN dbo.UserDetails AS u ON u.Email = m.LoginEmail AND u.IsDeleted = 0 WHERE m.HasPortalAccess = 1)
        BEGIN
            SELECT -98 AS Result;
            RETURN;
        END

        DECLARE @Logins TABLE (RowNo int NOT NULL PRIMARY KEY, UserId int NOT NULL);
        DECLARE @Inserted TABLE (RowNo int NOT NULL PRIMARY KEY, MemberId int NOT NULL, IsHead bit NOT NULL);
        DECLARE @FamilyId int, @NextNumber int, @MemberCount int = (SELECT COUNT(1) FROM @Members), @LastMemberNumber int;

        BEGIN TRY
            BEGIN TRANSACTION;

            IF @IsAutoCode = 1
            BEGIN
                UPDATE Parish.CodeCounter WITH (UPDLOCK, HOLDLOCK)
                SET @NextNumber = LastNumber = LastNumber + 1
                WHERE ParishId = @ParishId AND CodeKind = @FamilyKind;

                IF @@ROWCOUNT = 0
                BEGIN
                    SET @NextNumber = 1;
                    INSERT INTO Parish.CodeCounter (ParishId, CodeKind, LastNumber) VALUES (@ParishId, @FamilyKind, @NextNumber);
                END

                SET @Code = ISNULL(@FamilyPrefix, N'') + CAST(@NextNumber AS nvarchar(10));

                UPDATE Parish.CodeCounter WITH (UPDLOCK, HOLDLOCK)
                SET @LastMemberNumber = LastNumber = LastNumber + @MemberCount
                WHERE ParishId = @ParishId AND CodeKind = @MemberKind;

                IF @@ROWCOUNT = 0
                BEGIN
                    SET @LastMemberNumber = @MemberCount;
                    INSERT INTO Parish.CodeCounter (ParishId, CodeKind, LastNumber) VALUES (@ParishId, @MemberKind, @LastMemberNumber);
                END
            END

            INSERT INTO Parish.Family (ParishId, MissionParishId, BaseCommunityId, Code, Name, HomePhone, Email, AddressLine1, AddressLine2, City, StateId, ZipCode, CountryId,
                                       IsMailingSameAsPhysical, MailingAddressLine1, MailingAddressLine2, MailingCity, MailingStateId, MailingZipCode, MailingCountryId,
                                       IsActive, InactiveOn, CreatedBy)
            VALUES (@ParishId, @MissionParishId, @BaseCommunityId, @Code, @Name, @HomePhone, @Email, @AddressLine1, @AddressLine2, @City, @StateId, @ZipCode, @CountryId,
                    @IsMailingSameAsPhysical, @MailingAddressLine1, @MailingAddressLine2, @MailingCity, @MailingStateId, @MailingZipCode, @MailingCountryId,
                    @IsActive, CASE WHEN @IsActive = 0 THEN CAST(SYSUTCDATETIME() AS date) END, @CreatedBy);
            SET @FamilyId = CAST(SCOPE_IDENTITY() AS int);

            OPEN SYMMETRIC KEY PasswordKey DECRYPTION BY CERTIFICATE PasswordCertificate;
            MERGE dbo.UserDetails AS target
            USING (SELECT RowNo, LoginEmail, Password, FirstName, LastName FROM @Members WHERE HasPortalAccess = 1) AS source
            ON 1 = 0
            WHEN NOT MATCHED BY TARGET THEN
                INSERT (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId, IsActive, IsLocked, IsDeleted, HasParishPortalAccess, CreatedBy)
                VALUES (@DioceseId, @ParishId, source.LoginEmail, ENCRYPTBYKEY(KEY_GUID(N'PasswordKey'), source.Password), source.FirstName, source.LastName, @MemberRoleId, @IsActive, 0, 0, 1, @CreatedBy)
            OUTPUT source.RowNo, inserted.Id INTO @Logins (RowNo, UserId);
            CLOSE SYMMETRIC KEY PasswordKey;

            INSERT INTO dbo.UserRole (UserId, RoleId, CreatedBy)
            SELECT UserId, @MemberRoleId, @CreatedBy FROM @Logins;

            MERGE Parish.Member AS target
            USING (SELECT m.RowNo, m.IsHead, l.UserId,
                          CASE WHEN @IsAutoCode = 1 THEN ISNULL(@MemberPrefix, N'') + CAST(@LastMemberNumber - @MemberCount + ROW_NUMBER() OVER (ORDER BY m.RowNo) AS nvarchar(10)) ELSE m.Code END AS Code,
                          m.PrefixId, m.FirstName, m.MiddleName, m.LastName, m.DateOfBirth, m.Gender, m.IsHispanic, m.EthnicityId, m.RelationshipTypeId, m.Email, m.Mobile,
                          m.BloodGroupId, m.MaritalStatus, m.HasPortalAccess
                   FROM @Members AS m
                        LEFT JOIN @Logins AS l ON l.RowNo = m.RowNo) AS source
            ON 1 = 0
            WHEN NOT MATCHED BY TARGET THEN
                INSERT (ParishId, FamilyId, UserId, Code, PrefixId, FirstName, MiddleName, LastName, DateOfBirth, Gender, IsHispanic, EthnicityId, RelationshipTypeId, Email, Mobile,
                        BloodGroupId, MaritalStatus, HasPortalAccess, IsActive, CreatedBy)
                VALUES (@ParishId, @FamilyId, source.UserId, source.Code, source.PrefixId, source.FirstName, NULLIF(source.MiddleName, N''), source.LastName, source.DateOfBirth, source.Gender,
                        source.IsHispanic, source.EthnicityId, source.RelationshipTypeId, NULLIF(source.Email, N''), source.Mobile, source.BloodGroupId, source.MaritalStatus,
                        source.HasPortalAccess, @IsActive, @CreatedBy)
            OUTPUT source.RowNo, inserted.Id, source.IsHead INTO @Inserted (RowNo, MemberId, IsHead);

            INSERT INTO Parish.MemberSacrament (MemberId, UpdatedBy)
            SELECT MemberId, @CreatedBy FROM @Inserted;

            UPDATE Parish.Family
            SET HeadMemberId = (SELECT TOP (1) MemberId FROM @Inserted ORDER BY IsHead DESC, RowNo)
            WHERE Id = @FamilyId;

            COMMIT TRANSACTION;
            SELECT @FamilyId AS Result;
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
        IF @HeadMemberId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Parish.Member WHERE Id = @HeadMemberId AND FamilyId = @Id AND IsDeleted = 0)
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            -- A family that leaves its base community gives up the presidency there.
            UPDATE b
            SET b.PresidentMemberId = NULL, b.UpdatedBy = @UpdatedBy, b.UpdatedAt = SYSUTCDATETIME()
            FROM Parish.BaseCommunity AS b
                 INNER JOIN Parish.Family AS f ON f.Id = @Id AND f.BaseCommunityId = b.Id
                 INNER JOIN Parish.Member AS m ON m.Id = b.PresidentMemberId AND m.FamilyId = f.Id
            WHERE b.Id <> ISNULL(@BaseCommunityId, 0);

            UPDATE Parish.Family
            SET MissionParishId = @MissionParishId, BaseCommunityId = @BaseCommunityId, Name = @Name, HomePhone = @HomePhone, Email = @Email, HeadMemberId = ISNULL(@HeadMemberId, HeadMemberId),
                AddressLine1 = @AddressLine1, AddressLine2 = @AddressLine2, City = @City, StateId = @StateId, ZipCode = @ZipCode, CountryId = @CountryId,
                IsMailingSameAsPhysical = @IsMailingSameAsPhysical, MailingAddressLine1 = @MailingAddressLine1, MailingAddressLine2 = @MailingAddressLine2,
                MailingCity = @MailingCity, MailingStateId = @MailingStateId, MailingZipCode = @MailingZipCode, MailingCountryId = @MailingCountryId,
                InactiveOn = CASE WHEN @IsActive = 1 THEN NULL WHEN IsActive = 1 THEN CAST(SYSUTCDATETIME() AS date) ELSE InactiveOn END,
                IsActive = @IsActive, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id;

            UPDATE Parish.Member
            SET IsActive = @IsActive, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE FamilyId = @Id AND IsDeleted = 0 AND IsActive <> @IsActive;

            UPDATE u
            SET u.IsActive = CASE WHEN @IsActive = 1 AND m.IsArchived = 0 THEN 1 ELSE 0 END, u.UpdatedBy = @UpdatedBy, u.UpdatedAt = SYSUTCDATETIME()
            FROM dbo.UserDetails AS u
                 INNER JOIN Parish.Member AS m ON m.UserId = u.Id
            WHERE m.FamilyId = @Id AND m.IsDeleted = 0 AND u.IsDeleted = 0;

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

    IF @ActionId = 3
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Parish.Family WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.Member WHERE FamilyId = @Id AND IsDeleted = 0)
        BEGIN
            SELECT -4 AS Result;
            RETURN;
        END

        UPDATE Parish.Family
        SET IsDeleted = 1, DeletedAt = SYSUTCDATETIME(), UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id;

        SELECT 1 AS Result;
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        SELECT f.Id, f.Code, f.Name, f.HomePhone, f.Email, f.HeadMemberId, LTRIM(RTRIM(ISNULL(h.LastName, N'') + N', ' + ISNULL(h.FirstName, N''))) AS HeadName,
               f.MissionParishId, mp.Name AS MissionParishName, f.BaseCommunityId, bc.Name AS BaseCommunityName, f.RegisteredOn, f.AddressLine1, f.AddressLine2, f.City, f.StateId, s.Name AS StateName, f.ZipCode,
               f.CountryId, c.Name AS CountryName, f.IsMailingSameAsPhysical, f.MailingAddressLine1, f.MailingAddressLine2, f.MailingCity, f.MailingStateId,
               ms.Name AS MailingStateName, f.MailingZipCode, f.MailingCountryId, mc.Name AS MailingCountryName, f.IsActive, f.InactiveOn
        FROM Parish.Family AS f
             LEFT JOIN Parish.Member AS h ON h.Id = f.HeadMemberId
             LEFT JOIN dbo.Parish AS mp ON mp.Id = f.MissionParishId
             LEFT JOIN Parish.BaseCommunity AS bc ON bc.Id = f.BaseCommunityId
             LEFT JOIN dbo.State AS s ON s.Id = f.StateId
             INNER JOIN dbo.Country AS c ON c.Id = f.CountryId
             LEFT JOIN dbo.State AS ms ON ms.Id = f.MailingStateId
             LEFT JOIN dbo.Country AS mc ON mc.Id = f.MailingCountryId
        WHERE f.Id = @Id AND f.ParishId = @ParishId AND f.IsDeleted = 0;

        SELECT m.Id, m.Code, LTRIM(RTRIM(m.LastName + N', ' + m.FirstName + N' ' + ISNULL(m.MiddleName, N''))) AS FullName, m.DateOfBirth, m.RelationshipTypeId,
               r.Name AS RelationshipName, m.Mobile, m.IsActive, m.IsArchived, m.HasPortalAccess, CAST(CASE WHEN m.Id = f.HeadMemberId THEN 1 ELSE 0 END AS bit) AS IsHead
        FROM Parish.Member AS m
             INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId
             INNER JOIN Parish.RelationshipType AS r ON r.Id = m.RelationshipTypeId
        WHERE m.FamilyId = @Id AND f.ParishId = @ParishId AND m.IsDeleted = 0
        ORDER BY IsHead DESC, m.LastName, m.FirstName, m.Id;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        DECLARE @OwnFamilyId int = CASE WHEN @RoleId = @MemberRoleId THEN ISNULL((SELECT TOP (1) FamilyId FROM Parish.Member WHERE UserId = @UserId AND IsDeleted = 0), -1) END;
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT f.Id
        FROM Parish.Family AS f
             LEFT JOIN Parish.Member AS h ON h.Id = f.HeadMemberId
        WHERE f.ParishId = @ParishId AND f.IsDeleted = 0
          AND (@OwnFamilyId IS NULL OR f.Id = @OwnFamilyId)
          AND (@Search IS NULL OR f.Name LIKE @Search + N'%' OR f.Code LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'code' AND @SortDescending = 0 THEN f.Code END ASC,
                 CASE WHEN @SortBy = N'code' AND @SortDescending = 1 THEN f.Code END DESC,
                 CASE WHEN @SortBy = N'headName' AND @SortDescending = 0 THEN h.LastName END ASC,
                 CASE WHEN @SortBy = N'headName' AND @SortDescending = 1 THEN h.LastName END DESC,
                 CASE WHEN @SortBy = N'registeredOn' AND @SortDescending = 0 THEN f.RegisteredOn END ASC,
                 CASE WHEN @SortBy = N'registeredOn' AND @SortDescending = 1 THEN f.RegisteredOn END DESC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN f.IsActive END ASC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN f.IsActive END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN f.Name END DESC,
                 f.Name ASC,
                 f.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT f.Id, f.Code, f.Name, f.HomePhone, LTRIM(RTRIM(ISNULL(h.LastName, N'') + N', ' + ISNULL(h.FirstName, N''))) AS HeadName,
               (SELECT COUNT(1) FROM Parish.Member AS m WHERE m.FamilyId = f.Id AND m.IsDeleted = 0) AS MemberCount, f.RegisteredOn, f.IsActive, mp.Name AS MissionParishName
        FROM @Page AS pg
             INNER JOIN Parish.Family AS f ON f.Id = pg.Id
             LEFT JOIN Parish.Member AS h ON h.Id = f.HeadMemberId
             LEFT JOIN dbo.Parish AS mp ON mp.Id = f.MissionParishId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Family AS f
        WHERE f.ParishId = @ParishId AND f.IsDeleted = 0
          AND (@OwnFamilyId IS NULL OR f.Id = @OwnFamilyId)
          AND (@Search IS NULL OR f.Name LIKE @Search + N'%' OR f.Code LIKE @Search + N'%')
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        SELECT mp.Id, mp.Name FROM dbo.Parish AS mp WHERE mp.MainParishId = @ParishId AND mp.IsDeleted = 0 ORDER BY mp.Name, mp.Id;

        SELECT c.Id AS CountryId, c.Name AS CountryName,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.State AS s WHERE s.CountryId = c.Id AND s.IsActive = 1) THEN 1 ELSE 0 END AS bit) AS HasStates
        FROM dbo.Country AS c
        WHERE c.IsActive = 1
        ORDER BY c.Name, c.Id;

        SELECT s.Id AS StateId, s.CountryId, s.Name AS StateName FROM dbo.State AS s WHERE s.IsActive = 1 ORDER BY s.Name, s.Id;

        SELECT ISNULL(@IsAutoCode, CAST(1 AS bit)) AS IsAutoCode, @FamilyPrefix AS FamilyCodePrefix, @MemberPrefix AS MemberCodePrefix, @ParishCountryId AS ParishCountryId, @ParishStateId AS ParishStateId;

        SELECT Id, Name FROM dbo.Prefix WHERE IsActive = 1 ORDER BY Id;
        SELECT Id, Name FROM dbo.Ethnicity WHERE IsActive = 1 ORDER BY Name, Id;
        SELECT Id, Code, Name FROM dbo.BloodGroup WHERE IsActive = 1 ORDER BY Id;
        SELECT Id, Name FROM Parish.RelationshipType WHERE IsActive = 1 ORDER BY Id;
        SELECT Id, Name FROM Parish.BaseCommunity WHERE ParishId = @ParishId AND IsDeleted = 0 AND IsActive = 1 ORDER BY Name, Id;
        RETURN;
    END
END
GO

-- Parish.usp_FamilyTransfer_Manage, version 2 (script 065 with the base community cleared on a transfer to another parish).
CREATE OR ALTER PROCEDURE Parish.usp_FamilyTransfer_Manage
    @ActionId          int,
    @ParishId          int,
    @FamilyId          int           = NULL,
    @ToParishId        int           = NULL,
    @ToMissionParishId int           = NULL,
    @PastorFeedback    nvarchar(max) = NULL,
    @CreatedBy         int           = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @DioceseId int = (SELECT DioceseId FROM dbo.Parish WHERE Id = @ParishId AND MainParishId IS NULL AND IsDeleted = 0);

    IF @ActionId = 1
    BEGIN
        DECLARE @FromMissionParishId int;
        SELECT @FromMissionParishId = MissionParishId FROM Parish.Family WHERE Id = @FamilyId AND ParishId = @ParishId AND IsDeleted = 0;
        IF @@ROWCOUNT = 0
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ToParishId AND DioceseId = @DioceseId AND MainParishId IS NULL AND IsDeleted = 0)
        BEGIN
            SELECT -7 AS Result;
            RETURN;
        END

        IF @ToMissionParishId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ToMissionParishId AND MainParishId = @ToParishId AND IsDeleted = 0)
        BEGIN
            SELECT -5 AS Result;
            RETURN;
        END

        IF @ToParishId <> @ParishId AND EXISTS (SELECT 1 FROM Parish.Family AS f INNER JOIN Parish.Family AS t ON t.ParishId = @ToParishId AND t.Code = f.Code AND t.IsDeleted = 0 WHERE f.Id = @FamilyId)
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END

        IF @ToParishId <> @ParishId AND EXISTS (SELECT 1 FROM Parish.Member AS m INNER JOIN Parish.Member AS t ON t.ParishId = @ToParishId AND t.Code = m.Code AND t.IsDeleted = 0 WHERE m.FamilyId = @FamilyId AND m.IsDeleted = 0)
        BEGIN
            SELECT -13 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            INSERT INTO Parish.FamilyTransfer (FamilyId, FromParishId, FromMissionParishId, ToParishId, ToMissionParishId, PastorFeedback, CreatedBy)
            VALUES (@FamilyId, @ParishId, @FromMissionParishId, @ToParishId, @ToMissionParishId, @PastorFeedback, @CreatedBy);

            -- A family that moves to another parish leaves its base community and gives up the presidency there.
            UPDATE b
            SET b.PresidentMemberId = NULL, b.UpdatedBy = @CreatedBy, b.UpdatedAt = SYSUTCDATETIME()
            FROM Parish.BaseCommunity AS b
                 INNER JOIN Parish.Member AS m ON m.Id = b.PresidentMemberId
            WHERE m.FamilyId = @FamilyId AND @ToParishId <> @ParishId;

            UPDATE Parish.Family
            SET ParishId = @ToParishId, MissionParishId = @ToMissionParishId, BaseCommunityId = CASE WHEN @ToParishId = @ParishId THEN BaseCommunityId END, UpdatedBy = @CreatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @FamilyId;

            UPDATE Parish.Member
            SET ParishId = @ToParishId, UpdatedBy = @CreatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE FamilyId = @FamilyId AND IsDeleted = 0;

            UPDATE u
            SET u.ParishId = @ToParishId, u.UpdatedBy = @CreatedBy, u.UpdatedAt = SYSUTCDATETIME()
            FROM dbo.UserDetails AS u
                 INNER JOIN Parish.Member AS m ON m.UserId = u.Id
            WHERE m.FamilyId = @FamilyId AND m.IsDeleted = 0;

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

    IF @ActionId = 2
    BEGIN
        SELECT p.Id, p.Name, p.MainParishId
        FROM dbo.Parish AS p
        WHERE p.DioceseId = @DioceseId AND p.IsDeleted = 0 AND (p.MainParishId IS NULL OR p.MainParishId <> @ParishId)
        ORDER BY p.MainParishId, p.Name, p.Id;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        SELECT t.Id, f.Name AS FamilyName, fp.Name AS FromParishName, fm.Name AS FromMissionParishName, tp.Name AS ToParishName, tm.Name AS ToMissionParishName,
               t.TransferredAt, t.PastorFeedback
        FROM Parish.FamilyTransfer AS t
             INNER JOIN Parish.Family AS f ON f.Id = t.FamilyId
             INNER JOIN dbo.Parish AS fp ON fp.Id = t.FromParishId
             LEFT JOIN dbo.Parish AS fm ON fm.Id = t.FromMissionParishId
             INNER JOIN dbo.Parish AS tp ON tp.Id = t.ToParishId
             LEFT JOIN dbo.Parish AS tm ON tm.Id = t.ToMissionParishId
        WHERE t.FamilyId = @FamilyId AND f.ParishId = @ParishId AND f.IsDeleted = 0
        ORDER BY t.TransferredAt DESC, t.Id DESC;
        RETURN;
    END
END
GO
