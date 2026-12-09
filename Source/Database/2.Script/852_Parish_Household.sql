-- Households of the Parish portal (phase 16 step D, request section 9, decisions G12, F12 and F17 to F20 of 2026-12-08,
-- .claude/phases/Parish/phase-16-family-household/PHASE.md): a household groups one or more families of the same parish that live together, with its own
-- address (independent of the families' addresses) and a Head of Household chosen from the members of its families.
--
-- Parish.CodeCounter      the kind check widened to 1..11: 11 household (the code HH0001, HH0002, ... per parish, always automatic, never reused).
-- Parish.Household        the household: code, name, Head of Household (Parish.Member.Id, no foreign key: the procedures check it, and an e2e clean-up may
--                         hard-delete a member), the address, IsActive / InactiveOn, IsDeleted (soft delete; history kept), audit columns.
-- Parish.HouseholdFamily  one row per period a family belongs to a household: StartedOn, EndedOn (NULL while current), EndReason (1 removed by a user with
--                         the reason, 2 the family was transferred to another parish, 3 the family was deleted), Reason, who added and ended it. At most one
--                         current row per family in any household (UX_HouseholdFamily_Family_Open: a family belongs to one household at a time).
-- Parish.TR_Family_Household  when a family moves to another parish (the family transfer) or is soft-deleted, its current association ends (F12: a
--                         transferred family leaves its household) and the household's head is cleared when the head was a member of that family.
-- Parish.ModuleFeature    303 Households (/households; 131 until 2026-12-09), a child of 4 People, SortOrder 14 (after Families, id 5). The script stops when
--                         303 belongs to another row. Parish.ModuleRight: the defaults of Families (roles 1, 6, 7, 11, 12 Read/Write, ParishId NULL); role 10 Member gets nothing
--                         (request section 11: Manage Households is for the parish office).
--
-- Rules (request section 9 and the owner decisions of 2026-12-08):
--   F17 the Head of Household follows the Head of Family rule (F2): a live, active, not archived member of a current family of the household, 18 or older,
--       whose relationship is head-eligible (Parish.RelationshipType.IsHeadEligible). A head that later stops meeting the rule is shown as no head until
--       Change Head Of Household picks another.
--   F18 an inactive household keeps its families but is frozen: no edit, no new family, no head change until it is activated again. Removing a family stays
--       allowed while inactive.
--   F19 delete (soft) is allowed only when the household has no current families; the association history is kept.
--   A family is in one household at a time and only a live family of the same parish may join; removing an association never deletes the family and needs
--   a reason; the family of the Head of Household cannot be removed until another head is chosen; changing the head never changes a family relationship.
--
-- Parish.usp_Household_Manage, @ActionId in ascending order with no gaps; @ParishId is the signed-in user's parish, @UserId the user (audit columns).
-- Result codes of the writes: 1 done (with Id), 0 not a live household of the parish (or, for ActionId 10, the family is not in it), -1 a family is not a
-- live family of the parish or is already in a household, -2 the head is not eligible (F17), -3 the state is not a state of the country, -4 the country has
-- states and none was chosen, -5 the household is inactive (F18), -6 the household still has families (F19), -7 the family of the head, -8 already the head.
-- A refusal inside the transaction ends it with COMMIT (nothing was changed; lesson of script 749), the CATCH rolls back and re-throws.
--   1 = add (One)                  @Name, the address, @FamilyIds (Parish.IdType, at least one), @HeadMemberId: the code from the counter, the household and
--                                  one current association per family, in one transaction under locks of the families' associations
--   2 = update (Two)               @Id, @Name and the address (refused when missing or inactive before the address is checked)
--   3 = delete (Three)             @Id: soft delete, refused while the household has current families
--   4 = details (Four)             @Id: the household; its current families; the members of those families (head flags); the association history, latest
--                                  first (bounded per household, not paged); no rows for a household of another parish
--   5 = list (Five)                one page of the live households of the parish, @IsActive optional filter, search anywhere in the code, name, head, address,
--                                  city and state (wildcards escaped; the status has its own filter; the counts from one grouped pass), sort code / name / head / families /
--                                  members / address / city / state / status (default code) with the Id as tie-breaker; then the count
--   6 = options (Six)              the active countries (HasStates), the active states, the parish's country and state (the defaults of a new form)
--   7 = family choices (Seven)     one page of the live, active families of the parish that are in no household, search anywhere in the code, name and
--                                  head, sort name; then the count (the families picker of the form and of Associate Family)
--   8 = head candidates (Eight)    the members who may become head (F17) of the families of @FamilyIds and, with @Id, of the household's current families,
--                                  with the family name, ordered by family and name
--   9 = associate family (Nine)    @Id, @FamilyId (refused when inactive or when the family is not free)
--  10 = remove family (Ten)        @Id, @FamilyId, @Reason: ends the current association (EndReason 1); refused for the head's family; allowed when inactive
--  11 = change head (Eleven)       @Id, @HeadMemberId (refused when inactive, not eligible or already the head)
--  12 = set status (Twelve)        @Id, @IsActive: activate or deactivate (InactiveOn set on deactivation, cleared on activation)
-- Parish.usp_FamilyProfile_Get re-created from 848 with the household of the caller's family (HouseholdCode, HouseholdName, HouseholdHeadName) in result set 1
-- (F20); result set 2 unchanged.
-- Depends on: 013_dbo_Parish.sql, 054_Parish_ModuleFeature.sql, 059_Parish_ParishSetting.sql (Parish.CodeCounter), 064_Parish_People.sql (Parish.IdType),
-- 110_Parish_CustomReports.sql (the kind check), 748_Parish_FamilyHead.sql (IsHeadEligible), 848_Parish_MemberPortal.sql.
-- Safe to run more than once. Run with sqlcmd -C -I -b (filtered indexes).
-- Indexes: UX_Household_ParishId_Code (one code per parish), IX_Household_List (the list of a parish), UX_HouseholdFamily_Family_Open (one current household
-- per family; the free-family check and the trigger), IX_HouseholdFamily_HouseholdId (the families and the history of a household).

IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_ParishCodeCounter_CodeKind' AND parent_object_id = OBJECT_ID(N'Parish.CodeCounter')
           AND definition NOT LIKE N'%<=(11)%')
BEGIN
    ALTER TABLE Parish.CodeCounter DROP CONSTRAINT CK_ParishCodeCounter_CodeKind;
    ALTER TABLE Parish.CodeCounter ADD CONSTRAINT CK_ParishCodeCounter_CodeKind CHECK (CodeKind BETWEEN 1 AND 11);
END
GO

IF OBJECT_ID(N'Parish.Household', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.Household
    (
        Id           int           IDENTITY (1, 1) NOT NULL,
        ParishId     int           NOT NULL,
        Code         nvarchar(20)  NOT NULL,
        Name         nvarchar(100) NOT NULL,
        HeadMemberId int           NULL,
        AddressLine1 nvarchar(255) NOT NULL,
        AddressLine2 nvarchar(255) NULL,
        City         nvarchar(100) NOT NULL,
        StateId      int           NULL,
        ZipCode      nvarchar(10)  NOT NULL,
        CountryId    int           NOT NULL,
        IsActive     bit           NOT NULL CONSTRAINT DF_Household_IsActive DEFAULT (1),
        InactiveOn   date          NULL,
        IsDeleted    bit           NOT NULL CONSTRAINT DF_Household_IsDeleted DEFAULT (0),
        DeletedAt    datetime2(3)  NULL,
        CreatedBy    int           NULL,
        CreatedAt    datetime2(3)  NOT NULL CONSTRAINT DF_Household_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy    int           NULL,
        UpdatedAt    datetime2(3)  NULL,
        CONSTRAINT PK_Household PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Household_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_Household_State FOREIGN KEY (StateId) REFERENCES dbo.State (Id),
        CONSTRAINT FK_Household_Country FOREIGN KEY (CountryId) REFERENCES dbo.Country (Id)
    );
    CREATE UNIQUE INDEX UX_Household_ParishId_Code ON Parish.Household (ParishId, Code);
    CREATE INDEX IX_Household_List ON Parish.Household (ParishId, Code) INCLUDE (Name, HeadMemberId, AddressLine1, City, StateId, IsActive) WHERE IsDeleted = 0;
END
GO

IF OBJECT_ID(N'Parish.HouseholdFamily', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.HouseholdFamily
    (
        Id          int           IDENTITY (1, 1) NOT NULL,
        HouseholdId int           NOT NULL,
        FamilyId    int           NOT NULL,
        StartedOn   date          NOT NULL,
        EndedOn     date          NULL,
        EndReason   tinyint       NULL,
        Reason      nvarchar(500) NULL,
        CreatedBy   int           NULL,
        CreatedAt   datetime2(3)  NOT NULL CONSTRAINT DF_HouseholdFamily_CreatedAt DEFAULT (SYSUTCDATETIME()),
        EndedBy     int           NULL,
        CONSTRAINT PK_HouseholdFamily PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_HouseholdFamily_Household FOREIGN KEY (HouseholdId) REFERENCES Parish.Household (Id),
        CONSTRAINT FK_HouseholdFamily_Family FOREIGN KEY (FamilyId) REFERENCES Parish.Family (Id) ON DELETE CASCADE,
        CONSTRAINT CK_HouseholdFamily_EndReason CHECK ((EndedOn IS NULL AND EndReason IS NULL) OR (EndedOn IS NOT NULL AND EndReason BETWEEN 1 AND 3)),
        CONSTRAINT CK_HouseholdFamily_Dates CHECK (EndedOn IS NULL OR EndedOn >= StartedOn)
    );
    CREATE UNIQUE INDEX UX_HouseholdFamily_Family_Open ON Parish.HouseholdFamily (FamilyId) INCLUDE (HouseholdId) WHERE EndedOn IS NULL;
    CREATE INDEX IX_HouseholdFamily_HouseholdId ON Parish.HouseholdFamily (HouseholdId, EndedOn) INCLUDE (FamilyId, StartedOn);
END
GO

CREATE OR ALTER TRIGGER Parish.TR_Family_Household ON Parish.Family
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT (UPDATE(ParishId) OR UPDATE(IsDeleted))
        RETURN;

    DECLARE @Today date = CAST(SYSUTCDATETIME() AS date);
    DECLARE @Ended TABLE (HouseholdId int NOT NULL, FamilyId int NOT NULL);

    -- F12: a family that moved to another parish or was deleted leaves its household (the history row stays).
    UPDATE hf
    SET hf.EndedOn = CASE WHEN hf.StartedOn > @Today THEN hf.StartedOn ELSE @Today END,
        hf.EndReason = CASE WHEN i.IsDeleted = 1 THEN 3 ELSE 2 END,
        hf.EndedBy = COALESCE(i.UpdatedBy, i.CreatedBy)
    OUTPUT inserted.HouseholdId, inserted.FamilyId INTO @Ended (HouseholdId, FamilyId)
    FROM Parish.HouseholdFamily AS hf
         INNER JOIN inserted AS i ON i.Id = hf.FamilyId
         INNER JOIN Parish.Household AS h ON h.Id = hf.HouseholdId
    WHERE hf.EndedOn IS NULL AND (i.IsDeleted = 1 OR i.ParishId <> h.ParishId);

    UPDATE h
    SET h.HeadMemberId = NULL, h.UpdatedAt = SYSUTCDATETIME()
    FROM Parish.Household AS h
         INNER JOIN @Ended AS e ON e.HouseholdId = h.Id
         INNER JOIN Parish.Member AS m ON m.Id = h.HeadMemberId AND m.FamilyId = e.FamilyId;
END
GO

-- Id 303 since 2026-12-09 (131 before; script 854 moves the old row of a database where this script ran with 131).
IF NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 303)
    INSERT INTO Parish.ModuleFeature (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive) VALUES (303, 4, N'Households', 2, N'/households', NULL, 14, 1);

IF NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 303 AND Title = N'Households' AND RoutePath = N'/households')
    THROW 50004, 'Parish.ModuleFeature 303 is used by another row: choose the next free id for Households.', 1;

INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight)
SELECT NULL, d.RoleId, 303, 1
FROM (VALUES (1), (6), (7), (11), (12)) AS d (RoleId)
WHERE NOT EXISTS (SELECT 1 FROM Parish.ModuleRight AS mr WHERE mr.ParishId IS NULL AND mr.RoleId = d.RoleId AND mr.FeatureId = 303);
GO

CREATE OR ALTER PROCEDURE Parish.usp_Household_Manage
    @ActionId       int,
    @ParishId       int,
    @Id             int            = NULL,
    @Name           nvarchar(100)  = NULL,
    @AddressLine1   nvarchar(255)  = NULL,
    @AddressLine2   nvarchar(255)  = NULL,
    @City           nvarchar(100)  = NULL,
    @StateId        int            = NULL,
    @ZipCode        nvarchar(10)   = NULL,
    @CountryId      int            = NULL,
    @HeadMemberId   int            = NULL,
    @FamilyId       int            = NULL,
    @FamilyIds      Parish.IdType  READONLY,
    @Reason         nvarchar(500)  = NULL,
    @IsActive       bit            = NULL,
    @UserId         int            = NULL,
    @PageNumber     int            = 1,
    @PageSize       int            = 10,
    @Search         nvarchar(100)  = NULL,
    @SortBy         nvarchar(50)   = NULL,
    @SortDescending bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Today date = CAST(SYSUTCDATETIME() AS date);
    DECLARE @AdultBornOnOrBefore date = DATEADD(YEAR, -18, @Today);
    DECLARE @HouseholdKind tinyint = 11;
    DECLARE @SearchPattern nvarchar(402) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL
                                                ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    DECLARE @HouseholdIsActive bit, @CurrentHeadId int, @NextNumber int;

    -- The address rules of the add (the same as the family form); the update checks them after its household lookup.
    IF @ActionId = 1
    BEGIN
        IF @StateId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.State WHERE Id = @StateId AND CountryId = @CountryId AND IsActive = 1)
        BEGIN
            SELECT -3 AS Result, CAST(NULL AS int) AS Id;
            RETURN;
        END
        IF @StateId IS NULL AND EXISTS (SELECT 1 FROM dbo.State WHERE CountryId = @CountryId AND IsActive = 1)
        BEGIN
            SELECT -4 AS Result, CAST(NULL AS int) AS Id;
            RETURN;
        END
    END

    IF @ActionId = 1
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            -- Every family must be a live family of the parish that is in no household (locks the free-family range until the commit).
            IF NOT EXISTS (SELECT 1 FROM @FamilyIds)
               OR EXISTS (SELECT 1
                          FROM @FamilyIds AS x
                               LEFT JOIN Parish.Family AS f ON f.Id = x.Id AND f.ParishId = @ParishId AND f.IsDeleted = 0
                          WHERE f.Id IS NULL
                             OR EXISTS (SELECT 1 FROM Parish.HouseholdFamily AS hf WITH (UPDLOCK, HOLDLOCK) WHERE hf.FamilyId = x.Id AND hf.EndedOn IS NULL))
            BEGIN
                COMMIT TRANSACTION;
                SELECT -1 AS Result, CAST(NULL AS int) AS Id;
                RETURN;
            END

            IF NOT EXISTS (SELECT 1
                           FROM Parish.Member AS m
                                INNER JOIN @FamilyIds AS x ON x.Id = m.FamilyId
                                INNER JOIN Parish.RelationshipType AS r ON r.Id = m.RelationshipTypeId
                           WHERE m.Id = @HeadMemberId AND m.IsDeleted = 0 AND m.IsActive = 1 AND m.IsArchived = 0 AND r.IsHeadEligible = 1
                             AND m.DateOfBirth <= @AdultBornOnOrBefore)
            BEGIN
                COMMIT TRANSACTION;
                SELECT -2 AS Result, CAST(NULL AS int) AS Id;
                RETURN;
            END

            UPDATE Parish.CodeCounter WITH (UPDLOCK, HOLDLOCK)
            SET @NextNumber = LastNumber = LastNumber + 1
            WHERE ParishId = @ParishId AND CodeKind = @HouseholdKind;
            IF @@ROWCOUNT = 0
            BEGIN
                SET @NextNumber = 1;
                INSERT INTO Parish.CodeCounter (ParishId, CodeKind, LastNumber) VALUES (@ParishId, @HouseholdKind, @NextNumber);
            END

            INSERT INTO Parish.Household (ParishId, Code, Name, HeadMemberId, AddressLine1, AddressLine2, City, StateId, ZipCode, CountryId, CreatedBy)
            VALUES (@ParishId,
                    N'HH' + CASE WHEN @NextNumber < 10000 THEN RIGHT(N'000' + CAST(@NextNumber AS nvarchar(10)), 4) ELSE CAST(@NextNumber AS nvarchar(10)) END,
                    @Name, @HeadMemberId, @AddressLine1, @AddressLine2, @City, @StateId, @ZipCode, @CountryId, @UserId);
            SET @Id = CAST(SCOPE_IDENTITY() AS int);

            INSERT INTO Parish.HouseholdFamily (HouseholdId, FamilyId, StartedOn, CreatedBy)
            SELECT @Id, x.Id, @Today, @UserId FROM @FamilyIds AS x;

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

    IF @ActionId IN (2, 3, 9, 10, 11, 12)
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @HouseholdIsActive = IsActive, @CurrentHeadId = HeadMemberId
            FROM Parish.Household WITH (UPDLOCK, HOLDLOCK)
            WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;
            IF @@ROWCOUNT = 0
            BEGIN
                COMMIT TRANSACTION;
                SELECT 0 AS Result, @Id AS Id;
                RETURN;
            END

            -- F18: an inactive household is frozen except for removing a family, a status change and the delete check below.
            IF @HouseholdIsActive = 0 AND @ActionId IN (2, 9, 11)
            BEGIN
                COMMIT TRANSACTION;
                SELECT -5 AS Result, @Id AS Id;
                RETURN;
            END

            IF @ActionId = 2
               AND ((@StateId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.State WHERE Id = @StateId AND CountryId = @CountryId AND IsActive = 1))
                    OR (@StateId IS NULL AND EXISTS (SELECT 1 FROM dbo.State WHERE CountryId = @CountryId AND IsActive = 1)))
            BEGIN
                COMMIT TRANSACTION;
                SELECT CASE WHEN @StateId IS NOT NULL THEN -3 ELSE -4 END AS Result, @Id AS Id;
                RETURN;
            END

            IF @ActionId = 2
                UPDATE Parish.Household
                SET Name = @Name, AddressLine1 = @AddressLine1, AddressLine2 = @AddressLine2, City = @City, StateId = @StateId, ZipCode = @ZipCode,
                    CountryId = @CountryId, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @Id;

            IF @ActionId = 3
            BEGIN
                -- F19: only a household without current families may be deleted.
                IF EXISTS (SELECT 1 FROM Parish.HouseholdFamily WHERE HouseholdId = @Id AND EndedOn IS NULL)
                BEGIN
                    COMMIT TRANSACTION;
                    SELECT -6 AS Result, @Id AS Id;
                    RETURN;
                END
                UPDATE Parish.Household
                SET IsDeleted = 1, DeletedAt = SYSUTCDATETIME(), HeadMemberId = NULL, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @Id;
            END

            IF @ActionId = 9
            BEGIN
                IF NOT EXISTS (SELECT 1 FROM Parish.Family WHERE Id = @FamilyId AND ParishId = @ParishId AND IsDeleted = 0)
                   OR EXISTS (SELECT 1 FROM Parish.HouseholdFamily WITH (UPDLOCK, HOLDLOCK) WHERE FamilyId = @FamilyId AND EndedOn IS NULL)
                BEGIN
                    COMMIT TRANSACTION;
                    SELECT -1 AS Result, @Id AS Id;
                    RETURN;
                END
                INSERT INTO Parish.HouseholdFamily (HouseholdId, FamilyId, StartedOn, CreatedBy) VALUES (@Id, @FamilyId, @Today, @UserId);
                UPDATE Parish.Household SET UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;
            END

            IF @ActionId = 10
            BEGIN
                IF NOT EXISTS (SELECT 1 FROM Parish.HouseholdFamily WHERE HouseholdId = @Id AND FamilyId = @FamilyId AND EndedOn IS NULL)
                BEGIN
                    COMMIT TRANSACTION;
                    SELECT 0 AS Result, @Id AS Id;
                    RETURN;
                END
                -- Reassign the head before removing the head's family.
                IF EXISTS (SELECT 1 FROM Parish.Member WHERE Id = @CurrentHeadId AND FamilyId = @FamilyId AND IsDeleted = 0)
                BEGIN
                    COMMIT TRANSACTION;
                    SELECT -7 AS Result, @Id AS Id;
                    RETURN;
                END
                UPDATE Parish.HouseholdFamily
                SET EndedOn = CASE WHEN StartedOn > @Today THEN StartedOn ELSE @Today END, EndReason = 1, Reason = @Reason, EndedBy = @UserId
                WHERE HouseholdId = @Id AND FamilyId = @FamilyId AND EndedOn IS NULL;
                UPDATE Parish.Household SET UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;
            END

            IF @ActionId = 11
            BEGIN
                IF NOT EXISTS (SELECT 1
                               FROM Parish.Member AS m
                                    INNER JOIN Parish.HouseholdFamily AS hf ON hf.FamilyId = m.FamilyId AND hf.HouseholdId = @Id AND hf.EndedOn IS NULL
                                    INNER JOIN Parish.RelationshipType AS r ON r.Id = m.RelationshipTypeId
                               WHERE m.Id = @HeadMemberId AND m.IsDeleted = 0 AND m.IsActive = 1 AND m.IsArchived = 0 AND r.IsHeadEligible = 1
                                 AND m.DateOfBirth <= @AdultBornOnOrBefore)
                BEGIN
                    COMMIT TRANSACTION;
                    SELECT -2 AS Result, @Id AS Id;
                    RETURN;
                END
                IF @CurrentHeadId = @HeadMemberId
                BEGIN
                    COMMIT TRANSACTION;
                    SELECT -8 AS Result, @Id AS Id;
                    RETURN;
                END
                UPDATE Parish.Household SET HeadMemberId = @HeadMemberId, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;
            END

            IF @ActionId = 12
                UPDATE Parish.Household
                SET IsActive = @IsActive, InactiveOn = CASE WHEN @IsActive = 1 THEN NULL WHEN IsActive = 0 THEN InactiveOn ELSE @Today END,
                    UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @Id;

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
        SELECT h.Id, h.Code, h.Name, h.HeadMemberId, hd.HeadName, hd.HeadFamilyName, h.AddressLine1, h.AddressLine2, h.City, h.StateId, s.Name AS StateName,
               h.ZipCode, h.CountryId, c.Name AS CountryName, h.IsActive, h.InactiveOn, h.CreatedAt,
               (SELECT COUNT(1) FROM Parish.HouseholdFamily AS hf WHERE hf.HouseholdId = h.Id AND hf.EndedOn IS NULL) AS FamilyCount,
               (SELECT COUNT(1)
                FROM Parish.HouseholdFamily AS hf
                     INNER JOIN Parish.Member AS m ON m.FamilyId = hf.FamilyId
                WHERE hf.HouseholdId = h.Id AND hf.EndedOn IS NULL AND m.IsDeleted = 0 AND m.IsArchived = 0) AS MemberCount
        FROM Parish.Household AS h
             LEFT JOIN dbo.State AS s ON s.Id = h.StateId
             LEFT JOIN dbo.Country AS c ON c.Id = h.CountryId
             OUTER APPLY (SELECT TOP (1) LTRIM(RTRIM(m.LastName + N', ' + m.FirstName)) AS HeadName, f.Name AS HeadFamilyName
                          FROM Parish.Member AS m
                               INNER JOIN Parish.HouseholdFamily AS hf ON hf.FamilyId = m.FamilyId AND hf.HouseholdId = h.Id AND hf.EndedOn IS NULL
                               INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId
                          WHERE m.Id = h.HeadMemberId AND m.IsDeleted = 0 AND m.IsArchived = 0) AS hd
        WHERE h.Id = @Id AND h.ParishId = @ParishId AND h.IsDeleted = 0;

        SELECT f.Id, f.Code, f.Name,
               CASE WHEN fh.Id IS NOT NULL AND fh.IsDeleted = 0 AND fh.FamilyId = f.Id THEN LTRIM(RTRIM(fh.LastName + N', ' + fh.FirstName)) END AS HeadName,
               (SELECT COUNT(1) FROM Parish.Member AS m WHERE m.FamilyId = f.Id AND m.IsDeleted = 0 AND m.IsArchived = 0) AS MemberCount,
               f.IsActive, hf.StartedOn
        FROM Parish.HouseholdFamily AS hf
             INNER JOIN Parish.Household AS h ON h.Id = hf.HouseholdId
             INNER JOIN Parish.Family AS f ON f.Id = hf.FamilyId
             LEFT JOIN Parish.Member AS fh ON fh.Id = f.HeadMemberId
        WHERE hf.HouseholdId = @Id AND hf.EndedOn IS NULL AND h.ParishId = @ParishId AND h.IsDeleted = 0
        ORDER BY f.Name, f.Id;

        SELECT m.Id, LTRIM(RTRIM(m.LastName + N', ' + m.FirstName)) AS FullName, f.Id AS FamilyId, f.Name AS FamilyName, r.Name AS RelationshipName,
               CAST(CASE WHEN f.HeadMemberId = m.Id THEN 1 ELSE 0 END AS bit) AS IsFamilyHead,
               CAST(CASE WHEN h.HeadMemberId = m.Id THEN 1 ELSE 0 END AS bit) AS IsHouseholdHead, m.IsActive
        FROM Parish.HouseholdFamily AS hf
             INNER JOIN Parish.Household AS h ON h.Id = hf.HouseholdId
             INNER JOIN Parish.Family AS f ON f.Id = hf.FamilyId
             INNER JOIN Parish.Member AS m ON m.FamilyId = f.Id
             INNER JOIN Parish.RelationshipType AS r ON r.Id = m.RelationshipTypeId
        WHERE hf.HouseholdId = @Id AND hf.EndedOn IS NULL AND h.ParishId = @ParishId AND h.IsDeleted = 0 AND m.IsDeleted = 0 AND m.IsArchived = 0
        ORDER BY CASE WHEN h.HeadMemberId = m.Id THEN 0 ELSE 1 END, f.Name, CASE WHEN f.HeadMemberId = m.Id THEN 0 ELSE 1 END, m.LastName, m.FirstName, m.Id;

        SELECT hf.Id, hf.FamilyId, f.Code AS FamilyCode, f.Name AS FamilyName, hf.StartedOn, hf.EndedOn, hf.EndReason, hf.Reason
        FROM Parish.HouseholdFamily AS hf
             INNER JOIN Parish.Household AS h ON h.Id = hf.HouseholdId
             INNER JOIN Parish.Family AS f ON f.Id = hf.FamilyId
        WHERE hf.HouseholdId = @Id AND h.ParishId = @ParishId AND h.IsDeleted = 0
        ORDER BY CASE WHEN hf.EndedOn IS NULL THEN 0 ELSE 1 END, ISNULL(hf.EndedOn, hf.StartedOn) DESC, hf.Id DESC;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        DECLARE @Rows TABLE (Id int NOT NULL PRIMARY KEY, Code nvarchar(20) NOT NULL, Name nvarchar(100) NOT NULL, HeadName nvarchar(210) NULL,
                             FamilyCount int NOT NULL, MemberCount int NOT NULL, AddressLine1 nvarchar(255) NOT NULL, City nvarchar(100) NOT NULL,
                             StateName nvarchar(100) NULL, IsActive bit NOT NULL);

        INSERT INTO @Rows (Id, Code, Name, HeadName, FamilyCount, MemberCount, AddressLine1, City, StateName, IsActive)
        -- The counts are computed once per parish (one grouped pass over the open associations), not per row; the search covers the text columns only
        -- (the status has its own filter, @IsActive).
        SELECT h.Id, h.Code, h.Name, hd.HeadName, ISNULL(cnt.FamilyCount, 0), ISNULL(cnt.MemberCount, 0), h.AddressLine1, h.City, s.Name, h.IsActive
        FROM Parish.Household AS h
             LEFT JOIN dbo.State AS s ON s.Id = h.StateId
             LEFT JOIN (SELECT hf.HouseholdId, COUNT(DISTINCT hf.FamilyId) AS FamilyCount, COUNT(m.Id) AS MemberCount
                        FROM Parish.HouseholdFamily AS hf
                             INNER JOIN Parish.Household AS hp ON hp.Id = hf.HouseholdId AND hp.ParishId = @ParishId AND hp.IsDeleted = 0
                             LEFT JOIN Parish.Member AS m ON m.FamilyId = hf.FamilyId AND m.IsDeleted = 0 AND m.IsArchived = 0
                        WHERE hf.EndedOn IS NULL
                        GROUP BY hf.HouseholdId) AS cnt ON cnt.HouseholdId = h.Id
             OUTER APPLY (SELECT TOP (1) LTRIM(RTRIM(m.LastName + N', ' + m.FirstName)) AS HeadName
                          FROM Parish.Member AS m
                               INNER JOIN Parish.HouseholdFamily AS hf ON hf.FamilyId = m.FamilyId AND hf.HouseholdId = h.Id AND hf.EndedOn IS NULL
                          WHERE m.Id = h.HeadMemberId AND m.IsDeleted = 0 AND m.IsArchived = 0) AS hd
        WHERE h.ParishId = @ParishId AND h.IsDeleted = 0 AND (@IsActive IS NULL OR h.IsActive = @IsActive)
          AND (@SearchPattern IS NULL OR h.Code LIKE @SearchPattern OR h.Name LIKE @SearchPattern OR hd.HeadName LIKE @SearchPattern
               OR h.AddressLine1 LIKE @SearchPattern OR h.City LIKE @SearchPattern OR s.Name LIKE @SearchPattern)
        OPTION (RECOMPILE);

        SELECT Id, Code, Name, HeadName, FamilyCount, MemberCount, AddressLine1, City, StateName, IsActive
        FROM @Rows
        ORDER BY CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN Name END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN Name END DESC,
                 CASE WHEN @SortBy = N'headName' AND @SortDescending = 0 THEN HeadName END ASC,
                 CASE WHEN @SortBy = N'headName' AND @SortDescending = 1 THEN HeadName END DESC,
                 CASE WHEN @SortBy = N'familyCount' AND @SortDescending = 0 THEN FamilyCount END ASC,
                 CASE WHEN @SortBy = N'familyCount' AND @SortDescending = 1 THEN FamilyCount END DESC,
                 CASE WHEN @SortBy = N'memberCount' AND @SortDescending = 0 THEN MemberCount END ASC,
                 CASE WHEN @SortBy = N'memberCount' AND @SortDescending = 1 THEN MemberCount END DESC,
                 CASE WHEN @SortBy = N'addressLine1' AND @SortDescending = 0 THEN AddressLine1 END ASC,
                 CASE WHEN @SortBy = N'addressLine1' AND @SortDescending = 1 THEN AddressLine1 END DESC,
                 CASE WHEN @SortBy = N'city' AND @SortDescending = 0 THEN City END ASC,
                 CASE WHEN @SortBy = N'city' AND @SortDescending = 1 THEN City END DESC,
                 CASE WHEN @SortBy = N'stateName' AND @SortDescending = 0 THEN StateName END ASC,
                 CASE WHEN @SortBy = N'stateName' AND @SortDescending = 1 THEN StateName END DESC,
                 CASE WHEN @SortBy = N'isActive' AND @SortDescending = 0 THEN IsActive END ASC,
                 CASE WHEN @SortBy = N'isActive' AND @SortDescending = 1 THEN IsActive END DESC,
                 CASE WHEN ISNULL(@SortBy, N'code') NOT IN (N'name', N'headName', N'familyCount', N'memberCount', N'addressLine1', N'city', N'stateName', N'isActive')
                           AND @SortDescending = 0 THEN Code END ASC,
                 CASE WHEN ISNULL(@SortBy, N'code') NOT IN (N'name', N'headName', N'familyCount', N'memberCount', N'addressLine1', N'city', N'stateName', N'isActive')
                           AND @SortDescending = 1 THEN Code END DESC,
                 Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(1) AS TotalCount FROM @Rows;
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        SELECT c.Id AS CountryId, c.Name AS CountryName,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.State AS s WHERE s.CountryId = c.Id AND s.IsActive = 1) THEN 1 ELSE 0 END AS bit) AS HasStates
        FROM dbo.Country AS c
        WHERE c.IsActive = 1
        ORDER BY c.Name, c.Id;

        SELECT s.Id AS StateId, s.CountryId, s.Name AS StateName FROM dbo.State AS s WHERE s.IsActive = 1 ORDER BY s.Name, s.Id;

        SELECT p.CountryId AS ParishCountryId, p.StateId AS ParishStateId FROM dbo.Parish AS p WHERE p.Id = @ParishId;
        RETURN;
    END

    IF @ActionId = 7
    BEGIN
        SELECT f.Id, f.Code, f.Name,
               CASE WHEN fh.Id IS NOT NULL AND fh.IsDeleted = 0 AND fh.FamilyId = f.Id THEN LTRIM(RTRIM(fh.LastName + N', ' + fh.FirstName)) END AS HeadName,
               (SELECT COUNT(1) FROM Parish.Member AS m WHERE m.FamilyId = f.Id AND m.IsDeleted = 0 AND m.IsArchived = 0) AS MemberCount
        FROM Parish.Family AS f
             LEFT JOIN Parish.Member AS fh ON fh.Id = f.HeadMemberId
        WHERE f.ParishId = @ParishId AND f.IsDeleted = 0 AND f.IsActive = 1
          AND NOT EXISTS (SELECT 1 FROM Parish.HouseholdFamily AS hf WHERE hf.FamilyId = f.Id AND hf.EndedOn IS NULL)
          AND (@SearchPattern IS NULL OR f.Code LIKE @SearchPattern OR f.Name LIKE @SearchPattern
               OR LTRIM(RTRIM(ISNULL(fh.LastName, N'') + N', ' + ISNULL(fh.FirstName, N''))) LIKE @SearchPattern)
        ORDER BY f.Name, f.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Parish.Family AS f
             LEFT JOIN Parish.Member AS fh ON fh.Id = f.HeadMemberId
        WHERE f.ParishId = @ParishId AND f.IsDeleted = 0 AND f.IsActive = 1
          AND NOT EXISTS (SELECT 1 FROM Parish.HouseholdFamily AS hf WHERE hf.FamilyId = f.Id AND hf.EndedOn IS NULL)
          AND (@SearchPattern IS NULL OR f.Code LIKE @SearchPattern OR f.Name LIKE @SearchPattern
               OR LTRIM(RTRIM(ISNULL(fh.LastName, N'') + N', ' + ISNULL(fh.FirstName, N''))) LIKE @SearchPattern)
        OPTION (RECOMPILE);
        RETURN;
    END

    IF @ActionId = 8
    BEGIN
        DECLARE @Families TABLE (Id int NOT NULL PRIMARY KEY);
        INSERT INTO @Families (Id) SELECT Id FROM @FamilyIds;
        INSERT INTO @Families (Id)
        SELECT hf.FamilyId
        FROM Parish.HouseholdFamily AS hf
             INNER JOIN Parish.Household AS h ON h.Id = hf.HouseholdId
        WHERE @Id IS NOT NULL AND hf.HouseholdId = @Id AND hf.EndedOn IS NULL AND h.ParishId = @ParishId AND h.IsDeleted = 0
          AND NOT EXISTS (SELECT 1 FROM @Families AS x WHERE x.Id = hf.FamilyId);

        SELECT m.Id, LTRIM(RTRIM(m.LastName + N', ' + m.FirstName)) AS FullName, f.Id AS FamilyId, f.Name AS FamilyName, r.Name AS RelationshipName
        FROM @Families AS x
             INNER JOIN Parish.Family AS f ON f.Id = x.Id AND f.ParishId = @ParishId AND f.IsDeleted = 0
             INNER JOIN Parish.Member AS m ON m.FamilyId = f.Id
             INNER JOIN Parish.RelationshipType AS r ON r.Id = m.RelationshipTypeId
        WHERE m.IsDeleted = 0 AND m.IsActive = 1 AND m.IsArchived = 0 AND r.IsHeadEligible = 1 AND m.DateOfBirth <= @AdultBornOnOrBefore
        ORDER BY f.Name, f.Id, m.LastName, m.FirstName, m.Id;
        RETURN;
    END;

    THROW 50001, 'Unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_FamilyProfile_Get
    @ParishId int,
    @UserId   int
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @OwnMemberId int, @FamilyId int;
    SELECT TOP (1) @OwnMemberId = m.Id, @FamilyId = m.FamilyId
    FROM Parish.Member AS m
         INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId AND f.IsDeleted = 0
    WHERE m.UserId = @UserId AND m.ParishId = @ParishId AND m.IsDeleted = 0 AND m.IsArchived = 0;

    SELECT f.Id, f.Code, f.Name, p.Name AS ParishName, d.Name AS DioceseName, mp.Name AS MissionParishName,
           f.AddressLine1, f.AddressLine2, f.City, s.Name AS StateName, f.ZipCode, c.Name AS CountryName, f.HomePhone, f.Email, f.RegisteredOn, f.IsActive,
           f.HeadMemberId, CASE WHEN h.Id IS NOT NULL AND h.IsDeleted = 0 AND h.FamilyId = f.Id THEN LTRIM(RTRIM(h.LastName + N', ' + h.FirstName)) END AS HeadName,
           @OwnMemberId AS OwnMemberId, CAST(CASE WHEN f.HeadMemberId = @OwnMemberId THEN 1 ELSE 0 END AS bit) AS IsOwnHead,
           hh.HouseholdCode, hh.HouseholdName, hh.HouseholdHeadName
    FROM Parish.Family AS f
         INNER JOIN dbo.Parish AS p ON p.Id = f.ParishId
         LEFT JOIN dbo.Diocese AS d ON d.Id = p.DioceseId
         LEFT JOIN dbo.Parish AS mp ON mp.Id = f.MissionParishId
         LEFT JOIN dbo.State AS s ON s.Id = f.StateId
         LEFT JOIN dbo.Country AS c ON c.Id = f.CountryId
         LEFT JOIN Parish.Member AS h ON h.Id = f.HeadMemberId
         OUTER APPLY (SELECT TOP (1) ho.Code AS HouseholdCode, ho.Name AS HouseholdName,
                             (SELECT TOP (1) LTRIM(RTRIM(hm.LastName + N', ' + hm.FirstName))
                              FROM Parish.Member AS hm
                                   INNER JOIN Parish.HouseholdFamily AS hmf ON hmf.FamilyId = hm.FamilyId AND hmf.HouseholdId = ho.Id AND hmf.EndedOn IS NULL
                              WHERE hm.Id = ho.HeadMemberId AND hm.IsDeleted = 0 AND hm.IsArchived = 0) AS HouseholdHeadName
                      FROM Parish.HouseholdFamily AS hf
                           INNER JOIN Parish.Household AS ho ON ho.Id = hf.HouseholdId AND ho.IsDeleted = 0
                      WHERE hf.FamilyId = f.Id AND hf.EndedOn IS NULL) AS hh
    WHERE f.Id = @FamilyId;

    SELECT m.Id, LTRIM(RTRIM(m.LastName + N', ' + m.FirstName)) AS FullName, r.Name AS RelationshipName,
           CAST(CASE WHEN f.HeadMemberId = m.Id THEN 1 ELSE 0 END AS bit) AS IsHead,
           CAST(CASE WHEN m.Id = @OwnMemberId THEN 1 ELSE 0 END AS bit) AS IsSelf,
           m.IsActive,
           CASE WHEN m.Id = @OwnMemberId THEN m.Email END AS Email,
           CASE WHEN m.Id = @OwnMemberId THEN m.Mobile END AS Mobile,
           CASE WHEN m.Id = @OwnMemberId THEN m.DateOfBirth END AS DateOfBirth
    FROM Parish.Member AS m
         INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId
         INNER JOIN Parish.RelationshipType AS r ON r.Id = m.RelationshipTypeId
    WHERE m.FamilyId = @FamilyId AND m.IsDeleted = 0 AND m.IsArchived = 0
    ORDER BY CASE WHEN f.HeadMemberId = m.Id THEN 0 ELSE 1 END, m.LastName, m.FirstName, m.Id;
END
GO
