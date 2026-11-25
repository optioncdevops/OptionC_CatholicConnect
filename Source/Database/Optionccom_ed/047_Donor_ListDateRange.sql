-- Default date range of the Admin lists Event Details (/events) and Donor Details (/donors) (owner request 2026-11-25). Legacy behaviour: the
-- legacy event list opened with its date filter filled with the earliest and latest event dates of the organisation, so every row shows on the
-- first load; the donor list gets the same default from its own filter column.
-- This script re-creates two procedures with CREATE OR ALTER (the scripts that created them are applied and never edited); each gains ONE read
-- action, appended after its highest ActionId. Every other ActionId, the parameters and the answers are unchanged.
--   Donor.usp_Event_Manage (text of 025, header of 013 and 025):
--       10 = list date range (DefaultNumber.Ten): one row DateFrom = MIN(StartDate), DateTo = MAX(StartDate) (date) over exactly the rows that
--           ActionId 5 lists with no status, date or search filter (the events of @OrgId, not deleted); MAX of the start date (not the end
--           date) because the list filters on the start date. NULL, NULL when the organisation has no event.
--   Donor.usp_Donor_Manage (text of 010, header of 010):
--       13 = list date range (DefaultNumber.Thirteen): one row DateFrom = MIN(MemberSince), DateTo = MAX(MemberSince) (date) over exactly the
--           rows that ActionId 5 lists with no date or search filter (the active members of @OrgId, see "Membership" in 010); MemberSince is the
--           column of the list's join-date filter. NULL, NULL when the organisation has no such member. A member whose MemberSince is NULL is
--           listed without a date filter but never inside one (unchanged rule of ActionId 5).
--   Any other @ActionId is still raised with THROW 50001.
-- Indexes relied on: those of 013 (Donor.Event by OrgId) and of 010 (dbo.UserDetails, IX_Ref_DonorDetails_OrgId_DonorId); one aggregate
-- over the same rows as the list's count query, no new index.
-- Plan check (2026-11-25, SET STATISTICS IO ON, real data, organisation 1040): Event 10: Donor.Event 2 logical reads (2024-02-21 to
-- 2024-05-06); Donor 13: UserDetails 99, Ref_DonorDetails 7 (2000-12-12 to 2024-03-09), the same as the count query of ActionId 5. An
-- organisation without rows answers NULL, NULL. The 100,000-row check is waived by the owner for every Donor phase.
-- Depends on: 010, 013, 025 (and what they depend on). Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_ed.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

CREATE OR ALTER PROCEDURE Donor.usp_Event_Manage
    @ActionId       int,
    @OrgId          int,
    @UserId         int,
    @EventId        int            = NULL,
    @EventName      nvarchar(50)   = NULL,
    @Description    nvarchar(500)  = NULL,
    @StartDate      date           = NULL,
    @StartTime      time(0)        = NULL,
    @EndDate        date           = NULL,
    @EndTime        time(0)        = NULL,
    @Location       nvarchar(50)   = NULL,
    @IsFundRaising  bit            = 0,
    @TargetAmount   decimal(18, 2) = 0,
    @StatusId       tinyint        = NULL,
    @IsGlobalShare  bit            = 0,
    @Items          Donor.EventItemList READONLY,
    @EventImageId   int            = NULL,
    @FileName       varchar(100)   = NULL,
    @IncludeDeleted bit            = 0,
    @DateFrom       date           = NULL,
    @DateTo         date           = NULL,
    @PageNumber     int            = 1,
    @PageSize       int            = 10,
    @Search         nvarchar(100)  = NULL,
    @SortBy         varchar(50)    = NULL,
    @SortDescending bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Today date = CAST(GETDATE() AS date);
    DECLARE @Now datetime2(0) = SYSDATETIME();
    DECLARE @Outcome int, @ImageCount int, @Previous varchar(100);

    IF @ActionId IN (1, 2)   -- create, update
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF @ActionId = 2 AND NOT EXISTS (SELECT 1 FROM Donor.Event AS e WITH (UPDLOCK, HOLDLOCK)
                                             WHERE e.EventId = @EventId AND e.OrgId = @OrgId AND e.IsDeleted = 0)
                SET @Outcome = 2;
            ELSE IF EXISTS (SELECT 1 FROM Donor.Event AS e WITH (UPDLOCK, HOLDLOCK)
                            WHERE e.OrgId = @OrgId AND e.IsDeleted = 0 AND e.EventName = @EventName AND (@ActionId = 1 OR e.EventId <> @EventId))
                SET @Outcome = 3;
            ELSE IF EXISTS (SELECT 1 FROM @Items AS i GROUP BY i.ItemName HAVING COUNT(*) > 1)
                    OR (@ActionId = 1 AND EXISTS (SELECT 1 FROM @Items AS i WHERE i.ItemId IS NOT NULL))
                    OR (@ActionId = 2 AND EXISTS (SELECT 1 FROM @Items AS i WHERE i.ItemId IS NOT NULL
                                                  AND NOT EXISTS (SELECT 1 FROM Donor.EventItem AS t
                                                                  WHERE t.ItemId = i.ItemId AND t.EventId = @EventId AND t.IsDeleted = 0)))
                    OR (@ActionId = 2 AND EXISTS (SELECT 1 FROM @Items AS i WHERE i.ItemId IS NOT NULL GROUP BY i.ItemId HAVING COUNT(*) > 1))
                SET @Outcome = 5;
            ELSE IF @ActionId = 1
            BEGIN
                INSERT INTO Donor.Event (OrgId, EventName, Description, StartDate, StartTime, EndDate, EndTime, Location, IsFundRaising, TargetAmount,
                                         StatusId, IsGlobalShare, IsDeleted, CreatedOn, CreatedBy)
                VALUES (@OrgId, @EventName, @Description, @StartDate, @StartTime, @EndDate, @EndTime, @Location, @IsFundRaising,
                        CASE WHEN @IsFundRaising = 1 THEN @TargetAmount ELSE 0 END, @StatusId, @IsGlobalShare, 0, @Now, @UserId);

                SET @EventId = CAST(SCOPE_IDENTITY() AS int);

                INSERT INTO Donor.EventItem (EventId, ItemName, RequiredQuantity, Purpose, DateFrom, DateTo, IsActive, IsDeleted, CreatedOn, CreatedBy)
                SELECT @EventId, i.ItemName, i.RequiredQuantity, NULLIF(i.Purpose, N''), i.DateFrom, i.DateTo, i.IsActive, 0, @Now, @UserId
                FROM @Items AS i;

                SET @Outcome = 1;
            END
            ELSE
            BEGIN
                UPDATE Donor.Event
                SET EventName = @EventName, Description = @Description, StartDate = @StartDate, StartTime = @StartTime, EndDate = @EndDate,
                    EndTime = @EndTime, Location = @Location, IsFundRaising = @IsFundRaising,
                    TargetAmount = CASE WHEN @IsFundRaising = 1 THEN @TargetAmount ELSE 0 END, StatusId = @StatusId, IsGlobalShare = @IsGlobalShare,
                    UpdatedOn = @Now, UpdatedBy = @UserId
                WHERE EventId = @EventId;

                UPDATE t
                SET t.IsDeleted = 1, t.UpdatedOn = @Now, t.UpdatedBy = @UserId
                FROM Donor.EventItem AS t
                WHERE t.EventId = @EventId AND t.IsDeleted = 0
                  AND NOT EXISTS (SELECT 1 FROM @Items AS i WHERE i.ItemId = t.ItemId);

                UPDATE t
                SET t.ItemName = i.ItemName, t.RequiredQuantity = i.RequiredQuantity, t.Purpose = NULLIF(i.Purpose, N''), t.DateFrom = i.DateFrom,
                    t.DateTo = i.DateTo, t.IsActive = i.IsActive, t.UpdatedOn = @Now, t.UpdatedBy = @UserId
                FROM Donor.EventItem AS t
                INNER JOIN @Items AS i ON i.ItemId = t.ItemId
                WHERE t.EventId = @EventId;

                INSERT INTO Donor.EventItem (EventId, ItemName, RequiredQuantity, Purpose, DateFrom, DateTo, IsActive, IsDeleted, CreatedOn, CreatedBy)
                SELECT @EventId, i.ItemName, i.RequiredQuantity, NULLIF(i.Purpose, N''), i.DateFrom, i.DateTo, i.IsActive, 0, @Now, @UserId
                FROM @Items AS i
                WHERE i.ItemId IS NULL;

                SET @Outcome = 1;
            END

            COMMIT TRANSACTION;
            SELECT @Outcome AS Outcome, CASE WHEN @Outcome = 1 THEN @EventId ELSE 0 END AS EventId;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- delete (soft)
    BEGIN
        UPDATE Donor.Event
        SET IsDeleted = 1, DeletedOn = @Now, DeletedBy = @UserId
        WHERE EventId = @EventId AND OrgId = @OrgId AND IsDeleted = 0;

        SELECT CASE WHEN @@ROWCOUNT = 1 THEN 1 ELSE 2 END AS Outcome, @EventId AS EventId;
    END
    ELSE IF @ActionId = 4   -- get: the event, its items, its images
    BEGIN
        SELECT e.EventId, e.EventName, e.Description, CAST(e.StartDate AS datetime) AS StartDate, e.StartTime, CAST(e.EndDate AS datetime) AS EndDate,
               e.EndTime, e.Location, e.IsFundRaising, e.TargetAmount, CAST(e.StatusId AS int) AS StatusId,
               CAST(CASE WHEN e.StatusId = 2 AND e.EndDate < @Today THEN 3 ELSE e.StatusId END AS int) AS DisplayStatusId, e.IsGlobalShare,
               CAST(e.CreatedOn AS datetime) AS CreatedOn
        FROM Donor.Event AS e
        WHERE e.EventId = @EventId AND e.OrgId = @OrgId AND e.IsDeleted = 0;

        SELECT t.ItemId, t.ItemName, t.RequiredQuantity, t.Purpose, CAST(t.DateFrom AS datetime) AS DateFrom, CAST(t.DateTo AS datetime) AS DateTo, t.IsActive
        FROM Donor.EventItem AS t
        INNER JOIN Donor.Event AS e ON e.EventId = t.EventId
        WHERE t.EventId = @EventId AND t.IsDeleted = 0 AND e.OrgId = @OrgId AND e.IsDeleted = 0
        ORDER BY t.ItemId;

        SELECT m.EventImageId, CAST(m.SortOrder AS int) AS SortOrder
        FROM Donor.EventImage AS m
        INNER JOIN Donor.Event AS e ON e.EventId = m.EventId
        WHERE m.EventId = @EventId AND e.OrgId = @OrgId AND e.IsDeleted = 0
        ORDER BY m.SortOrder, m.EventImageId;
    END
    ELSE IF @ActionId = 5   -- list: one page, then the total count
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY(1, 1) NOT NULL PRIMARY KEY, EventId int NOT NULL, DisplayStatusId int NOT NULL);

        -- INSERT ... SELECT ... ORDER BY numbers the identity in the ORDER BY order, so RowNo keeps the page order.
        INSERT INTO @Page (EventId, DisplayStatusId)
        SELECT x.EventId, x.DisplayStatusId
        FROM
        (
            SELECT e.EventId, e.EventName, e.StartDate, CASE WHEN e.StatusId = 2 AND e.EndDate < @Today THEN 3 ELSE e.StatusId END AS DisplayStatusId
            FROM Donor.Event AS e
            WHERE e.OrgId = @OrgId AND e.IsDeleted = 0
              AND (@DateFrom IS NULL OR e.StartDate >= @DateFrom)
              AND (@DateTo IS NULL OR e.StartDate <= @DateTo)
              AND (@Search IS NULL OR e.EventName LIKE @Search + N'%')
        ) AS x
        WHERE (@StatusId IS NULL OR x.DisplayStatusId = @StatusId)
        ORDER BY CASE WHEN @SortBy = 'name' AND @SortDescending = 0 THEN x.EventName END ASC,
                 CASE WHEN @SortBy = 'name' AND @SortDescending = 1 THEN x.EventName END DESC,
                 CASE WHEN @SortBy = 'status' AND @SortDescending = 0 THEN x.DisplayStatusId END ASC,
                 CASE WHEN @SortBy = 'status' AND @SortDescending = 1 THEN x.DisplayStatusId END DESC,
                 CASE WHEN @SortBy = 'start' AND @SortDescending = 0 THEN x.StartDate END ASC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('name', 'status') AND NOT (@SortBy = 'start' AND @SortDescending = 0) THEN x.StartDate END DESC,
                 x.EventId DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        -- the counted donations of the page's events, read once (Q9: Raised and the distinct donors of the one counting rule)
        DECLARE @Raised TABLE (EventId int NOT NULL PRIMARY KEY, RaisedAmount decimal(18, 2) NOT NULL, DonorCount int NOT NULL);

        INSERT INTO @Raised (EventId, RaisedAmount, DonorCount)
        SELECT f.EventId, ISNULL(SUM(f.Amount), 0), COUNT(DISTINCT CASE WHEN f.DonorId > 0 THEN f.DonorId END)
        FROM Donor.fn_OrganizationDonation(@OrgId) AS f
        WHERE f.IsOrgDonation = 0 AND f.EventId IN (SELECT pg.EventId FROM @Page AS pg)
        GROUP BY f.EventId;

        SELECT e.EventId, e.EventName, CAST(e.StartDate AS datetime) AS StartDate, CAST(e.EndDate AS datetime) AS EndDate, e.Location, e.IsFundRaising,
               e.TargetAmount, pg.DisplayStatusId AS StatusId, ISNULL(ic.ItemCount, 0) AS ItemCount, ISNULL(mc.ImageCount, 0) AS ImageCount,
               ISNULL(r.RaisedAmount, 0) AS RaisedAmount, ISNULL(r.DonorCount, 0) AS DonorCount,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM Donor.EventItem AS a WHERE a.EventId = e.EventId AND a.IsDeleted = 0 AND a.IsActive = 1) THEN 1 ELSE 0 END AS bit) AS HasInKindItems,
               CAST(e.CreatedOn AS datetime) AS PostedOn
        FROM @Page AS pg
        INNER JOIN Donor.Event AS e ON e.EventId = pg.EventId
        LEFT JOIN @Raised AS r ON r.EventId = e.EventId
        OUTER APPLY (SELECT COUNT(*) AS ItemCount FROM Donor.EventItem AS t WHERE t.EventId = e.EventId AND t.IsDeleted = 0) AS ic
        OUTER APPLY (SELECT COUNT(*) AS ImageCount FROM Donor.EventImage AS m WHERE m.EventId = e.EventId) AS mc
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Donor.Event AS e
        WHERE e.OrgId = @OrgId AND e.IsDeleted = 0
          AND (@DateFrom IS NULL OR e.StartDate >= @DateFrom)
          AND (@DateTo IS NULL OR e.StartDate <= @DateTo)
          AND (@Search IS NULL OR e.EventName LIKE @Search + N'%')
          AND (@StatusId IS NULL OR CASE WHEN e.StatusId = 2 AND e.EndDate < @Today THEN 3 ELSE e.StatusId END = @StatusId)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- add image
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF NOT EXISTS (SELECT 1 FROM Donor.Event AS e WITH (UPDLOCK, HOLDLOCK) WHERE e.EventId = @EventId AND e.OrgId = @OrgId AND e.IsDeleted = 0)
                SET @Outcome = 2;
            ELSE
            BEGIN
                SELECT @ImageCount = COUNT(*) FROM Donor.EventImage AS m WITH (UPDLOCK, HOLDLOCK) WHERE m.EventId = @EventId;

                IF @ImageCount >= 5
                    SET @Outcome = 4;
                ELSE
                BEGIN
                    INSERT INTO Donor.EventImage (EventId, FileName, SortOrder, CreatedOn, CreatedBy)
                    SELECT @EventId, @FileName, ISNULL(MAX(m.SortOrder), 0) + 1, @Now, @UserId
                    FROM Donor.EventImage AS m
                    WHERE m.EventId = @EventId;

                    SET @EventImageId = CAST(SCOPE_IDENTITY() AS int);
                    SET @Outcome = 1;
                END
            END

            COMMIT TRANSACTION;
            SELECT @Outcome AS Outcome, @EventId AS EventId, CASE WHEN @Outcome = 1 THEN @EventImageId ELSE 0 END AS EventImageId;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 7   -- delete image
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @Previous = m.FileName
            FROM Donor.EventImage AS m WITH (UPDLOCK, HOLDLOCK)
            INNER JOIN Donor.Event AS e ON e.EventId = m.EventId
            WHERE m.EventImageId = @EventImageId AND m.EventId = @EventId AND e.OrgId = @OrgId AND e.IsDeleted = 0;

            IF @@ROWCOUNT = 0
                SET @Outcome = 2;
            ELSE
            BEGIN
                DELETE FROM Donor.EventImage WHERE EventImageId = @EventImageId;
                SET @Outcome = 1;
            END

            COMMIT TRANSACTION;
            SELECT @Outcome AS Outcome, @EventId AS EventId, CASE WHEN @Outcome = 1 THEN @Previous END AS FileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 8   -- image file name (download only)
        SELECT m.FileName
        FROM Donor.EventImage AS m
        INNER JOIN Donor.Event AS e ON e.EventId = m.EventId
        WHERE m.EventImageId = @EventImageId AND m.EventId = @EventId AND e.OrgId = @OrgId AND e.IsDeleted = 0;
    ELSE IF @ActionId = 9   -- event picker
        SELECT e.EventId, e.EventName, CAST(e.StartDate AS datetime) AS StartDate, CAST(e.EndDate AS datetime) AS EndDate,
               CAST(CASE WHEN e.StatusId = 2 AND e.EndDate < @Today THEN 3 ELSE e.StatusId END AS int) AS StatusId, e.IsDeleted
        FROM Donor.Event AS e
        WHERE e.OrgId = @OrgId AND e.IsFundRaising = 1 AND (e.IsDeleted = 0 OR @IncludeDeleted = 1)
        ORDER BY e.EventName, e.EventId;
    ELSE IF @ActionId = 10  -- list date range: the earliest and latest start date of the rows ActionId 5 lists with no filter
        SELECT CAST(MIN(e.StartDate) AS date) AS DateFrom, CAST(MAX(e.StartDate) AS date) AS DateTo
        FROM Donor.Event AS e
        WHERE e.OrgId = @OrgId AND e.IsDeleted = 0;
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Donor.usp_Donor_Manage
    @ActionId              int,
    @OrgId                 int,
    @UserId                int,
    @DonorId               int          = NULL,
    @RoleId                int          = NULL,
    @FirstName             varchar(50)  = NULL,
    @LastName              varchar(50)  = NULL,
    @Email                 varchar(50)  = NULL,
    @Gender                int          = NULL,
    @HomeNumber            varchar(10)  = NULL,
    @WorkNumber            varchar(10)  = NULL,
    @PhoneNumber           varchar(10)  = NULL,
    @DateOfBirth           date         = NULL,
    @PhysicalAddress1      varchar(100) = NULL,
    @PhysicalAddress2      varchar(100) = NULL,
    @PhysicalCity          varchar(50)  = NULL,
    @PhysicalState         int          = NULL,
    @PhysicalZipCode       varchar(10)  = NULL,
    @PhysicalCountry       int          = NULL,
    @SameAsPhysicalAddress bit          = 0,
    @MailingAddress1       varchar(100) = NULL,
    @MailingAddress2       varchar(100) = NULL,
    @MailingCity           varchar(50)  = NULL,
    @MailingState          int          = NULL,
    @MailingZipCode        varchar(10)  = NULL,
    @MailingCountry        int          = NULL,
    @EducationLevel        varchar(250) = NULL,
    @CollegeAttended       varchar(250) = NULL,
    @HighSchoolAttended    varchar(250) = NULL,
    @Occupation            varchar(250) = NULL,
    @Interests             varchar(250) = NULL,
    @Password              nvarchar(50) = NULL,
    @Image                 varchar(250) = NULL,
    @GroupId               int          = NULL,
    @DateFrom              date         = NULL,
    @DateTo                date         = NULL,
    @AccessList            Donor.DonorAccessList READONLY,
    @PageNumber            int          = 1,
    @PageSize              int          = 10,
    @Search                varchar(100) = NULL,
    @SortBy                varchar(50)  = NULL,
    @SortDescending        bit          = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @GivenPassword nvarchar(50);
    SET @GivenPassword = @Password;
    DECLARE @Outcome int, @AccountId int, @AccountOrgId int, @AccountDeleted bit, @RefId int, @RefDeleted bit, @PasswordEncrypted varbinary(512),
            @MemberRoleId int, @MemberIsHome bit, @MemberRoleChanged bit, @Previous varchar(250), @RowsAffected int;
    DECLARE @LookupInvalid bit =
        CASE WHEN (@PhysicalState IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.States_Full AS s WHERE s.ID = @PhysicalState AND s.IsState = 1))
                  OR (@PhysicalCountry IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Countries AS c WHERE c.ID = @PhysicalCountry AND c.IsEnabled = 1))
                  OR (ISNULL(@SameAsPhysicalAddress, 0) = 0 AND @MailingState IS NOT NULL
                      AND NOT EXISTS (SELECT 1 FROM dbo.States_Full AS s WHERE s.ID = @MailingState AND s.IsState = 1))
                  OR (ISNULL(@SameAsPhysicalAddress, 0) = 0 AND @MailingCountry IS NOT NULL
                      AND NOT EXISTS (SELECT 1 FROM dbo.Countries AS c WHERE c.ID = @MailingCountry AND c.IsEnabled = 1))
             THEN 1 ELSE 0 END;

    -- the member the action targets (role 2 or 3, membership and account not deleted)
    IF @DonorId IS NOT NULL
        SELECT @MemberRoleId = m.RoleId, @MemberIsHome = m.IsHome, @MemberRoleChanged = m.IsDMSRoleChanged
        FROM Donor.fn_OrganizationMember(@OrgId) AS m
        WHERE m.UserId = @DonorId AND m.IsDeleted = 0 AND m.IsAccountDeleted = 0 AND m.RoleId IN (2, 3);

    IF @ActionId = 1        -- create
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF @LookupInvalid = 1
                SET @Outcome = 12;
            ELSE
            BEGIN
                SELECT TOP (1) @AccountId = u.UserId, @AccountOrgId = u.OrgId, @AccountDeleted = CASE WHEN u.IsDeleted = 1 THEN 1 ELSE 0 END
                FROM dbo.UserDetails AS u WITH (UPDLOCK, HOLDLOCK)
                WHERE u.Email = @Email
                ORDER BY CASE WHEN u.IsDeleted = 1 THEN 1 ELSE 0 END, u.UserId;

                IF @AccountId IS NULL
                BEGIN
                    EXEC dbo.usp_Password_Encrypt @Password = @GivenPassword, @PasswordEncrypted = @PasswordEncrypted OUTPUT;

                    INSERT INTO dbo.UserDetails (OrgId, MasterUserId, FirstName, LastName, Gender, Email, PasswordEncrypted, PhoneNumber, DOB, DMSRoleId, IsDMSAccess,
                                                 CreatedDate, CreatedBy, SharedBy, SharedOn, Sharedthrough, PhysicalAddress1, PhysicalAddress2, PhysicalCity,
                                                 PhysicalZipCode, PhysicalState, PhysicalCountry, SameasPhysicalAddress, MailingAddress1, MailingAddress2,
                                                 MailingCity, MailingZipCode, MailingState, MailingCountry, IsCreated, IsDeleted, Issubscribed,
                                                 IsLastInsertedRow, IsOptionCUser, IsPublicUserSignUp, IsDMSRoleChanged, HomeNumber, WorkNumber,
                                                 EducationLevel, CollegeAttended, HighSchoolAttended, Occupation, Interests)
                    VALUES (@OrgId, 1, @FirstName, @LastName, @Gender, @Email, @PasswordEncrypted, @PhoneNumber, @DateOfBirth, 3, 1,
                            GETDATE(), @UserId, 0, GETDATE(), 5, @PhysicalAddress1, @PhysicalAddress2, @PhysicalCity,
                            @PhysicalZipCode, @PhysicalState, @PhysicalCountry, ISNULL(@SameAsPhysicalAddress, 0),
                            CASE WHEN @SameAsPhysicalAddress = 1 THEN @PhysicalAddress1 ELSE @MailingAddress1 END,
                            CASE WHEN @SameAsPhysicalAddress = 1 THEN @PhysicalAddress2 ELSE @MailingAddress2 END,
                            CASE WHEN @SameAsPhysicalAddress = 1 THEN @PhysicalCity ELSE @MailingCity END,
                            CASE WHEN @SameAsPhysicalAddress = 1 THEN @PhysicalZipCode ELSE @MailingZipCode END,
                            CASE WHEN @SameAsPhysicalAddress = 1 THEN @PhysicalState ELSE @MailingState END,
                            CASE WHEN @SameAsPhysicalAddress = 1 THEN @PhysicalCountry ELSE @MailingCountry END,
                            2, 0, 1, 0, 0, 0, 0, @HomeNumber, @WorkNumber, @EducationLevel, @CollegeAttended, @HighSchoolAttended, @Occupation, @Interests);

                    SET @AccountId = CAST(SCOPE_IDENTITY() AS int);
                    SET @Outcome = 1;
                END
                ELSE IF @AccountOrgId = @OrgId AND @AccountDeleted = 1
                BEGIN
                    UPDATE dbo.UserDetails SET IsDeleted = 0, ModifiedDate = GETDATE() WHERE UserId = @AccountId;
                    SET @Outcome = 6;
                END
                ELSE IF @AccountOrgId = @OrgId
                    SET @Outcome = 4;
                ELSE IF @AccountDeleted = 1
                    SET @Outcome = 11;
                ELSE
                BEGIN
                    SELECT TOP (1) @RefId = r.Ref_DonorId, @RefDeleted = CASE WHEN r.IsDeleted = 1 THEN 1 ELSE 0 END
                    FROM Donor.Ref_DonorDetails AS r WITH (UPDLOCK, HOLDLOCK)
                    WHERE r.DonorId = @AccountId AND r.OrgId = @OrgId
                    ORDER BY CASE WHEN r.IsDeleted = 1 THEN 1 ELSE 0 END, r.Ref_DonorId;

                    IF @RefId IS NULL
                    BEGIN
                        INSERT INTO Donor.Ref_DonorDetails (DonorId, OrgId, InvitedBy, InvitedOn, IsDeleted, Createdby, IsLastInsertedRow, Isaccepted,
                                                            Issubscribed, JoinedOn, DMSRoleId, IsDMSAccess, IsOptionCUser, OptionCUserId, IsDMSRoleChanged)
                        VALUES (@AccountId, @OrgId, @UserId, GETDATE(), 0, @UserId, 0, 1, 1, GETDATE(), 3, 1, 0, 0, 0);
                        SET @Outcome = 5;
                    END
                    ELSE IF @RefDeleted = 1
                    BEGIN
                        UPDATE Donor.Ref_DonorDetails SET IsDeleted = 0 WHERE Ref_DonorId = @RefId;
                        SET @Outcome = 6;
                    END
                    ELSE
                        SET @Outcome = 4;
                END
            END

            COMMIT TRANSACTION;
            SELECT @Outcome AS Outcome, CASE WHEN @Outcome IN (1, 5, 6) THEN @AccountId ELSE 0 END AS UserId;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- update
    BEGIN
        IF @MemberRoleId IS NULL
            SET @Outcome = 2;
        ELSE IF @LookupInvalid = 1
            SET @Outcome = 12;
        ELSE
        BEGIN
            UPDATE dbo.UserDetails
            SET FirstName = @FirstName, LastName = @LastName, Gender = @Gender, PhoneNumber = @PhoneNumber, HomeNumber = @HomeNumber, WorkNumber = @WorkNumber,
                DOB = @DateOfBirth, PhysicalAddress1 = @PhysicalAddress1, PhysicalAddress2 = @PhysicalAddress2, PhysicalCity = @PhysicalCity,
                PhysicalState = @PhysicalState, PhysicalZipCode = @PhysicalZipCode, PhysicalCountry = @PhysicalCountry,
                SameasPhysicalAddress = ISNULL(@SameAsPhysicalAddress, 0),
                MailingAddress1 = CASE WHEN @SameAsPhysicalAddress = 1 THEN @PhysicalAddress1 ELSE @MailingAddress1 END,
                MailingAddress2 = CASE WHEN @SameAsPhysicalAddress = 1 THEN @PhysicalAddress2 ELSE @MailingAddress2 END,
                MailingCity = CASE WHEN @SameAsPhysicalAddress = 1 THEN @PhysicalCity ELSE @MailingCity END,
                MailingState = CASE WHEN @SameAsPhysicalAddress = 1 THEN @PhysicalState ELSE @MailingState END,
                MailingZipCode = CASE WHEN @SameAsPhysicalAddress = 1 THEN @PhysicalZipCode ELSE @MailingZipCode END,
                MailingCountry = CASE WHEN @SameAsPhysicalAddress = 1 THEN @PhysicalCountry ELSE @MailingCountry END,
                EducationLevel = @EducationLevel, CollegeAttended = @CollegeAttended, HighSchoolAttended = @HighSchoolAttended,
                Occupation = @Occupation, Interests = @Interests, ModifiedDate = GETDATE()
            WHERE UserId = @DonorId;

            SET @Outcome = 1;
        END

        SELECT @Outcome AS Outcome, ISNULL(@DonorId, 0) AS UserId;
    END
    ELSE IF @ActionId = 3   -- delete
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF @MemberRoleId IS NULL
                SET @Outcome = 2;
            ELSE IF @MemberRoleId <> 3
                SET @Outcome = 7;
            ELSE
            BEGIN
                IF @MemberIsHome = 1
                    UPDATE dbo.UserDetails SET IsDeleted = 1, ModifiedDate = GETDATE() WHERE UserId = @DonorId AND OrgId = @OrgId;

                UPDATE Donor.Ref_DonorDetails SET IsDeleted = 1 WHERE DonorId = @DonorId AND OrgId = @OrgId AND (IsDeleted = 0 OR IsDeleted IS NULL);
                SET @Outcome = 1;
            END

            COMMIT TRANSACTION;
            SELECT @Outcome AS Outcome, ISNULL(@DonorId, 0) AS UserId;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 4   -- get
    BEGIN
        SELECT p.UserId, p.FirstName, p.LastName, p.Email, p.Gender, p.HomeNumber, p.WorkNumber, p.PhoneNumber, p.DateOfBirth, p.HasPhoto, p.FileName,
               p.PhysicalAddress1, p.PhysicalAddress2, p.PhysicalCity, p.PhysicalState, p.PhysicalStateName, p.PhysicalZipCode, p.PhysicalCountry,
               p.PhysicalCountryName, p.SameAsPhysicalAddress, p.MailingAddress1, p.MailingAddress2, p.MailingCity, p.MailingState, p.MailingStateName,
               p.MailingZipCode, p.MailingCountry, p.MailingCountryName, p.EducationLevel, p.CollegeAttended, p.HighSchoolAttended, p.Occupation,
               p.Interests, p.ReferredBy, p.ReferredOn, p.ReferredThrough, p.JoinedOn
        FROM Donor.fn_DonorProfile(@DonorId) AS p
        WHERE @MemberRoleId IS NOT NULL;
    END
    ELSE IF @ActionId = 5   -- list: one page, then the total count
    BEGIN
        DECLARE @DateToExclusive date = DATEADD(DAY, 1, @DateTo);

        SELECT u.UserId, u.FirstName, ISNULL(u.LastName, '') AS LastName, NULLIF(u.Gender, 0) AS Gender, u.Email, ISNULL(u.PhoneNumber, '') AS PhoneNumber,
               m.RoleId, m.IsDMSRoleChanged AS IsDmsRoleChanged, m.MemberSince AS JoinedDate,
               CAST(CASE WHEN ISNULL(u.Image, '') = '' THEN 0 ELSE 1 END AS bit) AS HasPhoto
        FROM Donor.fn_OrganizationMember(@OrgId) AS m
        INNER JOIN dbo.UserDetails AS u ON u.UserId = m.UserId
        WHERE m.IsDeleted = 0 AND m.IsAccountDeleted = 0 AND m.IsDMSAccess = 1 AND m.RoleId IN (2, 3)
          AND (@DateFrom IS NULL OR m.MemberSince >= @DateFrom)
          AND (@DateTo IS NULL OR m.MemberSince < @DateToExclusive)
          AND (@Search IS NULL OR u.FirstName LIKE @Search + '%' OR u.LastName LIKE @Search + '%' OR u.Email LIKE @Search + '%' OR u.PhoneNumber LIKE @Search + '%')
        ORDER BY CASE WHEN @SortBy = 'email' AND @SortDescending = 0 THEN u.Email END ASC,
                 CASE WHEN @SortBy = 'email' AND @SortDescending = 1 THEN u.Email END DESC,
                 CASE WHEN @SortBy = 'joined' AND @SortDescending = 0 THEN m.MemberSince END ASC,
                 CASE WHEN @SortBy = 'joined' AND @SortDescending = 1 THEN m.MemberSince END DESC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('email', 'joined') AND @SortDescending = 0 THEN u.LastName END ASC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('email', 'joined') AND @SortDescending = 0 THEN u.FirstName END ASC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('email', 'joined') AND @SortDescending = 1 THEN u.LastName END DESC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('email', 'joined') AND @SortDescending = 1 THEN u.FirstName END DESC,
                 u.UserId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Donor.fn_OrganizationMember(@OrgId) AS m
        INNER JOIN dbo.UserDetails AS u ON u.UserId = m.UserId
        WHERE m.IsDeleted = 0 AND m.IsAccountDeleted = 0 AND m.IsDMSAccess = 1 AND m.RoleId IN (2, 3)
          AND (@DateFrom IS NULL OR m.MemberSince >= @DateFrom)
          AND (@DateTo IS NULL OR m.MemberSince < @DateToExclusive)
          AND (@Search IS NULL OR u.FirstName LIKE @Search + '%' OR u.LastName LIKE @Search + '%' OR u.Email LIKE @Search + '%' OR u.PhoneNumber LIKE @Search + '%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- change role
    BEGIN
        IF @MemberRoleId IS NULL
            SET @Outcome = 2;
        ELSE IF @RoleId = 2 AND @MemberRoleId <> 3
            SET @Outcome = 8;
        ELSE IF @RoleId = 3 AND @DonorId = @UserId
            SET @Outcome = 10;
        ELSE IF @RoleId = 3 AND (@MemberRoleId <> 2 OR @MemberRoleChanged = 0)
            SET @Outcome = 9;
        ELSE IF @RoleId NOT IN (2, 3)
            SET @Outcome = 8;
        ELSE
        BEGIN
            IF @MemberIsHome = 1
                UPDATE dbo.UserDetails SET DMSRoleId = @RoleId, IsDMSRoleChanged = 1, ModifiedDate = GETDATE() WHERE UserId = @DonorId AND OrgId = @OrgId;
            ELSE
                UPDATE Donor.Ref_DonorDetails SET DMSRoleId = @RoleId, IsDMSRoleChanged = 1
                WHERE DonorId = @DonorId AND OrgId = @OrgId AND (IsDeleted = 0 OR IsDeleted IS NULL);

            SET @Outcome = 1;
        END

        SELECT @Outcome AS Outcome, ISNULL(@DonorId, 0) AS UserId;
    END
    ELSE IF @ActionId = 7   -- rights list: one page, then the total count
    BEGIN
        SELECT u.UserId, CONCAT(ISNULL(u.LastName, ''), ', ', u.FirstName) AS Name, u.Email, m.IsDMSAccess AS IsDmsAccess
        FROM Donor.fn_OrganizationMember(@OrgId) AS m
        INNER JOIN dbo.UserDetails AS u ON u.UserId = m.UserId
        WHERE m.IsDeleted = 0 AND m.IsAccountDeleted = 0 AND m.RoleId = 3 AND m.SignedInOn IS NOT NULL
          AND (@Search IS NULL OR u.FirstName LIKE @Search + '%' OR u.LastName LIKE @Search + '%' OR u.Email LIKE @Search + '%')
        ORDER BY CASE WHEN @SortBy = 'email' AND @SortDescending = 0 THEN u.Email END ASC,
                 CASE WHEN @SortBy = 'email' AND @SortDescending = 1 THEN u.Email END DESC,
                 CASE WHEN ISNULL(@SortBy, '') <> 'email' AND @SortDescending = 0 THEN u.LastName END ASC,
                 CASE WHEN ISNULL(@SortBy, '') <> 'email' AND @SortDescending = 0 THEN u.FirstName END ASC,
                 CASE WHEN ISNULL(@SortBy, '') <> 'email' AND @SortDescending = 1 THEN u.LastName END DESC,
                 CASE WHEN ISNULL(@SortBy, '') <> 'email' AND @SortDescending = 1 THEN u.FirstName END DESC,
                 u.UserId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Donor.fn_OrganizationMember(@OrgId) AS m
        INNER JOIN dbo.UserDetails AS u ON u.UserId = m.UserId
        WHERE m.IsDeleted = 0 AND m.IsAccountDeleted = 0 AND m.RoleId = 3 AND m.SignedInOn IS NOT NULL
          AND (@Search IS NULL OR u.FirstName LIKE @Search + '%' OR u.LastName LIKE @Search + '%' OR u.Email LIKE @Search + '%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 8   -- save rights
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            DECLARE @Target TABLE (UserId int NOT NULL PRIMARY KEY, IsHome bit NOT NULL, IsDMSAccess bit NOT NULL);

            INSERT INTO @Target (UserId, IsHome, IsDMSAccess)
            SELECT m.UserId, m.IsHome, a.IsDMSAccess
            FROM @AccessList AS a
            INNER JOIN Donor.fn_OrganizationMember(@OrgId) AS m ON m.UserId = a.UserId
            WHERE m.IsDeleted = 0 AND m.IsAccountDeleted = 0 AND m.RoleId = 3;

            UPDATE u SET u.IsDMSAccess = t.IsDMSAccess, u.ModifiedDate = GETDATE()
            FROM dbo.UserDetails AS u
            INNER JOIN @Target AS t ON t.UserId = u.UserId AND t.IsHome = 1;
            SET @RowsAffected = @@ROWCOUNT;

            UPDATE r SET r.IsDMSAccess = t.IsDMSAccess
            FROM Donor.Ref_DonorDetails AS r
            INNER JOIN @Target AS t ON t.UserId = r.DonorId AND t.IsHome = 0
            WHERE r.OrgId = @OrgId AND (r.IsDeleted = 0 OR r.IsDeleted IS NULL);

            COMMIT TRANSACTION;
            SELECT 1 AS Outcome, (SELECT COUNT(*) FROM @Target) AS RowsAffected;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 9   -- group list: one page, then the total count
    BEGIN
        SELECT g.GroupId, g.GroupName, CAST(ISNULL(g.IsFamilyGroup, 0) AS bit) AS IsFamilyGroup, g.CreatedDate, ISNULL(g.Purpose, '') AS Purpose,
               (SELECT COUNT(*) FROM Donor.DonorGroupMembers AS gm
                WHERE gm.GroupId = g.GroupId AND gm.StatusId = 2 AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL)) AS ActiveMemberCount
        FROM Donor.GroupsDetails AS g
        WHERE g.OrgId = @OrgId AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL) AND (g.IsOptionCGroup = 0 OR g.IsOptionCGroup IS NULL)
          AND (@Search IS NULL OR g.GroupName LIKE @Search + '%')
        ORDER BY CASE WHEN @SortBy = 'created' AND @SortDescending = 0 THEN g.CreatedDate END ASC,
                 CASE WHEN @SortBy = 'created' AND @SortDescending = 1 THEN g.CreatedDate END DESC,
                 CASE WHEN ISNULL(@SortBy, '') <> 'created' AND @SortDescending = 0 THEN g.GroupName END ASC,
                 CASE WHEN ISNULL(@SortBy, '') <> 'created' AND @SortDescending = 1 THEN g.GroupName END DESC,
                 g.GroupId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Donor.GroupsDetails AS g
        WHERE g.OrgId = @OrgId AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL) AND (g.IsOptionCGroup = 0 OR g.IsOptionCGroup IS NULL)
          AND (@Search IS NULL OR g.GroupName LIKE @Search + '%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 10  -- group members
    BEGIN
        DECLARE @Found bit = CASE WHEN EXISTS (SELECT 1 FROM Donor.GroupsDetails AS g
                                               WHERE g.GroupId = @GroupId AND g.OrgId = @OrgId AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL)) THEN 1 ELSE 0 END;

        SELECT @Found AS Found;

        SELECT CASE WHEN u.UserId IS NULL THEN '' ELSE CONCAT(ISNULL(u.LastName, ''), ', ', u.FirstName) END AS Name,
               ISNULL(u.Email, ISNULL(gm.Email, '')) AS Email,
               CASE gm.StatusId WHEN 1 THEN 'Invited' WHEN 2 THEN 'Joined' WHEN 3 THEN 'Rejected' WHEN 4 THEN 'Exited' ELSE '' END AS StatusName,
               gm.AcceptedDate AS JoinedOn, CAST(ISNULL(gm.IsGroupAdmin, 0) AS bit) AS IsGroupAdmin
        FROM Donor.DonorGroupMembers AS gm
        LEFT JOIN dbo.UserDetails AS u ON u.UserId = gm.DonorId AND gm.DonorId > 0
        WHERE @Found = 1 AND gm.GroupId = @GroupId AND gm.StatusId <> 5 AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL)
        ORDER BY CASE WHEN gm.IsGroupAdmin = 1 THEN 0 ELSE 1 END, u.LastName, u.FirstName, gm.GMemberId;
    END
    ELSE IF @ActionId = 11  -- set photo
    BEGIN
        IF @MemberRoleId IS NULL
            SET @Outcome = 2;
        ELSE
        BEGIN
            SELECT @Previous = NULLIF(u.Image, '') FROM dbo.UserDetails AS u WHERE u.UserId = @DonorId;
            UPDATE dbo.UserDetails SET Image = @Image, ModifiedDate = GETDATE() WHERE UserId = @DonorId;
            SET @Outcome = 1;
        END

        SELECT @Outcome AS Outcome, ISNULL(@DonorId, 0) AS UserId, CASE WHEN @Outcome = 1 THEN @Previous END AS PreviousFileName;
    END
    ELSE IF @ActionId = 12  -- set password
    BEGIN
        IF @MemberRoleId IS NULL
            SET @Outcome = 2;
        ELSE IF @MemberRoleId <> 3
            SET @Outcome = 7;
        ELSE
        BEGIN
            EXEC dbo.usp_Password_Encrypt @Password = @GivenPassword, @PasswordEncrypted = @PasswordEncrypted OUTPUT;
            UPDATE dbo.UserDetails SET PasswordEncrypted = @PasswordEncrypted, ModifiedDate = GETDATE() WHERE UserId = @DonorId;
            SET @Outcome = 1;
        END

        SELECT @Outcome AS Outcome, ISNULL(@DonorId, 0) AS UserId;
    END
    ELSE IF @ActionId = 13  -- list date range: the earliest and latest MemberSince of the rows ActionId 5 lists with no filter
    BEGIN
        SELECT CAST(MIN(m.MemberSince) AS date) AS DateFrom, CAST(MAX(m.MemberSince) AS date) AS DateTo
        FROM Donor.fn_OrganizationMember(@OrgId) AS m
        INNER JOIN dbo.UserDetails AS u ON u.UserId = m.UserId
        WHERE m.IsDeleted = 0 AND m.IsAccountDeleted = 0 AND m.IsDMSAccess = 1 AND m.RoleId IN (2, 3);
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
