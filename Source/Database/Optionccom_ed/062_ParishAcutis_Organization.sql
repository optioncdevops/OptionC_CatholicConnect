-- The Organization features move from Donor (SuperAdmin) to ParishAcutis, the CHMS admin portal (owner decisions 2026-11-26). The data stays in optionccom_ed
-- (dbo.Organizations); ParishAcutis reaches it through its second connection ConnectionStrings:EdConnString (IEdDapperHandler). Step 2: the read part.
--   schema ParishAcutis   created here when missing: the first ParishAcutis object in optionccom_ed (rule 0.25: the objects of the owning service).
--   ParishAcutis.usp_Organization_Manage, @ActionId with the standard meanings of rule 0.25 (as Donor.usp_Organization_Manage and dbo.usp_Congregation_Manage):
--       5 = list (DefaultNumber.Five): one page, then TotalCount. Columns: OrganizationId, OrganizationName, City, State, IsDmsAccess, IsEventAccess, DmsStartDate,
--           DmsEndDate, ActiveDonorCount. @Search matches, anywhere and in any case, every column the grid shows (the Org ID, name, city, state, the Donor Access
--           and Event Access texts Yes / No, the dates as MM/DD/YYYY and the Active Donors count): the same rule as Donor.usp_Organization_Manage ActionId 5
--           (script 052). @SortBy 'id', 'endDate', anything else the name; the Org ID breaks ties. Wildcards of the typed text are escaped.
--       4 = get by id (DefaultNumber.Four): one row (OrganizationId, OrganizationName, Address, City, State, ZipCode, Country, PhoneNumber, Fax, Email, IsDmsAccess,
--           IsEventAccess, DmsStartDate, DmsEndDate), or no row for an unknown id. No logo column: the CHMS logo is its own (step 5), dbo.Organizations.Logo stays Donor's.
--       Any other @ActionId is raised with THROW 50001.
--   Step 3 adds, in a later script (CREATE OR ALTER), 1 create and 2 update (3 stays free: an organisation is not deleted, as in Donor) and 6 / 7 the access-rights list
--   and save, so the numbers match Donor.usp_Organization_Manage. Until then 1 to 3 answer THROW 50001. Donor.usp_Organization_Manage is not changed.
-- Active Donors is read per organisation from Donor.fn_OrganizationMember (members not deleted, account not deleted, Donor access, role Admin or Donor), as Donor does.
-- Cost (rule 0.28.4: not SARGable on purpose; it copies the owner's search-every-column request of Donor script 052 for this same list): the contains-match
-- and the expressions on columns cannot seek, and Active Donors is counted for every organisation. Measured 2026-11-26 on the development optionccom_ed (106
-- organisations, STATISTICS IO / TIME, ActionId 5, page 1 of 10, search none / 'Yes' / 'Dev'): about 55 ms elapsed, dbo.Organizations 5 logical reads,
-- dbo.UserDetails 871, Donor.Ref_DonorDetails 215, a worktable 1,397. The 100,000-row check is not applicable: the table holds one row per customer organisation.
-- ActionId 4 is a seek on the primary key.
-- Depends on: Donor.fn_OrganizationMember (script 009). Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_ed.

SET NOCOUNT ON;
GO

IF SCHEMA_ID(N'ParishAcutis') IS NULL
    EXEC (N'CREATE SCHEMA ParishAcutis AUTHORIZATION dbo;');
GO

CREATE OR ALTER PROCEDURE ParishAcutis.usp_Organization_Manage
    @ActionId       int,
    @OrganizationId int           = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         varchar(50)   = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Pattern nvarchar(210) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL
                                          ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;

    IF @ActionId = 5        -- list: one page, then the total count
    BEGIN
        DECLARE @Rows TABLE (OrganizationId int NOT NULL PRIMARY KEY, ActiveDonorCount int NOT NULL);

        -- The count is read once per organisation, so the search, the page and the total use the same value.
        INSERT INTO @Rows (OrganizationId, ActiveDonorCount)
        SELECT o.OrganizationId, c.ActiveDonorCount
        FROM dbo.Organizations AS o
        OUTER APPLY (SELECT COUNT(*) AS ActiveDonorCount
                     FROM Donor.fn_OrganizationMember(o.OrganizationId) AS m
                     WHERE m.IsDeleted = 0 AND m.IsAccountDeleted = 0 AND m.IsDMSAccess = 1 AND m.RoleId IN (2, 3)) AS c
        WHERE @Pattern IS NULL OR CAST(o.OrganizationId AS nvarchar(20)) LIKE @Pattern OR o.OrganizationName LIKE @Pattern
           OR o.OrgCity LIKE @Pattern OR o.OrgState LIKE @Pattern OR CAST(c.ActiveDonorCount AS nvarchar(20)) LIKE @Pattern
           OR CASE WHEN ISNULL(o.IsDMSAccess, 0) = 1 THEN N'Yes' ELSE N'No' END LIKE @Pattern
           OR CASE WHEN ISNULL(o.IsEMSAccess, 0) = 1 THEN N'Yes' ELSE N'No' END LIKE @Pattern
           OR CONVERT(nvarchar(10), o.DMSStartDate, 101) LIKE @Pattern OR CONVERT(nvarchar(10), o.DMSEndDate, 101) LIKE @Pattern
        OPTION (RECOMPILE);

        SELECT o.OrganizationId, o.OrganizationName, ISNULL(o.OrgCity, '') AS City, ISNULL(o.OrgState, '') AS State,
               CAST(ISNULL(o.IsDMSAccess, 0) AS bit) AS IsDmsAccess, CAST(ISNULL(o.IsEMSAccess, 0) AS bit) AS IsEventAccess,
               CAST(o.DMSStartDate AS datetime) AS DmsStartDate, CAST(o.DMSEndDate AS datetime) AS DmsEndDate, r.ActiveDonorCount
        FROM @Rows AS r
        INNER JOIN dbo.Organizations AS o ON o.OrganizationId = r.OrganizationId
        ORDER BY CASE WHEN @SortBy = 'id' AND @SortDescending = 0 THEN o.OrganizationId END ASC,
                 CASE WHEN @SortBy = 'id' AND @SortDescending = 1 THEN o.OrganizationId END DESC,
                 CASE WHEN @SortBy = 'endDate' AND @SortDescending = 0 THEN o.DMSEndDate END ASC,
                 CASE WHEN @SortBy = 'endDate' AND @SortDescending = 1 THEN o.DMSEndDate END DESC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('id', 'endDate') AND @SortDescending = 0 THEN o.OrganizationName END ASC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('id', 'endDate') AND @SortDescending = 1 THEN o.OrganizationName END DESC,
                 o.OrganizationId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount FROM @Rows;
    END
    ELSE IF @ActionId = 4   -- get by id
        SELECT o.OrganizationId, o.OrganizationName, ISNULL(o.OrgAddress, '') AS Address, ISNULL(o.OrgCity, '') AS City, ISNULL(o.OrgState, '') AS State,
               ISNULL(o.OrgPostalCode, '') AS ZipCode, ISNULL(o.OrgCountry, '') AS Country, ISNULL(o.OrgMainPhone, '') AS PhoneNumber,
               ISNULL(o.OrgFax, '') AS Fax, ISNULL(o.SchoolEMail, '') AS Email, CAST(ISNULL(o.IsDMSAccess, 0) AS bit) AS IsDmsAccess,
               CAST(ISNULL(o.IsEMSAccess, 0) AS bit) AS IsEventAccess, CAST(o.DMSStartDate AS datetime) AS DmsStartDate, CAST(o.DMSEndDate AS datetime) AS DmsEndDate
        FROM dbo.Organizations AS o
        WHERE o.OrganizationId = @OrganizationId;
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
