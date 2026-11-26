-- Donor.usp_Giving_Manage (text of 021) and Donor.usp_Wishlist_Manage (text of 023) version 2: the My Giving (Single and Recurring), Failed Donations and My Wishlist lists are searched on every column they show,
-- not only the start of the event or organisation name (owner request, same approach as ../2.Script/168).
-- usp_Giving_Manage ActionId 6 (single giving): Event Name (or Organization), Organization Name, Group Name (the group view), Donation Type, Donation Date, Donation Category, In Kind (Yes / No), Gift Type,
-- Check Number, No Of Gifts, Status and Amount ($1,234.50). ActionId 7 (recurring): Event Name (or Organization), Group Name (the group view), Donation Frequency text, Start Date, End Date, Next Instalment (active list),
-- Stopped On and Comments (stopped list), Paid Instalments (n / m) and Amount. ActionId 8 (Failed Donations): Event Name (or Organization), Donation Category, Reference Id, Failed Reason,
-- Failed Date (online) or Check Date, Check Number, Reason (cheques) and Amount.
-- usp_Wishlist_Manage ActionId 3 (My Wishlist): Event Name, Organization Name, Description (the organisation as Name (Id)), the Goal and the Raised amount (read from Donor.fn_OrganizationDonation per listed event).
-- The wildcards of the typed text are escaped. The page and the TotalCount use the same predicate (the recurring count query gets the group join it needs). Nothing else changes: same parameters, result sets,
-- sorting, paging and every other ActionId as in 021 and 023.
-- Cost: contains-match is not SARGable. Every list is scoped to the signed-in donor (or his groups) first, so the scan is bounded by one donor's own donations (tens to a few thousand rows). Check the plan on realistic volume.
-- Depends on: 021_Donor_GivingManage.sql, 023_Donor_Wishlist.sql. Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_ed.

SET NOCOUNT ON;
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
    @PrayerIntention   varchar(200)   = NULL,
    @ScheduleId        int            = NULL,
    @DonationId        int            = NULL,
    @StopOn            date           = NULL,
    @Comments          varchar(200)   = NULL,
    @IsOnline          bit            = NULL,
    @DonationTypeId    int            = NULL,
    @StatusGroupId     int            = NULL,
    @IsActive          bit            = NULL,
    @ListKind          int            = NULL,
    @PageNumber        int            = 1,
    @PageSize          int            = 10,
    @Search            varchar(100)   = NULL,
    @SortBy            varchar(50)    = NULL,
    @SortDescending    bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Pattern nvarchar(210) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL
                                          ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    -- @ScheduleId and @DonationId name the record of ActionIds 2, 3 and 5; ActionId 1 uses the same names for what it creates, starting at 0 (020).
    DECLARE @EditScheduleId int = @ScheduleId, @EditDonationId int = @DonationId;
    SET @ScheduleId = 0;
    SET @DonationId = 0;

    DECLARE @Today date = CAST(GETDATE() AS date), @Now datetime = GETDATE();
    DECLARE @Outcome int = 1, @TargetOrg int, @IsOrgDonation bit = CASE WHEN ISNULL(@EventId, 0) > 0 THEN 0 ELSE 1 END;
    DECLARE @Count int = 0, @DonatedBy int;
    DECLARE @Instalments TABLE (InstalmentOn date NOT NULL PRIMARY KEY);
    DECLARE @Created TABLE (DonationId int NOT NULL PRIMARY KEY);
    DECLARE @PledgeId int, @PledgeSchedule int, @SchedId int, @Stopped bit = 0, @Frequency int, @IsPledge bit = 0, @PledgeOpen bit = 0,
            @Found bit = 0, @RecordEventId int, @RecordOrg int;

    -- The organisation given to: the organisation of a fund-raising, not-deleted event of the caller's organisations, or one of his organisations.
    IF @ActionId IN (1, 4)
    BEGIN
        IF @IsOrgDonation = 0
            SELECT @TargetOrg = e.OrgId
            FROM Donor.Event AS e
            WHERE e.EventId = @EventId AND e.IsFundRaising = 1 AND e.IsDeleted = 0
              AND e.OrgId IN (SELECT m.OrganizationId FROM Donor.fn_UserOrganization(@UserId) AS m WHERE m.IsDeleted = 0 AND m.Isaccepted = 1);
        ELSE
            SELECT @TargetOrg = m.OrganizationId
            FROM Donor.fn_UserOrganization(@UserId) AS m
            WHERE m.OrganizationId = @OrganizationId AND m.IsDeleted = 0 AND m.Isaccepted = 1;
    END

    -- The record of 2, 3 and 5: a money pledge of the caller named by its donation (with its own schedule, if any), or a schedule of the caller.
    IF @ActionId IN (2, 3, 5)
    BEGIN
        IF ISNULL(@EditDonationId, 0) > 0
        BEGIN
            SELECT @PledgeId = d.DonationId, @PledgeSchedule = d.RecurringTransactionId, @RecordEventId = d.EventId
            FROM Donor.Donations AS d
            WHERE d.DonationId = @EditDonationId AND d.DonorId = @UserId AND d.DonationFequency = 2 AND d.FuzeId IS NULL
              AND ISNULL(d.IsDeleted, 0) = 0 AND d.PaymentStatusId <> 3;

            SET @EditScheduleId = @PledgeSchedule;
        END

        IF ISNULL(@EditScheduleId, 0) > 0
            SELECT @SchedId = s.RecurringTransactionId, @Stopped = s.IsRecurringstopped, @RecordEventId = s.EventId,
                   @Frequency = COALESCE(s.DonationFrequency, (SELECT MAX(d.DonationFequency) FROM Donor.Donations AS d
                                                               WHERE d.RecurringTransactionId = s.RecurringTransactionId AND ISNULL(d.IsDeleted, 0) = 0))
            FROM dbo.RecurringTransactions AS s
            WHERE s.RecurringTransactionId = @EditScheduleId AND s.IsDeleted = 0
              AND (s.DonorId = @UserId
                   OR (s.DonorId IS NULL
                       AND EXISTS (SELECT 1 FROM Donor.Donations AS d WHERE d.RecurringTransactionId = s.RecurringTransactionId AND d.DonorId = @UserId)
                       AND NOT EXISTS (SELECT 1 FROM Donor.Donations AS d WHERE d.RecurringTransactionId = s.RecurringTransactionId AND d.DonorId <> @UserId)));

        IF ISNULL(@EditDonationId, 0) > 0
            SET @Found = CASE WHEN @PledgeId IS NULL THEN 0 ELSE 1 END;
        ELSE
            SET @Found = CASE WHEN @SchedId IS NULL THEN 0 ELSE 1 END;

        SET @IsPledge = CASE WHEN ISNULL(@EditDonationId, 0) > 0 OR ISNULL(@Frequency, 0) = 2 THEN 1 ELSE 0 END;

        -- a money pledge opened from its schedule (My Giving): its open instalment
        IF @Found = 1 AND @PledgeId IS NULL AND @IsPledge = 1
            SELECT TOP (1) @PledgeId = d.DonationId
            FROM Donor.Donations AS d
            WHERE d.RecurringTransactionId = @SchedId AND d.DonorId = @UserId AND d.PaymentStatusId = 7 AND d.ProviderReference IS NULL
              AND d.FuzeId IS NULL AND d.ACHTransactionRefId IS NULL AND ISNULL(d.IsDeleted, 0) = 0
            ORDER BY d.TransactionOn DESC, d.DonationId DESC;

        SET @PledgeOpen = CASE WHEN EXISTS (SELECT 1 FROM Donor.Donations AS d
                                            WHERE d.DonationId = @PledgeId AND d.PaymentStatusId = 7 AND d.ProviderReference IS NULL AND d.FuzeId IS NULL
                                              AND d.ACHTransactionRefId IS NULL AND ISNULL(d.IsDeleted, 0) = 0) THEN 1 ELSE 0 END;

        IF @Found = 1
        BEGIN
            SET @RecordOrg = COALESCE((SELECT e.OrgId FROM Donor.Event AS e WHERE e.EventId = @RecordEventId AND @RecordEventId > 0),
                                      (SELECT d.DonateToOrgId FROM Donor.Donations AS d WHERE d.DonationId = @PledgeId),
                                      (SELECT TOP (1) d.DonateToOrgId FROM Donor.Donations AS d
                                       WHERE d.RecurringTransactionId = @SchedId AND d.DonateToOrgId IS NOT NULL ORDER BY d.DonationId DESC));
            SET @EventId = ISNULL(@RecordEventId, 0);
            SET @IsOrgDonation = CASE WHEN ISNULL(@RecordEventId, 0) > 0 THEN 0 ELSE 1 END;
            SET @TargetOrg = @RecordOrg;
        END
    END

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
    ELSE IF @ActionId IN (2, 3)   -- 2 update a schedule or a money pledge in place; 3 stop a schedule
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            -- the state is read again under a lock, so two changes of the same schedule or pledge cannot interleave
            IF @SchedId IS NOT NULL
                SELECT @Stopped = s.IsRecurringstopped FROM dbo.RecurringTransactions AS s WITH (UPDLOCK, HOLDLOCK) WHERE s.RecurringTransactionId = @SchedId;

            IF @PledgeId IS NOT NULL
                SELECT @PledgeOpen = CASE WHEN d.PaymentStatusId = 7 AND d.ProviderReference IS NULL AND d.FuzeId IS NULL AND d.ACHTransactionRefId IS NULL
                                               AND ISNULL(d.IsDeleted, 0) = 0 THEN 1 ELSE 0 END
                FROM Donor.Donations AS d WITH (UPDLOCK, HOLDLOCK)
                WHERE d.DonationId = @PledgeId;

            IF @Found = 0 OR (@ActionId = 3 AND @SchedId IS NULL)
                SET @Outcome = 2;
            ELSE IF @Stopped = 1 OR (@ActionId = 2 AND @IsPledge = 1 AND @PledgeOpen = 0)
                SET @Outcome = 3;
            ELSE IF @ActionId = 3 AND (@StopOn IS NULL OR @StopOn < @Today)
                SET @Outcome = 5;
            ELSE IF @ActionId = 2 AND @DonorTypeId = 2
               AND NOT EXISTS (SELECT 1
                               FROM Donor.DonorGroupMembers AS gm
                               INNER JOIN Donor.GroupsDetails AS g ON g.GroupId = gm.GroupId
                               WHERE gm.GroupId = @GroupId AND gm.DonorId = @UserId AND gm.StatusId = 2 AND ISNULL(gm.IsGroupMemberExit, 0) = 0
                                 AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL) AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL)
                                 AND (g.IsOptionCGroup = 0 OR g.IsOptionCGroup IS NULL))
                SET @Outcome = 2;
            ELSE IF @ActionId = 2
                    AND (@DonorTypeId NOT IN (1, 2) OR @DonationFrequency NOT BETWEEN 1 AND 5 OR (@DonationFrequency = 1 AND @IsPledge = 0)
                         OR (@DonationFrequency = 2 AND (@TransactionOn IS NULL OR @TransactionOn < @Today)))
                SET @Outcome = 5;

            IF @Outcome = 1 AND @ActionId = 3
            BEGIN
                UPDATE dbo.RecurringTransactions
                SET IsRecurringstopped = 1, RecurringStoppedOn = CAST(@StopOn AS datetime), RecurringStopedPurpose = NULLIF(LTRIM(RTRIM(@Comments)), '')
                WHERE RecurringTransactionId = @SchedId;

                UPDATE Donor.Donations
                SET PaymentStatusId = 4, IsRecurringstopped = 1
                WHERE RecurringTransactionId = @SchedId AND PaymentStatusId = 7 AND ProviderReference IS NULL AND FuzeId IS NULL AND ACHTransactionRefId IS NULL
                  AND ISNULL(IsDeleted, 0) = 0 AND TransactionOn >= CAST(@StopOn AS datetime);

                SET @Count = @@ROWCOUNT;
                SET @ScheduleId = @SchedId;
            END

            IF @Outcome = 1 AND @ActionId = 2
            BEGIN
                SET @DonatedBy = CASE WHEN @DonorTypeId = 2 THEN @GroupId ELSE @UserId END;

                IF @DonationFrequency = 1   -- a money pledge paid now: the pledge row becomes a one-time donation in place
                BEGIN
                    UPDATE Donor.Donations
                    SET DonationFequency = 1, Amount = @Amount, TransactionOn = @Now, DonorTypeId = @DonorTypeId, DonatedBy = @DonatedBy, IsAutoPayment = 0,
                        RecurringTransactionId = NULL
                    WHERE DonationId = @PledgeId;

                    IF @SchedId IS NOT NULL
                    BEGIN
                        DELETE FROM Donor.Donations
                        WHERE RecurringTransactionId = @SchedId AND PaymentStatusId = 7 AND ProviderReference IS NULL AND FuzeId IS NULL
                          AND ACHTransactionRefId IS NULL AND ISNULL(IsDeleted, 0) = 0;

                        UPDATE dbo.RecurringTransactions
                        SET IsDeleted = 1
                        WHERE RecurringTransactionId = @SchedId
                          AND NOT EXISTS (SELECT 1 FROM Donor.Donations AS d WHERE d.RecurringTransactionId = @SchedId);
                    END

                    SET @DonationId = @PledgeId;
                    SET @Count = 1;
                END
                ELSE IF @DonationFrequency = 2 AND @IsPledge = 1   -- a money pledge moved to its new date in place
                BEGIN
                    UPDATE Donor.Donations
                    SET Amount = @Amount, TransactionOn = CAST(@TransactionOn AS datetime), DonorTypeId = @DonorTypeId, DonatedBy = @DonatedBy
                    WHERE DonationId = @PledgeId;

                    IF @SchedId IS NOT NULL
                    BEGIN
                        DELETE FROM Donor.Donations
                        WHERE RecurringTransactionId = @SchedId AND DonationId <> @PledgeId AND PaymentStatusId = 7 AND ProviderReference IS NULL
                          AND FuzeId IS NULL AND ACHTransactionRefId IS NULL AND ISNULL(IsDeleted, 0) = 0;

                        UPDATE dbo.RecurringTransactions
                        SET Amount = @Amount, EffectiveFrom = CAST(@TransactionOn AS datetime), AuthorizedUntil = CAST(@TransactionOn AS datetime),
                            RecurringDate = NULL, RecurringMonth = NULL, RecurringDays = NULL, DonationFrequency = 2, DonorId = @UserId
                        WHERE RecurringTransactionId = @SchedId;
                    END

                    SET @DonationId = @PledgeId;
                    SET @ScheduleId = ISNULL(@SchedId, 0);
                    SET @Count = 1;
                END
                ELSE   -- the schedule keeps its id; its open instalments from today are replaced
                BEGIN
                    INSERT INTO @Instalments (InstalmentOn)
                    SELECT DISTINCT f.InstalmentOn
                    FROM Donor.fn_InstalmentDates(@DonationFrequency, @EffectiveFrom, @AuthorizedUntil, @TransactionOn, @RecurringDays, @RecurringDate) AS f
                    WHERE f.InstalmentOn >= @Today;

                    IF NOT EXISTS (SELECT 1 FROM @Instalments)
                        SET @Outcome = 5;
                    ELSE
                    BEGIN
                        IF @SchedId IS NULL   -- a legacy money pledge without a schedule gets one
                        BEGIN
                            INSERT INTO dbo.RecurringTransactions (EventId, Amount, EffectiveFrom, AuthorizedUntil, RecurringDate, IsRecurringstopped, IsDeleted,
                                                                   RecurringMonth, RecurringDays, DonorId, DonationFrequency)
                            VALUES (ISNULL(@RecordEventId, 0), @Amount,
                                    CASE WHEN @DonationFrequency = 2 THEN @TransactionOn ELSE @EffectiveFrom END,
                                    CASE WHEN @DonationFrequency = 2 THEN @TransactionOn ELSE @AuthorizedUntil END,
                                    CASE WHEN @DonationFrequency IN (4, 5) THEN @RecurringDate END, 0, 0,
                                    CASE WHEN @DonationFrequency = 5 THEN MONTH(@EffectiveFrom) END,
                                    CASE WHEN @DonationFrequency = 3 THEN @RecurringDays END, @UserId, @DonationFrequency);

                            SET @SchedId = CAST(SCOPE_IDENTITY() AS int);

                            UPDATE Donor.Donations SET RecurringTransactionId = @SchedId WHERE DonationId = @PledgeId;
                        END
                        ELSE
                            UPDATE dbo.RecurringTransactions
                            SET Amount = @Amount,
                                EffectiveFrom = CASE WHEN @DonationFrequency = 2 THEN @TransactionOn ELSE @EffectiveFrom END,
                                AuthorizedUntil = CASE WHEN @DonationFrequency = 2 THEN @TransactionOn ELSE @AuthorizedUntil END,
                                RecurringDate = CASE WHEN @DonationFrequency IN (4, 5) THEN @RecurringDate END,
                                RecurringMonth = CASE WHEN @DonationFrequency = 5 THEN MONTH(@EffectiveFrom) END,
                                RecurringDays = CASE WHEN @DonationFrequency = 3 THEN @RecurringDays END,
                                DonationFrequency = @DonationFrequency, DonorId = @UserId
                            WHERE RecurringTransactionId = @SchedId;

                        DELETE FROM Donor.Donations
                        WHERE RecurringTransactionId = @SchedId AND PaymentStatusId = 7 AND ProviderReference IS NULL AND FuzeId IS NULL
                          AND ACHTransactionRefId IS NULL AND ISNULL(IsDeleted, 0) = 0
                          AND (@IsPledge = 1 OR TransactionOn >= CAST(@Today AS datetime));

                        INSERT INTO Donor.Donations (EventId, DonorId, DonorTypeId, DonatedBy, DonationFequency, Amount, TransactionOn, PaymentStatusId,
                                                     RecurringTransactionId, IsAutoPayment, IsAutowithdrawalComplete, DonateToOrgId, OrgDonationCategoryId,
                                                     IsRecurringstopped, IsTransactionCompleted, IsDeleted)
                        OUTPUT inserted.DonationId INTO @Created (DonationId)
                        SELECT ISNULL(@RecordEventId, 0), @UserId, @DonorTypeId, @DonatedBy, @DonationFrequency, @Amount, CAST(i.InstalmentOn AS datetime), 7,
                               @SchedId, 1, 0, @TargetOrg, NULL, 0, 0, 0
                        FROM @Instalments AS i
                        WHERE NOT EXISTS (SELECT 1 FROM Donor.Donations AS d
                                          WHERE d.RecurringTransactionId = @SchedId AND ISNULL(d.IsDeleted, 0) = 0
                                            AND d.TransactionOn >= CAST(i.InstalmentOn AS datetime) AND d.TransactionOn < DATEADD(DAY, 1, CAST(i.InstalmentOn AS datetime)))
                        ORDER BY i.InstalmentOn;

                        SET @Count = @@ROWCOUNT;
                        SELECT @DonationId = ISNULL(MIN(c.DonationId), 0) FROM @Created AS c;
                        SET @ScheduleId = @SchedId;
                    END
                END

                IF @Outcome = 1   -- the prayer intention of the schedule or pledge (typed keys only) is replaced
                BEGIN
                    DELETE FROM Donor.Prayers
                    WHERE DonorId = @UserId AND ((@SchedId IS NOT NULL AND ScheduleId = @SchedId) OR (@PledgeId IS NOT NULL AND DonationId = @PledgeId));

                    IF NULLIF(LTRIM(RTRIM(@PrayerIntention)), '') IS NOT NULL
                        INSERT INTO Donor.Prayers (RecurringTransactionId, PrayerIntention, PostedOn, EventId, DonorId, DonationId, ScheduleId)
                        VALUES (NULL, LTRIM(RTRIM(@PrayerIntention)), @Now, ISNULL(@RecordEventId, 0), @UserId,
                                CASE WHEN @ScheduleId = 0 THEN @PledgeId END, NULLIF(@ScheduleId, 0));
                END
            END

            IF @Outcome <> 1 AND @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            ELSE
                COMMIT TRANSACTION;

            SELECT @Outcome AS Outcome, CASE WHEN @Outcome = 1 THEN @DonationId ELSE 0 END AS DonationId,
                   CASE WHEN @Outcome = 1 THEN @ScheduleId ELSE 0 END AS ScheduleId, CASE WHEN @Outcome = 1 THEN @Count ELSE 0 END AS InstalmentCount,
                   ISNULL(@TargetOrg, 0) AS OrganizationId;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId IN (4, 5)   -- 4 Make Donation form of an event or an organisation; 5 a schedule or money pledge for edit
    BEGIN
        IF @ActionId = 4
            SELECT CAST(CASE WHEN @TargetOrg IS NULL THEN 0 ELSE 1 END AS bit) AS Found;
        ELSE
            SELECT @Found AS Found, CAST(CASE WHEN @Found = 1 AND @Stopped = 0 AND (@IsPledge = 0 OR @PledgeOpen = 1) THEN 1 ELSE 0 END AS bit) AS IsEditable;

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

        IF @ActionId = 5
            SELECT ISNULL(@SchedId, 0) AS ScheduleId, ISNULL(@PledgeId, 0) AS DonationId, @IsPledge AS IsMoneyPledge,
                   CAST(ISNULL(@Frequency, 2) AS int) AS DonationFrequency, COALESCE(p.Amount, s.Amount, 0) AS Amount,
                   CASE WHEN ISNULL(@Frequency, 2) = 2 THEN CAST(COALESCE(p.TransactionOn, s.EffectiveFrom) AS date) END AS TransactionOn,
                   CASE WHEN @Frequency IN (3, 4, 5) THEN CAST(s.EffectiveFrom AS date) END AS EffectiveFrom,
                   CASE WHEN @Frequency IN (3, 4, 5) THEN CAST(s.AuthorizedUntil AS date) END AS AuthorizedUntil,
                   CASE WHEN @Frequency = 3 THEN COALESCE(s.RecurringDays,
                                                          CASE WHEN s.RecurringDate BETWEEN 1 AND 1111111 AND CAST(s.RecurringDate AS varchar(7)) NOT LIKE '%[^01]%'
                                                               THEN RIGHT(CONCAT('0000000', s.RecurringDate), 7) END) END AS RecurringDays,
                   CASE WHEN @Frequency IN (4, 5) AND s.RecurringDate BETWEEN 1 AND 28 THEN s.RecurringDate END AS RecurringDate,
                   COALESCE(p.DonorTypeId, i.DonorTypeId, 1) AS DonorTypeId,
                   CASE WHEN COALESCE(p.DonorTypeId, i.DonorTypeId) = 2 THEN COALESCE(p.DonatedBy, i.DonatedBy) END AS GroupId,
                   ISNULL(pr.PrayerIntention, '') AS PrayerIntention, @Stopped AS IsStopped
            FROM (SELECT 1 AS One) AS x
            LEFT JOIN dbo.RecurringTransactions AS s ON s.RecurringTransactionId = @SchedId
            LEFT JOIN Donor.Donations AS p ON p.DonationId = @PledgeId
            OUTER APPLY (SELECT TOP (1) d.DonorTypeId, d.DonatedBy FROM Donor.Donations AS d
                         WHERE d.RecurringTransactionId = @SchedId ORDER BY d.TransactionOn DESC, d.DonationId DESC) AS i
            OUTER APPLY (SELECT TOP (1) r.PrayerIntention FROM Donor.Prayers AS r
                         WHERE r.DonorId = @UserId AND (r.ScheduleId = @SchedId OR r.DonationId = @PledgeId) ORDER BY r.PrayerId DESC) AS pr
            WHERE @Found = 1;
    END
    ELSE IF @ActionId = 6   -- My Giving single list: online one-time and in-hand donations of the caller or of the caller's groups
    BEGIN
        DECLARE @Groups TABLE (GroupId int NOT NULL PRIMARY KEY);

        IF @DonorTypeId = 2
            INSERT INTO @Groups (GroupId)
            SELECT DISTINCT gm.GroupId
            FROM Donor.DonorGroupMembers AS gm
            INNER JOIN Donor.GroupsDetails AS g ON g.GroupId = gm.GroupId
            WHERE gm.DonorId = @UserId AND gm.StatusId = 2 AND ISNULL(gm.IsGroupMemberExit, 0) = 0
              AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL) AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL) AND (g.IsOptionCGroup = 0 OR g.IsOptionCGroup IS NULL);

        CREATE TABLE #Giving (SourceId int NOT NULL, RecordId int NOT NULL, LineId int NOT NULL, EventId int NOT NULL, IsOrgDonation bit NOT NULL,
                              OrganizationId int NULL, CategoryId int NOT NULL, GroupId int NOT NULL, DonatedOn datetime NULL, DonationTypeId int NOT NULL,
                              IsInKind bit NOT NULL, ItemId int NULL, GiftType varchar(100) NULL, Quantity int NULL, ChequeNumber varchar(30) NULL,
                              PaymentStatusId int NOT NULL, StatusGroupId int NOT NULL, Amount decimal(18, 2) NOT NULL);

        -- online one-time donations (frequency 0 or 1)
        INSERT INTO #Giving
        SELECT 1, d.DonationId, 0, d.EventId, CAST(CASE WHEN d.EventId = 0 THEN 1 ELSE 0 END AS bit),
               CASE WHEN d.EventId = 0 THEN d.DonateToOrgId ELSE e.OrgId END, ISNULL(d.OrgDonationCategoryId, 0),
               CASE WHEN d.DonorTypeId = 2 THEN d.DonatedBy ELSE 0 END, d.TransactionOn,
               CASE WHEN d.PaymentMethod IN ('Credit Card', 'Credit', '4') THEN 4 WHEN d.PaymentMethod IN ('eCheck', '5') THEN 5 ELSE 0 END,
               CAST(0 AS bit), NULL, NULL, NULL, NULL, d.PaymentStatusId,
               CASE WHEN d.PaymentStatusId IN (0, 1, 7) THEN 1 WHEN d.PaymentStatusId = 3 THEN 2 ELSE 3 END, ISNULL(d.Amount, 0)
        FROM Donor.Donations AS d
        LEFT JOIN Donor.Event AS e ON e.EventId = d.EventId AND d.EventId > 0
        WHERE ISNULL(d.IsDeleted, 0) = 0 AND ISNULL(d.DonationFequency, 1) <= 1
          AND ((@DonorTypeId = 1 AND d.DonorId = @UserId AND d.DonorTypeId = 1)
               OR (@DonorTypeId = 2 AND d.DonorTypeId = 2 AND d.DonatedBy IN (SELECT gr.GroupId FROM @Groups AS gr)));

        -- in hand: cash, gift lines, cheques (any status)
        INSERT INTO #Giving
        SELECT 2, h.InHandId, 0, h.EventId, CAST(ISNULL(h.IsOrgDonation, 0) AS bit), h.OrganizationId, ISNULL(h.OrgDonationCategoryId, 0),
               ISNULL(h.DonatedByGroup, 0), h.ReceivedOn, 1, CAST(0 AS bit), NULL, NULL, NULL, NULL, 3, 2, ISNULL(c.Amount, 0)
        FROM Donor.InKindOrCashInHand AS h
        INNER JOIN Donor.Ref_InHandCashDetails AS c ON c.Ref_InHandId = h.InHandId
        WHERE h.DonationType = 1
          AND ((@DonorTypeId = 1 AND h.DonatedDonorId = @UserId AND ISNULL(h.DonorTypeId, 1) = 1)
               OR (@DonorTypeId = 2 AND h.DonorTypeId = 2 AND h.DonatedByGroup IN (SELECT gr.GroupId FROM @Groups AS gr)))
        UNION ALL
        SELECT 2, h.InHandId, g.Ref_InKindId, h.EventId, CAST(ISNULL(h.IsOrgDonation, 0) AS bit), h.OrganizationId, ISNULL(h.OrgDonationCategoryId, 0),
               ISNULL(h.DonatedByGroup, 0), h.ReceivedOn, 2, CAST(ISNULL(h.IsInkindEvent, 0) AS bit), CASE WHEN h.IsInkindEvent = 1 THEN g.InkindItemId END,
               g.GiftType, CASE WHEN h.IsInkindEvent = 1 THEN g.InkindQuantity ELSE g.GiftQuantity END, NULL, 3, 2, ISNULL(g.EstimatedAmount, 0)
        FROM Donor.InKindOrCashInHand AS h
        INNER JOIN Donor.Ref_InKindOrGiftDetails AS g ON g.Ref_InHandId = h.InHandId
        WHERE h.DonationType = 2
          AND ((@DonorTypeId = 1 AND h.DonatedDonorId = @UserId AND ISNULL(h.DonorTypeId, 1) = 1)
               OR (@DonorTypeId = 2 AND h.DonorTypeId = 2 AND h.DonatedByGroup IN (SELECT gr.GroupId FROM @Groups AS gr)))
        UNION ALL
        SELECT 2, h.InHandId, q.Ref_InHandChequeId, h.EventId, CAST(ISNULL(h.IsOrgDonation, 0) AS bit), h.OrganizationId, ISNULL(h.OrgDonationCategoryId, 0),
               ISNULL(h.DonatedByGroup, 0), h.ReceivedOn, 3, CAST(0 AS bit), NULL, NULL, NULL, q.ChequeNumber,
               CASE ISNULL(q.IsChequeStatus, 0) WHEN 1 THEN 3 WHEN 2 THEN 2 ELSE 1 END, CASE ISNULL(q.IsChequeStatus, 0) WHEN 1 THEN 2 WHEN 2 THEN 3 ELSE 1 END,
               ISNULL(q.ChequeAmount, 0)
        FROM Donor.InKindOrCashInHand AS h
        INNER JOIN Donor.Ref_InHandChequeDetails AS q ON q.Ref_InHandId = h.InHandId
        WHERE h.DonationType = 3
          AND ((@DonorTypeId = 1 AND h.DonatedDonorId = @UserId AND ISNULL(h.DonorTypeId, 1) = 1)
               OR (@DonorTypeId = 2 AND h.DonorTypeId = 2 AND h.DonatedByGroup IN (SELECT gr.GroupId FROM @Groups AS gr)));

        SELECT r.SourceId, r.RecordId, r.LineId, r.EventId, CASE WHEN r.IsOrgDonation = 1 THEN '' ELSE ISNULL(ev.EventName, '') END AS EventName,
               r.IsOrgDonation, ISNULL(o.OrganizationName, '') AS OrganizationName, ISNULL(cat.CategoryName, '') AS CategoryName, r.GroupId,
               ISNULL(gd.GroupName, '') AS GroupName, r.DonatedOn, r.DonationTypeId,
               CASE r.DonationTypeId WHEN 1 THEN 'By Cash' WHEN 2 THEN 'By Gift' WHEN 3 THEN 'By Check' WHEN 4 THEN 'By CC' WHEN 5 THEN 'By eCheck' ELSE 'Online' END AS DonationTypeName,
               r.IsInKind, CASE WHEN r.DonationTypeId <> 2 THEN '' WHEN r.IsInKind = 1 THEN ISNULL(it.ItemName, '') ELSE ISNULL(r.GiftType, '') END AS GiftName,
               r.Quantity, ISNULL(r.ChequeNumber, '') AS ChequeNumber, r.PaymentStatusId, ISNULL(ps.StatusName, '') AS StatusName, r.StatusGroupId, r.Amount
        INTO #Shown
        FROM #Giving AS r
        LEFT JOIN Donor.Event AS ev ON ev.EventId = r.EventId AND r.IsOrgDonation = 0
        LEFT JOIN dbo.Organizations AS o ON o.OrganizationId = r.OrganizationId
        LEFT JOIN Donor.OrgDonationPurposeCategory AS cat ON cat.CategoryId = r.CategoryId AND r.IsOrgDonation = 1
        LEFT JOIN Donor.EventItem AS it ON it.ItemId = r.ItemId
        LEFT JOIN Donor.GroupsDetails AS gd ON gd.GroupId = r.GroupId AND r.GroupId > 0
        LEFT JOIN Donor.PaymentStatus AS ps ON ps.PaymentStatusId = r.PaymentStatusId
        WHERE (@IsOnline IS NULL OR (@IsOnline = 1 AND r.SourceId = 1) OR (@IsOnline = 0 AND r.SourceId = 2))
          AND (@DonationTypeId IS NULL OR r.DonationTypeId = @DonationTypeId)
          AND (@StatusGroupId IS NULL OR r.StatusGroupId = @StatusGroupId)
          AND (@Pattern IS NULL
               OR (r.EventId > 0 AND r.IsOrgDonation = 0 AND ev.EventName LIKE @Pattern) OR (r.EventId = 0 AND N'Organization' LIKE @Pattern)
               OR o.OrganizationName LIKE @Pattern OR (@DonorTypeId = 2 AND gd.GroupName LIKE @Pattern) OR CASE r.DonationTypeId WHEN 1 THEN N'By Cash' WHEN 2 THEN N'By Gift' WHEN 3 THEN N'By Check' WHEN 4 THEN N'By CC' WHEN 5 THEN N'By eCheck' ELSE N'Online' END LIKE @Pattern OR CONVERT(nvarchar(10), r.DonatedOn, 101) LIKE @Pattern
               OR (r.IsOrgDonation = 1 AND cat.CategoryName LIKE @Pattern)
               OR CASE WHEN r.IsInKind = 1 THEN N'Yes' ELSE N'No' END LIKE @Pattern
               OR CASE WHEN r.DonationTypeId <> 2 THEN NULL WHEN r.IsInKind = 1 THEN it.ItemName ELSE r.GiftType END LIKE @Pattern
               OR r.ChequeNumber LIKE @Pattern OR CAST(r.Quantity AS nvarchar(20)) LIKE @Pattern OR ps.StatusName LIKE @Pattern OR (N'$' + CONVERT(nvarchar(40), CAST(r.Amount AS money), 1)) LIKE @Pattern);

        SELECT s.SourceId, s.RecordId, s.LineId, s.EventId, s.EventName, s.IsOrgDonation, s.OrganizationName, s.CategoryName, s.GroupId, s.GroupName,
               s.DonatedOn, s.DonationTypeId, s.DonationTypeName, s.IsInKind, s.GiftName, s.Quantity, s.ChequeNumber, s.PaymentStatusId, s.StatusName,
               s.StatusGroupId, s.Amount
        FROM #Shown AS s
        ORDER BY CASE WHEN @SortBy = 'event' AND @SortDescending = 0 THEN s.EventName END ASC,
                 CASE WHEN @SortBy = 'event' AND @SortDescending = 1 THEN s.EventName END DESC,
                 CASE WHEN @SortBy = 'organization' AND @SortDescending = 0 THEN s.OrganizationName END ASC,
                 CASE WHEN @SortBy = 'organization' AND @SortDescending = 1 THEN s.OrganizationName END DESC,
                 CASE WHEN @SortBy = 'type' AND @SortDescending = 0 THEN s.DonationTypeId END ASC,
                 CASE WHEN @SortBy = 'type' AND @SortDescending = 1 THEN s.DonationTypeId END DESC,
                 CASE WHEN @SortBy = 'status' AND @SortDescending = 0 THEN s.StatusGroupId END ASC,
                 CASE WHEN @SortBy = 'status' AND @SortDescending = 1 THEN s.StatusGroupId END DESC,
                 CASE WHEN @SortBy = 'amount' AND @SortDescending = 0 THEN s.Amount END ASC,
                 CASE WHEN @SortBy = 'amount' AND @SortDescending = 1 THEN s.Amount END DESC,
                 CASE WHEN @SortBy = 'date' AND @SortDescending = 0 THEN s.DonatedOn END ASC,
                 CASE WHEN NOT (@SortBy = 'date' AND @SortDescending = 0) THEN s.DonatedOn END DESC,
                 s.SourceId, s.RecordId DESC, s.LineId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount, ISNULL(SUM(s.Amount), 0) AS TotalAmount FROM #Shown AS s;
    END
    ELSE IF @ActionId = 7   -- My Giving recurring list: the caller's schedules (frequencies 2 to 5) with every instalment
    BEGIN
        CREATE TABLE #Schedule (ScheduleId int NOT NULL PRIMARY KEY, EventId int NOT NULL, DonationFrequency int NOT NULL, DonorTypeId int NOT NULL,
                                GroupId int NOT NULL, Amount decimal(18, 2) NOT NULL, EffectiveFrom date NULL, AuthorizedUntil date NULL, IsStopped bit NOT NULL,
                                StoppedOn date NULL, StopComment varchar(350) NULL, IsActive bit NOT NULL, InstalmentCount int NOT NULL, PaidCount int NOT NULL,
                                NextInstalmentOn date NULL);

        INSERT INTO #Schedule
        SELECT s.RecurringTransactionId, s.EventId, COALESCE(s.DonationFrequency, x.Frequency, 2), ISNULL(x.DonorTypeId, 1), ISNULL(x.GroupId, 0), s.Amount,
               CAST(COALESCE(s.EffectiveFrom, x.FirstOn) AS date), CAST(COALESCE(s.AuthorizedUntil, x.LastOn) AS date), s.IsRecurringstopped,
               CAST(s.RecurringStoppedOn AS date), s.RecurringStopedPurpose,
               CAST(CASE WHEN s.IsRecurringstopped = 0 AND x.NextOn IS NOT NULL THEN 1 ELSE 0 END AS bit), ISNULL(x.InstalmentCount, 0),
               ISNULL(x.PaidCount, 0), CAST(x.NextOn AS date)
        FROM (SELECT t.RecurringTransactionId FROM dbo.RecurringTransactions AS t WHERE t.DonorId = @UserId
              UNION
              SELECT d.RecurringTransactionId FROM Donor.Donations AS d WHERE d.DonorId = @UserId AND d.RecurringTransactionId IS NOT NULL) AS m
        INNER JOIN dbo.RecurringTransactions AS s ON s.RecurringTransactionId = m.RecurringTransactionId AND s.IsDeleted = 0
        OUTER APPLY (SELECT MAX(d.DonationFequency) AS Frequency, MAX(d.DonorTypeId) AS DonorTypeId,
                            MAX(CASE WHEN d.DonorTypeId = 2 THEN d.DonatedBy END) AS GroupId, MIN(d.TransactionOn) AS FirstOn, MAX(d.TransactionOn) AS LastOn,
                            COUNT(1) AS InstalmentCount, SUM(CASE WHEN d.PaymentStatusId = 3 THEN 1 ELSE 0 END) AS PaidCount,
                            MIN(CASE WHEN d.PaymentStatusId = 7 AND d.ProviderReference IS NULL AND d.FuzeId IS NULL AND d.ACHTransactionRefId IS NULL
                                          AND d.TransactionOn >= CAST(@Today AS datetime) THEN d.TransactionOn END) AS NextOn,
                            MAX(CASE WHEN d.DonorId <> @UserId THEN 1 ELSE 0 END) AS IsForeign
                     FROM Donor.Donations AS d
                     WHERE d.RecurringTransactionId = s.RecurringTransactionId AND ISNULL(d.IsDeleted, 0) = 0) AS x
        WHERE (s.DonorId = @UserId OR (s.DonorId IS NULL AND x.InstalmentCount > 0 AND x.IsForeign = 0))
          AND ISNULL(x.DonorTypeId, 1) = @DonorTypeId;

        DECLARE @Page TABLE (ScheduleId int NOT NULL PRIMARY KEY);

        SELECT r.ScheduleId, r.EventId, ISNULL(ev.EventName, '') AS EventName, ISNULL(o.OrganizationName, '') AS OrganizationName, r.DonorTypeId, r.GroupId,
               ISNULL(gd.GroupName, '') AS GroupName, r.DonationFrequency, r.Amount, r.EffectiveFrom, r.AuthorizedUntil, r.IsStopped, r.StoppedOn,
               ISNULL(r.StopComment, '') AS StopComment, r.IsActive, r.InstalmentCount, r.PaidCount, r.NextInstalmentOn
        INTO #SchedulePage
        FROM #Schedule AS r
        LEFT JOIN Donor.Event AS ev ON ev.EventId = r.EventId
        LEFT JOIN dbo.Organizations AS o ON o.OrganizationId = ev.OrgId
        LEFT JOIN Donor.GroupsDetails AS gd ON gd.GroupId = r.GroupId AND r.GroupId > 0
        WHERE (@IsActive IS NULL OR r.IsActive = @IsActive)
          AND (@Pattern IS NULL
               OR (r.EventId > 0 AND ev.EventName LIKE @Pattern) OR (r.EventId = 0 AND N'Organization' LIKE @Pattern) OR (@DonorTypeId = 2 AND gd.GroupName LIKE @Pattern)
               OR CASE r.DonationFrequency WHEN 1 THEN N'One Time (Immediate)' WHEN 2 THEN N'One Time (Schedule)' WHEN 3 THEN N'Weekly' WHEN 4 THEN N'Monthly' WHEN 5 THEN N'Annually' END LIKE @Pattern OR CONVERT(nvarchar(10), r.EffectiveFrom, 101) LIKE @Pattern OR CONVERT(nvarchar(10), r.AuthorizedUntil, 101) LIKE @Pattern
               OR ((@IsActive IS NULL OR @IsActive = 1) AND CONVERT(nvarchar(10), r.NextInstalmentOn, 101) LIKE @Pattern)
               OR ((@IsActive IS NULL OR @IsActive = 0) AND (CONVERT(nvarchar(10), r.StoppedOn, 101) LIKE @Pattern OR r.StopComment LIKE @Pattern))
               OR CAST(r.PaidCount AS nvarchar(10)) + N' / ' + CAST(r.InstalmentCount AS nvarchar(10)) LIKE @Pattern OR (N'$' + CONVERT(nvarchar(40), CAST(r.Amount AS money), 1)) LIKE @Pattern)
        ORDER BY CASE WHEN @SortBy = 'event' AND @SortDescending = 0 THEN ev.EventName END ASC,
                 CASE WHEN @SortBy = 'event' AND @SortDescending = 1 THEN ev.EventName END DESC,
                 CASE WHEN @SortBy = 'until' AND @SortDescending = 0 THEN r.AuthorizedUntil END ASC,
                 CASE WHEN @SortBy = 'until' AND @SortDescending = 1 THEN r.AuthorizedUntil END DESC,
                 CASE WHEN @SortBy = 'amount' AND @SortDescending = 0 THEN r.Amount END ASC,
                 CASE WHEN @SortBy = 'amount' AND @SortDescending = 1 THEN r.Amount END DESC,
                 CASE WHEN @SortBy = 'frequency' AND @SortDescending = 0 THEN r.DonationFrequency END ASC,
                 CASE WHEN @SortBy = 'frequency' AND @SortDescending = 1 THEN r.DonationFrequency END DESC,
                 CASE WHEN @SortBy = 'from' AND @SortDescending = 0 THEN r.EffectiveFrom END ASC,
                 CASE WHEN NOT (@SortBy = 'from' AND @SortDescending = 0) THEN r.EffectiveFrom END DESC,
                 r.ScheduleId DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        INSERT INTO @Page (ScheduleId) SELECT p.ScheduleId FROM #SchedulePage AS p;

        SELECT p.ScheduleId, p.EventId, p.EventName, p.OrganizationName, p.DonorTypeId, p.GroupId, p.GroupName, p.DonationFrequency, p.Amount,
               p.EffectiveFrom, p.AuthorizedUntil, p.IsStopped, p.StoppedOn, p.StopComment, p.IsActive, p.InstalmentCount, p.PaidCount, p.NextInstalmentOn
        FROM #SchedulePage AS p
        ORDER BY CASE WHEN @SortBy = 'event' AND @SortDescending = 0 THEN p.EventName END ASC,
                 CASE WHEN @SortBy = 'event' AND @SortDescending = 1 THEN p.EventName END DESC,
                 CASE WHEN @SortBy = 'until' AND @SortDescending = 0 THEN p.AuthorizedUntil END ASC,
                 CASE WHEN @SortBy = 'until' AND @SortDescending = 1 THEN p.AuthorizedUntil END DESC,
                 CASE WHEN @SortBy = 'amount' AND @SortDescending = 0 THEN p.Amount END ASC,
                 CASE WHEN @SortBy = 'amount' AND @SortDescending = 1 THEN p.Amount END DESC,
                 CASE WHEN @SortBy = 'frequency' AND @SortDescending = 0 THEN p.DonationFrequency END ASC,
                 CASE WHEN @SortBy = 'frequency' AND @SortDescending = 1 THEN p.DonationFrequency END DESC,
                 CASE WHEN @SortBy = 'from' AND @SortDescending = 0 THEN p.EffectiveFrom END ASC,
                 CASE WHEN NOT (@SortBy = 'from' AND @SortDescending = 0) THEN p.EffectiveFrom END DESC,
                 p.ScheduleId DESC;

        SELECT COUNT(1) AS TotalCount
        FROM #Schedule AS r
        LEFT JOIN Donor.Event AS ev ON ev.EventId = r.EventId
        LEFT JOIN Donor.GroupsDetails AS gd ON gd.GroupId = r.GroupId AND r.GroupId > 0
        WHERE (@IsActive IS NULL OR r.IsActive = @IsActive)
          AND (@Pattern IS NULL
               OR (r.EventId > 0 AND ev.EventName LIKE @Pattern) OR (r.EventId = 0 AND N'Organization' LIKE @Pattern) OR (@DonorTypeId = 2 AND gd.GroupName LIKE @Pattern)
               OR CASE r.DonationFrequency WHEN 1 THEN N'One Time (Immediate)' WHEN 2 THEN N'One Time (Schedule)' WHEN 3 THEN N'Weekly' WHEN 4 THEN N'Monthly' WHEN 5 THEN N'Annually' END LIKE @Pattern OR CONVERT(nvarchar(10), r.EffectiveFrom, 101) LIKE @Pattern OR CONVERT(nvarchar(10), r.AuthorizedUntil, 101) LIKE @Pattern
               OR ((@IsActive IS NULL OR @IsActive = 1) AND CONVERT(nvarchar(10), r.NextInstalmentOn, 101) LIKE @Pattern)
               OR ((@IsActive IS NULL OR @IsActive = 0) AND (CONVERT(nvarchar(10), r.StoppedOn, 101) LIKE @Pattern OR r.StopComment LIKE @Pattern))
               OR CAST(r.PaidCount AS nvarchar(10)) + N' / ' + CAST(r.InstalmentCount AS nvarchar(10)) LIKE @Pattern OR (N'$' + CONVERT(nvarchar(40), CAST(r.Amount AS money), 1)) LIKE @Pattern);

        SELECT d.RecurringTransactionId AS ScheduleId, d.DonationId, d.TransactionOn, ISNULL(d.Amount, 0) AS Amount, d.PaymentStatusId,
               ISNULL(ps.StatusName, '') AS StatusName, d.FailedReason
        FROM @Page AS p
        INNER JOIN Donor.Donations AS d ON d.RecurringTransactionId = p.ScheduleId AND ISNULL(d.IsDeleted, 0) = 0
        LEFT JOIN Donor.PaymentStatus AS ps ON ps.PaymentStatusId = d.PaymentStatusId
        ORDER BY d.RecurringTransactionId, d.TransactionOn, d.DonationId;
    END
    ELSE IF @ActionId = 8   -- Failed Donations: the caller's rejected online donations, or his rejected in-hand cheques
    BEGIN
        CREATE TABLE #Failed (RecordId int NOT NULL, EventId int NOT NULL, IsOrgDonation bit NOT NULL, OrganizationId int NULL, CategoryId int NOT NULL,
                              ReferenceId varchar(100) NOT NULL, ChequeNumber varchar(30) NOT NULL, ChequeDate date NULL, FailedReason nvarchar(500) NOT NULL,
                              FailedOn datetime NULL, Amount decimal(18, 2) NOT NULL);

        IF @ListKind = 1
            INSERT INTO #Failed
            SELECT d.DonationId, d.EventId, CAST(CASE WHEN d.EventId = 0 THEN 1 ELSE 0 END AS bit), CASE WHEN d.EventId = 0 THEN d.DonateToOrgId ELSE e.OrgId END,
                   ISNULL(d.OrgDonationCategoryId, 0), COALESCE(d.ProviderReference, CAST(d.ACHTransactionRefId AS varchar(30)), ''), '', NULL,
                   ISNULL(d.FailedReason, ''), COALESCE(CAST(d.FailedOn AS datetime), d.TransactionCompletedOn, d.TransactionOn), ISNULL(d.Amount, 0)
            FROM Donor.Donations AS d
            LEFT JOIN Donor.Event AS e ON e.EventId = d.EventId AND d.EventId > 0
            WHERE d.DonorId = @UserId AND d.PaymentStatusId = 2 AND ISNULL(d.IsDeleted, 0) = 0;
        ELSE IF @ListKind = 2
            INSERT INTO #Failed
            SELECT q.Ref_InHandChequeId, h.EventId, CAST(ISNULL(h.IsOrgDonation, 0) AS bit), h.OrganizationId, ISNULL(h.OrgDonationCategoryId, 0), '',
                   q.ChequeNumber, q.ChequeDate, ISNULL(q.Reason, ''), CAST(COALESCE(q.SubmittedOn, q.ChequeDate) AS datetime), ISNULL(q.ChequeAmount, 0)
            FROM Donor.InKindOrCashInHand AS h
            INNER JOIN Donor.Ref_InHandChequeDetails AS q ON q.Ref_InHandId = h.InHandId
            WHERE h.DonatedDonorId = @UserId AND h.DonationType = 3 AND q.IsChequeStatus = 2;

        SELECT f.RecordId, f.EventId, CASE WHEN f.IsOrgDonation = 1 THEN '' ELSE ISNULL(ev.EventName, '') END AS EventName,
               ISNULL(o.OrganizationName, '') AS OrganizationName, ISNULL(cat.CategoryName, '') AS CategoryName, f.ReferenceId, f.ChequeNumber,
               f.ChequeDate, f.FailedReason, f.FailedOn, f.Amount
        INTO #FailedShown
        FROM #Failed AS f
        LEFT JOIN Donor.Event AS ev ON ev.EventId = f.EventId AND f.IsOrgDonation = 0
        LEFT JOIN dbo.Organizations AS o ON o.OrganizationId = f.OrganizationId
        LEFT JOIN Donor.OrgDonationPurposeCategory AS cat ON cat.CategoryId = f.CategoryId AND f.IsOrgDonation = 1
        WHERE @Pattern IS NULL
           OR (f.EventId > 0 AND f.IsOrgDonation = 0 AND ev.EventName LIKE @Pattern) OR (f.EventId = 0 AND N'Organization' LIKE @Pattern)
           OR cat.CategoryName LIKE @Pattern OR f.FailedReason LIKE @Pattern
           OR (@ListKind = 1 AND (f.ReferenceId LIKE @Pattern OR CONVERT(nvarchar(10), f.FailedOn, 101) LIKE @Pattern))
           OR (@ListKind = 2 AND (CONVERT(nvarchar(10), f.ChequeDate, 101) LIKE @Pattern OR f.ChequeNumber LIKE @Pattern))
           OR (N'$' + CONVERT(nvarchar(40), CAST(f.Amount AS money), 1)) LIKE @Pattern;

        SELECT s.RecordId, s.EventId, s.EventName, s.OrganizationName, s.CategoryName, s.ReferenceId, s.ChequeNumber, s.ChequeDate, s.FailedReason,
               s.FailedOn, s.Amount
        FROM #FailedShown AS s
        ORDER BY CASE WHEN @SortBy = 'event' AND @SortDescending = 0 THEN s.EventName END ASC,
                 CASE WHEN @SortBy = 'event' AND @SortDescending = 1 THEN s.EventName END DESC,
                 CASE WHEN @SortBy = 'amount' AND @SortDescending = 0 THEN s.Amount END ASC,
                 CASE WHEN @SortBy = 'amount' AND @SortDescending = 1 THEN s.Amount END DESC,
                 CASE WHEN @SortBy = 'date' AND @SortDescending = 0 THEN s.FailedOn END ASC,
                 CASE WHEN NOT (@SortBy = 'date' AND @SortDescending = 0) THEN s.FailedOn END DESC,
                 s.RecordId DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount, ISNULL(SUM(s.Amount), 0) AS TotalAmount FROM #FailedShown AS s;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END

GO

CREATE OR ALTER PROCEDURE Donor.usp_Wishlist_Manage
    @ActionId       int,
    @UserId         int,
    @EventId        int          = NULL,
    @WishlistId     int          = NULL,
    @PageNumber     int          = 1,
    @PageSize       int          = 10,
    @Search         varchar(100) = NULL,
    @SortBy         varchar(50)  = NULL,
    @SortDescending bit          = 0
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Pattern nvarchar(210) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL
                                          ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    DECLARE @Outcome int = 1, @RowId int, @RowEventId int, @IsListed bit;

    IF @ActionId = 1        -- add an event of the caller's organisations (restore a removed row; AlreadyAdded for a listed one)
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF NOT EXISTS (SELECT 1
                           FROM Donor.Event AS e
                           WHERE e.EventId = @EventId AND e.IsFundRaising = 1 AND e.IsDeleted = 0
                             AND e.OrgId IN (SELECT m.OrganizationId FROM Donor.fn_UserOrganization(@UserId) AS m WHERE m.IsDeleted = 0 AND m.Isaccepted = 1))
                SET @Outcome = 2;
            ELSE
            BEGIN
                SELECT TOP (1) @RowId = w.WishlistId, @IsListed = CASE WHEN ISNULL(w.IsDeleted, 0) = 0 THEN 1 ELSE 0 END
                FROM Donor.MyWishlist AS w WITH (UPDLOCK, HOLDLOCK)
                WHERE w.DonorId = @UserId AND w.EventId = @EventId
                ORDER BY CASE WHEN ISNULL(w.IsDeleted, 0) = 0 THEN 0 ELSE 1 END, w.WishlistId DESC;

                IF @RowId IS NOT NULL AND @IsListed = 1
                    SET @Outcome = 3;
                ELSE IF @RowId IS NOT NULL
                    UPDATE Donor.MyWishlist SET IsDeleted = 0 WHERE WishlistId = @RowId;
                ELSE
                BEGIN
                    INSERT INTO Donor.MyWishlist (DonorId, EventId, IsDeleted) VALUES (@UserId, @EventId, 0);
                    SET @RowId = CAST(SCOPE_IDENTITY() AS int);
                END
            END

            COMMIT TRANSACTION;
            SELECT @Outcome AS Outcome, ISNULL(@RowId, 0) AS WishlistId, ISNULL(@EventId, 0) AS EventId;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- remove a listed row of the caller
    BEGIN
        UPDATE w
        SET w.IsDeleted = 1, @RowId = w.WishlistId, @RowEventId = w.EventId
        FROM Donor.MyWishlist AS w
        WHERE w.WishlistId = @WishlistId AND w.DonorId = @UserId AND ISNULL(w.IsDeleted, 0) = 0;

        IF @RowId IS NULL
            SET @Outcome = 2;

        SELECT @Outcome AS Outcome, ISNULL(@RowId, 0) AS WishlistId, ISNULL(@RowEventId, 0) AS EventId;
    END
    ELSE IF @ActionId = 3   -- list: the caller's listed rows with Goal, Raised, the payment check data, and the caller's joined groups
    BEGIN
        CREATE TABLE #Mine (WishlistId int NOT NULL PRIMARY KEY, EventId int NOT NULL, EventName nvarchar(50) NOT NULL, OrganizationId int NOT NULL,
                            OrganizationName varchar(300) NOT NULL);

        INSERT INTO #Mine (WishlistId, EventId, EventName, OrganizationId, OrganizationName)
        SELECT w.WishlistId, w.EventId, e.EventName, e.OrgId, ISNULL(o.OrganizationName, '')
        FROM Donor.MyWishlist AS w
        INNER JOIN Donor.Event AS e ON e.EventId = w.EventId
        LEFT JOIN dbo.Organizations AS o ON o.OrganizationId = e.OrgId
        WHERE w.DonorId = @UserId AND (w.IsDeleted = 0 OR w.IsDeleted IS NULL)
          AND (@Pattern IS NULL OR e.EventName LIKE @Pattern OR o.OrganizationName LIKE @Pattern OR e.Description LIKE @Pattern OR (N'$' + CONVERT(nvarchar(40), CAST(e.TargetAmount AS money), 1)) LIKE @Pattern
               OR (N'$' + CONVERT(nvarchar(40), CAST(ISNULL((SELECT SUM(f.Amount) FROM Donor.fn_OrganizationDonation(e.OrgId) AS f WHERE f.EventId = e.EventId AND f.IsOrgDonation = 0), 0) AS money), 1)) LIKE @Pattern
               OR (ISNULL(o.OrganizationName, '') + N' (' + CAST(e.OrgId AS nvarchar(20)) + N')') LIKE @Pattern);

        CREATE TABLE #Page (WishlistId int NOT NULL PRIMARY KEY);

        INSERT INTO #Page (WishlistId)
        SELECT m.WishlistId
        FROM #Mine AS m
        ORDER BY CASE WHEN @SortBy = 'event' AND @SortDescending = 0 THEN m.EventName END ASC,
                 CASE WHEN @SortBy = 'event' AND @SortDescending = 1 THEN m.EventName END DESC,
                 CASE WHEN @SortBy = 'organization' AND @SortDescending = 0 THEN m.OrganizationName END ASC,
                 CASE WHEN @SortBy = 'organization' AND @SortDescending = 1 THEN m.OrganizationName END DESC,
                 CASE WHEN @SortBy = 'added' AND @SortDescending = 0 THEN m.WishlistId END ASC,
                 m.WishlistId DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT m.WishlistId, m.EventId, m.EventName, ISNULL(e.Description, '') AS Description, m.OrganizationId, m.OrganizationName,
               ISNULL(e.TargetAmount, 0) AS GoalAmount, ISNULL(r.RaisedAmount, 0) AS RaisedAmount,
               CAST(CASE WHEN e.IsFundRaising = 1 AND e.IsDeleted = 0
                              AND e.OrgId IN (SELECT u.OrganizationId FROM Donor.fn_UserOrganization(@UserId) AS u WHERE u.IsDeleted = 0 AND u.Isaccepted = 1)
                         THEN 1 ELSE 0 END AS bit) AS IsAvailable,
               CASE WHEN mm.MMOrganizationId > 0 THEN mm.MMOrganizationId END AS ProviderOrganizationId,
               CASE WHEN ud.MM_UserId > 0 THEN ud.MM_UserId END AS ProviderUserId
        FROM #Page AS p
        INNER JOIN #Mine AS m ON m.WishlistId = p.WishlistId
        INNER JOIN Donor.Event AS e ON e.EventId = m.EventId
        LEFT JOIN dbo.MattMoneyDetails AS mm ON mm.OrganizationId = e.OrgId
        LEFT JOIN dbo.UserDetails AS ud ON ud.UserId = @UserId
        OUTER APPLY (SELECT SUM(f.Amount) AS RaisedAmount
                     FROM Donor.fn_OrganizationDonation(e.OrgId) AS f
                     WHERE f.EventId = e.EventId AND f.IsOrgDonation = 0) AS r
        ORDER BY CASE WHEN @SortBy = 'event' AND @SortDescending = 0 THEN m.EventName END ASC,
                 CASE WHEN @SortBy = 'event' AND @SortDescending = 1 THEN m.EventName END DESC,
                 CASE WHEN @SortBy = 'organization' AND @SortDescending = 0 THEN m.OrganizationName END ASC,
                 CASE WHEN @SortBy = 'organization' AND @SortDescending = 1 THEN m.OrganizationName END DESC,
                 CASE WHEN @SortBy = 'added' AND @SortDescending = 0 THEN m.WishlistId END ASC,
                 m.WishlistId DESC
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount FROM #Mine;

        SELECT g.GroupId, g.GroupName, CAST(ISNULL(g.IsFamilyGroup, 0) AS bit) AS IsFamilyGroup
        FROM Donor.DonorGroupMembers AS gm
        INNER JOIN Donor.GroupsDetails AS g ON g.GroupId = gm.GroupId
        WHERE gm.DonorId = @UserId AND gm.StatusId = 2 AND ISNULL(gm.IsGroupMemberExit, 0) = 0
          AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL) AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL) AND (g.IsOptionCGroup = 0 OR g.IsOptionCGroup IS NULL)
        ORDER BY g.GroupName, g.GroupId;
    END
    ELSE IF @ActionId = 4   -- count of the caller's listed rows
        SELECT COUNT(1) AS WishlistCount
        FROM Donor.MyWishlist AS w
        WHERE w.DonorId = @UserId AND (w.IsDeleted = 0 OR w.IsDeleted IS NULL);
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END

GO
