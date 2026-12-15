-- =============================================================================================================
-- Script      : 881_Parish_ReadingPlan_AllRunning.sql
-- Database    : optionccom_parish
-- Schema      : Parish
-- Purpose     : The member Bible Readings tab shows every reading plan that runs today, one after the other (the page turns to the next every 5 seconds), instead of only the newest one.
--               Until now (script 858) two plans with overlapping dates left the older one hidden with no sign to the member or the admin.
-- Objects     :
--   Parish.usp_ReadingPlan_Manage   replaces 858; same parameters and ActionIds. ActionId 1 now returns two result sets for ALL running plans: the plan headers (Id, Title, Description; the parish's plans
--                 first, then church-wide ones, each group by StartDate, then Id; no row when none runs), then the passages of those plans (PlanId, Position, Reference, Title, IsRead of the caller).
--                 ActionId 2 (toggle a passage) is unchanged: it already works on the plan id it is given.
-- Indexes     : IX_ReadingPlan_Parish (ParishId, StartDate, EndDate) as before; the passages and the progress are read by their primary keys.
-- Plan check  : not run at 100,000 rows (a parish has a few plans running at once; every read is bounded by the plans of one parish plus the church-wide ones).
-- Depends on  : 858_Parish_Prayer_Combined.sql (Parish.ReadingPlan, ReadingPlanItem, ReadingPlanProgress).
-- Re-runnable : yes (CREATE OR ALTER). Run with sqlcmd -C -I -b -d optionccom_parish. Run 881 again after every run of 858.
-- No secrets, no personal data.
-- =============================================================================================================

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Parish.usp_ReadingPlan_Manage
    @ActionId int,
    @ParishId int,
    @UserId   int,
    @Id       int = NULL,
    @Position int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Today date = CAST(SYSUTCDATETIME() AS date);

    IF @ActionId = 1        -- get every plan that runs today (the parish's first, then church-wide, each oldest start first) and the passages of all of them with the caller's progress
    BEGIN
        SELECT p.Id, p.Title, p.Description
        FROM Parish.ReadingPlan AS p
        WHERE p.IsDeleted = 0 AND p.IsActive = 1 AND (p.ParishId IS NULL OR p.ParishId = @ParishId) AND @Today BETWEEN p.StartDate AND p.EndDate
        ORDER BY CASE WHEN p.ParishId IS NULL THEN 1 ELSE 0 END, p.StartDate, p.Id;

        SELECT i.PlanId, i.Position, i.Reference, i.Title, CAST(CASE WHEN g.UserId IS NULL THEN 0 ELSE 1 END AS bit) AS IsRead
        FROM Parish.ReadingPlan AS p
        INNER JOIN Parish.ReadingPlanItem AS i ON i.PlanId = p.Id
        LEFT JOIN Parish.ReadingPlanProgress AS g ON g.PlanId = i.PlanId AND g.Position = i.Position AND g.UserId = @UserId
        WHERE p.IsDeleted = 0 AND p.IsActive = 1 AND (p.ParishId IS NULL OR p.ParishId = @ParishId) AND @Today BETWEEN p.StartDate AND p.EndDate
        ORDER BY i.PlanId, i.Position;
    END
    ELSE IF @ActionId = 2   -- toggle a passage
    BEGIN
        IF @Position IS NULL OR NOT EXISTS (SELECT 1
                                            FROM Parish.ReadingPlan AS p
                                            INNER JOIN Parish.ReadingPlanItem AS i ON i.PlanId = p.Id AND i.Position = @Position
                                            WHERE p.Id = @Id AND p.IsDeleted = 0 AND p.IsActive = 1 AND (p.ParishId IS NULL OR p.ParishId = @ParishId))
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        DELETE FROM Parish.ReadingPlanProgress WHERE PlanId = @Id AND UserId = @UserId AND Position = @Position;

        IF @@ROWCOUNT > 0
            SELECT 2 AS Result;
        ELSE
        BEGIN
            BEGIN TRY
                INSERT INTO Parish.ReadingPlanProgress (PlanId, UserId, Position) VALUES (@Id, @UserId, @Position);
            END TRY
            BEGIN CATCH
                -- Two clicks at once: the primary key refused the second row, the passage is read either way.
                IF ERROR_NUMBER() NOT IN (2601, 2627)
                    THROW;
            END CATCH

            SELECT 1 AS Result;
        END
    END
    ELSE
        THROW 50001, N'Parish.usp_ReadingPlan_Manage: unknown ActionId.', 1;
END
GO
