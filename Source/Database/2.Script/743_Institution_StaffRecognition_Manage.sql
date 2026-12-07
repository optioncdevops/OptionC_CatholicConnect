-- =============================================================================================================
-- Script      : 743_Institution_StaffRecognition_Manage.sql
-- Database    : optionccom_parish
-- Schema      : Institution
-- Purpose     : Institutions, phase IN5 items IN5-5 / IN5-6 (Doc/Migration/Institution/README.md decisions IN25, IN29, section 5.5, section 9 item 3; phase decisions T2,
--               T10): Institution.usp_StaffRecognition_Manage, the Role History and Recognition tabs of Staff Details (feature 3 Staff) on Institution.StaffRecognition
--               (739) and dbo.InstitutionStaff (read only).
--               Role And Position History is the person's live staff rows here (one row per role with Date From / Date To; a role change ends a row and adds one, 727),
--               rows added by a congregation assignment marked (IN25, read only). Years Of Service is calculated from the same rows, the gaps excluded: the rows'
--               periods (an open row ends today; a row starting after today is left out) are merged where they overlap or touch, and the days of the merged periods are
--               summed; years = days / 365.25, one decimal, rounded down.
--               Milestones (T10): 5, 10 and 25 years; the service record answers the milestones the person has reached and has no live award for; the Admin confirms by
--               saving an award with @MilestoneYears (one live award per person and milestone, -3, checked inside the transaction under UPDLOCK, HOLDLOCK).
--               The institution (@InstitutionId) and the caller (@UserId) come from the token; a row of another institution answers 0 (not found). @StaffId is any live
--               staff row of the person; the awards belong to the person (PersonKey, T2).
-- ActionIds   : in order with no gap (DefaultNumber in C#):
--   1 = insert (One)       @StaffId, Title, AwardedBy, AwardedOn, MilestoneYears (5, 10, 25 or NULL), Note. CreatedBy = @UserId.
--                          Result: the new Id; 0 the staff row is not found here; -3 the person already has a live award for that milestone.
--   2 = update (Two)       @Id and the same fields. Result: 1 done; 0 not found; -3.
--   3 = delete (Three)     @Id: soft delete. Result: 1; 0.
--   4 = get by id (Four)   @Id: one row Id, Title, AwardedBy, AwardedOn, MilestoneYears, Note; none when not found.
--   5 = get list (Five)    @StaffId and the paging parameters: the person's awards (Id, Title, AwardedBy, AwardedOn, MilestoneYears), then TotalCount. Search: prefix of
--                          the title. Sort whitelist title, awardedOn (default newest first); tie-breaker Id.
--   6 = service record (Six) @StaffId: result 1 one row ServiceDays, YearsOfService, FirstDateFrom, IsCurrent (none when the staff row is not found here); result 2 the role
--                          history (Id, JobRoleName, CategoryName, DateFrom, DateTo, IsCongregationAssigned), newest first; result 3 the milestone suggestions
--                          (MilestoneYears, Title "{N} Years Of Service") reached and not yet awarded.
--   Any other @ActionId: THROW 50001.
-- Indexes     : PK_InstitutionStaff, IX_InstitutionStaff_PersonKey (738), IX_StaffRecognition_StaffId, PK_StaffRecognition, PK_JobRole, PK_InstitutionRoleCategory. A person
--               keeps a few rows: small, set-based reads (window functions, no loop).
-- Depends on  : 619, 621, 622, 738, 739.
-- Re-runnable : yes (CREATE OR ALTER). Run with sqlcmd -C -I -b.
-- Status      : written 2026-12-02, NOT applied (no database in the session).
-- =============================================================================================================

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Institution.usp_StaffRecognition_Manage
    @ActionId       int,
    @InstitutionId  int,
    @UserId         int           = NULL,
    @Id             int           = NULL,
    @StaffId        int           = NULL,
    @Title          nvarchar(150) = NULL,
    @AwardedBy      nvarchar(150) = NULL,
    @AwardedOn      date          = NULL,
    @MilestoneYears tinyint       = NULL,
    @Note           nvarchar(500) = NULL,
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
    DECLARE @Key nvarchar(260);
    DECLARE @CleanSearch nvarchar(100) = NULLIF(LTRIM(RTRIM(@Search)), N'');

    IF @ActionId IN (1, 2)  -- insert / update: one live award per person and milestone
    BEGIN
        IF @ActionId = 1
            SELECT @Key = PersonKey FROM dbo.InstitutionStaff WHERE Id = @StaffId AND InstitutionId = @InstitutionId AND IsDeleted = 0;
        ELSE
            SELECT @Key = s.PersonKey
            FROM Institution.StaffRecognition AS r
            INNER JOIN dbo.InstitutionStaff AS s ON s.Id = r.StaffId
            WHERE r.Id = @Id AND r.InstitutionId = @InstitutionId AND r.IsDeleted = 0;

        IF @Key IS NULL
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            IF @MilestoneYears IS NOT NULL
               AND EXISTS (SELECT 1
                           FROM dbo.InstitutionStaff AS s WITH (UPDLOCK, HOLDLOCK)
                           INNER JOIN Institution.StaffRecognition AS r WITH (UPDLOCK, HOLDLOCK) ON r.StaffId = s.Id AND r.IsDeleted = 0
                           WHERE s.InstitutionId = @InstitutionId AND s.PersonKey = @Key AND s.IsDeleted = 0 AND r.MilestoneYears = @MilestoneYears
                             AND (@ActionId = 1 OR r.Id <> @Id))
            BEGIN
                COMMIT TRANSACTION;     -- nothing was written
                SELECT -3 AS Result;
                RETURN;
            END

            DECLARE @Result int;
            IF @ActionId = 1
            BEGIN
                INSERT INTO Institution.StaffRecognition (InstitutionId, StaffId, Title, AwardedBy, AwardedOn, MilestoneYears, Note, CreatedBy)
                VALUES (@InstitutionId, @StaffId, LTRIM(RTRIM(@Title)), NULLIF(LTRIM(RTRIM(@AwardedBy)), N''), @AwardedOn, @MilestoneYears, NULLIF(LTRIM(RTRIM(@Note)), N''), @UserId);
                SET @Result = CAST(SCOPE_IDENTITY() AS int);
            END
            ELSE
            BEGIN
                UPDATE Institution.StaffRecognition
                SET Title = LTRIM(RTRIM(@Title)), AwardedBy = NULLIF(LTRIM(RTRIM(@AwardedBy)), N''), AwardedOn = @AwardedOn, MilestoneYears = @MilestoneYears,
                    Note = NULLIF(LTRIM(RTRIM(@Note)), N''), UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @Id AND InstitutionId = @InstitutionId AND IsDeleted = 0;
                SET @Result = CASE WHEN @@ROWCOUNT > 0 THEN 1 ELSE 0 END;
            END

            COMMIT TRANSACTION;
            SELECT @Result AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- delete (soft)
    BEGIN
        UPDATE Institution.StaffRecognition
        SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND InstitutionId = @InstitutionId AND IsDeleted = 0;

        SELECT CASE WHEN @@ROWCOUNT > 0 THEN 1 ELSE 0 END AS Result;
    END
    ELSE IF @ActionId = 4   -- get by id
    BEGIN
        SELECT Id, Title, AwardedBy, AwardedOn, MilestoneYears, Note
        FROM Institution.StaffRecognition
        WHERE Id = @Id AND InstitutionId = @InstitutionId AND IsDeleted = 0;
    END
    ELSE IF @ActionId = 5   -- the person's awards: one page, then the total count
    BEGIN
        SELECT @Key = PersonKey FROM dbo.InstitutionStaff WHERE Id = @StaffId AND InstitutionId = @InstitutionId AND IsDeleted = 0;

        SELECT r.Id, r.Title, r.AwardedBy, r.AwardedOn, r.MilestoneYears
        FROM dbo.InstitutionStaff AS s
        INNER JOIN Institution.StaffRecognition AS r ON r.StaffId = s.Id AND r.IsDeleted = 0
        WHERE @Key IS NOT NULL AND s.InstitutionId = @InstitutionId AND s.PersonKey = @Key AND s.IsDeleted = 0
          AND (@CleanSearch IS NULL OR r.Title LIKE @CleanSearch + N'%')
        ORDER BY CASE WHEN @SortBy = N'title' AND @SortDescending = 0 THEN r.Title END ASC,
                 CASE WHEN @SortBy = N'title' AND @SortDescending = 1 THEN r.Title END DESC,
                 CASE WHEN @SortBy = N'awardedOn' AND @SortDescending = 0 THEN r.AwardedOn END ASC,
                 r.AwardedOn DESC, r.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM dbo.InstitutionStaff AS s
        INNER JOIN Institution.StaffRecognition AS r ON r.StaffId = s.Id AND r.IsDeleted = 0
        WHERE @Key IS NOT NULL AND s.InstitutionId = @InstitutionId AND s.PersonKey = @Key AND s.IsDeleted = 0
          AND (@CleanSearch IS NULL OR r.Title LIKE @CleanSearch + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- service record: years of service, role history, milestone suggestions
    BEGIN
        SELECT @Key = PersonKey FROM dbo.InstitutionStaff WHERE Id = @StaffId AND InstitutionId = @InstitutionId AND IsDeleted = 0;

        DECLARE @Period TABLE (StartOn date NOT NULL, EndOn date NOT NULL);
        WITH Rows AS
        (
            SELECT s.DateFrom AS StartOn, CASE WHEN s.DateTo IS NULL OR s.DateTo > @Today THEN @Today ELSE s.DateTo END AS EndOn
            FROM dbo.InstitutionStaff AS s
            WHERE @Key IS NOT NULL AND s.InstitutionId = @InstitutionId AND s.PersonKey = @Key AND s.IsDeleted = 0 AND s.DateFrom <= @Today
        ),
        Ordered AS
        (
            SELECT StartOn, EndOn, MAX(EndOn) OVER (ORDER BY StartOn, EndOn ROWS BETWEEN UNBOUNDED PRECEDING AND 1 PRECEDING) AS PreviousEnd
            FROM Rows
        ),
        Grouped AS
        (
            SELECT StartOn, EndOn,
                   SUM(CASE WHEN PreviousEnd IS NULL OR StartOn > DATEADD(DAY, 1, PreviousEnd) THEN 1 ELSE 0 END) OVER (ORDER BY StartOn, EndOn ROWS UNBOUNDED PRECEDING) AS GroupNo
            FROM Ordered
        )
        INSERT INTO @Period (StartOn, EndOn)
        SELECT MIN(StartOn), MAX(EndOn) FROM Grouped GROUP BY GroupNo;

        DECLARE @Days int = ISNULL((SELECT SUM(DATEDIFF(DAY, StartOn, EndOn) + 1) FROM @Period), 0);
        DECLARE @Years decimal(5, 1) = FLOOR(@Days * 10 / 365.25) / 10.0;

        SELECT @Days AS ServiceDays, @Years AS YearsOfService,
               (SELECT MIN(s.DateFrom) FROM dbo.InstitutionStaff AS s WHERE s.InstitutionId = @InstitutionId AND s.PersonKey = @Key AND s.IsDeleted = 0) AS FirstDateFrom,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.InstitutionStaff AS c
                                      WHERE c.InstitutionId = @InstitutionId AND c.PersonKey = @Key AND c.IsDeleted = 0 AND c.DateTo IS NULL) THEN 1 ELSE 0 END AS bit) AS IsCurrent
        WHERE @Key IS NOT NULL;

        SELECT s.Id, jr.Name AS JobRoleName, rc.Name AS CategoryName, s.DateFrom, s.DateTo,
               CAST(CASE WHEN s.CongregationAssignmentId IS NOT NULL THEN 1 ELSE 0 END AS bit) AS IsCongregationAssigned
        FROM dbo.InstitutionStaff AS s
        INNER JOIN Institution.JobRole AS jr ON jr.Id = s.JobRoleId
        INNER JOIN dbo.InstitutionRoleCategory AS rc ON rc.Id = jr.RoleCategoryId
        WHERE @Key IS NOT NULL AND s.InstitutionId = @InstitutionId AND s.PersonKey = @Key AND s.IsDeleted = 0
        ORDER BY s.DateFrom DESC, s.Id DESC;

        SELECT m.MilestoneYears, CONCAT(m.MilestoneYears, N' Years Of Service') AS Title
        FROM (VALUES (CAST(5 AS tinyint)), (CAST(10 AS tinyint)), (CAST(25 AS tinyint))) AS m (MilestoneYears)
        WHERE @Key IS NOT NULL AND @Years >= m.MilestoneYears
          AND NOT EXISTS (SELECT 1
                          FROM dbo.InstitutionStaff AS s
                          INNER JOIN Institution.StaffRecognition AS r ON r.StaffId = s.Id AND r.IsDeleted = 0
                          WHERE s.InstitutionId = @InstitutionId AND s.PersonKey = @Key AND s.IsDeleted = 0 AND r.MilestoneYears = m.MilestoneYears)
        ORDER BY m.MilestoneYears;
    END
    ELSE
        THROW 50001, N'Unknown ActionId.', 1;
END
GO
