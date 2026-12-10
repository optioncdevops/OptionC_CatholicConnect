-- Head of Family and family membership history of the Parish portal (phase 16 step A, owner decisions F2 and F3 of 2026-12-07,
-- .claude/phases/Parish/phase-16-family-household/PHASE.md). 748, not 698: origin/dev_institution already uses 698 to 747.
--
-- Parish.RelationshipType.IsHeadEligible  whether a member with this relationship may be the Head of Family (configurable; the code never names an id).
--                                          Set once, when the column is added: Father, Mother, Grandfather, Grandmother, Legal Guardian, Stepfather,
--                                          Stepmother eligible; Son, Unknown, Daughter not (F2). A later change of the flag is kept by a re-run.
-- Parish.RelationshipType rows 11 Self, 12 Husband, 13 Wife (F3), head-eligible; inserted only when the id is missing, the legacy ids 1 to 10 untouched.
-- Parish.FamilyHeadHistory                 one row per change of Parish.Family.HeadMemberId, whatever path made it: the previous and the new head, the
--                                          effective date, the reason, the source (1 the Change Head Of Family action, 2 another family or member save, an
--                                          import or a registration), who changed it and when. Written by TR_Family_HeadHistory; the change action passes
--                                          the family, the reason and the effective date through SESSION_CONTEXT (keys FamilyHeadFamilyId,
--                                          FamilyHeadReason, FamilyHeadEffectiveOn); the trigger uses them only for that family.
-- Parish.FamilyMembership                  one row per period a member belongs to a family of a parish with a relationship: StartedAt, EndedAt (NULL while
--                                          open), EndReason (1 another family, 2 another parish, 3 another relationship, 4 the member deleted). At most one
--                                          open row per member (UX_FamilyMembership_Open). Written by TR_Member_FamilyMembership, so every path that inserts
--                                          a member or changes its family, parish or relationship (the member form, the family form, the imports, the
--                                          public registration, the family transfer) keeps the history without a change to its procedure. Backfilled with
--                                          one open row per live member (StartedAt = the member's CreatedAt).
-- Deletes: the application only soft-deletes families and members, so the history is never lost through it. A hard delete (the e2e clean-ups, the
-- go-live clear script 003) removes the history with its rows: FK_FamilyMembership_Member, FK_FamilyMembership_Family and FK_FamilyHeadHistory_Family are
-- ON DELETE CASCADE. PreviousMemberId and NewMemberId of the head history carry no foreign key (two cascade paths from Parish.Member are not allowed,
-- and a history row keeps its member id even when that member row is gone; ActionId 3 reads them with LEFT JOIN).
-- Parish.Member.FamilyId and Parish.Member.ParishId stay the current family and parish; no existing procedure changes.
--
-- Parish.usp_FamilyHead_Manage, @ActionId in ascending order with no gaps; @ParishId is the signed-in user's parish:
--   1 = eligible members (One)   the live, active, not archived members of a family of the parish whose relationship is head-eligible and who are 18 or
--                                older today (F2), with IsHead; nothing for a family of another parish
--   2 = change head (Two)        @FamilyId, @MemberId, @EffectiveOn, @Reason, @UpdatedBy: Result 1 changed, 0 the family is not a live family of the parish,
--                                -1 the member is not an eligible member of the family (rules of ActionId 1), -2 the member is already the head. One
--                                transaction under UPDLOCK of the family row; the history row through the trigger; an in-app notification to the new and
--                                the previous head when they have a sign-in and are not the user who made the change (F11)
--   3 = head history (Three)     the head changes of a family of the parish, latest first (bounded per family, not paged)
--   4 = correction report (Four) one page of the live families of the parish whose head is not valid, @IssueType optional filter (1 no head, 2 the head is
--                                not a live member of the family, 3 the head is archived or inactive, 4 the head's relationship is not head-eligible,
--                                5 the head is under 18), search: prefix of the family code or name, sort code / name / issue (default code), with the
--                                number of eligible members; then the count. Read only: nothing is assigned automatically (request section 13)
-- Depends on: 005_dbo_UserDetails.sql, 013_dbo_Parish.sql, 063_dbo_PersonLookups.sql, 064_Parish_People.sql, 081_Parish_NotificationRequest.sql.
-- Safe to run more than once. Run with sqlcmd -C -I -b (filtered indexes).
-- Indexes: IX_FamilyHeadHistory_FamilyId (the history of a family), UX_FamilyMembership_Open (one open period per member, and the trigger's lookup),
-- IX_FamilyMembership_FamilyId (the members a family had), IX_FamilyMembership_MemberId (the history of a member). The report reads IX_Family_List
-- (ParishId, Name, INCLUDE HeadMemberId) and the member by its primary key.

IF COL_LENGTH(N'Parish.RelationshipType', N'IsHeadEligible') IS NULL
BEGIN
    ALTER TABLE Parish.RelationshipType ADD IsHeadEligible bit NOT NULL CONSTRAINT DF_RelationshipType_IsHeadEligible DEFAULT (0);
    EXEC (N'UPDATE Parish.RelationshipType SET IsHeadEligible = 1 WHERE Id IN (1, 2, 3, 4, 5, 6, 7);');
END
GO

MERGE Parish.RelationshipType AS target
USING (VALUES (11, N'Self'), (12, N'Husband'), (13, N'Wife')) AS source (Id, Name)
ON target.Id = source.Id
WHEN NOT MATCHED BY TARGET THEN INSERT (Id, Name, IsHeadEligible) VALUES (source.Id, source.Name, 1);
GO

IF OBJECT_ID(N'Parish.FamilyHeadHistory', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.FamilyHeadHistory
    (
        Id               int           IDENTITY (1, 1) NOT NULL,
        FamilyId         int           NOT NULL,
        PreviousMemberId int           NULL,
        NewMemberId      int           NULL,
        EffectiveOn      date          NOT NULL,
        Reason           nvarchar(500) NULL,
        Source           tinyint       NOT NULL,
        ChangedBy        int           NULL,
        ChangedAt        datetime2(3)  NOT NULL CONSTRAINT DF_FamilyHeadHistory_ChangedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_FamilyHeadHistory PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_FamilyHeadHistory_Family FOREIGN KEY (FamilyId) REFERENCES Parish.Family (Id) ON DELETE CASCADE,
        CONSTRAINT CK_FamilyHeadHistory_Source CHECK (Source IN (1, 2))
    );
    CREATE INDEX IX_FamilyHeadHistory_FamilyId ON Parish.FamilyHeadHistory (FamilyId, ChangedAt DESC, Id DESC);
END
GO

IF OBJECT_ID(N'Parish.FamilyMembership', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.FamilyMembership
    (
        Id                 int          IDENTITY (1, 1) NOT NULL,
        MemberId           int          NOT NULL,
        FamilyId           int          NOT NULL,
        ParishId           int          NOT NULL,
        RelationshipTypeId int          NOT NULL,
        StartedAt          datetime2(3) NOT NULL,
        EndedAt            datetime2(3) NULL,
        EndReason          tinyint      NULL,
        CreatedBy          int          NULL,
        CONSTRAINT PK_FamilyMembership PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_FamilyMembership_Member FOREIGN KEY (MemberId) REFERENCES Parish.Member (Id) ON DELETE CASCADE,
        CONSTRAINT FK_FamilyMembership_Family FOREIGN KEY (FamilyId) REFERENCES Parish.Family (Id) ON DELETE CASCADE,
        CONSTRAINT FK_FamilyMembership_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_FamilyMembership_RelationshipType FOREIGN KEY (RelationshipTypeId) REFERENCES Parish.RelationshipType (Id),
        CONSTRAINT CK_FamilyMembership_EndReason CHECK ((EndedAt IS NULL AND EndReason IS NULL) OR (EndedAt IS NOT NULL AND EndReason BETWEEN 1 AND 4)),
        CONSTRAINT CK_FamilyMembership_Dates CHECK (EndedAt IS NULL OR EndedAt >= StartedAt)
    );
    CREATE UNIQUE INDEX UX_FamilyMembership_Open ON Parish.FamilyMembership (MemberId) INCLUDE (FamilyId, ParishId, RelationshipTypeId) WHERE EndedAt IS NULL;
    CREATE INDEX IX_FamilyMembership_FamilyId ON Parish.FamilyMembership (FamilyId, StartedAt);
    CREATE INDEX IX_FamilyMembership_MemberId ON Parish.FamilyMembership (MemberId, StartedAt);
END
GO

CREATE OR ALTER TRIGGER Parish.TR_Family_HeadHistory ON Parish.Family
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT UPDATE(HeadMemberId)
        RETURN;

    -- The reason and the date apply only to the family the change action named (FamilyHeadFamilyId), so keys left on a connection by an aborted call can
    -- never be written onto another save (security review 2026-12-07).
    DECLARE @ActionFamilyId int = CAST(SESSION_CONTEXT(N'FamilyHeadFamilyId') AS int);
    DECLARE @Reason nvarchar(500) = CAST(SESSION_CONTEXT(N'FamilyHeadReason') AS nvarchar(500));
    DECLARE @EffectiveOn date = CAST(SESSION_CONTEXT(N'FamilyHeadEffectiveOn') AS date);
    DECLARE @Today date = CAST(SYSUTCDATETIME() AS date);

    INSERT INTO Parish.FamilyHeadHistory (FamilyId, PreviousMemberId, NewMemberId, EffectiveOn, Reason, Source, ChangedBy)
    SELECT i.Id, d.HeadMemberId, i.HeadMemberId,
           CASE WHEN i.Id = @ActionFamilyId AND @Reason IS NOT NULL THEN ISNULL(@EffectiveOn, @Today) ELSE @Today END,
           CASE WHEN i.Id = @ActionFamilyId THEN @Reason END,
           CASE WHEN i.Id = @ActionFamilyId AND @Reason IS NOT NULL THEN 1 ELSE 2 END,
           COALESCE(i.UpdatedBy, i.CreatedBy)
    FROM inserted AS i
         LEFT JOIN deleted AS d ON d.Id = i.Id
    WHERE (d.Id IS NULL AND i.HeadMemberId IS NOT NULL)
       OR (d.Id IS NOT NULL AND ISNULL(d.HeadMemberId, 0) <> ISNULL(i.HeadMemberId, 0));
END
GO

CREATE OR ALTER TRIGGER Parish.TR_Member_FamilyMembership ON Parish.Member
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT (UPDATE(FamilyId) OR UPDATE(ParishId) OR UPDATE(RelationshipTypeId) OR UPDATE(IsDeleted))
        RETURN;

    DECLARE @Now datetime2(3) = SYSUTCDATETIME();

    -- Close the open period of every member whose family, parish or relationship changed, or who was deleted.
    UPDATE fm
    SET fm.EndedAt = CASE WHEN fm.StartedAt > @Now THEN fm.StartedAt ELSE @Now END,
        fm.EndReason = CASE WHEN i.IsDeleted = 1 THEN 4
                            WHEN i.FamilyId <> fm.FamilyId THEN 1
                            WHEN i.ParishId <> fm.ParishId THEN 2
                            ELSE 3 END
    FROM Parish.FamilyMembership AS fm
         INNER JOIN inserted AS i ON i.Id = fm.MemberId
    WHERE fm.EndedAt IS NULL
      AND (i.IsDeleted = 1 OR i.FamilyId <> fm.FamilyId OR i.ParishId <> fm.ParishId OR i.RelationshipTypeId <> fm.RelationshipTypeId);

    -- Open a period for every live member without one (a new member, a closed period above, a restored member).
    INSERT INTO Parish.FamilyMembership (MemberId, FamilyId, ParishId, RelationshipTypeId, StartedAt, CreatedBy)
    SELECT i.Id, i.FamilyId, i.ParishId, i.RelationshipTypeId, @Now, COALESCE(i.UpdatedBy, i.CreatedBy)
    FROM inserted AS i
    WHERE i.IsDeleted = 0
      AND NOT EXISTS (SELECT 1 FROM Parish.FamilyMembership AS fm WHERE fm.MemberId = i.Id AND fm.EndedAt IS NULL);
END
GO

-- Backfill: one open period per live member that has none (re-runnable; nothing happens once every member has one).
INSERT INTO Parish.FamilyMembership (MemberId, FamilyId, ParishId, RelationshipTypeId, StartedAt, CreatedBy)
SELECT m.Id, m.FamilyId, m.ParishId, m.RelationshipTypeId, m.CreatedAt, m.CreatedBy
FROM Parish.Member AS m
WHERE m.IsDeleted = 0
  AND NOT EXISTS (SELECT 1 FROM Parish.FamilyMembership AS fm WHERE fm.MemberId = m.Id AND fm.EndedAt IS NULL);
GO

CREATE OR ALTER PROCEDURE Parish.usp_FamilyHead_Manage
    @ActionId       int,
    @ParishId       int,
    @FamilyId       int           = NULL,
    @MemberId       int           = NULL,
    @EffectiveOn    date          = NULL,
    @Reason         nvarchar(500) = NULL,
    @UpdatedBy      int           = NULL,
    @IssueType      tinyint       = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Today date = CAST(SYSUTCDATETIME() AS date);
    DECLARE @AdultBornOnOrBefore date = DATEADD(YEAR, -18, @Today);

    IF @ActionId = 1
    BEGIN
        SELECT m.Id, m.Code, LTRIM(RTRIM(m.LastName + N', ' + m.FirstName)) AS FullName, r.Name AS RelationshipName,
               CAST(CASE WHEN f.HeadMemberId = m.Id THEN 1 ELSE 0 END AS bit) AS IsHead
        FROM Parish.Family AS f
             INNER JOIN Parish.Member AS m ON m.FamilyId = f.Id
             INNER JOIN Parish.RelationshipType AS r ON r.Id = m.RelationshipTypeId
        WHERE f.Id = @FamilyId AND f.ParishId = @ParishId AND f.IsDeleted = 0
          AND m.IsDeleted = 0 AND m.IsActive = 1 AND m.IsArchived = 0 AND r.IsHeadEligible = 1 AND m.DateOfBirth <= @AdultBornOnOrBefore
        ORDER BY m.LastName, m.FirstName, m.Id;
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            DECLARE @CurrentHeadId int, @FamilyName nvarchar(100);
            SELECT @CurrentHeadId = HeadMemberId, @FamilyName = Name
            FROM Parish.Family WITH (UPDLOCK, HOLDLOCK)
            WHERE Id = @FamilyId AND ParishId = @ParishId AND IsDeleted = 0;
            IF @@ROWCOUNT = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            IF NOT EXISTS (SELECT 1
                           FROM Parish.Member AS m
                                INNER JOIN Parish.RelationshipType AS r ON r.Id = m.RelationshipTypeId
                           WHERE m.Id = @MemberId AND m.FamilyId = @FamilyId AND m.IsDeleted = 0 AND m.IsActive = 1 AND m.IsArchived = 0
                             AND r.IsHeadEligible = 1 AND m.DateOfBirth <= @AdultBornOnOrBefore)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END

            IF @CurrentHeadId = @MemberId
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Result;
                RETURN;
            END

            EXEC sys.sp_set_session_context @key = N'FamilyHeadFamilyId', @value = @FamilyId;
            EXEC sys.sp_set_session_context @key = N'FamilyHeadReason', @value = @Reason;
            EXEC sys.sp_set_session_context @key = N'FamilyHeadEffectiveOn', @value = @EffectiveOn;

            UPDATE Parish.Family
            SET HeadMemberId = @MemberId, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @FamilyId;

            EXEC sys.sp_set_session_context @key = N'FamilyHeadFamilyId', @value = NULL;
            EXEC sys.sp_set_session_context @key = N'FamilyHeadReason', @value = NULL;
            EXEC sys.sp_set_session_context @key = N'FamilyHeadEffectiveOn', @value = NULL;

            -- The new and the previous head, only while they are members of this parish (a stale previous head may have moved away).
            DECLARE @Title nvarchar(200) = LEFT(N'Head Of Family Changed: ' + @FamilyName, 200);
            INSERT INTO Parish.Notification (ParishId, ToUserId, FromUserId, Title, Content, LinkPath)
            SELECT @ParishId, m.UserId, @UpdatedBy, @Title, NULL, NULL
            FROM Parish.Member AS m
                 INNER JOIN dbo.UserDetails AS u ON u.Id = m.UserId AND u.IsDeleted = 0
            WHERE m.Id IN (@MemberId, @CurrentHeadId) AND m.ParishId = @ParishId AND m.IsDeleted = 0 AND m.UserId <> ISNULL(@UpdatedBy, 0);

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            EXEC sys.sp_set_session_context @key = N'FamilyHeadFamilyId', @value = NULL;
            EXEC sys.sp_set_session_context @key = N'FamilyHeadReason', @value = NULL;
            EXEC sys.sp_set_session_context @key = N'FamilyHeadEffectiveOn', @value = NULL;
            THROW;
        END CATCH
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        SELECT h.Id, h.PreviousMemberId, LTRIM(RTRIM(pm.LastName + N', ' + pm.FirstName)) AS PreviousHeadName,
               h.NewMemberId, LTRIM(RTRIM(nm.LastName + N', ' + nm.FirstName)) AS NewHeadName,
               h.EffectiveOn, h.Reason, h.Source, LTRIM(RTRIM(ISNULL(u.LastName, N'') + N', ' + u.FirstName)) AS ChangedByName, h.ChangedAt
        FROM Parish.FamilyHeadHistory AS h
             INNER JOIN Parish.Family AS f ON f.Id = h.FamilyId
             LEFT JOIN Parish.Member AS pm ON pm.Id = h.PreviousMemberId
             LEFT JOIN Parish.Member AS nm ON nm.Id = h.NewMemberId
             LEFT JOIN dbo.UserDetails AS u ON u.Id = h.ChangedBy
        WHERE h.FamilyId = @FamilyId AND f.ParishId = @ParishId AND f.IsDeleted = 0
        ORDER BY h.ChangedAt DESC, h.Id DESC;
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        DECLARE @SearchPattern nvarchar(101) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE LTRIM(RTRIM(@Search)) + N'%' END;

        WITH Issue AS
        (
            SELECT f.Id, f.Code, f.Name, f.IsActive, f.HeadMemberId,
                   CAST(CASE WHEN f.HeadMemberId IS NULL THEN 1
                             WHEN h.Id IS NULL OR h.FamilyId <> f.Id OR h.IsDeleted = 1 THEN 2
                             WHEN h.IsArchived = 1 OR h.IsActive = 0 THEN 3
                             WHEN r.IsHeadEligible = 0 THEN 4
                             WHEN h.DateOfBirth > @AdultBornOnOrBefore THEN 5 END AS tinyint) AS IssueType,
                   CASE WHEN h.FamilyId = f.Id AND h.IsDeleted = 0 THEN LTRIM(RTRIM(h.LastName + N', ' + h.FirstName)) END AS HeadName
            FROM Parish.Family AS f
                 LEFT JOIN Parish.Member AS h ON h.Id = f.HeadMemberId
                 LEFT JOIN Parish.RelationshipType AS r ON r.Id = h.RelationshipTypeId
            WHERE f.ParishId = @ParishId AND f.IsDeleted = 0
              AND (@SearchPattern IS NULL OR f.Code LIKE @SearchPattern OR f.Name LIKE @SearchPattern)
        )
        SELECT i.Id, i.Code, i.Name, i.IsActive, i.HeadMemberId, i.HeadName, i.IssueType,
               (SELECT COUNT(1)
                FROM Parish.Member AS m
                     INNER JOIN Parish.RelationshipType AS er ON er.Id = m.RelationshipTypeId
                WHERE m.FamilyId = i.Id AND m.IsDeleted = 0 AND m.IsActive = 1 AND m.IsArchived = 0 AND er.IsHeadEligible = 1
                  AND m.DateOfBirth <= @AdultBornOnOrBefore) AS EligibleMemberCount
        FROM Issue AS i
        WHERE i.IssueType IS NOT NULL AND (@IssueType IS NULL OR i.IssueType = @IssueType)
        ORDER BY CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN i.Name END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN i.Name END DESC,
                 CASE WHEN @SortBy = N'issue' AND @SortDescending = 0 THEN i.IssueType END ASC,
                 CASE WHEN @SortBy = N'issue' AND @SortDescending = 1 THEN i.IssueType END DESC,
                 CASE WHEN ISNULL(@SortBy, N'code') NOT IN (N'name', N'issue') AND @SortDescending = 0 THEN i.Code END ASC,
                 CASE WHEN ISNULL(@SortBy, N'code') NOT IN (N'name', N'issue') AND @SortDescending = 1 THEN i.Code END DESC,
                 i.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Family AS f
             LEFT JOIN Parish.Member AS h ON h.Id = f.HeadMemberId
             LEFT JOIN Parish.RelationshipType AS r ON r.Id = h.RelationshipTypeId
        WHERE f.ParishId = @ParishId AND f.IsDeleted = 0
          AND (@SearchPattern IS NULL OR f.Code LIKE @SearchPattern OR f.Name LIKE @SearchPattern)
          AND CASE WHEN f.HeadMemberId IS NULL THEN 1
                   WHEN h.Id IS NULL OR h.FamilyId <> f.Id OR h.IsDeleted = 1 THEN 2
                   WHEN h.IsArchived = 1 OR h.IsActive = 0 THEN 3
                   WHEN r.IsHeadEligible = 0 THEN 4
                   WHEN h.DateOfBirth > @AdultBornOnOrBefore THEN 5 END IS NOT NULL
          AND (@IssueType IS NULL OR CASE WHEN f.HeadMemberId IS NULL THEN 1
                                          WHEN h.Id IS NULL OR h.FamilyId <> f.Id OR h.IsDeleted = 1 THEN 2
                                          WHEN h.IsArchived = 1 OR h.IsActive = 0 THEN 3
                                          WHEN r.IsHeadEligible = 0 THEN 4
                                          WHEN h.DateOfBirth > @AdultBornOnOrBefore THEN 5 END = @IssueType)
        OPTION (RECOMPILE);
        RETURN;
    END;

    THROW 50001, 'Unknown ActionId.', 1;
END
GO
