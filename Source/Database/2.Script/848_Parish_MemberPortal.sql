-- The Member Portal of the Parish portal, part 1 (phase 16 step B, owner decisions F4 and F16 of 2026-12-07, .claude/phases/Parish/phase-16-family-household/PHASE.md):
-- the menu folder "My Family" in the Parish section with Family Profile and Sacramental Records, the default rights of role 10 Member, and the two read
-- procedures. Certificate Requests, Family Transfer and Family Formation join the folder in steps C, E and F.
--
-- Parish.ModuleFeature  300 My Family (Kind 1, no route, the folder), 301 Family Profile (/family-profile) and 302 Sacramental Records (/sacramental-records)
--                       (Kind 2, children of 300), SortOrder 12 (after the Parish pages, before People). Ids 128 to 130 until 2026-12-09 (script 854 moves
--                       them); the script stops when an id belongs to another row.
-- Parish.ModuleRight    role 10 Member Read Only (2) on 301 and 302 (ParishId NULL, the default of the role). No other role gets a default: the pages show the
--                       caller's own family, which a staff account linked to a member may get from User Rights.
--
-- Parish.usp_FamilyProfile_Get (@ParishId, @UserId; one job, no ActionId): the family of the member linked to the signed-in account (a live, not archived
--   member of the parish), read only. Result set 1: the family (code, name, parish, diocese, mission parish, address, phone, e-mail, registered on, the head,
--   whether the caller is the head); no row when the account has no member. Result set 2: the live, not archived members, the head first; for another member
--   only the name, relationship, head flag and status, for the caller also the e-mail, mobile and date of birth (F16: blanked here, never sent).
-- Parish.usp_SacramentalRecord_Manage (@ActionId, @ParishId, @UserId, @MemberId), @ActionId in ascending order with no gaps:
--   1 = viewable members (One)  the members whose records the caller may see: the caller only, or every live member of the family when the caller is its head
--                               (F4); nothing when the account has no member
--   2 = records (Two)           the register entries of the viewable members (or of @MemberId when it is one of them) across the six registers, in every
--                               parish (an entry stays with the parish that registered it, so a transferred family still sees it): Kind 1 Baptism,
--                               2 Holy Eucharist, 3 Confirmation, 4 Matrimony, 5 Funeral, 6 Anointing of the Sick (1 to 5 are the kinds of
--                               Parish.SacramentRequest), the entry, the member, the date, the code, the place, the minister, the registering parish, the
--                               book, page and entry numbers, and the spouse for a marriage; oldest first. Bounded (a family's entries), not paged
-- Depends on: 013_dbo_Parish.sql, 054_Parish_ModuleFeature.sql, 064_Parish_People.sql, 076 to 079 (the registers), 748_Parish_FamilyHead.sql.
-- Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes: none new. The member lookup uses UX_Member_UserId, the members IX_Member_FamilyId, the registers UX_Baptism_MemberId, UX_Eucharist_MemberId,
-- UX_Confirmation_MemberId, IX_Matrimony_GroomMemberId, IX_Matrimony_BrideMemberId, UX_Funeral_MemberId and UX_AnointingOfTheSick_MemberId_Date.

-- The ids are the final block 300 to 302 (2026-12-09): this script used 128 to 130, which `dev` gives to the Institution Report (833) and the Cluster
-- Dashboard (856), so it stopped on any database that ran those first. Script 854 moves the old rows of a database where this script ran with 128 to 130.
IF NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 300)
    INSERT INTO Parish.ModuleFeature (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive) VALUES (300, NULL, N'My Family', 1, NULL, N'House', 12, 1);
IF NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 301)
    INSERT INTO Parish.ModuleFeature (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive) VALUES (301, 300, N'Family Profile', 2, N'/family-profile', NULL, 12, 1);
IF NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 302)
    INSERT INTO Parish.ModuleFeature (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder, IsActive) VALUES (302, 300, N'Sacramental Records', 2, N'/sacramental-records', NULL, 12, 1);

IF NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 300 AND Title = N'My Family' AND RoutePath IS NULL)
    THROW 50004, 'Parish.ModuleFeature 300 is used by another row: choose the next free id for My Family.', 1;
IF NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 301 AND Title = N'Family Profile' AND RoutePath = N'/family-profile')
    THROW 50004, 'Parish.ModuleFeature 301 is used by another row: choose the next free id for Family Profile.', 1;
IF NOT EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 302 AND Title = N'Sacramental Records' AND RoutePath = N'/sacramental-records')
    THROW 50004, 'Parish.ModuleFeature 302 is used by another row: choose the next free id for Sacramental Records.', 1;

INSERT INTO Parish.ModuleRight (ParishId, RoleId, FeatureId, AccessRight)
SELECT NULL, d.RoleId, d.FeatureId, d.AccessRight
FROM (VALUES (10, 301, 2), (10, 302, 2)) AS d (RoleId, FeatureId, AccessRight)
WHERE NOT EXISTS (SELECT 1 FROM Parish.ModuleRight AS mr WHERE mr.ParishId IS NULL AND mr.RoleId = d.RoleId AND mr.FeatureId = d.FeatureId);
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
           @OwnMemberId AS OwnMemberId, CAST(CASE WHEN f.HeadMemberId = @OwnMemberId THEN 1 ELSE 0 END AS bit) AS IsOwnHead
    FROM Parish.Family AS f
         INNER JOIN dbo.Parish AS p ON p.Id = f.ParishId
         LEFT JOIN dbo.Diocese AS d ON d.Id = p.DioceseId
         LEFT JOIN dbo.Parish AS mp ON mp.Id = f.MissionParishId
         LEFT JOIN dbo.State AS s ON s.Id = f.StateId
         LEFT JOIN dbo.Country AS c ON c.Id = f.CountryId
         LEFT JOIN Parish.Member AS h ON h.Id = f.HeadMemberId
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

CREATE OR ALTER PROCEDURE Parish.usp_SacramentalRecord_Manage
    @ActionId int,
    @ParishId int,
    @UserId   int,
    @MemberId int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @OwnMemberId int, @FamilyId int, @IsHead bit = 0;
    SELECT TOP (1) @OwnMemberId = m.Id, @FamilyId = m.FamilyId, @IsHead = CASE WHEN f.HeadMemberId = m.Id THEN 1 ELSE 0 END
    FROM Parish.Member AS m
         INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId AND f.IsDeleted = 0
    WHERE m.UserId = @UserId AND m.ParishId = @ParishId AND m.IsDeleted = 0 AND m.IsArchived = 0;

    -- The members whose records the caller may see (F4): the caller, or the whole family for its head.
    DECLARE @Viewable TABLE (MemberId int PRIMARY KEY, FullName nvarchar(210) NOT NULL, RelationshipName nvarchar(50) NOT NULL, IsSelf bit NOT NULL);
    INSERT INTO @Viewable (MemberId, FullName, RelationshipName, IsSelf)
    SELECT m.Id, LTRIM(RTRIM(m.LastName + N', ' + m.FirstName)), r.Name, CAST(CASE WHEN m.Id = @OwnMemberId THEN 1 ELSE 0 END AS bit)
    FROM Parish.Member AS m
         INNER JOIN Parish.RelationshipType AS r ON r.Id = m.RelationshipTypeId
    WHERE @OwnMemberId IS NOT NULL AND m.FamilyId = @FamilyId AND m.IsDeleted = 0
      AND (m.Id = @OwnMemberId OR (@IsHead = 1 AND m.IsArchived = 0));

    IF @ActionId = 1
    BEGIN
        SELECT MemberId AS Id, FullName, RelationshipName, IsSelf FROM @Viewable ORDER BY CASE WHEN IsSelf = 1 THEN 0 ELSE 1 END, FullName, MemberId;
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        DELETE FROM @Viewable WHERE @MemberId IS NOT NULL AND MemberId <> @MemberId;

        SELECT x.Kind, x.EntryId, x.MemberId, v.FullName AS MemberName, x.SacramentDate, x.Code, x.Place, x.MinisterName, p.Name AS ParishName,
               x.BookNumber, x.BookPage, x.EntryNumber, x.SpouseName
        FROM (
            SELECT CAST(1 AS tinyint) AS Kind, b.Id AS EntryId, b.MemberId, b.BaptismDate AS SacramentDate, b.Code, b.Place, b.MinisterName, b.ParishId,
                   b.BookNumber, b.BookPage, b.EntryNumber, CAST(NULL AS nvarchar(250)) AS SpouseName
            FROM Parish.Baptism AS b INNER JOIN @Viewable AS v ON v.MemberId = b.MemberId WHERE b.IsDeleted = 0
            UNION ALL
            SELECT 2, e.Id, e.MemberId, e.EucharistDate, e.Code, e.Place, e.MinisterName, e.ParishId, e.BookNumber, e.BookPage, e.EntryNumber, NULL
            FROM Parish.Eucharist AS e INNER JOIN @Viewable AS v ON v.MemberId = e.MemberId WHERE e.IsDeleted = 0
            UNION ALL
            SELECT 3, c.Id, c.MemberId, c.ConfirmationDate, c.Code, c.Place, c.MinisterName, c.ParishId, c.BookNumber, c.BookPage, c.EntryNumber, NULL
            FROM Parish.Confirmation AS c INNER JOIN @Viewable AS v ON v.MemberId = c.MemberId WHERE c.IsDeleted = 0
            UNION ALL
            SELECT 4, mt.Id, mt.GroomMemberId, mt.MarriageDate, mt.Code, mt.Place, mt.MinisterName, mt.ParishId, mt.BookNumber, mt.BookPage, mt.EntryNumber,
                   LTRIM(RTRIM(mt.BrideLastName + N', ' + mt.BrideFirstName))
            FROM Parish.Matrimony AS mt INNER JOIN @Viewable AS v ON v.MemberId = mt.GroomMemberId WHERE mt.IsDeleted = 0
            UNION ALL
            SELECT 4, mt.Id, mt.BrideMemberId, mt.MarriageDate, mt.Code, mt.Place, mt.MinisterName, mt.ParishId, mt.BookNumber, mt.BookPage, mt.EntryNumber,
                   LTRIM(RTRIM(mt.GroomLastName + N', ' + mt.GroomFirstName))
            FROM Parish.Matrimony AS mt INNER JOIN @Viewable AS v ON v.MemberId = mt.BrideMemberId WHERE mt.IsDeleted = 0
            UNION ALL
            SELECT 5, fu.Id, fu.MemberId, fu.BurialDate, fu.Code, fu.Place, fu.MinisterName, fu.ParishId, fu.BookNumber, fu.BookPage, fu.EntryNumber, NULL
            FROM Parish.Funeral AS fu INNER JOIN @Viewable AS v ON v.MemberId = fu.MemberId WHERE fu.IsDeleted = 0
            UNION ALL
            SELECT 6, a.Id, a.MemberId, a.AnointingDate, a.Code, a.Place, a.MinisterName, a.ParishId, a.BookNumber, a.BookPage, a.EntryNumber, NULL
            FROM Parish.AnointingOfTheSick AS a INNER JOIN @Viewable AS v ON v.MemberId = a.MemberId WHERE a.IsDeleted = 0
        ) AS x
             INNER JOIN @Viewable AS v ON v.MemberId = x.MemberId
             INNER JOIN dbo.Parish AS p ON p.Id = x.ParishId
        ORDER BY x.SacramentDate, x.Kind, x.EntryId, x.MemberId;
        RETURN;
    END;

    THROW 50001, 'Unknown ActionId.', 1;
END
GO
