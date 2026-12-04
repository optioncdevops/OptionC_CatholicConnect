-- D72 check of script 682 (optionccom_ed). Read only: the list of one organization, no data is written.
-- Expect: every row of the first result set has EventCount >= 1; the second result set equals ExpectedTotal; a search for a % returns nothing unless a value holds one;
-- an organization without bookings returns no rows and a count of 0; an unknown ActionId throws 50001.
SET NOCOUNT ON;
DECLARE @Org int = (SELECT TOP 1 e.OrgId FROM dbo.Event AS e INNER JOIN Event.Booking AS b ON b.EventId = e.Id WHERE e.IsDeleted = 0 ORDER BY e.OrgId);
PRINT CONCAT('organization ', @Org);
EXEC Event.usp_ParticipantDirectory_Manage @ActionId = 1, @ParishId = @Org, @PageNumber = 1, @PageSize = 25;
SELECT COUNT(DISTINCT b.ParticipantId) AS ExpectedTotal FROM dbo.Event AS e INNER JOIN Event.Booking AS b ON b.EventId = e.Id WHERE e.OrgId = @Org AND e.IsDeleted = 0;
PRINT '--- sorted by createdDate descending, then by eventCount descending';
EXEC Event.usp_ParticipantDirectory_Manage @ActionId = 1, @ParishId = @Org, @SortBy = N'createdDate', @SortDescending = 1;
EXEC Event.usp_ParticipantDirectory_Manage @ActionId = 1, @ParishId = @Org, @SortBy = N'eventCount', @SortDescending = 1;
PRINT '--- search for a % (an ordinary character)';
EXEC Event.usp_ParticipantDirectory_Manage @ActionId = 1, @ParishId = @Org, @Search = N'%';
PRINT '--- an organization without bookings: no rows and a count of 0';
EXEC Event.usp_ParticipantDirectory_Manage @ActionId = 1, @ParishId = -1;
PRINT '--- unknown ActionId: expect error 50001';
BEGIN TRY
    EXEC Event.usp_ParticipantDirectory_Manage @ActionId = 99, @ParishId = @Org;
END TRY
BEGIN CATCH
    PRINT CONCAT('error ', ERROR_NUMBER(), ': ', ERROR_MESSAGE());
END CATCH
