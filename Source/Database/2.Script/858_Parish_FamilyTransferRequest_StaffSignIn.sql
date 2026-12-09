-- Version 3 of Parish.usp_FamilyTransferRequest_Manage (phase 16 step E, scripts 855 and 856; security review of step F, 2026-12-09, owner go-ahead): the
-- acceptance (ActionId 10) is refused with -6 when a live member of the family is linked to a sign-in that holds any role other than Member (10), as its
-- primary role or in dbo.UserRole. Before, the acceptance moved the parish and diocese of the members' role 10 sign-ins without looking at dbo.UserRole, so
-- an account that also held a staff role (Admin, Pastor, Staff, 11, 12) could carry that role into another parish or diocese; an account whose primary role
-- is staff was left behind while its member moved. Script 857 applies the same rule to a family formation (-10).
-- Result codes are those of script 855 plus -6 (a moving member's sign-in holds a staff role). Every other ActionId is unchanged from script 856.
-- Depends on: 855_Parish_FamilyTransferRequest.sql, 856_Parish_FamilyTransferRequest_ListPaging.sql. Safe to run more than once; run it after every run of
-- 855 or 856 (each of them puts an older version back). Run with sqlcmd -C -I -b.

CREATE OR ALTER PROCEDURE Parish.usp_FamilyTransferRequest_Manage
    @ActionId       int,
    @ParishId       int,
    @UserId         int,
    @RoleId         int            = NULL,
    @Id             int            = NULL,
    @FamilyId       int            = NULL,
    @ToParishId     int            = NULL,
    @Reason         nvarchar(500)  = NULL,
    @ProposedOn     date           = NULL,
    @Remarks        nvarchar(500)  = NULL,
    @Note           nvarchar(500)  = NULL,
    @Box            tinyint        = NULL,
    @Status         tinyint        = NULL,
    @PageNumber     int            = 1,
    @PageSize       int            = 10,
    @Search         nvarchar(100)  = NULL,
    @SortBy         nvarchar(50)   = NULL,
    @SortDescending bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Now datetime2(3) = SYSUTCDATETIME(), @Today date = CAST(SYSUTCDATETIME() AS date);
    DECLARE @RequestKind tinyint = 13, @AdminRoleId int = 1, @PastorRoleId int = 6, @MemberRoleId int = 10;
    DECLARE @IsMember bit = CASE WHEN @RoleId IS NULL OR @RoleId <= 0 OR @RoleId = @MemberRoleId THEN 1 ELSE 0 END;  -- fail closed: no or a bad role is a Member
    DECLARE @SearchPattern nvarchar(402) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL
                                                ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    DECLARE @StatusTitle TABLE (Status tinyint PRIMARY KEY, Title nvarchar(40) NOT NULL);
    INSERT INTO @StatusTitle (Status, Title) VALUES (1, N'Pending Source Parish Approval'), (2, N'Pending Destination Parish Approval'), (3, N'Returned For Correction'),
                                                    (4, N'Rejected'), (5, N'Canceled'), (6, N'Completed');

    -- The caller's own member and family (a Member), and whether the caller heads it.
    DECLARE @OwnFamilyId int, @IsHead bit = 0;
    IF @IsMember = 1
        SELECT TOP (1) @OwnFamilyId = m.FamilyId, @IsHead = CASE WHEN f.HeadMemberId = m.Id THEN 1 ELSE 0 END
        FROM Parish.Member AS m
             INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId AND f.IsDeleted = 0
        WHERE m.UserId = @UserId AND m.ParishId = @ParishId AND m.IsDeleted = 0 AND m.IsArchived = 0;

    -- The users told of an event: the Admins and Pastor of a parish (and its pastor, when an active user).
    DECLARE @Recipients TABLE (ParishId int NOT NULL, UserId int NOT NULL, PRIMARY KEY (ParishId, UserId));

    IF @ActionId IN (1, 2)
    BEGIN
        DECLARE @FromParishId int, @Code nvarchar(20), @NextNumber int, @ReqStatus tinyint, @ReqBy int, @ReqFamily int;

        IF @ActionId = 1
        BEGIN
            IF @IsMember = 1
            BEGIN
                IF @OwnFamilyId IS NULL OR @IsHead = 0
                BEGIN
                    SELECT -4 AS Result, CAST(NULL AS int) AS Id;
                    RETURN;
                END
                SET @FamilyId = @OwnFamilyId;
            END
            SELECT @FromParishId = ParishId FROM Parish.Family WHERE Id = @FamilyId AND ParishId = @ParishId AND IsDeleted = 0;
            IF @FromParishId IS NULL
            BEGIN
                SELECT 0 AS Result, CAST(NULL AS int) AS Id;
                RETURN;
            END
        END

        IF @ToParishId = @ParishId
        BEGIN
            SELECT -2 AS Result, @Id AS Id;
            RETURN;
        END
        IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ToParishId AND MainParishId IS NULL AND IsDeleted = 0)
        BEGIN
            SELECT -1 AS Result, @Id AS Id;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            IF @ActionId = 1
            BEGIN
                IF EXISTS (SELECT 1 FROM Parish.FamilyTransferRequest WITH (UPDLOCK, HOLDLOCK) WHERE FamilyId = @FamilyId AND Status IN (1, 2, 3))
                BEGIN
                    COMMIT TRANSACTION;
                    SELECT -3 AS Result, CAST(NULL AS int) AS Id;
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
                SET @Code = N'FT' + CASE WHEN @NextNumber < 10000 THEN RIGHT(N'000' + CAST(@NextNumber AS nvarchar(10)), 4) ELSE CAST(@NextNumber AS nvarchar(10)) END;

                INSERT INTO Parish.FamilyTransferRequest (Code, FamilyId, FromParishId, ToParishId, Reason, ProposedOn, Remarks, RequestedBy)
                VALUES (@Code, @FamilyId, @ParishId, @ToParishId, @Reason, @ProposedOn, @Remarks, @UserId);
                SET @Id = CAST(SCOPE_IDENTITY() AS int);
                INSERT INTO Parish.FamilyTransferRequestHistory (RequestId, Action, Note, ByUserId) VALUES (@Id, 1, @Reason, @UserId);
            END
            ELSE
            BEGIN
                SELECT @ReqStatus = Status, @ReqBy = RequestedBy, @Code = Code, @ReqFamily = FamilyId
                FROM Parish.FamilyTransferRequest WITH (UPDLOCK, HOLDLOCK)
                WHERE Id = @Id AND FromParishId = @ParishId AND (@IsMember = 0 OR (RequestedBy = @UserId AND FamilyId = @OwnFamilyId AND @IsHead = 1));
                IF @ReqStatus IS NULL
                BEGIN
                    COMMIT TRANSACTION;
                    SELECT 0 AS Result, @Id AS Id;
                    RETURN;
                END
                IF @ReqStatus <> 3
                BEGIN
                    COMMIT TRANSACTION;
                    SELECT -5 AS Result, @Id AS Id;
                    RETURN;
                END
                UPDATE Parish.FamilyTransferRequest
                SET ToParishId = @ToParishId, Reason = @Reason, ProposedOn = @ProposedOn, Remarks = @Remarks, Status = 1, SourceDecidedBy = NULL, SourceDecidedAt = NULL,
                    SourceNote = NULL, DestinationDecidedBy = NULL, DestinationDecidedAt = NULL, DestinationNote = NULL, UpdatedAt = @Now
                WHERE Id = @Id;
                INSERT INTO Parish.FamilyTransferRequestHistory (RequestId, Action, Note, ByUserId) VALUES (@Id, 2, @Reason, @UserId);
            END

            INSERT INTO @Recipients (ParishId, UserId)
            SELECT u.ParishId, u.Id FROM dbo.UserDetails AS u WHERE u.ParishId = @ParishId AND u.PrimaryRoleId IN (@AdminRoleId, @PastorRoleId) AND u.IsActive = 1 AND u.IsDeleted = 0
            UNION
            SELECT p.Id, p.PastorId FROM dbo.Parish AS p INNER JOIN dbo.UserDetails AS pu ON pu.Id = p.PastorId AND pu.IsActive = 1 AND pu.IsDeleted = 0 WHERE p.Id = @ParishId;
            INSERT INTO Parish.Notification (ParishId, ToUserId, FromUserId, Title, Content, LinkPath)
            SELECT r.ParishId, r.UserId, @UserId, CASE @ActionId WHEN 1 THEN N'New Family Transfer Request ' ELSE N'Family Transfer Request Resubmitted ' END + @Code, @Reason, N'/family-transfers'
            FROM @Recipients AS r WHERE r.UserId <> @UserId;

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

    IF @ActionId IN (3, 7, 8, 9, 10)
    BEGIN
        DECLARE @CurStatus tinyint, @CurFrom int, @CurTo int, @CurFamily int, @CurCode nvarchar(20), @CurBy int, @IsSource bit = 0, @IsDestination bit = 0;
        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @CurStatus = Status, @CurFrom = FromParishId, @CurTo = ToParishId, @CurFamily = FamilyId, @CurCode = Code, @CurBy = RequestedBy
            FROM Parish.FamilyTransferRequest WITH (UPDLOCK, HOLDLOCK)
            WHERE Id = @Id;
            SET @IsSource = CASE WHEN @CurFrom = @ParishId THEN 1 ELSE 0 END;
            SET @IsDestination = CASE WHEN @CurTo = @ParishId THEN 1 ELSE 0 END;

            -- Visible to the action: cancel by the requester or the source staff; the decisions by the staff of the parish whose turn it is.
            IF @CurStatus IS NULL
               OR (@ActionId = 3 AND NOT (@IsSource = 1 AND (@IsMember = 0 OR (@CurBy = @UserId AND @CurFamily = @OwnFamilyId AND @IsHead = 1))))
               OR (@ActionId = 7 AND @IsSource = 0)
               OR (@ActionId = 10 AND @IsDestination = 0)
               OR (@ActionId IN (8, 9) AND @IsSource = 0 AND @IsDestination = 0)
            BEGIN
                COMMIT TRANSACTION;
                SELECT 0 AS Result, @Id AS Id;
                RETURN;
            END

            IF @ActionId IN (7, 8, 9, 10) AND @IsMember = 1
            BEGIN
                COMMIT TRANSACTION;
                SELECT -4 AS Result, @Id AS Id;
                RETURN;
            END

            IF (@ActionId = 3 AND @CurStatus NOT IN (1, 3))
               OR (@ActionId = 7 AND @CurStatus <> 1)
               OR (@ActionId = 10 AND @CurStatus <> 2)
               OR (@ActionId IN (8, 9) AND NOT ((@IsSource = 1 AND @CurStatus = 1) OR (@IsDestination = 1 AND @CurStatus = 2)))
            BEGIN
                COMMIT TRANSACTION;
                SELECT -5 AS Result, @Id AS Id;
                RETURN;
            END

            -- Only Member sign-ins move with a family: a moving member linked to an account with any other role (primary or in dbo.UserRole) refuses the
            -- acceptance, so a staff role never follows an account into another parish or diocese (security review of step F, script 858).
            IF @ActionId = 10 AND EXISTS (SELECT 1 FROM Parish.Member AS m
                                               INNER JOIN dbo.UserDetails AS u ON u.Id = m.UserId
                                          WHERE m.FamilyId = @CurFamily AND m.IsDeleted = 0
                                            AND (u.PrimaryRoleId <> @MemberRoleId OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.UserId = u.Id AND ur.RoleId <> @MemberRoleId)))
            BEGIN
                COMMIT TRANSACTION;
                SELECT -6 AS Result, @Id AS Id;
                RETURN;
            END

            -- F6: a code clash at the destination refuses the acceptance until staff fix it.
            IF @ActionId = 10 AND EXISTS (SELECT 1 FROM Parish.Family AS f INNER JOIN Parish.Family AS t ON t.ParishId = @CurTo AND t.Code = f.Code AND t.IsDeleted = 0 AND t.Id <> f.Id WHERE f.Id = @CurFamily)
            BEGIN
                COMMIT TRANSACTION;
                SELECT -99 AS Result, @Id AS Id;
                RETURN;
            END
            IF @ActionId = 10 AND EXISTS (SELECT 1 FROM Parish.Member AS m INNER JOIN Parish.Member AS t ON t.ParishId = @CurTo AND t.Code = m.Code AND t.IsDeleted = 0 AND t.Id <> m.Id WHERE m.FamilyId = @CurFamily AND m.IsDeleted = 0)
            BEGIN
                COMMIT TRANSACTION;
                SELECT -13 AS Result, @Id AS Id;
                RETURN;
            END

            -- The family must still be a live family of the source parish (it may have been deleted after the approval).
            IF @ActionId = 10 AND NOT EXISTS (SELECT 1 FROM Parish.Family WITH (UPDLOCK, HOLDLOCK) WHERE Id = @CurFamily AND ParishId = @CurFrom AND IsDeleted = 0)
            BEGIN
                COMMIT TRANSACTION;
                SELECT -5 AS Result, @Id AS Id;
                RETURN;
            END

            DECLARE @DecidedBySource bit = CASE WHEN @ActionId = 7 OR (@ActionId IN (8, 9) AND @CurStatus = 1) THEN 1 ELSE 0 END;
            UPDATE Parish.FamilyTransferRequest
            SET Status = CASE @ActionId WHEN 3 THEN 5 WHEN 7 THEN 2 WHEN 8 THEN 3 WHEN 9 THEN 4 ELSE 6 END,
                SourceDecidedBy = CASE WHEN @DecidedBySource = 1 THEN @UserId ELSE SourceDecidedBy END,
                SourceDecidedAt = CASE WHEN @DecidedBySource = 1 THEN @Now ELSE SourceDecidedAt END,
                SourceNote = CASE WHEN @DecidedBySource = 1 THEN @Note ELSE SourceNote END,
                DestinationDecidedBy = CASE WHEN @ActionId IN (8, 9, 10) AND @DecidedBySource = 0 THEN @UserId ELSE DestinationDecidedBy END,
                DestinationDecidedAt = CASE WHEN @ActionId IN (8, 9, 10) AND @DecidedBySource = 0 THEN @Now ELSE DestinationDecidedAt END,
                DestinationNote = CASE WHEN @ActionId IN (8, 9, 10) AND @DecidedBySource = 0 THEN @Note ELSE DestinationNote END,
                EffectiveOn = CASE WHEN @ActionId = 10 THEN @Today ELSE EffectiveOn END,
                UpdatedAt = @Now
            WHERE Id = @Id;

            INSERT INTO Parish.FamilyTransferRequestHistory (RequestId, Action, Note, ByUserId)
            VALUES (@Id, CASE @ActionId WHEN 3 THEN 6 WHEN 7 THEN 3 WHEN 8 THEN 4 WHEN 9 THEN 5 ELSE 7 END, @Note, @UserId);

            IF @ActionId = 10
            BEGIN
                DECLARE @ToDioceseId int = (SELECT DioceseId FROM dbo.Parish WHERE Id = @CurTo);
                DECLARE @Reason10 nvarchar(500) = (SELECT Reason FROM Parish.FamilyTransferRequest WHERE Id = @Id);

                INSERT INTO Parish.FamilyTransfer (FamilyId, FromParishId, FromMissionParishId, ToParishId, ToMissionParishId, PastorFeedback, CreatedBy, RequestId)
                SELECT f.Id, @CurFrom, f.MissionParishId, @CurTo, NULL, @Reason10, @UserId, @Id FROM Parish.Family AS f WHERE f.Id = @CurFamily;

                -- A family that moves leaves its base community and gives up the presidency there (the rule of script 084).
                UPDATE b
                SET b.PresidentMemberId = NULL, b.UpdatedBy = @UserId, b.UpdatedAt = @Now
                FROM Parish.BaseCommunity AS b
                     INNER JOIN Parish.Member AS m ON m.Id = b.PresidentMemberId
                WHERE m.FamilyId = @CurFamily;

                UPDATE Parish.Family
                SET ParishId = @CurTo, MissionParishId = NULL, BaseCommunityId = NULL, UpdatedBy = @UserId, UpdatedAt = @Now
                WHERE Id = @CurFamily;

                UPDATE Parish.Member
                SET ParishId = @CurTo, UpdatedBy = @UserId, UpdatedAt = @Now
                WHERE FamilyId = @CurFamily AND IsDeleted = 0;

                UPDATE u
                SET u.ParishId = @CurTo, u.DioceseId = @ToDioceseId, u.UpdatedBy = @UserId, u.UpdatedAt = @Now
                FROM dbo.UserDetails AS u
                     INNER JOIN Parish.Member AS m ON m.UserId = u.Id
                WHERE m.FamilyId = @CurFamily AND m.IsDeleted = 0 AND u.PrimaryRoleId = @MemberRoleId;  -- only the members' own sign-ins; a staff account never changes parish here
            END

            -- F11: who is told.
            IF @ActionId = 7
                INSERT INTO @Recipients (ParishId, UserId)
                SELECT u.ParishId, u.Id FROM dbo.UserDetails AS u WHERE u.ParishId = @CurTo AND u.PrimaryRoleId IN (@AdminRoleId, @PastorRoleId) AND u.IsActive = 1 AND u.IsDeleted = 0
                UNION
                SELECT p.Id, p.PastorId FROM dbo.Parish AS p INNER JOIN dbo.UserDetails AS pu ON pu.Id = p.PastorId AND pu.IsActive = 1 AND pu.IsDeleted = 0 WHERE p.Id = @CurTo;
            IF @ActionId = 10
                INSERT INTO @Recipients (ParishId, UserId)
                SELECT u.ParishId, u.Id FROM dbo.UserDetails AS u WHERE u.ParishId = @CurFrom AND u.PrimaryRoleId IN (@AdminRoleId, @PastorRoleId) AND u.IsActive = 1 AND u.IsDeleted = 0
                UNION
                SELECT p.Id, p.PastorId FROM dbo.Parish AS p INNER JOIN dbo.UserDetails AS pu ON pu.Id = p.PastorId AND pu.IsActive = 1 AND pu.IsDeleted = 0 WHERE p.Id = @CurFrom
                UNION
                SELECT u.ParishId, u.Id FROM dbo.UserDetails AS u INNER JOIN Parish.Member AS m ON m.UserId = u.Id WHERE m.FamilyId = @CurFamily AND m.IsDeleted = 0 AND u.IsActive = 1 AND u.IsDeleted = 0;
            IF @ActionId IN (7, 8, 9, 10)
                INSERT INTO @Recipients (ParishId, UserId)
                SELECT u.ParishId, u.Id FROM dbo.UserDetails AS u
                WHERE u.Id = @CurBy AND u.ParishId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM @Recipients AS x WHERE x.ParishId = u.ParishId AND x.UserId = u.Id);

            INSERT INTO Parish.Notification (ParishId, ToUserId, FromUserId, Title, Content, LinkPath)
            SELECT r.ParishId, r.UserId, @UserId,
                   N'Family Transfer Request ' + @CurCode + N' ' + CASE @ActionId WHEN 7 THEN N'Approved By The Source Parish' WHEN 8 THEN N'Returned For Correction'
                                                                                  WHEN 9 THEN N'Rejected' ELSE N'Completed' END,
                   @Note,
                   CASE WHEN r.UserId = @CurBy AND EXISTS (SELECT 1 FROM dbo.UserDetails AS u WHERE u.Id = r.UserId AND u.PrimaryRoleId = @MemberRoleId) THEN N'/family-transfer' ELSE N'/family-transfers' END
            FROM @Recipients AS r WHERE r.UserId <> @UserId;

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

    IF @ActionId = 4
    BEGIN
        DECLARE @SeeFamily int = (SELECT r.FamilyId FROM Parish.FamilyTransferRequest AS r
                                  WHERE r.Id = @Id
                                    AND ((@IsMember = 0 AND (r.FromParishId = @ParishId OR (r.ToParishId = @ParishId AND (r.Status = 2 OR r.DestinationDecidedAt IS NOT NULL))))
                                         OR (@IsMember = 1 AND r.FamilyId = @OwnFamilyId)));

        SELECT r.Id, r.Code, r.FamilyId, f.Code AS FamilyCode, f.Name AS FamilyName, NULLIF(LTRIM(RTRIM(ISNULL(h.LastName, N'') + N', ' + ISNULL(h.FirstName, N''))), N',') AS HeadName,
               r.FromParishId, fp.Name AS FromParishName, fd.Name AS FromDioceseName, r.ToParishId, tp.Name AS ToParishName, td.Name AS ToDioceseName,
               r.Reason, r.ProposedOn, r.Remarks, r.Status, s.Title AS StatusName, r.RequestedAt, NULLIF(LTRIM(RTRIM(ISNULL(ru.LastName, N'') + N', ' + ISNULL(ru.FirstName, N''))), N',') AS RequestedByName,
               r.SourceDecidedAt, NULLIF(LTRIM(RTRIM(ISNULL(su.LastName, N'') + N', ' + ISNULL(su.FirstName, N''))), N',') AS SourceDecidedByName, r.SourceNote,
               r.DestinationDecidedAt, NULLIF(LTRIM(RTRIM(ISNULL(du.LastName, N'') + N', ' + ISNULL(du.FirstName, N''))), N',') AS DestinationDecidedByName, r.DestinationNote,
               r.EffectiveOn, CAST(CASE WHEN r.RequestedBy = @UserId THEN 1 ELSE 0 END AS bit) AS IsRequester
        FROM Parish.FamilyTransferRequest AS r
             INNER JOIN Parish.Family AS f ON f.Id = r.FamilyId
             LEFT JOIN Parish.Member AS h ON h.Id = f.HeadMemberId
             INNER JOIN dbo.Parish AS fp ON fp.Id = r.FromParishId
             INNER JOIN dbo.Diocese AS fd ON fd.Id = fp.DioceseId
             INNER JOIN dbo.Parish AS tp ON tp.Id = r.ToParishId
             INNER JOIN dbo.Diocese AS td ON td.Id = tp.DioceseId
             INNER JOIN @StatusTitle AS s ON s.Status = r.Status
             LEFT JOIN dbo.UserDetails AS ru ON ru.Id = r.RequestedBy
             LEFT JOIN dbo.UserDetails AS su ON su.Id = r.SourceDecidedBy
             LEFT JOIN dbo.UserDetails AS du ON du.Id = r.DestinationDecidedBy
        WHERE r.Id = @Id AND @SeeFamily IS NOT NULL;

        SELECT m.Id, m.Code, LTRIM(RTRIM(m.LastName + N', ' + m.FirstName)) AS FullName, rt.Name AS RelationshipName,
               CAST(CASE WHEN f.HeadMemberId = m.Id THEN 1 ELSE 0 END AS bit) AS IsHead, m.IsActive, m.IsArchived
        FROM Parish.Member AS m
             INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId
             INNER JOIN Parish.RelationshipType AS rt ON rt.Id = m.RelationshipTypeId
        WHERE m.FamilyId = @SeeFamily AND m.IsDeleted = 0
        ORDER BY CASE WHEN f.HeadMemberId = m.Id THEN 0 ELSE 1 END, m.LastName, m.FirstName, m.Id;

        SELECT h.Id, h.Action, h.Note, NULLIF(LTRIM(RTRIM(ISNULL(u.LastName, N'') + N', ' + ISNULL(u.FirstName, N''))), N',') AS ByName, h.At
        FROM Parish.FamilyTransferRequestHistory AS h
             LEFT JOIN dbo.UserDetails AS u ON u.Id = h.ByUserId
        WHERE h.RequestId = @Id AND @SeeFamily IS NOT NULL
        ORDER BY h.At DESC, h.Id DESC;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        -- Keys first: the matching requests with only the value the chosen sort needs; the names of the parishes, dioceses, head and requester are read for the
        -- page only (a list of 50,000 requests must not look up 100,000 parish names).
        DECLARE @Keys TABLE (Id int NOT NULL PRIMARY KEY, SortText nvarchar(210) NULL, RequestedAt datetime2(3) NOT NULL);
        DECLARE @Page TABLE (Id int NOT NULL PRIMARY KEY, RowNo int NOT NULL);
        DECLARE @MatchParish TABLE (Id int NOT NULL PRIMARY KEY);   -- the parishes whose name or diocese name matches the search (a few rows)

        IF @SearchPattern IS NOT NULL
            INSERT INTO @MatchParish (Id)
            SELECT p.Id FROM dbo.Parish AS p INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId WHERE p.Name LIKE @SearchPattern OR d.Name LIKE @SearchPattern;

        INSERT INTO @Keys (Id, SortText, RequestedAt)
        SELECT r.Id,
               CASE @SortBy WHEN N'code' THEN r.Code
                            WHEN N'familyName' THEN f.Name
                            WHEN N'fromParishName' THEN (SELECT p.Name FROM dbo.Parish AS p WHERE p.Id = r.FromParishId)
                            WHEN N'toParishName' THEN (SELECT p.Name FROM dbo.Parish AS p WHERE p.Id = r.ToParishId)
                            WHEN N'statusName' THEN (SELECT s.Title FROM @StatusTitle AS s WHERE s.Status = r.Status) END,
               r.RequestedAt
        FROM Parish.FamilyTransferRequest AS r
             INNER JOIN Parish.Family AS f ON f.Id = r.FamilyId
        WHERE @IsMember = 0
          AND ((@Box = 1 AND r.FromParishId = @ParishId) OR (@Box = 2 AND r.ToParishId = @ParishId AND (r.Status = 2 OR r.DestinationDecidedAt IS NOT NULL)))
          AND (@Status IS NULL OR r.Status = @Status)
          AND (@SearchPattern IS NULL OR r.Code LIKE @SearchPattern OR f.Code LIKE @SearchPattern OR f.Name LIKE @SearchPattern OR r.Reason LIKE @SearchPattern
               OR r.FromParishId IN (SELECT m.Id FROM @MatchParish AS m) OR r.ToParishId IN (SELECT m.Id FROM @MatchParish AS m)
               OR EXISTS (SELECT 1 FROM Parish.Member AS h WHERE h.Id = f.HeadMemberId AND ISNULL(h.LastName, N'') + N', ' + ISNULL(h.FirstName, N'') LIKE @SearchPattern))
        OPTION (RECOMPILE);

        INSERT INTO @Page (Id, RowNo)
        SELECT k.Id, ROW_NUMBER() OVER (ORDER BY CASE WHEN @SortBy IN (N'code', N'familyName', N'fromParishName', N'toParishName', N'statusName') AND @SortDescending = 0 THEN k.SortText END ASC,
                                                 CASE WHEN @SortBy IN (N'code', N'familyName', N'fromParishName', N'toParishName', N'statusName') AND @SortDescending = 1 THEN k.SortText END DESC,
                                                 CASE WHEN @SortBy = N'requestedAt' AND @SortDescending = 0 THEN k.RequestedAt END ASC,
                                                 CASE WHEN ISNULL(@SortBy, N'requestedAt') NOT IN (N'code', N'familyName', N'fromParishName', N'toParishName', N'statusName')
                                                           AND NOT (@SortBy = N'requestedAt' AND @SortDescending = 0) THEN k.RequestedAt END DESC,
                                                 k.Id DESC) AS RowNo
        FROM @Keys AS k
        ORDER BY RowNo
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT r.Id, r.Code, r.FamilyId, f.Code AS FamilyCode, f.Name AS FamilyName, NULLIF(LTRIM(RTRIM(ISNULL(h.LastName, N'') + N', ' + ISNULL(h.FirstName, N''))), N',') AS HeadName,
               fp.Name AS FromParishName, fd.Name AS FromDioceseName, tp.Name AS ToParishName, td.Name AS ToDioceseName, r.Reason, r.ProposedOn, r.Status, s.Title AS StatusName,
               r.RequestedAt, NULLIF(LTRIM(RTRIM(ISNULL(ru.LastName, N'') + N', ' + ISNULL(ru.FirstName, N''))), N',') AS RequestedByName, r.EffectiveOn
        FROM @Page AS pg
             INNER JOIN Parish.FamilyTransferRequest AS r ON r.Id = pg.Id
             INNER JOIN Parish.Family AS f ON f.Id = r.FamilyId
             LEFT JOIN Parish.Member AS h ON h.Id = f.HeadMemberId
             INNER JOIN dbo.Parish AS fp ON fp.Id = r.FromParishId
             INNER JOIN dbo.Diocese AS fd ON fd.Id = fp.DioceseId
             INNER JOIN dbo.Parish AS tp ON tp.Id = r.ToParishId
             INNER JOIN dbo.Diocese AS td ON td.Id = tp.DioceseId
             INNER JOIN @StatusTitle AS s ON s.Status = r.Status
             LEFT JOIN dbo.UserDetails AS ru ON ru.Id = r.RequestedBy
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount FROM @Keys;
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        SELECT r.Id, r.Code, fp.Name AS FromParishName, fd.Name AS FromDioceseName, tp.Name AS ToParishName, td.Name AS ToDioceseName, r.Reason, r.ProposedOn, r.Status,
               s.Title AS StatusName, r.RequestedAt, r.SourceNote, r.DestinationNote, r.EffectiveOn, CAST(CASE WHEN r.RequestedBy = @UserId THEN 1 ELSE 0 END AS bit) AS IsRequester
        FROM Parish.FamilyTransferRequest AS r
             INNER JOIN dbo.Parish AS fp ON fp.Id = r.FromParishId
             INNER JOIN dbo.Diocese AS fd ON fd.Id = fp.DioceseId
             INNER JOIN dbo.Parish AS tp ON tp.Id = r.ToParishId
             INNER JOIN dbo.Diocese AS td ON td.Id = tp.DioceseId
             INNER JOIN @StatusTitle AS s ON s.Status = r.Status
        WHERE @IsMember = 1 AND r.FamilyId = @OwnFamilyId
        ORDER BY r.RequestedAt DESC, r.Id DESC;
        RETURN;
    END

    IF @ActionId = 11
    BEGIN
        SELECT p.Id, p.Name, d.Name AS DioceseName, p.City
        FROM dbo.Parish AS p
             INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId
        WHERE p.MainParishId IS NULL AND p.IsDeleted = 0 AND p.Id <> @ParishId
          AND (@SearchPattern IS NULL OR p.Name LIKE @SearchPattern OR d.Name LIKE @SearchPattern OR p.City LIKE @SearchPattern)
        ORDER BY p.Name, d.Name, p.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM dbo.Parish AS p
             INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId
        WHERE p.MainParishId IS NULL AND p.IsDeleted = 0 AND p.Id <> @ParishId
          AND (@SearchPattern IS NULL OR p.Name LIKE @SearchPattern OR d.Name LIKE @SearchPattern OR p.City LIKE @SearchPattern)
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 12
    BEGIN
        -- Staff of the family's current parish only.
        IF @IsMember = 1 OR NOT EXISTS (SELECT 1 FROM Parish.Family WHERE Id = @FamilyId AND ParishId = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT CAST(NULL AS int) AS Id WHERE 1 = 0;
            RETURN;
        END

        SELECT x.Id, x.Code, x.FromDioceseName, x.FromParishName, x.ToDioceseName, x.ToParishName, x.TransferDate, x.Reason, x.InitiatedByName, x.ApprovedByName, x.AcceptedByName,
               x.Status, x.StatusName, x.At
        FROM (
            SELECT r.Id, r.Code, fd.Name AS FromDioceseName, fp.Name AS FromParishName, td.Name AS ToDioceseName, tp.Name AS ToParishName, r.EffectiveOn AS TransferDate, r.Reason,
                   NULLIF(LTRIM(RTRIM(ISNULL(ru.LastName, N'') + N', ' + ISNULL(ru.FirstName, N''))), N',') AS InitiatedByName,
                   CASE WHEN r.Status IN (2, 6) OR r.DestinationDecidedAt IS NOT NULL THEN NULLIF(LTRIM(RTRIM(ISNULL(su.LastName, N'') + N', ' + ISNULL(su.FirstName, N''))), N',') END AS ApprovedByName,
                   CASE WHEN r.Status = 6 THEN NULLIF(LTRIM(RTRIM(ISNULL(du.LastName, N'') + N', ' + ISNULL(du.FirstName, N''))), N',') END AS AcceptedByName,
                   r.Status, s.Title AS StatusName, r.RequestedAt AS At
            FROM Parish.FamilyTransferRequest AS r
                 INNER JOIN dbo.Parish AS fp ON fp.Id = r.FromParishId
                 INNER JOIN dbo.Diocese AS fd ON fd.Id = fp.DioceseId
                 INNER JOIN dbo.Parish AS tp ON tp.Id = r.ToParishId
                 INNER JOIN dbo.Diocese AS td ON td.Id = tp.DioceseId
                 INNER JOIN @StatusTitle AS s ON s.Status = r.Status
                 LEFT JOIN dbo.UserDetails AS ru ON ru.Id = r.RequestedBy
                 LEFT JOIN dbo.UserDetails AS su ON su.Id = r.SourceDecidedBy
                 LEFT JOIN dbo.UserDetails AS du ON du.Id = r.DestinationDecidedBy
            WHERE r.FamilyId = @FamilyId
            UNION ALL
            SELECT -t.Id, NULL, fd.Name, fp.Name, td.Name, tp.Name, CAST(t.TransferredAt AS date), CAST(LEFT(t.PastorFeedback, 500) AS nvarchar(500)),
                   NULLIF(LTRIM(RTRIM(ISNULL(cu.LastName, N'') + N', ' + ISNULL(cu.FirstName, N''))), N','), NULL, NULL, CAST(6 AS tinyint), N'Completed (Direct Transfer)', t.TransferredAt
            FROM Parish.FamilyTransfer AS t
                 INNER JOIN dbo.Parish AS fp ON fp.Id = t.FromParishId
                 INNER JOIN dbo.Diocese AS fd ON fd.Id = fp.DioceseId
                 INNER JOIN dbo.Parish AS tp ON tp.Id = t.ToParishId
                 INNER JOIN dbo.Diocese AS td ON td.Id = tp.DioceseId
                 LEFT JOIN dbo.UserDetails AS cu ON cu.Id = t.CreatedBy
            WHERE t.FamilyId = @FamilyId AND t.RequestId IS NULL
        ) AS x
        ORDER BY x.At DESC, x.Id DESC;
        RETURN;
    END;

    THROW 50001, 'Unknown ActionId.', 1;
END
GO
