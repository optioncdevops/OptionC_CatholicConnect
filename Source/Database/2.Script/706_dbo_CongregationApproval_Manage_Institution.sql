-- Institutions, phase IN1 (items IN1-4 and IN1-5; Doc/Migration/Institution/README.md decisions IN1, IN25): dbo.usp_CongregationApproval_Manage version 5 (versions 1 to 4:
-- scripts 370, 373, 374 and 375, applied, not edited; the header of 370 describes every action, parameter, column and result). Built from the text of version 4 (script 375,
-- the latest definition). The approval of a portal assignment follows the register assignment of IN1-4 (kind 2 Institution, dbo.CongregationAssignment.InstitutionId; kind 3
-- Parish Institution retired; WorkId and ParishInstitutionId are no longer read):
--   3 = approve   an assignment (item kind 1) of kind 2 that is current gets its dbo.InstitutionStaff row (IN25) in the same transaction (dbo.usp_CongregationAssignment_StaffSync,
--                 script 703). New result -3: the member already holds that job role in that institution through another current staff row (UX_InstitutionStaff_Current);
--                 nothing is changed. Results otherwise as version 4 (1, 0, -1, -2).
--   4 = decline   as version 4 (the end date is set); the staff sync runs too (a Pending row has no staff row, so nothing changes in practice).
--   1 list, 2 get PlaceName of kind 2 = the institution's name, PlaceDetail = its type and city, RoleName = the job role's name (was: kind 3 the parish institution and its
--                 parish); the kind 3 branch is gone. Same parameters, columns, sorts and paging.
--   5 counts      unchanged.
-- ActionIds 1 to 5 as before; any other value THROWs 50001.
-- Depends on: 375_dbo_CongregationApproval_Manage_V4.sql (replaced), 620, 621, 622, 702, 701. Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes relied on: those of version 4 (except the Parish.Institution ones), PK_Institution, PK_JobRole, UX_InstitutionStaff_Current (-3), PK_CongregationMember.
-- Changes to this unapplied script (standards review, IN1):
--   - Actions 3 and 4: the decision and the staff sync are wrapped in BEGIN TRY / CATCH. The CATCH rolls back when a transaction is open; a unique violation (2601, 2627) of a
--     UX_InstitutionStaff% index (a staff row added by another session after the -3 check) answers -3, as dbo.usp_CongregationAssignment_Manage maps its own (-96); any other
--     error is re-thrown.

SET NOCOUNT ON;
GO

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

        -- IN25: approving a current kind 2 assignment adds its staff row; the member may not already hold the job role in the institution through another row.
        IF @ActionId = 3 AND @ItemKind = 1
           AND EXISTS (SELECT 1
                       FROM dbo.CongregationAssignment AS a
                       INNER JOIN dbo.CongregationMember AS m ON m.Id = a.MemberId
                       INNER JOIN dbo.InstitutionStaff AS st ON st.InstitutionId = a.InstitutionId AND st.JobRoleId = a.InstitutionJobRoleId
                                                            AND st.PersonKey = CASE WHEN m.ReligiousPersonId IS NOT NULL THEN N'R' + CAST(m.ReligiousPersonId AS nvarchar(12))
                                                                                    ELSE N'U' + CAST(m.UserId AS nvarchar(12)) END
                                                            AND st.DateTo IS NULL AND st.IsDeleted = 0
                                                            AND (st.CongregationAssignmentId IS NULL OR st.CongregationAssignmentId <> a.Id)
                       WHERE a.Id = @Id AND a.AssignmentKind = 2 AND a.EndDate IS NULL)
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        -- The decision is one UPDATE guarded by ApprovalStatus = 1: a second decision that raced this one changes no row and answers -1.
        DECLARE @Changed int;

        BEGIN TRY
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

            IF @ItemKind = 1 AND @Changed = 1
                EXEC dbo.usp_CongregationAssignment_StaffSync @AssignmentId = @Id, @UserId = @UpdatedBy;

            COMMIT TRANSACTION;
            SELECT CASE WHEN @Changed = 1 THEN 1 ELSE -1 END AS Result;
            RETURN;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            -- A staff row added by another session since the check above (UX_InstitutionStaff_Current): -3, nothing changed.
            IF ERROR_NUMBER() IN (2601, 2627) AND ERROR_MESSAGE() LIKE N'%UX_InstitutionStaff%'
            BEGIN
                SELECT -3 AS Result;
                RETURN;
            END;

            THROW;
        END CATCH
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
                                 WHEN a.AssignmentKind = 2 THEN (SELECT i.Name FROM dbo.Institution AS i WHERE i.Id = a.InstitutionId)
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
           CASE WHEN r.ItemKind = 2 THEN lp.Name WHEN a.AssignmentKind = 2 THEN i.Name WHEN a.AssignmentKind = 4 THEN ap.Name ELSE a.PlaceName END AS PlaceName,
           CASE WHEN r.ItemKind = 2 THEN lp.City WHEN a.AssignmentKind = 2 THEN CONCAT_WS(N', ', it.Name, i.City) WHEN a.AssignmentKind = 4 THEN ap.City ELSE a.PlaceCity END AS PlaceDetail,
           CASE WHEN a.AssignmentKind = 2 AND jr.Name IS NOT NULL THEN jr.Name ELSE ro.Name END AS RoleName, COALESCE(a.StartDate, l.StartedOn) AS StartDate, r.ProposedOn, r.ApprovalStatus,
           COALESCE(a.ApprovalNote, l.ApprovalNote) AS ApprovalNote, COALESCE(a.ApprovedAt, l.ApprovedAt) AS ApprovedAt,
           NULLIF(LTRIM(RTRIM(CONCAT(ub.FirstName, N' ', ub.LastName))), N'') AS ApprovedByName,
           a.RoleNote, a.IsTemporary, a.ExpectedEndDate, COALESCE(a.EndDate, l.EndedOn) AS EndDate, l.AgreementValidTo, COALESCE(a.Notes, l.Notes) AS Notes
    FROM @Page AS pg
    INNER JOIN #Rows AS r ON r.ItemKind = pg.ItemKind AND r.Id = pg.Id
    INNER JOIN @Scope AS s ON s.Id = r.PresenceId
    LEFT JOIN dbo.CongregationAssignment AS a ON r.ItemKind = 1 AND a.Id = r.Id
    LEFT JOIN dbo.CongregationRole AS ro ON ro.Id = a.RoleId
    LEFT JOIN dbo.Institution AS i ON a.AssignmentKind = 2 AND i.Id = a.InstitutionId
    LEFT JOIN dbo.InstitutionType AS it ON it.Id = i.InstitutionTypeId
    LEFT JOIN Institution.JobRole AS jr ON jr.Id = a.InstitutionJobRoleId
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
