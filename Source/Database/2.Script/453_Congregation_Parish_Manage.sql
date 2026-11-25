-- Religious Congregations, phase RC10 (owner decision 2026-11-23, rule 0.25): Congregation.usp_Parish_Manage, moved from dbo.usp_CongregationPortalParish_Manage because only the Congregation service
-- uses it. The body is the live definition of dbo.usp_CongregationPortalParish_Manage on 2026-11-23 (last script 399), unchanged except the schema and the names of the moved objects
-- (dbo.fn_CongregationPortalScope -> Congregation.fn_PortalScope, dbo.usp_CongregationPortal*_Manage -> Congregation.usp_*_Manage). The old dbo copy is dropped by
-- 454_dbo_CongregationPortal_Drop.sql once the Congregation API calls this one.
-- Depends on: 440_Congregation_Schema.sql, 443_Congregation_PortalScope.sql and the objects named in the original header below. Safe to run more than once. Run with sqlcmd -C -I -b.
--
-- Original header (dbo version):
-- Religious Congregations, phase RC7 (README section 10.2 PortalParish, decisions RC14, RC19; PORTAL-FRONTEND-SHAPES.md item 10): Congregation.usp_Parish_Manage, the parish
-- links of the Congregation portal, a Provincial's only (every action answers "not found" for a Local Superior; the API answers 403 before). The diocese owns the links (RC14): the
-- portal lists them and proposes a new one, which starts Pending (ApprovalStatus 1, script 390) until the diocese approves it (RC8). Scope from the token (RC17): @CongregationId,
-- @ProvinceId (Congregation.fn_PortalScope). The proposal runs dbo.usp_CongregationParish_Manage action 1 (script 468) with the presence's diocese and the congregation's type, so
-- its rules and answer codes apply unchanged (an open link or proposal to the same parish -99; the parish already entrusted, or an Entrusted proposal pending, -98; Entrusted on a
-- women's congregation -8).
-- @ActionId, in order with no gap (DefaultNumber in C#):
--   1 = list (One)        one page, then the total count: the links of every presence in scope (optional @PresenceId, @LinkKind, @Status 1 current (not ended) / 2 ended,
--                         @ApprovalStatus). Columns: the Diocese list columns (Id, PresenceId, ParishId, ParishName, ParishCity, LinkKind, StartedOn, AgreementValidTo, EndedOn,
--                         Notes) plus DioceseName, ApprovalStatus (NULL when the diocese entered the link), ApprovalNote. @Search: parish name prefix; @SortBy parish (default),
--                         diocese, linkKind, startedOn, agreementValidTo, endedOn, approval.
--   2 = propose (Two)     @PresenceId (in scope), @ParishId, @LinkKind, @StartedOn, @Notes, @CreatedBy. Result: the new link Id (Pending), 0 the presence is not in scope, or a
--                         code of the Diocese action 1 (-5, -7, -8, -98, -99). No agreement date is proposed (the diocese records it).
--   Unknown ActionId: THROW 50001.
-- Indexes relied on: those of Congregation.fn_PortalScope, IX_CongregationParish_PresenceId, UX_CongregationParish_Open, UX_CongregationParish_Entrusted.
-- Depends on: 390_dbo_CongregationApproval.sql, 392_dbo_CongregationPortalScope.sql, 468_dbo_CongregationHouse_Manage.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

CREATE OR ALTER PROCEDURE Congregation.usp_Parish_Manage
    @ActionId       int,
    @CongregationId int,
    @ProvinceId     int            = NULL,
    @HouseId        int            = NULL,
    @PresenceId     int            = NULL,
    @ParishId       int            = NULL,
    @LinkKind       tinyint        = NULL,
    @StartedOn      date           = NULL,
    @Notes          nvarchar(1000) = NULL,
    @Status         tinyint        = NULL,
    @ApprovalStatus tinyint        = NULL,
    @CreatedBy      int            = NULL,
    @PageNumber     int            = 1,
    @PageSize       int            = 10,
    @Search         nvarchar(100)  = NULL,
    @SortBy         nvarchar(50)   = NULL,
    @SortDescending bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId NOT BETWEEN 1 AND 2
        THROW 50001, 'Unknown ActionId.', 1;

    IF @ActionId = 2        -- propose: the Diocese insert, then Pending, one transaction
    BEGIN
        DECLARE @DioceseId int, @CongregationType tinyint, @Result int, @OwnTransaction bit;
        DECLARE @Out TABLE (Result int NOT NULL);

        SELECT @DioceseId = s.DioceseId, @CongregationType = s.CongregationType
        FROM Congregation.fn_PortalScope(@CongregationId, @ProvinceId, @HouseId) AS s
        WHERE s.PresenceId = @PresenceId AND @HouseId IS NULL;
        IF @DioceseId IS NULL
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        SET @OwnTransaction = CASE WHEN @@TRANCOUNT = 0 THEN 1 ELSE 0 END;
        IF @OwnTransaction = 1 BEGIN TRANSACTION; ELSE SAVE TRANSACTION PortalParishPropose;

        INSERT INTO @Out (Result)
        EXEC dbo.usp_CongregationParish_Manage @ActionId = 1, @DioceseId = @DioceseId, @CongregationType = @CongregationType, @PresenceId = @PresenceId, @ParishId = @ParishId,
             @LinkKind = @LinkKind, @StartedOn = @StartedOn, @Notes = @Notes, @CreatedBy = @CreatedBy;
        SELECT @Result = Result FROM @Out;

        IF @Result > 0
            UPDATE dbo.CongregationParish SET ApprovalStatus = 1 WHERE Id = @Result;

        IF @OwnTransaction = 1
            COMMIT TRANSACTION;

        SELECT ISNULL(@Result, 0) AS Result;
        RETURN;
    END

    -- 1 = list
    DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL, DioceseName nvarchar(250) NOT NULL);

    INSERT INTO @Page (Id, DioceseName)
    SELECT l.Id, s.DioceseName
    FROM Congregation.fn_PortalScope(@CongregationId, @ProvinceId, @HouseId) AS s
    INNER JOIN dbo.CongregationParish AS l ON l.PresenceId = s.PresenceId AND l.IsDeleted = 0
    INNER JOIN dbo.Parish AS pa ON pa.Id = l.ParishId
    WHERE @HouseId IS NULL
      AND (@PresenceId IS NULL OR s.PresenceId = @PresenceId)
      AND (@LinkKind IS NULL OR l.LinkKind = @LinkKind)
      AND (@Status IS NULL OR (@Status = 1 AND l.EndedOn IS NULL) OR (@Status = 2 AND l.EndedOn IS NOT NULL))
      AND (@ApprovalStatus IS NULL OR l.ApprovalStatus = @ApprovalStatus)
      AND (@Search IS NULL OR pa.Name LIKE @Search + N'%')
    ORDER BY CASE WHEN @SortBy = N'diocese' AND @SortDescending = 0 THEN s.DioceseName END ASC,
             CASE WHEN @SortBy = N'diocese' AND @SortDescending = 1 THEN s.DioceseName END DESC,
             CASE WHEN @SortBy = N'linkKind' AND @SortDescending = 0 THEN l.LinkKind END ASC,
             CASE WHEN @SortBy = N'linkKind' AND @SortDescending = 1 THEN l.LinkKind END DESC,
             CASE WHEN @SortBy = N'startedOn' AND @SortDescending = 0 THEN l.StartedOn END ASC,
             CASE WHEN @SortBy = N'startedOn' AND @SortDescending = 1 THEN l.StartedOn END DESC,
             CASE WHEN @SortBy = N'agreementValidTo' AND @SortDescending = 0 THEN l.AgreementValidTo END ASC,
             CASE WHEN @SortBy = N'agreementValidTo' AND @SortDescending = 1 THEN l.AgreementValidTo END DESC,
             CASE WHEN @SortBy = N'endedOn' AND @SortDescending = 0 THEN l.EndedOn END ASC,
             CASE WHEN @SortBy = N'endedOn' AND @SortDescending = 1 THEN l.EndedOn END DESC,
             CASE WHEN @SortBy = N'approval' AND @SortDescending = 0 THEN l.ApprovalStatus END ASC,
             CASE WHEN @SortBy = N'approval' AND @SortDescending = 1 THEN l.ApprovalStatus END DESC,
             CASE WHEN @SortDescending = 1 AND ISNULL(@SortBy, N'parish') NOT IN (N'diocese', N'linkKind', N'startedOn', N'agreementValidTo', N'endedOn', N'approval') THEN pa.Name END DESC,
             pa.Name ASC, l.Id ASC
    OPTION (RECOMPILE);

    SELECT l.Id, l.PresenceId, pg.DioceseName, l.ParishId, pa.Name AS ParishName, pa.City AS ParishCity, l.LinkKind, l.StartedOn, l.AgreementValidTo, l.EndedOn, l.Notes,
           l.ApprovalStatus, l.ApprovalNote
    FROM @Page AS pg
    INNER JOIN dbo.CongregationParish AS l ON l.Id = pg.Id
    INNER JOIN dbo.Parish AS pa ON pa.Id = l.ParishId
    WHERE pg.RowNo > (@PageNumber - 1) * @PageSize AND pg.RowNo <= @PageNumber * @PageSize
    ORDER BY pg.RowNo;

    SELECT COUNT(1) AS TotalCount FROM @Page;
END
GO
