-- The liturgy calendar of the Parish portal (Doc/Migration/ParishPortal/MAPPING.md row 8.2, phase 8 step C, decision P46). Replaces
-- [dbo].[ManageLiturgyCalendarDetailsForCalendarView] (no parameter: every reading and every saint of another database, three-part names, an anonymous
-- controller, L-1 to L-3). The readings belong to the Acutis portal (ParishAcutis.LiturgyReading, scripts 040 and 041); the parish only reads them, by date range.
-- The saints of the day (optionccom.Content.SaintOfDay, another database) are deferred.
--
-- Parish.usp_LiturgyCalendar_Get (reads only; a distinct job, so usp_{Feature}_{Purpose} and no ActionId): the live readings with LiturgyDate between @FromDate
-- and @ToDate (the API allows at most 62 days), by date: the date, the title, the first reading, the psalm, the second reading, the alleluia, the gospel, the
-- day of special and the notes.
-- Depends on: 040_ParishAcutis_LiturgyReading.sql. Safe to run more than once. Run with sqlcmd -I.
-- Indexes: UX_LiturgyReading_LiturgyDate of script 040 (LiturgyDate, the live rows); the script creates no object outside the Parish schema.
-- Plan check (2026-11-13, 100,000 readings on consecutive dates, inserted and rolled back): a 42-day range reads 142 pages (a seek on
-- UX_LiturgyReading_LiturgyDate and one lookup per reading), 475 ms with the first compile.

CREATE OR ALTER PROCEDURE Parish.usp_LiturgyCalendar_Get
    @FromDate date,
    @ToDate   date
AS
BEGIN
    SET NOCOUNT ON;

    SELECT r.LiturgyId AS Id, r.LiturgyDate, r.LiturgyTitle AS Title, r.FirstReading, r.Psalms, r.SecondReading, r.Alleluia, r.Gospel, r.DayOfSpecial, r.Notes
    FROM ParishAcutis.LiturgyReading AS r
    WHERE r.LiturgyDate BETWEEN @FromDate AND @ToDate AND r.IsDeleted = 0
    ORDER BY r.LiturgyDate, r.LiturgyId;
END
GO
