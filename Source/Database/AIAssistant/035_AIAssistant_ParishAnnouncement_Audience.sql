-- AIAssistant script 035: the AI chat gives a parish user only the diocese announcements addressed to that user (2026-12-22), the rule of the Announcements page since 2.Script/948.
-- Why: the data tool kept the old rule, so a Pastor or an Admin could get the announcements for the Vicar General, the seminarians and so on, and a ministry head did not get those for "Parish Ministries Head".
-- What it holds: AIAssistant.usp_DataTool_ParishGetRecentAnnouncements re-created from 023; only the diocese rows change. The parish's own announcements, the parameters and the two result sets are as in 023.
-- Depends on: 021, 023, 010; 2.Script 100_Parish_MinistryTables.sql (Parish.vw_Ministry, Parish.vw_MinistryMember). Never re-run 023 or the all-in-one file after it without running it again.
-- Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_parish (see README.md).
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

CREATE OR ALTER PROCEDURE AIAssistant.usp_DataTool_ParishGetRecentAnnouncements
    @DioceseId int           = NULL,
    @ParishId  int,
    @UserId    int,
    @RoleId    int,
    @Period    varchar(10)   = NULL,
    @Limit     int           = 20,
    @Search    nvarchar(100) = NULL,
    @Today     date          = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Outcome tinyint = 1, @Total int = 0, @Zone nvarchar(50) = NULL;
    DECLARE @Take int = CASE WHEN @Limit IS NULL OR @Limit < 1 THEN 20 WHEN @Limit > 50 THEN 50 ELSE @Limit END;
    DECLARE @Rows TABLE (Seq int IDENTITY (1, 1) PRIMARY KEY, Label nvarchar(300) NULL, Detail nvarchar(max) NULL, OnDate date NULL, EndDate date NULL, Number int NULL);

    IF AIAssistant.fn_DataTool_Right(N'parish', 0, @ParishId, @UserId, @RoleId, 21) NOT IN (1, 2)
        SET @Outcome = 2;
    ELSE
    BEGIN
        DECLARE @Day date;
        SELECT @Day = COALESCE(@Today, t.Today), @Zone = t.TimeZoneId FROM AIAssistant.fn_DataTool_Today(0, @ParishId, NULL) AS t;

        DECLARE @OwnDioceseId int = (SELECT p.DioceseId FROM dbo.Parish AS p WHERE p.Id = @ParishId AND p.IsDeleted = 0);
        DECLARE @SeesAll bit = CASE WHEN @RoleId IN (1, 6) THEN 1 ELSE 0 END;
        DECLARE @Visible TABLE (Id int NOT NULL PRIMARY KEY, DateFrom date NOT NULL, IsDiocese bit NOT NULL);

        -- the parish's own announcements (Parish.usp_Announcement_Manage 5, the role and author rule without the Family Head and Ministries Head audiences)
        INSERT INTO @Visible (Id, DateFrom, IsDiocese)
        SELECT a.Id, a.DateFrom, 0
        FROM dbo.Announcement AS a
        WHERE a.ParishId = @ParishId AND a.IsDeleted = 0 AND a.DateFrom <= @Day AND (a.DateTo IS NULL OR a.DateTo >= @Day)
          AND (@SeesAll = 1 OR a.CreatedBy = @UserId
               OR EXISTS (SELECT 1 FROM dbo.AnnouncementAudience AS aa WHERE aa.AnnouncementId = a.Id AND aa.AudienceId IN (-1, @RoleId)))
        OPTION (RECOMPILE);

        -- the audiences of a diocese announcement the user matches: All, Parish, the role of the token, every role held, and Ministries Head (-6) for an active Director or President of a ministry of the parish
        DECLARE @MineDiocese TABLE (AudienceId int NOT NULL PRIMARY KEY);
        INSERT INTO @MineDiocese (AudienceId)
        SELECT v.AudienceId FROM (VALUES (-1), (-3), (@RoleId)) AS v (AudienceId) WHERE v.AudienceId IN (-1, -3) OR v.AudienceId > 0
        UNION
        SELECT u.PrimaryRoleId FROM dbo.UserDetails AS u WHERE u.Id = @UserId AND u.DioceseId = @OwnDioceseId AND u.IsDeleted = 0 AND u.PrimaryRoleId IS NOT NULL
        UNION
        SELECT ur.RoleId FROM dbo.UserRole AS ur INNER JOIN dbo.UserDetails AS u ON u.Id = ur.UserId WHERE ur.UserId = @UserId AND u.DioceseId = @OwnDioceseId AND u.IsDeleted = 0;

        DECLARE @MemberId int = (SELECT m.Id FROM Parish.Member AS m WHERE m.UserId = @UserId AND m.ParishId = @ParishId AND m.IsDeleted = 0);
        IF EXISTS (SELECT 1
                   FROM Parish.vw_MinistryMember AS mm
                        INNER JOIN Parish.vw_Ministry AS mi ON mi.Id = mm.MinistryId
                   WHERE mi.ParishId = @ParishId AND mi.IsDeleted = 0 AND mm.IsDeleted = 0 AND mm.Status = 1 AND mm.ManagementRoleId IN (1, 2)
                     AND ((mm.PersonType = 10 AND mm.MemberId = @MemberId) OR (mm.PersonType = 6 AND mm.UserId = @UserId)))
            INSERT INTO @MineDiocese (AudienceId) VALUES (-6);

        -- the diocese's announcements whose audience the user matches, with no exception for the Admin or the Pastor (the third branch of the same procedure)
        INSERT INTO @Visible (Id, DateFrom, IsDiocese)
        SELECT a.Id, a.DateFrom, 1
        FROM dbo.Announcement AS a
        WHERE a.DioceseId = @OwnDioceseId AND a.ParishId IS NULL AND a.IsDeleted = 0 AND a.DateFrom <= @Day AND (a.DateTo IS NULL OR a.DateTo >= @Day)
          AND EXISTS (SELECT 1 FROM dbo.AnnouncementAudience AS aa INNER JOIN @MineDiocese AS m ON m.AudienceId = aa.AudienceId WHERE aa.AnnouncementId = a.Id)
        OPTION (RECOMPILE);
        SET @Total = (SELECT COUNT(1) FROM @Visible);

        INSERT INTO @Rows (Label, Detail, OnDate, EndDate)
        SELECT TOP (@Take) a.Title, CASE WHEN v.IsDiocese = 1 THEN N'Diocese announcement. ' ELSE N'' END + LEFT(a.Content, 2000), a.DateFrom, a.DateTo
        FROM @Visible AS v
        INNER JOIN dbo.Announcement AS a ON a.Id = v.Id
        ORDER BY v.DateFrom DESC, v.Id DESC;
    END

    SELECT @Outcome AS Outcome, @Total AS TotalCount, 0 AS WithheldCount, CAST(NULL AS date) AS PeriodStart, CAST(NULL AS date) AS PeriodEnd, @Zone AS TimeZoneId;
    SELECT r.Label, r.Detail, r.OnDate, r.EndDate, r.Number FROM @Rows AS r ORDER BY r.Seq;
END
GO
