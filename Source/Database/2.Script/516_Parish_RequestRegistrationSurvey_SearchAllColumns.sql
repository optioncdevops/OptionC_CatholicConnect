-- Parish request, registration and survey lists: the search box matches every column the grid shows, not only the start of a name or an entry id.
-- Procedures: usp_MassRequest_Manage (ActionId 5 list; ActionId 8 member lookup of the request form), usp_SacramentRequest_Manage (ActionId 3 staff list and 4 my requests), usp_Registration_Manage (ActionId 5 list; ActionId 8 family lookup),
-- usp_Survey_Manage (ActionId 5), usp_SurveyResponse_Manage (ActionId 1, the surveys a member can answer).
-- @Search now matches, anywhere in the text and in any case (same method as script 168, wildcards of the typed text escaped):
--   Mass request (staff grid): request by (Family / Visitor / Member), family name, requester ("First Last" and "Last, First"), dedicated to, intention, email, mobile number, parish name, first and second choice date, status text
--   (Requested / Approved / Rejected), amount (1,234.50), date of response, request date. A member's own grid: dedicated to, intention, both choice dates, status text, date of response, reason.
--   Member lookup of the request form: the text the picker shows, "Last, First (Family Name, Code)" (the e-mail and mobile number are not shown).
--   Sacrament request: register (Baptism ... Bereavement And Funerals), entry id, name of the entry (the groom and bride for a matrimony), request for (Certificate / Correction), reason and requested by (staff grid), requested at,
--   status text, decision note; my requests also the "Entry Corrected" flag text (Yes).
--   Registration: name, email, home phone or mobile number, registration date and time, status text (Waiting / Approved / Rejected), head of the family and the number of members (family registrations), family id.
--   Family lookup of the registration page: the text the picker shows, "Family Name (Code)" or "Family Name (Code, Inactive)". Survey: name, description, question count, response count, status text (Active / Inactive), created-on date; surveys to answer: name, description, question count, Answered / Not Answered.
-- The mass request search used four prefix seeks of covering indexes (script 151); a contains-match cannot seek, so it is one statement over the requests of the parish (the parish scope and IsDeleted first). Everything the page and the count read
-- is the same set as before: @Found for a search and for a member, the index-ordered page for the unfiltered staff list. Nothing else changes: the same parameters, result sets, sorting, paging and every other ActionId as in scripts 151, 098, 099 and 103.
-- Request dates and the registration time are stored in UTC and the grid shows them in the browser time zone, so a search of a date near midnight can differ from what the grid shows.
-- Cost: a parish has some hundreds to a few thousand mass requests and registrations; the member lookup contains-match reads the members of one parish (some thousands), so check the plan on realistic volume.
-- Depends on: 151_Parish_Phase14_ReviewFixes.sql (mass request), 098_Parish_MySacramentRequests.sql, 099_Parish_MemberRegistrationFields.sql, 103_Parish_SurveyResponse.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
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
    DECLARE @SearchPattern nvarchar(402) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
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
        DECLARE @FromAt datetime2(3) = CAST(@FromDate AS datetime2(3)), @ToAt datetime2(3) = CAST(DATEADD(DAY, 1, @ToDate) AS datetime2(3));
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);
        -- the rows found by a search or for a role 10 caller, with the filter and sort columns (so the page and the count read no other row)
        DECLARE @Found TABLE (Id int NOT NULL PRIMARY KEY, Status tinyint NOT NULL, ChurchId int NOT NULL, CreatedAt datetime2(3) NOT NULL, FirstChoiceDate date NOT NULL,
                              LastName nvarchar(100) NOT NULL, FirstName nvarchar(100) NOT NULL, Intention nvarchar(100) NOT NULL);

        IF @IsMember = 0 AND @SearchPattern IS NOT NULL
        BEGIN
            -- a search by staff: a contains-match over the parish's requests on every column the staff grid shows (the parish scope and IsDeleted first), then the filters, the sort and the page on the rows found only
            INSERT INTO @Found (Id, Status, ChurchId, CreatedAt, FirstChoiceDate, LastName, FirstName, Intention)
            SELECT r.Id, r.Status, r.ChurchId, r.CreatedAt, r.FirstChoiceDate, r.LastName, r.FirstName, r.Intention
            FROM Parish.MassRequest AS r
            WHERE r.ParishId = @ParishId AND r.IsDeleted = 0
              AND (r.FirstName + N' ' + r.LastName LIKE @SearchPattern OR r.LastName + N', ' + r.FirstName LIKE @SearchPattern OR r.DedicatedTo LIKE @SearchPattern OR r.Intention LIKE @SearchPattern OR r.Email LIKE @SearchPattern OR r.Mobile LIKE @SearchPattern
                   OR CASE r.RequesterKind WHEN 1 THEN N'Family' WHEN 2 THEN N'Visitor' WHEN 3 THEN N'Member' END LIKE @SearchPattern
                   OR EXISTS (SELECT 1 FROM Parish.Family AS sf WHERE sf.Id = r.FamilyId AND sf.Name LIKE @SearchPattern)
                   OR EXISTS (SELECT 1 FROM dbo.Parish AS sc WHERE sc.Id = r.ChurchId AND sc.Name LIKE @SearchPattern)
                   OR CONVERT(varchar(10), r.FirstChoiceDate, 101) LIKE @SearchPattern OR CONVERT(varchar(10), r.SecondChoiceDate, 101) LIKE @SearchPattern OR CONVERT(varchar(10), r.DecidedAt, 101) LIKE @SearchPattern OR CONVERT(varchar(10), r.CreatedAt, 101) LIKE @SearchPattern
                   OR CASE r.Status WHEN 1 THEN N'Requested' WHEN 2 THEN N'Approved' WHEN 3 THEN N'Rejected' END LIKE @SearchPattern
                   OR CONVERT(varchar(30), CAST(r.PaymentAmount AS money), 1) LIKE @SearchPattern);
        END
        ELSE IF @IsMember = 1
        BEGIN
            -- a role 10 caller: the own requests (IX_MassRequest_MemberId, a handful of rows), the search on those rows
            INSERT INTO @Found (Id, Status, ChurchId, CreatedAt, FirstChoiceDate, LastName, FirstName, Intention)
            SELECT r.Id, r.Status, r.ChurchId, r.CreatedAt, r.FirstChoiceDate, r.LastName, r.FirstName, r.Intention
            FROM Parish.MassRequest AS r
            WHERE r.MemberId = @OwnMemberId AND r.IsDeleted = 0 AND r.ParishId = @ParishId
              AND (@SearchPattern IS NULL OR (r.DedicatedTo LIKE @SearchPattern OR r.Intention LIKE @SearchPattern OR r.DecisionReason LIKE @SearchPattern OR CONVERT(varchar(10), r.FirstChoiceDate, 101) LIKE @SearchPattern OR CONVERT(varchar(10), r.SecondChoiceDate, 101) LIKE @SearchPattern OR CONVERT(varchar(10), r.DecidedAt, 101) LIKE @SearchPattern
                   OR CASE r.Status WHEN 1 THEN N'Requested' WHEN 2 THEN N'Approved' WHEN 3 THEN N'Rejected' END LIKE @SearchPattern));
        END

        IF @IsMember = 1 OR @SearchPattern IS NOT NULL
        BEGIN
            -- the rows found: the filters, the sort and (below) the count on them alone
            INSERT INTO @Page (Id)
            SELECT r.Id
            FROM @Found AS r
            WHERE (@Status IS NULL OR r.Status = @Status)
              AND (@ChurchId IS NULL OR r.ChurchId = @ChurchId)
              AND (@FromAt IS NULL OR r.CreatedAt >= @FromAt)
              AND (@ToAt IS NULL OR r.CreatedAt < @ToAt)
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
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
        END
        ELSE
        BEGIN
            -- staff without a search: the filters on the parish's rows (IX_MassRequest_List by request date, IX_MassRequest_Status by status and request
            -- date); OPTION (RECOMPILE) folds the unused filters and the sort to the index order (here and in the count below, which is therefore a result set:
            -- the values are not embedded into a statement that assigns a variable)
            INSERT INTO @Page (Id)
            SELECT r.Id
            FROM Parish.MassRequest AS r
            WHERE r.ParishId = @ParishId AND r.IsDeleted = 0
              AND (@Status IS NULL OR r.Status = @Status)
              AND (@ChurchId IS NULL OR r.ChurchId = @ChurchId)
              AND (@FromAt IS NULL OR r.CreatedAt >= @FromAt)
              AND (@ToAt IS NULL OR r.CreatedAt < @ToAt)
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
        END

        SELECT r.Id, r.ChurchId, c.Name AS ChurchName, r.RequesterKind, r.FamilyId, f.Name AS FamilyName, r.MemberId, r.FirstName, r.LastName, r.Email, r.Mobile,
               r.DedicatedTo, r.Intention, r.FirstChoiceDate, r.SecondChoiceDate, r.Status, r.PaymentAmount, r.DecisionReason, r.CreatedAt AS RequestedAt,
               r.DecidedAt
        FROM @Page AS pg
             INNER JOIN Parish.MassRequest AS r ON r.Id = pg.Id
             INNER JOIN dbo.Parish AS c ON c.Id = r.ChurchId
             LEFT JOIN Parish.Family AS f ON f.Id = r.FamilyId
        ORDER BY pg.RowNo;

        IF @IsMember = 1 OR @SearchPattern IS NOT NULL
            SELECT COUNT(1) AS TotalCount
            FROM @Found AS r
            WHERE (@Status IS NULL OR r.Status = @Status)
              AND (@ChurchId IS NULL OR r.ChurchId = @ChurchId)
              AND (@FromAt IS NULL OR r.CreatedAt >= @FromAt)
              AND (@ToAt IS NULL OR r.CreatedAt < @ToAt);
        ELSE
            SELECT COUNT(1) AS TotalCount
            FROM Parish.MassRequest AS r
            WHERE r.ParishId = @ParishId AND r.IsDeleted = 0
              AND (@Status IS NULL OR r.Status = @Status)
              AND (@ChurchId IS NULL OR r.ChurchId = @ChurchId)
              AND (@FromAt IS NULL OR r.CreatedAt >= @FromAt)
              AND (@ToAt IS NULL OR r.CreatedAt < @ToAt)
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
        DECLARE @Hits TABLE (Id int NOT NULL PRIMARY KEY);

        IF @IsMember = 1
        BEGIN
            -- no lookup for a role 10 caller: an empty page and a count of 0, as before
            SELECT m.Id, m.Code, m.FirstName, m.LastName, m.FamilyId, f.Name AS FamilyName, COALESCE(m.Email, u.Email) AS Email, m.Mobile
            FROM Parish.Member AS m
                 INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId
                 LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId AND u.IsDeleted = 0
            WHERE 1 = 0;

            SELECT 0 AS TotalCount;
            RETURN;
        END

        IF @SearchPattern IS NULL
        BEGIN
            -- no search: the ordered seek of IX_Member_List (ParishId, LastName, FirstName, then the key)
            SELECT m.Id, m.Code, m.FirstName, m.LastName, m.FamilyId, f.Name AS FamilyName, COALESCE(m.Email, u.Email) AS Email, m.Mobile
            FROM Parish.Member AS m
                 INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId
                 LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId AND u.IsDeleted = 0
            WHERE m.ParishId = @ParishId AND m.IsDeleted = 0 AND m.IsActive = 1 AND m.IsArchived = 0
            ORDER BY m.LastName, m.FirstName, m.Id
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

            SELECT COUNT(1) AS TotalCount
            FROM Parish.Member AS m
            WHERE m.ParishId = @ParishId AND m.IsDeleted = 0 AND m.IsActive = 1 AND m.IsArchived = 0;
            RETURN;
        END

        -- A search is a contains-match over the parish's members on the text the picker shows ("Last, First (Family Name, Code)"); the parish scope and IsDeleted first, then the page.
        INSERT INTO @Hits (Id)
        SELECT m.Id
        FROM Parish.Member AS m
             INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId
             LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId AND u.IsDeleted = 0
        WHERE m.ParishId = @ParishId AND m.IsDeleted = 0
          AND m.LastName + N', ' + m.FirstName + N' (' + f.Name + ISNULL(N', ' + NULLIF(m.Code, N''), N'') + N')' LIKE @SearchPattern;

        SELECT m.Id, m.Code, m.FirstName, m.LastName, m.FamilyId, f.Name AS FamilyName, COALESCE(m.Email, u.Email) AS Email, m.Mobile
        FROM @Hits AS h
             INNER JOIN Parish.Member AS m ON m.Id = h.Id
             INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId
             LEFT JOIN dbo.UserDetails AS u ON u.Id = m.UserId AND u.IsDeleted = 0
        WHERE m.ParishId = @ParishId AND m.IsDeleted = 0 AND m.IsActive = 1 AND m.IsArchived = 0
        ORDER BY m.LastName, m.FirstName, m.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(1) AS TotalCount
        FROM @Hits AS h
             INNER JOIN Parish.Member AS m ON m.Id = h.Id
        WHERE m.ParishId = @ParishId AND m.IsDeleted = 0 AND m.IsActive = 1 AND m.IsArchived = 0;
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_MassRequest_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_SacramentRequest_Manage
    @ActionId       int,
    @ParishId       int,
    @UserId         int           = NULL,
    @RoleId         int           = NULL,
    @Id             int           = NULL,
    @Kind           tinyint       = NULL,
    @EntryId        int           = NULL,
    @RequestFor     tinyint       = NULL,
    @Reason         nvarchar(500) = NULL,
    @Status         tinyint       = NULL,
    @DecisionNote   nvarchar(500) = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @SearchPattern nvarchar(402) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    DECLARE @MemberRoleId int = 10, @NewId int, @Notified int;
    DECLARE @KindTitle TABLE (Kind tinyint PRIMARY KEY, Title nvarchar(40) NOT NULL);
    INSERT INTO @KindTitle (Kind, Title) VALUES (1, N'Baptism'), (2, N'Holy Eucharist'), (3, N'Confirmation'), (4, N'Matrimony'), (5, N'Funeral');

    IF @ActionId = 1
    BEGIN
        -- A parishioner (role 10) asks about the entries of the own family only; -1 finds nothing when the account has no member.
        DECLARE @OwnFamilyId int = CASE WHEN @RoleId = @MemberRoleId THEN ISNULL((SELECT TOP (1) FamilyId FROM Parish.Member WHERE UserId = @UserId AND IsDeleted = 0), -1) END;
        DECLARE @Code nvarchar(20) =
            CASE @Kind
                WHEN 1 THEN (SELECT x.Code FROM Parish.Baptism AS x LEFT JOIN Parish.Member AS m ON m.Id = x.MemberId
                             WHERE x.Id = @EntryId AND x.ParishId = @ParishId AND x.IsDeleted = 0 AND (@OwnFamilyId IS NULL OR m.FamilyId = @OwnFamilyId))
                WHEN 2 THEN (SELECT x.Code FROM Parish.Eucharist AS x LEFT JOIN Parish.Member AS m ON m.Id = x.MemberId
                             WHERE x.Id = @EntryId AND x.ParishId = @ParishId AND x.IsDeleted = 0 AND (@OwnFamilyId IS NULL OR m.FamilyId = @OwnFamilyId))
                WHEN 3 THEN (SELECT x.Code FROM Parish.Confirmation AS x LEFT JOIN Parish.Member AS m ON m.Id = x.MemberId
                             WHERE x.Id = @EntryId AND x.ParishId = @ParishId AND x.IsDeleted = 0 AND (@OwnFamilyId IS NULL OR m.FamilyId = @OwnFamilyId))
                WHEN 4 THEN (SELECT x.Code FROM Parish.Matrimony AS x LEFT JOIN Parish.Member AS g ON g.Id = x.GroomMemberId LEFT JOIN Parish.Member AS b ON b.Id = x.BrideMemberId
                             WHERE x.Id = @EntryId AND x.ParishId = @ParishId AND x.IsDeleted = 0 AND (@OwnFamilyId IS NULL OR g.FamilyId = @OwnFamilyId OR b.FamilyId = @OwnFamilyId))
                WHEN 5 THEN (SELECT x.Code FROM Parish.Funeral AS x LEFT JOIN Parish.Member AS m ON m.Id = x.MemberId
                             WHERE x.Id = @EntryId AND x.ParishId = @ParishId AND x.IsDeleted = 0 AND (@OwnFamilyId IS NULL OR m.FamilyId = @OwnFamilyId))
            END;

        IF @Code IS NULL
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.SacramentRequest WHERE Kind = @Kind AND EntryId = @EntryId AND Status = 1)
        BEGIN
            SELECT -97 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            INSERT INTO Parish.SacramentRequest (ParishId, Kind, EntryId, RequestFor, Reason, RequestedBy)
            VALUES (@ParishId, @Kind, @EntryId, @RequestFor, @Reason, @UserId);
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            -- The parish pastor is told (the legacy rule); a parish without a pastor has nobody to tell, and a pastor asking is not told of the own request.
            DECLARE @PastorId int = (SELECT PastorId FROM dbo.Parish WHERE Id = @ParishId);
            IF @PastorId IS NOT NULL AND @PastorId <> @UserId
            BEGIN
                DECLARE @Title nvarchar(200) = N'Request For A ' + CASE @RequestFor WHEN 1 THEN N'Certificate' ELSE N'Correction' END + N' Of ' + (SELECT Title FROM @KindTitle WHERE Kind = @Kind) + N' ' + @Code;
                INSERT INTO Parish.Notification (ParishId, ToUserId, FromUserId, Title, Content, LinkPath)
                VALUES (@ParishId, @PastorId, @UserId, @Title, @Reason, N'/registrations');
            END

            COMMIT TRANSACTION;
            SELECT @NewId AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        DECLARE @Current tinyint, @RequestedBy int, @ReqKind tinyint, @ReqEntry int, @ReqFor tinyint;
        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @Current = Status, @RequestedBy = RequestedBy, @ReqKind = Kind, @ReqEntry = EntryId, @ReqFor = RequestFor
            FROM Parish.SacramentRequest WITH (UPDLOCK)
            WHERE Id = @Id AND ParishId = @ParishId;

            IF @Current IS NULL
            BEGIN
                COMMIT TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            IF @Current <> 1
            BEGIN
                COMMIT TRANSACTION;
                SELECT -98 AS Result;
                RETURN;
            END

            UPDATE Parish.SacramentRequest
            SET Status = @Status, DecidedBy = @UserId, DecidedAt = SYSUTCDATETIME(), DecisionNote = @DecisionNote
            WHERE Id = @Id;

            -- The requester is told the decision (the legacy never told anyone).
            DECLARE @DecisionTitle nvarchar(200) = N'Your ' + CASE @ReqFor WHEN 1 THEN N'Certificate' ELSE N'Correction' END + N' Request For ' + (SELECT Title FROM @KindTitle WHERE Kind = @ReqKind)
                                                   + N' Was ' + CASE @Status WHEN 2 THEN N'Approved' ELSE N'Rejected' END;
            INSERT INTO Parish.Notification (ParishId, ToUserId, FromUserId, Title, Content, LinkPath)
            VALUES (@ParishId, @RequestedBy, @UserId, @DecisionTitle, @DecisionNote, N'/my-requests');

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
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
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT r.Id
        FROM Parish.SacramentRequest AS r
             OUTER APPLY (SELECT TOP (1) v.Code, v.PersonName
                          FROM (SELECT x.Code, x.FirstName + N' ' + x.LastName AS PersonName FROM Parish.Baptism AS x WHERE r.Kind = 1 AND x.Id = r.EntryId
                                UNION ALL SELECT x.Code, x.FirstName + N' ' + x.LastName FROM Parish.Eucharist AS x WHERE r.Kind = 2 AND x.Id = r.EntryId
                                UNION ALL SELECT x.Code, x.FirstName + N' ' + x.LastName FROM Parish.Confirmation AS x WHERE r.Kind = 3 AND x.Id = r.EntryId
                                UNION ALL SELECT x.Code, x.GroomFirstName + N' ' + x.GroomLastName + N' And ' + x.BrideFirstName + N' ' + x.BrideLastName FROM Parish.Matrimony AS x WHERE r.Kind = 4 AND x.Id = r.EntryId
                                UNION ALL SELECT x.Code, x.FirstName + N' ' + x.LastName FROM Parish.Funeral AS x WHERE r.Kind = 5 AND x.Id = r.EntryId) AS v) AS e
             LEFT JOIN dbo.UserDetails AS q ON q.Id = r.RequestedBy
        WHERE r.ParishId = @ParishId
          AND (@Kind IS NULL OR r.Kind = @Kind)
          AND (@Status IS NULL OR r.Status = @Status)
          AND (@SearchPattern IS NULL OR e.Code LIKE @SearchPattern OR e.PersonName LIKE @SearchPattern OR CASE r.Kind WHEN 1 THEN N'Baptism' WHEN 2 THEN N'Holy Eucharist' WHEN 3 THEN N'Confirmation' WHEN 4 THEN N'Matrimony' WHEN 5 THEN N'Bereavement And Funerals' END LIKE @SearchPattern OR CASE r.RequestFor WHEN 1 THEN N'Certificate' WHEN 2 THEN N'Correction' END LIKE @SearchPattern OR r.Reason LIKE @SearchPattern OR LTRIM(ISNULL(q.FirstName, N'') + N' ' + ISNULL(q.LastName, N'')) LIKE @SearchPattern
               OR CONVERT(varchar(10), r.RequestedAt, 101) + N' ' + CAST(CASE WHEN DATEPART(hour, r.RequestedAt) % 12 = 0 THEN 12 ELSE DATEPART(hour, r.RequestedAt) % 12 END AS varchar(2)) + N':' + RIGHT(N'0' + CAST(DATEPART(minute, r.RequestedAt) AS varchar(2)), 2) + CASE WHEN DATEPART(hour, r.RequestedAt) < 12 THEN N' AM' ELSE N' PM' END LIKE @SearchPattern OR CASE r.Status WHEN 1 THEN N'Requested' WHEN 2 THEN N'Approved' WHEN 3 THEN N'Rejected' END LIKE @SearchPattern OR r.DecisionNote LIKE @SearchPattern)
        ORDER BY CASE WHEN @SortDescending = 0 AND @SortBy = N'requestedAt' THEN r.RequestedAt END ASC,
                 r.RequestedAt DESC,
                 r.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT r.Id, r.Kind, r.EntryId, e.Code AS EntryCode, e.PersonName, r.RequestFor, r.Reason, r.Status, r.RequestedAt,
               NULLIF(LTRIM(ISNULL(q.FirstName, N'') + N' ' + ISNULL(q.LastName, N'')), N'') AS RequestedByName, r.DecidedAt,
               NULLIF(LTRIM(ISNULL(d.FirstName, N'') + N' ' + ISNULL(d.LastName, N'')), N'') AS DecidedByName, r.DecisionNote
        FROM @Page AS pg
             INNER JOIN Parish.SacramentRequest AS r ON r.Id = pg.Id
             OUTER APPLY (SELECT TOP (1) v.Code, v.PersonName
                          FROM (SELECT x.Code, x.FirstName + N' ' + x.LastName AS PersonName FROM Parish.Baptism AS x WHERE r.Kind = 1 AND x.Id = r.EntryId
                                UNION ALL SELECT x.Code, x.FirstName + N' ' + x.LastName FROM Parish.Eucharist AS x WHERE r.Kind = 2 AND x.Id = r.EntryId
                                UNION ALL SELECT x.Code, x.FirstName + N' ' + x.LastName FROM Parish.Confirmation AS x WHERE r.Kind = 3 AND x.Id = r.EntryId
                                UNION ALL SELECT x.Code, x.GroomFirstName + N' ' + x.GroomLastName + N' And ' + x.BrideFirstName + N' ' + x.BrideLastName FROM Parish.Matrimony AS x
                                          WHERE r.Kind = 4 AND x.Id = r.EntryId
                                UNION ALL SELECT x.Code, x.FirstName + N' ' + x.LastName FROM Parish.Funeral AS x WHERE r.Kind = 5 AND x.Id = r.EntryId) AS v) AS e
             LEFT JOIN dbo.UserDetails AS q ON q.Id = r.RequestedBy
             LEFT JOIN dbo.UserDetails AS d ON d.Id = r.DecidedBy
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.SacramentRequest AS r
             OUTER APPLY (SELECT TOP (1) v.Code, v.PersonName
                          FROM (SELECT x.Code, x.FirstName + N' ' + x.LastName AS PersonName FROM Parish.Baptism AS x WHERE r.Kind = 1 AND x.Id = r.EntryId
                                UNION ALL SELECT x.Code, x.FirstName + N' ' + x.LastName FROM Parish.Eucharist AS x WHERE r.Kind = 2 AND x.Id = r.EntryId
                                UNION ALL SELECT x.Code, x.FirstName + N' ' + x.LastName FROM Parish.Confirmation AS x WHERE r.Kind = 3 AND x.Id = r.EntryId
                                UNION ALL SELECT x.Code, x.GroomFirstName + N' ' + x.GroomLastName + N' And ' + x.BrideFirstName + N' ' + x.BrideLastName FROM Parish.Matrimony AS x WHERE r.Kind = 4 AND x.Id = r.EntryId
                                UNION ALL SELECT x.Code, x.FirstName + N' ' + x.LastName FROM Parish.Funeral AS x WHERE r.Kind = 5 AND x.Id = r.EntryId) AS v) AS e
             LEFT JOIN dbo.UserDetails AS q ON q.Id = r.RequestedBy
        WHERE r.ParishId = @ParishId
          AND (@Kind IS NULL OR r.Kind = @Kind)
          AND (@Status IS NULL OR r.Status = @Status)
          AND (@SearchPattern IS NULL OR e.Code LIKE @SearchPattern OR e.PersonName LIKE @SearchPattern OR CASE r.Kind WHEN 1 THEN N'Baptism' WHEN 2 THEN N'Holy Eucharist' WHEN 3 THEN N'Confirmation' WHEN 4 THEN N'Matrimony' WHEN 5 THEN N'Bereavement And Funerals' END LIKE @SearchPattern OR CASE r.RequestFor WHEN 1 THEN N'Certificate' WHEN 2 THEN N'Correction' END LIKE @SearchPattern OR r.Reason LIKE @SearchPattern OR LTRIM(ISNULL(q.FirstName, N'') + N' ' + ISNULL(q.LastName, N'')) LIKE @SearchPattern
               OR CONVERT(varchar(10), r.RequestedAt, 101) + N' ' + CAST(CASE WHEN DATEPART(hour, r.RequestedAt) % 12 = 0 THEN 12 ELSE DATEPART(hour, r.RequestedAt) % 12 END AS varchar(2)) + N':' + RIGHT(N'0' + CAST(DATEPART(minute, r.RequestedAt) AS varchar(2)), 2) + CASE WHEN DATEPART(hour, r.RequestedAt) < 12 THEN N' AM' ELSE N' PM' END LIKE @SearchPattern OR CASE r.Status WHEN 1 THEN N'Requested' WHEN 2 THEN N'Approved' WHEN 3 THEN N'Rejected' END LIKE @SearchPattern OR r.DecisionNote LIKE @SearchPattern)
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        -- The caller's own requests (P60): newest first, filters @Kind and @Status, search any text of the columns the grid shows. For an approved request the entry's current
        -- values are returned (the corrected entry) with EntryChanged = 1 when the entry was changed after the request was made.
        DECLARE @Mine TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Mine (Id)
        SELECT r.Id
        FROM Parish.SacramentRequest AS r
             OUTER APPLY (SELECT TOP (1) v.Code, v.PersonName, v.UpdatedAt
                          FROM (SELECT x.Code, x.FirstName + N' ' + x.LastName AS PersonName, x.UpdatedAt FROM Parish.Baptism AS x WHERE r.Kind = 1 AND x.Id = r.EntryId
                                UNION ALL SELECT x.Code, x.FirstName + N' ' + x.LastName, x.UpdatedAt FROM Parish.Eucharist AS x WHERE r.Kind = 2 AND x.Id = r.EntryId
                                UNION ALL SELECT x.Code, x.FirstName + N' ' + x.LastName, x.UpdatedAt FROM Parish.Confirmation AS x WHERE r.Kind = 3 AND x.Id = r.EntryId
                                UNION ALL SELECT x.Code, x.GroomFirstName + N' ' + x.GroomLastName + N' And ' + x.BrideFirstName + N' ' + x.BrideLastName, x.UpdatedAt FROM Parish.Matrimony AS x WHERE r.Kind = 4 AND x.Id = r.EntryId
                                UNION ALL SELECT x.Code, x.FirstName + N' ' + x.LastName, x.UpdatedAt FROM Parish.Funeral AS x WHERE r.Kind = 5 AND x.Id = r.EntryId) AS v) AS e
        WHERE r.RequestedBy = @UserId AND r.ParishId = @ParishId
          AND (@Kind IS NULL OR r.Kind = @Kind)
          AND (@Status IS NULL OR r.Status = @Status)
          AND (@SearchPattern IS NULL OR e.Code LIKE @SearchPattern OR e.PersonName LIKE @SearchPattern OR CASE r.Kind WHEN 1 THEN N'Baptism' WHEN 2 THEN N'Holy Eucharist' WHEN 3 THEN N'Confirmation' WHEN 4 THEN N'Matrimony' WHEN 5 THEN N'Bereavement And Funerals' END LIKE @SearchPattern OR CASE r.RequestFor WHEN 1 THEN N'Certificate' WHEN 2 THEN N'Correction' END LIKE @SearchPattern
               OR CONVERT(varchar(10), r.RequestedAt, 101) + N' ' + CAST(CASE WHEN DATEPART(hour, r.RequestedAt) % 12 = 0 THEN 12 ELSE DATEPART(hour, r.RequestedAt) % 12 END AS varchar(2)) + N':' + RIGHT(N'0' + CAST(DATEPART(minute, r.RequestedAt) AS varchar(2)), 2) + CASE WHEN DATEPART(hour, r.RequestedAt) < 12 THEN N' AM' ELSE N' PM' END LIKE @SearchPattern OR CASE r.Status WHEN 1 THEN N'Requested' WHEN 2 THEN N'Approved' WHEN 3 THEN N'Rejected' END LIKE @SearchPattern OR r.DecisionNote LIKE @SearchPattern OR CASE WHEN r.Status = 2 AND e.UpdatedAt > r.RequestedAt THEN N'Yes' END LIKE @SearchPattern)
        ORDER BY CASE WHEN @SortDescending = 0 AND @SortBy = N'requestedAt' THEN r.RequestedAt END ASC,
                 r.RequestedAt DESC,
                 r.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT r.Id, r.Kind, r.EntryId, e.Code AS EntryCode, e.PersonName, r.RequestFor, r.Reason, r.Status, r.RequestedAt,
               NULLIF(LTRIM(ISNULL(q.FirstName, N'') + N' ' + ISNULL(q.LastName, N'')), N'') AS RequestedByName, r.DecidedAt,
               NULLIF(LTRIM(ISNULL(d.FirstName, N'') + N' ' + ISNULL(d.LastName, N'')), N'') AS DecidedByName, r.DecisionNote,
               CASE WHEN r.Status = 2 THEN e.EntryDate END AS EntryDate,
               CASE WHEN r.Status = 2 THEN e.Place END AS EntryPlace,
               CASE WHEN r.Status = 2 THEN e.MinisterName END AS EntryMinister,
               CASE WHEN r.Status = 2 THEN e.BookNumber END AS BookNumber,
               CASE WHEN r.Status = 2 THEN e.BookPage END AS BookPage,
               CASE WHEN r.Status = 2 THEN e.EntryNumber END AS EntryNumber,
               CASE WHEN r.Status = 2 THEN e.Notations END AS Notations,
               CASE WHEN r.Status = 2 THEN COALESCE(e.UpdatedAt, e.CreatedAt) END AS EntryUpdatedAt,
               CAST(CASE WHEN r.Status = 2 AND e.UpdatedAt > r.RequestedAt THEN 1 ELSE 0 END AS bit) AS EntryChanged
        FROM @Mine AS pg
             INNER JOIN Parish.SacramentRequest AS r ON r.Id = pg.Id
             OUTER APPLY (SELECT TOP (1) v.Code, v.PersonName, v.EntryDate, v.Place, v.MinisterName, v.BookNumber, v.BookPage, v.EntryNumber, v.Notations, v.CreatedAt, v.UpdatedAt
                          FROM (SELECT x.Code, x.FirstName + N' ' + x.LastName AS PersonName, x.BaptismDate AS EntryDate, x.Place, x.MinisterName, x.BookNumber, x.BookPage,
                                       x.EntryNumber, x.Notations, x.CreatedAt, x.UpdatedAt
                                FROM Parish.Baptism AS x WHERE r.Kind = 1 AND x.Id = r.EntryId AND x.IsDeleted = 0
                                UNION ALL
                                SELECT x.Code, x.FirstName + N' ' + x.LastName, x.EucharistDate, x.Place, x.MinisterName, x.BookNumber, x.BookPage, x.EntryNumber, x.Notations,
                                       x.CreatedAt, x.UpdatedAt
                                FROM Parish.Eucharist AS x WHERE r.Kind = 2 AND x.Id = r.EntryId AND x.IsDeleted = 0
                                UNION ALL
                                SELECT x.Code, x.FirstName + N' ' + x.LastName, x.ConfirmationDate, x.Place, x.MinisterName, x.BookNumber, x.BookPage, x.EntryNumber, x.Notations,
                                       x.CreatedAt, x.UpdatedAt
                                FROM Parish.Confirmation AS x WHERE r.Kind = 3 AND x.Id = r.EntryId AND x.IsDeleted = 0
                                UNION ALL
                                SELECT x.Code, x.GroomFirstName + N' ' + x.GroomLastName + N' And ' + x.BrideFirstName + N' ' + x.BrideLastName, x.MarriageDate, x.Place,
                                       x.MinisterName, x.BookNumber, x.BookPage, x.EntryNumber, x.Notations, x.CreatedAt, x.UpdatedAt
                                FROM Parish.Matrimony AS x WHERE r.Kind = 4 AND x.Id = r.EntryId AND x.IsDeleted = 0
                                UNION ALL
                                SELECT x.Code, x.FirstName + N' ' + x.LastName, x.BurialDate, x.Place, x.MinisterName, x.BookNumber, x.BookPage, x.EntryNumber, x.Notations,
                                       x.CreatedAt, x.UpdatedAt
                                FROM Parish.Funeral AS x WHERE r.Kind = 5 AND x.Id = r.EntryId AND x.IsDeleted = 0) AS v) AS e
             LEFT JOIN dbo.UserDetails AS q ON q.Id = r.RequestedBy
             LEFT JOIN dbo.UserDetails AS d ON d.Id = r.DecidedBy
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.SacramentRequest AS r
             OUTER APPLY (SELECT TOP (1) v.Code, v.PersonName, v.UpdatedAt
                          FROM (SELECT x.Code, x.FirstName + N' ' + x.LastName AS PersonName, x.UpdatedAt FROM Parish.Baptism AS x WHERE r.Kind = 1 AND x.Id = r.EntryId
                                UNION ALL SELECT x.Code, x.FirstName + N' ' + x.LastName, x.UpdatedAt FROM Parish.Eucharist AS x WHERE r.Kind = 2 AND x.Id = r.EntryId
                                UNION ALL SELECT x.Code, x.FirstName + N' ' + x.LastName, x.UpdatedAt FROM Parish.Confirmation AS x WHERE r.Kind = 3 AND x.Id = r.EntryId
                                UNION ALL SELECT x.Code, x.GroomFirstName + N' ' + x.GroomLastName + N' And ' + x.BrideFirstName + N' ' + x.BrideLastName, x.UpdatedAt FROM Parish.Matrimony AS x WHERE r.Kind = 4 AND x.Id = r.EntryId
                                UNION ALL SELECT x.Code, x.FirstName + N' ' + x.LastName, x.UpdatedAt FROM Parish.Funeral AS x WHERE r.Kind = 5 AND x.Id = r.EntryId) AS v) AS e
        WHERE r.RequestedBy = @UserId AND r.ParishId = @ParishId
          AND (@Kind IS NULL OR r.Kind = @Kind)
          AND (@Status IS NULL OR r.Status = @Status)
          AND (@SearchPattern IS NULL OR e.Code LIKE @SearchPattern OR e.PersonName LIKE @SearchPattern OR CASE r.Kind WHEN 1 THEN N'Baptism' WHEN 2 THEN N'Holy Eucharist' WHEN 3 THEN N'Confirmation' WHEN 4 THEN N'Matrimony' WHEN 5 THEN N'Bereavement And Funerals' END LIKE @SearchPattern OR CASE r.RequestFor WHEN 1 THEN N'Certificate' WHEN 2 THEN N'Correction' END LIKE @SearchPattern
               OR CONVERT(varchar(10), r.RequestedAt, 101) + N' ' + CAST(CASE WHEN DATEPART(hour, r.RequestedAt) % 12 = 0 THEN 12 ELSE DATEPART(hour, r.RequestedAt) % 12 END AS varchar(2)) + N':' + RIGHT(N'0' + CAST(DATEPART(minute, r.RequestedAt) AS varchar(2)), 2) + CASE WHEN DATEPART(hour, r.RequestedAt) < 12 THEN N' AM' ELSE N' PM' END LIKE @SearchPattern OR CASE r.Status WHEN 1 THEN N'Requested' WHEN 2 THEN N'Approved' WHEN 3 THEN N'Rejected' END LIKE @SearchPattern OR r.DecisionNote LIKE @SearchPattern OR CASE WHEN r.Status = 2 AND e.UpdatedAt > r.RequestedAt THEN N'Yes' END LIKE @SearchPattern)
        OPTION (RECOMPILE);
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_SacramentRequest_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_Registration_Manage
    @ActionId                int,
    @ParishId                int                           = NULL,
    @UserId                  int                           = NULL,
    @RegistrationKey         uniqueidentifier              = NULL,
    @Id                      int                           = NULL,
    @Kind                    tinyint                       = NULL,
    @Status                  tinyint                       = NULL,
    @Name                    nvarchar(100)                 = NULL,
    @HomePhone               nvarchar(20)                  = NULL,
    @Email                   nvarchar(255)                 = NULL,
    @AddressLine1            nvarchar(255)                 = NULL,
    @AddressLine2            nvarchar(255)                 = NULL,
    @City                    nvarchar(100)                 = NULL,
    @StateId                 int                           = NULL,
    @ZipCode                 nvarchar(10)                  = NULL,
    @CountryId               int                           = NULL,
    @IsMailingSameAsPhysical bit                           = 1,
    @MailingAddressLine1     nvarchar(255)                 = NULL,
    @MailingAddressLine2     nvarchar(255)                 = NULL,
    @MailingCity             nvarchar(100)                 = NULL,
    @MailingStateId          int                           = NULL,
    @MailingZipCode          nvarchar(10)                  = NULL,
    @MailingCountryId        int                           = NULL,
    @Members                 Parish.RegistrationMemberType READONLY,
    @FamilyId                int                           = NULL,
    @Reason                  nvarchar(500)                 = NULL,
    @PageNumber              int                           = 1,
    @PageSize                int                           = 10,
    @Search                  nvarchar(100)                 = NULL,
    @SortBy                  nvarchar(50)                  = NULL,
    @SortDescending          bit                           = 0
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @SearchPattern nvarchar(402) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    DECLARE @FamilyKind tinyint = 1, @MemberKind tinyint = 2, @MaxMembers int = 50;

    IF @ActionId = 1
    BEGIN
        DECLARE @IsOpen bit, @PastorId int;
        SELECT @ParishId = p.Id, @IsOpen = p.IsMemberRegistrationEnabled, @PastorId = p.PastorId
        FROM Parish.ParishSetting AS ps
             INNER JOIN dbo.Parish AS p ON p.Id = ps.ParishId
        WHERE ps.RegistrationKey = @RegistrationKey AND p.MainParishId IS NULL AND p.IsDeleted = 0;

        IF @ParishId IS NULL
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF @IsOpen = 0
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END

        DECLARE @MemberCount int = (SELECT COUNT(1) FROM @Members);
        IF @Kind IS NULL OR @Kind NOT IN (1, 2) OR @MemberCount = 0 OR @MemberCount > @MaxMembers OR (@Kind = @MemberKind AND @MemberCount <> 1)
        BEGIN
            SELECT -10 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM @Members AS m
                   WHERE (m.PrefixId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Prefix WHERE Id = m.PrefixId AND IsActive = 1))
                      OR NOT EXISTS (SELECT 1 FROM dbo.Ethnicity WHERE Id = m.EthnicityId AND IsActive = 1)
                      OR NOT EXISTS (SELECT 1 FROM Parish.RelationshipType WHERE Id = m.RelationshipTypeId AND IsActive = 1)
                      OR NOT EXISTS (SELECT 1 FROM dbo.BloodGroup WHERE Id = m.BloodGroupId AND IsActive = 1)
                      OR (m.StudyLevelId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Parish.StudyLevel WHERE Id = m.StudyLevelId AND ParishId = @ParishId))
                      OR (m.ProgramId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Parish.Program WHERE Id = m.ProgramId AND ParishId = @ParishId
                                                                   AND (m.StudyLevelId IS NULL OR StudyLevelId IS NULL OR StudyLevelId = m.StudyLevelId)))
                      OR (m.OccupationId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Parish.Occupation WHERE Id = m.OccupationId AND ParishId = @ParishId))
                      OR m.AnnualIncome < 0)
        BEGIN
            SELECT -15 AS Result;
            RETURN;
        END

        IF @Kind = @FamilyKind
        BEGIN
            IF NOT EXISTS (SELECT 1 FROM dbo.Country WHERE Id = @CountryId AND IsActive = 1)
               OR (@IsMailingSameAsPhysical = 0 AND NOT EXISTS (SELECT 1 FROM dbo.Country WHERE Id = @MailingCountryId AND IsActive = 1))
            BEGIN
                SELECT -15 AS Result;
                RETURN;
            END

            IF (@StateId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.State WHERE Id = @StateId AND CountryId = @CountryId AND IsActive = 1))
               OR (@IsMailingSameAsPhysical = 0 AND @MailingStateId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.State WHERE Id = @MailingStateId AND CountryId = @MailingCountryId AND IsActive = 1))
            BEGIN
                SELECT -6 AS Result;
                RETURN;
            END

            IF (@StateId IS NULL AND EXISTS (SELECT 1 FROM dbo.State WHERE CountryId = @CountryId AND IsActive = 1))
               OR (@IsMailingSameAsPhysical = 0 AND @MailingStateId IS NULL AND EXISTS (SELECT 1 FROM dbo.State WHERE CountryId = @MailingCountryId AND IsActive = 1))
            BEGIN
                SELECT -8 AS Result;
                RETURN;
            END

            IF @IsMailingSameAsPhysical = 1
            BEGIN
                SELECT @MailingAddressLine1 = NULL, @MailingAddressLine2 = NULL, @MailingCity = NULL, @MailingStateId = NULL, @MailingZipCode = NULL, @MailingCountryId = NULL;
            END
        END
        ELSE
        BEGIN
            -- A member registration keeps the member's name, e-mail and mobile in the registration row (the grid and the search read one column) and, since script
            -- 099 (P62), the member's own address: one address, no mailing address, checked like a family's; it is the address of the one-person family (P61).
            SELECT @Name = LEFT(m.LastName + N', ' + m.FirstName, 210), @Email = NULLIF(m.Email, N''), @HomePhone = m.Mobile FROM @Members AS m;

            IF NOT EXISTS (SELECT 1 FROM dbo.Country WHERE Id = @CountryId AND IsActive = 1)
            BEGIN
                SELECT -15 AS Result;
                RETURN;
            END

            IF @StateId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.State WHERE Id = @StateId AND CountryId = @CountryId AND IsActive = 1)
            BEGIN
                SELECT -6 AS Result;
                RETURN;
            END

            IF @StateId IS NULL AND EXISTS (SELECT 1 FROM dbo.State WHERE CountryId = @CountryId AND IsActive = 1)
            BEGIN
                SELECT -8 AS Result;
                RETURN;
            END

            SELECT @IsMailingSameAsPhysical = 1, @MailingAddressLine1 = NULL, @MailingAddressLine2 = NULL, @MailingCity = NULL, @MailingStateId = NULL,
                   @MailingZipCode = NULL, @MailingCountryId = NULL;
        END

        IF @Email IS NOT NULL
           AND ((@Kind = @FamilyKind AND EXISTS (SELECT 1 FROM Parish.Family WHERE Email = @Email AND IsDeleted = 0))
                OR EXISTS (SELECT 1 FROM Parish.Registration WHERE ParishId = @ParishId AND Email = @Email AND Kind = @Kind AND Status = 1))
        BEGIN
            SELECT -97 AS Result;
            RETURN;
        END

        DECLARE @NewId int;
        BEGIN TRY
            BEGIN TRANSACTION;

            INSERT INTO Parish.Registration (ParishId, Kind, Name, HomePhone, Email, AddressLine1, AddressLine2, City, StateId, ZipCode, CountryId, IsMailingSameAsPhysical,
                                             MailingAddressLine1, MailingAddressLine2, MailingCity, MailingStateId, MailingZipCode, MailingCountryId)
            VALUES (@ParishId, @Kind, @Name, NULLIF(@HomePhone, N''), @Email, @AddressLine1, NULLIF(@AddressLine2, N''), @City, @StateId, @ZipCode, @CountryId, @IsMailingSameAsPhysical,
                    @MailingAddressLine1, NULLIF(@MailingAddressLine2, N''), @MailingCity, @MailingStateId, @MailingZipCode, @MailingCountryId);
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            -- The head is the member marked head, else the first row (the rule of the family form).
            INSERT INTO Parish.RegistrationMember (RegistrationId, RowNo, IsHead, PrefixId, FirstName, MiddleName, LastName, DateOfBirth, Gender, IsHispanic, EthnicityId,
                                                   RelationshipTypeId, Email, Mobile, BloodGroupId, MaritalStatus, StudyLevelId, ProgramId, OccupationId, AnnualIncome)
            SELECT @NewId, m.RowNo,
                   CASE WHEN @Kind = @FamilyKind AND m.RowNo = (SELECT TOP (1) h.RowNo FROM @Members AS h ORDER BY h.IsHead DESC, h.RowNo) THEN 1 ELSE 0 END,
                   m.PrefixId, m.FirstName, NULLIF(m.MiddleName, N''), m.LastName, m.DateOfBirth, m.Gender, m.IsHispanic, m.EthnicityId, m.RelationshipTypeId,
                   NULLIF(m.Email, N''), m.Mobile, m.BloodGroupId, m.MaritalStatus, m.StudyLevelId, m.ProgramId, m.OccupationId, m.AnnualIncome
            FROM @Members AS m;

            IF @PastorId IS NOT NULL
            BEGIN
                INSERT INTO Parish.Notification (ParishId, ToUserId, FromUserId, Title, Content, LinkPath)
                VALUES (@ParishId, @PastorId, NULL, LEFT(CASE @Kind WHEN @FamilyKind THEN N'New Family Registration: ' ELSE N'New Member Registration: ' END + @Name, 200), NULL, N'/registrations');
            END

            COMMIT TRANSACTION;
            SELECT @NewId AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        DECLARE @RegKind tinyint, @RegStatus tinyint, @RegEmail nvarchar(255), @DioceseId int, @FamilyPrefix nvarchar(15), @MemberPrefix nvarchar(15);
        DECLARE @FamilyCode nvarchar(20), @NextNumber int, @People int, @LastMemberNumber int, @NewFamilyId int;
        DECLARE @Inserted TABLE (RowNo int NOT NULL PRIMARY KEY, MemberId int NOT NULL, IsHead bit NOT NULL);

        SELECT @DioceseId = p.DioceseId, @FamilyPrefix = ps.FamilyCodePrefix, @MemberPrefix = ps.MemberCodePrefix
        FROM dbo.Parish AS p
             LEFT JOIN Parish.ParishSetting AS ps ON ps.ParishId = p.Id
        WHERE p.Id = @ParishId AND p.MainParishId IS NULL AND p.IsDeleted = 0;

        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @RegKind = Kind, @RegStatus = Status, @RegEmail = Email
            FROM Parish.Registration WITH (UPDLOCK, HOLDLOCK)
            WHERE Id = @Id AND ParishId = @ParishId;

            IF @RegKind IS NULL OR @DioceseId IS NULL
            BEGIN
                COMMIT TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            IF @RegStatus <> 1
            BEGIN
                COMMIT TRANSACTION;
                SELECT -98 AS Result;
                RETURN;
            END

            SET @People = (SELECT COUNT(1) FROM Parish.RegistrationMember WHERE RegistrationId = @Id);

            -- A member approved without a family (P61) needs the address the member gave (registrations sent before script 099 have none).
            IF @RegKind = @MemberKind AND @FamilyId IS NULL
               AND NOT EXISTS (SELECT 1 FROM Parish.Registration WHERE Id = @Id AND AddressLine1 IS NOT NULL AND City IS NOT NULL AND ZipCode IS NOT NULL AND CountryId IS NOT NULL)
            BEGIN
                COMMIT TRANSACTION;
                SELECT -16 AS Result;
                RETURN;
            END

            IF @RegKind = @FamilyKind OR @FamilyId IS NULL
            BEGIN
                IF @RegEmail IS NOT NULL AND EXISTS (SELECT 1 FROM Parish.Family WHERE Email = @RegEmail AND IsDeleted = 0)
                BEGIN
                    COMMIT TRANSACTION;
                    SELECT -97 AS Result;
                    RETURN;
                END

                UPDATE Parish.CodeCounter WITH (UPDLOCK, HOLDLOCK)
                SET @NextNumber = LastNumber = LastNumber + 1
                WHERE ParishId = @ParishId AND CodeKind = @FamilyKind;
                IF @@ROWCOUNT = 0
                BEGIN
                    SET @NextNumber = 1;
                    INSERT INTO Parish.CodeCounter (ParishId, CodeKind, LastNumber) VALUES (@ParishId, @FamilyKind, @NextNumber);
                END
                SET @FamilyCode = ISNULL(@FamilyPrefix, N'') + CAST(@NextNumber AS nvarchar(10));

                IF EXISTS (SELECT 1 FROM Parish.Family WHERE ParishId = @ParishId AND Code = @FamilyCode AND IsDeleted = 0)
                BEGIN
                    COMMIT TRANSACTION;
                    SELECT -99 AS Result;
                    RETURN;
                END
            END
            ELSE
            BEGIN
                IF NOT EXISTS (SELECT 1 FROM Parish.Family WHERE Id = @FamilyId AND ParishId = @ParishId AND IsDeleted = 0)
                BEGIN
                    COMMIT TRANSACTION;
                    SELECT -1 AS Result;
                    RETURN;
                END

                IF EXISTS (SELECT 1 FROM Parish.Family WHERE Id = @FamilyId AND IsActive = 0)
                BEGIN
                    COMMIT TRANSACTION;
                    SELECT -9 AS Result;
                    RETURN;
                END
            END

            UPDATE Parish.CodeCounter WITH (UPDLOCK, HOLDLOCK)
            SET @LastMemberNumber = LastNumber = LastNumber + @People
            WHERE ParishId = @ParishId AND CodeKind = @MemberKind;
            IF @@ROWCOUNT = 0
            BEGIN
                SET @LastMemberNumber = @People;
                INSERT INTO Parish.CodeCounter (ParishId, CodeKind, LastNumber) VALUES (@ParishId, @MemberKind, @LastMemberNumber);
            END

            DECLARE @Codes TABLE (RowNo int NOT NULL PRIMARY KEY, Code nvarchar(20) NOT NULL);
            INSERT INTO @Codes (RowNo, Code)
            SELECT r.RowNo, ISNULL(@MemberPrefix, N'') + CAST(@LastMemberNumber - @People + ROW_NUMBER() OVER (ORDER BY r.RowNo) AS nvarchar(10))
            FROM Parish.RegistrationMember AS r
            WHERE r.RegistrationId = @Id;

            IF EXISTS (SELECT 1 FROM @Codes AS c INNER JOIN Parish.Member AS x ON x.ParishId = @ParishId AND x.Code = c.Code AND x.IsDeleted = 0)
            BEGIN
                COMMIT TRANSACTION;
                SELECT -13 AS Result;
                RETURN;
            END

            IF @RegKind = @FamilyKind OR @FamilyId IS NULL
            BEGIN
                -- A family registration's family, or the one-person family of a member (named after the member's last name, the member's mobile and e-mail).
                INSERT INTO Parish.Family (ParishId, MissionParishId, Code, Name, HomePhone, Email, AddressLine1, AddressLine2, City, StateId, ZipCode, CountryId,
                                           IsMailingSameAsPhysical, MailingAddressLine1, MailingAddressLine2, MailingCity, MailingStateId, MailingZipCode, MailingCountryId,
                                           IsActive, CreatedBy)
                SELECT ParishId, NULL, @FamilyCode,
                       CASE WHEN Kind = @MemberKind THEN (SELECT TOP (1) rm.LastName FROM Parish.RegistrationMember AS rm WHERE rm.RegistrationId = @Id ORDER BY rm.RowNo) ELSE Name END,
                       ISNULL(HomePhone, N''), Email, AddressLine1, AddressLine2, City, StateId, ZipCode, CountryId,
                       IsMailingSameAsPhysical, MailingAddressLine1, MailingAddressLine2, MailingCity, MailingStateId, MailingZipCode, MailingCountryId, 1, @UserId
                FROM Parish.Registration
                WHERE Id = @Id;
                SET @NewFamilyId = CAST(SCOPE_IDENTITY() AS int);
            END
            ELSE
            BEGIN
                SET @NewFamilyId = @FamilyId;
            END

            MERGE Parish.Member AS target
            USING (SELECT r.RowNo, r.IsHead, c.Code, r.PrefixId, r.FirstName, r.MiddleName, r.LastName, r.DateOfBirth, r.Gender, r.IsHispanic, r.EthnicityId,
                          r.RelationshipTypeId, r.Email, r.Mobile, r.BloodGroupId, r.MaritalStatus, r.StudyLevelId, r.ProgramId, r.OccupationId, r.AnnualIncome
                   FROM Parish.RegistrationMember AS r
                        INNER JOIN @Codes AS c ON c.RowNo = r.RowNo
                   WHERE r.RegistrationId = @Id) AS source
            ON 1 = 0
            WHEN NOT MATCHED BY TARGET THEN
                INSERT (ParishId, FamilyId, UserId, Code, PrefixId, FirstName, MiddleName, LastName, DateOfBirth, Gender, IsHispanic, EthnicityId, RelationshipTypeId, Email, Mobile,
                        BloodGroupId, MaritalStatus, StudyLevelId, ProgramId, OccupationId, AnnualIncome, HasPortalAccess, IsActive, CreatedBy)
                VALUES (@ParishId, @NewFamilyId, NULL, source.Code, source.PrefixId, source.FirstName, source.MiddleName, source.LastName, source.DateOfBirth, source.Gender,
                        source.IsHispanic, source.EthnicityId, source.RelationshipTypeId, source.Email, source.Mobile, source.BloodGroupId, source.MaritalStatus,
                        source.StudyLevelId, source.ProgramId, source.OccupationId, source.AnnualIncome, 0, 1, @UserId)
            OUTPUT source.RowNo, inserted.Id, source.IsHead INTO @Inserted (RowNo, MemberId, IsHead);

            INSERT INTO Parish.MemberSacrament (MemberId, UpdatedBy)
            SELECT MemberId, @UserId FROM @Inserted;

            UPDATE r
            SET r.MemberId = i.MemberId
            FROM Parish.RegistrationMember AS r
                 INNER JOIN @Inserted AS i ON i.RowNo = r.RowNo
            WHERE r.RegistrationId = @Id;

            IF @RegKind = @FamilyKind OR @FamilyId IS NULL
            BEGIN
                UPDATE Parish.Family
                SET HeadMemberId = (SELECT TOP (1) MemberId FROM @Inserted ORDER BY IsHead DESC, RowNo)
                WHERE Id = @NewFamilyId;
            END

            UPDATE Parish.Registration
            SET Status = 2, DecidedBy = @UserId, DecidedAt = SYSUTCDATETIME(), FamilyId = @NewFamilyId
            WHERE Id = @Id;

            COMMIT TRANSACTION;
            SELECT @NewFamilyId AS Result;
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
        DECLARE @Current tinyint;
        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @Current = Status FROM Parish.Registration WITH (UPDLOCK) WHERE Id = @Id AND ParishId = @ParishId;

            IF @Current IS NULL
            BEGIN
                COMMIT TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            IF @Current <> 1
            BEGIN
                COMMIT TRANSACTION;
                SELECT -98 AS Result;
                RETURN;
            END

            UPDATE Parish.Registration
            SET Status = 3, Reason = @Reason, DecidedBy = @UserId, DecidedAt = SYSUTCDATETIME()
            WHERE Id = @Id;

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        SELECT r.Id, r.Kind, r.Status, r.Name, r.HomePhone, r.Email, r.AddressLine1, r.AddressLine2, r.City, r.StateId, s.Name AS StateName, r.ZipCode, r.CountryId,
               c.Name AS CountryName, r.IsMailingSameAsPhysical, r.MailingAddressLine1, r.MailingAddressLine2, r.MailingCity, r.MailingStateId, ms.Name AS MailingStateName,
               r.MailingZipCode, r.MailingCountryId, mc.Name AS MailingCountryName, r.SubmittedAt, r.DecidedAt,
               NULLIF(LTRIM(RTRIM(ISNULL(d.FirstName, N'') + N' ' + ISNULL(d.LastName, N''))), N'') AS DecidedByName, r.Reason, r.FamilyId, f.Code AS FamilyCode,
               f.Name AS FamilyName
        FROM Parish.Registration AS r
             LEFT JOIN dbo.State AS s ON s.Id = r.StateId
             LEFT JOIN dbo.Country AS c ON c.Id = r.CountryId
             LEFT JOIN dbo.State AS ms ON ms.Id = r.MailingStateId
             LEFT JOIN dbo.Country AS mc ON mc.Id = r.MailingCountryId
             LEFT JOIN dbo.UserDetails AS d ON d.Id = r.DecidedBy
             LEFT JOIN Parish.Family AS f ON f.Id = r.FamilyId
        WHERE r.Id = @Id AND r.ParishId = @ParishId;

        SELECT m.RowNo, m.IsHead, p.Name AS PrefixName, m.FirstName, m.MiddleName, m.LastName, m.DateOfBirth, m.Gender, m.IsHispanic, e.Name AS EthnicityName,
               t.Name AS RelationshipName, m.Email, m.Mobile, b.Code AS BloodGroupCode, m.MaritalStatus, m.MemberId, x.Code AS MemberCode,
               sl.Name AS StudyLevelName, pg.Name AS ProgramName, oc.Name AS OccupationName, m.AnnualIncome
        FROM Parish.RegistrationMember AS m
             INNER JOIN Parish.Registration AS r ON r.Id = m.RegistrationId
             LEFT JOIN dbo.Prefix AS p ON p.Id = m.PrefixId
             LEFT JOIN dbo.Ethnicity AS e ON e.Id = m.EthnicityId
             LEFT JOIN Parish.RelationshipType AS t ON t.Id = m.RelationshipTypeId
             LEFT JOIN dbo.BloodGroup AS b ON b.Id = m.BloodGroupId
             LEFT JOIN Parish.Member AS x ON x.Id = m.MemberId
             LEFT JOIN Parish.StudyLevel AS sl ON sl.Id = m.StudyLevelId
             LEFT JOIN Parish.Program AS pg ON pg.Id = m.ProgramId
             LEFT JOIN Parish.Occupation AS oc ON oc.Id = m.OccupationId
        WHERE m.RegistrationId = @Id AND r.ParishId = @ParishId
        ORDER BY m.IsHead DESC, m.RowNo;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);
        DECLARE @SortKey nvarchar(50) = CASE WHEN @SortBy = N'name' THEN N'name' ELSE N'submittedAt' END;
        -- The default order is the newest first: submittedAt ascending on request reverses it.
        DECLARE @Descending bit = CASE WHEN @SortKey = N'submittedAt' THEN CASE WHEN @SortBy = N'submittedAt' THEN ISNULL(@SortDescending, 0) ELSE 1 END ELSE ISNULL(@SortDescending, 0) END;

        INSERT INTO @Page (Id)
        SELECT r.Id
        FROM Parish.Registration AS r
        WHERE r.ParishId = @ParishId
          AND (@Kind IS NULL OR r.Kind = @Kind)
          AND (@Status IS NULL OR r.Status = @Status)
          AND (@SearchPattern IS NULL OR r.Name LIKE @SearchPattern OR r.Email LIKE @SearchPattern OR r.HomePhone LIKE @SearchPattern OR CONVERT(varchar(10), r.SubmittedAt, 101) + N' ' + CAST(CASE WHEN DATEPART(hour, r.SubmittedAt) % 12 = 0 THEN 12 ELSE DATEPART(hour, r.SubmittedAt) % 12 END AS varchar(2)) + N':' + RIGHT(N'0' + CAST(DATEPART(minute, r.SubmittedAt) AS varchar(2)), 2) + CASE WHEN DATEPART(hour, r.SubmittedAt) < 12 THEN N' AM' ELSE N' PM' END LIKE @SearchPattern
               OR CASE r.Status WHEN 1 THEN N'Waiting' WHEN 2 THEN N'Approved' WHEN 3 THEN N'Rejected' END LIKE @SearchPattern
               OR (r.Kind = 1 AND ((SELECT TOP (1) m.LastName + N', ' + m.FirstName FROM Parish.RegistrationMember AS m WHERE m.RegistrationId = r.Id ORDER BY m.IsHead DESC, m.RowNo) LIKE @SearchPattern
                                   OR CAST((SELECT COUNT(1) FROM Parish.RegistrationMember AS m WHERE m.RegistrationId = r.Id) AS nvarchar(20)) LIKE @SearchPattern))
               OR EXISTS (SELECT 1 FROM Parish.Family AS sf WHERE sf.Id = r.FamilyId AND sf.Code LIKE @SearchPattern))
        ORDER BY
            CASE WHEN @SortKey = N'name' AND @Descending = 0 THEN r.Name END ASC,
            CASE WHEN @SortKey = N'name' AND @Descending = 1 THEN r.Name END DESC,
            CASE WHEN @SortKey = N'submittedAt' AND @Descending = 0 THEN r.SubmittedAt END ASC,
            CASE WHEN @SortKey = N'submittedAt' AND @Descending = 1 THEN r.SubmittedAt END DESC,
            CASE WHEN @Descending = 0 THEN r.Id END ASC,
            CASE WHEN @Descending = 1 THEN r.Id END DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT r.Id, r.Kind, r.Status, r.Name, r.Email, r.HomePhone,
               (SELECT COUNT(1) FROM Parish.RegistrationMember AS m WHERE m.RegistrationId = r.Id) AS MemberCount,
               (SELECT TOP (1) m.LastName + N', ' + m.FirstName FROM Parish.RegistrationMember AS m WHERE m.RegistrationId = r.Id ORDER BY m.IsHead DESC, m.RowNo) AS HeadName,
               r.SubmittedAt, r.DecidedAt, NULLIF(LTRIM(RTRIM(ISNULL(d.FirstName, N'') + N' ' + ISNULL(d.LastName, N''))), N'') AS DecidedByName, r.Reason, r.FamilyId,
               f.Code AS FamilyCode
        FROM @Page AS pg
             INNER JOIN Parish.Registration AS r ON r.Id = pg.Id
             LEFT JOIN dbo.UserDetails AS d ON d.Id = r.DecidedBy
             LEFT JOIN Parish.Family AS f ON f.Id = r.FamilyId
        ORDER BY pg.RowNo;

        SELECT COUNT(1)
        FROM Parish.Registration AS r
        WHERE r.ParishId = @ParishId
          AND (@Kind IS NULL OR r.Kind = @Kind)
          AND (@Status IS NULL OR r.Status = @Status)
          AND (@SearchPattern IS NULL OR r.Name LIKE @SearchPattern OR r.Email LIKE @SearchPattern OR r.HomePhone LIKE @SearchPattern OR CONVERT(varchar(10), r.SubmittedAt, 101) + N' ' + CAST(CASE WHEN DATEPART(hour, r.SubmittedAt) % 12 = 0 THEN 12 ELSE DATEPART(hour, r.SubmittedAt) % 12 END AS varchar(2)) + N':' + RIGHT(N'0' + CAST(DATEPART(minute, r.SubmittedAt) AS varchar(2)), 2) + CASE WHEN DATEPART(hour, r.SubmittedAt) < 12 THEN N' AM' ELSE N' PM' END LIKE @SearchPattern
               OR CASE r.Status WHEN 1 THEN N'Waiting' WHEN 2 THEN N'Approved' WHEN 3 THEN N'Rejected' END LIKE @SearchPattern
               OR (r.Kind = 1 AND ((SELECT TOP (1) m.LastName + N', ' + m.FirstName FROM Parish.RegistrationMember AS m WHERE m.RegistrationId = r.Id ORDER BY m.IsHead DESC, m.RowNo) LIKE @SearchPattern
                                   OR CAST((SELECT COUNT(1) FROM Parish.RegistrationMember AS m WHERE m.RegistrationId = r.Id) AS nvarchar(20)) LIKE @SearchPattern))
               OR EXISTS (SELECT 1 FROM Parish.Family AS sf WHERE sf.Id = r.FamilyId AND sf.Code LIKE @SearchPattern));
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        DECLARE @FormParishId int, @FormCountryId int, @FormStateId int;
        SELECT @FormParishId = p.Id, @FormCountryId = p.CountryId, @FormStateId = p.StateId
        FROM Parish.ParishSetting AS ps
             INNER JOIN dbo.Parish AS p ON p.Id = ps.ParishId
        WHERE ps.RegistrationKey = @RegistrationKey AND p.MainParishId IS NULL AND p.IsDeleted = 0;

        SELECT p.Name AS ParishName, p.AddressLine1, p.AddressLine2, p.City, s.Name AS StateName, p.ZipCode, c.Name AS CountryName,
               NULLIF(LTRIM(RTRIM(ISNULL(u.FirstName, N'') + N' ' + ISNULL(u.LastName, N''))), N'') AS PastorName, p.IsMemberRegistrationEnabled AS IsOpen,
               p.CountryId AS ParishCountryId, p.StateId AS ParishStateId
        FROM dbo.Parish AS p
             LEFT JOIN dbo.State AS s ON s.Id = p.StateId
             LEFT JOIN dbo.Country AS c ON c.Id = p.CountryId
             LEFT JOIN dbo.UserDetails AS u ON u.Id = p.PastorId AND u.IsDeleted = 0
        WHERE p.Id = @FormParishId;

        IF @FormParishId IS NULL
            RETURN;

        SELECT c.Id AS CountryId, c.Name AS CountryName,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.State AS s WHERE s.CountryId = c.Id AND s.IsActive = 1) THEN 1 ELSE 0 END AS bit) AS HasStates
        FROM dbo.Country AS c
        WHERE c.IsActive = 1
        ORDER BY c.Name, c.Id;

        SELECT s.Id AS StateId, s.CountryId, s.Name AS StateName FROM dbo.State AS s WHERE s.IsActive = 1 ORDER BY s.Name, s.Id;
        SELECT Id, Name FROM dbo.Prefix WHERE IsActive = 1 ORDER BY Id;
        SELECT Id, Name FROM dbo.Ethnicity WHERE IsActive = 1 ORDER BY Name, Id;
        SELECT Id, Code, Name FROM dbo.BloodGroup WHERE IsActive = 1 ORDER BY Id;
        SELECT Id, Name FROM Parish.RelationshipType WHERE IsActive = 1 ORDER BY Id;
        SELECT Id, Name FROM Parish.StudyLevel WHERE ParishId = @FormParishId ORDER BY Name, Id;
        SELECT Id, Name, StudyLevelId FROM Parish.Program WHERE ParishId = @FormParishId ORDER BY Name, Id;
        SELECT Id, Name FROM Parish.Occupation WHERE ParishId = @FormParishId ORDER BY Name, Id;
        RETURN;
    END

    IF @ActionId = 7
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND MainParishId IS NULL AND IsDeleted = 0)
            RETURN;

        IF NOT EXISTS (SELECT 1 FROM Parish.ParishSetting WHERE ParishId = @ParishId)
        BEGIN
            BEGIN TRY
                INSERT INTO Parish.ParishSetting (ParishId, CreatedBy) VALUES (@ParishId, @UserId);
            END TRY
            BEGIN CATCH
                -- Another caller created the row first (2627 / 2601): its key is read below.
                IF ERROR_NUMBER() NOT IN (2601, 2627)
                    THROW;
            END CATCH
        END

        SELECT ps.RegistrationKey, p.IsMemberRegistrationEnabled AS IsOpen
        FROM Parish.ParishSetting AS ps
             INNER JOIN dbo.Parish AS p ON p.Id = ps.ParishId
        WHERE ps.ParishId = @ParishId;
        RETURN;
    END

    IF @ActionId = 8
    BEGIN
        DECLARE @Families TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Families (Id)
        SELECT f.Id
        FROM Parish.Family AS f
        WHERE f.ParishId = @ParishId AND f.IsDeleted = 0
          AND (@SearchPattern IS NULL OR f.Name + N' (' + f.Code + CASE WHEN f.IsActive = 1 THEN N'' ELSE N', Inactive' END + N')' LIKE @SearchPattern)
        ORDER BY f.Name, f.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT f.Id, f.Code, f.Name, f.IsActive
        FROM @Families AS x
             INNER JOIN Parish.Family AS f ON f.Id = x.Id
        ORDER BY x.RowNo;

        SELECT COUNT(1)
        FROM Parish.Family AS f
        WHERE f.ParishId = @ParishId AND f.IsDeleted = 0
          AND (@SearchPattern IS NULL OR f.Name + N' (' + f.Code + CASE WHEN f.IsActive = 1 THEN N'' ELSE N', Inactive' END + N')' LIKE @SearchPattern);
        RETURN;
    END
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_Survey_Manage
    @ActionId       int,
    @ParishId       int,
    @UserId         int           = NULL,
    @Id             int           = NULL,
    @Name           nvarchar(100) = NULL,
    @Description    nvarchar(500) = NULL,
    @IsActive       bit           = 1,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @SearchPattern nvarchar(402) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    IF @ActionId IN (1, 2)
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0)
           OR (@ActionId = 2 AND NOT EXISTS (SELECT 1 FROM Parish.Survey WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0))
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Parish.Survey WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId AND Name = @Name AND IsDeleted = 0 AND (@ActionId = 1 OR Id <> @Id))
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END

        IF @ActionId = 1
        BEGIN
            INSERT INTO Parish.Survey (ParishId, Name, Description, IsActive, CreatedBy) VALUES (@ParishId, @Name, @Description, @IsActive, @UserId);
            SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
            RETURN;
        END

        UPDATE Parish.Survey
        SET Name = @Name, Description = @Description, IsActive = @IsActive, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;
        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Parish.Survey WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            UPDATE Parish.SurveyQuestion SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE SurveyId = @Id AND IsDeleted = 0;
            UPDATE Parish.Survey SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        SELECT s.Id, s.Name, s.Description, s.IsActive, s.CreatedAt,
               (SELECT COUNT(1) FROM Parish.SurveyQuestion AS q WHERE q.SurveyId = s.Id AND q.IsDeleted = 0) AS QuestionCount,
               (SELECT COUNT(1) FROM Parish.SurveyResponse AS r WHERE r.SurveyId = s.Id) AS ResponseCount
        FROM Parish.Survey AS s
        WHERE s.Id = @Id AND s.ParishId = @ParishId AND s.IsDeleted = 0;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT s.Id
        FROM Parish.Survey AS s
        WHERE s.ParishId = @ParishId AND s.IsDeleted = 0
          AND (@SearchPattern IS NULL OR s.Name LIKE @SearchPattern OR s.Description LIKE @SearchPattern OR CASE WHEN s.IsActive = 1 THEN N'Active' ELSE N'Inactive' END LIKE @SearchPattern OR CONVERT(varchar(10), s.CreatedAt, 101) LIKE @SearchPattern
               OR CAST((SELECT COUNT(1) FROM Parish.SurveyQuestion AS sq WHERE sq.SurveyId = s.Id AND sq.IsDeleted = 0) AS nvarchar(20)) LIKE @SearchPattern OR CAST((SELECT COUNT(1) FROM Parish.SurveyResponse AS sr WHERE sr.SurveyId = s.Id) AS nvarchar(20)) LIKE @SearchPattern)
        ORDER BY CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN s.IsActive END ASC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN s.IsActive END DESC,
                 CASE WHEN @SortBy = N'createdAt' AND @SortDescending = 0 THEN s.CreatedAt END ASC,
                 CASE WHEN @SortBy = N'createdAt' AND @SortDescending = 1 THEN s.CreatedAt END DESC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN s.Name END DESC,
                 s.Name ASC,
                 s.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT s.Id, s.Name, s.Description, s.IsActive, s.CreatedAt,
               (SELECT COUNT(1) FROM Parish.SurveyQuestion AS q WHERE q.SurveyId = s.Id AND q.IsDeleted = 0) AS QuestionCount,
               (SELECT COUNT(1) FROM Parish.SurveyResponse AS r WHERE r.SurveyId = s.Id) AS ResponseCount
        FROM @Page AS pg
             INNER JOIN Parish.Survey AS s ON s.Id = pg.Id
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Survey AS s
        WHERE s.ParishId = @ParishId AND s.IsDeleted = 0
          AND (@SearchPattern IS NULL OR s.Name LIKE @SearchPattern OR s.Description LIKE @SearchPattern OR CASE WHEN s.IsActive = 1 THEN N'Active' ELSE N'Inactive' END LIKE @SearchPattern OR CONVERT(varchar(10), s.CreatedAt, 101) LIKE @SearchPattern
               OR CAST((SELECT COUNT(1) FROM Parish.SurveyQuestion AS sq WHERE sq.SurveyId = s.Id AND sq.IsDeleted = 0) AS nvarchar(20)) LIKE @SearchPattern OR CAST((SELECT COUNT(1) FROM Parish.SurveyResponse AS sr WHERE sr.SurveyId = s.Id) AS nvarchar(20)) LIKE @SearchPattern)
        OPTION (RECOMPILE);
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_Survey_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_SurveyResponse_Manage
    @ActionId   int,
    @ParishId   int,
    @UserId     int                     = NULL,
    @SurveyId   int                     = NULL,
    @QuestionId int                     = NULL,
    @PageNumber int                     = 1,
    @PageSize   int                     = 10,
    @Search     nvarchar(100)           = NULL,
    @Answers    Parish.SurveyAnswerType READONLY
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @SearchPattern nvarchar(402) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    DECLARE @TextType tinyint = 1, @SingleType tinyint = 2;

    IF @ActionId = 1
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT s.Id
        FROM Parish.Survey AS s
        WHERE s.ParishId = @ParishId AND s.IsDeleted = 0 AND s.IsActive = 1
          AND (@SearchPattern IS NULL OR s.Name LIKE @SearchPattern OR s.Description LIKE @SearchPattern
               OR CASE WHEN EXISTS (SELECT 1 FROM Parish.SurveyResponse AS sa WHERE sa.SurveyId = s.Id AND sa.UserId = @UserId) THEN N'Answered' ELSE N'Not Answered' END LIKE @SearchPattern
               OR CAST((SELECT COUNT(1) FROM Parish.SurveyQuestion AS sq WHERE sq.SurveyId = s.Id AND sq.IsDeleted = 0) AS nvarchar(20)) LIKE @SearchPattern)
          AND EXISTS (SELECT 1 FROM Parish.SurveyQuestion AS q WHERE q.SurveyId = s.Id AND q.IsDeleted = 0)
        ORDER BY s.Name, s.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT s.Id, s.Name, s.Description,
               (SELECT COUNT(1) FROM Parish.SurveyQuestion AS q WHERE q.SurveyId = s.Id AND q.IsDeleted = 0) AS QuestionCount,
               CAST(CASE WHEN r.Id IS NULL THEN 0 ELSE 1 END AS bit) AS Answered, r.SubmittedAt
        FROM @Page AS pg
             INNER JOIN Parish.Survey AS s ON s.Id = pg.Id
             LEFT JOIN Parish.SurveyResponse AS r ON r.SurveyId = s.Id AND r.UserId = @UserId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Survey AS s
        WHERE s.ParishId = @ParishId AND s.IsDeleted = 0 AND s.IsActive = 1
          AND (@SearchPattern IS NULL OR s.Name LIKE @SearchPattern OR s.Description LIKE @SearchPattern
               OR CASE WHEN EXISTS (SELECT 1 FROM Parish.SurveyResponse AS sa WHERE sa.SurveyId = s.Id AND sa.UserId = @UserId) THEN N'Answered' ELSE N'Not Answered' END LIKE @SearchPattern
               OR CAST((SELECT COUNT(1) FROM Parish.SurveyQuestion AS sq WHERE sq.SurveyId = s.Id AND sq.IsDeleted = 0) AS nvarchar(20)) LIKE @SearchPattern)
          AND EXISTS (SELECT 1 FROM Parish.SurveyQuestion AS q WHERE q.SurveyId = s.Id AND q.IsDeleted = 0)
        OPTION (RECOMPILE);
        RETURN;
    END

    -- The form and the save need an open survey: a live, active survey of the parish with at least one live question.
    DECLARE @Open bit = CASE WHEN @ActionId IN (2, 3)
                                  AND EXISTS (SELECT 1 FROM Parish.Survey AS s
                                              WHERE s.Id = @SurveyId AND s.ParishId = @ParishId AND s.IsDeleted = 0 AND s.IsActive = 1
                                                AND EXISTS (SELECT 1 FROM Parish.SurveyQuestion AS q WHERE q.SurveyId = s.Id AND q.IsDeleted = 0))
                             THEN 1 ELSE 0 END;

    IF @ActionId = 3 AND @Open = 0
    BEGIN
        SELECT 0 AS Result;
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        SELECT s.Id, s.Name, s.Description, CAST(CASE WHEN r.Id IS NULL THEN 0 ELSE 1 END AS bit) AS Answered, r.SubmittedAt
        FROM Parish.Survey AS s
             LEFT JOIN Parish.SurveyResponse AS r ON r.SurveyId = s.Id AND r.UserId = @UserId
        WHERE s.Id = @SurveyId AND @Open = 1;

        SELECT q.Id, q.QuestionText, q.FieldType, q.IsRequired, q.SortOrder
        FROM Parish.SurveyQuestion AS q
        WHERE q.SurveyId = @SurveyId AND q.IsDeleted = 0 AND @Open = 1
        ORDER BY q.SortOrder, q.Id;

        SELECT o.Id, o.QuestionId, o.OptionText, o.SortOrder
        FROM Parish.SurveyQuestionOption AS o
             INNER JOIN Parish.SurveyQuestion AS q ON q.Id = o.QuestionId
        WHERE q.SurveyId = @SurveyId AND q.IsDeleted = 0 AND o.IsDeleted = 0 AND @Open = 1
        ORDER BY o.QuestionId, o.SortOrder, o.Id;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        IF EXISTS (SELECT 1 FROM Parish.SurveyResponse WITH (UPDLOCK, HOLDLOCK) WHERE SurveyId = @SurveyId AND UserId = @UserId)
        BEGIN
            SELECT -99 AS Result;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM @Answers)
        BEGIN
            SELECT -8 AS Result;
            RETURN;
        END

        DECLARE @Live TABLE (Id int PRIMARY KEY, FieldType tinyint NOT NULL, IsRequired bit NOT NULL);
        INSERT INTO @Live (Id, FieldType, IsRequired)
        SELECT q.Id, q.FieldType, q.IsRequired FROM Parish.SurveyQuestion AS q WHERE q.SurveyId = @SurveyId AND q.IsDeleted = 0;

        IF EXISTS (SELECT 1
                   FROM @Answers AS a
                        LEFT JOIN @Live AS q ON q.Id = a.QuestionId
                        LEFT JOIN Parish.SurveyQuestionOption AS o ON o.Id = a.OptionId AND o.QuestionId = a.QuestionId AND o.IsDeleted = 0
                   WHERE q.Id IS NULL
                      OR (q.FieldType = @TextType AND (a.OptionId IS NOT NULL OR NULLIF(LTRIM(RTRIM(a.AnswerText)), N'') IS NULL))
                      OR (q.FieldType <> @TextType AND (a.AnswerText IS NOT NULL OR o.Id IS NULL)))
           OR EXISTS (SELECT 1 FROM @Answers GROUP BY QuestionId, OptionId HAVING COUNT(1) > 1)
           OR EXISTS (SELECT 1 FROM @Answers AS a INNER JOIN @Live AS q ON q.Id = a.QuestionId
                      WHERE q.FieldType IN (@TextType, @SingleType) GROUP BY a.QuestionId HAVING COUNT(1) > 1)
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM @Live AS q WHERE q.IsRequired = 1 AND NOT EXISTS (SELECT 1 FROM @Answers AS a WHERE a.QuestionId = q.Id))
        BEGIN
            SELECT -7 AS Result;
            RETURN;
        END

        DECLARE @ResponseId int;
        BEGIN TRY
            BEGIN TRANSACTION;

            INSERT INTO Parish.SurveyResponse (SurveyId, UserId) VALUES (@SurveyId, @UserId);
            SET @ResponseId = CAST(SCOPE_IDENTITY() AS int);

            INSERT INTO Parish.SurveyAnswer (ResponseId, QuestionId, OptionId, AnswerText)
            SELECT @ResponseId, a.QuestionId, a.OptionId, CASE WHEN a.OptionId IS NULL THEN LTRIM(RTRIM(a.AnswerText)) END
            FROM @Answers AS a;

            COMMIT TRANSACTION;
            SELECT @ResponseId AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        -- Every result set is answered, empty when the survey is not a live one of the parish.
        DECLARE @Found bit = CASE WHEN EXISTS (SELECT 1 FROM Parish.Survey WHERE Id = @SurveyId AND ParishId = @ParishId AND IsDeleted = 0) THEN 1 ELSE 0 END;

        SELECT s.Id, s.Name, s.Description, s.IsActive,
               (SELECT COUNT(1) FROM Parish.SurveyResponse AS r WHERE r.SurveyId = s.Id) AS ResponseCount
        FROM Parish.Survey AS s
        WHERE s.Id = @SurveyId AND @Found = 1;

        SELECT q.Id, q.QuestionText, q.FieldType, q.IsRequired, q.SortOrder,
               (SELECT COUNT(DISTINCT a.ResponseId) FROM Parish.SurveyAnswer AS a WHERE a.QuestionId = q.Id) AS AnswerCount
        FROM Parish.SurveyQuestion AS q
        WHERE q.SurveyId = @SurveyId AND q.IsDeleted = 0 AND @Found = 1
        ORDER BY q.SortOrder, q.Id;

        SELECT o.Id, o.QuestionId, o.OptionText, o.SortOrder, o.IsDeleted AS IsRemoved,
               (SELECT COUNT(1) FROM Parish.SurveyAnswer AS a WHERE a.QuestionId = o.QuestionId AND a.OptionId = o.Id) AS AnswerCount
        FROM Parish.SurveyQuestionOption AS o
             INNER JOIN Parish.SurveyQuestion AS q ON q.Id = o.QuestionId
        WHERE q.SurveyId = @SurveyId AND q.IsDeleted = 0 AND @Found = 1
          AND (o.IsDeleted = 0 OR EXISTS (SELECT 1 FROM Parish.SurveyAnswer AS a WHERE a.QuestionId = o.QuestionId AND a.OptionId = o.Id))
        ORDER BY o.QuestionId, o.IsDeleted, o.SortOrder, o.Id;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Parish.SurveyQuestion AS q INNER JOIN Parish.Survey AS s ON s.Id = q.SurveyId
                       WHERE q.Id = @QuestionId AND q.IsDeleted = 0 AND s.ParishId = @ParishId AND s.IsDeleted = 0)
        BEGIN
            SELECT CAST(NULL AS int) AS Id, CAST(NULL AS nvarchar(1000)) AS AnswerText, CAST(NULL AS datetime2(3)) AS SubmittedAt WHERE 1 = 0;
            SELECT 0 AS TotalCount;
            RETURN;
        END

        -- The page is chosen on the narrow index first; only its rows are joined to their response.
        DECLARE @TextPage TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);
        INSERT INTO @TextPage (Id)
        SELECT a.Id
        FROM Parish.SurveyAnswer AS a
        WHERE a.QuestionId = @QuestionId AND a.OptionId IS NULL
        ORDER BY a.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT a.Id, a.AnswerText, r.SubmittedAt
        FROM @TextPage AS pg
             INNER JOIN Parish.SurveyAnswer AS a ON a.Id = pg.Id
             INNER JOIN Parish.SurveyResponse AS r ON r.Id = a.ResponseId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount FROM Parish.SurveyAnswer WHERE QuestionId = @QuestionId AND OptionId IS NULL;
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_SurveyResponse_Manage: unknown @ActionId.', 1;
END
GO

