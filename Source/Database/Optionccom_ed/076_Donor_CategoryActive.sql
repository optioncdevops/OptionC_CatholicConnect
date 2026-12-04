-- Charitable Organization Donation: Status and Delete are separate (owner review 2026-12-02). 072 used the legacy soft-delete flag IsDeleted as
-- the status; now a category has its own status column IsActive and Delete is the legacy soft delete again. An Inactive category is still listed
-- and can be renamed (Edit), activated again or deleted; a deleted category is gone from the page. Only Active categories are offered in the
-- pickers and accepted for a new donation (In-Hand and Giving); reports, histories and the donation lists keep showing the names of Inactive and
-- deleted categories (their joins are unchanged).
--
-- Rows: IsDeleted 1 rows (deleted in the legacy app, or deactivated through 072 on dev) stay deleted; every row gets IsActive 1.
--
-- Outcome codes (column Outcome, the Application enum DonationOutcome): 1 done, 2 not found, 3 name in use.
--
-- Objects:
--   Donor.OrgDonationPurposeCategory.IsActive bit NOT NULL, DF_OrgDonationPurposeCategory_IsActive DEFAULT 1 (added once).
--   Donor.usp_Category_Manage version 4 (text of 072), @ActionId in ascending order with no gaps:
--       1 = create (DefaultNumber.One): IsActive 1; 3 when a not-deleted category (Active or Inactive) of the organisation or the global one has the name.
--       2 = update (DefaultNumber.Two): the organisation's own not-deleted row, Active or Inactive (Edit of an Inactive category); 2 otherwise; 3 as 1.
--       3 = delete (DefaultNumber.Three): IsDeleted 1 of the organisation's own not-deleted row (the legacy soft delete; 072 used it as Deactivate);
--           2 otherwise.
--       4 = get (DefaultNumber.Four): a not-deleted row of the organisation or the global one, with IsActive.
--       5 = list (DefaultNumber.Five): every not-deleted row of the organisation and the global one; columns CategoryId, CategoryName, IsActive,
--           IsGlobal; contains-search on the name, sort name with CategoryId as tie-breaker, page and total count (second result set).
--       6 = picker (DefaultNumber.Six): not-deleted and Active rows.
--       7 = change status (DefaultNumber.Seven): IsActive = @IsActive of the organisation's own not-deleted row; 2 otherwise (the global row,
--           another organisation's, unknown or deleted). 072 defined 7 as Activate the day before; it was never committed or released, so it is
--           redefined here for both directions. Names are unique among the not-deleted rows, so an Activate needs no name check.
--       Any other @ActionId is raised with THROW 50001.
--   Donor.usp_InHand_Manage (text of 051): the category of an organisation donation must be Active.
--   Donor.usp_Giving_Manage (text of 057): the category of an organisation gift must be Active, and its category picker lists Active rows only.
-- Indexes relied on: IX_OrgDonationPurposeCategory_OrgId_IsDeleted (014, 051) for 5 and 6; the primary key for 2, 3 and 7.
-- Plan check: the list reads OrgId IN (@OrgId, -1), a few dozen rows per organisation; the 100,000-row check is waived by the owner.
-- Depends on: 014, 015, 020, 021, 051, 056, 057, 072. Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_ed.

SET NOCOUNT ON;
GO

IF COL_LENGTH('Donor.OrgDonationPurposeCategory', 'IsActive') IS NULL
    ALTER TABLE Donor.OrgDonationPurposeCategory
        ADD IsActive bit NOT NULL CONSTRAINT DF_OrgDonationPurposeCategory_IsActive DEFAULT (1);
GO

CREATE OR ALTER PROCEDURE Donor.usp_Category_Manage
    @ActionId       int,
    @OrgId          int,
    @UserId         int,
    @CategoryId     int           = NULL,
    @CategoryName   nvarchar(100) = NULL,
    @IsActive       bit           = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         varchar(50)   = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Pattern nvarchar(210) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL
                                          ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    DECLARE @Outcome int;
    DECLARE @GlobalOrgId int = -1;

    IF @ActionId IN (1, 2)   -- create, update (Active or Inactive row)
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF @ActionId = 2 AND NOT EXISTS (SELECT 1 FROM Donor.OrgDonationPurposeCategory AS c WITH (UPDLOCK, HOLDLOCK)
                                             WHERE c.CategoryId = @CategoryId AND c.OrgId = @OrgId AND (c.IsDeleted = 0 OR c.IsDeleted IS NULL))
                SET @Outcome = 2;
            ELSE IF EXISTS (SELECT 1 FROM Donor.OrgDonationPurposeCategory AS c WITH (UPDLOCK, HOLDLOCK)
                            WHERE c.OrgId IN (@OrgId, @GlobalOrgId) AND (c.IsDeleted = 0 OR c.IsDeleted IS NULL) AND c.CategoryName = @CategoryName
                              AND (@ActionId = 1 OR c.CategoryId <> @CategoryId))
                SET @Outcome = 3;
            ELSE IF @ActionId = 1
            BEGIN
                INSERT INTO Donor.OrgDonationPurposeCategory (CategoryName, OrgId, IsDeleted, IsActive, CreatedOn)
                VALUES (@CategoryName, @OrgId, 0, 1, GETDATE());

                SET @CategoryId = CAST(SCOPE_IDENTITY() AS int);
                SET @Outcome = 1;
            END
            ELSE
            BEGIN
                UPDATE Donor.OrgDonationPurposeCategory SET CategoryName = @CategoryName, LastUpdatedOn = GETDATE() WHERE CategoryId = @CategoryId;
                SET @Outcome = 1;
            END

            COMMIT TRANSACTION;
            SELECT @Outcome AS Outcome, CASE WHEN @Outcome = 1 THEN @CategoryId ELSE 0 END AS CategoryId;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- delete (soft; own not-deleted row only)
    BEGIN
        UPDATE Donor.OrgDonationPurposeCategory
        SET IsDeleted = 1, LastUpdatedOn = GETDATE()
        WHERE CategoryId = @CategoryId AND OrgId = @OrgId AND (IsDeleted = 0 OR IsDeleted IS NULL);

        SELECT CASE WHEN @@ROWCOUNT = 1 THEN 1 ELSE 2 END AS Outcome, @CategoryId AS CategoryId;
    END
    ELSE IF @ActionId = 4   -- get
        SELECT c.CategoryId, c.CategoryName, c.IsActive,
               CAST(CASE WHEN c.OrgId = @GlobalOrgId THEN 1 ELSE 0 END AS bit) AS IsGlobal
        FROM Donor.OrgDonationPurposeCategory AS c
        WHERE c.CategoryId = @CategoryId AND c.OrgId IN (@OrgId, @GlobalOrgId) AND (c.IsDeleted = 0 OR c.IsDeleted IS NULL);
    ELSE IF @ActionId = 5   -- list: every not-deleted row with its status, one page, then the total count
    BEGIN
        SELECT c.CategoryId, c.CategoryName, c.IsActive,
               CAST(CASE WHEN c.OrgId = @GlobalOrgId THEN 1 ELSE 0 END AS bit) AS IsGlobal
        FROM Donor.OrgDonationPurposeCategory AS c
        WHERE c.OrgId IN (@OrgId, @GlobalOrgId) AND (c.IsDeleted = 0 OR c.IsDeleted IS NULL)
          AND (@Pattern IS NULL OR c.CategoryName LIKE @Pattern)
        ORDER BY CASE WHEN @SortDescending = 0 THEN c.CategoryName END ASC,
                 CASE WHEN @SortDescending = 1 THEN c.CategoryName END DESC,
                 c.CategoryId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Donor.OrgDonationPurposeCategory AS c
        WHERE c.OrgId IN (@OrgId, @GlobalOrgId) AND (c.IsDeleted = 0 OR c.IsDeleted IS NULL)
          AND (@Pattern IS NULL OR c.CategoryName LIKE @Pattern)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- picker: Active rows only
        SELECT c.CategoryId, c.CategoryName, CAST(CASE WHEN c.OrgId = @GlobalOrgId THEN 1 ELSE 0 END AS bit) AS IsGlobal
        FROM Donor.OrgDonationPurposeCategory AS c
        WHERE c.OrgId IN (@OrgId, @GlobalOrgId) AND (c.IsDeleted = 0 OR c.IsDeleted IS NULL) AND c.IsActive = 1
        ORDER BY c.CategoryName, c.CategoryId;
    ELSE IF @ActionId = 7   -- change status (own not-deleted row only)
    BEGIN
        UPDATE Donor.OrgDonationPurposeCategory
        SET IsActive = @IsActive, LastUpdatedOn = GETDATE()
        WHERE CategoryId = @CategoryId AND OrgId = @OrgId AND (IsDeleted = 0 OR IsDeleted IS NULL) AND @IsActive IS NOT NULL;

        SELECT CASE WHEN @@ROWCOUNT = 1 THEN 1 ELSE 2 END AS Outcome, @CategoryId AS CategoryId;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END

GO

CREATE OR ALTER PROCEDURE Donor.usp_InHand_Manage
    @ActionId      int,
    @OrgId         int,
    @UserId        int,
    @IsNewDonor    bit            = 0,
    @DonorId       int            = NULL,
    @FirstName     varchar(50)    = NULL,
    @LastName      varchar(50)    = NULL,
    @Email         varchar(50)    = NULL,
    @PhoneNumber   varchar(10)    = NULL,
    @DonorTypeId   int            = NULL,
    @GroupId       int            = NULL,
    @IsOrgDonation bit            = 0,
    @EventId       int            = NULL,
    @CategoryId    int            = NULL,
    @DonationType  int            = NULL,
    @Amount        decimal(18, 2) = NULL,
    @GiftType      nvarchar(100)  = NULL,
    @GiftQuantity  int            = NULL,
    @Lines         Donor.InKindLineList READONLY,
    @ChequeNumber  varchar(30)    = NULL,
    @AccountNumber varchar(30)    = NULL,
    @ChequeDate    date           = NULL,
    @Description   nvarchar(1000) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Outcome int = 1, @AccountId int, @AccountOrgId int, @AccountDeleted bit, @RefId int, @RefDeleted bit, @InHandId int,
            @IsInkindEvent bit = 0, @HasOfferedItems bit = 0, @Now datetime = GETDATE();

    IF @ActionId = 1        -- create
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            -- a. the donor
            IF @IsNewDonor = 1
            BEGIN
                SELECT TOP (1) @AccountId = u.UserId, @AccountOrgId = u.OrgId, @AccountDeleted = CASE WHEN u.IsDeleted = 1 THEN 1 ELSE 0 END
                FROM dbo.UserDetails AS u WITH (UPDLOCK, HOLDLOCK)
                WHERE u.Email = @Email
                ORDER BY CASE WHEN u.IsDeleted = 1 THEN 1 ELSE 0 END, u.UserId;

                SET @DonorTypeId = 1;
                SET @GroupId = 0;

                IF @AccountId IS NOT NULL AND @AccountOrgId <> @OrgId AND @AccountDeleted = 1
                    SET @Outcome = 8;
                ELSE IF @AccountId IS NOT NULL
                    SET @Outcome = 6;
            END
            ELSE IF @DonorTypeId = 1
            BEGIN
                IF NOT EXISTS (SELECT 1 FROM Donor.fn_OrganizationMember(@OrgId) AS m
                               WHERE m.UserId = @DonorId AND m.IsDeleted = 0 AND m.IsAccountDeleted = 0 AND m.RoleId = 3 AND m.IsDMSAccess = 1)
                    SET @Outcome = 2;
                SET @GroupId = 0;
            END
            ELSE IF @DonorTypeId = 2
            BEGIN
                IF NOT EXISTS (SELECT 1
                               FROM Donor.GroupsDetails AS g
                               INNER JOIN Donor.DonorGroupMembers AS gm ON gm.GroupId = g.GroupId
                               INNER JOIN Donor.fn_OrganizationMember(@OrgId) AS m ON m.UserId = gm.DonorId
                               WHERE g.GroupId = @GroupId AND g.OrgId = @OrgId AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL)
                                 AND (g.IsOptionCGroup = 0 OR g.IsOptionCGroup IS NULL)
                                 AND gm.DonorId = @DonorId AND gm.StatusId = 2 AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL)
                                 AND m.IsDeleted = 0 AND m.IsAccountDeleted = 0)
                    SET @Outcome = 2;
            END
            ELSE
                SET @Outcome = 2;

            -- b. the purpose
            IF @Outcome IN (1, 6)
            BEGIN
                IF @IsOrgDonation = 0
                BEGIN
                    IF NOT EXISTS (SELECT 1 FROM Donor.Event AS e
                                   WHERE e.EventId = @EventId AND e.OrgId = @OrgId AND e.IsFundRaising = 1 AND e.IsDeleted = 0)
                        SET @Outcome = 2;
                    SET @CategoryId = 0;
                END
                ELSE
                BEGIN
                    IF NOT EXISTS (SELECT 1 FROM Donor.OrgDonationPurposeCategory AS c
                                   WHERE c.CategoryId = @CategoryId AND c.OrgId IN (@OrgId, -1) AND (c.IsDeleted = 0 OR c.IsDeleted IS NULL) AND c.IsActive = 1)
                        SET @Outcome = 2;
                    SET @EventId = 0;
                END
            END

            -- c. the gift lines
            IF @Outcome IN (1, 6)
            BEGIN
                IF @IsOrgDonation = 0 AND EXISTS (SELECT 1 FROM Donor.EventItem AS t WHERE t.EventId = @EventId AND t.IsActive = 1 AND t.IsDeleted = 0)
                    SET @HasOfferedItems = 1;

                IF @DonationType = 2 AND @HasOfferedItems = 1
                BEGIN
                    IF NOT EXISTS (SELECT 1 FROM @Lines)
                       OR EXISTS (SELECT 1 FROM @Lines AS l GROUP BY l.ItemId HAVING COUNT(*) > 1)
                       OR EXISTS (SELECT 1 FROM @Lines AS l
                                  WHERE NOT EXISTS (SELECT 1 FROM Donor.EventItem AS t
                                                    WHERE t.ItemId = l.ItemId AND t.EventId = @EventId AND t.IsActive = 1 AND t.IsDeleted = 0))
                        SET @Outcome = 5;
                    ELSE
                        SET @IsInkindEvent = 1;
                END
                ELSE IF EXISTS (SELECT 1 FROM @Lines)
                    SET @Outcome = 5;
            END

            -- d. the account of a new donor, then the header and its child rows
            IF @Outcome IN (1, 6)
            BEGIN
                IF @IsNewDonor = 1 AND @AccountId IS NULL
                BEGIN
                    INSERT INTO dbo.UserDetails (OrgId, MasterUserId, FirstName, LastName, Email, PasswordEncrypted, PhoneNumber, DMSRoleId, IsDMSAccess,
                                                 CreatedDate, CreatedBy, SharedBy, SharedOn, Sharedthrough, SharedEventId, SameasPhysicalAddress,
                                                 IsCreated, IsDeleted, Issubscribed, IsLastInsertedRow, IsOptionCUser, IsPublicUserSignUp, IsDMSRoleChanged)
                    VALUES (@OrgId, 1, @FirstName, @LastName, @Email, NULL, @PhoneNumber, 3, 1,
                            @Now, @UserId, 0, @Now, 0, @EventId, 1,
                            2, 0, 1, 0, 0, 0, 0);

                    SET @AccountId = CAST(SCOPE_IDENTITY() AS int);
                END
                ELSE IF @IsNewDonor = 1 AND @AccountOrgId = @OrgId
                BEGIN
                    IF @AccountDeleted = 1
                        UPDATE dbo.UserDetails SET IsDeleted = 0, ModifiedDate = @Now WHERE UserId = @AccountId;
                END
                ELSE IF @IsNewDonor = 1
                BEGIN
                    SELECT TOP (1) @RefId = r.Ref_DonorId, @RefDeleted = CASE WHEN r.IsDeleted = 1 THEN 1 ELSE 0 END
                    FROM Donor.Ref_DonorDetails AS r WITH (UPDLOCK, HOLDLOCK)
                    WHERE r.DonorId = @AccountId AND r.OrgId = @OrgId
                    ORDER BY CASE WHEN r.IsDeleted = 1 THEN 1 ELSE 0 END, r.Ref_DonorId;

                    IF @RefId IS NULL
                        INSERT INTO Donor.Ref_DonorDetails (DonorId, OrgId, InvitedBy, InvitedOn, IsDeleted, Createdby, IsLastInsertedRow, Isaccepted,
                                                            Issubscribed, JoinedOn, DMSRoleId, IsDMSAccess, IsOptionCUser, OptionCUserId, IsDMSRoleChanged)
                        VALUES (@AccountId, @OrgId, @UserId, @Now, 0, @UserId, 0, 1, 1, @Now, 3, 1, 0, 0, 0);
                    ELSE IF @RefDeleted = 1
                        UPDATE Donor.Ref_DonorDetails SET IsDeleted = 0 WHERE Ref_DonorId = @RefId;
                END
                ELSE
                    SET @AccountId = @DonorId;

                INSERT INTO Donor.InKindOrCashInHand (FromInHand, DonorTypeId, DonatedByGroup, DonatedDonorId, EventId, DonationType, OrganizationId,
                                                      ReceivedBy, ReceivedOn, Description, IsInkindEvent, IsOrgDonation, OrgDonationCategoryId)
                VALUES (1, @DonorTypeId, ISNULL(@GroupId, 0), @AccountId, @EventId, @DonationType, @OrgId,
                        @UserId, CASE WHEN @DonationType = 3 THEN CAST(@ChequeDate AS datetime) ELSE @Now END, NULLIF(@Description, ''),
                        @IsInkindEvent, @IsOrgDonation, ISNULL(@CategoryId, 0));

                SET @InHandId = CAST(SCOPE_IDENTITY() AS int);

                IF @DonationType = 1
                    INSERT INTO Donor.Ref_InHandCashDetails (Ref_InHandId, Amount) VALUES (@InHandId, @Amount);
                ELSE IF @DonationType = 2 AND @IsInkindEvent = 1
                    INSERT INTO Donor.Ref_InKindOrGiftDetails (Ref_InHandId, GiftType, GiftQuantity, InkindItemId, InkindQuantity, IsInkind, EstimatedAmount)
                    SELECT @InHandId, NULL, NULL, l.ItemId, l.Quantity, 0, l.EstimatedAmount
                    FROM @Lines AS l
                    ORDER BY l.ItemId;
                ELSE IF @DonationType = 2
                    INSERT INTO Donor.Ref_InKindOrGiftDetails (Ref_InHandId, GiftType, GiftQuantity, InkindItemId, InkindQuantity, IsInkind, EstimatedAmount)
                    VALUES (@InHandId, @GiftType, @GiftQuantity, NULL, NULL, 0, @Amount);
                ELSE IF @DonationType = 3
                    INSERT INTO Donor.Ref_InHandChequeDetails (Ref_InHandId, ChequeAmount, AccountNumber, ChequeNumber, ChequeDate, SubmittedOn, IsChequeStatus, Reason)
                    VALUES (@InHandId, @Amount, @AccountNumber, @ChequeNumber, @ChequeDate, CAST(@Now AS date), 0, NULL);
                ELSE
                    THROW 50002, 'Unknown DonationType.', 1;
            END

            COMMIT TRANSACTION;
            SELECT @Outcome AS Outcome, CASE WHEN @Outcome IN (1, 6) THEN @InHandId ELSE 0 END AS InHandId,
                   CASE WHEN @Outcome IN (1, 6) THEN @AccountId ELSE 0 END AS DonorId;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- form lists: donors, groups
    BEGIN
        SELECT u.UserId, CASE WHEN ISNULL(u.LastName, '') = '' THEN u.FirstName ELSE CONCAT(u.LastName, ', ', u.FirstName) END AS Name, u.Email
        FROM Donor.fn_OrganizationMember(@OrgId) AS m
        INNER JOIN dbo.UserDetails AS u ON u.UserId = m.UserId
        WHERE m.IsDeleted = 0 AND m.IsAccountDeleted = 0 AND m.RoleId = 3 AND m.IsDMSAccess = 1
        ORDER BY u.LastName, u.FirstName, u.UserId;

        SELECT g.GroupId, g.GroupName, CAST(ISNULL(g.IsFamilyGroup, 0) AS bit) AS IsFamilyGroup
        FROM Donor.GroupsDetails AS g
        WHERE g.OrgId = @OrgId AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL) AND (g.IsOptionCGroup = 0 OR g.IsOptionCGroup IS NULL)
          AND EXISTS (SELECT 1
                      FROM Donor.DonorGroupMembers AS gm
                      INNER JOIN Donor.fn_OrganizationMember(@OrgId) AS m ON m.UserId = gm.DonorId
                      WHERE gm.GroupId = g.GroupId AND gm.StatusId = 2 AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL)
                        AND m.IsDeleted = 0 AND m.IsAccountDeleted = 0)
        ORDER BY g.GroupName, g.GroupId;
    END
    ELSE IF @ActionId = 3   -- joined members of a group
    BEGIN
        DECLARE @Found bit = CASE WHEN EXISTS (SELECT 1 FROM Donor.GroupsDetails AS g
                                               WHERE g.GroupId = @GroupId AND g.OrgId = @OrgId AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL)
                                                 AND (g.IsOptionCGroup = 0 OR g.IsOptionCGroup IS NULL)) THEN 1 ELSE 0 END;

        SELECT @Found AS Found;

        SELECT u.UserId, CASE WHEN ISNULL(u.LastName, '') = '' THEN u.FirstName ELSE CONCAT(u.LastName, ', ', u.FirstName) END AS Name, u.Email
        FROM Donor.fn_OrganizationMember(@OrgId) AS m
        INNER JOIN dbo.UserDetails AS u ON u.UserId = m.UserId
        WHERE @Found = 1 AND m.IsDeleted = 0 AND m.IsAccountDeleted = 0
          AND EXISTS (SELECT 1 FROM Donor.DonorGroupMembers AS gm
                      WHERE gm.GroupId = @GroupId AND gm.DonorId = m.UserId AND gm.StatusId = 2 AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL))
        ORDER BY u.LastName, u.FirstName, u.UserId;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END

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
                                        WHERE c.CategoryId = @CategoryId AND c.OrgId IN (@TargetOrg, -1) AND ISNULL(c.IsDeleted, 0) = 0 AND c.IsActive = 1))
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
        WHERE @TargetOrg IS NOT NULL AND @IsOrgDonation = 1 AND c.OrgId IN (@TargetOrg, -1) AND ISNULL(c.IsDeleted, 0) = 0 AND c.IsActive = 1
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
