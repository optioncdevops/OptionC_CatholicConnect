-- Base community families and ministry members as server-paged lists (backend 0.28: every list is paged, sorted and searched in SQL).
--
-- Parish.usp_BaseCommunity_Manage (new version; ActionIds, parameters and the other result shapes unchanged)
--   6 = families (Six)   was the whole list of a community; now one page of the live families (search: prefix of the name or the code; sort name (default) / code /
--                        status), then the count, in the shape of ActionId 7. A community that is not a live one of the parish answers an empty page.
--
-- Parish.usp_MinistryMember_Manage (new version; ActionIds 1 to 4 and their result shapes unchanged)
--   5 = list (Five)      was the whole list of a ministry; now one page (search: prefix of the last or first name of the person; sort name / role / type / dateFrom /
--                        status, default the status group, then the role order, then the name), then the count. New parameters @PageNumber, @PageSize, @Search, @SortBy,
--                        @SortDescending. A ministry that is not a live one of the parish and the kind answers an empty page (it used to answer no result set).
--                        ActionId 4 (get by id) keeps its read, no longer sharing the select with ActionId 5.
--
-- Re-runnable: CREATE OR ALTER. Depends on 084 and 100.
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
        DECLARE @FamilyPage TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @FamilyPage (Id)
        SELECT f.Id
        FROM Parish.Family AS f
        WHERE f.BaseCommunityId = @Id AND f.IsDeleted = 0
          AND (@Search IS NULL OR f.Name LIKE @Search + N'%' OR f.Code LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'code' AND @SortDescending = 0 THEN f.Code END ASC,
                 CASE WHEN @SortBy = N'code' AND @SortDescending = 1 THEN f.Code END DESC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN f.IsActive END ASC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN f.IsActive END DESC,
                 CASE WHEN (@SortBy IS NULL OR @SortBy = N'name') AND @SortDescending = 1 THEN f.Name END DESC,
                 f.Name ASC,
                 f.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT f.Id, f.Code, f.Name, LTRIM(RTRIM(ISNULL(h.LastName, N'') + N', ' + ISNULL(h.FirstName, N''))) AS HeadName,
               (SELECT COUNT(1) FROM Parish.Member AS m WHERE m.FamilyId = f.Id AND m.IsDeleted = 0 AND m.IsArchived = 0) AS MemberCount, f.IsActive
        FROM @FamilyPage AS pg
             INNER JOIN Parish.Family AS f ON f.Id = pg.Id
             LEFT JOIN Parish.Member AS h ON h.Id = f.HeadMemberId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Family AS f
        WHERE f.BaseCommunityId = @Id AND f.IsDeleted = 0
          AND (@Search IS NULL OR f.Name LIKE @Search + N'%' OR f.Code LIKE @Search + N'%')
        OPTION (RECOMPILE);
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

CREATE OR ALTER PROCEDURE Parish.usp_MinistryMember_Manage
    @ActionId         int,
    @ParishId         int,
    @Kind             tinyint,
    @MinistryId       int     = NULL,
    @Id               int     = NULL,
    @PersonType       int     = NULL,
    @PersonId         int     = NULL,
    @ManagementRoleId int     = NULL,
    @DateFrom         date    = NULL,
    @DateTo           date    = NULL,
    @Status           tinyint = 1,
    @CreatedBy        int     = NULL,
    @UpdatedBy        int     = NULL,
    @PageNumber       int     = 1,
    @PageSize         int     = 10,
    @Search           nvarchar(100) = NULL,
    @SortBy           nvarchar(50)  = NULL,
    @SortDescending   bit     = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @DioceseId int = (SELECT DioceseId FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0);

    IF @ActionId = 2 OR @ActionId = 3 OR @ActionId = 4
    BEGIN
        -- The row must belong to a live ministry of the parish and the kind; its ministry is taken from the row, never from the request.
        SELECT @MinistryId = m.MinistryId
        FROM Parish.vw_MinistryMember AS m
             INNER JOIN Parish.vw_Ministry AS g ON g.Id = m.MinistryId
        WHERE m.Id = @Id AND m.IsDeleted = 0 AND g.ParishId = @ParishId AND g.Kind = @Kind AND g.IsDeleted = 0;

        IF @@ROWCOUNT = 0
        BEGIN
            IF @ActionId <> 4
                SELECT 0 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1 OR @ActionId = 2 OR @ActionId = 3
    BEGIN
        DECLARE @EstablishedOn date, @MinistryActive bit;
        SELECT @EstablishedOn = EstablishedOn, @MinistryActive = IsActive
        FROM Parish.vw_Ministry
        WHERE Id = @MinistryId AND ParishId = @ParishId AND Kind = @Kind AND IsDeleted = 0;

        IF @@ROWCOUNT = 0
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF @MinistryActive = 0
        BEGIN
            SELECT -7 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1 OR @ActionId = 2
    BEGIN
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

        IF (@Status = 3 AND @DateTo IS NULL) OR (@Status <> 3 AND @DateTo IS NOT NULL) OR @Status NOT IN (1, 2, 3)
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.vw_MinistryMember
                   WHERE MinistryId = @MinistryId AND ManagementRoleId = @ManagementRoleId AND PersonType = @PersonType AND PersonId = @PersonId AND IsDeleted = 0
                     AND (@ActionId = 1 OR Id <> @Id))
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1
    BEGIN
        DECLARE @NewMemberId int;
        DECLARE @Member int = CASE WHEN @PersonType = 10 THEN @PersonId END, @User int = CASE WHEN @PersonType = 6 THEN @PersonId END,
                @Religious int = CASE WHEN @PersonType IN (8, 9) THEN @PersonId END;
        BEGIN TRY
            BEGIN TRANSACTION;

            -- The id comes from the key table of the three member tables, so a ministry member id names one row.
            INSERT INTO Parish.MinistryMemberKey (Kind) VALUES (@Kind);
            SET @NewMemberId = CAST(SCOPE_IDENTITY() AS int);

            IF @Kind = 1
                INSERT INTO Parish.AssociationMember (Id, AssociationId, PersonType, MemberId, UserId, ReligiousPersonId, ManagementRoleId, DateFrom, DateTo, Status, CreatedBy)
                VALUES (@NewMemberId, @MinistryId, @PersonType, @Member, @User, @Religious, @ManagementRoleId, @DateFrom, @DateTo, @Status, @CreatedBy);
            ELSE IF @Kind = 2
                INSERT INTO Parish.CouncilMember (Id, CouncilId, PersonType, MemberId, UserId, ReligiousPersonId, ManagementRoleId, DateFrom, DateTo, Status, CreatedBy)
                VALUES (@NewMemberId, @MinistryId, @PersonType, @Member, @User, @Religious, @ManagementRoleId, @DateFrom, @DateTo, @Status, @CreatedBy);
            ELSE
                INSERT INTO Parish.CommunityMember (Id, CommunityId, PersonType, MemberId, UserId, ReligiousPersonId, ManagementRoleId, DateFrom, DateTo, Status, CreatedBy)
                VALUES (@NewMemberId, @MinistryId, @PersonType, @Member, @User, @Religious, @ManagementRoleId, @DateFrom, @DateTo, @Status, @CreatedBy);

            COMMIT TRANSACTION;
            SELECT @NewMemberId AS Result;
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
        DECLARE @Changed int = 0;
        IF @Kind = 1
        BEGIN
            UPDATE Parish.AssociationMember
            SET PersonType = @PersonType, MemberId = CASE WHEN @PersonType = 10 THEN @PersonId END, UserId = CASE WHEN @PersonType = 6 THEN @PersonId END,
                ReligiousPersonId = CASE WHEN @PersonType IN (8, 9) THEN @PersonId END, ManagementRoleId = @ManagementRoleId, DateFrom = @DateFrom, DateTo = @DateTo,
                Status = @Status, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND IsDeleted = 0;
            SET @Changed = @@ROWCOUNT;
        END
        ELSE IF @Kind = 2
        BEGIN
            UPDATE Parish.CouncilMember
            SET PersonType = @PersonType, MemberId = CASE WHEN @PersonType = 10 THEN @PersonId END, UserId = CASE WHEN @PersonType = 6 THEN @PersonId END,
                ReligiousPersonId = CASE WHEN @PersonType IN (8, 9) THEN @PersonId END, ManagementRoleId = @ManagementRoleId, DateFrom = @DateFrom, DateTo = @DateTo,
                Status = @Status, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND IsDeleted = 0;
            SET @Changed = @@ROWCOUNT;
        END
        ELSE IF @Kind = 4
        BEGIN
            UPDATE Parish.CommunityMember
            SET PersonType = @PersonType, MemberId = CASE WHEN @PersonType = 10 THEN @PersonId END, UserId = CASE WHEN @PersonType = 6 THEN @PersonId END,
                ReligiousPersonId = CASE WHEN @PersonType IN (8, 9) THEN @PersonId END, ManagementRoleId = @ManagementRoleId, DateFrom = @DateFrom, DateTo = @DateTo,
                Status = @Status, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND IsDeleted = 0;
            SET @Changed = @@ROWCOUNT;
        END

        SELECT @Changed AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        DECLARE @Removed int = 0;
        IF @Kind = 1
        BEGIN
            UPDATE Parish.AssociationMember SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND IsDeleted = 0;
            SET @Removed = @@ROWCOUNT;
        END
        ELSE IF @Kind = 2
        BEGIN
            UPDATE Parish.CouncilMember SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND IsDeleted = 0;
            SET @Removed = @@ROWCOUNT;
        END
        ELSE IF @Kind = 4
        BEGIN
            UPDATE Parish.CommunityMember SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND IsDeleted = 0;
            SET @Removed = @@ROWCOUNT;
        END

        SELECT @Removed AS Result;
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        SELECT m.Id, m.MinistryId, m.PersonType, r.Name AS PersonTypeName, m.PersonId,
               COALESCE(pm.LastName + N', ' + pm.FirstName, rp.LastName + N', ' + rp.FirstName, u.LastName + N', ' + u.FirstName) AS PersonName,
               m.ManagementRoleId, mr.Name AS ManagementRoleName, m.DateFrom, m.DateTo, m.Status
        FROM Parish.vw_MinistryMember AS m
             INNER JOIN dbo.ManagementRole AS mr ON mr.Id = m.ManagementRoleId
             INNER JOIN dbo.Role AS r ON r.Id = m.PersonType
             LEFT JOIN Parish.Member AS pm ON pm.Id = m.MemberId
             LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = m.ReligiousPersonId
             LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId
        WHERE m.IsDeleted = 0 AND m.Id = @Id;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        -- A ministry that is not a live one of the parish and the kind has no member: the page and the count answer empty, in their usual shape.
        IF NOT EXISTS (SELECT 1 FROM Parish.vw_Ministry WHERE Id = @MinistryId AND ParishId = @ParishId AND Kind = @Kind AND IsDeleted = 0)
            SET @MinistryId = NULL;

        DECLARE @MemberPage TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @MemberPage (Id)
        SELECT m.Id
        FROM Parish.vw_MinistryMember AS m
             INNER JOIN dbo.ManagementRole AS mr ON mr.Id = m.ManagementRoleId
             INNER JOIN dbo.Role AS r ON r.Id = m.PersonType
             LEFT JOIN Parish.Member AS pm ON pm.Id = m.MemberId
             LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = m.ReligiousPersonId
             LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId
             CROSS APPLY (SELECT COALESCE(pm.LastName + N', ' + pm.FirstName, rp.LastName + N', ' + rp.FirstName, u.LastName + N', ' + u.FirstName) AS PersonName) AS n
        WHERE m.IsDeleted = 0 AND m.MinistryId = @MinistryId
          AND (@Search IS NULL OR pm.LastName LIKE @Search + N'%' OR pm.FirstName LIKE @Search + N'%' OR rp.LastName LIKE @Search + N'%' OR rp.FirstName LIKE @Search + N'%'
               OR u.LastName LIKE @Search + N'%' OR u.FirstName LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN n.PersonName END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN n.PersonName END DESC,
                 CASE WHEN @SortBy = N'role' AND @SortDescending = 0 THEN mr.Name END ASC,
                 CASE WHEN @SortBy = N'role' AND @SortDescending = 1 THEN mr.Name END DESC,
                 CASE WHEN @SortBy = N'type' AND @SortDescending = 0 THEN r.Name END ASC,
                 CASE WHEN @SortBy = N'type' AND @SortDescending = 1 THEN r.Name END DESC,
                 CASE WHEN @SortBy = N'dateFrom' AND @SortDescending = 0 THEN m.DateFrom END ASC,
                 CASE WHEN @SortBy = N'dateFrom' AND @SortDescending = 1 THEN m.DateFrom END DESC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN m.Status END ASC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN m.Status END DESC,
                 CASE WHEN @SortBy IS NULL THEN CASE m.Status WHEN 1 THEN 1 WHEN 2 THEN 2 ELSE 3 END END ASC,
                 CASE WHEN @SortBy IS NULL THEN mr.SortOrder END ASC,
                 n.PersonName ASC,
                 m.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT m.Id, m.MinistryId, m.PersonType, r.Name AS PersonTypeName, m.PersonId,
               COALESCE(pm.LastName + N', ' + pm.FirstName, rp.LastName + N', ' + rp.FirstName, u.LastName + N', ' + u.FirstName) AS PersonName,
               m.ManagementRoleId, mr.Name AS ManagementRoleName, m.DateFrom, m.DateTo, m.Status
        FROM @MemberPage AS pg
             INNER JOIN Parish.vw_MinistryMember AS m ON m.Id = pg.Id
             INNER JOIN dbo.ManagementRole AS mr ON mr.Id = m.ManagementRoleId
             INNER JOIN dbo.Role AS r ON r.Id = m.PersonType
             LEFT JOIN Parish.Member AS pm ON pm.Id = m.MemberId
             LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = m.ReligiousPersonId
             LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.vw_MinistryMember AS m
             LEFT JOIN Parish.Member AS pm ON pm.Id = m.MemberId
             LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = m.ReligiousPersonId
             LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId
        WHERE m.IsDeleted = 0 AND m.MinistryId = @MinistryId
          AND (@Search IS NULL OR pm.LastName LIKE @Search + N'%' OR pm.FirstName LIKE @Search + N'%' OR rp.LastName LIKE @Search + N'%' OR rp.FirstName LIKE @Search + N'%'
               OR u.LastName LIKE @Search + N'%' OR u.FirstName LIKE @Search + N'%')
        OPTION (RECOMPILE);
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_MinistryMember_Manage: unknown @ActionId.', 1;
END
GO
