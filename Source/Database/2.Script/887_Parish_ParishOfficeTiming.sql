-- Parish office timings (owner request 2026-12-10, after the static prototype https://demo.optionc.com/parish/ "Parish office timings": Day, Office hours). The
-- parish office keeps its opening hours on the Worship Settings page (feature 89, saved with the default times in one call) and the Member Portal shows them
-- on My Parish Profile (feature 310) in a new Office Timings tab.
--
-- Tables
--   Parish.ParishOfficeTiming      one opening period of the parish office: the week day (Parish.MassDay 1 to 7, Monday to Sunday, IsWeekly 1), the opening
--                                  and the closing time (time(0), the closing after the opening); a day may have more than one period (a lunch break) and a day
--                                  without a row is closed. The rows are the parish's settings: a save replaces them in its transaction (no soft delete), audit
--                                  of the insert.
--   Parish.ParishOfficeTimingType  the table type of the periods (RowNo, DayId, OpensAt, ClosesAt).
-- Parish.usp_WorshipSetting_Manage  re-created from 091, @ActionId in ascending order with no gaps:
--   1 = save (DefaultNumber.One)     + @OfficeTimings: insert or update the default times of the parish and replace its office periods in one transaction;
--                                    Result: 1, 0 the parish is gone, -5 a period is not valid (a day that is not a week day, the closing not after the
--                                    opening, two periods of the same day that overlap; the API validator refuses these first)
--   2 = get (Two)                    two result sets: the default times of the parish (or no row), then its office periods with the day name, by day and time
-- Parish.usp_MyParishProfile_Get  re-created from 885: + result set 6, the office periods of the parish (DayId, DayName, OpensAt, ClosesAt) by day and time.
--                                  Result sets 1 to 5 unchanged.
-- Depends on: 089 (Parish.MassDay), 091, 885.
-- Order rule: do not run 091 or 885 after this script without running this script again (they re-create the procedures it replaces).
-- Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes: UX_ParishOfficeTiming_ParishId_DayId_OpensAt (ParishId, DayId, OpensAt) INCLUDE (ClosesAt) serves the replace, both reads and the order; a parish
-- holds at most 21 periods (three per day, the API limit), so the reads are a seek of a few rows and not paged.

SET NOCOUNT ON;
GO

IF OBJECT_ID(N'Parish.ParishOfficeTiming', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.ParishOfficeTiming
    (
        Id        int          IDENTITY(1, 1) NOT NULL,
        ParishId  int          NOT NULL,
        DayId     tinyint      NOT NULL,
        OpensAt   time(0)      NOT NULL,
        ClosesAt  time(0)      NOT NULL,
        CreatedBy int          NULL,
        CreatedAt datetime2(3) NOT NULL CONSTRAINT DF_ParishOfficeTiming_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_ParishOfficeTiming PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_ParishOfficeTiming_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_ParishOfficeTiming_MassDay FOREIGN KEY (DayId) REFERENCES Parish.MassDay (Id),
        CONSTRAINT CK_ParishOfficeTiming_Times CHECK (ClosesAt > OpensAt)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_ParishOfficeTiming_ParishId_DayId_OpensAt' AND object_id = OBJECT_ID(N'Parish.ParishOfficeTiming'))
    CREATE UNIQUE NONCLUSTERED INDEX UX_ParishOfficeTiming_ParishId_DayId_OpensAt ON Parish.ParishOfficeTiming (ParishId, DayId, OpensAt) INCLUDE (ClosesAt);
GO

IF TYPE_ID(N'Parish.ParishOfficeTimingType') IS NULL
BEGIN
    CREATE TYPE Parish.ParishOfficeTimingType AS TABLE
    (
        RowNo    int     NOT NULL PRIMARY KEY,
        DayId    tinyint NOT NULL,
        OpensAt  time(0) NOT NULL,
        ClosesAt time(0) NOT NULL
    );
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_WorshipSetting_Manage
    @ActionId                 int,
    @ParishId                 int,
    @WeekdayMassStartsAt      time(0) = NULL,
    @WeekdayMassEndsAt        time(0) = NULL,
    @WeekdayRehearsalStartsAt time(0) = NULL,
    @WeekdayRehearsalEndsAt   time(0) = NULL,
    @SundayMassStartsAt       time(0) = NULL,
    @SundayMassEndsAt         time(0) = NULL,
    @SundayRehearsalStartsAt  time(0) = NULL,
    @SundayRehearsalEndsAt    time(0) = NULL,
    @SpecialMassStartsAt      time(0) = NULL,
    @SpecialMassEndsAt        time(0) = NULL,
    @SpecialRehearsalStartsAt time(0) = NULL,
    @SpecialRehearsalEndsAt   time(0) = NULL,
    @OfficeTimings            Parish.ParishOfficeTimingType READONLY,
    @UpdatedBy                int     = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        -- A period on a day that is not a week day, a closing not after its opening, or two periods of one day that overlap.
        IF EXISTS (SELECT 1 FROM @OfficeTimings AS t LEFT JOIN Parish.MassDay AS md ON md.Id = t.DayId AND md.IsWeekly = 1
                   WHERE md.Id IS NULL OR t.ClosesAt <= t.OpensAt)
           OR EXISTS (SELECT 1 FROM @OfficeTimings AS a INNER JOIN @OfficeTimings AS b ON b.DayId = a.DayId AND b.RowNo <> a.RowNo
                      WHERE b.OpensAt < a.ClosesAt AND a.OpensAt < b.ClosesAt)
        BEGIN
            SELECT -5 AS Result;
            RETURN;
        END

        BEGIN TRANSACTION;

        UPDATE Parish.WorshipSetting WITH (UPDLOCK, HOLDLOCK)
        SET WeekdayMassStartsAt = @WeekdayMassStartsAt, WeekdayMassEndsAt = @WeekdayMassEndsAt,
            WeekdayRehearsalStartsAt = @WeekdayRehearsalStartsAt, WeekdayRehearsalEndsAt = @WeekdayRehearsalEndsAt,
            SundayMassStartsAt = @SundayMassStartsAt, SundayMassEndsAt = @SundayMassEndsAt,
            SundayRehearsalStartsAt = @SundayRehearsalStartsAt, SundayRehearsalEndsAt = @SundayRehearsalEndsAt,
            SpecialMassStartsAt = @SpecialMassStartsAt, SpecialMassEndsAt = @SpecialMassEndsAt,
            SpecialRehearsalStartsAt = @SpecialRehearsalStartsAt, SpecialRehearsalEndsAt = @SpecialRehearsalEndsAt,
            UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE ParishId = @ParishId;

        IF @@ROWCOUNT = 0
            INSERT INTO Parish.WorshipSetting (ParishId, WeekdayMassStartsAt, WeekdayMassEndsAt, WeekdayRehearsalStartsAt, WeekdayRehearsalEndsAt,
                                               SundayMassStartsAt, SundayMassEndsAt, SundayRehearsalStartsAt, SundayRehearsalEndsAt,
                                               SpecialMassStartsAt, SpecialMassEndsAt, SpecialRehearsalStartsAt, SpecialRehearsalEndsAt, CreatedBy)
            VALUES (@ParishId, @WeekdayMassStartsAt, @WeekdayMassEndsAt, @WeekdayRehearsalStartsAt, @WeekdayRehearsalEndsAt,
                    @SundayMassStartsAt, @SundayMassEndsAt, @SundayRehearsalStartsAt, @SundayRehearsalEndsAt,
                    @SpecialMassStartsAt, @SpecialMassEndsAt, @SpecialRehearsalStartsAt, @SpecialRehearsalEndsAt, @UpdatedBy);

        -- The office periods are replaced: the row of the settings above holds the lock of the parish, so two saves cannot interleave.
        DELETE FROM Parish.ParishOfficeTiming WHERE ParishId = @ParishId;

        INSERT INTO Parish.ParishOfficeTiming (ParishId, DayId, OpensAt, ClosesAt, CreatedBy)
        SELECT @ParishId, t.DayId, t.OpensAt, t.ClosesAt, @UpdatedBy
        FROM @OfficeTimings AS t;

        COMMIT TRANSACTION;

        SELECT 1 AS Result;
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        SELECT ws.WeekdayMassStartsAt, ws.WeekdayMassEndsAt, ws.WeekdayRehearsalStartsAt, ws.WeekdayRehearsalEndsAt,
               ws.SundayMassStartsAt, ws.SundayMassEndsAt, ws.SundayRehearsalStartsAt, ws.SundayRehearsalEndsAt,
               ws.SpecialMassStartsAt, ws.SpecialMassEndsAt, ws.SpecialRehearsalStartsAt, ws.SpecialRehearsalEndsAt
        FROM Parish.WorshipSetting AS ws
        WHERE ws.ParishId = @ParishId;

        SELECT ot.DayId, md.Name AS DayName, ot.OpensAt, ot.ClosesAt
        FROM Parish.ParishOfficeTiming AS ot
             INNER JOIN Parish.MassDay AS md ON md.Id = ot.DayId
        WHERE ot.ParishId = @ParishId
        ORDER BY ot.DayId, ot.OpensAt;
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_WorshipSetting_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_MyParishProfile_Get
    @ParishId int
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @PastorRoleId int = 6, @ParishPriestLabel nvarchar(50) = N'Parish Priest', @Today date = CAST(SYSUTCDATETIME() AS date);

    SELECT p.Id, p.Code, p.Name, p.Patron, d.Name AS DioceseName, v.Name AS VicariateName, p.EstablishedOn, p.AddressLine1, p.AddressLine2, p.City,
           s.Name AS StateName, p.ZipCode, c.Name AS CountryName, p.Mobile, p.Landline, p.Email, p.Website, p.Landmark, p.History
    FROM dbo.Parish AS p
         INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId
         LEFT JOIN dbo.Vicariate AS v ON v.Id = p.VicariateId AND v.IsDeleted = 0
         LEFT JOIN dbo.State AS s ON s.Id = p.StateId
         LEFT JOIN dbo.Country AS c ON c.Id = p.CountryId
    WHERE p.Id = @ParishId AND p.MainParishId IS NULL AND p.IsDeleted = 0;

    -- The parish priest first, then the clergy by role and name; names and roles only.
    SELECT x.UserId AS Id, x.Name, CASE WHEN x.IsParishPriest = 1 THEN @ParishPriestLabel ELSE r.Name END AS RoleName
    FROM (SELECT pa.Id AS UserId, LTRIM(RTRIM(pa.FirstName + N' ' + ISNULL(pa.LastName, N''))) AS Name, @PastorRoleId AS RoleId, CAST(1 AS bit) AS IsParishPriest
          FROM dbo.Parish AS p
               INNER JOIN dbo.UserDetails AS pa ON pa.Id = p.PastorId AND pa.IsDeleted = 0
          WHERE p.Id = @ParishId AND p.IsDeleted = 0
          UNION ALL
          SELECT u.Id, LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))), pc.RoleId, CAST(0 AS bit)
          FROM dbo.ParishClergy AS pc
               INNER JOIN dbo.UserDetails AS u ON u.Id = pc.UserId AND u.IsDeleted = 0
          WHERE pc.ParishId = @ParishId) AS x
         INNER JOIN dbo.Role AS r ON r.Id = x.RoleId
    ORDER BY x.IsParishPriest DESC, x.RoleId, x.Name, x.UserId;

    -- The mass schedule of the parish church: the recurring schedules and the dated ones from today; one row per time.
    SELECT mt.Id, s.TypeId, t.Name AS TypeName,
           (SELECT STRING_AGG(md.Name, N', ') WITHIN GROUP (ORDER BY md.Id) FROM Parish.MassScheduleDay AS sd INNER JOIN Parish.MassDay AS md ON md.Id = sd.DayId
            WHERE sd.ScheduleId = s.Id) AS Days,
           s.ScheduleDate, s.Description, mt.StartsAt, mp.Name AS PlaceName, l.Name AS LanguageName, mt.Note
    FROM Parish.MassSchedule AS s
         INNER JOIN Parish.MassType AS t ON t.Id = s.TypeId
         INNER JOIN Parish.MassScheduleTime AS mt ON mt.ScheduleId = s.Id
         INNER JOIN Parish.MassPlace AS mp ON mp.Id = mt.PlaceId
         INNER JOIN dbo.Language AS l ON l.Id = mt.LanguageId
    WHERE s.ParishId = @ParishId AND s.IsDeleted = 0 AND (s.ScheduleDate IS NULL OR s.ScheduleDate >= @Today)
    ORDER BY s.TypeId, (SELECT MIN(sd.DayId) FROM Parish.MassScheduleDay AS sd WHERE sd.ScheduleId = s.Id), s.ScheduleDate, mt.StartsAt, s.Id, mt.RowNo;

    -- The active ministries: Kind 1 association, 2 council, 4 community.
    SELECT mi.Id, mi.Kind, mi.Name
    FROM Parish.vw_Ministry AS mi
    WHERE mi.ParishId = @ParishId AND mi.IsActive = 1 AND mi.IsDeleted = 0
    ORDER BY mi.Name, mi.Kind, mi.Id;

    -- The active staff: the role as the designation and the contact e-mail only (never the sign-in e-mail).
    SELECT st.UserId AS Id, LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) AS Name, r.Name AS Designation, st.ContactEmail AS Email
    FROM Parish.Staff AS st
         INNER JOIN dbo.UserDetails AS u ON u.Id = st.UserId AND u.IsDeleted = 0 AND u.IsActive = 1
         LEFT JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
    WHERE st.ParishId = @ParishId AND st.IsArchived = 0 AND st.IsDeleted = 0
    ORDER BY u.FirstName, u.LastName, st.UserId;

    -- The office periods of the parish (script 887), by day and time; a day without a period is closed.
    SELECT ot.DayId, md.Name AS DayName, ot.OpensAt, ot.ClosesAt
    FROM Parish.ParishOfficeTiming AS ot
         INNER JOIN Parish.MassDay AS md ON md.Id = ot.DayId
    WHERE ot.ParishId = @ParishId
    ORDER BY ot.DayId, ot.OpensAt;
END
GO
