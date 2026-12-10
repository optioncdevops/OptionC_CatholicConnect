-- Parish.usp_FamilyHead_Manage re-created from the text of 748_Parish_FamilyHead.sql with one change (phase 16 step A, found by
-- Source/Tests/Database/Parish/phase-16-family-household/db-test-748-family-head.sql on 2026-12-07): a refused change of ActionId 2 (0 not found,
-- -1 not eligible, -2 already the head) ends its transaction with COMMIT instead of ROLLBACK. Nothing was changed at that point, so COMMIT only releases
-- the lock of the family row; a ROLLBACK there also rolled back a transaction the caller had opened and is not allowed inside INSERT ... EXEC
-- (error 3915). The exception path (CATCH) still rolls back. Same parameters, ActionIds, results and history behaviour as 748; ActionIds:
--   1 = eligible members (One), 2 = change head (Two), 3 = head history (Three), 4 = correction report (Four); any other THROWs.
-- Depends on 748_Parish_FamilyHead.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

CREATE OR ALTER PROCEDURE Parish.usp_FamilyHead_Manage
    @ActionId       int,
    @ParishId       int,
    @FamilyId       int           = NULL,
    @MemberId       int           = NULL,
    @EffectiveOn    date          = NULL,
    @Reason         nvarchar(500) = NULL,
    @UpdatedBy      int           = NULL,
    @IssueType      tinyint       = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Today date = CAST(SYSUTCDATETIME() AS date);
    DECLARE @AdultBornOnOrBefore date = DATEADD(YEAR, -18, @Today);

    IF @ActionId = 1
    BEGIN
        SELECT m.Id, m.Code, LTRIM(RTRIM(m.LastName + N', ' + m.FirstName)) AS FullName, r.Name AS RelationshipName,
               CAST(CASE WHEN f.HeadMemberId = m.Id THEN 1 ELSE 0 END AS bit) AS IsHead
        FROM Parish.Family AS f
             INNER JOIN Parish.Member AS m ON m.FamilyId = f.Id
             INNER JOIN Parish.RelationshipType AS r ON r.Id = m.RelationshipTypeId
        WHERE f.Id = @FamilyId AND f.ParishId = @ParishId AND f.IsDeleted = 0
          AND m.IsDeleted = 0 AND m.IsActive = 1 AND m.IsArchived = 0 AND r.IsHeadEligible = 1 AND m.DateOfBirth <= @AdultBornOnOrBefore
        ORDER BY m.LastName, m.FirstName, m.Id;
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            DECLARE @CurrentHeadId int, @FamilyName nvarchar(100);
            SELECT @CurrentHeadId = HeadMemberId, @FamilyName = Name
            FROM Parish.Family WITH (UPDLOCK, HOLDLOCK)
            WHERE Id = @FamilyId AND ParishId = @ParishId AND IsDeleted = 0;
            IF @@ROWCOUNT = 0
            BEGIN
                COMMIT TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            IF NOT EXISTS (SELECT 1
                           FROM Parish.Member AS m
                                INNER JOIN Parish.RelationshipType AS r ON r.Id = m.RelationshipTypeId
                           WHERE m.Id = @MemberId AND m.FamilyId = @FamilyId AND m.IsDeleted = 0 AND m.IsActive = 1 AND m.IsArchived = 0
                             AND r.IsHeadEligible = 1 AND m.DateOfBirth <= @AdultBornOnOrBefore)
            BEGIN
                COMMIT TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END

            IF @CurrentHeadId = @MemberId
            BEGIN
                COMMIT TRANSACTION;
                SELECT -2 AS Result;
                RETURN;
            END

            EXEC sys.sp_set_session_context @key = N'FamilyHeadFamilyId', @value = @FamilyId;
            EXEC sys.sp_set_session_context @key = N'FamilyHeadReason', @value = @Reason;
            EXEC sys.sp_set_session_context @key = N'FamilyHeadEffectiveOn', @value = @EffectiveOn;

            UPDATE Parish.Family
            SET HeadMemberId = @MemberId, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @FamilyId;

            EXEC sys.sp_set_session_context @key = N'FamilyHeadFamilyId', @value = NULL;
            EXEC sys.sp_set_session_context @key = N'FamilyHeadReason', @value = NULL;
            EXEC sys.sp_set_session_context @key = N'FamilyHeadEffectiveOn', @value = NULL;

            -- The new and the previous head, only while they are members of this parish (a stale previous head may have moved away).
            DECLARE @Title nvarchar(200) = LEFT(N'Head Of Family Changed: ' + @FamilyName, 200);
            INSERT INTO Parish.Notification (ParishId, ToUserId, FromUserId, Title, Content, LinkPath)
            SELECT @ParishId, m.UserId, @UpdatedBy, @Title, NULL, NULL
            FROM Parish.Member AS m
                 INNER JOIN dbo.UserDetails AS u ON u.Id = m.UserId AND u.IsDeleted = 0
            WHERE m.Id IN (@MemberId, @CurrentHeadId) AND m.ParishId = @ParishId AND m.IsDeleted = 0 AND m.UserId <> ISNULL(@UpdatedBy, 0);

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            EXEC sys.sp_set_session_context @key = N'FamilyHeadFamilyId', @value = NULL;
            EXEC sys.sp_set_session_context @key = N'FamilyHeadReason', @value = NULL;
            EXEC sys.sp_set_session_context @key = N'FamilyHeadEffectiveOn', @value = NULL;
            THROW;
        END CATCH
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        SELECT h.Id, h.PreviousMemberId, LTRIM(RTRIM(pm.LastName + N', ' + pm.FirstName)) AS PreviousHeadName,
               h.NewMemberId, LTRIM(RTRIM(nm.LastName + N', ' + nm.FirstName)) AS NewHeadName,
               h.EffectiveOn, h.Reason, h.Source, LTRIM(RTRIM(ISNULL(u.LastName, N'') + N', ' + u.FirstName)) AS ChangedByName, h.ChangedAt
        FROM Parish.FamilyHeadHistory AS h
             INNER JOIN Parish.Family AS f ON f.Id = h.FamilyId
             LEFT JOIN Parish.Member AS pm ON pm.Id = h.PreviousMemberId
             LEFT JOIN Parish.Member AS nm ON nm.Id = h.NewMemberId
             LEFT JOIN dbo.UserDetails AS u ON u.Id = h.ChangedBy
        WHERE h.FamilyId = @FamilyId AND f.ParishId = @ParishId AND f.IsDeleted = 0
        ORDER BY h.ChangedAt DESC, h.Id DESC;
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        DECLARE @SearchPattern nvarchar(101) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE LTRIM(RTRIM(@Search)) + N'%' END;

        WITH Issue AS
        (
            SELECT f.Id, f.Code, f.Name, f.IsActive, f.HeadMemberId,
                   CAST(CASE WHEN f.HeadMemberId IS NULL THEN 1
                             WHEN h.Id IS NULL OR h.FamilyId <> f.Id OR h.IsDeleted = 1 THEN 2
                             WHEN h.IsArchived = 1 OR h.IsActive = 0 THEN 3
                             WHEN r.IsHeadEligible = 0 THEN 4
                             WHEN h.DateOfBirth > @AdultBornOnOrBefore THEN 5 END AS tinyint) AS IssueType,
                   CASE WHEN h.FamilyId = f.Id AND h.IsDeleted = 0 THEN LTRIM(RTRIM(h.LastName + N', ' + h.FirstName)) END AS HeadName
            FROM Parish.Family AS f
                 LEFT JOIN Parish.Member AS h ON h.Id = f.HeadMemberId
                 LEFT JOIN Parish.RelationshipType AS r ON r.Id = h.RelationshipTypeId
            WHERE f.ParishId = @ParishId AND f.IsDeleted = 0
              AND (@SearchPattern IS NULL OR f.Code LIKE @SearchPattern OR f.Name LIKE @SearchPattern)
        )
        SELECT i.Id, i.Code, i.Name, i.IsActive, i.HeadMemberId, i.HeadName, i.IssueType,
               (SELECT COUNT(1)
                FROM Parish.Member AS m
                     INNER JOIN Parish.RelationshipType AS er ON er.Id = m.RelationshipTypeId
                WHERE m.FamilyId = i.Id AND m.IsDeleted = 0 AND m.IsActive = 1 AND m.IsArchived = 0 AND er.IsHeadEligible = 1
                  AND m.DateOfBirth <= @AdultBornOnOrBefore) AS EligibleMemberCount
        FROM Issue AS i
        WHERE i.IssueType IS NOT NULL AND (@IssueType IS NULL OR i.IssueType = @IssueType)
        ORDER BY CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN i.Name END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN i.Name END DESC,
                 CASE WHEN @SortBy = N'issue' AND @SortDescending = 0 THEN i.IssueType END ASC,
                 CASE WHEN @SortBy = N'issue' AND @SortDescending = 1 THEN i.IssueType END DESC,
                 CASE WHEN ISNULL(@SortBy, N'code') NOT IN (N'name', N'issue') AND @SortDescending = 0 THEN i.Code END ASC,
                 CASE WHEN ISNULL(@SortBy, N'code') NOT IN (N'name', N'issue') AND @SortDescending = 1 THEN i.Code END DESC,
                 i.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Family AS f
             LEFT JOIN Parish.Member AS h ON h.Id = f.HeadMemberId
             LEFT JOIN Parish.RelationshipType AS r ON r.Id = h.RelationshipTypeId
        WHERE f.ParishId = @ParishId AND f.IsDeleted = 0
          AND (@SearchPattern IS NULL OR f.Code LIKE @SearchPattern OR f.Name LIKE @SearchPattern)
          AND CASE WHEN f.HeadMemberId IS NULL THEN 1
                   WHEN h.Id IS NULL OR h.FamilyId <> f.Id OR h.IsDeleted = 1 THEN 2
                   WHEN h.IsArchived = 1 OR h.IsActive = 0 THEN 3
                   WHEN r.IsHeadEligible = 0 THEN 4
                   WHEN h.DateOfBirth > @AdultBornOnOrBefore THEN 5 END IS NOT NULL
          AND (@IssueType IS NULL OR CASE WHEN f.HeadMemberId IS NULL THEN 1
                                          WHEN h.Id IS NULL OR h.FamilyId <> f.Id OR h.IsDeleted = 1 THEN 2
                                          WHEN h.IsArchived = 1 OR h.IsActive = 0 THEN 3
                                          WHEN r.IsHeadEligible = 0 THEN 4
                                          WHEN h.DateOfBirth > @AdultBornOnOrBefore THEN 5 END = @IssueType)
        OPTION (RECOMPILE);
        RETURN;
    END;

    THROW 50001, 'Unknown ActionId.', 1;
END
GO
