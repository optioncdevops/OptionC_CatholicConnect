-- Donor.usp_Organization_Manage (text of 033) and Donor.usp_Membership_Manage (text of 012) version 2: the Organizations, Organization Access Rights and Organization Details (Referred / Invited) grids are searched
-- on every column they show, not only the start of the name or the id (owner request, same approach as ../2.Script/168).
-- usp_Organization_Manage ActionId 5 (list) and 6 (access-rights list): @Search now matches, anywhere in the text and in any case, the Org ID, Organization Name, the DMS Access and Event Access
-- texts (Yes / No), the start and end date as the grid shows them (MM/DD/YYYY) and, for ActionId 5, the City and the State. Active Donors (the count the grid shows, read per organisation from
-- Donor.fn_OrganizationMember) is searched too.
-- usp_Membership_Manage ActionId 1 (list): @Search matches the Org ID, Organization Name, Principal Name, the Referred On / Invited Date, the Referred By / Invited By text and, for the referred list
-- (@Status other than 2), the Address, City, Country, Zip Code and Phone Number (also as the grid masks it, (555) 123-4567).
-- The wildcards of the typed text are escaped, so a typed % or _ or [ is an ordinary character. The page and the TotalCount use the same predicate. Nothing else changes: same parameters, result sets,
-- sorting, paging and every other ActionId as in 033 and 012.
-- Cost: a contains-match cannot use an index seek; both lists are bounded (all organisations is a few hundred rows; the memberships of one user are a handful). Check the plan on realistic volume.
-- Depends on: 033_Donor_OrganizationEventAccess.sql, 012_Donor_Group.sql. Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_ed.

SET NOCOUNT ON;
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
    DECLARE @Pattern nvarchar(210) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL
                                          ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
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
          AND (@Pattern IS NULL OR CAST(o.OrganizationId AS nvarchar(20)) LIKE @Pattern OR o.OrganizationName LIKE @Pattern
               OR (@ActionId = 5 AND (o.OrgCity LIKE @Pattern OR o.OrgState LIKE @Pattern
                                      OR CAST((SELECT COUNT(*) FROM Donor.fn_OrganizationMember(o.OrganizationId) AS ac WHERE ac.IsDeleted = 0 AND ac.IsAccountDeleted = 0 AND ac.IsDMSAccess = 1 AND ac.RoleId IN (2, 3)) AS nvarchar(20)) LIKE @Pattern))
               OR CASE WHEN ISNULL(o.IsDMSAccess, 0) = 1 THEN N'Yes' ELSE N'No' END LIKE @Pattern
               OR CASE WHEN ISNULL(o.IsEMSAccess, 0) = 1 THEN N'Yes' ELSE N'No' END LIKE @Pattern
               OR CONVERT(nvarchar(10), o.DMSStartDate, 101) LIKE @Pattern OR CONVERT(nvarchar(10), o.DMSEndDate, 101) LIKE @Pattern)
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
          AND (@Pattern IS NULL OR CAST(o.OrganizationId AS nvarchar(20)) LIKE @Pattern OR o.OrganizationName LIKE @Pattern
               OR (@ActionId = 5 AND (o.OrgCity LIKE @Pattern OR o.OrgState LIKE @Pattern
                                      OR CAST((SELECT COUNT(*) FROM Donor.fn_OrganizationMember(o.OrganizationId) AS ac WHERE ac.IsDeleted = 0 AND ac.IsAccountDeleted = 0 AND ac.IsDMSAccess = 1 AND ac.RoleId IN (2, 3)) AS nvarchar(20)) LIKE @Pattern))
               OR CASE WHEN ISNULL(o.IsDMSAccess, 0) = 1 THEN N'Yes' ELSE N'No' END LIKE @Pattern
               OR CASE WHEN ISNULL(o.IsEMSAccess, 0) = 1 THEN N'Yes' ELSE N'No' END LIKE @Pattern
               OR CONVERT(nvarchar(10), o.DMSStartDate, 101) LIKE @Pattern OR CONVERT(nvarchar(10), o.DMSEndDate, 101) LIKE @Pattern)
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

CREATE OR ALTER PROCEDURE Donor.usp_Membership_Manage
    @ActionId       int,
    @UserId         int,
    @Status         int          = 1,
    @MembershipId   int          = NULL,
    @Accept         bit          = NULL,
    @PageNumber     int          = 1,
    @PageSize       int          = 10,
    @Search         varchar(100) = NULL,
    @SortBy         varchar(50)  = NULL,
    @SortDescending bit          = 0
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Pattern nvarchar(210) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL
                                          ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    DECLARE @Outcome int, @SearchId int = TRY_CAST(@Search AS int);

    IF @ActionId = 1        -- list: one page, then the total count
    BEGIN
        DECLARE @Rows TABLE (MembershipId int NOT NULL, OrganizationId int NOT NULL PRIMARY KEY, Date datetime NULL, ReferredById int NULL, CreatedById int NULL);

        IF @Status = 2      -- invited: Ref rows not accepted, sent by an existing account (legacy joined the inviter)
            INSERT INTO @Rows (MembershipId, OrganizationId, Date, ReferredById, CreatedById)
            SELECT m.RefId, m.OrganizationId, m.ReferredOn, m.ReferredById, m.CreatedById
            FROM Donor.fn_UserOrganization(@UserId) AS m
            WHERE m.IsHome = 0 AND m.IsDeleted = 0 AND m.Isaccepted = 0
              AND EXISTS (SELECT 1 FROM dbo.UserDetails AS iv WHERE iv.UserId = m.ReferredById);
        ELSE                -- referred: the home organisation and the accepted memberships
            INSERT INTO @Rows (MembershipId, OrganizationId, Date, ReferredById, CreatedById)
            SELECT m.RefId, m.OrganizationId, m.ReferredOn, m.ReferredById, m.CreatedById
            FROM Donor.fn_UserOrganization(@UserId) AS m
            WHERE m.IsDeleted = 0 AND m.Isaccepted = 1;

        SELECT r.MembershipId, o.OrganizationId, o.OrganizationName,
               LTRIM(RTRIM(CONCAT(ISNULL(o.PrincipalTitle, ''), ' ', ISNULL(o.PrincipalFirst, ''), ' ', ISNULL(o.PrincipalLast, '')))) AS PrincipalName,
               ISNULL(o.OrgAddress, '') AS Address, ISNULL(o.OrgCity, '') AS City, ISNULL(o.OrgCountry, '') AS Country, ISNULL(o.OrgPostalCode, '') AS ZipCode,
               ISNULL(o.OrgMainPhone, '') AS PhoneNumber, r.Date,
               CASE WHEN r.ReferredById = -1 THEN 'EDV Super Admin'
                    WHEN rf.UserId IS NULL THEN '-'
                    ELSE CONCAT(ISNULL(rf.LastName, ''), ', ', rf.FirstName) END AS ReferredBy
        FROM @Rows AS r
        INNER JOIN dbo.Organizations AS o ON o.OrganizationId = r.OrganizationId
        LEFT JOIN dbo.UserDetails AS rf ON rf.UserId = r.ReferredById
        WHERE @Pattern IS NULL OR CAST(o.OrganizationId AS nvarchar(20)) LIKE @Pattern OR o.OrganizationName LIKE @Pattern OR o.OrganizationName + N' (' + CAST(o.OrganizationId AS nvarchar(20)) + N')' LIKE @Pattern
           OR LTRIM(RTRIM(CONCAT(ISNULL(o.PrincipalTitle, ''), ' ', ISNULL(o.PrincipalFirst, ''), ' ', ISNULL(o.PrincipalLast, '')))) LIKE @Pattern
           OR (@Status <> 2 AND (o.OrgAddress LIKE @Pattern OR o.OrgCity LIKE @Pattern OR o.OrgCountry LIKE @Pattern OR o.OrgPostalCode LIKE @Pattern OR (o.OrgMainPhone LIKE @Pattern OR (LEN(o.OrgMainPhone) = 10 AND o.OrgMainPhone NOT LIKE N'%[^0-9]%' AND (N'(' + LEFT(o.OrgMainPhone, 3) + N') ' + SUBSTRING(o.OrgMainPhone, 4, 3) + N'-' + RIGHT(o.OrgMainPhone, 4)) LIKE @Pattern))))
           OR CONVERT(nvarchar(10), r.Date, 101) LIKE @Pattern
           OR CASE WHEN r.ReferredById = -1 THEN N'EDV Super Admin' WHEN rf.UserId IS NULL THEN N'-' ELSE CONCAT(ISNULL(rf.LastName, N''), N', ', rf.FirstName) END LIKE @Pattern
        ORDER BY CASE WHEN @SortBy = 'id' AND @SortDescending = 0 THEN o.OrganizationId END ASC,
                 CASE WHEN @SortBy = 'id' AND @SortDescending = 1 THEN o.OrganizationId END DESC,
                 CASE WHEN @SortBy = 'date' AND @SortDescending = 0 THEN r.Date END ASC,
                 CASE WHEN @SortBy = 'date' AND @SortDescending = 1 THEN r.Date END DESC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('id', 'date') AND @SortDescending = 0 THEN o.OrganizationName END ASC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('id', 'date') AND @SortDescending = 1 THEN o.OrganizationName END DESC,
                 o.OrganizationId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM @Rows AS r
        INNER JOIN dbo.Organizations AS o ON o.OrganizationId = r.OrganizationId
        LEFT JOIN dbo.UserDetails AS rf ON rf.UserId = r.ReferredById
        WHERE @Pattern IS NULL OR CAST(o.OrganizationId AS nvarchar(20)) LIKE @Pattern OR o.OrganizationName LIKE @Pattern OR o.OrganizationName + N' (' + CAST(o.OrganizationId AS nvarchar(20)) + N')' LIKE @Pattern
           OR LTRIM(RTRIM(CONCAT(ISNULL(o.PrincipalTitle, ''), ' ', ISNULL(o.PrincipalFirst, ''), ' ', ISNULL(o.PrincipalLast, '')))) LIKE @Pattern
           OR (@Status <> 2 AND (o.OrgAddress LIKE @Pattern OR o.OrgCity LIKE @Pattern OR o.OrgCountry LIKE @Pattern OR o.OrgPostalCode LIKE @Pattern OR (o.OrgMainPhone LIKE @Pattern OR (LEN(o.OrgMainPhone) = 10 AND o.OrgMainPhone NOT LIKE N'%[^0-9]%' AND (N'(' + LEFT(o.OrgMainPhone, 3) + N') ' + SUBSTRING(o.OrgMainPhone, 4, 3) + N'-' + RIGHT(o.OrgMainPhone, 4)) LIKE @Pattern))))
           OR CONVERT(nvarchar(10), r.Date, 101) LIKE @Pattern
           OR CASE WHEN r.ReferredById = -1 THEN N'EDV Super Admin' WHEN rf.UserId IS NULL THEN N'-' ELSE CONCAT(ISNULL(rf.LastName, N''), N', ', rf.FirstName) END LIKE @Pattern
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 2   -- respond to the caller's own invitation
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Donor.fn_UserOrganization(@UserId) AS m
                       WHERE m.RefId = @MembershipId AND m.IsHome = 0 AND m.IsDeleted = 0 AND m.Isaccepted = 0)
            SET @Outcome = 2;
        ELSE
        BEGIN
            IF @Accept = 1
                UPDATE Donor.Ref_DonorDetails SET Isaccepted = 1, JoinedOn = GETDATE() WHERE Ref_DonorId = @MembershipId AND DonorId = @UserId;
            ELSE
                UPDATE Donor.Ref_DonorDetails SET Isaccepted = 2 WHERE Ref_DonorId = @MembershipId AND DonorId = @UserId;

            SET @Outcome = 1;
        END

        SELECT @Outcome AS Outcome, ISNULL(@MembershipId, 0) AS MembershipId;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END

GO
