-- The mass requests of a parish (Parish phase 14 step P14-B, owner decision O7 of 2026-11-19: Doc/Migration/OptionCDioceseApi/03-implementation-plan.md
-- sections 1, 4.2, 4.3; legacy analysis Doc/Migration/ParishPortal/Inventory/D_ministries_worship.md 2.7, the approval of A_auth_shell_dashboard_admin.md 3.5
-- and report 75 of F_reports_print_export.md 1.4). Replaces the heap [Parish].[MassRequest] (no key, no index) and [Parish].[GetMassRequestDetails],
-- [SaveMassRequestDetails] (actions 1 to 3), [DeleteMassRequestDetails], [GetMassRequestUserDetails], [GetMassRequestSupportData] and
-- [GetMassRequestDetailsReport]. Legacy defects fixed here: the "only while Requested" rule and the member's own rows were checked in the browser only (MR-1);
-- two visitors could not ask for the same date because every visitor had UserId 0 (MR-2: visitors are not compared); PaidDate was written on a rejection too
-- (MR-3: the amount is kept only with an approval, the decision time in DecidedAt); the report ignored @ParishId and listed every parish (now the list action,
-- scoped to the parish); a rejected request no longer blocks a new request for the same member and date.
--
-- Table
--   Parish.MassRequest   one request: the parish of the token (ParishId) and the church of the mass (the parish or one of its live mission parishes), the
--                        requester kind (1 Family, 2 Visitor, 3 Member: the legacy RequestBy ids), the member and family for kinds 1 and 3, the requester's
--                        names (typed for a visitor, copied from the member otherwise, so the list is searched without a join), e-mail, mobile, dedicated
--                        to, intention, first and second choice date, additional information, the status (1 Requested, 2 Approved, 3 Rejected), the
--                        amount recorded with an approval (decimal(18,2), no payment transaction, as the legacy), the reason of a rejection, the decider and
--                        the decision time; soft delete, audit.
--
-- Parish.usp_MassRequest_Manage, @ActionId in ascending order with no gaps. @ParishId, @UserId and @RoleId are the token's; a caller of role 10 (Member) acts
-- only on the requests of the own member (Parish.Member.UserId = @UserId in the parish), is always the requester (kind 3) and may not decide:
--   1 = insert (DefaultNumber.One)    Result: the new Id, or 0 (the church is not the parish or one of its live mission parishes, or the member is not a live
--                                     member of the parish), -7 a role 10 caller who is not a member of the parish, -6 the requester does not fit the kind (a
--                                     visitor without both names, a family request whose member is not of the family), -3 the second choice date is not after
--                                     the first, -8 no e-mail or mobile (typed, or of the member), -99 the member already has a live request (not rejected) for
--                                     the same first choice date
--   2 = update (Two)                  Result: 1, 0 (not a live request of the parish, or not the caller's own for role 10), -98 the request is no longer
--                                     Requested, -7, -6, -3, -8, -99 (the row itself excluded)
--   3 = delete (Three)                soft delete; Result: 1, 0, -98 (only a Requested request may be deleted; the legacy did not check it on the server)
--   4 = get by id (Four)              the request with the church, family and decider names and AdditionalInformation, or no row
--   5 = list (Five)                   one page (filters @Status, @ChurchId, @FromDate / @ToDate on the request date; search: a prefix of the requester's first or
--                                     last name, the dedicated to or the intention; sortBy requestedAt (default, newest first; ascending only when asked),
--                                     firstChoiceDate, requesterName, status, intention; Id DESC as the tie-breaker), then the count. Also the rows of report 75
--   6 = decide (Six)                  approve (@Status 2, @PaymentAmount kept) or reject (@Status 3, @DecisionReason kept); Result: 1 with the mail values of the
--                                     request (e-mail, names, intention, dedicated to, dates, church, amount, reason), 0, -98 already decided, -5 a role 10 caller
--   7 = options (Seven)               two result sets: the churches (the parish first, then its live mission parishes by name); for a role 10 caller the own
--                                     member (member, family, names, e-mail, mobile), otherwise no row
--   8 = member lookup (Eight)         one page of the live, active members of the parish (search: a prefix of the last name, the code or the family name;
--                                     by last name, first name, Id) with the family, e-mail (the member's, else the login) and mobile, then the count; no row
--                                     for a role 10 caller
-- Depends on: 062_Parish_MissionParish.sql (dbo.Parish.MainParishId), 064_Parish_People.sql (Parish.Family, Parish.Member). Safe to run more than once. Run
-- with sqlcmd -I.
-- Indexes: IX_MassRequest_List (ParishId, CreatedAt DESC, Id DESC, covering the list), IX_MassRequest_MemberId (the duplicate check and the role 10 list),
-- IX_MassRequest_FamilyId, IX_MassRequest_ChurchId (foreign keys); UX_Member_UserId and IX_Member_List of script 064 for the own member and the lookup.
-- Plan check (2026-11-19, Source/Tests/Database/Parish/phase-14-owner-menu-mass-requests/db-plan-149-mass-request.sql: one parish with 10,000 families,
-- 100,000 members and 100,000 requests, inserted and rolled back; the times include the OPTION (RECOMPILE) compiles): list page 1 of 20 7 reads for the page
-- and 2,712 for the count (62 ms); page 5,000 2,425 + 2,712 (78 ms); status 1 and one month of request dates, 100 rows (the report shape) 11 + 75 (276 ms);
-- search "Last12" sorted by first choice date 2,425 + 2,425 (a range scan of the parish's rows of IX_MassRequest_List, 854 ms; a parish makes a few hundred
-- requests a year); the role 10 list: own member 2 reads (UX_Member_UserId), page 50 + count 10 (167 ms); get by id 3 reads; the insert duplicate check 2 + 2
-- (125 ms); member lookup page 1 71 + 2,333 for the count (79 ms), search "Last123" 9 reads for the three seeks + 321 + 321 (562 ms).

IF OBJECT_ID(N'Parish.MassRequest', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.MassRequest
    (
        Id                    int           IDENTITY (1, 1) NOT NULL,
        ParishId              int           NOT NULL,
        ChurchId              int           NOT NULL,
        RequesterKind         tinyint       NOT NULL,
        FamilyId              int           NULL,
        MemberId              int           NULL,
        FirstName             nvarchar(100) NOT NULL,
        LastName              nvarchar(100) NOT NULL,
        Email                 nvarchar(255) NOT NULL,
        Mobile                nvarchar(20)  NOT NULL,
        DedicatedTo           nvarchar(100) NULL,
        Intention             nvarchar(100) NOT NULL,
        FirstChoiceDate       date          NOT NULL,
        SecondChoiceDate      date          NULL,
        AdditionalInformation nvarchar(255) NULL,
        Status                tinyint       NOT NULL CONSTRAINT DF_MassRequest_Status DEFAULT (1),
        PaymentAmount         decimal(18,2) NULL,
        DecisionReason        nvarchar(500) NULL,
        DecidedBy             int           NULL,
        DecidedAt             datetime2(3)  NULL,
        IsDeleted             bit           NOT NULL CONSTRAINT DF_MassRequest_IsDeleted DEFAULT (0),
        CreatedBy             int           NULL,
        CreatedAt             datetime2(3)  NOT NULL CONSTRAINT DF_MassRequest_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy             int           NULL,
        UpdatedAt             datetime2(3)  NULL,
        CONSTRAINT PK_MassRequest PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_MassRequest_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_MassRequest_Church FOREIGN KEY (ChurchId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_MassRequest_Family FOREIGN KEY (FamilyId) REFERENCES Parish.Family (Id),
        CONSTRAINT FK_MassRequest_Member FOREIGN KEY (MemberId) REFERENCES Parish.Member (Id),
        CONSTRAINT CK_MassRequest_Requester CHECK ((RequesterKind = 2 AND FamilyId IS NULL AND MemberId IS NULL)
                                                   OR (RequesterKind IN (1, 3) AND FamilyId IS NOT NULL AND MemberId IS NOT NULL)),
        CONSTRAINT CK_MassRequest_Status CHECK (Status IN (1, 2, 3)),
        CONSTRAINT CK_MassRequest_SecondChoiceDate CHECK (SecondChoiceDate IS NULL OR SecondChoiceDate > FirstChoiceDate),
        CONSTRAINT CK_MassRequest_PaymentAmount CHECK (PaymentAmount IS NULL OR PaymentAmount >= 0)
    );
    CREATE INDEX IX_MassRequest_List ON Parish.MassRequest (ParishId, CreatedAt DESC, Id DESC)
        INCLUDE (ChurchId, RequesterKind, FamilyId, MemberId, FirstName, LastName, Email, Mobile, DedicatedTo, Intention, FirstChoiceDate, SecondChoiceDate, Status,
                 PaymentAmount, DecidedAt)
        WHERE IsDeleted = 0;
    CREATE INDEX IX_MassRequest_MemberId ON Parish.MassRequest (MemberId, FirstChoiceDate) INCLUDE (ParishId, Status) WHERE IsDeleted = 0;
    CREATE INDEX IX_MassRequest_FamilyId ON Parish.MassRequest (FamilyId) WHERE IsDeleted = 0;
    CREATE INDEX IX_MassRequest_ChurchId ON Parish.MassRequest (ChurchId) WHERE IsDeleted = 0;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_MassRequest_Manage
    @ActionId              int,
    @ParishId              int,
    @UserId                int           = NULL,
    @RoleId                int           = NULL,
    @Id                    int           = NULL,
    @ChurchId              int           = NULL,
    @RequesterKind         tinyint       = NULL,
    @FamilyId              int           = NULL,
    @MemberId              int           = NULL,
    @FirstName             nvarchar(100) = NULL,
    @LastName              nvarchar(100) = NULL,
    @Email                 nvarchar(255) = NULL,
    @Mobile                nvarchar(20)  = NULL,
    @DedicatedTo           nvarchar(100) = NULL,
    @Intention             nvarchar(100) = NULL,
    @FirstChoiceDate       date          = NULL,
    @SecondChoiceDate      date          = NULL,
    @AdditionalInformation nvarchar(255) = NULL,
    @Status                tinyint       = NULL,
    @PaymentAmount         decimal(18,2) = NULL,
    @DecisionReason        nvarchar(500) = NULL,
    @FromDate              date          = NULL,
    @ToDate                date          = NULL,
    @PageNumber            int           = 1,
    @PageSize              int           = 10,
    @Search                nvarchar(100) = NULL,
    @SortBy                nvarchar(50)  = NULL,
    @SortDescending        bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 6 AND (@Status IS NULL OR @Status NOT IN (2, 3))
        THROW 50002, N'Parish.usp_MassRequest_Manage: the decision must be 2 (approve) or 3 (reject).', 1;

    DECLARE @IsMember bit = CASE WHEN @RoleId = 10 THEN 1 ELSE 0 END, @OwnMemberId int, @OwnFamilyId int;

    -- The own member of a role 10 caller (UX_Member_UserId); -1 when the caller is not a member of the parish, so no row matches.
    IF @IsMember = 1
    BEGIN
        -- Two seeks: the member id from the filtered UX_Member_UserId (it covers Id; its IS NOT NULL is written out because a parameter alone does not match
        -- the filter), then the row by the key; the parish and the soft delete are checked on that one row.
        DECLARE @OwnParishId int, @OwnDeleted bit;
        SELECT @OwnMemberId = m.Id FROM Parish.Member AS m WHERE m.UserId = @UserId AND m.UserId IS NOT NULL;

        SELECT @OwnFamilyId = m.FamilyId, @OwnParishId = m.ParishId, @OwnDeleted = m.IsDeleted FROM Parish.Member AS m WHERE m.Id = @OwnMemberId;

        IF @OwnMemberId IS NULL OR @OwnParishId <> @ParishId OR @OwnDeleted = 1
            SELECT @OwnMemberId = -1, @OwnFamilyId = NULL;
    END

    -- The existing request of an update, delete or decide: live, of the parish, and the caller's own for role 10.
    IF @ActionId IN (2, 3, 6)
    BEGIN
        IF @ActionId = 6 AND @IsMember = 1
        BEGIN
            SELECT -5 AS Result;
            RETURN;
        END

        DECLARE @CurrentStatus tinyint;
        SELECT @CurrentStatus = r.Status
        FROM Parish.MassRequest AS r
        WHERE r.Id = @Id AND r.ParishId = @ParishId AND r.IsDeleted = 0 AND (@IsMember = 0 OR r.MemberId = @OwnMemberId);

        IF @CurrentStatus IS NULL
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF @CurrentStatus <> 1
        BEGIN
            SELECT -98 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1 OR @ActionId = 2
    BEGIN
        -- A role 10 caller always asks for the own member; the e-mail and mobile are then the member's.
        IF @IsMember = 1
        BEGIN
            IF @OwnMemberId = -1
            BEGIN
                SELECT -7 AS Result;
                RETURN;
            END

            SELECT @RequesterKind = 3, @MemberId = @OwnMemberId, @FamilyId = @OwnFamilyId, @Email = NULL, @Mobile = NULL;
        END

        SET @ChurchId = ISNULL(@ChurchId, @ParishId);
        IF NOT EXISTS (SELECT 1 FROM dbo.Parish AS p WHERE p.Id = @ChurchId AND p.IsDeleted = 0 AND (p.Id = @ParishId OR p.MainParishId = @ParishId))
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF @RequesterKind = 2
        BEGIN
            SELECT @FamilyId = NULL, @MemberId = NULL, @FirstName = NULLIF(LTRIM(RTRIM(@FirstName)), N''), @LastName = NULLIF(LTRIM(RTRIM(@LastName)), N'');
            IF @FirstName IS NULL OR @LastName IS NULL
            BEGIN
                SELECT -6 AS Result;
                RETURN;
            END
        END
        ELSE IF @RequesterKind IN (1, 3)
        BEGIN
            DECLARE @MemberFamilyId int, @MemberFirstName nvarchar(100), @MemberLastName nvarchar(100), @MemberEmail nvarchar(255), @MemberMobile nvarchar(20);
            SELECT @MemberFamilyId = m.FamilyId, @MemberFirstName = m.FirstName, @MemberLastName = m.LastName, @MemberEmail = COALESCE(m.Email, u.Email),
                   @MemberMobile = m.Mobile
            FROM Parish.Member AS m
                 LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId AND u.IsDeleted = 0
            WHERE m.Id = @MemberId AND m.ParishId = @ParishId AND m.IsDeleted = 0;

            IF @MemberFamilyId IS NULL
            BEGIN
                SELECT 0 AS Result;
                RETURN;
            END

            IF @RequesterKind = 1 AND @FamilyId IS NOT NULL AND @FamilyId <> @MemberFamilyId
            BEGIN
                SELECT -6 AS Result;
                RETURN;
            END

            SELECT @FamilyId = @MemberFamilyId, @FirstName = @MemberFirstName, @LastName = @MemberLastName,
                   @Email = COALESCE(NULLIF(LTRIM(RTRIM(@Email)), N''), @MemberEmail), @Mobile = COALESCE(NULLIF(LTRIM(RTRIM(@Mobile)), N''), @MemberMobile);
        END
        ELSE
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        IF @SecondChoiceDate IS NOT NULL AND @SecondChoiceDate <= @FirstChoiceDate
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        SELECT @Email = NULLIF(LTRIM(RTRIM(@Email)), N''), @Mobile = NULLIF(LTRIM(RTRIM(@Mobile)), N'');
        IF @Email IS NULL OR @Mobile IS NULL
        BEGIN
            SELECT -8 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            IF @MemberId IS NOT NULL
               AND EXISTS (SELECT 1
                           FROM Parish.MassRequest AS r WITH (UPDLOCK, HOLDLOCK)
                           WHERE r.MemberId = @MemberId AND r.FirstChoiceDate = @FirstChoiceDate AND r.IsDeleted = 0 AND r.Status <> 3
                             AND (@ActionId = 1 OR r.Id <> @Id))
            BEGIN
                COMMIT TRANSACTION; -- nothing was written; a COMMIT (not a ROLLBACK) keeps an outer transaction of the caller open
                SELECT -99 AS Result;
                RETURN;
            END

            IF @ActionId = 1
            BEGIN
                INSERT INTO Parish.MassRequest (ParishId, ChurchId, RequesterKind, FamilyId, MemberId, FirstName, LastName, Email, Mobile, DedicatedTo, Intention,
                                                FirstChoiceDate, SecondChoiceDate, AdditionalInformation, CreatedBy)
                VALUES (@ParishId, @ChurchId, @RequesterKind, @FamilyId, @MemberId, @FirstName, @LastName, @Email, @Mobile, @DedicatedTo, @Intention,
                        @FirstChoiceDate, @SecondChoiceDate, @AdditionalInformation, @UserId);
                SET @Id = CAST(SCOPE_IDENTITY() AS int);
            END
            ELSE
            BEGIN
                UPDATE Parish.MassRequest
                SET ChurchId = @ChurchId, RequesterKind = @RequesterKind, FamilyId = @FamilyId, MemberId = @MemberId, FirstName = @FirstName, LastName = @LastName,
                    Email = @Email, Mobile = @Mobile, DedicatedTo = @DedicatedTo, Intention = @Intention, FirstChoiceDate = @FirstChoiceDate,
                    SecondChoiceDate = @SecondChoiceDate, AdditionalInformation = @AdditionalInformation, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @Id AND Status = 1 AND IsDeleted = 0;
            END

            COMMIT TRANSACTION;
            SELECT CASE WHEN @ActionId = 1 THEN @Id ELSE 1 END AS Result;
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
        UPDATE Parish.MassRequest SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND Status = 1 AND IsDeleted = 0;
        SELECT CASE WHEN @@ROWCOUNT = 1 THEN 1 ELSE -98 END AS Result;
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        SELECT r.Id, r.ChurchId, c.Name AS ChurchName, r.RequesterKind, r.FamilyId, f.Name AS FamilyName, r.MemberId, r.FirstName, r.LastName, r.Email, r.Mobile,
               r.DedicatedTo, r.Intention, r.FirstChoiceDate, r.SecondChoiceDate, r.AdditionalInformation, r.Status, r.PaymentAmount, r.DecisionReason,
               r.CreatedAt AS RequestedAt, r.DecidedAt, NULLIF(LTRIM(ISNULL(d.FirstName, N'') + N' ' + ISNULL(d.LastName, N'')), N'') AS DecidedByName
        FROM Parish.MassRequest AS r
             INNER JOIN dbo.Parish AS c ON c.Id = r.ChurchId
             LEFT JOIN Parish.Family AS f ON f.Id = r.FamilyId
             LEFT JOIN dbo.UserDetails AS d ON d.Id = r.DecidedBy
        WHERE r.Id = @Id AND r.ParishId = @ParishId AND r.IsDeleted = 0 AND (@IsMember = 0 OR r.MemberId = @OwnMemberId);
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        DECLARE @Like nvarchar(101) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE LTRIM(RTRIM(@Search)) + N'%' END;
        DECLARE @FromAt datetime2(3) = CAST(@FromDate AS datetime2(3)), @ToAt datetime2(3) = CAST(DATEADD(DAY, 1, @ToDate) AS datetime2(3));
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT r.Id
        FROM Parish.MassRequest AS r
        WHERE r.ParishId = @ParishId AND r.IsDeleted = 0
          AND (@IsMember = 0 OR r.MemberId = @OwnMemberId)
          AND (@Status IS NULL OR r.Status = @Status)
          AND (@ChurchId IS NULL OR r.ChurchId = @ChurchId)
          AND (@FromAt IS NULL OR r.CreatedAt >= @FromAt)
          AND (@ToAt IS NULL OR r.CreatedAt < @ToAt)
          AND (@Like IS NULL OR r.LastName LIKE @Like OR r.FirstName LIKE @Like OR r.DedicatedTo LIKE @Like OR r.Intention LIKE @Like)
        ORDER BY CASE WHEN @SortBy = N'firstChoiceDate' AND @SortDescending = 0 THEN r.FirstChoiceDate END ASC,
                 CASE WHEN @SortBy = N'firstChoiceDate' AND @SortDescending = 1 THEN r.FirstChoiceDate END DESC,
                 CASE WHEN @SortBy = N'requesterName' AND @SortDescending = 0 THEN r.LastName END ASC,
                 CASE WHEN @SortBy = N'requesterName' AND @SortDescending = 0 THEN r.FirstName END ASC,
                 CASE WHEN @SortBy = N'requesterName' AND @SortDescending = 1 THEN r.LastName END DESC,
                 CASE WHEN @SortBy = N'requesterName' AND @SortDescending = 1 THEN r.FirstName END DESC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN r.Status END ASC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN r.Status END DESC,
                 CASE WHEN @SortBy = N'intention' AND @SortDescending = 0 THEN r.Intention END ASC,
                 CASE WHEN @SortBy = N'intention' AND @SortDescending = 1 THEN r.Intention END DESC,
                 CASE WHEN @SortBy = N'requestedAt' AND @SortDescending = 0 THEN r.CreatedAt END ASC,
                 r.CreatedAt DESC,
                 r.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT r.Id, r.ChurchId, c.Name AS ChurchName, r.RequesterKind, r.FamilyId, f.Name AS FamilyName, r.MemberId, r.FirstName, r.LastName, r.Email, r.Mobile,
               r.DedicatedTo, r.Intention, r.FirstChoiceDate, r.SecondChoiceDate, r.Status, r.PaymentAmount, r.DecisionReason, r.CreatedAt AS RequestedAt,
               r.DecidedAt
        FROM @Page AS pg
             INNER JOIN Parish.MassRequest AS r ON r.Id = pg.Id
             INNER JOIN dbo.Parish AS c ON c.Id = r.ChurchId
             LEFT JOIN Parish.Family AS f ON f.Id = r.FamilyId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.MassRequest AS r
        WHERE r.ParishId = @ParishId AND r.IsDeleted = 0
          AND (@IsMember = 0 OR r.MemberId = @OwnMemberId)
          AND (@Status IS NULL OR r.Status = @Status)
          AND (@ChurchId IS NULL OR r.ChurchId = @ChurchId)
          AND (@FromAt IS NULL OR r.CreatedAt >= @FromAt)
          AND (@ToAt IS NULL OR r.CreatedAt < @ToAt)
          AND (@Like IS NULL OR r.LastName LIKE @Like OR r.FirstName LIKE @Like OR r.DedicatedTo LIKE @Like OR r.Intention LIKE @Like)
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        UPDATE Parish.MassRequest
        SET Status = @Status, PaymentAmount = CASE WHEN @Status = 2 THEN @PaymentAmount END, DecisionReason = CASE WHEN @Status = 3 THEN @DecisionReason END,
            DecidedBy = @UserId, DecidedAt = SYSUTCDATETIME(), UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND Status = 1 AND IsDeleted = 0;

        IF @@ROWCOUNT = 0
        BEGIN
            SELECT -98 AS Result;
            RETURN;
        END

        SELECT 1 AS Result, r.Email, r.FirstName, r.LastName, r.Intention, r.DedicatedTo, r.FirstChoiceDate, r.SecondChoiceDate, c.Name AS ChurchName,
               r.PaymentAmount, r.DecisionReason
        FROM Parish.MassRequest AS r
             INNER JOIN dbo.Parish AS c ON c.Id = r.ChurchId
        WHERE r.Id = @Id;
        RETURN;
    END

    IF @ActionId = 7
    BEGIN
        SELECT p.Id, p.Name
        FROM dbo.Parish AS p
        WHERE p.IsDeleted = 0 AND (p.Id = @ParishId OR p.MainParishId = @ParishId)
        ORDER BY CASE WHEN p.Id = @ParishId THEN 0 ELSE 1 END, p.Name, p.Id;

        SELECT m.Id AS MemberId, m.FamilyId, f.Name AS FamilyName, m.FirstName, m.LastName, COALESCE(m.Email, u.Email) AS Email, m.Mobile
        FROM Parish.Member AS m
             INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId
             LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId AND u.IsDeleted = 0
        WHERE @IsMember = 1 AND m.Id = @OwnMemberId;
        RETURN;
    END

    IF @ActionId = 8
    BEGIN
        DECLARE @MemberLike nvarchar(101) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE LTRIM(RTRIM(@Search)) + N'%' END;
        DECLARE @Hits TABLE (Id int NOT NULL PRIMARY KEY);

        -- A search is three prefix seeks (the last name by IX_Member_List, the code by UX_Member_ParishId_Code, the family name by IX_Family_List and
        -- IX_Member_FamilyId) whose union is then paged; an OR over the columns would read every member of the parish.
        IF @MemberLike IS NOT NULL AND @IsMember = 0
            INSERT INTO @Hits (Id)
            SELECT m.Id FROM Parish.Member AS m WHERE m.ParishId = @ParishId AND m.IsDeleted = 0 AND m.LastName LIKE @MemberLike
            UNION
            SELECT m.Id FROM Parish.Member AS m WHERE m.ParishId = @ParishId AND m.IsDeleted = 0 AND m.Code LIKE @MemberLike
            UNION
            SELECT m.Id
            FROM Parish.Family AS f
                 INNER JOIN Parish.Member AS m ON m.FamilyId = f.Id AND m.IsDeleted = 0
            WHERE f.ParishId = @ParishId AND f.IsDeleted = 0 AND f.Name LIKE @MemberLike
            OPTION (RECOMPILE);

        SELECT m.Id, m.Code, m.FirstName, m.LastName, m.FamilyId, f.Name AS FamilyName, COALESCE(m.Email, u.Email) AS Email, m.Mobile
        FROM Parish.Member AS m
             INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId
             LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId AND u.IsDeleted = 0
        WHERE @IsMember = 0 AND m.ParishId = @ParishId AND m.IsDeleted = 0 AND m.IsActive = 1 AND m.IsArchived = 0
          AND (@MemberLike IS NULL OR m.Id IN (SELECT h.Id FROM @Hits AS h))
        ORDER BY m.LastName, m.FirstName, m.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Member AS m
        WHERE @IsMember = 0 AND m.ParishId = @ParishId AND m.IsDeleted = 0 AND m.IsActive = 1 AND m.IsArchived = 0
          AND (@MemberLike IS NULL OR m.Id IN (SELECT h.Id FROM @Hits AS h))
        OPTION (RECOMPILE);
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_MassRequest_Manage: unknown @ActionId.', 1;
END
GO
