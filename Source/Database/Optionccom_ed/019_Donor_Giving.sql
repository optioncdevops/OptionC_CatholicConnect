-- Make Donation: the signed-in donor's online money donation (Donor phase 3 slice A, PHASE.md 1.1 and 2.2; items D-A.27, D-B.8). Legacy
-- re-specified (read with OBJECT_DEFINITION, analysis Doc/Migration/Donor/Inventory/E_phase3_online_giving_recheck.md 1.1, 1.8): Donor.GetEventInfo
-- (the event header and the provider set-up), Donor.GetDetailsforDonation (joined groups, categories), Donor.SaveDonationDetails (the save),
-- dbo.Donation_InsertRepeating, dbo.DateRange_To_Table and dbo.DateRange_To_Year (the instalment dates).
-- Not carried over (PHASE.md 1.1, defects 4, 7, 8, 9, 14, 19, 20): the donor, group, organisation, event and provider ids from the browser (the
-- donor is @UserId of the token; the event must be a fund-raising, not-deleted event of one of the caller's organisations, the organisation one
-- of his organisations, the group one of his own joined groups); the IsDMSAccess write inside the read of the form (defect 19); the provider set-up
-- of the token's organisation (it is the event's organisation, or the donated organisation, defect 14); the shared-event membership side effect
-- (dropped by the owner, defect 20); the save without a transaction and the decimal(8,2) parameter (defect 9: one transaction, decimal(18,2), the
-- amount checked by the API: 1.00 to 999,999.99); the annual frequency without its month and the monthly / annual start rebuilt from the chosen
-- day, which could fall before Effective From (defect 7: the month of Effective From, never before it); the weekly days kept in an int column
-- (leading zeros lost: now char(7), Monday first); the recursive date CTE over days and the row loop (a set-based numbers table); the prayer
-- intention keyed by a donation id, a schedule id or 0 (defect 8: the typed columns DonationId / ScheduleId).
-- Kept from the legacy: the tables Donor.Donations (one row per one-time donation or per instalment, PaymentStatusId 7 "Pending",
-- DonationFequency 1 to 5, IsAutoPayment 1 on instalments, RecurringTransactionId on instalments), dbo.RecurringTransactions (one row per schedule
-- of frequencies 2 to 5, RecurringDate = the day of month, RecurringMonth = the month of an annual schedule) and Donor.Prayers; instalments are
-- created up front (Q2); an organisation donation is always one-time and names a category of the organisation or the global one (OrgId -1);
-- DonatedBy = the group of a group donation, else the donor. Nothing charges an instalment in this phase (owner: the provider comes last).
--
-- Objects:
--   dbo.RecurringTransactions, guarded ADD: RecurringDays char(7) NULL (weekly: '1' per weekday, Monday first), DonorId int NULL (the donor of
--       a new schedule; legacy rows keep NULL and their owner is read through their instalments), DonationFrequency tinyint NULL (2 to 5);
--       IX_RecurringTransactions_DonorId (DonorId) INCLUDE (EventId, Amount, EffectiveFrom, AuthorizedUntil, DonationFrequency, IsRecurringstopped).
--   Donor.Prayers, guarded ADD: DonationId int NULL (a one-time donation), ScheduleId int NULL (a schedule); the 42 legacy rows keep NULL and
--       their RecurringTransactionId (Q9); IX_Prayers_DonationId, IX_Prayers_ScheduleId.
--   IX_Donations_RecurringTransactionId  Donor.Donations (RecurringTransactionId) INCLUDE (TransactionOn, PaymentStatusId, Amount): the
--       instalments of a schedule.
--   Donor.fn_InstalmentDates (@Frequency, @EffectiveFrom, @AuthorizedUntil, @ScheduledOn, @RecurringDays, @DayOfMonth): inline, set-based (a
--       numbers table of 0 to 9,999 from cross-joined digits for the days, 0 to 99 for the months and years, so no date is built beyond year
--       9999; no recursion, no loop, no cursor), one row InstalmentOn per instalment, never before
--       Effective From and never after Authorized Until: 2 = @ScheduledOn; 3 = every day of the range whose weekday is '1' in @RecurringDays
--       (Monday first: the weekday is the day count since 1900-01-01, a Monday, modulo 7, independent of DATEFIRST); 4 = @DayOfMonth (1 to 28) of
--       every month of the range; 5 = @DayOfMonth of the month of Effective From in every year of the range. Any other frequency: no row.
--   Donor.usp_Giving_Manage (@UserId of the token), @ActionId in ascending order; slice A builds 1 and 4, slice B adds 2, 3, 5 to 8 with
--       CREATE OR ALTER in a later script (2 update a schedule, 3 stop a schedule, 5 schedule or money pledge for edit, 6 My Giving single list,
--       7 My Giving recurring list, 8 Failed Donations; PHASE.md 2.2), so an ActionId outside 1 and 4 is raised with THROW 50001 until then:
--       1 = create (DefaultNumber.One; @EventId (an event donation) or @OrganizationId + @CategoryId (an organisation donation), @DonorTypeId 1
--           individual or 2 group, @GroupId, @Amount, @DonationFrequency 1 to 5, @TransactionOn (2), @EffectiveFrom / @AuthorizedUntil (3 to 5),
--           @RecurringDays (3), @RecurringDate (4, 5: the day 1 to 28), @PrayerIntention). One transaction. Checks: the event, or the organisation,
--           is one of the caller's (2); the group of a group donation is one of the caller's joined groups (2); an organisation donation has a
--           category of the organisation or the global one and frequency 1 (5); a schedule has at least one instalment (5). Then: frequency 1 ->
--           one Donor.Donations row (TransactionOn now, PaymentStatusId 7, IsAutoPayment 0); frequencies 2 to 5 -> one dbo.RecurringTransactions
--           row and one Donor.Donations row per date of Donor.fn_InstalmentDates (TransactionOn = the date, PaymentStatusId 7, IsAutoPayment 1,
--           RecurringTransactionId); DonateToOrgId = the organisation of the event or the donated organisation, OrgDonationCategoryId = the
--           category of an organisation donation; a prayer intention that is not blank -> one Donor.Prayers row (DonationId of a one-time donation,
--           ScheduleId of a schedule, EventId (0 for an organisation), DonorId the caller, PostedOn now). Answer: Outcome, DonationId (the one-time
--           donation or the first instalment), ScheduleId (0 for one-time), InstalmentCount, OrganizationId (the organisation given to).
--       4 = Make Donation form (DefaultNumber.Four; @EventId or @OrganizationId): result set 1 Found (as the checks of 1); result set 2 the
--           header (EventId (0 for an organisation), EventName, OrganizationId, OrganizationName, StartDate, EndDate, StartTime, EndTime, Location,
--           Description, StatusId shown (an Active event past its end date is Completed, 013), HasItems (the event offers in-kind items),
--           IsOrganizationDonation); result set 3 the provider set-up of the organisation given to (dbo.MattMoneyDetails by OrganizationId: the
--           provider organisation id when MMOrganizationId > 0; FuzeId and MerchantId are not read) and the caller's provider account
--           (dbo.UserDetails.MM_UserId); result set 4 the caller's joined groups (GroupId, GroupName, IsFamilyGroup) by name; result set 5 the
--           categories of an organisation donation (CategoryId, CategoryName, IsGlobal; OrgId IN (@OrganizationId, -1), not deleted, as 014 and the legacy GetDetailsforDonation T2) by
--           name, empty for an event donation. Bounded lists (a donor's groups, an organisation's categories), returned whole. Nothing is written.
--   Outcome codes (the Application enum GivingOutcome, shared with script 018): 1 done, 2 not found, 5 invalid reference.
--   The caller's organisations = Donor.fn_UserOrganization (012) rows that are accepted and not deleted; the caller's joined groups =
--   Donor.DonorGroupMembers rows of the caller with StatusId 2, not exited, not deleted, of a group not deleted and not an OptionC group (as 017).
-- Indexes relied on: the ones above, IX_Event_OrgId_IsDeleted_StartDate, IX_EventItem_EventId_IsDeleted (013),
-- IX_OrgDonationPurposeCategory_OrgId_IsDeleted (014), IX_DonorGroupMembers_DonorId_StatusId (008), IX_Ref_DonorDetails_DonorId (004), the
-- primary keys (dbo.MattMoneyDetails by OrganizationId).
-- Plan check (2026-11-17, SET STATISTICS IO ON, real data): see LOG.md. The 100,000-row seed of rule 0.28 is open as for the earlier scripts.
-- Depends on: 012 (Donor.fn_UserOrganization), 013 (Donor.Event, Donor.EventItem), 014, 018 (the payment columns). Safe to run more than once.
-- Run with sqlcmd -C -I -b -d optionccom_ed.

SET NOCOUNT ON;
SET XACT_ABORT ON;

IF COL_LENGTH(N'dbo.RecurringTransactions', N'RecurringDays') IS NULL
    ALTER TABLE dbo.RecurringTransactions ADD RecurringDays char(7) NULL;

IF COL_LENGTH(N'dbo.RecurringTransactions', N'DonorId') IS NULL
    ALTER TABLE dbo.RecurringTransactions ADD DonorId int NULL;

IF COL_LENGTH(N'dbo.RecurringTransactions', N'DonationFrequency') IS NULL
    ALTER TABLE dbo.RecurringTransactions ADD DonationFrequency tinyint NULL;

IF COL_LENGTH(N'Donor.Prayers', N'DonationId') IS NULL
    ALTER TABLE Donor.Prayers ADD DonationId int NULL;

IF COL_LENGTH(N'Donor.Prayers', N'ScheduleId') IS NULL
    ALTER TABLE Donor.Prayers ADD ScheduleId int NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_RecurringTransactions_DonorId' AND object_id = OBJECT_ID(N'dbo.RecurringTransactions'))
    CREATE INDEX IX_RecurringTransactions_DonorId ON dbo.RecurringTransactions (DonorId)
        INCLUDE (EventId, Amount, EffectiveFrom, AuthorizedUntil, DonationFrequency, IsRecurringstopped);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Prayers_DonationId' AND object_id = OBJECT_ID(N'Donor.Prayers'))
    CREATE INDEX IX_Prayers_DonationId ON Donor.Prayers (DonationId);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Prayers_ScheduleId' AND object_id = OBJECT_ID(N'Donor.Prayers'))
    CREATE INDEX IX_Prayers_ScheduleId ON Donor.Prayers (ScheduleId);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Donations_RecurringTransactionId' AND object_id = OBJECT_ID(N'Donor.Donations'))
    CREATE INDEX IX_Donations_RecurringTransactionId ON Donor.Donations (RecurringTransactionId) INCLUDE (TransactionOn, PaymentStatusId, Amount);
GO

CREATE OR ALTER FUNCTION Donor.fn_InstalmentDates (@Frequency tinyint, @EffectiveFrom date, @AuthorizedUntil date, @ScheduledOn date, @RecurringDays char(7), @DayOfMonth tinyint)
RETURNS TABLE
AS
RETURN
(
    WITH Digits AS
    (
        SELECT v.Digit FROM (VALUES (0), (1), (2), (3), (4), (5), (6), (7), (8), (9)) AS v (Digit)
    ),
    Numbers AS
    (
        SELECT a.Digit + (10 * b.Digit) + (100 * c.Digit) + (1000 * d.Digit) AS N
        FROM Digits AS a CROSS JOIN Digits AS b CROSS JOIN Digits AS c CROSS JOIN Digits AS d
    ),
    Hundred AS
    (
        SELECT a.Digit + (10 * b.Digit) AS N
        FROM Digits AS a CROSS JOIN Digits AS b
    )
    SELECT @ScheduledOn AS InstalmentOn
    WHERE @Frequency = 2 AND @ScheduledOn IS NOT NULL
    UNION ALL
    SELECT DATEADD(DAY, n.N, @EffectiveFrom)
    FROM Numbers AS n
    WHERE @Frequency = 3 AND n.N <= DATEDIFF(DAY, @EffectiveFrom, @AuthorizedUntil)
      AND SUBSTRING(@RecurringDays, (DATEDIFF(DAY, CAST('19000101' AS date), DATEADD(DAY, n.N, @EffectiveFrom)) % 7) + 1, 1) = '1'
    UNION ALL
    SELECT m.InstalmentOn
    FROM Hundred AS n
    CROSS APPLY (SELECT DATEFROMPARTS(YEAR(DATEADD(MONTH, n.N, @EffectiveFrom)), MONTH(DATEADD(MONTH, n.N, @EffectiveFrom)), @DayOfMonth) AS InstalmentOn) AS m
    WHERE @Frequency = 4 AND @DayOfMonth BETWEEN 1 AND 28 AND n.N <= DATEDIFF(MONTH, @EffectiveFrom, @AuthorizedUntil)
      AND m.InstalmentOn >= @EffectiveFrom AND m.InstalmentOn <= @AuthorizedUntil
    UNION ALL
    SELECT y.InstalmentOn
    FROM Hundred AS n
    CROSS APPLY (SELECT DATEFROMPARTS(YEAR(@EffectiveFrom) + n.N, MONTH(@EffectiveFrom), @DayOfMonth) AS InstalmentOn) AS y
    WHERE @Frequency = 5 AND @DayOfMonth BETWEEN 1 AND 28 AND n.N <= DATEDIFF(YEAR, @EffectiveFrom, @AuthorizedUntil)
      AND y.InstalmentOn >= @EffectiveFrom AND y.InstalmentOn <= @AuthorizedUntil
);
GO

CREATE OR ALTER PROCEDURE Donor.usp_Giving_Manage
    @ActionId          int,
    @UserId            int,
    @EventId           int            = NULL,
    @OrganizationId    int            = NULL,
    @CategoryId        int            = NULL,
    @DonorTypeId       int            = 1,
    @GroupId           int            = NULL,
    @Amount            decimal(18, 2) = NULL,
    @DonationFrequency tinyint        = 1,
    @TransactionOn     date           = NULL,
    @EffectiveFrom     date           = NULL,
    @AuthorizedUntil   date           = NULL,
    @RecurringDays     char(7)        = NULL,
    @RecurringDate     tinyint        = NULL,
    @PrayerIntention   varchar(200)   = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Today date = CAST(GETDATE() AS date), @Now datetime = GETDATE();
    DECLARE @Outcome int = 1, @TargetOrg int, @IsOrgDonation bit = CASE WHEN ISNULL(@EventId, 0) > 0 THEN 0 ELSE 1 END;
    DECLARE @DonationId int = 0, @ScheduleId int = 0, @Count int = 0, @DonatedBy int;
    DECLARE @Instalments TABLE (InstalmentOn date NOT NULL PRIMARY KEY);
    DECLARE @Created TABLE (DonationId int NOT NULL PRIMARY KEY);

    -- The organisation given to: the organisation of a fund-raising, not-deleted event of the caller's organisations, or one of his organisations.
    IF @IsOrgDonation = 0
        SELECT @TargetOrg = e.OrgId
        FROM Donor.Event AS e
        WHERE e.EventId = @EventId AND e.IsFundRaising = 1 AND e.IsDeleted = 0
          AND e.OrgId IN (SELECT m.OrganizationId FROM Donor.fn_UserOrganization(@UserId) AS m WHERE m.IsDeleted = 0 AND m.Isaccepted = 1);
    ELSE
        SELECT @TargetOrg = m.OrganizationId
        FROM Donor.fn_UserOrganization(@UserId) AS m
        WHERE m.OrganizationId = @OrganizationId AND m.IsDeleted = 0 AND m.Isaccepted = 1;

    IF @ActionId = 1        -- create a one-time donation or a schedule with its instalments
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF @TargetOrg IS NULL
                SET @Outcome = 2;
            ELSE IF @DonorTypeId = 2
               AND NOT EXISTS (SELECT 1
                               FROM Donor.DonorGroupMembers AS gm
                               INNER JOIN Donor.GroupsDetails AS g ON g.GroupId = gm.GroupId
                               WHERE gm.GroupId = @GroupId AND gm.DonorId = @UserId AND gm.StatusId = 2 AND ISNULL(gm.IsGroupMemberExit, 0) = 0
                                 AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL) AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL)
                                 AND (g.IsOptionCGroup = 0 OR g.IsOptionCGroup IS NULL))
                SET @Outcome = 2;
            ELSE IF @DonorTypeId NOT IN (1, 2) OR @DonationFrequency NOT BETWEEN 1 AND 5
                SET @Outcome = 5;
            ELSE IF @IsOrgDonation = 1
                    AND (@DonationFrequency <> 1
                         OR NOT EXISTS (SELECT 1 FROM Donor.OrgDonationPurposeCategory AS c
                                        WHERE c.CategoryId = @CategoryId AND c.OrgId IN (@TargetOrg, -1) AND ISNULL(c.IsDeleted, 0) = 0))
                SET @Outcome = 5;

            IF @Outcome = 1 AND @DonationFrequency > 1
            BEGIN
                INSERT INTO @Instalments (InstalmentOn)
                SELECT DISTINCT f.InstalmentOn
                FROM Donor.fn_InstalmentDates(@DonationFrequency, @EffectiveFrom, @AuthorizedUntil, @TransactionOn, @RecurringDays, @RecurringDate) AS f
                WHERE f.InstalmentOn >= @Today;

                IF NOT EXISTS (SELECT 1 FROM @Instalments)
                    SET @Outcome = 5;
            END

            IF @Outcome = 1
            BEGIN
                SET @DonatedBy = CASE WHEN @DonorTypeId = 2 THEN @GroupId ELSE @UserId END;

                IF @DonationFrequency = 1
                BEGIN
                    INSERT INTO Donor.Donations (EventId, DonorId, DonorTypeId, DonatedBy, DonationFequency, Amount, TransactionOn, PaymentStatusId,
                                                 IsAutoPayment, IsAutowithdrawalComplete, DonateToOrgId, OrgDonationCategoryId, IsRecurringstopped,
                                                 IsTransactionCompleted, IsDeleted)
                    VALUES (CASE WHEN @IsOrgDonation = 1 THEN 0 ELSE @EventId END, @UserId, @DonorTypeId, @DonatedBy, 1, @Amount, @Now, 7,
                            0, 0, @TargetOrg, CASE WHEN @IsOrgDonation = 1 THEN @CategoryId END, 0, 0, 0);

                    SET @DonationId = CAST(SCOPE_IDENTITY() AS int);
                    SET @Count = 1;
                END
                ELSE
                BEGIN
                    INSERT INTO dbo.RecurringTransactions (EventId, Amount, EffectiveFrom, AuthorizedUntil, RecurringDate, IsRecurringstopped, IsDeleted,
                                                           RecurringMonth, RecurringDays, DonorId, DonationFrequency)
                    VALUES (@EventId, @Amount,
                            CASE WHEN @DonationFrequency = 2 THEN @TransactionOn ELSE @EffectiveFrom END,
                            CASE WHEN @DonationFrequency = 2 THEN @TransactionOn ELSE @AuthorizedUntil END,
                            CASE WHEN @DonationFrequency IN (4, 5) THEN @RecurringDate END, 0, 0,
                            CASE WHEN @DonationFrequency = 5 THEN MONTH(@EffectiveFrom) END,
                            CASE WHEN @DonationFrequency = 3 THEN @RecurringDays END, @UserId, @DonationFrequency);

                    SET @ScheduleId = CAST(SCOPE_IDENTITY() AS int);

                    INSERT INTO Donor.Donations (EventId, DonorId, DonorTypeId, DonatedBy, DonationFequency, Amount, TransactionOn, PaymentStatusId,
                                                 RecurringTransactionId, IsAutoPayment, IsAutowithdrawalComplete, DonateToOrgId, OrgDonationCategoryId,
                                                 IsRecurringstopped, IsTransactionCompleted, IsDeleted)
                    OUTPUT inserted.DonationId INTO @Created (DonationId)
                    SELECT @EventId, @UserId, @DonorTypeId, @DonatedBy, @DonationFrequency, @Amount, CAST(i.InstalmentOn AS datetime), 7,
                           @ScheduleId, 1, 0, @TargetOrg, NULL, 0, 0, 0
                    FROM @Instalments AS i
                    ORDER BY i.InstalmentOn;

                    SET @Count = @@ROWCOUNT;
                    SELECT @DonationId = MIN(c.DonationId) FROM @Created AS c;
                END

                IF NULLIF(LTRIM(RTRIM(@PrayerIntention)), '') IS NOT NULL
                    INSERT INTO Donor.Prayers (RecurringTransactionId, PrayerIntention, PostedOn, EventId, DonorId, DonationId, ScheduleId)
                    VALUES (NULL, LTRIM(RTRIM(@PrayerIntention)), @Now, CASE WHEN @IsOrgDonation = 1 THEN 0 ELSE @EventId END, @UserId,
                            CASE WHEN @DonationFrequency = 1 THEN @DonationId END, NULLIF(@ScheduleId, 0));
            END

            COMMIT TRANSACTION;
            SELECT @Outcome AS Outcome, @DonationId AS DonationId, @ScheduleId AS ScheduleId, @Count AS InstalmentCount, ISNULL(@TargetOrg, 0) AS OrganizationId;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 4   -- Make Donation form of an event or an organisation
    BEGIN
        SELECT CAST(CASE WHEN @TargetOrg IS NULL THEN 0 ELSE 1 END AS bit) AS Found;

        SELECT CASE WHEN @IsOrgDonation = 1 THEN 0 ELSE e.EventId END AS EventId, ISNULL(e.EventName, '') AS EventName, @TargetOrg AS OrganizationId,
               ISNULL(o.OrganizationName, '') AS OrganizationName, CAST(e.StartDate AS datetime) AS StartDate, CAST(e.EndDate AS datetime) AS EndDate,
               e.StartTime, e.EndTime, ISNULL(e.Location, '') AS Location, ISNULL(e.Description, '') AS Description,
               CAST(CASE WHEN e.StatusId = 2 AND e.EndDate < @Today THEN 3 ELSE e.StatusId END AS int) AS StatusId,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM Donor.EventItem AS t WHERE t.EventId = e.EventId AND t.IsActive = 1 AND t.IsDeleted = 0) THEN 1 ELSE 0 END AS bit) AS HasItems,
               @IsOrgDonation AS IsOrganizationDonation
        FROM (SELECT 1 AS One) AS x
        LEFT JOIN Donor.Event AS e ON @IsOrgDonation = 0 AND e.EventId = @EventId
        LEFT JOIN dbo.Organizations AS o ON o.OrganizationId = @TargetOrg
        WHERE @TargetOrg IS NOT NULL;

        SELECT @TargetOrg AS OrganizationId, CASE WHEN mm.MMOrganizationId > 0 THEN mm.MMOrganizationId END AS ProviderOrganizationId,
               CASE WHEN u.MM_UserId > 0 THEN u.MM_UserId END AS ProviderUserId
        FROM (SELECT 1 AS One) AS x
        LEFT JOIN dbo.MattMoneyDetails AS mm ON mm.OrganizationId = @TargetOrg
        LEFT JOIN dbo.UserDetails AS u ON u.UserId = @UserId
        WHERE @TargetOrg IS NOT NULL;

        SELECT g.GroupId, g.GroupName, CAST(ISNULL(g.IsFamilyGroup, 0) AS bit) AS IsFamilyGroup
        FROM Donor.DonorGroupMembers AS gm
        INNER JOIN Donor.GroupsDetails AS g ON g.GroupId = gm.GroupId
        WHERE @TargetOrg IS NOT NULL AND gm.DonorId = @UserId AND gm.StatusId = 2 AND ISNULL(gm.IsGroupMemberExit, 0) = 0
          AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL) AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL) AND (g.IsOptionCGroup = 0 OR g.IsOptionCGroup IS NULL)
        ORDER BY g.GroupName, g.GroupId;

        SELECT c.CategoryId, c.CategoryName, CAST(CASE WHEN c.OrgId = -1 THEN 1 ELSE 0 END AS bit) AS IsGlobal
        FROM Donor.OrgDonationPurposeCategory AS c
        WHERE @TargetOrg IS NOT NULL AND @IsOrgDonation = 1 AND c.OrgId IN (@TargetOrg, -1) AND ISNULL(c.IsDeleted, 0) = 0
        ORDER BY c.CategoryName, c.CategoryId;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
