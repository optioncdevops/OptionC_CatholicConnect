-- Survey sharing: the Admin's Send Survey to donors and groups of the organisation, one non-guessable link per recipient, the anonymous resolve
-- of a link and its opening after sign-in (Donor phase 5 slice C, PHASE.md 1.1 Q2 "do as legacy"; item D-B.19). Legacy re-specified (read with
-- OBJECT_DEFINITION and the page scripts, analysis Doc/Migration/Donor/Inventory/G_phase5_feedback_surveys_recheck.md 1.10):
-- Donor.ShareSurveyDonorList (the donor and group lists of the Send Survey dialog), Donor.FetchShareSurveyDonorList (the shares and the e-mails),
-- the survey link of LoginController (Login/index?SurveyId=...).
-- Not carried over (defects 1, 5, 9, 16): the organisation, the recipients and the survey name from the browser; a state change by GET; the link
-- with the survey id in clear (now an opaque random token created by the server, kept here as its SHA-256 hash only); a landing that showed
-- nothing; the last send's result as the answer.
-- Kept from the legacy: the share tables Survey.DonorSurveySharedDetails (one row per survey and donor) and Survey.GroupSurveySharedDetails (one
-- row per survey and group), both empty today; the pickers list the donors and groups of the organisation not yet shared; a group stands for its
-- joined, subscribed members; each recipient gets one e-mail with the link (mail is off: the service logs that it would send).
--
-- Objects:
--   Donor.SurveyShareLink (ShareLinkId int IDENTITY PK, TokenHash binary(32) UNIQUE, SurveyId FK Survey.SurveyDetails, OrgId, DonorId (the
--       recipient), SharedBy, CreatedOn datetime2(0); UX_SurveyShareLink_TokenHash, IX_SurveyShareLink_DonorId_SurveyId). The token itself is
--       never stored.
--   UX_DonorSurveySharedDetails_SurveyId_DonorId, UX_GroupSurveySharedDetails_SurveyId_GroupId on the legacy tables (0 rows; each created only
--       when no pair is duplicated).
--   Donor.SurveyShareRecipientList (DonorId int PRIMARY KEY, TokenHash char(64))  table type of ActionId 4.
--   Donor.usp_SurveyShare_Manage (@UserId, @OrgId and @RoleId of the token; the survey of 1 to 4 must be a live, non-EMS event survey of @OrgId
--       and the caller an Admin (@RoleId 2)), @ActionId in ascending order with no gaps:
--       1 = donor picker (DefaultNumber.One; @SurveyId; paged): the accepted, not-deleted Donor (role 3) members of the organisation with an
--           active account, not yet shared the survey (DonorId, DonorName); search = first name, last name or e-mail prefix; sort name; result
--           set 2 TotalCount. No row and a total of 0 out of scope.
--       2 = group picker (DefaultNumber.Two; @SurveyId; paged): the not-deleted groups of the organisation (not OptionC groups) not yet shared
--           (GroupId, GroupName, IsFamilyGroup); search = name prefix; sort name; result set 2 TotalCount.
--       3 = resolve the recipients (DefaultNumber.Three; @SurveyId, @Donors, @Groups as Donor.IdList): result set 1 Outcome (2 when the survey,
--           a donor or a group is out of scope: a donor must be an eligible member as in 1, a group a group as in 2 apart from "not yet
--           shared"); result set 2 the distinct eligible donors (the chosen donors and the joined, subscribed members of the chosen groups) not yet
--           shared the survey (DonorId).
--       4 = share (DefaultNumber.Four; @SurveyId, @Recipients, @Groups): in one transaction, rows read with UPDLOCK, HOLDLOCK: outcome 2 as in 3;
--           else one Survey.DonorSurveySharedDetails row and one Donor.SurveyShareLink row per recipient not yet shared (a recipient shared in
--           the meantime is skipped), one Survey.GroupSurveySharedDetails row per group not yet shared. Answer: Outcome, RecipientCount (the links
--           stored).
--       5 = resolve a link (DefaultNumber.Five; anonymous; @TokenHash): SurveyTitle and OrganizationName of a valid link (the survey live, its
--           event not deleted, the share row not deleted), else no row.
--       6 = open a link (DefaultNumber.Six; Donor; @TokenHash): a valid link whose recipient is the caller -> IsRead = 1 on the share row and the
--           answer SurveyId, EventId; else no row.
--       Any other @ActionId is raised with THROW 50001.
--   Outcome codes: the Application enum SurveyOutcome (script 029).
-- Indexes relied on: the ones above, IX_Ref_DonorDetails_OrgId_DonorId and IX_DonorGroupMembers_DonorId_StatusId (008), the primary keys.
-- Plan check (2026-11-18, SET STATISTICS IO ON, real data): see the phase 5 LOG.md. The 100,000-row seed of rule 0.28 is waived by the owner.
-- Depends on: 008 (Donor.IdList), 009 (Donor.fn_OrganizationMember), 013 (Donor.Event), 029. Safe to run more than once.
-- Run with sqlcmd -C -I -b -d optionccom_ed.

SET NOCOUNT ON;
SET XACT_ABORT ON;

IF OBJECT_ID(N'Donor.SurveyShareLink', N'U') IS NULL
    CREATE TABLE Donor.SurveyShareLink
    (
        ShareLinkId int          IDENTITY(1, 1) NOT NULL CONSTRAINT PK_SurveyShareLink PRIMARY KEY CLUSTERED,
        TokenHash   binary(32)   NOT NULL,
        SurveyId    int          NOT NULL CONSTRAINT FK_SurveyShareLink_SurveyDetails REFERENCES Survey.SurveyDetails (SurveyId),
        OrgId       int          NOT NULL,
        DonorId     int          NOT NULL,
        SharedBy    int          NOT NULL,
        CreatedOn   datetime2(0) NOT NULL CONSTRAINT DF_SurveyShareLink_CreatedOn DEFAULT (SYSDATETIME())
    );
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_SurveyShareLink_TokenHash' AND object_id = OBJECT_ID(N'Donor.SurveyShareLink'))
    CREATE UNIQUE INDEX UX_SurveyShareLink_TokenHash ON Donor.SurveyShareLink (TokenHash);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_SurveyShareLink_DonorId_SurveyId' AND object_id = OBJECT_ID(N'Donor.SurveyShareLink'))
    CREATE INDEX IX_SurveyShareLink_DonorId_SurveyId ON Donor.SurveyShareLink (DonorId, SurveyId);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_DonorSurveySharedDetails_SurveyId_DonorId' AND object_id = OBJECT_ID(N'Survey.DonorSurveySharedDetails'))
   AND NOT EXISTS (SELECT 1 FROM Survey.DonorSurveySharedDetails GROUP BY SurveyId, DonorId HAVING COUNT(*) > 1)
    CREATE UNIQUE INDEX UX_DonorSurveySharedDetails_SurveyId_DonorId ON Survey.DonorSurveySharedDetails (SurveyId, DonorId) INCLUDE (IsRead, IsDeleted);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_GroupSurveySharedDetails_SurveyId_GroupId' AND object_id = OBJECT_ID(N'Survey.GroupSurveySharedDetails'))
   AND NOT EXISTS (SELECT 1 FROM Survey.GroupSurveySharedDetails GROUP BY SurveyId, GroupId HAVING COUNT(*) > 1)
    CREATE UNIQUE INDEX UX_GroupSurveySharedDetails_SurveyId_GroupId ON Survey.GroupSurveySharedDetails (SurveyId, GroupId) INCLUDE (IsDeleted);
GO

IF TYPE_ID(N'Donor.SurveyShareRecipientList') IS NULL
    CREATE TYPE Donor.SurveyShareRecipientList AS TABLE
    (
        DonorId   int      NOT NULL PRIMARY KEY,
        TokenHash char(64) NOT NULL
    );
GO

CREATE OR ALTER PROCEDURE Donor.usp_SurveyShare_Manage
    @ActionId       int,
    @UserId         int,
    @OrgId          int           = NULL,
    @RoleId         int           = NULL,
    @SurveyId       int           = NULL,
    @Donors         Donor.IdList READONLY,
    @Groups         Donor.IdList READONLY,
    @Recipients     Donor.SurveyShareRecipientList READONLY,
    @TokenHash      char(64)      = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         varchar(50)   = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Outcome int = 1, @Found int, @Hash binary(32), @LinkId int, @LinkSurvey int, @LinkDonor int, @LinkOrg int, @Count int = 0;
    DECLARE @Members TABLE (DonorId int NOT NULL PRIMARY KEY);

    -- the survey of 1 to 4: a live event survey of the Admin's organisation
    IF @ActionId IN (1, 2, 3, 4)
    BEGIN
        SELECT @Found = s.SurveyId
        FROM Survey.SurveyDetails AS s
        WHERE s.SurveyId = @SurveyId AND ISNULL(@RoleId, 0) = 2 AND @OrgId > 0 AND s.OrgId = @OrgId
          AND s.IsDeleted = 0 AND s.IsDefault = 0 AND s.EMSEventId IS NULL;

        -- the eligible donors: accepted, not-deleted Donor members with an active account
        IF @Found IS NOT NULL
            INSERT INTO @Members (DonorId)
            SELECT m.UserId
            FROM Donor.fn_OrganizationMember(@OrgId) AS m
            WHERE m.IsDeleted = 0 AND m.IsAccountDeleted = 0 AND m.Isaccepted = 1 AND m.RoleId = 3;
    END

    IF @ActionId = 1        -- donor picker
    BEGIN
        CREATE TABLE #Donors (DonorId int NOT NULL PRIMARY KEY, DonorName varchar(110) NOT NULL);

        INSERT INTO #Donors (DonorId, DonorName)
        SELECT u.UserId, ISNULL(LTRIM(RTRIM(CONCAT(u.FirstName, ' ', u.LastName))), '')
        FROM @Members AS m
        INNER JOIN dbo.UserDetails AS u ON u.UserId = m.DonorId
        WHERE NOT EXISTS (SELECT 1 FROM Survey.DonorSurveySharedDetails AS d WHERE d.SurveyId = @Found AND d.DonorId = m.DonorId AND ISNULL(d.IsDeleted, 0) = 0)
          AND (@Search IS NULL OR u.FirstName LIKE @Search + '%' OR u.LastName LIKE @Search + '%' OR u.Email LIKE @Search + '%');

        SELECT x.DonorId, x.DonorName
        FROM #Donors AS x
        ORDER BY CASE WHEN @SortDescending = 0 THEN x.DonorName END ASC,
                 CASE WHEN @SortDescending = 1 THEN x.DonorName END DESC,
                 x.DonorId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(1) AS TotalCount FROM #Donors;
    END
    ELSE IF @ActionId = 2   -- group picker
    BEGIN
        CREATE TABLE #Groups (GroupId int NOT NULL PRIMARY KEY, GroupName varchar(100) NOT NULL, IsFamilyGroup bit NOT NULL);

        INSERT INTO #Groups (GroupId, GroupName, IsFamilyGroup)
        SELECT g.GroupId, g.GroupName, CAST(ISNULL(g.IsFamilyGroup, 0) AS bit)
        FROM Donor.GroupsDetails AS g
        WHERE @Found IS NOT NULL AND g.OrgId = @OrgId AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL) AND (g.IsOptionCGroup = 0 OR g.IsOptionCGroup IS NULL)
          AND NOT EXISTS (SELECT 1 FROM Survey.GroupSurveySharedDetails AS s WHERE s.SurveyId = @Found AND s.GroupId = g.GroupId AND ISNULL(s.IsDeleted, 0) = 0)
          AND (@Search IS NULL OR g.GroupName LIKE @Search + '%');

        SELECT x.GroupId, x.GroupName, x.IsFamilyGroup
        FROM #Groups AS x
        ORDER BY CASE WHEN @SortDescending = 0 THEN x.GroupName END ASC,
                 CASE WHEN @SortDescending = 1 THEN x.GroupName END DESC,
                 x.GroupId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(1) AS TotalCount FROM #Groups;
    END
    ELSE IF @ActionId IN (3, 4)
    BEGIN
        DECLARE @Chosen TABLE (GroupId int NOT NULL PRIMARY KEY);

        INSERT INTO @Chosen (GroupId)
        SELECT DISTINCT g.GroupId
        FROM @Groups AS c
        INNER JOIN Donor.GroupsDetails AS g ON g.GroupId = c.Id
        WHERE @Found IS NOT NULL AND g.OrgId = @OrgId AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL) AND (g.IsOptionCGroup = 0 OR g.IsOptionCGroup IS NULL);

        IF @Found IS NULL
           OR EXISTS (SELECT 1 FROM @Donors AS d WHERE NOT EXISTS (SELECT 1 FROM @Members AS m WHERE m.DonorId = d.Id))
           OR (SELECT COUNT(*) FROM @Chosen) <> (SELECT COUNT(DISTINCT c.Id) FROM @Groups AS c)
           OR (@ActionId = 4 AND EXISTS (SELECT 1 FROM @Recipients AS r WHERE NOT EXISTS (SELECT 1 FROM @Members AS m WHERE m.DonorId = r.DonorId)))
            SET @Outcome = 2;

        IF @ActionId = 3    -- resolve the recipients
        BEGIN
            SELECT @Outcome AS Outcome;

            SELECT x.DonorId
            FROM
            (
                SELECT d.Id AS DonorId FROM @Donors AS d
                UNION
                SELECT gm.DonorId
                FROM @Chosen AS c
                INNER JOIN Donor.DonorGroupMembers AS gm ON gm.GroupId = c.GroupId
                WHERE gm.StatusId = 2 AND ISNULL(gm.IsGroupMemberExit, 0) = 0 AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL) AND ISNULL(gm.Issubscribed, 1) = 1
            ) AS x
            INNER JOIN @Members AS m ON m.DonorId = x.DonorId
            WHERE @Outcome = 1
              AND NOT EXISTS (SELECT 1 FROM Survey.DonorSurveySharedDetails AS s WHERE s.SurveyId = @Found AND s.DonorId = x.DonorId AND ISNULL(s.IsDeleted, 0) = 0)
            ORDER BY x.DonorId;
        END
        ELSE                -- share
        BEGIN
            DECLARE @New TABLE (DonorId int NOT NULL PRIMARY KEY, TokenHash char(64) NOT NULL);

            BEGIN TRY
                BEGIN TRANSACTION;

                IF @Outcome = 1
                BEGIN
                    INSERT INTO @New (DonorId, TokenHash)
                    SELECT r.DonorId, r.TokenHash
                    FROM @Recipients AS r
                    WHERE NOT EXISTS (SELECT 1 FROM Survey.DonorSurveySharedDetails AS s WITH (UPDLOCK, HOLDLOCK) WHERE s.SurveyId = @Found AND s.DonorId = r.DonorId);

                    INSERT INTO Survey.DonorSurveySharedDetails (SurveyId, DonorId, IsRead, IsDeleted)
                    SELECT @Found, n.DonorId, 0, 0 FROM @New AS n;

                    INSERT INTO Donor.SurveyShareLink (TokenHash, SurveyId, OrgId, DonorId, SharedBy, CreatedOn)
                    SELECT CONVERT(binary(32), n.TokenHash, 2), @Found, @OrgId, n.DonorId, @UserId, SYSDATETIME() FROM @New AS n;

                    SET @Count = (SELECT COUNT(*) FROM @New);

                    INSERT INTO Survey.GroupSurveySharedDetails (SurveyId, GroupId, IsDeleted)
                    SELECT @Found, c.GroupId, 0
                    FROM @Chosen AS c
                    WHERE NOT EXISTS (SELECT 1 FROM Survey.GroupSurveySharedDetails AS s WITH (UPDLOCK, HOLDLOCK) WHERE s.SurveyId = @Found AND s.GroupId = c.GroupId);
                END

                COMMIT TRANSACTION;
                SELECT @Outcome AS Outcome, @Count AS RecipientCount;
            END TRY
            BEGIN CATCH
                IF @@TRANCOUNT > 0
                    ROLLBACK TRANSACTION;

                THROW;
            END CATCH
        END
    END
    ELSE IF @ActionId IN (5, 6)
    BEGIN
        SET @Hash = CONVERT(binary(32), @TokenHash, 2);

        -- a valid link: the survey live, its event not deleted, the share row not deleted
        SELECT @LinkId = l.ShareLinkId, @LinkSurvey = l.SurveyId, @LinkDonor = l.DonorId, @LinkOrg = l.OrgId
        FROM Donor.SurveyShareLink AS l
        INNER JOIN Survey.SurveyDetails AS s ON s.SurveyId = l.SurveyId AND s.OrgId = l.OrgId
        INNER JOIN Donor.Event AS e ON e.EventId = s.EventId AND e.OrgId = s.OrgId
        INNER JOIN Survey.DonorSurveySharedDetails AS d ON d.SurveyId = l.SurveyId AND d.DonorId = l.DonorId
        WHERE l.TokenHash = @Hash AND s.IsDeleted = 0 AND s.EMSEventId IS NULL AND e.IsDeleted = 0 AND ISNULL(d.IsDeleted, 0) = 0;

        IF @ActionId = 5    -- resolve (anonymous): the two names only
            SELECT s.SurveyTitle, ISNULL(o.OrganizationName, '') AS OrganizationName
            FROM Survey.SurveyDetails AS s
            LEFT JOIN dbo.Organizations AS o ON o.OrganizationId = s.OrgId
            WHERE s.SurveyId = @LinkSurvey AND @LinkId IS NOT NULL;
        ELSE                -- open (the recipient only)
        BEGIN
            IF @LinkId IS NOT NULL AND @LinkDonor = @UserId
                UPDATE Survey.DonorSurveySharedDetails SET IsRead = 1 WHERE SurveyId = @LinkSurvey AND DonorId = @UserId;

            SELECT s.SurveyId, s.EventId
            FROM Survey.SurveyDetails AS s
            WHERE s.SurveyId = @LinkSurvey AND @LinkId IS NOT NULL AND @LinkDonor = @UserId;
        END
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
