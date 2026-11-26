-- ParishAcutis phase 11 step 3 (the Organization features move from the Donor SuperAdmin to the Acutis portal, owner decisions 2026-11-26): add, edit and the access
-- rights of the organisations, in optionccom_ed, reached by ParishAcutis through ConnectionStrings:EdConnString (IEdDapperHandler).
--   ParishAcutis.OrganizationAccessRightList  table type (OrganizationId int, IsDMSAccess bit, IsEMSAccess bit; primary key OrganizationId), the @AccessList of ActionId 7
--                                             (the same shape as Donor.OrganizationAccessRightList of script 033; its own type, so Donor's can go at the clean-up).
--   ParishAcutis.usp_Organization_Manage version 2 (text of 062 for ActionId 4 and 5, unchanged), with the ActionId numbers of Donor.usp_Organization_Manage for 1 to 7
--   (8 differs: here the form options; Donor's 8 is "set logo", so the CHMS logo of step 4 takes the next free number):
--       1 = create (DefaultNumber.One): the organisation and its first Admin account, the same rules as Donor ActionId 1 (scripts 009, 033, 052): outcome 12 when the state
--           (dbo.States_Full.StateAbbr, IsState = 1) or the country (dbo.Countries.Country, IsEnabled = 1) is unknown, 3 when an organisation already has the e-mail
--           (dbo.Organizations.SchoolEMail), else 1 with the new OrganizationId. No account has the e-mail: a new dbo.UserDetails row 'Admin' 'Admin' of the organisation, the
--           typed password encrypted by dbo.usp_Password_Encrypt (never returned), Donor role 2 / Event role 2 when that access is on. An account has the e-mail: a Donor
--           membership (Donor.Ref_DonorDetails, role 2) when Donor access is on and an Event Manager row (dbo.Ref_EventManagerDetails, role 2) when Event access is on.
--           CreatedBy / Createdby of those rows = @UserId, the signed-in Acutis user (ParishAcutis.UserDetails.Id of optionccom_parish: another numbering than
--           dbo.UserDetails; nothing reads the column back). SharedBy / InvitedBy = -1 as the legacy "EDV Super Admin".
--       2 = update (DefaultNumber.Two): the same rules as Donor ActionId 2: outcome 2 for an unknown organisation, 12 for an unknown state or country, else 1; Donor access on
--           makes the account with the organisation e-mail its Admin (home account or membership); Event access switched on makes its Admin accounts Event Managers. The
--           e-mail and the password are not changed here.
--       3 = not used (an organisation is never deleted, as in Donor): THROW 50001.
--       4 = get by id, 5 = list: unchanged from 062.
--       6 = access-rights list (DefaultNumber.Six): the organisations whose Donor licence has not ended (DMSEndDate >= today), one page, then TotalCount, as Donor ActionId 6
--           (script 052): search on the Org ID, the name, the Yes / No texts and the dates (MM/DD/YYYY); sort 'id', 'endDate', else the name; the Org ID breaks ties.
--       7 = save access rights (DefaultNumber.Seven): @AccessList; only organisations whose licence has not ended change; Event access switched on makes their Admin accounts
--           Event Managers (nothing is cleared when it goes off). Outcome 1 and RowsAffected.
--       8 = form options (DefaultNumber.Eight): result 1 the states (StateAbbr as Code, StateName), result 2 the enabled countries (United States first), as Donor.usp_Lookup_Get
--           ActionId 1 and 2.
--       Any other @ActionId is raised with THROW 50001.
-- Every write runs in one transaction (SET XACT_ABORT ON, TRY / CATCH, ROLLBACK, THROW). Donor.usp_Organization_Manage is not changed.
-- Cost: as 062 for 4 and 5; 6 is the same kind of list over dbo.Organizations (106 rows on the development copy) without the Active Donors count; 1, 2 and 7 touch one
-- organisation (or the page of rows the screen sends, at most 100) by primary key and dbo.UserDetails by IX_UserDetails_Email (script 002).
-- Depends on: 062, Donor.fn_OrganizationMember (009), dbo.usp_Password_Encrypt (001). Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_ed.

SET NOCOUNT ON;
GO

IF TYPE_ID(N'ParishAcutis.OrganizationAccessRightList') IS NULL
    CREATE TYPE ParishAcutis.OrganizationAccessRightList AS TABLE (OrganizationId int NOT NULL PRIMARY KEY, IsDMSAccess bit NOT NULL, IsEMSAccess bit NOT NULL);
GO

CREATE OR ALTER PROCEDURE ParishAcutis.usp_Organization_Manage
    @ActionId         int,
    @UserId           int           = NULL,
    @OrganizationId   int           = NULL,
    @OrganizationName varchar(250)  = NULL,
    @Address          varchar(300)  = NULL,
    @City             varchar(100)  = NULL,
    @State            varchar(50)   = NULL,
    @ZipCode          varchar(20)   = NULL,
    @Country          varchar(50)   = NULL,
    @PhoneNumber      varchar(20)   = NULL,
    @Fax              varchar(20)   = NULL,
    @Email            varchar(50)   = NULL,
    @IsDMSAccess      bit           = NULL,
    @IsEMSAccess      bit           = NULL,
    @DMSStartDate     date          = NULL,
    @DMSEndDate       date          = NULL,
    @Password         nvarchar(50)  = NULL,
    @AccessList       ParishAcutis.OrganizationAccessRightList READONLY,
    @PageNumber       int           = 1,
    @PageSize         int           = 10,
    @Search           nvarchar(100) = NULL,
    @SortBy           varchar(50)   = NULL,
    @SortDescending   bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Pattern nvarchar(210) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL
                                          ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    DECLARE @Today date = CAST(GETDATE() AS date);
    DECLARE @IsEventAccess bit = ISNULL(@IsEMSAccess, 0), @PreviousEventAccess bit, @EmsAccountId int, @RowsAffected int;
    DECLARE @Outcome int, @AccountId int, @AccountOrgId int, @AccountRoleId int, @RefId int, @PasswordEncrypted varbinary(512), @OrganizationEmail varchar(50);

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
                        @Address, @City, @State, @ZipCode, @Country, @PhoneNumber, @Fax, @Email, 0, @IsEventAccess, 0);

                SET @OrganizationId = CAST(SCOPE_IDENTITY() AS int);
                UPDATE dbo.Organizations SET Dms_OrgId = @OrganizationId WHERE OrganizationId = @OrganizationId;

                SELECT TOP (1) @AccountId = u.UserId
                FROM dbo.UserDetails AS u WITH (UPDLOCK, HOLDLOCK)
                WHERE u.Email = @Email
                ORDER BY CASE WHEN u.IsDeleted = 1 THEN 1 ELSE 0 END, u.UserId;

                IF @AccountId IS NULL
                BEGIN
                    EXEC dbo.usp_Password_Encrypt @Password = @Password, @PasswordEncrypted = @PasswordEncrypted OUTPUT;

                    INSERT INTO dbo.UserDetails (OrgId, MasterUserId, FirstName, LastName, Email, PasswordEncrypted, CreatedDate, CreatedBy, SharedBy, SharedOn,
                                                 DMSRoleId, IsDMSAccess, IsEMSAccess, EMSRoleId, JoinedDate, IsDeleted, IsLastInsertedRow, Issubscribed)
                    VALUES (@OrganizationId, 0, 'Admin', 'Admin', @Email, @PasswordEncrypted, GETDATE(), @UserId, -1, GETDATE(),
                            CASE WHEN @IsDMSAccess = 1 THEN 2 ELSE 0 END, @IsDMSAccess, @IsEventAccess, CASE WHEN @IsEventAccess = 1 THEN 2 ELSE 0 END, GETDATE(), 0, 0, 1);
                END
                ELSE IF @IsDMSAccess = 1
                    INSERT INTO Donor.Ref_DonorDetails (DonorId, OrgId, InvitedBy, InvitedOn, IsDeleted, Createdby, IsLastInsertedRow, Isaccepted,
                                                        Issubscribed, JoinedOn, DMSRoleId, IsDMSAccess, IsOptionCUser, OptionCUserId, IsDMSRoleChanged)
                    VALUES (@AccountId, @OrganizationId, -1, GETDATE(), 0, @UserId, 0, 1, 1, GETDATE(), 2, 1, 0, 0, 0);

                IF @AccountId IS NOT NULL AND @IsEventAccess = 1
                    INSERT INTO dbo.Ref_EventManagerDetails (UserId, OrgId, IsEMSAccess, EMSRoleId) VALUES (@AccountId, @OrganizationId, 1, 2);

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

            SELECT @OrganizationEmail = o.SchoolEMail, @PreviousEventAccess = ISNULL(o.IsEMSAccess, 0)
            FROM dbo.Organizations AS o WITH (UPDLOCK, HOLDLOCK) WHERE o.OrganizationId = @OrganizationId;

            IF @@ROWCOUNT = 0
                SET @Outcome = 2;
            ELSE IF NOT EXISTS (SELECT 1 FROM dbo.States_Full AS s WHERE s.StateAbbr = @State AND s.IsState = 1)
                    OR NOT EXISTS (SELECT 1 FROM dbo.Countries AS c WHERE c.Country = @Country AND c.IsEnabled = 1)
                SET @Outcome = 12;
            ELSE
            BEGIN
                UPDATE dbo.Organizations
                SET OrganizationName = @OrganizationName, OrgAddress = @Address, OrgCity = @City, OrgState = @State, OrgPostalCode = @ZipCode,
                    OrgCountry = @Country, OrgMainPhone = @PhoneNumber, OrgFax = @Fax, IsDMSAccess = @IsDMSAccess, IsEMSAccess = @IsEventAccess, DMSStartDate = @DMSStartDate,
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

                IF @IsEventAccess = 1 AND @PreviousEventAccess = 0
                BEGIN
                    -- Event Access switched ON: the Admin accounts of the organisation become Event Managers (the legacy rule); nothing is cleared when it goes off.
                    UPDATE dbo.UserDetails SET IsEMSAccess = 1, EMSRoleId = 2, ModifiedDate = GETDATE()
                    WHERE OrgId = @OrganizationId AND DMSRoleId = 2 AND ISNULL(IsDeleted, 0) = 0 AND (ISNULL(IsEMSAccess, 0) = 0 OR ISNULL(EMSRoleId, 0) <> 2);

                    SELECT TOP (1) @EmsAccountId = u.UserId
                    FROM dbo.UserDetails AS u
                    WHERE u.Email = @OrganizationEmail AND u.OrgId <> @OrganizationId AND ISNULL(u.IsDeleted, 0) = 0
                    ORDER BY u.UserId;

                    IF @EmsAccountId IS NOT NULL
                    BEGIN
                        UPDATE dbo.Ref_EventManagerDetails SET IsEMSAccess = 1, EMSRoleId = 2 WHERE UserId = @EmsAccountId AND OrgId = @OrganizationId;

                        IF @@ROWCOUNT = 0
                            INSERT INTO dbo.Ref_EventManagerDetails (UserId, OrgId, IsEMSAccess, EMSRoleId) VALUES (@EmsAccountId, @OrganizationId, 1, 2);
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
    ELSE IF @ActionId = 4   -- get by id
        SELECT o.OrganizationId, o.OrganizationName, ISNULL(o.OrgAddress, '') AS Address, ISNULL(o.OrgCity, '') AS City, ISNULL(o.OrgState, '') AS State,
               ISNULL(o.OrgPostalCode, '') AS ZipCode, ISNULL(o.OrgCountry, '') AS Country, ISNULL(o.OrgMainPhone, '') AS PhoneNumber,
               ISNULL(o.OrgFax, '') AS Fax, ISNULL(o.SchoolEMail, '') AS Email, CAST(ISNULL(o.IsDMSAccess, 0) AS bit) AS IsDmsAccess,
               CAST(ISNULL(o.IsEMSAccess, 0) AS bit) AS IsEventAccess, CAST(o.DMSStartDate AS datetime) AS DmsStartDate, CAST(o.DMSEndDate AS datetime) AS DmsEndDate
        FROM dbo.Organizations AS o
        WHERE o.OrganizationId = @OrganizationId;
    ELSE IF @ActionId = 5   -- list: one page, then the total count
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
    ELSE IF @ActionId = 6   -- access-rights list: the organisations whose licence has not ended, one page, then the total count
    BEGIN
        DECLARE @Access TABLE (OrganizationId int NOT NULL PRIMARY KEY);

        INSERT INTO @Access (OrganizationId)
        SELECT o.OrganizationId
        FROM dbo.Organizations AS o
        WHERE o.DMSEndDate >= @Today
          AND (@Pattern IS NULL OR CAST(o.OrganizationId AS nvarchar(20)) LIKE @Pattern OR o.OrganizationName LIKE @Pattern
               OR CASE WHEN ISNULL(o.IsDMSAccess, 0) = 1 THEN N'Yes' ELSE N'No' END LIKE @Pattern
               OR CASE WHEN ISNULL(o.IsEMSAccess, 0) = 1 THEN N'Yes' ELSE N'No' END LIKE @Pattern
               OR CONVERT(nvarchar(10), o.DMSStartDate, 101) LIKE @Pattern OR CONVERT(nvarchar(10), o.DMSEndDate, 101) LIKE @Pattern)
        OPTION (RECOMPILE);

        SELECT o.OrganizationId, o.OrganizationName, CAST(o.DMSStartDate AS datetime) AS DmsStartDate, CAST(o.DMSEndDate AS datetime) AS DmsEndDate,
               CAST(ISNULL(o.IsDMSAccess, 0) AS bit) AS IsDmsAccess, CAST(ISNULL(o.IsEMSAccess, 0) AS bit) AS IsEventAccess
        FROM @Access AS a
        INNER JOIN dbo.Organizations AS o ON o.OrganizationId = a.OrganizationId
        ORDER BY CASE WHEN @SortBy = 'id' AND @SortDescending = 0 THEN o.OrganizationId END ASC,
                 CASE WHEN @SortBy = 'id' AND @SortDescending = 1 THEN o.OrganizationId END DESC,
                 CASE WHEN @SortBy = 'endDate' AND @SortDescending = 0 THEN o.DMSEndDate END ASC,
                 CASE WHEN @SortBy = 'endDate' AND @SortDescending = 1 THEN o.DMSEndDate END DESC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('id', 'endDate') AND @SortDescending = 0 THEN o.OrganizationName END ASC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('id', 'endDate') AND @SortDescending = 1 THEN o.OrganizationName END DESC,
                 o.OrganizationId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount FROM @Access;
    END
    ELSE IF @ActionId = 7   -- save access rights
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            DECLARE @Changed TABLE (OrganizationId int NOT NULL PRIMARY KEY, WasEventAccess bit NOT NULL, IsEventAccess bit NOT NULL);

            UPDATE o
            SET o.IsDMSAccess = a.IsDMSAccess, o.IsEMSAccess = a.IsEMSAccess, o.LastUpdatedDate = @Today
            OUTPUT inserted.OrganizationId, ISNULL(deleted.IsEMSAccess, 0), inserted.IsEMSAccess INTO @Changed (OrganizationId, WasEventAccess, IsEventAccess)
            FROM dbo.Organizations AS o
            INNER JOIN @AccessList AS a ON a.OrganizationId = o.OrganizationId
            WHERE o.DMSEndDate >= @Today;

            SET @RowsAffected = @@ROWCOUNT;

            -- Event Access switched ON for an organisation: its Admin accounts become Event Managers (as in action 2); nothing is cleared when it goes off.
            UPDATE u
            SET u.IsEMSAccess = 1, u.EMSRoleId = 2, u.ModifiedDate = GETDATE()
            FROM dbo.UserDetails AS u
            INNER JOIN @Changed AS c ON c.OrganizationId = u.OrgId AND c.WasEventAccess = 0 AND c.IsEventAccess = 1
            WHERE u.DMSRoleId = 2 AND ISNULL(u.IsDeleted, 0) = 0 AND (ISNULL(u.IsEMSAccess, 0) = 0 OR ISNULL(u.EMSRoleId, 0) <> 2);

            COMMIT TRANSACTION;
            SELECT 1 AS Outcome, @RowsAffected AS RowsAffected;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 8   -- form options: the states, then the countries (United States first)
    BEGIN
        SELECT s.ID AS Id, ISNULL(s.StateName, '') AS Name, ISNULL(s.StateAbbr, '') AS Code
        FROM dbo.States_Full AS s
        WHERE s.IsState = 1
        ORDER BY s.StateName, s.ID;

        SELECT c.ID AS Id, c.Country AS Name, ISNULL(c.CountryCode, '') AS Code
        FROM dbo.Countries AS c
        WHERE c.IsEnabled = 1
        ORDER BY CASE WHEN c.ID = 1 THEN 0 ELSE 1 END, c.Country, c.ID;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
