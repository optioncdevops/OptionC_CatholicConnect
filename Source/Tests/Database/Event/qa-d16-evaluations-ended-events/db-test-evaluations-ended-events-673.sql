-- D16 (Event Evaluations lists the events that have ended): proves script 673 on optionccom_ed. Read-only. Run with sqlcmd -C -I.
-- For the organisation with the most ended events it prints the Events page rule (EndsAtUtc < now, scripts 083 and 630, Completed tab) and then runs ActionId 13 of dbo.usp_Survey_Manage.
-- PASS: the number of rows of the first result set and the TotalCount of the second equal Expected, and no listed event needs the stored status Completed.
SET NOCOUNT ON;

DECLARE @OrgId int = (SELECT TOP 1 e.OrgId FROM dbo.Event AS e WHERE e.IsDeleted = 0 AND e.EndsAtUtc < SYSUTCDATETIME() GROUP BY e.OrgId ORDER BY COUNT(1) DESC);

SELECT @OrgId AS OrgId,
       (SELECT COUNT(1) FROM dbo.Event AS e WHERE e.OrgId = @OrgId AND e.IsDeleted = 0 AND e.EndsAtUtc < SYSUTCDATETIME()) AS Expected,
       (SELECT COUNT(1) FROM dbo.Event AS e INNER JOIN Event.SupportData AS s ON s.Id = e.StatusId
         WHERE e.OrgId = @OrgId AND e.IsDeleted = 0 AND e.EndsAtUtc < SYSUTCDATETIME() AND s.SystemKey <> 1) AS EndedWithoutCompletedStatus;

EXEC dbo.usp_Survey_Manage @ActionId = 13, @ParishId = @OrgId, @UserId = 1, @PageNumber = 1, @PageSize = 1000;
