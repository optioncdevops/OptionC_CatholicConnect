-- Version 2 of Parish.usp_CertificateRequest_Manage (phase 16 step C, script 853; owner go-ahead 2026-12-09, a gap of the master prompt section 6): the
-- issuing parish may return a pending certificate for correction, and the requester corrects the request and resubmits it.
--
-- Parish.CertificateRequestItem     Status 6 Returned For Correction (the check widened to 1..6). A returned item stays open: UX_CertificateRequestItem_Open is
--                                   re-created over Status 1, 2 and 6, so the same entry cannot be asked for again until the item is resubmitted, canceled or
--                                   decided.
-- Parish.CertificateRequestHistory  actions 8 returned for correction and 9 resubmitted (the check widened to 1..9).
--
-- Parish.usp_CertificateRequest_Manage, new ActionIds (1 to 12 as in script 853, except where said):
--   2 = cancel (Two)                 the requester cancels a Pending or a Returned item (was: Pending only)
--   13 = return (Thirteen)           @Id, @Note (required by the validator): staff (not role 10) of the issuing parish return a Pending item for correction;
--                                    notifies the requester
--   14 = resubmit (Fourteen)         @Id, @Purpose, @Remarks: the requester corrects the purpose and the remarks of the request (they belong to the request) and
--                                    sends a Returned item back to Pending; notifies the Admins and Pastor of the issuing parish
-- Result codes as in script 853 plus -7 (the item is not Returned For Correction: resubmit). The open-item checks (add, reissue, eligible entries, release)
-- count status 6 as open.
-- Depends on: 853_Parish_CertificateRequest.sql. Safe to run more than once; run it after every run of 853 (853 puts version 1 and the narrower checks back).
-- Run with sqlcmd -C -I -b (filtered index).

IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_CertificateRequestItem_Status' AND parent_object_id = OBJECT_ID(N'Parish.CertificateRequestItem')
           AND definition NOT LIKE N'%<=(6)%')
BEGIN
    ALTER TABLE Parish.CertificateRequestItem DROP CONSTRAINT CK_CertificateRequestItem_Status;
    ALTER TABLE Parish.CertificateRequestItem ADD CONSTRAINT CK_CertificateRequestItem_Status CHECK (Status BETWEEN 1 AND 6);
END
GO

IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_CertificateRequestHistory_Action' AND parent_object_id = OBJECT_ID(N'Parish.CertificateRequestHistory')
           AND definition NOT LIKE N'%<=(9)%')
BEGIN
    ALTER TABLE Parish.CertificateRequestHistory DROP CONSTRAINT CK_CertificateRequestHistory_Action;
    ALTER TABLE Parish.CertificateRequestHistory ADD CONSTRAINT CK_CertificateRequestHistory_Action CHECK (Action BETWEEN 1 AND 9);
END
GO

IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_CertificateRequestItem_Open' AND object_id = OBJECT_ID(N'Parish.CertificateRequestItem')
           AND filter_definition NOT LIKE N'%6%')
    DROP INDEX UX_CertificateRequestItem_Open ON Parish.CertificateRequestItem;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_CertificateRequestItem_Open' AND object_id = OBJECT_ID(N'Parish.CertificateRequestItem'))
    CREATE UNIQUE INDEX UX_CertificateRequestItem_Open ON Parish.CertificateRequestItem (Kind, EntryId) WHERE Status IN (1, 2, 6);
GO

CREATE OR ALTER PROCEDURE Parish.usp_CertificateRequest_Manage
    @ActionId       int,
    @ParishId       int,
    @UserId         int,
    @RoleId         int                         = NULL,
    @Id             int                         = NULL,
    @Purpose        nvarchar(200)               = NULL,
    @Remarks        nvarchar(500)               = NULL,
    @Items          Parish.CertificateItemType  READONLY,
    @Note           nvarchar(500)               = NULL,
    @TicketId       uniqueidentifier            = NULL,
    @Kind           tinyint                     = NULL,
    @Status         tinyint                     = NULL,
    @PageNumber     int                         = 1,
    @PageSize       int                         = 10,
    @Search         nvarchar(100)               = NULL,
    @SortBy         nvarchar(50)                = NULL,
    @SortDescending bit                         = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Now datetime2(3) = SYSUTCDATETIME();
    DECLARE @RequestKind tinyint = 12, @AdminRoleId int = 1, @PastorRoleId int = 6, @MemberRoleId int = 10;
    DECLARE @TicketMinutes int = 2, @RefillMinutes int = 10;
    DECLARE @SearchPattern nvarchar(402) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL
                                                ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    DECLARE @KindTitle TABLE (Kind tinyint PRIMARY KEY, Title nvarchar(50) NOT NULL);
    INSERT INTO @KindTitle (Kind, Title) VALUES (1, N'Baptism'), (2, N'First Holy Communion'), (3, N'Confirmation'), (4, N'Matrimony');
    DECLARE @StatusTitle TABLE (Status tinyint PRIMARY KEY, Title nvarchar(30) NOT NULL);
    INSERT INTO @StatusTitle (Status, Title) VALUES (1, N'Pending'), (2, N'Approved'), (3, N'Rejected'), (4, N'Viewed'), (5, N'Canceled'), (6, N'Returned For Correction');

    -- The members whose certificates the caller may ask for (F4, the rule of Parish.usp_SacramentalRecord_Manage of script 848).
    DECLARE @OwnMemberId int, @FamilyId int, @IsHead bit = 0;
    DECLARE @Viewable TABLE (MemberId int PRIMARY KEY, FullName nvarchar(210) NOT NULL);
    IF @ActionId IN (1, 3)
    BEGIN
        SELECT TOP (1) @OwnMemberId = m.Id, @FamilyId = m.FamilyId, @IsHead = CASE WHEN f.HeadMemberId = m.Id THEN 1 ELSE 0 END
        FROM Parish.Member AS m
             INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId AND f.IsDeleted = 0
        WHERE m.UserId = @UserId AND m.ParishId = @ParishId AND m.IsDeleted = 0 AND m.IsArchived = 0;

        INSERT INTO @Viewable (MemberId, FullName)
        SELECT m.Id, LTRIM(RTRIM(m.LastName + N', ' + m.FirstName))
        FROM Parish.Member AS m
        WHERE @OwnMemberId IS NOT NULL AND m.FamilyId = @FamilyId AND m.IsDeleted = 0
          AND (m.Id = @OwnMemberId OR (@IsHead = 1 AND m.IsArchived = 0));
    END

    -- The eligible entries (G9): kinds 1 to 4, live, linked to a viewable member, in any parish.
    DECLARE @Eligible TABLE (Kind tinyint NOT NULL, EntryId int NOT NULL, MemberId int NOT NULL, SacramentDate date NULL, Code nvarchar(20) NOT NULL,
                             IssuingParishId int NOT NULL, PRIMARY KEY (Kind, EntryId, MemberId));
    IF @ActionId IN (1, 3)
        INSERT INTO @Eligible (Kind, EntryId, MemberId, SacramentDate, Code, IssuingParishId)
        SELECT 1, b.Id, b.MemberId, b.BaptismDate, b.Code, b.ParishId FROM Parish.Baptism AS b INNER JOIN @Viewable AS v ON v.MemberId = b.MemberId WHERE b.IsDeleted = 0
        UNION ALL
        SELECT 2, e.Id, e.MemberId, e.EucharistDate, e.Code, e.ParishId FROM Parish.Eucharist AS e INNER JOIN @Viewable AS v ON v.MemberId = e.MemberId WHERE e.IsDeleted = 0
        UNION ALL
        SELECT 3, c.Id, c.MemberId, c.ConfirmationDate, c.Code, c.ParishId FROM Parish.Confirmation AS c INNER JOIN @Viewable AS v ON v.MemberId = c.MemberId WHERE c.IsDeleted = 0
        UNION
        SELECT 4, mt.Id, v.MemberId, mt.MarriageDate, mt.Code, mt.ParishId
        FROM Parish.Matrimony AS mt INNER JOIN @Viewable AS v ON v.MemberId IN (mt.GroomMemberId, mt.BrideMemberId) WHERE mt.IsDeleted = 0;

    IF @ActionId = 1
    BEGIN
        DECLARE @NextNumber int, @Code nvarchar(20);
        BEGIN TRY
            BEGIN TRANSACTION;

            -- Every item must be an eligible entry (a Matrimony item takes the first viewable spouse).
            IF NOT EXISTS (SELECT 1 FROM @Items)
               OR EXISTS (SELECT 1 FROM @Items AS x WHERE NOT EXISTS (SELECT 1 FROM @Eligible AS e WHERE e.Kind = x.Kind AND e.EntryId = x.EntryId))
            BEGIN
                COMMIT TRANSACTION;
                SELECT -1 AS Result, CAST(NULL AS int) AS Id;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM @Items AS x INNER JOIN Parish.CertificateRequestItem AS i WITH (UPDLOCK, HOLDLOCK) ON i.Kind = x.Kind AND i.EntryId = x.EntryId AND i.Status IN (1, 2, 6))
            BEGIN
                COMMIT TRANSACTION;
                SELECT -2 AS Result, CAST(NULL AS int) AS Id;
                RETURN;
            END

            UPDATE Parish.CodeCounter WITH (UPDLOCK, HOLDLOCK)
            SET @NextNumber = LastNumber = LastNumber + 1
            WHERE ParishId = @ParishId AND CodeKind = @RequestKind;
            IF @@ROWCOUNT = 0
            BEGIN
                SET @NextNumber = 1;
                INSERT INTO Parish.CodeCounter (ParishId, CodeKind, LastNumber) VALUES (@ParishId, @RequestKind, @NextNumber);
            END
            SET @Code = N'CR' + CASE WHEN @NextNumber < 10000 THEN RIGHT(N'000' + CAST(@NextNumber AS nvarchar(10)), 4) ELSE CAST(@NextNumber AS nvarchar(10)) END;

            INSERT INTO Parish.CertificateRequest (ParishId, Code, RequestedBy, Purpose, Remarks) VALUES (@ParishId, @Code, @UserId, @Purpose, @Remarks);
            SET @Id = CAST(SCOPE_IDENTITY() AS int);

            DECLARE @NewItems TABLE (ItemId int NOT NULL, IssuingParishId int NOT NULL);
            INSERT INTO Parish.CertificateRequestItem (RequestId, Kind, EntryId, MemberId, IssuingParishId)
            OUTPUT inserted.Id, inserted.IssuingParishId INTO @NewItems (ItemId, IssuingParishId)
            SELECT @Id, x.Kind, x.EntryId, e.MemberId, e.IssuingParishId
            FROM @Items AS x
                 CROSS APPLY (SELECT TOP (1) el.MemberId, el.IssuingParishId FROM @Eligible AS el WHERE el.Kind = x.Kind AND el.EntryId = x.EntryId ORDER BY el.MemberId) AS e;

            INSERT INTO Parish.CertificateRequestHistory (ItemId, Action, Note, ByUserId) SELECT ItemId, 1, @Purpose, @UserId FROM @NewItems;

            -- Every active Admin and Pastor of each issuing parish, and the parish's pastor, is told (F11, in-app, ParishId = that parish).
            INSERT INTO Parish.Notification (ParishId, ToUserId, FromUserId, Title, Content, LinkPath)
            SELECT r.ParishId, r.UserId, @UserId, N'New Certificate Request ' + @Code, @Purpose, N'/certificate-approvals'
            FROM (
                SELECT u.ParishId, u.Id AS UserId
                FROM dbo.UserDetails AS u
                WHERE u.ParishId IN (SELECT IssuingParishId FROM @NewItems) AND u.PrimaryRoleId IN (@AdminRoleId, @PastorRoleId) AND u.IsActive = 1 AND u.IsDeleted = 0
                UNION
                SELECT p.Id, p.PastorId FROM dbo.Parish AS p INNER JOIN dbo.UserDetails AS pu ON pu.Id = p.PastorId AND pu.IsActive = 1 AND pu.IsDeleted = 0 WHERE p.Id IN (SELECT IssuingParishId FROM @NewItems)
            ) AS r
            WHERE r.UserId <> @UserId;

            COMMIT TRANSACTION;
            SELECT 1 AS Result, @Id AS Id;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH
        RETURN;
    END

    IF @ActionId IN (2, 7, 8, 9, 13, 14)
    BEGIN
        DECLARE @ItemStatus tinyint, @ItemIssuing int, @ItemKind tinyint, @ItemEntry int, @RequestCode nvarchar(20), @RequesterId int, @RequesterParishId int;
        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @ItemStatus = i.Status, @ItemIssuing = i.IssuingParishId, @ItemKind = i.Kind, @ItemEntry = i.EntryId, @RequestCode = r.Code, @RequesterId = r.RequestedBy,
                   @RequesterParishId = r.ParishId
            FROM Parish.CertificateRequestItem AS i WITH (UPDLOCK, HOLDLOCK)
                 INNER JOIN Parish.CertificateRequest AS r ON r.Id = i.RequestId
            WHERE i.Id = @Id AND ((@ActionId IN (2, 14) AND r.RequestedBy = @UserId) OR (@ActionId NOT IN (2, 14) AND i.IssuingParishId = @ParishId));

            IF @ItemStatus IS NULL
            BEGIN
                COMMIT TRANSACTION;
                SELECT 0 AS Result, @Id AS Id;
                RETURN;
            END

            IF (@ActionId = 9 AND ISNULL(@RoleId, 0) NOT IN (@AdminRoleId, @PastorRoleId)) OR (@ActionId IN (7, 8, 13) AND ISNULL(@RoleId, @MemberRoleId) = @MemberRoleId)
            BEGIN
                COMMIT TRANSACTION;
                SELECT -4 AS Result, @Id AS Id;
                RETURN;
            END

            IF @ActionId = 9 AND @ItemStatus <> 4
            BEGIN
                COMMIT TRANSACTION;
                SELECT -5 AS Result, @Id AS Id;
                RETURN;
            END

            -- A reissue must not open a second request of the same entry (the member may have asked again after the view).
            IF @ActionId = 9 AND EXISTS (SELECT 1 FROM Parish.CertificateRequestItem AS o WITH (UPDLOCK, HOLDLOCK) WHERE o.Kind = @ItemKind AND o.EntryId = @ItemEntry AND o.Id <> @Id AND o.Status IN (1, 2, 6))
            BEGIN
                COMMIT TRANSACTION;
                SELECT -2 AS Result, @Id AS Id;
                RETURN;
            END

            -- A decision or a return needs a Pending item; a cancel a Pending or Returned item; a resubmit a Returned item.
            IF (@ActionId IN (7, 8, 13) AND @ItemStatus <> 1) OR (@ActionId = 2 AND @ItemStatus NOT IN (1, 6))
            BEGIN
                COMMIT TRANSACTION;
                SELECT -3 AS Result, @Id AS Id;
                RETURN;
            END
            IF @ActionId = 14 AND @ItemStatus <> 6
            BEGIN
                COMMIT TRANSACTION;
                SELECT -7 AS Result, @Id AS Id;
                RETURN;
            END

            UPDATE Parish.CertificateRequestItem
            SET Status = CASE @ActionId WHEN 2 THEN 5 WHEN 7 THEN 2 WHEN 8 THEN 3 WHEN 13 THEN 6 WHEN 14 THEN 1 ELSE 2 END,
                DecidedBy = CASE WHEN @ActionId IN (7, 8, 13) THEN @UserId WHEN @ActionId = 14 THEN NULL ELSE DecidedBy END,
                DecidedAt = CASE WHEN @ActionId IN (7, 8, 13) THEN @Now WHEN @ActionId = 14 THEN NULL ELSE DecidedAt END,
                DecisionNote = CASE WHEN @ActionId IN (7, 8, 13) THEN @Note WHEN @ActionId = 14 THEN NULL ELSE DecisionNote END,
                ViewedBy = CASE WHEN @ActionId = 9 THEN NULL ELSE ViewedBy END,
                ViewedAt = CASE WHEN @ActionId = 9 THEN NULL ELSE ViewedAt END,
                ViewTicketId = CASE WHEN @ActionId = 9 THEN NULL ELSE ViewTicketId END,
                ReissueCount = ReissueCount + CASE WHEN @ActionId = 9 THEN 1 ELSE 0 END
            WHERE Id = @Id;

            -- A resubmit corrects the purpose and the remarks of the request (they belong to the request, so its other items show them too).
            IF @ActionId = 14
                UPDATE r
                SET r.Purpose = @Purpose, r.Remarks = @Remarks
                FROM Parish.CertificateRequest AS r INNER JOIN Parish.CertificateRequestItem AS i ON i.RequestId = r.Id
                WHERE i.Id = @Id;

            INSERT INTO Parish.CertificateRequestHistory (ItemId, Action, Note, ByUserId)
            VALUES (@Id, CASE @ActionId WHEN 2 THEN 6 WHEN 7 THEN 2 WHEN 8 THEN 3 WHEN 13 THEN 8 WHEN 14 THEN 9 ELSE 5 END, CASE WHEN @ActionId = 14 THEN @Purpose ELSE @Note END, @UserId);

            -- The requester is told a decision or a reissue (F11, ParishId = the requester's parish).
            IF @ActionId IN (7, 8, 9, 13) AND @RequesterId <> @UserId
                INSERT INTO Parish.Notification (ParishId, ToUserId, FromUserId, Title, Content, LinkPath)
                SELECT @RequesterParishId, @RequesterId, @UserId,
                       N'Certificate Request ' + @RequestCode + N': ' + k.Title + N' '
                       + CASE @ActionId WHEN 7 THEN N'Approved' WHEN 8 THEN N'Rejected' WHEN 13 THEN N'Returned For Correction' ELSE N'Reissued' END,
                       @Note, N'/certificate-requests'
                FROM @KindTitle AS k WHERE k.Kind = @ItemKind;

            -- A resubmitted item goes back to the issuing parish: its Admins and Pastor are told (F11).
            IF @ActionId = 14
                INSERT INTO Parish.Notification (ParishId, ToUserId, FromUserId, Title, Content, LinkPath)
                SELECT r.ParishId, r.UserId, @UserId, N'Certificate Request ' + @RequestCode + N': ' + k.Title + N' Resubmitted', @Purpose, N'/certificate-approvals'
                FROM (
                    SELECT u.ParishId, u.Id AS UserId FROM dbo.UserDetails AS u
                    WHERE u.ParishId = @ItemIssuing AND u.PrimaryRoleId IN (@AdminRoleId, @PastorRoleId) AND u.IsActive = 1 AND u.IsDeleted = 0
                    UNION
                    SELECT p.Id, p.PastorId FROM dbo.Parish AS p INNER JOIN dbo.UserDetails AS pu ON pu.Id = p.PastorId AND pu.IsActive = 1 AND pu.IsDeleted = 0 WHERE p.Id = @ItemIssuing
                ) AS r
                CROSS JOIN @KindTitle AS k
                WHERE k.Kind = @ItemKind AND r.UserId <> @UserId;

            COMMIT TRANSACTION;
            SELECT 1 AS Result, @Id AS Id;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        SELECT x.Kind, k.Title AS KindName, x.EntryId, x.MemberId, v.FullName AS MemberName, x.SacramentDate, x.Code, p.Name AS IssuingParishName,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM Parish.CertificateRequestItem AS i WHERE i.Kind = x.Kind AND i.EntryId = x.EntryId AND i.Status IN (1, 2, 6)) THEN 1 ELSE 0 END AS bit) AS HasOpenItem
        FROM @Eligible AS x
             INNER JOIN @Viewable AS v ON v.MemberId = x.MemberId
             INNER JOIN @KindTitle AS k ON k.Kind = x.Kind
             INNER JOIN dbo.Parish AS p ON p.Id = x.IssuingParishId
        ORDER BY v.FullName, x.MemberId, x.Kind, x.EntryId;
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        SELECT h.Id, h.Action, h.Note, LTRIM(RTRIM(ISNULL(u.LastName, N'') + N', ' + ISNULL(u.FirstName, N''))) AS ByName, h.At
        FROM Parish.CertificateRequestHistory AS h
             INNER JOIN Parish.CertificateRequestItem AS i ON i.Id = h.ItemId
             INNER JOIN Parish.CertificateRequest AS r ON r.Id = i.RequestId
             LEFT JOIN dbo.UserDetails AS u ON u.Id = h.ByUserId
        WHERE h.ItemId = @Id
          AND (r.RequestedBy = @UserId OR (i.IssuingParishId = @ParishId AND ISNULL(@RoleId, @MemberRoleId) <> @MemberRoleId))
        ORDER BY h.At DESC, h.Id DESC;
        RETURN;
    END

    IF @ActionId IN (5, 6)
    BEGIN
        DECLARE @Rows TABLE (Id int NOT NULL PRIMARY KEY, RequestId int NOT NULL, Code nvarchar(20) NOT NULL, RequestedAt datetime2(3) NOT NULL,
                             RequesterName nvarchar(210) NULL, Purpose nvarchar(200) NOT NULL, Kind tinyint NOT NULL, KindName nvarchar(50) NOT NULL,
                             EntryId int NOT NULL, EntryCode nvarchar(20) NULL, MemberId int NOT NULL, MemberName nvarchar(210) NULL, IssuingParishId int NOT NULL,
                             IssuingParishName nvarchar(200) NOT NULL, Status tinyint NOT NULL, StatusName nvarchar(30) NOT NULL, DecidedAt datetime2(3) NULL,
                             DecisionNote nvarchar(500) NULL, ViewedAt datetime2(3) NULL, ReissueCount int NOT NULL);

        INSERT INTO @Rows (Id, RequestId, Code, RequestedAt, RequesterName, Purpose, Kind, KindName, EntryId, EntryCode, MemberId, MemberName, IssuingParishId,
                           IssuingParishName, Status, StatusName, DecidedAt, DecisionNote, ViewedAt, ReissueCount)
        SELECT i.Id, r.Id, r.Code, r.RequestedAt, NULLIF(LTRIM(RTRIM(ISNULL(u.LastName, N'') + N', ' + ISNULL(u.FirstName, N''))), N','), r.Purpose, i.Kind, k.Title,
               i.EntryId, en.Code, i.MemberId, LTRIM(RTRIM(m.LastName + N', ' + m.FirstName)), i.IssuingParishId, p.Name, i.Status, s.Title, i.DecidedAt,
               i.DecisionNote, i.ViewedAt, i.ReissueCount
        FROM Parish.CertificateRequestItem AS i
             INNER JOIN Parish.CertificateRequest AS r ON r.Id = i.RequestId
             INNER JOIN @KindTitle AS k ON k.Kind = i.Kind
             INNER JOIN @StatusTitle AS s ON s.Status = i.Status
             INNER JOIN dbo.Parish AS p ON p.Id = i.IssuingParishId
             LEFT JOIN dbo.UserDetails AS u ON u.Id = r.RequestedBy
             LEFT JOIN Parish.Member AS m ON m.Id = i.MemberId
             OUTER APPLY (SELECT TOP (1) c.Code
                          FROM (SELECT b.Code FROM Parish.Baptism AS b WHERE i.Kind = 1 AND b.Id = i.EntryId
                                UNION ALL SELECT e.Code FROM Parish.Eucharist AS e WHERE i.Kind = 2 AND e.Id = i.EntryId
                                UNION ALL SELECT c2.Code FROM Parish.Confirmation AS c2 WHERE i.Kind = 3 AND c2.Id = i.EntryId
                                UNION ALL SELECT mt.Code FROM Parish.Matrimony AS mt WHERE i.Kind = 4 AND mt.Id = i.EntryId) AS c) AS en
        WHERE ((@ActionId = 5 AND r.RequestedBy = @UserId) OR (@ActionId = 6 AND i.IssuingParishId = @ParishId AND ISNULL(@RoleId, @MemberRoleId) <> @MemberRoleId))
          AND (@Status IS NULL OR i.Status = @Status)
          AND (@SearchPattern IS NULL OR r.Code LIKE @SearchPattern OR k.Title LIKE @SearchPattern OR m.LastName + N', ' + m.FirstName LIKE @SearchPattern
               OR p.Name LIKE @SearchPattern OR en.Code LIKE @SearchPattern OR r.Purpose LIKE @SearchPattern
               OR ISNULL(u.LastName, N'') + N', ' + ISNULL(u.FirstName, N'') LIKE @SearchPattern)
        OPTION (RECOMPILE);

        SELECT Id, RequestId, Code, RequestedAt, RequesterName, Purpose, Kind, KindName, EntryId, EntryCode, MemberId, MemberName, IssuingParishId,
               IssuingParishName, Status, StatusName, DecidedAt, DecisionNote, ViewedAt, ReissueCount
        FROM @Rows
        ORDER BY CASE WHEN @SortBy = N'code' AND @SortDescending = 0 THEN Code END ASC,
                 CASE WHEN @SortBy = N'code' AND @SortDescending = 1 THEN Code END DESC,
                 CASE WHEN @SortBy = N'memberName' AND @SortDescending = 0 THEN MemberName END ASC,
                 CASE WHEN @SortBy = N'memberName' AND @SortDescending = 1 THEN MemberName END DESC,
                 CASE WHEN @SortBy = N'requesterName' AND @SortDescending = 0 THEN RequesterName END ASC,
                 CASE WHEN @SortBy = N'requesterName' AND @SortDescending = 1 THEN RequesterName END DESC,
                 CASE WHEN @SortBy = N'kindName' AND @SortDescending = 0 THEN KindName END ASC,
                 CASE WHEN @SortBy = N'kindName' AND @SortDescending = 1 THEN KindName END DESC,
                 CASE WHEN @SortBy = N'issuingParishName' AND @SortDescending = 0 THEN IssuingParishName END ASC,
                 CASE WHEN @SortBy = N'issuingParishName' AND @SortDescending = 1 THEN IssuingParishName END DESC,
                 CASE WHEN @SortBy = N'statusName' AND @SortDescending = 0 THEN StatusName END ASC,
                 CASE WHEN @SortBy = N'statusName' AND @SortDescending = 1 THEN StatusName END DESC,
                 CASE WHEN @SortBy = N'requestedAt' AND @SortDescending = 0 THEN RequestedAt END ASC,
                 CASE WHEN ISNULL(@SortBy, N'requestedAt') NOT IN (N'code', N'memberName', N'requesterName', N'kindName', N'issuingParishName', N'statusName')
                           AND NOT (@SortBy = N'requestedAt' AND @SortDescending = 0) THEN RequestedAt END DESC,
                 Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(1) AS TotalCount FROM @Rows;
        RETURN;
    END

    IF @ActionId = 10
    BEGIN
        DECLARE @TicketKind tinyint, @TicketStatus tinyint, @TicketIssuing int, @NewTicket uniqueidentifier = NEWID();
        SELECT @TicketKind = i.Kind, @TicketStatus = i.Status, @TicketIssuing = i.IssuingParishId
        FROM Parish.CertificateRequestItem AS i
             INNER JOIN Parish.CertificateRequest AS r ON r.Id = i.RequestId
        WHERE i.Id = @Id AND r.RequestedBy = @UserId;

        IF @TicketKind IS NULL
        BEGIN
            SELECT 0 AS Result, CAST(NULL AS uniqueidentifier) AS TicketId, CAST(NULL AS tinyint) AS Kind, CAST(NULL AS varchar(30)) AS TemplateCode;
            RETURN;
        END

        IF @TicketStatus <> 2
        BEGIN
            SELECT -6 AS Result, CAST(NULL AS uniqueidentifier) AS TicketId, @TicketKind AS Kind, CAST(NULL AS varchar(30)) AS TemplateCode;
            RETURN;
        END

        INSERT INTO Parish.CertificateViewTicket (Id, ItemId, UserId, ExpiresAt) VALUES (@NewTicket, @Id, @UserId, DATEADD(MINUTE, @TicketMinutes, @Now));

        -- The layout the issuing parish prints with (its Report Settings choice, else the default); a parish's own template falls back to its base layout.
        SELECT 1 AS Result, @NewTicket AS TicketId, @TicketKind AS Kind,
               COALESCE((SELECT TOP (1) CASE WHEN t.ParishId IS NULL THEN t.Code ELSE t.BaseCode END
                         FROM Parish.ParishCertificateTemplate AS pt
                              INNER JOIN Parish.CertificateTemplate AS t ON t.Id = pt.TemplateId AND t.IsActive = 1
                         WHERE pt.ParishId = @TicketIssuing AND pt.SacramentType = @TicketKind),
                        (SELECT TOP (1) t.Code FROM Parish.CertificateTemplate AS t WHERE t.SacramentType = @TicketKind AND t.IsDefault = 1 AND t.IsActive = 1 ORDER BY t.SortOrder, t.Id)) AS TemplateCode;
        RETURN;
    END

    IF @ActionId = 11
    BEGIN
        DECLARE @ClaimItem int, @FirstClaim bit = 0;
        BEGIN TRY
            BEGIN TRANSACTION;

            -- The gate: one conditional UPDATE of the item; of two concurrent claims (or two tickets of the same item) only one finds it Approved.
            UPDATE i
            SET i.Status = 4, i.ViewedBy = @UserId, i.ViewedAt = @Now, i.ViewTicketId = @TicketId, @ClaimItem = i.Id
            FROM Parish.CertificateRequestItem AS i
                 INNER JOIN Parish.CertificateViewTicket AS t ON t.ItemId = i.Id
            WHERE t.Id = @TicketId AND t.UserId = @UserId AND t.UsedAt IS NULL AND t.ExpiresAt > @Now AND i.Status = 2 AND i.Kind = @Kind;

            IF @ClaimItem IS NOT NULL
            BEGIN
                SET @FirstClaim = 1;
                UPDATE Parish.CertificateViewTicket SET UsedAt = @Now WHERE Id = @TicketId;
                INSERT INTO Parish.CertificateRequestHistory (ItemId, Action, ByUserId) VALUES (@ClaimItem, 4, @UserId);
            END
            ELSE
                -- The same viewer asking for the data again: the item viewed with this ticket, by this user, within the refill window.
                SELECT @ClaimItem = i.Id
                FROM Parish.CertificateRequestItem AS i
                     INNER JOIN Parish.CertificateViewTicket AS t ON t.Id = i.ViewTicketId
                WHERE i.ViewTicketId = @TicketId AND i.Status = 4 AND i.Kind = @Kind AND t.UserId = @UserId AND t.UsedAt > DATEADD(MINUTE, -@RefillMinutes, @Now);

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT CASE WHEN @ClaimItem IS NULL THEN 0 ELSE 1 END AS Result, @FirstClaim AS IsFirstClaim, i.Kind, i.EntryId, i.IssuingParishId
        FROM (SELECT 1 AS One) AS d
             LEFT JOIN Parish.CertificateRequestItem AS i ON i.Id = @ClaimItem;
        RETURN;
    END

    IF @ActionId = 12
    BEGIN
        DECLARE @ReleasedItem int, @ReleaseMinutes int = 1;
        BEGIN TRY
            BEGIN TRANSACTION;

            UPDATE i
            SET i.Status = 2, i.ViewedBy = NULL, i.ViewedAt = NULL, i.ViewTicketId = NULL, @ReleasedItem = i.Id
            FROM Parish.CertificateRequestItem AS i
                 INNER JOIN Parish.CertificateViewTicket AS t ON t.Id = i.ViewTicketId
            WHERE i.ViewTicketId = @TicketId AND i.Status = 4 AND t.UserId = @UserId AND i.ViewedAt = t.UsedAt AND t.UsedAt > DATEADD(MINUTE, -@ReleaseMinutes, @Now)
              AND NOT EXISTS (SELECT 1 FROM Parish.CertificateRequestItem AS o WHERE o.Kind = i.Kind AND o.EntryId = i.EntryId AND o.Id <> i.Id AND o.Status IN (1, 2, 6));

            IF @ReleasedItem IS NOT NULL
                INSERT INTO Parish.CertificateRequestHistory (ItemId, Action, ByUserId) VALUES (@ReleasedItem, 7, @UserId);

            COMMIT TRANSACTION;
            SELECT CASE WHEN @ReleasedItem IS NULL THEN 0 ELSE 1 END AS Result, @ReleasedItem AS Id;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH
        RETURN;
    END;

    THROW 50001, 'Unknown ActionId.', 1;
END
GO
