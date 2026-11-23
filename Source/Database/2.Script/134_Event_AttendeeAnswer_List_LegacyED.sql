-- Event attendee answers on the lists (parity review of 2026-11-18 against the legacy EMS screens ViewAttendees.cshtml and ViewCheckInAttendees.cshtml: one column per registration
-- question, filled with the answer of each attendee). ONLY FOR THE LEGACY EVENT/DONOR DATABASE optionccom_ed (same as 112); the optionccom_parish twin waits for the owner.
-- Event.usp_AttendeeAnswer_List @ParishId, @EventId, @AttendeeIds: the attendees of ONE page of the list (a comma separated list of attendee ids, at most 100, 1200 characters) and their answers.
--   Result set 1: the questions of the event in the order of the form (Id, Label, InputType, Options, IsRequired, SortOrder); an event that is not of the organisation, or has
--                 been deleted, gives no row.
--   Result set 2: the answers of those attendees (AttendeeId, QuestionId, Answer); an attendee id that is not an attendee of this event gives no row.
-- Both are seeks: IX_RegistrationQuestion_EventId_SortOrder for the questions, then the primary key of Event.AttendeeAnswer (AttendeeId, QuestionId) for the ids of the page (one
-- seek per id, at most 100, 1200 characters); no list, no paging, no scan of the event's attendees. Safe to run more than once. Run with sqlcmd -I.
GO

CREATE OR ALTER PROCEDURE Event.usp_AttendeeAnswer_List
    @ParishId     int,
    @EventId      int,
    @AttendeeIds  varchar(1200)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @OwnEventId int;
    SELECT @OwnEventId = e.Id FROM dbo.Event AS e WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0;

    SELECT q.Id, q.Label, q.InputType, q.Options, q.IsRequired, q.SortOrder
    FROM Event.RegistrationQuestion AS q
    WHERE q.EventId = @OwnEventId
    ORDER BY q.SortOrder, q.Id;

    SELECT a.AttendeeId, a.QuestionId, a.Answer
    FROM (SELECT DISTINCT TRY_CAST(LTRIM(RTRIM(s.value)) AS int) AS AttendeeId FROM STRING_SPLIT(@AttendeeIds, ',') AS s) AS ids
    INNER JOIN Event.Attendee AS t ON t.Id = ids.AttendeeId AND t.EventId = @OwnEventId
    INNER JOIN Event.AttendeeAnswer AS a ON a.AttendeeId = t.Id
    WHERE ids.AttendeeId IS NOT NULL;
END
GO
