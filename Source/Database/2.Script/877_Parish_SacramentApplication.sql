-- Owner request 2026-12-11: the Head of Family applies in the Member Portal (My Family > Sacrament Applications) for a sacrament of a member of the own family,
-- the parish staff approve or reject the application on New Registrations (tab Sacrament Applications), and the approver records the entry on the register
-- form, which opens with the member chosen. Owner choices: a request the staff approve; Baptism, First Holy Communion and Confirmation; any member of the
-- family other than the head (the spouse included); the order is enforced.
-- Rules (this procedure is the server's word; the API validator checks the shape first):
--   only the head of a live family applies (the caller's member: live, not archived, of the parish, Parish.Family.HeadMemberId);
--   the member is of that family, live, not archived, not the head and not deceased (no live funeral entry);
--   a sacrament the member already received is refused: a date in Parish.MemberSacrament or a live register entry of the member in any parish (the rule of
--     Parish.usp_SacramentalRecord_Manage ActionId 3, script 860);
--   order: First Holy Communion needs Baptism received; Confirmation needs Baptism and First Holy Communion received;
--   one open application per member and sacrament: pending, or approved and not yet recorded (UX_SacramentApplication_Pending holds the pending one);
--   an approval is refused once the sacrament is recorded (the application has nothing left to do); a rejection needs a reason (validator).
-- Objects:
--   Parish.SacramentApplication              the applications, with their indexes
--   Parish.ModuleFeature 312                 Sacrament Applications (/sacrament-applications) under 300 My Family; role 10 Member Read/Write by default
--   Parish.usp_SacramentApplication_Manage   ActionIds:
--     1 add (head)          @MemberId, @Kind, @PreferredDate, @Notes -> Result: the new id, 0 member not found, -1 received, -2 open, -4 not the head,
--                           -5 Baptism needed, -6 First Holy Communion needed; the parish's active Admins and Pastors and its pastor are notified
--     2 decide (staff)      @Id, @Status (2 approve, 3 reject), @DecisionNote -> Result: 1, 0 not found, -1 received (approve only), -3 not pending; the head is notified
--     3 parish list (staff) @Kind, @Status, paging -> the page and TotalCount
--     4 my list (member)    the family's applications for the head, the caller's own for another member -> the page and TotalCount
--     5 options (head)      IsHead, then the members the head may apply for with what each received and has open (empty for a non-head)
-- Depends on 013 (dbo.Parish), 005 (dbo.UserDetails), the Parish.Member, Parish.Family, Parish.MemberSacrament and register tables, 054 (ModuleFeature), 848
-- (My Family). Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
GO

IF OBJECT_ID(N'Parish.SacramentApplication', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.SacramentApplication
    (
        Id            int IDENTITY (1, 1) NOT NULL,
        ParishId      int                 NOT NULL,
        FamilyId      int                 NOT NULL,
        MemberId      int                 NOT NULL,
        Kind          tinyint             NOT NULL,
        PreferredDate date                NULL,
        Notes         nvarchar(500)       NULL,
        Status        tinyint             NOT NULL CONSTRAINT DF_SacramentApplication_Status DEFAULT (1),
        RequestedBy   int                 NOT NULL,
        RequestedAt   datetime2(0)        NOT NULL CONSTRAINT DF_SacramentApplication_RequestedAt DEFAULT (SYSUTCDATETIME()),
        DecidedBy     int                 NULL,
        DecidedAt     datetime2(0)        NULL,
        DecisionNote  nvarchar(500)       NULL,
        CONSTRAINT PK_SacramentApplication PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_SacramentApplication_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_SacramentApplication_Family FOREIGN KEY (FamilyId) REFERENCES Parish.Family (Id),
        CONSTRAINT FK_SacramentApplication_Member FOREIGN KEY (MemberId) REFERENCES Parish.Member (Id),
        CONSTRAINT CK_SacramentApplication_Kind CHECK (Kind BETWEEN 1 AND 3),
        CONSTRAINT CK_SacramentApplication_Status CHECK (Status BETWEEN 1 AND 3)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.SacramentApplication') AND name = N'IX_SacramentApplication_Parish')
    CREATE INDEX IX_SacramentApplication_Parish ON Parish.SacramentApplication (ParishId, RequestedAt DESC, Id DESC) INCLUDE (Kind, Status, MemberId);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.SacramentApplication') AND name = N'IX_SacramentApplication_Family')
    CREATE INDEX IX_SacramentApplication_Family ON Parish.SacramentApplication (FamilyId, RequestedAt DESC, Id DESC) INCLUDE (Kind, Status, MemberId);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.SacramentApplication') AND name = N'UX_SacramentApplication_Pending')
    CREATE UNIQUE INDEX UX_SacramentApplication_Pending ON Parish.SacramentApplication (MemberId, Kind) WHERE Status = 1;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.SacramentApplication') AND name = N'IX_SacramentApplication_Member')
    CREATE INDEX IX_SacramentApplication_Member ON Parish.SacramentApplication (MemberId, Kind) INCLUDE (Status);
GO

IF NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 312)
    INSERT INTO Parish.ModuleFeature (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive) VALUES (312, 300, N'Sacrament Applications', 2, N'/sacrament-applications', NULL, 3, 1);

IF NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 312 AND RoutePath = N'/sacrament-applications')
    THROW 50004, 'Parish.ModuleFeature 312 is used by another row: choose the next free id for Sacrament Applications.', 1;

INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight)
SELECT NULL, 10, 312, 1
WHERE NOT EXISTS (SELECT 1 FROM Parish.ModuleRight AS mr WHERE mr.ParishId IS NULL AND mr.RoleId = 10 AND mr.FeatureId = 312);
GO

CREATE OR ALTER PROCEDURE Parish.usp_SacramentApplication_Manage
    @ActionId       int,
    @ParishId       int,
    @UserId         int,
    @Id             int           = NULL,
    @MemberId       int           = NULL,
    @Kind           tinyint       = NULL,
    @PreferredDate  date          = NULL,
    @Notes          nvarchar(500) = NULL,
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
    SET XACT_ABORT ON;

    DECLARE @AdminRoleId int = 1, @PastorRoleId int = 6, @NewId int;
    DECLARE @SearchPattern nvarchar(402) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    DECLARE @KindTitle TABLE (Kind tinyint PRIMARY KEY, Title nvarchar(40) NOT NULL);
    INSERT INTO @KindTitle (Kind, Title) VALUES (1, N'Baptism'), (2, N'First Holy Communion'), (3, N'Confirmation');

    -- The caller's member in the parish (live, not archived, of a live family) and whether it heads the family (the rule of script 860).
    DECLARE @OwnMemberId int, @FamilyId int, @IsHead bit = 0;
    IF @ActionId IN (1, 4, 5)
        SELECT TOP (1) @OwnMemberId = m.Id, @FamilyId = m.FamilyId, @IsHead = CASE WHEN f.HeadMemberId = m.Id THEN 1 ELSE 0 END
        FROM Parish.Member AS m
             INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId AND f.IsDeleted = 0
        WHERE m.UserId = @UserId AND m.ParishId = @ParishId AND m.IsDeleted = 0 AND m.IsArchived = 0;

    -- The members the head may apply for, with what each received (any parish) and has open.
    DECLARE @Family TABLE (MemberId int PRIMARY KEY, FullName nvarchar(210) NOT NULL, RelationshipName nvarchar(50) NOT NULL, HasBaptism bit NOT NULL,
                           HasEucharist bit NOT NULL, HasConfirmation bit NOT NULL);
    IF @ActionId IN (1, 5) AND @IsHead = 1
        INSERT INTO @Family (MemberId, FullName, RelationshipName, HasBaptism, HasEucharist, HasConfirmation)
        SELECT m.Id, LTRIM(RTRIM(m.LastName + N', ' + m.FirstName)), r.Name,
               CASE WHEN ms.BaptismDate IS NOT NULL OR EXISTS (SELECT 1 FROM Parish.Baptism AS b WHERE b.MemberId = m.Id AND b.IsDeleted = 0) THEN 1 ELSE 0 END,
               CASE WHEN ms.EucharistDate IS NOT NULL OR EXISTS (SELECT 1 FROM Parish.Eucharist AS e WHERE e.MemberId = m.Id AND e.IsDeleted = 0) THEN 1 ELSE 0 END,
               CASE WHEN ms.ConfirmationDate IS NOT NULL OR EXISTS (SELECT 1 FROM Parish.Confirmation AS c WHERE c.MemberId = m.Id AND c.IsDeleted = 0) THEN 1 ELSE 0 END
        FROM Parish.Member AS m
             INNER JOIN Parish.RelationshipType AS r ON r.Id = m.RelationshipTypeId
             LEFT JOIN Parish.MemberSacrament AS ms ON ms.MemberId = m.Id
        WHERE m.FamilyId = @FamilyId AND m.Id <> @OwnMemberId AND m.IsDeleted = 0 AND m.IsArchived = 0
          AND NOT EXISTS (SELECT 1 FROM Parish.Funeral AS fu WHERE fu.MemberId = m.Id AND fu.IsDeleted = 0);

    IF @ActionId = 1
    BEGIN
        IF @IsHead = 0
        BEGIN
            SELECT -4 AS Result;
            RETURN;
        END

        DECLARE @HasBaptism bit, @HasEucharist bit, @HasConfirmation bit, @MemberName nvarchar(210);
        SELECT @HasBaptism = HasBaptism, @HasEucharist = HasEucharist, @HasConfirmation = HasConfirmation, @MemberName = FullName FROM @Family WHERE MemberId = @MemberId;

        IF @HasBaptism IS NULL OR ISNULL(@Kind, 0) NOT BETWEEN 1 AND 3
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF (@Kind = 1 AND @HasBaptism = 1) OR (@Kind = 2 AND @HasEucharist = 1) OR (@Kind = 3 AND @HasConfirmation = 1)
        BEGIN
            SELECT -1 AS Result;
            RETURN;
        END

        IF @Kind IN (2, 3) AND @HasBaptism = 0
        BEGIN
            SELECT -5 AS Result;
            RETURN;
        END

        IF @Kind = 3 AND @HasEucharist = 0
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            -- Open = pending, or approved and not yet recorded (a recorded sacrament was refused above as received).
            IF EXISTS (SELECT 1 FROM Parish.SacramentApplication WITH (UPDLOCK, HOLDLOCK) WHERE MemberId = @MemberId AND Kind = @Kind AND Status IN (1, 2))
            BEGIN
                COMMIT TRANSACTION;
                SELECT -2 AS Result;
                RETURN;
            END

            INSERT INTO Parish.SacramentApplication (ParishId, FamilyId, MemberId, Kind, PreferredDate, Notes, RequestedBy)
            VALUES (@ParishId, @FamilyId, @MemberId, @Kind, @PreferredDate, @Notes, @UserId);
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            -- Every active Admin and Pastor of the parish, and the parish's pastor, is told (the rule of the certificate requests, script 853).
            INSERT INTO Parish.Notification (ParishId, ToUserId, FromUserId, Title, Content, LinkPath)
            SELECT @ParishId, r.UserId, @UserId, LEFT(N'New Sacrament Application: ' + (SELECT Title FROM @KindTitle WHERE Kind = @Kind) + N' For ' + @MemberName, 200), @Notes, N'/registrations'
            FROM (
                SELECT u.Id AS UserId
                FROM dbo.UserDetails AS u
                WHERE u.ParishId = @ParishId AND u.PrimaryRoleId IN (@AdminRoleId, @PastorRoleId) AND u.IsActive = 1 AND u.IsDeleted = 0
                UNION
                SELECT p.PastorId FROM dbo.Parish AS p INNER JOIN dbo.UserDetails AS pu ON pu.Id = p.PastorId AND pu.IsActive = 1 AND pu.IsDeleted = 0 WHERE p.Id = @ParishId
            ) AS r
            WHERE r.UserId <> @UserId;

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
        IF ISNULL(@Status, 0) NOT IN (2, 3)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        DECLARE @Current tinyint, @RequestedBy int, @AppKind tinyint, @AppMemberId int;
        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @Current = Status, @RequestedBy = RequestedBy, @AppKind = Kind, @AppMemberId = MemberId
            FROM Parish.SacramentApplication WITH (UPDLOCK)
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
                SELECT -3 AS Result;
                RETURN;
            END

            IF @Status = 2 AND EXISTS (SELECT 1 FROM Parish.MemberSacrament AS ms
                                       WHERE ms.MemberId = @AppMemberId AND CASE @AppKind WHEN 1 THEN ms.BaptismDate WHEN 2 THEN ms.EucharistDate ELSE ms.ConfirmationDate END IS NOT NULL
                                       UNION ALL SELECT 1 FROM Parish.Baptism AS b WHERE @AppKind = 1 AND b.MemberId = @AppMemberId AND b.IsDeleted = 0
                                       UNION ALL SELECT 1 FROM Parish.Eucharist AS e WHERE @AppKind = 2 AND e.MemberId = @AppMemberId AND e.IsDeleted = 0
                                       UNION ALL SELECT 1 FROM Parish.Confirmation AS c WHERE @AppKind = 3 AND c.MemberId = @AppMemberId AND c.IsDeleted = 0)
            BEGIN
                COMMIT TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END

            UPDATE Parish.SacramentApplication
            SET Status = @Status, DecidedBy = @UserId, DecidedAt = SYSUTCDATETIME(), DecisionNote = @DecisionNote
            WHERE Id = @Id;

            DECLARE @DecisionTitle nvarchar(200) =
                LEFT(N'Your Application For ' + (SELECT Title FROM @KindTitle WHERE Kind = @AppKind) + N' For '
                     + ISNULL((SELECT LTRIM(RTRIM(m.FirstName + N' ' + m.LastName)) FROM Parish.Member AS m WHERE m.Id = @AppMemberId), N'')
                     + N' Was ' + CASE @Status WHEN 2 THEN N'Approved' ELSE N'Rejected' END, 200);
            INSERT INTO Parish.Notification (ParishId, ToUserId, FromUserId, Title, Content, LinkPath)
            VALUES (@ParishId, @RequestedBy, @UserId, @DecisionTitle, @DecisionNote, N'/sacrament-applications');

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

    IF @ActionId IN (3, 4)
    BEGIN
        -- 3: the applications of the parish (staff); 4: the family's for its head, the caller's own for another member (nothing without a member).
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);
        DECLARE @TotalCount int;

        DECLARE @Matches TABLE (Id int PRIMARY KEY, RequestedAt datetime2(0) NOT NULL);
        INSERT INTO @Matches (Id, RequestedAt)
        SELECT a.Id, a.RequestedAt
        FROM Parish.SacramentApplication AS a
             INNER JOIN Parish.Member AS m ON m.Id = a.MemberId
             INNER JOIN Parish.Family AS f ON f.Id = a.FamilyId
             LEFT JOIN dbo.UserDetails AS q ON q.Id = a.RequestedBy
        WHERE ((@ActionId = 3 AND a.ParishId = @ParishId)
               OR (@ActionId = 4 AND @OwnMemberId IS NOT NULL AND a.FamilyId = @FamilyId AND (@IsHead = 1 OR a.MemberId = @OwnMemberId)))
          AND (@Kind IS NULL OR a.Kind = @Kind)
          AND (@Status IS NULL OR a.Status = @Status)
          AND (@SearchPattern IS NULL OR m.LastName + N', ' + m.FirstName LIKE @SearchPattern OR m.FirstName + N' ' + m.LastName LIKE @SearchPattern
               OR m.Code LIKE @SearchPattern OR f.Name LIKE @SearchPattern OR f.Code LIKE @SearchPattern
               OR CASE a.Kind WHEN 1 THEN N'Baptism' WHEN 2 THEN N'First Holy Communion' WHEN 3 THEN N'Confirmation' END LIKE @SearchPattern
               OR CASE a.Status WHEN 1 THEN N'Pending' WHEN 2 THEN N'Approved' WHEN 3 THEN N'Rejected' END LIKE @SearchPattern
               OR a.Notes LIKE @SearchPattern OR a.DecisionNote LIKE @SearchPattern OR LTRIM(ISNULL(q.FirstName, N'') + N' ' + ISNULL(q.LastName, N'')) LIKE @SearchPattern)
        OPTION (RECOMPILE);

        SET @TotalCount = @@ROWCOUNT;

        INSERT INTO @Page (Id)
        SELECT x.Id
        FROM @Matches AS x
        ORDER BY CASE WHEN @SortDescending = 0 AND @SortBy = N'requestedAt' THEN x.RequestedAt END ASC,
                 x.RequestedAt DESC,
                 x.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT a.Id, a.Kind, a.MemberId, LTRIM(RTRIM(m.LastName + N', ' + m.FirstName)) AS MemberName, m.Code AS MemberCode, f.Code AS FamilyCode, f.Name AS FamilyName,
               a.PreferredDate, a.Notes, a.Status, a.RequestedAt, NULLIF(LTRIM(ISNULL(q.FirstName, N'') + N' ' + ISNULL(q.LastName, N'')), N'') AS RequestedByName,
               a.DecidedAt, NULLIF(LTRIM(ISNULL(d.FirstName, N'') + N' ' + ISNULL(d.LastName, N'')), N'') AS DecidedByName, a.DecisionNote,
               CAST(CASE a.Kind
                        WHEN 1 THEN CASE WHEN ms.BaptismDate IS NOT NULL OR EXISTS (SELECT 1 FROM Parish.Baptism AS b WHERE b.MemberId = a.MemberId AND b.IsDeleted = 0) THEN 1 ELSE 0 END
                        WHEN 2 THEN CASE WHEN ms.EucharistDate IS NOT NULL OR EXISTS (SELECT 1 FROM Parish.Eucharist AS e WHERE e.MemberId = a.MemberId AND e.IsDeleted = 0) THEN 1 ELSE 0 END
                        ELSE CASE WHEN ms.ConfirmationDate IS NOT NULL OR EXISTS (SELECT 1 FROM Parish.Confirmation AS c WHERE c.MemberId = a.MemberId AND c.IsDeleted = 0) THEN 1 ELSE 0 END
                    END AS bit) AS IsReceived
        FROM @Page AS pg
             INNER JOIN Parish.SacramentApplication AS a ON a.Id = pg.Id
             INNER JOIN Parish.Member AS m ON m.Id = a.MemberId
             INNER JOIN Parish.Family AS f ON f.Id = a.FamilyId
             LEFT JOIN Parish.MemberSacrament AS ms ON ms.MemberId = a.MemberId
             LEFT JOIN dbo.UserDetails AS q ON q.Id = a.RequestedBy
             LEFT JOIN dbo.UserDetails AS d ON d.Id = a.DecidedBy
        ORDER BY pg.RowNo;

        SELECT @TotalCount AS TotalCount;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        SELECT @IsHead AS IsHead;

        SELECT fm.MemberId AS Id, fm.FullName, fm.RelationshipName, fm.HasBaptism, fm.HasEucharist, fm.HasConfirmation,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM Parish.SacramentApplication AS a WHERE a.MemberId = fm.MemberId AND a.Kind = 1 AND a.Status IN (1, 2)) THEN 1 ELSE 0 END AS bit) AS OpenBaptism,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM Parish.SacramentApplication AS a WHERE a.MemberId = fm.MemberId AND a.Kind = 2 AND a.Status IN (1, 2)) THEN 1 ELSE 0 END AS bit) AS OpenEucharist,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM Parish.SacramentApplication AS a WHERE a.MemberId = fm.MemberId AND a.Kind = 3 AND a.Status IN (1, 2)) THEN 1 ELSE 0 END AS bit) AS OpenConfirmation
        FROM @Family AS fm
        ORDER BY fm.FullName, fm.MemberId;
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_SacramentApplication_Manage: unknown @ActionId.', 1;
END
GO
