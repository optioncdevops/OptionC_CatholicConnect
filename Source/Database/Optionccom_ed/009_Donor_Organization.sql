-- Organisations (SuperAdmin), the look-up lists and the membership function of the Donor app (Donor phase 1, PHASE.md 2.1, items D-A.17,
-- D-A.39). Legacy re-specified (read with OBJECT_DEFINITION): dbo.GetOrganizations, dbo.SaveOrganizations, dbo.GetEcoSystemAccessRights,
-- dbo.GetSuperAdminDashboardDetails (organisation list part), Donor.GetDonorAddDetails, Donor.GetDonorProfile (result sets 4 and 5).
-- Not carried over (PHASE.md 1.1): the generated password returned and mailed, the decrypted existing password, OptionC organisations and the
-- OptionC look-up, EMS / VMS switches, MattMoney registration, the WHILE loop over CSV lists, READ UNCOMMITTED, the success answer for an
-- e-mail already used by another organisation.
--
-- Outcome codes (column Outcome, the Application enum DirectoryOutcome): 1 done, 2 not found, 3 e-mail used by another organisation,
-- 12 state or country not in the look-up lists. (4 to 11 are used by 010.)
--
-- Objects:
--   Donor.fn_OrganizationMember(@OrgId)  inline table function: one row per member of the organisation (the home row of dbo.UserDetails wins
--       over Donor.Ref_DonorDetails rows of the same user; among duplicate Ref rows the one not deleted, then the lowest Ref_DonorId; Ref rows
--       of unknown users are ignored). Columns: UserId, RoleId (NULL -> 0), IsDMSAccess, IsDeleted (the membership), IsAccountDeleted
--       (dbo.UserDetails.IsDeleted), IsDMSRoleChanged, MemberSince (home: JoinedDate else CreatedDate; Ref: JoinedOn else InvitedOn),
--       SignedInOn (home: JoinedDate; Ref: JoinedOn), Isaccepted, Issubscribed, IsHome, RefId (Ref_DonorId, 0 for the home row).
--   Donor.usp_Lookup_Get, @ActionId in ascending order with no gaps (bounded lists, returned whole, rule 0.28 item 2):
--       1 = states (DefaultNumber.One): dbo.States_Full with IsState = 1, by name (66 rows). Id = ID, Name = StateName, Code = StateAbbr.
--       2 = countries (DefaultNumber.Two): dbo.Countries with IsEnabled = 1, United States (ID 1) first, then by name (233 rows).
--       3 = relation types (DefaultNumber.Three): dbo.RelationTypes 101 Mother and 102 Father (the two the legacy page offers).
--   Donor.usp_Organization_Manage (SuperAdmin; @UserId = the signed-in user from the token, used for the audit columns), @ActionId ascending:
--       1 = create (DefaultNumber.One): refuses 12 for an unknown state abbreviation or country name, 3 when an organisation already has the
--           e-mail; else inserts the organisation (Dms_OrgId = its id, OrgKey 0, ExternalOrgId 0, IsOptionCSchool 0, EMS / VMS off) and its
--           first Admin: a new account "Admin Admin" with the e-mail and the typed password (dbo.usp_Password_Encrypt; DMSRoleId 2 and
--           IsDMSAccess 1 when DMS is on, else 0 / 0; JoinedDate now; SharedBy -1 = "EVD Super Admin"), or, when the e-mail already has an
--           account, a Donor.Ref_DonorDetails row with role 2 (only when DMS is on, legacy) and the account keeps its password. One transaction;
--           the e-mails are read with UPDLOCK, HOLDLOCK. Answer: Outcome, OrganizationId.
--       2 = update (DefaultNumber.Two): 2 when unknown, 12 as above; updates the organisation columns (not the e-mail); when DMS is on the
--           account with the organisation e-mail holds role 2 there (its home row when it is home, else a Ref row, inserted or restored;
--           legacy IsUpdate); a SuperAdmin home row is never changed. Answer: Outcome, OrganizationId.
--       3 = reserved, no action (organisations are never deleted, legacy); raises like an unknown ActionId.
--       4 = get (DefaultNumber.Four): every form field, HasLogo, and FileName (the stored logo, read by the logo download only).
--       5 = list (DefaultNumber.Five): every organisation, search = name prefix or the exact id, sort name (default) / id / endDate, page and
--           total count (second result set); ActiveDonorCount = members with access, not deleted, role 2 or 3 (legacy role <> 1), on the page only.
--       6 = access-rights list (DefaultNumber.Six): organisations whose licence has not ended (DMSEndDate >= today, legacy), same search, sort,
--           page and total count.
--       7 = save access rights (DefaultNumber.Seven): IsDMSAccess of every listed organisation whose licence has not ended (@AccessList,
--           Donor.OrganizationAccessList), one statement. Answer: Outcome 1, RowsAffected.
--       8 = set logo (DefaultNumber.Eight): 2 when unknown, else stores @Logo (a server-generated name) and answers PreviousFileName, which the
--           service deletes after the new file is saved.
--       Any other @ActionId is raised with THROW 50001.
-- Indexes relied on: the primary key of dbo.Organizations (104 rows), IX_Organizations_SchoolEMail (008), IX_UserDetails_Email (002),
-- IX_UserDetails_OrgId_LastName and IX_Ref_DonorDetails_OrgId_DonorId (008) for the member counts.
-- Plan check (2026-11-16, SET STATISTICS IO ON, real data: 104 organisations, 572 accounts, 562 Ref rows; the 100,000-row seed of rule 0.28
-- was not run for this script, PHASE.md 3 open): list (5, page of 10): Organizations 5 + 20 logical reads, the page table 22, UserDetails 117
-- (10 index seeks, one per page row, for ActiveDonorCount), Ref_DonorDetails 20 (10 seeks on IX_Ref_DonorDetails_OrgId_DonorId), count 2;
-- access-rights list (6, page of 10): Organizations 5 + 20, count 5.
-- Depends on: 001 (dbo.usp_Password_Encrypt), 008 (indexes, Donor.OrganizationAccessList). Safe to run more than once.
-- Run with sqlcmd -C -I -b -d optionccom_ed.

CREATE OR ALTER FUNCTION Donor.fn_OrganizationMember (@OrgId int)
RETURNS TABLE
AS
RETURN
(
    SELECT m.UserId, m.RoleId, m.IsDMSAccess, m.IsDeleted, m.IsAccountDeleted, m.IsDMSRoleChanged, m.MemberSince, m.SignedInOn,
           m.Isaccepted, m.Issubscribed, m.IsHome, m.RefId
    FROM
    (
        SELECT x.UserId, x.RoleId, x.IsDMSAccess, x.IsDeleted, x.IsAccountDeleted, x.IsDMSRoleChanged, x.MemberSince, x.SignedInOn,
               x.Isaccepted, x.Issubscribed, x.IsHome, x.RefId,
               ROW_NUMBER() OVER (PARTITION BY x.UserId ORDER BY x.IsHome DESC, x.IsDeleted, x.RefId) AS RowNo
        FROM
        (
            SELECT u.UserId, ISNULL(u.DMSRoleId, 0) AS RoleId, CAST(ISNULL(u.IsDMSAccess, 0) AS bit) AS IsDMSAccess,
                   CAST(ISNULL(u.IsDeleted, 0) AS bit) AS IsDeleted, CAST(ISNULL(u.IsDeleted, 0) AS bit) AS IsAccountDeleted,
                   CAST(ISNULL(u.IsDMSRoleChanged, 0) AS bit) AS IsDMSRoleChanged, ISNULL(u.JoinedDate, u.CreatedDate) AS MemberSince,
                   u.JoinedDate AS SignedInOn, 1 AS Isaccepted, CAST(ISNULL(u.Issubscribed, 1) AS bit) AS Issubscribed, CAST(1 AS bit) AS IsHome, 0 AS RefId
            FROM dbo.UserDetails AS u
            WHERE u.OrgId = @OrgId
            UNION ALL
            SELECT r.DonorId, ISNULL(r.DMSRoleId, 0), CAST(ISNULL(r.IsDMSAccess, 0) AS bit), CAST(ISNULL(r.IsDeleted, 0) AS bit),
                   CAST(ISNULL(u.IsDeleted, 0) AS bit), CAST(ISNULL(r.IsDMSRoleChanged, 0) AS bit), ISNULL(r.JoinedOn, r.InvitedOn),
                   r.JoinedOn, ISNULL(r.Isaccepted, 0), CAST(ISNULL(r.Issubscribed, 1) AS bit), CAST(0 AS bit), r.Ref_DonorId
            FROM Donor.Ref_DonorDetails AS r
            INNER JOIN dbo.UserDetails AS u ON u.UserId = r.DonorId AND u.OrgId <> @OrgId
            WHERE r.OrgId = @OrgId
        ) AS x
    ) AS m
    WHERE m.RowNo = 1
);
GO

CREATE OR ALTER PROCEDURE Donor.usp_Lookup_Get
    @ActionId int
AS
BEGIN
    SET NOCOUNT ON;

    IF @ActionId = 1        -- states
        SELECT s.ID AS Id, ISNULL(s.StateName, '') AS Name, ISNULL(s.StateAbbr, '') AS Code
        FROM dbo.States_Full AS s
        WHERE s.IsState = 1
        ORDER BY s.StateName, s.ID;
    ELSE IF @ActionId = 2   -- countries, United States first
        SELECT c.ID AS Id, c.Country AS Name, ISNULL(c.CountryCode, '') AS Code
        FROM dbo.Countries AS c
        WHERE c.IsEnabled = 1
        ORDER BY CASE WHEN c.ID = 1 THEN 0 ELSE 1 END, c.Country, c.ID;
    ELSE IF @ActionId = 3   -- relation types of family groups
        SELECT t.RelationId AS Id, t.RelationType AS Name, '' AS Code
        FROM dbo.RelationTypes AS t
        WHERE t.RelationId IN (101, 102)
        ORDER BY t.RelationId;
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Donor.usp_Organization_Manage
    @ActionId         int,
    @UserId           int          = NULL,
    @OrganizationId   int          = NULL,
    @OrganizationName varchar(250) = NULL,
    @Address          varchar(300) = NULL,
    @City             varchar(100) = NULL,
    @State            varchar(50)  = NULL,
    @ZipCode          varchar(20)  = NULL,
    @Country          varchar(50)  = NULL,
    @PhoneNumber      varchar(20)  = NULL,
    @Fax              varchar(20)  = NULL,
    @Email            varchar(50)  = NULL,
    @IsDMSAccess      bit          = NULL,
    @DMSStartDate     date         = NULL,
    @DMSEndDate       date         = NULL,
    @Password         nvarchar(50) = NULL,
    @Logo             varchar(100) = NULL,
    @AccessList       Donor.OrganizationAccessList READONLY,
    @PageNumber       int          = 1,
    @PageSize         int          = 10,
    @Search           varchar(100) = NULL,
    @SortBy           varchar(50)  = NULL,
    @SortDescending   bit          = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Today date = CAST(GETDATE() AS date);
    DECLARE @GivenPassword nvarchar(50);
    SET @GivenPassword = @Password;
    DECLARE @SearchId int = TRY_CAST(@Search AS int);
    DECLARE @Outcome int, @AccountId int, @AccountOrgId int, @AccountRoleId int, @RefId int, @PasswordEncrypted varbinary(512), @Previous varchar(100);

    IF @ActionId = 1        -- create
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF NOT EXISTS (SELECT 1 FROM dbo.States_Full AS s WHERE s.StateAbbr = @State AND s.IsState = 1)
               OR NOT EXISTS (SELECT 1 FROM dbo.Countries AS c WHERE c.Country = @Country AND c.IsEnabled = 1)
                SET @Outcome = 12;
            ELSE IF EXISTS (SELECT 1 FROM dbo.Organizations AS o WITH (UPDLOCK, HOLDLOCK) WHERE o.SchoolEMail = @Email)
                SET @Outcome = 3;
            ELSE
            BEGIN
                INSERT INTO dbo.Organizations (ExternalOrgId, OrgKey, DMSStartDate, DMSEndDate, IsDMSAccess, CreatedDate, LastUpdatedDate, OrganizationName,
                                               OrgAddress, OrgCity, OrgState, OrgPostalCode, OrgCountry, OrgMainPhone, OrgFax, SchoolEMail,
                                               IsVMSAccess, IsEMSAccess, IsOptionCSchool)
                VALUES (0, 0, @DMSStartDate, @DMSEndDate, @IsDMSAccess, @Today, @Today, @OrganizationName,
                        @Address, @City, @State, @ZipCode, @Country, @PhoneNumber, @Fax, @Email, 0, 0, 0);

                SET @OrganizationId = CAST(SCOPE_IDENTITY() AS int);
                UPDATE dbo.Organizations SET Dms_OrgId = @OrganizationId WHERE OrganizationId = @OrganizationId;

                SELECT TOP (1) @AccountId = u.UserId
                FROM dbo.UserDetails AS u WITH (UPDLOCK, HOLDLOCK)
                WHERE u.Email = @Email
                ORDER BY CASE WHEN u.IsDeleted = 1 THEN 1 ELSE 0 END, u.UserId;

                IF @AccountId IS NULL
                BEGIN
                    EXEC dbo.usp_Password_Encrypt @Password = @GivenPassword, @PasswordEncrypted = @PasswordEncrypted OUTPUT;

                    INSERT INTO dbo.UserDetails (OrgId, MasterUserId, FirstName, LastName, Email, PasswordEncrypted, CreatedDate, CreatedBy, SharedBy, SharedOn,
                                                 DMSRoleId, IsDMSAccess, JoinedDate, IsDeleted, IsLastInsertedRow, Issubscribed)
                    VALUES (@OrganizationId, 0, 'Admin', 'Admin', @Email, @PasswordEncrypted, GETDATE(), @UserId, -1, GETDATE(),
                            CASE WHEN @IsDMSAccess = 1 THEN 2 ELSE 0 END, @IsDMSAccess, GETDATE(), 0, 0, 1);
                END
                ELSE IF @IsDMSAccess = 1
                    INSERT INTO Donor.Ref_DonorDetails (DonorId, OrgId, InvitedBy, InvitedOn, IsDeleted, Createdby, IsLastInsertedRow, Isaccepted,
                                                        Issubscribed, JoinedOn, DMSRoleId, IsDMSAccess, IsOptionCUser, OptionCUserId, IsDMSRoleChanged)
                    VALUES (@AccountId, @OrganizationId, -1, GETDATE(), 0, @UserId, 0, 1, 1, GETDATE(), 2, 1, 0, 0, 0);

                SET @Outcome = 1;
            END

            COMMIT TRANSACTION;
            SELECT @Outcome AS Outcome, CASE WHEN @Outcome = 1 THEN @OrganizationId ELSE 0 END AS OrganizationId;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- update
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            DECLARE @OrganizationEmail varchar(50);
            SELECT @OrganizationEmail = o.SchoolEMail FROM dbo.Organizations AS o WITH (UPDLOCK, HOLDLOCK) WHERE o.OrganizationId = @OrganizationId;

            IF @@ROWCOUNT = 0
                SET @Outcome = 2;
            ELSE IF NOT EXISTS (SELECT 1 FROM dbo.States_Full AS s WHERE s.StateAbbr = @State AND s.IsState = 1)
                    OR NOT EXISTS (SELECT 1 FROM dbo.Countries AS c WHERE c.Country = @Country AND c.IsEnabled = 1)
                SET @Outcome = 12;
            ELSE
            BEGIN
                UPDATE dbo.Organizations
                SET OrganizationName = @OrganizationName, OrgAddress = @Address, OrgCity = @City, OrgState = @State, OrgPostalCode = @ZipCode,
                    OrgCountry = @Country, OrgMainPhone = @PhoneNumber, OrgFax = @Fax, IsDMSAccess = @IsDMSAccess, DMSStartDate = @DMSStartDate,
                    DMSEndDate = @DMSEndDate, LastUpdatedDate = @Today
                WHERE OrganizationId = @OrganizationId;

                IF @IsDMSAccess = 1 AND @OrganizationEmail IS NOT NULL AND @OrganizationEmail <> ''
                BEGIN
                    SELECT TOP (1) @AccountId = u.UserId, @AccountOrgId = u.OrgId, @AccountRoleId = ISNULL(u.DMSRoleId, 0)
                    FROM dbo.UserDetails AS u WITH (UPDLOCK, HOLDLOCK)
                    WHERE u.Email = @OrganizationEmail AND (u.IsDeleted = 0 OR u.IsDeleted IS NULL)
                    ORDER BY u.UserId;

                    IF @AccountId IS NOT NULL AND @AccountOrgId = @OrganizationId
                        UPDATE dbo.UserDetails SET DMSRoleId = 2, IsDMSAccess = 1, ModifiedDate = GETDATE()
                        WHERE UserId = @AccountId AND @AccountRoleId <> 1;
                    ELSE IF @AccountId IS NOT NULL
                    BEGIN
                        SELECT TOP (1) @RefId = r.Ref_DonorId
                        FROM Donor.Ref_DonorDetails AS r WITH (UPDLOCK, HOLDLOCK)
                        WHERE r.DonorId = @AccountId AND r.OrgId = @OrganizationId
                        ORDER BY CASE WHEN r.IsDeleted = 1 THEN 1 ELSE 0 END, r.Ref_DonorId;

                        IF @RefId IS NOT NULL
                            UPDATE Donor.Ref_DonorDetails SET DMSRoleId = 2, IsDMSAccess = 1, IsDeleted = 0 WHERE Ref_DonorId = @RefId;
                        ELSE
                            INSERT INTO Donor.Ref_DonorDetails (DonorId, OrgId, InvitedBy, InvitedOn, IsDeleted, Createdby, IsLastInsertedRow, Isaccepted,
                                                                Issubscribed, JoinedOn, DMSRoleId, IsDMSAccess, IsOptionCUser, OptionCUserId, IsDMSRoleChanged)
                            VALUES (@AccountId, @OrganizationId, -1, GETDATE(), 0, @UserId, 0, 1, 1, GETDATE(), 2, 1, 0, 0, 0);
                    END
                END

                SET @Outcome = 1;
            END

            COMMIT TRANSACTION;
            SELECT @Outcome AS Outcome, @OrganizationId AS OrganizationId;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 4   -- get
        SELECT o.OrganizationId, o.OrganizationName, ISNULL(o.OrgAddress, '') AS Address, ISNULL(o.OrgCity, '') AS City, ISNULL(o.OrgState, '') AS State,
               ISNULL(o.OrgPostalCode, '') AS ZipCode, ISNULL(o.OrgCountry, '') AS Country, ISNULL(o.OrgMainPhone, '') AS PhoneNumber,
               ISNULL(o.OrgFax, '') AS Fax, ISNULL(o.SchoolEMail, '') AS Email, CAST(ISNULL(o.IsDMSAccess, 0) AS bit) AS IsDmsAccess,
               CAST(o.DMSStartDate AS datetime) AS DmsStartDate, CAST(o.DMSEndDate AS datetime) AS DmsEndDate,
               CAST(CASE WHEN ISNULL(o.Logo, '') = '' THEN 0 ELSE 1 END AS bit) AS HasLogo, NULLIF(o.Logo, '') AS FileName
        FROM dbo.Organizations AS o
        WHERE o.OrganizationId = @OrganizationId;
    ELSE IF @ActionId IN (5, 6)   -- list (5) and access-rights list (6): one page, then the total count
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY(1, 1) NOT NULL PRIMARY KEY, OrganizationId int NOT NULL);

        -- INSERT ... SELECT ... ORDER BY numbers the identity in the ORDER BY order, so RowNo keeps the page order.
        INSERT INTO @Page (OrganizationId)
        SELECT o.OrganizationId
        FROM dbo.Organizations AS o
        WHERE (@ActionId = 5 OR o.DMSEndDate >= @Today)
          AND (@Search IS NULL OR o.OrganizationName LIKE @Search + '%' OR o.OrganizationId = @SearchId)
        ORDER BY CASE WHEN @SortBy = 'id' AND @SortDescending = 0 THEN o.OrganizationId END ASC,
                 CASE WHEN @SortBy = 'id' AND @SortDescending = 1 THEN o.OrganizationId END DESC,
                 CASE WHEN @SortBy = 'endDate' AND @SortDescending = 0 THEN o.DMSEndDate END ASC,
                 CASE WHEN @SortBy = 'endDate' AND @SortDescending = 1 THEN o.DMSEndDate END DESC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('id', 'endDate') AND @SortDescending = 0 THEN o.OrganizationName END ASC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('id', 'endDate') AND @SortDescending = 1 THEN o.OrganizationName END DESC,
                 o.OrganizationId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        IF @ActionId = 5
            SELECT o.OrganizationId, o.OrganizationName, ISNULL(o.OrgCity, '') AS City, ISNULL(o.OrgState, '') AS State,
                   CAST(ISNULL(o.IsDMSAccess, 0) AS bit) AS IsDmsAccess, CAST(o.DMSStartDate AS datetime) AS DmsStartDate,
                   CAST(o.DMSEndDate AS datetime) AS DmsEndDate, ISNULL(c.ActiveDonorCount, 0) AS ActiveDonorCount,
                   CAST(CASE WHEN ISNULL(o.Logo, '') = '' THEN 0 ELSE 1 END AS bit) AS HasLogo
            FROM @Page AS pg
            INNER JOIN dbo.Organizations AS o ON o.OrganizationId = pg.OrganizationId
            OUTER APPLY (SELECT COUNT(*) AS ActiveDonorCount
                         FROM Donor.fn_OrganizationMember(o.OrganizationId) AS m
                         WHERE m.IsDeleted = 0 AND m.IsAccountDeleted = 0 AND m.IsDMSAccess = 1 AND m.RoleId IN (2, 3)) AS c
            ORDER BY pg.RowNo;
        ELSE
            SELECT o.OrganizationId, o.OrganizationName, CAST(o.DMSStartDate AS datetime) AS DmsStartDate, CAST(o.DMSEndDate AS datetime) AS DmsEndDate,
                   CAST(ISNULL(o.IsDMSAccess, 0) AS bit) AS IsDmsAccess
            FROM @Page AS pg
            INNER JOIN dbo.Organizations AS o ON o.OrganizationId = pg.OrganizationId
            ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM dbo.Organizations AS o
        WHERE (@ActionId = 5 OR o.DMSEndDate >= @Today)
          AND (@Search IS NULL OR o.OrganizationName LIKE @Search + '%' OR o.OrganizationId = @SearchId)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 7   -- save access rights
    BEGIN
        UPDATE o
        SET o.IsDMSAccess = a.IsDMSAccess, o.LastUpdatedDate = @Today
        FROM dbo.Organizations AS o
        INNER JOIN @AccessList AS a ON a.OrganizationId = o.OrganizationId
        WHERE o.DMSEndDate >= @Today;

        SELECT 1 AS Outcome, @@ROWCOUNT AS RowsAffected;
    END
    ELSE IF @ActionId = 8   -- set logo
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @Previous = NULLIF(o.Logo, '') FROM dbo.Organizations AS o WITH (UPDLOCK, HOLDLOCK) WHERE o.OrganizationId = @OrganizationId;

            IF @@ROWCOUNT = 0
                SET @Outcome = 2;
            ELSE
            BEGIN
                UPDATE dbo.Organizations SET Logo = @Logo, LastUpdatedDate = @Today WHERE OrganizationId = @OrganizationId;
                SET @Outcome = 1;
            END

            COMMIT TRANSACTION;
            SELECT @Outcome AS Outcome, @OrganizationId AS OrganizationId, CASE WHEN @Outcome = 1 THEN @Previous END AS PreviousFileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
