-- In-hand donations of the Admin: cash, gifts and cheques received by hand (Donor phase 2 slice B, PHASE.md 2.1, item D-A.23). Legacy
-- re-specified (read with OBJECT_DEFINITION, analysis Doc/Migration/Donor/Inventory/D_phase2_donations_recheck.md 1.2): Donor.GetInhandDetails
-- (form lists), Donor.FetchGroupMembersDetails (joined members of a group), Donor.DonorRegister (the in-hand "new donor" path) and
-- Donor.SaveInHandsDetails (the header and its child rows), page AREA\Views\DonationDetails\Inhands.cshtml.
-- Not carried over (PHASE.md 1.1, defects 1 to 5, 7, 12, 27): the organisation, receiver and donor ids from the browser (@OrgId and @UserId of the
-- token; the receiver is the caller); the GET that saved; the CATCH that rolled back and reported "Saved Successfully" (defect 3: an error is
-- re-raised and nothing is saved); the three parallel CSV lists of the in-kind items that shifted quantities onto the wrong item (defect 4: typed
-- rows Donor.InKindLineList that carry their item id); the generated password and its clear-text mail (owner decision 3: a new account gets no
-- usable password, PasswordEncrypted NULL, as an imported donor); deleted memberships, Admins and deleted groups in the pickers (defect 7);
-- deactivated items offered (defect 21); money and quantity rules only in the browser (defect 27: the API checks them, the procedure checks every
-- reference again).
-- Kept from the legacy: the tables Donor.InKindOrCashInHand, Donor.Ref_InHandCashDetails, Donor.Ref_InHandChequeDetails and
-- Donor.Ref_InKindOrGiftDetails and their rows as they are (81 / 46 / 15 / 27); the row shapes the legacy writer produced (FromInHand 1,
-- DonatedByGroup 0 and OrgDonationCategoryId 0 when not used, EventId 0 for an organisation donation, ReceivedOn = the cheque date for a cheque
-- else now, one gift line per item with InkindItemId / InkindQuantity and IsInkind 0, a free-text gift with GiftType / GiftQuantity, a cheque
-- Submitted (IsChequeStatus 0) with SubmittedOn today); the silent attach of a new-donor e-mail that already has an account (legacy
-- DonorRegister: the donation is recorded on that account and its membership is added or restored; the API's message now says so, defect 5).
--
-- Outcome codes (column Outcome, the Application enum DonationOutcome): 1 done (a new account when one was created), 2 not found (the donor,
-- group, member, event or category is not one of the organisation's, see the checks below), 5 invalid reference (the gift lines do not fit the
-- event: an item that is not an offered item of the event, an item twice, lines for an event without offered items or for an organisation
-- donation, no line for an event with offered items), 6 existing donor (a new-donor e-mail already had an account: the donation is recorded on
-- it), 8 account unavailable (the e-mail belongs to an account deleted in its home organisation, which is another one: refused, as Add Donor
-- outcome 11 of script 010).
--
-- Donor pickers (defect 7 fixed): a donor = a member of the organisation (Donor.fn_OrganizationMember, 009) whose membership and account are not
-- deleted, role 3, IsDMSAccess 1 (legacy Donor.DonorDetails: IsDMSAccess = 1 and role not 1, Admins left out). A group = Donor.GroupsDetails of
-- the organisation, not deleted, not an OptionC group (the Group Donors tab of phase 1), with at least one joined member. A joined member = a
-- Donor.DonorGroupMembers row of the group with StatusId 2, not deleted, whose account is a not-deleted member of the organisation (any role,
-- legacy FetchGroupMembersDetails read StatusId 2 only).
--
-- Objects:
--   IX_InKindOrCashInHand_OrganizationId_DonationType_ReceivedOn  Donor.InKindOrCashInHand (OrganizationId, DonationType, ReceivedOn) INCLUDE
--       (DonorTypeId, DonatedByGroup, DonatedDonorId, EventId, IsOrgDonation, OrgDonationCategoryId, IsInkindEvent): the in-hand rows of one
--       organisation (lists of 016).
--   IX_InKindOrCashInHand_DonatedDonorId  (DonatedDonorId) INCLUDE (OrganizationId, DonationType): the in-hand rows of one donor (016 ActionId 6,
--       the revert list of 011).
--   IX_InKindOrCashInHand_DonatedByGroup  (DonatedByGroup) INCLUDE (OrganizationId, DonationType, DonorTypeId): the rows of one group (016 ActionId 7).
--   IX_Ref_InHandCashDetails_Ref_InHandId (Ref_InHandId) INCLUDE (Amount), IX_Ref_InKindOrGiftDetails_Ref_InHandId (Ref_InHandId),
--   IX_Ref_InHandChequeDetails_Ref_InHandId_IsChequeStatus (Ref_InHandId, IsChequeStatus) INCLUDE (ChequeAmount): the child rows of a header
--       (one index on the cheque header and status serves the "approved cheques only" rule and the cheque list).
--   IX_Donations_EventId_PaymentStatusId, IX_Donations_DonateToOrgId_PaymentStatusId, IX_Donations_DonorId_PaymentStatusId  on the phase 3 table
--       Donor.Donations (read only here; rows unchanged) INCLUDE (DonorId / EventId, DonorTypeId, DonatedBy, Amount, TransactionOn): the paid online
--       donations of an event, of an organisation and of a donor (016).
--   All indexes are created only when missing; the legacy tables keep their rows and columns.
--   Donor.InKindLineList (ItemId int, Quantity int, EstimatedAmount decimal(18,2))  table type of ActionId 1 (created only when missing; a table
--       type cannot be altered).
--   Donor.usp_InHand_Manage (Admin; @OrgId and @UserId of the token), @ActionId in ascending order with no gaps:
--       1 = create (DefaultNumber.One, @Lines for an in-kind gift). One transaction (SET XACT_ABORT ON, TRY / CATCH / THROW; a failure saves
--           nothing and is raised, defect 3). Steps:
--           a. the donor: @IsNewDonor 1 -> the account of @Email (not deleted first, then the lowest UserId, read with UPDLOCK, HOLDLOCK, as
--              usp_Donor_Manage 1): none -> a new account (OrgId, MasterUserId 1, the names, e-mail and phone, PasswordEncrypted NULL, DMSRoleId 3,
--              IsDMSAccess 1, JoinedDate NULL, CreatedBy / CreatedDate, SharedBy 0, SharedOn now, Sharedthrough 0 and SharedEventId = the event
--              (legacy in-hand values), SameasPhysicalAddress 1, IsCreated 2), outcome 1; an account of this organisation -> restored when deleted
--              (legacy), outcome 6; an account deleted in another home organisation -> outcome 8, nothing saved; another account -> its Ref row of
--              the organisation inserted (role 3, access 1, Isaccepted 1, JoinedOn now, as usp_Donor_Manage 1) or restored, outcome 6. The account
--              keeps its names, phone and password. A new donor gives an individual donation (the legacy form hides Donor Type for a new donor).
--              @IsNewDonor 0 -> @DonorTypeId 1: @DonorId must be a donor (see Donor pickers); 2: @GroupId a group and @DonorId a joined member of
--              it; else outcome 2.
--           b. the purpose: @IsOrgDonation 0 -> @EventId must be a fund-raising, not-deleted event of the organisation (Donor.Event, 013);
--              1 -> @CategoryId the organisation's or the global category, not deleted (014), EventId stored 0; else outcome 2.
--           c. the gift lines (@DonationType 2): an event with offered items (Donor.EventItem active and not deleted) needs @Lines, each row an
--              offered item of that event, no item twice; otherwise @Lines must be empty (a free-text gift: @GiftType, @GiftQuantity, @Amount =
--              the estimate); else outcome 5.
--           d. the header Donor.InKindOrCashInHand (FromInHand 1, DonorTypeId, DonatedByGroup (the group or 0), DonatedDonorId, EventId (0 for an
--              organisation donation), DonationType, OrganizationId, ReceivedBy the caller, ReceivedOn (the cheque date for a cheque, else now),
--              Description (NULL when empty), IsInkindEvent (1 when the gift is per item), IsOrgDonation, OrgDonationCategoryId (the category or 0))
--              and its child rows: cash -> Ref_InHandCashDetails (Amount); gift -> one Ref_InKindOrGiftDetails row per line (InkindItemId,
--              InkindQuantity, EstimatedAmount, IsInkind 0) or one free-text row (GiftType, GiftQuantity, EstimatedAmount); cheque ->
--              Ref_InHandChequeDetails (ChequeAmount, AccountNumber, ChequeNumber, ChequeDate, SubmittedOn today, IsChequeStatus 0 Submitted).
--           Answer: Outcome, InHandId (0 when refused), DonorId (the account the donation is recorded on; 0 when refused).
--       2 = form lists (DefaultNumber.Two): result set 1 the donors (UserId, Name "Last, First" (first name only when there is no last name,
--           defect 8), Email) by name; result set 2 the groups (GroupId, GroupName, IsFamilyGroup) by name. Bounded by the organisation, returned
--           whole (the events and categories come from usp_Event_Manage 9 and usp_Category_Manage 6, called by the API).
--       3 = group members (DefaultNumber.Three, @GroupId): result set 1 Found (the group is one of the pickers' groups); result set 2 its joined
--           members (UserId, Name, Email) by name. Bounded by the group.
--       Any other @ActionId is raised with THROW 50001.
-- Indexes relied on: the ones above, IX_UserDetails_Email (002), IX_Ref_DonorDetails_OrgId_DonorId, IX_GroupsDetails_OrgId_IsDeleted,
-- IX_DonorGroupMembers_GroupId_StatusId (008), IX_Event_OrgId_IsDeleted_StartDate, IX_EventItem_EventId_IsDeleted (013),
-- IX_OrgDonationPurposeCategory_OrgId_IsDeleted (014), the primary keys.
-- Plan check (2026-11-16, SET STATISTICS IO ON, real data: 81 headers, 664 online donations, organisation 1040 with the most in-hand rows; the
-- 100,000-row seed of rule 0.28 was not run, PHASE.md 3 open): see LOG.md for the numbers of 2 and 3 and of the lists of 016.
-- Depends on: 002, 008, 009 (Donor.fn_OrganizationMember), 013, 014. Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_ed.

SET NOCOUNT ON;
SET XACT_ABORT ON;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_InKindOrCashInHand_OrganizationId_DonationType_ReceivedOn' AND object_id = OBJECT_ID(N'Donor.InKindOrCashInHand'))
    CREATE INDEX IX_InKindOrCashInHand_OrganizationId_DonationType_ReceivedOn ON Donor.InKindOrCashInHand (OrganizationId, DonationType, ReceivedOn)
        INCLUDE (DonorTypeId, DonatedByGroup, DonatedDonorId, EventId, IsOrgDonation, OrgDonationCategoryId, IsInkindEvent);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_InKindOrCashInHand_DonatedDonorId' AND object_id = OBJECT_ID(N'Donor.InKindOrCashInHand'))
    CREATE INDEX IX_InKindOrCashInHand_DonatedDonorId ON Donor.InKindOrCashInHand (DonatedDonorId) INCLUDE (OrganizationId, DonationType);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_InKindOrCashInHand_DonatedByGroup' AND object_id = OBJECT_ID(N'Donor.InKindOrCashInHand'))
    CREATE INDEX IX_InKindOrCashInHand_DonatedByGroup ON Donor.InKindOrCashInHand (DonatedByGroup) INCLUDE (OrganizationId, DonationType, DonorTypeId);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Ref_InHandCashDetails_Ref_InHandId' AND object_id = OBJECT_ID(N'Donor.Ref_InHandCashDetails'))
    CREATE INDEX IX_Ref_InHandCashDetails_Ref_InHandId ON Donor.Ref_InHandCashDetails (Ref_InHandId) INCLUDE (Amount);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Ref_InKindOrGiftDetails_Ref_InHandId' AND object_id = OBJECT_ID(N'Donor.Ref_InKindOrGiftDetails'))
    CREATE INDEX IX_Ref_InKindOrGiftDetails_Ref_InHandId ON Donor.Ref_InKindOrGiftDetails (Ref_InHandId);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Ref_InHandChequeDetails_Ref_InHandId_IsChequeStatus' AND object_id = OBJECT_ID(N'Donor.Ref_InHandChequeDetails'))
    CREATE INDEX IX_Ref_InHandChequeDetails_Ref_InHandId_IsChequeStatus ON Donor.Ref_InHandChequeDetails (Ref_InHandId, IsChequeStatus) INCLUDE (ChequeAmount);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Donations_EventId_PaymentStatusId' AND object_id = OBJECT_ID(N'Donor.Donations'))
    CREATE INDEX IX_Donations_EventId_PaymentStatusId ON Donor.Donations (EventId, PaymentStatusId)
        INCLUDE (DonorId, DonorTypeId, DonatedBy, Amount, TransactionOn);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Donations_DonateToOrgId_PaymentStatusId' AND object_id = OBJECT_ID(N'Donor.Donations'))
    CREATE INDEX IX_Donations_DonateToOrgId_PaymentStatusId ON Donor.Donations (DonateToOrgId, PaymentStatusId)
        INCLUDE (EventId, DonorId, DonorTypeId, DonatedBy, Amount, TransactionOn, OrgDonationCategoryId);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Donations_DonorId_PaymentStatusId' AND object_id = OBJECT_ID(N'Donor.Donations'))
    CREATE INDEX IX_Donations_DonorId_PaymentStatusId ON Donor.Donations (DonorId, PaymentStatusId)
        INCLUDE (EventId, DonorTypeId, DonatedBy, Amount, TransactionOn, DonateToOrgId);

IF TYPE_ID(N'Donor.InKindLineList') IS NULL
    CREATE TYPE Donor.InKindLineList AS TABLE
    (
        ItemId          int            NOT NULL,
        Quantity        int            NOT NULL,
        EstimatedAmount decimal(18, 2) NOT NULL
    );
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
    @GiftType      varchar(100)   = NULL,
    @GiftQuantity  int            = NULL,
    @Lines         Donor.InKindLineList READONLY,
    @ChequeNumber  varchar(30)    = NULL,
    @AccountNumber varchar(30)    = NULL,
    @ChequeDate    date           = NULL,
    @Description   varchar(1000)  = NULL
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
                                   WHERE c.CategoryId = @CategoryId AND c.OrgId IN (@OrgId, -1) AND (c.IsDeleted = 0 OR c.IsDeleted IS NULL))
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
