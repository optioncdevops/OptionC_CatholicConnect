-- Event.usp_Booking_Cancel: the staff cancel a booking from the Orders grid (defect D77, 2026-12-09, owner decision "Cancel only": no money is paid back by this action).
-- Only for the Event database optionccom_ed (the legacy ED database; the dbo.Event and Event.Booking tables of scripts 107 and 111). Depends on 111_Event_Orders_LegacyED.sql. Safe to run more than once. Run with sqlcmd -C -I -b.
--
-- One purpose, no @ActionId. Parameters: @ParishId (the organisation of the signed-in staff user, the tenant), @BookingId. Answers one row, Result:
--   1 cancelled (Status 3, UpdatedAt set) | 0 no such booking in an event of the organisation | -6 the event is Completed and locked | -21 the booking is already cancelled.
-- A Pending Payment or a Confirmed booking can be cancelled. Nothing is deleted: the attendees, items and payments stay as a record. Every count of this service already ignores Status 3 (tickets sold and remaining, the
-- discount codes left, the Confirmed and Pending cards, the revenue of the dashboard), so the tickets are free again and the amount leaves the figures at once. Indexes: the one read is by the primary key of
-- Event.Booking and the event key; nothing to add.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

CREATE OR ALTER PROCEDURE Event.usp_Booking_Cancel
    @ParishId  int,
    @BookingId int
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Status tinyint, @Completed bit;

    SELECT @Status = b.Status, @Completed = CASE WHEN s.SystemKey = 1 THEN 1 ELSE 0 END
    FROM Event.Booking AS b
    INNER JOIN dbo.Event AS e ON e.Id = b.EventId
    INNER JOIN Event.SupportData AS s ON s.Id = e.StatusId
    WHERE b.Id = @BookingId AND e.OrgId = @ParishId AND e.IsDeleted = 0;

    IF @Status IS NULL
    BEGIN
        SELECT CAST(0 AS int) AS Result;
        RETURN;
    END

    IF @Completed = 1
    BEGIN
        SELECT CAST(-6 AS int) AS Result;
        RETURN;
    END

    IF @Status = 3
    BEGIN
        SELECT CAST(-21 AS int) AS Result;
        RETURN;
    END

    UPDATE Event.Booking SET Status = 3, UpdatedAt = SYSUTCDATETIME() WHERE Id = @BookingId AND Status <> 3;

    SELECT CAST(1 AS int) AS Result;
END
GO
