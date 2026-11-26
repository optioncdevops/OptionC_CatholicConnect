-- ParishAcutis phase 11: the organisation logo is uploaded in the Acutis portal (CHMS) and shown by Donor (owner decisions 2026-11-26: "we can save it in the parish
-- acutis"; Donor's organisation screens are hidden from the Donor menu).
--   dbo.OrganizationLogo   one row per organisation that has a CHMS logo: OrganizationId (primary key, FK dbo.Organizations), FileName nvarchar(100) (the name of the
--                          file in the ParishAcutis file folder, Organizations/Logos; the image itself is never stored here), UpdatedAt (UTC), UpdatedBy (the Acutis user,
--                          ParishAcutis.UserDetails.Id; an audit value nothing joins on). In dbo because two services use it: ParishAcutis writes it, Donor reads it to
--                          know that the logo of an organisation comes from CHMS (rule 0.25). dbo.Organizations.Logo stays Donor's own file name (the 7 existing logos).
--   ParishAcutis.usp_Organization_Manage version 4 (text of 064), new @UserId (the logo audit only) and @FileName:
--       4 = get by id: also HasLogo (a row in dbo.OrganizationLogo).
--       9 = logo file name (DefaultNumber.Nine): FileName, or no row.
--       10 = set logo (DefaultNumber.Ten): outcome 1 and PreviousFileName (the replaced file, which the API deletes), or 2 for an unknown organisation.
--       11 = remove logo (DefaultNumber.Eleven): outcome 1 and PreviousFileName (the removed file), or 2 when there is no CHMS logo.
--       Every other ActionId, parameter, rule and result set is unchanged from 064 (the rows a save adds stay created by -1).
-- Indexes relied on: the primary keys of dbo.OrganizationLogo and dbo.Organizations (every logo action is one seek).
-- Depends on: 064. Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_ed.

SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.OrganizationLogo', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.OrganizationLogo
    (
        OrganizationId int           NOT NULL CONSTRAINT PK_OrganizationLogo PRIMARY KEY,
        FileName       nvarchar(100) NOT NULL,
        UpdatedAt      datetime2(0)  NOT NULL CONSTRAINT DF_OrganizationLogo_UpdatedAt DEFAULT SYSUTCDATETIME(),
        UpdatedBy      int           NULL,
        CONSTRAINT FK_OrganizationLogo_Organizations FOREIGN KEY (OrganizationId) REFERENCES dbo.Organizations (OrganizationId)
    );
END
GO

CREATE OR ALTER PROCEDURE ParishAcutis.usp_Organization_Manage
    @ActionId         int,
    @OrganizationId   int           = NULL,
    @UserId           int           = NULL,
    @FileName         nvarchar(100) = NULL,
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
                    VALUES (@OrganizationId, 0, 'Admin', 'Admin', @Email, @PasswordEncrypted, GETDATE(), -1, -1, GETDATE(),
                            CASE WHEN @IsDMSAccess = 1 THEN 2 ELSE 0 END, @IsDMSAccess, @IsEventAccess, CASE WHEN @IsEventAccess = 1 THEN 2 ELSE 0 END, GETDATE(), 0, 0, 1);
                END
                ELSE IF @IsDMSAccess = 1
                    INSERT INTO Donor.Ref_DonorDetails (DonorId, OrgId, InvitedBy, InvitedOn, IsDeleted, Createdby, IsLastInsertedRow, Isaccepted,
                                                        Issubscribed, JoinedOn, DMSRoleId, IsDMSAccess, IsOptionCUser, OptionCUserId, IsDMSRoleChanged)
                    VALUES (@AccountId, @OrganizationId, -1, GETDATE(), 0, -1, 0, 1, 1, GETDATE(), 2, 1, 0, 0, 0);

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
                            VALUES (@AccountId, @OrganizationId, -1, GETDATE(), 0, -1, 0, 1, 1, GETDATE(), 2, 1, 0, 0, 0);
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
               CAST(ISNULL(o.IsEMSAccess, 0) AS bit) AS IsEventAccess, CAST(o.DMSStartDate AS datetime) AS DmsStartDate, CAST(o.DMSEndDate AS datetime) AS DmsEndDate,
               CAST(CASE WHEN l.OrganizationId IS NULL THEN 0 ELSE 1 END AS bit) AS HasLogo
        FROM dbo.Organizations AS o
        LEFT JOIN dbo.OrganizationLogo AS l ON l.OrganizationId = o.OrganizationId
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
    ELSE IF @ActionId = 9   -- logo file name: the stored name of the CHMS logo, or no row
        SELECT l.FileName
        FROM dbo.OrganizationLogo AS l
        WHERE l.OrganizationId = @OrganizationId;
    ELSE IF @ActionId = 10  -- set logo: outcome 1 and the replaced file name (to delete), or outcome 2 for an unknown organisation
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            DECLARE @Previous nvarchar(100);
            IF NOT EXISTS (SELECT 1 FROM dbo.Organizations AS o WHERE o.OrganizationId = @OrganizationId)
                SET @Outcome = 2;
            ELSE
            BEGIN
                SELECT @Previous = l.FileName FROM dbo.OrganizationLogo AS l WITH (UPDLOCK, HOLDLOCK) WHERE l.OrganizationId = @OrganizationId;

                IF @@ROWCOUNT = 0
                    INSERT INTO dbo.OrganizationLogo (OrganizationId, FileName, UpdatedBy) VALUES (@OrganizationId, @FileName, @UserId);
                ELSE
                    UPDATE dbo.OrganizationLogo SET FileName = @FileName, UpdatedAt = SYSUTCDATETIME(), UpdatedBy = @UserId WHERE OrganizationId = @OrganizationId;

                SET @Outcome = 1;
            END

            COMMIT TRANSACTION;
            SELECT @Outcome AS Outcome, CASE WHEN @Outcome = 1 THEN @Previous END AS PreviousFileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 11  -- remove logo: outcome 1 and the removed file name (to delete), or outcome 2 when there is no CHMS logo
    BEGIN
        DECLARE @Removed TABLE (FileName nvarchar(100) NOT NULL);
        DELETE FROM dbo.OrganizationLogo OUTPUT deleted.FileName INTO @Removed (FileName) WHERE OrganizationId = @OrganizationId;
        SELECT CASE WHEN EXISTS (SELECT 1 FROM @Removed) THEN 1 ELSE 2 END AS Outcome, (SELECT TOP (1) r.FileName FROM @Removed AS r) AS PreviousFileName;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
