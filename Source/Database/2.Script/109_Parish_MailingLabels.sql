-- The mailing labels of the Parish portal (Doc/Migration/ParishPortal/MAPPING.md row 13.12, phase 13 step E, decision P75: an Avery 5160 print page in the
-- browser, the five legacy label formats, one label per family for the family formats). Replaces the legacy [Parish].[FetchRolesForReport] (the role select) and
-- [Parish].[ParishMailingLabel] (the documented @TargetUsers never used, one family label per member, "To the Smith" + "Family" without a space, the address
-- line of the member with the city, the state id (not its name) and the zip of the family, no sort), whose rows the anonymous GeneralReportController rendered
-- as an RDLC PDF written to a public folder under a guessable name and never deleted.
--
-- Parish.usp_Report_MailingLabel (a distinct job, no @ActionId): @ParishId is the token's; @Target 1 families, 2 members, 3 staff, 4 clergy (the pastor and the
--   parish clergy), 5 religious men, 6 religious women; @Format 1 "To the {Family} Family" with the address, 2 "{First} {Last}" with the address, 3 "{First}
--   {Last}" only, 4 "To the {Family} Family" only, 5 "{Family}" only; @MaxRows the most labels the caller accepts (the procedure answers at most @MaxRows + 1,
--   so the service can refuse a larger set without reading it all). One result set: Id, AddressTo, AddressLine1, AddressLine2, CityLine ("City, State Zip"),
--   CountryName (only when the country is not the parish's), sorted by the name.
--   The families are the live active ones; the members the live, active, not archived ones of a live family; the staff the live, not archived ones; the
--   religious people the live ones of the parish. A family format (1, 4, 5) gives one label per family: for the members the families with an active member; it
--   is answered for the families and the members only (the API refuses it for the other targets, the procedure answers no row). A person format (2, 3) for the
--   families names the head of the family (the family when it has no live head).
--   The address is the mailing address when one is recorded and is not marked as the same as the physical address, else the physical address: the family's
--   for the families and the members, the user profile's (Parish.UserProfile) for the staff and the clergy, the religious person's own.
-- Depends on: 002_dbo_Reference.sql, 013_dbo_Parish.sql, 060_Parish_UserProfile.sql, 065_Parish_Family.sql, 066_Parish_Member.sql, 070_Parish_Staff.sql,
--   072_dbo_ReligiousPerson.sql. Safe to run more than once. Run with sqlcmd -I.
-- Indexes relied on (no new index): the parish indexes of Parish.Family, Parish.Member, Parish.Staff and dbo.ReligiousPerson, PK_UserProfile, PK_State,
--   PK_Country.
-- Row checks (2026-11-16, check_109 on the development database, rolled back): the families with the physical address and the state name, a mailing address
--   abroad with its country, an inactive and a deleted family left out, the head's name for a person format, names only for format 5; the members with the
--   family address (an inactive member left out) and one label per family for format 4; the staff name only; the pastor with the profile's mailing address;
--   religious men and women; a family format for the staff, an unknown format and another parish answer no row; @MaxRows 1 answers two rows.
-- Plan check (2026-11-16, development database, 20,000 families with 40,000 members inserted and rolled back): the families 536 reads of Parish.Family, 320 ms;
--   the members 397 + 79 ms (the first 3,001 in name order); the families with an active member 359 ms. The labels stop at @MaxRows + 1, so a large parish
--   costs no more.

CREATE OR ALTER PROCEDURE Parish.usp_Report_MailingLabel
    @ParishId int,
    @Target   tinyint,
    @Format   tinyint,
    @MaxRows  int = 3000
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Top int = @MaxRows + 1;
    DECLARE @WithAddress bit = CASE WHEN @Format IN (1, 2) THEN 1 ELSE 0 END;
    DECLARE @FamilyFormat bit = CASE WHEN @Format IN (1, 4, 5) THEN 1 ELSE 0 END;
    DECLARE @ParishCountryId int = (SELECT p.CountryId FROM dbo.Parish AS p WHERE p.Id = @ParishId AND p.IsDeleted = 0);
    DECLARE @Labels TABLE
    (
        RowNo        int IDENTITY (1, 1) PRIMARY KEY,
        Id           int            NOT NULL,
        AddressTo    nvarchar(300)  NOT NULL,
        SortName     nvarchar(250)  NOT NULL,
        AddressLine1 nvarchar(150)  NULL,
        AddressLine2 nvarchar(150)  NULL,
        City         nvarchar(100)  NULL,
        StateId      int            NULL,
        ZipCode      nvarchar(20)   NULL,
        CountryId    int            NULL
    );

    IF @Format NOT BETWEEN 1 AND 5 OR @Target NOT BETWEEN 1 AND 6 OR @ParishCountryId IS NULL OR (@FamilyFormat = 1 AND @Target > 2)
    BEGIN
        SELECT CAST(NULL AS int) AS Id, CAST(NULL AS nvarchar(300)) AS AddressTo, CAST(NULL AS nvarchar(150)) AS AddressLine1, CAST(NULL AS nvarchar(150)) AS AddressLine2,
               CAST(NULL AS nvarchar(300)) AS CityLine, CAST(NULL AS nvarchar(60)) AS CountryName
        WHERE 1 = 0;
        RETURN;
    END

    IF @FamilyFormat = 1 OR @Target = 1
    BEGIN
        -- One label per family: every live active family, or for the members those with an active member.
        INSERT INTO @Labels (Id, AddressTo, SortName, AddressLine1, AddressLine2, City, StateId, ZipCode, CountryId)
        SELECT TOP (@Top) f.Id,
               CASE @Format WHEN 5 THEN f.Name
                            WHEN 1 THEN N'To the ' + f.Name + N' Family'
                            WHEN 4 THEN N'To the ' + f.Name + N' Family'
                            ELSE ISNULL(h.FirstName + N' ' + h.LastName, N'To the ' + f.Name + N' Family') END,
               f.Name,
               a.AddressLine1, a.AddressLine2, a.City, a.StateId, a.ZipCode, a.CountryId
        FROM Parish.Family AS f
             LEFT JOIN Parish.Member AS h ON h.Id = f.HeadMemberId AND h.IsDeleted = 0
             CROSS APPLY (SELECT CASE WHEN f.IsMailingSameAsPhysical = 0 AND f.MailingAddressLine1 IS NOT NULL THEN 1 ELSE 0 END AS UseMailing) AS u
             CROSS APPLY (SELECT CASE WHEN u.UseMailing = 1 THEN f.MailingAddressLine1 ELSE f.AddressLine1 END AS AddressLine1,
                                 CASE WHEN u.UseMailing = 1 THEN f.MailingAddressLine2 ELSE f.AddressLine2 END AS AddressLine2,
                                 CASE WHEN u.UseMailing = 1 THEN f.MailingCity ELSE f.City END AS City,
                                 CASE WHEN u.UseMailing = 1 THEN f.MailingStateId ELSE f.StateId END AS StateId,
                                 CASE WHEN u.UseMailing = 1 THEN f.MailingZipCode ELSE f.ZipCode END AS ZipCode,
                                 CASE WHEN u.UseMailing = 1 THEN f.MailingCountryId ELSE f.CountryId END AS CountryId) AS a
        WHERE f.ParishId = @ParishId AND f.IsDeleted = 0 AND f.IsActive = 1
          AND (@Target = 1 OR EXISTS (SELECT 1 FROM Parish.Member AS m WHERE m.FamilyId = f.Id AND m.IsDeleted = 0 AND m.IsArchived = 0 AND m.IsActive = 1))
        ORDER BY f.Name, f.Id
        OPTION (RECOMPILE);
    END
    ELSE IF @Target = 2
    BEGIN
        INSERT INTO @Labels (Id, AddressTo, SortName, AddressLine1, AddressLine2, City, StateId, ZipCode, CountryId)
        SELECT TOP (@Top) m.Id, m.FirstName + N' ' + m.LastName, m.LastName + N', ' + m.FirstName,
               a.AddressLine1, a.AddressLine2, a.City, a.StateId, a.ZipCode, a.CountryId
        FROM Parish.Member AS m
             INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId AND f.IsDeleted = 0
             CROSS APPLY (SELECT CASE WHEN f.IsMailingSameAsPhysical = 0 AND f.MailingAddressLine1 IS NOT NULL THEN 1 ELSE 0 END AS UseMailing) AS u
             CROSS APPLY (SELECT CASE WHEN u.UseMailing = 1 THEN f.MailingAddressLine1 ELSE f.AddressLine1 END AS AddressLine1,
                                 CASE WHEN u.UseMailing = 1 THEN f.MailingAddressLine2 ELSE f.AddressLine2 END AS AddressLine2,
                                 CASE WHEN u.UseMailing = 1 THEN f.MailingCity ELSE f.City END AS City,
                                 CASE WHEN u.UseMailing = 1 THEN f.MailingStateId ELSE f.StateId END AS StateId,
                                 CASE WHEN u.UseMailing = 1 THEN f.MailingZipCode ELSE f.ZipCode END AS ZipCode,
                                 CASE WHEN u.UseMailing = 1 THEN f.MailingCountryId ELSE f.CountryId END AS CountryId) AS a
        WHERE m.ParishId = @ParishId AND m.IsDeleted = 0 AND m.IsArchived = 0 AND m.IsActive = 1
        ORDER BY m.LastName, m.FirstName, m.Id
        OPTION (RECOMPILE);
    END
    ELSE IF @Target IN (3, 4)
    BEGIN
        DECLARE @Users TABLE (UserId int NOT NULL PRIMARY KEY);
        IF @Target = 3
            INSERT INTO @Users (UserId)
            SELECT s.UserId FROM Parish.Staff AS s WHERE s.ParishId = @ParishId AND s.IsDeleted = 0 AND s.IsArchived = 0;
        ELSE
        BEGIN
            INSERT INTO @Users (UserId)
            SELECT p.PastorId FROM dbo.Parish AS p WHERE p.Id = @ParishId AND p.PastorId IS NOT NULL;
            INSERT INTO @Users (UserId)
            SELECT DISTINCT pc.UserId FROM dbo.ParishClergy AS pc
            WHERE pc.ParishId = @ParishId AND NOT EXISTS (SELECT 1 FROM @Users AS x WHERE x.UserId = pc.UserId);
        END

        INSERT INTO @Labels (Id, AddressTo, SortName, AddressLine1, AddressLine2, City, StateId, ZipCode, CountryId)
        SELECT TOP (@Top) ud.Id, LTRIM(RTRIM(ud.FirstName + N' ' + ISNULL(ud.LastName, N''))), ISNULL(ud.LastName, N'') + N', ' + ud.FirstName,
               a.AddressLine1, a.AddressLine2, a.City, a.StateId, a.ZipCode, a.CountryId
        FROM @Users AS x
             INNER JOIN dbo.UserDetails AS ud ON ud.Id = x.UserId AND ud.IsDeleted = 0
             LEFT JOIN Parish.UserProfile AS up ON up.UserId = ud.Id
             OUTER APPLY (SELECT CASE WHEN up.MailingAddressLine1 IS NOT NULL THEN 1 ELSE 0 END AS UseMailing) AS u
             OUTER APPLY (SELECT CASE WHEN u.UseMailing = 1 THEN up.MailingAddressLine1 ELSE up.PhysicalAddressLine1 END AS AddressLine1,
                                 CASE WHEN u.UseMailing = 1 THEN up.MailingAddressLine2 ELSE up.PhysicalAddressLine2 END AS AddressLine2,
                                 CASE WHEN u.UseMailing = 1 THEN up.MailingCity ELSE up.PhysicalCity END AS City,
                                 CASE WHEN u.UseMailing = 1 THEN up.MailingStateId ELSE up.PhysicalStateId END AS StateId,
                                 CASE WHEN u.UseMailing = 1 THEN up.MailingZipCode ELSE up.PhysicalZipCode END AS ZipCode,
                                 CASE WHEN u.UseMailing = 1 THEN up.MailingCountryId ELSE up.PhysicalCountryId END AS CountryId) AS a
        ORDER BY ud.LastName, ud.FirstName, ud.Id;
    END
    ELSE
    BEGIN
        DECLARE @ReligiousRoleId int = CASE WHEN @Target = 5 THEN 8 ELSE 9 END;

        INSERT INTO @Labels (Id, AddressTo, SortName, AddressLine1, AddressLine2, City, StateId, ZipCode, CountryId)
        SELECT TOP (@Top) r.Id, r.FirstName + N' ' + r.LastName, r.LastName + N', ' + r.FirstName,
               a.AddressLine1, a.AddressLine2, a.City, a.StateId, a.ZipCode, a.CountryId
        FROM dbo.ReligiousPerson AS r
             CROSS APPLY (SELECT CASE WHEN r.IsMailingSameAsPhysical = 0 AND r.MailingAddressLine1 IS NOT NULL THEN 1 ELSE 0 END AS UseMailing) AS u
             CROSS APPLY (SELECT CASE WHEN u.UseMailing = 1 THEN r.MailingAddressLine1 ELSE r.AddressLine1 END AS AddressLine1,
                                 CASE WHEN u.UseMailing = 1 THEN r.MailingAddressLine2 ELSE r.AddressLine2 END AS AddressLine2,
                                 CASE WHEN u.UseMailing = 1 THEN r.MailingCity ELSE r.City END AS City,
                                 CASE WHEN u.UseMailing = 1 THEN r.MailingStateId ELSE r.StateId END AS StateId,
                                 CASE WHEN u.UseMailing = 1 THEN r.MailingZipCode ELSE r.ZipCode END AS ZipCode,
                                 CASE WHEN u.UseMailing = 1 THEN r.MailingCountryId ELSE r.CountryId END AS CountryId) AS a
        WHERE r.ParishId = @ParishId AND r.RoleId = @ReligiousRoleId AND r.IsDeleted = 0
        ORDER BY r.LastName, r.FirstName, r.Id
        OPTION (RECOMPILE);
    END

    SELECT l.Id, l.AddressTo,
           CASE WHEN @WithAddress = 1 THEN l.AddressLine1 END AS AddressLine1,
           CASE WHEN @WithAddress = 1 THEN l.AddressLine2 END AS AddressLine2,
           CASE WHEN @WithAddress = 1 THEN NULLIF(CONCAT_WS(N', ', NULLIF(l.City, N''), NULLIF(CONCAT_WS(N' ', s.Name, NULLIF(l.ZipCode, N'')), N'')), N'') END AS CityLine,
           CASE WHEN @WithAddress = 1 AND l.CountryId <> @ParishCountryId THEN c.Name END AS CountryName
    FROM @Labels AS l
         LEFT JOIN dbo.State AS s ON s.Id = l.StateId
         LEFT JOIN dbo.Country AS c ON c.Id = l.CountryId
    ORDER BY l.RowNo;
END
GO
