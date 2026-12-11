-- Family Formation of the Parish portal (phase 16 step F, decisions G15, F1, F15, F23 to F26; design in section 9 of
-- .claude/phases/Parish/phase-16-family-household/PHASE.md): two adult members of different families form a new family without duplicating their member
-- records. Parish staff start the request (no member consent, F23); the new family belongs to the parish of one of the two members (F24); when the members
-- are in different parishes and the destination is the requesting parish, the partner's parish approves first; the destination parish's approval completes
-- the formation.
--
-- Parish.CodeCounter                 the kind check widened to 1..14: 14 family formation request (FF0001, FF0002, ... per requesting parish, never reused).
-- Parish.FamilyFormationRequest      the request: Code, RequestingParishId (the staff caller's, holding the first member), PartnerParishId (the second member's,
--                                    may be the same), DestinationParishId (one of the two), the new family's name, phone, e-mail and address, HeadMemberId (one
--                                    of the two), ProposedOn (information), Remarks, Status (1 Pending Partner Parish, 2 Pending Destination, 3 Rejected,
--                                    4 Canceled, 5 Completed), RequestedBy, the partner and destination decisions, NewFamilyId and EffectiveOn (the completion).
-- Parish.FamilyFormationMember       the XRef, two rows per request: the member, the previous family and parish, the new relationship.
-- Parish.FamilyFormationHistory      one row per action: 1 requested, 2 approved by the partner parish, 3 rejected, 4 canceled, 5 completed.
-- Parish.FamilyFormationLookup       the audit of every partner lookup and of every request naming a member of another parish (the user, the parishes, hit or
--                                    miss); a user with 20 misses in 24 hours gets no more matches until the oldest miss is a day old (security review of step F).
-- Parish.ModuleFeature               308 Family Formations (/family-formations, a main menu item, icon UserPlus, roles 1, 6, 7, 11, 12 Read/Write). No Member Portal
--                                    page (F23). The script stops when 308 belongs to another row.
--
-- Parish.usp_FamilyFormation_Manage, @ActionId in ascending order with no gaps; @ParishId is the signed-in user's parish, @UserId the user, @RoleId the role
-- (role 10 is a Member, and so is a missing or invalid role; a Member can do nothing here):
--   1 = add (One)                    @FirstMemberId (a member of @ParishId), @SecondMemberId (of @ParishId, or of another parish when @MemberCode and @DateOfBirth
--                                    match it: staff never pick another parish's member by id alone), @FirstRelationshipTypeId, @SecondRelationshipTypeId,
--                                    @HeadMemberId, @DestinationParishId, the family fields, @ProposedOn, @Remarks; the code from the requesting parish's counter;
--                                    notifies the Admins and Pastor of the parish that must act
--   2 = cancel (Two)                 @Id: the requesting parish cancels a request that is still pending (the feature's update; a request is never deleted)
--   3 = candidates (Three)           one page of the live, active, unarchived adult members of @ParishId, search on reference and name; then the count
--   4 = details (Four)               @Id: the request, its two members, the history; for the staff of the requesting, partner or destination parish
--   5 = list (Five)                  @Box 1 the requests awaiting the caller's parish, 2 every request involving it; @Status optional, search, sort; keys first, the
--                                    names read for the page only (the lesson of script 856); then the count. The History tab is box 2 with status 5
--   6 = approve (Six)                @Id, @Note optional: the partner parish (status 1 to 2), or the destination parish, which completes the formation in one
--                                    transaction with @NewFamilyCode (required when the destination uses manual codes) and @HouseholdId (optional, an active
--                                    household of the destination)
--   7 = reject (Seven)               @Id, @Note: the parish whose turn it is
--   8 = partner lookup (Eight)       @PartnerParishId, @MemberCode, @DateOfBirth: the one eligible member of a live main parish with that reference and date of
--                                    birth (only the name, family name, parish and diocese); audited and limited (FamilyFormationLookup)
--   9 = parishes (Nine)              one page of the live main parishes of every diocese other than @ParishId, search on parish, diocese and city; then the count
--   10 = households (Ten)            one page of the active households of @ParishId, search on reference and name; then the count
--   11 = family formations (Eleven)  @FamilyId: the formations the family was a previous family or the new family of that the caller's parish took part in;
--                                    staff of the family's current parish
--   12 = options (Twelve)            the active relationship types (IsHeadEligible), the active countries (HasStates), the active states, the parish's country and
--                                    state (the defaults of the new family's address)
-- Rules (checked at the request and again at completion): two different live, active, unarchived members aged 18 or above (F1), in different families (F15); no
-- active formation request of either member and no active transfer request of either member's family; each relationship active, the head one of the two
-- and head-eligible (F2). Completion also refuses a leaving Head of Family whose old family keeps other live members (F25, -6) and a member code taken at the
-- destination (F6, -13) and a member whose sign-in holds a staff role (-10: only Member sign-ins move, and a staff role must never change parish this way);
-- an old family left with no live member is set Inactive and its head cleared. Children and other members never move.
-- Result codes of the writes (Result, Id): 1 done, 0 not found (or not the caller's turn), -1 a member is not valid (or changed since the request), -2 the same
-- member twice, -3 the same family (F15), -4 not allowed (a Member), -5 the request is not in the state the action needs, -6 a leaving head (F25), -7 a
-- relationship or the head is not valid, -8 the destination or the household is not valid, -9 an active formation or transfer request, -10 a moving member's
-- sign-in holds a staff role, -98 a family code is
-- required (manual codes), -99 the family code exists at the destination, -13 a member code exists at the destination.
-- Depends on: 005, 013 and 014 (dbo.UserDetails, dbo.Parish, dbo.Diocese), 054_Parish_ModuleFeature.sql, 059_Parish_ParishSetting.sql, 063 and 064 (the people),
-- 081_Parish_NotificationRequest.sql, 748_Parish_FamilyHead.sql (Self, Husband, Wife, IsHeadEligible, the membership trigger), 852_Parish_Household.sql,
-- 855_Parish_FamilyTransferRequest.sql (the kind check, the transfer requests). Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes: IX_FamilyFormationLookup_User, UX_FamilyFormationRequest_RequestingParish_Code, IX_FamilyFormationRequest_Requesting, IX_FamilyFormationRequest_Partner,
-- IX_FamilyFormationRequest_Destination, IX_FamilyFormationRequest_NewFamily (filtered), UX_FamilyFormationMember_Request_Seq, IX_FamilyFormationMember_Member,
-- IX_FamilyFormationMember_PreviousFamily, IX_FamilyFormationHistory_RequestId.

IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_ParishCodeCounter_CodeKind' AND parent_object_id = OBJECT_ID(N'Parish.CodeCounter')
           AND definition NOT LIKE N'%<=(14)%')
BEGIN
    ALTER TABLE Parish.CodeCounter DROP CONSTRAINT CK_ParishCodeCounter_CodeKind;
    ALTER TABLE Parish.CodeCounter ADD CONSTRAINT CK_ParishCodeCounter_CodeKind CHECK (CodeKind BETWEEN 1 AND 14);
END
GO

IF OBJECT_ID(N'Parish.FamilyFormationRequest', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.FamilyFormationRequest
    (
        Id                    int            IDENTITY (1, 1) NOT NULL,
        Code                  nvarchar(20)   NOT NULL,
        RequestingParishId    int            NOT NULL,
        PartnerParishId       int            NOT NULL,
        DestinationParishId   int            NOT NULL,
        FamilyName            nvarchar(100)  NOT NULL,
        HomePhone             nvarchar(20)   NOT NULL,
        Email                 nvarchar(255)  NOT NULL,
        AddressLine1          nvarchar(255)  NOT NULL,
        AddressLine2          nvarchar(255)  NULL,
        City                  nvarchar(100)  NOT NULL,
        StateId               int            NULL,
        ZipCode               nvarchar(10)   NOT NULL,
        CountryId             int            NOT NULL,
        HeadMemberId          int            NOT NULL,
        ProposedOn            date           NULL,
        Remarks               nvarchar(500)  NULL,
        Status                tinyint        NOT NULL CONSTRAINT DF_FamilyFormationRequest_Status DEFAULT (1),
        RequestedBy           int            NOT NULL,
        RequestedAt           datetime2(3)   NOT NULL CONSTRAINT DF_FamilyFormationRequest_RequestedAt DEFAULT (SYSUTCDATETIME()),
        PartnerDecidedBy      int            NULL,
        PartnerDecidedAt      datetime2(3)   NULL,
        PartnerNote           nvarchar(500)  NULL,
        DestinationDecidedBy  int            NULL,
        DestinationDecidedAt  datetime2(3)   NULL,
        DestinationNote       nvarchar(500)  NULL,
        NewFamilyId           int            NULL,
        EffectiveOn           date           NULL,
        UpdatedAt             datetime2(3)   NULL,
        CONSTRAINT PK_FamilyFormationRequest PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_FamilyFormationRequest_RequestingParish FOREIGN KEY (RequestingParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_FamilyFormationRequest_PartnerParish FOREIGN KEY (PartnerParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_FamilyFormationRequest_DestinationParish FOREIGN KEY (DestinationParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_FamilyFormationRequest_Head FOREIGN KEY (HeadMemberId) REFERENCES Parish.Member (Id),
        CONSTRAINT FK_FamilyFormationRequest_NewFamily FOREIGN KEY (NewFamilyId) REFERENCES Parish.Family (Id),
        CONSTRAINT CK_FamilyFormationRequest_Status CHECK (Status BETWEEN 1 AND 5),
        CONSTRAINT CK_FamilyFormationRequest_Destination CHECK (DestinationParishId IN (RequestingParishId, PartnerParishId))
    );
    CREATE UNIQUE INDEX UX_FamilyFormationRequest_RequestingParish_Code ON Parish.FamilyFormationRequest (RequestingParishId, Code);
    CREATE INDEX IX_FamilyFormationRequest_Requesting ON Parish.FamilyFormationRequest (RequestingParishId, Status, Id) INCLUDE (RequestedAt, EffectiveOn);
    CREATE INDEX IX_FamilyFormationRequest_Partner ON Parish.FamilyFormationRequest (PartnerParishId, Status, Id) INCLUDE (RequestedAt, EffectiveOn);
    CREATE INDEX IX_FamilyFormationRequest_Destination ON Parish.FamilyFormationRequest (DestinationParishId, Status, Id) INCLUDE (RequestedAt, EffectiveOn);
    CREATE INDEX IX_FamilyFormationRequest_NewFamily ON Parish.FamilyFormationRequest (NewFamilyId) WHERE NewFamilyId IS NOT NULL;
END
GO

IF OBJECT_ID(N'Parish.FamilyFormationMember', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.FamilyFormationMember
    (
        Id                  int  IDENTITY (1, 1) NOT NULL,
        RequestId           int  NOT NULL,
        Seq                 tinyint NOT NULL,
        MemberId            int  NOT NULL,
        PreviousFamilyId    int  NOT NULL,
        PreviousParishId    int  NOT NULL,
        RelationshipTypeId  int  NOT NULL,
        CONSTRAINT PK_FamilyFormationMember PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_FamilyFormationMember_Request FOREIGN KEY (RequestId) REFERENCES Parish.FamilyFormationRequest (Id),
        CONSTRAINT FK_FamilyFormationMember_Member FOREIGN KEY (MemberId) REFERENCES Parish.Member (Id),
        CONSTRAINT FK_FamilyFormationMember_PreviousFamily FOREIGN KEY (PreviousFamilyId) REFERENCES Parish.Family (Id),
        CONSTRAINT FK_FamilyFormationMember_PreviousParish FOREIGN KEY (PreviousParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_FamilyFormationMember_RelationshipType FOREIGN KEY (RelationshipTypeId) REFERENCES Parish.RelationshipType (Id),
        CONSTRAINT CK_FamilyFormationMember_Seq CHECK (Seq IN (1, 2))
    );
    CREATE UNIQUE INDEX UX_FamilyFormationMember_Request_Seq ON Parish.FamilyFormationMember (RequestId, Seq);
    CREATE INDEX IX_FamilyFormationMember_Member ON Parish.FamilyFormationMember (MemberId, RequestId);
    CREATE INDEX IX_FamilyFormationMember_PreviousFamily ON Parish.FamilyFormationMember (PreviousFamilyId, RequestId);
END
GO

IF OBJECT_ID(N'Parish.FamilyFormationHistory', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.FamilyFormationHistory
    (
        Id         int            IDENTITY (1, 1) NOT NULL,
        RequestId  int            NOT NULL,
        Action     tinyint        NOT NULL,
        Note       nvarchar(500)  NULL,
        ByUserId   int            NOT NULL,
        At         datetime2(3)   NOT NULL CONSTRAINT DF_FamilyFormationHistory_At DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_FamilyFormationHistory PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_FamilyFormationHistory_Request FOREIGN KEY (RequestId) REFERENCES Parish.FamilyFormationRequest (Id),
        CONSTRAINT CK_FamilyFormationHistory_Action CHECK (Action BETWEEN 1 AND 5)
    );
    CREATE INDEX IX_FamilyFormationHistory_RequestId ON Parish.FamilyFormationHistory (RequestId, Id);
END
GO

IF OBJECT_ID(N'Parish.FamilyFormationLookup', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.FamilyFormationLookup
    (
        Id               int           IDENTITY (1, 1) NOT NULL,
        UserId           int           NOT NULL,
        ParishId         int           NOT NULL,
        PartnerParishId  int           NULL,
        IsHit            bit           NOT NULL,
        At               datetime2(3)  NOT NULL CONSTRAINT DF_FamilyFormationLookup_At DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_FamilyFormationLookup PRIMARY KEY CLUSTERED (Id)
    );
    CREATE INDEX IX_FamilyFormationLookup_User ON Parish.FamilyFormationLookup (UserId, At) INCLUDE (IsHit);
END
GO

IF NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 308)
    INSERT INTO Parish.ModuleFeature (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive) VALUES (308, NULL, N'Family Formations', 1, N'/family-formations', N'UserPlus', 4, 1);

IF NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 308 AND RoutePath = N'/family-formations')
    THROW 50004, 'Parish.ModuleFeature 308 is used by another row: choose the next free id for Family Formations.', 1;

INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight)
SELECT NULL, d.RoleId, 308, 1
FROM (VALUES (1), (6), (7), (11), (12)) AS d (RoleId)
WHERE NOT EXISTS (SELECT 1 FROM Parish.ModuleRight AS mr WHERE mr.ParishId IS NULL AND mr.RoleId = d.RoleId AND mr.FeatureId = 308);
GO

CREATE OR ALTER PROCEDURE Parish.usp_FamilyFormation_Manage
    @ActionId                  int,
    @ParishId                  int,
    @UserId                    int,
    @RoleId                    int            = NULL,
    @Id                        int            = NULL,
    @FirstMemberId             int            = NULL,
    @SecondMemberId            int            = NULL,
    @FirstRelationshipTypeId   int            = NULL,
    @SecondRelationshipTypeId  int            = NULL,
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
    DECLARE @RequestKind tinyint = 14, @FamilyKind tinyint = 1, @AdminRoleId int = 1, @PastorRoleId int = 6, @MemberRoleId int = 10, @LookupMissLimit int = 20;
    DECLARE @LookupBlocked bit = CASE WHEN @ActionId IN (1, 8) AND (SELECT COUNT(1) FROM Parish.FamilyFormationLookup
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
        DECLARE @FirstFamilyId int, @SecondFamilyId int, @SecondParishId int, @NewStatus tinyint, @Code nvarchar(20), @NextNumber int, @NotifyParishId int;

        SELECT @FirstFamilyId = m.FamilyId
        FROM Parish.Member AS m
        WHERE m.Id = @FirstMemberId AND m.ParishId = @ParishId AND m.IsDeleted = 0 AND m.IsActive = 1 AND m.IsArchived = 0 AND m.DateOfBirth <= @AdultBornOnOrBefore;
        SELECT @SecondFamilyId = m.FamilyId, @SecondParishId = m.ParishId
        FROM Parish.Member AS m
             INNER JOIN dbo.Parish AS sp ON sp.Id = m.ParishId AND sp.IsDeleted = 0 AND sp.MainParishId IS NULL
        WHERE m.Id = @SecondMemberId AND m.IsDeleted = 0 AND m.IsActive = 1 AND m.IsArchived = 0 AND m.DateOfBirth <= @AdultBornOnOrBefore
          AND (m.ParishId = @ParishId OR (m.Code = @MemberCode AND m.DateOfBirth = @DateOfBirth AND @LookupBlocked = 0));
        -- A second member named by another parish's reference that does not match counts as a miss of the lookup limit.
        IF @SecondFamilyId IS NULL AND @MemberCode IS NOT NULL
            INSERT INTO Parish.FamilyFormationLookup (UserId, ParishId, PartnerParishId, IsHit) VALUES (@UserId, @ParishId, NULL, 0);
        IF @FirstFamilyId IS NULL OR @SecondFamilyId IS NULL
        BEGIN
            SELECT -1 AS Result, CAST(NULL AS int) AS Id;
            RETURN;
        END
        IF @FirstMemberId = @SecondMemberId
        BEGIN
            SELECT -2 AS Result, CAST(NULL AS int) AS Id;
            RETURN;
        END
        IF @FirstFamilyId = @SecondFamilyId
        BEGIN
            SELECT -3 AS Result, CAST(NULL AS int) AS Id;
            RETURN;
        END
        IF @HeadMemberId IS NULL OR @HeadMemberId NOT IN (@FirstMemberId, @SecondMemberId)
           OR NOT EXISTS (SELECT 1 FROM Parish.RelationshipType WHERE Id = @FirstRelationshipTypeId AND IsActive = 1)
           OR NOT EXISTS (SELECT 1 FROM Parish.RelationshipType WHERE Id = @SecondRelationshipTypeId AND IsActive = 1)
           OR NOT EXISTS (SELECT 1 FROM Parish.RelationshipType
                          WHERE Id = CASE WHEN @HeadMemberId = @FirstMemberId THEN @FirstRelationshipTypeId ELSE @SecondRelationshipTypeId END AND IsHeadEligible = 1)
        BEGIN
            SELECT -7 AS Result, CAST(NULL AS int) AS Id;
            RETURN;
        END
        IF @DestinationParishId IS NULL OR @DestinationParishId NOT IN (@ParishId, @SecondParishId)
        BEGIN
            SELECT -8 AS Result, CAST(NULL AS int) AS Id;
            RETURN;
        END

        SET @NewStatus = CASE WHEN @SecondParishId <> @ParishId AND @DestinationParishId = @ParishId THEN 1 ELSE 2 END;
        SET @NotifyParishId = CASE WHEN @NewStatus = 1 THEN @SecondParishId ELSE @DestinationParishId END;

        BEGIN TRY
            BEGIN TRANSACTION;

            -- One active request per member; no active transfer request of either family (step E).
            IF EXISTS (SELECT 1 FROM Parish.FamilyFormationMember AS x WITH (UPDLOCK, HOLDLOCK)
                            INNER JOIN Parish.FamilyFormationRequest AS r WITH (UPDLOCK, HOLDLOCK) ON r.Id = x.RequestId
                       WHERE x.MemberId IN (@FirstMemberId, @SecondMemberId) AND r.Status IN (1, 2))
               OR EXISTS (SELECT 1 FROM Parish.FamilyTransferRequest WITH (UPDLOCK, HOLDLOCK) WHERE FamilyId IN (@FirstFamilyId, @SecondFamilyId) AND Status IN (1, 2, 3))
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
            VALUES (@Id, 1, @FirstMemberId, @FirstFamilyId, @ParishId, @FirstRelationshipTypeId),
                   (@Id, 2, @SecondMemberId, @SecondFamilyId, @SecondParishId, @SecondRelationshipTypeId);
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
                                               AND m.IsActive = 1 AND m.IsArchived = 0 AND m.DateOfBirth <= @AdultBornOnOrBefore))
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

                -- The two members move (the membership trigger of script 748 closes and opens their rows); their own sign-ins follow the parish.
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
               rt.Name AS RelationshipName, CAST(CASE WHEN f.HeadMemberId = m.Id THEN 1 ELSE 0 END AS bit) AS IsHead
        FROM Parish.Member AS m
             INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId
             INNER JOIN Parish.RelationshipType AS rt ON rt.Id = m.RelationshipTypeId
        WHERE @IsMember = 0 AND m.ParishId = @ParishId AND m.IsDeleted = 0 AND m.IsActive = 1 AND m.IsArchived = 0 AND m.DateOfBirth <= @AdultBornOnOrBefore
          AND (@SearchPattern IS NULL OR m.Code LIKE @SearchPattern OR m.FirstName LIKE @SearchPattern OR m.LastName LIKE @SearchPattern OR f.Name LIKE @SearchPattern)
        ORDER BY m.LastName, m.FirstName, m.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Member AS m
             INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId
             INNER JOIN Parish.RelationshipType AS rt ON rt.Id = m.RelationshipTypeId
        WHERE @IsMember = 0 AND m.ParishId = @ParishId AND m.IsDeleted = 0 AND m.IsActive = 1 AND m.IsArchived = 0 AND m.DateOfBirth <= @AdultBornOnOrBefore
          AND (@SearchPattern IS NULL OR m.Code LIKE @SearchPattern OR m.FirstName LIKE @SearchPattern OR m.LastName LIKE @SearchPattern OR f.Name LIKE @SearchPattern)
        OPTION (RECOMPILE);
        RETURN;
    END

    -- The row of the list (5) and of a family's formations (11): the request, both members with their previous families and parishes, the new family.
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

        SELECT r.Id, r.Code, r.FamilyName, nf.Code AS NewFamilyCode, r.NewFamilyId,
               LTRIM(RTRIM(m1.LastName + N', ' + m1.FirstName)) AS FirstMemberName, f1.Name AS FirstPreviousFamilyName, p1.Name AS FirstPreviousParishName,
               LTRIM(RTRIM(m2.LastName + N', ' + m2.FirstName)) AS SecondMemberName, f2.Name AS SecondPreviousFamilyName, p2.Name AS SecondPreviousParishName,
               dp.Name AS DestinationParishName, dd.Name AS DestinationDioceseName, r.Status, s.Title AS StatusName, r.RequestedAt, r.EffectiveOn,
               NULLIF(LTRIM(RTRIM(ISNULL(ru.LastName, N'') + N', ' + ISNULL(ru.FirstName, N''))), N',') AS RequestedByName,
               NULLIF(LTRIM(RTRIM(ISNULL(pu.LastName, N'') + N', ' + ISNULL(pu.FirstName, N''))), N',') AS PartnerDecidedByName,
               NULLIF(LTRIM(RTRIM(ISNULL(du.LastName, N'') + N', ' + ISNULL(du.FirstName, N''))), N',') AS DestinationDecidedByName,
               CAST(CASE WHEN (r.Status = 1 AND r.PartnerParishId = @ParishId) OR (r.Status = 2 AND r.DestinationParishId = @ParishId) THEN 1 ELSE 0 END AS bit) AS IsMyTurn,
               CAST(CASE WHEN r.Status IN (1, 2) AND r.RequestingParishId = @ParishId THEN 1 ELSE 0 END AS bit) AS CanCancel
        FROM @Page AS pg
             INNER JOIN Parish.FamilyFormationRequest AS r ON r.Id = pg.Id
             INNER JOIN Parish.FamilyFormationMember AS x1 ON x1.RequestId = r.Id AND x1.Seq = 1
             INNER JOIN Parish.Member AS m1 ON m1.Id = x1.MemberId
             INNER JOIN Parish.Family AS f1 ON f1.Id = x1.PreviousFamilyId
             INNER JOIN dbo.Parish AS p1 ON p1.Id = x1.PreviousParishId
             INNER JOIN Parish.FamilyFormationMember AS x2 ON x2.RequestId = r.Id AND x2.Seq = 2
             INNER JOIN Parish.Member AS m2 ON m2.Id = x2.MemberId
             INNER JOIN Parish.Family AS f2 ON f2.Id = x2.PreviousFamilyId
             INNER JOIN dbo.Parish AS p2 ON p2.Id = x2.PreviousParishId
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

    THROW 50001, 'Unknown ActionId.', 1;
END
GO
