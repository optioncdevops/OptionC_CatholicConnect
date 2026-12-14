-- Family Formation with any number of members (owner requests 2026-12-11): a new family may be formed from one or more members (up to 20), children
-- included; the second parish's member is picked from a list of that parish's members instead of the Member Reference and date of birth lookup. Members come
-- from the requesting parish and at most one other parish (the partner parish), so the approvals stay as in 857 (the partner parish first when the new family
-- belongs to the requesting parish, then the destination parish).
--
-- Parish.FamilyFormationMember          CK_FamilyFormationMember_Seq widened from (1, 2) to 1..20 (one row per member of the request).
-- Parish.FamilyFormationMemberType      new table type: Seq, MemberId, RelationshipTypeId (the members of a new request).
-- Parish.usp_FamilyFormation_Manage     re-created from 857:
--   1 = add          @Members (1 to 20 rows; replaces @FirstMemberId, @SecondMemberId, @FirstRelationshipTypeId, @SecondRelationshipTypeId), @PartnerParishId (the
--                    other parish, when a member is of it); every member live, active and unarchived, of @ParishId or @PartnerParishId (a live main parish), any
--                    age; no member twice (-2); each relationship active and the head one of the members, an adult (18 or above) with a head-eligible
--                    relationship (-7); the destination @ParishId or the partner parish (-8); a request naming a member of another parish is audited. The
--                    rule that the members are of different families (F15, -3) no longer applies.
--   3 = candidates   members of @ParishId of any age, + IsAdult (only an adult may head the new family).
--   5, 11 = lists    + MemberNames (the members' names by Seq, '; ' between) and MemberCount, in place of the first and second member columns.
--   6 = approve      the completion moves every member of the request; only the head must still be an adult.
--   13 = partner candidates (Thirteen, new)  @PartnerParishId (a live main parish other than @ParishId): one page of its live, active, unarchived members
--                    (name, reference, family, relationship, IsHead, IsAdult; no date of birth, contact or address), search on reference, name and family
--                    name; then the count; every read audited in Parish.FamilyFormationLookup.
--   ActionIds 2, 4, 7, 8, 9, 10 and 12 unchanged (8, the reference lookup, is no longer used by the frontend).
-- Depends on: 857. Order rule: do not run 857 after this script without running this script again.
-- Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes: none new; the partner picker reads IX_Member_List of Parish.Member (ParishId first, script 064) like the candidates (3).

SET NOCOUNT ON;
GO

IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_FamilyFormationMember_Seq' AND parent_object_id = OBJECT_ID(N'Parish.FamilyFormationMember')
           AND definition NOT LIKE N'%<=(20)%')
BEGIN
    ALTER TABLE Parish.FamilyFormationMember DROP CONSTRAINT CK_FamilyFormationMember_Seq;
    ALTER TABLE Parish.FamilyFormationMember ADD CONSTRAINT CK_FamilyFormationMember_Seq CHECK (Seq BETWEEN 1 AND 20);
END
GO

IF TYPE_ID(N'Parish.FamilyFormationMemberType') IS NULL
    CREATE TYPE Parish.FamilyFormationMemberType AS TABLE
    (
        Seq                int  NOT NULL PRIMARY KEY,
        MemberId           int  NOT NULL,
        RelationshipTypeId int  NOT NULL
    );
GO

CREATE OR ALTER PROCEDURE Parish.usp_FamilyFormation_Manage
    @ActionId                  int,
    @ParishId                  int,
    @UserId                    int,
    @RoleId                    int            = NULL,
    @Id                        int            = NULL,
    @Members                   Parish.FamilyFormationMemberType READONLY,
    @HeadMemberId              int            = NULL,
    @DestinationParishId       int            = NULL,
    @FamilyName                nvarchar(100)  = NULL,
    @HomePhone                 nvarchar(20)   = NULL,
    @Email                     nvarchar(255)  = NULL,
    @AddressLine1              nvarchar(255)  = NULL,
    @AddressLine2              nvarchar(255)  = NULL,
    @City                      nvarchar(100)  = NULL,
    @StateId                   int            = NULL,
    @ZipCode                   nvarchar(10)   = NULL,
    @CountryId                 int            = NULL,
    @ProposedOn                date           = NULL,
    @Remarks                   nvarchar(500)  = NULL,
    @Note                      nvarchar(500)  = NULL,
    @NewFamilyCode             nvarchar(20)   = NULL,
    @HouseholdId               int            = NULL,
    @PartnerParishId           int            = NULL,
    @MemberCode                nvarchar(20)   = NULL,
    @DateOfBirth               date           = NULL,
    @FamilyId                  int            = NULL,
    @Box                       tinyint        = NULL,
    @Status                    tinyint        = NULL,
    @PageNumber                int            = 1,
    @PageSize                  int            = 10,
    @Search                    nvarchar(100)  = NULL,
    @SortBy                    nvarchar(50)   = NULL,
    @SortDescending            bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Now datetime2(3) = SYSUTCDATETIME(), @Today date = CAST(SYSUTCDATETIME() AS date);
    DECLARE @AdultBornOnOrBefore date = DATEADD(YEAR, -18, CAST(SYSUTCDATETIME() AS date));
    DECLARE @RequestKind tinyint = 14, @FamilyKind tinyint = 1, @AdminRoleId int = 1, @PastorRoleId int = 6, @MemberRoleId int = 10, @LookupMissLimit int = 20, @MaxMembers int = 20;
    DECLARE @LookupBlocked bit = CASE WHEN @ActionId = 8 AND (SELECT COUNT(1) FROM Parish.FamilyFormationLookup
                                                                    WHERE UserId = @UserId AND IsHit = 0 AND At > DATEADD(DAY, -1, SYSUTCDATETIME())) >= @LookupMissLimit
                                      THEN 1 ELSE 0 END;
    DECLARE @IsMember bit = CASE WHEN @RoleId IS NULL OR @RoleId <= 0 OR @RoleId = @MemberRoleId THEN 1 ELSE 0 END;  -- fail closed: no or a bad role is a Member
    DECLARE @SearchPattern nvarchar(402) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL
                                                ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;

    DECLARE @StatusTitle TABLE (Status tinyint PRIMARY KEY, Title nvarchar(40) NOT NULL);
    INSERT INTO @StatusTitle (Status, Title) VALUES (1, N'Pending Partner Parish Approval'), (2, N'Pending Destination Parish Approval'), (3, N'Rejected'),
                                                    (4, N'Canceled'), (5, N'Completed');

    -- The users told of an event: the Admins and Pastor of a parish (and its pastor, when an active user), and on completion the members' sign-ins.
    DECLARE @Recipients TABLE (ParishId int NOT NULL, UserId int NOT NULL, PRIMARY KEY (ParishId, UserId));

    -- Every write and the details are for parish staff only.
    IF @IsMember = 1 AND @ActionId IN (1, 2, 6, 7)
    BEGIN
        SELECT -4 AS Result, @Id AS Id;
        RETURN;
    END

    IF @ActionId = 1
    BEGIN
        DECLARE @SecondParishId int, @NewStatus tinyint, @Code nvarchar(20), @NextNumber int, @NotifyParishId int;

        -- The members of the new family (script 895): one to @MaxMembers live, active, unarchived members of any age, of @ParishId or of the one partner parish
        -- (@PartnerParishId, a live main parish); the head an adult with a head-eligible relationship.
        DECLARE @Picked TABLE (Seq int NOT NULL PRIMARY KEY, MemberId int NOT NULL, FamilyId int NULL, ParishId int NULL, RelationshipTypeId int NOT NULL, IsAdult bit NOT NULL);
        INSERT INTO @Picked (Seq, MemberId, FamilyId, ParishId, RelationshipTypeId, IsAdult)
        SELECT x.Seq, x.MemberId, m.FamilyId, m.ParishId, x.RelationshipTypeId, CASE WHEN m.DateOfBirth <= @AdultBornOnOrBefore THEN 1 ELSE 0 END
        FROM @Members AS x
             LEFT JOIN Parish.Member AS m ON m.Id = x.MemberId AND m.IsDeleted = 0 AND m.IsActive = 1 AND m.IsArchived = 0
                                         AND (m.ParishId = @ParishId
                                              OR (m.ParishId = @PartnerParishId AND @PartnerParishId <> @ParishId
                                                  AND EXISTS (SELECT 1 FROM dbo.Parish AS sp WHERE sp.Id = m.ParishId AND sp.IsDeleted = 0 AND sp.MainParishId IS NULL)));
        IF NOT EXISTS (SELECT 1 FROM @Picked) OR (SELECT COUNT(1) FROM @Picked) > @MaxMembers OR EXISTS (SELECT 1 FROM @Picked WHERE FamilyId IS NULL)
        BEGIN
            SELECT -1 AS Result, CAST(NULL AS int) AS Id;
            RETURN;
        END
        IF EXISTS (SELECT 1 FROM @Picked GROUP BY MemberId HAVING COUNT(1) > 1)
        BEGIN
            SELECT -2 AS Result, CAST(NULL AS int) AS Id;
            RETURN;
        END
        IF EXISTS (SELECT 1 FROM @Picked AS x WHERE NOT EXISTS (SELECT 1 FROM Parish.RelationshipType WHERE Id = x.RelationshipTypeId AND IsActive = 1))
           OR NOT EXISTS (SELECT 1 FROM @Picked AS x INNER JOIN Parish.RelationshipType AS rt ON rt.Id = x.RelationshipTypeId AND rt.IsHeadEligible = 1
                          WHERE x.MemberId = @HeadMemberId AND x.IsAdult = 1)
        BEGIN
            SELECT -7 AS Result, CAST(NULL AS int) AS Id;
            RETURN;
        END
        SET @SecondParishId = CASE WHEN EXISTS (SELECT 1 FROM @Picked WHERE ParishId <> @ParishId) THEN @PartnerParishId ELSE @ParishId END;
        IF @DestinationParishId IS NULL OR @DestinationParishId NOT IN (@ParishId, @SecondParishId)
        BEGIN
            SELECT -8 AS Result, CAST(NULL AS int) AS Id;
            RETURN;
        END
        -- Every request naming a member of another parish is audited (FamilyFormationLookup).
        IF @SecondParishId <> @ParishId
            INSERT INTO Parish.FamilyFormationLookup (UserId, ParishId, PartnerParishId, IsHit) VALUES (@UserId, @ParishId, @SecondParishId, 1);

        SET @NewStatus = CASE WHEN @SecondParishId <> @ParishId AND @DestinationParishId = @ParishId THEN 1 ELSE 2 END;
        SET @NotifyParishId = CASE WHEN @NewStatus = 1 THEN @SecondParishId ELSE @DestinationParishId END;

        BEGIN TRY
            BEGIN TRANSACTION;

            -- One active request per member; no active transfer request of either family (step E).
            IF EXISTS (SELECT 1 FROM Parish.FamilyFormationMember AS x WITH (UPDLOCK, HOLDLOCK)
                            INNER JOIN Parish.FamilyFormationRequest AS r WITH (UPDLOCK, HOLDLOCK) ON r.Id = x.RequestId
                       WHERE x.MemberId IN (SELECT MemberId FROM @Picked) AND r.Status IN (1, 2))
               OR EXISTS (SELECT 1 FROM Parish.FamilyTransferRequest WITH (UPDLOCK, HOLDLOCK) WHERE FamilyId IN (SELECT FamilyId FROM @Picked) AND Status IN (1, 2, 3))
            BEGIN
                COMMIT TRANSACTION;
                SELECT -9 AS Result, CAST(NULL AS int) AS Id;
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
            SET @Code = N'FF' + CASE WHEN @NextNumber < 10000 THEN RIGHT(N'000' + CAST(@NextNumber AS nvarchar(10)), 4) ELSE CAST(@NextNumber AS nvarchar(10)) END;

            INSERT INTO Parish.FamilyFormationRequest (Code, RequestingParishId, PartnerParishId, DestinationParishId, FamilyName, HomePhone, Email, AddressLine1, AddressLine2,
                                                       City, StateId, ZipCode, CountryId, HeadMemberId, ProposedOn, Remarks, Status, RequestedBy)
            VALUES (@Code, @ParishId, @SecondParishId, @DestinationParishId, @FamilyName, @HomePhone, @Email, @AddressLine1, @AddressLine2, @City, @StateId, @ZipCode,
                    @CountryId, @HeadMemberId, @ProposedOn, @Remarks, @NewStatus, @UserId);
            SET @Id = CAST(SCOPE_IDENTITY() AS int);
            INSERT INTO Parish.FamilyFormationMember (RequestId, Seq, MemberId, PreviousFamilyId, PreviousParishId, RelationshipTypeId)
            SELECT @Id, ROW_NUMBER() OVER (ORDER BY x.Seq), x.MemberId, x.FamilyId, x.ParishId, x.RelationshipTypeId FROM @Picked AS x;
            INSERT INTO Parish.FamilyFormationHistory (RequestId, Action, Note, ByUserId) VALUES (@Id, 1, @Remarks, @UserId);

            INSERT INTO @Recipients (ParishId, UserId)
            SELECT u.ParishId, u.Id FROM dbo.UserDetails AS u WHERE u.ParishId = @NotifyParishId AND u.PrimaryRoleId IN (@AdminRoleId, @PastorRoleId) AND u.IsActive = 1 AND u.IsDeleted = 0
            UNION
            SELECT p.Id, p.PastorId FROM dbo.Parish AS p INNER JOIN dbo.UserDetails AS pu ON pu.Id = p.PastorId AND pu.IsActive = 1 AND pu.IsDeleted = 0 WHERE p.Id = @NotifyParishId;
            INSERT INTO Parish.Notification (ParishId, ToUserId, FromUserId, Title, Content, LinkPath)
            SELECT r.ParishId, r.UserId, @UserId, N'New Family Formation Request ' + @Code, @FamilyName, N'/family-formations'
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

    IF @ActionId IN (2, 6, 7)
    BEGIN
        DECLARE @CurStatus tinyint, @CurRequesting int, @CurPartner int, @CurDestination int, @CurCode nvarchar(20), @CurHead int, @CurName nvarchar(100);
        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @CurStatus = Status, @CurRequesting = RequestingParishId, @CurPartner = PartnerParishId, @CurDestination = DestinationParishId, @CurCode = Code,
                   @CurHead = HeadMemberId, @CurName = FamilyName
            FROM Parish.FamilyFormationRequest WITH (UPDLOCK, HOLDLOCK)
            WHERE Id = @Id;

            -- Cancel by the requesting parish; a decision by the partner or destination parish, and only on its turn.
            IF @CurStatus IS NULL
               OR (@ActionId = 2 AND @CurRequesting <> @ParishId)
               OR (@ActionId IN (6, 7) AND @ParishId NOT IN (@CurPartner, @CurDestination))
            BEGIN
                COMMIT TRANSACTION;
                SELECT 0 AS Result, @Id AS Id;
                RETURN;
            END
            IF @CurStatus NOT IN (1, 2)
               OR (@ActionId IN (6, 7) AND NOT ((@CurStatus = 1 AND @CurPartner = @ParishId) OR (@CurStatus = 2 AND @CurDestination = @ParishId)))
            BEGIN
                COMMIT TRANSACTION;
                SELECT -5 AS Result, @Id AS Id;
                RETURN;
            END

            IF @ActionId = 2
            BEGIN
                UPDATE Parish.FamilyFormationRequest SET Status = 4, UpdatedAt = @Now WHERE Id = @Id;
                INSERT INTO Parish.FamilyFormationHistory (RequestId, Action, Note, ByUserId) VALUES (@Id, 4, @Note, @UserId);
                COMMIT TRANSACTION;
                SELECT 1 AS Result, @Id AS Id;
                RETURN;
            END

            IF @ActionId = 7
            BEGIN
                UPDATE Parish.FamilyFormationRequest
                SET Status = 3,
                    PartnerDecidedBy = CASE WHEN @CurStatus = 1 THEN @UserId ELSE PartnerDecidedBy END,
                    PartnerDecidedAt = CASE WHEN @CurStatus = 1 THEN @Now ELSE PartnerDecidedAt END,
                    PartnerNote = CASE WHEN @CurStatus = 1 THEN @Note ELSE PartnerNote END,
                    DestinationDecidedBy = CASE WHEN @CurStatus = 2 THEN @UserId ELSE DestinationDecidedBy END,
                    DestinationDecidedAt = CASE WHEN @CurStatus = 2 THEN @Now ELSE DestinationDecidedAt END,
                    DestinationNote = CASE WHEN @CurStatus = 2 THEN @Note ELSE DestinationNote END,
                    UpdatedAt = @Now
                WHERE Id = @Id;
                INSERT INTO Parish.FamilyFormationHistory (RequestId, Action, Note, ByUserId) VALUES (@Id, 3, @Note, @UserId);
            END

            -- The members as recorded, and whether each is still where the request found them.
            DECLARE @Moving TABLE (Seq tinyint PRIMARY KEY, MemberId int NOT NULL, PreviousFamilyId int NOT NULL, PreviousParishId int NOT NULL, RelationshipTypeId int NOT NULL);
            INSERT INTO @Moving (Seq, MemberId, PreviousFamilyId, PreviousParishId, RelationshipTypeId)
            SELECT Seq, MemberId, PreviousFamilyId, PreviousParishId, RelationshipTypeId FROM Parish.FamilyFormationMember WHERE RequestId = @Id;

            IF @ActionId = 6
            BEGIN
                IF EXISTS (SELECT 1 FROM @Moving AS x
                           WHERE NOT EXISTS (SELECT 1 FROM Parish.Member AS m WITH (UPDLOCK, HOLDLOCK)
                                             WHERE m.Id = x.MemberId AND m.FamilyId = x.PreviousFamilyId AND m.ParishId = x.PreviousParishId AND m.IsDeleted = 0
                                               AND m.IsActive = 1 AND m.IsArchived = 0 AND (x.MemberId <> @CurHead OR m.DateOfBirth <= @AdultBornOnOrBefore)))
                BEGIN
                    COMMIT TRANSACTION;
                    SELECT -1 AS Result, @Id AS Id;
                    RETURN;
                END
            END

            IF @ActionId = 6 AND @CurStatus = 1
            BEGIN
                UPDATE Parish.FamilyFormationRequest
                SET Status = 2, PartnerDecidedBy = @UserId, PartnerDecidedAt = @Now, PartnerNote = @Note, UpdatedAt = @Now
                WHERE Id = @Id;
                INSERT INTO Parish.FamilyFormationHistory (RequestId, Action, Note, ByUserId) VALUES (@Id, 2, @Note, @UserId);
            END

            IF @ActionId = 6 AND @CurStatus = 2
            BEGIN
                IF EXISTS (SELECT 1 FROM Parish.FamilyTransferRequest WITH (UPDLOCK, HOLDLOCK)
                           WHERE FamilyId IN (SELECT PreviousFamilyId FROM @Moving) AND Status IN (1, 2, 3))
                BEGIN
                    COMMIT TRANSACTION;
                    SELECT -9 AS Result, @Id AS Id;
                    RETURN;
                END

                -- F25: a leaving head whose old family keeps other live members must be replaced first.
                IF EXISTS (SELECT 1 FROM @Moving AS x
                                INNER JOIN Parish.Family AS f WITH (UPDLOCK, HOLDLOCK) ON f.Id = x.PreviousFamilyId AND f.HeadMemberId = x.MemberId
                           WHERE EXISTS (SELECT 1 FROM Parish.Member AS o WHERE o.FamilyId = f.Id AND o.Id NOT IN (SELECT MemberId FROM @Moving)
                                           AND o.IsDeleted = 0 AND o.IsArchived = 0))
                BEGIN
                    COMMIT TRANSACTION;
                    SELECT -6 AS Result, @Id AS Id;
                    RETURN;
                END

                -- Only Member sign-ins move: a moving member linked to an account with any other role (primary or in dbo.UserRole) is refused.
                IF EXISTS (SELECT 1 FROM @Moving AS x
                                INNER JOIN Parish.Member AS m ON m.Id = x.MemberId
                                INNER JOIN dbo.UserDetails AS u ON u.Id = m.UserId
                           WHERE u.PrimaryRoleId <> @MemberRoleId
                              OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.UserId = u.Id AND ur.RoleId <> @MemberRoleId))
                BEGIN
                    COMMIT TRANSACTION;
                    SELECT -10 AS Result, @Id AS Id;
                    RETURN;
                END

                -- F6: a member who changes parish keeps the reference, which must be free at the destination.
                IF EXISTS (SELECT 1 FROM @Moving AS x
                                INNER JOIN Parish.Member AS m ON m.Id = x.MemberId
                                INNER JOIN Parish.Member AS t ON t.ParishId = @CurDestination AND t.Code = m.Code AND t.IsDeleted = 0 AND t.Id <> m.Id
                           WHERE x.PreviousParishId <> @CurDestination)
                BEGIN
                    COMMIT TRANSACTION;
                    SELECT -13 AS Result, @Id AS Id;
                    RETURN;
                END

                IF @HouseholdId IS NOT NULL
                   AND NOT EXISTS (SELECT 1 FROM Parish.Household WHERE Id = @HouseholdId AND ParishId = @CurDestination AND IsActive = 1 AND IsDeleted = 0)
                BEGIN
                    COMMIT TRANSACTION;
                    SELECT -8 AS Result, @Id AS Id;
                    RETURN;
                END

                -- The new family's code: the destination's counter and prefix, or the code the approver typed when the parish uses manual codes.
                DECLARE @IsAutoCode bit, @FamilyPrefix nvarchar(15), @NewCode nvarchar(20), @FamilyNumber int, @NewFamilyId int;
                SELECT @IsAutoCode = ISNULL(ps.IsAutomaticCode, 1), @FamilyPrefix = ps.FamilyCodePrefix
                FROM dbo.Parish AS p LEFT JOIN Parish.ParishSetting AS ps ON ps.ParishId = p.Id
                WHERE p.Id = @CurDestination;
                IF @IsAutoCode = 0 AND NULLIF(LTRIM(RTRIM(@NewFamilyCode)), N'') IS NULL
                BEGIN
                    COMMIT TRANSACTION;
                    SELECT -98 AS Result, @Id AS Id;
                    RETURN;
                END
                -- The next counter number is read under the lock and written only once the code is known to be free.
                IF @IsAutoCode = 1
                BEGIN
                    SELECT @FamilyNumber = LastNumber + 1 FROM Parish.CodeCounter WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @CurDestination AND CodeKind = @FamilyKind;
                    SET @FamilyNumber = ISNULL(@FamilyNumber, 1);
                    SET @NewCode = ISNULL(@FamilyPrefix, N'') + CAST(@FamilyNumber AS nvarchar(10));
                END
                ELSE
                    SET @NewCode = LTRIM(RTRIM(@NewFamilyCode));
                IF EXISTS (SELECT 1 FROM Parish.Family WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @CurDestination AND Code = @NewCode AND IsDeleted = 0)
                BEGIN
                    COMMIT TRANSACTION;
                    SELECT -99 AS Result, @Id AS Id;
                    RETURN;
                END
                IF @IsAutoCode = 1
                BEGIN
                    UPDATE Parish.CodeCounter SET LastNumber = @FamilyNumber WHERE ParishId = @CurDestination AND CodeKind = @FamilyKind;
                    IF @@ROWCOUNT = 0
                        INSERT INTO Parish.CodeCounter (ParishId, CodeKind, LastNumber) VALUES (@CurDestination, @FamilyKind, @FamilyNumber);
                END

                INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, AddressLine2, City, StateId, ZipCode, CountryId, IsMailingSameAsPhysical,
                                           IsActive, CreatedBy)
                SELECT @CurDestination, @NewCode, r.FamilyName, r.HomePhone, r.Email, r.AddressLine1, r.AddressLine2, r.City, r.StateId, r.ZipCode, r.CountryId, 1, 1, @UserId
                FROM Parish.FamilyFormationRequest AS r WHERE r.Id = @Id;
                SET @NewFamilyId = CAST(SCOPE_IDENTITY() AS int);

                -- The members move (the membership trigger of script 748 closes and opens their rows); their own sign-ins follow the parish.
                UPDATE m
                SET m.FamilyId = @NewFamilyId, m.ParishId = @CurDestination, m.RelationshipTypeId = x.RelationshipTypeId, m.UpdatedBy = @UserId, m.UpdatedAt = @Now
                FROM Parish.Member AS m INNER JOIN @Moving AS x ON x.MemberId = m.Id;

                UPDATE u
                SET u.ParishId = @CurDestination, u.DioceseId = (SELECT DioceseId FROM dbo.Parish WHERE Id = @CurDestination), u.UpdatedBy = @UserId, u.UpdatedAt = @Now
                FROM dbo.UserDetails AS u
                     INNER JOIN Parish.Member AS m ON m.UserId = u.Id
                     INNER JOIN @Moving AS x ON x.MemberId = m.Id
                WHERE u.PrimaryRoleId = @MemberRoleId;

                UPDATE Parish.Family SET HeadMemberId = @CurHead, UpdatedBy = @UserId, UpdatedAt = @Now WHERE Id = @NewFamilyId;

                -- An old family left with no live member is kept, set Inactive and its head cleared (F25).
                UPDATE f
                SET f.IsActive = 0, f.InactiveOn = ISNULL(f.InactiveOn, @Today), f.HeadMemberId = NULL, f.UpdatedBy = @UserId, f.UpdatedAt = @Now
                FROM Parish.Family AS f
                WHERE f.Id IN (SELECT PreviousFamilyId FROM @Moving)
                  AND NOT EXISTS (SELECT 1 FROM Parish.Member AS o WHERE o.FamilyId = f.Id AND o.IsDeleted = 0 AND o.IsArchived = 0);

                IF @HouseholdId IS NOT NULL
                    INSERT INTO Parish.HouseholdFamily (HouseholdId, FamilyId, StartedOn, CreatedBy) VALUES (@HouseholdId, @NewFamilyId, @Today, @UserId);

                UPDATE Parish.FamilyFormationRequest
                SET Status = 5, DestinationDecidedBy = @UserId, DestinationDecidedAt = @Now, DestinationNote = @Note, NewFamilyId = @NewFamilyId, EffectiveOn = @Today,
                    UpdatedAt = @Now
                WHERE Id = @Id;
                INSERT INTO Parish.FamilyFormationHistory (RequestId, Action, Note, ByUserId) VALUES (@Id, 5, @Note, @UserId);

                INSERT INTO @Recipients (ParishId, UserId)
                SELECT u.ParishId, u.Id FROM dbo.UserDetails AS u
                     INNER JOIN Parish.Member AS m ON m.UserId = u.Id
                     INNER JOIN @Moving AS x ON x.MemberId = m.Id
                WHERE u.IsActive = 1 AND u.IsDeleted = 0 AND u.ParishId IS NOT NULL;
            END

            -- F11: who is told. Partner approval: the destination; a rejection or the completion: the requesting parish (and on completion the members).
            DECLARE @TellParishId int = CASE WHEN @ActionId = 6 AND @CurStatus = 1 THEN @CurDestination ELSE @CurRequesting END;
            INSERT INTO @Recipients (ParishId, UserId)
            SELECT u.ParishId, u.Id FROM dbo.UserDetails AS u
            WHERE u.ParishId = @TellParishId AND u.PrimaryRoleId IN (@AdminRoleId, @PastorRoleId) AND u.IsActive = 1 AND u.IsDeleted = 0
              AND NOT EXISTS (SELECT 1 FROM @Recipients AS x WHERE x.ParishId = u.ParishId AND x.UserId = u.Id)
            UNION
            SELECT p.Id, p.PastorId FROM dbo.Parish AS p INNER JOIN dbo.UserDetails AS pu ON pu.Id = p.PastorId AND pu.IsActive = 1 AND pu.IsDeleted = 0
            WHERE p.Id = @TellParishId AND NOT EXISTS (SELECT 1 FROM @Recipients AS x WHERE x.ParishId = p.Id AND x.UserId = p.PastorId);

            INSERT INTO Parish.Notification (ParishId, ToUserId, FromUserId, Title, Content, LinkPath)
            SELECT r.ParishId, r.UserId, @UserId,
                   N'Family Formation Request ' + @CurCode + N' ' + CASE WHEN @ActionId = 7 THEN N'Rejected' WHEN @CurStatus = 1 THEN N'Approved By The Partner Parish' ELSE N'Completed' END,
                   CASE WHEN EXISTS (SELECT 1 FROM dbo.UserDetails AS u WHERE u.Id = r.UserId AND u.PrimaryRoleId = @MemberRoleId) THEN @CurName ELSE ISNULL(@Note, @CurName) END,
                   CASE WHEN EXISTS (SELECT 1 FROM dbo.UserDetails AS u WHERE u.Id = r.UserId AND u.PrimaryRoleId = @MemberRoleId) THEN N'/family-profile' ELSE N'/family-formations' END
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

    IF @ActionId = 3
    BEGIN
        SELECT m.Id, m.Code, LTRIM(RTRIM(m.LastName + N', ' + m.FirstName)) AS FullName, m.DateOfBirth, m.FamilyId, f.Code AS FamilyCode, f.Name AS FamilyName,
               rt.Name AS RelationshipName, CAST(CASE WHEN f.HeadMemberId = m.Id THEN 1 ELSE 0 END AS bit) AS IsHead,
               CAST(CASE WHEN m.DateOfBirth <= @AdultBornOnOrBefore THEN 1 ELSE 0 END AS bit) AS IsAdult
        FROM Parish.Member AS m
             INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId
             INNER JOIN Parish.RelationshipType AS rt ON rt.Id = m.RelationshipTypeId
        WHERE @IsMember = 0 AND m.ParishId = @ParishId AND m.IsDeleted = 0 AND m.IsActive = 1 AND m.IsArchived = 0
          AND (@SearchPattern IS NULL OR m.Code LIKE @SearchPattern OR m.FirstName LIKE @SearchPattern OR m.LastName LIKE @SearchPattern OR f.Name LIKE @SearchPattern)
        ORDER BY m.LastName, m.FirstName, m.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Member AS m
             INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId
             INNER JOIN Parish.RelationshipType AS rt ON rt.Id = m.RelationshipTypeId
        WHERE @IsMember = 0 AND m.ParishId = @ParishId AND m.IsDeleted = 0 AND m.IsActive = 1 AND m.IsArchived = 0
          AND (@SearchPattern IS NULL OR m.Code LIKE @SearchPattern OR m.FirstName LIKE @SearchPattern OR m.LastName LIKE @SearchPattern OR f.Name LIKE @SearchPattern)
        OPTION (RECOMPILE);
        RETURN;
    END

    -- The row of the list (5) and of a family's formations (11): the request, its members (names joined, by Seq, and their count), the new family.
    DECLARE @Page TABLE (Id int NOT NULL PRIMARY KEY, RowNo int NOT NULL);

    IF @ActionId = 4
    BEGIN
        DECLARE @Visible bit = CASE WHEN @IsMember = 0 AND EXISTS (SELECT 1 FROM Parish.FamilyFormationRequest
                                                                   WHERE Id = @Id AND @ParishId IN (RequestingParishId, PartnerParishId, DestinationParishId)) THEN 1 ELSE 0 END;

        SELECT r.Id, r.Code, r.RequestingParishId, rp.Name AS RequestingParishName, r.PartnerParishId, pp.Name AS PartnerParishName, r.DestinationParishId,
               dp.Name AS DestinationParishName, dd.Name AS DestinationDioceseName, r.FamilyName, r.HomePhone, r.Email, r.AddressLine1, r.AddressLine2, r.City, r.StateId,
               st.Name AS StateName, r.ZipCode, r.CountryId, co.Name AS CountryName, r.HeadMemberId, r.ProposedOn, r.Remarks, r.Status, s.Title AS StatusName, r.RequestedAt,
               NULLIF(LTRIM(RTRIM(ISNULL(ru.LastName, N'') + N', ' + ISNULL(ru.FirstName, N''))), N',') AS RequestedByName,
               r.PartnerDecidedAt, NULLIF(LTRIM(RTRIM(ISNULL(pu.LastName, N'') + N', ' + ISNULL(pu.FirstName, N''))), N',') AS PartnerDecidedByName, r.PartnerNote,
               r.DestinationDecidedAt, NULLIF(LTRIM(RTRIM(ISNULL(du.LastName, N'') + N', ' + ISNULL(du.FirstName, N''))), N',') AS DestinationDecidedByName, r.DestinationNote,
               r.NewFamilyId, nf.Code AS NewFamilyCode, r.EffectiveOn,
               CAST(CASE WHEN (r.Status = 1 AND r.PartnerParishId = @ParishId) OR (r.Status = 2 AND r.DestinationParishId = @ParishId) THEN 1 ELSE 0 END AS bit) AS IsMyTurn,
               CAST(CASE WHEN r.Status IN (1, 2) AND r.RequestingParishId = @ParishId THEN 1 ELSE 0 END AS bit) AS CanCancel,
               CAST(CASE WHEN r.Status = 2 AND r.DestinationParishId = @ParishId AND ISNULL(ps.IsAutomaticCode, 1) = 0 THEN 1 ELSE 0 END AS bit) AS NeedsFamilyCode
        FROM Parish.FamilyFormationRequest AS r
             INNER JOIN dbo.Parish AS rp ON rp.Id = r.RequestingParishId
             INNER JOIN dbo.Parish AS pp ON pp.Id = r.PartnerParishId
             INNER JOIN dbo.Parish AS dp ON dp.Id = r.DestinationParishId
             INNER JOIN dbo.Diocese AS dd ON dd.Id = dp.DioceseId
             INNER JOIN @StatusTitle AS s ON s.Status = r.Status
             LEFT JOIN dbo.State AS st ON st.Id = r.StateId
             LEFT JOIN dbo.Country AS co ON co.Id = r.CountryId
             LEFT JOIN Parish.ParishSetting AS ps ON ps.ParishId = r.DestinationParishId
             LEFT JOIN dbo.UserDetails AS ru ON ru.Id = r.RequestedBy
             LEFT JOIN dbo.UserDetails AS pu ON pu.Id = r.PartnerDecidedBy
             LEFT JOIN dbo.UserDetails AS du ON du.Id = r.DestinationDecidedBy
             LEFT JOIN Parish.Family AS nf ON nf.Id = r.NewFamilyId
        WHERE r.Id = @Id AND @Visible = 1;

        SELECT x.Seq, x.MemberId, m.Code, LTRIM(RTRIM(m.LastName + N', ' + m.FirstName)) AS FullName, x.PreviousFamilyId, pf.Code AS PreviousFamilyCode,
               pf.Name AS PreviousFamilyName, x.PreviousParishId, pp.Name AS PreviousParishName, x.RelationshipTypeId, rt.Name AS RelationshipName,
               CAST(CASE WHEN pf.HeadMemberId = x.MemberId THEN 1 ELSE 0 END AS bit) AS IsHeadOfPreviousFamily
        FROM Parish.FamilyFormationMember AS x
             INNER JOIN Parish.Member AS m ON m.Id = x.MemberId
             INNER JOIN Parish.Family AS pf ON pf.Id = x.PreviousFamilyId
             INNER JOIN dbo.Parish AS pp ON pp.Id = x.PreviousParishId
             INNER JOIN Parish.RelationshipType AS rt ON rt.Id = x.RelationshipTypeId
        WHERE x.RequestId = @Id AND @Visible = 1
        ORDER BY x.Seq;

        SELECT h.Id, h.Action, h.Note, NULLIF(LTRIM(RTRIM(ISNULL(u.LastName, N'') + N', ' + ISNULL(u.FirstName, N''))), N',') AS ByName, h.At
        FROM Parish.FamilyFormationHistory AS h
             LEFT JOIN dbo.UserDetails AS u ON u.Id = h.ByUserId
        WHERE h.RequestId = @Id AND @Visible = 1
        ORDER BY h.At DESC, h.Id DESC;
        RETURN;
    END

    IF @ActionId IN (5, 11)
    BEGIN
        IF @ActionId = 5
        BEGIN
            -- Keys first; the names are read for the page only.
            DECLARE @Keys TABLE (Id int NOT NULL PRIMARY KEY, SortText nvarchar(100) NULL, SortDate datetime2(3) NOT NULL);
            DECLARE @MatchRequest TABLE (Id int NOT NULL PRIMARY KEY);   -- the requests one of whose members matches the search (one set-based pass)
            IF @SearchPattern IS NOT NULL
                INSERT INTO @MatchRequest (Id)
                SELECT DISTINCT x.RequestId
                FROM Parish.FamilyFormationMember AS x
                     INNER JOIN Parish.Member AS m ON m.Id = x.MemberId
                WHERE m.Code LIKE @SearchPattern OR m.FirstName LIKE @SearchPattern OR m.LastName LIKE @SearchPattern;

            INSERT INTO @Keys (Id, SortText, SortDate)
            SELECT r.Id,
                   CASE @SortBy WHEN N'code' THEN r.Code WHEN N'familyName' THEN r.FamilyName
                                WHEN N'statusName' THEN (SELECT s.Title FROM @StatusTitle AS s WHERE s.Status = r.Status) END,
                   CASE WHEN @SortBy = N'effectiveOn' THEN ISNULL(CAST(r.EffectiveOn AS datetime2(3)), '0001-01-01') ELSE r.RequestedAt END
            FROM Parish.FamilyFormationRequest AS r
            WHERE @IsMember = 0
              AND ((@Box = 1 AND ((r.Status = 1 AND r.PartnerParishId = @ParishId) OR (r.Status = 2 AND r.DestinationParishId = @ParishId)))
                   OR (@Box = 2 AND (r.RequestingParishId = @ParishId OR r.PartnerParishId = @ParishId OR r.DestinationParishId = @ParishId)))
              AND (@Status IS NULL OR r.Status = @Status)
              AND (@SearchPattern IS NULL OR r.Code LIKE @SearchPattern OR r.FamilyName LIKE @SearchPattern OR r.Id IN (SELECT q.Id FROM @MatchRequest AS q))
            OPTION (RECOMPILE);

            INSERT INTO @Page (Id, RowNo)
            SELECT k.Id, ROW_NUMBER() OVER (ORDER BY CASE WHEN @SortBy IN (N'code', N'familyName', N'statusName') AND @SortDescending = 0 THEN k.SortText END ASC,
                                                     CASE WHEN @SortBy IN (N'code', N'familyName', N'statusName') AND @SortDescending = 1 THEN k.SortText END DESC,
                                                     CASE WHEN @SortBy IN (N'requestedAt', N'effectiveOn') AND @SortDescending = 0 THEN k.SortDate END ASC,
                                                     CASE WHEN ISNULL(@SortBy, N'requestedAt') NOT IN (N'code', N'familyName', N'statusName')
                                                               AND NOT (@SortBy IN (N'requestedAt', N'effectiveOn') AND @SortDescending = 0) THEN k.SortDate END DESC,
                                                     k.Id DESC) AS RowNo
            FROM @Keys AS k
            ORDER BY RowNo
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
        END
        ELSE
        BEGIN
            -- Staff of the family's current parish: the formations it was a previous family or the new family of.
            IF @IsMember = 0 AND EXISTS (SELECT 1 FROM Parish.Family WHERE Id = @FamilyId AND ParishId = @ParishId AND IsDeleted = 0)
                INSERT INTO @Page (Id, RowNo)
                SELECT r.Id, ROW_NUMBER() OVER (ORDER BY r.RequestedAt DESC, r.Id DESC)
                FROM Parish.FamilyFormationRequest AS r
                WHERE (r.NewFamilyId = @FamilyId OR r.Id IN (SELECT x.RequestId FROM Parish.FamilyFormationMember AS x WHERE x.PreviousFamilyId = @FamilyId))
                  AND @ParishId IN (r.RequestingParishId, r.PartnerParishId, r.DestinationParishId);
        END

        SELECT r.Id, r.Code, r.FamilyName, nf.Code AS NewFamilyCode, r.NewFamilyId, mm.MemberNames, mm.MemberCount,
               dp.Name AS DestinationParishName, dd.Name AS DestinationDioceseName, r.Status, s.Title AS StatusName, r.RequestedAt, r.EffectiveOn,
               NULLIF(LTRIM(RTRIM(ISNULL(ru.LastName, N'') + N', ' + ISNULL(ru.FirstName, N''))), N',') AS RequestedByName,
               NULLIF(LTRIM(RTRIM(ISNULL(pu.LastName, N'') + N', ' + ISNULL(pu.FirstName, N''))), N',') AS PartnerDecidedByName,
               NULLIF(LTRIM(RTRIM(ISNULL(du.LastName, N'') + N', ' + ISNULL(du.FirstName, N''))), N',') AS DestinationDecidedByName,
               CAST(CASE WHEN (r.Status = 1 AND r.PartnerParishId = @ParishId) OR (r.Status = 2 AND r.DestinationParishId = @ParishId) THEN 1 ELSE 0 END AS bit) AS IsMyTurn,
               CAST(CASE WHEN r.Status IN (1, 2) AND r.RequestingParishId = @ParishId THEN 1 ELSE 0 END AS bit) AS CanCancel
        FROM @Page AS pg
             INNER JOIN Parish.FamilyFormationRequest AS r ON r.Id = pg.Id
             CROSS APPLY (SELECT STRING_AGG(CAST(LTRIM(RTRIM(m.LastName + N', ' + m.FirstName)) AS nvarchar(max)), N'; ') WITHIN GROUP (ORDER BY x.Seq) AS MemberNames,
                                 COUNT(1) AS MemberCount
                          FROM Parish.FamilyFormationMember AS x
                               INNER JOIN Parish.Member AS m ON m.Id = x.MemberId
                          WHERE x.RequestId = r.Id) AS mm
             INNER JOIN dbo.Parish AS dp ON dp.Id = r.DestinationParishId
             INNER JOIN dbo.Diocese AS dd ON dd.Id = dp.DioceseId
             INNER JOIN @StatusTitle AS s ON s.Status = r.Status
             LEFT JOIN Parish.Family AS nf ON nf.Id = r.NewFamilyId
             LEFT JOIN dbo.UserDetails AS ru ON ru.Id = r.RequestedBy
             LEFT JOIN dbo.UserDetails AS pu ON pu.Id = r.PartnerDecidedBy
             LEFT JOIN dbo.UserDetails AS du ON du.Id = r.DestinationDecidedBy
        ORDER BY pg.RowNo;

        IF @ActionId = 5
            SELECT COUNT(1) AS TotalCount FROM @Keys;
        RETURN;
    END

    IF @ActionId = 8
    BEGIN
        DECLARE @Found TABLE (Id int NOT NULL, FullName nvarchar(210) NOT NULL, FamilyName nvarchar(100) NOT NULL, ParishId int NOT NULL, ParishName nvarchar(200) NOT NULL,
                              DioceseName nvarchar(200) NOT NULL);
        IF @IsMember = 0 AND @LookupBlocked = 0
            INSERT INTO @Found (Id, FullName, FamilyName, ParishId, ParishName, DioceseName)
            SELECT m.Id, LTRIM(RTRIM(m.LastName + N', ' + m.FirstName)), f.Name, m.ParishId, p.Name, d.Name
            FROM Parish.Member AS m
                 INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId
                 INNER JOIN dbo.Parish AS p ON p.Id = m.ParishId AND p.IsDeleted = 0 AND p.MainParishId IS NULL
                 INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId
            WHERE m.ParishId = @PartnerParishId AND m.Code = @MemberCode AND m.DateOfBirth = @DateOfBirth AND m.IsDeleted = 0 AND m.IsActive = 1
              AND m.IsArchived = 0 AND m.DateOfBirth <= @AdultBornOnOrBefore;
        IF @IsMember = 0
            INSERT INTO Parish.FamilyFormationLookup (UserId, ParishId, PartnerParishId, IsHit)
            VALUES (@UserId, @ParishId, @PartnerParishId, CASE WHEN EXISTS (SELECT 1 FROM @Found) THEN 1 ELSE 0 END);

        SELECT Id, FullName, FamilyName, ParishId, ParishName, DioceseName FROM @Found;
        RETURN;
    END

    IF @ActionId = 9
    BEGIN
        SELECT p.Id, p.Name, d.Name AS DioceseName, p.City
        FROM dbo.Parish AS p
             INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId
        WHERE @IsMember = 0 AND p.MainParishId IS NULL AND p.IsDeleted = 0 AND p.Id <> @ParishId
          AND (@SearchPattern IS NULL OR p.Name LIKE @SearchPattern OR d.Name LIKE @SearchPattern OR p.City LIKE @SearchPattern)
        ORDER BY p.Name, d.Name, p.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM dbo.Parish AS p
             INNER JOIN dbo.Diocese AS d ON d.Id = p.DioceseId
        WHERE @IsMember = 0 AND p.MainParishId IS NULL AND p.IsDeleted = 0 AND p.Id <> @ParishId
          AND (@SearchPattern IS NULL OR p.Name LIKE @SearchPattern OR d.Name LIKE @SearchPattern OR p.City LIKE @SearchPattern)
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 10
    BEGIN
        SELECT h.Id, h.Code, h.Name
        FROM Parish.Household AS h
        WHERE @IsMember = 0 AND h.ParishId = @ParishId AND h.IsActive = 1 AND h.IsDeleted = 0
          AND (@SearchPattern IS NULL OR h.Code LIKE @SearchPattern OR h.Name LIKE @SearchPattern)
        ORDER BY h.Name, h.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Household AS h
        WHERE @IsMember = 0 AND h.ParishId = @ParishId AND h.IsActive = 1 AND h.IsDeleted = 0
          AND (@SearchPattern IS NULL OR h.Code LIKE @SearchPattern OR h.Name LIKE @SearchPattern)
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 12
    BEGIN
        SELECT r.Id, r.Name, r.IsHeadEligible FROM Parish.RelationshipType AS r WHERE r.IsActive = 1 AND @IsMember = 0 ORDER BY r.Name, r.Id;

        SELECT c.Id AS CountryId, c.Name AS CountryName,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.State AS s WHERE s.CountryId = c.Id AND s.IsActive = 1) THEN 1 ELSE 0 END AS bit) AS HasStates
        FROM dbo.Country AS c
        WHERE c.IsActive = 1
        ORDER BY c.Name, c.Id;

        SELECT s.Id AS StateId, s.CountryId, s.Name AS StateName FROM dbo.State AS s WHERE s.IsActive = 1 ORDER BY s.Name, s.Id;

        SELECT p.CountryId AS ParishCountryId, p.StateId AS ParishStateId FROM dbo.Parish AS p WHERE p.Id = @ParishId;
        RETURN;
    END;

    IF @ActionId = 13
    BEGIN
        -- One page of the live, active, unarchived members of another live main parish (the partner picker, script 895): no date of birth, contact or address;
        -- every read is audited (FamilyFormationLookup).
        DECLARE @PartnerOk bit = CASE WHEN @IsMember = 0 AND @PartnerParishId <> @ParishId
                                            AND EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @PartnerParishId AND IsDeleted = 0 AND MainParishId IS NULL) THEN 1 ELSE 0 END;
        IF @PartnerOk = 1
            INSERT INTO Parish.FamilyFormationLookup (UserId, ParishId, PartnerParishId, IsHit) VALUES (@UserId, @ParishId, @PartnerParishId, 1);

        SELECT m.Id, m.Code, LTRIM(RTRIM(m.LastName + N', ' + m.FirstName)) AS FullName, m.FamilyId, f.Code AS FamilyCode, f.Name AS FamilyName,
               rt.Name AS RelationshipName, CAST(CASE WHEN f.HeadMemberId = m.Id THEN 1 ELSE 0 END AS bit) AS IsHead,
               CAST(CASE WHEN m.DateOfBirth <= @AdultBornOnOrBefore THEN 1 ELSE 0 END AS bit) AS IsAdult
        FROM Parish.Member AS m
             INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId
             INNER JOIN Parish.RelationshipType AS rt ON rt.Id = m.RelationshipTypeId
        WHERE @PartnerOk = 1 AND m.ParishId = @PartnerParishId AND m.IsDeleted = 0 AND m.IsActive = 1 AND m.IsArchived = 0
          AND (@SearchPattern IS NULL OR m.Code LIKE @SearchPattern OR m.FirstName LIKE @SearchPattern OR m.LastName LIKE @SearchPattern OR f.Name LIKE @SearchPattern)
        ORDER BY m.LastName, m.FirstName, m.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Member AS m
             INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId
        WHERE @PartnerOk = 1 AND m.ParishId = @PartnerParishId AND m.IsDeleted = 0 AND m.IsActive = 1 AND m.IsArchived = 0
          AND (@SearchPattern IS NULL OR m.Code LIKE @SearchPattern OR m.FirstName LIKE @SearchPattern OR m.LastName LIKE @SearchPattern OR f.Name LIKE @SearchPattern)
        OPTION (RECOMPILE);
        RETURN;
    END;

    THROW 50001, 'Unknown ActionId.', 1;
END
GO
