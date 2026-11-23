-- Event sharing: share links, e-mail and group shares, the anonymous resolve and the accept with the automatic join (Donor phase 4 slice B,
-- PHASE.md 1.1 Q1 to Q5, Q11, Q14 and the owner decision of 2026-11-17; items D-A.12, D-A.36, D-B.4, D-B.7). Legacy re-specified (read with
-- OBJECT_DEFINITION and the page scripts, analysis Doc/Migration/Donor/Inventory/F_phase4_donor_events_recheck.md 1.1, 1.4, 1.8):
-- EncryptionHelper.EDV_EncryptValue links (GetEncryptedLink, ShareEventsToEmail), Donor.DonorRegister and Donor.SaveEventShareTreeView (the
-- referral row and the membership), Donor.SaveSharedEventsViaGroup 1 and 2 (group picker and save), Donor.GetSharedEventsByGroup 1 (Shared Events).
-- Not carried over (defects 1 to 7, 9, 10, 12, 13, 23, 25): the deterministic AES of each id with a passphrase in the source and the anonymous
-- encryption service (now an opaque random token created only by an authenticated call, kept here as its SHA-256 hash; no id in the link); the
-- anonymous referral write; ids and the sharer from the browser; existing users turned away (they now join too, owner decision); the referral level
-- read from any row of the sharer (error 512); state changes through GET; the group save without membership, organisation or status checks; the
-- picker that hid only the caller's own shares; deleted and not fund-raising events in Shared Events.
-- Kept from the legacy: the channel codes (1 Facebook, 2 Twitter, 3 Email, 4 Group); social and e-mail sharing only for an event with
-- IsGlobalShare = 1 (a donor; the Admin's Invite Donors of his own event is not limited); one referral row per (event, receiver) in the legacy
-- Donor.EventShareTreeView with Level = the sharer's level in the event + 1, 2 for a root sharer; a referral joins the receiver to the event's
-- organisation (Donor.Ref_DonorDetails, InvitedBy = the sharer); one share per (event, group) in the legacy Donor.EventsSharedViaGroup with the
-- answer per group (shared, already shared); Shared Events lists the shares in the caller's joined, subscribed groups with the sharer's name.
--
-- Data (2026-11-17): Donor.EventShareTreeView 69 legacy rows, no (EventId, SharedTo) pair twice among EventId > 0 and SharedTo > 0;
-- Donor.EventsSharedViaGroup 14 legacy rows, no (EventId, GroupId) pair twice. Both unique indexes are created only when that still holds, so no
-- legacy row is ever changed. Legacy rows with EventId 0 or SharedTo 0 are ignored by every read.
--
-- Objects:
--   Donor.EventShareLink (ShareLinkId int IDENTITY PK, TokenHash binary(32) UNIQUE, EventId FK Donor.Event, OrgId, SharedBy, Channel tinyint
--       CHECK 1 to 3, RecipientEmail varchar(50) NULL (e-mail only), CreatedOn datetime2(0); UX_EventShareLink_TokenHash,
--       IX_EventShareLink_EventId). The token itself is never stored.
--   UX_EventShareTreeView_EventId_SharedTo  Donor.EventShareTreeView (EventId, SharedTo) UNIQUE WHERE EventId > 0 AND SharedTo > 0.
--   IX_EventShareTreeView_EventId_SharedBy  Donor.EventShareTreeView (EventId, SharedBy) INCLUDE (SharedTo, Level).
--   UX_EventsSharedViaGroup_EventId_GroupId Donor.EventsSharedViaGroup (EventId, GroupId) UNIQUE.
--   IX_EventsSharedViaGroup_GroupId         Donor.EventsSharedViaGroup (GroupId) INCLUDE (EventId, SharedBy, SharedOn).
--   Donor.ShareLinkList (TokenHash char(64) PRIMARY KEY (SHA-256 as hexadecimal), RecipientEmail varchar(50) NULL)  table type of ActionId 1.
--   Donor.usp_EventShare_Manage (@UserId, @OrgId and @RoleId of the token), @ActionId in ascending order with no gaps:
--       1 = create links (DefaultNumber.One; @EventId, @Channel 1 to 3, @Links): the event must be shareable by the caller (a Donor: a
--           fund-raising, not-deleted, not-suspended event of an organisation where he is an accepted, not-deleted, subscribed member with an
--           active licence; an Admin (@RoleId 2): such an event of @OrgId), else outcome 2; a Donor's event with IsGlobalShare = 0 is outcome 3;
--           else one row per link. Answer: Outcome, EventId, LinkCount.
--       2 = resolve (DefaultNumber.Two; @TokenHash): EventName and OrganizationName of a valid link (the event not deleted, fund-raising, not
--           suspended; the organisation's licence active; the sharer still an accepted, not-deleted member of the organisation), else no row.
--       3 = accept (DefaultNumber.Three; @TokenHash): outcome 2 for a link that is not valid (rule of 2); outcome 4 when the caller's only
--           membership row of the organisation is deleted (nothing written); else, in one transaction (rows read with UPDLOCK, HOLDLOCK): the
--           referral row when the caller is not the sharer and has no row for the event (the first referral wins; Level = the sharer's level in
--           the event + 1, else 2; SharedOn = the link's date, HitOn = today, SharedThrough = the link's channel), and the membership: none for
--           the home organisation; a new Donor.Ref_DonorDetails row (accepted, subscribed, role 3, IsDMSAccess 1, InvitedBy the sharer, JoinedOn
--           now; as the phase 1 Admin add and the sign-up join) when there is none; a pending or refused invitation accepted (Isaccepted 1,
--           JoinedOn now; as Donor.usp_Membership_Manage 2). Answer: Outcome, EventId, IsJoined, IsReferred.
--       4 = group picker (DefaultNumber.Four; @EventId): result set 1 the event (EventId, EventName) when the caller may share it (the Donor rule
--           of 1), else no row; result set 2 the caller's joined groups (StatusId 2, not exited, not deleted; group not deleted, not an OptionC
--           group) of the event's organisation where the event is not shared yet (GroupId, GroupName, IsFamilyGroup), by family first then name.
--       5 = share to groups (DefaultNumber.Five; @EventId, @Groups, @Description): outcome 2 (nothing saved) when the event is not shareable or a
--           group is not a joined group of the caller in the event's organisation; else one Donor.EventsSharedViaGroup row per group that has
--           none for the event (SharedBy the caller, SharedOn now), in one transaction. Result set 1 Outcome; result set 2 (GroupId, GroupName,
--           IsShared) per group, by name.
--       6 = shared events (DefaultNumber.Six; paged; @GroupId optional): the shares of fund-raising, not-deleted events in the caller's joined,
--           subscribed groups (group not deleted); search = event name prefix; sort shared (default, newest first), event, group; result set 1
--           one page (GroupId, GroupName, IsFamilyGroup, EventId, EventName, Description, SharedByName, SharedOn, ShareDescription), result set 2
--           TotalCount.
--       Any other @ActionId is raised with THROW 50001.
--   Outcome codes (the Application enum EventShareOutcome): 1 done, 2 not found, 3 not global, 4 membership removed.
-- Indexes relied on: the ones above, IX_Event_OrgId_IsDeleted_StartDate (013), IX_Ref_DonorDetails_DonorId (004),
-- IX_DonorGroupMembers_DonorId_StatusId (008), the primary keys.
-- Plan check (2026-11-17, SET STATISTICS IO ON, real data): see LOG.md. The 100,000-row seed of rule 0.28 is open as for the earlier scripts.
-- Depends on: 008 (Donor.IdList), 012 (Donor.fn_UserOrganization), 013 (Donor.Event). Safe to run more than once.
-- Run with sqlcmd -C -I -b -d optionccom_ed.

SET NOCOUNT ON;
SET XACT_ABORT ON;

IF OBJECT_ID(N'Donor.EventShareLink', N'U') IS NULL
    CREATE TABLE Donor.EventShareLink
    (
        ShareLinkId    int           IDENTITY(1, 1) NOT NULL CONSTRAINT PK_EventShareLink PRIMARY KEY CLUSTERED,
        TokenHash      binary(32)    NOT NULL,
        EventId        int           NOT NULL CONSTRAINT FK_EventShareLink_Event REFERENCES Donor.Event (EventId),
        OrgId          int           NOT NULL,
        SharedBy       int           NOT NULL,
        Channel        tinyint       NOT NULL CONSTRAINT CK_EventShareLink_Channel CHECK (Channel BETWEEN 1 AND 3),
        RecipientEmail varchar(50)   NULL,
        CreatedOn      datetime2(0)  NOT NULL CONSTRAINT DF_EventShareLink_CreatedOn DEFAULT (SYSDATETIME())
    );
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_EventShareLink_TokenHash' AND object_id = OBJECT_ID(N'Donor.EventShareLink'))
    CREATE UNIQUE INDEX UX_EventShareLink_TokenHash ON Donor.EventShareLink (TokenHash);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_EventShareLink_EventId' AND object_id = OBJECT_ID(N'Donor.EventShareLink'))
    CREATE INDEX IX_EventShareLink_EventId ON Donor.EventShareLink (EventId);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_EventShareTreeView_EventId_SharedTo' AND object_id = OBJECT_ID(N'Donor.EventShareTreeView'))
   AND NOT EXISTS (SELECT 1 FROM Donor.EventShareTreeView WHERE EventId > 0 AND SharedTo > 0 GROUP BY EventId, SharedTo HAVING COUNT(*) > 1)
    CREATE UNIQUE INDEX UX_EventShareTreeView_EventId_SharedTo ON Donor.EventShareTreeView (EventId, SharedTo) INCLUDE (SharedBy, Level) WHERE EventId > 0 AND SharedTo > 0;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_EventShareTreeView_EventId_SharedBy' AND object_id = OBJECT_ID(N'Donor.EventShareTreeView'))
    CREATE INDEX IX_EventShareTreeView_EventId_SharedBy ON Donor.EventShareTreeView (EventId, SharedBy) INCLUDE (SharedTo, Level);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_EventsSharedViaGroup_EventId_GroupId' AND object_id = OBJECT_ID(N'Donor.EventsSharedViaGroup'))
   AND NOT EXISTS (SELECT 1 FROM Donor.EventsSharedViaGroup GROUP BY EventId, GroupId HAVING COUNT(*) > 1)
    CREATE UNIQUE INDEX UX_EventsSharedViaGroup_EventId_GroupId ON Donor.EventsSharedViaGroup (EventId, GroupId);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_EventsSharedViaGroup_GroupId' AND object_id = OBJECT_ID(N'Donor.EventsSharedViaGroup'))
    CREATE INDEX IX_EventsSharedViaGroup_GroupId ON Donor.EventsSharedViaGroup (GroupId) INCLUDE (EventId, SharedBy, SharedOn);
GO

IF TYPE_ID(N'Donor.ShareLinkList') IS NULL
    CREATE TYPE Donor.ShareLinkList AS TABLE
    (
        TokenHash      char(64)    NOT NULL PRIMARY KEY,
        RecipientEmail varchar(50) NULL
    );
GO

CREATE OR ALTER PROCEDURE Donor.usp_EventShare_Manage
    @ActionId       int,
    @UserId         int,
    @OrgId          int           = NULL,
    @RoleId         int           = NULL,
    @EventId        int           = NULL,
    @Channel        tinyint       = NULL,
    @Links          Donor.ShareLinkList READONLY,
    @TokenHash      char(64)      = NULL,
    @Groups         Donor.IdList READONLY,
    @GroupId        int           = NULL,
    @Description    varchar(500)  = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         varchar(50)   = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Today date = CAST(GETDATE() AS date);
    DECLARE @Outcome int = 1, @EventOrgId int, @IsGlobal bit, @LinkId int, @Hash binary(32), @SharedBy int, @LinkChannel tinyint, @LinkOn date;
    DECLARE @IsJoined bit = 0, @IsReferred bit = 0, @RefId int, @RefDeleted bit, @RefAccepted int, @HomeOrgId int, @Level int;
    DECLARE @Orgs TABLE (OrganizationId int NOT NULL PRIMARY KEY);

    -- the organisations where a donor may share: home or membership accepted, not deleted, subscribed, with an active licence
    IF @ActionId IN (1, 4, 5) AND ISNULL(@RoleId, 0) <> 2
        INSERT INTO @Orgs (OrganizationId)
        SELECT m.OrganizationId
        FROM Donor.fn_UserOrganization(@UserId) AS m
        INNER JOIN dbo.Organizations AS o ON o.OrganizationId = m.OrganizationId
        WHERE m.IsDeleted = 0 AND m.Isaccepted = 1 AND m.Issubscribed = 1
          AND o.IsDMSAccess = 1 AND (o.DMSStartDate IS NULL OR o.DMSStartDate <= @Today) AND o.DMSEndDate >= @Today;

    IF @ActionId IN (1, 4, 5)
        SELECT @EventOrgId = e.OrgId, @IsGlobal = e.IsGlobalShare
        FROM Donor.Event AS e
        WHERE e.EventId = @EventId AND e.IsDeleted = 0 AND e.IsFundRaising = 1 AND e.StatusId <> 4
          AND ((ISNULL(@RoleId, 0) = 2 AND @ActionId = 1 AND e.OrgId = @OrgId)
               OR (ISNULL(@RoleId, 0) <> 2 AND e.OrgId IN (SELECT g.OrganizationId FROM @Orgs AS g)));

    -- a valid link: the event alive and fund-raising, the licence active, the sharer still a member of the organisation
    IF @ActionId IN (2, 3)
    BEGIN
        SET @Hash = CONVERT(binary(32), @TokenHash, 2);

        SELECT @LinkId = l.ShareLinkId, @EventId = l.EventId, @EventOrgId = l.OrgId, @SharedBy = l.SharedBy, @LinkChannel = l.Channel,
               @LinkOn = CAST(l.CreatedOn AS date)
        FROM Donor.EventShareLink AS l
        INNER JOIN Donor.Event AS e ON e.EventId = l.EventId AND e.OrgId = l.OrgId
        INNER JOIN dbo.Organizations AS o ON o.OrganizationId = l.OrgId
        WHERE l.TokenHash = @Hash
          AND e.IsDeleted = 0 AND e.IsFundRaising = 1 AND e.StatusId <> 4
          AND o.IsDMSAccess = 1 AND (o.DMSStartDate IS NULL OR o.DMSStartDate <= @Today) AND o.DMSEndDate >= @Today
          AND EXISTS (SELECT 1 FROM Donor.fn_UserOrganization(l.SharedBy) AS s WHERE s.OrganizationId = l.OrgId AND s.IsDeleted = 0 AND s.Isaccepted = 1);
    END

    IF @ActionId = 1        -- create links (social, e-mail)
    BEGIN
        IF @EventOrgId IS NULL
            SET @Outcome = 2;
        ELSE IF ISNULL(@RoleId, 0) <> 2 AND @IsGlobal = 0
            SET @Outcome = 3;
        ELSE
            INSERT INTO Donor.EventShareLink (TokenHash, EventId, OrgId, SharedBy, Channel, RecipientEmail, CreatedOn)
            SELECT CONVERT(binary(32), k.TokenHash, 2), @EventId, @EventOrgId, @UserId, @Channel, NULLIF(k.RecipientEmail, ''), SYSDATETIME()
            FROM @Links AS k;

        SELECT @Outcome AS Outcome, ISNULL(@EventId, 0) AS EventId, CASE WHEN @Outcome = 1 THEN (SELECT COUNT(*) FROM @Links) ELSE 0 END AS LinkCount;
    END
    ELSE IF @ActionId = 2   -- resolve (anonymous): the two names only
        SELECT e.EventName, ISNULL(o.OrganizationName, '') AS OrganizationName
        FROM Donor.Event AS e
        INNER JOIN dbo.Organizations AS o ON o.OrganizationId = e.OrgId
        WHERE e.EventId = @EventId AND @LinkId IS NOT NULL;
    ELSE IF @ActionId = 3   -- accept: the referral and the membership
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF @LinkId IS NULL
                SET @Outcome = 2;
            ELSE
            BEGIN
                SELECT @HomeOrgId = u.OrgId FROM dbo.UserDetails AS u WHERE u.UserId = @UserId;

                SELECT TOP (1) @RefId = r.Ref_DonorId, @RefDeleted = CASE WHEN r.IsDeleted = 1 THEN 1 ELSE 0 END, @RefAccepted = ISNULL(r.Isaccepted, 0)
                FROM Donor.Ref_DonorDetails AS r WITH (UPDLOCK, HOLDLOCK)
                WHERE r.DonorId = @UserId AND r.OrgId = @EventOrgId
                ORDER BY CASE WHEN r.IsDeleted = 1 THEN 1 ELSE 0 END, CASE WHEN r.Isaccepted = 1 THEN 0 ELSE 1 END, r.Ref_DonorId;

                IF ISNULL(@HomeOrgId, 0) <> @EventOrgId AND @RefId IS NOT NULL AND @RefDeleted = 1
                    SET @Outcome = 4;
                ELSE
                BEGIN
                    IF ISNULL(@HomeOrgId, 0) <> @EventOrgId AND @RefId IS NULL
                    BEGIN
                        INSERT INTO Donor.Ref_DonorDetails (DonorId, OrgId, InvitedBy, InvitedOn, IsDeleted, Createdby, IsLastInsertedRow, Isaccepted,
                                                            Issubscribed, JoinedOn, DMSRoleId, IsDMSAccess, IsOptionCUser, OptionCUserId, IsDMSRoleChanged)
                        VALUES (@UserId, @EventOrgId, @SharedBy, GETDATE(), 0, @UserId, 0, 1, 1, GETDATE(), 3, 1, 0, 0, 0);
                        SET @IsJoined = 1;
                    END
                    ELSE IF ISNULL(@HomeOrgId, 0) <> @EventOrgId AND @RefAccepted <> 1
                    BEGIN
                        UPDATE Donor.Ref_DonorDetails SET Isaccepted = 1, JoinedOn = GETDATE() WHERE Ref_DonorId = @RefId;
                        SET @IsJoined = 1;
                    END

                    IF @SharedBy <> @UserId
                       AND NOT EXISTS (SELECT 1 FROM Donor.EventShareTreeView AS t WITH (UPDLOCK, HOLDLOCK) WHERE t.EventId = @EventId AND t.SharedTo = @UserId)
                    BEGIN
                        SELECT TOP (1) @Level = t.Level
                        FROM Donor.EventShareTreeView AS t
                        WHERE t.EventId = @EventId AND t.SharedTo = @SharedBy
                        ORDER BY t.SharedId;

                        INSERT INTO Donor.EventShareTreeView (EventId, SharedBy, SharedThrough, SharedTo, SharedOn, HitOn, Level)
                        VALUES (@EventId, @SharedBy, @LinkChannel, @UserId, @LinkOn, @Today, ISNULL(@Level + 1, 2));
                        SET @IsReferred = 1;
                    END
                END
            END

            COMMIT TRANSACTION;
            SELECT @Outcome AS Outcome, CASE WHEN @Outcome IN (1, 4) THEN @EventId ELSE 0 END AS EventId, @IsJoined AS IsJoined, @IsReferred AS IsReferred;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 4   -- group picker: the event, then the caller's joined groups of its organisation without the event
    BEGIN
        SELECT e.EventId, e.EventName FROM Donor.Event AS e WHERE e.EventId = @EventId AND @EventOrgId IS NOT NULL;

        SELECT g.GroupId, g.GroupName, CAST(ISNULL(g.IsFamilyGroup, 0) AS bit) AS IsFamilyGroup
        FROM Donor.DonorGroupMembers AS gm
        INNER JOIN Donor.GroupsDetails AS g ON g.GroupId = gm.GroupId
        WHERE @EventOrgId IS NOT NULL AND gm.DonorId = @UserId AND gm.StatusId = 2 AND ISNULL(gm.IsGroupMemberExit, 0) = 0
          AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL) AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL) AND (g.IsOptionCGroup = 0 OR g.IsOptionCGroup IS NULL)
          AND g.OrgId = @EventOrgId
          AND NOT EXISTS (SELECT 1 FROM Donor.EventsSharedViaGroup AS s WHERE s.EventId = @EventId AND s.GroupId = g.GroupId)
        ORDER BY CASE WHEN g.IsFamilyGroup = 1 THEN 0 ELSE 1 END, g.GroupName, g.GroupId;
    END
    ELSE IF @ActionId = 5   -- share to groups
    BEGIN
        DECLARE @Chosen TABLE (GroupId int NOT NULL PRIMARY KEY, GroupName varchar(100) NOT NULL, IsShared bit NOT NULL DEFAULT 0);

        BEGIN TRY
            BEGIN TRANSACTION;

            INSERT INTO @Chosen (GroupId, GroupName)
            SELECT DISTINCT g.GroupId, g.GroupName
            FROM @Groups AS c
            INNER JOIN Donor.GroupsDetails AS g ON g.GroupId = c.Id
            INNER JOIN Donor.DonorGroupMembers AS gm ON gm.GroupId = g.GroupId
            WHERE gm.DonorId = @UserId AND gm.StatusId = 2 AND ISNULL(gm.IsGroupMemberExit, 0) = 0 AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL)
              AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL) AND (g.IsOptionCGroup = 0 OR g.IsOptionCGroup IS NULL) AND g.OrgId = @EventOrgId;

            IF @EventOrgId IS NULL OR NOT EXISTS (SELECT 1 FROM @Groups)
               OR (SELECT COUNT(*) FROM @Chosen) <> (SELECT COUNT(DISTINCT c.Id) FROM @Groups AS c)
                SET @Outcome = 2;
            ELSE
            BEGIN
                UPDATE c SET c.IsShared = 1
                FROM @Chosen AS c
                WHERE NOT EXISTS (SELECT 1 FROM Donor.EventsSharedViaGroup AS s WITH (UPDLOCK, HOLDLOCK) WHERE s.EventId = @EventId AND s.GroupId = c.GroupId);

                INSERT INTO Donor.EventsSharedViaGroup (EventId, GroupId, SharedBy, Description, SharedOn)
                SELECT @EventId, c.GroupId, @UserId, NULLIF(LTRIM(RTRIM(@Description)), ''), GETDATE()
                FROM @Chosen AS c
                WHERE c.IsShared = 1;
            END

            COMMIT TRANSACTION;
            SELECT @Outcome AS Outcome;
            SELECT c.GroupId, c.GroupName, c.IsShared FROM @Chosen AS c WHERE @Outcome = 1 ORDER BY c.GroupName, c.GroupId;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 6   -- shared events of the caller's joined, subscribed groups
    BEGIN
        CREATE TABLE #Shared (SharedId int NOT NULL PRIMARY KEY, GroupId int NOT NULL, GroupName varchar(100) NOT NULL, EventId int NOT NULL,
                              EventName nvarchar(50) NOT NULL, SharedOn datetime NULL);

        INSERT INTO #Shared (SharedId, GroupId, GroupName, EventId, EventName, SharedOn)
        SELECT s.SharedId, g.GroupId, g.GroupName, e.EventId, e.EventName, s.SharedOn
        FROM Donor.DonorGroupMembers AS gm
        INNER JOIN Donor.GroupsDetails AS g ON g.GroupId = gm.GroupId
        INNER JOIN Donor.EventsSharedViaGroup AS s ON s.GroupId = g.GroupId
        INNER JOIN Donor.Event AS e ON e.EventId = s.EventId
        WHERE gm.DonorId = @UserId AND gm.StatusId = 2 AND ISNULL(gm.IsGroupMemberExit, 0) = 0 AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL)
          AND ISNULL(gm.Issubscribed, 1) = 1 AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL)
          AND e.IsDeleted = 0 AND e.IsFundRaising = 1
          AND (@GroupId IS NULL OR g.GroupId = @GroupId)
          AND (@Search IS NULL OR e.EventName LIKE @Search + N'%');

        CREATE TABLE #Page (RowNo int IDENTITY(1, 1) NOT NULL PRIMARY KEY, SharedId int NOT NULL);

        INSERT INTO #Page (SharedId)
        SELECT x.SharedId
        FROM #Shared AS x
        ORDER BY CASE WHEN @SortBy = 'event' AND @SortDescending = 0 THEN x.EventName END ASC,
                 CASE WHEN @SortBy = 'event' AND @SortDescending = 1 THEN x.EventName END DESC,
                 CASE WHEN @SortBy = 'group' AND @SortDescending = 0 THEN x.GroupName END ASC,
                 CASE WHEN @SortBy = 'group' AND @SortDescending = 1 THEN x.GroupName END DESC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('event', 'group') AND @SortDescending = 0 THEN x.SharedOn END DESC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('event', 'group') AND @SortDescending = 1 THEN x.SharedOn END ASC,
                 x.SharedId DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT x.GroupId, x.GroupName, CAST(ISNULL(g.IsFamilyGroup, 0) AS bit) AS IsFamilyGroup, x.EventId, x.EventName, e.Description,
               NULLIF(LTRIM(RTRIM(CONCAT(u.FirstName, ' ', u.LastName))), '') AS SharedByName, x.SharedOn, s.Description AS ShareDescription
        FROM #Page AS p
        INNER JOIN #Shared AS x ON x.SharedId = p.SharedId
        INNER JOIN Donor.EventsSharedViaGroup AS s ON s.SharedId = x.SharedId
        INNER JOIN Donor.GroupsDetails AS g ON g.GroupId = x.GroupId
        INNER JOIN Donor.Event AS e ON e.EventId = x.EventId
        LEFT JOIN dbo.UserDetails AS u ON u.UserId = s.SharedBy
        ORDER BY p.RowNo;

        SELECT COUNT(1) AS TotalCount FROM #Shared;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
