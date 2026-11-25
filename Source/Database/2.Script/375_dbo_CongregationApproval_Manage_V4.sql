-- Religious Congregations, phase RC8: dbo.usp_CongregationApproval_Manage version 4 (versions 1 to 3 in scripts 370, 373, 374; applied, not edited; the header of 370 describes
-- every action, parameter, column and result). Built from the live definition of version 3 (identical to script 374). Agreed with RC7 (2026-11-23, approval-column contract
-- item 3): a Declined item ends, so it frees UX_CongregationParish_Open and UX_CongregationParish_Entrusted (a Pending Entrusted proposal blocks another Entrusted link only
-- until it is decided) and is no longer an open assignment:
--   4 = decline   also sets EndedOn (parish link) or EndDate (assignment) when it is empty: today (the server's date, as in RC4), or the start date when that is later (the
--                 CHECKs keep the end not before the start). The row stays (not deleted), so the inbox and the Diocese lists still show it as Declined.
-- Approve is unchanged (the row stays open). Every other action, parameter, column and result is the text of version 3.
-- Depends on: 374_dbo_CongregationApproval_Manage_V3.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

CREATE OR ALTER PROCEDURE dbo.usp_CongregationApproval_Manage
    @ActionId         int,
    @DioceseId        int,
    @CongregationType tinyint,
    @ItemKind         tinyint        = NULL,
    @Id               int            = NULL,
    @PresenceId       int            = NULL,
    @ApprovalStatus   tinyint        = NULL,
    @AssignmentKind   tinyint        = NULL,
    @ApprovalNote     nvarchar(1000) = NULL,
    @UpdatedBy        int            = NULL,
    @PageNumber       int            = 1,
    @PageSize         int            = 10,
    @Search           nvarchar(100)  = NULL,
    @SortBy           nvarchar(50)   = NULL,
    @SortDescending   bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId NOT BETWEEN 1 AND 5
        THROW 50001, 'Unknown ActionId.', 1;

    SET @ApprovalNote = NULLIF(LTRIM(RTRIM(@ApprovalNote)), N'');
    DECLARE @Today date = CAST(GETDATE() AS date);

    -- The presences of the diocese and type: few (one per congregation present in the diocese).
    DECLARE @Scope TABLE (Id int NOT NULL PRIMARY KEY, CongregationName nvarchar(250) NOT NULL, Abbreviation nvarchar(20) NULL);

    INSERT INTO @Scope (Id, CongregationName, Abbreviation)
    SELECT p.Id, c.Name, c.Abbreviation
    FROM dbo.CongregationPresence AS p
    INNER JOIN dbo.Congregation AS c ON c.Id = p.CongregationId
    WHERE p.DioceseId = @DioceseId AND p.IsDeleted = 0 AND c.CongregationType = @CongregationType
      AND (@PresenceId IS NULL OR @ActionId <> 1 OR p.Id = @PresenceId);

    IF @ActionId IN (3, 4)
    BEGIN
        DECLARE @CurrentStatus tinyint;

        IF @ActionId = 4 AND @ApprovalNote IS NULL
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END

        IF @ItemKind = 1
            SELECT @CurrentStatus = a.ApprovalStatus
            FROM dbo.CongregationAssignment AS a
            INNER JOIN dbo.CongregationMember AS m ON m.Id = a.MemberId
            INNER JOIN @Scope AS s ON s.Id = m.PresenceId
            WHERE a.Id = @Id AND a.IsDeleted = 0 AND m.IsDeleted = 0 AND a.ApprovalStatus IS NOT NULL;
        ELSE IF @ItemKind = 2
            SELECT @CurrentStatus = l.ApprovalStatus
            FROM dbo.CongregationParish AS l
            INNER JOIN @Scope AS s ON s.Id = l.PresenceId
            WHERE l.Id = @Id AND l.IsDeleted = 0 AND l.ApprovalStatus IS NOT NULL;

        IF @CurrentStatus IS NULL
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF @CurrentStatus <> 1
        BEGIN
            SELECT -1 AS Result;
            RETURN;
        END

        -- The decision is one UPDATE guarded by ApprovalStatus = 1: a second decision that raced this one changes no row and answers -1.
        DECLARE @Changed int;

        BEGIN TRANSACTION;

        IF @ItemKind = 1
            UPDATE dbo.CongregationAssignment
            SET ApprovalStatus = CASE WHEN @ActionId = 3 THEN 2 ELSE 3 END, ApprovalNote = @ApprovalNote, ApprovedBy = @UpdatedBy, ApprovedAt = SYSUTCDATETIME(),
                EndDate = CASE WHEN @ActionId = 4 AND EndDate IS NULL THEN CASE WHEN StartDate > @Today THEN StartDate ELSE @Today END ELSE EndDate END,
                UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND ApprovalStatus = 1;
        ELSE
            UPDATE dbo.CongregationParish
            SET ApprovalStatus = CASE WHEN @ActionId = 3 THEN 2 ELSE 3 END, ApprovalNote = @ApprovalNote, ApprovedBy = @UpdatedBy, ApprovedAt = SYSUTCDATETIME(),
                EndedOn = CASE WHEN @ActionId = 4 AND EndedOn IS NULL THEN CASE WHEN StartedOn > @Today THEN StartedOn ELSE @Today END ELSE EndedOn END,
                UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND ApprovalStatus = 1;

        SET @Changed = @@ROWCOUNT;
        COMMIT TRANSACTION;
        SELECT CASE WHEN @Changed = 1 THEN 1 ELSE -1 END AS Result;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        SELECT x.PresenceId, SUM(x.Cnt) AS PendingCount
        FROM (SELECT m.PresenceId, COUNT(1) AS Cnt
              FROM @Scope AS s
              INNER JOIN dbo.CongregationMember AS m ON m.PresenceId = s.Id AND m.IsDeleted = 0
              INNER JOIN dbo.CongregationAssignment AS a ON a.MemberId = m.Id AND a.ApprovalStatus = 1 AND a.IsDeleted = 0
              GROUP BY m.PresenceId
              UNION ALL
              SELECT l.PresenceId, COUNT(1)
              FROM @Scope AS s
              INNER JOIN dbo.CongregationParish AS l ON l.PresenceId = s.Id AND l.ApprovalStatus = 1 AND l.IsDeleted = 0
              GROUP BY l.PresenceId) AS x
        GROUP BY x.PresenceId
        ORDER BY x.PresenceId;
        RETURN;
    END

    -- 1 list, 2 get. Version 3: the rows go to a temporary table (statistics, parallel insert) with the congregation names and, only when the get, the search or the place sort
    -- needs it, the place name; the search filters while inserting; the page is sorted from that table alone (version 2 joined the presences again for every row).
    CREATE TABLE #Rows
    (
        ItemKind         tinyint       NOT NULL,
        Id               int           NOT NULL,
        PresenceId       int           NOT NULL,
        CongregationName nvarchar(250) NOT NULL,
        FirstName        nvarchar(100) NULL,
        LastName         nvarchar(100) NULL,
        PlaceName        nvarchar(500) NULL,
        ProposedOn       datetime2(3)  NOT NULL,
        ApprovalStatus   tinyint       NOT NULL,
        PRIMARY KEY (ItemKind, Id)
    );

    DECLARE @NeedPlace bit = CASE WHEN @ActionId = 2 OR @Search IS NOT NULL OR @SortBy = N'place' THEN 1 ELSE 0 END;

    IF ISNULL(@ItemKind, 1) = 1
        INSERT INTO #Rows (ItemKind, Id, PresenceId, CongregationName, FirstName, LastName, PlaceName, ProposedOn, ApprovalStatus)
        SELECT 1, a.Id, m.PresenceId, s.CongregationName, x.FirstName, x.LastName, pl.PlaceName, a.CreatedAt, a.ApprovalStatus
        FROM @Scope AS s
        INNER JOIN dbo.CongregationMember AS m ON m.PresenceId = s.Id AND m.IsDeleted = 0
        INNER JOIN dbo.CongregationAssignment AS a ON a.MemberId = m.Id AND a.ApprovalStatus IS NOT NULL AND a.IsDeleted = 0
        LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = m.ReligiousPersonId
        LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId
        CROSS APPLY (SELECT COALESCE(rp.FirstName, u.FirstName) AS FirstName, COALESCE(rp.LastName, u.LastName) AS LastName) AS x
        CROSS APPLY (SELECT CASE WHEN @NeedPlace = 0 THEN a.PlaceName
                                 WHEN a.AssignmentKind = 3 THEN (SELECT i.Name FROM Parish.Institution AS i WHERE i.Id = a.ParishInstitutionId)
                                 WHEN a.AssignmentKind = 4 THEN (SELECT pa.Name FROM dbo.Parish AS pa WHERE pa.Id = a.ParishId)
                                 ELSE a.PlaceName END AS PlaceName) AS pl
        WHERE ((@ActionId = 2 AND a.Id = @Id)
               OR (@ActionId = 1 AND (@ApprovalStatus IS NULL OR a.ApprovalStatus = @ApprovalStatus) AND (@AssignmentKind IS NULL OR a.AssignmentKind = @AssignmentKind)))
          AND (@Search IS NULL OR @ActionId = 2 OR x.FirstName LIKE @Search + N'%' OR x.LastName LIKE @Search + N'%' OR pl.PlaceName LIKE @Search + N'%'
               OR s.CongregationName LIKE @Search + N'%' OR s.Abbreviation LIKE @Search + N'%')
        OPTION (RECOMPILE);

    IF ISNULL(@ItemKind, 2) = 2 AND (@ActionId = 2 OR @AssignmentKind IS NULL)
        INSERT INTO #Rows (ItemKind, Id, PresenceId, CongregationName, PlaceName, ProposedOn, ApprovalStatus)
        SELECT 2, l.Id, l.PresenceId, s.CongregationName, pl.PlaceName, l.CreatedAt, l.ApprovalStatus
        FROM @Scope AS s
        INNER JOIN dbo.CongregationParish AS l ON l.PresenceId = s.Id AND l.ApprovalStatus IS NOT NULL AND l.IsDeleted = 0
        CROSS APPLY (SELECT CASE WHEN @NeedPlace = 1 THEN (SELECT pa.Name FROM dbo.Parish AS pa WHERE pa.Id = l.ParishId) END AS PlaceName) AS pl
        WHERE ((@ActionId = 2 AND l.Id = @Id)
               OR (@ActionId = 1 AND (@ApprovalStatus IS NULL OR l.ApprovalStatus = @ApprovalStatus)))
          AND (@Search IS NULL OR @ActionId = 2 OR pl.PlaceName LIKE @Search + N'%' OR s.CongregationName LIKE @Search + N'%' OR s.Abbreviation LIKE @Search + N'%')
        OPTION (RECOMPILE);

    DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, ItemKind tinyint NOT NULL, Id int NOT NULL);

    INSERT INTO @Page (ItemKind, Id)
    SELECT r.ItemKind, r.Id
    FROM #Rows AS r
    ORDER BY CASE WHEN @SortBy = N'kind' AND @SortDescending = 0 THEN r.ItemKind END ASC,
             CASE WHEN @SortBy = N'kind' AND @SortDescending = 1 THEN r.ItemKind END DESC,
             CASE WHEN @SortBy = N'congregation' AND @SortDescending = 0 THEN r.CongregationName END ASC,
             CASE WHEN @SortBy = N'congregation' AND @SortDescending = 1 THEN r.CongregationName END DESC,
             CASE WHEN @SortBy = N'member' AND @SortDescending = 0 THEN r.LastName END ASC,
             CASE WHEN @SortBy = N'member' AND @SortDescending = 1 THEN r.LastName END DESC,
             CASE WHEN @SortBy = N'member' AND @SortDescending = 0 THEN r.FirstName END ASC,
             CASE WHEN @SortBy = N'member' AND @SortDescending = 1 THEN r.FirstName END DESC,
             CASE WHEN @SortBy = N'place' AND @SortDescending = 0 THEN r.PlaceName END ASC,
             CASE WHEN @SortBy = N'place' AND @SortDescending = 1 THEN r.PlaceName END DESC,
             CASE WHEN @SortBy = N'proposedOn' AND @SortDescending = 0 THEN r.ProposedOn END ASC,
             CASE WHEN @SortBy = N'proposedOn' AND @SortDescending = 1 THEN r.ProposedOn END DESC,
             CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN r.ApprovalStatus END ASC,
             CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN r.ApprovalStatus END DESC,
             r.ApprovalStatus ASC, r.ProposedOn DESC, r.ItemKind ASC, r.Id ASC
    OFFSET (CASE WHEN @ActionId = 2 THEN 0 ELSE (@PageNumber - 1) * @PageSize END) ROWS FETCH NEXT (CASE WHEN @ActionId = 2 THEN 1 ELSE @PageSize END) ROWS ONLY
    OPTION (RECOMPILE);

    SELECT r.ItemKind, r.Id, r.PresenceId, s.CongregationName, s.Abbreviation AS CongregationAbbreviation,
           a.MemberId, r.FirstName, r.LastName, a.AssignmentKind, l.LinkKind,
           CASE WHEN r.ItemKind = 2 THEN lp.Name WHEN a.AssignmentKind = 3 THEN i.Name WHEN a.AssignmentKind = 4 THEN ap.Name ELSE a.PlaceName END AS PlaceName,
           CASE WHEN r.ItemKind = 2 THEN lp.City WHEN a.AssignmentKind = 3 THEN ip.Name WHEN a.AssignmentKind = 4 THEN ap.City ELSE a.PlaceCity END AS PlaceDetail,
           ro.Name AS RoleName, COALESCE(a.StartDate, l.StartedOn) AS StartDate, r.ProposedOn, r.ApprovalStatus,
           COALESCE(a.ApprovalNote, l.ApprovalNote) AS ApprovalNote, COALESCE(a.ApprovedAt, l.ApprovedAt) AS ApprovedAt,
           NULLIF(LTRIM(RTRIM(CONCAT(ub.FirstName, N' ', ub.LastName))), N'') AS ApprovedByName,
           a.RoleNote, a.IsTemporary, a.ExpectedEndDate, COALESCE(a.EndDate, l.EndedOn) AS EndDate, l.AgreementValidTo, COALESCE(a.Notes, l.Notes) AS Notes
    FROM @Page AS pg
    INNER JOIN #Rows AS r ON r.ItemKind = pg.ItemKind AND r.Id = pg.Id
    INNER JOIN @Scope AS s ON s.Id = r.PresenceId
    LEFT JOIN dbo.CongregationAssignment AS a ON r.ItemKind = 1 AND a.Id = r.Id
    LEFT JOIN dbo.CongregationRole AS ro ON ro.Id = a.RoleId
    LEFT JOIN Parish.Institution AS i ON i.Id = a.ParishInstitutionId
    LEFT JOIN dbo.Parish AS ip ON ip.Id = i.ParishId
    LEFT JOIN dbo.Parish AS ap ON ap.Id = a.ParishId
    LEFT JOIN dbo.CongregationParish AS l ON r.ItemKind = 2 AND l.Id = r.Id
    LEFT JOIN dbo.Parish AS lp ON lp.Id = l.ParishId
    LEFT JOIN dbo.UserDetails AS ub ON ub.Id = COALESCE(a.ApprovedBy, l.ApprovedBy)
    ORDER BY pg.RowNo
    OPTION (RECOMPILE);

    IF @ActionId = 1
        SELECT COUNT(1) AS TotalCount FROM #Rows;
END
GO
