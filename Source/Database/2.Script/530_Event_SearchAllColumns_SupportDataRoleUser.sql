-- Event: the search box of the grids Support Data (list, Countries, States), Roles and Users matches every column the grid shows, anywhere in the text and in any case (the Diocese Parish grid of script 168 is the model).
-- Event.usp_SupportData_Manage ActionId 5 (name), 6 (Countries: name, code, "Yes" when the country has states) and 7 (States: name, code, country name); Event.usp_Role_Manage ActionId 5 (role name, Built-In / Custom,
-- number of users, created date as MM/DD/YYYY); Event.usp_User_Manage ActionId 5 (first name, last name, full name, email, phone, role, created date, Home / Member). The wildcards of the typed text are escaped, so a typed %, _ or [
-- is an ordinary character. The page and the total count use the same predicate (the Roles and Users counts now read the same columns as the page). Nothing else changes: the same parameters, result sets, sorting, paging and every
-- other ActionId as in scripts 105_Event_SupportData_LegacyED.sql, 161_Event_Role_LegacyED.sql, 161_Event_Role_LegacyED.sql. Also adds Event.fn_SearchDateText, the date text used by the later scripts of this series (530 to 536).
-- Cost: a contains-match cannot use an index seek. Support Data is a few dozen rows per node, Roles a handful per organisation, Users one organisation's staff (hundreds): each list stays bounded by its organisation scope.
-- Depends on: 105_Event_SupportData_LegacyED.sql, 161_Event_Role_LegacyED.sql, 161_Event_Role_LegacyED.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
GO

-- Event.fn_SearchDateText: one text that holds a date (and time) in every form the grids and forms of the Event app show it, so a search box can match "18 Nov 2026", "11/18/2026" or "2026-11-18"
-- (and "2:05 PM" when @WithTime = 1). Month names are fixed English words (not the session language). NULL in, NULL out.
CREATE OR ALTER FUNCTION Event.fn_SearchDateText (@Value datetime2(0), @WithTime bit)
RETURNS nvarchar(60)
WITH SCHEMABINDING
AS
BEGIN
    DECLARE @Time nvarchar(12) = CONCAT(CAST(CASE WHEN DATEPART(HOUR, @Value) % 12 = 0 THEN 12 ELSE DATEPART(HOUR, @Value) % 12 END AS nvarchar(2)), N':',
                                        RIGHT(CONCAT(N'0', CAST(DATEPART(MINUTE, @Value) AS nvarchar(2))), 2), N' ', CASE WHEN DATEPART(HOUR, @Value) < 12 THEN N'AM' ELSE N'PM' END);

    RETURN CASE WHEN @Value IS NULL THEN NULL
                ELSE CONCAT(CAST(DAY(@Value) AS nvarchar(2)), N' ',
                            CHOOSE(MONTH(@Value), N'Jan', N'Feb', N'Mar', N'Apr', N'May', N'Jun', N'Jul', N'Aug', N'Sep', N'Oct', N'Nov', N'Dec'), N' ', CAST(YEAR(@Value) AS nvarchar(4)),
                            CASE WHEN @WithTime = 1 THEN CONCAT(N', ', @Time) ELSE N'' END,
                            N' ', CONVERT(nvarchar(10), @Value, 101), CASE WHEN @WithTime = 1 THEN CONCAT(N' ', @Time) ELSE N'' END, N' ', CONVERT(nvarchar(10), @Value, 23))
           END;
END
GO

CREATE OR ALTER PROCEDURE Event.usp_SupportData_Manage
    @ActionId       int,
    @ParishId       int           = NULL,
    @NodeId         tinyint       = NULL,
    @Id             int           = NULL,
    @Name           nvarchar(50)  = NULL,
    @CountryId      int           = NULL,
    @CreatedBy      int           = NULL,
    @UpdatedBy      int           = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @SearchPattern nvarchar(202) = CASE WHEN @Search IS NULL OR LTRIM(RTRIM(@Search)) = N'' THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    DECLARE @NewId int;
    SET @Name = LTRIM(RTRIM(@Name));

    IF @ActionId IN (1, 2, 3, 4, 5) AND (@NodeId IS NULL OR @NodeId NOT IN (1, 2, 3, 4, 5, 6, 7, 8))
        THROW 50002, 'Unknown NodeId.', 1;

    IF @ActionId = 1        -- insert
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF EXISTS (SELECT 1 FROM Event.SupportData WITH (UPDLOCK, HOLDLOCK) WHERE OrgId = @ParishId AND NodeId = @NodeId AND Name = @Name)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END

            INSERT INTO Event.SupportData (OrgId, NodeId, Name, CreatedBy) VALUES (@ParishId, @NodeId, @Name, @CreatedBy);
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            COMMIT TRANSACTION;
            SELECT @NewId AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT -1 AS Result;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- update
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF NOT EXISTS (SELECT 1 FROM Event.SupportData WITH (UPDLOCK) WHERE Id = @Id AND OrgId = @ParishId AND NodeId = @NodeId)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM Event.SupportData WITH (UPDLOCK, HOLDLOCK) WHERE OrgId = @ParishId AND NodeId = @NodeId AND Name = @Name AND Id <> @Id)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END

            UPDATE Event.SupportData SET Name = @Name, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND OrgId = @ParishId AND NodeId = @NodeId;

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT -1 AS Result;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- delete
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF NOT EXISTS (SELECT 1 FROM Event.SupportData WITH (UPDLOCK) WHERE Id = @Id AND OrgId = @ParishId AND NodeId = @NodeId)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            -- The status row the lifecycle depends on (SystemKey 1, Completed) cannot be deleted; it can be renamed.
            IF EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @Id AND OrgId = @ParishId AND NodeId = @NodeId AND SystemKey IS NOT NULL)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -3 AS Result;
                RETURN;
            END

            DELETE FROM Event.SupportData WHERE Id = @Id AND OrgId = @ParishId AND NodeId = @NodeId;

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            -- A foreign key added by a later phase (an event, a budget line, a ticket) answers 547: the row is in use (decision P1-6).
            IF ERROR_NUMBER() = 547
            BEGIN
                SELECT -4 AS Result;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 4   -- get by id
    BEGIN
        SELECT s.Id, s.Name, s.NodeId
        FROM Event.SupportData AS s
        WHERE s.Id = @Id AND s.OrgId = @ParishId AND s.NodeId = @NodeId;
    END
    ELSE IF @ActionId = 5   -- get list: seed the node once, then one page and the total count (two result sets, one round trip)
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Event.SupportDataSeed WHERE OrgId = @ParishId AND NodeId = @NodeId)
        BEGIN
            BEGIN TRY
                BEGIN TRANSACTION;

                -- Two first lists of the same organisation and node wait here; the second one finds the marker and copies nothing.
                IF NOT EXISTS (SELECT 1 FROM Event.SupportDataSeed WITH (UPDLOCK, HOLDLOCK) WHERE OrgId = @ParishId AND NodeId = @NodeId)
                BEGIN
                    INSERT INTO Event.SupportDataSeed (OrgId, NodeId) VALUES (@ParishId, @NodeId);

                    INSERT INTO Event.SupportData (OrgId, NodeId, Name, SystemKey)
                    SELECT @ParishId, d.NodeId, d.Name, CASE WHEN d.NodeId = 4 AND d.Name = N'Completed' THEN CAST(1 AS tinyint) END
                    FROM (VALUES
                        (1, N'Church'), (1, N'Parish Hall'), (1, N'Online'),
                        (2, N'Fundraiser'), (2, N'Retreat'), (2, N'Festival'), (2, N'Conference'),
                        (3, N'Mass'), (3, N'Retreat'), (3, N'Fundraiser'), (3, N'Conference'), (3, N'Social Gathering'),
                        (4, N'Planned'), (4, N'Ongoing'), (4, N'Completed'), (4, N'Cancelled'),
                        (5, N'Cash'), (5, N'In Kind'),
                        (6, N'Cash'), (6, N'Cheque'), (6, N'Credit Card'), (6, N'Online'),
                        (7, N'Planning'), (7, N'Logistics'), (7, N'Publicity'), (7, N'Finance'),
                        (8, N'General Admission'), (8, N'VIP'), (8, N'Early Bird'), (8, N'Student')
                    ) AS d (NodeId, Name)
                    WHERE d.NodeId = @NodeId
                      AND NOT EXISTS (SELECT 1 FROM Event.SupportData AS s WHERE s.OrgId = @ParishId AND s.NodeId = d.NodeId AND s.Name = d.Name);
                END

                COMMIT TRANSACTION;
            END TRY
            BEGIN CATCH
                IF @@TRANCOUNT > 0
                    ROLLBACK TRANSACTION;

                -- The unique indexes make a second copy harmless: only another error is real.
                IF ERROR_NUMBER() NOT IN (2601, 2627)
                    THROW;
            END CATCH
        END

        -- The list is read through UX_SupportData_OrgId_NodeId_Name: a search that matches anywhere in the name scans the node's rows (a few dozen), the order is the index order, and a descending
        -- order reads the same index backward (two statements, because a CASE in ORDER BY would force a sort of every matching row).
        IF @SortDescending = 0
            SELECT s.Id, s.Name
            FROM Event.SupportData AS s
            WHERE s.OrgId = @ParishId AND s.NodeId = @NodeId AND (@SearchPattern IS NULL OR s.Name LIKE @SearchPattern)
            ORDER BY s.Name ASC, s.Id ASC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE
            SELECT s.Id, s.Name
            FROM Event.SupportData AS s
            WHERE s.OrgId = @ParishId AND s.NodeId = @NodeId AND (@SearchPattern IS NULL OR s.Name LIKE @SearchPattern)
            ORDER BY s.Name DESC, s.Id DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Event.SupportData AS s
        WHERE s.OrgId = @ParishId AND s.NodeId = @NodeId AND (@SearchPattern IS NULL OR s.Name LIKE @SearchPattern)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- countries: one page of the active global list, then the total count
    BEGIN
        IF @SortDescending = 0
            SELECT c.Id, c.Name, c.Code,
                   CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.State AS st WHERE st.CountryId = c.Id AND st.IsActive = 1) THEN 1 ELSE 0 END AS bit) AS HasStates
            FROM dbo.Country AS c
            WHERE c.IsActive = 1 AND (@SearchPattern IS NULL OR c.Name LIKE @SearchPattern OR c.Code LIKE @SearchPattern OR (N'Yes' LIKE @SearchPattern AND EXISTS (SELECT 1 FROM dbo.State AS st WHERE st.CountryId = c.Id AND st.IsActive = 1)))
            ORDER BY c.Name ASC, c.Id ASC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE
            SELECT c.Id, c.Name, c.Code,
                   CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.State AS st WHERE st.CountryId = c.Id AND st.IsActive = 1) THEN 1 ELSE 0 END AS bit) AS HasStates
            FROM dbo.Country AS c
            WHERE c.IsActive = 1 AND (@SearchPattern IS NULL OR c.Name LIKE @SearchPattern OR c.Code LIKE @SearchPattern OR (N'Yes' LIKE @SearchPattern AND EXISTS (SELECT 1 FROM dbo.State AS st WHERE st.CountryId = c.Id AND st.IsActive = 1)))
            ORDER BY c.Name DESC, c.Id DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM dbo.Country AS c
        WHERE c.IsActive = 1 AND (@SearchPattern IS NULL OR c.Name LIKE @SearchPattern OR c.Code LIKE @SearchPattern OR (N'Yes' LIKE @SearchPattern AND EXISTS (SELECT 1 FROM dbo.State AS st WHERE st.CountryId = c.Id AND st.IsActive = 1)))
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 7   -- states: one page of the active global list, optionally of one country, then the total count
    BEGIN
        IF @SortDescending = 0
            SELECT s.Id, s.CountryId, c.Name AS CountryName, s.Name, s.Code
            FROM dbo.State AS s
            INNER JOIN dbo.Country AS c ON c.Id = s.CountryId
            WHERE s.IsActive = 1 AND (@CountryId IS NULL OR s.CountryId = @CountryId) AND (@SearchPattern IS NULL OR s.Name LIKE @SearchPattern OR s.Code LIKE @SearchPattern OR c.Name LIKE @SearchPattern)
            ORDER BY s.Name ASC, s.Id ASC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE
            SELECT s.Id, s.CountryId, c.Name AS CountryName, s.Name, s.Code
            FROM dbo.State AS s
            INNER JOIN dbo.Country AS c ON c.Id = s.CountryId
            WHERE s.IsActive = 1 AND (@CountryId IS NULL OR s.CountryId = @CountryId) AND (@SearchPattern IS NULL OR s.Name LIKE @SearchPattern OR s.Code LIKE @SearchPattern OR c.Name LIKE @SearchPattern)
            ORDER BY s.Name DESC, s.Id DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM dbo.State AS s
        INNER JOIN dbo.Country AS c ON c.Id = s.CountryId
        WHERE s.IsActive = 1 AND (@CountryId IS NULL OR s.CountryId = @CountryId) AND (@SearchPattern IS NULL OR s.Name LIKE @SearchPattern OR s.Code LIKE @SearchPattern OR c.Name LIKE @SearchPattern)
        OPTION (RECOMPILE);
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Event.usp_Role_Manage
    @ActionId       int,
    @ParishId       int,
    @UserId         int           = NULL,
    @Id             int           = NULL,
    @RoleName       nvarchar(50)  = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @SearchPattern nvarchar(202) = CASE WHEN @Search IS NULL OR LTRIM(RTRIM(@Search)) = N'' THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    DECLARE @Name nvarchar(50) = LTRIM(RTRIM(@RoleName)), @SearchText nvarchar(100) = NULLIF(LTRIM(RTRIM(@Search)), N'');
    DECLARE @Offset bigint = (CAST(@PageNumber AS bigint) - 1) * @PageSize;
    DECLARE @NewId int, @IsBuiltIn bit;

    IF @ActionId IN (2, 3)
    BEGIN
        -- Rename and delete: the role must be a live role of the organisation; the built-in role is read only (-2).
        SELECT @IsBuiltIn = ro.IsBuiltIn FROM Event.fn_OrganizationRole(@ParishId) AS ro WHERE ro.RoleId = @Id;

        IF @IsBuiltIn IS NULL
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF @IsBuiltIn = 1
        BEGIN
            SELECT -2 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1        -- insert
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Organizations WHERE OrganizationId = @ParishId)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF @Name IS NULL OR LEN(@Name) = 0
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            IF EXISTS (SELECT 1 FROM Event.Role WITH (UPDLOCK, HOLDLOCK) WHERE IsDeleted = 0 AND (ParishId IS NULL OR ParishId = @ParishId) AND RoleName = @Name)
            BEGIN
                COMMIT TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END

            INSERT INTO Event.Role (ParishId, RoleName, IsBuiltIn, IsDeleted, CreatedBy, CreatedDate) VALUES (@ParishId, @Name, 0, 0, @UserId, GETDATE());
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            COMMIT TRANSACTION;
            SELECT @NewId AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT -1 AS Result;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- update: the name
    BEGIN
        IF @Name IS NULL OR LEN(@Name) = 0
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            IF EXISTS (SELECT 1 FROM Event.Role WITH (UPDLOCK, HOLDLOCK) WHERE IsDeleted = 0 AND (ParishId IS NULL OR ParishId = @ParishId) AND RoleName = @Name AND RoleId <> @Id)
            BEGIN
                COMMIT TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END

            UPDATE Event.Role SET RoleName = @Name, ModifiedDate = GETDATE() WHERE RoleId = @Id AND ParishId = @ParishId AND IsDeleted = 0;

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT -1 AS Result;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- delete (soft): refused while staff hold the role
    BEGIN
        IF EXISTS (SELECT 1 FROM Event.fn_OrganizationStaff(@ParishId) AS s WHERE s.RoleId = @Id)
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            UPDATE Event.Role SET IsDeleted = 1, ModifiedDate = GETDATE() WHERE RoleId = @Id AND ParishId = @ParishId AND IsDeleted = 0;
            DELETE FROM Event.ModuleRight WHERE ParishId = @ParishId AND RoleId = @Id;

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 4   -- by id
    BEGIN
        SELECT ro.RoleId, ro.RoleName, ro.IsBuiltIn, (SELECT COUNT(1) FROM Event.fn_OrganizationStaff(@ParishId) AS s WHERE s.RoleId = ro.RoleId) AS UserCount
        FROM Event.fn_OrganizationRole(@ParishId) AS ro
        WHERE ro.RoleId = @Id;
    END
    ELSE IF @ActionId = 5   -- list: one page, then the total count
    BEGIN
        WITH c AS
        (
            SELECT r.RoleId, r.RoleName, r.IsBuiltIn, r.CreatedDate, ISNULL(n.UserCount, 0) AS UserCount
            FROM Event.Role AS r
            LEFT JOIN (SELECT s.RoleId, COUNT(1) AS UserCount FROM Event.fn_OrganizationStaff(@ParishId) AS s GROUP BY s.RoleId) AS n ON n.RoleId = r.RoleId
            WHERE r.IsDeleted = 0 AND (r.ParishId IS NULL OR r.ParishId = @ParishId)
              AND (@SearchPattern IS NULL OR r.RoleName LIKE @SearchPattern OR CASE WHEN r.IsBuiltIn = 1 THEN N'Built-In' ELSE N'Custom' END LIKE @SearchPattern
                   OR CAST(ISNULL(n.UserCount, 0) AS nvarchar(11)) LIKE @SearchPattern OR CONVERT(nvarchar(10), r.CreatedDate, 101) LIKE @SearchPattern)
        )
        SELECT c.RoleId, c.RoleName, c.IsBuiltIn, c.UserCount, c.CreatedDate
        FROM c
        ORDER BY
            CASE WHEN @SortBy = N'userCount' AND @SortDescending = 0 THEN c.UserCount END ASC,
            CASE WHEN @SortBy = N'userCount' AND @SortDescending = 1 THEN c.UserCount END DESC,
            CASE WHEN @SortBy = N'createdDate' AND @SortDescending = 0 THEN c.CreatedDate END ASC,
            CASE WHEN @SortBy = N'createdDate' AND @SortDescending = 1 THEN c.CreatedDate END DESC,
            CASE WHEN @SortDescending = 0 THEN c.RoleName END ASC,
            CASE WHEN @SortDescending = 1 THEN c.RoleName END DESC,
            c.RoleId
        OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Event.Role AS ro
        LEFT JOIN (SELECT s.RoleId, COUNT(1) AS UserCount FROM Event.fn_OrganizationStaff(@ParishId) AS s GROUP BY s.RoleId) AS n ON n.RoleId = ro.RoleId
        WHERE ro.IsDeleted = 0 AND (ro.ParishId IS NULL OR ro.ParishId = @ParishId)
          AND (@SearchPattern IS NULL OR ro.RoleName LIKE @SearchPattern OR CASE WHEN ro.IsBuiltIn = 1 THEN N'Built-In' ELSE N'Custom' END LIKE @SearchPattern
               OR CAST(ISNULL(n.UserCount, 0) AS nvarchar(11)) LIKE @SearchPattern OR CONVERT(nvarchar(10), ro.CreatedDate, 101) LIKE @SearchPattern)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- options
    BEGIN
        SELECT ro.RoleId, ro.RoleName FROM Event.fn_OrganizationRole(@ParishId) AS ro ORDER BY ro.RoleName, ro.RoleId;
    END
    ELSE
        THROW 50001, N'Event.usp_Role_Manage: unknown @ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Event.usp_User_Manage
    @ActionId       int,
    @ParishId       int           = NULL,
    @UserId         int           = NULL,
    @Id             int           = NULL,
    @FirstName      nvarchar(50)  = NULL,
    @LastName       nvarchar(50)  = NULL,
    @Email          nvarchar(50)  = NULL,
    @Phone          nvarchar(20)  = NULL,
    @RoleId         int           = NULL,
    @Password       nvarchar(40)  = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @SearchPattern nvarchar(202) = CASE WHEN @Search IS NULL OR LTRIM(RTRIM(@Search)) = N'' THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    DECLARE @GivenPassword nvarchar(40) = @Password, @PasswordEncrypted varbinary(512);
    DECLARE @FirstText varchar(50), @LastText varchar(50), @EmailText varchar(50), @PhoneText varchar(128), @SearchText varchar(100);
    DECLARE @NewId int, @IsHome bit, @CurrentRoleId int, @ManagerCount int, @Offset bigint = (CAST(@PageNumber AS bigint) - 1) * @PageSize;

    SET @FirstText = LTRIM(RTRIM(@FirstName));
    SET @LastText = NULLIF(LTRIM(RTRIM(@LastName)), N'');
    SET @EmailText = LTRIM(RTRIM(@Email));
    SET @PhoneText = NULLIF(LTRIM(RTRIM(@Phone)), N'');
    SET @SearchText = NULLIF(LTRIM(RTRIM(@Search)), N'');

    IF @ActionId IN (2, 3, 6)
    BEGIN
        -- Update, delete and set password: the target must be staff of the organisation, and must belong to it (home). 0 not found, -5 read only.
        SELECT @IsHome = s.IsHome, @CurrentRoleId = s.RoleId FROM Event.fn_OrganizationStaff(@ParishId) AS s WHERE s.UserId = @Id;

        IF @IsHome IS NULL
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF @IsHome = 0
        BEGIN
            SELECT -5 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1        -- insert
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Organizations WHERE OrganizationId = @ParishId)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM Event.fn_OrganizationRole(@ParishId) AS ro WHERE ro.RoleId = @RoleId)
        BEGIN
            SELECT -7 AS Result;
            RETURN;
        END

        IF @GivenPassword IS NULL OR LEN(@GivenPassword) = 0
           OR CONVERT(nvarchar(50), @FirstText) <> LTRIM(RTRIM(@FirstName)) COLLATE SQL_Latin1_General_CP1_CS_AS
           OR (@LastText IS NOT NULL AND CONVERT(nvarchar(50), @LastText) <> LTRIM(RTRIM(@LastName)) COLLATE SQL_Latin1_General_CP1_CS_AS)
           OR CONVERT(nvarchar(50), @EmailText) <> LTRIM(RTRIM(@Email)) COLLATE SQL_Latin1_General_CP1_CS_AS
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            IF EXISTS (SELECT 1 FROM dbo.UserDetails WITH (UPDLOCK, HOLDLOCK) WHERE Email = @EmailText AND (IsDeleted = 0 OR IsDeleted IS NULL))
            BEGIN
                COMMIT TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM dbo.UserDetails WITH (UPDLOCK, HOLDLOCK) WHERE Email = @EmailText AND IsDeleted = 1)
            BEGIN
                COMMIT TRANSACTION;
                SELECT -2 AS Result;
                RETURN;
            END

            EXEC dbo.usp_Password_Encrypt @Password = @GivenPassword, @PasswordEncrypted = @PasswordEncrypted OUTPUT;

            INSERT INTO dbo.UserDetails (OrgId, MasterUserId, FirstName, LastName, Email, PasswordEncrypted, PhoneNumber, CreatedDate, CreatedBy, SharedBy,
                                         DMSRoleId, VMSRoleId, EMSRoleId, IsDMSAccess, IsEMSAccess, IsVMSAccess, IsOptionCUser, OptionCUserId, JoinedDate,
                                         IsDeleted, IsLastInsertedRow)
            VALUES (@ParishId, 0, @FirstText, @LastText, @EmailText, @PasswordEncrypted, @PhoneText, GETDATE(), @UserId, 0,
                    0, 0, @RoleId, 0, 1, 0, 0, 0, GETDATE(),
                    0, 0);
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            COMMIT TRANSACTION;
            SELECT @NewId AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT -1 AS Result;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- update: first name, last name, phone, role
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Event.fn_OrganizationRole(@ParishId) AS ro WHERE ro.RoleId = @RoleId)
        BEGIN
            SELECT -7 AS Result;
            RETURN;
        END

        IF @RoleId <> @CurrentRoleId AND @Id = @UserId
        BEGIN
            SELECT -8 AS Result;
            RETURN;
        END

        IF @RoleId <> @CurrentRoleId AND @CurrentRoleId = 2
        BEGIN
            SELECT @ManagerCount = COUNT(1) FROM Event.fn_OrganizationStaff(@ParishId) AS s WHERE s.RoleId = 2;

            IF @ManagerCount <= 1
            BEGIN
                SELECT -4 AS Result;
                RETURN;
            END
        END

        IF CONVERT(nvarchar(50), @FirstText) <> LTRIM(RTRIM(@FirstName)) COLLATE SQL_Latin1_General_CP1_CS_AS
           OR (@LastText IS NOT NULL AND CONVERT(nvarchar(50), @LastText) <> LTRIM(RTRIM(@LastName)) COLLATE SQL_Latin1_General_CP1_CS_AS)
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        UPDATE dbo.UserDetails
        SET FirstName = @FirstText, LastName = @LastText, PhoneNumber = @PhoneText, EMSRoleId = @RoleId, ModifiedDate = GETDATE()
        WHERE UserId = @Id AND OrgId = @ParishId;

        SELECT CASE WHEN @@ROWCOUNT = 0 THEN 0 ELSE 1 END AS Result;
    END
    ELSE IF @ActionId = 3   -- delete (soft): not himself, not the last Event Manager of the organisation
    BEGIN
        IF @Id = @UserId
        BEGIN
            SELECT -3 AS Result;
            RETURN;
        END

        IF @CurrentRoleId = 2
        BEGIN
            SELECT @ManagerCount = COUNT(1) FROM Event.fn_OrganizationStaff(@ParishId) AS s WHERE s.RoleId = 2;

            IF @ManagerCount <= 1
            BEGIN
                SELECT -4 AS Result;
                RETURN;
            END
        END

        UPDATE dbo.UserDetails
        SET IsDeleted = 1, ModifiedDate = GETDATE()
        WHERE UserId = @Id AND OrgId = @ParishId AND (IsDeleted = 0 OR IsDeleted IS NULL);

        SELECT CASE WHEN @@ROWCOUNT = 0 THEN 0 ELSE 1 END AS Result;
    END
    ELSE IF @ActionId = 4   -- by id
    BEGIN
        SELECT u.UserId, u.FirstName, ISNULL(u.LastName, '') AS LastName, u.Email, ISNULL(u.PhoneNumber, '') AS Phone, s.IsHome AS IsHomeOrganization,
               CAST(CASE WHEN u.UserId = @UserId THEN 1 ELSE 0 END AS bit) AS IsCurrentUser, u.CreatedDate, s.RoleId, s.RoleName
        FROM Event.fn_OrganizationStaff(@ParishId) AS s
        INNER JOIN dbo.UserDetails AS u ON u.UserId = s.UserId
        WHERE s.UserId = @Id;
    END
    ELSE IF @ActionId = 5   -- list: one page, then the total count
    BEGIN
        -- As script 130: the home staff and the other members are each cut to the first @Offset + @PageSize rows in the requested order, then merged and paged. The role name is
        -- joined from Event.Role (a handful of rows). The sort is a CASE whitelist folded by OPTION (RECOMPILE); an unknown name falls back to the default; UserId is the tie-breaker.
        DECLARE @Top bigint = @Offset + @PageSize;

        WITH h AS
        (
            SELECT TOP (@Top) u.UserId, u.FirstName, u.LastName, u.Email, u.PhoneNumber, u.CreatedDate, CAST(1 AS bit) AS IsHome, ro.RoleId, ro.RoleName
            FROM dbo.UserDetails AS u
            INNER JOIN Event.Role AS ro ON ro.RoleId = u.EMSRoleId AND ro.IsDeleted = 0 AND (ro.ParishId IS NULL OR ro.ParishId = @ParishId)
            WHERE u.OrgId = @ParishId AND u.IsEMSAccess = 1 AND (u.IsDeleted = 0 OR u.IsDeleted IS NULL)
              AND (@SearchPattern IS NULL OR u.FirstName LIKE @SearchPattern OR u.LastName LIKE @SearchPattern OR LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) LIKE @SearchPattern OR u.Email LIKE @SearchPattern
                   OR u.PhoneNumber LIKE @SearchPattern OR ro.RoleName LIKE @SearchPattern OR CONVERT(nvarchar(10), u.CreatedDate, 101) LIKE @SearchPattern OR N'Home' LIKE @SearchPattern)
            ORDER BY
                CASE WHEN @SortBy = N'firstName' AND @SortDescending = 0 THEN u.FirstName END ASC,
                CASE WHEN @SortBy = N'firstName' AND @SortDescending = 1 THEN u.FirstName END DESC,
                CASE WHEN @SortBy = N'email' AND @SortDescending = 0 THEN u.Email END ASC,
                CASE WHEN @SortBy = N'email' AND @SortDescending = 1 THEN u.Email END DESC,
                CASE WHEN @SortBy = N'phone' AND @SortDescending = 0 THEN u.PhoneNumber END ASC,
                CASE WHEN @SortBy = N'phone' AND @SortDescending = 1 THEN u.PhoneNumber END DESC,
                CASE WHEN @SortBy = N'roleName' AND @SortDescending = 0 THEN ro.RoleName END ASC,
                CASE WHEN @SortBy = N'roleName' AND @SortDescending = 1 THEN ro.RoleName END DESC,
                CASE WHEN @SortBy = N'createdDate' AND @SortDescending = 0 THEN u.CreatedDate END ASC,
                CASE WHEN @SortBy = N'createdDate' AND @SortDescending = 1 THEN u.CreatedDate END DESC,
                CASE WHEN @SortDescending = 0 THEN u.LastName END ASC,
                CASE WHEN @SortDescending = 1 THEN u.LastName END DESC,
                CASE WHEN @SortDescending = 0 THEN u.FirstName END ASC,
                CASE WHEN @SortDescending = 1 THEN u.FirstName END DESC,
                u.UserId
        ),
        m AS
        (
            SELECT TOP (@Top) u.UserId, u.FirstName, u.LastName, u.Email, u.PhoneNumber, u.CreatedDate, CAST(0 AS bit) AS IsHome, ro.RoleId, ro.RoleName
            FROM (SELECT r.UserId, MIN(CAST(r.EMSRoleId AS int)) AS RoleId FROM dbo.Ref_EventManagerDetails AS r WHERE r.OrgId = @ParishId AND r.IsEMSAccess = 1 GROUP BY r.UserId) AS k
            INNER JOIN dbo.UserDetails AS u ON u.UserId = k.UserId
            INNER JOIN Event.Role AS ro ON ro.RoleId = k.RoleId AND ro.IsDeleted = 0 AND (ro.ParishId IS NULL OR ro.ParishId = @ParishId)
            WHERE (u.IsDeleted = 0 OR u.IsDeleted IS NULL)
              AND NOT (u.OrgId = @ParishId AND u.IsEMSAccess = 1
                       AND EXISTS (SELECT 1 FROM Event.Role AS hr WHERE hr.RoleId = u.EMSRoleId AND hr.IsDeleted = 0 AND (hr.ParishId IS NULL OR hr.ParishId = @ParishId)))
              AND (@SearchPattern IS NULL OR u.FirstName LIKE @SearchPattern OR u.LastName LIKE @SearchPattern OR LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) LIKE @SearchPattern OR u.Email LIKE @SearchPattern
                   OR u.PhoneNumber LIKE @SearchPattern OR ro.RoleName LIKE @SearchPattern OR CONVERT(nvarchar(10), u.CreatedDate, 101) LIKE @SearchPattern OR N'Member' LIKE @SearchPattern)
            ORDER BY
                CASE WHEN @SortBy = N'firstName' AND @SortDescending = 0 THEN u.FirstName END ASC,
                CASE WHEN @SortBy = N'firstName' AND @SortDescending = 1 THEN u.FirstName END DESC,
                CASE WHEN @SortBy = N'email' AND @SortDescending = 0 THEN u.Email END ASC,
                CASE WHEN @SortBy = N'email' AND @SortDescending = 1 THEN u.Email END DESC,
                CASE WHEN @SortBy = N'phone' AND @SortDescending = 0 THEN u.PhoneNumber END ASC,
                CASE WHEN @SortBy = N'phone' AND @SortDescending = 1 THEN u.PhoneNumber END DESC,
                CASE WHEN @SortBy = N'roleName' AND @SortDescending = 0 THEN ro.RoleName END ASC,
                CASE WHEN @SortBy = N'roleName' AND @SortDescending = 1 THEN ro.RoleName END DESC,
                CASE WHEN @SortBy = N'createdDate' AND @SortDescending = 0 THEN u.CreatedDate END ASC,
                CASE WHEN @SortBy = N'createdDate' AND @SortDescending = 1 THEN u.CreatedDate END DESC,
                CASE WHEN @SortDescending = 0 THEN u.LastName END ASC,
                CASE WHEN @SortDescending = 1 THEN u.LastName END DESC,
                CASE WHEN @SortDescending = 0 THEN u.FirstName END ASC,
                CASE WHEN @SortDescending = 1 THEN u.FirstName END DESC,
                u.UserId
        )
        SELECT p.UserId, p.FirstName, ISNULL(p.LastName, '') AS LastName, p.Email, ISNULL(p.PhoneNumber, '') AS Phone, p.IsHome AS IsHomeOrganization,
               CAST(CASE WHEN p.UserId = @UserId THEN 1 ELSE 0 END AS bit) AS IsCurrentUser, p.CreatedDate, p.RoleId, p.RoleName
        FROM (SELECT h.UserId, h.FirstName, h.LastName, h.Email, h.PhoneNumber, h.CreatedDate, h.IsHome, h.RoleId, h.RoleName FROM h
              UNION ALL
              SELECT m.UserId, m.FirstName, m.LastName, m.Email, m.PhoneNumber, m.CreatedDate, m.IsHome, m.RoleId, m.RoleName FROM m) AS p
        ORDER BY
            CASE WHEN @SortBy = N'firstName' AND @SortDescending = 0 THEN p.FirstName END ASC,
            CASE WHEN @SortBy = N'firstName' AND @SortDescending = 1 THEN p.FirstName END DESC,
            CASE WHEN @SortBy = N'email' AND @SortDescending = 0 THEN p.Email END ASC,
            CASE WHEN @SortBy = N'email' AND @SortDescending = 1 THEN p.Email END DESC,
            CASE WHEN @SortBy = N'phone' AND @SortDescending = 0 THEN p.PhoneNumber END ASC,
            CASE WHEN @SortBy = N'phone' AND @SortDescending = 1 THEN p.PhoneNumber END DESC,
            CASE WHEN @SortBy = N'roleName' AND @SortDescending = 0 THEN p.RoleName END ASC,
            CASE WHEN @SortBy = N'roleName' AND @SortDescending = 1 THEN p.RoleName END DESC,
            CASE WHEN @SortBy = N'createdDate' AND @SortDescending = 0 THEN p.CreatedDate END ASC,
            CASE WHEN @SortBy = N'createdDate' AND @SortDescending = 1 THEN p.CreatedDate END DESC,
            CASE WHEN @SortDescending = 0 THEN p.LastName END ASC,
            CASE WHEN @SortDescending = 1 THEN p.LastName END DESC,
            CASE WHEN @SortDescending = 0 THEN p.FirstName END ASC,
            CASE WHEN @SortDescending = 1 THEN p.FirstName END DESC,
            p.UserId
        OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Event.fn_OrganizationStaff(@ParishId) AS s
        INNER JOIN dbo.UserDetails AS u ON u.UserId = s.UserId
        WHERE (@SearchPattern IS NULL OR u.FirstName LIKE @SearchPattern OR u.LastName LIKE @SearchPattern OR LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) LIKE @SearchPattern OR u.Email LIKE @SearchPattern
                   OR u.PhoneNumber LIKE @SearchPattern OR s.RoleName LIKE @SearchPattern OR CONVERT(nvarchar(10), u.CreatedDate, 101) LIKE @SearchPattern OR CASE WHEN s.IsHome = 1 THEN N'Home' ELSE N'Member' END LIKE @SearchPattern)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- set password
    BEGIN
        IF @GivenPassword IS NULL OR LEN(@GivenPassword) = 0
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        EXEC dbo.usp_Password_Encrypt @Password = @GivenPassword, @PasswordEncrypted = @PasswordEncrypted OUTPUT;

        UPDATE dbo.UserDetails
        SET PasswordEncrypted = @PasswordEncrypted, ModifiedDate = GETDATE()
        WHERE UserId = @Id AND OrgId = @ParishId;

        SELECT CASE WHEN @@ROWCOUNT = 0 THEN 0 ELSE 1 END AS Result;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
