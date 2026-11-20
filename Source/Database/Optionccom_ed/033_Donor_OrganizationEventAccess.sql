-- Event access of an organisation (EMS switch) in the Donor organisation procedure. Adopts, as a script, the change made directly in
-- optionccom_ed on 2026-11-18 11:57 for the Event service (which signs in organisers through dbo.UserDetails.IsEMSAccess / EMSRoleId and
-- dbo.Ref_EventManagerDetails, 2.Script 104); the body below is that live definition, unchanged (read with OBJECT_DEFINITION 2026-11-19).
-- It brings back the legacy EMS switch that 009 had left out (Donor PHASES.md open item 9).
--
-- Objects:
--   Donor.OrganizationAccessRightList (OrganizationId int, IsDMSAccess bit, IsEMSAccess bit; primary key OrganizationId)
--       replaces Donor.OrganizationAccessList (008) as the @AccessList of Donor.usp_Organization_Manage 7. The old type stays (nothing uses it).
--   Donor.usp_Organization_Manage, the ActionIds of 009 unchanged (1 create, 2 update, 3 reserved, 4 get, 5 list, 6 access-rights list,
--   7 save access rights, 8 set logo), with:
--       @IsEMSAccess (bit, NULL = off): 1 and 2 store it in dbo.Organizations.IsEMSAccess.
--         1: the new Admin account gets IsEMSAccess / EMSRoleId 2 when it is on; an existing account with the e-mail gets a
--            dbo.Ref_EventManagerDetails row (Event Manager, role 2).
--         2: when it goes from off to on, the organisation's Admin accounts (DMSRoleId 2, not deleted) become Event Managers, and the account
--            with the organisation e-mail at home elsewhere gets or keeps its dbo.Ref_EventManagerDetails row. Nothing is cleared when it
--            goes off (legacy rule).
--       4, 5, 6 answer IsEventAccess.
--       7 stores IsDMSAccess and IsEMSAccess of each listed organisation whose licence has not ended; the organisations switched on get
--         their Admin accounts as Event Managers, as in 2.
-- Indexes relied on: as 009; dbo.Ref_EventManagerDetails by UserId (IX_Ref_EventManagerDetails_UserId, 2.Script 104 on optionccom_ed).
-- Plan check: the reads of 009 are unchanged; the new writes touch the Admin rows of one organisation (IX_UserDetails_OrgId_LastName) or
-- one account. The 100,000-row check is waived by the owner.
-- Depends on: 001, 008, 009. Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_ed.

IF TYPE_ID(N'Donor.OrganizationAccessRightList') IS NULL
    CREATE TYPE Donor.OrganizationAccessRightList AS TABLE (OrganizationId int NOT NULL PRIMARY KEY, IsDMSAccess bit NOT NULL, IsEMSAccess bit NOT NULL);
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
    @IsEMSAccess      bit          = NULL,
    @DMSStartDate     date         = NULL,
    @DMSEndDate       date         = NULL,
    @Password         nvarchar(50) = NULL,
    @Logo             varchar(100) = NULL,
    @AccessList       Donor.OrganizationAccessRightList READONLY,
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
    DECLARE @RowsAffected int, @IsEventAccess bit = ISNULL(@IsEMSAccess, 0), @PreviousEventAccess bit, @EmsAccountId int;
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
                        @Address, @City, @State, @ZipCode, @Country, @PhoneNumber, @Fax, @Email, 0, @IsEventAccess, 0);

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

            DECLARE @OrganizationEmail varchar(50);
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
    ELSE IF @ActionId = 4   -- get
        SELECT o.OrganizationId, o.OrganizationName, ISNULL(o.OrgAddress, '') AS Address, ISNULL(o.OrgCity, '') AS City, ISNULL(o.OrgState, '') AS State,
               ISNULL(o.OrgPostalCode, '') AS ZipCode, ISNULL(o.OrgCountry, '') AS Country, ISNULL(o.OrgMainPhone, '') AS PhoneNumber,
               ISNULL(o.OrgFax, '') AS Fax, ISNULL(o.SchoolEMail, '') AS Email, CAST(ISNULL(o.IsDMSAccess, 0) AS bit) AS IsDmsAccess,
               CAST(ISNULL(o.IsEMSAccess, 0) AS bit) AS IsEventAccess,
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
                   CAST(ISNULL(o.IsDMSAccess, 0) AS bit) AS IsDmsAccess, CAST(ISNULL(o.IsEMSAccess, 0) AS bit) AS IsEventAccess,
                   CAST(o.DMSStartDate AS datetime) AS DmsStartDate, CAST(o.DMSEndDate AS datetime) AS DmsEndDate, ISNULL(c.ActiveDonorCount, 0) AS ActiveDonorCount,
                   CAST(CASE WHEN ISNULL(o.Logo, '') = '' THEN 0 ELSE 1 END AS bit) AS HasLogo
            FROM @Page AS pg
            INNER JOIN dbo.Organizations AS o ON o.OrganizationId = pg.OrganizationId
            OUTER APPLY (SELECT COUNT(*) AS ActiveDonorCount
                         FROM Donor.fn_OrganizationMember(o.OrganizationId) AS m
                         WHERE m.IsDeleted = 0 AND m.IsAccountDeleted = 0 AND m.IsDMSAccess = 1 AND m.RoleId IN (2, 3)) AS c
            ORDER BY pg.RowNo;
        ELSE
            SELECT o.OrganizationId, o.OrganizationName, CAST(o.DMSStartDate AS datetime) AS DmsStartDate, CAST(o.DMSEndDate AS datetime) AS DmsEndDate,
                   CAST(ISNULL(o.IsDMSAccess, 0) AS bit) AS IsDmsAccess, CAST(ISNULL(o.IsEMSAccess, 0) AS bit) AS IsEventAccess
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
