-- Owner request 2026-12-14: on the Households page of the parish office a household may be deleted or made inactive only while no family is associated with
-- it. The delete was refused already (F19, script 852, result -6); this script adds the same refusal to the deactivation:
--   Parish.usp_Household_Manage re-created from the text of script 852 with one change: ActionId 12 (set status) with @IsActive = 0 on an active household
--   that still has current families (Parish.HouseholdFamily.EndedOn NULL) commits nothing and answers -6 (the household still has families). Activating, and
--   deactivating a household without families, are unchanged. A household that is inactive already keeps its families (F18 is otherwise unchanged).
-- Every other ActionId and result code is the text of script 852 unchanged. Depends on 852. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
GO

-- Parish.usp_Household_Manage version 2: version 1 (script 852) plus the families check of the deactivation (ActionId 12).

CREATE OR ALTER PROCEDURE Parish.usp_Household_Manage
    @ActionId       int,
    @ParishId       int,
    @Id             int            = NULL,
    @Name           nvarchar(100)  = NULL,
    @AddressLine1   nvarchar(255)  = NULL,
    @AddressLine2   nvarchar(255)  = NULL,
    @City           nvarchar(100)  = NULL,
    @StateId        int            = NULL,
    @ZipCode        nvarchar(10)   = NULL,
    @CountryId      int            = NULL,
    @HeadMemberId   int            = NULL,
    @FamilyId       int            = NULL,
    @FamilyIds      Parish.IdType  READONLY,
    @Reason         nvarchar(500)  = NULL,
    @IsActive       bit            = NULL,
    @UserId         int            = NULL,
    @PageNumber     int            = 1,
    @PageSize       int            = 10,
    @Search         nvarchar(100)  = NULL,
    @SortBy         nvarchar(50)   = NULL,
    @SortDescending bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Today date = CAST(SYSUTCDATETIME() AS date);
    DECLARE @AdultBornOnOrBefore date = DATEADD(YEAR, -18, @Today);
    DECLARE @HouseholdKind tinyint = 11;
    DECLARE @SearchPattern nvarchar(402) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL
                                                ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    DECLARE @HouseholdIsActive bit, @CurrentHeadId int, @NextNumber int;

    -- The address rules of the add (the same as the family form); the update checks them after its household lookup.
    IF @ActionId = 1
    BEGIN
        IF @StateId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.State WHERE Id = @StateId AND CountryId = @CountryId AND IsActive = 1)
        BEGIN
            SELECT -3 AS Result, CAST(NULL AS int) AS Id;
            RETURN;
        END
        IF @StateId IS NULL AND EXISTS (SELECT 1 FROM dbo.State WHERE CountryId = @CountryId AND IsActive = 1)
        BEGIN
            SELECT -4 AS Result, CAST(NULL AS int) AS Id;
            RETURN;
        END
    END

    IF @ActionId = 1
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            -- Every family must be a live family of the parish that is in no household (locks the free-family range until the commit).
            IF NOT EXISTS (SELECT 1 FROM @FamilyIds)
               OR EXISTS (SELECT 1
                          FROM @FamilyIds AS x
                               LEFT JOIN Parish.Family AS f ON f.Id = x.Id AND f.ParishId = @ParishId AND f.IsDeleted = 0
                          WHERE f.Id IS NULL
                             OR EXISTS (SELECT 1 FROM Parish.HouseholdFamily AS hf WITH (UPDLOCK, HOLDLOCK) WHERE hf.FamilyId = x.Id AND hf.EndedOn IS NULL))
            BEGIN
                COMMIT TRANSACTION;
                SELECT -1 AS Result, CAST(NULL AS int) AS Id;
                RETURN;
            END

            IF NOT EXISTS (SELECT 1
                           FROM Parish.Member AS m
                                INNER JOIN @FamilyIds AS x ON x.Id = m.FamilyId
                                INNER JOIN Parish.RelationshipType AS r ON r.Id = m.RelationshipTypeId
                           WHERE m.Id = @HeadMemberId AND m.IsDeleted = 0 AND m.IsActive = 1 AND m.IsArchived = 0 AND r.IsHeadEligible = 1
                             AND m.DateOfBirth <= @AdultBornOnOrBefore)
            BEGIN
                COMMIT TRANSACTION;
                SELECT -2 AS Result, CAST(NULL AS int) AS Id;
                RETURN;
            END

            UPDATE Parish.CodeCounter WITH (UPDLOCK, HOLDLOCK)
            SET @NextNumber = LastNumber = LastNumber + 1
            WHERE ParishId = @ParishId AND CodeKind = @HouseholdKind;
            IF @@ROWCOUNT = 0
            BEGIN
                SET @NextNumber = 1;
                INSERT INTO Parish.CodeCounter (ParishId, CodeKind, LastNumber) VALUES (@ParishId, @HouseholdKind, @NextNumber);
            END

            INSERT INTO Parish.Household (ParishId, Code, Name, HeadMemberId, AddressLine1, AddressLine2, City, StateId, ZipCode, CountryId, CreatedBy)
            VALUES (@ParishId,
                    N'HH' + CASE WHEN @NextNumber < 10000 THEN RIGHT(N'000' + CAST(@NextNumber AS nvarchar(10)), 4) ELSE CAST(@NextNumber AS nvarchar(10)) END,
                    @Name, @HeadMemberId, @AddressLine1, @AddressLine2, @City, @StateId, @ZipCode, @CountryId, @UserId);
            SET @Id = CAST(SCOPE_IDENTITY() AS int);

            INSERT INTO Parish.HouseholdFamily (HouseholdId, FamilyId, StartedOn, CreatedBy)
            SELECT @Id, x.Id, @Today, @UserId FROM @FamilyIds AS x;

            COMMIT TRANSACTION;
            SELECT 1 AS Result, @Id AS Id;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH
        RETURN;
    END

    IF @ActionId IN (2, 3, 9, 10, 11, 12)
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @HouseholdIsActive = IsActive, @CurrentHeadId = HeadMemberId
            FROM Parish.Household WITH (UPDLOCK, HOLDLOCK)
            WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;
            IF @@ROWCOUNT = 0
            BEGIN
                COMMIT TRANSACTION;
                SELECT 0 AS Result, @Id AS Id;
                RETURN;
            END

            -- F18: an inactive household is frozen except for removing a family, a status change and the delete check below.
            IF @HouseholdIsActive = 0 AND @ActionId IN (2, 9, 11)
            BEGIN
                COMMIT TRANSACTION;
                SELECT -5 AS Result, @Id AS Id;
                RETURN;
            END

            IF @ActionId = 2
               AND ((@StateId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.State WHERE Id = @StateId AND CountryId = @CountryId AND IsActive = 1))
                    OR (@StateId IS NULL AND EXISTS (SELECT 1 FROM dbo.State WHERE CountryId = @CountryId AND IsActive = 1)))
            BEGIN
                COMMIT TRANSACTION;
                SELECT CASE WHEN @StateId IS NOT NULL THEN -3 ELSE -4 END AS Result, @Id AS Id;
                RETURN;
            END

            IF @ActionId = 2
                UPDATE Parish.Household
                SET Name = @Name, AddressLine1 = @AddressLine1, AddressLine2 = @AddressLine2, City = @City, StateId = @StateId, ZipCode = @ZipCode,
                    CountryId = @CountryId, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @Id;

            IF @ActionId = 3
            BEGIN
                -- F19: only a household without current families may be deleted.
                IF EXISTS (SELECT 1 FROM Parish.HouseholdFamily WHERE HouseholdId = @Id AND EndedOn IS NULL)
                BEGIN
                    COMMIT TRANSACTION;
                    SELECT -6 AS Result, @Id AS Id;
                    RETURN;
                END
                UPDATE Parish.Household
                SET IsDeleted = 1, DeletedAt = SYSUTCDATETIME(), HeadMemberId = NULL, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @Id;
            END

            IF @ActionId = 9
            BEGIN
                IF NOT EXISTS (SELECT 1 FROM Parish.Family WHERE Id = @FamilyId AND ParishId = @ParishId AND IsDeleted = 0)
                   OR EXISTS (SELECT 1 FROM Parish.HouseholdFamily WITH (UPDLOCK, HOLDLOCK) WHERE FamilyId = @FamilyId AND EndedOn IS NULL)
                BEGIN
                    COMMIT TRANSACTION;
                    SELECT -1 AS Result, @Id AS Id;
                    RETURN;
                END
                INSERT INTO Parish.HouseholdFamily (HouseholdId, FamilyId, StartedOn, CreatedBy) VALUES (@Id, @FamilyId, @Today, @UserId);
                UPDATE Parish.Household SET UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;
            END

            IF @ActionId = 10
            BEGIN
                IF NOT EXISTS (SELECT 1 FROM Parish.HouseholdFamily WHERE HouseholdId = @Id AND FamilyId = @FamilyId AND EndedOn IS NULL)
                BEGIN
                    COMMIT TRANSACTION;
                    SELECT 0 AS Result, @Id AS Id;
                    RETURN;
                END
                -- Reassign the head before removing the head's family.
                IF EXISTS (SELECT 1 FROM Parish.Member WHERE Id = @CurrentHeadId AND FamilyId = @FamilyId AND IsDeleted = 0)
                BEGIN
                    COMMIT TRANSACTION;
                    SELECT -7 AS Result, @Id AS Id;
                    RETURN;
                END
                UPDATE Parish.HouseholdFamily
                SET EndedOn = CASE WHEN StartedOn > @Today THEN StartedOn ELSE @Today END, EndReason = 1, Reason = @Reason, EndedBy = @UserId
                WHERE HouseholdId = @Id AND FamilyId = @FamilyId AND EndedOn IS NULL;
                UPDATE Parish.Household SET UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;
            END

            IF @ActionId = 11
            BEGIN
                IF NOT EXISTS (SELECT 1
                               FROM Parish.Member AS m
                                    INNER JOIN Parish.HouseholdFamily AS hf ON hf.FamilyId = m.FamilyId AND hf.HouseholdId = @Id AND hf.EndedOn IS NULL
                                    INNER JOIN Parish.RelationshipType AS r ON r.Id = m.RelationshipTypeId
                               WHERE m.Id = @HeadMemberId AND m.IsDeleted = 0 AND m.IsActive = 1 AND m.IsArchived = 0 AND r.IsHeadEligible = 1
                                 AND m.DateOfBirth <= @AdultBornOnOrBefore)
                BEGIN
                    COMMIT TRANSACTION;
                    SELECT -2 AS Result, @Id AS Id;
                    RETURN;
                END
                IF @CurrentHeadId = @HeadMemberId
                BEGIN
                    COMMIT TRANSACTION;
                    SELECT -8 AS Result, @Id AS Id;
                    RETURN;
                END
                UPDATE Parish.Household SET HeadMemberId = @HeadMemberId, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;
            END

            IF @ActionId = 12
            BEGIN
                -- Owner request 2026-12-14 (script 907): like the delete (F19), only a household without current families may be made inactive.
                IF @IsActive = 0 AND @HouseholdIsActive = 1 AND EXISTS (SELECT 1 FROM Parish.HouseholdFamily WHERE HouseholdId = @Id AND EndedOn IS NULL)
                BEGIN
                    COMMIT TRANSACTION;
                    SELECT -6 AS Result, @Id AS Id;
                    RETURN;
                END
                UPDATE Parish.Household
                SET IsActive = @IsActive, InactiveOn = CASE WHEN @IsActive = 1 THEN NULL WHEN IsActive = 0 THEN InactiveOn ELSE @Today END,
                    UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @Id;
            END

            COMMIT TRANSACTION;
            SELECT 1 AS Result, @Id AS Id;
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
        SELECT h.Id, h.Code, h.Name, h.HeadMemberId, hd.HeadName, hd.HeadFamilyName, h.AddressLine1, h.AddressLine2, h.City, h.StateId, s.Name AS StateName,
               h.ZipCode, h.CountryId, c.Name AS CountryName, h.IsActive, h.InactiveOn, h.CreatedAt,
               (SELECT COUNT(1) FROM Parish.HouseholdFamily AS hf WHERE hf.HouseholdId = h.Id AND hf.EndedOn IS NULL) AS FamilyCount,
               (SELECT COUNT(1)
                FROM Parish.HouseholdFamily AS hf
                     INNER JOIN Parish.Member AS m ON m.FamilyId = hf.FamilyId
                WHERE hf.HouseholdId = h.Id AND hf.EndedOn IS NULL AND m.IsDeleted = 0 AND m.IsArchived = 0) AS MemberCount
        FROM Parish.Household AS h
             LEFT JOIN dbo.State AS s ON s.Id = h.StateId
             LEFT JOIN dbo.Country AS c ON c.Id = h.CountryId
             OUTER APPLY (SELECT TOP (1) LTRIM(RTRIM(m.LastName + N', ' + m.FirstName)) AS HeadName, f.Name AS HeadFamilyName
                          FROM Parish.Member AS m
                               INNER JOIN Parish.HouseholdFamily AS hf ON hf.FamilyId = m.FamilyId AND hf.HouseholdId = h.Id AND hf.EndedOn IS NULL
                               INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId
                          WHERE m.Id = h.HeadMemberId AND m.IsDeleted = 0 AND m.IsArchived = 0) AS hd
        WHERE h.Id = @Id AND h.ParishId = @ParishId AND h.IsDeleted = 0;

        SELECT f.Id, f.Code, f.Name,
               CASE WHEN fh.Id IS NOT NULL AND fh.IsDeleted = 0 AND fh.FamilyId = f.Id THEN LTRIM(RTRIM(fh.LastName + N', ' + fh.FirstName)) END AS HeadName,
               (SELECT COUNT(1) FROM Parish.Member AS m WHERE m.FamilyId = f.Id AND m.IsDeleted = 0 AND m.IsArchived = 0) AS MemberCount,
               f.IsActive, hf.StartedOn
        FROM Parish.HouseholdFamily AS hf
             INNER JOIN Parish.Household AS h ON h.Id = hf.HouseholdId
             INNER JOIN Parish.Family AS f ON f.Id = hf.FamilyId
             LEFT JOIN Parish.Member AS fh ON fh.Id = f.HeadMemberId
        WHERE hf.HouseholdId = @Id AND hf.EndedOn IS NULL AND h.ParishId = @ParishId AND h.IsDeleted = 0
        ORDER BY f.Name, f.Id;

        SELECT m.Id, LTRIM(RTRIM(m.LastName + N', ' + m.FirstName)) AS FullName, f.Id AS FamilyId, f.Name AS FamilyName, r.Name AS RelationshipName,
               CAST(CASE WHEN f.HeadMemberId = m.Id THEN 1 ELSE 0 END AS bit) AS IsFamilyHead,
               CAST(CASE WHEN h.HeadMemberId = m.Id THEN 1 ELSE 0 END AS bit) AS IsHouseholdHead, m.IsActive
        FROM Parish.HouseholdFamily AS hf
             INNER JOIN Parish.Household AS h ON h.Id = hf.HouseholdId
             INNER JOIN Parish.Family AS f ON f.Id = hf.FamilyId
             INNER JOIN Parish.Member AS m ON m.FamilyId = f.Id
             INNER JOIN Parish.RelationshipType AS r ON r.Id = m.RelationshipTypeId
        WHERE hf.HouseholdId = @Id AND hf.EndedOn IS NULL AND h.ParishId = @ParishId AND h.IsDeleted = 0 AND m.IsDeleted = 0 AND m.IsArchived = 0
        ORDER BY CASE WHEN h.HeadMemberId = m.Id THEN 0 ELSE 1 END, f.Name, CASE WHEN f.HeadMemberId = m.Id THEN 0 ELSE 1 END, m.LastName, m.FirstName, m.Id;

        SELECT hf.Id, hf.FamilyId, f.Code AS FamilyCode, f.Name AS FamilyName, hf.StartedOn, hf.EndedOn, hf.EndReason, hf.Reason
        FROM Parish.HouseholdFamily AS hf
             INNER JOIN Parish.Household AS h ON h.Id = hf.HouseholdId
             INNER JOIN Parish.Family AS f ON f.Id = hf.FamilyId
        WHERE hf.HouseholdId = @Id AND h.ParishId = @ParishId AND h.IsDeleted = 0
        ORDER BY CASE WHEN hf.EndedOn IS NULL THEN 0 ELSE 1 END, ISNULL(hf.EndedOn, hf.StartedOn) DESC, hf.Id DESC;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        DECLARE @Rows TABLE (Id int NOT NULL PRIMARY KEY, Code nvarchar(20) NOT NULL, Name nvarchar(100) NOT NULL, HeadName nvarchar(210) NULL,
                             FamilyCount int NOT NULL, MemberCount int NOT NULL, AddressLine1 nvarchar(255) NOT NULL, City nvarchar(100) NOT NULL,
                             StateName nvarchar(100) NULL, IsActive bit NOT NULL);

        INSERT INTO @Rows (Id, Code, Name, HeadName, FamilyCount, MemberCount, AddressLine1, City, StateName, IsActive)
        -- The counts are computed once per parish (one grouped pass over the open associations), not per row; the search covers the text columns only
        -- (the status has its own filter, @IsActive).
        SELECT h.Id, h.Code, h.Name, hd.HeadName, ISNULL(cnt.FamilyCount, 0), ISNULL(cnt.MemberCount, 0), h.AddressLine1, h.City, s.Name, h.IsActive
        FROM Parish.Household AS h
             LEFT JOIN dbo.State AS s ON s.Id = h.StateId
             LEFT JOIN (SELECT hf.HouseholdId, COUNT(DISTINCT hf.FamilyId) AS FamilyCount, COUNT(m.Id) AS MemberCount
                        FROM Parish.HouseholdFamily AS hf
                             INNER JOIN Parish.Household AS hp ON hp.Id = hf.HouseholdId AND hp.ParishId = @ParishId AND hp.IsDeleted = 0
                             LEFT JOIN Parish.Member AS m ON m.FamilyId = hf.FamilyId AND m.IsDeleted = 0 AND m.IsArchived = 0
                        WHERE hf.EndedOn IS NULL
                        GROUP BY hf.HouseholdId) AS cnt ON cnt.HouseholdId = h.Id
             OUTER APPLY (SELECT TOP (1) LTRIM(RTRIM(m.LastName + N', ' + m.FirstName)) AS HeadName
                          FROM Parish.Member AS m
                               INNER JOIN Parish.HouseholdFamily AS hf ON hf.FamilyId = m.FamilyId AND hf.HouseholdId = h.Id AND hf.EndedOn IS NULL
                          WHERE m.Id = h.HeadMemberId AND m.IsDeleted = 0 AND m.IsArchived = 0) AS hd
        WHERE h.ParishId = @ParishId AND h.IsDeleted = 0 AND (@IsActive IS NULL OR h.IsActive = @IsActive)
          AND (@SearchPattern IS NULL OR h.Code LIKE @SearchPattern OR h.Name LIKE @SearchPattern OR hd.HeadName LIKE @SearchPattern
               OR h.AddressLine1 LIKE @SearchPattern OR h.City LIKE @SearchPattern OR s.Name LIKE @SearchPattern)
        OPTION (RECOMPILE);

        SELECT Id, Code, Name, HeadName, FamilyCount, MemberCount, AddressLine1, City, StateName, IsActive
        FROM @Rows
        ORDER BY CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN Name END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN Name END DESC,
                 CASE WHEN @SortBy = N'headName' AND @SortDescending = 0 THEN HeadName END ASC,
                 CASE WHEN @SortBy = N'headName' AND @SortDescending = 1 THEN HeadName END DESC,
                 CASE WHEN @SortBy = N'familyCount' AND @SortDescending = 0 THEN FamilyCount END ASC,
                 CASE WHEN @SortBy = N'familyCount' AND @SortDescending = 1 THEN FamilyCount END DESC,
                 CASE WHEN @SortBy = N'memberCount' AND @SortDescending = 0 THEN MemberCount END ASC,
                 CASE WHEN @SortBy = N'memberCount' AND @SortDescending = 1 THEN MemberCount END DESC,
                 CASE WHEN @SortBy = N'addressLine1' AND @SortDescending = 0 THEN AddressLine1 END ASC,
                 CASE WHEN @SortBy = N'addressLine1' AND @SortDescending = 1 THEN AddressLine1 END DESC,
                 CASE WHEN @SortBy = N'city' AND @SortDescending = 0 THEN City END ASC,
                 CASE WHEN @SortBy = N'city' AND @SortDescending = 1 THEN City END DESC,
                 CASE WHEN @SortBy = N'stateName' AND @SortDescending = 0 THEN StateName END ASC,
                 CASE WHEN @SortBy = N'stateName' AND @SortDescending = 1 THEN StateName END DESC,
                 CASE WHEN @SortBy = N'isActive' AND @SortDescending = 0 THEN IsActive END ASC,
                 CASE WHEN @SortBy = N'isActive' AND @SortDescending = 1 THEN IsActive END DESC,
                 CASE WHEN ISNULL(@SortBy, N'code') NOT IN (N'name', N'headName', N'familyCount', N'memberCount', N'addressLine1', N'city', N'stateName', N'isActive')
                           AND @SortDescending = 0 THEN Code END ASC,
                 CASE WHEN ISNULL(@SortBy, N'code') NOT IN (N'name', N'headName', N'familyCount', N'memberCount', N'addressLine1', N'city', N'stateName', N'isActive')
                           AND @SortDescending = 1 THEN Code END DESC,
                 Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(1) AS TotalCount FROM @Rows;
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

        SELECT p.CountryId AS ParishCountryId, p.StateId AS ParishStateId FROM dbo.Parish AS p WHERE p.Id = @ParishId;
        RETURN;
    END

    IF @ActionId = 7
    BEGIN
        SELECT f.Id, f.Code, f.Name,
               CASE WHEN fh.Id IS NOT NULL AND fh.IsDeleted = 0 AND fh.FamilyId = f.Id THEN LTRIM(RTRIM(fh.LastName + N', ' + fh.FirstName)) END AS HeadName,
               (SELECT COUNT(1) FROM Parish.Member AS m WHERE m.FamilyId = f.Id AND m.IsDeleted = 0 AND m.IsArchived = 0) AS MemberCount
        FROM Parish.Family AS f
             LEFT JOIN Parish.Member AS fh ON fh.Id = f.HeadMemberId
        WHERE f.ParishId = @ParishId AND f.IsDeleted = 0 AND f.IsActive = 1
          AND NOT EXISTS (SELECT 1 FROM Parish.HouseholdFamily AS hf WHERE hf.FamilyId = f.Id AND hf.EndedOn IS NULL)
          AND (@SearchPattern IS NULL OR f.Code LIKE @SearchPattern OR f.Name LIKE @SearchPattern
               OR LTRIM(RTRIM(ISNULL(fh.LastName, N'') + N', ' + ISNULL(fh.FirstName, N''))) LIKE @SearchPattern)
        ORDER BY f.Name, f.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Family AS f
             LEFT JOIN Parish.Member AS fh ON fh.Id = f.HeadMemberId
        WHERE f.ParishId = @ParishId AND f.IsDeleted = 0 AND f.IsActive = 1
          AND NOT EXISTS (SELECT 1 FROM Parish.HouseholdFamily AS hf WHERE hf.FamilyId = f.Id AND hf.EndedOn IS NULL)
          AND (@SearchPattern IS NULL OR f.Code LIKE @SearchPattern OR f.Name LIKE @SearchPattern
               OR LTRIM(RTRIM(ISNULL(fh.LastName, N'') + N', ' + ISNULL(fh.FirstName, N''))) LIKE @SearchPattern)
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 8
    BEGIN
        DECLARE @Families TABLE (Id int NOT NULL PRIMARY KEY);
        INSERT INTO @Families (Id) SELECT Id FROM @FamilyIds;
        INSERT INTO @Families (Id)
        SELECT hf.FamilyId
        FROM Parish.HouseholdFamily AS hf
             INNER JOIN Parish.Household AS h ON h.Id = hf.HouseholdId
        WHERE @Id IS NOT NULL AND hf.HouseholdId = @Id AND hf.EndedOn IS NULL AND h.ParishId = @ParishId AND h.IsDeleted = 0
          AND NOT EXISTS (SELECT 1 FROM @Families AS x WHERE x.Id = hf.FamilyId);

        SELECT m.Id, LTRIM(RTRIM(m.LastName + N', ' + m.FirstName)) AS FullName, f.Id AS FamilyId, f.Name AS FamilyName, r.Name AS RelationshipName
        FROM @Families AS x
             INNER JOIN Parish.Family AS f ON f.Id = x.Id AND f.ParishId = @ParishId AND f.IsDeleted = 0
             INNER JOIN Parish.Member AS m ON m.FamilyId = f.Id
             INNER JOIN Parish.RelationshipType AS r ON r.Id = m.RelationshipTypeId
        WHERE m.IsDeleted = 0 AND m.IsActive = 1 AND m.IsArchived = 0 AND r.IsHeadEligible = 1 AND m.DateOfBirth <= @AdultBornOnOrBefore
        ORDER BY f.Name, f.Id, m.LastName, m.FirstName, m.Id;
        RETURN;
    END;

    THROW 50001, 'Unknown ActionId.', 1;
END
GO
