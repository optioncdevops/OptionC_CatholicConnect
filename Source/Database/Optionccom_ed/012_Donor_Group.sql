-- Groups, the donor's organisation view and subscriptions of the Donor app, and the link of pending group invitations at sign-up (Donor phase 1,
-- PHASE.md 2.1, items D-B.29 and D-A.34). Legacy re-specified (read with OBJECT_DEFINITION): Donor.SaveGroupDetails, Donor.SaveGroupMemberDetails,
-- Donor.GetGroupViewList (ActionId 1, 2, 3, 5), Donor.GroupOperations, Donor.GetNewGroupMembers, the inline UPDATE of UpdateReadInvitation,
-- Donor.GetDonorOrganizationDetails (ActionId 1 to 4), Donor.UpdateSubscription, Donor.DonorRegister (the group-invite part).
-- Not carried over (PHASE.md 1.1): ids, groups and members from the browser (the caller is @UserId of the token; a group is changed only by its
-- group admins, an invitation answered, a subscription set or a group left only on the caller's own row); the exit that updated member id 1;
-- invitations written before Save and placeholders left behind by the delete of a pending invitation; names shown as the first name only;
-- CSV lists parsed with WHILE loops (now the table types Donor.GroupMemberList and Donor.GroupMemberUpdateList); the inverted subscription flag
-- of the legacy API (the value sent is the new value); group chat, business groups, shared events, group donations and the invitation mail.
--
-- Outcome codes (column Outcome, the Application enum GroupOutcome): 1 done, 2 not found (the group, member, invitation, membership or
-- subscription is unknown, deleted or not the caller's; a group the caller has no row in, so another donor's group ids reveal nothing),
-- 3 not a group admin (a member of the group who is not a joined admin; for a delete, neither the creator nor a group admin),
-- 4 not a joined member (exit), 5 the creator cannot be removed, 6 the caller removes himself (use exit), 7 a relation type that is not offered.
--
-- Objects:
--   Donor.GroupMemberUpdateList (MemberId int, IsGroupAdmin bit, RelationType int NULL)  table type of usp_Group_Manage 8 (created only when
--       missing; a table type cannot be altered).
--   Donor.fn_UserOrganization(@UserId)  inline table function: one row per organisation of the user (the home row of dbo.UserDetails wins over
--       Donor.Ref_DonorDetails rows of the same organisation; among duplicate Ref rows the one not deleted, then the accepted one, then the lowest
--       Ref_DonorId; organisations that do not exist are ignored). Columns: OrganizationId, IsHome, RefId (0 for the home row), Isaccepted
--       (home 1), IsDeleted, Issubscribed, ReferredById (home: SharedBy, or CreatedBy when SharedBy is 0; Ref: InvitedBy), CreatedById,
--       ReferredOn (home: CreatedDate; Ref: InvitedOn), JoinedOn (home: JoinedDate; Ref: JoinedOn).
--   Donor.usp_Group_Manage (the caller = @UserId of the token; @OrgId of the token is stored on a new group), @ActionId ascending, no gaps:
--       1 = create (DefaultNumber.One): the group (CreatedBy the caller, OrgId of the token, IsFamilyGroup as chosen, legacy) and the creator's
--           member row (admin, joined now, IsSuperAdmin 1, the account's e-mail). One transaction. Answer: Outcome, GroupId.
--       2 = update (DefaultNumber.Two): name and purpose (the type is kept, legacy); caller must be a joined group admin (3). Answer: Outcome, GroupId.
--       3 = delete (DefaultNumber.Three): IsDeleted 1, DeletedBy; caller must be the creator or a joined group admin (3). Answer: Outcome, GroupId.
--       4 = get (DefaultNumber.Four): result set 1 the header when the caller is invited to or joined the group (GroupId, GroupName, Purpose,
--           IsFamilyGroup, CreatedDate, IsCreator, IsGroupAdmin, MyStatusId, MyMemberId), else no row; result set 2 the members with an account
--           (any status but deleted: MemberId, DonorId, Name "Last, First", Email, PhoneNumber, IsGroupAdmin, IsCreator, RelationType (0 -> NULL),
--           RelationTypeName, StatusId, StatusName, JoinedOn, ExitDate), creator first, then the admins, then by name. Bounded by the group.
--       5 = created groups (DefaultNumber.Five): groups the caller created and is still a joined member of (legacy ActionId 1); search = name
--           prefix, sort name (default) / created; page and total count (second result set).
--       6 = referred groups (DefaultNumber.Six): the caller's open invitations (StatusId 1) and the groups the caller joined but did not create
--           (legacy ActionId 5); InvitedBy "Last, First" of the inviter; IsRead for an invitation; same search, sort, page and count.
--       7 = invite (DefaultNumber.Seven, @Members Donor.GroupMemberList): caller must be a joined group admin (3). Per distinct e-mail: an account
--           already invited or joined (or an e-mail with a pending invitation) -> listed in result set 2; an account with a member row that is
--           rejected, exited or deleted -> invited again (StatusId 1, legacy: exit, reject and delete cleared, Issubscribed 0, RelationType 0);
--           an account with a pending placeholder of its e-mail -> the placeholder is linked to it (it was created after the invitation);
--           another account -> a member row StatusId 1, InvitedBy the caller; an unknown e-mail -> Donor.Ref_NewGroupMemberDetails (kept when
--           one exists) and a placeholder member (DonorId 0, IsNewToSystem 1). One transaction. Answer: result set 1 Outcome, Invited,
--           Pending; result set 2 the e-mails already invited or joined.
--       8 = update members (DefaultNumber.Eight, @MemberUpdates Donor.GroupMemberUpdateList): caller must be a joined group admin (3); a relation
--           type other than NULL, 101 or 102 -> 7; the admin flag of members invited or joined (the creator stays admin, legacy) and, for a family
--           group, the relation type. Answer: Outcome, RowsAffected.
--       9 = respond (DefaultNumber.Nine, @Accept): the caller's own invitation (StatusId 1, else 2): 1 -> joined (StatusId 2, AcceptedDate),
--           0 -> rejected (StatusId 3, RejectedDate). Answer: Outcome, GroupId.
--       10 = exit (DefaultNumber.Ten): the caller's own joined row (4 otherwise): StatusId 4, ExitDate, IsGroupMemberExit 1, IsSuperAdmin 0; when
--           the caller was a group admin the joined non-admin invited first becomes admin (legacy). One transaction. Answer: Outcome, GroupId.
--       11 = remove member (DefaultNumber.Eleven, @MemberId): caller must be a joined group admin (3); an invited or joined member with an
--           account (2 otherwise; the legacy edit form lists only those), not the caller (6), not the creator (5, legacy: no delete on the
--           creator's row): StatusId 5, IsDeleted 1, DeletedBy.
--       12 = pending invitations (DefaultNumber.Twelve): result set 1 Outcome (2, 3 or 1); result set 2 the Ref_NewGroupMemberDetails rows of the
--           group whose placeholder still waits (InvitationId, Email, InvitedBy "Last, First", InvitedOn). Bounded by the group.
--       13 = delete a pending invitation (DefaultNumber.Thirteen, @InvitationId): caller must be a joined group admin (3); the invitation row and
--           the waiting placeholder of its e-mail in the group are deleted (both rows, legacy left the placeholder). One transaction.
--       14 = mark read (DefaultNumber.Fourteen): IsReaded 1 on the caller's own open invitation (2 otherwise).
--       Any other @ActionId is raised with THROW 50001.
--   Donor.usp_Membership_Manage (the caller's organisations), @ActionId ascending:
--       1 = list (DefaultNumber.One): @Status 1 Referred = the home organisation and accepted memberships (legacy T0: Org ID, name, principal,
--           address, city, country, zip, phone, Referred On, Referred By); @Status 2 Invited = Ref rows not accepted, not deleted, not the home
--           organisation, sent by an existing account (legacy T1 joined the inviter); search = name prefix or the exact id, sort name (default) /
--           id / date; page and total count.
--       2 = respond (DefaultNumber.Two, @MembershipId, @Accept): the caller's own Ref row not accepted (2 otherwise): 1 -> Isaccepted 1, JoinedOn
--           now; 0 -> Isaccepted 2. Answer: Outcome, MembershipId.
--   Donor.usp_Subscription_Manage (the caller's own rows), @ActionId ascending:
--       1 = list (DefaultNumber.One): result set 1 the organisations of the caller (home and accepted, not deleted: OrganizationId,
--           OrganizationName, HasLogo, IsSubscribed); result set 2 the joined groups (GroupId, GroupName, IsFamilyGroup, Purpose, IsSubscribed).
--           Bounded by the caller's memberships, returned whole.
--       2 = organisation history (DefaultNumber.Two, @OrganizationId): ReferredBy ("EDV Super Admin" when referrer and creator are -1, legacy
--           text; "Last, First" of the referrer, else of the creator, never the caller himself; "-"), ReferredOn (only with a referrer), JoinedOn;
--           no row when not one of the caller's accepted organisations.
--       3 = group history (DefaultNumber.Three, @GroupId): the caller's own row (not deleted): ReferredBy ("-" for the creator, legacy), ReferredOn
--           (InvitedDate), JoinedOn (AcceptedDate); no row otherwise.
--       4 = set organisation subscription (DefaultNumber.Four, @OrganizationId, @IsSubscribed): the home row (dbo.UserDetails.Issubscribed) or the
--           caller's accepted Ref rows of the organisation; 2 otherwise. Answer: Outcome, OrganizationId.
--       5 = set group subscription (DefaultNumber.Five, @GroupId, @IsSubscribed): the caller's own joined row; 2 otherwise. Answer: Outcome, GroupId.
--       6 = organisation logo (DefaultNumber.Six, @OrganizationId): FileName (dbo.Organizations.Logo) of one of the caller's organisations, read
--           by the logo download of the Subscribe page only; no row otherwise.
--   Donor.usp_Registration_Manage re-created (CREATE OR ALTER; the body of 005 unchanged except): ActionId 3, outcome 1 (a new account) links
--       the waiting placeholders of the account's e-mail (Donor.DonorGroupMembers DonorId 0, IsNewToSystem 1, StatusId 1): DonorId = the new
--       account, IsNewToSystem 0; the member stays Invited and answers in Referred Groups (legacy Donor.DonorRegister).
-- Indexes relied on (008): IX_DonorGroupMembers_DonorId_StatusId (the caller's rows), IX_DonorGroupMembers_GroupId_StatusId (members of a group),
-- IX_DonorGroupMembers_Email_Pending (placeholders by e-mail), IX_Ref_NewGroupMemberDetails_GroupId, IX_GroupsDetails_CreatedBy,
-- IX_Ref_DonorDetails_DonorId (004), the primary keys of dbo.UserDetails, dbo.Organizations and Donor.GroupsDetails. The filtered index needs
-- QUOTED_IDENTIFIER ON (sqlcmd -I).
-- Plan check (2026-11-16, SET STATISTICS IO ON, real data: 21 groups, 53 members, 562 Ref rows; the 100,000-row seed of rule 0.28 was not run,
-- PHASE.md 3 open): see LOG.md for the numbers of 5, 6, Membership 1 and Subscription 1.
-- Depends on: 001 (dbo.usp_Password_Encrypt), 004 (IX_Ref_DonorDetails_DonorId), 005 (Donor.fn_UserMembership), 008 (indexes,
-- Donor.GroupMemberList). Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_ed.

IF TYPE_ID(N'Donor.GroupMemberUpdateList') IS NULL
    CREATE TYPE Donor.GroupMemberUpdateList AS TABLE (MemberId int NOT NULL PRIMARY KEY, IsGroupAdmin bit NOT NULL, RelationType int NULL);
GO

CREATE OR ALTER FUNCTION Donor.fn_UserOrganization (@UserId int)
RETURNS TABLE
AS
RETURN
(
    SELECT m.OrganizationId, m.IsHome, m.RefId, m.Isaccepted, m.IsDeleted, m.Issubscribed, m.ReferredById, m.CreatedById, m.ReferredOn, m.JoinedOn
    FROM
    (
        SELECT x.OrganizationId, x.IsHome, x.RefId, x.Isaccepted, x.IsDeleted, x.Issubscribed, x.ReferredById, x.CreatedById, x.ReferredOn, x.JoinedOn,
               ROW_NUMBER() OVER (PARTITION BY x.OrganizationId ORDER BY x.IsHome DESC, x.IsDeleted, CASE WHEN x.Isaccepted = 1 THEN 0 ELSE 1 END, x.RefId) AS RowNo
        FROM
        (
            SELECT u.OrgId AS OrganizationId, CAST(1 AS bit) AS IsHome, 0 AS RefId, 1 AS Isaccepted, CAST(ISNULL(u.IsDeleted, 0) AS bit) AS IsDeleted,
                   CAST(ISNULL(u.Issubscribed, 1) AS bit) AS Issubscribed, CASE WHEN ISNULL(u.SharedBy, 0) = 0 THEN u.CreatedBy ELSE u.SharedBy END AS ReferredById,
                   u.CreatedBy AS CreatedById, u.CreatedDate AS ReferredOn, u.JoinedDate AS JoinedOn
            FROM dbo.UserDetails AS u
            WHERE u.UserId = @UserId
            UNION ALL
            SELECT r.OrgId, CAST(0 AS bit), r.Ref_DonorId, ISNULL(r.Isaccepted, 0), CAST(ISNULL(r.IsDeleted, 0) AS bit), CAST(ISNULL(r.Issubscribed, 1) AS bit),
                   r.InvitedBy, ISNULL(r.Createdby, 0), r.InvitedOn, r.JoinedOn
            FROM Donor.Ref_DonorDetails AS r
            INNER JOIN dbo.UserDetails AS u ON u.UserId = r.DonorId AND u.OrgId <> r.OrgId
            WHERE r.DonorId = @UserId
        ) AS x
        WHERE EXISTS (SELECT 1 FROM dbo.Organizations AS o WHERE o.OrganizationId = x.OrganizationId)
    ) AS m
    WHERE m.RowNo = 1
);
GO

CREATE OR ALTER PROCEDURE Donor.usp_Group_Manage
    @ActionId       int,
    @UserId         int,
    @OrgId          int           = NULL,
    @GroupId        int           = NULL,
    @GroupName      varchar(100)  = NULL,
    @Purpose        varchar(1000) = NULL,
    @IsFamilyGroup  bit           = 0,
    @MemberId       int           = NULL,
    @InvitationId   int           = NULL,
    @Accept         bit           = NULL,
    @Members        Donor.GroupMemberList READONLY,
    @MemberUpdates  Donor.GroupMemberUpdateList READONLY,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         varchar(100)  = NULL,
    @SortBy         varchar(50)   = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Outcome int, @GroupFound bit = 0, @GroupIsFamily bit, @GroupCreatedBy int, @MyMemberId int, @MyStatusId int, @MyIsAdmin bit,
            @IsGroupAdmin bit = 0, @RowsAffected int = 0, @Email varchar(50), @TargetDonorId int, @TargetIsCreator bit, @NewAdminId int;

    IF @GroupId IS NOT NULL
    BEGIN
        SELECT @GroupFound = 1, @GroupIsFamily = CAST(ISNULL(g.IsFamilyGroup, 0) AS bit), @GroupCreatedBy = g.CreatedBy
        FROM Donor.GroupsDetails AS g
        WHERE g.GroupId = @GroupId AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL) AND (g.IsOptionCGroup = 0 OR g.IsOptionCGroup IS NULL);

        -- the caller's own row of the group (at most one per account; the joined one first)
        SELECT TOP (1) @MyMemberId = gm.GMemberId, @MyStatusId = gm.StatusId, @MyIsAdmin = CAST(ISNULL(gm.IsGroupAdmin, 0) AS bit)
        FROM Donor.DonorGroupMembers AS gm
        WHERE gm.GroupId = @GroupId AND gm.DonorId = @UserId AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL) AND gm.StatusId <> 5
        ORDER BY CASE gm.StatusId WHEN 2 THEN 0 WHEN 1 THEN 1 ELSE 2 END, gm.GMemberId;

        SET @IsGroupAdmin = CASE WHEN @GroupFound = 1 AND @MyStatusId = 2 AND @MyIsAdmin = 1 THEN 1 ELSE 0 END;
    END

    IF @ActionId = 1        -- create
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            INSERT INTO Donor.GroupsDetails (GroupName, GroupImage, CreatedBy, CreatedDate, IsDeleted, OrgId, Purpose, IsFamilyGroup, IsOptionCGroup)
            VALUES (@GroupName, '', @UserId, GETDATE(), 0, @OrgId, @Purpose, ISNULL(@IsFamilyGroup, 0), 0);
            SET @GroupId = CAST(SCOPE_IDENTITY() AS int);

            SELECT @Email = u.Email FROM dbo.UserDetails AS u WHERE u.UserId = @UserId;

            INSERT INTO Donor.DonorGroupMembers (GroupId, DonorId, IsGroupAdmin, InvitedAlready, StatusId, InvitedDate, AcceptedDate, IsGroupMemberExit,
                                                 IsDeleted, IsNewToSystem, IsMailSent, Email, InvitedBy, IsSuperAdmin, IsReaded, Issubscribed)
            VALUES (@GroupId, @UserId, 1, 1, 2, GETDATE(), GETDATE(), 0, 0, 0, 0, @Email, @UserId, 1, 1, 1);

            COMMIT TRANSACTION;
            SELECT 1 AS Outcome, @GroupId AS GroupId;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- update
    BEGIN
        IF @GroupFound = 0 OR @MyMemberId IS NULL
            SET @Outcome = 2;
        ELSE IF @IsGroupAdmin = 0
            SET @Outcome = 3;
        ELSE
        BEGIN
            UPDATE Donor.GroupsDetails SET GroupName = @GroupName, Purpose = @Purpose WHERE GroupId = @GroupId;
            SET @Outcome = 1;
        END

        SELECT @Outcome AS Outcome, ISNULL(@GroupId, 0) AS GroupId;
    END
    ELSE IF @ActionId = 3   -- delete
    BEGIN
        IF @GroupFound = 0 OR (@MyMemberId IS NULL AND @GroupCreatedBy <> @UserId)
            SET @Outcome = 2;
        ELSE IF @GroupCreatedBy <> @UserId AND @IsGroupAdmin = 0
            SET @Outcome = 3;
        ELSE
        BEGIN
            UPDATE Donor.GroupsDetails SET IsDeleted = 1, DeletedBy = @UserId WHERE GroupId = @GroupId;
            SET @Outcome = 1;
        END

        SELECT @Outcome AS Outcome, ISNULL(@GroupId, 0) AS GroupId;
    END
    ELSE IF @ActionId = 4   -- get: header, then the members
    BEGIN
        DECLARE @CanView bit = CASE WHEN @GroupFound = 1 AND @MyStatusId IN (1, 2) THEN 1 ELSE 0 END;

        SELECT g.GroupId, g.GroupName, ISNULL(g.Purpose, '') AS Purpose, CAST(ISNULL(g.IsFamilyGroup, 0) AS bit) AS IsFamilyGroup, g.CreatedDate,
               CAST(CASE WHEN g.CreatedBy = @UserId THEN 1 ELSE 0 END AS bit) AS IsCreator, @IsGroupAdmin AS IsGroupAdmin, @MyStatusId AS MyStatusId,
               @MyMemberId AS MyMemberId
        FROM Donor.GroupsDetails AS g
        WHERE @CanView = 1 AND g.GroupId = @GroupId;

        SELECT gm.GMemberId AS MemberId, gm.DonorId, CONCAT(ISNULL(u.LastName, ''), ', ', u.FirstName) AS Name, u.Email, ISNULL(u.PhoneNumber, '') AS PhoneNumber,
               CAST(ISNULL(gm.IsGroupAdmin, 0) AS bit) AS IsGroupAdmin, CAST(CASE WHEN gm.IsSuperAdmin = 1 THEN 1 ELSE 0 END AS bit) AS IsCreator,
               NULLIF(gm.RelationType, 0) AS RelationType, ISNULL(rt.RelationType, '') AS RelationTypeName, gm.StatusId,
               CASE gm.StatusId WHEN 1 THEN 'Invited' WHEN 2 THEN 'Joined' WHEN 3 THEN 'Rejected' ELSE 'Exited' END AS StatusName,
               gm.AcceptedDate AS JoinedOn, gm.ExitDate
        FROM Donor.DonorGroupMembers AS gm
        INNER JOIN dbo.UserDetails AS u ON u.UserId = gm.DonorId
        LEFT JOIN dbo.RelationTypes AS rt ON rt.RelationId = gm.RelationType
        WHERE @CanView = 1 AND gm.GroupId = @GroupId AND gm.DonorId > 0 AND gm.StatusId <> 5 AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL)
        ORDER BY CASE WHEN gm.IsSuperAdmin = 1 THEN 0 WHEN gm.IsGroupAdmin = 1 THEN 1 ELSE 2 END, u.LastName, u.FirstName, gm.GMemberId;
    END
    ELSE IF @ActionId IN (5, 6)   -- created groups / referred groups: one page, then the total count
    BEGIN
        DECLARE @Rows TABLE (GroupId int NOT NULL, MemberId int NOT NULL, StatusId int NOT NULL, IsGroupAdmin bit NOT NULL, IsSubscribed bit NOT NULL,
                             IsRead bit NOT NULL, InvitedById int NULL);

        INSERT INTO @Rows (GroupId, MemberId, StatusId, IsGroupAdmin, IsSubscribed, IsRead, InvitedById)
        SELECT gm.GroupId, gm.GMemberId, gm.StatusId, CAST(CASE WHEN gm.StatusId = 2 THEN ISNULL(gm.IsGroupAdmin, 0) ELSE 0 END AS bit),
               CAST(ISNULL(gm.Issubscribed, 1) AS bit), CAST(ISNULL(gm.IsReaded, 0) AS bit), gm.InvitedBy
        FROM Donor.DonorGroupMembers AS gm
        INNER JOIN Donor.GroupsDetails AS g ON g.GroupId = gm.GroupId
        WHERE gm.DonorId = @UserId AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL)
          AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL) AND (g.IsOptionCGroup = 0 OR g.IsOptionCGroup IS NULL)
          AND (@Search IS NULL OR g.GroupName LIKE @Search + '%')
          AND ((@ActionId = 5 AND g.CreatedBy = @UserId AND gm.StatusId = 2 AND ISNULL(gm.IsGroupMemberExit, 0) = 0)
            OR (@ActionId = 6 AND (gm.StatusId = 1 OR (gm.StatusId = 2 AND g.CreatedBy <> @UserId AND ISNULL(gm.IsGroupMemberExit, 0) = 0))));

        SELECT g.GroupId, g.GroupName, CAST(ISNULL(g.IsFamilyGroup, 0) AS bit) AS IsFamilyGroup, ISNULL(g.Purpose, '') AS Purpose, g.CreatedDate,
               (SELECT COUNT(*) FROM Donor.DonorGroupMembers AS c
                WHERE c.GroupId = g.GroupId AND c.StatusId = 2 AND c.DonorId > 0 AND (c.IsDeleted = 0 OR c.IsDeleted IS NULL)) AS ActiveMemberCount,
               CASE WHEN iv.UserId IS NULL THEN '' ELSE CONCAT(ISNULL(iv.LastName, ''), ', ', iv.FirstName) END AS InvitedBy,
               r.StatusId AS MyStatusId, r.MemberId AS MyMemberId, r.IsGroupAdmin, r.IsSubscribed, r.IsRead,
               CAST(CASE WHEN g.CreatedBy = @UserId THEN 1 ELSE 0 END AS bit) AS IsCreator
        FROM @Rows AS r
        INNER JOIN Donor.GroupsDetails AS g ON g.GroupId = r.GroupId
        LEFT JOIN dbo.UserDetails AS iv ON iv.UserId = r.InvitedById AND @ActionId = 6
        ORDER BY CASE WHEN @SortBy = 'created' AND @SortDescending = 0 THEN g.CreatedDate END ASC,
                 CASE WHEN @SortBy = 'created' AND @SortDescending = 1 THEN g.CreatedDate END DESC,
                 CASE WHEN ISNULL(@SortBy, '') <> 'created' AND @SortDescending = 0 THEN g.GroupName END ASC,
                 CASE WHEN ISNULL(@SortBy, '') <> 'created' AND @SortDescending = 1 THEN g.GroupName END DESC,
                 g.GroupId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount FROM @Rows;
    END
    ELSE IF @ActionId = 7   -- invite
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            DECLARE @Invite TABLE (Email varchar(50) NOT NULL PRIMARY KEY, IsGroupAdmin bit NOT NULL, RelationType int NULL, AccountId int NULL,
                                   MemberId int NULL, MemberStatusId int NULL, PlaceholderId int NULL, Result tinyint NOT NULL DEFAULT (0));
            -- Result: 1 already invited or joined, 2 invited again, 3 placeholder linked, 4 new member, 5 pending (unknown e-mail)

            IF @GroupFound = 0 OR @MyMemberId IS NULL
                SET @Outcome = 2;
            ELSE IF @IsGroupAdmin = 0
                SET @Outcome = 3;
            ELSE
            BEGIN
                INSERT INTO @Invite (Email, IsGroupAdmin, RelationType)
                SELECT x.Email, x.IsGroupAdmin, x.RelationType
                FROM (SELECT LTRIM(RTRIM(m.Email)) AS Email, m.IsGroupAdmin, m.RelationType,
                             ROW_NUMBER() OVER (PARTITION BY LTRIM(RTRIM(m.Email)) ORDER BY m.IsGroupAdmin DESC) AS RowNo
                      FROM @Members AS m WHERE LTRIM(RTRIM(m.Email)) <> '') AS x
                WHERE x.RowNo = 1;

                UPDATE i SET i.AccountId = (SELECT TOP (1) u.UserId FROM dbo.UserDetails AS u WITH (UPDLOCK, HOLDLOCK) WHERE u.Email = i.Email
                                            ORDER BY CASE WHEN u.IsDeleted = 1 THEN 1 ELSE 0 END, u.UserId)
                FROM @Invite AS i;

                UPDATE i SET i.MemberId = gm.GMemberId, i.MemberStatusId = CASE WHEN gm.IsDeleted = 1 THEN 5 ELSE gm.StatusId END
                FROM @Invite AS i
                CROSS APPLY (SELECT TOP (1) x.GMemberId, x.StatusId, x.IsDeleted FROM Donor.DonorGroupMembers AS x WITH (UPDLOCK, HOLDLOCK)
                             WHERE x.GroupId = @GroupId AND x.DonorId = i.AccountId
                             ORDER BY CASE WHEN x.StatusId IN (1, 2) AND ISNULL(x.IsDeleted, 0) = 0 THEN 0 ELSE 1 END, x.GMemberId) AS gm
                WHERE i.AccountId IS NOT NULL;

                UPDATE i SET i.PlaceholderId = p.GMemberId
                FROM @Invite AS i
                CROSS APPLY (SELECT TOP (1) x.GMemberId FROM Donor.DonorGroupMembers AS x WITH (UPDLOCK, HOLDLOCK)
                             WHERE x.GroupId = @GroupId AND x.DonorId = 0 AND x.Email = i.Email AND x.StatusId = 1 AND (x.IsDeleted = 0 OR x.IsDeleted IS NULL)
                             ORDER BY x.GMemberId) AS p;

                UPDATE @Invite
                SET Result = CASE WHEN AccountId IS NULL AND PlaceholderId IS NOT NULL THEN 1
                                  WHEN AccountId IS NULL THEN 5
                                  WHEN MemberId IS NOT NULL AND MemberStatusId IN (1, 2) THEN 1
                                  WHEN MemberId IS NOT NULL THEN 2
                                  WHEN PlaceholderId IS NOT NULL THEN 3
                                  ELSE 4 END;

                -- rejected, exited or deleted members are invited again (legacy SaveGroupMemberDetails ActionId 2)
                UPDATE gm
                SET gm.StatusId = 1, gm.IsGroupAdmin = i.IsGroupAdmin, gm.IsGroupMemberExit = 0, gm.ExitDate = NULL, gm.RejectedDate = NULL, gm.IsDeleted = 0,
                    gm.Deletedby = 0, gm.InvitedBy = @UserId, gm.IsReaded = 0, gm.InvitedDate = GETDATE(), gm.AcceptedDate = NULL, gm.RelationType = 0,
                    gm.Issubscribed = 0
                FROM Donor.DonorGroupMembers AS gm
                INNER JOIN @Invite AS i ON i.MemberId = gm.GMemberId AND i.Result = 2;

                -- a placeholder of an e-mail that has an account by now is linked to the account
                UPDATE gm SET gm.DonorId = i.AccountId, gm.IsNewToSystem = 0, gm.IsGroupAdmin = i.IsGroupAdmin
                FROM Donor.DonorGroupMembers AS gm
                INNER JOIN @Invite AS i ON i.PlaceholderId = gm.GMemberId AND i.Result = 3;

                INSERT INTO Donor.DonorGroupMembers (GroupId, DonorId, IsGroupAdmin, InvitedAlready, StatusId, InvitedDate, IsGroupMemberExit, IsDeleted,
                                                     IsNewToSystem, IsMailSent, Email, InvitedBy, IsSuperAdmin, IsReaded, Issubscribed, RelationType)
                SELECT @GroupId, i.AccountId, i.IsGroupAdmin, 1, 1, GETDATE(), 0, 0, 0, 0, u.Email, @UserId, 0, 0, 1,
                       CASE WHEN @GroupIsFamily = 1 THEN i.RelationType END
                FROM @Invite AS i
                INNER JOIN dbo.UserDetails AS u ON u.UserId = i.AccountId
                WHERE i.Result = 4;

                INSERT INTO Donor.Ref_NewGroupMemberDetails (GroupId, Email, InvitedBy, InvitedOn, IsEmailSent)
                SELECT @GroupId, i.Email, @UserId, GETDATE(), 0
                FROM @Invite AS i
                WHERE i.Result = 5 AND NOT EXISTS (SELECT 1 FROM Donor.Ref_NewGroupMemberDetails AS n WHERE n.GroupId = @GroupId AND n.Email = i.Email);

                INSERT INTO Donor.DonorGroupMembers (GroupId, DonorId, IsGroupAdmin, InvitedAlready, StatusId, InvitedDate, IsGroupMemberExit, IsDeleted,
                                                     IsNewToSystem, IsMailSent, Email, InvitedBy, IsSuperAdmin, IsReaded, Issubscribed)
                SELECT @GroupId, 0, 0, 1, 1, GETDATE(), 0, 0, 1, 0, i.Email, @UserId, 0, 0, 1
                FROM @Invite AS i
                WHERE i.Result = 5;

                SET @Outcome = 1;
            END

            COMMIT TRANSACTION;

            SELECT @Outcome AS Outcome, (SELECT COUNT(*) FROM @Invite WHERE Result IN (2, 3, 4)) AS Invited,
                   (SELECT COUNT(*) FROM @Invite WHERE Result = 5) AS Pending;
            SELECT i.Email FROM @Invite AS i WHERE i.Result = 1 ORDER BY i.Email;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 8   -- update members
    BEGIN
        IF @GroupFound = 0 OR @MyMemberId IS NULL
            SET @Outcome = 2;
        ELSE IF @IsGroupAdmin = 0
            SET @Outcome = 3;
        ELSE IF EXISTS (SELECT 1 FROM @MemberUpdates AS m WHERE m.RelationType IS NOT NULL AND m.RelationType NOT IN (101, 102))
            SET @Outcome = 7;
        ELSE
        BEGIN
            UPDATE gm
            SET gm.IsGroupAdmin = CASE WHEN gm.IsSuperAdmin = 1 THEN 1 ELSE m.IsGroupAdmin END,
                gm.RelationType = CASE WHEN @GroupIsFamily = 1 THEN m.RelationType ELSE gm.RelationType END
            FROM Donor.DonorGroupMembers AS gm
            INNER JOIN @MemberUpdates AS m ON m.MemberId = gm.GMemberId
            WHERE gm.GroupId = @GroupId AND gm.DonorId > 0 AND gm.StatusId IN (1, 2) AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL);

            SET @RowsAffected = @@ROWCOUNT;
            SET @Outcome = 1;
        END

        SELECT @Outcome AS Outcome, @RowsAffected AS RowsAffected;
    END
    ELSE IF @ActionId = 9   -- respond to the caller's own invitation
    BEGIN
        IF @GroupFound = 0 OR ISNULL(@MyStatusId, 0) <> 1
            SET @Outcome = 2;
        ELSE
        BEGIN
            IF @Accept = 1
                UPDATE Donor.DonorGroupMembers SET StatusId = 2, AcceptedDate = GETDATE(), IsReaded = 1 WHERE GMemberId = @MyMemberId;
            ELSE
                UPDATE Donor.DonorGroupMembers SET StatusId = 3, RejectedDate = GETDATE(), IsReaded = 1 WHERE GMemberId = @MyMemberId;

            SET @Outcome = 1;
        END

        SELECT @Outcome AS Outcome, ISNULL(@GroupId, 0) AS GroupId;
    END
    ELSE IF @ActionId = 10  -- exit
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF @GroupFound = 0
                SET @Outcome = 2;
            ELSE IF ISNULL(@MyStatusId, 0) <> 2
                SET @Outcome = 4;
            ELSE
            BEGIN
                UPDATE Donor.DonorGroupMembers SET StatusId = 4, ExitDate = GETDATE(), IsGroupMemberExit = 1, IsSuperAdmin = 0 WHERE GMemberId = @MyMemberId;

                IF @MyIsAdmin = 1
                BEGIN
                    SELECT TOP (1) @NewAdminId = gm.GMemberId
                    FROM Donor.DonorGroupMembers AS gm WITH (UPDLOCK, HOLDLOCK)
                    WHERE gm.GroupId = @GroupId AND gm.StatusId = 2 AND ISNULL(gm.IsGroupAdmin, 0) = 0 AND gm.DonorId > 0
                      AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL)
                    ORDER BY gm.InvitedDate, gm.GMemberId;

                    IF @NewAdminId IS NOT NULL
                        UPDATE Donor.DonorGroupMembers SET IsGroupAdmin = 1 WHERE GMemberId = @NewAdminId;
                END

                SET @Outcome = 1;
            END

            COMMIT TRANSACTION;
            SELECT @Outcome AS Outcome, ISNULL(@GroupId, 0) AS GroupId;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 11  -- remove a member
    BEGIN
        SELECT @TargetDonorId = gm.DonorId, @TargetIsCreator = CAST(CASE WHEN gm.IsSuperAdmin = 1 OR gm.DonorId = @GroupCreatedBy THEN 1 ELSE 0 END AS bit)
        FROM Donor.DonorGroupMembers AS gm
        WHERE gm.GMemberId = @MemberId AND gm.GroupId = @GroupId AND gm.DonorId > 0 AND gm.StatusId IN (1, 2) AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL);

        IF @GroupFound = 0 OR @MyMemberId IS NULL
            SET @Outcome = 2;
        ELSE IF @IsGroupAdmin = 0
            SET @Outcome = 3;
        ELSE IF @TargetDonorId IS NULL
            SET @Outcome = 2;
        ELSE IF @TargetDonorId = @UserId
            SET @Outcome = 6;
        ELSE IF @TargetIsCreator = 1
            SET @Outcome = 5;
        ELSE
        BEGIN
            UPDATE Donor.DonorGroupMembers SET IsDeleted = 1, Deletedby = @UserId, StatusId = 5 WHERE GMemberId = @MemberId;
            SET @Outcome = 1;
        END

        SELECT @Outcome AS Outcome, ISNULL(@GroupId, 0) AS GroupId;
    END
    ELSE IF @ActionId = 12  -- pending invitations
    BEGIN
        SET @Outcome = CASE WHEN @GroupFound = 0 OR @MyMemberId IS NULL THEN 2 WHEN @IsGroupAdmin = 0 THEN 3 ELSE 1 END;

        SELECT @Outcome AS Outcome;

        SELECT n.Id AS InvitationId, n.Email, CASE WHEN iv.UserId IS NULL THEN '' ELSE CONCAT(ISNULL(iv.LastName, ''), ', ', iv.FirstName) END AS InvitedBy,
               n.InvitedOn
        FROM Donor.Ref_NewGroupMemberDetails AS n
        LEFT JOIN dbo.UserDetails AS iv ON iv.UserId = n.InvitedBy
        WHERE @Outcome = 1 AND n.GroupId = @GroupId
          AND EXISTS (SELECT 1 FROM Donor.DonorGroupMembers AS p
                      WHERE p.GroupId = n.GroupId AND p.DonorId = 0 AND p.Email = n.Email AND p.StatusId = 1 AND (p.IsDeleted = 0 OR p.IsDeleted IS NULL))
        ORDER BY n.InvitedOn, n.Id;
    END
    ELSE IF @ActionId = 13  -- delete a pending invitation (both rows)
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @Email = n.Email FROM Donor.Ref_NewGroupMemberDetails AS n WITH (UPDLOCK, HOLDLOCK) WHERE n.Id = @InvitationId AND n.GroupId = @GroupId;

            IF @GroupFound = 0 OR @MyMemberId IS NULL
                SET @Outcome = 2;
            ELSE IF @IsGroupAdmin = 0
                SET @Outcome = 3;
            ELSE IF @Email IS NULL
                SET @Outcome = 2;
            ELSE
            BEGIN
                DELETE FROM Donor.DonorGroupMembers WHERE GroupId = @GroupId AND DonorId = 0 AND Email = @Email AND StatusId = 1;
                DELETE FROM Donor.Ref_NewGroupMemberDetails WHERE Id = @InvitationId AND GroupId = @GroupId;
                SET @Outcome = 1;
            END

            COMMIT TRANSACTION;
            SELECT @Outcome AS Outcome, ISNULL(@GroupId, 0) AS GroupId;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 14  -- mark the caller's own invitation read
    BEGIN
        IF @GroupFound = 0 OR ISNULL(@MyStatusId, 0) <> 1
            SET @Outcome = 2;
        ELSE
        BEGIN
            UPDATE Donor.DonorGroupMembers SET IsReaded = 1 WHERE GMemberId = @MyMemberId;
            SET @Outcome = 1;
        END

        SELECT @Outcome AS Outcome, ISNULL(@GroupId, 0) AS GroupId;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Donor.usp_Membership_Manage
    @ActionId       int,
    @UserId         int,
    @Status         int          = 1,
    @MembershipId   int          = NULL,
    @Accept         bit          = NULL,
    @PageNumber     int          = 1,
    @PageSize       int          = 10,
    @Search         varchar(100) = NULL,
    @SortBy         varchar(50)  = NULL,
    @SortDescending bit          = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Outcome int, @SearchId int = TRY_CAST(@Search AS int);

    IF @ActionId = 1        -- list: one page, then the total count
    BEGIN
        DECLARE @Rows TABLE (MembershipId int NOT NULL, OrganizationId int NOT NULL PRIMARY KEY, Date datetime NULL, ReferredById int NULL, CreatedById int NULL);

        IF @Status = 2      -- invited: Ref rows not accepted, sent by an existing account (legacy joined the inviter)
            INSERT INTO @Rows (MembershipId, OrganizationId, Date, ReferredById, CreatedById)
            SELECT m.RefId, m.OrganizationId, m.ReferredOn, m.ReferredById, m.CreatedById
            FROM Donor.fn_UserOrganization(@UserId) AS m
            WHERE m.IsHome = 0 AND m.IsDeleted = 0 AND m.Isaccepted = 0
              AND EXISTS (SELECT 1 FROM dbo.UserDetails AS iv WHERE iv.UserId = m.ReferredById);
        ELSE                -- referred: the home organisation and the accepted memberships
            INSERT INTO @Rows (MembershipId, OrganizationId, Date, ReferredById, CreatedById)
            SELECT m.RefId, m.OrganizationId, m.ReferredOn, m.ReferredById, m.CreatedById
            FROM Donor.fn_UserOrganization(@UserId) AS m
            WHERE m.IsDeleted = 0 AND m.Isaccepted = 1;

        SELECT r.MembershipId, o.OrganizationId, o.OrganizationName,
               LTRIM(RTRIM(CONCAT(ISNULL(o.PrincipalTitle, ''), ' ', ISNULL(o.PrincipalFirst, ''), ' ', ISNULL(o.PrincipalLast, '')))) AS PrincipalName,
               ISNULL(o.OrgAddress, '') AS Address, ISNULL(o.OrgCity, '') AS City, ISNULL(o.OrgCountry, '') AS Country, ISNULL(o.OrgPostalCode, '') AS ZipCode,
               ISNULL(o.OrgMainPhone, '') AS PhoneNumber, r.Date,
               CASE WHEN r.ReferredById = -1 THEN 'EDV Super Admin'
                    WHEN rf.UserId IS NULL THEN '-'
                    ELSE CONCAT(ISNULL(rf.LastName, ''), ', ', rf.FirstName) END AS ReferredBy
        FROM @Rows AS r
        INNER JOIN dbo.Organizations AS o ON o.OrganizationId = r.OrganizationId
        LEFT JOIN dbo.UserDetails AS rf ON rf.UserId = r.ReferredById
        WHERE @Search IS NULL OR o.OrganizationName LIKE @Search + '%' OR o.OrganizationId = @SearchId
        ORDER BY CASE WHEN @SortBy = 'id' AND @SortDescending = 0 THEN o.OrganizationId END ASC,
                 CASE WHEN @SortBy = 'id' AND @SortDescending = 1 THEN o.OrganizationId END DESC,
                 CASE WHEN @SortBy = 'date' AND @SortDescending = 0 THEN r.Date END ASC,
                 CASE WHEN @SortBy = 'date' AND @SortDescending = 1 THEN r.Date END DESC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('id', 'date') AND @SortDescending = 0 THEN o.OrganizationName END ASC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('id', 'date') AND @SortDescending = 1 THEN o.OrganizationName END DESC,
                 o.OrganizationId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM @Rows AS r
        INNER JOIN dbo.Organizations AS o ON o.OrganizationId = r.OrganizationId
        WHERE @Search IS NULL OR o.OrganizationName LIKE @Search + '%' OR o.OrganizationId = @SearchId
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 2   -- respond to the caller's own invitation
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Donor.fn_UserOrganization(@UserId) AS m
                       WHERE m.RefId = @MembershipId AND m.IsHome = 0 AND m.IsDeleted = 0 AND m.Isaccepted = 0)
            SET @Outcome = 2;
        ELSE
        BEGIN
            IF @Accept = 1
                UPDATE Donor.Ref_DonorDetails SET Isaccepted = 1, JoinedOn = GETDATE() WHERE Ref_DonorId = @MembershipId AND DonorId = @UserId;
            ELSE
                UPDATE Donor.Ref_DonorDetails SET Isaccepted = 2 WHERE Ref_DonorId = @MembershipId AND DonorId = @UserId;

            SET @Outcome = 1;
        END

        SELECT @Outcome AS Outcome, ISNULL(@MembershipId, 0) AS MembershipId;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Donor.usp_Subscription_Manage
    @ActionId       int,
    @UserId         int,
    @OrganizationId int = NULL,
    @GroupId        int = NULL,
    @IsSubscribed   bit = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Outcome int, @IsHome bit;

    IF @ActionId = 1        -- list: the organisations, then the joined groups
    BEGIN
        SELECT o.OrganizationId, o.OrganizationName, CAST(CASE WHEN ISNULL(o.Logo, '') = '' THEN 0 ELSE 1 END AS bit) AS HasLogo, m.Issubscribed AS IsSubscribed
        FROM Donor.fn_UserOrganization(@UserId) AS m
        INNER JOIN dbo.Organizations AS o ON o.OrganizationId = m.OrganizationId
        WHERE m.IsDeleted = 0 AND m.Isaccepted = 1
        ORDER BY o.OrganizationId;

        SELECT g.GroupId, g.GroupName, CAST(ISNULL(g.IsFamilyGroup, 0) AS bit) AS IsFamilyGroup, ISNULL(g.Purpose, '') AS Purpose,
               CAST(ISNULL(gm.Issubscribed, 1) AS bit) AS IsSubscribed
        FROM Donor.DonorGroupMembers AS gm
        INNER JOIN Donor.GroupsDetails AS g ON g.GroupId = gm.GroupId
        WHERE gm.DonorId = @UserId AND gm.StatusId = 2 AND ISNULL(gm.IsGroupMemberExit, 0) = 0 AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL)
          AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL) AND (g.IsOptionCGroup = 0 OR g.IsOptionCGroup IS NULL)
        ORDER BY g.GroupName, g.GroupId;
    END
    ELSE IF @ActionId = 2   -- organisation history
        SELECT CASE WHEN m.ReferredById = -1 AND m.CreatedById = -1 THEN 'EDV Super Admin'
                    WHEN rf.UserId IS NOT NULL THEN CONCAT(ISNULL(rf.LastName, ''), ', ', rf.FirstName)
                    ELSE '-' END AS ReferredBy,
               CASE WHEN (m.ReferredById = -1 AND m.CreatedById = -1) OR rf.UserId IS NOT NULL THEN m.ReferredOn END AS ReferredOn,
               m.JoinedOn
        FROM Donor.fn_UserOrganization(@UserId) AS m
        LEFT JOIN dbo.UserDetails AS rf ON rf.UserId <> @UserId
             AND rf.UserId = CASE WHEN m.ReferredById > 0 THEN m.ReferredById WHEN ISNULL(m.ReferredById, 0) = 0 AND m.CreatedById > 0 THEN m.CreatedById END
        WHERE m.OrganizationId = @OrganizationId AND m.IsDeleted = 0 AND m.Isaccepted = 1;
    ELSE IF @ActionId = 3   -- group history
        SELECT TOP (1) CASE WHEN gm.IsSuperAdmin = 1 OR iv.UserId IS NULL THEN '-' ELSE CONCAT(ISNULL(iv.LastName, ''), ', ', iv.FirstName) END AS ReferredBy,
               CASE WHEN gm.IsSuperAdmin = 1 THEN NULL ELSE gm.InvitedDate END AS ReferredOn, gm.AcceptedDate AS JoinedOn
        FROM Donor.DonorGroupMembers AS gm
        INNER JOIN Donor.GroupsDetails AS g ON g.GroupId = gm.GroupId AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL)
        LEFT JOIN dbo.UserDetails AS iv ON iv.UserId = gm.InvitedBy
        WHERE gm.GroupId = @GroupId AND gm.DonorId = @UserId AND gm.StatusId <> 5 AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL)
        ORDER BY CASE gm.StatusId WHEN 2 THEN 0 ELSE 1 END, gm.GMemberId;
    ELSE IF @ActionId = 4   -- set the organisation subscription
    BEGIN
        SELECT @IsHome = m.IsHome FROM Donor.fn_UserOrganization(@UserId) AS m WHERE m.OrganizationId = @OrganizationId AND m.IsDeleted = 0 AND m.Isaccepted = 1;

        IF @IsHome IS NULL
            SET @Outcome = 2;
        ELSE
        BEGIN
            IF @IsHome = 1
                UPDATE dbo.UserDetails SET Issubscribed = @IsSubscribed, ModifiedDate = GETDATE() WHERE UserId = @UserId AND OrgId = @OrganizationId;
            ELSE
                UPDATE Donor.Ref_DonorDetails SET Issubscribed = @IsSubscribed
                WHERE DonorId = @UserId AND OrgId = @OrganizationId AND Isaccepted = 1 AND (IsDeleted = 0 OR IsDeleted IS NULL);

            SET @Outcome = 1;
        END

        SELECT @Outcome AS Outcome, ISNULL(@OrganizationId, 0) AS OrganizationId;
    END
    ELSE IF @ActionId = 5   -- set the group subscription
    BEGIN
        UPDATE gm SET gm.Issubscribed = @IsSubscribed
        FROM Donor.DonorGroupMembers AS gm
        INNER JOIN Donor.GroupsDetails AS g ON g.GroupId = gm.GroupId AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL)
        WHERE gm.GroupId = @GroupId AND gm.DonorId = @UserId AND gm.StatusId = 2 AND ISNULL(gm.IsGroupMemberExit, 0) = 0 AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL);

        SET @Outcome = CASE WHEN @@ROWCOUNT > 0 THEN 1 ELSE 2 END;
        SELECT @Outcome AS Outcome, ISNULL(@GroupId, 0) AS GroupId;
    END
    ELSE IF @ActionId = 6   -- the logo file of one of the caller's organisations
        SELECT NULLIF(o.Logo, '') AS FileName
        FROM Donor.fn_UserOrganization(@UserId) AS m
        INNER JOIN dbo.Organizations AS o ON o.OrganizationId = m.OrganizationId
        WHERE m.OrganizationId = @OrganizationId AND m.IsDeleted = 0 AND m.Isaccepted = 1;
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Donor.usp_Registration_Manage
    @ActionId  int,
    @OrgId     int          = NULL,
    @Email     varchar(50)  = NULL,
    @FirstName varchar(50)  = NULL,
    @LastName  varchar(50)  = NULL,
    @Password  nvarchar(50) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Today date = CAST(GETDATE() AS date);
    DECLARE @GivenPassword nvarchar(50);
    SET @GivenPassword = @Password;

    IF @ActionId = 1        -- organisations open for sign-up
    BEGIN
        SELECT o.OrganizationId, o.OrganizationName
        FROM dbo.Organizations AS o
        WHERE o.IsDMSAccess = 1 AND (o.DMSStartDate IS NULL OR o.DMSStartDate <= @Today) AND o.DMSEndDate >= @Today
        ORDER BY o.OrganizationName, o.OrganizationId;
    END
    ELSE IF @ActionId = 2   -- check an e-mail
    BEGIN
        DECLARE @CheckUserId int;

        SELECT TOP (1) @CheckUserId = u.UserId
        FROM dbo.UserDetails AS u
        WHERE u.Email = @Email
        ORDER BY CASE WHEN u.IsDeleted = 1 THEN 1 ELSE 0 END, u.UserId;

        SELECT CASE WHEN @CheckUserId IS NULL THEN 'New'
                    WHEN EXISTS (SELECT 1 FROM Donor.fn_UserMembership(@CheckUserId, @Today) AS m WHERE m.OrgId = @OrgId AND m.IsDMSAccess = 1) THEN 'AlreadyMember'
                    ELSE 'Existing' END AS Status;
    END
    ELSE IF @ActionId = 3   -- sign up
    BEGIN
        DECLARE @Outcome int, @ExistingUserId int, @ExistingDeleted bit, @ExistingPassword varbinary(512), @PasswordEncrypted varbinary(512), @NewUserId int;

        BEGIN TRY
            BEGIN TRANSACTION;

            IF NOT EXISTS (SELECT 1 FROM dbo.Organizations AS o
                           WHERE o.OrganizationId = @OrgId AND o.IsDMSAccess = 1
                             AND (o.DMSStartDate IS NULL OR o.DMSStartDate <= @Today) AND o.DMSEndDate >= @Today)
                SET @Outcome = 5;
            ELSE
            BEGIN
                SELECT TOP (1) @ExistingUserId = u.UserId, @ExistingDeleted = CASE WHEN u.IsDeleted = 1 THEN 1 ELSE 0 END, @ExistingPassword = u.PasswordEncrypted
                FROM dbo.UserDetails AS u WITH (UPDLOCK, HOLDLOCK)
                WHERE u.Email = @Email
                ORDER BY CASE WHEN u.IsDeleted = 1 THEN 1 ELSE 0 END, u.UserId;

                IF @ExistingUserId IS NULL
                BEGIN
                    EXEC dbo.usp_Password_Encrypt @Password = @GivenPassword, @PasswordEncrypted = @PasswordEncrypted OUTPUT;

                    INSERT INTO dbo.UserDetails (OrgId, MasterUserId, FirstName, LastName, Email, PasswordEncrypted, CreatedDate, CreatedBy,
                                                 DMSRoleId, IsDMSAccess, IsPublicUserSignUp, IsDeleted, IsLastInsertedRow)
                    VALUES (@OrgId, 0, @FirstName, @LastName, @Email, @PasswordEncrypted, GETDATE(), 0, 3, 1, 1, 0, 0);

                    SET @NewUserId = CAST(SCOPE_IDENTITY() AS int);
                    UPDATE dbo.UserDetails SET CreatedBy = @NewUserId WHERE UserId = @NewUserId;

                    -- pending group invitations of this e-mail (placeholders of Donor.usp_Group_Manage 7) now belong to the new account
                    UPDATE Donor.DonorGroupMembers SET DonorId = @NewUserId, IsNewToSystem = 0
                    WHERE DonorId = 0 AND Email = @Email AND IsNewToSystem = 1 AND StatusId = 1 AND (IsDeleted = 0 OR IsDeleted IS NULL);

                    SET @Outcome = 1;
                END
                ELSE IF @ExistingDeleted = 1
                    SET @Outcome = 6;
                ELSE IF dbo.fn_PasswordMatches(@ExistingPassword, @GivenPassword) = 0
                    SET @Outcome = 4;
                ELSE IF EXISTS (SELECT 1 FROM Donor.fn_UserMembership(@ExistingUserId, @Today) AS m WHERE m.OrgId = @OrgId AND m.IsDMSAccess = 1)
                    SET @Outcome = 3;
                ELSE IF EXISTS (SELECT 1 FROM dbo.UserDetails AS u WHERE u.UserId = @ExistingUserId AND u.OrgId = @OrgId)
                     OR EXISTS (SELECT 1 FROM Donor.Ref_DonorDetails AS r WHERE r.DonorId = @ExistingUserId AND r.OrgId = @OrgId)
                    SET @Outcome = 7;
                ELSE
                BEGIN
                    INSERT INTO Donor.Ref_DonorDetails (DonorId, OrgId, InvitedBy, InvitedOn, IsDeleted, Createdby, IsLastInsertedRow, Isaccepted,
                                                        Issubscribed, DMSRoleId, IsDMSAccess, IsOptionCUser, OptionCUserId)
                    VALUES (@ExistingUserId, @OrgId, 0, GETDATE(), 0, @ExistingUserId, 0, 1, 1, 3, 1, 0, 0);

                    SET @Outcome = 2;
                END
            END

            COMMIT TRANSACTION;
            SELECT @Outcome AS Outcome;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
