
-- ============================================================
-- Script: 530_Event_SearchAllColumns_SupportDataRoleUser.sql
-- ============================================================
GO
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

GO

-- ============================================================
-- Script: 531_Event_SearchAllColumns_EventContent.sql
-- ============================================================
GO
-- Event: the search box of the Speakers, Sponsors, Tickets, Discounts and Invitations grids matches every column the grid shows, anywhere in the text and in any case (script 168 is the model).
-- Speaker ActionId 5 (first name, last name, full name, email, job title, organization) and 6 (existing users: name, email); Sponsor ActionId 5 (name, type of sponsorship, type of donation, the amount as "1,250.00" or "1250.00",
-- or "count x item"); Ticket ActionId 5 (ticket type, quantity or Unlimited, tickets sold, price or Free, sales start and end in the event time zone, per order "1 - 10", ticket code); Discount ActionId 5 (code, offer type,
-- ticket, value as shown, ticket numbers, valid "MM/DD/YYYY - MM/DD/YYYY"); Invitation ActionId 3 (email, subject, Sent / Not Sent, invited on, sent on; the two UTC audit dates are matched as stored in UTC, the grid shows them in the browser time zone).
-- The currency code the grid appends to an amount is not searched. The wildcards of the typed text are escaped. The page and the total count use the same predicate (the Tickets count reads the sold count of the page).
-- Nothing else changes: the same parameters, result sets, sorting, paging and every other ActionId as in scripts 108_Event_Content_LegacyED.sql, 133_Event_ListSummary_TicketsSold_LegacyED.sql, 111_Event_Orders_LegacyED.sql, 110_Event_Ticketing_LegacyED.sql.
-- Cost: a contains-match cannot use an index seek. Every list is bounded by one event (EventId) first: speakers, sponsors, discounts and tickets (at most 50) are tens of rows, invitation recipients can be thousands.
-- Depends on: 530_Event_SearchAllColumns_SupportDataRoleUser.sql (Event.fn_SearchDateText). Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Event.usp_Speaker_Manage
    @ActionId       int,
    @ParishId       int           = NULL,
    @UserId         int           = NULL,
    @EventId        int           = NULL,
    @Id             int           = NULL,
    @SpeakerUserId  int           = NULL,
    @FirstName      nvarchar(100) = NULL,
    @LastName       nvarchar(100) = NULL,
    @Email          nvarchar(255) = NULL,
    @JobTitle       nvarchar(250) = NULL,
    @Organization   nvarchar(100) = NULL,
    @Profile        nvarchar(500) = NULL,
    @FileName       nvarchar(255) = NULL,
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

    DECLARE @Found bit = 0, @NewId int, @Previous nvarchar(255), @Allowed bit = 0, @Offset bigint = (CAST(@PageNumber AS bigint) - 1) * @PageSize;

    SET @FirstName = LTRIM(RTRIM(@FirstName));
    SET @LastName = LTRIM(RTRIM(@LastName));
    SET @Email = LTRIM(RTRIM(@Email));
    SET @JobTitle = NULLIF(LTRIM(RTRIM(@JobTitle)), N'');
    SET @Organization = NULLIF(LTRIM(RTRIM(@Organization)), N'');
    SET @Profile = NULLIF(LTRIM(RTRIM(@Profile)), N'');

    -- The write guard of ActionIds 1, 2, 3 and 7: lock the event row, then the event of the parish (0), the Completed lock (-6) and the module switch (-9).
    -- The transaction it opens is committed or rolled back by the branch of the action.
    IF @ActionId IN (1, 2, 3, 7)
    BEGIN
        BEGIN TRANSACTION;

        SELECT @Found = 1 FROM dbo.Event WITH (UPDLOCK) WHERE Id = @EventId AND OrgId = @ParishId AND IsDeleted = 0;
        IF @Found = 0
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
            RETURN;
        END

        IF Event.fn_EventIsCompleted(@EventId) = 1
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT -6 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Event.EventSetting WHERE EventId = @EventId AND SpeakersEnabled = 0)
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT -9 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
            RETURN;
        END
    END
    ELSE
        SET @Allowed = CASE WHEN EXISTS (SELECT 1 FROM dbo.Event WHERE Id = @EventId AND OrgId = @ParishId AND IsDeleted = 0) THEN 1 ELSE 0 END;

    IF @ActionId = 1        -- insert
    BEGIN
        BEGIN TRY
            IF @SpeakerUserId IS NOT NULL
            BEGIN
                SELECT @FirstName = u.FirstName, @LastName = ISNULL(u.LastName, N''), @Email = u.Email
                FROM dbo.UserDetails AS u
                WHERE u.UserId = @SpeakerUserId AND u.OrgId = @ParishId AND (u.IsDeleted = 0 OR u.IsDeleted IS NULL);

                IF @@ROWCOUNT = 0
                BEGIN
                    ROLLBACK TRANSACTION;
                    SELECT -3 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
                    RETURN;
                END
            END

            IF EXISTS (SELECT 1 FROM Event.Speaker WITH (UPDLOCK, HOLDLOCK) WHERE EventId = @EventId AND IsDeleted = 0 AND Email = @Email)
               OR (@SpeakerUserId IS NOT NULL AND EXISTS (SELECT 1 FROM Event.Speaker WITH (UPDLOCK, HOLDLOCK) WHERE EventId = @EventId AND IsDeleted = 0 AND UserId = @SpeakerUserId))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
                RETURN;
            END

            INSERT INTO Event.Speaker (EventId, UserId, FirstName, LastName, Email, JobTitle, Organization, Profile, CreatedBy)
            VALUES (@EventId, @SpeakerUserId, @FirstName, @LastName, @Email, @JobTitle, @Organization, @Profile, @UserId);
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            COMMIT TRANSACTION;
            SELECT @NewId AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT -1 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- update
    BEGIN
        BEGIN TRY
            IF NOT EXISTS (SELECT 1 FROM Event.Speaker WITH (UPDLOCK) WHERE Id = @Id AND EventId = @EventId AND IsDeleted = 0)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
                RETURN;
            END

            IF @SpeakerUserId IS NOT NULL
            BEGIN
                SELECT @FirstName = u.FirstName, @LastName = ISNULL(u.LastName, N''), @Email = u.Email
                FROM dbo.UserDetails AS u
                WHERE u.UserId = @SpeakerUserId AND u.OrgId = @ParishId AND (u.IsDeleted = 0 OR u.IsDeleted IS NULL);

                IF @@ROWCOUNT = 0
                BEGIN
                    ROLLBACK TRANSACTION;
                    SELECT -3 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
                    RETURN;
                END
            END

            IF EXISTS (SELECT 1 FROM Event.Speaker WITH (UPDLOCK, HOLDLOCK) WHERE EventId = @EventId AND IsDeleted = 0 AND Email = @Email AND Id <> @Id)
               OR (@SpeakerUserId IS NOT NULL AND EXISTS (SELECT 1 FROM Event.Speaker WITH (UPDLOCK, HOLDLOCK) WHERE EventId = @EventId AND IsDeleted = 0 AND UserId = @SpeakerUserId AND Id <> @Id))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
                RETURN;
            END

            UPDATE Event.Speaker
            SET UserId = @SpeakerUserId, FirstName = @FirstName, LastName = @LastName, Email = @Email, JobTitle = @JobTitle, Organization = @Organization, Profile = @Profile,
                UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND EventId = @EventId;

            COMMIT TRANSACTION;
            SELECT 1 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT -1 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- delete (soft)
    BEGIN
        BEGIN TRY
            UPDATE Event.Speaker SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND EventId = @EventId AND IsDeleted = 0;
            SET @NewId = @@ROWCOUNT;

            COMMIT TRANSACTION;
            SELECT CASE WHEN @NewId = 0 THEN 0 ELSE 1 END AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 4   -- get by id
    BEGIN
        SELECT s.Id, s.UserId, CAST(CASE WHEN s.UserId IS NULL THEN 0 ELSE 1 END AS bit) AS IsExistingUser, s.FirstName, s.LastName, s.Email, s.JobTitle, s.Organization,
               s.Profile, s.LogoFileName
        FROM Event.Speaker AS s
        WHERE s.Id = @Id AND s.EventId = @EventId AND s.IsDeleted = 0 AND @Allowed = 1;
    END
    ELSE IF @ActionId = 5   -- list: the event header, one page, then the total count (three result sets, one round trip)
    BEGIN
        SELECT e.Name AS EventName, Event.fn_EventIsCompleted(e.Id) AS IsCompleted, CAST(ISNULL(st.SpeakersEnabled, 1) AS bit) AS IsModuleEnabled
        FROM dbo.Event AS e
        LEFT JOIN Event.EventSetting AS st ON st.EventId = e.Id
        WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0;

        -- One statement per sort and direction, so each reads one index in its order (no sort operator); an unknown sort falls back to the name. The e-mail is unique among
        -- the live speakers of an event (UX_Speaker_EventId_Email), so it is its own tie-breaker and the e-mail sort reads that index in order.
        IF @SortBy = N'email' AND @SortDescending = 1
            SELECT s.Id, s.UserId, CAST(CASE WHEN s.UserId IS NULL THEN 0 ELSE 1 END AS bit) AS IsExistingUser, s.FirstName, s.LastName, s.Email, s.JobTitle, s.Organization, s.Profile, s.LogoFileName
            FROM Event.Speaker AS s
            WHERE s.EventId = @EventId AND s.IsDeleted = 0 AND @Allowed = 1 AND (@SearchPattern IS NULL OR s.FirstName LIKE @SearchPattern OR s.LastName LIKE @SearchPattern OR LTRIM(RTRIM(s.FirstName + N' ' + ISNULL(s.LastName, N''))) LIKE @SearchPattern OR s.Email LIKE @SearchPattern OR s.JobTitle LIKE @SearchPattern OR s.Organization LIKE @SearchPattern)
            ORDER BY s.Email DESC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortBy = N'email'
            SELECT s.Id, s.UserId, CAST(CASE WHEN s.UserId IS NULL THEN 0 ELSE 1 END AS bit) AS IsExistingUser, s.FirstName, s.LastName, s.Email, s.JobTitle, s.Organization, s.Profile, s.LogoFileName
            FROM Event.Speaker AS s
            WHERE s.EventId = @EventId AND s.IsDeleted = 0 AND @Allowed = 1 AND (@SearchPattern IS NULL OR s.FirstName LIKE @SearchPattern OR s.LastName LIKE @SearchPattern OR LTRIM(RTRIM(s.FirstName + N' ' + ISNULL(s.LastName, N''))) LIKE @SearchPattern OR s.Email LIKE @SearchPattern OR s.JobTitle LIKE @SearchPattern OR s.Organization LIKE @SearchPattern)
            ORDER BY s.Email ASC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortDescending = 1
            SELECT s.Id, s.UserId, CAST(CASE WHEN s.UserId IS NULL THEN 0 ELSE 1 END AS bit) AS IsExistingUser, s.FirstName, s.LastName, s.Email, s.JobTitle, s.Organization, s.Profile, s.LogoFileName
            FROM Event.Speaker AS s
            WHERE s.EventId = @EventId AND s.IsDeleted = 0 AND @Allowed = 1 AND (@SearchPattern IS NULL OR s.FirstName LIKE @SearchPattern OR s.LastName LIKE @SearchPattern OR LTRIM(RTRIM(s.FirstName + N' ' + ISNULL(s.LastName, N''))) LIKE @SearchPattern OR s.Email LIKE @SearchPattern OR s.JobTitle LIKE @SearchPattern OR s.Organization LIKE @SearchPattern)
            ORDER BY s.LastName DESC, s.FirstName DESC, s.Id DESC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE
            SELECT s.Id, s.UserId, CAST(CASE WHEN s.UserId IS NULL THEN 0 ELSE 1 END AS bit) AS IsExistingUser, s.FirstName, s.LastName, s.Email, s.JobTitle, s.Organization, s.Profile, s.LogoFileName
            FROM Event.Speaker AS s
            WHERE s.EventId = @EventId AND s.IsDeleted = 0 AND @Allowed = 1 AND (@SearchPattern IS NULL OR s.FirstName LIKE @SearchPattern OR s.LastName LIKE @SearchPattern OR LTRIM(RTRIM(s.FirstName + N' ' + ISNULL(s.LastName, N''))) LIKE @SearchPattern OR s.Email LIKE @SearchPattern OR s.JobTitle LIKE @SearchPattern OR s.Organization LIKE @SearchPattern)
            ORDER BY s.LastName ASC, s.FirstName ASC, s.Id ASC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Event.Speaker AS s
        WHERE s.EventId = @EventId AND s.IsDeleted = 0 AND @Allowed = 1 AND (@SearchPattern IS NULL OR s.FirstName LIKE @SearchPattern OR s.LastName LIKE @SearchPattern OR LTRIM(RTRIM(s.FirstName + N' ' + ISNULL(s.LastName, N''))) LIKE @SearchPattern OR s.Email LIKE @SearchPattern OR s.JobTitle LIKE @SearchPattern OR s.Organization LIKE @SearchPattern)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- existing users: active users of the parish, one page, then the total count
    BEGIN
        IF @SortDescending = 0
            SELECT u.UserId AS Id, LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) AS Name, u.Email,
                   CAST(CASE WHEN @Allowed = 1 AND EXISTS (SELECT 1 FROM Event.Speaker AS s WHERE s.EventId = @EventId AND s.UserId = u.UserId AND s.IsDeleted = 0) THEN 1 ELSE 0 END AS bit) AS IsSpeaker
            FROM dbo.UserDetails AS u
            WHERE u.OrgId = @ParishId AND (u.IsDeleted = 0 OR u.IsDeleted IS NULL)
              AND (@SearchPattern IS NULL OR u.FirstName LIKE @SearchPattern OR u.LastName LIKE @SearchPattern OR LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) LIKE @SearchPattern OR u.Email LIKE @SearchPattern)
            ORDER BY u.LastName ASC, u.FirstName ASC, u.UserId ASC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE
            SELECT u.UserId AS Id, LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) AS Name, u.Email,
                   CAST(CASE WHEN @Allowed = 1 AND EXISTS (SELECT 1 FROM Event.Speaker AS s WHERE s.EventId = @EventId AND s.UserId = u.UserId AND s.IsDeleted = 0) THEN 1 ELSE 0 END AS bit) AS IsSpeaker
            FROM dbo.UserDetails AS u
            WHERE u.OrgId = @ParishId AND (u.IsDeleted = 0 OR u.IsDeleted IS NULL)
              AND (@SearchPattern IS NULL OR u.FirstName LIKE @SearchPattern OR u.LastName LIKE @SearchPattern OR LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) LIKE @SearchPattern OR u.Email LIKE @SearchPattern)
            ORDER BY u.LastName DESC, u.FirstName DESC, u.UserId DESC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM dbo.UserDetails AS u
        WHERE u.OrgId = @ParishId AND (u.IsDeleted = 0 OR u.IsDeleted IS NULL)
          AND (@SearchPattern IS NULL OR u.FirstName LIKE @SearchPattern OR u.LastName LIKE @SearchPattern OR LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) LIKE @SearchPattern OR u.Email LIKE @SearchPattern)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 7   -- set the logo (NULL removes it): returns the previous FileName so the service removes that file
    BEGIN
        BEGIN TRY
            SELECT @Previous = LogoFileName, @NewId = Id FROM Event.Speaker WITH (UPDLOCK) WHERE Id = @Id AND EventId = @EventId AND IsDeleted = 0;
            IF @NewId IS NULL
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
                RETURN;
            END

            UPDATE Event.Speaker SET LogoFileName = @FileName, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND EventId = @EventId;

            COMMIT TRANSACTION;
            SELECT 1 AS Result, @Previous AS FileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 8   -- get the logo FileName (for serving): one result set, one row
    BEGIN
        SET @Previous = (SELECT s.LogoFileName FROM Event.Speaker AS s WHERE s.Id = @Id AND s.EventId = @EventId AND s.IsDeleted = 0 AND @Allowed = 1);
        SELECT CAST(CASE WHEN @Previous IS NULL THEN 0 ELSE 1 END AS int) AS Result, @Previous AS FileName;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Event.usp_Sponsor_Manage
    @ActionId        int,
    @ParishId        int            = NULL,
    @UserId          int            = NULL,
    @EventId         int            = NULL,
    @Id              int            = NULL,
    @Name            nvarchar(100)  = NULL,
    @SponsorshipType tinyint        = NULL,
    @DonationType    tinyint        = NULL,
    @Amount          decimal(18, 2) = NULL,
    @ItemName        nvarchar(150)  = NULL,
    @ItemCount       int            = NULL,
    @FileName        nvarchar(255)  = NULL,
    @PageNumber      int            = 1,
    @PageSize        int            = 10,
    @Search          nvarchar(100)  = NULL,
    @SortBy          nvarchar(50)   = NULL,
    @SortDescending  bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @SearchPattern nvarchar(202) = CASE WHEN @Search IS NULL OR LTRIM(RTRIM(@Search)) = N'' THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    DECLARE @Found bit = 0, @NewId int, @Previous nvarchar(255), @Allowed bit = 0, @Offset bigint = (CAST(@PageNumber AS bigint) - 1) * @PageSize;

    SET @Name = LTRIM(RTRIM(@Name));
    -- Only the fields of the chosen donation type are kept (the check constraint CK_Sponsor_Donation holds the same rule).
    SET @Amount = CASE WHEN @DonationType = 1 THEN @Amount END;
    SET @ItemName = CASE WHEN @DonationType = 2 THEN NULLIF(LTRIM(RTRIM(@ItemName)), N'') END;
    SET @ItemCount = CASE WHEN @DonationType = 2 THEN @ItemCount END;

    -- The write guard of ActionIds 1, 2, 3 and 6: lock the event row, then the event of the parish (0), the Completed lock (-6) and the module switch (-9).
    -- The transaction it opens is committed or rolled back by the branch of the action.
    IF @ActionId IN (1, 2, 3, 6)
    BEGIN
        BEGIN TRANSACTION;

        SELECT @Found = 1 FROM dbo.Event WITH (UPDLOCK) WHERE Id = @EventId AND OrgId = @ParishId AND IsDeleted = 0;
        IF @Found = 0
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
            RETURN;
        END

        IF Event.fn_EventIsCompleted(@EventId) = 1
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT -6 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Event.EventSetting WHERE EventId = @EventId AND SponsorsEnabled = 0)
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT -9 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
            RETURN;
        END
    END
    ELSE
        SET @Allowed = CASE WHEN EXISTS (SELECT 1 FROM dbo.Event WHERE Id = @EventId AND OrgId = @ParishId AND IsDeleted = 0) THEN 1 ELSE 0 END;

    IF @ActionId = 1        -- insert
    BEGIN
        BEGIN TRY
            INSERT INTO Event.Sponsor (EventId, Name, SponsorshipType, DonationType, Amount, ItemName, ItemCount, CreatedBy)
            VALUES (@EventId, @Name, @SponsorshipType, @DonationType, @Amount, @ItemName, @ItemCount, @UserId);
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            COMMIT TRANSACTION;
            SELECT @NewId AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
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
            UPDATE Event.Sponsor
            SET Name = @Name, SponsorshipType = @SponsorshipType, DonationType = @DonationType, Amount = @Amount, ItemName = @ItemName, ItemCount = @ItemCount,
                UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND EventId = @EventId AND IsDeleted = 0;
            SET @NewId = @@ROWCOUNT;

            COMMIT TRANSACTION;
            SELECT CASE WHEN @NewId = 0 THEN 0 ELSE 1 END AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- delete (soft)
    BEGIN
        BEGIN TRY
            UPDATE Event.Sponsor SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND EventId = @EventId AND IsDeleted = 0;
            SET @NewId = @@ROWCOUNT;

            COMMIT TRANSACTION;
            SELECT CASE WHEN @NewId = 0 THEN 0 ELSE 1 END AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 4   -- get by id
    BEGIN
        SELECT s.Id, s.Name, CAST(s.SponsorshipType AS int) AS SponsorshipType, CAST(s.DonationType AS int) AS DonationType, s.Amount, s.ItemName, s.ItemCount, s.LogoFileName
        FROM Event.Sponsor AS s
        WHERE s.Id = @Id AND s.EventId = @EventId AND s.IsDeleted = 0 AND @Allowed = 1;
    END
    ELSE IF @ActionId = 5   -- list: the event header, one page, then the total count (three result sets, one round trip)
    BEGIN
        SELECT e.Name AS EventName, Event.fn_EventIsCompleted(e.Id) AS IsCompleted, CAST(ISNULL(st.SponsorsEnabled, 1) AS bit) AS IsModuleEnabled
        FROM dbo.Event AS e
        LEFT JOIN Event.EventSetting AS st ON st.EventId = e.Id
        WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0;

        -- One statement per sort and direction, so each reads one index in its order (no sort operator); an unknown sort falls back to the name.
        IF @SortBy = N'sponsorshipType' AND @SortDescending = 1
            SELECT s.Id, s.Name, CAST(s.SponsorshipType AS int) AS SponsorshipType, CAST(s.DonationType AS int) AS DonationType, s.Amount, s.ItemName, s.ItemCount, s.LogoFileName
            FROM Event.Sponsor AS s
            WHERE s.EventId = @EventId AND s.IsDeleted = 0 AND @Allowed = 1 AND (@SearchPattern IS NULL OR s.Name LIKE @SearchPattern OR CASE s.SponsorshipType WHEN 1 THEN N'Title Sponsor' ELSE N'Associate Sponsor' END LIKE @SearchPattern OR CASE s.DonationType WHEN 1 THEN N'Amount' ELSE N'In Kind Gifts' END LIKE @SearchPattern
        OR (s.DonationType = 1 AND CONCAT(CONVERT(varchar(32), CAST(s.Amount AS money), 1), N' ', CAST(CAST(s.Amount AS decimal(19, 2)) AS varchar(32))) LIKE @SearchPattern) OR (s.DonationType = 2 AND CONCAT(CAST(s.ItemCount AS varchar(11)), N' x ', s.ItemName) LIKE @SearchPattern))
            ORDER BY s.SponsorshipType DESC, s.Name DESC, s.Id DESC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortBy = N'sponsorshipType'
            SELECT s.Id, s.Name, CAST(s.SponsorshipType AS int) AS SponsorshipType, CAST(s.DonationType AS int) AS DonationType, s.Amount, s.ItemName, s.ItemCount, s.LogoFileName
            FROM Event.Sponsor AS s
            WHERE s.EventId = @EventId AND s.IsDeleted = 0 AND @Allowed = 1 AND (@SearchPattern IS NULL OR s.Name LIKE @SearchPattern OR CASE s.SponsorshipType WHEN 1 THEN N'Title Sponsor' ELSE N'Associate Sponsor' END LIKE @SearchPattern OR CASE s.DonationType WHEN 1 THEN N'Amount' ELSE N'In Kind Gifts' END LIKE @SearchPattern
        OR (s.DonationType = 1 AND CONCAT(CONVERT(varchar(32), CAST(s.Amount AS money), 1), N' ', CAST(CAST(s.Amount AS decimal(19, 2)) AS varchar(32))) LIKE @SearchPattern) OR (s.DonationType = 2 AND CONCAT(CAST(s.ItemCount AS varchar(11)), N' x ', s.ItemName) LIKE @SearchPattern))
            ORDER BY s.SponsorshipType ASC, s.Name ASC, s.Id ASC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortDescending = 1
            SELECT s.Id, s.Name, CAST(s.SponsorshipType AS int) AS SponsorshipType, CAST(s.DonationType AS int) AS DonationType, s.Amount, s.ItemName, s.ItemCount, s.LogoFileName
            FROM Event.Sponsor AS s
            WHERE s.EventId = @EventId AND s.IsDeleted = 0 AND @Allowed = 1 AND (@SearchPattern IS NULL OR s.Name LIKE @SearchPattern OR CASE s.SponsorshipType WHEN 1 THEN N'Title Sponsor' ELSE N'Associate Sponsor' END LIKE @SearchPattern OR CASE s.DonationType WHEN 1 THEN N'Amount' ELSE N'In Kind Gifts' END LIKE @SearchPattern
        OR (s.DonationType = 1 AND CONCAT(CONVERT(varchar(32), CAST(s.Amount AS money), 1), N' ', CAST(CAST(s.Amount AS decimal(19, 2)) AS varchar(32))) LIKE @SearchPattern) OR (s.DonationType = 2 AND CONCAT(CAST(s.ItemCount AS varchar(11)), N' x ', s.ItemName) LIKE @SearchPattern))
            ORDER BY s.Name DESC, s.Id DESC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE
            SELECT s.Id, s.Name, CAST(s.SponsorshipType AS int) AS SponsorshipType, CAST(s.DonationType AS int) AS DonationType, s.Amount, s.ItemName, s.ItemCount, s.LogoFileName
            FROM Event.Sponsor AS s
            WHERE s.EventId = @EventId AND s.IsDeleted = 0 AND @Allowed = 1 AND (@SearchPattern IS NULL OR s.Name LIKE @SearchPattern OR CASE s.SponsorshipType WHEN 1 THEN N'Title Sponsor' ELSE N'Associate Sponsor' END LIKE @SearchPattern OR CASE s.DonationType WHEN 1 THEN N'Amount' ELSE N'In Kind Gifts' END LIKE @SearchPattern
        OR (s.DonationType = 1 AND CONCAT(CONVERT(varchar(32), CAST(s.Amount AS money), 1), N' ', CAST(CAST(s.Amount AS decimal(19, 2)) AS varchar(32))) LIKE @SearchPattern) OR (s.DonationType = 2 AND CONCAT(CAST(s.ItemCount AS varchar(11)), N' x ', s.ItemName) LIKE @SearchPattern))
            ORDER BY s.Name ASC, s.Id ASC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Event.Sponsor AS s
        WHERE s.EventId = @EventId AND s.IsDeleted = 0 AND @Allowed = 1 AND (@SearchPattern IS NULL OR s.Name LIKE @SearchPattern OR CASE s.SponsorshipType WHEN 1 THEN N'Title Sponsor' ELSE N'Associate Sponsor' END LIKE @SearchPattern OR CASE s.DonationType WHEN 1 THEN N'Amount' ELSE N'In Kind Gifts' END LIKE @SearchPattern
        OR (s.DonationType = 1 AND CONCAT(CONVERT(varchar(32), CAST(s.Amount AS money), 1), N' ', CAST(CAST(s.Amount AS decimal(19, 2)) AS varchar(32))) LIKE @SearchPattern) OR (s.DonationType = 2 AND CONCAT(CAST(s.ItemCount AS varchar(11)), N' x ', s.ItemName) LIKE @SearchPattern))
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- set the logo (NULL removes it): returns the previous FileName so the service removes that file
    BEGIN
        BEGIN TRY
            SELECT @Previous = LogoFileName, @NewId = Id FROM Event.Sponsor WITH (UPDLOCK) WHERE Id = @Id AND EventId = @EventId AND IsDeleted = 0;
            IF @NewId IS NULL
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result, CAST(NULL AS nvarchar(255)) AS FileName;
                RETURN;
            END

            UPDATE Event.Sponsor SET LogoFileName = @FileName, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND EventId = @EventId;

            COMMIT TRANSACTION;
            SELECT 1 AS Result, @Previous AS FileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 7   -- get the logo FileName (for serving): one result set, one row
    BEGIN
        SET @Previous = (SELECT s.LogoFileName FROM Event.Sponsor AS s WHERE s.Id = @Id AND s.EventId = @EventId AND s.IsDeleted = 0 AND @Allowed = 1);
        SELECT CAST(CASE WHEN @Previous IS NULL THEN 0 ELSE 1 END AS int) AS Result, @Previous AS FileName;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Event.usp_Ticket_Manage
    @ActionId        int,
    @ParishId        int            = NULL,
    @UserId          int            = NULL,
    @EventId         int            = NULL,
    @Id              int            = NULL,
    @TicketTypeId    int            = NULL,
    @IsPaid          bit            = NULL,
    @Price           decimal(18, 2) = NULL,
    @Quantity        int            = NULL,
    @Description     nvarchar(500)  = NULL,
    @SalesStartLocal datetime2(0)   = NULL,
    @SalesEndLocal   datetime2(0)   = NULL,
    @MinPerOrder     smallint       = NULL,
    @MaxPerOrder     smallint       = NULL,
    @PageNumber      int            = 1,
    @PageSize        int            = 10,
    @Search          nvarchar(100)  = NULL,
    @SortBy          nvarchar(50)   = NULL,
    @SortDescending  bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @SearchPattern nvarchar(202) = CASE WHEN @Search IS NULL OR LTRIM(RTRIM(@Search)) = N'' THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    DECLARE @Found bit = 0, @NewId int, @Allowed bit = 0, @Offset bigint = (CAST(@PageNumber AS bigint) - 1) * @PageSize, @Now datetime2(0) = SYSUTCDATETIME(),
            @TimeZoneId nvarchar(50), @EventEndsUtc datetime2(0), @Participants int, @SalesStartUtc datetime2(0), @SalesEndUtc datetime2(0), @OldEndUtc datetime2(0),
            @Barcode varchar(12), @Random varbinary(10) = CRYPT_GEN_RANDOM(10);

    SET @Description = NULLIF(LTRIM(RTRIM(@Description)), N'');
    -- A free ticket has no price (the check constraint CK_Ticket_Price holds the same rule).
    SET @Price = CASE WHEN @IsPaid = 1 THEN @Price ELSE 0 END;

    -- The write guard of ActionIds 1, 2 and 3: lock the event row, then the event of the parish (0), the Completed lock (-6) and the module switch (-9).
    -- The transaction it opens is committed or rolled back by the branch of the action.
    IF @ActionId IN (1, 2, 3)
    BEGIN
        BEGIN TRANSACTION;

        SELECT @Found = 1, @TimeZoneId = e.TimeZoneId, @EventEndsUtc = e.EndsAtUtc
        FROM dbo.Event AS e WITH (UPDLOCK)
        WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0;
        IF @Found = 0
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT 0 AS Result;
            RETURN;
        END

        IF Event.fn_EventIsCompleted(@EventId) = 1
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT -6 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Event.EventSetting WHERE EventId = @EventId AND RegistrationFormEnabled = 0)
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT -9 AS Result;
            RETURN;
        END

        SELECT @Participants = d.NumberOfParticipants FROM Event.EventDetail AS d WHERE d.EventId = @EventId;
        IF @ActionId IN (1, 2)
        BEGIN
            SET @SalesStartUtc = CAST(@SalesStartLocal AT TIME ZONE @TimeZoneId AT TIME ZONE N'UTC' AS datetime2(0));
            SET @SalesEndUtc = CAST(@SalesEndLocal AT TIME ZONE @TimeZoneId AT TIME ZONE N'UTC' AS datetime2(0));
        END
    END
    ELSE
        SET @Allowed = CASE WHEN EXISTS (SELECT 1 FROM dbo.Event WHERE Id = @EventId AND OrgId = @ParishId AND IsDeleted = 0) THEN 1 ELSE 0 END;

    IF @ActionId = 1        -- insert
    BEGIN
        BEGIN TRY
            IF NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @TicketTypeId AND OrgId = @ParishId AND NodeId = 8)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Result;
                RETURN;
            END

            IF @SalesEndUtc <= @Now OR @SalesEndUtc > @EventEndsUtc OR @SalesStartUtc >= @SalesEndUtc
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -5 AS Result;
                RETURN;
            END

            IF (SELECT COUNT(1) FROM (SELECT TOP (50) t.Id FROM Event.Ticket AS t WHERE t.EventId = @EventId AND t.IsDeleted = 0) AS l) >= 50
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -8 AS Result;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM Event.Ticket WITH (UPDLOCK, HOLDLOCK) WHERE EventId = @EventId AND TicketTypeId = @TicketTypeId AND IsDeleted = 0)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END

            IF @Quantity > 0 AND @Quantity + (SELECT ISNULL(SUM(CAST(t.Quantity AS bigint)), 0) FROM Event.Ticket AS t WHERE t.EventId = @EventId AND t.IsDeleted = 0 AND t.Quantity > 0) > @Participants
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -10 AS Result;
                RETURN;
            END

            -- The ticket code: "TK" and 10 characters of the Crockford base-32 alphabet (no I, L, O, U), one per random byte.
            SELECT @Barcode = 'TK' + STRING_AGG(SUBSTRING('0123456789ABCDEFGHJKMNPQRSTVWXYZ', (CAST(SUBSTRING(@Random, n.Position, 1) AS int) % 32) + 1, 1), '') WITHIN GROUP (ORDER BY n.Position)
            FROM (VALUES (1), (2), (3), (4), (5), (6), (7), (8), (9), (10)) AS n (Position);

            INSERT INTO Event.Ticket (EventId, TicketTypeId, IsPaid, Price, Quantity, Description, SalesStartUtc, SalesEndUtc, MinPerOrder, MaxPerOrder, Barcode, CreatedBy)
            VALUES (@EventId, @TicketTypeId, @IsPaid, @Price, @Quantity, @Description, @SalesStartUtc, @SalesEndUtc, @MinPerOrder, @MaxPerOrder, @Barcode, @UserId);
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            COMMIT TRANSACTION;
            SELECT @NewId AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627) AND ERROR_MESSAGE() LIKE N'%UX_Ticket_EventId_TicketTypeId%'
                SELECT -1 AS Result;
            ELSE
                THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- update
    BEGIN
        BEGIN TRY
            SELECT @OldEndUtc = t.SalesEndUtc FROM Event.Ticket AS t WITH (UPDLOCK) WHERE t.Id = @Id AND t.EventId = @EventId AND t.IsDeleted = 0;
            IF @OldEndUtc IS NULL
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            IF NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @TicketTypeId AND OrgId = @ParishId AND NodeId = 8)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Result;
                RETURN;
            END

            -- The end must be in the future only when it changes (an open sale keeps its period; a ticket whose sale has ended can still be corrected).
            IF (@SalesEndUtc <> @OldEndUtc AND @SalesEndUtc <= @Now) OR @SalesEndUtc > @EventEndsUtc OR @SalesStartUtc >= @SalesEndUtc
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -5 AS Result;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM Event.Ticket WITH (UPDLOCK, HOLDLOCK) WHERE EventId = @EventId AND TicketTypeId = @TicketTypeId AND IsDeleted = 0 AND Id <> @Id)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END

            IF @Quantity > 0 AND @Quantity + (SELECT ISNULL(SUM(CAST(t.Quantity AS bigint)), 0) FROM Event.Ticket AS t WHERE t.EventId = @EventId AND t.IsDeleted = 0 AND t.Quantity > 0 AND t.Id <> @Id) > @Participants
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -10 AS Result;
                RETURN;
            END

            UPDATE Event.Ticket
            SET TicketTypeId = @TicketTypeId, IsPaid = @IsPaid, Price = @Price, Quantity = @Quantity, Description = @Description, SalesStartUtc = @SalesStartUtc,
                SalesEndUtc = @SalesEndUtc, MinPerOrder = @MinPerOrder, MaxPerOrder = @MaxPerOrder, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND EventId = @EventId AND IsDeleted = 0;

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627) AND ERROR_MESSAGE() LIKE N'%UX_Ticket_EventId_TicketTypeId%'
                SELECT -1 AS Result;
            ELSE
                THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- delete (soft): the ticket and its live discounts
    BEGIN
        BEGIN TRY
            UPDATE Event.Ticket SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND EventId = @EventId AND IsDeleted = 0;
            SET @NewId = @@ROWCOUNT;

            IF @NewId > 0
                UPDATE Event.Discount SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE TicketId = @Id AND IsDeleted = 0;

            COMMIT TRANSACTION;
            SELECT CASE WHEN @NewId = 0 THEN 0 ELSE 1 END AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 4   -- get by id
    BEGIN
        SELECT t.Id, t.TicketTypeId, sd.Name, t.IsPaid, t.Price, t.Quantity, t.Description,
               CONVERT(char(10), CAST(t.SalesStartUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 23) AS SalesStartDate,
               CONVERT(char(5), CAST(t.SalesStartUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 108) AS SalesStartTime,
               CONVERT(char(10), CAST(t.SalesEndUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 23) AS SalesEndDate,
               CONVERT(char(5), CAST(t.SalesEndUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 108) AS SalesEndTime,
               CAST(t.MinPerOrder AS int) AS MinPerOrder, CAST(t.MaxPerOrder AS int) AS MaxPerOrder, t.Barcode
        FROM Event.Ticket AS t
        INNER JOIN dbo.Event AS e ON e.Id = t.EventId
        INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId
        WHERE t.Id = @Id AND t.EventId = @EventId AND t.IsDeleted = 0 AND e.OrgId = @ParishId AND e.IsDeleted = 0;
    END
    ELSE IF @ActionId = 5   -- list: the event header, one page, then the total count (three result sets, one round trip)
    BEGIN
        SELECT e.Name AS EventName, Event.fn_EventIsCompleted(e.Id) AS IsCompleted, CAST(ISNULL(st.RegistrationFormEnabled, 1) AS bit) AS IsModuleEnabled,
               d.NumberOfParticipants,
               CONVERT(char(10), CAST(e.EndsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 23) AS EventEndDate,
               CONVERT(char(5), CAST(e.EndsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 108) AS EventEndTime, e.TimeZoneId
        FROM dbo.Event AS e
        LEFT JOIN Event.EventSetting AS st ON st.EventId = e.Id
        LEFT JOIN Event.EventDetail AS d ON d.EventId = e.Id
        WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0;

        SELECT @TimeZoneId = e.TimeZoneId FROM dbo.Event AS e WHERE e.Id = @EventId AND @Allowed = 1;

        -- An event holds at most 50 live tickets: the page is the matching tickets of one event (the TOP (50) derived table reads them first, by a seek of
        -- UX_Ticket_EventId_TicketTypeId, so the plan never walks the tickets of other events), joined to their type by its primary key and sorted.
        -- The sort column comes from a fixed whitelist (name, price, salesStart); an unknown name falls back to the name; Id is the tie-breaker.
        SELECT t.Id, t.TicketTypeId, sd.Name, t.IsPaid, t.Price, t.Quantity, t.Description,
               CONVERT(char(10), CAST(t.SalesStartUtc AT TIME ZONE N'UTC' AT TIME ZONE @TimeZoneId AS datetime2(0)), 23) AS SalesStartDate,
               CONVERT(char(5), CAST(t.SalesStartUtc AT TIME ZONE N'UTC' AT TIME ZONE @TimeZoneId AS datetime2(0)), 108) AS SalesStartTime,
               CONVERT(char(10), CAST(t.SalesEndUtc AT TIME ZONE N'UTC' AT TIME ZONE @TimeZoneId AS datetime2(0)), 23) AS SalesEndDate,
               CONVERT(char(5), CAST(t.SalesEndUtc AT TIME ZONE N'UTC' AT TIME ZONE @TimeZoneId AS datetime2(0)), 108) AS SalesEndTime,
               CAST(t.MinPerOrder AS int) AS MinPerOrder, CAST(t.MaxPerOrder AS int) AS MaxPerOrder, t.Barcode,
               CAST(ISNULL(s.Sold, 0) AS int) AS SoldCount
        FROM (SELECT TOP (50) l.Id, l.TicketTypeId, l.IsPaid, l.Price, l.Quantity, l.Description, l.SalesStartUtc, l.SalesEndUtc, l.MinPerOrder, l.MaxPerOrder, l.Barcode
              FROM Event.Ticket AS l
              WHERE l.EventId = @EventId AND l.IsDeleted = 0 AND @Allowed = 1) AS t
        INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId
        -- Tickets sold: the attendees (one per seat) of the bookings that are not Cancelled, counted once per ticket of the event (a seek of IX_Attendee_EventId, then the primary key of Event.Booking);
        -- the same rule as the Remaining count of the booking pages. At most 50 tickets, so the grouped table is one small set joined to the page.
        LEFT JOIN (SELECT a.TicketId, COUNT_BIG(*) AS Sold
                   FROM Event.Attendee AS a
                   INNER JOIN Event.Booking AS b ON b.Id = a.BookingId
                   WHERE a.EventId = @EventId AND b.Status <> 3 AND @Allowed = 1
                   GROUP BY a.TicketId) AS s ON s.TicketId = t.Id
        WHERE sd.OrgId = @ParishId AND sd.NodeId = 8 AND (@SearchPattern IS NULL OR sd.Name LIKE @SearchPattern OR CASE WHEN t.Quantity = 0 THEN N'Unlimited' ELSE CAST(t.Quantity AS nvarchar(11)) END LIKE @SearchPattern OR CAST(ISNULL(s.Sold, 0) AS nvarchar(20)) LIKE @SearchPattern
        OR CASE WHEN t.IsPaid = 1 THEN CONCAT(CONVERT(varchar(32), CAST(t.Price AS money), 1), N' ', CAST(CAST(t.Price AS decimal(19, 2)) AS varchar(32))) ELSE N'Free' END LIKE @SearchPattern
        OR Event.fn_SearchDateText(CAST(t.SalesStartUtc AT TIME ZONE N'UTC' AT TIME ZONE @TimeZoneId AS datetime2(0)), 1) LIKE @SearchPattern OR Event.fn_SearchDateText(CAST(t.SalesEndUtc AT TIME ZONE N'UTC' AT TIME ZONE @TimeZoneId AS datetime2(0)), 1) LIKE @SearchPattern
        OR CONCAT(CAST(t.MinPerOrder AS varchar(5)), N' - ', CAST(t.MaxPerOrder AS varchar(5))) LIKE @SearchPattern OR t.Barcode LIKE @SearchPattern)
        ORDER BY CASE WHEN @SortBy = N'price' AND @SortDescending = 0 THEN t.Price END ASC,
                 CASE WHEN @SortBy = N'price' AND @SortDescending = 1 THEN t.Price END DESC,
                 CASE WHEN @SortBy = N'salesStart' AND @SortDescending = 0 THEN t.SalesStartUtc END ASC,
                 CASE WHEN @SortBy = N'salesStart' AND @SortDescending = 1 THEN t.SalesStartUtc END DESC,
                 CASE WHEN ISNULL(@SortBy, N'') NOT IN (N'price', N'salesStart') AND @SortDescending = 0 THEN sd.Name END ASC,
                 CASE WHEN ISNULL(@SortBy, N'') NOT IN (N'price', N'salesStart') AND @SortDescending = 1 THEN sd.Name END DESC,
                 CASE WHEN @SortDescending = 0 THEN t.Id END ASC,
                 CASE WHEN @SortDescending = 1 THEN t.Id END DESC
        OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Event.Ticket AS t
        INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId
        WHERE t.EventId = @EventId AND t.IsDeleted = 0 AND @Allowed = 1 AND sd.OrgId = @ParishId AND sd.NodeId = 8 AND (@SearchPattern IS NULL OR sd.Name LIKE @SearchPattern OR CASE WHEN t.Quantity = 0 THEN N'Unlimited' ELSE CAST(t.Quantity AS nvarchar(11)) END LIKE @SearchPattern OR CAST((SELECT COUNT_BIG(*) FROM Event.Attendee AS a INNER JOIN Event.Booking AS b ON b.Id = a.BookingId WHERE a.TicketId = t.Id AND a.EventId = @EventId AND b.Status <> 3) AS nvarchar(20)) LIKE @SearchPattern
        OR CASE WHEN t.IsPaid = 1 THEN CONCAT(CONVERT(varchar(32), CAST(t.Price AS money), 1), N' ', CAST(CAST(t.Price AS decimal(19, 2)) AS varchar(32))) ELSE N'Free' END LIKE @SearchPattern
        OR Event.fn_SearchDateText(CAST(t.SalesStartUtc AT TIME ZONE N'UTC' AT TIME ZONE @TimeZoneId AS datetime2(0)), 1) LIKE @SearchPattern OR Event.fn_SearchDateText(CAST(t.SalesEndUtc AT TIME ZONE N'UTC' AT TIME ZONE @TimeZoneId AS datetime2(0)), 1) LIKE @SearchPattern
        OR CONCAT(CAST(t.MinPerOrder AS varchar(5)), N' - ', CAST(t.MaxPerOrder AS varchar(5))) LIKE @SearchPattern OR t.Barcode LIKE @SearchPattern)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- ticket types: seed node 8 once (the default set of script 080), then the ticket types of the parish
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Event.SupportDataSeed WHERE OrgId = @ParishId AND NodeId = 8)
        BEGIN
            BEGIN TRY
                BEGIN TRANSACTION;

                IF NOT EXISTS (SELECT 1 FROM Event.SupportDataSeed WITH (UPDLOCK, HOLDLOCK) WHERE OrgId = @ParishId AND NodeId = 8)
                BEGIN
                    INSERT INTO Event.SupportDataSeed (OrgId, NodeId) VALUES (@ParishId, 8);

                    INSERT INTO Event.SupportData (OrgId, NodeId, Name)
                    SELECT @ParishId, 8, d.Name
                    FROM (VALUES (N'General Admission'), (N'VIP'), (N'Early Bird'), (N'Student')) AS d (Name)
                    WHERE NOT EXISTS (SELECT 1 FROM Event.SupportData AS s WHERE s.OrgId = @ParishId AND s.NodeId = 8 AND s.Name = d.Name);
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

        SELECT TOP (500) s.Id, s.Name
        FROM Event.SupportData AS s
        WHERE s.OrgId = @ParishId AND s.NodeId = 8
        ORDER BY s.Name, s.Id;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Event.usp_Discount_Manage
    @ActionId       int,
    @ParishId       int            = NULL,
    @UserId         int            = NULL,
    @EventId        int            = NULL,
    @Id             int            = NULL,
    @TicketId       int            = NULL,
    @Code           nvarchar(30)   = NULL,
    @OfferType      tinyint        = NULL,
    @BuyQuantity    smallint       = NULL,
    @GetQuantity    smallint       = NULL,
    @Value          decimal(18, 2) = NULL,
    @AppliesTo      tinyint        = NULL,
    @TicketNumbers  nvarchar(30)   = NULL,
    @ValidFrom      date           = NULL,
    @ValidTo        date           = NULL,
    @UsageLimit     int            = NULL,
    @Quantity       int            = NULL,
    @PageNumber     int            = 1,
    @PageSize       int            = 10,
    @Search         nvarchar(100)  = NULL,
    @SortBy         nvarchar(50)   = NULL,
    @SortDescending bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @SearchPattern nvarchar(202) = CASE WHEN @Search IS NULL OR LTRIM(RTRIM(@Search)) = N'' THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    DECLARE @Found bit = 0, @NewId int, @Allowed bit = 0, @Offset bigint = (CAST(@PageNumber AS bigint) - 1) * @PageSize,
            @TicketPaid bit, @TicketPrice decimal(18, 2), @TicketQuantity int, @TicketName nvarchar(50), @MinPerOrder smallint, @MaxPerOrder smallint,
            @TimeZoneId nvarchar(50), @DiscountsOn bit, @Today date;
    DECLARE @Ranges TABLE (FromNumber int NOT NULL PRIMARY KEY, ToNumber int NOT NULL);

    SET @Code = LTRIM(RTRIM(@Code));
    -- Only the fields of the chosen offer type are kept (the check constraint CK_Discount_Offer holds the same rule).
    SET @BuyQuantity = CASE WHEN @OfferType = 1 THEN @BuyQuantity END;
    SET @GetQuantity = CASE WHEN @OfferType = 1 THEN @GetQuantity END;
    SET @Value = CASE WHEN @OfferType IN (2, 3) THEN @Value END;
    SET @AppliesTo = CASE WHEN @OfferType IN (2, 3) THEN @AppliesTo END;
    SET @TicketNumbers = CASE WHEN @AppliesTo IN (2, 3) THEN REPLACE(@TicketNumbers, N' ', N'') END;

    -- The write guard of ActionIds 1, 2 and 3: lock the event row, then the event of the parish (0), the Completed lock (-6) and the module switch (-9).
    -- The transaction it opens is committed or rolled back by the branch of the action.
    IF @ActionId IN (1, 2, 3)
    BEGIN
        BEGIN TRANSACTION;

        SELECT @Found = 1 FROM dbo.Event WITH (UPDLOCK) WHERE Id = @EventId AND OrgId = @ParishId AND IsDeleted = 0;
        IF @Found = 0
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT 0 AS Result;
            RETURN;
        END

        IF Event.fn_EventIsCompleted(@EventId) = 1
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT -6 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Event.EventSetting WHERE EventId = @EventId AND DiscountsEnabled = 0)
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT -9 AS Result;
            RETURN;
        END
    END
    ELSE
        SET @Allowed = CASE WHEN EXISTS (SELECT 1 FROM dbo.Event WHERE Id = @EventId AND OrgId = @ParishId AND IsDeleted = 0) THEN 1 ELSE 0 END;

    IF @ActionId IN (1, 2)  -- insert or update: the same rules, then the row and its ranges
    BEGIN
        BEGIN TRY
            IF @ActionId = 2 AND NOT EXISTS (SELECT 1 FROM Event.Discount WITH (UPDLOCK) WHERE Id = @Id AND EventId = @EventId AND IsDeleted = 0)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            SELECT @TicketPaid = t.IsPaid, @TicketPrice = t.Price, @TicketQuantity = t.Quantity
            FROM Event.Ticket AS t WITH (UPDLOCK)
            WHERE t.Id = @TicketId AND t.EventId = @EventId AND t.IsDeleted = 0;
            IF @TicketPaid IS NULL
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Result;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM Event.Discount WITH (UPDLOCK, HOLDLOCK) WHERE EventId = @EventId AND Code = @Code AND IsDeleted = 0 AND Id <> ISNULL(@Id, 0))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END

            IF @TicketPaid = 0 OR (@OfferType = 2 AND @Value >= @TicketPrice)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -12 AS Result;
                RETURN;
            END

            -- The ticket numbers as ranges: all (offer 1, or applies to all), a list (one row per distinct number) or one range "a-b".
            IF @OfferType = 1 OR @AppliesTo = 1
                INSERT INTO @Ranges (FromNumber, ToNumber) VALUES (1, 2147483647);
            ELSE IF @AppliesTo = 2
                INSERT INTO @Ranges (FromNumber, ToNumber)
                SELECT DISTINCT TRY_CAST(s.value AS int), TRY_CAST(s.value AS int) FROM STRING_SPLIT(@TicketNumbers, N',') AS s WHERE TRY_CAST(s.value AS int) >= 1;
            ELSE IF @AppliesTo = 3
                INSERT INTO @Ranges (FromNumber, ToNumber)
                SELECT TRY_CAST(LEFT(@TicketNumbers, CHARINDEX(N'-', @TicketNumbers) - 1) AS int), TRY_CAST(SUBSTRING(@TicketNumbers, CHARINDEX(N'-', @TicketNumbers) + 1, 10) AS int)
                WHERE CHARINDEX(N'-', @TicketNumbers) > 1;

            IF @AppliesTo IN (2, 3) AND @TicketQuantity > 0 AND EXISTS (SELECT 1 FROM @Ranges WHERE ToNumber > @TicketQuantity)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -13 AS Result;
                RETURN;
            END

            -- A ticket number has at most one live discount of its ticket (whatever the validity): the ranges of the other live discounts must not meet these.
            IF EXISTS (SELECT 1
                       FROM Event.Discount AS d
                       INNER JOIN Event.DiscountRange AS x ON x.DiscountId = d.Id
                       INNER JOIN @Ranges AS r ON x.FromNumber <= r.ToNumber AND r.FromNumber <= x.ToNumber
                       WHERE d.TicketId = @TicketId AND d.IsDeleted = 0 AND d.Id <> ISNULL(@Id, 0))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -11 AS Result;
                RETURN;
            END

            IF @ActionId = 1
            BEGIN
                INSERT INTO Event.Discount (EventId, TicketId, Code, OfferType, BuyQuantity, GetQuantity, Value, AppliesTo, TicketNumbers, ValidFrom, ValidTo, UsageLimit, CreatedBy)
                VALUES (@EventId, @TicketId, @Code, @OfferType, @BuyQuantity, @GetQuantity, @Value, @AppliesTo, @TicketNumbers, @ValidFrom, @ValidTo, @UsageLimit, @UserId);
                SET @NewId = CAST(SCOPE_IDENTITY() AS int);
            END
            ELSE
            BEGIN
                UPDATE Event.Discount
                SET TicketId = @TicketId, Code = @Code, OfferType = @OfferType, BuyQuantity = @BuyQuantity, GetQuantity = @GetQuantity, Value = @Value, AppliesTo = @AppliesTo,
                    TicketNumbers = @TicketNumbers, ValidFrom = @ValidFrom, ValidTo = @ValidTo, UsageLimit = @UsageLimit, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @Id AND EventId = @EventId AND IsDeleted = 0;
                DELETE FROM Event.DiscountRange WHERE DiscountId = @Id;
                SET @NewId = @Id;
            END

            INSERT INTO Event.DiscountRange (DiscountId, FromNumber, ToNumber) SELECT @NewId, r.FromNumber, r.ToNumber FROM @Ranges AS r;

            COMMIT TRANSACTION;
            SELECT CASE WHEN @ActionId = 1 THEN @NewId ELSE 1 END AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627) AND ERROR_MESSAGE() LIKE N'%UX_Discount_EventId_Code%'
                SELECT -1 AS Result;
            ELSE
                THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- delete (soft)
    BEGIN
        BEGIN TRY
            UPDATE Event.Discount SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND EventId = @EventId AND IsDeleted = 0;
            SET @NewId = @@ROWCOUNT;

            COMMIT TRANSACTION;
            SELECT CASE WHEN @NewId = 0 THEN 0 ELSE 1 END AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 4   -- get by id
    BEGIN
        SELECT d.Id, d.Code, d.TicketId, sd.Name AS TicketName, CAST(d.OfferType AS int) AS OfferType, CAST(d.BuyQuantity AS int) AS BuyQuantity,
               CAST(d.GetQuantity AS int) AS GetQuantity, d.Value, CAST(d.AppliesTo AS int) AS AppliesTo, d.TicketNumbers,
               CONVERT(char(10), d.ValidFrom, 23) AS ValidFrom, CONVERT(char(10), d.ValidTo, 23) AS ValidTo, d.UsageLimit
        FROM Event.Discount AS d
        INNER JOIN Event.Ticket AS t ON t.Id = d.TicketId
        INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId
        WHERE d.Id = @Id AND d.EventId = @EventId AND d.IsDeleted = 0 AND @Allowed = 1;
    END
    ELSE IF @ActionId = 5   -- list: the event header, one page, then the total count (three result sets, one round trip)
    BEGIN
        SELECT e.Name AS EventName, Event.fn_EventIsCompleted(e.Id) AS IsCompleted, CAST(ISNULL(st.DiscountsEnabled, 1) AS bit) AS IsModuleEnabled
        FROM dbo.Event AS e
        LEFT JOIN Event.EventSetting AS st ON st.EventId = e.Id
        WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0;

        -- One statement per direction, so each reads UX_Discount_EventId_Code in its order (no sort operator); the code is unique among the live discounts of the
        -- event, so it is its own tie-breaker. The page rows are joined to their ticket and its type by primary key for the ticket name.
        IF @SortDescending = 1
            SELECT p.Id, p.Code, p.TicketId, sd.Name AS TicketName, CAST(p.OfferType AS int) AS OfferType, CAST(p.BuyQuantity AS int) AS BuyQuantity,
                   CAST(p.GetQuantity AS int) AS GetQuantity, p.Value, CAST(p.AppliesTo AS int) AS AppliesTo, p.TicketNumbers,
                   CONVERT(char(10), p.ValidFrom, 23) AS ValidFrom, CONVERT(char(10), p.ValidTo, 23) AS ValidTo, p.UsageLimit
            FROM (SELECT d.Id, d.Code, d.TicketId, d.OfferType, d.BuyQuantity, d.GetQuantity, d.Value, d.AppliesTo, d.TicketNumbers, d.ValidFrom, d.ValidTo, d.UsageLimit
                  FROM Event.Discount AS d
                  WHERE d.EventId = @EventId AND d.IsDeleted = 0 AND @Allowed = 1 AND (@SearchPattern IS NULL OR d.Code LIKE @SearchPattern OR CASE d.OfferType WHEN 1 THEN N'Buy X Get Y Free' WHEN 2 THEN N'Reduction' ELSE N'Percentage' END LIKE @SearchPattern
                       OR EXISTS (SELECT 1 FROM Event.Ticket AS dt INNER JOIN Event.SupportData AS ds ON ds.Id = dt.TicketTypeId WHERE dt.Id = d.TicketId AND ds.Name LIKE @SearchPattern)
                       OR CASE d.OfferType WHEN 1 THEN CONCAT(N'Buy ', CAST(d.BuyQuantity AS varchar(5)), N' Get ', CAST(d.GetQuantity AS varchar(5)), N' Free')
                                           WHEN 3 THEN CONCAT(CONVERT(varchar(32), CAST(d.Value AS float)), N'%') ELSE CONCAT(CONVERT(varchar(32), CAST(d.Value AS money), 1), N' ', CAST(CAST(d.Value AS decimal(19, 2)) AS varchar(32))) END LIKE @SearchPattern
                       OR CASE WHEN d.AppliesTo IN (2, 3) THEN d.TicketNumbers ELSE N'All Tickets' END LIKE @SearchPattern
                       OR (d.ValidFrom IS NOT NULL OR d.ValidTo IS NOT NULL) AND CONCAT(ISNULL(CONVERT(nvarchar(10), d.ValidFrom, 101), N'-'), N' - ', ISNULL(CONVERT(nvarchar(10), d.ValidTo, 101), N'-')) LIKE @SearchPattern)
                  ORDER BY d.Code DESC
                  OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY) AS p
            INNER JOIN Event.Ticket AS t ON t.Id = p.TicketId
            INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId
            ORDER BY p.Code DESC
            OPTION (RECOMPILE);
        ELSE
            SELECT p.Id, p.Code, p.TicketId, sd.Name AS TicketName, CAST(p.OfferType AS int) AS OfferType, CAST(p.BuyQuantity AS int) AS BuyQuantity,
                   CAST(p.GetQuantity AS int) AS GetQuantity, p.Value, CAST(p.AppliesTo AS int) AS AppliesTo, p.TicketNumbers,
                   CONVERT(char(10), p.ValidFrom, 23) AS ValidFrom, CONVERT(char(10), p.ValidTo, 23) AS ValidTo, p.UsageLimit
            FROM (SELECT d.Id, d.Code, d.TicketId, d.OfferType, d.BuyQuantity, d.GetQuantity, d.Value, d.AppliesTo, d.TicketNumbers, d.ValidFrom, d.ValidTo, d.UsageLimit
                  FROM Event.Discount AS d
                  WHERE d.EventId = @EventId AND d.IsDeleted = 0 AND @Allowed = 1 AND (@SearchPattern IS NULL OR d.Code LIKE @SearchPattern OR CASE d.OfferType WHEN 1 THEN N'Buy X Get Y Free' WHEN 2 THEN N'Reduction' ELSE N'Percentage' END LIKE @SearchPattern
                       OR EXISTS (SELECT 1 FROM Event.Ticket AS dt INNER JOIN Event.SupportData AS ds ON ds.Id = dt.TicketTypeId WHERE dt.Id = d.TicketId AND ds.Name LIKE @SearchPattern)
                       OR CASE d.OfferType WHEN 1 THEN CONCAT(N'Buy ', CAST(d.BuyQuantity AS varchar(5)), N' Get ', CAST(d.GetQuantity AS varchar(5)), N' Free')
                                           WHEN 3 THEN CONCAT(CONVERT(varchar(32), CAST(d.Value AS float)), N'%') ELSE CONCAT(CONVERT(varchar(32), CAST(d.Value AS money), 1), N' ', CAST(CAST(d.Value AS decimal(19, 2)) AS varchar(32))) END LIKE @SearchPattern
                       OR CASE WHEN d.AppliesTo IN (2, 3) THEN d.TicketNumbers ELSE N'All Tickets' END LIKE @SearchPattern
                       OR (d.ValidFrom IS NOT NULL OR d.ValidTo IS NOT NULL) AND CONCAT(ISNULL(CONVERT(nvarchar(10), d.ValidFrom, 101), N'-'), N' - ', ISNULL(CONVERT(nvarchar(10), d.ValidTo, 101), N'-')) LIKE @SearchPattern)
                  ORDER BY d.Code ASC
                  OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY) AS p
            INNER JOIN Event.Ticket AS t ON t.Id = p.TicketId
            INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId
            ORDER BY p.Code ASC
            OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Event.Discount AS d
        WHERE d.EventId = @EventId AND d.IsDeleted = 0 AND @Allowed = 1 AND (@SearchPattern IS NULL OR d.Code LIKE @SearchPattern OR CASE d.OfferType WHEN 1 THEN N'Buy X Get Y Free' WHEN 2 THEN N'Reduction' ELSE N'Percentage' END LIKE @SearchPattern
                       OR EXISTS (SELECT 1 FROM Event.Ticket AS dt INNER JOIN Event.SupportData AS ds ON ds.Id = dt.TicketTypeId WHERE dt.Id = d.TicketId AND ds.Name LIKE @SearchPattern)
                       OR CASE d.OfferType WHEN 1 THEN CONCAT(N'Buy ', CAST(d.BuyQuantity AS varchar(5)), N' Get ', CAST(d.GetQuantity AS varchar(5)), N' Free')
                                           WHEN 3 THEN CONCAT(CONVERT(varchar(32), CAST(d.Value AS float)), N'%') ELSE CONCAT(CONVERT(varchar(32), CAST(d.Value AS money), 1), N' ', CAST(CAST(d.Value AS decimal(19, 2)) AS varchar(32))) END LIKE @SearchPattern
                       OR CASE WHEN d.AppliesTo IN (2, 3) THEN d.TicketNumbers ELSE N'All Tickets' END LIKE @SearchPattern
                       OR (d.ValidFrom IS NOT NULL OR d.ValidTo IS NOT NULL) AND CONCAT(ISNULL(CONVERT(nvarchar(10), d.ValidFrom, 101), N'-'), N' - ', ISNULL(CONVERT(nvarchar(10), d.ValidTo, 101), N'-')) LIKE @SearchPattern)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- ticket options of the discount form: the live tickets of the event (at most 50)
    BEGIN
        SELECT t.Id, sd.Name, t.IsPaid, t.Price, t.Quantity
        FROM Event.Ticket AS t
        INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId
        WHERE t.EventId = @EventId AND t.IsDeleted = 0 AND @Allowed = 1
        ORDER BY sd.Name, t.Id;
    END
    ELSE IF @ActionId = 7   -- price preview of one order of a ticket
    BEGIN
        SELECT @TicketName = sd.Name, @TicketPrice = t.Price, @MinPerOrder = t.MinPerOrder, @MaxPerOrder = t.MaxPerOrder, @TimeZoneId = e.TimeZoneId,
               @DiscountsOn = CAST(ISNULL(st.DiscountsEnabled, 1) AS bit)
        FROM dbo.Event AS e
        INNER JOIN Event.Ticket AS t ON t.EventId = e.Id
        INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId
        LEFT JOIN Event.EventSetting AS st ON st.EventId = e.Id
        WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0 AND t.Id = @TicketId AND t.IsDeleted = 0;

        IF @TicketName IS NULL
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF @Quantity < @MinPerOrder OR @Quantity > @MaxPerOrder
        BEGIN
            SELECT -14 AS Result, @TicketName AS TicketName, @TicketPrice AS UnitPrice, @Quantity AS Quantity;
            RETURN;
        END

        SET @Today = CAST(SYSUTCDATETIME() AT TIME ZONE N'UTC' AT TIME ZONE @TimeZoneId AS date);
        DECLARE @FirstNumber int = ISNULL((SELECT MAX(a.TicketNumber) FROM Event.Attendee AS a WHERE a.TicketId = @TicketId), 0) + 1;

        SELECT 1 AS Result, @TicketName AS TicketName, @TicketPrice AS UnitPrice, @Quantity AS Quantity, @TicketPrice * @Quantity AS TicketAmount,
               CAST(ISNULL(SUM(f.Amount), 0) AS decimal(18, 2)) AS DiscountAmount, CAST(@TicketPrice * @Quantity - ISNULL(SUM(f.Amount), 0) AS decimal(18, 2)) AS TotalAmount,
               STRING_AGG(f.Code, N', ') WITHIN GROUP (ORDER BY f.Code) AS DiscountCodes
        FROM Event.fn_TicketOrderDiscount(@TicketId, @TicketPrice, @FirstNumber, @Quantity, @Today, @DiscountsOn) AS f;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Event.usp_Invitation_Manage
    @ActionId       int,
    @ParishId       int            = NULL,
    @UserId         int            = NULL,
    @EventId        int            = NULL,
    @Id             int            = NULL,
    @Subject        nvarchar(150)  = NULL,
    @Message        nvarchar(2000) = NULL,
    @Recipients     nvarchar(max)  = NULL,
    @PageNumber     int            = 1,
    @PageSize       int            = 10,
    @Search         nvarchar(100)  = NULL,
    @SortBy         nvarchar(50)   = NULL,
    @SortDescending bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @SearchPattern nvarchar(202) = CASE WHEN @Search IS NULL OR LTRIM(RTRIM(@Search)) = N'' THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    DECLARE @Found bit = 0, @NewId int, @Allowed bit = 0, @Offset bigint = (CAST(@PageNumber AS bigint) - 1) * @PageSize;
    DECLARE @List TABLE (Email nvarchar(255) NOT NULL PRIMARY KEY);

    SET @Subject = LTRIM(RTRIM(@Subject));
    SET @Message = NULLIF(LTRIM(RTRIM(@Message)), N'');
    IF @ActionId IN (1, 2)
        INSERT INTO @List (Email)
        SELECT DISTINCT CAST(LTRIM(RTRIM(s.value)) AS nvarchar(255)) FROM STRING_SPLIT(@Recipients, N',') AS s WHERE LTRIM(RTRIM(s.value)) <> N'';

    IF @ActionId = 1        -- insert the invitation and its recipients (all Not Sent)
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @Found = 1 FROM dbo.Event WITH (UPDLOCK) WHERE Id = @EventId AND OrgId = @ParishId AND IsDeleted = 0;
            IF @Found = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            IF Event.fn_EventIsCompleted(@EventId) = 1
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -6 AS Result;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM Event.InvitationRecipient AS r WITH (UPDLOCK, HOLDLOCK) INNER JOIN @List AS l ON l.Email = r.Email WHERE r.EventId = @EventId)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END

            INSERT INTO Event.Invitation (EventId, Subject, Message, CreatedBy) VALUES (@EventId, @Subject, @Message, @UserId);
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            INSERT INTO Event.InvitationRecipient (InvitationId, EventId, Email) SELECT @NewId, @EventId, l.Email FROM @List AS l;

            COMMIT TRANSACTION;
            SELECT @NewId AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627)
                SELECT -1 AS Result;
            ELSE
                THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- mark the recipients the mail service sent
    BEGIN
        UPDATE r
        SET Status = 2, SentAt = SYSUTCDATETIME()
        FROM Event.InvitationRecipient AS r
        INNER JOIN @List AS l ON l.Email = r.Email
        WHERE r.InvitationId = @Id AND r.EventId = @EventId
          AND EXISTS (SELECT 1 FROM dbo.Event AS e WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0);

        SELECT @@ROWCOUNT AS Result;
    END
    ELSE IF @ActionId = 3   -- list: the event header, one page of the recipients, then the total count (three result sets, one round trip)
    BEGIN
        SELECT e.Name AS EventName, Event.fn_EventIsCompleted(e.Id) AS IsCompleted, CAST(1 AS bit) AS IsModuleEnabled
        FROM dbo.Event AS e
        WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0;

        SET @Allowed = CASE WHEN EXISTS (SELECT 1 FROM dbo.Event WHERE Id = @EventId AND OrgId = @ParishId AND IsDeleted = 0) THEN 1 ELSE 0 END;

        -- One statement per sort and direction, so each reads one index in its order (no sort operator); the page rows are joined to their invitation by its
        -- primary key for the subject and the date. An unknown sort falls back to the newest first.
        IF @SortBy = N'email' AND @SortDescending = 1
            SELECT p.Id, p.InvitationId, p.Email, i.Subject, CAST(p.Status AS int) AS Status, p.SentAt, i.CreatedAt
            FROM (SELECT r.Id, r.InvitationId, r.Email, r.Status, r.SentAt
                  FROM Event.InvitationRecipient AS r
                  WHERE r.EventId = @EventId AND @Allowed = 1 AND (@SearchPattern IS NULL OR r.Email LIKE @SearchPattern OR CASE WHEN r.Status = 2 THEN N'Sent' ELSE N'Not Sent' END LIKE @SearchPattern OR Event.fn_SearchDateText(CAST(r.SentAt AS datetime2(0)), 1) LIKE @SearchPattern
                         OR EXISTS (SELECT 1 FROM Event.Invitation AS i WHERE i.Id = r.InvitationId AND (i.Subject LIKE @SearchPattern OR Event.fn_SearchDateText(CAST(i.CreatedAt AS datetime2(0)), 1) LIKE @SearchPattern)))
                  ORDER BY r.Email DESC
                  OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY) AS p
            INNER JOIN Event.Invitation AS i ON i.Id = p.InvitationId
            ORDER BY p.Email DESC
            OPTION (RECOMPILE);
        ELSE IF @SortBy = N'email'
            SELECT p.Id, p.InvitationId, p.Email, i.Subject, CAST(p.Status AS int) AS Status, p.SentAt, i.CreatedAt
            FROM (SELECT r.Id, r.InvitationId, r.Email, r.Status, r.SentAt
                  FROM Event.InvitationRecipient AS r
                  WHERE r.EventId = @EventId AND @Allowed = 1 AND (@SearchPattern IS NULL OR r.Email LIKE @SearchPattern OR CASE WHEN r.Status = 2 THEN N'Sent' ELSE N'Not Sent' END LIKE @SearchPattern OR Event.fn_SearchDateText(CAST(r.SentAt AS datetime2(0)), 1) LIKE @SearchPattern
                         OR EXISTS (SELECT 1 FROM Event.Invitation AS i WHERE i.Id = r.InvitationId AND (i.Subject LIKE @SearchPattern OR Event.fn_SearchDateText(CAST(i.CreatedAt AS datetime2(0)), 1) LIKE @SearchPattern)))
                  ORDER BY r.Email ASC
                  OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY) AS p
            INNER JOIN Event.Invitation AS i ON i.Id = p.InvitationId
            ORDER BY p.Email ASC
            OPTION (RECOMPILE);
        ELSE IF @SortBy = N'createdAt' AND @SortDescending = 0
            SELECT p.Id, p.InvitationId, p.Email, i.Subject, CAST(p.Status AS int) AS Status, p.SentAt, i.CreatedAt
            FROM (SELECT r.Id, r.InvitationId, r.Email, r.Status, r.SentAt
                  FROM Event.InvitationRecipient AS r
                  WHERE r.EventId = @EventId AND @Allowed = 1 AND (@SearchPattern IS NULL OR r.Email LIKE @SearchPattern OR CASE WHEN r.Status = 2 THEN N'Sent' ELSE N'Not Sent' END LIKE @SearchPattern OR Event.fn_SearchDateText(CAST(r.SentAt AS datetime2(0)), 1) LIKE @SearchPattern
                         OR EXISTS (SELECT 1 FROM Event.Invitation AS i WHERE i.Id = r.InvitationId AND (i.Subject LIKE @SearchPattern OR Event.fn_SearchDateText(CAST(i.CreatedAt AS datetime2(0)), 1) LIKE @SearchPattern)))
                  ORDER BY r.Id ASC
                  OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY) AS p
            INNER JOIN Event.Invitation AS i ON i.Id = p.InvitationId
            ORDER BY p.Id ASC
            OPTION (RECOMPILE);
        ELSE
            SELECT p.Id, p.InvitationId, p.Email, i.Subject, CAST(p.Status AS int) AS Status, p.SentAt, i.CreatedAt
            FROM (SELECT r.Id, r.InvitationId, r.Email, r.Status, r.SentAt
                  FROM Event.InvitationRecipient AS r
                  WHERE r.EventId = @EventId AND @Allowed = 1 AND (@SearchPattern IS NULL OR r.Email LIKE @SearchPattern OR CASE WHEN r.Status = 2 THEN N'Sent' ELSE N'Not Sent' END LIKE @SearchPattern OR Event.fn_SearchDateText(CAST(r.SentAt AS datetime2(0)), 1) LIKE @SearchPattern
                         OR EXISTS (SELECT 1 FROM Event.Invitation AS i WHERE i.Id = r.InvitationId AND (i.Subject LIKE @SearchPattern OR Event.fn_SearchDateText(CAST(i.CreatedAt AS datetime2(0)), 1) LIKE @SearchPattern)))
                  ORDER BY r.Id DESC
                  OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY) AS p
            INNER JOIN Event.Invitation AS i ON i.Id = p.InvitationId
            ORDER BY p.Id DESC
            OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Event.InvitationRecipient AS r
        WHERE r.EventId = @EventId AND @Allowed = 1 AND (@SearchPattern IS NULL OR r.Email LIKE @SearchPattern OR CASE WHEN r.Status = 2 THEN N'Sent' ELSE N'Not Sent' END LIKE @SearchPattern OR Event.fn_SearchDateText(CAST(r.SentAt AS datetime2(0)), 1) LIKE @SearchPattern
                         OR EXISTS (SELECT 1 FROM Event.Invitation AS i WHERE i.Id = r.InvitationId AND (i.Subject LIKE @SearchPattern OR Event.fn_SearchDateText(CAST(i.CreatedAt AS datetime2(0)), 1) LIKE @SearchPattern)))
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 4   -- the event header of the share page
    BEGIN
        SELECT e.Name AS EventName, Event.fn_EventIsCompleted(e.Id) AS IsCompleted
        FROM dbo.Event AS e
        WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

GO

-- ============================================================
-- Script: 532_Event_SearchAllColumns_EventManage.sql
-- ============================================================
GO
-- Event.usp_Event_Manage: the search box of the Events grid (ActionId 5) matches every column the grid shows, anywhere in the text and in any case (script 168 is the model): event name, location, category and status names,
-- start and end as the grid shows them (d MMM yyyy, h:mm a, in the event time zone; also MM/DD/YYYY and YYYY-MM-DD), the registered count and the checklist "done / total" (or "-"). The coordinator picker (ActionId 8) matches the name and email.
-- The text is escaped (a typed %, _ or [ is an ordinary character) and the same text is added to the one @Where used by the page and the total count. Nothing else changes: parameters, result sets, tabs, sorting, paging
-- and every other ActionId as in script 148_Event_Currency_LegacyED.sql.
-- Cost: contains-match, so the page scans the live events of one organisation (OrgId, IsDeleted first); the registered count and checklist terms run a seek per event only when a search text is typed. Check the plan on an
-- organisation with thousands of events and hundreds of thousands of attendees (backend-api-standards 0.28).
-- Depends on: 148_Event_Currency_LegacyED.sql, 530_Event_SearchAllColumns_SupportDataRoleUser.sql (Event.fn_SearchDateText). Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Event.usp_Event_Manage
    @ActionId            int,
    @ParishId            int            = NULL,
    @UserId              int            = NULL,
    @Id                  int            = NULL,
    @Name                nvarchar(50)   = NULL,
    @Description         nvarchar(500)  = NULL,
    @ModeOfEvent         tinyint        = NULL,
    @NumberOfParticipants int           = NULL,
    @StartsAtLocal       datetime2(0)   = NULL,
    @EndsAtLocal         datetime2(0)   = NULL,
    @TimeZoneId          nvarchar(50)   = NULL,
    @LocationId          int            = NULL,
    @CategoryId          int            = NULL,
    @EventTypeId         int            = NULL,
    @StatusId            int            = NULL,
    @CoordinatorUserId   int            = NULL,
    @Tags                nvarchar(200)  = NULL,
    @IsFundRaising       bit            = NULL,
    @TargetAmount        decimal(18, 2) = NULL,
    @CurrencyCode        char(3)        = NULL,
    @IsGlobalShare       bit            = NULL,
    @Greeting1           nvarchar(200)  = NULL,
    @Greeting2           nvarchar(200)  = NULL,
    @Tab                 tinyint        = 0,
    @PageNumber          int            = 1,
    @PageSize            int            = 10,
    @Search              nvarchar(100)  = NULL,
    @SortBy              nvarchar(50)   = NULL,
    @SortDescending      bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @SearchPattern nvarchar(202) = CASE WHEN @Search IS NULL OR LTRIM(RTRIM(@Search)) = N'' THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    DECLARE @Now datetime2(0) = CAST(SYSUTCDATETIME() AS datetime2(0));
    DECLARE @StartsUtc datetime2(0), @EndsUtc datetime2(0), @NewId int, @CurrentStartsUtc datetime2(0), @CurrentCompleted bit, @NewIsCompleted bit;

    SET @Name = LTRIM(RTRIM(@Name));
    SET @Description = LTRIM(RTRIM(@Description));
    SET @Tags = NULLIF(LTRIM(RTRIM(@Tags)), N'');
    SET @Greeting1 = NULLIF(LTRIM(RTRIM(@Greeting1)), N'');
    SET @Greeting2 = NULLIF(LTRIM(RTRIM(@Greeting2)), N'');
    SET @CurrencyCode = NULLIF(UPPER(LTRIM(RTRIM(@CurrencyCode))), N'');

    IF @ActionId = 1        -- insert
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF EXISTS (SELECT 1 FROM dbo.Event WITH (UPDLOCK, HOLDLOCK) WHERE OrgId = @ParishId AND Name = @Name AND IsDeleted = 0)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END

            IF NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @LocationId AND OrgId = @ParishId AND NodeId = 1)
               OR NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @CategoryId AND OrgId = @ParishId AND NodeId = 2)
               OR NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @StatusId AND OrgId = @ParishId AND NodeId = 4)
               OR (@EventTypeId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @EventTypeId AND OrgId = @ParishId AND NodeId = 3))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Result;
                RETURN;
            END

            IF NOT EXISTS (SELECT 1 FROM dbo.UserDetails WHERE UserId = @CoordinatorUserId AND OrgId = @ParishId AND (IsDeleted = 0 OR IsDeleted IS NULL))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -3 AS Result;
                RETURN;
            END

            IF NOT EXISTS (SELECT 1 FROM sys.time_zone_info WHERE name = @TimeZoneId)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -5 AS Result;
                RETURN;
            END

            SET @StartsUtc = CAST(@StartsAtLocal AT TIME ZONE @TimeZoneId AT TIME ZONE N'UTC' AS datetime2(0));
            SET @EndsUtc = CAST(@EndsAtLocal AT TIME ZONE @TimeZoneId AT TIME ZONE N'UTC' AS datetime2(0));
            IF @EndsUtc < @StartsUtc OR @StartsUtc < @Now
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -5 AS Result;
                RETURN;
            END

            -- A new event starts in the future, so it cannot be created as Completed (it has not started).
            IF EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @StatusId AND SystemKey = 1)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -7 AS Result;
                RETURN;
            END

            IF @CurrencyCode IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Event.Currency WHERE Code = @CurrencyCode AND IsActive = 1)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -10 AS Result;
                RETURN;
            END

            INSERT INTO dbo.Event (OrgId, Name, Description, ModeOfEvent, StartsAtUtc, EndsAtUtc, TimeZoneId, LocationId, CategoryId, EventTypeId, StatusId, CoordinatorUserId, IsFundRaising, TargetAmount, CurrencyCode, IsGlobalShare, CreatedBy)
            VALUES (@ParishId, @Name, @Description, @ModeOfEvent, @StartsUtc, @EndsUtc, @TimeZoneId, @LocationId, @CategoryId, @EventTypeId, @StatusId, @CoordinatorUserId, @IsFundRaising, CASE WHEN @IsFundRaising = 1 THEN @TargetAmount END, ISNULL(@CurrencyCode, Event.fn_OrganizationCurrency(@ParishId)), @IsGlobalShare, @UserId);
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            INSERT INTO Event.EventDetail (EventId, NumberOfParticipants, Tags, CreatedBy)
            VALUES (@NewId, @NumberOfParticipants, @Tags, @UserId);

            INSERT INTO Event.EventSetting (EventId) VALUES (@NewId);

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

            SELECT @CurrentStartsUtc = e.StartsAtUtc, @CurrentCompleted = CASE WHEN s.SystemKey = 1 THEN 1 ELSE 0 END
            FROM dbo.Event AS e WITH (UPDLOCK)
            INNER JOIN Event.SupportData AS s ON s.Id = e.StatusId
            WHERE e.Id = @Id AND e.OrgId = @ParishId AND e.IsDeleted = 0;

            IF @@ROWCOUNT = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            IF @CurrentCompleted = 1
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -6 AS Result;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM dbo.Event WITH (UPDLOCK, HOLDLOCK) WHERE OrgId = @ParishId AND Name = @Name AND IsDeleted = 0 AND Id <> @Id)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END

            IF NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @LocationId AND OrgId = @ParishId AND NodeId = 1)
               OR NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @CategoryId AND OrgId = @ParishId AND NodeId = 2)
               OR NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @StatusId AND OrgId = @ParishId AND NodeId = 4)
               OR (@EventTypeId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @EventTypeId AND OrgId = @ParishId AND NodeId = 3))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Result;
                RETURN;
            END

            IF NOT EXISTS (SELECT 1 FROM dbo.UserDetails WHERE UserId = @CoordinatorUserId AND OrgId = @ParishId AND (IsDeleted = 0 OR IsDeleted IS NULL))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -3 AS Result;
                RETURN;
            END

            IF NOT EXISTS (SELECT 1 FROM sys.time_zone_info WHERE name = @TimeZoneId)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -5 AS Result;
                RETURN;
            END

            SET @StartsUtc = CAST(@StartsAtLocal AT TIME ZONE @TimeZoneId AT TIME ZONE N'UTC' AS datetime2(0));
            SET @EndsUtc = CAST(@EndsAtLocal AT TIME ZONE @TimeZoneId AT TIME ZONE N'UTC' AS datetime2(0));
            -- The start must not be in the past when it is created or when it changes; an unchanged start of a running event stays valid.
            IF @EndsUtc < @StartsUtc OR (@StartsUtc <> @CurrentStartsUtc AND @StartsUtc < @Now)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -5 AS Result;
                RETURN;
            END

            IF @StartsUtc > @Now AND EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @StatusId AND SystemKey = 1)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -7 AS Result;
                RETURN;
            END

            IF @CurrencyCode IS NOT NULL
            BEGIN
                IF NOT EXISTS (SELECT 1 FROM Event.Currency WHERE Code = @CurrencyCode AND IsActive = 1)
                BEGIN
                    ROLLBACK TRANSACTION;
                    SELECT -10 AS Result;
                    RETURN;
                END

                -- The currency of an event cannot change once it has donations, pledges or bookings: the amounts already taken would change meaning.
                IF @CurrencyCode <> (SELECT CurrencyCode FROM dbo.Event WHERE Id = @Id)
                   AND (EXISTS (SELECT 1 FROM Event.Donation WHERE EventId = @Id)
                        OR EXISTS (SELECT 1 FROM Event.DonationPledge WHERE EventId = @Id)
                        OR EXISTS (SELECT 1 FROM Event.Booking WHERE EventId = @Id))
                BEGIN
                    ROLLBACK TRANSACTION;
                    SELECT -11 AS Result;
                    RETURN;
                END
            END

            UPDATE dbo.Event
            SET Name = @Name, Description = @Description, ModeOfEvent = @ModeOfEvent, StartsAtUtc = @StartsUtc, EndsAtUtc = @EndsUtc, TimeZoneId = @TimeZoneId,
                LocationId = @LocationId, CategoryId = @CategoryId, EventTypeId = @EventTypeId, StatusId = @StatusId, CoordinatorUserId = @CoordinatorUserId,
                IsFundRaising = @IsFundRaising, TargetAmount = CASE WHEN @IsFundRaising = 1 THEN @TargetAmount END, CurrencyCode = ISNULL(@CurrencyCode, CurrencyCode), IsGlobalShare = @IsGlobalShare,
                UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND OrgId = @ParishId;

            UPDATE Event.EventDetail
            SET NumberOfParticipants = @NumberOfParticipants, Tags = @Tags,
                UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE EventId = @Id;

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
    ELSE IF @ActionId = 3   -- delete (soft)
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @CurrentCompleted = CASE WHEN s.SystemKey = 1 THEN 1 ELSE 0 END
            FROM dbo.Event AS e WITH (UPDLOCK)
            INNER JOIN Event.SupportData AS s ON s.Id = e.StatusId
            WHERE e.Id = @Id AND e.OrgId = @ParishId AND e.IsDeleted = 0;

            IF @@ROWCOUNT = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            IF @CurrentCompleted = 1
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -6 AS Result;
                RETURN;
            END

            -- Later phases add their own "in use" checks here (tickets sold, bookings, donations): each answers -4 and is added by its own CREATE OR ALTER script.
            UPDATE dbo.Event SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND OrgId = @ParishId;

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() = 547
            BEGIN
                SELECT -4 AS Result;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 4   -- get by id: the event row, then its images
    BEGIN
        SELECT e.Id, e.Name,
               CONVERT(char(10), CAST(e.StartsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 23) AS StartDate, CONVERT(char(5), CAST(e.StartsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 108) AS StartTime,
               CONVERT(char(10), CAST(e.EndsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 23) AS EndDate, CONVERT(char(5), CAST(e.EndsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 108) AS EndTime,
               e.TimeZoneId, l.Name AS LocationName, c.Name AS CategoryName, st.Name AS StatusName,
               CAST(CASE WHEN st.SystemKey = 1 THEN 1 ELSE 0 END AS bit) AS IsCompleted,
               CASE WHEN e.EndsAtUtc < @Now THEN N'Past' WHEN e.StartsAtUtc > @Now THEN N'Upcoming' ELSE N'Ongoing' END AS Phase,
               e.Description, CAST(e.ModeOfEvent AS int) AS ModeOfEvent, d.NumberOfParticipants, d.Tags, e.IsFundRaising, e.TargetAmount, e.CurrencyCode,
               e.IsGlobalShare, e.CoordinatorUserId,
               LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) AS CoordinatorName,
               e.LocationId, e.CategoryId, e.EventTypeId, t.Name AS EventTypeName, e.StatusId, d.Greeting1, d.Greeting2,
               d.OrganizerLogoFileName
        FROM dbo.Event AS e
        INNER JOIN Event.EventDetail AS d ON d.EventId = e.Id
        INNER JOIN Event.SupportData AS l ON l.Id = e.LocationId
        INNER JOIN Event.SupportData AS c ON c.Id = e.CategoryId
        INNER JOIN Event.SupportData AS st ON st.Id = e.StatusId
        LEFT JOIN Event.SupportData AS t ON t.Id = e.EventTypeId
        INNER JOIN dbo.UserDetails AS u ON u.UserId = e.CoordinatorUserId
        WHERE e.Id = @Id AND e.OrgId = @ParishId AND e.IsDeleted = 0;

        SELECT i.Id, i.FileName, i.SortOrder
        FROM Event.EventImage AS i
        WHERE i.EventId = @Id AND EXISTS (SELECT 1 FROM dbo.Event AS e WHERE e.Id = @Id AND e.OrgId = @ParishId AND e.IsDeleted = 0)
        ORDER BY i.SortOrder;
    END
    ELSE IF @ActionId = 5   -- list: one page of a tab, then the total count (two result sets, one round trip)
    BEGIN
        -- The statement text is chosen from fixed fragments (the tab and the sort whitelist); every value is a parameter. Each distinct text has its own plan, so a
        -- default sort reads one index in its order (no sort operator) and a search matches anywhere in the text, so it scans the events of the organisation (the Where is the same for the page and the count).
        DECLARE @Where nvarchar(max) = N'e.OrgId = @ParishId AND e.IsDeleted = 0';
        DECLARE @Order nvarchar(200), @Direction nvarchar(5), @SortKey nvarchar(20), @Sql nvarchar(max), @Offset bigint = (CAST(@PageNumber AS bigint) - 1) * @PageSize;

        IF @Tab = 1 SET @Where = @Where + N' AND e.StartsAtUtc <= @Now AND e.EndsAtUtc >= @Now';
        ELSE IF @Tab = 2 SET @Where = @Where + N' AND e.StartsAtUtc > @Now';
        ELSE IF @Tab = 3 SET @Where = @Where + N' AND e.EndsAtUtc < @Now';

        IF @SearchPattern IS NOT NULL SET @Where = @Where + N' AND (e.Name LIKE @SearchPattern
              OR EXISTS (SELECT 1 FROM Event.SupportData AS x WHERE x.Id IN (e.LocationId, e.CategoryId, e.StatusId) AND x.Name LIKE @SearchPattern)
              OR Event.fn_SearchDateText(CAST(e.StartsAtUtc AT TIME ZONE N''UTC'' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 1) LIKE @SearchPattern OR Event.fn_SearchDateText(CAST(e.EndsAtUtc AT TIME ZONE N''UTC'' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 1) LIKE @SearchPattern
              OR CAST((SELECT COUNT_BIG(*) FROM Event.Attendee AS a INNER JOIN Event.Booking AS b ON b.Id = a.BookingId WHERE a.EventId = e.Id AND b.Status <> 3) AS nvarchar(20)) LIKE @SearchPattern
              OR EXISTS (SELECT 1 FROM (SELECT COUNT_BIG(*) AS Total, SUM(CASE WHEN k.IsCompleted = 1 THEN 1 ELSE 0 END) AS Done FROM Event.ChecklistTask AS k WHERE k.EventId = e.Id) AS ck
                         WHERE CASE WHEN ck.Total > 0 THEN CONCAT(CAST(ISNULL(ck.Done, 0) AS nvarchar(20)), N'' / '', CAST(ck.Total AS nvarchar(20))) ELSE N''-'' END LIKE @SearchPattern))';

        SET @SortKey = CASE WHEN @SortBy IN (N'name', N'startsAt', N'endsAt', N'location', N'status') THEN @SortBy ELSE N'startsAt' END;
        -- No sort sent: the start date, newest first for All and Past, soonest first for Ongoing and Upcoming; a sort sent uses @SortDescending.
        SET @Direction = CASE WHEN @SortBy IN (N'name', N'startsAt', N'endsAt', N'location', N'status') THEN CASE WHEN @SortDescending = 1 THEN N'DESC' ELSE N'ASC' END
                              WHEN @Tab IN (1, 2) THEN N'ASC' ELSE N'DESC' END;
        SET @Order = CASE @SortKey WHEN N'name' THEN N'e.Name ' + @Direction + N', e.Id ' + @Direction
                                   WHEN N'endsAt' THEN N'e.EndsAtUtc ' + @Direction + N', e.Id ' + @Direction
                                   WHEN N'location' THEN N'l.Name ' + @Direction + N', e.Id ' + @Direction
                                   WHEN N'status' THEN N'st.Name ' + @Direction + N', e.Id ' + @Direction
                                   ELSE N'e.StartsAtUtc ' + @Direction + N', e.Id ' + @Direction END;

        -- The sort by name, start or end reads dbo.Event alone in index order (page first), then looks up the three names of the page rows by primary key and puts
        -- the page rows in order again (a sort of at most one page). The sort by location or status needs the lookup names first, so it joins before the page.
        IF @SortKey IN (N'location', N'status')
            SET @Sql = N'SELECT e.Id, e.Name,
               CONVERT(char(10), CAST(e.StartsAtUtc AT TIME ZONE N''UTC'' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 23) AS StartDate, CONVERT(char(5), CAST(e.StartsAtUtc AT TIME ZONE N''UTC'' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 108) AS StartTime,
               CONVERT(char(10), CAST(e.EndsAtUtc AT TIME ZONE N''UTC'' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 23) AS EndDate, CONVERT(char(5), CAST(e.EndsAtUtc AT TIME ZONE N''UTC'' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 108) AS EndTime,
               e.TimeZoneId, l.Name AS LocationName, c.Name AS CategoryName, st.Name AS StatusName,
               CAST(CASE WHEN st.SystemKey = 1 THEN 1 ELSE 0 END AS bit) AS IsCompleted,
               CASE WHEN e.EndsAtUtc < @Now THEN N''Past'' WHEN e.StartsAtUtc > @Now THEN N''Upcoming'' ELSE N''Ongoing'' END AS Phase,
               ci.Id AS CoverImageId, CAST(ISNULL(ck.Total, 0) AS int) AS ChecklistTotal, CAST(ISNULL(ck.Done, 0) AS int) AS ChecklistDone, CAST(ISNULL(pc.Cnt, 0) AS int) AS ParticipantCount
        FROM dbo.Event AS e
        INNER JOIN Event.SupportData AS l ON l.Id = e.LocationId
        INNER JOIN Event.SupportData AS c ON c.Id = e.CategoryId
        INNER JOIN Event.SupportData AS st ON st.Id = e.StatusId
        OUTER APPLY (SELECT TOP (1) i.Id FROM Event.EventImage AS i WHERE i.EventId = e.Id ORDER BY i.SortOrder) AS ci
        OUTER APPLY (SELECT COUNT_BIG(*) AS Total, SUM(CASE WHEN k.IsCompleted = 1 THEN 1 ELSE 0 END) AS Done FROM Event.ChecklistTask AS k WHERE k.EventId = e.Id) AS ck
        OUTER APPLY (SELECT COUNT_BIG(*) AS Cnt FROM Event.Attendee AS a INNER JOIN Event.Booking AS b ON b.Id = a.BookingId WHERE a.EventId = e.Id AND b.Status <> 3) AS pc
        WHERE ' + @Where + N'
        ORDER BY ' + @Order + N'
        OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY OPTION (FORCE ORDER);';
        ELSE
            SET @Sql = N'SELECT p.Id, p.Name,
               CONVERT(char(10), CAST(p.StartsAtUtc AT TIME ZONE N''UTC'' AT TIME ZONE p.TimeZoneId AS datetime2(0)), 23) AS StartDate, CONVERT(char(5), CAST(p.StartsAtUtc AT TIME ZONE N''UTC'' AT TIME ZONE p.TimeZoneId AS datetime2(0)), 108) AS StartTime,
               CONVERT(char(10), CAST(p.EndsAtUtc AT TIME ZONE N''UTC'' AT TIME ZONE p.TimeZoneId AS datetime2(0)), 23) AS EndDate, CONVERT(char(5), CAST(p.EndsAtUtc AT TIME ZONE N''UTC'' AT TIME ZONE p.TimeZoneId AS datetime2(0)), 108) AS EndTime,
               p.TimeZoneId, l.Name AS LocationName, c.Name AS CategoryName, st.Name AS StatusName,
               CAST(CASE WHEN st.SystemKey = 1 THEN 1 ELSE 0 END AS bit) AS IsCompleted,
               CASE WHEN p.EndsAtUtc < @Now THEN N''Past'' WHEN p.StartsAtUtc > @Now THEN N''Upcoming'' ELSE N''Ongoing'' END AS Phase,
               ci.Id AS CoverImageId, CAST(ISNULL(ck.Total, 0) AS int) AS ChecklistTotal, CAST(ISNULL(ck.Done, 0) AS int) AS ChecklistDone, CAST(ISNULL(pc.Cnt, 0) AS int) AS ParticipantCount
        FROM (SELECT e.Id, e.Name, e.StartsAtUtc, e.EndsAtUtc, e.TimeZoneId, e.LocationId, e.CategoryId, e.StatusId
              FROM dbo.Event AS e
              WHERE ' + @Where + N'
              ORDER BY ' + @Order + N'
              OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY) AS p
        INNER JOIN Event.SupportData AS l ON l.Id = p.LocationId
        INNER JOIN Event.SupportData AS c ON c.Id = p.CategoryId
        INNER JOIN Event.SupportData AS st ON st.Id = p.StatusId
        OUTER APPLY (SELECT TOP (1) i.Id FROM Event.EventImage AS i WHERE i.EventId = p.Id ORDER BY i.SortOrder) AS ci
        OUTER APPLY (SELECT COUNT_BIG(*) AS Total, SUM(CASE WHEN k.IsCompleted = 1 THEN 1 ELSE 0 END) AS Done FROM Event.ChecklistTask AS k WHERE k.EventId = p.Id) AS ck
        OUTER APPLY (SELECT COUNT_BIG(*) AS Cnt FROM Event.Attendee AS a INNER JOIN Event.Booking AS b ON b.Id = a.BookingId WHERE a.EventId = p.Id AND b.Status <> 3) AS pc
        ORDER BY ' + REPLACE(@Order, N'e.', N'p.') + N'
        OPTION (FORCE ORDER);';

        SET @Sql = @Sql + N'
        SELECT COUNT(1) AS TotalCount FROM dbo.Event AS e WHERE ' + @Where + N';';
        EXEC sys.sp_executesql @Sql, N'@ParishId int, @Now datetime2(0), @SearchPattern nvarchar(202), @Offset bigint, @PageSize int', @ParishId = @ParishId, @Now = @Now, @SearchPattern = @SearchPattern, @Offset = @Offset, @PageSize = @PageSize;
    END
    ELSE IF @ActionId = 6   -- set status: the one write a Completed event accepts (reopen)
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @CurrentStartsUtc = e.StartsAtUtc
            FROM dbo.Event AS e WITH (UPDLOCK)
            WHERE e.Id = @Id AND e.OrgId = @ParishId AND e.IsDeleted = 0;

            IF @@ROWCOUNT = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            IF NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @StatusId AND OrgId = @ParishId AND NodeId = 4)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Result;
                RETURN;
            END

            IF @CurrentStartsUtc > @Now AND EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @StatusId AND SystemKey = 1)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -7 AS Result;
                RETURN;
            END

            UPDATE dbo.Event SET StatusId = @StatusId, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND OrgId = @ParishId;

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 7   -- update greetings
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @CurrentCompleted = CASE WHEN s.SystemKey = 1 THEN 1 ELSE 0 END
            FROM dbo.Event AS e WITH (UPDLOCK)
            INNER JOIN Event.SupportData AS s ON s.Id = e.StatusId
            WHERE e.Id = @Id AND e.OrgId = @ParishId AND e.IsDeleted = 0;

            IF @@ROWCOUNT = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            IF @CurrentCompleted = 1
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -6 AS Result;
                RETURN;
            END

            UPDATE Event.EventDetail SET Greeting1 = @Greeting1, Greeting2 = @Greeting2, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE EventId = @Id;

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 8   -- coordinators: active users of the parish, one page, then the total count
    BEGIN
        -- IX_UserDetails_OrgId_LastName (OrgId, LastName, FirstName, UserId), created by this script, gives the order; an organisation has a bounded number of users.
        IF @SortDescending = 0
            SELECT u.UserId AS Id, LTRIM(RTRIM(u.FirstName + ' ' + ISNULL(u.LastName, ''))) AS Name, u.Email
            FROM dbo.UserDetails AS u
            WHERE u.OrgId = @ParishId AND (u.IsDeleted = 0 OR u.IsDeleted IS NULL)
              AND (@SearchPattern IS NULL OR u.FirstName LIKE @SearchPattern OR u.LastName LIKE @SearchPattern OR LTRIM(RTRIM(u.FirstName + ' ' + ISNULL(u.LastName, ''))) LIKE @SearchPattern OR u.Email LIKE @SearchPattern)
            ORDER BY u.LastName ASC, u.FirstName ASC, u.UserId ASC
            OFFSET (CAST(@PageNumber AS bigint) - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE
            SELECT u.UserId AS Id, LTRIM(RTRIM(u.FirstName + ' ' + ISNULL(u.LastName, ''))) AS Name, u.Email
            FROM dbo.UserDetails AS u
            WHERE u.OrgId = @ParishId AND (u.IsDeleted = 0 OR u.IsDeleted IS NULL)
              AND (@SearchPattern IS NULL OR u.FirstName LIKE @SearchPattern OR u.LastName LIKE @SearchPattern OR LTRIM(RTRIM(u.FirstName + ' ' + ISNULL(u.LastName, ''))) LIKE @SearchPattern OR u.Email LIKE @SearchPattern)
            ORDER BY u.LastName DESC, u.FirstName DESC, u.UserId DESC
            OFFSET (CAST(@PageNumber AS bigint) - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM dbo.UserDetails AS u
        WHERE u.OrgId = @ParishId AND (u.IsDeleted = 0 OR u.IsDeleted IS NULL)
          AND (@SearchPattern IS NULL OR u.FirstName LIKE @SearchPattern OR u.LastName LIKE @SearchPattern OR LTRIM(RTRIM(u.FirstName + ' ' + ISNULL(u.LastName, ''))) LIKE @SearchPattern OR u.Email LIKE @SearchPattern)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 9   -- form options: seed nodes 1 to 4 once, ensure the Completed status, then the five lists
    BEGIN
        IF EXISTS (SELECT 1 FROM (VALUES (1), (2), (3), (4)) AS n (NodeId) WHERE NOT EXISTS (SELECT 1 FROM Event.SupportDataSeed AS m WHERE m.OrgId = @ParishId AND m.NodeId = n.NodeId))
        BEGIN
            BEGIN TRY
                BEGIN TRANSACTION;

                DECLARE @Marked TABLE (NodeId tinyint NOT NULL);

                INSERT INTO Event.SupportDataSeed (OrgId, NodeId)
                OUTPUT inserted.NodeId INTO @Marked (NodeId)
                SELECT @ParishId, n.NodeId
                FROM (VALUES (1), (2), (3), (4)) AS n (NodeId)
                WHERE NOT EXISTS (SELECT 1 FROM Event.SupportDataSeed AS m WITH (UPDLOCK, HOLDLOCK) WHERE m.OrgId = @ParishId AND m.NodeId = n.NodeId);

                INSERT INTO Event.SupportData (OrgId, NodeId, Name, SystemKey)
                SELECT @ParishId, d.NodeId, d.Name, CASE WHEN d.NodeId = 4 AND d.Name = N'Completed' THEN CAST(1 AS tinyint) END
                FROM (VALUES
                    (1, N'Church'), (1, N'Parish Hall'), (1, N'Online'),
                    (2, N'Fundraiser'), (2, N'Retreat'), (2, N'Festival'), (2, N'Conference'),
                    (3, N'Mass'), (3, N'Retreat'), (3, N'Fundraiser'), (3, N'Conference'), (3, N'Social Gathering'),
                    (4, N'Planned'), (4, N'Ongoing'), (4, N'Completed'), (4, N'Cancelled')
                ) AS d (NodeId, Name)
                WHERE d.NodeId IN (SELECT NodeId FROM @Marked)
                  AND NOT EXISTS (SELECT 1 FROM Event.SupportData AS s WHERE s.OrgId = @ParishId AND s.NodeId = d.NodeId AND s.Name = d.Name);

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

        -- A parish that removed "Completed" before script 081 (or never had it) gets the keyed row again: an existing row of that name is keyed, otherwise it is added.
        IF NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE OrgId = @ParishId AND NodeId = 4 AND SystemKey = 1)
        BEGIN
            BEGIN TRY
                BEGIN TRANSACTION;

                UPDATE Event.SupportData SET SystemKey = 1 WHERE OrgId = @ParishId AND NodeId = 4 AND Name = N'Completed' AND SystemKey IS NULL;
                IF @@ROWCOUNT = 0 AND NOT EXISTS (SELECT 1 FROM Event.SupportData WITH (UPDLOCK, HOLDLOCK) WHERE OrgId = @ParishId AND NodeId = 4 AND SystemKey = 1)
                    INSERT INTO Event.SupportData (OrgId, NodeId, Name, SystemKey) VALUES (@ParishId, 4, N'Completed', 1);

                COMMIT TRANSACTION;
            END TRY
            BEGIN CATCH
                IF @@TRANCOUNT > 0
                    ROLLBACK TRANSACTION;

                IF ERROR_NUMBER() NOT IN (2601, 2627)
                    THROW;
            END CATCH
        END

        SELECT TOP (500) s.Id, s.Name FROM Event.SupportData AS s WHERE s.OrgId = @ParishId AND s.NodeId = 1 ORDER BY s.Name, s.Id;
        SELECT TOP (500) s.Id, s.Name FROM Event.SupportData AS s WHERE s.OrgId = @ParishId AND s.NodeId = 2 ORDER BY s.Name, s.Id;
        SELECT TOP (500) s.Id, s.Name FROM Event.SupportData AS s WHERE s.OrgId = @ParishId AND s.NodeId = 3 ORDER BY s.Name, s.Id;
        SELECT TOP (500) s.Id, s.Name, CAST(CASE WHEN s.SystemKey = 1 THEN 1 ELSE 0 END AS bit) AS IsCompleted FROM Event.SupportData AS s WHERE s.OrgId = @ParishId AND s.NodeId = 4 ORDER BY s.Name, s.Id;
        SELECT z.name AS TimeZoneId FROM sys.time_zone_info AS z ORDER BY z.name;

        SELECT cu.Code, cu.Name FROM Event.Currency AS cu WHERE cu.IsActive = 1 ORDER BY cu.SortOrder, cu.Code;

        SELECT Event.fn_OrganizationCurrency(@ParishId) AS DefaultCurrencyCode;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

GO

-- ============================================================
-- Script: 533_Event_SearchAllColumns_Booking.sql
-- ============================================================
GO
-- Event.usp_Booking_Manage ActionId 5: the search box of the Orders grid matches every column the grid shows, anywhere in the text and in any case (script 168 is the model): booking code, participant first name, last name,
-- full name and e-mail, ticket names, number of tickets, total amount ("1,250.00" and "1250.00"), discount codes, status (Pending Payment, Confirmed, Cancelled) and booked on (UTC, as stored; the grid shows the
-- browser time zone). The wildcards of the typed text are escaped. The page and the total count still both read the one @Hits list. Nothing else changes: parameters, result sets, sorting, paging and every other ActionId as in script 126_Event_Booking_EndedAndDiscountCap_LegacyED.sql.
-- Cost: contains-match, bounded by the bookings of one event (EventId first); an event holds thousands of bookings at most.
-- Depends on: 126_Event_Booking_EndedAndDiscountCap_LegacyED.sql, 530_Event_SearchAllColumns_SupportDataRoleUser.sql (Event.fn_SearchDateText). Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Event.usp_Booking_Manage
    @ActionId       int,
    @ParticipantId  int           = NULL,
    @ParishId       int           = NULL,
    @EventId        int           = NULL,
    @BookingId      int           = NULL,
    @Items          nvarchar(max) = NULL,
    @Attendees      nvarchar(max) = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         varchar(30)   = NULL,
    @SortDescending bit           = NULL
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @SearchPattern nvarchar(202) = CASE WHEN @Search IS NULL OR LTRIM(RTRIM(@Search)) = N'' THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    DECLARE @Offset bigint = (CAST(@PageNumber AS bigint) - 1) * @PageSize, @Now datetime2(0) = SYSUTCDATETIME(), @TimeZoneId nvarchar(50), @Today date,
            @Participants int, @MaxRegistrations int, @RegistrationOn bit, @RegistrationStart date, @RegistrationEnd date, @DiscountsOn bit, @Sold int,
            @Ordered int, @NewId int, @Code varchar(12), @Random varbinary(10) = CRYPT_GEN_RANDOM(10), @Total decimal(18, 2), @EventName nvarchar(50), @EndsAtUtc datetime2;

    SET @Search = NULLIF(LTRIM(RTRIM(@Search)), N'');

    -- The parsed request of ActionIds 1 and 4.
    DECLARE @Lines TABLE (TicketId int NOT NULL PRIMARY KEY, Quantity int NOT NULL, Price decimal(18, 2) NULL, FirstNumber int NULL, ItemId int NULL);
    DECLARE @People TABLE (Ordinal int NOT NULL PRIMARY KEY, AttendeeId int NULL, TicketId int NULL, FirstName nvarchar(50) NOT NULL, LastName nvarchar(50) NOT NULL,
                           Email nvarchar(255) NULL, NewId int NULL);
    DECLARE @Answers TABLE (Ordinal int NOT NULL, QuestionId int NOT NULL, Answer nvarchar(1000) NOT NULL, PRIMARY KEY (Ordinal, QuestionId));

    IF @ActionId IN (1, 4)
    BEGIN
        INSERT INTO @People (Ordinal, AttendeeId, TicketId, FirstName, LastName, Email)
        SELECT CAST(p.[key] AS int), j.AttendeeId, j.TicketId, LTRIM(RTRIM(j.FirstName)), LTRIM(RTRIM(j.LastName)), NULLIF(LTRIM(RTRIM(j.Email)), N'')
        FROM OPENJSON(@Attendees) AS p
        CROSS APPLY OPENJSON(p.value) WITH (AttendeeId int '$.AttendeeId', TicketId int '$.TicketId', FirstName nvarchar(50) '$.FirstName',
                                             LastName nvarchar(50) '$.LastName', Email nvarchar(255) '$.Email') AS j;

        -- blank answers are no answer; a question named twice keeps its first answer
        INSERT INTO @Answers (Ordinal, QuestionId, Answer)
        SELECT x.Ordinal, x.QuestionId, x.Answer
        FROM (SELECT CAST(p.[key] AS int) AS Ordinal, a.QuestionId, LTRIM(RTRIM(a.Answer)) AS Answer,
                     ROW_NUMBER() OVER (PARTITION BY CAST(p.[key] AS int), a.QuestionId ORDER BY CAST(q.[key] AS int)) AS Position
              FROM OPENJSON(@Attendees) AS p
              CROSS APPLY OPENJSON(p.value, '$.Answers') AS q
              CROSS APPLY OPENJSON(q.value) WITH (QuestionId int '$.QuestionId', Answer nvarchar(1000) '$.Answer') AS a
              WHERE a.QuestionId IS NOT NULL AND NULLIF(LTRIM(RTRIM(a.Answer)), N'') IS NOT NULL) AS x
        WHERE x.Position = 1;
    END

    IF @ActionId = 1   -- create a booking
    BEGIN
        INSERT INTO @Lines (TicketId, Quantity)
        SELECT j.TicketId, SUM(j.Quantity)
        FROM OPENJSON(@Items) WITH (TicketId int '$.TicketId', Quantity int '$.Quantity') AS j
        WHERE j.TicketId IS NOT NULL AND j.Quantity > 0
        GROUP BY j.TicketId;

        BEGIN TRANSACTION;

        SELECT @TimeZoneId = e.TimeZoneId, @Participants = d.NumberOfParticipants, @EventName = e.Name, @EndsAtUtc = e.EndsAtUtc, @DiscountsOn = CAST(ISNULL(st.DiscountsEnabled, 1) AS bit),
               @RegistrationOn = ISNULL(rs.IsRegistrationEnabled, 0), @RegistrationStart = rs.StartDate, @RegistrationEnd = rs.EndDate,
               @MaxRegistrations = ISNULL(rs.MaxRegistrations, 0)
        FROM dbo.Event AS e WITH (UPDLOCK, HOLDLOCK)
        INNER JOIN Event.EventDetail AS d ON d.EventId = e.Id
        LEFT JOIN Event.EventSetting AS st ON st.EventId = e.Id
        LEFT JOIN Event.RegistrationSetting AS rs ON rs.EventId = e.Id
        WHERE e.Id = @EventId AND e.IsDeleted = 0;

        IF @TimeZoneId IS NULL
        BEGIN
            COMMIT TRANSACTION;   -- a refusal: nothing is written yet, the commit only releases the event lock
            SELECT 0 AS Result;
            RETURN;
        END

        IF Event.fn_EventIsCompleted(@EventId) = 1 OR @EndsAtUtc <= @Now
        BEGIN
            COMMIT TRANSACTION;   -- a refusal: nothing is written yet, the commit only releases the event lock
            SELECT -6 AS Result;
            RETURN;
        END

        SET @Today = CAST(@Now AT TIME ZONE N'UTC' AT TIME ZONE @TimeZoneId AS date);
        IF @RegistrationOn = 0 OR @RegistrationStart IS NULL OR @RegistrationEnd IS NULL OR @Today < @RegistrationStart OR @Today > @RegistrationEnd
        BEGIN
            COMMIT TRANSACTION;   -- a refusal: nothing is written yet, the commit only releases the event lock
            SELECT -15 AS Result;
            RETURN;
        END

        -- every line a live ticket of the event on sale now
        IF NOT EXISTS (SELECT 1 FROM @Lines)
           OR EXISTS (SELECT 1 FROM @Lines AS l
                      LEFT JOIN Event.Ticket AS t ON t.Id = l.TicketId AND t.EventId = @EventId AND t.IsDeleted = 0 AND t.SalesStartUtc <= @Now AND t.SalesEndUtc > @Now
                      WHERE t.Id IS NULL)
        BEGIN
            COMMIT TRANSACTION;   -- a refusal: nothing is written yet, the commit only releases the event lock
            SELECT -16 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM @Lines AS l INNER JOIN Event.Ticket AS t ON t.Id = l.TicketId WHERE l.Quantity < t.MinPerOrder OR l.Quantity > t.MaxPerOrder)
        BEGIN
            COMMIT TRANSACTION;   -- a refusal: nothing is written yet, the commit only releases the event lock
            SELECT -14 AS Result;
            RETURN;
        END

        -- sold out: the ticket quantity (0 = unlimited), the event's participants, the max registrations (0 = no limit)
        SELECT @Ordered = SUM(l.Quantity) FROM @Lines AS l;
        SELECT @Sold = COUNT_BIG(*) FROM Event.Attendee AS a INNER JOIN Event.Booking AS b ON b.Id = a.BookingId WHERE a.EventId = @EventId AND b.Status <> 3;
        IF (@Participants > 0 AND @Sold + @Ordered > @Participants) OR (@MaxRegistrations > 0 AND @Sold + @Ordered > @MaxRegistrations)
           OR EXISTS (SELECT 1
                      FROM @Lines AS l
                      INNER JOIN Event.Ticket AS t ON t.Id = l.TicketId
                      WHERE t.Quantity > 0
                        AND l.Quantity + (SELECT COUNT_BIG(*) FROM Event.Attendee AS a INNER JOIN Event.Booking AS b ON b.Id = a.BookingId
                                          WHERE a.TicketId = l.TicketId AND b.Status <> 3) > t.Quantity)
        BEGIN
            COMMIT TRANSACTION;   -- a refusal: nothing is written yet, the commit only releases the event lock
            SELECT -17 AS Result;
            RETURN;
        END

        -- one attendee per ticket bought
        IF (SELECT COUNT(*) FROM @People) <> @Ordered
           OR EXISTS (SELECT 1 FROM @People AS p LEFT JOIN @Lines AS l ON l.TicketId = p.TicketId WHERE l.TicketId IS NULL)
           OR EXISTS (SELECT 1 FROM @Lines AS l WHERE l.Quantity <> (SELECT COUNT(*) FROM @People AS p WHERE p.TicketId = l.TicketId))
           OR EXISTS (SELECT 1 FROM @People AS p WHERE p.FirstName = N'' OR p.LastName = N'')
        BEGIN
            COMMIT TRANSACTION;   -- a refusal: nothing is written yet, the commit only releases the event lock
            SELECT -20 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM @People AS p CROSS JOIN Event.RegistrationQuestion AS q
                   WHERE q.EventId = @EventId AND q.IsRequired = 1
                     AND NOT EXISTS (SELECT 1 FROM @Answers AS a WHERE a.Ordinal = p.Ordinal AND a.QuestionId = q.Id))
        BEGIN
            COMMIT TRANSACTION;   -- a refusal: nothing is written yet, the commit only releases the event lock
            SELECT -18 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM @Answers AS a
                   LEFT JOIN Event.RegistrationQuestion AS q ON q.Id = a.QuestionId AND q.EventId = @EventId
                   WHERE q.Id IS NULL
                      OR (q.InputType IN (2, 3) AND NOT EXISTS (SELECT 1 FROM STRING_SPLIT(q.Options, N',') AS o WHERE LTRIM(RTRIM(o.value)) = a.Answer))
                      OR (q.InputType = 4 AND (a.Answer NOT LIKE N'[0-9][0-9][0-9][0-9]-[0-9][0-9]-[0-9][0-9]' OR TRY_CONVERT(date, a.Answer, 23) IS NULL)))
        BEGIN
            COMMIT TRANSACTION;   -- a refusal: nothing is written yet, the commit only releases the event lock
            SELECT -19 AS Result;
            RETURN;
        END

        -- the price and the first ticket number of every line
        UPDATE l
        SET Price = t.Price,
            FirstNumber = ISNULL((SELECT MAX(a.TicketNumber) FROM Event.Attendee AS a WHERE a.TicketId = l.TicketId), 0) + 1
        FROM @Lines AS l
        INNER JOIN Event.Ticket AS t ON t.Id = l.TicketId;

        DECLARE @Priced TABLE (TicketId int NOT NULL, DiscountId int NOT NULL, TicketCount int NOT NULL, Amount decimal(18, 2) NOT NULL, PRIMARY KEY (TicketId, DiscountId));
        INSERT INTO @Priced (TicketId, DiscountId, TicketCount, Amount)
        SELECT l.TicketId, f.DiscountId, f.TicketCount, f.Amount
        FROM @Lines AS l
        CROSS APPLY Event.fn_TicketOrderDiscount(l.TicketId, l.Price, l.FirstNumber, l.Quantity, @Today, @DiscountsOn) AS f;

        -- security review L6: the discounts of one ticket together never exceed its line amount (price x quantity). Offer 1 (free tickets) can overlap a reduction or a
        -- percentage of the same ticket; the discounts are taken in the order of their id and the one that crosses the line amount is cut to what is left, the ones after it
        -- are dropped, so the booking, item and discount rows always add up and the total is never negative.
        WITH Running AS
        (
            SELECT p.TicketId, p.DiscountId, p.Amount, l.Price * l.Quantity AS LineAmount,
                   ISNULL(SUM(p.Amount) OVER (PARTITION BY p.TicketId ORDER BY p.DiscountId ROWS BETWEEN UNBOUNDED PRECEDING AND 1 PRECEDING), 0) AS Before
            FROM @Priced AS p
            INNER JOIN @Lines AS l ON l.TicketId = p.TicketId
        )
        UPDATE p
        SET Amount = CASE WHEN r.Before >= r.LineAmount THEN 0 WHEN r.Before + r.Amount > r.LineAmount THEN r.LineAmount - r.Before ELSE r.Amount END
        FROM @Priced AS p
        INNER JOIN Running AS r ON r.TicketId = p.TicketId AND r.DiscountId = p.DiscountId
        WHERE r.Before + r.Amount > r.LineAmount;
        DELETE FROM @Priced WHERE Amount <= 0;

        -- the booking code: "BK" and 10 characters of the Crockford base-32 alphabet (no I, L, O, U), one per random byte
        SELECT @Code = 'BK' + STRING_AGG(SUBSTRING('0123456789ABCDEFGHJKMNPQRSTVWXYZ', (CAST(SUBSTRING(@Random, n.Position, 1) AS int) % 32) + 1, 1), '') WITHIN GROUP (ORDER BY n.Position)
        FROM (VALUES (1), (2), (3), (4), (5), (6), (7), (8), (9), (10)) AS n (Position);

        SELECT @Total = SUM(l.Price * l.Quantity) - ISNULL((SELECT SUM(p.Amount) FROM @Priced AS p), 0) FROM @Lines AS l;

        INSERT INTO Event.Booking (EventId, ParticipantId, BookingCode, Status, TicketAmount, DiscountAmount, TotalAmount)
        SELECT @EventId, @ParticipantId, @Code, CASE WHEN @Total = 0 THEN 2 ELSE 1 END, SUM(l.Price * l.Quantity), ISNULL((SELECT SUM(p.Amount) FROM @Priced AS p), 0), @Total
        FROM @Lines AS l;
        SET @NewId = CAST(SCOPE_IDENTITY() AS int);

        DECLARE @Items_ TABLE (ItemId int NOT NULL, TicketId int NOT NULL);
        INSERT INTO Event.BookingItem (BookingId, TicketId, Quantity, UnitPrice, TicketAmount, DiscountAmount, TotalAmount)
        OUTPUT inserted.Id, inserted.TicketId INTO @Items_ (ItemId, TicketId)
        SELECT @NewId, l.TicketId, l.Quantity, l.Price, l.Price * l.Quantity, ISNULL(x.Amount, 0), l.Price * l.Quantity - ISNULL(x.Amount, 0)
        FROM @Lines AS l
        OUTER APPLY (SELECT SUM(p.Amount) AS Amount FROM @Priced AS p WHERE p.TicketId = l.TicketId) AS x;

        UPDATE l SET ItemId = i.ItemId FROM @Lines AS l INNER JOIN @Items_ AS i ON i.TicketId = l.TicketId;

        INSERT INTO Event.BookingDiscount (BookingItemId, DiscountId, TicketCount, Amount)
        SELECT l.ItemId, p.DiscountId, p.TicketCount, p.Amount
        FROM @Priced AS p
        INNER JOIN @Lines AS l ON l.TicketId = p.TicketId;

        -- the attendees: the ticket numbers continue after the highest number of the ticket, in the order of the request; one random code per attendee
        DECLARE @NewAttendees TABLE (AttendeeId int NOT NULL, Ordinal int NOT NULL);
        MERGE Event.Attendee AS target
        USING (SELECT p.Ordinal, p.TicketId, l.ItemId, l.FirstNumber - 1 + ROW_NUMBER() OVER (PARTITION BY p.TicketId ORDER BY p.Ordinal) AS TicketNumber,
                      p.FirstName, p.LastName, p.Email, c.AttendeeCode
               FROM @People AS p
               INNER JOIN @Lines AS l ON l.TicketId = p.TicketId
               CROSS APPLY (SELECT 'AT' + STRING_AGG(SUBSTRING('0123456789ABCDEFGHJKMNPQRSTVWXYZ', (CAST(SUBSTRING(r.Bytes, n.Position, 1) AS int) % 32) + 1, 1), '')
                                          WITHIN GROUP (ORDER BY n.Position) AS AttendeeCode
                            FROM (SELECT CRYPT_GEN_RANDOM(10, CAST(NEWID() AS varbinary(16)) + CAST(p.Ordinal AS varbinary(4))) AS Bytes) AS r
                            CROSS JOIN (VALUES (1), (2), (3), (4), (5), (6), (7), (8), (9), (10)) AS n (Position)) AS c) AS source
        ON 1 = 0
        WHEN NOT MATCHED THEN
            INSERT (BookingId, BookingItemId, EventId, TicketId, TicketNumber, AttendeeCode, FirstName, LastName, Email)
            VALUES (@NewId, source.ItemId, @EventId, source.TicketId, source.TicketNumber, source.AttendeeCode, source.FirstName, source.LastName, source.Email)
        OUTPUT inserted.Id, source.Ordinal INTO @NewAttendees (AttendeeId, Ordinal);

        INSERT INTO Event.AttendeeAnswer (AttendeeId, QuestionId, Answer)
        SELECT n.AttendeeId, a.QuestionId, a.Answer
        FROM @Answers AS a
        INNER JOIN @NewAttendees AS n ON n.Ordinal = a.Ordinal;

        INSERT INTO Event.ParticipantNotification (ParticipantId, EventId, Title, Message)
        VALUES (@ParticipantId, @EventId,
                CASE WHEN @Total = 0 THEN N'Booking Confirmed' ELSE N'Booking Pending Payment' END,
                CASE WHEN @Total = 0 THEN CONCAT(N'Your booking ', @Code, N' for ', @EventName, N' is confirmed.')
                     ELSE CONCAT(N'Your booking ', @Code, N' for ', @EventName, N' is saved and waits for payment.') END);

        COMMIT TRANSACTION;
        SELECT @NewId AS Result;
    END
    ELSE IF @ActionId = 2   -- my bookings: newest first
    BEGIN
        SELECT b.Id, b.BookingCode, b.EventId, e.Name AS EventName, e.ModeOfEvent,
               CONVERT(char(10), CAST(e.StartsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 23) AS EventStartDate,
               CONVERT(char(5), CAST(e.StartsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 108) AS EventStartTime, e.TimeZoneId,
               b.Status, b.TotalAmount, (SELECT SUM(i.Quantity) FROM Event.BookingItem AS i WHERE i.BookingId = b.Id) AS TicketCount, b.CreatedAt,
               CAST(CASE WHEN s.SystemKey = 1 THEN 1 ELSE 0 END AS bit) AS IsCompleted
        FROM Event.Booking AS b
        INNER JOIN dbo.Event AS e ON e.Id = b.EventId
        INNER JOIN Event.SupportData AS s ON s.Id = e.StatusId
        WHERE b.ParticipantId = @ParticipantId
        ORDER BY b.Id DESC
        OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT_BIG(*) AS TotalCount FROM Event.Booking AS b WHERE b.ParticipantId = @ParticipantId;
    END
    ELSE IF @ActionId = 3   -- my booking: header, items, attendees, answers, the questions of the event
    BEGIN
        SELECT b.Id, b.BookingCode, b.EventId, e.Name AS EventName, e.ModeOfEvent,
               CONVERT(char(10), CAST(e.StartsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 23) AS EventStartDate,
               CONVERT(char(5), CAST(e.StartsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 108) AS EventStartTime, e.TimeZoneId,
               b.Status, b.TicketAmount, b.DiscountAmount, b.TotalAmount, b.CreatedAt, CAST(CASE WHEN s.SystemKey = 1 THEN 1 ELSE 0 END AS bit) AS IsCompleted,
               pa.Email AS ParticipantEmail, pa.FirstName AS ParticipantFirstName
        FROM Event.Booking AS b
        INNER JOIN dbo.Event AS e ON e.Id = b.EventId
        INNER JOIN Event.SupportData AS s ON s.Id = e.StatusId
        INNER JOIN Event.Participant AS pa ON pa.Id = b.ParticipantId
        WHERE b.Id = @BookingId AND b.ParticipantId = @ParticipantId;

        SELECT i.Id, i.TicketId, sd.Name AS TicketName, i.Quantity, i.UnitPrice, i.TicketAmount, i.DiscountAmount, i.TotalAmount,
               (SELECT STRING_AGG(d.Code, N', ') WITHIN GROUP (ORDER BY d.Code) FROM Event.BookingDiscount AS bd INNER JOIN Event.Discount AS d ON d.Id = bd.DiscountId
                WHERE bd.BookingItemId = i.Id) AS DiscountCodes
        FROM Event.BookingItem AS i
        INNER JOIN Event.Booking AS b ON b.Id = i.BookingId
        INNER JOIN Event.Ticket AS t ON t.Id = i.TicketId
        INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId
        WHERE i.BookingId = @BookingId AND b.ParticipantId = @ParticipantId
        ORDER BY sd.Name, i.Id;

        SELECT a.Id, a.TicketId, sd.Name AS TicketName, a.TicketNumber, a.AttendeeCode, a.FirstName, a.LastName, a.Email
        FROM Event.Attendee AS a
        INNER JOIN Event.Booking AS b ON b.Id = a.BookingId
        INNER JOIN Event.Ticket AS t ON t.Id = a.TicketId
        INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId
        WHERE a.BookingId = @BookingId AND b.ParticipantId = @ParticipantId
        ORDER BY a.Id;

        SELECT aa.AttendeeId, aa.QuestionId, aa.Answer
        FROM Event.AttendeeAnswer AS aa
        INNER JOIN Event.Attendee AS a ON a.Id = aa.AttendeeId
        INNER JOIN Event.Booking AS b ON b.Id = a.BookingId
        WHERE a.BookingId = @BookingId AND b.ParticipantId = @ParticipantId
        ORDER BY aa.AttendeeId, aa.QuestionId;

        SELECT q.Id, q.Label, q.InputType, q.Options, q.IsRequired, q.SortOrder
        FROM Event.RegistrationQuestion AS q
        INNER JOIN Event.Booking AS b ON b.EventId = q.EventId
        WHERE b.Id = @BookingId AND b.ParticipantId = @ParticipantId
        ORDER BY q.SortOrder, q.Id;
    END
    ELSE IF @ActionId = 4   -- update the attendees of my booking
    BEGIN
        SELECT @EventId = b.EventId FROM Event.Booking AS b WHERE b.Id = @BookingId AND b.ParticipantId = @ParticipantId;
        IF @EventId IS NULL
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF Event.fn_EventIsCompleted(@EventId) = 1
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        IF (SELECT COUNT(*) FROM @People) <> (SELECT COUNT(*) FROM Event.Attendee AS a WHERE a.BookingId = @BookingId)
           OR EXISTS (SELECT 1 FROM @People AS p LEFT JOIN Event.Attendee AS a ON a.Id = p.AttendeeId AND a.BookingId = @BookingId WHERE a.Id IS NULL)
           OR (SELECT COUNT(DISTINCT p.AttendeeId) FROM @People AS p) <> (SELECT COUNT(*) FROM @People)
           OR EXISTS (SELECT 1 FROM @People AS p WHERE p.FirstName = N'' OR p.LastName = N'')
        BEGIN
            SELECT -20 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM @People AS p CROSS JOIN Event.RegistrationQuestion AS q
                   WHERE q.EventId = @EventId AND q.IsRequired = 1
                     AND NOT EXISTS (SELECT 1 FROM @Answers AS a WHERE a.Ordinal = p.Ordinal AND a.QuestionId = q.Id))
        BEGIN
            SELECT -18 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM @Answers AS a
                   LEFT JOIN Event.RegistrationQuestion AS q ON q.Id = a.QuestionId AND q.EventId = @EventId
                   WHERE q.Id IS NULL
                      OR (q.InputType IN (2, 3) AND NOT EXISTS (SELECT 1 FROM STRING_SPLIT(q.Options, N',') AS o WHERE LTRIM(RTRIM(o.value)) = a.Answer))
                      OR (q.InputType = 4 AND (a.Answer NOT LIKE N'[0-9][0-9][0-9][0-9]-[0-9][0-9]-[0-9][0-9]' OR TRY_CONVERT(date, a.Answer, 23) IS NULL)))
        BEGIN
            SELECT -19 AS Result;
            RETURN;
        END

        BEGIN TRANSACTION;
        UPDATE a
        SET FirstName = p.FirstName, LastName = p.LastName, Email = p.Email, UpdatedAt = SYSUTCDATETIME()
        FROM Event.Attendee AS a
        INNER JOIN @People AS p ON p.AttendeeId = a.Id;

        DELETE aa FROM Event.AttendeeAnswer AS aa INNER JOIN Event.Attendee AS a ON a.Id = aa.AttendeeId WHERE a.BookingId = @BookingId;

        INSERT INTO Event.AttendeeAnswer (AttendeeId, QuestionId, Answer)
        SELECT p.AttendeeId, a.QuestionId, a.Answer
        FROM @Answers AS a
        INNER JOIN @People AS p ON p.Ordinal = a.Ordinal;

        UPDATE Event.Booking SET UpdatedAt = SYSUTCDATETIME() WHERE Id = @BookingId;
        COMMIT TRANSACTION;
        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 5   -- the orders of an event (staff)
    BEGIN
        DECLARE @Allowed bit = 0;
        SELECT @Allowed = 1 FROM dbo.Event AS e WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0;

        SELECT e.Name AS EventName, CAST(CASE WHEN s.SystemKey = 1 THEN 1 ELSE 0 END AS bit) AS IsCompleted
        FROM dbo.Event AS e
        INNER JOIN Event.SupportData AS s ON s.Id = e.StatusId
        WHERE e.Id = @EventId AND @Allowed = 1;

        -- the bookings of this event that match the search, on every column the Orders grid shows (booking code, participant name and e-mail, ticket names, ticket count, total amount, discount codes,
        -- status, booked on); the page and the total count both read this one list
        DECLARE @Hits TABLE (Id int NOT NULL PRIMARY KEY);
        IF @SearchPattern IS NOT NULL AND @Allowed = 1
            INSERT INTO @Hits (Id)
            SELECT b.Id
            FROM Event.Booking AS b
            INNER JOIN Event.Participant AS p ON p.Id = b.ParticipantId
            WHERE b.EventId = @EventId
              AND (b.BookingCode LIKE @SearchPattern OR p.FirstName LIKE @SearchPattern OR p.LastName LIKE @SearchPattern OR CONCAT(p.FirstName, N' ', p.LastName) LIKE @SearchPattern OR p.Email LIKE @SearchPattern
                   OR EXISTS (SELECT 1 FROM Event.BookingItem AS i INNER JOIN Event.Ticket AS t ON t.Id = i.TicketId INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId WHERE i.BookingId = b.Id AND sd.Name LIKE @SearchPattern)
                   OR EXISTS (SELECT 1 FROM Event.BookingItem AS i WHERE i.BookingId = b.Id HAVING CAST(SUM(i.Quantity) AS nvarchar(20)) LIKE @SearchPattern)
                   OR CONCAT(CONVERT(varchar(32), CAST(b.TotalAmount AS money), 1), N' ', CAST(CAST(b.TotalAmount AS decimal(19, 2)) AS varchar(32))) LIKE @SearchPattern
                   OR EXISTS (SELECT 1 FROM Event.BookingItem AS i INNER JOIN Event.BookingDiscount AS bd ON bd.BookingItemId = i.Id INNER JOIN Event.Discount AS d ON d.Id = bd.DiscountId WHERE i.BookingId = b.Id AND d.Code LIKE @SearchPattern)
                   OR CASE b.Status WHEN 1 THEN N'Pending Payment' WHEN 2 THEN N'Confirmed' WHEN 3 THEN N'Cancelled' ELSE N'' END LIKE @SearchPattern
                   OR Event.fn_SearchDateText(CAST(b.CreatedAt AS datetime2(0)), 1) LIKE @SearchPattern);

        -- the page of ids first, then the display columns of those rows only
        WITH Page AS
        (
            SELECT b.Id,
                   ROW_NUMBER() OVER (ORDER BY
                       CASE WHEN @SortBy = 'buyer' AND ISNULL(@SortDescending, 0) = 0 THEN p.LastName END ASC,
                       CASE WHEN @SortBy = 'buyer' AND @SortDescending = 1 THEN p.LastName END DESC,
                       CASE WHEN @SortBy = 'amount' AND ISNULL(@SortDescending, 0) = 0 THEN b.TotalAmount END ASC,
                       CASE WHEN @SortBy = 'amount' AND @SortDescending = 1 THEN b.TotalAmount END DESC,
                       CASE WHEN @SortBy = 'createdAt' AND @SortDescending = 0 THEN b.Id END ASC,
                       b.Id DESC) AS Position
            FROM Event.Booking AS b
            INNER JOIN Event.Participant AS p ON p.Id = b.ParticipantId
            WHERE b.EventId = @EventId AND @Allowed = 1 AND (@SearchPattern IS NULL OR b.Id IN (SELECT h.Id FROM @Hits AS h))
            ORDER BY Position
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
        )
        SELECT b.Id, b.BookingCode, CONCAT(p.FirstName, N' ', p.LastName) AS BuyerName, p.Email AS BuyerEmail,
               (SELECT STRING_AGG(sd.Name, N', ') WITHIN GROUP (ORDER BY sd.Name)
                FROM Event.BookingItem AS i INNER JOIN Event.Ticket AS t ON t.Id = i.TicketId INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId
                WHERE i.BookingId = b.Id) AS Tickets,
               (SELECT SUM(i.Quantity) FROM Event.BookingItem AS i WHERE i.BookingId = b.Id) AS TicketCount,
               b.CreatedAt AS BookedAt, b.TotalAmount,
               (SELECT STRING_AGG(x.Code, N', ') WITHIN GROUP (ORDER BY x.Code)
                FROM (SELECT DISTINCT d.Code FROM Event.BookingItem AS i INNER JOIN Event.BookingDiscount AS bd ON bd.BookingItemId = i.Id
                      INNER JOIN Event.Discount AS d ON d.Id = bd.DiscountId WHERE i.BookingId = b.Id) AS x) AS DiscountCodes,
               b.Status
        FROM Page AS g
        INNER JOIN Event.Booking AS b ON b.Id = g.Id
        INNER JOIN Event.Participant AS p ON p.Id = b.ParticipantId
        ORDER BY g.Position
        OPTION (RECOMPILE);

        SELECT COUNT_BIG(*) AS TotalCount
        FROM Event.Booking AS b
        WHERE b.EventId = @EventId AND b.Source = 1 AND @Allowed = 1 AND (@SearchPattern IS NULL OR b.Id IN (SELECT h.Id FROM @Hits AS h))
        OPTION (RECOMPILE);
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

GO

-- ============================================================
-- Script: 534_Event_SearchAllColumns_Attendee.sql
-- ============================================================
GO
-- Event: the search box of the Attendees grid and of the Badges people grid matches every column the grid shows, anywhere in the text and in any case (script 168 is the model).
-- Event.usp_Attendee_Manage ActionId 1 (the Attendees grid and the Check-In grid): name ("Last, First" and "First Last"), e-mail, ticket name, Free / Paid, attendee code, Added By (Participant, Staff, Import) and the check-in moment ("Not Checked In", or the UTC date and time as stored;
-- the grid shows it in the browser time zone). Event.usp_Badge_Manage ActionId 1: name ("First Last" and "Last, First"), e-mail (attendees only) and role (Participant, Speaker). The "-" the grid shows for a missing e-mail is not searched.
-- The wildcards of the typed text are escaped, so a typed %, _ or [ is an ordinary character. The page and the total count use the same predicate (both read the one hit list). Nothing else changes: the same parameters,
-- result sets, filters, sorting, paging and every other ActionId as in script 122_Event_Attendee_CancelledBooking_LegacyED.sql.
-- Cost: a contains-match cannot use an index seek. Every list is bounded by one event (EventId first, then the live booking); an event holds thousands of attendees at most.
-- Depends on: 122_Event_Attendee_CancelledBooking_LegacyED.sql, 530_Event_SearchAllColumns_SupportDataRoleUser.sql (Event.fn_SearchDateText). Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Event.usp_Attendee_Manage
    @ActionId       int,
    @ParishId       int           = NULL,
    @UserId         int           = NULL,
    @EventId        int           = NULL,
    @Id             int           = NULL,
    @TicketId       int           = NULL,
    @FirstName      nvarchar(50)  = NULL,
    @LastName       nvarchar(50)  = NULL,
    @Email          nvarchar(255) = NULL,
    @Code           varchar(12)   = NULL,
    @Answers        nvarchar(max) = NULL,
    @Rows           nvarchar(max) = NULL,
    @IsPaid         bit           = NULL,
    @CheckedIn      bit           = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         varchar(30)   = NULL,
    @SortDescending bit           = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Offset bigint = (CAST(@PageNumber AS bigint) - 1) * @PageSize, @Allowed bit = 0, @Result int = 0, @Source tinyint, @Participants int, @MaxRegistrations int, @Sold int,
            @Ordered int, @Duplicates int = 0, @BookingId int, @ItemId int, @AttendeeId int, @Checked datetime2(3), @Completed bit = 0, @NewId int,
            @SortKey varchar(12) = CASE WHEN @SortBy IN ('ticket', 'email', 'checkedInAt') THEN @SortBy ELSE 'name' END, @Desc bit = ISNULL(@SortDescending, 0);

    SET @Search = NULLIF(LTRIM(RTRIM(@Search)), N'');
    DECLARE @SearchPattern nvarchar(202) = CASE WHEN @Search IS NULL THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(@Search, N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;

    SELECT @Allowed = 1, @Completed = CAST(CASE WHEN s.SystemKey = 1 THEN 1 ELSE 0 END AS bit)
    FROM dbo.Event AS e
    INNER JOIN Event.SupportData AS s ON s.Id = e.StatusId
    WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0;

    -- The people of ActionIds 3 and 6 (one row for an add) and their answers; Row is the worksheet row of an import, 0 for an add.
    DECLARE @People TABLE (Row int NOT NULL PRIMARY KEY, TicketId int NULL, FirstName nvarchar(50) NOT NULL, LastName nvarchar(50) NOT NULL, Email nvarchar(255) NULL);
    DECLARE @PersonAnswers TABLE (Row int NOT NULL, QuestionId int NOT NULL, Answer nvarchar(1000) NOT NULL, PRIMARY KEY (Row, QuestionId));
    DECLARE @Errors TABLE (Row int NOT NULL, Message nvarchar(200) NOT NULL);

    IF @ActionId IN (3, 4, 6)
    BEGIN
        IF @ActionId = 6
        BEGIN
            INSERT INTO @People (Row, TicketId, FirstName, LastName, Email)
            SELECT j.Row, j.TicketId, ISNULL(LTRIM(RTRIM(j.FirstName)), N''), ISNULL(LTRIM(RTRIM(j.LastName)), N''), NULLIF(LTRIM(RTRIM(j.Email)), N'')
            FROM OPENJSON(@Rows) WITH (Row int '$.Row', TicketId int '$.TicketId', FirstName nvarchar(50) '$.FirstName', LastName nvarchar(50) '$.LastName', Email nvarchar(255) '$.Email') AS j;

            -- blank answers are no answer; a question named twice keeps its first answer
            INSERT INTO @PersonAnswers (Row, QuestionId, Answer)
            SELECT x.Row, x.QuestionId, x.Answer
            FROM (SELECT r.Row, a.QuestionId, LTRIM(RTRIM(a.Answer)) AS Answer,
                         ROW_NUMBER() OVER (PARTITION BY r.Row, a.QuestionId ORDER BY CAST(q.[key] AS int)) AS Position
                  FROM OPENJSON(@Rows) AS p
                  CROSS APPLY OPENJSON(p.value) WITH (Row int '$.Row') AS r
                  CROSS APPLY OPENJSON(p.value, '$.Answers') AS q
                  CROSS APPLY OPENJSON(q.value) WITH (QuestionId int '$.QuestionId', Answer nvarchar(1000) '$.Answer') AS a
                  WHERE a.QuestionId IS NOT NULL AND NULLIF(LTRIM(RTRIM(a.Answer)), N'') IS NOT NULL) AS x
            WHERE x.Position = 1;
        END
        ELSE
        BEGIN
            IF @ActionId = 3
                INSERT INTO @People (Row, TicketId, FirstName, LastName, Email) VALUES (0, @TicketId, ISNULL(LTRIM(RTRIM(@FirstName)), N''), ISNULL(LTRIM(RTRIM(@LastName)), N''), NULLIF(LTRIM(RTRIM(@Email)), N''));

            INSERT INTO @PersonAnswers (Row, QuestionId, Answer)
            SELECT 0, x.QuestionId, x.Answer
            FROM (SELECT a.QuestionId, LTRIM(RTRIM(a.Answer)) AS Answer, ROW_NUMBER() OVER (PARTITION BY a.QuestionId ORDER BY CAST(q.[key] AS int)) AS Position
                  FROM OPENJSON(@Answers) AS q
                  CROSS APPLY OPENJSON(q.value) WITH (QuestionId int '$.QuestionId', Answer nvarchar(1000) '$.Answer') AS a
                  WHERE a.QuestionId IS NOT NULL AND NULLIF(LTRIM(RTRIM(a.Answer)), N'') IS NOT NULL) AS x
            WHERE x.Position = 1;
        END
    END

    IF @ActionId = 1   -- list
    BEGIN
        SELECT e.Name AS EventName, @Completed AS IsCompleted FROM dbo.Event AS e WHERE e.Id = @EventId AND @Allowed = 1;

        -- the attendees that match the search on any column of the grid (the live attendees of this one event only)
        DECLARE @Hits TABLE (Id int NOT NULL PRIMARY KEY);
        IF @SearchPattern IS NOT NULL AND @Allowed = 1
            INSERT INTO @Hits (Id)
            SELECT a.Id
            FROM Event.Attendee AS a
            INNER JOIN Event.Booking AS b ON b.Id = a.BookingId AND b.Status <> 3
            INNER JOIN Event.Ticket AS t ON t.Id = a.TicketId
            INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId
            WHERE a.EventId = @EventId
              AND (CONCAT(a.LastName, N', ', a.FirstName) LIKE @SearchPattern OR CONCAT(a.FirstName, N' ', a.LastName) LIKE @SearchPattern OR a.Email LIKE @SearchPattern
                   OR sd.Name LIKE @SearchPattern OR CASE WHEN t.IsPaid = 1 THEN N'Paid' ELSE N'Free' END LIKE @SearchPattern OR a.AttendeeCode LIKE @SearchPattern
                   OR CASE b.Source WHEN 1 THEN N'Participant' WHEN 2 THEN N'Staff' WHEN 3 THEN N'Import' ELSE N'' END LIKE @SearchPattern
                   OR CASE WHEN a.CheckedInAt IS NULL THEN N'Not Checked In' ELSE N'Checked In' END LIKE @SearchPattern
                   OR (a.CheckedInAt IS NOT NULL AND Event.fn_SearchDateText(CAST(a.CheckedInAt AS datetime2(0)), 1) LIKE @SearchPattern));

        -- the tickets the ticket and paid filters allow (an event has at most 50): a short set the plan can seek with, instead of a probe of Event.Ticket per attendee
        DECLARE @FilterTickets TABLE (Id int NOT NULL PRIMARY KEY);
        IF (@TicketId IS NOT NULL OR @IsPaid IS NOT NULL) AND @Allowed = 1
            INSERT INTO @FilterTickets (Id) SELECT t.Id FROM Event.Ticket AS t WHERE t.EventId = @EventId AND (@TicketId IS NULL OR t.Id = @TicketId) AND (@IsPaid IS NULL OR t.IsPaid = @IsPaid);

        -- the page of ids first, then the display columns of those rows only
        WITH Page AS
        (
            SELECT a.Id,
                   ROW_NUMBER() OVER (ORDER BY
                       CASE WHEN @SortKey = 'name' AND @Desc = 0 THEN a.LastName END ASC,
                       CASE WHEN @SortKey = 'name' AND @Desc = 0 THEN a.FirstName END ASC,
                       CASE WHEN @SortKey = 'name' AND @Desc = 1 THEN a.LastName END DESC,
                       CASE WHEN @SortKey = 'name' AND @Desc = 1 THEN a.FirstName END DESC,
                       CASE WHEN @SortKey = 'ticket' AND @Desc = 0 THEN (SELECT sd.Name FROM Event.Ticket AS t INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId WHERE t.Id = a.TicketId) END ASC,
                       CASE WHEN @SortKey = 'ticket' AND @Desc = 1 THEN (SELECT sd.Name FROM Event.Ticket AS t INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId WHERE t.Id = a.TicketId) END DESC,
                       CASE WHEN @SortKey = 'email' AND @Desc = 0 THEN a.Email END ASC,
                       CASE WHEN @SortKey = 'email' AND @Desc = 1 THEN a.Email END DESC,
                       CASE WHEN @SortKey = 'checkedInAt' AND @Desc = 0 THEN a.CheckedInAt END ASC,
                       CASE WHEN @SortKey = 'checkedInAt' AND @Desc = 1 THEN a.CheckedInAt END DESC,
                       a.Id) AS Position
            FROM Event.Attendee AS a
            WHERE a.EventId = @EventId AND @Allowed = 1
              AND ((@TicketId IS NULL AND @IsPaid IS NULL) OR a.TicketId IN (SELECT x.Id FROM @FilterTickets AS x))
              AND (@CheckedIn IS NULL OR (@CheckedIn = 1 AND a.CheckedInAt IS NOT NULL) OR (@CheckedIn = 0 AND a.CheckedInAt IS NULL))
              AND (@Search IS NULL OR a.Id IN (SELECT h.Id FROM @Hits AS h))
              AND EXISTS (SELECT 1 FROM Event.Booking AS bk WHERE bk.Id = a.BookingId AND bk.Status <> 3)
            ORDER BY Position
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
        )
        SELECT a.Id, a.AttendeeCode, a.TicketId, sd.Name AS TicketName, a.TicketNumber, t.IsPaid, a.FirstName, a.LastName, a.Email, b.Source, a.CheckedInAt, a.CreatedAt
        FROM Page AS g
        INNER JOIN Event.Attendee AS a ON a.Id = g.Id
        INNER JOIN Event.Booking AS b ON b.Id = a.BookingId
        INNER JOIN Event.Ticket AS t ON t.Id = a.TicketId
        INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId
        ORDER BY g.Position
        OPTION (RECOMPILE);

        SELECT COUNT_BIG(*) AS TotalCount
        FROM Event.Attendee AS a
        WHERE a.EventId = @EventId AND @Allowed = 1
          AND ((@TicketId IS NULL AND @IsPaid IS NULL) OR a.TicketId IN (SELECT x.Id FROM @FilterTickets AS x))
          AND (@CheckedIn IS NULL OR (@CheckedIn = 1 AND a.CheckedInAt IS NOT NULL) OR (@CheckedIn = 0 AND a.CheckedInAt IS NULL))
          AND (@Search IS NULL OR a.Id IN (SELECT h.Id FROM @Hits AS h))
          AND EXISTS (SELECT 1 FROM Event.Booking AS bk WHERE bk.Id = a.BookingId AND bk.Status <> 3)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 2   -- by id: header, the attendee, its answers, the questions, the live tickets
    BEGIN
        SELECT e.Name AS EventName, @Completed AS IsCompleted FROM dbo.Event AS e WHERE e.Id = @EventId AND @Allowed = 1;

        SELECT a.Id, a.AttendeeCode, a.TicketId, sd.Name AS TicketName, a.TicketNumber, t.IsPaid, a.FirstName, a.LastName, a.Email, b.Source, a.CheckedInAt, a.CreatedAt
        FROM Event.Attendee AS a
        INNER JOIN Event.Booking AS b ON b.Id = a.BookingId
        INNER JOIN Event.Ticket AS t ON t.Id = a.TicketId
        INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId
        WHERE a.Id = @Id AND a.EventId = @EventId AND b.Status <> 3 AND @Allowed = 1;

        SELECT aa.AttendeeId, aa.QuestionId, aa.Answer
        FROM Event.AttendeeAnswer AS aa
        INNER JOIN Event.Attendee AS a ON a.Id = aa.AttendeeId
        WHERE aa.AttendeeId = @Id AND a.EventId = @EventId AND @Allowed = 1
        ORDER BY aa.QuestionId;

        SELECT q.Id, q.Label, q.InputType, q.Options, q.IsRequired, q.SortOrder
        FROM Event.RegistrationQuestion AS q
        WHERE q.EventId = @EventId AND @Allowed = 1
        ORDER BY q.SortOrder, q.Id;

        SELECT t.Id, sd.Name, t.IsPaid, t.Price, t.Quantity
        FROM Event.Ticket AS t
        INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId
        WHERE t.EventId = @EventId AND t.IsDeleted = 0 AND @Allowed = 1
        ORDER BY sd.Name, t.Id;
    END
    ELSE IF @ActionId IN (3, 6)   -- add one attendee (staff booking) / import many (staff bookings): the same sale rules
    BEGIN
        SET @Source = CASE WHEN @ActionId = 3 THEN 2 ELSE 3 END;

        BEGIN TRANSACTION;

        SELECT @Participants = d.NumberOfParticipants, @MaxRegistrations = ISNULL(rs.MaxRegistrations, 0)
        FROM dbo.Event AS e WITH (UPDLOCK, HOLDLOCK)
        INNER JOIN Event.EventDetail AS d ON d.EventId = e.Id
        LEFT JOIN Event.RegistrationSetting AS rs ON rs.EventId = e.Id
        WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0;

        IF @ActionId = 6
        BEGIN
            INSERT INTO @Errors (Row, Message)
            SELECT p.Row, N'Ticket Is Not A Ticket Of This Event.'
            FROM @People AS p
            LEFT JOIN Event.Ticket AS t ON t.Id = p.TicketId AND t.EventId = @EventId AND t.IsDeleted = 0
            WHERE t.Id IS NULL;

            INSERT INTO @Errors (Row, Message)
            SELECT p.Row, N'First Name And Last Name Are Required.' FROM @People AS p WHERE p.FirstName = N'' OR p.LastName = N'';

            IF NOT EXISTS (SELECT 1 FROM @People)
                INSERT INTO @Errors (Row, Message) VALUES (1, N'The File Has No Rows To Import.');
        END

        IF @Participants IS NULL
            SET @Result = 0;
        ELSE IF @Completed = 1
            SET @Result = -6;
        ELSE IF @ActionId = 3 AND EXISTS (SELECT 1 FROM @People AS p LEFT JOIN Event.Ticket AS t ON t.Id = p.TicketId AND t.EventId = @EventId AND t.IsDeleted = 0 WHERE t.Id IS NULL)
            SET @Result = -16;
        ELSE IF @ActionId = 6 AND EXISTS (SELECT 1 FROM @Errors)
            SET @Result = -22;
        ELSE
        BEGIN
            SELECT @Ordered = COUNT(*) FROM @People;
            SELECT @Sold = COUNT_BIG(*) FROM Event.Attendee AS a INNER JOIN Event.Booking AS b ON b.Id = a.BookingId WHERE a.EventId = @EventId AND b.Status <> 3;

            IF (@Participants > 0 AND @Sold + @Ordered > @Participants) OR (@MaxRegistrations > 0 AND @Sold + @Ordered > @MaxRegistrations)
               OR EXISTS (SELECT 1
                          FROM (SELECT p.TicketId, COUNT(*) AS Quantity FROM @People AS p GROUP BY p.TicketId) AS l
                          INNER JOIN Event.Ticket AS t ON t.Id = l.TicketId
                          WHERE t.Quantity > 0
                            AND l.Quantity + (SELECT COUNT_BIG(*) FROM Event.Attendee AS a INNER JOIN Event.Booking AS b ON b.Id = a.BookingId
                                              WHERE a.TicketId = l.TicketId AND b.Status <> 3) > t.Quantity)
                SET @Result = -17;
            ELSE IF EXISTS (SELECT 1 FROM @People AS p CROSS JOIN Event.RegistrationQuestion AS q
                            WHERE q.EventId = @EventId AND q.IsRequired = 1
                              AND NOT EXISTS (SELECT 1 FROM @PersonAnswers AS a WHERE a.Row = p.Row AND a.QuestionId = q.Id))
                SET @Result = -18;
            ELSE IF EXISTS (SELECT 1 FROM @PersonAnswers AS a
                            LEFT JOIN Event.RegistrationQuestion AS q ON q.Id = a.QuestionId AND q.EventId = @EventId
                            WHERE q.Id IS NULL
                               OR (q.InputType IN (2, 3) AND NOT EXISTS (SELECT 1 FROM STRING_SPLIT(q.Options, N',') AS o WHERE LTRIM(RTRIM(o.value)) = a.Answer))
                               OR (q.InputType = 4 AND (a.Answer NOT LIKE N'[0-9][0-9][0-9][0-9]-[0-9][0-9]-[0-9][0-9]' OR TRY_CONVERT(date, a.Answer, 23) IS NULL)))
                SET @Result = -19;
            ELSE
            BEGIN
                -- e-mail addresses already used in the event, or used by an earlier row of the file (a warning count, P6-7)
                SELECT @Duplicates = COUNT(*)
                FROM @People AS p
                WHERE p.Email IS NOT NULL
                  AND (EXISTS (SELECT 1 FROM Event.Attendee AS a WHERE a.EventId = @EventId AND a.Email = p.Email)
                       OR EXISTS (SELECT 1 FROM @People AS q WHERE q.Email = p.Email AND q.Row < p.Row));

                DECLARE @Numbers TABLE (TicketId int NOT NULL PRIMARY KEY, LastNumber int NOT NULL);
                INSERT INTO @Numbers (TicketId, LastNumber)
                SELECT l.TicketId, ISNULL((SELECT MAX(a.TicketNumber) FROM Event.Attendee AS a WHERE a.TicketId = l.TicketId), 0)
                FROM (SELECT DISTINCT p.TicketId FROM @People AS p) AS l;

                -- one staff booking per person: Confirmed, amounts 0, no discount, the staff user as creator
                DECLARE @BookingMap TABLE (Row int NOT NULL PRIMARY KEY, BookingId int NOT NULL);
                MERGE Event.Booking AS target
                USING (SELECT p.Row, c.BookingCode
                       FROM @People AS p
                       CROSS APPLY (SELECT 'BK' + STRING_AGG(SUBSTRING('0123456789ABCDEFGHJKMNPQRSTVWXYZ', (CAST(SUBSTRING(r.Bytes, n.Position, 1) AS int) % 32) + 1, 1), '')
                                                  WITHIN GROUP (ORDER BY n.Position) AS BookingCode
                                    FROM (SELECT CRYPT_GEN_RANDOM(10, CAST(NEWID() AS varbinary(16)) + CAST(p.Row AS varbinary(4))) AS Bytes) AS r
                                    CROSS JOIN (VALUES (1), (2), (3), (4), (5), (6), (7), (8), (9), (10)) AS n (Position)) AS c) AS source
                ON 1 = 0
                WHEN NOT MATCHED THEN
                    INSERT (EventId, ParticipantId, BookingCode, Status, TicketAmount, DiscountAmount, TotalAmount, Source, CreatedBy)
                    VALUES (@EventId, NULL, source.BookingCode, 2, 0, 0, 0, @Source, @UserId)
                OUTPUT source.Row, inserted.Id INTO @BookingMap (Row, BookingId);

                DECLARE @ItemMap TABLE (BookingId int NOT NULL PRIMARY KEY, ItemId int NOT NULL);
                INSERT INTO Event.BookingItem (BookingId, TicketId, Quantity, UnitPrice, TicketAmount, DiscountAmount, TotalAmount)
                OUTPUT inserted.BookingId, inserted.Id INTO @ItemMap (BookingId, ItemId)
                SELECT m.BookingId, p.TicketId, 1, 0, 0, 0, 0
                FROM @People AS p
                INNER JOIN @BookingMap AS m ON m.Row = p.Row;

                -- the ticket numbers continue after the highest number of the ticket, in the order of the rows; one random code per attendee
                DECLARE @NewAttendees TABLE (AttendeeId int NOT NULL, Row int NOT NULL);
                MERGE Event.Attendee AS target
                USING (SELECT p.Row, m.BookingId, i.ItemId, p.TicketId, n.LastNumber + ROW_NUMBER() OVER (PARTITION BY p.TicketId ORDER BY p.Row) AS TicketNumber,
                              p.FirstName, p.LastName, p.Email, c.AttendeeCode
                       FROM @People AS p
                       INNER JOIN @BookingMap AS m ON m.Row = p.Row
                       INNER JOIN @ItemMap AS i ON i.BookingId = m.BookingId
                       INNER JOIN @Numbers AS n ON n.TicketId = p.TicketId
                       CROSS APPLY (SELECT 'AT' + STRING_AGG(SUBSTRING('0123456789ABCDEFGHJKMNPQRSTVWXYZ', (CAST(SUBSTRING(r.Bytes, k.Position, 1) AS int) % 32) + 1, 1), '')
                                                  WITHIN GROUP (ORDER BY k.Position) AS AttendeeCode
                                    FROM (SELECT CRYPT_GEN_RANDOM(10, CAST(NEWID() AS varbinary(16)) + CAST(p.Row AS varbinary(4))) AS Bytes) AS r
                                    CROSS JOIN (VALUES (1), (2), (3), (4), (5), (6), (7), (8), (9), (10)) AS k (Position)) AS c) AS source
                ON 1 = 0
                WHEN NOT MATCHED THEN
                    INSERT (BookingId, BookingItemId, EventId, TicketId, TicketNumber, AttendeeCode, FirstName, LastName, Email)
                    VALUES (source.BookingId, source.ItemId, @EventId, source.TicketId, source.TicketNumber, source.AttendeeCode, source.FirstName, source.LastName, source.Email)
                OUTPUT inserted.Id, source.Row INTO @NewAttendees (AttendeeId, Row);

                INSERT INTO Event.AttendeeAnswer (AttendeeId, QuestionId, Answer)
                SELECT n.AttendeeId, a.QuestionId, a.Answer
                FROM @PersonAnswers AS a
                INNER JOIN @NewAttendees AS n ON n.Row = a.Row;

                SET @Result = CASE WHEN @ActionId = 3 THEN (SELECT TOP (1) AttendeeId FROM @NewAttendees) ELSE @Ordered END;
            END
        END

        COMMIT TRANSACTION;   -- a refusal wrote nothing: the commit only releases the event lock

        IF @ActionId = 3
            SELECT @Result AS Result;
        ELSE
        BEGIN
            SELECT @Result AS Result, @Duplicates AS DuplicateEmails;
            SELECT e.Row, e.Message FROM @Errors AS e WHERE @Result = -22 ORDER BY e.Row, e.Message;
        END
    END
    ELSE IF @ActionId = 4   -- update
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Event.Attendee AS a WHERE a.Id = @Id AND a.EventId = @EventId AND @Allowed = 1 AND EXISTS (SELECT 1 FROM Event.Booking AS bk WHERE bk.Id = a.BookingId AND bk.Status <> 3))
            SELECT 0 AS Result;
        ELSE IF @Completed = 1
            SELECT -6 AS Result;
        ELSE IF EXISTS (SELECT 1 FROM Event.RegistrationQuestion AS q
                        WHERE q.EventId = @EventId AND q.IsRequired = 1 AND NOT EXISTS (SELECT 1 FROM @PersonAnswers AS a WHERE a.QuestionId = q.Id))
            SELECT -18 AS Result;
        ELSE IF EXISTS (SELECT 1 FROM @PersonAnswers AS a
                        LEFT JOIN Event.RegistrationQuestion AS q ON q.Id = a.QuestionId AND q.EventId = @EventId
                        WHERE q.Id IS NULL
                           OR (q.InputType IN (2, 3) AND NOT EXISTS (SELECT 1 FROM STRING_SPLIT(q.Options, N',') AS o WHERE LTRIM(RTRIM(o.value)) = a.Answer))
                           OR (q.InputType = 4 AND (a.Answer NOT LIKE N'[0-9][0-9][0-9][0-9]-[0-9][0-9]-[0-9][0-9]' OR TRY_CONVERT(date, a.Answer, 23) IS NULL)))
            SELECT -19 AS Result;
        ELSE
        BEGIN
            BEGIN TRANSACTION;
            UPDATE Event.Attendee
            SET FirstName = LTRIM(RTRIM(@FirstName)), LastName = LTRIM(RTRIM(@LastName)), Email = NULLIF(LTRIM(RTRIM(@Email)), N''), UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND EventId = @EventId;

            DELETE FROM Event.AttendeeAnswer WHERE AttendeeId = @Id;

            INSERT INTO Event.AttendeeAnswer (AttendeeId, QuestionId, Answer)
            SELECT @Id, a.QuestionId, a.Answer FROM @PersonAnswers AS a;
            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END
    END
    ELSE IF @ActionId = 5   -- delete (a staff-added or imported attendee that is not checked in)
    BEGIN
        SELECT @BookingId = a.BookingId, @ItemId = a.BookingItemId, @Checked = a.CheckedInAt, @Source = b.Source
        FROM Event.Attendee AS a
        INNER JOIN Event.Booking AS b ON b.Id = a.BookingId
        WHERE a.Id = @Id AND a.EventId = @EventId AND @Allowed = 1;

        IF @BookingId IS NULL
            SELECT 0 AS Result;
        ELSE IF @Completed = 1
            SELECT -6 AS Result;
        ELSE IF @Source = 1
            SELECT -14 AS Result;
        ELSE IF @Checked IS NOT NULL
            SELECT -15 AS Result;
        ELSE
        BEGIN
            BEGIN TRANSACTION;
            DELETE FROM Event.AttendeeAnswer WHERE AttendeeId = @Id;
            DELETE FROM Event.Attendee WHERE Id = @Id;

            -- the staff booking goes with its last attendee
            IF NOT EXISTS (SELECT 1 FROM Event.Attendee AS a WHERE a.BookingId = @BookingId)
            BEGIN
                DELETE bd FROM Event.BookingDiscount AS bd INNER JOIN Event.BookingItem AS i ON i.Id = bd.BookingItemId WHERE i.BookingId = @BookingId;
                DELETE FROM Event.BookingItem WHERE BookingId = @BookingId;
                DELETE FROM Event.Booking WHERE Id = @BookingId;
            END
            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END
    END
    ELSE IF @ActionId = 7   -- check in by code (this event only) or by id
    BEGIN
        SELECT @AttendeeId = a.Id, @Checked = a.CheckedInAt
        FROM Event.Attendee AS a
        WHERE @Allowed = 1 AND a.EventId = @EventId AND EXISTS (SELECT 1 FROM Event.Booking AS bk WHERE bk.Id = a.BookingId AND bk.Status <> 3)
          AND ((@Code IS NOT NULL AND a.AttendeeCode = UPPER(LTRIM(RTRIM(@Code)))) OR (@Code IS NULL AND a.Id = @Id));

        IF @AttendeeId IS NULL
            SET @Result = 0;
        ELSE IF @Completed = 1
            SET @Result = -6;
        ELSE IF @Checked IS NOT NULL
            SET @Result = -15;
        ELSE
        BEGIN
            -- one indexed update; the predicate makes two scanners at once check the attendee in only once
            UPDATE Event.Attendee SET CheckedInAt = SYSUTCDATETIME(), CheckedInBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @AttendeeId AND CheckedInAt IS NULL;
            SET @Result = CASE WHEN @@ROWCOUNT = 1 THEN 1 ELSE -15 END;
        END

        SELECT @Result AS Result, a.Id, a.AttendeeCode, a.TicketId, sd.Name AS TicketName, a.TicketNumber, t.IsPaid, a.FirstName, a.LastName, a.Email, b.Source, a.CheckedInAt, a.CreatedAt
        FROM (VALUES (1)) AS v (One)
        LEFT JOIN Event.Attendee AS a ON a.Id = @AttendeeId
        LEFT JOIN Event.Booking AS b ON b.Id = a.BookingId
        LEFT JOIN Event.Ticket AS t ON t.Id = a.TicketId
        LEFT JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId;
    END
    ELSE IF @ActionId = 8   -- undo check-in
    BEGIN
        SELECT @AttendeeId = a.Id, @Checked = a.CheckedInAt FROM Event.Attendee AS a WHERE a.Id = @Id AND a.EventId = @EventId AND @Allowed = 1 AND EXISTS (SELECT 1 FROM Event.Booking AS bk WHERE bk.Id = a.BookingId AND bk.Status <> 3);

        IF @AttendeeId IS NULL
            SET @Result = 0;
        ELSE IF @Completed = 1
            SET @Result = -6;
        ELSE IF @Checked IS NULL
            SET @Result = -21;
        ELSE
        BEGIN
            UPDATE Event.Attendee SET CheckedInAt = NULL, CheckedInBy = NULL, UpdatedAt = SYSUTCDATETIME() WHERE Id = @AttendeeId AND CheckedInAt IS NOT NULL;
            SET @Result = CASE WHEN @@ROWCOUNT = 1 THEN 1 ELSE -21 END;
        END

        SELECT @Result AS Result, a.Id, a.AttendeeCode, a.TicketId, sd.Name AS TicketName, a.TicketNumber, t.IsPaid, a.FirstName, a.LastName, a.Email, b.Source, a.CheckedInAt, a.CreatedAt
        FROM (VALUES (1)) AS v (One)
        LEFT JOIN Event.Attendee AS a ON a.Id = @AttendeeId
        LEFT JOIN Event.Booking AS b ON b.Id = a.BookingId
        LEFT JOIN Event.Ticket AS t ON t.Id = a.TicketId
        LEFT JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId;
    END
    ELSE IF @ActionId = 9   -- the import template: header, tickets, questions
    BEGIN
        SELECT e.Name AS EventName, @Completed AS IsCompleted FROM dbo.Event AS e WHERE e.Id = @EventId AND @Allowed = 1;

        SELECT t.Id, sd.Name, t.IsPaid
        FROM Event.Ticket AS t
        INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId
        WHERE t.EventId = @EventId AND t.IsDeleted = 0 AND @Allowed = 1
        ORDER BY sd.Name, t.Id;

        SELECT q.Id, q.Label, q.InputType, q.Options, q.IsRequired, q.SortOrder
        FROM Event.RegistrationQuestion AS q
        WHERE q.EventId = @EventId AND @Allowed = 1
        ORDER BY q.SortOrder, q.Id;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Event.usp_Badge_Manage
    @ActionId       int,
    @ParishId       int            = NULL,
    @UserId         int            = NULL,
    @EventId        int            = NULL,
    @Id             int            = NULL,
    @Title          nvarchar(100)  = NULL,
    @BodyText       nvarchar(500)  = NULL,
    @TextColor      char(7)        = NULL,
    @FontSize       tinyint        = NULL,
    @Alignment      tinyint        = NULL,
    @FileName       nvarchar(260)  = NULL,
    @Role           int            = NULL,
    @Keys           nvarchar(max)  = NULL,
    @PageNumber     int            = 1,
    @PageSize       int            = 10,
    @Search         nvarchar(100)  = NULL,
    @SortBy         varchar(30)    = NULL,
    @SortDescending bit            = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Offset bigint = (CAST(@PageNumber AS bigint) - 1) * @PageSize, @Allowed bit = 0, @Completed bit = 0, @NewId int, @Result int = 0, @Stale nvarchar(260), @IsSystem bit,
            @SortKey varchar(12) = CASE WHEN @SortBy = 'role' THEN 'role' ELSE 'name' END, @Desc bit = ISNULL(@SortDescending, 0), @RoleFilter int = ISNULL(@Role, 0);

    SET @Search = NULLIF(LTRIM(RTRIM(@Search)), N'');
    DECLARE @SearchPattern nvarchar(202) = CASE WHEN @Search IS NULL THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(@Search, N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;

    SELECT @Allowed = 1, @Completed = CAST(CASE WHEN s.SystemKey = 1 THEN 1 ELSE 0 END AS bit)
    FROM dbo.Event AS e
    INNER JOIN Event.SupportData AS s ON s.Id = e.StatusId
    WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0;

    IF @ActionId = 1   -- people of the event: attendees and speakers
    BEGIN
        SELECT e.Name AS EventName, @Completed AS IsCompleted FROM dbo.Event AS e WHERE e.Id = @EventId AND @Allowed = 1;

        -- the people that match the search on any column of the grid: name, e-mail (attendees) and role (Participant / Speaker)
        DECLARE @AttendeeHits TABLE (Id int NOT NULL PRIMARY KEY);
        DECLARE @SpeakerHits TABLE (Id int NOT NULL PRIMARY KEY);
        IF @SearchPattern IS NOT NULL AND @Allowed = 1
        BEGIN
            INSERT INTO @AttendeeHits (Id)
            SELECT a.Id FROM Event.Attendee AS a
            WHERE a.EventId = @EventId
              AND (CONCAT(a.FirstName, N' ', a.LastName) LIKE @SearchPattern OR CONCAT(a.LastName, N', ', a.FirstName) LIKE @SearchPattern OR a.Email LIKE @SearchPattern OR N'Participant' LIKE @SearchPattern);

            INSERT INTO @SpeakerHits (Id)
            SELECT s.Id FROM Event.Speaker AS s
            WHERE s.EventId = @EventId AND s.IsDeleted = 0
              AND (CONCAT(s.FirstName, N' ', s.LastName) LIKE @SearchPattern OR CONCAT(s.LastName, N', ', s.FirstName) LIKE @SearchPattern OR N'Speaker' LIKE @SearchPattern);
        END

        ;WITH People AS
        (
            SELECT CAST(a.Id AS bigint) AS RowId, CAST(1 AS tinyint) AS RoleId, a.FirstName, a.LastName, a.Email
            FROM Event.Attendee AS a
            WHERE a.EventId = @EventId AND @Allowed = 1 AND @RoleFilter IN (0, 1)
              AND (@Search IS NULL OR a.Id IN (SELECT h.Id FROM @AttendeeHits AS h))
              AND EXISTS (SELECT 1 FROM Event.Booking AS bk WHERE bk.Id = a.BookingId AND bk.Status <> 3)
            UNION ALL
            SELECT CAST(s.Id AS bigint), CAST(2 AS tinyint), s.FirstName, s.LastName, CAST(NULL AS nvarchar(255))
            FROM Event.Speaker AS s
            WHERE s.EventId = @EventId AND s.IsDeleted = 0 AND @Allowed = 1 AND @RoleFilter IN (0, 2)
              AND (@Search IS NULL OR s.Id IN (SELECT h.Id FROM @SpeakerHits AS h))
        )
        SELECT CASE WHEN p.RoleId = 1 THEN 'A' ELSE 'S' END + CAST(p.RowId AS varchar(12)) AS [Key], CONCAT(p.FirstName, N' ', p.LastName) AS Name, p.Email,
               CASE WHEN p.RoleId = 1 THEN N'Participant' ELSE N'Speaker' END AS Role
        FROM People AS p
        ORDER BY CASE WHEN @SortKey = 'role' AND @Desc = 0 THEN p.RoleId END ASC,
                 CASE WHEN @SortKey = 'role' AND @Desc = 1 THEN p.RoleId END DESC,
                 CASE WHEN @SortKey = 'name' AND @Desc = 0 THEN p.LastName END ASC,
                 CASE WHEN @SortKey = 'name' AND @Desc = 0 THEN p.FirstName END ASC,
                 CASE WHEN @SortKey = 'name' AND @Desc = 1 THEN p.LastName END DESC,
                 CASE WHEN @SortKey = 'name' AND @Desc = 1 THEN p.FirstName END DESC,
                 p.RoleId, p.RowId
        OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT (SELECT COUNT_BIG(*) FROM Event.Attendee AS a
                WHERE a.EventId = @EventId AND @Allowed = 1 AND @RoleFilter IN (0, 1)
                  AND (@Search IS NULL OR a.Id IN (SELECT h.Id FROM @AttendeeHits AS h))
                  AND EXISTS (SELECT 1 FROM Event.Booking AS bk WHERE bk.Id = a.BookingId AND bk.Status <> 3))
             + (SELECT COUNT_BIG(*) FROM Event.Speaker AS s
                WHERE s.EventId = @EventId AND s.IsDeleted = 0 AND @Allowed = 1 AND @RoleFilter IN (0, 2)
                  AND (@Search IS NULL OR s.Id IN (SELECT h.Id FROM @SpeakerHits AS h))) AS TotalCount
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 2   -- the templates of the event: system first
    BEGIN
        SELECT e.Name AS EventName, @Completed AS IsCompleted FROM dbo.Event AS e WHERE e.Id = @EventId AND @Allowed = 1;

        SELECT TOP (200) t.Id, t.Title, t.IsSystem, t.BodyText, t.TextColor, t.FontSize, t.Alignment, CAST(CASE WHEN t.BackgroundFile IS NULL THEN 0 ELSE 1 END AS bit) AS HasBackground
        FROM Event.BadgeTemplate AS t
        WHERE @Allowed = 1 AND t.EventId IS NULL
        UNION ALL
        SELECT TOP (200) t.Id, t.Title, t.IsSystem, t.BodyText, t.TextColor, t.FontSize, t.Alignment, CAST(CASE WHEN t.BackgroundFile IS NULL THEN 0 ELSE 1 END AS bit)
        FROM Event.BadgeTemplate AS t
        WHERE @Allowed = 1 AND t.EventId = @EventId
        ORDER BY IsSystem DESC, Title, Id;
    END
    ELSE IF @ActionId = 3   -- one template
    BEGIN
        SELECT t.Id, t.Title, t.IsSystem, t.BodyText, t.TextColor, t.FontSize, t.Alignment, CAST(CASE WHEN t.BackgroundFile IS NULL THEN 0 ELSE 1 END AS bit) AS HasBackground
        FROM Event.BadgeTemplate AS t
        WHERE t.Id = @Id AND @Allowed = 1 AND (t.EventId IS NULL OR t.EventId = @EventId);
    END
    ELSE IF @ActionId = 4   -- add a template
    BEGIN
        IF @Allowed = 0
            SET @Result = 0;
        ELSE IF EXISTS (SELECT 1 FROM Event.BadgeTemplate AS t WHERE t.EventId = @EventId AND t.Title = LTRIM(RTRIM(@Title))
                        UNION ALL
                        SELECT 1 FROM Event.BadgeTemplate AS t WHERE t.EventId IS NULL AND t.Title = LTRIM(RTRIM(@Title)))
            SET @Result = -23;
        ELSE
        BEGIN
            INSERT INTO Event.BadgeTemplate (EventId, Title, BodyText, TextColor, FontSize, Alignment, BackgroundFile, IsSystem, CreatedBy)
            VALUES (@EventId, LTRIM(RTRIM(@Title)), @BodyText, @TextColor, @FontSize, @Alignment, @FileName, 0, @UserId);
            SET @Result = CAST(SCOPE_IDENTITY() AS int);
        END

        SELECT @Result AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
    END
    ELSE IF @ActionId = 5   -- delete a template
    BEGIN
        SELECT @NewId = t.Id, @IsSystem = t.IsSystem, @Stale = t.BackgroundFile
        FROM Event.BadgeTemplate AS t
        WHERE t.Id = @Id AND @Allowed = 1 AND (t.EventId IS NULL OR t.EventId = @EventId);

        IF @NewId IS NULL
            SELECT 0 AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
        ELSE IF @IsSystem = 1
            SELECT -24 AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
        ELSE
        BEGIN
            DELETE FROM Event.BadgeTemplate WHERE Id = @Id AND EventId = @EventId AND IsSystem = 0;
            SELECT 1 AS Result, @Stale AS FileName;
        END
    END
    ELSE IF @ActionId = 6   -- print data: the header with the template, then the people of the keys
    BEGIN
        SELECT e.Name AS EventName, ISNULL(loc.Name, N'') AS Location, t.BodyText, t.TextColor, t.FontSize, t.Alignment, CAST(CASE WHEN t.BackgroundFile IS NULL THEN 0 ELSE 1 END AS bit) AS HasBackground
        FROM dbo.Event AS e
        INNER JOIN Event.BadgeTemplate AS t ON t.Id = @Id AND (t.EventId IS NULL OR t.EventId = e.Id)
        LEFT JOIN Event.SupportData AS loc ON loc.Id = e.LocationId
        WHERE e.Id = @EventId AND @Allowed = 1;

        SELECT CASE WHEN x.Kind = 'A' THEN 'A' ELSE 'S' END + CAST(x.RowId AS varchar(12)) AS [Key],
               CASE WHEN x.Kind = 'A' THEN CONCAT(a.FirstName, N' ', a.LastName) ELSE CONCAT(s.FirstName, N' ', s.LastName) END AS Name,
               CASE WHEN x.Kind = 'A' THEN N'Participant' ELSE N'Speaker' END AS Role
        FROM (SELECT TOP (200) CAST(k.[key] AS int) AS Position, LEFT(k.value, 1) AS Kind, TRY_CAST(SUBSTRING(k.value, 2, 9) AS int) AS RowId
              FROM OPENJSON(@Keys) AS k
              ORDER BY CAST(k.[key] AS int)) AS x
        LEFT JOIN Event.Attendee AS a ON x.Kind = 'A' AND a.Id = x.RowId AND a.EventId = @EventId AND EXISTS (SELECT 1 FROM Event.Booking AS bk WHERE bk.Id = a.BookingId AND bk.Status <> 3)
        LEFT JOIN Event.Speaker AS s ON x.Kind = 'S' AND s.Id = x.RowId AND s.EventId = @EventId AND s.IsDeleted = 0
        WHERE @Allowed = 1 AND (a.Id IS NOT NULL OR s.Id IS NOT NULL)
          AND EXISTS (SELECT 1 FROM Event.BadgeTemplate AS t WHERE t.Id = @Id AND (t.EventId IS NULL OR t.EventId = @EventId))
        ORDER BY x.Position;
    END
    ELSE IF @ActionId = 7   -- the background file of a template
    BEGIN
        SELECT CAST(1 AS int) AS Result, t.BackgroundFile AS FileName
        FROM Event.BadgeTemplate AS t
        WHERE t.Id = @Id AND @Allowed = 1 AND (t.EventId IS NULL OR t.EventId = @EventId)
        UNION ALL
        SELECT 0, CAST(NULL AS nvarchar(260))
        WHERE NOT EXISTS (SELECT 1 FROM Event.BadgeTemplate AS t WHERE t.Id = @Id AND @Allowed = 1 AND (t.EventId IS NULL OR t.EventId = @EventId));
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

GO

-- ============================================================
-- Script: 535_Event_SearchAllColumns_Operations.sql
-- ============================================================
GO
-- Event: the search box of the Budgets grid and of the Contacts grids matches every column the grid shows, anywhere in the text and in any case (script 168 is the model).
-- Event.usp_Budget_Manage ActionId 5: budget name, category, estimated cost, fund allotted, expenses, paid, number of payments, balance (each amount as "1,250.00" and "1250.00"; the currency code the grid appends is not searched)
-- and the status as shown (In Progress, Completed). Event.usp_Contact_Manage (list ActionIds, own contacts and user contacts): first name, last name, full name, company, e-mail and, where the grid shows them, the phone and the role.
-- The wildcards of the typed text are escaped, so a typed %, _ or [ is an ordinary character. The page and the total count use the same predicate. Nothing else changes: the same parameters, result sets, sorting, paging
-- and every other ActionId as in scripts 113_Event_Operations_LegacyED.sql (Budget) and 158_Event_EventContactLink_LegacyED.sql (Contact).
-- Cost: a contains-match cannot use an index seek. Budgets are bounded by one event (tens of rows; the expense totals are taken in one grouped pass over IX_Expense_EventId_BudgetId only when a search text is typed);
-- contacts are bounded by one organisation (OrgId first), hundreds to a few thousand rows.
-- Depends on: 113_Event_Operations_LegacyED.sql, 158_Event_EventContactLink_LegacyED.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Event.usp_Budget_Manage
    @ActionId        int,
    @ParishId        int            = NULL,
    @UserId          int            = NULL,
    @EventId         int            = NULL,
    @Id              int            = NULL,
    @BudgetId        int            = NULL,
    @Name            nvarchar(150)  = NULL,
    @CategoryId      int            = NULL,
    @EstimatedAmount decimal(18, 2) = NULL,
    @FundAllotted    decimal(18, 2) = NULL,
    @Notes           nvarchar(500)  = NULL,
    @Amount          decimal(18, 2) = NULL,
    @Status          tinyint        = NULL,
    @PaymentDate     date           = NULL,
    @Ids             nvarchar(max)  = NULL,
    @FileName        nvarchar(260)  = NULL,
    @AttachmentName  nvarchar(100)  = NULL,
    @PageNumber      int            = 1,
    @PageSize        int            = 10,
    @Search          nvarchar(100)  = NULL,
    @SortBy          nvarchar(50)   = NULL,
    @SortDescending  bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Found bit = 0, @NewId int, @Previous nvarchar(260), @Allowed bit = 0, @Rows int, @Total decimal(18, 2), @Allotted decimal(18, 2), @Today date,
            @TimeZoneId nvarchar(50), @Offset bigint = (CAST(@PageNumber AS bigint) - 1) * @PageSize;

    SET @Name = LTRIM(RTRIM(@Name));
    SET @Notes = NULLIF(LTRIM(RTRIM(@Notes)), N'');

    -- The write guard: lock the event row, then the event of the parish (0), the Completed lock (-6) and the Budget switch (-9). The transaction it opens is
    -- committed or rolled back by the branch of the action.
    IF @ActionId IN (1, 2, 3, 6, 7, 8, 11)
    BEGIN
        BEGIN TRANSACTION;

        SELECT @Found = 1, @TimeZoneId = TimeZoneId FROM dbo.Event WITH (UPDLOCK) WHERE Id = @EventId AND OrgId = @ParishId AND IsDeleted = 0;
        IF @Found = 0
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT 0 AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
            RETURN;
        END

        IF Event.fn_EventIsCompleted(@EventId) = 1
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT -6 AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Event.EventSetting WHERE EventId = @EventId AND BudgetEnabled = 0)
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT -9 AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
            RETURN;
        END

        SET @Today = CAST(SYSUTCDATETIME() AT TIME ZONE N'UTC' AT TIME ZONE @TimeZoneId AS date);
    END
    ELSE
        SET @Allowed = CASE WHEN EXISTS (SELECT 1 FROM dbo.Event WHERE Id = @EventId AND OrgId = @ParishId AND IsDeleted = 0) THEN 1 ELSE 0 END;

    IF @ActionId = 1        -- insert budget
    BEGIN
        BEGIN TRY
            IF NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @CategoryId AND OrgId = @ParishId AND NodeId = 2)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM Event.Budget WITH (UPDLOCK, HOLDLOCK) WHERE EventId = @EventId AND Name = @Name)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
                RETURN;
            END

            INSERT INTO Event.Budget (EventId, Name, CategoryId, EstimatedAmount, FundAllotted, Notes, CreatedBy)
            VALUES (@EventId, @Name, @CategoryId, @EstimatedAmount, @FundAllotted, @Notes, @UserId);
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            COMMIT TRANSACTION;
            SELECT @NewId AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT -1 AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- update budget
    BEGIN
        BEGIN TRY
            IF NOT EXISTS (SELECT 1 FROM Event.Budget WITH (UPDLOCK) WHERE Id = @Id AND EventId = @EventId)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
                RETURN;
            END

            IF NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @CategoryId AND OrgId = @ParishId AND NodeId = 2)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM Event.Budget WITH (UPDLOCK, HOLDLOCK) WHERE EventId = @EventId AND Name = @Name AND Id <> @Id)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
                RETURN;
            END

            SELECT @Total = ISNULL(SUM(x.Amount), 0) FROM Event.Expense AS x WHERE x.BudgetId = @Id;
            IF @FundAllotted < @Total
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -25 AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
                RETURN;
            END

            UPDATE Event.Budget
            SET Name = @Name, CategoryId = @CategoryId, EstimatedAmount = @EstimatedAmount, FundAllotted = @FundAllotted, Notes = @Notes,
                UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND EventId = @EventId;

            COMMIT TRANSACTION;
            SELECT 1 AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT -1 AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- delete budgets (JSON id list) with their expenses; then the attachment files to remove
    BEGIN
        BEGIN TRY
            DECLARE @Deleted TABLE (Id int NOT NULL PRIMARY KEY);
            DECLARE @Files TABLE (FileName nvarchar(260) NULL);

            INSERT INTO @Deleted (Id)
            SELECT DISTINCT b.Id
            FROM OPENJSON(@Ids) WITH (Id int N'$') AS j
            INNER JOIN Event.Budget AS b WITH (UPDLOCK) ON b.Id = j.Id AND b.EventId = @EventId;

            IF NOT EXISTS (SELECT 1 FROM @Deleted)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
                SELECT CAST(NULL AS nvarchar(260)) AS FileName WHERE 1 = 0;
                RETURN;
            END

            DELETE x
            OUTPUT deleted.AttachmentFile INTO @Files (FileName)
            FROM Event.Expense AS x
            INNER JOIN @Deleted AS d ON d.Id = x.BudgetId;

            DELETE b FROM Event.Budget AS b INNER JOIN @Deleted AS d ON d.Id = b.Id;

            COMMIT TRANSACTION;
            SELECT 1 AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
            SELECT f.FileName FROM @Files AS f WHERE f.FileName IS NOT NULL;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 4   -- budget by id (or the blank form for @Id = 0): header, budget, categories
    BEGIN
        IF @Allowed = 1 AND NOT EXISTS (SELECT 1 FROM Event.SupportDataSeed WHERE OrgId = @ParishId AND NodeId = 2)
        BEGIN
            BEGIN TRY
                BEGIN TRANSACTION;

                IF NOT EXISTS (SELECT 1 FROM Event.SupportDataSeed WITH (UPDLOCK, HOLDLOCK) WHERE OrgId = @ParishId AND NodeId = 2)
                BEGIN
                    INSERT INTO Event.SupportDataSeed (OrgId, NodeId) VALUES (@ParishId, 2);

                    INSERT INTO Event.SupportData (OrgId, NodeId, Name)
                    SELECT @ParishId, 2, d.Name
                    FROM (VALUES (N'Fundraiser'), (N'Retreat'), (N'Festival'), (N'Conference')) AS d (Name)
                    WHERE NOT EXISTS (SELECT 1 FROM Event.SupportData AS s WHERE s.OrgId = @ParishId AND s.NodeId = 2 AND s.Name = d.Name);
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

        SELECT e.Name AS EventName, Event.fn_EventIsCompleted(e.Id) AS IsCompleted, CAST(ISNULL(st.BudgetEnabled, 1) AS bit) AS IsModuleEnabled, e.CurrencyCode
        FROM dbo.Event AS e
        LEFT JOIN Event.EventSetting AS st ON st.EventId = e.Id
        WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0;

        SELECT b.Id, b.Name, b.CategoryId, c.Name AS CategoryName, b.EstimatedAmount, b.FundAllotted, t.ExpenseTotal, t.PaidTotal,
               b.FundAllotted - t.ExpenseTotal AS BalanceAmount, t.ExpenseCount,
               CAST(CASE WHEN b.EstimatedAmount > 0 AND t.PaidTotal >= b.EstimatedAmount THEN 2 ELSE 1 END AS tinyint) AS Status, b.Notes
        FROM Event.Budget AS b
        INNER JOIN Event.SupportData AS c ON c.Id = b.CategoryId
        CROSS APPLY (SELECT ISNULL(SUM(x.Amount), 0) AS ExpenseTotal, ISNULL(SUM(CASE WHEN x.Status = 2 THEN x.Amount END), 0) AS PaidTotal, COUNT(x.Id) AS ExpenseCount
                     FROM Event.Expense AS x WITH (FORCESEEK) WHERE x.EventId = b.EventId AND x.BudgetId = b.Id) AS t
        WHERE b.Id = @Id AND b.EventId = @EventId AND @Allowed = 1
        OPTION (RECOMPILE);

        SELECT TOP (500) s.Id, s.Name
        FROM Event.SupportData AS s
        WHERE s.OrgId = @ParishId AND s.NodeId = 2 AND @Allowed = 1
        ORDER BY s.Name, s.Id;
    END
    ELSE IF @ActionId = 5   -- list: the header with the totals of the event, one page, then the total count
    BEGIN
        SELECT e.Name AS EventName, Event.fn_EventIsCompleted(e.Id) AS IsCompleted, CAST(ISNULL(st.BudgetEnabled, 1) AS bit) AS IsModuleEnabled, e.CurrencyCode,
               ISNULL(bt.TotalEstimated, 0) AS TotalEstimated, ISNULL(bt.TotalAllotted, 0) AS TotalAllotted,
               ISNULL(x.TotalExpenses, 0) AS TotalExpenses, ISNULL(x.TotalPaid, 0) AS TotalPaid
        FROM dbo.Event AS e
        LEFT JOIN Event.EventSetting AS st ON st.EventId = e.Id
        OUTER APPLY (SELECT SUM(b.EstimatedAmount) AS TotalEstimated, SUM(b.FundAllotted) AS TotalAllotted FROM Event.Budget AS b WHERE b.EventId = e.Id) AS bt
        OUTER APPLY (SELECT SUM(ex.Amount) AS TotalExpenses, SUM(CASE WHEN ex.Status = 2 THEN ex.Amount END) AS TotalPaid FROM Event.Expense AS ex WHERE ex.EventId = e.Id) AS x
        WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0;

        DECLARE @Page TABLE (Id int NOT NULL PRIMARY KEY, RowNo int NOT NULL);

        -- The budgets that match the search on any column of the grid, taken once (the page and the total count both read it): name, category, the amounts as the grid shows them
        -- ("1,250.00" and "1250.00"), the number of payments and the status text. Only the budgets of this one event are read.
        DECLARE @SearchPattern nvarchar(202) = CASE WHEN @Search IS NULL OR LTRIM(RTRIM(@Search)) = N'' THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
        DECLARE @BudgetHits TABLE (Id int NOT NULL PRIMARY KEY);
        IF @SearchPattern IS NOT NULL AND @Allowed = 1
            INSERT INTO @BudgetHits (Id)
            SELECT b.Id
            FROM Event.Budget AS b
            INNER JOIN Event.SupportData AS c ON c.Id = b.CategoryId
            LEFT JOIN (SELECT x.BudgetId, SUM(x.Amount) AS ExpenseTotal, SUM(CASE WHEN x.Status = 2 THEN x.Amount END) AS PaidTotal, COUNT(x.Id) AS ExpenseCount
                       FROM Event.Expense AS x WHERE x.EventId = @EventId GROUP BY x.BudgetId) AS t ON t.BudgetId = b.Id
            WHERE b.EventId = @EventId
              AND (b.Name LIKE @SearchPattern OR c.Name LIKE @SearchPattern
                   OR CONCAT(CONVERT(varchar(32), CAST(b.EstimatedAmount AS money), 1), N' ', CAST(CAST(b.EstimatedAmount AS decimal(19, 2)) AS varchar(32))) LIKE @SearchPattern
                   OR CONCAT(CONVERT(varchar(32), CAST(b.FundAllotted AS money), 1), N' ', CAST(CAST(b.FundAllotted AS decimal(19, 2)) AS varchar(32))) LIKE @SearchPattern
                   OR CONCAT(CONVERT(varchar(32), CAST(ISNULL(t.ExpenseTotal, 0) AS money), 1), N' ', CAST(CAST(ISNULL(t.ExpenseTotal, 0) AS decimal(19, 2)) AS varchar(32))) LIKE @SearchPattern
                   OR CONCAT(CONVERT(varchar(32), CAST(ISNULL(t.PaidTotal, 0) AS money), 1), N' ', CAST(CAST(ISNULL(t.PaidTotal, 0) AS decimal(19, 2)) AS varchar(32))) LIKE @SearchPattern
                   OR CAST(ISNULL(t.ExpenseCount, 0) AS nvarchar(20)) LIKE @SearchPattern
                   OR CONCAT(CONVERT(varchar(32), CAST(b.FundAllotted - ISNULL(t.ExpenseTotal, 0) AS money), 1), N' ', CAST(CAST(b.FundAllotted - ISNULL(t.ExpenseTotal, 0) AS decimal(19, 2)) AS varchar(32))) LIKE @SearchPattern
                   OR CASE WHEN b.EstimatedAmount > 0 AND ISNULL(t.PaidTotal, 0) >= b.EstimatedAmount THEN N'Completed' ELSE N'In Progress' END LIKE @SearchPattern);

        -- The page is chosen first, the totals are then computed for its rows only. Name, estimated and allotted read the budgets alone (the name sort reads
        -- UX_Budget_EventId_Name in order); the balance sort needs the totals of every budget of the event, taken in one grouped pass over IX_Expense_EventId_BudgetId.
        -- The sort is a CASE whitelist folded by OPTION (RECOMPILE); an unknown sort falls back to the name.
        IF @SortBy = N'balance'
            INSERT INTO @Page (Id, RowNo)
            SELECT b.Id,
                   ROW_NUMBER() OVER (ORDER BY CASE WHEN @SortDescending = 0 THEN b.FundAllotted - ISNULL(t.ExpenseTotal, 0) END ASC,
                                               CASE WHEN @SortDescending = 1 THEN b.FundAllotted - ISNULL(t.ExpenseTotal, 0) END DESC, b.Id)
            FROM Event.Budget AS b
            LEFT JOIN (SELECT x.BudgetId, SUM(x.Amount) AS ExpenseTotal FROM Event.Expense AS x WHERE x.EventId = @EventId GROUP BY x.BudgetId) AS t ON t.BudgetId = b.Id
            WHERE b.EventId = @EventId AND @Allowed = 1 AND (@SearchPattern IS NULL OR b.Id IN (SELECT h.Id FROM @BudgetHits AS h))
            ORDER BY
                CASE WHEN @SortDescending = 0 THEN b.FundAllotted - ISNULL(t.ExpenseTotal, 0) END ASC,
                CASE WHEN @SortDescending = 1 THEN b.FundAllotted - ISNULL(t.ExpenseTotal, 0) END DESC,
                b.Id
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE
            INSERT INTO @Page (Id, RowNo)
            SELECT b.Id,
                   ROW_NUMBER() OVER (ORDER BY CASE WHEN @SortBy = N'estimated' AND @SortDescending = 0 THEN b.EstimatedAmount END ASC,
                                               CASE WHEN @SortBy = N'estimated' AND @SortDescending = 1 THEN b.EstimatedAmount END DESC,
                                               CASE WHEN @SortBy = N'allotted' AND @SortDescending = 0 THEN b.FundAllotted END ASC,
                                               CASE WHEN @SortBy = N'allotted' AND @SortDescending = 1 THEN b.FundAllotted END DESC,
                                               CASE WHEN @SortDescending = 0 THEN b.Name END ASC,
                                               CASE WHEN @SortDescending = 1 THEN b.Name END DESC, b.Id)
            FROM Event.Budget AS b
            WHERE b.EventId = @EventId AND @Allowed = 1 AND (@SearchPattern IS NULL OR b.Id IN (SELECT h.Id FROM @BudgetHits AS h))
            ORDER BY
                CASE WHEN @SortBy = N'estimated' AND @SortDescending = 0 THEN b.EstimatedAmount END ASC,
                CASE WHEN @SortBy = N'estimated' AND @SortDescending = 1 THEN b.EstimatedAmount END DESC,
                CASE WHEN @SortBy = N'allotted' AND @SortDescending = 0 THEN b.FundAllotted END ASC,
                CASE WHEN @SortBy = N'allotted' AND @SortDescending = 1 THEN b.FundAllotted END DESC,
                CASE WHEN @SortDescending = 0 THEN b.Name END ASC,
                CASE WHEN @SortDescending = 1 THEN b.Name END DESC,
                b.Id
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        -- RowNo is the position in the requested order, so the page keeps it.
        SELECT b.Id, b.Name, b.CategoryId, c.Name AS CategoryName, b.EstimatedAmount, b.FundAllotted, t.ExpenseTotal, t.PaidTotal,
               b.FundAllotted - t.ExpenseTotal AS BalanceAmount, t.ExpenseCount,
               CAST(CASE WHEN b.EstimatedAmount > 0 AND t.PaidTotal >= b.EstimatedAmount THEN 2 ELSE 1 END AS tinyint) AS Status
        FROM @Page AS p
        INNER JOIN Event.Budget AS b ON b.Id = p.Id
        INNER JOIN Event.SupportData AS c ON c.Id = b.CategoryId
        CROSS APPLY (SELECT ISNULL(SUM(x.Amount), 0) AS ExpenseTotal, ISNULL(SUM(CASE WHEN x.Status = 2 THEN x.Amount END), 0) AS PaidTotal, COUNT(x.Id) AS ExpenseCount
                     FROM Event.Expense AS x WITH (FORCESEEK) WHERE x.EventId = b.EventId AND x.BudgetId = b.Id) AS t
        ORDER BY p.RowNo
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Event.Budget AS b
        WHERE b.EventId = @EventId AND @Allowed = 1 AND (@SearchPattern IS NULL OR b.Id IN (SELECT h.Id FROM @BudgetHits AS h))
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- insert expense
    BEGIN
        BEGIN TRY
            SELECT @Allotted = FundAllotted FROM Event.Budget WITH (UPDLOCK) WHERE Id = @BudgetId AND EventId = @EventId;
            IF @Allotted IS NULL
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
                RETURN;
            END

            IF @Status = 2 AND @PaymentDate > @Today
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -5 AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
                RETURN;
            END

            SELECT @Total = ISNULL(SUM(x.Amount), 0) FROM Event.Expense AS x WHERE x.BudgetId = @BudgetId;
            IF @Total + @Amount > @Allotted
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -26 AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
                RETURN;
            END

            INSERT INTO Event.Expense (BudgetId, EventId, Name, Amount, Status, PaymentDate, CreatedBy)
            VALUES (@BudgetId, @EventId, @Name, @Amount, @Status, CASE WHEN @Status = 2 THEN @PaymentDate END, @UserId);
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            COMMIT TRANSACTION;
            SELECT @NewId AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 7   -- update expense
    BEGIN
        BEGIN TRY
            SELECT @BudgetId = BudgetId FROM Event.Expense WITH (UPDLOCK) WHERE Id = @Id AND EventId = @EventId;
            IF @BudgetId IS NULL
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
                RETURN;
            END

            SELECT @Allotted = FundAllotted FROM Event.Budget WITH (UPDLOCK) WHERE Id = @BudgetId;

            IF @Status = 2 AND @PaymentDate > @Today
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -5 AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
                RETURN;
            END

            SELECT @Total = ISNULL(SUM(x.Amount), 0) FROM Event.Expense AS x WHERE x.BudgetId = @BudgetId AND x.Id <> @Id;
            IF @Total + @Amount > @Allotted
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -26 AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
                RETURN;
            END

            UPDATE Event.Expense
            SET Name = @Name, Amount = @Amount, Status = @Status, PaymentDate = CASE WHEN @Status = 2 THEN @PaymentDate END,
                UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND EventId = @EventId;

            COMMIT TRANSACTION;
            SELECT 1 AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 8   -- delete expense: returns its attachment so the service removes the file
    BEGIN
        BEGIN TRY
            SELECT @Previous = AttachmentFile, @NewId = Id FROM Event.Expense WITH (UPDLOCK) WHERE Id = @Id AND EventId = @EventId;
            IF @NewId IS NULL
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
                RETURN;
            END

            DELETE FROM Event.Expense WHERE Id = @Id AND EventId = @EventId;

            COMMIT TRANSACTION;
            SELECT 1 AS Result, @Previous AS FileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 9   -- expense by id
    BEGIN
        SELECT x.Id, x.BudgetId, x.Name, x.Amount, x.Status, x.PaymentDate, CAST(CASE WHEN x.AttachmentFile IS NULL THEN 0 ELSE 1 END AS bit) AS HasAttachment,
               x.AttachmentName, x.CreatedAt
        FROM Event.Expense AS x
        WHERE x.Id = @Id AND x.EventId = @EventId AND @Allowed = 1;
    END
    ELSE IF @ActionId = 10  -- expenses of a budget: one page, then the total count
    BEGIN
        SET @Allowed = CASE WHEN @Allowed = 1 AND EXISTS (SELECT 1 FROM Event.Budget WHERE Id = @BudgetId AND EventId = @EventId) THEN 1 ELSE 0 END;

        -- The search box matches every column the Expenses grid shows, anywhere in the text: payment for, amount ("1,250.00" and "1250.00"), payment status (Pending, Paid), payment date (MM/DD/YYYY) and attachment name.
        DECLARE @ExpenseSearch nvarchar(202) = CASE WHEN @Search IS NULL OR LTRIM(RTRIM(@Search)) = N'' THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;

        SELECT x.Id, x.BudgetId, x.Name, x.Amount, x.Status, x.PaymentDate, CAST(CASE WHEN x.AttachmentFile IS NULL THEN 0 ELSE 1 END AS bit) AS HasAttachment,
               x.AttachmentName, x.CreatedAt
        FROM Event.Expense AS x
        WHERE x.BudgetId = @BudgetId AND @Allowed = 1 AND (@ExpenseSearch IS NULL OR x.Name LIKE @ExpenseSearch OR CONCAT(CONVERT(varchar(32), CAST(x.Amount AS money), 1), N' ', CAST(CAST(x.Amount AS decimal(19, 2)) AS varchar(32))) LIKE @ExpenseSearch OR CASE WHEN x.Status = 2 THEN N'Paid' ELSE N'Pending' END LIKE @ExpenseSearch OR CONVERT(nvarchar(10), x.PaymentDate, 101) LIKE @ExpenseSearch OR x.AttachmentName LIKE @ExpenseSearch)
        ORDER BY
            CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN x.Name END ASC,
            CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN x.Name END DESC,
            CASE WHEN @SortBy = N'amount' AND @SortDescending = 0 THEN x.Amount END ASC,
            CASE WHEN @SortBy = N'amount' AND @SortDescending = 1 THEN x.Amount END DESC,
            CASE WHEN ISNULL(@SortBy, N'') = N'date' AND @SortDescending = 0 THEN x.PaymentDate END ASC,
            CASE WHEN ISNULL(@SortBy, N'') NOT IN (N'name', N'amount') AND NOT (ISNULL(@SortBy, N'') = N'date' AND @SortDescending = 0) THEN x.PaymentDate END DESC,
            CASE WHEN ISNULL(@SortBy, N'') = N'date' AND @SortDescending = 0 THEN x.Id END ASC,
            x.Id DESC
        OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount FROM Event.Expense AS x WHERE x.BudgetId = @BudgetId AND @Allowed = 1 AND (@ExpenseSearch IS NULL OR x.Name LIKE @ExpenseSearch OR CONCAT(CONVERT(varchar(32), CAST(x.Amount AS money), 1), N' ', CAST(CAST(x.Amount AS decimal(19, 2)) AS varchar(32))) LIKE @ExpenseSearch OR CASE WHEN x.Status = 2 THEN N'Paid' ELSE N'Pending' END LIKE @ExpenseSearch OR CONVERT(nvarchar(10), x.PaymentDate, 101) LIKE @ExpenseSearch OR x.AttachmentName LIKE @ExpenseSearch) OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 11  -- set the attachment (NULL removes it): returns the previous file
    BEGIN
        BEGIN TRY
            SELECT @Previous = AttachmentFile, @NewId = Id FROM Event.Expense WITH (UPDLOCK) WHERE Id = @Id AND EventId = @EventId;
            IF @NewId IS NULL
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
                RETURN;
            END

            UPDATE Event.Expense
            SET AttachmentFile = @FileName, AttachmentName = CASE WHEN @FileName IS NULL THEN NULL ELSE @AttachmentName END,
                UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND EventId = @EventId;

            COMMIT TRANSACTION;
            SELECT 1 AS Result, @Previous AS FileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 12  -- the attachment of an expense (for the download)
    BEGIN
        SELECT @Previous = x.AttachmentFile, @AttachmentName = x.AttachmentName
        FROM Event.Expense AS x
        WHERE x.Id = @Id AND x.EventId = @EventId AND @Allowed = 1;

        SELECT CAST(CASE WHEN @Previous IS NULL THEN 0 ELSE 1 END AS int) AS Result, @Previous AS FileName, @AttachmentName AS AttachmentName;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Event.usp_Contact_Manage
    @ActionId       int,
    @ParishId       int           = NULL,
    @UserId         int           = NULL,
    @Id             int           = NULL,
    @ContactUserId  int           = NULL,
    @FirstName      nvarchar(50)  = NULL,
    @LastName       nvarchar(50)  = NULL,
    @CategoryId     int           = NULL,
    @Company        nvarchar(50)  = NULL,
    @JobTitle       nvarchar(50)  = NULL,
    @Email          nvarchar(255) = NULL,
    @Phone          nvarchar(20)  = NULL,
    @Notes          nvarchar(500) = NULL,
    @IsFavourite    bit           = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0,
    @EventId        int           = NULL,
    @ContactIds     nvarchar(max) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @NewId int, @Count int, @Offset bigint = (CAST(@PageNumber AS bigint) - 1) * @PageSize;
    DECLARE @SearchPattern nvarchar(202) = CASE WHEN @Search IS NULL OR LTRIM(RTRIM(@Search)) = N'' THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;

    SET @FirstName = LTRIM(RTRIM(@FirstName));
    SET @LastName = NULLIF(LTRIM(RTRIM(@LastName)), N'');
    SET @Company = LTRIM(RTRIM(@Company));
    SET @JobTitle = LTRIM(RTRIM(@JobTitle));
    SET @Email = LTRIM(RTRIM(@Email));
    SET @Phone = LTRIM(RTRIM(@Phone));
    SET @Notes = NULLIF(LTRIM(RTRIM(@Notes)), N'');

    IF @ActionId IN (1, 2)  -- insert or update
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF @ActionId = 2 AND NOT EXISTS (SELECT 1 FROM Event.Contact WITH (UPDLOCK) WHERE Id = @Id AND OrgId = @ParishId)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END


            IF NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @CategoryId AND OrgId = @ParishId AND NodeId = 2)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Result;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM Event.Contact WITH (UPDLOCK, HOLDLOCK) WHERE OrgId = @ParishId AND Email = @Email AND (@ActionId = 1 OR Id <> @Id))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END

            IF @ActionId = 1
            BEGIN
                INSERT INTO Event.Contact (OrgId, FirstName, LastName, CategoryId, Company, JobTitle, Email, Phone, Notes, CreatedBy)
                VALUES (@ParishId, @FirstName, @LastName, @CategoryId, @Company, @JobTitle, @Email, @Phone, @Notes, @UserId);
                SET @NewId = CAST(SCOPE_IDENTITY() AS int);
            END
            ELSE
            BEGIN
                UPDATE Event.Contact
                SET FirstName = @FirstName, LastName = @LastName, CategoryId = @CategoryId, Company = @Company, JobTitle = @JobTitle, Email = @Email, Phone = @Phone,
                    Notes = @Notes, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @Id AND OrgId = @ParishId;
                SET @NewId = 1;
            END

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
    ELSE IF @ActionId = 3   -- delete (hard; the link rows of the events go with it)
    BEGIN
        BEGIN TRANSACTION;

        DELETE FROM Event.EventContact WHERE ContactId = @Id AND OrgId = @ParishId;
        DELETE FROM Event.Contact WHERE Id = @Id AND OrgId = @ParishId;
        SET @Count = @@ROWCOUNT;

        COMMIT TRANSACTION;
        SELECT CASE WHEN @Count = 0 THEN 0 ELSE 1 END AS Result;
    END
    ELSE IF @ActionId = 4   -- by id (or the form options for @Id = 0): the contact, the categories
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Event.SupportDataSeed WHERE OrgId = @ParishId AND NodeId = 2)
        BEGIN
            BEGIN TRY
                BEGIN TRANSACTION;

                IF NOT EXISTS (SELECT 1 FROM Event.SupportDataSeed WITH (UPDLOCK, HOLDLOCK) WHERE OrgId = @ParishId AND NodeId = 2)
                BEGIN
                    INSERT INTO Event.SupportDataSeed (OrgId, NodeId) VALUES (@ParishId, 2);

                    INSERT INTO Event.SupportData (OrgId, NodeId, Name)
                    SELECT @ParishId, 2, d.Name
                    FROM (VALUES (N'Fundraiser'), (N'Retreat'), (N'Festival'), (N'Conference')) AS d (Name)
                    WHERE NOT EXISTS (SELECT 1 FROM Event.SupportData AS s WHERE s.OrgId = @ParishId AND s.NodeId = 2 AND s.Name = d.Name);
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

        SELECT c.Id, c.FirstName, c.LastName, c.CategoryId, s.Name AS CategoryName, c.Company, c.JobTitle, c.Email, c.Phone, c.IsFavourite, c.Notes
        FROM Event.Contact AS c
        INNER JOIN Event.SupportData AS s ON s.Id = c.CategoryId
        WHERE c.Id = @Id AND c.OrgId = @ParishId;

        SELECT TOP (500) s.Id, s.Name
        FROM Event.SupportData AS s
        WHERE s.OrgId = @ParishId AND s.NodeId = 2
        ORDER BY s.Name, s.Id;
    END
    ELSE IF @ActionId = 5   -- contacts: one page (favourites first), then the total count
    BEGIN
        -- One statement; the sort is a CASE whitelist folded by OPTION (RECOMPILE), so the default (favourites first, then the name) reads
        -- IX_Contact_OrgId_Favourite_Name backwards on IsFavourite and forwards on the name. An unknown sort falls back to the name.
        -- The page is chosen first (the derived table), then the category name of its rows is read by primary key: a join before the offset read SupportData once per
        -- skipped row (100,000 reads on page 5,000 in the plan check).
        SELECT p.Id, p.FirstName, p.LastName, p.CategoryId, s.Name AS CategoryName, p.Company, p.JobTitle, p.Email, p.Phone, p.IsFavourite
        FROM (SELECT c.Id, c.FirstName, c.LastName, c.CategoryId, c.Company, c.JobTitle, c.Email, c.Phone, c.IsFavourite
              FROM Event.Contact AS c
              WHERE c.OrgId = @ParishId
                AND (@SearchPattern IS NULL OR CONCAT(c.FirstName, N' ', c.LastName) LIKE @SearchPattern OR c.FirstName LIKE @SearchPattern OR c.LastName LIKE @SearchPattern OR c.Company LIKE @SearchPattern OR c.JobTitle LIKE @SearchPattern OR c.Email LIKE @SearchPattern OR c.Phone LIKE @SearchPattern OR (c.IsFavourite = 1 AND N'Favourite' LIKE @SearchPattern)
                       OR EXISTS (SELECT 1 FROM Event.SupportData AS sd WHERE sd.Id = c.CategoryId AND sd.Name LIKE @SearchPattern))
              ORDER BY
                  c.IsFavourite DESC,
                  CASE WHEN @SortBy = N'company' AND @SortDescending = 0 THEN c.Company END ASC,
                  CASE WHEN @SortBy = N'company' AND @SortDescending = 1 THEN c.Company END DESC,
                  CASE WHEN @SortBy = N'email' AND @SortDescending = 0 THEN c.Email END ASC,
                  CASE WHEN @SortBy = N'email' AND @SortDescending = 1 THEN c.Email END DESC,
                  CASE WHEN @SortDescending = 0 THEN c.FirstName END ASC,
                  CASE WHEN @SortDescending = 1 THEN c.FirstName END DESC,
                  CASE WHEN @SortDescending = 0 THEN c.LastName END ASC,
                  CASE WHEN @SortDescending = 1 THEN c.LastName END DESC,
                  c.Id
              OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY) AS p
        INNER JOIN Event.SupportData AS s ON s.Id = p.CategoryId
        ORDER BY
            p.IsFavourite DESC,
            CASE WHEN @SortBy = N'company' AND @SortDescending = 0 THEN p.Company END ASC,
            CASE WHEN @SortBy = N'company' AND @SortDescending = 1 THEN p.Company END DESC,
            CASE WHEN @SortBy = N'email' AND @SortDescending = 0 THEN p.Email END ASC,
            CASE WHEN @SortBy = N'email' AND @SortDescending = 1 THEN p.Email END DESC,
            CASE WHEN @SortDescending = 0 THEN p.FirstName END ASC,
            CASE WHEN @SortDescending = 1 THEN p.FirstName END DESC,
            CASE WHEN @SortDescending = 0 THEN p.LastName END ASC,
            CASE WHEN @SortDescending = 1 THEN p.LastName END DESC,
            p.Id
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Event.Contact AS c
        WHERE c.OrgId = @ParishId
          AND (@SearchPattern IS NULL OR CONCAT(c.FirstName, N' ', c.LastName) LIKE @SearchPattern OR c.FirstName LIKE @SearchPattern OR c.LastName LIKE @SearchPattern OR c.Company LIKE @SearchPattern OR c.JobTitle LIKE @SearchPattern OR c.Email LIKE @SearchPattern OR c.Phone LIKE @SearchPattern OR (c.IsFavourite = 1 AND N'Favourite' LIKE @SearchPattern)
                       OR EXISTS (SELECT 1 FROM Event.SupportData AS sd WHERE sd.Id = c.CategoryId AND sd.Name LIKE @SearchPattern))
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- parish users: one page (favourites first), then the total count
    BEGIN
        SELECT u.UserId, LTRIM(RTRIM(ISNULL(u.FirstName, N'') + N' ' + ISNULL(u.LastName, N''))) AS Name, ISNULL(u.Email, N'') AS Email, CAST(CASE WHEN u.EMSRoleId = 2 THEN N'Event Manager' ELSE r.RoleName END AS nvarchar(50)) AS RoleName,
               CAST(CASE WHEN f.UserId IS NULL THEN 0 ELSE 1 END AS bit) AS IsFavourite
        FROM dbo.UserDetails AS u
        LEFT JOIN dbo.Roles AS r ON r.RoleId = u.EMSRoleId
        LEFT JOIN Event.ContactUserFavourite AS f ON f.OrgId = @ParishId AND f.UserId = u.UserId
        WHERE u.OrgId = @ParishId AND (u.IsDeleted = 0 OR u.IsDeleted IS NULL)
          AND (@SearchPattern IS NULL OR CONCAT(u.FirstName, N' ', u.LastName) LIKE @SearchPattern OR u.FirstName LIKE @SearchPattern OR u.LastName LIKE @SearchPattern OR u.Email LIKE @SearchPattern
                       OR CASE WHEN u.EMSRoleId = 2 THEN N'Event Manager' ELSE (SELECT r.RoleName FROM dbo.Roles AS r WHERE r.RoleId = u.EMSRoleId) END LIKE @SearchPattern)
        ORDER BY
            CASE WHEN f.UserId IS NULL THEN 1 ELSE 0 END,
            CASE WHEN @SortBy = N'email' AND @SortDescending = 0 THEN u.Email END ASC,
            CASE WHEN @SortBy = N'email' AND @SortDescending = 1 THEN u.Email END DESC,
            CASE WHEN @SortDescending = 0 THEN u.LastName END ASC,
            CASE WHEN @SortDescending = 1 THEN u.LastName END DESC,
            CASE WHEN @SortDescending = 0 THEN u.FirstName END ASC,
            CASE WHEN @SortDescending = 1 THEN u.FirstName END DESC,
            u.UserId
        OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM dbo.UserDetails AS u
        WHERE u.OrgId = @ParishId AND (u.IsDeleted = 0 OR u.IsDeleted IS NULL)
          AND (@SearchPattern IS NULL OR CONCAT(u.FirstName, N' ', u.LastName) LIKE @SearchPattern OR u.FirstName LIKE @SearchPattern OR u.LastName LIKE @SearchPattern OR u.Email LIKE @SearchPattern
                       OR CASE WHEN u.EMSRoleId = 2 THEN N'Event Manager' ELSE (SELECT r.RoleName FROM dbo.Roles AS r WHERE r.RoleId = u.EMSRoleId) END LIKE @SearchPattern)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 7   -- set the favourite flag of a contact
    BEGIN
        UPDATE Event.Contact SET IsFavourite = @IsFavourite, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id AND OrgId = @ParishId;
        SELECT CASE WHEN @@ROWCOUNT = 0 THEN 0 ELSE 1 END AS Result;
    END
    ELSE IF @ActionId = 8   -- set the favourite flag of a user of the parish
    BEGIN
        BEGIN TRY
            IF NOT EXISTS (SELECT 1 FROM dbo.UserDetails WHERE UserId = @ContactUserId AND OrgId = @ParishId AND (IsDeleted = 0 OR IsDeleted IS NULL))
            BEGIN
                SELECT 0 AS Result;
                RETURN;
            END

            IF @IsFavourite = 1
                INSERT INTO Event.ContactUserFavourite (OrgId, UserId, CreatedBy)
                SELECT @ParishId, @ContactUserId, @UserId
                WHERE NOT EXISTS (SELECT 1 FROM Event.ContactUserFavourite WHERE OrgId = @ParishId AND UserId = @ContactUserId);
            ELSE
                DELETE FROM Event.ContactUserFavourite WHERE OrgId = @ParishId AND UserId = @ContactUserId;

            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            -- Two requests marking the same user at once: the primary key keeps one row, the second is already done.
            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT 1 AS Result;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 9   -- public list (anonymous): is the event public, then its contacts
    BEGIN
        SELECT e.Id AS EventId
        FROM dbo.Event AS e
        INNER JOIN Event.SupportData AS ps ON ps.Id = e.StatusId
        WHERE e.Id = @EventId AND e.IsDeleted = 0 AND e.EndsAtUtc > SYSUTCDATETIME() AND ISNULL(ps.SystemKey, 0) <> 1;

        SELECT c.FirstName, c.LastName, c.JobTitle, c.Company, c.Email, c.Phone
        FROM dbo.Event AS e
        INNER JOIN Event.SupportData AS ps ON ps.Id = e.StatusId
        INNER JOIN Event.EventContact AS ec ON ec.EventId = e.Id AND ec.OrgId = e.OrgId
        INNER JOIN Event.Contact AS c ON c.Id = ec.ContactId AND c.OrgId = ec.OrgId
        WHERE e.Id = @EventId AND e.IsDeleted = 0 AND e.EndsAtUtc > SYSUTCDATETIME() AND ISNULL(ps.SystemKey, 0) <> 1
        ORDER BY c.FirstName, c.LastName, c.Id;
    END
    ELSE IF @ActionId = 10  -- the contacts picked for an event (staff)
    BEGIN
        SELECT c.Id, c.FirstName, c.LastName, c.JobTitle, c.Company, c.Email, c.Phone
        FROM dbo.Event AS e
        INNER JOIN Event.EventContact AS ec ON ec.EventId = e.Id AND ec.OrgId = e.OrgId
        INNER JOIN Event.Contact AS c ON c.Id = ec.ContactId AND c.OrgId = ec.OrgId
        WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0
        ORDER BY c.FirstName, c.LastName, c.Id;
    END
    ELSE IF @ActionId = 11  -- replace the contacts picked for an event
    BEGIN
        BEGIN TRY
            DECLARE @Ids TABLE (ContactId int NOT NULL PRIMARY KEY);

            IF @ContactIds IS NOT NULL AND LTRIM(RTRIM(@ContactIds)) <> N''
                INSERT INTO @Ids (ContactId)
                SELECT DISTINCT CAST(LTRIM(RTRIM(value)) AS int) FROM STRING_SPLIT(@ContactIds, N',') WHERE LTRIM(RTRIM(value)) <> N'';

            IF (SELECT COUNT(1) FROM @Ids) > 50
            BEGIN
                SELECT -5 AS Result;
                RETURN;
            END

            BEGIN TRANSACTION;

            IF NOT EXISTS (SELECT 1 FROM dbo.Event WITH (UPDLOCK) WHERE Id = @EventId AND OrgId = @ParishId AND IsDeleted = 0)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -3 AS Result;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM @Ids AS i WHERE NOT EXISTS (SELECT 1 FROM Event.Contact AS c WHERE c.Id = i.ContactId AND c.OrgId = @ParishId))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -4 AS Result;
                RETURN;
            END

            DELETE ec FROM Event.EventContact AS ec
            WHERE ec.EventId = @EventId AND ec.OrgId = @ParishId AND NOT EXISTS (SELECT 1 FROM @Ids AS i WHERE i.ContactId = ec.ContactId);

            INSERT INTO Event.EventContact (OrgId, EventId, ContactId, CreatedBy)
            SELECT @ParishId, @EventId, i.ContactId, @UserId
            FROM @Ids AS i
            WHERE NOT EXISTS (SELECT 1 FROM Event.EventContact AS ec WHERE ec.EventId = @EventId AND ec.ContactId = i.ContactId);

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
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

GO

-- ============================================================
-- Script: 536_Event_SearchAllColumns_Donations.sql
-- ============================================================
GO
-- Event: the search box of the Donations, In-Kind Gifts (the gifts of one item) and Pledges grids matches every column the grid shows, anywhere in the text and in any case (script 168 is the model).
-- Event.usp_Donation_Manage ActionId 5: donor name, donation date (MM/DD/YYYY, also written 18 Nov 2026 and 2026-11-18), payment type and amount ("1,250.00" and "1250.00"; the currency code the grid appends is not searched).
-- Event.usp_InKindItem_Manage ActionId 11 (the gifts of one item): donor name, role, quantity (as "1,250" and "1250") and gift date. Event.usp_DonationPledge_Manage ActionId 2: name ("First Last" and "Last First" order of the parts),
-- e-mail, pledged amount, message (the first 60 characters, the preview the grid shows) and the pledged-on moment (UTC as stored; the grid shows the browser time zone). The "-" the grids show for an empty role or message is not searched.
-- The wildcards of the typed text are escaped, so a typed %, _ or [ is an ordinary character. The page and the total count use the same predicate. Nothing else changes: the same parameters, result sets, sorting, paging
-- and every other ActionId as in scripts 118_Event_Donation_LegacyED.sql and 141_Event_DonationPledge_LegacyED.sql. The In-Kind Items grid (InKindItem ActionId 5) takes no search text (every item of the event, at most 200, is returned) and is unchanged.
-- Cost: a contains-match cannot use an index seek. Every list is bounded by one event (EventId, or ItemId of one event) first: donations and pledges can reach thousands per event, gifts are tens per item.
-- Depends on: 118_Event_Donation_LegacyED.sql, 141_Event_DonationPledge_LegacyED.sql, 530_Event_SearchAllColumns_SupportDataRoleUser.sql (Event.fn_SearchDateText). Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Event.usp_Donation_Manage
    @ActionId       int,
    @ParishId       int            = NULL,
    @UserId         int            = NULL,
    @EventId        int            = NULL,
    @Id             int            = NULL,
    @Name           nvarchar(100)  = NULL,
    @PaymentTypeId  int            = NULL,
    @Amount         decimal(18, 2) = NULL,
    @DonationDate   date           = NULL,
    @PageNumber     int            = 1,
    @PageSize       int            = 10,
    @Search         nvarchar(100)  = NULL,
    @SortBy         nvarchar(50)   = NULL,
    @SortDescending bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @SearchPattern nvarchar(202) = CASE WHEN @Search IS NULL OR LTRIM(RTRIM(@Search)) = N'' THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;

    DECLARE @Found bit = 0, @NewId int, @Allowed bit = 0, @Rows int, @Today date, @TimeZoneId nvarchar(50), @Offset bigint = (CAST(@PageNumber AS bigint) - 1) * @PageSize;

    SET @Name = LTRIM(RTRIM(@Name));

    -- An unknown or empty sort falls back to the date, newest first.
    IF @SortBy IS NULL OR @SortBy NOT IN (N'date', N'name', N'amount')
    BEGIN
        SET @SortBy = N'date';
        SET @SortDescending = 1;
    END

    -- The write guard: lock the event row, then the event of the parish (0), the Completed lock (-6) and the Donation switch (-9). The transaction it opens is
    -- committed or rolled back by the branch of the action.
    IF @ActionId IN (1, 2, 3)
    BEGIN
        BEGIN TRANSACTION;

        SELECT @Found = 1, @TimeZoneId = TimeZoneId FROM dbo.Event WITH (UPDLOCK) WHERE Id = @EventId AND OrgId = @ParishId AND IsDeleted = 0;
        IF @Found = 0
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT 0 AS Result;
            RETURN;
        END

        IF Event.fn_EventIsCompleted(@EventId) = 1
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT -6 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Event.EventSetting WHERE EventId = @EventId AND DonationEnabled = 0)
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT -9 AS Result;
            RETURN;
        END

        SET @Today = CAST(SYSUTCDATETIME() AT TIME ZONE N'UTC' AT TIME ZONE @TimeZoneId AS date);
    END
    ELSE
    BEGIN
        SELECT @Allowed = 1, @TimeZoneId = TimeZoneId FROM dbo.Event WHERE Id = @EventId AND OrgId = @ParishId AND IsDeleted = 0;
        IF @Allowed = 1
            SET @Today = CAST(SYSUTCDATETIME() AT TIME ZONE N'UTC' AT TIME ZONE @TimeZoneId AS date);
    END

    IF @ActionId = 1        -- insert
    BEGIN
        BEGIN TRY
            IF NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @PaymentTypeId AND OrgId = @ParishId AND NodeId = 6)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Result;
                RETURN;
            END

            IF @DonationDate > @Today
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -5 AS Result;
                RETURN;
            END

            INSERT INTO Event.Donation (EventId, Name, PaymentTypeId, Amount, DonationDate, CreatedBy)
            VALUES (@EventId, @Name, @PaymentTypeId, @Amount, @DonationDate, @UserId);
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            COMMIT TRANSACTION;
            SELECT @NewId AS Result;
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
            IF NOT EXISTS (SELECT 1 FROM Event.Donation WITH (UPDLOCK) WHERE Id = @Id AND EventId = @EventId)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            IF NOT EXISTS (SELECT 1 FROM Event.SupportData WHERE Id = @PaymentTypeId AND OrgId = @ParishId AND NodeId = 6)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Result;
                RETURN;
            END

            IF @DonationDate > @Today
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -5 AS Result;
                RETURN;
            END

            UPDATE Event.Donation
            SET Name = @Name, PaymentTypeId = @PaymentTypeId, Amount = @Amount, DonationDate = @DonationDate, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND EventId = @EventId;

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- delete (hard)
    BEGIN
        BEGIN TRY
            DELETE FROM Event.Donation WHERE Id = @Id AND EventId = @EventId;
            SET @Rows = @@ROWCOUNT;

            COMMIT TRANSACTION;
            SELECT CASE WHEN @Rows = 0 THEN 0 ELSE 1 END AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 4   -- by id (or the blank form for @Id = 0): header, donation, payment types
    BEGIN
        IF @Allowed = 1 AND NOT EXISTS (SELECT 1 FROM Event.SupportDataSeed WHERE OrgId = @ParishId AND NodeId = 6)
        BEGIN
            BEGIN TRY
                BEGIN TRANSACTION;

                -- Two first reads of the same parish wait here; the second one finds the marker and copies nothing.
                IF NOT EXISTS (SELECT 1 FROM Event.SupportDataSeed WITH (UPDLOCK, HOLDLOCK) WHERE OrgId = @ParishId AND NodeId = 6)
                BEGIN
                    INSERT INTO Event.SupportDataSeed (OrgId, NodeId) VALUES (@ParishId, 6);

                    INSERT INTO Event.SupportData (OrgId, NodeId, Name)
                    SELECT @ParishId, 6, d.Name
                    FROM (VALUES (N'Cash'), (N'Cheque'), (N'Credit Card'), (N'Online')) AS d (Name)
                    WHERE NOT EXISTS (SELECT 1 FROM Event.SupportData AS s WHERE s.OrgId = @ParishId AND s.NodeId = 6 AND s.Name = d.Name);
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

        SELECT e.Name AS EventName, Event.fn_EventIsCompleted(e.Id) AS IsCompleted, CAST(ISNULL(st.DonationEnabled, 1) AS bit) AS IsModuleEnabled, e.CurrencyCode,
               @Today AS Today
        FROM dbo.Event AS e
        LEFT JOIN Event.EventSetting AS st ON st.EventId = e.Id
        WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0;

        SELECT d.Id, d.Name, d.PaymentTypeId, t.Name AS PaymentTypeName, d.Amount, d.DonationDate, d.CreatedAt
        FROM Event.Donation AS d
        INNER JOIN Event.SupportData AS t ON t.Id = d.PaymentTypeId
        WHERE d.Id = @Id AND d.EventId = @EventId AND @Allowed = 1;

        SELECT TOP (500) s.Id, s.Name
        FROM Event.SupportData AS s
        WHERE s.OrgId = @ParishId AND s.NodeId = 6 AND @Allowed = 1
        ORDER BY s.Name, s.Id;
    END
    ELSE IF @ActionId = 5   -- list: the header with the total, one page, then the total count
    BEGIN
        SELECT e.Name AS EventName, Event.fn_EventIsCompleted(e.Id) AS IsCompleted, CAST(ISNULL(st.DonationEnabled, 1) AS bit) AS IsModuleEnabled, e.CurrencyCode,
               @Today AS Today, ISNULL(x.TotalAmount, 0) AS TotalAmount
        FROM dbo.Event AS e
        LEFT JOIN Event.EventSetting AS st ON st.EventId = e.Id
        OUTER APPLY (SELECT SUM(d.Amount) AS TotalAmount FROM Event.Donation AS d WHERE d.EventId = e.Id) AS x
        WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0;

        DECLARE @Page TABLE (Id int NOT NULL PRIMARY KEY, RowNo int NOT NULL);

        -- The page is chosen first from the donation index of the sort, then the payment type name is read for its rows only (joining before the offset reads the
        -- lookup once per skipped row). The sort is a CASE whitelist folded by OPTION (RECOMPILE); the unique tie-breaker is the id, in the direction of the sort.
        INSERT INTO @Page (Id, RowNo)
        SELECT d.Id,
               ROW_NUMBER() OVER (ORDER BY CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN d.Name END ASC,
                                           CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN d.Name END DESC,
                                           CASE WHEN @SortBy = N'amount' AND @SortDescending = 0 THEN d.Amount END ASC,
                                           CASE WHEN @SortBy = N'amount' AND @SortDescending = 1 THEN d.Amount END DESC,
                                           CASE WHEN @SortBy = N'date' AND @SortDescending = 0 THEN d.DonationDate END ASC,
                                           CASE WHEN @SortBy = N'date' AND @SortDescending = 1 THEN d.DonationDate END DESC,
                                           CASE WHEN @SortDescending = 0 THEN d.Id END ASC,
                                           CASE WHEN @SortDescending = 1 THEN d.Id END DESC)
        FROM Event.Donation AS d
        WHERE d.EventId = @EventId AND @Allowed = 1 AND (@SearchPattern IS NULL OR d.Name LIKE @SearchPattern OR Event.fn_SearchDateText(CAST(d.DonationDate AS datetime2(0)), 0) LIKE @SearchPattern
               OR EXISTS (SELECT 1 FROM Event.SupportData AS pt WHERE pt.Id = d.PaymentTypeId AND pt.Name LIKE @SearchPattern)
               OR CONCAT(CONVERT(varchar(32), CAST(d.Amount AS money), 1), N' ', CAST(CAST(d.Amount AS decimal(19, 2)) AS varchar(32))) LIKE @SearchPattern)
        ORDER BY
            CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN d.Name END ASC,
            CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN d.Name END DESC,
            CASE WHEN @SortBy = N'amount' AND @SortDescending = 0 THEN d.Amount END ASC,
            CASE WHEN @SortBy = N'amount' AND @SortDescending = 1 THEN d.Amount END DESC,
            CASE WHEN @SortBy = N'date' AND @SortDescending = 0 THEN d.DonationDate END ASC,
            CASE WHEN @SortBy = N'date' AND @SortDescending = 1 THEN d.DonationDate END DESC,
            CASE WHEN @SortDescending = 0 THEN d.Id END ASC,
            CASE WHEN @SortDescending = 1 THEN d.Id END DESC
        OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT d.Id, d.Name, d.PaymentTypeId, t.Name AS PaymentTypeName, d.Amount, d.DonationDate, d.CreatedAt
        FROM @Page AS p
        INNER JOIN Event.Donation AS d ON d.Id = p.Id
        INNER JOIN Event.SupportData AS t ON t.Id = d.PaymentTypeId
        ORDER BY p.RowNo
        OPTION (RECOMPILE, FORCE ORDER);

        SELECT COUNT(1) AS TotalCount
        FROM Event.Donation AS d
        WHERE d.EventId = @EventId AND @Allowed = 1 AND (@SearchPattern IS NULL OR d.Name LIKE @SearchPattern OR Event.fn_SearchDateText(CAST(d.DonationDate AS datetime2(0)), 0) LIKE @SearchPattern
               OR EXISTS (SELECT 1 FROM Event.SupportData AS pt WHERE pt.Id = d.PaymentTypeId AND pt.Name LIKE @SearchPattern)
               OR CONCAT(CONVERT(varchar(32), CAST(d.Amount AS money), 1), N' ', CAST(CAST(d.Amount AS decimal(19, 2)) AS varchar(32))) LIKE @SearchPattern)
        OPTION (RECOMPILE);
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Event.usp_InKindItem_Manage
    @ActionId       int,
    @ParishId       int           = NULL,
    @UserId         int           = NULL,
    @EventId        int           = NULL,
    @Id             int           = NULL,
    @ItemId         int           = NULL,
    @Name           nvarchar(50)  = NULL,
    @RequiredQuantity int         = NULL,
    @IsActive       bit           = NULL,
    @DonorName      nvarchar(100) = NULL,
    @DonorRole      nvarchar(50)  = NULL,
    @Quantity       int           = NULL,
    @GiftDate       date          = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         nvarchar(50)  = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @SearchPattern nvarchar(202) = CASE WHEN @Search IS NULL OR LTRIM(RTRIM(@Search)) = N'' THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;

    DECLARE @Found bit = 0, @NewId int, @Allowed bit = 0, @Rows int, @Today date, @TimeZoneId nvarchar(50), @ItemActive bit,
            @Offset bigint = (CAST(@PageNumber AS bigint) - 1) * @PageSize;

    SET @Name = LTRIM(RTRIM(@Name));
    SET @DonorName = LTRIM(RTRIM(@DonorName));
    SET @DonorRole = NULLIF(LTRIM(RTRIM(@DonorRole)), N'');

    -- An unknown or empty sort falls back to the date, newest first.
    IF @SortBy IS NULL OR @SortBy NOT IN (N'date', N'name', N'quantity')
    BEGIN
        SET @SortBy = N'date';
        SET @SortDescending = 1;
    END

    -- The write guard: lock the event row, then the event of the parish (0), the Completed lock (-6) and the In-Kind Gifts switch (-9). The transaction it opens is
    -- committed or rolled back by the branch of the action.
    IF @ActionId IN (1, 2, 3, 6, 7, 8, 9)
    BEGIN
        BEGIN TRANSACTION;

        SELECT @Found = 1, @TimeZoneId = TimeZoneId FROM dbo.Event WITH (UPDLOCK) WHERE Id = @EventId AND OrgId = @ParishId AND IsDeleted = 0;
        IF @Found = 0
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT 0 AS Result;
            RETURN;
        END

        IF Event.fn_EventIsCompleted(@EventId) = 1
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT -6 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Event.EventSetting WHERE EventId = @EventId AND InKindGiftsEnabled = 0)
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT -9 AS Result;
            RETURN;
        END

        SET @Today = CAST(SYSUTCDATETIME() AT TIME ZONE N'UTC' AT TIME ZONE @TimeZoneId AS date);
    END
    ELSE
    BEGIN
        SELECT @Allowed = 1, @TimeZoneId = TimeZoneId FROM dbo.Event WHERE Id = @EventId AND OrgId = @ParishId AND IsDeleted = 0;
        IF @Allowed = 1
            SET @Today = CAST(SYSUTCDATETIME() AT TIME ZONE N'UTC' AT TIME ZONE @TimeZoneId AS date);
    END

    IF @ActionId = 1        -- insert item
    BEGIN
        BEGIN TRY
            IF EXISTS (SELECT 1 FROM Event.InKindItem WITH (UPDLOCK, HOLDLOCK) WHERE EventId = @EventId AND Name = @Name)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END

            IF (SELECT COUNT(1) FROM Event.InKindItem WHERE EventId = @EventId) >= 200
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -8 AS Result;
                RETURN;
            END

            INSERT INTO Event.InKindItem (EventId, Name, RequiredQuantity, IsActive, CreatedBy)
            VALUES (@EventId, @Name, @RequiredQuantity, 1, @UserId);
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
    ELSE IF @ActionId = 2   -- update item
    BEGIN
        BEGIN TRY
            IF NOT EXISTS (SELECT 1 FROM Event.InKindItem WITH (UPDLOCK) WHERE Id = @Id AND EventId = @EventId)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM Event.InKindItem WITH (UPDLOCK, HOLDLOCK) WHERE EventId = @EventId AND Name = @Name AND Id <> @Id)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result;
                RETURN;
            END

            UPDATE Event.InKindItem
            SET Name = @Name, RequiredQuantity = @RequiredQuantity, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND EventId = @EventId;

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
    ELSE IF @ActionId = 3   -- delete item (only without gifts)
    BEGIN
        BEGIN TRY
            SELECT @NewId = Id FROM Event.InKindItem WITH (UPDLOCK) WHERE Id = @Id AND EventId = @EventId;
            IF @NewId IS NULL
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM Event.InKindGift WHERE ItemId = @Id)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -4 AS Result;
                RETURN;
            END

            DELETE FROM Event.InKindItem WHERE Id = @Id AND EventId = @EventId;

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 4   -- item by id: header, item
    BEGIN
        SELECT e.Name AS EventName, Event.fn_EventIsCompleted(e.Id) AS IsCompleted, CAST(ISNULL(st.InKindGiftsEnabled, 1) AS bit) AS IsModuleEnabled
        FROM dbo.Event AS e
        LEFT JOIN Event.EventSetting AS st ON st.EventId = e.Id
        WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0;

        SELECT i.Id, i.Name, i.RequiredQuantity, g.ReceivedQuantity, g.GiftCount, i.IsActive
        FROM Event.InKindItem AS i
        CROSS APPLY (SELECT ISNULL(SUM(CAST(x.Quantity AS bigint)), 0) AS ReceivedQuantity, COUNT(x.Id) AS GiftCount FROM Event.InKindGift AS x WITH (FORCESEEK) WHERE x.ItemId = i.Id) AS g
        WHERE i.Id = @Id AND i.EventId = @EventId AND @Allowed = 1;
    END
    ELSE IF @ActionId = 5   -- list: the header, then every item of the event (bounded: at most 200)
    BEGIN
        SELECT e.Name AS EventName, Event.fn_EventIsCompleted(e.Id) AS IsCompleted, CAST(ISNULL(st.InKindGiftsEnabled, 1) AS bit) AS IsModuleEnabled,
               (SELECT COUNT(1) FROM Event.InKindItem AS c WHERE c.EventId = e.Id) AS ItemCount,
               (SELECT ISNULL(SUM(CAST(x.Quantity AS bigint)), 0) FROM Event.InKindGift AS x WHERE x.EventId = e.Id) AS TotalReceived
        FROM dbo.Event AS e
        LEFT JOIN Event.EventSetting AS st ON st.EventId = e.Id
        WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0;

        SELECT TOP (200) i.Id, i.Name, i.RequiredQuantity, g.ReceivedQuantity, g.GiftCount, i.IsActive
        FROM Event.InKindItem AS i
        CROSS APPLY (SELECT ISNULL(SUM(CAST(x.Quantity AS bigint)), 0) AS ReceivedQuantity, COUNT(x.Id) AS GiftCount FROM Event.InKindGift AS x WITH (FORCESEEK) WHERE x.ItemId = i.Id) AS g
        WHERE i.EventId = @EventId AND @Allowed = 1
        ORDER BY i.Name, i.Id;
    END
    ELSE IF @ActionId = 6   -- set active
    BEGIN
        BEGIN TRY
            UPDATE Event.InKindItem
            SET IsActive = @IsActive, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND EventId = @EventId;
            SET @Rows = @@ROWCOUNT;

            COMMIT TRANSACTION;
            SELECT CASE WHEN @Rows = 0 THEN 0 ELSE 1 END AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 7   -- insert gift
    BEGIN
        BEGIN TRY
            SELECT @NewId = Id, @ItemActive = IsActive FROM Event.InKindItem WITH (UPDLOCK) WHERE Id = @ItemId AND EventId = @EventId;
            IF @NewId IS NULL
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            IF @ItemActive = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -28 AS Result;
                RETURN;
            END

            IF @GiftDate > @Today
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -5 AS Result;
                RETURN;
            END

            INSERT INTO Event.InKindGift (ItemId, EventId, DonorName, DonorRole, Quantity, GiftDate, CreatedBy)
            VALUES (@ItemId, @EventId, @DonorName, @DonorRole, @Quantity, @GiftDate, @UserId);
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            COMMIT TRANSACTION;
            SELECT @NewId AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 8   -- update gift
    BEGIN
        BEGIN TRY
            IF NOT EXISTS (SELECT 1 FROM Event.InKindGift WITH (UPDLOCK) WHERE Id = @Id AND EventId = @EventId)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            IF @GiftDate > @Today
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -5 AS Result;
                RETURN;
            END

            UPDATE Event.InKindGift
            SET DonorName = @DonorName, DonorRole = @DonorRole, Quantity = @Quantity, GiftDate = @GiftDate, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND EventId = @EventId;

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 9   -- delete gift (hard)
    BEGIN
        BEGIN TRY
            DELETE FROM Event.InKindGift WHERE Id = @Id AND EventId = @EventId;
            SET @Rows = @@ROWCOUNT;

            COMMIT TRANSACTION;
            SELECT CASE WHEN @Rows = 0 THEN 0 ELSE 1 END AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 10  -- gift by id
    BEGIN
        SELECT g.Id, g.ItemId, g.DonorName, g.DonorRole, g.Quantity, g.GiftDate, g.CreatedAt
        FROM Event.InKindGift AS g
        WHERE g.Id = @Id AND g.EventId = @EventId AND @Allowed = 1;
    END
    ELSE IF @ActionId = 11  -- gifts of an item: the header with the item, one page, then the total count
    BEGIN
        SET @Allowed = CASE WHEN @Allowed = 1 AND EXISTS (SELECT 1 FROM Event.InKindItem WHERE Id = @ItemId AND EventId = @EventId) THEN 1 ELSE 0 END;

        SELECT e.Name AS EventName, Event.fn_EventIsCompleted(e.Id) AS IsCompleted, CAST(ISNULL(st.InKindGiftsEnabled, 1) AS bit) AS IsModuleEnabled, @Today AS Today,
               i.Id AS ItemId, i.Name AS ItemName, i.IsActive, i.RequiredQuantity, g.ReceivedQuantity
        FROM Event.InKindItem AS i
        INNER JOIN dbo.Event AS e ON e.Id = i.EventId
        LEFT JOIN Event.EventSetting AS st ON st.EventId = e.Id
        CROSS APPLY (SELECT ISNULL(SUM(CAST(x.Quantity AS bigint)), 0) AS ReceivedQuantity FROM Event.InKindGift AS x WITH (FORCESEEK) WHERE x.ItemId = i.Id) AS g
        WHERE i.Id = @ItemId AND i.EventId = @EventId AND @Allowed = 1;

        SELECT g.Id, g.ItemId, g.DonorName, g.DonorRole, g.Quantity, g.GiftDate, g.CreatedAt
        FROM Event.InKindGift AS g
        WHERE g.ItemId = @ItemId AND @Allowed = 1 AND (@SearchPattern IS NULL OR g.DonorName LIKE @SearchPattern OR g.DonorRole LIKE @SearchPattern OR CONCAT(REPLACE(CONVERT(varchar(32), CAST(g.Quantity AS money), 1), '.00', ''), N' ', CAST(g.Quantity AS varchar(20))) LIKE @SearchPattern
               OR Event.fn_SearchDateText(CAST(g.GiftDate AS datetime2(0)), 0) LIKE @SearchPattern)
        ORDER BY
            CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN g.DonorName END ASC,
            CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN g.DonorName END DESC,
            CASE WHEN @SortBy = N'quantity' AND @SortDescending = 0 THEN g.Quantity END ASC,
            CASE WHEN @SortBy = N'quantity' AND @SortDescending = 1 THEN g.Quantity END DESC,
            CASE WHEN @SortBy = N'date' AND @SortDescending = 0 THEN g.GiftDate END ASC,
            CASE WHEN @SortBy = N'date' AND @SortDescending = 1 THEN g.GiftDate END DESC,
            CASE WHEN @SortDescending = 0 THEN g.Id END ASC,
            CASE WHEN @SortDescending = 1 THEN g.Id END DESC
        OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Event.InKindGift AS g
        WHERE g.ItemId = @ItemId AND @Allowed = 1 AND (@SearchPattern IS NULL OR g.DonorName LIKE @SearchPattern OR g.DonorRole LIKE @SearchPattern OR CONCAT(REPLACE(CONVERT(varchar(32), CAST(g.Quantity AS money), 1), '.00', ''), N' ', CAST(g.Quantity AS varchar(20))) LIKE @SearchPattern
               OR Event.fn_SearchDateText(CAST(g.GiftDate AS datetime2(0)), 0) LIKE @SearchPattern)
        OPTION (RECOMPILE);
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

CREATE OR ALTER PROCEDURE Event.usp_DonationPledge_Manage
    @ActionId        int,
    @ParishId        int            = NULL,
    @EventId         int            = NULL,
    @Id              int            = NULL,
    @FirstName       nvarchar(50)   = NULL,
    @LastName        nvarchar(50)   = NULL,
    @Email           nvarchar(255)  = NULL,
    @Amount          decimal(18, 2) = NULL,
    @Message         nvarchar(500)  = NULL,
    @PageNumber      int            = 1,
    @PageSize        int            = 10,
    @Search          nvarchar(100)  = NULL,
    @SortBy          nvarchar(50)   = NULL,
    @SortDescending  bit            = 0,
    @CooldownMinutes int            = 60,
    @MaxPerHour      int            = 100
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @SearchPattern nvarchar(202) = CASE WHEN @Search IS NULL OR LTRIM(RTRIM(@Search)) = N'' THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;

    DECLARE @Found bit = 0, @IsFundRaising bit, @DonationOn bit, @NewId int, @Allowed bit = 0, @Offset bigint = (CAST(@PageNumber AS bigint) - 1) * @PageSize,
            @Since datetime2(3) = DATEADD(MINUTE, -@CooldownMinutes, SYSUTCDATETIME()), @HourAgo datetime2(3) = DATEADD(HOUR, -1, SYSUTCDATETIME());

    SET @FirstName = LTRIM(RTRIM(@FirstName));
    SET @LastName = LTRIM(RTRIM(@LastName));
    SET @Email = LOWER(LTRIM(RTRIM(@Email)));
    SET @Message = NULLIF(LTRIM(RTRIM(@Message)), N'');
    SET @Search = NULLIF(LTRIM(RTRIM(@Search)), N'');

    -- An unknown or empty sort falls back to the date, newest first.
    IF @SortBy IS NULL OR @SortBy NOT IN (N'date', N'name', N'amount')
    BEGIN
        SET @SortBy = N'date';
        SET @SortDescending = 1;
    END

    IF @ActionId = 1        -- add a pledge (public)
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @Found = 1, @IsFundRaising = e.IsFundRaising, @DonationOn = CAST(ISNULL(st.DonationEnabled, 1) AS bit)
            FROM dbo.Event AS e WITH (UPDLOCK)
            INNER JOIN Event.RegistrationSetting AS rs ON rs.EventId = e.Id AND rs.IsRegistrationEnabled = 1
            LEFT JOIN Event.EventSetting AS st ON st.EventId = e.Id
            WHERE e.Id = @EventId AND e.IsDeleted = 0;

            IF @Found = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            IF Event.fn_EventIsCompleted(@EventId) = 1
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -6 AS Result;
                RETURN;
            END

            IF @DonationOn = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -9 AS Result;
                RETURN;
            END

            IF @IsFundRaising = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -11 AS Result;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM Event.DonationPledge WHERE EventId = @EventId AND Email = @Email AND CreatedAt > @Since)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -12 AS Result;
                RETURN;
            END

            IF (SELECT COUNT_BIG(*) FROM Event.DonationPledge WHERE EventId = @EventId AND CreatedAt > @HourAgo) >= @MaxPerHour
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -13 AS Result;
                RETURN;
            END

            INSERT INTO Event.DonationPledge (EventId, FirstName, LastName, Email, Amount, Message)
            VALUES (@EventId, @FirstName, @LastName, @Email, @Amount, @Message);
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);

            COMMIT TRANSACTION;
            SELECT @NewId AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- organiser list: the header with the total, one page, then the total count
    BEGIN
        SELECT @Allowed = 1 FROM dbo.Event WHERE Id = @EventId AND OrgId = @ParishId AND IsDeleted = 0;

        SELECT e.Name AS EventName, Event.fn_EventIsCompleted(e.Id) AS IsCompleted, CAST(ISNULL(st.DonationEnabled, 1) AS bit) AS IsModuleEnabled, e.CurrencyCode,
               ISNULL(x.TotalAmount, 0) AS TotalAmount
        FROM dbo.Event AS e
        LEFT JOIN Event.EventSetting AS st ON st.EventId = e.Id
        OUTER APPLY (SELECT SUM(p.Amount) AS TotalAmount FROM Event.DonationPledge AS p WHERE p.EventId = e.Id) AS x
        WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0;

        SELECT p.Id, p.FirstName, p.LastName, p.Email, p.Amount, p.Message, p.CreatedAt
        FROM Event.DonationPledge AS p
        WHERE p.EventId = @EventId AND @Allowed = 1
          AND (@SearchPattern IS NULL OR CONCAT(p.FirstName, N' ', p.LastName) LIKE @SearchPattern OR p.FirstName LIKE @SearchPattern OR p.LastName LIKE @SearchPattern OR p.Email LIKE @SearchPattern OR LEFT(p.Message, 60) LIKE @SearchPattern
               OR CONCAT(CONVERT(varchar(32), CAST(p.Amount AS money), 1), N' ', CAST(CAST(p.Amount AS decimal(19, 2)) AS varchar(32))) LIKE @SearchPattern OR Event.fn_SearchDateText(CAST(p.CreatedAt AS datetime2(0)), 1) LIKE @SearchPattern)
        ORDER BY
            CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN p.LastName END ASC,
            CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN p.FirstName END ASC,
            CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN p.LastName END DESC,
            CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN p.FirstName END DESC,
            CASE WHEN @SortBy = N'amount' AND @SortDescending = 0 THEN p.Amount END ASC,
            CASE WHEN @SortBy = N'amount' AND @SortDescending = 1 THEN p.Amount END DESC,
            CASE WHEN @SortBy = N'date' AND @SortDescending = 0 THEN p.CreatedAt END ASC,
            CASE WHEN @SortBy = N'date' AND @SortDescending = 1 THEN p.CreatedAt END DESC,
            CASE WHEN @SortDescending = 0 THEN p.Id END ASC,
            CASE WHEN @SortDescending = 1 THEN p.Id END DESC
        OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Event.DonationPledge AS p
        WHERE p.EventId = @EventId AND @Allowed = 1
          AND (@SearchPattern IS NULL OR CONCAT(p.FirstName, N' ', p.LastName) LIKE @SearchPattern OR p.FirstName LIKE @SearchPattern OR p.LastName LIKE @SearchPattern OR p.Email LIKE @SearchPattern OR LEFT(p.Message, 60) LIKE @SearchPattern
               OR CONCAT(CONVERT(varchar(32), CAST(p.Amount AS money), 1), N' ', CAST(CAST(p.Amount AS decimal(19, 2)) AS varchar(32))) LIKE @SearchPattern OR Event.fn_SearchDateText(CAST(p.CreatedAt AS datetime2(0)), 1) LIKE @SearchPattern)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 3   -- organiser delete (hard)
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @Found = 1, @DonationOn = CAST(ISNULL(st.DonationEnabled, 1) AS bit)
            FROM dbo.Event AS e WITH (UPDLOCK)
            LEFT JOIN Event.EventSetting AS st ON st.EventId = e.Id
            WHERE e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0;

            IF @Found = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            IF Event.fn_EventIsCompleted(@EventId) = 1
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -6 AS Result;
                RETURN;
            END

            IF @DonationOn = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -9 AS Result;
                RETURN;
            END

            DELETE FROM Event.DonationPledge WHERE Id = @Id AND EventId = @EventId;
            SET @NewId = CASE WHEN @@ROWCOUNT = 1 THEN 1 ELSE 0 END;

            COMMIT TRANSACTION;
            SELECT @NewId AS Result;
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


GO

-- ============================================================
-- Script: 537_Event_SearchAllColumns_PublicSurvey.sql
-- ============================================================
GO
-- Event: the search box of the public Find Events grid (the participant portal) and of the Pending Respondents grid of a survey matches every column the grid shows, anywhere in the text and in any case (script 168 is the model).
-- Event.usp_PublicEvent_Manage ActionId 1 (find events): event name, the dates as the grid shows them (start and end, MM/DD/YYYY, also written 18 Nov 2026 and 2026-11-18, in the time zone of the event), the location and the parish name.
-- Event.usp_EventSurvey_Manage ActionId 6 (invited attendees who have not answered): name ("First Last"), e-mail, event name and the invited moment (UTC as stored; the grid shows the browser time zone). The "-" shown for a missing e-mail is not searched.
-- The wildcards of the typed text are escaped, so a typed %, _ or [ is an ordinary character. The page and the total count use the same predicate. Nothing else changes: the same parameters, result sets, sorting, paging
-- and every other ActionId as in scripts 141_Event_DonationPledge_LegacyED.sql (PublicEvent) and 144_Event_Survey_QuestionDeleteAndPending_LegacyED.sql (EventSurvey).
-- Cost: a contains-match cannot use an index seek. Find Events is the public list of every event open for registration (hundreds to a few thousand rows, already limited to events that have not ended); the pending list is bounded
-- by the invitations of one survey (EventId optional), a few hundred rows.
-- Depends on: 141_Event_DonationPledge_LegacyED.sql, 144_Event_Survey_QuestionDeleteAndPending_LegacyED.sql, 530_Event_SearchAllColumns_SupportDataRoleUser.sql (Event.fn_SearchDateText). Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Event.usp_PublicEvent_Manage
    @ActionId   int,
    @EventId    int           = NULL,
    @TicketId   int           = NULL,
    @Quantity   int           = NULL,
    @Kind       tinyint       = NULL,
    @FileId     int           = NULL,
    @PageNumber int           = 1,
    @PageSize   int           = 10,
    @Search     nvarchar(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @SearchPattern nvarchar(202) = CASE WHEN @Search IS NULL OR LTRIM(RTRIM(@Search)) = N'' THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;

    DECLARE @Offset bigint = (CAST(@PageNumber AS bigint) - 1) * @PageSize, @Now datetime2(0) = SYSUTCDATETIME(), @Public bit = 0, @TimeZoneId nvarchar(50),
            @Today date, @DiscountsOn bit, @SpeakersOn bit, @SponsorsOn bit, @PhotosOn bit, @DonationOn bit, @TicketName nvarchar(50), @TicketPrice decimal(18, 2),
            @MinPerOrder smallint, @MaxPerOrder smallint, @FirstNumber int;

    SET @Search = NULLIF(LTRIM(RTRIM(@Search)), N'');

    IF @ActionId <> 1
        SELECT @Public = 1, @TimeZoneId = e.TimeZoneId, @DiscountsOn = CAST(ISNULL(st.DiscountsEnabled, 1) AS bit), @SpeakersOn = CAST(ISNULL(st.SpeakersEnabled, 1) AS bit),
               @SponsorsOn = CAST(ISNULL(st.SponsorsEnabled, 1) AS bit), @PhotosOn = CAST(ISNULL(st.PhotoGalleryEnabled, 1) AS bit), @DonationOn = CAST(ISNULL(st.DonationEnabled, 1) AS bit)
        FROM dbo.Event AS e
        INNER JOIN Event.SupportData AS ps ON ps.Id = e.StatusId
        LEFT JOIN Event.EventSetting AS st ON st.EventId = e.Id
        WHERE e.Id = @EventId AND e.IsDeleted = 0 AND e.EndsAtUtc > @Now AND ISNULL(ps.SystemKey, 0) <> 1;

    IF @TimeZoneId IS NOT NULL
        SET @Today = CAST(@Now AT TIME ZONE N'UTC' AT TIME ZONE @TimeZoneId AS date);

    IF @ActionId = 1   -- find events
    BEGIN
        SELECT e.Id, e.Name, e.ModeOfEvent,
               CONVERT(char(10), CAST(e.StartsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 23) AS StartDate,
               CONVERT(char(5), CAST(e.StartsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 108) AS StartTime,
               CONVERT(char(10), CAST(e.EndsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 23) AS EndDate, e.TimeZoneId,
               l.Name AS LocationName, p.OrganizationName AS ParishName,
               (SELECT TOP (1) i.Id FROM Event.EventImage AS i WHERE i.EventId = e.Id ORDER BY i.SortOrder, i.Id) AS CoverImageId
        FROM Event.RegistrationSetting AS rs
        INNER JOIN dbo.Event AS e ON e.Id = rs.EventId
        INNER JOIN Event.SupportData AS s ON s.Id = e.StatusId
        INNER JOIN Event.SupportData AS l ON l.Id = e.LocationId
        INNER JOIN dbo.Organizations AS p ON p.OrganizationId = e.OrgId
        WHERE rs.IsRegistrationEnabled = 1 AND e.IsDeleted = 0 AND e.EndsAtUtc > @Now AND ISNULL(s.SystemKey, 0) <> 1
          AND (@SearchPattern IS NULL OR e.Name LIKE @SearchPattern OR l.Name LIKE @SearchPattern OR p.OrganizationName LIKE @SearchPattern
               OR Event.fn_SearchDateText(CAST(e.StartsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 0) LIKE @SearchPattern
               OR Event.fn_SearchDateText(CAST(e.EndsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 0) LIKE @SearchPattern)
        ORDER BY e.StartsAtUtc, e.Id
        OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT_BIG(*) AS TotalCount
        FROM Event.RegistrationSetting AS rs
        INNER JOIN dbo.Event AS e ON e.Id = rs.EventId
        INNER JOIN Event.SupportData AS s ON s.Id = e.StatusId
        INNER JOIN Event.SupportData AS l ON l.Id = e.LocationId
        INNER JOIN dbo.Organizations AS p ON p.OrganizationId = e.OrgId
        WHERE rs.IsRegistrationEnabled = 1 AND e.IsDeleted = 0 AND e.EndsAtUtc > @Now AND ISNULL(s.SystemKey, 0) <> 1
          AND (@SearchPattern IS NULL OR e.Name LIKE @SearchPattern OR l.Name LIKE @SearchPattern OR p.OrganizationName LIKE @SearchPattern
               OR Event.fn_SearchDateText(CAST(e.StartsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 0) LIKE @SearchPattern
               OR Event.fn_SearchDateText(CAST(e.EndsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 0) LIKE @SearchPattern)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 2   -- the event page
    BEGIN
        SELECT e.Id, e.Name, e.Description, e.ModeOfEvent,
               CONVERT(char(10), CAST(e.StartsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 23) AS StartDate,
               CONVERT(char(5), CAST(e.StartsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 108) AS StartTime,
               CONVERT(char(10), CAST(e.EndsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 23) AS EndDate,
               CONVERT(char(5), CAST(e.EndsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 108) AS EndTime, e.TimeZoneId,
               l.Name AS LocationName, p.OrganizationName AS ParishName, d.Greeting1, d.Greeting2, e.CurrencyCode,
               CAST(CASE WHEN d.OrganizerLogoFileName IS NULL THEN 0 ELSE 1 END AS bit) AS HasOrganizerLogo,
               CAST(CASE WHEN s.SystemKey = 1 THEN 1 ELSE 0 END AS bit) AS IsCompleted,
               CAST(CASE WHEN ISNULL(s.SystemKey, 0) <> 1 AND ISNULL(rs.IsRegistrationEnabled, 0) = 1 AND @Today BETWEEN rs.StartDate AND rs.EndDate THEN 1 ELSE 0 END AS bit) AS RegistrationOpen,
               rs.StartDate AS RegistrationStartDate, rs.EndDate AS RegistrationEndDate, e.IsFundRaising AS IsFundRaising, @DonationOn AS DonationEnabled
        FROM dbo.Event AS e
        INNER JOIN Event.EventDetail AS d ON d.EventId = e.Id
        LEFT JOIN Event.RegistrationSetting AS rs ON rs.EventId = e.Id
        INNER JOIN Event.SupportData AS s ON s.Id = e.StatusId
        INNER JOIN Event.SupportData AS l ON l.Id = e.LocationId
        INNER JOIN dbo.Organizations AS p ON p.OrganizationId = e.OrgId
        WHERE e.Id = @EventId AND @Public = 1;

        SELECT i.Id, i.SortOrder FROM Event.EventImage AS i WHERE i.EventId = @EventId AND @Public = 1 ORDER BY i.SortOrder, i.Id;

        SELECT sp.Id, sp.FirstName, sp.LastName, sp.JobTitle, sp.Organization, sp.Profile, CAST(CASE WHEN sp.LogoFileName IS NULL THEN 0 ELSE 1 END AS bit) AS HasLogo
        FROM Event.Speaker AS sp
        WHERE sp.EventId = @EventId AND sp.IsDeleted = 0 AND @Public = 1 AND @SpeakersOn = 1
        ORDER BY sp.LastName, sp.FirstName, sp.Id;

        SELECT so.Id, so.Name, so.SponsorshipType, CAST(CASE WHEN so.LogoFileName IS NULL THEN 0 ELSE 1 END AS bit) AS HasLogo
        FROM Event.Sponsor AS so
        WHERE so.EventId = @EventId AND so.IsDeleted = 0 AND @Public = 1 AND @SponsorsOn = 1
        ORDER BY so.SponsorshipType, so.Name, so.Id;

        SELECT TOP (50) ph.Id FROM Event.EventPhoto AS ph WHERE ph.EventId = @EventId AND @Public = 1 AND @PhotosOn = 1 ORDER BY ph.Id DESC;
    END
    ELSE IF @ActionId = 3   -- tickets on sale and their offers of today
    BEGIN
        SELECT e.Name AS EventName, e.CurrencyCode,
               CAST(CASE WHEN ISNULL(s.SystemKey, 0) <> 1 AND ISNULL(rs.IsRegistrationEnabled, 0) = 1 AND @Today BETWEEN rs.StartDate AND rs.EndDate THEN 1 ELSE 0 END AS bit) AS RegistrationOpen
        FROM dbo.Event AS e
        LEFT JOIN Event.RegistrationSetting AS rs ON rs.EventId = e.Id
        INNER JOIN Event.SupportData AS s ON s.Id = e.StatusId
        WHERE e.Id = @EventId AND @Public = 1;

        SELECT t.Id, sd.Name, t.Description, t.IsPaid, t.Price, t.Quantity,
               CASE WHEN t.Quantity = 0 THEN NULL
                    ELSE t.Quantity - (SELECT COUNT_BIG(*) FROM Event.Attendee AS a INNER JOIN Event.Booking AS b ON b.Id = a.BookingId
                                       WHERE a.TicketId = t.Id AND b.Status <> 3) END AS Remaining,
               t.MinPerOrder, t.MaxPerOrder,
               CONVERT(char(10), CAST(t.SalesStartUtc AT TIME ZONE N'UTC' AT TIME ZONE @TimeZoneId AS datetime2(0)), 23) AS SalesStartDate,
               CONVERT(char(5), CAST(t.SalesStartUtc AT TIME ZONE N'UTC' AT TIME ZONE @TimeZoneId AS datetime2(0)), 108) AS SalesStartTime,
               CONVERT(char(10), CAST(t.SalesEndUtc AT TIME ZONE N'UTC' AT TIME ZONE @TimeZoneId AS datetime2(0)), 23) AS SalesEndDate,
               CONVERT(char(5), CAST(t.SalesEndUtc AT TIME ZONE N'UTC' AT TIME ZONE @TimeZoneId AS datetime2(0)), 108) AS SalesEndTime,
               CAST(CASE WHEN t.SalesStartUtc <= @Now AND t.SalesEndUtc > @Now THEN 1 ELSE 0 END AS bit) AS IsOnSale
        FROM Event.Ticket AS t
        INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId
        WHERE t.EventId = @EventId AND t.IsDeleted = 0 AND @Public = 1
        ORDER BY sd.Name, t.Id;

        SELECT d.TicketId, d.Code, d.OfferType, d.BuyQuantity, d.GetQuantity, d.Value, d.AppliesTo, d.TicketNumbers, d.ValidTo
        FROM Event.Discount AS d
        INNER JOIN Event.Ticket AS t ON t.Id = d.TicketId AND t.IsDeleted = 0 AND t.IsPaid = 1
        WHERE d.EventId = @EventId AND d.IsDeleted = 0 AND @Public = 1 AND @DiscountsOn = 1
          AND (d.ValidFrom IS NULL OR d.ValidFrom <= @Today) AND (d.ValidTo IS NULL OR d.ValidTo >= @Today)
        ORDER BY d.TicketId, d.Code;
    END
    ELSE IF @ActionId = 4   -- public price preview of one order of a ticket
    BEGIN
        SELECT @TicketName = sd.Name, @TicketPrice = t.Price, @MinPerOrder = t.MinPerOrder, @MaxPerOrder = t.MaxPerOrder
        FROM Event.Ticket AS t
        INNER JOIN Event.SupportData AS sd ON sd.Id = t.TicketTypeId
        WHERE t.Id = @TicketId AND t.EventId = @EventId AND t.IsDeleted = 0 AND @Public = 1;

        IF @TicketName IS NULL
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        IF @Quantity < @MinPerOrder OR @Quantity > @MaxPerOrder
        BEGIN
            SELECT -14 AS Result, @TicketName AS TicketName, @TicketPrice AS UnitPrice, @Quantity AS Quantity;
            RETURN;
        END

        SET @FirstNumber = ISNULL((SELECT MAX(a.TicketNumber) FROM Event.Attendee AS a WHERE a.TicketId = @TicketId), 0) + 1;

        SELECT 1 AS Result, @TicketName AS TicketName, @TicketPrice AS UnitPrice, @Quantity AS Quantity, @TicketPrice * @Quantity AS TicketAmount,
               CAST(ISNULL(SUM(f.Amount), 0) AS decimal(18, 2)) AS DiscountAmount, CAST(@TicketPrice * @Quantity - ISNULL(SUM(f.Amount), 0) AS decimal(18, 2)) AS TotalAmount,
               STRING_AGG(f.Code, N', ') WITHIN GROUP (ORDER BY f.Code) AS DiscountCodes
        FROM Event.fn_TicketOrderDiscount(@TicketId, @TicketPrice, @FirstNumber, @Quantity, @Today, @DiscountsOn) AS f;
    END
    ELSE IF @ActionId = 5   -- registration form
    BEGIN
        SELECT e.Name AS EventName, f.Title, f.Description
        FROM dbo.Event AS e
        LEFT JOIN Event.RegistrationForm AS f ON f.EventId = e.Id
        WHERE e.Id = @EventId AND @Public = 1;

        SELECT q.Id, q.Label, q.InputType, q.Options, q.IsRequired, q.SortOrder
        FROM Event.RegistrationQuestion AS q
        WHERE q.EventId = @EventId AND @Public = 1
        ORDER BY q.SortOrder, q.Id;
    END
    ELSE IF @ActionId = 6   -- the file name of a public image
    BEGIN
        IF @Kind = 1
            SELECT i.FileName FROM Event.EventImage AS i WHERE i.Id = @FileId AND i.EventId = @EventId AND @Public = 1;
        ELSE IF @Kind = 2
            SELECT d.OrganizerLogoFileName AS FileName FROM Event.EventDetail AS d WHERE d.EventId = @EventId AND d.OrganizerLogoFileName IS NOT NULL AND @Public = 1;
        ELSE IF @Kind = 3
            SELECT sp.LogoFileName AS FileName FROM Event.Speaker AS sp
            WHERE sp.Id = @FileId AND sp.EventId = @EventId AND sp.IsDeleted = 0 AND sp.LogoFileName IS NOT NULL AND @Public = 1 AND @SpeakersOn = 1;
        ELSE IF @Kind = 4
            SELECT so.LogoFileName AS FileName FROM Event.Sponsor AS so
            WHERE so.Id = @FileId AND so.EventId = @EventId AND so.IsDeleted = 0 AND so.LogoFileName IS NOT NULL AND @Public = 1 AND @SponsorsOn = 1;
        ELSE IF @Kind = 5
            SELECT ph.FileName FROM Event.EventPhoto AS ph WHERE ph.Id = @FileId AND ph.EventId = @EventId AND @Public = 1 AND @PhotosOn = 1;
        ELSE
            SELECT CAST(NULL AS nvarchar(255)) AS FileName WHERE 1 = 0;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END

GO

CREATE OR ALTER PROCEDURE Event.usp_EventSurvey_Manage
    @ActionId  int,
    @ParishId  int            = NULL,
    @UserId    int            = NULL,
    @Id        int            = NULL,
    @EventId   int            = NULL,
    @BookingId int            = NULL,
    @Ids       nvarchar(max)  = NULL,
    @Subject   nvarchar(150)  = NULL,
    @Message   nvarchar(2000) = NULL,
    @Answers   nvarchar(max)  = NULL,
    @QuestionId int           = NULL,
    @PageNumber int           = 1,
    @PageSize  int            = 10,
    @Search    nvarchar(100)  = NULL,
    @SortBy    nvarchar(50)   = NULL,
    @SortDescending bit       = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @SearchPattern nvarchar(202) = CASE WHEN @Search IS NULL OR LTRIM(RTRIM(@Search)) = N'' THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;

    DECLARE @Found bit = 0, @Count int, @Name nvarchar(150), @Email nvarchar(255);
    DECLARE @Attendees TABLE (AttendeeId int NOT NULL PRIMARY KEY);
    DECLARE @Recorded TABLE (Email nvarchar(255) COLLATE DATABASE_DEFAULT NOT NULL, Name nvarchar(150) COLLATE DATABASE_DEFAULT NULL);

    -- The participant actions: the event and the parish of a Confirmed booking of the participant of the token (nothing found leaves both NULL).
    IF @ActionId IN (2, 3, 4, 5)
    BEGIN
        SELECT @EventId = b.EventId, @ParishId = e.OrgId
        FROM Event.Booking AS b
        INNER JOIN dbo.Event AS e ON e.Id = b.EventId AND e.IsDeleted = 0
        WHERE b.Id = @BookingId AND b.ParticipantId = @UserId AND b.Status = 2;

        IF @EventId IS NULL
            SET @ParishId = NULL;
    END

    IF @ActionId = 1        -- share with attendees of the event (recorded Not Sent while mail is off)
    BEGIN
        SET @Subject = LTRIM(RTRIM(@Subject));
        SET @Message = LTRIM(RTRIM(@Message));

        INSERT INTO @Attendees (AttendeeId)
        SELECT DISTINCT CAST(j.value AS int) FROM OPENJSON(@Ids) AS j;

        BEGIN TRANSACTION;
        BEGIN TRY
            SELECT @Found = 1
            FROM dbo.Survey AS s WITH (UPDLOCK)
            INNER JOIN dbo.Event AS e ON e.Id = @EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0
            WHERE s.Id = @Id AND s.OrgId = @ParishId AND s.IsDeleted = 0 AND s.Audience = 1 AND (s.EventId IS NULL OR s.EventId = @EventId);
            IF @Found = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result;
                SELECT CAST(NULL AS nvarchar(255)) AS Email, CAST(NULL AS nvarchar(150)) AS Name WHERE 1 = 0;
                RETURN;
            END

            IF NOT EXISTS (SELECT 1 FROM dbo.Survey WHERE Id = @Id AND Status = 2)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -30 AS Result;
                SELECT CAST(NULL AS nvarchar(255)) AS Email, CAST(NULL AS nvarchar(150)) AS Name WHERE 1 = 0;
                RETURN;
            END

            SET @Count = (SELECT COUNT(1) FROM @Attendees);
            IF @Count NOT BETWEEN 1 AND 200
               OR EXISTS (SELECT 1 FROM @Attendees AS t WHERE NOT EXISTS (SELECT 1 FROM Event.Attendee AS a WHERE a.Id = t.AttendeeId AND a.EventId = @EventId))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Result;
                SELECT CAST(NULL AS nvarchar(255)) AS Email, CAST(NULL AS nvarchar(150)) AS Name WHERE 1 = 0;
                RETURN;
            END

            IF NOT EXISTS (SELECT 1 FROM Event.Attendee AS a INNER JOIN @Attendees AS t ON t.AttendeeId = a.Id WHERE NULLIF(LTRIM(RTRIM(a.Email)), N'') IS NOT NULL)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -3 AS Result;
                SELECT CAST(NULL AS nvarchar(255)) AS Email, CAST(NULL AS nvarchar(150)) AS Name WHERE 1 = 0;
                RETURN;
            END

            INSERT INTO Event.SurveyInvitation (SurveyId, EventId, AttendeeId, Email, Subject, Message, Status, CreatedBy)
            OUTPUT inserted.Email, NULL INTO @Recorded (Email, Name)
            SELECT @Id, @EventId, a.Id, a.Email, @Subject, @Message, 1, @UserId
            FROM Event.Attendee AS a
            INNER JOIN @Attendees AS t ON t.AttendeeId = a.Id
            WHERE NULLIF(LTRIM(RTRIM(a.Email)), N'') IS NOT NULL;

            UPDATE r SET Name = LTRIM(RTRIM(CONCAT(a.FirstName, N' ', a.LastName)))
            FROM @Recorded AS r
            INNER JOIN Event.Attendee AS a ON a.Email = r.Email AND a.EventId = @EventId
            INNER JOIN @Attendees AS t ON t.AttendeeId = a.Id;

            COMMIT TRANSACTION;
            SELECT COUNT(1) AS Result FROM @Recorded;
            SELECT Email, Name FROM @Recorded ORDER BY Email;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- the surveys of a Confirmed booking
    BEGIN
        SELECT e.Name AS EventName FROM dbo.Event AS e WHERE e.Id = @EventId AND @ParishId IS NOT NULL;

        SELECT TOP (200) s.Id AS SurveyId, s.Title, CAST(CASE WHEN s.ImageFile IS NULL THEN 0 ELSE 1 END AS bit) AS HasImage,
               (SELECT COUNT(1) FROM dbo.SurveyQuestion AS q WHERE q.SurveyId = s.Id) AS QuestionCount,
               CAST(CASE WHEN r.Id IS NULL THEN 0 ELSE 1 END AS bit) AS IsAnswered, r.SubmittedAt AS AnsweredAt
        FROM dbo.Survey AS s
        LEFT JOIN dbo.SurveyResponse AS r ON r.SurveyId = s.Id AND r.EventId = @EventId AND r.RespondentType = 1 AND r.RespondentId = @UserId
        WHERE s.OrgId = @ParishId AND s.Audience = 1 AND s.IsDeleted = 0 AND (s.EventId = @EventId OR s.EventId IS NULL) AND (s.Status = 2 OR r.Id IS NOT NULL)
        ORDER BY CASE WHEN s.EventId IS NULL THEN 1 ELSE 0 END, s.CreatedAt DESC, s.Id DESC;
    END
    ELSE IF @ActionId = 3   -- the participant form (read only once answered)
    BEGIN
        EXEC dbo.usp_Survey_Manage @ActionId = 9, @ParishId = @ParishId, @Id = @Id, @EventId = @EventId, @Audience = 1, @RespondentType = 1, @RespondentId = @UserId;
    END
    ELSE IF @ActionId = 4   -- the participant's answers (once per survey and event)
    BEGIN
        IF @ParishId IS NULL OR @Id IS NULL
        BEGIN
            SELECT 0 AS Result, CAST(0 AS bit) AS IsUpdate;
            RETURN;
        END

        SELECT @Name = LTRIM(RTRIM(CONCAT(p.FirstName, N' ', p.LastName))), @Email = p.Email FROM Event.Participant AS p WHERE p.Id = @UserId;

        EXEC dbo.usp_Survey_Manage @ActionId = 8, @ParishId = @ParishId, @Id = @Id, @EventId = @EventId, @Audience = 1, @RespondentType = 1, @RespondentId = @UserId,
             @RespondentName = @Name, @RespondentEmail = @Email, @Answers = @Answers;
    END
    ELSE IF @ActionId = 5   -- the image of a survey of the booking
    BEGIN
        SELECT CAST(CASE WHEN s.ImageFile IS NULL THEN 0 ELSE 1 END AS int) AS Result, s.ImageFile AS FileName
        FROM dbo.Survey AS s
        WHERE s.Id = @Id AND s.OrgId = @ParishId AND s.Audience = 1 AND s.IsDeleted = 0 AND (s.EventId = @EventId OR s.EventId IS NULL)
        UNION ALL
        SELECT 0, NULL
        WHERE NOT EXISTS (SELECT 1 FROM dbo.Survey AS s
                          WHERE s.Id = @Id AND s.OrgId = @ParishId AND s.Audience = 1 AND s.IsDeleted = 0 AND (s.EventId = @EventId OR s.EventId IS NULL));
    END
    ELSE IF @ActionId = 6   -- the invited attendees who have not answered (staff): one page, then the total count
    BEGIN
        SET @Search = NULLIF(LTRIM(RTRIM(@Search)), N'');

        SELECT @Found = 1 FROM dbo.Survey AS s WHERE s.Id = @Id AND s.OrgId = @ParishId AND s.Audience = 1 AND s.IsDeleted = 0;

        -- One row per invited attendee and event (the latest invitation); an attendee whose participant already answered this survey for the event is left out. An attendee added by
        -- staff has no participant, so he cannot answer in the portal and stays on the list. The invitations of one survey are few (200 attendees per share), so the page is cut after the filter.
        DECLARE @Pending TABLE (AttendeeId int NOT NULL PRIMARY KEY, Name nvarchar(101) COLLATE DATABASE_DEFAULT NOT NULL, Email nvarchar(255) COLLATE DATABASE_DEFAULT NULL,
                                EventName nvarchar(400) COLLATE DATABASE_DEFAULT NOT NULL, InvitedAt datetime2(3) NOT NULL);

        INSERT INTO @Pending (AttendeeId, Name, Email, EventName, InvitedAt)
        SELECT a.Id, LTRIM(RTRIM(CONCAT(a.FirstName, N' ', a.LastName))), a.Email, e.Name, inv.InvitedAt
        FROM (SELECT si.AttendeeId, si.EventId, MAX(si.CreatedAt) AS InvitedAt
              FROM Event.SurveyInvitation AS si
              WHERE si.SurveyId = @Id AND @Found = 1 AND (@EventId IS NULL OR si.EventId = @EventId)
              GROUP BY si.AttendeeId, si.EventId) AS inv
        INNER JOIN Event.Attendee AS a ON a.Id = inv.AttendeeId
        INNER JOIN Event.Booking AS b ON b.Id = a.BookingId
        INNER JOIN dbo.Event AS e ON e.Id = inv.EventId AND e.OrgId = @ParishId AND e.IsDeleted = 0
        WHERE NOT EXISTS (SELECT 1 FROM dbo.SurveyResponse AS r
                          WHERE r.SurveyId = @Id AND r.EventId = inv.EventId AND r.RespondentType = 1 AND r.RespondentId = b.ParticipantId)
          AND (@SearchPattern IS NULL OR CONCAT(a.FirstName, N' ', a.LastName) LIKE @SearchPattern OR a.Email LIKE @SearchPattern OR e.Name LIKE @SearchPattern OR Event.fn_SearchDateText(CAST(inv.InvitedAt AS datetime2(0)), 1) LIKE @SearchPattern);

        SELECT p.AttendeeId, p.Name, p.Email, p.EventName, p.InvitedAt
        FROM @Pending AS p
        ORDER BY CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN p.Name END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN p.Name END DESC,
                 CASE WHEN @SortBy = N'email' AND @SortDescending = 0 THEN p.Email END ASC,
                 CASE WHEN @SortBy = N'email' AND @SortDescending = 1 THEN p.Email END DESC,
                 CASE WHEN @SortBy = N'invitedAt' AND @SortDescending = 0 THEN p.InvitedAt END ASC,
                 CASE WHEN @SortBy = N'invitedAt' AND @SortDescending = 1 THEN p.InvitedAt END DESC,
                 CASE WHEN ISNULL(@SortBy, N'') NOT IN (N'name', N'email', N'invitedAt') THEN p.InvitedAt END DESC,
                 p.AttendeeId DESC
        OFFSET (CAST(@PageNumber AS bigint) - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(1) AS TotalCount FROM @Pending;
    END
    ELSE IF @ActionId = 7   -- delete one question (staff) of a survey that has no responses and keeps at least one question
    BEGIN
        BEGIN TRANSACTION;
        BEGIN TRY
            SELECT @Found = 1
            FROM dbo.Survey AS s WITH (UPDLOCK)
            INNER JOIN dbo.SurveyQuestion AS q ON q.Id = @QuestionId AND q.SurveyId = s.Id
            WHERE s.Id = @Id AND s.OrgId = @ParishId AND s.IsDeleted = 0;
            IF @Found = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM dbo.SurveyResponse WHERE SurveyId = @Id)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -28 AS Result;
                RETURN;
            END

            IF (SELECT COUNT(1) FROM dbo.SurveyQuestion WHERE SurveyId = @Id) <= 1
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Result;
                RETURN;
            END

            DELETE FROM dbo.SurveyOption WHERE QuestionId = @QuestionId;
            DELETE FROM dbo.SurveyQuestion WHERE Id = @QuestionId AND SurveyId = @Id;

            -- the remaining questions keep their order, renumbered without a gap
            UPDATE q SET SortOrder = n.RowNo
            FROM dbo.SurveyQuestion AS q
            INNER JOIN (SELECT Id, ROW_NUMBER() OVER (ORDER BY SortOrder, Id) AS RowNo FROM dbo.SurveyQuestion WHERE SurveyId = @Id) AS n ON n.Id = q.Id
            WHERE q.SurveyId = @Id AND q.SortOrder <> n.RowNo;

            UPDATE dbo.Survey SET UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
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


GO

-- ============================================================
-- Script: 555_dbo_Survey_SearchAllColumns.sql
-- ============================================================
GO
-- dbo.usp_Survey_Manage version 4: the survey card lists and the Event Evaluations grid are searched on every column they show, not only the start of the title or the event name.
-- ONLY FOR THE LEGACY EVENT/DONOR DATABASE optionccom_ed (same as 114 and 136).
-- ActionId 5 (survey list of one tab): @Search now matches, anywhere in the text and in any case, every column the grid shows: Survey Title, Event (Default Survey when none), Audience, Status, Questions, Responses and Created.
-- ActionId 13 (Event Evaluations grid): @Search now matches the event name, the start as the grid shows it (date and time, local to the event's time zone), the number of evaluations,
-- and My Evaluation (Not Yet, or the UTC date and time it was done). The wildcards of the typed text are escaped, so a typed % or _ or [ is an ordinary character. The page and the
-- count use the same predicate, so the total always matches the rows. Nothing else changes: the same parameters, result sets, sorting, paging and every other ActionId as in script 136.
-- Cost: a contains-match cannot use an index seek (the earlier prefix match could). Both lists stay bounded by the organisation (OrgId) and IsDeleted first; the evaluation count and
-- My Evaluation subqueries are evaluated only when a search text is typed. Check the plan on realistic volume (backend-api-standards 0.28).
-- Depends on: 136_dbo_Survey_EvaluationsCompleted_LegacyED.sql. Safe to run more than once. Run with sqlcmd -I.
GO
CREATE OR ALTER PROCEDURE dbo.usp_Survey_Manage
    @ActionId        int,
    @ParishId        int            = NULL,
    @UserId          int            = NULL,
    @Id              int            = NULL,
    @EventId         int            = NULL,
    @Audience        tinyint        = NULL,
    @Title           nvarchar(100)  = NULL,
    @Status          tinyint        = NULL,
    @Questions       nvarchar(max)  = NULL,
    @FileName        nvarchar(260)  = NULL,
    @EventScope      tinyint        = NULL,
    @QuestionId      int            = NULL,
    @RespondentType  tinyint        = NULL,
    @RespondentId    int            = NULL,
    @RespondentName  nvarchar(150)  = NULL,
    @RespondentEmail nvarchar(255)  = NULL,
    @Answers         nvarchar(max)  = NULL,
    @PageNumber      int            = 1,
    @PageSize        int            = 10,
    @Search          nvarchar(100)  = NULL,
    @SortBy          nvarchar(50)   = NULL,
    @SortDescending  bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Pattern nvarchar(300) = NULL;
    DECLARE @Found bit = 0, @NewId int, @Count int, @Previous nvarchar(260), @CurrentEvent int, @CurrentAudience tinyint, @HasResponses bit = 0,
            @ResponseId int, @IsUpdate bit = 0, @Offset bigint = (CAST(@PageNumber AS bigint) - 1) * @PageSize;

    -- The question structure of a save (actions 1 and 2): one row per question and option, the array position is the order.
    DECLARE @Q TABLE (QKey int NOT NULL PRIMARY KEY, QId int NULL, Text nvarchar(400) COLLATE DATABASE_DEFAULT NULL, QuestionType tinyint NULL, IsRequired bit NULL);
    DECLARE @NewQ TABLE (QKey int NOT NULL PRIMARY KEY, NewId int NOT NULL);
    DECLARE @O TABLE (QKey int NOT NULL, OKey int NOT NULL, OId int NULL, Text nvarchar(200) COLLATE DATABASE_DEFAULT NULL, PRIMARY KEY (QKey, OKey));
    DECLARE @A TABLE (QuestionId int NOT NULL, OptionId int NULL, AnswerText nvarchar(max) COLLATE DATABASE_DEFAULT NULL);

    SET @Title = LTRIM(RTRIM(@Title));
    SET @Search = NULLIF(LTRIM(RTRIM(@Search)), N'');
    SET @Pattern = CASE WHEN @Search IS NULL THEN NULL ELSE N'%' + REPLACE(REPLACE(REPLACE(@Search, N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;

    IF @ActionId IN (1, 2)  -- insert or update a survey with its questions
    BEGIN
        INSERT INTO @Q (QKey, QId, Text, QuestionType, IsRequired)
        SELECT CAST(q.[key] AS int), NULLIF(j.Id, 0), LTRIM(RTRIM(j.Text)), j.QuestionType, ISNULL(j.IsRequired, 1)
        FROM OPENJSON(@Questions) AS q
        CROSS APPLY OPENJSON(q.value) WITH (Id int '$.Id', Text nvarchar(400) '$.Text', QuestionType tinyint '$.QuestionType', IsRequired bit '$.IsRequired') AS j;

        INSERT INTO @O (QKey, OKey, OId, Text)
        SELECT CAST(q.[key] AS int), CAST(o.[key] AS int), NULLIF(j.Id, 0), LTRIM(RTRIM(j.Text))
        FROM OPENJSON(@Questions) AS q
        CROSS APPLY OPENJSON(q.value, '$.Options') AS o
        CROSS APPLY OPENJSON(o.value) WITH (Id int '$.Id', Text nvarchar(200) '$.Text') AS j;

        BEGIN TRANSACTION;
        BEGIN TRY
            IF @ActionId = 2
            BEGIN
                SELECT @Found = 1, @CurrentEvent = s.EventId, @CurrentAudience = s.Audience
                FROM dbo.Survey AS s WITH (UPDLOCK)
                WHERE s.Id = @Id AND s.OrgId = @ParishId AND s.IsDeleted = 0;
                IF @Found = 0
                BEGIN
                    ROLLBACK TRANSACTION;
                    SELECT 0 AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
                    RETURN;
                END

                SET @HasResponses = CASE WHEN EXISTS (SELECT 1 FROM dbo.SurveyResponse WHERE SurveyId = @Id) THEN 1 ELSE 0 END;
            END

            -- The structure: 1 to 50 questions, a text 1 to 200, a type 1 to 3; a text question has no option, a choice question 2 to 20 options of 1 to 100
            -- characters, unique within the question; the event is of the parish; the ids are of this survey and of their question.
            IF NOT EXISTS (SELECT 1 FROM @Q) OR (SELECT COUNT(1) FROM @Q) > 50
               OR EXISTS (SELECT 1 FROM @Q WHERE Text IS NULL OR Text = N'' OR LEN(Text) > 200 OR QuestionType IS NULL OR QuestionType NOT BETWEEN 1 AND 3)
               OR EXISTS (SELECT 1 FROM @O WHERE Text IS NULL OR Text = N'' OR LEN(Text) > 100)
               OR EXISTS (SELECT 1 FROM @Q AS q WHERE q.QuestionType = 1 AND EXISTS (SELECT 1 FROM @O AS o WHERE o.QKey = q.QKey))
               OR EXISTS (SELECT 1 FROM @Q AS q WHERE q.QuestionType IN (2, 3) AND (SELECT COUNT(1) FROM @O AS o WHERE o.QKey = q.QKey) NOT BETWEEN 2 AND 20)
               OR EXISTS (SELECT 1 FROM @O GROUP BY QKey, Text HAVING COUNT(1) > 1)
               OR EXISTS (SELECT 1 FROM @Q GROUP BY QId HAVING QId IS NOT NULL AND COUNT(1) > 1)
               OR EXISTS (SELECT 1 FROM @O GROUP BY OId HAVING OId IS NOT NULL AND COUNT(1) > 1)
               OR (@EventId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Event WHERE Id = @EventId AND OrgId = @ParishId AND IsDeleted = 0))
               OR (@ActionId = 1 AND (EXISTS (SELECT 1 FROM @Q WHERE QId IS NOT NULL) OR EXISTS (SELECT 1 FROM @O WHERE OId IS NOT NULL)))
               OR (@ActionId = 2 AND EXISTS (SELECT 1 FROM @Q AS q WHERE q.QId IS NOT NULL
                                                   AND NOT EXISTS (SELECT 1 FROM dbo.SurveyQuestion AS sq WHERE sq.Id = q.QId AND sq.SurveyId = @Id)))
               OR (@ActionId = 2 AND EXISTS (SELECT 1 FROM @O AS o INNER JOIN @Q AS q ON q.QKey = o.QKey WHERE o.OId IS NOT NULL
                                                   AND NOT EXISTS (SELECT 1 FROM dbo.SurveyOption AS so WHERE so.Id = o.OId AND so.QuestionId = q.QId)))
               OR @Audience IS NULL OR @Audience NOT BETWEEN 1 AND 3 OR @Status IS NULL OR @Status NOT BETWEEN 1 AND 3
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
                RETURN;
            END

            -- Answered surveys keep their structure (P9-4): the same questions and options (ids, texts, types, required flags, order), the same event and audience.
            IF @HasResponses = 1
               AND (ISNULL(@CurrentEvent, 0) <> ISNULL(@EventId, 0) OR @CurrentAudience <> @Audience
                    OR EXISTS (SELECT QId, Text, QuestionType, IsRequired, QKey + 1 FROM @Q
                               EXCEPT SELECT Id, Text, QuestionType, IsRequired, SortOrder FROM dbo.SurveyQuestion WHERE SurveyId = @Id)
                    OR EXISTS (SELECT Id, Text, QuestionType, IsRequired, SortOrder FROM dbo.SurveyQuestion WHERE SurveyId = @Id
                               EXCEPT SELECT QId, Text, QuestionType, IsRequired, QKey + 1 FROM @Q)
                    OR EXISTS (SELECT o.OId, q.QId, o.Text, o.OKey + 1 FROM @O AS o INNER JOIN @Q AS q ON q.QKey = o.QKey
                               EXCEPT SELECT so.Id, so.QuestionId, so.Text, so.SortOrder FROM dbo.SurveyOption AS so
                                      INNER JOIN dbo.SurveyQuestion AS sq ON sq.Id = so.QuestionId WHERE sq.SurveyId = @Id)
                    OR EXISTS (SELECT so.Id, so.QuestionId, so.Text, so.SortOrder FROM dbo.SurveyOption AS so
                               INNER JOIN dbo.SurveyQuestion AS sq ON sq.Id = so.QuestionId WHERE sq.SurveyId = @Id
                               EXCEPT SELECT o.OId, q.QId, o.Text, o.OKey + 1 FROM @O AS o INNER JOIN @Q AS q ON q.QKey = o.QKey))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -28 AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM dbo.Survey WITH (UPDLOCK, HOLDLOCK)
                       WHERE OrgId = @ParishId AND Audience = @Audience AND IsDeleted = 0 AND Title = @Title AND (@ActionId = 1 OR Id <> @Id))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
                RETURN;
            END

            IF @ActionId = 1 AND (SELECT COUNT(1) FROM dbo.Survey WITH (UPDLOCK, HOLDLOCK) WHERE OrgId = @ParishId AND Audience = @Audience AND IsDeleted = 0) >= 200
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -8 AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
                RETURN;
            END

            IF @ActionId = 1
            BEGIN
                INSERT INTO dbo.Survey (OrgId, EventId, Audience, Title, Status, CreatedBy)
                VALUES (@ParishId, @EventId, @Audience, @Title, @Status, @UserId);
                SET @Id = CAST(SCOPE_IDENTITY() AS int);
                SET @NewId = @Id;
            END
            ELSE
            BEGIN
                UPDATE dbo.Survey
                SET EventId = @EventId, Audience = @Audience, Title = @Title, Status = @Status, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
                WHERE Id = @Id;
                SET @NewId = 1;

                -- Removed options and questions (only possible without responses).
                DELETE so
                FROM dbo.SurveyOption AS so
                INNER JOIN dbo.SurveyQuestion AS sq ON sq.Id = so.QuestionId
                WHERE sq.SurveyId = @Id AND NOT EXISTS (SELECT 1 FROM @O AS o WHERE o.OId = so.Id);

                DELETE sq
                FROM dbo.SurveyQuestion AS sq
                WHERE sq.SurveyId = @Id AND NOT EXISTS (SELECT 1 FROM @Q AS q WHERE q.QId = sq.Id);

                UPDATE sq
                SET Text = q.Text, QuestionType = q.QuestionType, IsRequired = q.IsRequired, SortOrder = q.QKey + 1
                FROM dbo.SurveyQuestion AS sq
                INNER JOIN @Q AS q ON q.QId = sq.Id;

                UPDATE so
                SET Text = o.Text, SortOrder = o.OKey + 1
                FROM dbo.SurveyOption AS so
                INNER JOIN @O AS o ON o.OId = so.Id;
            END

            -- New questions keep the link to their array position, so their new options find them.
            MERGE dbo.SurveyQuestion AS target
            USING (SELECT QKey, Text, QuestionType, IsRequired FROM @Q WHERE QId IS NULL) AS source
            ON 1 = 0
            WHEN NOT MATCHED BY TARGET THEN
                INSERT (SurveyId, Text, QuestionType, IsRequired, SortOrder) VALUES (@Id, source.Text, source.QuestionType, source.IsRequired, source.QKey + 1)
            OUTPUT source.QKey, inserted.Id INTO @NewQ (QKey, NewId);

            INSERT INTO dbo.SurveyOption (QuestionId, Text, SortOrder)
            SELECT ISNULL(q.QId, n.NewId), o.Text, o.OKey + 1
            FROM @O AS o
            INNER JOIN @Q AS q ON q.QKey = o.QKey
            LEFT JOIN @NewQ AS n ON n.QKey = o.QKey
            WHERE o.OId IS NULL;

            COMMIT TRANSACTION;
            SELECT @NewId AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- delete (soft): the responses and the image file stay
    BEGIN
        UPDATE dbo.Survey SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND OrgId = @ParishId AND IsDeleted = 0;
        SELECT CASE WHEN @@ROWCOUNT = 0 THEN 0 ELSE 1 END AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
    END
    ELSE IF @ActionId = 4   -- by id (or the blank form for @Id = 0): survey, questions, options, events of the parish
    BEGIN
        SELECT s.Id, s.Title, s.EventId, e.Name AS EventName, s.Audience, s.Status, CAST(CASE WHEN s.ImageFile IS NULL THEN 0 ELSE 1 END AS bit) AS HasImage,
               (SELECT COUNT(1) FROM dbo.SurveyQuestion AS q WHERE q.SurveyId = s.Id) AS QuestionCount,
               (SELECT COUNT(1) FROM dbo.SurveyResponse AS r WHERE r.SurveyId = s.Id) AS ResponseCount,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.SurveyResponse AS r WHERE r.SurveyId = s.Id) THEN 1 ELSE 0 END AS bit) AS IsLocked, s.CreatedAt
        FROM dbo.Survey AS s
        LEFT JOIN dbo.Event AS e ON e.Id = s.EventId
        WHERE s.Id = @Id AND s.OrgId = @ParishId AND s.IsDeleted = 0;

        SELECT q.Id, q.Text, q.QuestionType, q.IsRequired, q.SortOrder
        FROM dbo.SurveyQuestion AS q
        INNER JOIN dbo.Survey AS s ON s.Id = q.SurveyId
        WHERE q.SurveyId = @Id AND s.OrgId = @ParishId AND s.IsDeleted = 0
        ORDER BY q.SortOrder, q.Id;

        SELECT o.Id, o.QuestionId, o.Text, o.SortOrder
        FROM dbo.SurveyOption AS o
        INNER JOIN dbo.SurveyQuestion AS q ON q.Id = o.QuestionId
        INNER JOIN dbo.Survey AS s ON s.Id = q.SurveyId
        WHERE q.SurveyId = @Id AND s.OrgId = @ParishId AND s.IsDeleted = 0
        ORDER BY q.SortOrder, o.SortOrder, o.Id;

        SELECT TOP (500) e.Id, e.Name
        FROM dbo.Event AS e
        WHERE e.OrgId = @ParishId AND e.IsDeleted = 0
        ORDER BY e.StartsAtUtc DESC, e.Id DESC;
    END
    ELSE IF @ActionId = 5   -- list of one tab: one page first, then its counts (seeks per row of the page), then the total count
    BEGIN
        WITH page AS
        (
            SELECT s.Id, s.Title, s.EventId, e.Name AS EventName, s.Audience, s.Status, s.ImageFile, s.CreatedAt
            FROM dbo.Survey AS s
            LEFT JOIN dbo.Event AS e ON e.Id = s.EventId
            WHERE s.OrgId = @ParishId AND s.Audience = @Audience AND s.IsDeleted = 0
              AND ((@EventScope = 1 AND s.EventId IS NOT NULL AND e.IsDeleted = 0 AND (@EventId IS NULL OR s.EventId = @EventId)) OR (@EventScope = 2 AND s.EventId IS NULL))
              AND (@Pattern IS NULL OR s.Title LIKE @Pattern OR ISNULL(e.Name, N'Default Survey') LIKE @Pattern OR CASE s.Audience WHEN 1 THEN N'Participants' WHEN 3 THEN N'Staff Questionnaire' ELSE N'' END LIKE @Pattern OR CASE s.Status WHEN 1 THEN N'Draft' WHEN 2 THEN N'Published' WHEN 3 THEN N'Closed' ELSE N'' END LIKE @Pattern OR CAST((SELECT COUNT(1) FROM dbo.SurveyQuestion AS q WHERE q.SurveyId = s.Id) AS nvarchar(11)) LIKE @Pattern OR CAST((SELECT COUNT(1) FROM dbo.SurveyResponse AS r WHERE r.SurveyId = s.Id) AS nvarchar(11)) LIKE @Pattern OR Event.fn_SearchDateText(CAST(s.CreatedAt AS datetime2(0)), 1) LIKE @Pattern)
            ORDER BY CASE WHEN @SortBy = N'title' AND @SortDescending = 0 THEN s.Title END ASC,
                     CASE WHEN @SortBy = N'title' AND @SortDescending = 1 THEN s.Title END DESC,
                     CASE WHEN ISNULL(@SortBy, N'created') <> N'title' AND @SortDescending = 0 THEN s.CreatedAt END DESC,
                     CASE WHEN ISNULL(@SortBy, N'created') <> N'title' AND @SortDescending = 1 THEN s.CreatedAt END ASC,
                     s.Id DESC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
        )
        SELECT p.Id, p.Title, p.EventId, p.EventName, p.Audience, p.Status, CAST(CASE WHEN p.ImageFile IS NULL THEN 0 ELSE 1 END AS bit) AS HasImage,
               qc.QuestionCount, rc.ResponseCount, p.CreatedAt
        FROM page AS p
        OUTER APPLY (SELECT COUNT(1) AS QuestionCount FROM dbo.SurveyQuestion AS q WITH (FORCESEEK) WHERE q.SurveyId = p.Id) AS qc
        OUTER APPLY (SELECT COUNT(1) AS ResponseCount FROM dbo.SurveyResponse AS r WITH (FORCESEEK) WHERE r.SurveyId = p.Id) AS rc
        ORDER BY CASE WHEN @SortBy = N'title' AND @SortDescending = 0 THEN p.Title END ASC,
                 CASE WHEN @SortBy = N'title' AND @SortDescending = 1 THEN p.Title END DESC,
                 CASE WHEN ISNULL(@SortBy, N'created') <> N'title' AND @SortDescending = 0 THEN p.CreatedAt END DESC,
                 CASE WHEN ISNULL(@SortBy, N'created') <> N'title' AND @SortDescending = 1 THEN p.CreatedAt END ASC,
                 p.Id DESC
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM dbo.Survey AS s
        LEFT JOIN dbo.Event AS e ON e.Id = s.EventId
        WHERE s.OrgId = @ParishId AND s.Audience = @Audience AND s.IsDeleted = 0
          AND ((@EventScope = 1 AND s.EventId IS NOT NULL AND e.IsDeleted = 0 AND (@EventId IS NULL OR s.EventId = @EventId)) OR (@EventScope = 2 AND s.EventId IS NULL))
          AND (@Pattern IS NULL OR s.Title LIKE @Pattern OR ISNULL(e.Name, N'Default Survey') LIKE @Pattern OR CASE s.Audience WHEN 1 THEN N'Participants' WHEN 3 THEN N'Staff Questionnaire' ELSE N'' END LIKE @Pattern OR CASE s.Status WHEN 1 THEN N'Draft' WHEN 2 THEN N'Published' WHEN 3 THEN N'Closed' ELSE N'' END LIKE @Pattern OR CAST((SELECT COUNT(1) FROM dbo.SurveyQuestion AS q WHERE q.SurveyId = s.Id) AS nvarchar(11)) LIKE @Pattern OR CAST((SELECT COUNT(1) FROM dbo.SurveyResponse AS r WHERE r.SurveyId = s.Id) AS nvarchar(11)) LIKE @Pattern OR Event.fn_SearchDateText(CAST(s.CreatedAt AS datetime2(0)), 1) LIKE @Pattern)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- set status
    BEGIN
        UPDATE dbo.Survey SET Status = @Status, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND OrgId = @ParishId AND IsDeleted = 0 AND @Status BETWEEN 1 AND 3;
        SELECT CASE WHEN @@ROWCOUNT = 0 THEN 0 ELSE 1 END AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
    END
    ELSE IF @ActionId = 7   -- set the image (NULL removes it): returns the previous file
    BEGIN
        BEGIN TRANSACTION;
        BEGIN TRY
            SELECT @Found = 1, @Previous = ImageFile FROM dbo.Survey WITH (UPDLOCK) WHERE Id = @Id AND OrgId = @ParishId AND IsDeleted = 0;
            IF @Found = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT 0 AS Result, CAST(NULL AS nvarchar(260)) AS FileName;
                RETURN;
            END

            UPDATE dbo.Survey SET ImageFile = @FileName, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;
            COMMIT TRANSACTION;
            SELECT 1 AS Result, @Previous AS FileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId IN (8, 9)   -- save a response / the respondent's form
    BEGIN
        -- The event of the response is of the parish and not deleted; no survey without it.
        IF NOT EXISTS (SELECT 1 FROM dbo.Event WHERE Id = @EventId AND OrgId = @ParishId AND IsDeleted = 0)
            SET @Id = NULL;
        ELSE IF @Id IS NULL
            SELECT TOP (1) @Id = s.Id
            FROM dbo.Survey AS s
            WHERE s.OrgId = @ParishId AND s.Audience = @Audience AND s.IsDeleted = 0 AND s.Status = 2 AND (s.EventId = @EventId OR s.EventId IS NULL)
            ORDER BY CASE WHEN s.EventId IS NULL THEN 1 ELSE 0 END, s.Id DESC;
        ELSE IF NOT EXISTS (SELECT 1 FROM dbo.Survey AS s
                            WHERE s.Id = @Id AND s.OrgId = @ParishId AND s.Audience = @Audience AND s.IsDeleted = 0 AND (s.EventId = @EventId OR s.EventId IS NULL))
            SET @Id = NULL;

        IF @RespondentType = 3 AND NOT EXISTS (SELECT 1 FROM dbo.UserDetails WHERE UserId = @RespondentId AND OrgId = @ParishId AND (IsDeleted = 0 OR IsDeleted IS NULL))
            SET @Id = NULL;

        SELECT @ResponseId = r.Id FROM dbo.SurveyResponse AS r
        WHERE r.SurveyId = @Id AND r.EventId = @EventId AND r.RespondentType = @RespondentType AND r.RespondentId = @RespondentId;

        IF @ActionId = 9
        BEGIN
            -- The form is shown while Published, or read only once answered.
            IF NOT EXISTS (SELECT 1 FROM dbo.Survey WHERE Id = @Id AND (Status = 2 OR @ResponseId IS NOT NULL))
                SET @Id = NULL;

            SELECT s.Id, s.Title, s.EventId AS SurveyEventId, @EventId AS EventId, e.Name AS EventName, s.Audience, s.Status,
                   CAST(CASE WHEN s.ImageFile IS NULL THEN 0 ELSE 1 END AS bit) AS HasImage,
                   (SELECT COUNT(1) FROM dbo.SurveyQuestion AS q WHERE q.SurveyId = s.Id) AS QuestionCount,
                   r.SubmittedAt, r.UpdatedAt, s.CreatedAt
            FROM dbo.Survey AS s
            INNER JOIN dbo.Event AS e ON e.Id = @EventId
            LEFT JOIN dbo.SurveyResponse AS r ON r.Id = @ResponseId
            WHERE s.Id = @Id;

            SELECT q.Id, q.Text, q.QuestionType, q.IsRequired, q.SortOrder FROM dbo.SurveyQuestion AS q WHERE q.SurveyId = @Id ORDER BY q.SortOrder, q.Id;

            SELECT o.Id, o.QuestionId, o.Text, o.SortOrder
            FROM dbo.SurveyOption AS o
            INNER JOIN dbo.SurveyQuestion AS q ON q.Id = o.QuestionId
            WHERE q.SurveyId = @Id
            ORDER BY q.SortOrder, o.SortOrder, o.Id;

            SELECT a.QuestionId, a.OptionId, a.AnswerText FROM dbo.SurveyAnswer AS a WHERE a.ResponseId = @ResponseId AND @Id IS NOT NULL ORDER BY a.Id;
            RETURN;
        END

        -- ActionId 8: save the answers.
        IF @Id IS NULL
        BEGIN
            SELECT 0 AS Result, CAST(0 AS bit) AS IsUpdate;
            RETURN;
        END

        INSERT INTO @A (QuestionId, OptionId, AnswerText)
        SELECT j.QuestionId, CAST(o.value AS int), NULL
        FROM OPENJSON(@Answers) AS a
        CROSS APPLY OPENJSON(a.value) WITH (QuestionId int '$.QuestionId') AS j
        CROSS APPLY OPENJSON(a.value, '$.OptionIds') AS o;

        INSERT INTO @A (QuestionId, OptionId, AnswerText)
        SELECT j.QuestionId, NULL, LTRIM(RTRIM(j.AnswerText))
        FROM OPENJSON(@Answers) AS a
        CROSS APPLY OPENJSON(a.value) WITH (QuestionId int '$.QuestionId', AnswerText nvarchar(max) '$.AnswerText') AS j
        WHERE NULLIF(LTRIM(RTRIM(j.AnswerText)), N'') IS NOT NULL;

        IF @RespondentType = 3
            SELECT @RespondentName = LTRIM(RTRIM(CONCAT(u.FirstName, N' ', u.LastName))), @RespondentEmail = u.Email FROM dbo.UserDetails AS u WHERE u.UserId = @RespondentId;

        BEGIN TRANSACTION;
        BEGIN TRY
            SELECT @Found = 1 FROM dbo.Survey WITH (UPDLOCK) WHERE Id = @Id AND Status = 2 AND Audience = @RespondentType;
            IF @Found = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -30 AS Result, CAST(0 AS bit) AS IsUpdate;
                RETURN;
            END

            IF @ResponseId IS NOT NULL AND @RespondentType <> 3
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -1 AS Result, CAST(0 AS bit) AS IsUpdate;
                RETURN;
            END

            -- Every answer is of a question of the survey; an option of its own question, only for a choice question; a text only for a text question, at most
            -- 1000 characters; a single-choice question takes one option; an option once.
            IF EXISTS (SELECT 1 FROM @A AS a LEFT JOIN dbo.SurveyQuestion AS q ON q.Id = a.QuestionId AND q.SurveyId = @Id
                       WHERE q.Id IS NULL
                          OR (a.OptionId IS NOT NULL AND (q.QuestionType = 1 OR NOT EXISTS (SELECT 1 FROM dbo.SurveyOption AS o WHERE o.Id = a.OptionId AND o.QuestionId = q.Id)))
                          OR (a.AnswerText IS NOT NULL AND (q.QuestionType <> 1 OR LEN(a.AnswerText) > 1000)))
               OR EXISTS (SELECT 1 FROM @A AS a INNER JOIN dbo.SurveyQuestion AS q ON q.Id = a.QuestionId WHERE q.QuestionType IN (1, 2) GROUP BY a.QuestionId HAVING COUNT(1) > 1)
               OR EXISTS (SELECT 1 FROM @A WHERE OptionId IS NOT NULL GROUP BY OptionId HAVING COUNT(1) > 1)
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -2 AS Result, CAST(0 AS bit) AS IsUpdate;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM dbo.SurveyQuestion AS q WHERE q.SurveyId = @Id AND q.IsRequired = 1 AND NOT EXISTS (SELECT 1 FROM @A AS a WHERE a.QuestionId = q.Id))
            BEGIN
                ROLLBACK TRANSACTION;
                SELECT -29 AS Result, CAST(0 AS bit) AS IsUpdate;
                RETURN;
            END

            IF @ResponseId IS NULL
            BEGIN
                INSERT INTO dbo.SurveyResponse (SurveyId, EventId, RespondentType, RespondentId, RespondentName, RespondentEmail)
                VALUES (@Id, @EventId, @RespondentType, @RespondentId, ISNULL(NULLIF(LTRIM(RTRIM(@RespondentName)), N''), N'-'), NULLIF(LTRIM(RTRIM(@RespondentEmail)), N''));
                SET @ResponseId = CAST(SCOPE_IDENTITY() AS int);
            END
            ELSE
            BEGIN
                DELETE FROM dbo.SurveyAnswer WHERE ResponseId = @ResponseId;
                UPDATE dbo.SurveyResponse SET UpdatedAt = SYSUTCDATETIME() WHERE Id = @ResponseId;
                SET @IsUpdate = 1;
            END

            INSERT INTO dbo.SurveyAnswer (ResponseId, QuestionId, OptionId, AnswerText)
            SELECT @ResponseId, QuestionId, OptionId, AnswerText FROM @A;

            COMMIT TRANSACTION;
            SELECT @ResponseId AS Result, @IsUpdate AS IsUpdate;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT -1 AS Result, CAST(0 AS bit) AS IsUpdate;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 10  -- results: header, questions with their answer counts, options with their counts
    BEGIN
        -- An event survey has responses of its own event only, so the event filter is dropped for it (the counts then need no join to the responses).
        SELECT @Found = 1, @CurrentEvent = EventId FROM dbo.Survey WHERE Id = @Id AND OrgId = @ParishId AND IsDeleted = 0;
        SET @EventId = CASE WHEN @CurrentEvent IS NULL THEN @EventId END;

        SELECT s.Id AS SurveyId, s.Title, ISNULL(@CurrentEvent, @EventId) AS EventId,
               (SELECT COUNT(1) FROM dbo.SurveyResponse AS r WHERE r.SurveyId = s.Id AND (@EventId IS NULL OR r.EventId = @EventId)) AS ResponseCount
        FROM dbo.Survey AS s
        WHERE s.Id = @Id AND @Found = 1;

        SELECT q.Id, q.Text, q.QuestionType, q.SortOrder,
               (SELECT COUNT(DISTINCT a.ResponseId) FROM dbo.SurveyAnswer AS a INNER JOIN dbo.SurveyResponse AS r ON r.Id = a.ResponseId
                WHERE a.QuestionId = q.Id AND (@EventId IS NULL OR r.EventId = @EventId)) AS AnswerCount
        FROM dbo.SurveyQuestion AS q
        WHERE q.SurveyId = @Id AND @Found = 1
        ORDER BY q.SortOrder, q.Id
        OPTION (RECOMPILE);

        SELECT o.Id, o.QuestionId, o.Text, o.SortOrder,
               (SELECT COUNT(1) FROM dbo.SurveyAnswer AS a INNER JOIN dbo.SurveyResponse AS r ON r.Id = a.ResponseId
                WHERE a.QuestionId = o.QuestionId AND a.OptionId = o.Id AND (@EventId IS NULL OR r.EventId = @EventId)) AS [Count]
        FROM dbo.SurveyOption AS o
        INNER JOIN dbo.SurveyQuestion AS q ON q.Id = o.QuestionId
        WHERE q.SurveyId = @Id AND @Found = 1
        ORDER BY q.SortOrder, o.SortOrder, o.Id
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 11  -- text answers of one question: one page (newest first), then the total count
    BEGIN
        SELECT @Found = 1, @CurrentEvent = s.EventId FROM dbo.Survey AS s INNER JOIN dbo.SurveyQuestion AS q ON q.SurveyId = s.Id
        WHERE s.Id = @Id AND s.OrgId = @ParishId AND s.IsDeleted = 0 AND q.Id = @QuestionId;
        SET @EventId = CASE WHEN @CurrentEvent IS NULL THEN @EventId END;

        SELECT a.AnswerText, r.SubmittedAt
        FROM dbo.SurveyAnswer AS a
        INNER JOIN dbo.SurveyResponse AS r ON r.Id = a.ResponseId
        WHERE a.QuestionId = @QuestionId AND a.OptionId IS NULL AND @Found = 1 AND (@EventId IS NULL OR r.EventId = @EventId)
        ORDER BY a.Id DESC
        OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM dbo.SurveyAnswer AS a
        INNER JOIN dbo.SurveyResponse AS r ON r.Id = a.ResponseId
        WHERE a.QuestionId = @QuestionId AND a.OptionId IS NULL AND @Found = 1 AND (@EventId IS NULL OR r.EventId = @EventId)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 12  -- respondents: one page, then the total count
    BEGIN
        SELECT @Found = 1, @CurrentEvent = EventId FROM dbo.Survey WHERE Id = @Id AND OrgId = @ParishId AND IsDeleted = 0;
        SET @EventId = CASE WHEN @CurrentEvent IS NULL THEN @EventId END;

        -- The page is cut from the narrow index first (plain ORDER BY columns, so the default sort reads IX_SurveyResponse_SurveyId_SubmittedAt in order with no
        -- sort), then the page rows are joined; a CASE in the ORDER BY made deep pages sort and read the whole table (306,558 reads at page 5,000, fixed).
        DECLARE @Page TABLE (RowNo int NOT NULL PRIMARY KEY, Id int NOT NULL);
        IF @SortBy = N'name'
            INSERT INTO @Page (RowNo, Id)
            SELECT ROW_NUMBER() OVER (ORDER BY CASE WHEN @SortDescending = 0 THEN r.RespondentName END ASC, CASE WHEN @SortDescending = 1 THEN r.RespondentName END DESC, r.Id DESC), r.Id
            FROM dbo.SurveyResponse AS r
            WHERE r.SurveyId = @Id AND @Found = 1 AND (@EventId IS NULL OR r.EventId = @EventId)
            ORDER BY CASE WHEN @SortDescending = 0 THEN r.RespondentName END ASC, CASE WHEN @SortDescending = 1 THEN r.RespondentName END DESC, r.Id DESC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE IF @SortDescending = 1
            INSERT INTO @Page (RowNo, Id)
            SELECT ROW_NUMBER() OVER (ORDER BY r.SubmittedAt ASC, r.Id ASC), r.Id
            FROM dbo.SurveyResponse AS r
            WHERE r.SurveyId = @Id AND @Found = 1 AND (@EventId IS NULL OR r.EventId = @EventId)
            ORDER BY r.SubmittedAt ASC, r.Id ASC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);
        ELSE
            INSERT INTO @Page (RowNo, Id)
            SELECT ROW_NUMBER() OVER (ORDER BY r.SubmittedAt DESC, r.Id DESC), r.Id
            FROM dbo.SurveyResponse AS r
            WHERE r.SurveyId = @Id AND @Found = 1 AND (@EventId IS NULL OR r.EventId = @EventId)
            ORDER BY r.SubmittedAt DESC, r.Id DESC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

        SELECT r.Id AS ResponseId, r.RespondentName AS Name, r.RespondentEmail AS Email, e.Name AS EventName, r.SubmittedAt
        FROM @Page AS p
        INNER JOIN dbo.SurveyResponse AS r ON r.Id = p.Id
        INNER JOIN dbo.Event AS e ON e.Id = r.EventId
        ORDER BY p.RowNo;

        SELECT COUNT(1) AS TotalCount FROM dbo.SurveyResponse AS r WHERE r.SurveyId = @Id AND @Found = 1 AND (@EventId IS NULL OR r.EventId = @EventId)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 13  -- evaluations: one page of the COMPLETED events of the organisation (legacy: "Completed Events alone will be listed for Evaluation") with their staff evaluation counts, then the total count
    BEGIN
        -- The page of events is cut first (a derived table with OFFSET / FETCH on dbo.Event), then the evaluation counts and the time zone conversion run for the rows of the page only.
        WITH page AS
        (
            SELECT e.Id, e.Name, e.StartsAtUtc, e.TimeZoneId
            FROM dbo.Event AS e
            INNER JOIN Event.SupportData AS cs ON cs.Id = e.StatusId AND cs.SystemKey = 1
            WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND (@Pattern IS NULL OR e.Name LIKE @Pattern OR Event.fn_SearchDateText(CAST(e.StartsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 1) LIKE @Pattern OR CAST((SELECT COUNT(1) FROM dbo.SurveyResponse AS r WHERE r.EventId = e.Id AND r.RespondentType = 3) AS nvarchar(11)) LIKE @Pattern OR ISNULL(Event.fn_SearchDateText(CAST((SELECT MAX(r.SubmittedAt) FROM dbo.SurveyResponse AS r WHERE r.EventId = e.Id AND r.RespondentType = 3 AND r.RespondentId = @UserId) AS datetime2(0)), 1), N'Not Yet') LIKE @Pattern)
            ORDER BY CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN e.Name END ASC,
                     CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN e.Name END DESC,
                     CASE WHEN ISNULL(@SortBy, N'start') <> N'name' AND @SortDescending = 0 THEN e.StartsAtUtc END DESC,
                     CASE WHEN ISNULL(@SortBy, N'start') <> N'name' AND @SortDescending = 1 THEN e.StartsAtUtc END ASC,
                     e.Id DESC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
        )
        SELECT p.Id AS EventId, p.Name AS EventName, CAST(p.StartsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE p.TimeZoneId AS datetime2(0)) AS StartsAt,
               ec.EvaluationCount, ec.MyEvaluationAt
        FROM page AS p
        OUTER APPLY (SELECT COUNT(1) AS EvaluationCount, MAX(CASE WHEN r.RespondentId = @UserId THEN r.SubmittedAt END) AS MyEvaluationAt
                     FROM dbo.SurveyResponse AS r WITH (FORCESEEK) WHERE r.EventId = p.Id AND r.RespondentType = 3) AS ec
        ORDER BY CASE WHEN @SortBy = N'name' AND @SortDescending = 0 THEN p.Name END ASC,
                 CASE WHEN @SortBy = N'name' AND @SortDescending = 1 THEN p.Name END DESC,
                 CASE WHEN ISNULL(@SortBy, N'start') <> N'name' AND @SortDescending = 0 THEN p.StartsAtUtc END DESC,
                 CASE WHEN ISNULL(@SortBy, N'start') <> N'name' AND @SortDescending = 1 THEN p.StartsAtUtc END ASC,
                 p.Id DESC
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount FROM dbo.Event AS e
        INNER JOIN Event.SupportData AS cs ON cs.Id = e.StatusId AND cs.SystemKey = 1
        WHERE e.OrgId = @ParishId AND e.IsDeleted = 0 AND (@Pattern IS NULL OR e.Name LIKE @Pattern OR Event.fn_SearchDateText(CAST(e.StartsAtUtc AT TIME ZONE N'UTC' AT TIME ZONE e.TimeZoneId AS datetime2(0)), 1) LIKE @Pattern OR CAST((SELECT COUNT(1) FROM dbo.SurveyResponse AS r WHERE r.EventId = e.Id AND r.RespondentType = 3) AS nvarchar(11)) LIKE @Pattern OR ISNULL(Event.fn_SearchDateText(CAST((SELECT MAX(r.SubmittedAt) FROM dbo.SurveyResponse AS r WHERE r.EventId = e.Id AND r.RespondentType = 3 AND r.RespondentId = @UserId) AS datetime2(0)), 1), N'Not Yet') LIKE @Pattern)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 14  -- the file name of the survey image (the staff download)
    BEGIN
        SELECT CAST(CASE WHEN s.ImageFile IS NULL THEN 0 ELSE 1 END AS int) AS Result, s.ImageFile AS FileName
        FROM dbo.Survey AS s
        WHERE s.Id = @Id AND s.OrgId = @ParishId AND s.IsDeleted = 0
        UNION ALL
        SELECT 0, NULL
        WHERE NOT EXISTS (SELECT 1 FROM dbo.Survey AS s WHERE s.Id = @Id AND s.OrgId = @ParishId AND s.IsDeleted = 0);
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
GO

-- ============================================================
-- Script: 052_Donor_Organization_SearchAllColumns.sql
-- ============================================================
GO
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

GO

-- ============================================================
-- Script: 053_Donor_Donor_SearchAllColumns.sql
-- ============================================================
GO
-- Donor.usp_Donor_Manage (text of 047) and Donor.usp_DonorImport_Manage (text of 011) version 2: the Donors, Donor Access Rights, Donor Groups (the groups of the Donors area) and Revert Import grids are searched
-- on every column they show, not only the start of the first name, last name, e-mail or phone (owner request, same approach as ../2.Script/168).
-- usp_Donor_Manage ActionId 5 (donor list): the name (as the grid shows it, Last, First, and also First Last), Email, Phone Number (also as the grid masks it), Gender, Role (Admin / Donor) and Joined Date (MM/DD/YYYY).
-- ActionId 7 (rights list): the name, Email and the DMS Access text (Yes / No). ActionId 9 (group list): Group Name, Type (Family / Group), Purpose, Active Members (the count the grid shows) and Created Date.
-- usp_DonorImport_Manage ActionId 3 (revert list): the donor name (Last, First and First Last) and Email.
-- The wildcards of the typed text are escaped, so a typed % or _ or [ is an ordinary character. The page and the TotalCount use the same predicate. Nothing else changes: same parameters, result sets,
-- sorting, paging and every other ActionId as in 047 (usp_Donor_Manage) and 011 (usp_DonorImport_Manage).
-- Cost: a contains-match cannot use an index seek (the earlier prefix match could on the name columns). Every list keeps its organisation scope first (fn_OrganizationMember(@OrgId), GroupsDetails.OrgId, LastImporteddonors.OrgId),
-- so the scan is bounded by one organisation (hundreds to a few thousand members). Check the plan on realistic volume.
-- Depends on: 047_Donor_ListDateRange.sql, 011_Donor_Import.sql. Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_ed.

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Donor.usp_Donor_Manage
    @ActionId              int,
    @OrgId                 int,
    @UserId                int,
    @DonorId               int          = NULL,
    @RoleId                int          = NULL,
    @FirstName             varchar(50)  = NULL,
    @LastName              varchar(50)  = NULL,
    @Email                 varchar(50)  = NULL,
    @Gender                int          = NULL,
    @HomeNumber            varchar(10)  = NULL,
    @WorkNumber            varchar(10)  = NULL,
    @PhoneNumber           varchar(10)  = NULL,
    @DateOfBirth           date         = NULL,
    @PhysicalAddress1      varchar(100) = NULL,
    @PhysicalAddress2      varchar(100) = NULL,
    @PhysicalCity          varchar(50)  = NULL,
    @PhysicalState         int          = NULL,
    @PhysicalZipCode       varchar(10)  = NULL,
    @PhysicalCountry       int          = NULL,
    @SameAsPhysicalAddress bit          = 0,
    @MailingAddress1       varchar(100) = NULL,
    @MailingAddress2       varchar(100) = NULL,
    @MailingCity           varchar(50)  = NULL,
    @MailingState          int          = NULL,
    @MailingZipCode        varchar(10)  = NULL,
    @MailingCountry        int          = NULL,
    @EducationLevel        varchar(250) = NULL,
    @CollegeAttended       varchar(250) = NULL,
    @HighSchoolAttended    varchar(250) = NULL,
    @Occupation            varchar(250) = NULL,
    @Interests             varchar(250) = NULL,
    @Password              nvarchar(50) = NULL,
    @Image                 varchar(250) = NULL,
    @GroupId               int          = NULL,
    @DateFrom              date         = NULL,
    @DateTo                date         = NULL,
    @AccessList            Donor.DonorAccessList READONLY,
    @PageNumber            int          = 1,
    @PageSize              int          = 10,
    @Search                varchar(100) = NULL,
    @SortBy                varchar(50)  = NULL,
    @SortDescending        bit          = 0
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Pattern nvarchar(210) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL
                                          ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    DECLARE @GivenPassword nvarchar(50);
    SET @GivenPassword = @Password;
    DECLARE @Outcome int, @AccountId int, @AccountOrgId int, @AccountDeleted bit, @RefId int, @RefDeleted bit, @PasswordEncrypted varbinary(512),
            @MemberRoleId int, @MemberIsHome bit, @MemberRoleChanged bit, @Previous varchar(250), @RowsAffected int;
    DECLARE @LookupInvalid bit =
        CASE WHEN (@PhysicalState IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.States_Full AS s WHERE s.ID = @PhysicalState AND s.IsState = 1))
                  OR (@PhysicalCountry IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Countries AS c WHERE c.ID = @PhysicalCountry AND c.IsEnabled = 1))
                  OR (ISNULL(@SameAsPhysicalAddress, 0) = 0 AND @MailingState IS NOT NULL
                      AND NOT EXISTS (SELECT 1 FROM dbo.States_Full AS s WHERE s.ID = @MailingState AND s.IsState = 1))
                  OR (ISNULL(@SameAsPhysicalAddress, 0) = 0 AND @MailingCountry IS NOT NULL
                      AND NOT EXISTS (SELECT 1 FROM dbo.Countries AS c WHERE c.ID = @MailingCountry AND c.IsEnabled = 1))
             THEN 1 ELSE 0 END;

    -- the member the action targets (role 2 or 3, membership and account not deleted)
    IF @DonorId IS NOT NULL
        SELECT @MemberRoleId = m.RoleId, @MemberIsHome = m.IsHome, @MemberRoleChanged = m.IsDMSRoleChanged
        FROM Donor.fn_OrganizationMember(@OrgId) AS m
        WHERE m.UserId = @DonorId AND m.IsDeleted = 0 AND m.IsAccountDeleted = 0 AND m.RoleId IN (2, 3);

    IF @ActionId = 1        -- create
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF @LookupInvalid = 1
                SET @Outcome = 12;
            ELSE
            BEGIN
                SELECT TOP (1) @AccountId = u.UserId, @AccountOrgId = u.OrgId, @AccountDeleted = CASE WHEN u.IsDeleted = 1 THEN 1 ELSE 0 END
                FROM dbo.UserDetails AS u WITH (UPDLOCK, HOLDLOCK)
                WHERE u.Email = @Email
                ORDER BY CASE WHEN u.IsDeleted = 1 THEN 1 ELSE 0 END, u.UserId;

                IF @AccountId IS NULL
                BEGIN
                    EXEC dbo.usp_Password_Encrypt @Password = @GivenPassword, @PasswordEncrypted = @PasswordEncrypted OUTPUT;

                    INSERT INTO dbo.UserDetails (OrgId, MasterUserId, FirstName, LastName, Gender, Email, PasswordEncrypted, PhoneNumber, DOB, DMSRoleId, IsDMSAccess,
                                                 CreatedDate, CreatedBy, SharedBy, SharedOn, Sharedthrough, PhysicalAddress1, PhysicalAddress2, PhysicalCity,
                                                 PhysicalZipCode, PhysicalState, PhysicalCountry, SameasPhysicalAddress, MailingAddress1, MailingAddress2,
                                                 MailingCity, MailingZipCode, MailingState, MailingCountry, IsCreated, IsDeleted, Issubscribed,
                                                 IsLastInsertedRow, IsOptionCUser, IsPublicUserSignUp, IsDMSRoleChanged, HomeNumber, WorkNumber,
                                                 EducationLevel, CollegeAttended, HighSchoolAttended, Occupation, Interests)
                    VALUES (@OrgId, 1, @FirstName, @LastName, @Gender, @Email, @PasswordEncrypted, @PhoneNumber, @DateOfBirth, 3, 1,
                            GETDATE(), @UserId, 0, GETDATE(), 5, @PhysicalAddress1, @PhysicalAddress2, @PhysicalCity,
                            @PhysicalZipCode, @PhysicalState, @PhysicalCountry, ISNULL(@SameAsPhysicalAddress, 0),
                            CASE WHEN @SameAsPhysicalAddress = 1 THEN @PhysicalAddress1 ELSE @MailingAddress1 END,
                            CASE WHEN @SameAsPhysicalAddress = 1 THEN @PhysicalAddress2 ELSE @MailingAddress2 END,
                            CASE WHEN @SameAsPhysicalAddress = 1 THEN @PhysicalCity ELSE @MailingCity END,
                            CASE WHEN @SameAsPhysicalAddress = 1 THEN @PhysicalZipCode ELSE @MailingZipCode END,
                            CASE WHEN @SameAsPhysicalAddress = 1 THEN @PhysicalState ELSE @MailingState END,
                            CASE WHEN @SameAsPhysicalAddress = 1 THEN @PhysicalCountry ELSE @MailingCountry END,
                            2, 0, 1, 0, 0, 0, 0, @HomeNumber, @WorkNumber, @EducationLevel, @CollegeAttended, @HighSchoolAttended, @Occupation, @Interests);

                    SET @AccountId = CAST(SCOPE_IDENTITY() AS int);
                    SET @Outcome = 1;
                END
                ELSE IF @AccountOrgId = @OrgId AND @AccountDeleted = 1
                BEGIN
                    UPDATE dbo.UserDetails SET IsDeleted = 0, ModifiedDate = GETDATE() WHERE UserId = @AccountId;
                    SET @Outcome = 6;
                END
                ELSE IF @AccountOrgId = @OrgId
                    SET @Outcome = 4;
                ELSE IF @AccountDeleted = 1
                    SET @Outcome = 11;
                ELSE
                BEGIN
                    SELECT TOP (1) @RefId = r.Ref_DonorId, @RefDeleted = CASE WHEN r.IsDeleted = 1 THEN 1 ELSE 0 END
                    FROM Donor.Ref_DonorDetails AS r WITH (UPDLOCK, HOLDLOCK)
                    WHERE r.DonorId = @AccountId AND r.OrgId = @OrgId
                    ORDER BY CASE WHEN r.IsDeleted = 1 THEN 1 ELSE 0 END, r.Ref_DonorId;

                    IF @RefId IS NULL
                    BEGIN
                        INSERT INTO Donor.Ref_DonorDetails (DonorId, OrgId, InvitedBy, InvitedOn, IsDeleted, Createdby, IsLastInsertedRow, Isaccepted,
                                                            Issubscribed, JoinedOn, DMSRoleId, IsDMSAccess, IsOptionCUser, OptionCUserId, IsDMSRoleChanged)
                        VALUES (@AccountId, @OrgId, @UserId, GETDATE(), 0, @UserId, 0, 1, 1, GETDATE(), 3, 1, 0, 0, 0);
                        SET @Outcome = 5;
                    END
                    ELSE IF @RefDeleted = 1
                    BEGIN
                        UPDATE Donor.Ref_DonorDetails SET IsDeleted = 0 WHERE Ref_DonorId = @RefId;
                        SET @Outcome = 6;
                    END
                    ELSE
                        SET @Outcome = 4;
                END
            END

            COMMIT TRANSACTION;
            SELECT @Outcome AS Outcome, CASE WHEN @Outcome IN (1, 5, 6) THEN @AccountId ELSE 0 END AS UserId;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- update
    BEGIN
        IF @MemberRoleId IS NULL
            SET @Outcome = 2;
        ELSE IF @LookupInvalid = 1
            SET @Outcome = 12;
        ELSE
        BEGIN
            UPDATE dbo.UserDetails
            SET FirstName = @FirstName, LastName = @LastName, Gender = @Gender, PhoneNumber = @PhoneNumber, HomeNumber = @HomeNumber, WorkNumber = @WorkNumber,
                DOB = @DateOfBirth, PhysicalAddress1 = @PhysicalAddress1, PhysicalAddress2 = @PhysicalAddress2, PhysicalCity = @PhysicalCity,
                PhysicalState = @PhysicalState, PhysicalZipCode = @PhysicalZipCode, PhysicalCountry = @PhysicalCountry,
                SameasPhysicalAddress = ISNULL(@SameAsPhysicalAddress, 0),
                MailingAddress1 = CASE WHEN @SameAsPhysicalAddress = 1 THEN @PhysicalAddress1 ELSE @MailingAddress1 END,
                MailingAddress2 = CASE WHEN @SameAsPhysicalAddress = 1 THEN @PhysicalAddress2 ELSE @MailingAddress2 END,
                MailingCity = CASE WHEN @SameAsPhysicalAddress = 1 THEN @PhysicalCity ELSE @MailingCity END,
                MailingState = CASE WHEN @SameAsPhysicalAddress = 1 THEN @PhysicalState ELSE @MailingState END,
                MailingZipCode = CASE WHEN @SameAsPhysicalAddress = 1 THEN @PhysicalZipCode ELSE @MailingZipCode END,
                MailingCountry = CASE WHEN @SameAsPhysicalAddress = 1 THEN @PhysicalCountry ELSE @MailingCountry END,
                EducationLevel = @EducationLevel, CollegeAttended = @CollegeAttended, HighSchoolAttended = @HighSchoolAttended,
                Occupation = @Occupation, Interests = @Interests, ModifiedDate = GETDATE()
            WHERE UserId = @DonorId;

            SET @Outcome = 1;
        END

        SELECT @Outcome AS Outcome, ISNULL(@DonorId, 0) AS UserId;
    END
    ELSE IF @ActionId = 3   -- delete
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF @MemberRoleId IS NULL
                SET @Outcome = 2;
            ELSE IF @MemberRoleId <> 3
                SET @Outcome = 7;
            ELSE
            BEGIN
                IF @MemberIsHome = 1
                    UPDATE dbo.UserDetails SET IsDeleted = 1, ModifiedDate = GETDATE() WHERE UserId = @DonorId AND OrgId = @OrgId;

                UPDATE Donor.Ref_DonorDetails SET IsDeleted = 1 WHERE DonorId = @DonorId AND OrgId = @OrgId AND (IsDeleted = 0 OR IsDeleted IS NULL);
                SET @Outcome = 1;
            END

            COMMIT TRANSACTION;
            SELECT @Outcome AS Outcome, ISNULL(@DonorId, 0) AS UserId;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 4   -- get
    BEGIN
        SELECT p.UserId, p.FirstName, p.LastName, p.Email, p.Gender, p.HomeNumber, p.WorkNumber, p.PhoneNumber, p.DateOfBirth, p.HasPhoto, p.FileName,
               p.PhysicalAddress1, p.PhysicalAddress2, p.PhysicalCity, p.PhysicalState, p.PhysicalStateName, p.PhysicalZipCode, p.PhysicalCountry,
               p.PhysicalCountryName, p.SameAsPhysicalAddress, p.MailingAddress1, p.MailingAddress2, p.MailingCity, p.MailingState, p.MailingStateName,
               p.MailingZipCode, p.MailingCountry, p.MailingCountryName, p.EducationLevel, p.CollegeAttended, p.HighSchoolAttended, p.Occupation,
               p.Interests, p.ReferredBy, p.ReferredOn, p.ReferredThrough, p.JoinedOn
        FROM Donor.fn_DonorProfile(@DonorId) AS p
        WHERE @MemberRoleId IS NOT NULL;
    END
    ELSE IF @ActionId = 5   -- list: one page, then the total count
    BEGIN
        DECLARE @DateToExclusive date = DATEADD(DAY, 1, @DateTo);

        SELECT u.UserId, u.FirstName, ISNULL(u.LastName, '') AS LastName, NULLIF(u.Gender, 0) AS Gender, u.Email, ISNULL(u.PhoneNumber, '') AS PhoneNumber,
               m.RoleId, m.IsDMSRoleChanged AS IsDmsRoleChanged, m.MemberSince AS JoinedDate,
               CAST(CASE WHEN ISNULL(u.Image, '') = '' THEN 0 ELSE 1 END AS bit) AS HasPhoto
        FROM Donor.fn_OrganizationMember(@OrgId) AS m
        INNER JOIN dbo.UserDetails AS u ON u.UserId = m.UserId
        WHERE m.IsDeleted = 0 AND m.IsAccountDeleted = 0 AND m.IsDMSAccess = 1 AND m.RoleId IN (2, 3)
          AND (@DateFrom IS NULL OR m.MemberSince >= @DateFrom)
          AND (@DateTo IS NULL OR m.MemberSince < @DateToExclusive)
          AND (@Pattern IS NULL OR CASE WHEN ISNULL(u.LastName, N'') = N'' THEN ISNULL(u.FirstName, N'') ELSE CONCAT(u.LastName, N', ', u.FirstName) END LIKE @Pattern OR CONCAT(u.FirstName, N' ', u.LastName) LIKE @Pattern
               OR u.Email LIKE @Pattern OR (u.PhoneNumber LIKE @Pattern OR (LEN(u.PhoneNumber) = 10 AND u.PhoneNumber NOT LIKE N'%[^0-9]%' AND (N'(' + LEFT(u.PhoneNumber, 3) + N') ' + SUBSTRING(u.PhoneNumber, 4, 3) + N'-' + RIGHT(u.PhoneNumber, 4)) LIKE @Pattern)) OR CASE NULLIF(u.Gender, 0) WHEN 1 THEN N'Male' WHEN 2 THEN N'Female' WHEN 3 THEN N'Others' END LIKE @Pattern
               OR CASE WHEN m.RoleId = 2 THEN N'Admin' ELSE N'Donor' END LIKE @Pattern OR CONVERT(nvarchar(10), m.MemberSince, 101) LIKE @Pattern)
        ORDER BY CASE WHEN @SortBy = 'email' AND @SortDescending = 0 THEN u.Email END ASC,
                 CASE WHEN @SortBy = 'email' AND @SortDescending = 1 THEN u.Email END DESC,
                 CASE WHEN @SortBy = 'joined' AND @SortDescending = 0 THEN m.MemberSince END ASC,
                 CASE WHEN @SortBy = 'joined' AND @SortDescending = 1 THEN m.MemberSince END DESC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('email', 'joined') AND @SortDescending = 0 THEN u.LastName END ASC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('email', 'joined') AND @SortDescending = 0 THEN u.FirstName END ASC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('email', 'joined') AND @SortDescending = 1 THEN u.LastName END DESC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('email', 'joined') AND @SortDescending = 1 THEN u.FirstName END DESC,
                 u.UserId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Donor.fn_OrganizationMember(@OrgId) AS m
        INNER JOIN dbo.UserDetails AS u ON u.UserId = m.UserId
        WHERE m.IsDeleted = 0 AND m.IsAccountDeleted = 0 AND m.IsDMSAccess = 1 AND m.RoleId IN (2, 3)
          AND (@DateFrom IS NULL OR m.MemberSince >= @DateFrom)
          AND (@DateTo IS NULL OR m.MemberSince < @DateToExclusive)
          AND (@Pattern IS NULL OR CASE WHEN ISNULL(u.LastName, N'') = N'' THEN ISNULL(u.FirstName, N'') ELSE CONCAT(u.LastName, N', ', u.FirstName) END LIKE @Pattern OR CONCAT(u.FirstName, N' ', u.LastName) LIKE @Pattern
               OR u.Email LIKE @Pattern OR (u.PhoneNumber LIKE @Pattern OR (LEN(u.PhoneNumber) = 10 AND u.PhoneNumber NOT LIKE N'%[^0-9]%' AND (N'(' + LEFT(u.PhoneNumber, 3) + N') ' + SUBSTRING(u.PhoneNumber, 4, 3) + N'-' + RIGHT(u.PhoneNumber, 4)) LIKE @Pattern)) OR CASE NULLIF(u.Gender, 0) WHEN 1 THEN N'Male' WHEN 2 THEN N'Female' WHEN 3 THEN N'Others' END LIKE @Pattern
               OR CASE WHEN m.RoleId = 2 THEN N'Admin' ELSE N'Donor' END LIKE @Pattern OR CONVERT(nvarchar(10), m.MemberSince, 101) LIKE @Pattern)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- change role
    BEGIN
        IF @MemberRoleId IS NULL
            SET @Outcome = 2;
        ELSE IF @RoleId = 2 AND @MemberRoleId <> 3
            SET @Outcome = 8;
        ELSE IF @RoleId = 3 AND @DonorId = @UserId
            SET @Outcome = 10;
        ELSE IF @RoleId = 3 AND (@MemberRoleId <> 2 OR @MemberRoleChanged = 0)
            SET @Outcome = 9;
        ELSE IF @RoleId NOT IN (2, 3)
            SET @Outcome = 8;
        ELSE
        BEGIN
            IF @MemberIsHome = 1
                UPDATE dbo.UserDetails SET DMSRoleId = @RoleId, IsDMSRoleChanged = 1, ModifiedDate = GETDATE() WHERE UserId = @DonorId AND OrgId = @OrgId;
            ELSE
                UPDATE Donor.Ref_DonorDetails SET DMSRoleId = @RoleId, IsDMSRoleChanged = 1
                WHERE DonorId = @DonorId AND OrgId = @OrgId AND (IsDeleted = 0 OR IsDeleted IS NULL);

            SET @Outcome = 1;
        END

        SELECT @Outcome AS Outcome, ISNULL(@DonorId, 0) AS UserId;
    END
    ELSE IF @ActionId = 7   -- rights list: one page, then the total count
    BEGIN
        SELECT u.UserId, CONCAT(ISNULL(u.LastName, ''), ', ', u.FirstName) AS Name, u.Email, m.IsDMSAccess AS IsDmsAccess
        FROM Donor.fn_OrganizationMember(@OrgId) AS m
        INNER JOIN dbo.UserDetails AS u ON u.UserId = m.UserId
        WHERE m.IsDeleted = 0 AND m.IsAccountDeleted = 0 AND m.RoleId = 3 AND m.SignedInOn IS NOT NULL
          AND (@Pattern IS NULL OR CASE WHEN ISNULL(u.LastName, N'') = N'' THEN ISNULL(u.FirstName, N'') ELSE CONCAT(u.LastName, N', ', u.FirstName) END LIKE @Pattern OR CONCAT(u.FirstName, N' ', u.LastName) LIKE @Pattern OR u.Email LIKE @Pattern
               OR CASE WHEN m.IsDMSAccess = 1 THEN N'Yes' ELSE N'No' END LIKE @Pattern)
        ORDER BY CASE WHEN @SortBy = 'email' AND @SortDescending = 0 THEN u.Email END ASC,
                 CASE WHEN @SortBy = 'email' AND @SortDescending = 1 THEN u.Email END DESC,
                 CASE WHEN ISNULL(@SortBy, '') <> 'email' AND @SortDescending = 0 THEN u.LastName END ASC,
                 CASE WHEN ISNULL(@SortBy, '') <> 'email' AND @SortDescending = 0 THEN u.FirstName END ASC,
                 CASE WHEN ISNULL(@SortBy, '') <> 'email' AND @SortDescending = 1 THEN u.LastName END DESC,
                 CASE WHEN ISNULL(@SortBy, '') <> 'email' AND @SortDescending = 1 THEN u.FirstName END DESC,
                 u.UserId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Donor.fn_OrganizationMember(@OrgId) AS m
        INNER JOIN dbo.UserDetails AS u ON u.UserId = m.UserId
        WHERE m.IsDeleted = 0 AND m.IsAccountDeleted = 0 AND m.RoleId = 3 AND m.SignedInOn IS NOT NULL
          AND (@Pattern IS NULL OR CASE WHEN ISNULL(u.LastName, N'') = N'' THEN ISNULL(u.FirstName, N'') ELSE CONCAT(u.LastName, N', ', u.FirstName) END LIKE @Pattern OR CONCAT(u.FirstName, N' ', u.LastName) LIKE @Pattern OR u.Email LIKE @Pattern
               OR CASE WHEN m.IsDMSAccess = 1 THEN N'Yes' ELSE N'No' END LIKE @Pattern)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 8   -- save rights
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            DECLARE @Target TABLE (UserId int NOT NULL PRIMARY KEY, IsHome bit NOT NULL, IsDMSAccess bit NOT NULL);

            INSERT INTO @Target (UserId, IsHome, IsDMSAccess)
            SELECT m.UserId, m.IsHome, a.IsDMSAccess
            FROM @AccessList AS a
            INNER JOIN Donor.fn_OrganizationMember(@OrgId) AS m ON m.UserId = a.UserId
            WHERE m.IsDeleted = 0 AND m.IsAccountDeleted = 0 AND m.RoleId = 3;

            UPDATE u SET u.IsDMSAccess = t.IsDMSAccess, u.ModifiedDate = GETDATE()
            FROM dbo.UserDetails AS u
            INNER JOIN @Target AS t ON t.UserId = u.UserId AND t.IsHome = 1;
            SET @RowsAffected = @@ROWCOUNT;

            UPDATE r SET r.IsDMSAccess = t.IsDMSAccess
            FROM Donor.Ref_DonorDetails AS r
            INNER JOIN @Target AS t ON t.UserId = r.DonorId AND t.IsHome = 0
            WHERE r.OrgId = @OrgId AND (r.IsDeleted = 0 OR r.IsDeleted IS NULL);

            COMMIT TRANSACTION;
            SELECT 1 AS Outcome, (SELECT COUNT(*) FROM @Target) AS RowsAffected;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 9   -- group list: one page, then the total count
    BEGIN
        SELECT g.GroupId, g.GroupName, CAST(ISNULL(g.IsFamilyGroup, 0) AS bit) AS IsFamilyGroup, g.CreatedDate, ISNULL(g.Purpose, '') AS Purpose,
               (SELECT COUNT(*) FROM Donor.DonorGroupMembers AS gm
                WHERE gm.GroupId = g.GroupId AND gm.StatusId = 2 AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL)) AS ActiveMemberCount
        FROM Donor.GroupsDetails AS g
        WHERE g.OrgId = @OrgId AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL) AND (g.IsOptionCGroup = 0 OR g.IsOptionCGroup IS NULL)
          AND (@Pattern IS NULL OR g.GroupName LIKE @Pattern
               OR CASE WHEN ISNULL(g.IsFamilyGroup, 0) = 1 THEN N'Family' ELSE N'Group' END LIKE @Pattern OR g.Purpose LIKE @Pattern
               OR CAST((SELECT COUNT(*) FROM Donor.DonorGroupMembers AS gm WHERE gm.GroupId = g.GroupId AND gm.StatusId = 2 AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL)) AS nvarchar(10)) LIKE @Pattern
               OR CONVERT(nvarchar(10), g.CreatedDate, 101) LIKE @Pattern)
        ORDER BY CASE WHEN @SortBy = 'created' AND @SortDescending = 0 THEN g.CreatedDate END ASC,
                 CASE WHEN @SortBy = 'created' AND @SortDescending = 1 THEN g.CreatedDate END DESC,
                 CASE WHEN ISNULL(@SortBy, '') <> 'created' AND @SortDescending = 0 THEN g.GroupName END ASC,
                 CASE WHEN ISNULL(@SortBy, '') <> 'created' AND @SortDescending = 1 THEN g.GroupName END DESC,
                 g.GroupId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Donor.GroupsDetails AS g
        WHERE g.OrgId = @OrgId AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL) AND (g.IsOptionCGroup = 0 OR g.IsOptionCGroup IS NULL)
          AND (@Pattern IS NULL OR g.GroupName LIKE @Pattern
               OR CASE WHEN ISNULL(g.IsFamilyGroup, 0) = 1 THEN N'Family' ELSE N'Group' END LIKE @Pattern OR g.Purpose LIKE @Pattern
               OR CAST((SELECT COUNT(*) FROM Donor.DonorGroupMembers AS gm WHERE gm.GroupId = g.GroupId AND gm.StatusId = 2 AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL)) AS nvarchar(10)) LIKE @Pattern
               OR CONVERT(nvarchar(10), g.CreatedDate, 101) LIKE @Pattern)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 10  -- group members
    BEGIN
        DECLARE @Found bit = CASE WHEN EXISTS (SELECT 1 FROM Donor.GroupsDetails AS g
                                               WHERE g.GroupId = @GroupId AND g.OrgId = @OrgId AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL)) THEN 1 ELSE 0 END;

        SELECT @Found AS Found;

        SELECT CASE WHEN u.UserId IS NULL THEN '' ELSE CONCAT(ISNULL(u.LastName, ''), ', ', u.FirstName) END AS Name,
               ISNULL(u.Email, ISNULL(gm.Email, '')) AS Email,
               CASE gm.StatusId WHEN 1 THEN 'Invited' WHEN 2 THEN 'Joined' WHEN 3 THEN 'Rejected' WHEN 4 THEN 'Exited' ELSE '' END AS StatusName,
               gm.AcceptedDate AS JoinedOn, CAST(ISNULL(gm.IsGroupAdmin, 0) AS bit) AS IsGroupAdmin
        FROM Donor.DonorGroupMembers AS gm
        LEFT JOIN dbo.UserDetails AS u ON u.UserId = gm.DonorId AND gm.DonorId > 0
        WHERE @Found = 1 AND gm.GroupId = @GroupId AND gm.StatusId <> 5 AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL)
        ORDER BY CASE WHEN gm.IsGroupAdmin = 1 THEN 0 ELSE 1 END, u.LastName, u.FirstName, gm.GMemberId;
    END
    ELSE IF @ActionId = 11  -- set photo
    BEGIN
        IF @MemberRoleId IS NULL
            SET @Outcome = 2;
        ELSE
        BEGIN
            SELECT @Previous = NULLIF(u.Image, '') FROM dbo.UserDetails AS u WHERE u.UserId = @DonorId;
            UPDATE dbo.UserDetails SET Image = @Image, ModifiedDate = GETDATE() WHERE UserId = @DonorId;
            SET @Outcome = 1;
        END

        SELECT @Outcome AS Outcome, ISNULL(@DonorId, 0) AS UserId, CASE WHEN @Outcome = 1 THEN @Previous END AS PreviousFileName;
    END
    ELSE IF @ActionId = 12  -- set password
    BEGIN
        IF @MemberRoleId IS NULL
            SET @Outcome = 2;
        ELSE IF @MemberRoleId <> 3
            SET @Outcome = 7;
        ELSE
        BEGIN
            EXEC dbo.usp_Password_Encrypt @Password = @GivenPassword, @PasswordEncrypted = @PasswordEncrypted OUTPUT;
            UPDATE dbo.UserDetails SET PasswordEncrypted = @PasswordEncrypted, ModifiedDate = GETDATE() WHERE UserId = @DonorId;
            SET @Outcome = 1;
        END

        SELECT @Outcome AS Outcome, ISNULL(@DonorId, 0) AS UserId;
    END
    ELSE IF @ActionId = 13  -- list date range: the earliest and latest MemberSince of the rows ActionId 5 lists with no filter
    BEGIN
        SELECT CAST(MIN(m.MemberSince) AS date) AS DateFrom, CAST(MAX(m.MemberSince) AS date) AS DateTo
        FROM Donor.fn_OrganizationMember(@OrgId) AS m
        INNER JOIN dbo.UserDetails AS u ON u.UserId = m.UserId
        WHERE m.IsDeleted = 0 AND m.IsAccountDeleted = 0 AND m.IsDMSAccess = 1 AND m.RoleId IN (2, 3);
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END

GO

CREATE OR ALTER PROCEDURE Donor.usp_DonorImport_Manage
    @ActionId       int,
    @OrgId          int,
    @UserId         int,
    @Emails         Donor.ImportEmailList READONLY,
    @Rows           Donor.DonorImportRow READONLY,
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

    DECLARE @CreatedCount int = 0, @JoinedCount int = 0, @SkippedCount int = 0, @RowCount int = 0, @Today date = CAST(GETDATE() AS date);

    IF @ActionId = 1        -- check e-mails
    BEGIN
        SELECT e.Email,
               CASE WHEN a.UserId IS NULL THEN 1
                    WHEN a.OrgId = @OrgId AND a.IsDeleted = 1 THEN 4
                    WHEN a.OrgId = @OrgId THEN 2
                    WHEN a.IsDeleted = 1 THEN 5
                    WHEN r.Ref_DonorId IS NULL THEN 3
                    WHEN r.IsDeleted = 1 THEN 4
                    ELSE 2 END AS Status
        FROM (SELECT DISTINCT LTRIM(RTRIM(x.Email)) AS Email FROM @Emails AS x) AS e
        OUTER APPLY (SELECT TOP (1) u.UserId, u.OrgId, CASE WHEN u.IsDeleted = 1 THEN 1 ELSE 0 END AS IsDeleted
                     FROM dbo.UserDetails AS u
                     WHERE u.Email = e.Email
                     ORDER BY CASE WHEN u.IsDeleted = 1 THEN 1 ELSE 0 END, u.UserId) AS a
        OUTER APPLY (SELECT TOP (1) rd.Ref_DonorId, CASE WHEN rd.IsDeleted = 1 THEN 1 ELSE 0 END AS IsDeleted
                     FROM Donor.Ref_DonorDetails AS rd
                     WHERE rd.DonorId = a.UserId AND rd.OrgId = @OrgId
                     ORDER BY CASE WHEN rd.IsDeleted = 1 THEN 1 ELSE 0 END, rd.Ref_DonorId) AS r;
    END
    ELSE IF @ActionId = 2   -- commit
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            DECLARE @Work TABLE
            (
                Email varchar(50) NOT NULL PRIMARY KEY, FirstName varchar(50) NOT NULL, LastName varchar(50) NOT NULL, Gender int NOT NULL,
                DateOfBirth date NOT NULL, PhoneNumber varchar(10) NOT NULL, JoinDate date NULL, PhysicalAddress1 varchar(100) NULL,
                PhysicalAddress2 varchar(100) NULL, PhysicalCity varchar(50) NULL, StateId int NULL, PhysicalZipCode varchar(10) NULL,
                HomeNumber varchar(10) NULL, WorkNumber varchar(10) NULL, EducationLevel varchar(250) NULL, CollegeAttended varchar(250) NULL,
                HighSchoolAttended varchar(250) NULL, Occupation varchar(250) NULL, Interests varchar(250) NULL,
                Status int NULL, AccountId int NULL, RefId int NULL
            );
            DECLARE @Created TABLE (UserId int NOT NULL, Email varchar(50) NULL, FirstName varchar(50) NULL, LastName varchar(50) NULL);

            SELECT @RowCount = COUNT(*) FROM @Rows;

            INSERT INTO @Work (Email, FirstName, LastName, Gender, DateOfBirth, PhoneNumber, JoinDate, PhysicalAddress1, PhysicalAddress2, PhysicalCity,
                               StateId, PhysicalZipCode, HomeNumber, WorkNumber, EducationLevel, CollegeAttended, HighSchoolAttended, Occupation, Interests)
            SELECT x.Email, x.FirstName, x.LastName, x.Gender, x.DateOfBirth, x.PhoneNumber, x.JoinDate, NULLIF(x.PhysicalAddress1, ''),
                   NULLIF(x.PhysicalAddress2, ''), NULLIF(x.PhysicalCity, ''),
                   (SELECT TOP (1) s.ID FROM dbo.States_Full AS s WHERE s.StateAbbr = x.StateAbbr AND s.IsState = 1 ORDER BY s.ID),
                   NULLIF(x.PhysicalZipCode, ''), NULLIF(x.HomeNumber, ''), NULLIF(x.WorkNumber, ''), NULLIF(x.EducationLevel, ''),
                   NULLIF(x.CollegeAttended, ''), NULLIF(x.HighSchoolAttended, ''), NULLIF(x.Occupation, ''), NULLIF(x.Interests, '')
            FROM (SELECT r.*, ROW_NUMBER() OVER (PARTITION BY LTRIM(RTRIM(r.Email)) ORDER BY (SELECT NULL)) AS RowNo FROM @Rows AS r) AS x
            WHERE x.RowNo = 1;

            -- classified again under lock (the API's check may be stale)
            UPDATE w
            SET w.AccountId = a.UserId, w.RefId = r.Ref_DonorId,
                w.Status = CASE WHEN a.UserId IS NULL THEN 1
                                WHEN a.OrgId = @OrgId AND a.IsDeleted = 1 THEN 4
                                WHEN a.OrgId = @OrgId THEN 2
                                WHEN a.IsDeleted = 1 THEN 5
                                WHEN r.Ref_DonorId IS NULL THEN 3
                                WHEN r.IsDeleted = 1 THEN 4
                                ELSE 2 END
            FROM @Work AS w
            OUTER APPLY (SELECT TOP (1) u.UserId, u.OrgId, CASE WHEN u.IsDeleted = 1 THEN 1 ELSE 0 END AS IsDeleted
                         FROM dbo.UserDetails AS u WITH (UPDLOCK, HOLDLOCK)
                         WHERE u.Email = w.Email
                         ORDER BY CASE WHEN u.IsDeleted = 1 THEN 1 ELSE 0 END, u.UserId) AS a
            OUTER APPLY (SELECT TOP (1) rd.Ref_DonorId, CASE WHEN rd.IsDeleted = 1 THEN 1 ELSE 0 END AS IsDeleted
                         FROM Donor.Ref_DonorDetails AS rd WITH (UPDLOCK, HOLDLOCK)
                         WHERE rd.DonorId = a.UserId AND rd.OrgId = @OrgId
                         ORDER BY CASE WHEN rd.IsDeleted = 1 THEN 1 ELSE 0 END, rd.Ref_DonorId) AS r;

            -- New: the accounts, without a password
            INSERT INTO dbo.UserDetails (OrgId, MasterUserId, FirstName, LastName, Gender, Email, PasswordEncrypted, PhoneNumber, DOB, JoinedDate, DMSRoleId,
                                         IsDMSAccess, CreatedDate, CreatedBy, SharedBy, SharedOn, Sharedthrough, PhysicalAddress1, PhysicalAddress2,
                                         PhysicalCity, PhysicalZipCode, PhysicalState, PhysicalCountry, SameasPhysicalAddress, MailingAddress1,
                                         MailingAddress2, MailingCity, MailingZipCode, MailingState, MailingCountry, IsCreated, IsDeleted, Issubscribed,
                                         IsLastInsertedRow, IsOptionCUser, IsPublicUserSignUp, IsDMSRoleChanged, HomeNumber, WorkNumber, EducationLevel,
                                         CollegeAttended, HighSchoolAttended, Occupation, Interests)
            OUTPUT inserted.UserId, inserted.Email, inserted.FirstName, inserted.LastName INTO @Created (UserId, Email, FirstName, LastName)
            SELECT @OrgId, 1, w.FirstName, w.LastName, w.Gender, w.Email, NULL, w.PhoneNumber, w.DateOfBirth, ISNULL(w.JoinDate, @Today), 3,
                   1, GETDATE(), @UserId, 0, GETDATE(), 5, w.PhysicalAddress1, w.PhysicalAddress2,
                   w.PhysicalCity, w.PhysicalZipCode, w.StateId, NULL, 1, w.PhysicalAddress1,
                   w.PhysicalAddress2, w.PhysicalCity, w.PhysicalZipCode, w.StateId, NULL, 2, 0, 1,
                   0, 0, 0, 0, w.HomeNumber, w.WorkNumber, w.EducationLevel,
                   w.CollegeAttended, w.HighSchoolAttended, w.Occupation, w.Interests
            FROM @Work AS w
            WHERE w.Status = 1;
            SET @CreatedCount = @@ROWCOUNT;

            -- Existing: a membership of the organisation
            INSERT INTO Donor.Ref_DonorDetails (DonorId, OrgId, InvitedBy, InvitedOn, IsDeleted, Createdby, IsLastInsertedRow, Isaccepted, Issubscribed,
                                                JoinedOn, DMSRoleId, IsDMSAccess, IsOptionCUser, OptionCUserId, IsDMSRoleChanged)
            SELECT w.AccountId, @OrgId, @UserId, GETDATE(), 0, @UserId, 0, 1, 1, ISNULL(w.JoinDate, @Today), 3, 1, 0, 0, 0
            FROM @Work AS w
            WHERE w.Status = 3;
            SET @JoinedCount = @@ROWCOUNT;

            INSERT INTO @Created (UserId, Email, FirstName, LastName)
            SELECT u.UserId, u.Email, u.FirstName, u.LastName
            FROM @Work AS w
            INNER JOIN dbo.UserDetails AS u ON u.UserId = w.AccountId
            WHERE w.Status = 3;

            -- Deleted: reactivated (legacy), not added to the revert list
            UPDATE u SET u.IsDeleted = 0, u.ModifiedDate = GETDATE()
            FROM dbo.UserDetails AS u
            INNER JOIN @Work AS w ON w.AccountId = u.UserId AND w.Status = 4 AND w.RefId IS NULL;
            SET @JoinedCount += @@ROWCOUNT;

            UPDATE rd SET rd.IsDeleted = 0
            FROM Donor.Ref_DonorDetails AS rd
            INNER JOIN @Work AS w ON w.RefId = rd.Ref_DonorId AND w.Status = 4;
            SET @JoinedCount += @@ROWCOUNT;

            SET @SkippedCount = @RowCount - @CreatedCount - @JoinedCount;

            IF EXISTS (SELECT 1 FROM @Created)
            BEGIN
                DELETE FROM Donor.LastImporteddonors WHERE OrgId = @OrgId;

                INSERT INTO Donor.LastImporteddonors (UserId, Email, Firstname, Lastname, OrgId)
                SELECT c.UserId, c.Email, c.FirstName, c.LastName, @OrgId FROM @Created AS c;
            END

            COMMIT TRANSACTION;
            SELECT 1 AS Outcome, @CreatedCount AS CreatedCount, @JoinedCount AS JoinedCount, @SkippedCount AS SkippedCount;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- revert list: one page, then the total count
    BEGIN
        SELECT l.UserId, CONCAT(ISNULL(l.Lastname, ''), ', ', ISNULL(l.Firstname, '')) AS Name, ISNULL(l.Email, '') AS Email
        FROM Donor.LastImporteddonors AS l
        WHERE l.OrgId = @OrgId AND l.UserId IS NOT NULL
          AND NOT EXISTS (SELECT 1 FROM Donor.Donations AS d WHERE d.DonorId = l.UserId)
          AND NOT EXISTS (SELECT 1 FROM Donor.InKindOrCashInHand AS i WHERE i.DonatedDonorId = l.UserId AND i.DonationType IN (1, 2, 3))
          AND (@Pattern IS NULL OR CONCAT(ISNULL(l.Lastname, N''), N', ', ISNULL(l.Firstname, N'')) LIKE @Pattern OR CONCAT(l.Firstname, N' ', l.Lastname) LIKE @Pattern OR l.Email LIKE @Pattern)
        ORDER BY CASE WHEN @SortBy = 'email' AND @SortDescending = 0 THEN l.Email END ASC,
                 CASE WHEN @SortBy = 'email' AND @SortDescending = 1 THEN l.Email END DESC,
                 CASE WHEN ISNULL(@SortBy, '') <> 'email' AND @SortDescending = 0 THEN l.Lastname END ASC,
                 CASE WHEN ISNULL(@SortBy, '') <> 'email' AND @SortDescending = 0 THEN l.Firstname END ASC,
                 CASE WHEN ISNULL(@SortBy, '') <> 'email' AND @SortDescending = 1 THEN l.Lastname END DESC,
                 CASE WHEN ISNULL(@SortBy, '') <> 'email' AND @SortDescending = 1 THEN l.Firstname END DESC,
                 l.UserId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Donor.LastImporteddonors AS l
        WHERE l.OrgId = @OrgId AND l.UserId IS NOT NULL
          AND NOT EXISTS (SELECT 1 FROM Donor.Donations AS d WHERE d.DonorId = l.UserId)
          AND NOT EXISTS (SELECT 1 FROM Donor.InKindOrCashInHand AS i WHERE i.DonatedDonorId = l.UserId AND i.DonationType IN (1, 2, 3))
          AND (@Pattern IS NULL OR CONCAT(ISNULL(l.Lastname, N''), N', ', ISNULL(l.Firstname, N'')) LIKE @Pattern OR CONCAT(l.Firstname, N' ', l.Lastname) LIKE @Pattern OR l.Email LIKE @Pattern)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 4   -- revert
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            DECLARE @Revert TABLE (UserId int NOT NULL PRIMARY KEY);

            INSERT INTO @Revert (UserId)
            SELECT DISTINCT l.UserId
            FROM Donor.LastImporteddonors AS l WITH (UPDLOCK, HOLDLOCK)
            WHERE l.OrgId = @OrgId AND l.UserId IS NOT NULL
              AND NOT EXISTS (SELECT 1 FROM Donor.Donations AS d WHERE d.DonorId = l.UserId)
              AND NOT EXISTS (SELECT 1 FROM Donor.InKindOrCashInHand AS i WHERE i.DonatedDonorId = l.UserId AND i.DonationType IN (1, 2, 3));
            SET @RowCount = @@ROWCOUNT;

            IF @RowCount > 0
            BEGIN
                UPDATE u SET u.IsDeleted = 1, u.ModifiedDate = GETDATE()
                FROM dbo.UserDetails AS u
                INNER JOIN @Revert AS v ON v.UserId = u.UserId
                WHERE u.OrgId = @OrgId AND (u.IsDeleted = 0 OR u.IsDeleted IS NULL);

                UPDATE rd SET rd.IsDeleted = 1
                FROM Donor.Ref_DonorDetails AS rd
                INNER JOIN @Revert AS v ON v.UserId = rd.DonorId
                WHERE rd.OrgId = @OrgId AND (rd.IsDeleted = 0 OR rd.IsDeleted IS NULL);

                DELETE FROM Donor.LastImporteddonors WHERE OrgId = @OrgId;
            END

            COMMIT TRANSACTION;
            SELECT CASE WHEN @RowCount > 0 THEN 1 ELSE 2 END AS Outcome, @RowCount AS RevertedCount;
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

GO

-- ============================================================
-- Script: 054_Donor_Group_SearchAllColumns.sql
-- ============================================================
GO
-- Donor.usp_Group_Manage (text of 012) version 2: the Created Groups and Referred Groups grids (ActionId 5 and 6) are searched on every column they show, not only the start of the group name
-- (owner request, same approach as ../2.Script/168). @Search now matches, anywhere in the text and in any case, the Group Name, Group Type (Family Group / Friends Group), Purpose, Active Members
-- (the count the grid shows), Created Date (MM/DD/YYYY) and, for the Referred Groups list (ActionId 6), Invited By (Last, First) and Status (Invited / Joined).
-- The wildcards of the typed text are escaped. The filter stays in the one place that fills @Rows, so the page and the TotalCount (the count of @Rows) still use the same predicate.
-- Nothing else changes: same parameters, result sets, sorting, paging and every other ActionId as in 012. (The group list of the Donors area, usp_Donor_Manage ActionId 9, is in 051.)
-- Cost: contains-match is not SARGable; the caller's own memberships (DonorGroupMembers.DonorId) are read first, so the scan is bounded by the groups of one donor. Check the plan on realistic volume.
-- Depends on: 012_Donor_Group.sql. Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_ed.

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Donor.usp_Group_Manage
    @ActionId       int,
    @UserId         int,
    @OrgId          int           = NULL,
    @GroupId        int           = NULL,
    @GroupName      varchar(100)  = NULL,
    @Purpose        varchar(1000) = NULL,
    @IsFamilyGroup  bit           = 0,
    @MemberId       int           = NULL,
    @InvitationId   int           = NULL,
    @Accept         bit           = NULL,
    @Members        Donor.GroupMemberList READONLY,
    @MemberUpdates  Donor.GroupMemberUpdateList READONLY,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         varchar(100)  = NULL,
    @SortBy         varchar(50)   = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Pattern nvarchar(210) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL
                                          ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    DECLARE @Outcome int, @GroupFound bit = 0, @GroupIsFamily bit, @GroupCreatedBy int, @MyMemberId int, @MyStatusId int, @MyIsAdmin bit,
            @IsGroupAdmin bit = 0, @RowsAffected int = 0, @Email varchar(50), @TargetDonorId int, @TargetIsCreator bit, @NewAdminId int;

    IF @GroupId IS NOT NULL
    BEGIN
        SELECT @GroupFound = 1, @GroupIsFamily = CAST(ISNULL(g.IsFamilyGroup, 0) AS bit), @GroupCreatedBy = g.CreatedBy
        FROM Donor.GroupsDetails AS g
        WHERE g.GroupId = @GroupId AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL) AND (g.IsOptionCGroup = 0 OR g.IsOptionCGroup IS NULL);

        -- the caller's own row of the group (at most one per account; the joined one first)
        SELECT TOP (1) @MyMemberId = gm.GMemberId, @MyStatusId = gm.StatusId, @MyIsAdmin = CAST(ISNULL(gm.IsGroupAdmin, 0) AS bit)
        FROM Donor.DonorGroupMembers AS gm
        WHERE gm.GroupId = @GroupId AND gm.DonorId = @UserId AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL) AND gm.StatusId <> 5
        ORDER BY CASE gm.StatusId WHEN 2 THEN 0 WHEN 1 THEN 1 ELSE 2 END, gm.GMemberId;

        SET @IsGroupAdmin = CASE WHEN @GroupFound = 1 AND @MyStatusId = 2 AND @MyIsAdmin = 1 THEN 1 ELSE 0 END;
    END

    IF @ActionId = 1        -- create
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            INSERT INTO Donor.GroupsDetails (GroupName, GroupImage, CreatedBy, CreatedDate, IsDeleted, OrgId, Purpose, IsFamilyGroup, IsOptionCGroup)
            VALUES (@GroupName, '', @UserId, GETDATE(), 0, @OrgId, @Purpose, ISNULL(@IsFamilyGroup, 0), 0);
            SET @GroupId = CAST(SCOPE_IDENTITY() AS int);

            SELECT @Email = u.Email FROM dbo.UserDetails AS u WHERE u.UserId = @UserId;

            INSERT INTO Donor.DonorGroupMembers (GroupId, DonorId, IsGroupAdmin, InvitedAlready, StatusId, InvitedDate, AcceptedDate, IsGroupMemberExit,
                                                 IsDeleted, IsNewToSystem, IsMailSent, Email, InvitedBy, IsSuperAdmin, IsReaded, Issubscribed)
            VALUES (@GroupId, @UserId, 1, 1, 2, GETDATE(), GETDATE(), 0, 0, 0, 0, @Email, @UserId, 1, 1, 1);

            COMMIT TRANSACTION;
            SELECT 1 AS Outcome, @GroupId AS GroupId;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- update
    BEGIN
        IF @GroupFound = 0 OR @MyMemberId IS NULL
            SET @Outcome = 2;
        ELSE IF @IsGroupAdmin = 0
            SET @Outcome = 3;
        ELSE
        BEGIN
            UPDATE Donor.GroupsDetails SET GroupName = @GroupName, Purpose = @Purpose WHERE GroupId = @GroupId;
            SET @Outcome = 1;
        END

        SELECT @Outcome AS Outcome, ISNULL(@GroupId, 0) AS GroupId;
    END
    ELSE IF @ActionId = 3   -- delete
    BEGIN
        IF @GroupFound = 0 OR (@MyMemberId IS NULL AND @GroupCreatedBy <> @UserId)
            SET @Outcome = 2;
        ELSE IF @GroupCreatedBy <> @UserId AND @IsGroupAdmin = 0
            SET @Outcome = 3;
        ELSE
        BEGIN
            UPDATE Donor.GroupsDetails SET IsDeleted = 1, DeletedBy = @UserId WHERE GroupId = @GroupId;
            SET @Outcome = 1;
        END

        SELECT @Outcome AS Outcome, ISNULL(@GroupId, 0) AS GroupId;
    END
    ELSE IF @ActionId = 4   -- get: header, then the members
    BEGIN
        DECLARE @CanView bit = CASE WHEN @GroupFound = 1 AND @MyStatusId IN (1, 2) THEN 1 ELSE 0 END;

        SELECT g.GroupId, g.GroupName, ISNULL(g.Purpose, '') AS Purpose, CAST(ISNULL(g.IsFamilyGroup, 0) AS bit) AS IsFamilyGroup, g.CreatedDate,
               CAST(CASE WHEN g.CreatedBy = @UserId THEN 1 ELSE 0 END AS bit) AS IsCreator, @IsGroupAdmin AS IsGroupAdmin, @MyStatusId AS MyStatusId,
               @MyMemberId AS MyMemberId
        FROM Donor.GroupsDetails AS g
        WHERE @CanView = 1 AND g.GroupId = @GroupId;

        SELECT gm.GMemberId AS MemberId, gm.DonorId, CONCAT(ISNULL(u.LastName, ''), ', ', u.FirstName) AS Name, u.Email, ISNULL(u.PhoneNumber, '') AS PhoneNumber,
               CAST(ISNULL(gm.IsGroupAdmin, 0) AS bit) AS IsGroupAdmin, CAST(CASE WHEN gm.IsSuperAdmin = 1 THEN 1 ELSE 0 END AS bit) AS IsCreator,
               NULLIF(gm.RelationType, 0) AS RelationType, ISNULL(rt.RelationType, '') AS RelationTypeName, gm.StatusId,
               CASE gm.StatusId WHEN 1 THEN 'Invited' WHEN 2 THEN 'Joined' WHEN 3 THEN 'Rejected' ELSE 'Exited' END AS StatusName,
               gm.AcceptedDate AS JoinedOn, gm.ExitDate
        FROM Donor.DonorGroupMembers AS gm
        INNER JOIN dbo.UserDetails AS u ON u.UserId = gm.DonorId
        LEFT JOIN dbo.RelationTypes AS rt ON rt.RelationId = gm.RelationType
        WHERE @CanView = 1 AND gm.GroupId = @GroupId AND gm.DonorId > 0 AND gm.StatusId <> 5 AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL)
        ORDER BY CASE WHEN gm.IsSuperAdmin = 1 THEN 0 WHEN gm.IsGroupAdmin = 1 THEN 1 ELSE 2 END, u.LastName, u.FirstName, gm.GMemberId;
    END
    ELSE IF @ActionId IN (5, 6)   -- created groups / referred groups: one page, then the total count
    BEGIN
        DECLARE @Rows TABLE (GroupId int NOT NULL, MemberId int NOT NULL, StatusId int NOT NULL, IsGroupAdmin bit NOT NULL, IsSubscribed bit NOT NULL,
                             IsRead bit NOT NULL, InvitedById int NULL);

        INSERT INTO @Rows (GroupId, MemberId, StatusId, IsGroupAdmin, IsSubscribed, IsRead, InvitedById)
        SELECT gm.GroupId, gm.GMemberId, gm.StatusId, CAST(CASE WHEN gm.StatusId = 2 THEN ISNULL(gm.IsGroupAdmin, 0) ELSE 0 END AS bit),
               CAST(ISNULL(gm.Issubscribed, 1) AS bit), CAST(ISNULL(gm.IsReaded, 0) AS bit), gm.InvitedBy
        FROM Donor.DonorGroupMembers AS gm
        INNER JOIN Donor.GroupsDetails AS g ON g.GroupId = gm.GroupId
        LEFT JOIN dbo.UserDetails AS iv ON iv.UserId = gm.InvitedBy AND @ActionId = 6
        WHERE gm.DonorId = @UserId AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL)
          AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL) AND (g.IsOptionCGroup = 0 OR g.IsOptionCGroup IS NULL)
          AND (@Pattern IS NULL OR g.GroupName LIKE @Pattern
               OR CASE WHEN ISNULL(g.IsFamilyGroup, 0) = 1 THEN N'Family Group' ELSE N'Friends Group' END LIKE @Pattern OR g.Purpose LIKE @Pattern
               OR CAST((SELECT COUNT(*) FROM Donor.DonorGroupMembers AS c WHERE c.GroupId = g.GroupId AND c.StatusId = 2 AND c.DonorId > 0 AND (c.IsDeleted = 0 OR c.IsDeleted IS NULL)) AS nvarchar(10)) LIKE @Pattern
               OR CONVERT(nvarchar(10), g.CreatedDate, 101) LIKE @Pattern
               OR (@ActionId = 6 AND (CASE WHEN iv.UserId IS NULL THEN N'' ELSE CONCAT(ISNULL(iv.LastName, N''), N', ', iv.FirstName) END LIKE @Pattern
                                      OR CASE WHEN gm.StatusId = 1 THEN N'Invited' ELSE N'Joined' END LIKE @Pattern)))
          AND ((@ActionId = 5 AND g.CreatedBy = @UserId AND gm.StatusId = 2 AND ISNULL(gm.IsGroupMemberExit, 0) = 0)
            OR (@ActionId = 6 AND (gm.StatusId = 1 OR (gm.StatusId = 2 AND g.CreatedBy <> @UserId AND ISNULL(gm.IsGroupMemberExit, 0) = 0))));

        SELECT g.GroupId, g.GroupName, CAST(ISNULL(g.IsFamilyGroup, 0) AS bit) AS IsFamilyGroup, ISNULL(g.Purpose, '') AS Purpose, g.CreatedDate,
               (SELECT COUNT(*) FROM Donor.DonorGroupMembers AS c
                WHERE c.GroupId = g.GroupId AND c.StatusId = 2 AND c.DonorId > 0 AND (c.IsDeleted = 0 OR c.IsDeleted IS NULL)) AS ActiveMemberCount,
               CASE WHEN iv.UserId IS NULL THEN '' ELSE CONCAT(ISNULL(iv.LastName, ''), ', ', iv.FirstName) END AS InvitedBy,
               r.StatusId AS MyStatusId, r.MemberId AS MyMemberId, r.IsGroupAdmin, r.IsSubscribed, r.IsRead,
               CAST(CASE WHEN g.CreatedBy = @UserId THEN 1 ELSE 0 END AS bit) AS IsCreator
        FROM @Rows AS r
        INNER JOIN Donor.GroupsDetails AS g ON g.GroupId = r.GroupId
        LEFT JOIN dbo.UserDetails AS iv ON iv.UserId = r.InvitedById AND @ActionId = 6
        ORDER BY CASE WHEN @SortBy = 'created' AND @SortDescending = 0 THEN g.CreatedDate END ASC,
                 CASE WHEN @SortBy = 'created' AND @SortDescending = 1 THEN g.CreatedDate END DESC,
                 CASE WHEN ISNULL(@SortBy, '') <> 'created' AND @SortDescending = 0 THEN g.GroupName END ASC,
                 CASE WHEN ISNULL(@SortBy, '') <> 'created' AND @SortDescending = 1 THEN g.GroupName END DESC,
                 g.GroupId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount FROM @Rows;
    END
    ELSE IF @ActionId = 7   -- invite
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            DECLARE @Invite TABLE (Email varchar(50) NOT NULL PRIMARY KEY, IsGroupAdmin bit NOT NULL, RelationType int NULL, AccountId int NULL,
                                   MemberId int NULL, MemberStatusId int NULL, PlaceholderId int NULL, Result tinyint NOT NULL DEFAULT (0));
            -- Result: 1 already invited or joined, 2 invited again, 3 placeholder linked, 4 new member, 5 pending (unknown e-mail)

            IF @GroupFound = 0 OR @MyMemberId IS NULL
                SET @Outcome = 2;
            ELSE IF @IsGroupAdmin = 0
                SET @Outcome = 3;
            ELSE
            BEGIN
                INSERT INTO @Invite (Email, IsGroupAdmin, RelationType)
                SELECT x.Email, x.IsGroupAdmin, x.RelationType
                FROM (SELECT LTRIM(RTRIM(m.Email)) AS Email, m.IsGroupAdmin, m.RelationType,
                             ROW_NUMBER() OVER (PARTITION BY LTRIM(RTRIM(m.Email)) ORDER BY m.IsGroupAdmin DESC) AS RowNo
                      FROM @Members AS m WHERE LTRIM(RTRIM(m.Email)) <> '') AS x
                WHERE x.RowNo = 1;

                UPDATE i SET i.AccountId = (SELECT TOP (1) u.UserId FROM dbo.UserDetails AS u WITH (UPDLOCK, HOLDLOCK) WHERE u.Email = i.Email
                                            ORDER BY CASE WHEN u.IsDeleted = 1 THEN 1 ELSE 0 END, u.UserId)
                FROM @Invite AS i;

                UPDATE i SET i.MemberId = gm.GMemberId, i.MemberStatusId = CASE WHEN gm.IsDeleted = 1 THEN 5 ELSE gm.StatusId END
                FROM @Invite AS i
                CROSS APPLY (SELECT TOP (1) x.GMemberId, x.StatusId, x.IsDeleted FROM Donor.DonorGroupMembers AS x WITH (UPDLOCK, HOLDLOCK)
                             WHERE x.GroupId = @GroupId AND x.DonorId = i.AccountId
                             ORDER BY CASE WHEN x.StatusId IN (1, 2) AND ISNULL(x.IsDeleted, 0) = 0 THEN 0 ELSE 1 END, x.GMemberId) AS gm
                WHERE i.AccountId IS NOT NULL;

                UPDATE i SET i.PlaceholderId = p.GMemberId
                FROM @Invite AS i
                CROSS APPLY (SELECT TOP (1) x.GMemberId FROM Donor.DonorGroupMembers AS x WITH (UPDLOCK, HOLDLOCK)
                             WHERE x.GroupId = @GroupId AND x.DonorId = 0 AND x.Email = i.Email AND x.StatusId = 1 AND (x.IsDeleted = 0 OR x.IsDeleted IS NULL)
                             ORDER BY x.GMemberId) AS p;

                UPDATE @Invite
                SET Result = CASE WHEN AccountId IS NULL AND PlaceholderId IS NOT NULL THEN 1
                                  WHEN AccountId IS NULL THEN 5
                                  WHEN MemberId IS NOT NULL AND MemberStatusId IN (1, 2) THEN 1
                                  WHEN MemberId IS NOT NULL THEN 2
                                  WHEN PlaceholderId IS NOT NULL THEN 3
                                  ELSE 4 END;

                -- rejected, exited or deleted members are invited again (legacy SaveGroupMemberDetails ActionId 2)
                UPDATE gm
                SET gm.StatusId = 1, gm.IsGroupAdmin = i.IsGroupAdmin, gm.IsGroupMemberExit = 0, gm.ExitDate = NULL, gm.RejectedDate = NULL, gm.IsDeleted = 0,
                    gm.Deletedby = 0, gm.InvitedBy = @UserId, gm.IsReaded = 0, gm.InvitedDate = GETDATE(), gm.AcceptedDate = NULL, gm.RelationType = 0,
                    gm.Issubscribed = 0
                FROM Donor.DonorGroupMembers AS gm
                INNER JOIN @Invite AS i ON i.MemberId = gm.GMemberId AND i.Result = 2;

                -- a placeholder of an e-mail that has an account by now is linked to the account
                UPDATE gm SET gm.DonorId = i.AccountId, gm.IsNewToSystem = 0, gm.IsGroupAdmin = i.IsGroupAdmin
                FROM Donor.DonorGroupMembers AS gm
                INNER JOIN @Invite AS i ON i.PlaceholderId = gm.GMemberId AND i.Result = 3;

                INSERT INTO Donor.DonorGroupMembers (GroupId, DonorId, IsGroupAdmin, InvitedAlready, StatusId, InvitedDate, IsGroupMemberExit, IsDeleted,
                                                     IsNewToSystem, IsMailSent, Email, InvitedBy, IsSuperAdmin, IsReaded, Issubscribed, RelationType)
                SELECT @GroupId, i.AccountId, i.IsGroupAdmin, 1, 1, GETDATE(), 0, 0, 0, 0, u.Email, @UserId, 0, 0, 1,
                       CASE WHEN @GroupIsFamily = 1 THEN i.RelationType END
                FROM @Invite AS i
                INNER JOIN dbo.UserDetails AS u ON u.UserId = i.AccountId
                WHERE i.Result = 4;

                INSERT INTO Donor.Ref_NewGroupMemberDetails (GroupId, Email, InvitedBy, InvitedOn, IsEmailSent)
                SELECT @GroupId, i.Email, @UserId, GETDATE(), 0
                FROM @Invite AS i
                WHERE i.Result = 5 AND NOT EXISTS (SELECT 1 FROM Donor.Ref_NewGroupMemberDetails AS n WHERE n.GroupId = @GroupId AND n.Email = i.Email);

                INSERT INTO Donor.DonorGroupMembers (GroupId, DonorId, IsGroupAdmin, InvitedAlready, StatusId, InvitedDate, IsGroupMemberExit, IsDeleted,
                                                     IsNewToSystem, IsMailSent, Email, InvitedBy, IsSuperAdmin, IsReaded, Issubscribed)
                SELECT @GroupId, 0, 0, 1, 1, GETDATE(), 0, 0, 1, 0, i.Email, @UserId, 0, 0, 1
                FROM @Invite AS i
                WHERE i.Result = 5;

                SET @Outcome = 1;
            END

            COMMIT TRANSACTION;

            SELECT @Outcome AS Outcome, (SELECT COUNT(*) FROM @Invite WHERE Result IN (2, 3, 4)) AS Invited,
                   (SELECT COUNT(*) FROM @Invite WHERE Result = 5) AS Pending;
            SELECT i.Email FROM @Invite AS i WHERE i.Result = 1 ORDER BY i.Email;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 8   -- update members
    BEGIN
        IF @GroupFound = 0 OR @MyMemberId IS NULL
            SET @Outcome = 2;
        ELSE IF @IsGroupAdmin = 0
            SET @Outcome = 3;
        ELSE IF EXISTS (SELECT 1 FROM @MemberUpdates AS m WHERE m.RelationType IS NOT NULL AND m.RelationType NOT IN (101, 102))
            SET @Outcome = 7;
        ELSE
        BEGIN
            UPDATE gm
            SET gm.IsGroupAdmin = CASE WHEN gm.IsSuperAdmin = 1 THEN 1 ELSE m.IsGroupAdmin END,
                gm.RelationType = CASE WHEN @GroupIsFamily = 1 THEN m.RelationType ELSE gm.RelationType END
            FROM Donor.DonorGroupMembers AS gm
            INNER JOIN @MemberUpdates AS m ON m.MemberId = gm.GMemberId
            WHERE gm.GroupId = @GroupId AND gm.DonorId > 0 AND gm.StatusId IN (1, 2) AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL);

            SET @RowsAffected = @@ROWCOUNT;
            SET @Outcome = 1;
        END

        SELECT @Outcome AS Outcome, @RowsAffected AS RowsAffected;
    END
    ELSE IF @ActionId = 9   -- respond to the caller's own invitation
    BEGIN
        IF @GroupFound = 0 OR ISNULL(@MyStatusId, 0) <> 1
            SET @Outcome = 2;
        ELSE
        BEGIN
            IF @Accept = 1
                UPDATE Donor.DonorGroupMembers SET StatusId = 2, AcceptedDate = GETDATE(), IsReaded = 1 WHERE GMemberId = @MyMemberId;
            ELSE
                UPDATE Donor.DonorGroupMembers SET StatusId = 3, RejectedDate = GETDATE(), IsReaded = 1 WHERE GMemberId = @MyMemberId;

            SET @Outcome = 1;
        END

        SELECT @Outcome AS Outcome, ISNULL(@GroupId, 0) AS GroupId;
    END
    ELSE IF @ActionId = 10  -- exit
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF @GroupFound = 0
                SET @Outcome = 2;
            ELSE IF ISNULL(@MyStatusId, 0) <> 2
                SET @Outcome = 4;
            ELSE
            BEGIN
                UPDATE Donor.DonorGroupMembers SET StatusId = 4, ExitDate = GETDATE(), IsGroupMemberExit = 1, IsSuperAdmin = 0 WHERE GMemberId = @MyMemberId;

                IF @MyIsAdmin = 1
                BEGIN
                    SELECT TOP (1) @NewAdminId = gm.GMemberId
                    FROM Donor.DonorGroupMembers AS gm WITH (UPDLOCK, HOLDLOCK)
                    WHERE gm.GroupId = @GroupId AND gm.StatusId = 2 AND ISNULL(gm.IsGroupAdmin, 0) = 0 AND gm.DonorId > 0
                      AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL)
                    ORDER BY gm.InvitedDate, gm.GMemberId;

                    IF @NewAdminId IS NOT NULL
                        UPDATE Donor.DonorGroupMembers SET IsGroupAdmin = 1 WHERE GMemberId = @NewAdminId;
                END

                SET @Outcome = 1;
            END

            COMMIT TRANSACTION;
            SELECT @Outcome AS Outcome, ISNULL(@GroupId, 0) AS GroupId;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 11  -- remove a member
    BEGIN
        SELECT @TargetDonorId = gm.DonorId, @TargetIsCreator = CAST(CASE WHEN gm.IsSuperAdmin = 1 OR gm.DonorId = @GroupCreatedBy THEN 1 ELSE 0 END AS bit)
        FROM Donor.DonorGroupMembers AS gm
        WHERE gm.GMemberId = @MemberId AND gm.GroupId = @GroupId AND gm.DonorId > 0 AND gm.StatusId IN (1, 2) AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL);

        IF @GroupFound = 0 OR @MyMemberId IS NULL
            SET @Outcome = 2;
        ELSE IF @IsGroupAdmin = 0
            SET @Outcome = 3;
        ELSE IF @TargetDonorId IS NULL
            SET @Outcome = 2;
        ELSE IF @TargetDonorId = @UserId
            SET @Outcome = 6;
        ELSE IF @TargetIsCreator = 1
            SET @Outcome = 5;
        ELSE
        BEGIN
            UPDATE Donor.DonorGroupMembers SET IsDeleted = 1, Deletedby = @UserId, StatusId = 5 WHERE GMemberId = @MemberId;
            SET @Outcome = 1;
        END

        SELECT @Outcome AS Outcome, ISNULL(@GroupId, 0) AS GroupId;
    END
    ELSE IF @ActionId = 12  -- pending invitations
    BEGIN
        SET @Outcome = CASE WHEN @GroupFound = 0 OR @MyMemberId IS NULL THEN 2 WHEN @IsGroupAdmin = 0 THEN 3 ELSE 1 END;

        SELECT @Outcome AS Outcome;

        SELECT n.Id AS InvitationId, n.Email, CASE WHEN iv.UserId IS NULL THEN '' ELSE CONCAT(ISNULL(iv.LastName, ''), ', ', iv.FirstName) END AS InvitedBy,
               n.InvitedOn
        FROM Donor.Ref_NewGroupMemberDetails AS n
        LEFT JOIN dbo.UserDetails AS iv ON iv.UserId = n.InvitedBy
        WHERE @Outcome = 1 AND n.GroupId = @GroupId
          AND EXISTS (SELECT 1 FROM Donor.DonorGroupMembers AS p
                      WHERE p.GroupId = n.GroupId AND p.DonorId = 0 AND p.Email = n.Email AND p.StatusId = 1 AND (p.IsDeleted = 0 OR p.IsDeleted IS NULL))
        ORDER BY n.InvitedOn, n.Id;
    END
    ELSE IF @ActionId = 13  -- delete a pending invitation (both rows)
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @Email = n.Email FROM Donor.Ref_NewGroupMemberDetails AS n WITH (UPDLOCK, HOLDLOCK) WHERE n.Id = @InvitationId AND n.GroupId = @GroupId;

            IF @GroupFound = 0 OR @MyMemberId IS NULL
                SET @Outcome = 2;
            ELSE IF @IsGroupAdmin = 0
                SET @Outcome = 3;
            ELSE IF @Email IS NULL
                SET @Outcome = 2;
            ELSE
            BEGIN
                DELETE FROM Donor.DonorGroupMembers WHERE GroupId = @GroupId AND DonorId = 0 AND Email = @Email AND StatusId = 1;
                DELETE FROM Donor.Ref_NewGroupMemberDetails WHERE Id = @InvitationId AND GroupId = @GroupId;
                SET @Outcome = 1;
            END

            COMMIT TRANSACTION;
            SELECT @Outcome AS Outcome, ISNULL(@GroupId, 0) AS GroupId;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 14  -- mark the caller's own invitation read
    BEGIN
        IF @GroupFound = 0 OR ISNULL(@MyStatusId, 0) <> 1
            SET @Outcome = 2;
        ELSE
        BEGIN
            UPDATE Donor.DonorGroupMembers SET IsReaded = 1 WHERE GMemberId = @MyMemberId;
            SET @Outcome = 1;
        END

        SELECT @Outcome AS Outcome, ISNULL(@GroupId, 0) AS GroupId;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END

GO

GO

-- ============================================================
-- Script: 055_Donor_Event_SearchAllColumns.sql
-- ============================================================
GO
-- Donor.usp_Event_Manage (text of 047), Donor.usp_EventDonor_Manage (text of 049) and Donor.usp_EventShare_Manage (text of 026) version 2: the Events, Event Cards, Upcoming Events, Event Settings and
-- Shared Events grids are searched on every column they show, not only the start of the event name (owner request, same approach as ../2.Script/168).
-- usp_Event_Manage ActionId 5 (Events list): Event Name, Start Date, End Date (MM/DD/YYYY), Location, Fund Raising (Yes / No), Target Amount ($1,234.50, fund raising events), In Kind Gifts (Yes), Posted On, Status (the display
-- status text: Planning, Active, Completed, Suspended), Items and Images (the counts the grid shows). Overall Funds Raised and Donor Count (read from Donor.fn_OrganizationDonation for the organisation, only when a search text is typed) are searched too.
-- usp_EventDonor_Manage ActionId 1 (donor event cards): Event Name, Organization Name, Description, Status text, Goal ($) and Raised ($, when the card shows it); ActionId 4 (Upcoming Events): Event Name, Goal, Raised and Event Date;
-- ActionId 5 (Event Settings): Event Name, Start Date, Status, Show Raised Amount (Show / Hide) and Event Survey / Default Survey (Event / Default).
-- usp_EventShare_Manage ActionId 6 (Shared Events): Group Name, Group Type, Event Name, Event Description, Shared By and Shared On.
-- The wildcards of the typed text are escaped. The page and the TotalCount use the same predicate in every list. Nothing else changes: same parameters, result sets, sorting, paging and every other ActionId
-- as in 047, 049 and 026.
-- Cost: contains-match is not SARGable (the earlier prefix match on EventName could seek). Each list keeps its organisation / membership scope first (Event.OrgId, the caller's organisations, the caller's groups) and IsDeleted,
-- so the scan is bounded by one organisation's events (hundreds to a few thousand). Check the plan on realistic volume.
-- Depends on: 047_Donor_ListDateRange.sql, 049_Donor_EventListWishlist.sql, 026_Donor_EventShare.sql. Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_ed.

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Donor.usp_Event_Manage
    @ActionId       int,
    @OrgId          int,
    @UserId         int,
    @EventId        int            = NULL,
    @EventName      nvarchar(50)   = NULL,
    @Description    nvarchar(500)  = NULL,
    @StartDate      date           = NULL,
    @StartTime      time(0)        = NULL,
    @EndDate        date           = NULL,
    @EndTime        time(0)        = NULL,
    @Location       nvarchar(50)   = NULL,
    @IsFundRaising  bit            = 0,
    @TargetAmount   decimal(18, 2) = 0,
    @StatusId       tinyint        = NULL,
    @IsGlobalShare  bit            = 0,
    @Items          Donor.EventItemList READONLY,
    @EventImageId   int            = NULL,
    @FileName       varchar(100)   = NULL,
    @IncludeDeleted bit            = 0,
    @DateFrom       date           = NULL,
    @DateTo         date           = NULL,
    @PageNumber     int            = 1,
    @PageSize       int            = 10,
    @Search         nvarchar(100)  = NULL,
    @SortBy         varchar(50)    = NULL,
    @SortDescending bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Pattern nvarchar(210) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL
                                          ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    DECLARE @Today date = CAST(GETDATE() AS date);
    DECLARE @Now datetime2(0) = SYSDATETIME();
    DECLARE @Outcome int, @ImageCount int, @Previous varchar(100);

    IF @ActionId IN (1, 2)   -- create, update
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF @ActionId = 2 AND NOT EXISTS (SELECT 1 FROM Donor.Event AS e WITH (UPDLOCK, HOLDLOCK)
                                             WHERE e.EventId = @EventId AND e.OrgId = @OrgId AND e.IsDeleted = 0)
                SET @Outcome = 2;
            ELSE IF EXISTS (SELECT 1 FROM Donor.Event AS e WITH (UPDLOCK, HOLDLOCK)
                            WHERE e.OrgId = @OrgId AND e.IsDeleted = 0 AND e.EventName = @EventName AND (@ActionId = 1 OR e.EventId <> @EventId))
                SET @Outcome = 3;
            ELSE IF EXISTS (SELECT 1 FROM @Items AS i GROUP BY i.ItemName HAVING COUNT(*) > 1)
                    OR (@ActionId = 1 AND EXISTS (SELECT 1 FROM @Items AS i WHERE i.ItemId IS NOT NULL))
                    OR (@ActionId = 2 AND EXISTS (SELECT 1 FROM @Items AS i WHERE i.ItemId IS NOT NULL
                                                  AND NOT EXISTS (SELECT 1 FROM Donor.EventItem AS t
                                                                  WHERE t.ItemId = i.ItemId AND t.EventId = @EventId AND t.IsDeleted = 0)))
                    OR (@ActionId = 2 AND EXISTS (SELECT 1 FROM @Items AS i WHERE i.ItemId IS NOT NULL GROUP BY i.ItemId HAVING COUNT(*) > 1))
                SET @Outcome = 5;
            ELSE IF @ActionId = 1
            BEGIN
                INSERT INTO Donor.Event (OrgId, EventName, Description, StartDate, StartTime, EndDate, EndTime, Location, IsFundRaising, TargetAmount,
                                         StatusId, IsGlobalShare, IsDeleted, CreatedOn, CreatedBy)
                VALUES (@OrgId, @EventName, @Description, @StartDate, @StartTime, @EndDate, @EndTime, @Location, @IsFundRaising,
                        CASE WHEN @IsFundRaising = 1 THEN @TargetAmount ELSE 0 END, @StatusId, @IsGlobalShare, 0, @Now, @UserId);

                SET @EventId = CAST(SCOPE_IDENTITY() AS int);

                INSERT INTO Donor.EventItem (EventId, ItemName, RequiredQuantity, Purpose, DateFrom, DateTo, IsActive, IsDeleted, CreatedOn, CreatedBy)
                SELECT @EventId, i.ItemName, i.RequiredQuantity, NULLIF(i.Purpose, N''), i.DateFrom, i.DateTo, i.IsActive, 0, @Now, @UserId
                FROM @Items AS i;

                SET @Outcome = 1;
            END
            ELSE
            BEGIN
                UPDATE Donor.Event
                SET EventName = @EventName, Description = @Description, StartDate = @StartDate, StartTime = @StartTime, EndDate = @EndDate,
                    EndTime = @EndTime, Location = @Location, IsFundRaising = @IsFundRaising,
                    TargetAmount = CASE WHEN @IsFundRaising = 1 THEN @TargetAmount ELSE 0 END, StatusId = @StatusId, IsGlobalShare = @IsGlobalShare,
                    UpdatedOn = @Now, UpdatedBy = @UserId
                WHERE EventId = @EventId;

                UPDATE t
                SET t.IsDeleted = 1, t.UpdatedOn = @Now, t.UpdatedBy = @UserId
                FROM Donor.EventItem AS t
                WHERE t.EventId = @EventId AND t.IsDeleted = 0
                  AND NOT EXISTS (SELECT 1 FROM @Items AS i WHERE i.ItemId = t.ItemId);

                UPDATE t
                SET t.ItemName = i.ItemName, t.RequiredQuantity = i.RequiredQuantity, t.Purpose = NULLIF(i.Purpose, N''), t.DateFrom = i.DateFrom,
                    t.DateTo = i.DateTo, t.IsActive = i.IsActive, t.UpdatedOn = @Now, t.UpdatedBy = @UserId
                FROM Donor.EventItem AS t
                INNER JOIN @Items AS i ON i.ItemId = t.ItemId
                WHERE t.EventId = @EventId;

                INSERT INTO Donor.EventItem (EventId, ItemName, RequiredQuantity, Purpose, DateFrom, DateTo, IsActive, IsDeleted, CreatedOn, CreatedBy)
                SELECT @EventId, i.ItemName, i.RequiredQuantity, NULLIF(i.Purpose, N''), i.DateFrom, i.DateTo, i.IsActive, 0, @Now, @UserId
                FROM @Items AS i
                WHERE i.ItemId IS NULL;

                SET @Outcome = 1;
            END

            COMMIT TRANSACTION;
            SELECT @Outcome AS Outcome, CASE WHEN @Outcome = 1 THEN @EventId ELSE 0 END AS EventId;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- delete (soft)
    BEGIN
        UPDATE Donor.Event
        SET IsDeleted = 1, DeletedOn = @Now, DeletedBy = @UserId
        WHERE EventId = @EventId AND OrgId = @OrgId AND IsDeleted = 0;

        SELECT CASE WHEN @@ROWCOUNT = 1 THEN 1 ELSE 2 END AS Outcome, @EventId AS EventId;
    END
    ELSE IF @ActionId = 4   -- get: the event, its items, its images
    BEGIN
        SELECT e.EventId, e.EventName, e.Description, CAST(e.StartDate AS datetime) AS StartDate, e.StartTime, CAST(e.EndDate AS datetime) AS EndDate,
               e.EndTime, e.Location, e.IsFundRaising, e.TargetAmount, CAST(e.StatusId AS int) AS StatusId,
               CAST(CASE WHEN e.StatusId = 2 AND e.EndDate < @Today THEN 3 ELSE e.StatusId END AS int) AS DisplayStatusId, e.IsGlobalShare,
               CAST(e.CreatedOn AS datetime) AS CreatedOn
        FROM Donor.Event AS e
        WHERE e.EventId = @EventId AND e.OrgId = @OrgId AND e.IsDeleted = 0;

        SELECT t.ItemId, t.ItemName, t.RequiredQuantity, t.Purpose, CAST(t.DateFrom AS datetime) AS DateFrom, CAST(t.DateTo AS datetime) AS DateTo, t.IsActive
        FROM Donor.EventItem AS t
        INNER JOIN Donor.Event AS e ON e.EventId = t.EventId
        WHERE t.EventId = @EventId AND t.IsDeleted = 0 AND e.OrgId = @OrgId AND e.IsDeleted = 0
        ORDER BY t.ItemId;

        SELECT m.EventImageId, CAST(m.SortOrder AS int) AS SortOrder
        FROM Donor.EventImage AS m
        INNER JOIN Donor.Event AS e ON e.EventId = m.EventId
        WHERE m.EventId = @EventId AND e.OrgId = @OrgId AND e.IsDeleted = 0
        ORDER BY m.SortOrder, m.EventImageId;
    END
    ELSE IF @ActionId = 5   -- list: one page, then the total count
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY(1, 1) NOT NULL PRIMARY KEY, EventId int NOT NULL, DisplayStatusId int NOT NULL);

        -- Overall Funds Raised and Donor Count are searched as the grid shows them: read for every event of the organisation, and only when a search text is typed.
        DECLARE @AllRaised TABLE (EventId int NOT NULL PRIMARY KEY, RaisedAmount decimal(18, 2) NOT NULL, DonorCount int NOT NULL);
        IF @Pattern IS NOT NULL
            INSERT INTO @AllRaised (EventId, RaisedAmount, DonorCount)
            SELECT f.EventId, ISNULL(SUM(f.Amount), 0), COUNT(DISTINCT CASE WHEN f.DonorId > 0 THEN f.DonorId END)
            FROM Donor.fn_OrganizationDonation(@OrgId) AS f
            WHERE f.IsOrgDonation = 0
            GROUP BY f.EventId;

        -- INSERT ... SELECT ... ORDER BY numbers the identity in the ORDER BY order, so RowNo keeps the page order.
        INSERT INTO @Page (EventId, DisplayStatusId)
        SELECT x.EventId, x.DisplayStatusId
        FROM
        (
            SELECT e.EventId, e.EventName, e.StartDate, CASE WHEN e.StatusId = 2 AND e.EndDate < @Today THEN 3 ELSE e.StatusId END AS DisplayStatusId
            FROM Donor.Event AS e
            WHERE e.OrgId = @OrgId AND e.IsDeleted = 0
              AND (@DateFrom IS NULL OR e.StartDate >= @DateFrom)
              AND (@DateTo IS NULL OR e.StartDate <= @DateTo)
              AND (@Pattern IS NULL OR e.EventName LIKE @Pattern OR CONVERT(nvarchar(10), e.StartDate, 101) LIKE @Pattern OR CONVERT(nvarchar(10), e.EndDate, 101) LIKE @Pattern OR e.Location LIKE @Pattern
               OR CASE WHEN e.IsFundRaising = 1 THEN N'Yes' ELSE N'No' END LIKE @Pattern
               OR (e.IsFundRaising = 1 AND (N'$' + CONVERT(nvarchar(40), CAST(e.TargetAmount AS money), 1)) LIKE @Pattern)
               OR (e.IsFundRaising = 1 AND (N'$' + CONVERT(nvarchar(40), CAST(ISNULL((SELECT ar.RaisedAmount FROM @AllRaised AS ar WHERE ar.EventId = e.EventId), 0) AS money), 1)) LIKE @Pattern)
               OR CAST(ISNULL((SELECT ar.DonorCount FROM @AllRaised AS ar WHERE ar.EventId = e.EventId), 0) AS nvarchar(10)) LIKE @Pattern
               OR CASE WHEN EXISTS (SELECT 1 FROM Donor.EventItem AS a WHERE a.EventId = e.EventId AND a.IsDeleted = 0 AND a.IsActive = 1) THEN N'Yes' END LIKE @Pattern
               OR CONVERT(nvarchar(10), e.CreatedOn, 101) LIKE @Pattern OR CASE CASE WHEN e.StatusId = 2 AND e.EndDate < @Today THEN 3 ELSE e.StatusId END WHEN 1 THEN N'Planning' WHEN 2 THEN N'Active' WHEN 3 THEN N'Completed' WHEN 4 THEN N'Suspended' END LIKE @Pattern
               OR CAST((SELECT COUNT(*) FROM Donor.EventItem AS t WHERE t.EventId = e.EventId AND t.IsDeleted = 0) AS nvarchar(10)) LIKE @Pattern
               OR CAST((SELECT COUNT(*) FROM Donor.EventImage AS m WHERE m.EventId = e.EventId) AS nvarchar(10)) LIKE @Pattern)
        ) AS x
        WHERE (@StatusId IS NULL OR x.DisplayStatusId = @StatusId)
        ORDER BY CASE WHEN @SortBy = 'name' AND @SortDescending = 0 THEN x.EventName END ASC,
                 CASE WHEN @SortBy = 'name' AND @SortDescending = 1 THEN x.EventName END DESC,
                 CASE WHEN @SortBy = 'status' AND @SortDescending = 0 THEN x.DisplayStatusId END ASC,
                 CASE WHEN @SortBy = 'status' AND @SortDescending = 1 THEN x.DisplayStatusId END DESC,
                 CASE WHEN @SortBy = 'start' AND @SortDescending = 0 THEN x.StartDate END ASC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('name', 'status') AND NOT (@SortBy = 'start' AND @SortDescending = 0) THEN x.StartDate END DESC,
                 x.EventId DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        -- the counted donations of the page's events, read once (Q9: Raised and the distinct donors of the one counting rule)
        DECLARE @Raised TABLE (EventId int NOT NULL PRIMARY KEY, RaisedAmount decimal(18, 2) NOT NULL, DonorCount int NOT NULL);

        INSERT INTO @Raised (EventId, RaisedAmount, DonorCount)
        SELECT f.EventId, ISNULL(SUM(f.Amount), 0), COUNT(DISTINCT CASE WHEN f.DonorId > 0 THEN f.DonorId END)
        FROM Donor.fn_OrganizationDonation(@OrgId) AS f
        WHERE f.IsOrgDonation = 0 AND f.EventId IN (SELECT pg.EventId FROM @Page AS pg)
        GROUP BY f.EventId;

        SELECT e.EventId, e.EventName, CAST(e.StartDate AS datetime) AS StartDate, CAST(e.EndDate AS datetime) AS EndDate, e.Location, e.IsFundRaising,
               e.TargetAmount, pg.DisplayStatusId AS StatusId, ISNULL(ic.ItemCount, 0) AS ItemCount, ISNULL(mc.ImageCount, 0) AS ImageCount,
               ISNULL(r.RaisedAmount, 0) AS RaisedAmount, ISNULL(r.DonorCount, 0) AS DonorCount,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM Donor.EventItem AS a WHERE a.EventId = e.EventId AND a.IsDeleted = 0 AND a.IsActive = 1) THEN 1 ELSE 0 END AS bit) AS HasInKindItems,
               CAST(e.CreatedOn AS datetime) AS PostedOn
        FROM @Page AS pg
        INNER JOIN Donor.Event AS e ON e.EventId = pg.EventId
        LEFT JOIN @Raised AS r ON r.EventId = e.EventId
        OUTER APPLY (SELECT COUNT(*) AS ItemCount FROM Donor.EventItem AS t WHERE t.EventId = e.EventId AND t.IsDeleted = 0) AS ic
        OUTER APPLY (SELECT COUNT(*) AS ImageCount FROM Donor.EventImage AS m WHERE m.EventId = e.EventId) AS mc
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Donor.Event AS e
        WHERE e.OrgId = @OrgId AND e.IsDeleted = 0
          AND (@DateFrom IS NULL OR e.StartDate >= @DateFrom)
          AND (@DateTo IS NULL OR e.StartDate <= @DateTo)
          AND (@Pattern IS NULL OR e.EventName LIKE @Pattern OR CONVERT(nvarchar(10), e.StartDate, 101) LIKE @Pattern OR CONVERT(nvarchar(10), e.EndDate, 101) LIKE @Pattern OR e.Location LIKE @Pattern
               OR CASE WHEN e.IsFundRaising = 1 THEN N'Yes' ELSE N'No' END LIKE @Pattern
               OR (e.IsFundRaising = 1 AND (N'$' + CONVERT(nvarchar(40), CAST(e.TargetAmount AS money), 1)) LIKE @Pattern)
               OR (e.IsFundRaising = 1 AND (N'$' + CONVERT(nvarchar(40), CAST(ISNULL((SELECT ar.RaisedAmount FROM @AllRaised AS ar WHERE ar.EventId = e.EventId), 0) AS money), 1)) LIKE @Pattern)
               OR CAST(ISNULL((SELECT ar.DonorCount FROM @AllRaised AS ar WHERE ar.EventId = e.EventId), 0) AS nvarchar(10)) LIKE @Pattern
               OR CASE WHEN EXISTS (SELECT 1 FROM Donor.EventItem AS a WHERE a.EventId = e.EventId AND a.IsDeleted = 0 AND a.IsActive = 1) THEN N'Yes' END LIKE @Pattern
               OR CONVERT(nvarchar(10), e.CreatedOn, 101) LIKE @Pattern OR CASE CASE WHEN e.StatusId = 2 AND e.EndDate < @Today THEN 3 ELSE e.StatusId END WHEN 1 THEN N'Planning' WHEN 2 THEN N'Active' WHEN 3 THEN N'Completed' WHEN 4 THEN N'Suspended' END LIKE @Pattern
               OR CAST((SELECT COUNT(*) FROM Donor.EventItem AS t WHERE t.EventId = e.EventId AND t.IsDeleted = 0) AS nvarchar(10)) LIKE @Pattern
               OR CAST((SELECT COUNT(*) FROM Donor.EventImage AS m WHERE m.EventId = e.EventId) AS nvarchar(10)) LIKE @Pattern)
          AND (@StatusId IS NULL OR CASE WHEN e.StatusId = 2 AND e.EndDate < @Today THEN 3 ELSE e.StatusId END = @StatusId)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- add image
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF NOT EXISTS (SELECT 1 FROM Donor.Event AS e WITH (UPDLOCK, HOLDLOCK) WHERE e.EventId = @EventId AND e.OrgId = @OrgId AND e.IsDeleted = 0)
                SET @Outcome = 2;
            ELSE
            BEGIN
                SELECT @ImageCount = COUNT(*) FROM Donor.EventImage AS m WITH (UPDLOCK, HOLDLOCK) WHERE m.EventId = @EventId;

                IF @ImageCount >= 5
                    SET @Outcome = 4;
                ELSE
                BEGIN
                    INSERT INTO Donor.EventImage (EventId, FileName, SortOrder, CreatedOn, CreatedBy)
                    SELECT @EventId, @FileName, ISNULL(MAX(m.SortOrder), 0) + 1, @Now, @UserId
                    FROM Donor.EventImage AS m
                    WHERE m.EventId = @EventId;

                    SET @EventImageId = CAST(SCOPE_IDENTITY() AS int);
                    SET @Outcome = 1;
                END
            END

            COMMIT TRANSACTION;
            SELECT @Outcome AS Outcome, @EventId AS EventId, CASE WHEN @Outcome = 1 THEN @EventImageId ELSE 0 END AS EventImageId;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 7   -- delete image
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @Previous = m.FileName
            FROM Donor.EventImage AS m WITH (UPDLOCK, HOLDLOCK)
            INNER JOIN Donor.Event AS e ON e.EventId = m.EventId
            WHERE m.EventImageId = @EventImageId AND m.EventId = @EventId AND e.OrgId = @OrgId AND e.IsDeleted = 0;

            IF @@ROWCOUNT = 0
                SET @Outcome = 2;
            ELSE
            BEGIN
                DELETE FROM Donor.EventImage WHERE EventImageId = @EventImageId;
                SET @Outcome = 1;
            END

            COMMIT TRANSACTION;
            SELECT @Outcome AS Outcome, @EventId AS EventId, CASE WHEN @Outcome = 1 THEN @Previous END AS FileName;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 8   -- image file name (download only)
        SELECT m.FileName
        FROM Donor.EventImage AS m
        INNER JOIN Donor.Event AS e ON e.EventId = m.EventId
        WHERE m.EventImageId = @EventImageId AND m.EventId = @EventId AND e.OrgId = @OrgId AND e.IsDeleted = 0;
    ELSE IF @ActionId = 9   -- event picker
        SELECT e.EventId, e.EventName, CAST(e.StartDate AS datetime) AS StartDate, CAST(e.EndDate AS datetime) AS EndDate,
               CAST(CASE WHEN e.StatusId = 2 AND e.EndDate < @Today THEN 3 ELSE e.StatusId END AS int) AS StatusId, e.IsDeleted
        FROM Donor.Event AS e
        WHERE e.OrgId = @OrgId AND e.IsFundRaising = 1 AND (e.IsDeleted = 0 OR @IncludeDeleted = 1)
        ORDER BY e.EventName, e.EventId;
    ELSE IF @ActionId = 10  -- list date range: the earliest and latest start date of the rows ActionId 5 lists with no filter
        SELECT CAST(MIN(e.StartDate) AS date) AS DateFrom, CAST(MAX(e.StartDate) AS date) AS DateTo
        FROM Donor.Event AS e
        WHERE e.OrgId = @OrgId AND e.IsDeleted = 0;
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END

GO

CREATE OR ALTER PROCEDURE Donor.usp_EventDonor_Manage
    @ActionId       int,
    @UserId         int,
    @OrgId          int           = NULL,
    @RoleId         int           = NULL,
    @EventId        int           = NULL,
    @EventImageId   int           = NULL,
    @StatusId       int           = NULL,
    @Settings       Donor.EventSettingList READONLY,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         varchar(50)   = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Pattern nvarchar(210) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL
                                          ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    DECLARE @Today date = CAST(GETDATE() AS date);
    DECLARE @Outcome int = 1, @SavedCount int = 0, @VisibleOrgId int;
    DECLARE @Orgs TABLE (OrganizationId int NOT NULL PRIMARY KEY);

    -- the organisations whose events a donor sees: home or membership accepted, not deleted, subscribed, with an active licence
    IF @ActionId IN (1, 2, 3) AND ISNULL(@RoleId, 0) <> 2
        INSERT INTO @Orgs (OrganizationId)
        SELECT m.OrganizationId
        FROM Donor.fn_UserOrganization(@UserId) AS m
        INNER JOIN dbo.Organizations AS o ON o.OrganizationId = m.OrganizationId
        WHERE m.IsDeleted = 0 AND m.Isaccepted = 1 AND m.Issubscribed = 1
          AND o.IsDMSAccess = 1 AND (o.DMSStartDate IS NULL OR o.DMSStartDate <= @Today) AND o.DMSEndDate >= @Today;

    -- the event of 2 and 3 when the caller may see it: a donor any shown status but Suspended, an Admin a not-deleted event of his organisation
    IF @ActionId IN (2, 3)
        SELECT @VisibleOrgId = e.OrgId
        FROM Donor.Event AS e
        WHERE e.EventId = @EventId AND e.IsDeleted = 0
          AND ((ISNULL(@RoleId, 0) = 2 AND e.OrgId = @OrgId)
               OR (ISNULL(@RoleId, 0) <> 2 AND e.IsFundRaising = 1 AND e.StatusId <> 4 AND e.OrgId IN (SELECT g.OrganizationId FROM @Orgs AS g)));

    IF @ActionId = 1        -- donor event list
    BEGIN
        -- Raised (the amount a card shows when the organisation shows it) is searched too: read for the events of the caller's organisations, only when a search text is typed.
        CREATE TABLE #CardRaised (EventId int NOT NULL PRIMARY KEY, RaisedAmount decimal(18, 2) NOT NULL);
        IF @Pattern IS NOT NULL
            INSERT INTO #CardRaised (EventId, RaisedAmount)
            SELECT f.EventId, ISNULL(SUM(f.Amount), 0)
            FROM @Orgs AS g
            CROSS APPLY Donor.fn_OrganizationDonation(g.OrganizationId) AS f
            WHERE f.IsOrgDonation = 0
            GROUP BY f.EventId;

        CREATE TABLE #Cards (EventId int NOT NULL PRIMARY KEY, EventName nvarchar(50) NOT NULL, OrganizationName varchar(250) NOT NULL,
                             StartDate date NOT NULL, DisplayStatusId int NOT NULL);

        INSERT INTO #Cards (EventId, EventName, OrganizationName, StartDate, DisplayStatusId)
        SELECT x.EventId, x.EventName, x.OrganizationName, x.StartDate, x.DisplayStatusId
        FROM
        (
            SELECT e.EventId, e.EventName, ISNULL(o.OrganizationName, '') AS OrganizationName, e.StartDate,
                   CASE WHEN e.StatusId = 2 AND e.EndDate < @Today THEN 3 ELSE CAST(e.StatusId AS int) END AS DisplayStatusId
            FROM Donor.Event AS e
            INNER JOIN @Orgs AS g ON g.OrganizationId = e.OrgId
            LEFT JOIN dbo.Organizations AS o ON o.OrganizationId = e.OrgId
            WHERE e.IsFundRaising = 1 AND e.IsDeleted = 0
              AND (@Pattern IS NULL OR e.EventName LIKE @Pattern OR o.OrganizationName LIKE @Pattern OR e.Description LIKE @Pattern OR CASE CASE WHEN e.StatusId = 2 AND e.EndDate < @Today THEN 3 ELSE e.StatusId END WHEN 1 THEN N'Planning' WHEN 2 THEN N'Active' WHEN 3 THEN N'Completed' WHEN 4 THEN N'Suspended' END LIKE @Pattern OR (N'$' + CONVERT(nvarchar(40), CAST(e.TargetAmount AS money), 1)) LIKE @Pattern
                   OR (ISNULL((SELECT MAX(CAST(f.IsShow AS int)) FROM Donor.EventFundRaisingStatus AS f WHERE f.OrgId = e.OrgId AND f.EventId = e.EventId), 1) <> 0 AND (N'$' + CONVERT(nvarchar(40), CAST(ISNULL((SELECT cr.RaisedAmount FROM #CardRaised AS cr WHERE cr.EventId = e.EventId), 0) AS money), 1)) LIKE @Pattern))
        ) AS x
        WHERE (@StatusId IS NULL AND x.DisplayStatusId IN (1, 2)) OR (@StatusId IN (1, 2, 3) AND x.DisplayStatusId = @StatusId);

        CREATE TABLE #Page (RowNo int IDENTITY(1, 1) NOT NULL PRIMARY KEY, EventId int NOT NULL);

        -- INSERT ... SELECT ... ORDER BY numbers the identity in the ORDER BY order, so RowNo keeps the page order.
        INSERT INTO #Page (EventId)
        SELECT c.EventId
        FROM #Cards AS c
        ORDER BY CASE WHEN @SortBy = 'name' AND @SortDescending = 0 THEN c.EventName END ASC,
                 CASE WHEN @SortBy = 'name' AND @SortDescending = 1 THEN c.EventName END DESC,
                 CASE WHEN @SortBy = 'start' AND @SortDescending = 0 THEN c.StartDate END ASC,
                 CASE WHEN @SortBy = 'start' AND @SortDescending = 1 THEN c.StartDate END DESC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('name', 'start') AND @SortDescending = 0 THEN c.OrganizationName END ASC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('name', 'start') AND @SortDescending = 1 THEN c.OrganizationName END DESC,
                 c.StartDate, c.EventId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT e.EventId, e.EventName, e.Description, e.OrgId AS OrganizationId, c.OrganizationName, CAST(e.StartDate AS datetime) AS StartDate,
               CAST(e.EndDate AS datetime) AS EndDate, c.DisplayStatusId AS StatusId, e.TargetAmount AS GoalAmount,
               CASE WHEN ISNULL(fs.IsShow, 1) <> 0 THEN ISNULL(r.RaisedAmount, 0) END AS RaisedAmount,
               CAST(CASE WHEN ISNULL(fs.IsShow, 1) <> 0 THEN 1 ELSE 0 END AS bit) AS IsRaisedShown, e.IsGlobalShare,
               CAST(CASE WHEN wl.WishlistId IS NOT NULL THEN 1 ELSE 0 END AS bit) AS IsInWishlist, ISNULL(wl.WishlistId, 0) AS WishlistId,
               fi.EventImageId AS FirstImageId, ISNULL(ic.ImageCount, 0) AS ImageCount,
               CASE WHEN mm.MMOrganizationId > 0 THEN mm.MMOrganizationId END AS ProviderOrganizationId,
               CASE WHEN ud.MM_UserId > 0 THEN ud.MM_UserId END AS ProviderUserId
        FROM #Page AS p
        INNER JOIN #Cards AS c ON c.EventId = p.EventId
        INNER JOIN Donor.Event AS e ON e.EventId = p.EventId
        LEFT JOIN Donor.EventFundRaisingStatus AS fs ON fs.OrgId = e.OrgId AND fs.EventId = e.EventId
        LEFT JOIN dbo.MattMoneyDetails AS mm ON mm.OrganizationId = e.OrgId
        LEFT JOIN dbo.UserDetails AS ud ON ud.UserId = @UserId
        OUTER APPLY (SELECT TOP (1) m.EventImageId FROM Donor.EventImage AS m WHERE m.EventId = e.EventId ORDER BY m.SortOrder, m.EventImageId) AS fi
        OUTER APPLY (SELECT COUNT(*) AS ImageCount FROM Donor.EventImage AS m WHERE m.EventId = e.EventId) AS ic
        OUTER APPLY (SELECT SUM(f.Amount) AS RaisedAmount
                     FROM Donor.fn_OrganizationDonation(e.OrgId) AS f
                     WHERE f.EventId = e.EventId AND f.IsOrgDonation = 0) AS r
        OUTER APPLY (SELECT MAX(w.WishlistId) AS WishlistId
                     FROM Donor.MyWishlist AS w
                     WHERE ISNULL(@RoleId, 0) <> 2 AND w.DonorId = @UserId AND w.EventId = e.EventId AND (w.IsDeleted = 0 OR w.IsDeleted IS NULL)) AS wl
        ORDER BY p.RowNo
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount FROM #Cards;
    END
    ELSE IF @ActionId = 2   -- event details: the event, then its images
    BEGIN
        SELECT e.EventId, e.EventName, e.Description, e.OrgId AS OrganizationId, ISNULL(o.OrganizationName, '') AS OrganizationName,
               CAST(e.StartDate AS datetime) AS StartDate, e.StartTime, CAST(e.EndDate AS datetime) AS EndDate, e.EndTime, e.Location,
               CASE WHEN e.StatusId = 2 AND e.EndDate < @Today THEN 3 ELSE CAST(e.StatusId AS int) END AS StatusId, e.IsFundRaising,
               e.TargetAmount AS GoalAmount, CASE WHEN ISNULL(fs.IsShow, 1) <> 0 THEN ISNULL(r.RaisedAmount, 0) END AS RaisedAmount,
               CAST(CASE WHEN ISNULL(fs.IsShow, 1) <> 0 THEN 1 ELSE 0 END AS bit) AS IsRaisedShown, ISNULL(r.DonorCount, 0) AS DonorCount,
               e.IsGlobalShare,
               COALESCE(NULLIF(LTRIM(RTRIM(CONCAT(rs.FirstName, ' ', rs.LastName))), ''), NULLIF(LTRIM(RTRIM(CONCAT(gs.FirstName, ' ', gs.LastName))), '')) AS InvitedByName,
               gs.GroupName AS InvitedGroupName,
               CAST(COALESCE(rs.SharedOn, gs.SharedOn) AS datetime) AS InvitedOn,
               CASE WHEN mm.MMOrganizationId > 0 THEN mm.MMOrganizationId END AS ProviderOrganizationId,
               CASE WHEN ud.MM_UserId > 0 THEN ud.MM_UserId END AS ProviderUserId,
               CAST(CASE WHEN wl.WishlistId IS NOT NULL THEN 1 ELSE 0 END AS bit) AS IsInWishlist, ISNULL(wl.WishlistId, 0) AS WishlistId
        FROM Donor.Event AS e
        LEFT JOIN dbo.Organizations AS o ON o.OrganizationId = e.OrgId
        LEFT JOIN Donor.EventFundRaisingStatus AS fs ON fs.OrgId = e.OrgId AND fs.EventId = e.EventId
        LEFT JOIN dbo.MattMoneyDetails AS mm ON mm.OrganizationId = e.OrgId
        LEFT JOIN dbo.UserDetails AS ud ON ud.UserId = @UserId
        OUTER APPLY (SELECT SUM(f.Amount) AS RaisedAmount, COUNT(DISTINCT CASE WHEN f.DonorId > 0 THEN f.DonorId END) AS DonorCount
                     FROM Donor.fn_OrganizationDonation(e.OrgId) AS f
                     WHERE f.EventId = e.EventId AND f.IsOrgDonation = 0) AS r
        OUTER APPLY (SELECT TOP (1) u.FirstName, u.LastName, COALESCE(t.SharedOn, t.HitOn) AS SharedOn
                     FROM Donor.EventShareTreeView AS t
                     INNER JOIN dbo.UserDetails AS u ON u.UserId = t.SharedBy
                     WHERE t.EventId = e.EventId AND t.SharedTo = @UserId
                     ORDER BY t.SharedId) AS rs
        OUTER APPLY (SELECT TOP (1) g.GroupName, u.FirstName, u.LastName, s.SharedOn
                     FROM Donor.EventsSharedViaGroup AS s
                     INNER JOIN Donor.GroupsDetails AS g ON g.GroupId = s.GroupId AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL)
                     INNER JOIN Donor.DonorGroupMembers AS gm ON gm.GroupId = s.GroupId AND gm.DonorId = @UserId AND gm.StatusId = 2
                                                             AND ISNULL(gm.IsGroupMemberExit, 0) = 0 AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL)
                     LEFT JOIN dbo.UserDetails AS u ON u.UserId = s.SharedBy
                     WHERE s.EventId = e.EventId
                     ORDER BY s.SharedOn DESC, s.SharedId DESC) AS gs
        OUTER APPLY (SELECT MAX(w.WishlistId) AS WishlistId
                     FROM Donor.MyWishlist AS w
                     WHERE ISNULL(@RoleId, 0) <> 2 AND w.DonorId = @UserId AND w.EventId = e.EventId AND (w.IsDeleted = 0 OR w.IsDeleted IS NULL)) AS wl
        WHERE e.EventId = @EventId AND @VisibleOrgId IS NOT NULL;

        SELECT m.EventImageId, CAST(m.SortOrder AS int) AS SortOrder
        FROM Donor.EventImage AS m
        WHERE m.EventId = @EventId AND @VisibleOrgId IS NOT NULL
        ORDER BY m.SortOrder, m.EventImageId;
    END
    ELSE IF @ActionId = 3   -- image file name of an event the caller may see
        SELECT m.FileName
        FROM Donor.EventImage AS m
        WHERE m.EventImageId = @EventImageId AND m.EventId = @EventId AND @VisibleOrgId IS NOT NULL;
    ELSE IF @ActionId = 4   -- upcoming events of the Admin's organisation
    BEGIN
        DECLARE @Upcoming TABLE (RowNo int IDENTITY(1, 1) NOT NULL PRIMARY KEY, EventId int NOT NULL);

        -- Raised (a column of the grid) is searched too: read for the organisation's events, only when a search text is typed.
        DECLARE @UpRaised TABLE (EventId int NOT NULL PRIMARY KEY, RaisedAmount decimal(18, 2) NOT NULL);
        IF @Pattern IS NOT NULL
            INSERT INTO @UpRaised (EventId, RaisedAmount)
            SELECT f.EventId, ISNULL(SUM(f.Amount), 0)
            FROM Donor.fn_OrganizationDonation(@OrgId) AS f
            WHERE f.IsOrgDonation = 0
            GROUP BY f.EventId;

        INSERT INTO @Upcoming (EventId)
        SELECT e.EventId
        FROM Donor.Event AS e
        WHERE e.OrgId = @OrgId AND e.IsDeleted = 0 AND e.IsFundRaising = 1 AND e.StartDate > @Today AND e.StatusId IN (1, 2)
          AND (@Pattern IS NULL OR e.EventName LIKE @Pattern OR (N'$' + CONVERT(nvarchar(40), CAST(e.TargetAmount AS money), 1)) LIKE @Pattern OR (N'$' + CONVERT(nvarchar(40), CAST(ISNULL((SELECT ur.RaisedAmount FROM @UpRaised AS ur WHERE ur.EventId = e.EventId), 0) AS money), 1)) LIKE @Pattern OR CONVERT(nvarchar(10), e.StartDate, 101) LIKE @Pattern)
        ORDER BY CASE WHEN @SortBy = 'name' AND @SortDescending = 0 THEN e.EventName END ASC,
                 CASE WHEN @SortBy = 'name' AND @SortDescending = 1 THEN e.EventName END DESC,
                 CASE WHEN ISNULL(@SortBy, '') <> 'name' AND @SortDescending = 1 THEN e.StartDate END DESC,
                 e.StartDate, e.EventId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT e.EventId, e.EventName, CAST(e.StartDate AS datetime) AS StartDate, CAST(e.EndDate AS datetime) AS EndDate, CAST(e.StatusId AS int) AS StatusId,
               e.TargetAmount AS GoalAmount, ISNULL(r.RaisedAmount, 0) AS RaisedAmount
        FROM @Upcoming AS p
        INNER JOIN Donor.Event AS e ON e.EventId = p.EventId
        LEFT JOIN (SELECT f.EventId, SUM(f.Amount) AS RaisedAmount
                   FROM Donor.fn_OrganizationDonation(@OrgId) AS f
                   WHERE f.IsOrgDonation = 0 AND f.EventId IN (SELECT u.EventId FROM @Upcoming AS u)
                   GROUP BY f.EventId) AS r ON r.EventId = e.EventId
        ORDER BY p.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Donor.Event AS e
        WHERE e.OrgId = @OrgId AND e.IsDeleted = 0 AND e.IsFundRaising = 1 AND e.StartDate > @Today AND e.StatusId IN (1, 2)
          AND (@Pattern IS NULL OR e.EventName LIKE @Pattern OR (N'$' + CONVERT(nvarchar(40), CAST(e.TargetAmount AS money), 1)) LIKE @Pattern OR (N'$' + CONVERT(nvarchar(40), CAST(ISNULL((SELECT ur.RaisedAmount FROM @UpRaised AS ur WHERE ur.EventId = e.EventId), 0) AS money), 1)) LIKE @Pattern OR CONVERT(nvarchar(10), e.StartDate, 101) LIKE @Pattern)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 5   -- settings list of the Admin's organisation
    BEGIN
        DECLARE @Settled TABLE (RowNo int IDENTITY(1, 1) NOT NULL PRIMARY KEY, EventId int NOT NULL);

        INSERT INTO @Settled (EventId)
        SELECT e.EventId
        FROM Donor.Event AS e
        WHERE e.OrgId = @OrgId AND e.IsDeleted = 0 AND e.IsFundRaising = 1
          AND (@Pattern IS NULL OR e.EventName LIKE @Pattern OR CONVERT(nvarchar(10), e.StartDate, 101) LIKE @Pattern OR CASE CASE WHEN e.StatusId = 2 AND e.EndDate < @Today THEN 3 ELSE e.StatusId END WHEN 1 THEN N'Planning' WHEN 2 THEN N'Active' WHEN 3 THEN N'Completed' WHEN 4 THEN N'Suspended' END LIKE @Pattern OR CASE WHEN ISNULL((SELECT MAX(CAST(f.IsShow AS int)) FROM Donor.EventFundRaisingStatus AS f WHERE f.OrgId = e.OrgId AND f.EventId = e.EventId), 1) <> 0 THEN N'Show' ELSE N'Hide' END LIKE @Pattern OR CASE WHEN EXISTS (SELECT 1 FROM Donor.EventFundRaisingStatus AS f WHERE f.OrgId = e.OrgId AND f.EventId = e.EventId AND f.IsEventSurvey = 1) THEN N'Event' ELSE N'Default' END LIKE @Pattern)
        ORDER BY CASE WHEN @SortBy = 'start' AND @SortDescending = 0 THEN e.StartDate END ASC,
                 CASE WHEN @SortBy = 'start' AND @SortDescending = 1 THEN e.StartDate END DESC,
                 CASE WHEN ISNULL(@SortBy, '') <> 'start' AND @SortDescending = 1 THEN e.EventName END DESC,
                 e.EventName, e.EventId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT e.EventId, e.EventName, CAST(e.StartDate AS datetime) AS StartDate,
               CASE WHEN e.StatusId = 2 AND e.EndDate < @Today THEN 3 ELSE CAST(e.StatusId AS int) END AS StatusId,
               CAST(CASE WHEN ISNULL(fs.IsShow, 1) <> 0 THEN 1 ELSE 0 END AS bit) AS IsShowRaised,
               CAST(CASE WHEN fs.IsEventSurvey = 1 THEN 1 ELSE 0 END AS bit) AS IsEventSurvey
        FROM @Settled AS p
        INNER JOIN Donor.Event AS e ON e.EventId = p.EventId
        LEFT JOIN Donor.EventFundRaisingStatus AS fs ON fs.OrgId = e.OrgId AND fs.EventId = e.EventId
        ORDER BY p.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM Donor.Event AS e
        WHERE e.OrgId = @OrgId AND e.IsDeleted = 0 AND e.IsFundRaising = 1
          AND (@Pattern IS NULL OR e.EventName LIKE @Pattern OR CONVERT(nvarchar(10), e.StartDate, 101) LIKE @Pattern OR CASE CASE WHEN e.StatusId = 2 AND e.EndDate < @Today THEN 3 ELSE e.StatusId END WHEN 1 THEN N'Planning' WHEN 2 THEN N'Active' WHEN 3 THEN N'Completed' WHEN 4 THEN N'Suspended' END LIKE @Pattern OR CASE WHEN ISNULL((SELECT MAX(CAST(f.IsShow AS int)) FROM Donor.EventFundRaisingStatus AS f WHERE f.OrgId = e.OrgId AND f.EventId = e.EventId), 1) <> 0 THEN N'Show' ELSE N'Hide' END LIKE @Pattern OR CASE WHEN EXISTS (SELECT 1 FROM Donor.EventFundRaisingStatus AS f WHERE f.OrgId = e.OrgId AND f.EventId = e.EventId AND f.IsEventSurvey = 1) THEN N'Event' ELSE N'Default' END LIKE @Pattern)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- save settings (typed list)
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF NOT EXISTS (SELECT 1 FROM @Settings)
               OR EXISTS (SELECT 1 FROM @Settings AS s
                          WHERE NOT EXISTS (SELECT 1 FROM Donor.Event AS e
                                            WHERE e.EventId = s.EventId AND e.OrgId = @OrgId AND e.IsFundRaising = 1 AND e.IsDeleted = 0))
                SET @Outcome = 2;
            ELSE
            BEGIN
                UPDATE f
                SET f.IsShow = CASE WHEN s.IsShowRaised = 1 THEN 1 ELSE 0 END, f.IsEventSurvey = CASE WHEN s.IsEventSurvey = 1 THEN 1 ELSE 0 END
                FROM Donor.EventFundRaisingStatus AS f WITH (UPDLOCK, HOLDLOCK)
                INNER JOIN @Settings AS s ON s.EventId = f.EventId
                WHERE f.OrgId = @OrgId;

                INSERT INTO Donor.EventFundRaisingStatus (OrgId, EventId, IsShow, IsEventSurvey)
                SELECT @OrgId, s.EventId, CASE WHEN s.IsShowRaised = 1 THEN 1 ELSE 0 END, CASE WHEN s.IsEventSurvey = 1 THEN 1 ELSE 0 END
                FROM @Settings AS s
                WHERE NOT EXISTS (SELECT 1 FROM Donor.EventFundRaisingStatus AS f WITH (UPDLOCK, HOLDLOCK) WHERE f.OrgId = @OrgId AND f.EventId = s.EventId);

                SELECT @SavedCount = COUNT(*) FROM @Settings;
                SET @Outcome = 1;
            END

            COMMIT TRANSACTION;
            SELECT @Outcome AS Outcome, @SavedCount AS SavedCount;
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

CREATE OR ALTER PROCEDURE Donor.usp_EventShare_Manage
    @ActionId       int,
    @UserId         int,
    @OrgId          int           = NULL,
    @RoleId         int           = NULL,
    @EventId        int           = NULL,
    @Channel        tinyint       = NULL,
    @Links          Donor.ShareLinkList READONLY,
    @TokenHash      char(64)      = NULL,
    @Groups         Donor.IdList READONLY,
    @GroupId        int           = NULL,
    @Description    varchar(500)  = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         varchar(50)   = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Pattern nvarchar(210) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL
                                          ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    DECLARE @Today date = CAST(GETDATE() AS date);
    DECLARE @Outcome int = 1, @EventOrgId int, @IsGlobal bit, @LinkId int, @Hash binary(32), @SharedBy int, @LinkChannel tinyint, @LinkOn date;
    DECLARE @IsJoined bit = 0, @IsReferred bit = 0, @RefId int, @RefDeleted bit, @RefAccepted int, @HomeOrgId int, @Level int;
    DECLARE @Orgs TABLE (OrganizationId int NOT NULL PRIMARY KEY);

    -- the organisations where a donor may share: home or membership accepted, not deleted, subscribed, with an active licence
    IF @ActionId IN (1, 4, 5) AND ISNULL(@RoleId, 0) <> 2
        INSERT INTO @Orgs (OrganizationId)
        SELECT m.OrganizationId
        FROM Donor.fn_UserOrganization(@UserId) AS m
        INNER JOIN dbo.Organizations AS o ON o.OrganizationId = m.OrganizationId
        WHERE m.IsDeleted = 0 AND m.Isaccepted = 1 AND m.Issubscribed = 1
          AND o.IsDMSAccess = 1 AND (o.DMSStartDate IS NULL OR o.DMSStartDate <= @Today) AND o.DMSEndDate >= @Today;

    IF @ActionId IN (1, 4, 5)
        SELECT @EventOrgId = e.OrgId, @IsGlobal = e.IsGlobalShare
        FROM Donor.Event AS e
        WHERE e.EventId = @EventId AND e.IsDeleted = 0 AND e.IsFundRaising = 1 AND e.StatusId <> 4
          AND ((ISNULL(@RoleId, 0) = 2 AND @ActionId = 1 AND e.OrgId = @OrgId)
               OR (ISNULL(@RoleId, 0) <> 2 AND e.OrgId IN (SELECT g.OrganizationId FROM @Orgs AS g)));

    -- a valid link: the event alive and fund-raising, the licence active, the sharer still a member of the organisation
    IF @ActionId IN (2, 3)
    BEGIN
        SET @Hash = CONVERT(binary(32), @TokenHash, 2);

        SELECT @LinkId = l.ShareLinkId, @EventId = l.EventId, @EventOrgId = l.OrgId, @SharedBy = l.SharedBy, @LinkChannel = l.Channel,
               @LinkOn = CAST(l.CreatedOn AS date)
        FROM Donor.EventShareLink AS l
        INNER JOIN Donor.Event AS e ON e.EventId = l.EventId AND e.OrgId = l.OrgId
        INNER JOIN dbo.Organizations AS o ON o.OrganizationId = l.OrgId
        WHERE l.TokenHash = @Hash
          AND e.IsDeleted = 0 AND e.IsFundRaising = 1 AND e.StatusId <> 4
          AND o.IsDMSAccess = 1 AND (o.DMSStartDate IS NULL OR o.DMSStartDate <= @Today) AND o.DMSEndDate >= @Today
          AND EXISTS (SELECT 1 FROM Donor.fn_UserOrganization(l.SharedBy) AS s WHERE s.OrganizationId = l.OrgId AND s.IsDeleted = 0 AND s.Isaccepted = 1);
    END

    IF @ActionId = 1        -- create links (social, e-mail)
    BEGIN
        IF @EventOrgId IS NULL
            SET @Outcome = 2;
        ELSE IF ISNULL(@RoleId, 0) <> 2 AND @IsGlobal = 0
            SET @Outcome = 3;
        ELSE
            INSERT INTO Donor.EventShareLink (TokenHash, EventId, OrgId, SharedBy, Channel, RecipientEmail, CreatedOn)
            SELECT CONVERT(binary(32), k.TokenHash, 2), @EventId, @EventOrgId, @UserId, @Channel, NULLIF(k.RecipientEmail, ''), SYSDATETIME()
            FROM @Links AS k;

        SELECT @Outcome AS Outcome, ISNULL(@EventId, 0) AS EventId, CASE WHEN @Outcome = 1 THEN (SELECT COUNT(*) FROM @Links) ELSE 0 END AS LinkCount;
    END
    ELSE IF @ActionId = 2   -- resolve (anonymous): the two names only
        SELECT e.EventName, ISNULL(o.OrganizationName, '') AS OrganizationName
        FROM Donor.Event AS e
        INNER JOIN dbo.Organizations AS o ON o.OrganizationId = e.OrgId
        WHERE e.EventId = @EventId AND @LinkId IS NOT NULL;
    ELSE IF @ActionId = 3   -- accept: the referral and the membership
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF @LinkId IS NULL
                SET @Outcome = 2;
            ELSE
            BEGIN
                SELECT @HomeOrgId = u.OrgId FROM dbo.UserDetails AS u WHERE u.UserId = @UserId;

                SELECT TOP (1) @RefId = r.Ref_DonorId, @RefDeleted = CASE WHEN r.IsDeleted = 1 THEN 1 ELSE 0 END, @RefAccepted = ISNULL(r.Isaccepted, 0)
                FROM Donor.Ref_DonorDetails AS r WITH (UPDLOCK, HOLDLOCK)
                WHERE r.DonorId = @UserId AND r.OrgId = @EventOrgId
                ORDER BY CASE WHEN r.IsDeleted = 1 THEN 1 ELSE 0 END, CASE WHEN r.Isaccepted = 1 THEN 0 ELSE 1 END, r.Ref_DonorId;

                IF ISNULL(@HomeOrgId, 0) <> @EventOrgId AND @RefId IS NOT NULL AND @RefDeleted = 1
                    SET @Outcome = 4;
                ELSE
                BEGIN
                    IF ISNULL(@HomeOrgId, 0) <> @EventOrgId AND @RefId IS NULL
                    BEGIN
                        INSERT INTO Donor.Ref_DonorDetails (DonorId, OrgId, InvitedBy, InvitedOn, IsDeleted, Createdby, IsLastInsertedRow, Isaccepted,
                                                            Issubscribed, JoinedOn, DMSRoleId, IsDMSAccess, IsOptionCUser, OptionCUserId, IsDMSRoleChanged)
                        VALUES (@UserId, @EventOrgId, @SharedBy, GETDATE(), 0, @UserId, 0, 1, 1, GETDATE(), 3, 1, 0, 0, 0);
                        SET @IsJoined = 1;
                    END
                    ELSE IF ISNULL(@HomeOrgId, 0) <> @EventOrgId AND @RefAccepted <> 1
                    BEGIN
                        UPDATE Donor.Ref_DonorDetails SET Isaccepted = 1, JoinedOn = GETDATE() WHERE Ref_DonorId = @RefId;
                        SET @IsJoined = 1;
                    END

                    IF @SharedBy <> @UserId
                       AND NOT EXISTS (SELECT 1 FROM Donor.EventShareTreeView AS t WITH (UPDLOCK, HOLDLOCK) WHERE t.EventId = @EventId AND t.SharedTo = @UserId)
                    BEGIN
                        SELECT TOP (1) @Level = t.Level
                        FROM Donor.EventShareTreeView AS t
                        WHERE t.EventId = @EventId AND t.SharedTo = @SharedBy
                        ORDER BY t.SharedId;

                        INSERT INTO Donor.EventShareTreeView (EventId, SharedBy, SharedThrough, SharedTo, SharedOn, HitOn, Level)
                        VALUES (@EventId, @SharedBy, @LinkChannel, @UserId, @LinkOn, @Today, ISNULL(@Level + 1, 2));
                        SET @IsReferred = 1;
                    END
                END
            END

            COMMIT TRANSACTION;
            SELECT @Outcome AS Outcome, CASE WHEN @Outcome IN (1, 4) THEN @EventId ELSE 0 END AS EventId, @IsJoined AS IsJoined, @IsReferred AS IsReferred;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 4   -- group picker: the event, then the caller's joined groups of its organisation without the event
    BEGIN
        SELECT e.EventId, e.EventName FROM Donor.Event AS e WHERE e.EventId = @EventId AND @EventOrgId IS NOT NULL;

        SELECT g.GroupId, g.GroupName, CAST(ISNULL(g.IsFamilyGroup, 0) AS bit) AS IsFamilyGroup
        FROM Donor.DonorGroupMembers AS gm
        INNER JOIN Donor.GroupsDetails AS g ON g.GroupId = gm.GroupId
        WHERE @EventOrgId IS NOT NULL AND gm.DonorId = @UserId AND gm.StatusId = 2 AND ISNULL(gm.IsGroupMemberExit, 0) = 0
          AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL) AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL) AND (g.IsOptionCGroup = 0 OR g.IsOptionCGroup IS NULL)
          AND g.OrgId = @EventOrgId
          AND NOT EXISTS (SELECT 1 FROM Donor.EventsSharedViaGroup AS s WHERE s.EventId = @EventId AND s.GroupId = g.GroupId)
        ORDER BY CASE WHEN g.IsFamilyGroup = 1 THEN 0 ELSE 1 END, g.GroupName, g.GroupId;
    END
    ELSE IF @ActionId = 5   -- share to groups
    BEGIN
        DECLARE @Chosen TABLE (GroupId int NOT NULL PRIMARY KEY, GroupName varchar(100) NOT NULL, IsShared bit NOT NULL DEFAULT 0);

        BEGIN TRY
            BEGIN TRANSACTION;

            INSERT INTO @Chosen (GroupId, GroupName)
            SELECT DISTINCT g.GroupId, g.GroupName
            FROM @Groups AS c
            INNER JOIN Donor.GroupsDetails AS g ON g.GroupId = c.Id
            INNER JOIN Donor.DonorGroupMembers AS gm ON gm.GroupId = g.GroupId
            WHERE gm.DonorId = @UserId AND gm.StatusId = 2 AND ISNULL(gm.IsGroupMemberExit, 0) = 0 AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL)
              AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL) AND (g.IsOptionCGroup = 0 OR g.IsOptionCGroup IS NULL) AND g.OrgId = @EventOrgId;

            IF @EventOrgId IS NULL OR NOT EXISTS (SELECT 1 FROM @Groups)
               OR (SELECT COUNT(*) FROM @Chosen) <> (SELECT COUNT(DISTINCT c.Id) FROM @Groups AS c)
                SET @Outcome = 2;
            ELSE
            BEGIN
                UPDATE c SET c.IsShared = 1
                FROM @Chosen AS c
                WHERE NOT EXISTS (SELECT 1 FROM Donor.EventsSharedViaGroup AS s WITH (UPDLOCK, HOLDLOCK) WHERE s.EventId = @EventId AND s.GroupId = c.GroupId);

                INSERT INTO Donor.EventsSharedViaGroup (EventId, GroupId, SharedBy, Description, SharedOn)
                SELECT @EventId, c.GroupId, @UserId, NULLIF(LTRIM(RTRIM(@Description)), ''), GETDATE()
                FROM @Chosen AS c
                WHERE c.IsShared = 1;
            END

            COMMIT TRANSACTION;
            SELECT @Outcome AS Outcome;
            SELECT c.GroupId, c.GroupName, c.IsShared FROM @Chosen AS c WHERE @Outcome = 1 ORDER BY c.GroupName, c.GroupId;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 6   -- shared events of the caller's joined, subscribed groups
    BEGIN
        CREATE TABLE #Shared (SharedId int NOT NULL PRIMARY KEY, GroupId int NOT NULL, GroupName varchar(100) NOT NULL, EventId int NOT NULL,
                              EventName nvarchar(50) NOT NULL, SharedOn datetime NULL);

        INSERT INTO #Shared (SharedId, GroupId, GroupName, EventId, EventName, SharedOn)
        SELECT s.SharedId, g.GroupId, g.GroupName, e.EventId, e.EventName, s.SharedOn
        FROM Donor.DonorGroupMembers AS gm
        INNER JOIN Donor.GroupsDetails AS g ON g.GroupId = gm.GroupId
        INNER JOIN Donor.EventsSharedViaGroup AS s ON s.GroupId = g.GroupId
        INNER JOIN Donor.Event AS e ON e.EventId = s.EventId
        LEFT JOIN dbo.UserDetails AS sb ON sb.UserId = s.SharedBy
        WHERE gm.DonorId = @UserId AND gm.StatusId = 2 AND ISNULL(gm.IsGroupMemberExit, 0) = 0 AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL)
          AND ISNULL(gm.Issubscribed, 1) = 1 AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL)
          AND e.IsDeleted = 0 AND e.IsFundRaising = 1
          AND (@GroupId IS NULL OR g.GroupId = @GroupId)
          AND (@Pattern IS NULL OR g.GroupName LIKE @Pattern OR CASE WHEN ISNULL(g.IsFamilyGroup, 0) = 1 THEN N'Family Group' ELSE N'Friends Group' END LIKE @Pattern
               OR e.EventName LIKE @Pattern OR e.Description LIKE @Pattern OR NULLIF(LTRIM(RTRIM(CONCAT(sb.FirstName, N' ', sb.LastName))), N'') LIKE @Pattern OR CONVERT(nvarchar(10), s.SharedOn, 101) LIKE @Pattern);

        CREATE TABLE #Page (RowNo int IDENTITY(1, 1) NOT NULL PRIMARY KEY, SharedId int NOT NULL);

        INSERT INTO #Page (SharedId)
        SELECT x.SharedId
        FROM #Shared AS x
        ORDER BY CASE WHEN @SortBy = 'event' AND @SortDescending = 0 THEN x.EventName END ASC,
                 CASE WHEN @SortBy = 'event' AND @SortDescending = 1 THEN x.EventName END DESC,
                 CASE WHEN @SortBy = 'group' AND @SortDescending = 0 THEN x.GroupName END ASC,
                 CASE WHEN @SortBy = 'group' AND @SortDescending = 1 THEN x.GroupName END DESC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('event', 'group') AND @SortDescending = 0 THEN x.SharedOn END DESC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('event', 'group') AND @SortDescending = 1 THEN x.SharedOn END ASC,
                 x.SharedId DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT x.GroupId, x.GroupName, CAST(ISNULL(g.IsFamilyGroup, 0) AS bit) AS IsFamilyGroup, x.EventId, x.EventName, e.Description,
               NULLIF(LTRIM(RTRIM(CONCAT(u.FirstName, ' ', u.LastName))), '') AS SharedByName, x.SharedOn, s.Description AS ShareDescription
        FROM #Page AS p
        INNER JOIN #Shared AS x ON x.SharedId = p.SharedId
        INNER JOIN Donor.EventsSharedViaGroup AS s ON s.SharedId = x.SharedId
        INNER JOIN Donor.GroupsDetails AS g ON g.GroupId = x.GroupId
        INNER JOIN Donor.Event AS e ON e.EventId = x.EventId
        LEFT JOIN dbo.UserDetails AS u ON u.UserId = s.SharedBy
        ORDER BY p.RowNo;

        SELECT COUNT(1) AS TotalCount FROM #Shared;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END

GO

GO

-- ============================================================
-- Script: 056_Donor_Category_SearchAllColumns.sql
-- ============================================================
GO
-- Donor.usp_Category_Manage (text of 014) version 2: the Donation Categories grid (ActionId 5) matches the typed text anywhere in the Category Name, in any case, not only at its start (owner request, same approach as
-- ../2.Script/168). The grid shows the name only, so that is the one column searched. The wildcards of the typed text are escaped. The page and the TotalCount use the same predicate.
-- Nothing else changes: same parameters, result sets, sorting, paging and every other ActionId as in 014.
-- Cost: contains-match is not SARGable; the list is limited to the organisation's own categories and the global ones (OrgId IN (@OrgId, @GlobalOrgId)), a few dozen rows.
-- Depends on: 014_Donor_Category.sql. Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_ed.

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Donor.usp_Category_Manage
    @ActionId       int,
    @OrgId          int,
    @UserId         int,
    @CategoryId     int          = NULL,
    @CategoryName   varchar(100) = NULL,
    @IncludeDeleted bit          = 0,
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

    DECLARE @Outcome int;
    DECLARE @GlobalOrgId int = -1;

    IF @ActionId IN (1, 2)   -- create, update
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF @ActionId = 2 AND NOT EXISTS (SELECT 1 FROM Donor.OrgDonationPurposeCategory AS c WITH (UPDLOCK, HOLDLOCK)
                                             WHERE c.CategoryId = @CategoryId AND c.OrgId = @OrgId AND (c.IsDeleted = 0 OR c.IsDeleted IS NULL))
                SET @Outcome = 2;
            ELSE IF EXISTS (SELECT 1 FROM Donor.OrgDonationPurposeCategory AS c WITH (UPDLOCK, HOLDLOCK)
                            WHERE c.OrgId IN (@OrgId, @GlobalOrgId) AND (c.IsDeleted = 0 OR c.IsDeleted IS NULL) AND c.CategoryName = @CategoryName
                              AND (@ActionId = 1 OR c.CategoryId <> @CategoryId))
                SET @Outcome = 3;
            ELSE IF @ActionId = 1
            BEGIN
                INSERT INTO Donor.OrgDonationPurposeCategory (CategoryName, OrgId, IsDeleted, CreatedOn)
                VALUES (@CategoryName, @OrgId, 0, GETDATE());

                SET @CategoryId = CAST(SCOPE_IDENTITY() AS int);
                SET @Outcome = 1;
            END
            ELSE
            BEGIN
                UPDATE Donor.OrgDonationPurposeCategory SET CategoryName = @CategoryName, LastUpdatedOn = GETDATE() WHERE CategoryId = @CategoryId;
                SET @Outcome = 1;
            END

            COMMIT TRANSACTION;
            SELECT @Outcome AS Outcome, CASE WHEN @Outcome = 1 THEN @CategoryId ELSE 0 END AS CategoryId;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- delete (soft, own row only)
    BEGIN
        UPDATE Donor.OrgDonationPurposeCategory
        SET IsDeleted = 1, LastUpdatedOn = GETDATE()
        WHERE CategoryId = @CategoryId AND OrgId = @OrgId AND (IsDeleted = 0 OR IsDeleted IS NULL);

        SELECT CASE WHEN @@ROWCOUNT = 1 THEN 1 ELSE 2 END AS Outcome, @CategoryId AS CategoryId;
    END
    ELSE IF @ActionId = 4   -- get
        SELECT c.CategoryId, c.CategoryName, CAST(ISNULL(c.IsDeleted, 0) AS bit) AS IsDeleted,
               CAST(CASE WHEN c.OrgId = @GlobalOrgId THEN 1 ELSE 0 END AS bit) AS IsGlobal
        FROM Donor.OrgDonationPurposeCategory AS c
        WHERE c.CategoryId = @CategoryId AND c.OrgId IN (@OrgId, @GlobalOrgId) AND (c.IsDeleted = 0 OR c.IsDeleted IS NULL);
    ELSE IF @ActionId = 5   -- list: one page, then the total count
    BEGIN
        SELECT c.CategoryId, c.CategoryName, CAST(ISNULL(c.IsDeleted, 0) AS bit) AS IsDeleted,
               CAST(CASE WHEN c.OrgId = @GlobalOrgId THEN 1 ELSE 0 END AS bit) AS IsGlobal
        FROM Donor.OrgDonationPurposeCategory AS c
        WHERE c.OrgId IN (@OrgId, @GlobalOrgId)
          AND (@IncludeDeleted = 1 OR c.IsDeleted = 0 OR c.IsDeleted IS NULL)
          AND (@Pattern IS NULL OR c.CategoryName LIKE @Pattern)
        ORDER BY CASE WHEN @SortDescending = 0 THEN c.CategoryName END ASC,
                 CASE WHEN @SortDescending = 1 THEN c.CategoryName END DESC,
                 c.CategoryId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Donor.OrgDonationPurposeCategory AS c
        WHERE c.OrgId IN (@OrgId, @GlobalOrgId)
          AND (@IncludeDeleted = 1 OR c.IsDeleted = 0 OR c.IsDeleted IS NULL)
          AND (@Pattern IS NULL OR c.CategoryName LIKE @Pattern)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- picker
        SELECT c.CategoryId, c.CategoryName, CAST(CASE WHEN c.OrgId = @GlobalOrgId THEN 1 ELSE 0 END AS bit) AS IsGlobal
        FROM Donor.OrgDonationPurposeCategory AS c
        WHERE c.OrgId IN (@OrgId, @GlobalOrgId) AND (c.IsDeleted = 0 OR c.IsDeleted IS NULL)
        ORDER BY c.CategoryName, c.CategoryId;
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END

GO

GO

-- ============================================================
-- Script: 057_Donor_Giving_SearchAllColumns.sql
-- ============================================================
GO
-- Donor.usp_Giving_Manage (text of 021) and Donor.usp_Wishlist_Manage (text of 023) version 2: the My Giving (Single and Recurring), Failed Donations and My Wishlist lists are searched on every column they show,
-- not only the start of the event or organisation name (owner request, same approach as ../2.Script/168).
-- usp_Giving_Manage ActionId 6 (single giving): Event Name (or Organization), Organization Name, Group Name (the group view), Donation Type, Donation Date, Donation Category, In Kind (Yes / No), Gift Type,
-- Check Number, No Of Gifts, Status and Amount ($1,234.50). ActionId 7 (recurring): Event Name (or Organization), Group Name (the group view), Donation Frequency text, Start Date, End Date, Next Instalment (active list),
-- Stopped On and Comments (stopped list), Paid Instalments (n / m) and Amount. ActionId 8 (Failed Donations): Event Name (or Organization), Donation Category, Reference Id, Failed Reason,
-- Failed Date (online) or Check Date, Check Number, Reason (cheques) and Amount.
-- usp_Wishlist_Manage ActionId 3 (My Wishlist): Event Name, Organization Name, Description (the organisation as Name (Id)), the Goal and the Raised amount (read from Donor.fn_OrganizationDonation per listed event).
-- The wildcards of the typed text are escaped. The page and the TotalCount use the same predicate (the recurring count query gets the group join it needs). Nothing else changes: same parameters, result sets,
-- sorting, paging and every other ActionId as in 021 and 023.
-- Cost: contains-match is not SARGable. Every list is scoped to the signed-in donor (or his groups) first, so the scan is bounded by one donor's own donations (tens to a few thousand rows). Check the plan on realistic volume.
-- Depends on: 021_Donor_GivingManage.sql, 023_Donor_Wishlist.sql. Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_ed.

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Donor.usp_Giving_Manage
    @ActionId          int,
    @UserId            int,
    @EventId           int            = NULL,
    @OrganizationId    int            = NULL,
    @CategoryId        int            = NULL,
    @DonorTypeId       int            = 1,
    @GroupId           int            = NULL,
    @Amount            decimal(18, 2) = NULL,
    @DonationFrequency tinyint        = 1,
    @TransactionOn     date           = NULL,
    @EffectiveFrom     date           = NULL,
    @AuthorizedUntil   date           = NULL,
    @RecurringDays     char(7)        = NULL,
    @RecurringDate     tinyint        = NULL,
    @PrayerIntention   varchar(200)   = NULL,
    @ScheduleId        int            = NULL,
    @DonationId        int            = NULL,
    @StopOn            date           = NULL,
    @Comments          varchar(200)   = NULL,
    @IsOnline          bit            = NULL,
    @DonationTypeId    int            = NULL,
    @StatusGroupId     int            = NULL,
    @IsActive          bit            = NULL,
    @ListKind          int            = NULL,
    @PageNumber        int            = 1,
    @PageSize          int            = 10,
    @Search            varchar(100)   = NULL,
    @SortBy            varchar(50)    = NULL,
    @SortDescending    bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Pattern nvarchar(210) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL
                                          ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    -- @ScheduleId and @DonationId name the record of ActionIds 2, 3 and 5; ActionId 1 uses the same names for what it creates, starting at 0 (020).
    DECLARE @EditScheduleId int = @ScheduleId, @EditDonationId int = @DonationId;
    SET @ScheduleId = 0;
    SET @DonationId = 0;

    DECLARE @Today date = CAST(GETDATE() AS date), @Now datetime = GETDATE();
    DECLARE @Outcome int = 1, @TargetOrg int, @IsOrgDonation bit = CASE WHEN ISNULL(@EventId, 0) > 0 THEN 0 ELSE 1 END;
    DECLARE @Count int = 0, @DonatedBy int;
    DECLARE @Instalments TABLE (InstalmentOn date NOT NULL PRIMARY KEY);
    DECLARE @Created TABLE (DonationId int NOT NULL PRIMARY KEY);
    DECLARE @PledgeId int, @PledgeSchedule int, @SchedId int, @Stopped bit = 0, @Frequency int, @IsPledge bit = 0, @PledgeOpen bit = 0,
            @Found bit = 0, @RecordEventId int, @RecordOrg int;

    -- The organisation given to: the organisation of a fund-raising, not-deleted event of the caller's organisations, or one of his organisations.
    IF @ActionId IN (1, 4)
    BEGIN
        IF @IsOrgDonation = 0
            SELECT @TargetOrg = e.OrgId
            FROM Donor.Event AS e
            WHERE e.EventId = @EventId AND e.IsFundRaising = 1 AND e.IsDeleted = 0
              AND e.OrgId IN (SELECT m.OrganizationId FROM Donor.fn_UserOrganization(@UserId) AS m WHERE m.IsDeleted = 0 AND m.Isaccepted = 1);
        ELSE
            SELECT @TargetOrg = m.OrganizationId
            FROM Donor.fn_UserOrganization(@UserId) AS m
            WHERE m.OrganizationId = @OrganizationId AND m.IsDeleted = 0 AND m.Isaccepted = 1;
    END

    -- The record of 2, 3 and 5: a money pledge of the caller named by its donation (with its own schedule, if any), or a schedule of the caller.
    IF @ActionId IN (2, 3, 5)
    BEGIN
        IF ISNULL(@EditDonationId, 0) > 0
        BEGIN
            SELECT @PledgeId = d.DonationId, @PledgeSchedule = d.RecurringTransactionId, @RecordEventId = d.EventId
            FROM Donor.Donations AS d
            WHERE d.DonationId = @EditDonationId AND d.DonorId = @UserId AND d.DonationFequency = 2 AND d.FuzeId IS NULL
              AND ISNULL(d.IsDeleted, 0) = 0 AND d.PaymentStatusId <> 3;

            SET @EditScheduleId = @PledgeSchedule;
        END

        IF ISNULL(@EditScheduleId, 0) > 0
            SELECT @SchedId = s.RecurringTransactionId, @Stopped = s.IsRecurringstopped, @RecordEventId = s.EventId,
                   @Frequency = COALESCE(s.DonationFrequency, (SELECT MAX(d.DonationFequency) FROM Donor.Donations AS d
                                                               WHERE d.RecurringTransactionId = s.RecurringTransactionId AND ISNULL(d.IsDeleted, 0) = 0))
            FROM dbo.RecurringTransactions AS s
            WHERE s.RecurringTransactionId = @EditScheduleId AND s.IsDeleted = 0
              AND (s.DonorId = @UserId
                   OR (s.DonorId IS NULL
                       AND EXISTS (SELECT 1 FROM Donor.Donations AS d WHERE d.RecurringTransactionId = s.RecurringTransactionId AND d.DonorId = @UserId)
                       AND NOT EXISTS (SELECT 1 FROM Donor.Donations AS d WHERE d.RecurringTransactionId = s.RecurringTransactionId AND d.DonorId <> @UserId)));

        IF ISNULL(@EditDonationId, 0) > 0
            SET @Found = CASE WHEN @PledgeId IS NULL THEN 0 ELSE 1 END;
        ELSE
            SET @Found = CASE WHEN @SchedId IS NULL THEN 0 ELSE 1 END;

        SET @IsPledge = CASE WHEN ISNULL(@EditDonationId, 0) > 0 OR ISNULL(@Frequency, 0) = 2 THEN 1 ELSE 0 END;

        -- a money pledge opened from its schedule (My Giving): its open instalment
        IF @Found = 1 AND @PledgeId IS NULL AND @IsPledge = 1
            SELECT TOP (1) @PledgeId = d.DonationId
            FROM Donor.Donations AS d
            WHERE d.RecurringTransactionId = @SchedId AND d.DonorId = @UserId AND d.PaymentStatusId = 7 AND d.ProviderReference IS NULL
              AND d.FuzeId IS NULL AND d.ACHTransactionRefId IS NULL AND ISNULL(d.IsDeleted, 0) = 0
            ORDER BY d.TransactionOn DESC, d.DonationId DESC;

        SET @PledgeOpen = CASE WHEN EXISTS (SELECT 1 FROM Donor.Donations AS d
                                            WHERE d.DonationId = @PledgeId AND d.PaymentStatusId = 7 AND d.ProviderReference IS NULL AND d.FuzeId IS NULL
                                              AND d.ACHTransactionRefId IS NULL AND ISNULL(d.IsDeleted, 0) = 0) THEN 1 ELSE 0 END;

        IF @Found = 1
        BEGIN
            SET @RecordOrg = COALESCE((SELECT e.OrgId FROM Donor.Event AS e WHERE e.EventId = @RecordEventId AND @RecordEventId > 0),
                                      (SELECT d.DonateToOrgId FROM Donor.Donations AS d WHERE d.DonationId = @PledgeId),
                                      (SELECT TOP (1) d.DonateToOrgId FROM Donor.Donations AS d
                                       WHERE d.RecurringTransactionId = @SchedId AND d.DonateToOrgId IS NOT NULL ORDER BY d.DonationId DESC));
            SET @EventId = ISNULL(@RecordEventId, 0);
            SET @IsOrgDonation = CASE WHEN ISNULL(@RecordEventId, 0) > 0 THEN 0 ELSE 1 END;
            SET @TargetOrg = @RecordOrg;
        END
    END

    IF @ActionId = 1        -- create a one-time donation or a schedule with its instalments
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF @TargetOrg IS NULL
                SET @Outcome = 2;
            ELSE IF @DonorTypeId = 2
               AND NOT EXISTS (SELECT 1
                               FROM Donor.DonorGroupMembers AS gm
                               INNER JOIN Donor.GroupsDetails AS g ON g.GroupId = gm.GroupId
                               WHERE gm.GroupId = @GroupId AND gm.DonorId = @UserId AND gm.StatusId = 2 AND ISNULL(gm.IsGroupMemberExit, 0) = 0
                                 AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL) AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL)
                                 AND (g.IsOptionCGroup = 0 OR g.IsOptionCGroup IS NULL))
                SET @Outcome = 2;
            ELSE IF @DonorTypeId NOT IN (1, 2) OR @DonationFrequency NOT BETWEEN 1 AND 5
                SET @Outcome = 5;
            ELSE IF @IsOrgDonation = 1
                    AND (@DonationFrequency <> 1
                         OR NOT EXISTS (SELECT 1 FROM Donor.OrgDonationPurposeCategory AS c
                                        WHERE c.CategoryId = @CategoryId AND c.OrgId IN (@TargetOrg, -1) AND ISNULL(c.IsDeleted, 0) = 0))
                SET @Outcome = 5;

            IF @Outcome = 1 AND @DonationFrequency > 1
            BEGIN
                INSERT INTO @Instalments (InstalmentOn)
                SELECT DISTINCT f.InstalmentOn
                FROM Donor.fn_InstalmentDates(@DonationFrequency, @EffectiveFrom, @AuthorizedUntil, @TransactionOn, @RecurringDays, @RecurringDate) AS f
                WHERE f.InstalmentOn >= @Today;

                IF NOT EXISTS (SELECT 1 FROM @Instalments)
                    SET @Outcome = 5;
            END

            IF @Outcome = 1
            BEGIN
                SET @DonatedBy = CASE WHEN @DonorTypeId = 2 THEN @GroupId ELSE @UserId END;

                IF @DonationFrequency = 1
                BEGIN
                    INSERT INTO Donor.Donations (EventId, DonorId, DonorTypeId, DonatedBy, DonationFequency, Amount, TransactionOn, PaymentStatusId,
                                                 IsAutoPayment, IsAutowithdrawalComplete, DonateToOrgId, OrgDonationCategoryId, IsRecurringstopped,
                                                 IsTransactionCompleted, IsDeleted)
                    VALUES (CASE WHEN @IsOrgDonation = 1 THEN 0 ELSE @EventId END, @UserId, @DonorTypeId, @DonatedBy, 1, @Amount, @Now, 7,
                            0, 0, @TargetOrg, CASE WHEN @IsOrgDonation = 1 THEN @CategoryId END, 0, 0, 0);

                    SET @DonationId = CAST(SCOPE_IDENTITY() AS int);
                    SET @Count = 1;
                END
                ELSE
                BEGIN
                    INSERT INTO dbo.RecurringTransactions (EventId, Amount, EffectiveFrom, AuthorizedUntil, RecurringDate, IsRecurringstopped, IsDeleted,
                                                           RecurringMonth, RecurringDays, DonorId, DonationFrequency)
                    VALUES (@EventId, @Amount,
                            CASE WHEN @DonationFrequency = 2 THEN @TransactionOn ELSE @EffectiveFrom END,
                            CASE WHEN @DonationFrequency = 2 THEN @TransactionOn ELSE @AuthorizedUntil END,
                            CASE WHEN @DonationFrequency IN (4, 5) THEN @RecurringDate END, 0, 0,
                            CASE WHEN @DonationFrequency = 5 THEN MONTH(@EffectiveFrom) END,
                            CASE WHEN @DonationFrequency = 3 THEN @RecurringDays END, @UserId, @DonationFrequency);

                    SET @ScheduleId = CAST(SCOPE_IDENTITY() AS int);

                    INSERT INTO Donor.Donations (EventId, DonorId, DonorTypeId, DonatedBy, DonationFequency, Amount, TransactionOn, PaymentStatusId,
                                                 RecurringTransactionId, IsAutoPayment, IsAutowithdrawalComplete, DonateToOrgId, OrgDonationCategoryId,
                                                 IsRecurringstopped, IsTransactionCompleted, IsDeleted)
                    OUTPUT inserted.DonationId INTO @Created (DonationId)
                    SELECT @EventId, @UserId, @DonorTypeId, @DonatedBy, @DonationFrequency, @Amount, CAST(i.InstalmentOn AS datetime), 7,
                           @ScheduleId, 1, 0, @TargetOrg, NULL, 0, 0, 0
                    FROM @Instalments AS i
                    ORDER BY i.InstalmentOn;

                    SET @Count = @@ROWCOUNT;
                    SELECT @DonationId = MIN(c.DonationId) FROM @Created AS c;
                END

                IF NULLIF(LTRIM(RTRIM(@PrayerIntention)), '') IS NOT NULL
                    INSERT INTO Donor.Prayers (RecurringTransactionId, PrayerIntention, PostedOn, EventId, DonorId, DonationId, ScheduleId)
                    VALUES (NULL, LTRIM(RTRIM(@PrayerIntention)), @Now, CASE WHEN @IsOrgDonation = 1 THEN 0 ELSE @EventId END, @UserId,
                            CASE WHEN @DonationFrequency = 1 THEN @DonationId END, NULLIF(@ScheduleId, 0));
            END

            COMMIT TRANSACTION;
            SELECT @Outcome AS Outcome, @DonationId AS DonationId, @ScheduleId AS ScheduleId, @Count AS InstalmentCount, ISNULL(@TargetOrg, 0) AS OrganizationId;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId IN (2, 3)   -- 2 update a schedule or a money pledge in place; 3 stop a schedule
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            -- the state is read again under a lock, so two changes of the same schedule or pledge cannot interleave
            IF @SchedId IS NOT NULL
                SELECT @Stopped = s.IsRecurringstopped FROM dbo.RecurringTransactions AS s WITH (UPDLOCK, HOLDLOCK) WHERE s.RecurringTransactionId = @SchedId;

            IF @PledgeId IS NOT NULL
                SELECT @PledgeOpen = CASE WHEN d.PaymentStatusId = 7 AND d.ProviderReference IS NULL AND d.FuzeId IS NULL AND d.ACHTransactionRefId IS NULL
                                               AND ISNULL(d.IsDeleted, 0) = 0 THEN 1 ELSE 0 END
                FROM Donor.Donations AS d WITH (UPDLOCK, HOLDLOCK)
                WHERE d.DonationId = @PledgeId;

            IF @Found = 0 OR (@ActionId = 3 AND @SchedId IS NULL)
                SET @Outcome = 2;
            ELSE IF @Stopped = 1 OR (@ActionId = 2 AND @IsPledge = 1 AND @PledgeOpen = 0)
                SET @Outcome = 3;
            ELSE IF @ActionId = 3 AND (@StopOn IS NULL OR @StopOn < @Today)
                SET @Outcome = 5;
            ELSE IF @ActionId = 2 AND @DonorTypeId = 2
               AND NOT EXISTS (SELECT 1
                               FROM Donor.DonorGroupMembers AS gm
                               INNER JOIN Donor.GroupsDetails AS g ON g.GroupId = gm.GroupId
                               WHERE gm.GroupId = @GroupId AND gm.DonorId = @UserId AND gm.StatusId = 2 AND ISNULL(gm.IsGroupMemberExit, 0) = 0
                                 AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL) AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL)
                                 AND (g.IsOptionCGroup = 0 OR g.IsOptionCGroup IS NULL))
                SET @Outcome = 2;
            ELSE IF @ActionId = 2
                    AND (@DonorTypeId NOT IN (1, 2) OR @DonationFrequency NOT BETWEEN 1 AND 5 OR (@DonationFrequency = 1 AND @IsPledge = 0)
                         OR (@DonationFrequency = 2 AND (@TransactionOn IS NULL OR @TransactionOn < @Today)))
                SET @Outcome = 5;

            IF @Outcome = 1 AND @ActionId = 3
            BEGIN
                UPDATE dbo.RecurringTransactions
                SET IsRecurringstopped = 1, RecurringStoppedOn = CAST(@StopOn AS datetime), RecurringStopedPurpose = NULLIF(LTRIM(RTRIM(@Comments)), '')
                WHERE RecurringTransactionId = @SchedId;

                UPDATE Donor.Donations
                SET PaymentStatusId = 4, IsRecurringstopped = 1
                WHERE RecurringTransactionId = @SchedId AND PaymentStatusId = 7 AND ProviderReference IS NULL AND FuzeId IS NULL AND ACHTransactionRefId IS NULL
                  AND ISNULL(IsDeleted, 0) = 0 AND TransactionOn >= CAST(@StopOn AS datetime);

                SET @Count = @@ROWCOUNT;
                SET @ScheduleId = @SchedId;
            END

            IF @Outcome = 1 AND @ActionId = 2
            BEGIN
                SET @DonatedBy = CASE WHEN @DonorTypeId = 2 THEN @GroupId ELSE @UserId END;

                IF @DonationFrequency = 1   -- a money pledge paid now: the pledge row becomes a one-time donation in place
                BEGIN
                    UPDATE Donor.Donations
                    SET DonationFequency = 1, Amount = @Amount, TransactionOn = @Now, DonorTypeId = @DonorTypeId, DonatedBy = @DonatedBy, IsAutoPayment = 0,
                        RecurringTransactionId = NULL
                    WHERE DonationId = @PledgeId;

                    IF @SchedId IS NOT NULL
                    BEGIN
                        DELETE FROM Donor.Donations
                        WHERE RecurringTransactionId = @SchedId AND PaymentStatusId = 7 AND ProviderReference IS NULL AND FuzeId IS NULL
                          AND ACHTransactionRefId IS NULL AND ISNULL(IsDeleted, 0) = 0;

                        UPDATE dbo.RecurringTransactions
                        SET IsDeleted = 1
                        WHERE RecurringTransactionId = @SchedId
                          AND NOT EXISTS (SELECT 1 FROM Donor.Donations AS d WHERE d.RecurringTransactionId = @SchedId);
                    END

                    SET @DonationId = @PledgeId;
                    SET @Count = 1;
                END
                ELSE IF @DonationFrequency = 2 AND @IsPledge = 1   -- a money pledge moved to its new date in place
                BEGIN
                    UPDATE Donor.Donations
                    SET Amount = @Amount, TransactionOn = CAST(@TransactionOn AS datetime), DonorTypeId = @DonorTypeId, DonatedBy = @DonatedBy
                    WHERE DonationId = @PledgeId;

                    IF @SchedId IS NOT NULL
                    BEGIN
                        DELETE FROM Donor.Donations
                        WHERE RecurringTransactionId = @SchedId AND DonationId <> @PledgeId AND PaymentStatusId = 7 AND ProviderReference IS NULL
                          AND FuzeId IS NULL AND ACHTransactionRefId IS NULL AND ISNULL(IsDeleted, 0) = 0;

                        UPDATE dbo.RecurringTransactions
                        SET Amount = @Amount, EffectiveFrom = CAST(@TransactionOn AS datetime), AuthorizedUntil = CAST(@TransactionOn AS datetime),
                            RecurringDate = NULL, RecurringMonth = NULL, RecurringDays = NULL, DonationFrequency = 2, DonorId = @UserId
                        WHERE RecurringTransactionId = @SchedId;
                    END

                    SET @DonationId = @PledgeId;
                    SET @ScheduleId = ISNULL(@SchedId, 0);
                    SET @Count = 1;
                END
                ELSE   -- the schedule keeps its id; its open instalments from today are replaced
                BEGIN
                    INSERT INTO @Instalments (InstalmentOn)
                    SELECT DISTINCT f.InstalmentOn
                    FROM Donor.fn_InstalmentDates(@DonationFrequency, @EffectiveFrom, @AuthorizedUntil, @TransactionOn, @RecurringDays, @RecurringDate) AS f
                    WHERE f.InstalmentOn >= @Today;

                    IF NOT EXISTS (SELECT 1 FROM @Instalments)
                        SET @Outcome = 5;
                    ELSE
                    BEGIN
                        IF @SchedId IS NULL   -- a legacy money pledge without a schedule gets one
                        BEGIN
                            INSERT INTO dbo.RecurringTransactions (EventId, Amount, EffectiveFrom, AuthorizedUntil, RecurringDate, IsRecurringstopped, IsDeleted,
                                                                   RecurringMonth, RecurringDays, DonorId, DonationFrequency)
                            VALUES (ISNULL(@RecordEventId, 0), @Amount,
                                    CASE WHEN @DonationFrequency = 2 THEN @TransactionOn ELSE @EffectiveFrom END,
                                    CASE WHEN @DonationFrequency = 2 THEN @TransactionOn ELSE @AuthorizedUntil END,
                                    CASE WHEN @DonationFrequency IN (4, 5) THEN @RecurringDate END, 0, 0,
                                    CASE WHEN @DonationFrequency = 5 THEN MONTH(@EffectiveFrom) END,
                                    CASE WHEN @DonationFrequency = 3 THEN @RecurringDays END, @UserId, @DonationFrequency);

                            SET @SchedId = CAST(SCOPE_IDENTITY() AS int);

                            UPDATE Donor.Donations SET RecurringTransactionId = @SchedId WHERE DonationId = @PledgeId;
                        END
                        ELSE
                            UPDATE dbo.RecurringTransactions
                            SET Amount = @Amount,
                                EffectiveFrom = CASE WHEN @DonationFrequency = 2 THEN @TransactionOn ELSE @EffectiveFrom END,
                                AuthorizedUntil = CASE WHEN @DonationFrequency = 2 THEN @TransactionOn ELSE @AuthorizedUntil END,
                                RecurringDate = CASE WHEN @DonationFrequency IN (4, 5) THEN @RecurringDate END,
                                RecurringMonth = CASE WHEN @DonationFrequency = 5 THEN MONTH(@EffectiveFrom) END,
                                RecurringDays = CASE WHEN @DonationFrequency = 3 THEN @RecurringDays END,
                                DonationFrequency = @DonationFrequency, DonorId = @UserId
                            WHERE RecurringTransactionId = @SchedId;

                        DELETE FROM Donor.Donations
                        WHERE RecurringTransactionId = @SchedId AND PaymentStatusId = 7 AND ProviderReference IS NULL AND FuzeId IS NULL
                          AND ACHTransactionRefId IS NULL AND ISNULL(IsDeleted, 0) = 0
                          AND (@IsPledge = 1 OR TransactionOn >= CAST(@Today AS datetime));

                        INSERT INTO Donor.Donations (EventId, DonorId, DonorTypeId, DonatedBy, DonationFequency, Amount, TransactionOn, PaymentStatusId,
                                                     RecurringTransactionId, IsAutoPayment, IsAutowithdrawalComplete, DonateToOrgId, OrgDonationCategoryId,
                                                     IsRecurringstopped, IsTransactionCompleted, IsDeleted)
                        OUTPUT inserted.DonationId INTO @Created (DonationId)
                        SELECT ISNULL(@RecordEventId, 0), @UserId, @DonorTypeId, @DonatedBy, @DonationFrequency, @Amount, CAST(i.InstalmentOn AS datetime), 7,
                               @SchedId, 1, 0, @TargetOrg, NULL, 0, 0, 0
                        FROM @Instalments AS i
                        WHERE NOT EXISTS (SELECT 1 FROM Donor.Donations AS d
                                          WHERE d.RecurringTransactionId = @SchedId AND ISNULL(d.IsDeleted, 0) = 0
                                            AND d.TransactionOn >= CAST(i.InstalmentOn AS datetime) AND d.TransactionOn < DATEADD(DAY, 1, CAST(i.InstalmentOn AS datetime)))
                        ORDER BY i.InstalmentOn;

                        SET @Count = @@ROWCOUNT;
                        SELECT @DonationId = ISNULL(MIN(c.DonationId), 0) FROM @Created AS c;
                        SET @ScheduleId = @SchedId;
                    END
                END

                IF @Outcome = 1   -- the prayer intention of the schedule or pledge (typed keys only) is replaced
                BEGIN
                    DELETE FROM Donor.Prayers
                    WHERE DonorId = @UserId AND ((@SchedId IS NOT NULL AND ScheduleId = @SchedId) OR (@PledgeId IS NOT NULL AND DonationId = @PledgeId));

                    IF NULLIF(LTRIM(RTRIM(@PrayerIntention)), '') IS NOT NULL
                        INSERT INTO Donor.Prayers (RecurringTransactionId, PrayerIntention, PostedOn, EventId, DonorId, DonationId, ScheduleId)
                        VALUES (NULL, LTRIM(RTRIM(@PrayerIntention)), @Now, ISNULL(@RecordEventId, 0), @UserId,
                                CASE WHEN @ScheduleId = 0 THEN @PledgeId END, NULLIF(@ScheduleId, 0));
                END
            END

            IF @Outcome <> 1 AND @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            ELSE
                COMMIT TRANSACTION;

            SELECT @Outcome AS Outcome, CASE WHEN @Outcome = 1 THEN @DonationId ELSE 0 END AS DonationId,
                   CASE WHEN @Outcome = 1 THEN @ScheduleId ELSE 0 END AS ScheduleId, CASE WHEN @Outcome = 1 THEN @Count ELSE 0 END AS InstalmentCount,
                   ISNULL(@TargetOrg, 0) AS OrganizationId;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId IN (4, 5)   -- 4 Make Donation form of an event or an organisation; 5 a schedule or money pledge for edit
    BEGIN
        IF @ActionId = 4
            SELECT CAST(CASE WHEN @TargetOrg IS NULL THEN 0 ELSE 1 END AS bit) AS Found;
        ELSE
            SELECT @Found AS Found, CAST(CASE WHEN @Found = 1 AND @Stopped = 0 AND (@IsPledge = 0 OR @PledgeOpen = 1) THEN 1 ELSE 0 END AS bit) AS IsEditable;

        SELECT CASE WHEN @IsOrgDonation = 1 THEN 0 ELSE e.EventId END AS EventId, ISNULL(e.EventName, '') AS EventName, @TargetOrg AS OrganizationId,
               ISNULL(o.OrganizationName, '') AS OrganizationName, CAST(e.StartDate AS datetime) AS StartDate, CAST(e.EndDate AS datetime) AS EndDate,
               e.StartTime, e.EndTime, ISNULL(e.Location, '') AS Location, ISNULL(e.Description, '') AS Description,
               CAST(CASE WHEN e.StatusId = 2 AND e.EndDate < @Today THEN 3 ELSE e.StatusId END AS int) AS StatusId,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM Donor.EventItem AS t WHERE t.EventId = e.EventId AND t.IsActive = 1 AND t.IsDeleted = 0) THEN 1 ELSE 0 END AS bit) AS HasItems,
               @IsOrgDonation AS IsOrganizationDonation
        FROM (SELECT 1 AS One) AS x
        LEFT JOIN Donor.Event AS e ON @IsOrgDonation = 0 AND e.EventId = @EventId
        LEFT JOIN dbo.Organizations AS o ON o.OrganizationId = @TargetOrg
        WHERE @TargetOrg IS NOT NULL;

        SELECT @TargetOrg AS OrganizationId, CASE WHEN mm.MMOrganizationId > 0 THEN mm.MMOrganizationId END AS ProviderOrganizationId,
               CASE WHEN u.MM_UserId > 0 THEN u.MM_UserId END AS ProviderUserId
        FROM (SELECT 1 AS One) AS x
        LEFT JOIN dbo.MattMoneyDetails AS mm ON mm.OrganizationId = @TargetOrg
        LEFT JOIN dbo.UserDetails AS u ON u.UserId = @UserId
        WHERE @TargetOrg IS NOT NULL;

        SELECT g.GroupId, g.GroupName, CAST(ISNULL(g.IsFamilyGroup, 0) AS bit) AS IsFamilyGroup
        FROM Donor.DonorGroupMembers AS gm
        INNER JOIN Donor.GroupsDetails AS g ON g.GroupId = gm.GroupId
        WHERE @TargetOrg IS NOT NULL AND gm.DonorId = @UserId AND gm.StatusId = 2 AND ISNULL(gm.IsGroupMemberExit, 0) = 0
          AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL) AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL) AND (g.IsOptionCGroup = 0 OR g.IsOptionCGroup IS NULL)
        ORDER BY g.GroupName, g.GroupId;

        SELECT c.CategoryId, c.CategoryName, CAST(CASE WHEN c.OrgId = -1 THEN 1 ELSE 0 END AS bit) AS IsGlobal
        FROM Donor.OrgDonationPurposeCategory AS c
        WHERE @TargetOrg IS NOT NULL AND @IsOrgDonation = 1 AND c.OrgId IN (@TargetOrg, -1) AND ISNULL(c.IsDeleted, 0) = 0
        ORDER BY c.CategoryName, c.CategoryId;

        IF @ActionId = 5
            SELECT ISNULL(@SchedId, 0) AS ScheduleId, ISNULL(@PledgeId, 0) AS DonationId, @IsPledge AS IsMoneyPledge,
                   CAST(ISNULL(@Frequency, 2) AS int) AS DonationFrequency, COALESCE(p.Amount, s.Amount, 0) AS Amount,
                   CASE WHEN ISNULL(@Frequency, 2) = 2 THEN CAST(COALESCE(p.TransactionOn, s.EffectiveFrom) AS date) END AS TransactionOn,
                   CASE WHEN @Frequency IN (3, 4, 5) THEN CAST(s.EffectiveFrom AS date) END AS EffectiveFrom,
                   CASE WHEN @Frequency IN (3, 4, 5) THEN CAST(s.AuthorizedUntil AS date) END AS AuthorizedUntil,
                   CASE WHEN @Frequency = 3 THEN COALESCE(s.RecurringDays,
                                                          CASE WHEN s.RecurringDate BETWEEN 1 AND 1111111 AND CAST(s.RecurringDate AS varchar(7)) NOT LIKE '%[^01]%'
                                                               THEN RIGHT(CONCAT('0000000', s.RecurringDate), 7) END) END AS RecurringDays,
                   CASE WHEN @Frequency IN (4, 5) AND s.RecurringDate BETWEEN 1 AND 28 THEN s.RecurringDate END AS RecurringDate,
                   COALESCE(p.DonorTypeId, i.DonorTypeId, 1) AS DonorTypeId,
                   CASE WHEN COALESCE(p.DonorTypeId, i.DonorTypeId) = 2 THEN COALESCE(p.DonatedBy, i.DonatedBy) END AS GroupId,
                   ISNULL(pr.PrayerIntention, '') AS PrayerIntention, @Stopped AS IsStopped
            FROM (SELECT 1 AS One) AS x
            LEFT JOIN dbo.RecurringTransactions AS s ON s.RecurringTransactionId = @SchedId
            LEFT JOIN Donor.Donations AS p ON p.DonationId = @PledgeId
            OUTER APPLY (SELECT TOP (1) d.DonorTypeId, d.DonatedBy FROM Donor.Donations AS d
                         WHERE d.RecurringTransactionId = @SchedId ORDER BY d.TransactionOn DESC, d.DonationId DESC) AS i
            OUTER APPLY (SELECT TOP (1) r.PrayerIntention FROM Donor.Prayers AS r
                         WHERE r.DonorId = @UserId AND (r.ScheduleId = @SchedId OR r.DonationId = @PledgeId) ORDER BY r.PrayerId DESC) AS pr
            WHERE @Found = 1;
    END
    ELSE IF @ActionId = 6   -- My Giving single list: online one-time and in-hand donations of the caller or of the caller's groups
    BEGIN
        DECLARE @Groups TABLE (GroupId int NOT NULL PRIMARY KEY);

        IF @DonorTypeId = 2
            INSERT INTO @Groups (GroupId)
            SELECT DISTINCT gm.GroupId
            FROM Donor.DonorGroupMembers AS gm
            INNER JOIN Donor.GroupsDetails AS g ON g.GroupId = gm.GroupId
            WHERE gm.DonorId = @UserId AND gm.StatusId = 2 AND ISNULL(gm.IsGroupMemberExit, 0) = 0
              AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL) AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL) AND (g.IsOptionCGroup = 0 OR g.IsOptionCGroup IS NULL);

        CREATE TABLE #Giving (SourceId int NOT NULL, RecordId int NOT NULL, LineId int NOT NULL, EventId int NOT NULL, IsOrgDonation bit NOT NULL,
                              OrganizationId int NULL, CategoryId int NOT NULL, GroupId int NOT NULL, DonatedOn datetime NULL, DonationTypeId int NOT NULL,
                              IsInKind bit NOT NULL, ItemId int NULL, GiftType varchar(100) NULL, Quantity int NULL, ChequeNumber varchar(30) NULL,
                              PaymentStatusId int NOT NULL, StatusGroupId int NOT NULL, Amount decimal(18, 2) NOT NULL);

        -- online one-time donations (frequency 0 or 1)
        INSERT INTO #Giving
        SELECT 1, d.DonationId, 0, d.EventId, CAST(CASE WHEN d.EventId = 0 THEN 1 ELSE 0 END AS bit),
               CASE WHEN d.EventId = 0 THEN d.DonateToOrgId ELSE e.OrgId END, ISNULL(d.OrgDonationCategoryId, 0),
               CASE WHEN d.DonorTypeId = 2 THEN d.DonatedBy ELSE 0 END, d.TransactionOn,
               CASE WHEN d.PaymentMethod IN ('Credit Card', 'Credit', '4') THEN 4 WHEN d.PaymentMethod IN ('eCheck', '5') THEN 5 ELSE 0 END,
               CAST(0 AS bit), NULL, NULL, NULL, NULL, d.PaymentStatusId,
               CASE WHEN d.PaymentStatusId IN (0, 1, 7) THEN 1 WHEN d.PaymentStatusId = 3 THEN 2 ELSE 3 END, ISNULL(d.Amount, 0)
        FROM Donor.Donations AS d
        LEFT JOIN Donor.Event AS e ON e.EventId = d.EventId AND d.EventId > 0
        WHERE ISNULL(d.IsDeleted, 0) = 0 AND ISNULL(d.DonationFequency, 1) <= 1
          AND ((@DonorTypeId = 1 AND d.DonorId = @UserId AND d.DonorTypeId = 1)
               OR (@DonorTypeId = 2 AND d.DonorTypeId = 2 AND d.DonatedBy IN (SELECT gr.GroupId FROM @Groups AS gr)));

        -- in hand: cash, gift lines, cheques (any status)
        INSERT INTO #Giving
        SELECT 2, h.InHandId, 0, h.EventId, CAST(ISNULL(h.IsOrgDonation, 0) AS bit), h.OrganizationId, ISNULL(h.OrgDonationCategoryId, 0),
               ISNULL(h.DonatedByGroup, 0), h.ReceivedOn, 1, CAST(0 AS bit), NULL, NULL, NULL, NULL, 3, 2, ISNULL(c.Amount, 0)
        FROM Donor.InKindOrCashInHand AS h
        INNER JOIN Donor.Ref_InHandCashDetails AS c ON c.Ref_InHandId = h.InHandId
        WHERE h.DonationType = 1
          AND ((@DonorTypeId = 1 AND h.DonatedDonorId = @UserId AND ISNULL(h.DonorTypeId, 1) = 1)
               OR (@DonorTypeId = 2 AND h.DonorTypeId = 2 AND h.DonatedByGroup IN (SELECT gr.GroupId FROM @Groups AS gr)))
        UNION ALL
        SELECT 2, h.InHandId, g.Ref_InKindId, h.EventId, CAST(ISNULL(h.IsOrgDonation, 0) AS bit), h.OrganizationId, ISNULL(h.OrgDonationCategoryId, 0),
               ISNULL(h.DonatedByGroup, 0), h.ReceivedOn, 2, CAST(ISNULL(h.IsInkindEvent, 0) AS bit), CASE WHEN h.IsInkindEvent = 1 THEN g.InkindItemId END,
               g.GiftType, CASE WHEN h.IsInkindEvent = 1 THEN g.InkindQuantity ELSE g.GiftQuantity END, NULL, 3, 2, ISNULL(g.EstimatedAmount, 0)
        FROM Donor.InKindOrCashInHand AS h
        INNER JOIN Donor.Ref_InKindOrGiftDetails AS g ON g.Ref_InHandId = h.InHandId
        WHERE h.DonationType = 2
          AND ((@DonorTypeId = 1 AND h.DonatedDonorId = @UserId AND ISNULL(h.DonorTypeId, 1) = 1)
               OR (@DonorTypeId = 2 AND h.DonorTypeId = 2 AND h.DonatedByGroup IN (SELECT gr.GroupId FROM @Groups AS gr)))
        UNION ALL
        SELECT 2, h.InHandId, q.Ref_InHandChequeId, h.EventId, CAST(ISNULL(h.IsOrgDonation, 0) AS bit), h.OrganizationId, ISNULL(h.OrgDonationCategoryId, 0),
               ISNULL(h.DonatedByGroup, 0), h.ReceivedOn, 3, CAST(0 AS bit), NULL, NULL, NULL, q.ChequeNumber,
               CASE ISNULL(q.IsChequeStatus, 0) WHEN 1 THEN 3 WHEN 2 THEN 2 ELSE 1 END, CASE ISNULL(q.IsChequeStatus, 0) WHEN 1 THEN 2 WHEN 2 THEN 3 ELSE 1 END,
               ISNULL(q.ChequeAmount, 0)
        FROM Donor.InKindOrCashInHand AS h
        INNER JOIN Donor.Ref_InHandChequeDetails AS q ON q.Ref_InHandId = h.InHandId
        WHERE h.DonationType = 3
          AND ((@DonorTypeId = 1 AND h.DonatedDonorId = @UserId AND ISNULL(h.DonorTypeId, 1) = 1)
               OR (@DonorTypeId = 2 AND h.DonorTypeId = 2 AND h.DonatedByGroup IN (SELECT gr.GroupId FROM @Groups AS gr)));

        SELECT r.SourceId, r.RecordId, r.LineId, r.EventId, CASE WHEN r.IsOrgDonation = 1 THEN '' ELSE ISNULL(ev.EventName, '') END AS EventName,
               r.IsOrgDonation, ISNULL(o.OrganizationName, '') AS OrganizationName, ISNULL(cat.CategoryName, '') AS CategoryName, r.GroupId,
               ISNULL(gd.GroupName, '') AS GroupName, r.DonatedOn, r.DonationTypeId,
               CASE r.DonationTypeId WHEN 1 THEN 'By Cash' WHEN 2 THEN 'By Gift' WHEN 3 THEN 'By Check' WHEN 4 THEN 'By CC' WHEN 5 THEN 'By eCheck' ELSE 'Online' END AS DonationTypeName,
               r.IsInKind, CASE WHEN r.DonationTypeId <> 2 THEN '' WHEN r.IsInKind = 1 THEN ISNULL(it.ItemName, '') ELSE ISNULL(r.GiftType, '') END AS GiftName,
               r.Quantity, ISNULL(r.ChequeNumber, '') AS ChequeNumber, r.PaymentStatusId, ISNULL(ps.StatusName, '') AS StatusName, r.StatusGroupId, r.Amount
        INTO #Shown
        FROM #Giving AS r
        LEFT JOIN Donor.Event AS ev ON ev.EventId = r.EventId AND r.IsOrgDonation = 0
        LEFT JOIN dbo.Organizations AS o ON o.OrganizationId = r.OrganizationId
        LEFT JOIN Donor.OrgDonationPurposeCategory AS cat ON cat.CategoryId = r.CategoryId AND r.IsOrgDonation = 1
        LEFT JOIN Donor.EventItem AS it ON it.ItemId = r.ItemId
        LEFT JOIN Donor.GroupsDetails AS gd ON gd.GroupId = r.GroupId AND r.GroupId > 0
        LEFT JOIN Donor.PaymentStatus AS ps ON ps.PaymentStatusId = r.PaymentStatusId
        WHERE (@IsOnline IS NULL OR (@IsOnline = 1 AND r.SourceId = 1) OR (@IsOnline = 0 AND r.SourceId = 2))
          AND (@DonationTypeId IS NULL OR r.DonationTypeId = @DonationTypeId)
          AND (@StatusGroupId IS NULL OR r.StatusGroupId = @StatusGroupId)
          AND (@Pattern IS NULL
               OR (r.EventId > 0 AND r.IsOrgDonation = 0 AND ev.EventName LIKE @Pattern) OR (r.EventId = 0 AND N'Organization' LIKE @Pattern)
               OR o.OrganizationName LIKE @Pattern OR (@DonorTypeId = 2 AND gd.GroupName LIKE @Pattern) OR CASE r.DonationTypeId WHEN 1 THEN N'By Cash' WHEN 2 THEN N'By Gift' WHEN 3 THEN N'By Check' WHEN 4 THEN N'By CC' WHEN 5 THEN N'By eCheck' ELSE N'Online' END LIKE @Pattern OR CONVERT(nvarchar(10), r.DonatedOn, 101) LIKE @Pattern
               OR (r.IsOrgDonation = 1 AND cat.CategoryName LIKE @Pattern)
               OR CASE WHEN r.IsInKind = 1 THEN N'Yes' ELSE N'No' END LIKE @Pattern
               OR CASE WHEN r.DonationTypeId <> 2 THEN NULL WHEN r.IsInKind = 1 THEN it.ItemName ELSE r.GiftType END LIKE @Pattern
               OR r.ChequeNumber LIKE @Pattern OR CAST(r.Quantity AS nvarchar(20)) LIKE @Pattern OR ps.StatusName LIKE @Pattern OR (N'$' + CONVERT(nvarchar(40), CAST(r.Amount AS money), 1)) LIKE @Pattern);

        SELECT s.SourceId, s.RecordId, s.LineId, s.EventId, s.EventName, s.IsOrgDonation, s.OrganizationName, s.CategoryName, s.GroupId, s.GroupName,
               s.DonatedOn, s.DonationTypeId, s.DonationTypeName, s.IsInKind, s.GiftName, s.Quantity, s.ChequeNumber, s.PaymentStatusId, s.StatusName,
               s.StatusGroupId, s.Amount
        FROM #Shown AS s
        ORDER BY CASE WHEN @SortBy = 'event' AND @SortDescending = 0 THEN s.EventName END ASC,
                 CASE WHEN @SortBy = 'event' AND @SortDescending = 1 THEN s.EventName END DESC,
                 CASE WHEN @SortBy = 'organization' AND @SortDescending = 0 THEN s.OrganizationName END ASC,
                 CASE WHEN @SortBy = 'organization' AND @SortDescending = 1 THEN s.OrganizationName END DESC,
                 CASE WHEN @SortBy = 'type' AND @SortDescending = 0 THEN s.DonationTypeId END ASC,
                 CASE WHEN @SortBy = 'type' AND @SortDescending = 1 THEN s.DonationTypeId END DESC,
                 CASE WHEN @SortBy = 'status' AND @SortDescending = 0 THEN s.StatusGroupId END ASC,
                 CASE WHEN @SortBy = 'status' AND @SortDescending = 1 THEN s.StatusGroupId END DESC,
                 CASE WHEN @SortBy = 'amount' AND @SortDescending = 0 THEN s.Amount END ASC,
                 CASE WHEN @SortBy = 'amount' AND @SortDescending = 1 THEN s.Amount END DESC,
                 CASE WHEN @SortBy = 'date' AND @SortDescending = 0 THEN s.DonatedOn END ASC,
                 CASE WHEN NOT (@SortBy = 'date' AND @SortDescending = 0) THEN s.DonatedOn END DESC,
                 s.SourceId, s.RecordId DESC, s.LineId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount, ISNULL(SUM(s.Amount), 0) AS TotalAmount FROM #Shown AS s;
    END
    ELSE IF @ActionId = 7   -- My Giving recurring list: the caller's schedules (frequencies 2 to 5) with every instalment
    BEGIN
        CREATE TABLE #Schedule (ScheduleId int NOT NULL PRIMARY KEY, EventId int NOT NULL, DonationFrequency int NOT NULL, DonorTypeId int NOT NULL,
                                GroupId int NOT NULL, Amount decimal(18, 2) NOT NULL, EffectiveFrom date NULL, AuthorizedUntil date NULL, IsStopped bit NOT NULL,
                                StoppedOn date NULL, StopComment varchar(350) NULL, IsActive bit NOT NULL, InstalmentCount int NOT NULL, PaidCount int NOT NULL,
                                NextInstalmentOn date NULL);

        INSERT INTO #Schedule
        SELECT s.RecurringTransactionId, s.EventId, COALESCE(s.DonationFrequency, x.Frequency, 2), ISNULL(x.DonorTypeId, 1), ISNULL(x.GroupId, 0), s.Amount,
               CAST(COALESCE(s.EffectiveFrom, x.FirstOn) AS date), CAST(COALESCE(s.AuthorizedUntil, x.LastOn) AS date), s.IsRecurringstopped,
               CAST(s.RecurringStoppedOn AS date), s.RecurringStopedPurpose,
               CAST(CASE WHEN s.IsRecurringstopped = 0 AND x.NextOn IS NOT NULL THEN 1 ELSE 0 END AS bit), ISNULL(x.InstalmentCount, 0),
               ISNULL(x.PaidCount, 0), CAST(x.NextOn AS date)
        FROM (SELECT t.RecurringTransactionId FROM dbo.RecurringTransactions AS t WHERE t.DonorId = @UserId
              UNION
              SELECT d.RecurringTransactionId FROM Donor.Donations AS d WHERE d.DonorId = @UserId AND d.RecurringTransactionId IS NOT NULL) AS m
        INNER JOIN dbo.RecurringTransactions AS s ON s.RecurringTransactionId = m.RecurringTransactionId AND s.IsDeleted = 0
        OUTER APPLY (SELECT MAX(d.DonationFequency) AS Frequency, MAX(d.DonorTypeId) AS DonorTypeId,
                            MAX(CASE WHEN d.DonorTypeId = 2 THEN d.DonatedBy END) AS GroupId, MIN(d.TransactionOn) AS FirstOn, MAX(d.TransactionOn) AS LastOn,
                            COUNT(1) AS InstalmentCount, SUM(CASE WHEN d.PaymentStatusId = 3 THEN 1 ELSE 0 END) AS PaidCount,
                            MIN(CASE WHEN d.PaymentStatusId = 7 AND d.ProviderReference IS NULL AND d.FuzeId IS NULL AND d.ACHTransactionRefId IS NULL
                                          AND d.TransactionOn >= CAST(@Today AS datetime) THEN d.TransactionOn END) AS NextOn,
                            MAX(CASE WHEN d.DonorId <> @UserId THEN 1 ELSE 0 END) AS IsForeign
                     FROM Donor.Donations AS d
                     WHERE d.RecurringTransactionId = s.RecurringTransactionId AND ISNULL(d.IsDeleted, 0) = 0) AS x
        WHERE (s.DonorId = @UserId OR (s.DonorId IS NULL AND x.InstalmentCount > 0 AND x.IsForeign = 0))
          AND ISNULL(x.DonorTypeId, 1) = @DonorTypeId;

        DECLARE @Page TABLE (ScheduleId int NOT NULL PRIMARY KEY);

        SELECT r.ScheduleId, r.EventId, ISNULL(ev.EventName, '') AS EventName, ISNULL(o.OrganizationName, '') AS OrganizationName, r.DonorTypeId, r.GroupId,
               ISNULL(gd.GroupName, '') AS GroupName, r.DonationFrequency, r.Amount, r.EffectiveFrom, r.AuthorizedUntil, r.IsStopped, r.StoppedOn,
               ISNULL(r.StopComment, '') AS StopComment, r.IsActive, r.InstalmentCount, r.PaidCount, r.NextInstalmentOn
        INTO #SchedulePage
        FROM #Schedule AS r
        LEFT JOIN Donor.Event AS ev ON ev.EventId = r.EventId
        LEFT JOIN dbo.Organizations AS o ON o.OrganizationId = ev.OrgId
        LEFT JOIN Donor.GroupsDetails AS gd ON gd.GroupId = r.GroupId AND r.GroupId > 0
        WHERE (@IsActive IS NULL OR r.IsActive = @IsActive)
          AND (@Pattern IS NULL
               OR (r.EventId > 0 AND ev.EventName LIKE @Pattern) OR (r.EventId = 0 AND N'Organization' LIKE @Pattern) OR (@DonorTypeId = 2 AND gd.GroupName LIKE @Pattern)
               OR CASE r.DonationFrequency WHEN 1 THEN N'One Time (Immediate)' WHEN 2 THEN N'One Time (Schedule)' WHEN 3 THEN N'Weekly' WHEN 4 THEN N'Monthly' WHEN 5 THEN N'Annually' END LIKE @Pattern OR CONVERT(nvarchar(10), r.EffectiveFrom, 101) LIKE @Pattern OR CONVERT(nvarchar(10), r.AuthorizedUntil, 101) LIKE @Pattern
               OR ((@IsActive IS NULL OR @IsActive = 1) AND CONVERT(nvarchar(10), r.NextInstalmentOn, 101) LIKE @Pattern)
               OR ((@IsActive IS NULL OR @IsActive = 0) AND (CONVERT(nvarchar(10), r.StoppedOn, 101) LIKE @Pattern OR r.StopComment LIKE @Pattern))
               OR CAST(r.PaidCount AS nvarchar(10)) + N' / ' + CAST(r.InstalmentCount AS nvarchar(10)) LIKE @Pattern OR (N'$' + CONVERT(nvarchar(40), CAST(r.Amount AS money), 1)) LIKE @Pattern)
        ORDER BY CASE WHEN @SortBy = 'event' AND @SortDescending = 0 THEN ev.EventName END ASC,
                 CASE WHEN @SortBy = 'event' AND @SortDescending = 1 THEN ev.EventName END DESC,
                 CASE WHEN @SortBy = 'until' AND @SortDescending = 0 THEN r.AuthorizedUntil END ASC,
                 CASE WHEN @SortBy = 'until' AND @SortDescending = 1 THEN r.AuthorizedUntil END DESC,
                 CASE WHEN @SortBy = 'amount' AND @SortDescending = 0 THEN r.Amount END ASC,
                 CASE WHEN @SortBy = 'amount' AND @SortDescending = 1 THEN r.Amount END DESC,
                 CASE WHEN @SortBy = 'frequency' AND @SortDescending = 0 THEN r.DonationFrequency END ASC,
                 CASE WHEN @SortBy = 'frequency' AND @SortDescending = 1 THEN r.DonationFrequency END DESC,
                 CASE WHEN @SortBy = 'from' AND @SortDescending = 0 THEN r.EffectiveFrom END ASC,
                 CASE WHEN NOT (@SortBy = 'from' AND @SortDescending = 0) THEN r.EffectiveFrom END DESC,
                 r.ScheduleId DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        INSERT INTO @Page (ScheduleId) SELECT p.ScheduleId FROM #SchedulePage AS p;

        SELECT p.ScheduleId, p.EventId, p.EventName, p.OrganizationName, p.DonorTypeId, p.GroupId, p.GroupName, p.DonationFrequency, p.Amount,
               p.EffectiveFrom, p.AuthorizedUntil, p.IsStopped, p.StoppedOn, p.StopComment, p.IsActive, p.InstalmentCount, p.PaidCount, p.NextInstalmentOn
        FROM #SchedulePage AS p
        ORDER BY CASE WHEN @SortBy = 'event' AND @SortDescending = 0 THEN p.EventName END ASC,
                 CASE WHEN @SortBy = 'event' AND @SortDescending = 1 THEN p.EventName END DESC,
                 CASE WHEN @SortBy = 'until' AND @SortDescending = 0 THEN p.AuthorizedUntil END ASC,
                 CASE WHEN @SortBy = 'until' AND @SortDescending = 1 THEN p.AuthorizedUntil END DESC,
                 CASE WHEN @SortBy = 'amount' AND @SortDescending = 0 THEN p.Amount END ASC,
                 CASE WHEN @SortBy = 'amount' AND @SortDescending = 1 THEN p.Amount END DESC,
                 CASE WHEN @SortBy = 'frequency' AND @SortDescending = 0 THEN p.DonationFrequency END ASC,
                 CASE WHEN @SortBy = 'frequency' AND @SortDescending = 1 THEN p.DonationFrequency END DESC,
                 CASE WHEN @SortBy = 'from' AND @SortDescending = 0 THEN p.EffectiveFrom END ASC,
                 CASE WHEN NOT (@SortBy = 'from' AND @SortDescending = 0) THEN p.EffectiveFrom END DESC,
                 p.ScheduleId DESC;

        SELECT COUNT(1) AS TotalCount
        FROM #Schedule AS r
        LEFT JOIN Donor.Event AS ev ON ev.EventId = r.EventId
        LEFT JOIN Donor.GroupsDetails AS gd ON gd.GroupId = r.GroupId AND r.GroupId > 0
        WHERE (@IsActive IS NULL OR r.IsActive = @IsActive)
          AND (@Pattern IS NULL
               OR (r.EventId > 0 AND ev.EventName LIKE @Pattern) OR (r.EventId = 0 AND N'Organization' LIKE @Pattern) OR (@DonorTypeId = 2 AND gd.GroupName LIKE @Pattern)
               OR CASE r.DonationFrequency WHEN 1 THEN N'One Time (Immediate)' WHEN 2 THEN N'One Time (Schedule)' WHEN 3 THEN N'Weekly' WHEN 4 THEN N'Monthly' WHEN 5 THEN N'Annually' END LIKE @Pattern OR CONVERT(nvarchar(10), r.EffectiveFrom, 101) LIKE @Pattern OR CONVERT(nvarchar(10), r.AuthorizedUntil, 101) LIKE @Pattern
               OR ((@IsActive IS NULL OR @IsActive = 1) AND CONVERT(nvarchar(10), r.NextInstalmentOn, 101) LIKE @Pattern)
               OR ((@IsActive IS NULL OR @IsActive = 0) AND (CONVERT(nvarchar(10), r.StoppedOn, 101) LIKE @Pattern OR r.StopComment LIKE @Pattern))
               OR CAST(r.PaidCount AS nvarchar(10)) + N' / ' + CAST(r.InstalmentCount AS nvarchar(10)) LIKE @Pattern OR (N'$' + CONVERT(nvarchar(40), CAST(r.Amount AS money), 1)) LIKE @Pattern);

        SELECT d.RecurringTransactionId AS ScheduleId, d.DonationId, d.TransactionOn, ISNULL(d.Amount, 0) AS Amount, d.PaymentStatusId,
               ISNULL(ps.StatusName, '') AS StatusName, d.FailedReason
        FROM @Page AS p
        INNER JOIN Donor.Donations AS d ON d.RecurringTransactionId = p.ScheduleId AND ISNULL(d.IsDeleted, 0) = 0
        LEFT JOIN Donor.PaymentStatus AS ps ON ps.PaymentStatusId = d.PaymentStatusId
        ORDER BY d.RecurringTransactionId, d.TransactionOn, d.DonationId;
    END
    ELSE IF @ActionId = 8   -- Failed Donations: the caller's rejected online donations, or his rejected in-hand cheques
    BEGIN
        CREATE TABLE #Failed (RecordId int NOT NULL, EventId int NOT NULL, IsOrgDonation bit NOT NULL, OrganizationId int NULL, CategoryId int NOT NULL,
                              ReferenceId varchar(100) NOT NULL, ChequeNumber varchar(30) NOT NULL, ChequeDate date NULL, FailedReason nvarchar(500) NOT NULL,
                              FailedOn datetime NULL, Amount decimal(18, 2) NOT NULL);

        IF @ListKind = 1
            INSERT INTO #Failed
            SELECT d.DonationId, d.EventId, CAST(CASE WHEN d.EventId = 0 THEN 1 ELSE 0 END AS bit), CASE WHEN d.EventId = 0 THEN d.DonateToOrgId ELSE e.OrgId END,
                   ISNULL(d.OrgDonationCategoryId, 0), COALESCE(d.ProviderReference, CAST(d.ACHTransactionRefId AS varchar(30)), ''), '', NULL,
                   ISNULL(d.FailedReason, ''), COALESCE(CAST(d.FailedOn AS datetime), d.TransactionCompletedOn, d.TransactionOn), ISNULL(d.Amount, 0)
            FROM Donor.Donations AS d
            LEFT JOIN Donor.Event AS e ON e.EventId = d.EventId AND d.EventId > 0
            WHERE d.DonorId = @UserId AND d.PaymentStatusId = 2 AND ISNULL(d.IsDeleted, 0) = 0;
        ELSE IF @ListKind = 2
            INSERT INTO #Failed
            SELECT q.Ref_InHandChequeId, h.EventId, CAST(ISNULL(h.IsOrgDonation, 0) AS bit), h.OrganizationId, ISNULL(h.OrgDonationCategoryId, 0), '',
                   q.ChequeNumber, q.ChequeDate, ISNULL(q.Reason, ''), CAST(COALESCE(q.SubmittedOn, q.ChequeDate) AS datetime), ISNULL(q.ChequeAmount, 0)
            FROM Donor.InKindOrCashInHand AS h
            INNER JOIN Donor.Ref_InHandChequeDetails AS q ON q.Ref_InHandId = h.InHandId
            WHERE h.DonatedDonorId = @UserId AND h.DonationType = 3 AND q.IsChequeStatus = 2;

        SELECT f.RecordId, f.EventId, CASE WHEN f.IsOrgDonation = 1 THEN '' ELSE ISNULL(ev.EventName, '') END AS EventName,
               ISNULL(o.OrganizationName, '') AS OrganizationName, ISNULL(cat.CategoryName, '') AS CategoryName, f.ReferenceId, f.ChequeNumber,
               f.ChequeDate, f.FailedReason, f.FailedOn, f.Amount
        INTO #FailedShown
        FROM #Failed AS f
        LEFT JOIN Donor.Event AS ev ON ev.EventId = f.EventId AND f.IsOrgDonation = 0
        LEFT JOIN dbo.Organizations AS o ON o.OrganizationId = f.OrganizationId
        LEFT JOIN Donor.OrgDonationPurposeCategory AS cat ON cat.CategoryId = f.CategoryId AND f.IsOrgDonation = 1
        WHERE @Pattern IS NULL
           OR (f.EventId > 0 AND f.IsOrgDonation = 0 AND ev.EventName LIKE @Pattern) OR (f.EventId = 0 AND N'Organization' LIKE @Pattern)
           OR cat.CategoryName LIKE @Pattern OR f.FailedReason LIKE @Pattern
           OR (@ListKind = 1 AND (f.ReferenceId LIKE @Pattern OR CONVERT(nvarchar(10), f.FailedOn, 101) LIKE @Pattern))
           OR (@ListKind = 2 AND (CONVERT(nvarchar(10), f.ChequeDate, 101) LIKE @Pattern OR f.ChequeNumber LIKE @Pattern))
           OR (N'$' + CONVERT(nvarchar(40), CAST(f.Amount AS money), 1)) LIKE @Pattern;

        SELECT s.RecordId, s.EventId, s.EventName, s.OrganizationName, s.CategoryName, s.ReferenceId, s.ChequeNumber, s.ChequeDate, s.FailedReason,
               s.FailedOn, s.Amount
        FROM #FailedShown AS s
        ORDER BY CASE WHEN @SortBy = 'event' AND @SortDescending = 0 THEN s.EventName END ASC,
                 CASE WHEN @SortBy = 'event' AND @SortDescending = 1 THEN s.EventName END DESC,
                 CASE WHEN @SortBy = 'amount' AND @SortDescending = 0 THEN s.Amount END ASC,
                 CASE WHEN @SortBy = 'amount' AND @SortDescending = 1 THEN s.Amount END DESC,
                 CASE WHEN @SortBy = 'date' AND @SortDescending = 0 THEN s.FailedOn END ASC,
                 CASE WHEN NOT (@SortBy = 'date' AND @SortDescending = 0) THEN s.FailedOn END DESC,
                 s.RecordId DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount, ISNULL(SUM(s.Amount), 0) AS TotalAmount FROM #FailedShown AS s;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END

GO

CREATE OR ALTER PROCEDURE Donor.usp_Wishlist_Manage
    @ActionId       int,
    @UserId         int,
    @EventId        int          = NULL,
    @WishlistId     int          = NULL,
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

    DECLARE @Outcome int = 1, @RowId int, @RowEventId int, @IsListed bit;

    IF @ActionId = 1        -- add an event of the caller's organisations (restore a removed row; AlreadyAdded for a listed one)
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF NOT EXISTS (SELECT 1
                           FROM Donor.Event AS e
                           WHERE e.EventId = @EventId AND e.IsFundRaising = 1 AND e.IsDeleted = 0
                             AND e.OrgId IN (SELECT m.OrganizationId FROM Donor.fn_UserOrganization(@UserId) AS m WHERE m.IsDeleted = 0 AND m.Isaccepted = 1))
                SET @Outcome = 2;
            ELSE
            BEGIN
                SELECT TOP (1) @RowId = w.WishlistId, @IsListed = CASE WHEN ISNULL(w.IsDeleted, 0) = 0 THEN 1 ELSE 0 END
                FROM Donor.MyWishlist AS w WITH (UPDLOCK, HOLDLOCK)
                WHERE w.DonorId = @UserId AND w.EventId = @EventId
                ORDER BY CASE WHEN ISNULL(w.IsDeleted, 0) = 0 THEN 0 ELSE 1 END, w.WishlistId DESC;

                IF @RowId IS NOT NULL AND @IsListed = 1
                    SET @Outcome = 3;
                ELSE IF @RowId IS NOT NULL
                    UPDATE Donor.MyWishlist SET IsDeleted = 0 WHERE WishlistId = @RowId;
                ELSE
                BEGIN
                    INSERT INTO Donor.MyWishlist (DonorId, EventId, IsDeleted) VALUES (@UserId, @EventId, 0);
                    SET @RowId = CAST(SCOPE_IDENTITY() AS int);
                END
            END

            COMMIT TRANSACTION;
            SELECT @Outcome AS Outcome, ISNULL(@RowId, 0) AS WishlistId, ISNULL(@EventId, 0) AS EventId;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- remove a listed row of the caller
    BEGIN
        UPDATE w
        SET w.IsDeleted = 1, @RowId = w.WishlistId, @RowEventId = w.EventId
        FROM Donor.MyWishlist AS w
        WHERE w.WishlistId = @WishlistId AND w.DonorId = @UserId AND ISNULL(w.IsDeleted, 0) = 0;

        IF @RowId IS NULL
            SET @Outcome = 2;

        SELECT @Outcome AS Outcome, ISNULL(@RowId, 0) AS WishlistId, ISNULL(@RowEventId, 0) AS EventId;
    END
    ELSE IF @ActionId = 3   -- list: the caller's listed rows with Goal, Raised, the payment check data, and the caller's joined groups
    BEGIN
        CREATE TABLE #Mine (WishlistId int NOT NULL PRIMARY KEY, EventId int NOT NULL, EventName nvarchar(50) NOT NULL, OrganizationId int NOT NULL,
                            OrganizationName varchar(300) NOT NULL);

        INSERT INTO #Mine (WishlistId, EventId, EventName, OrganizationId, OrganizationName)
        SELECT w.WishlistId, w.EventId, e.EventName, e.OrgId, ISNULL(o.OrganizationName, '')
        FROM Donor.MyWishlist AS w
        INNER JOIN Donor.Event AS e ON e.EventId = w.EventId
        LEFT JOIN dbo.Organizations AS o ON o.OrganizationId = e.OrgId
        WHERE w.DonorId = @UserId AND (w.IsDeleted = 0 OR w.IsDeleted IS NULL)
          AND (@Pattern IS NULL OR e.EventName LIKE @Pattern OR o.OrganizationName LIKE @Pattern OR e.Description LIKE @Pattern OR (N'$' + CONVERT(nvarchar(40), CAST(e.TargetAmount AS money), 1)) LIKE @Pattern
               OR (N'$' + CONVERT(nvarchar(40), CAST(ISNULL((SELECT SUM(f.Amount) FROM Donor.fn_OrganizationDonation(e.OrgId) AS f WHERE f.EventId = e.EventId AND f.IsOrgDonation = 0), 0) AS money), 1)) LIKE @Pattern
               OR (ISNULL(o.OrganizationName, '') + N' (' + CAST(e.OrgId AS nvarchar(20)) + N')') LIKE @Pattern);

        CREATE TABLE #Page (WishlistId int NOT NULL PRIMARY KEY);

        INSERT INTO #Page (WishlistId)
        SELECT m.WishlistId
        FROM #Mine AS m
        ORDER BY CASE WHEN @SortBy = 'event' AND @SortDescending = 0 THEN m.EventName END ASC,
                 CASE WHEN @SortBy = 'event' AND @SortDescending = 1 THEN m.EventName END DESC,
                 CASE WHEN @SortBy = 'organization' AND @SortDescending = 0 THEN m.OrganizationName END ASC,
                 CASE WHEN @SortBy = 'organization' AND @SortDescending = 1 THEN m.OrganizationName END DESC,
                 CASE WHEN @SortBy = 'added' AND @SortDescending = 0 THEN m.WishlistId END ASC,
                 m.WishlistId DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT m.WishlistId, m.EventId, m.EventName, ISNULL(e.Description, '') AS Description, m.OrganizationId, m.OrganizationName,
               ISNULL(e.TargetAmount, 0) AS GoalAmount, ISNULL(r.RaisedAmount, 0) AS RaisedAmount,
               CAST(CASE WHEN e.IsFundRaising = 1 AND e.IsDeleted = 0
                              AND e.OrgId IN (SELECT u.OrganizationId FROM Donor.fn_UserOrganization(@UserId) AS u WHERE u.IsDeleted = 0 AND u.Isaccepted = 1)
                         THEN 1 ELSE 0 END AS bit) AS IsAvailable,
               CASE WHEN mm.MMOrganizationId > 0 THEN mm.MMOrganizationId END AS ProviderOrganizationId,
               CASE WHEN ud.MM_UserId > 0 THEN ud.MM_UserId END AS ProviderUserId
        FROM #Page AS p
        INNER JOIN #Mine AS m ON m.WishlistId = p.WishlistId
        INNER JOIN Donor.Event AS e ON e.EventId = m.EventId
        LEFT JOIN dbo.MattMoneyDetails AS mm ON mm.OrganizationId = e.OrgId
        LEFT JOIN dbo.UserDetails AS ud ON ud.UserId = @UserId
        OUTER APPLY (SELECT SUM(f.Amount) AS RaisedAmount
                     FROM Donor.fn_OrganizationDonation(e.OrgId) AS f
                     WHERE f.EventId = e.EventId AND f.IsOrgDonation = 0) AS r
        ORDER BY CASE WHEN @SortBy = 'event' AND @SortDescending = 0 THEN m.EventName END ASC,
                 CASE WHEN @SortBy = 'event' AND @SortDescending = 1 THEN m.EventName END DESC,
                 CASE WHEN @SortBy = 'organization' AND @SortDescending = 0 THEN m.OrganizationName END ASC,
                 CASE WHEN @SortBy = 'organization' AND @SortDescending = 1 THEN m.OrganizationName END DESC,
                 CASE WHEN @SortBy = 'added' AND @SortDescending = 0 THEN m.WishlistId END ASC,
                 m.WishlistId DESC
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount FROM #Mine;

        SELECT g.GroupId, g.GroupName, CAST(ISNULL(g.IsFamilyGroup, 0) AS bit) AS IsFamilyGroup
        FROM Donor.DonorGroupMembers AS gm
        INNER JOIN Donor.GroupsDetails AS g ON g.GroupId = gm.GroupId
        WHERE gm.DonorId = @UserId AND gm.StatusId = 2 AND ISNULL(gm.IsGroupMemberExit, 0) = 0
          AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL) AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL) AND (g.IsOptionCGroup = 0 OR g.IsOptionCGroup IS NULL)
        ORDER BY g.GroupName, g.GroupId;
    END
    ELSE IF @ActionId = 4   -- count of the caller's listed rows
        SELECT COUNT(1) AS WishlistCount
        FROM Donor.MyWishlist AS w
        WHERE w.DonorId = @UserId AND (w.IsDeleted = 0 OR w.IsDeleted IS NULL);
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END

GO

GO

-- ============================================================
-- Script: 058_Donor_Feedback_SearchAllColumns.sql
-- ============================================================
GO
-- Donor.usp_Feedback_Manage (text of 028) version 2: the feedback lists are searched on everything they show, not only the start of the feedback text or of the donor's first or last name (owner request, same approach as ../2.Script/168).
-- ActionId 4 (My Feedback): the Event, the feedback type text (Appreciation, Improvement, Positive Notes), the Feedback text, the Reply text, who replied, and the posted and replied dates (MM/DD/YYYY).
-- ActionId 6 (the Admin feedback list): the donor who posted (First Last and Last, First) plus the same columns. ActionId 5 (the Admin donor summary) shows only the donor name and two counts, so its search is the donor name,
-- now matched anywhere in the text. The two Admin lists still share the one filter that fills #Rows, so the page and the TotalCount stay equal.
-- The wildcards of the typed text are escaped. Nothing else changes: same parameters, result sets, sorting, paging and every other ActionId as in 028.
-- Cost: contains-match is not SARGable (the earlier prefix match could not use an index either on the text column). Every list keeps its scope first (DonorId = the caller; OrgId = the organisation of the Admin), the extra
-- joins are single-row primary-key lookups. Check the plan on realistic volume.
-- Depends on: 028_Donor_Feedback.sql. Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_ed.

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Donor.usp_Feedback_Manage
    @ActionId       int,
    @UserId         int,
    @OrgId          int           = NULL,
    @RoleId         int           = NULL,
    @OrganizationId int           = NULL,
    @EventId        int           = NULL,
    @FeedbackTypeId int           = NULL,
    @Feedback       varchar(500)  = NULL,
    @FeedbackId     int           = NULL,
    @Response       varchar(500)  = NULL,
    @DonorId        int           = NULL,
    @DateFrom       date          = NULL,
    @DateTo         date          = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         varchar(50)   = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Pattern nvarchar(210) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL
                                          ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    DECLARE @Outcome int = 1, @NewId int = 0, @Allowed int, @Replied varchar(2000), @FoundOrg int;

    -- the organisation a donor names (1, 3): home or accepted, not-deleted membership
    IF @ActionId IN (1, 3) AND ISNULL(@RoleId, 0) <> 2
        SELECT TOP (1) @Allowed = m.OrganizationId
        FROM Donor.fn_UserOrganization(@UserId) AS m
        WHERE m.OrganizationId = @OrganizationId AND m.IsDeleted = 0 AND m.Isaccepted = 1;
    ELSE IF @ActionId = 3
        SET @Allowed = NULLIF(@OrgId, 0);

    IF @ActionId = 1        -- save
    BEGIN
        IF @Allowed IS NULL
           OR @FeedbackTypeId NOT IN (1, 2, 3)
           OR (@EventId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Donor.Event AS e
                                                    WHERE e.EventId = @EventId AND e.OrgId = @Allowed AND e.IsFundRaising = 1 AND e.IsDeleted = 0))
            SET @Outcome = 2;
        ELSE
        BEGIN
            INSERT INTO Donor.Feedback (DonorId, FeedbackTypeId, PostedOn, FeedBack, OrgId, EventId, PostedTime)
            VALUES (@UserId, @FeedbackTypeId, CAST(GETDATE() AS date), LTRIM(RTRIM(@Feedback)), @Allowed, @EventId, CAST(GETDATE() AS time(0)));
            SET @NewId = CAST(SCOPE_IDENTITY() AS int);
        END

        SELECT @Outcome AS Outcome, @NewId AS FeedbackId;
    END
    ELSE IF @ActionId = 2   -- my organisations with Total / Responded
        SELECT o.OrganizationId, ISNULL(o.OrganizationName, '') AS OrganizationName,
               COUNT(f.FeedbackId) AS TotalCount,
               SUM(CASE WHEN f.RespondedBy IS NOT NULL THEN 1 ELSE 0 END) AS RespondedCount
        FROM (SELECT DISTINCT m.OrganizationId FROM Donor.fn_UserOrganization(@UserId) AS m WHERE m.IsDeleted = 0 AND m.Isaccepted = 1) AS g
        INNER JOIN dbo.Organizations AS o ON o.OrganizationId = g.OrganizationId
        LEFT JOIN Donor.Feedback AS f ON f.DonorId = @UserId AND f.OrgId = g.OrganizationId
        GROUP BY o.OrganizationId, o.OrganizationName
        ORDER BY o.OrganizationName, o.OrganizationId;
    ELSE IF @ActionId = 3   -- event picker of an organisation
    BEGIN
        SELECT @Allowed AS OrganizationId WHERE @Allowed IS NOT NULL;

        SELECT e.EventId, e.EventName
        FROM Donor.Event AS e
        WHERE @Allowed IS NOT NULL AND e.OrgId = @Allowed AND e.IsFundRaising = 1 AND e.IsDeleted = 0
        ORDER BY e.EventName, e.EventId;
    END
    ELSE IF @ActionId = 4   -- my feedback (paged)
    BEGIN
        SELECT f.FeedbackId, f.OrgId AS OrganizationId, ISNULL(o.OrganizationName, '') AS OrganizationName, e.EventName, f.FeedbackTypeId,
               CASE f.FeedbackTypeId WHEN 1 THEN 'Appreciation' WHEN 2 THEN 'Improvement' WHEN 3 THEN 'Positive Notes' ELSE '' END AS FeedbackTypeName,
               f.FeedBack AS Feedback, CAST(f.PostedOn AS datetime) + CAST(ISNULL(f.PostedTime, CAST('00:00' AS time)) AS datetime) AS PostedOn,
               f.Response, NULLIF(LTRIM(RTRIM(CONCAT(r.FirstName, ' ', r.LastName))), '') AS RespondedByName, f.RespondedOn
        FROM Donor.Feedback AS f
        LEFT JOIN dbo.Organizations AS o ON o.OrganizationId = f.OrgId
        LEFT JOIN Donor.Event AS e ON e.EventId = f.EventId AND e.OrgId = f.OrgId
        LEFT JOIN dbo.UserDetails AS r ON r.UserId = f.RespondedBy
        WHERE f.DonorId = @UserId
          AND (@OrganizationId IS NULL OR f.OrgId = @OrganizationId)
          AND (@Pattern IS NULL OR e.EventName LIKE @Pattern OR CASE f.FeedbackTypeId WHEN 1 THEN N'Appreciation' WHEN 2 THEN N'Improvement' WHEN 3 THEN N'Positive Notes' ELSE N'' END LIKE @Pattern OR f.FeedBack LIKE @Pattern OR f.Response LIKE @Pattern OR NULLIF(LTRIM(RTRIM(CONCAT(r.FirstName, N' ', r.LastName))), N'') LIKE @Pattern OR CONVERT(nvarchar(10), f.PostedOn, 101) LIKE @Pattern OR CONVERT(nvarchar(10), f.RespondedOn, 101) LIKE @Pattern)
        ORDER BY CASE WHEN @SortDescending = 0 THEN f.PostedOn END DESC,
                 CASE WHEN @SortDescending = 0 THEN f.FeedbackId END DESC,
                 CASE WHEN @SortDescending = 1 THEN f.PostedOn END ASC,
                 f.FeedbackId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT COUNT(1) AS TotalCount
        FROM Donor.Feedback AS f
        LEFT JOIN Donor.Event AS e ON e.EventId = f.EventId AND e.OrgId = f.OrgId
        LEFT JOIN dbo.UserDetails AS r ON r.UserId = f.RespondedBy
        WHERE f.DonorId = @UserId
          AND (@OrganizationId IS NULL OR f.OrgId = @OrganizationId)
          AND (@Pattern IS NULL OR e.EventName LIKE @Pattern OR CASE f.FeedbackTypeId WHEN 1 THEN N'Appreciation' WHEN 2 THEN N'Improvement' WHEN 3 THEN N'Positive Notes' ELSE N'' END LIKE @Pattern OR f.FeedBack LIKE @Pattern OR f.Response LIKE @Pattern OR NULLIF(LTRIM(RTRIM(CONCAT(r.FirstName, N' ', r.LastName))), N'') LIKE @Pattern OR CONVERT(nvarchar(10), f.PostedOn, 101) LIKE @Pattern OR CONVERT(nvarchar(10), f.RespondedOn, 101) LIKE @Pattern)
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId IN (5, 6)   -- Admin: donor summary or feedback list in the filter
    BEGIN
        CREATE TABLE #Rows (FeedbackId int NOT NULL PRIMARY KEY, DonorId int NOT NULL, PostedOn date NULL, IsResponded bit NOT NULL,
                            DonorName varchar(110) NOT NULL);

        INSERT INTO #Rows (FeedbackId, DonorId, PostedOn, IsResponded, DonorName)
        SELECT f.FeedbackId, f.DonorId, f.PostedOn, CASE WHEN f.RespondedBy IS NOT NULL THEN 1 ELSE 0 END,
               ISNULL(LTRIM(RTRIM(CONCAT(u.FirstName, ' ', u.LastName))), '')
        FROM Donor.Feedback AS f
        LEFT JOIN dbo.UserDetails AS u ON u.UserId = f.DonorId
        LEFT JOIN Donor.Event AS ev ON ev.EventId = f.EventId AND f.OrgId = ev.OrgId
        LEFT JOIN dbo.UserDetails AS a ON a.UserId = f.RespondedBy
        WHERE f.OrgId = @OrgId AND @OrgId > 0
          AND (@DateFrom IS NULL OR f.PostedOn >= @DateFrom)
          AND (@DateTo IS NULL OR f.PostedOn <= @DateTo)
          AND (@DonorId IS NULL OR f.DonorId = @DonorId)
          AND (@EventId IS NULL OR f.EventId = @EventId)
          AND (@FeedbackTypeId IS NULL OR f.FeedbackTypeId = @FeedbackTypeId)
          AND (@Pattern IS NULL OR LTRIM(RTRIM(CONCAT(u.FirstName, N' ', u.LastName))) LIKE @Pattern OR LTRIM(RTRIM(CONCAT(u.LastName, N', ', u.FirstName))) LIKE @Pattern
          OR (@ActionId = 6 AND (ev.EventName LIKE @Pattern OR CASE f.FeedbackTypeId WHEN 1 THEN N'Appreciation' WHEN 2 THEN N'Improvement' WHEN 3 THEN N'Positive Notes' ELSE N'' END LIKE @Pattern OR f.FeedBack LIKE @Pattern OR f.Response LIKE @Pattern OR NULLIF(LTRIM(RTRIM(CONCAT(a.FirstName, N' ', a.LastName))), N'') LIKE @Pattern
                                 OR CONVERT(nvarchar(10), f.PostedOn, 101) LIKE @Pattern OR CONVERT(nvarchar(10), f.RespondedOn, 101) LIKE @Pattern)))
        OPTION (RECOMPILE);

        IF @ActionId = 5
        BEGIN
            SELECT x.DonorId, x.DonorName, x.TotalCount, x.RespondedCount
            FROM (SELECT r.DonorId, MAX(r.DonorName) AS DonorName, COUNT(*) AS TotalCount, SUM(CAST(r.IsResponded AS int)) AS RespondedCount
                  FROM #Rows AS r GROUP BY r.DonorId) AS x
            ORDER BY CASE WHEN @SortBy = 'total' AND @SortDescending = 0 THEN x.TotalCount END ASC,
                     CASE WHEN @SortBy = 'total' AND @SortDescending = 1 THEN x.TotalCount END DESC,
                     CASE WHEN ISNULL(@SortBy, '') <> 'total' AND @SortDescending = 0 THEN x.DonorName END ASC,
                     CASE WHEN ISNULL(@SortBy, '') <> 'total' AND @SortDescending = 1 THEN x.DonorName END DESC,
                     x.DonorId
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

            SELECT COUNT(DISTINCT r.DonorId) AS TotalCount FROM #Rows AS r;
        END
        ELSE
        BEGIN
            CREATE TABLE #Page (RowNo int IDENTITY(1, 1) NOT NULL PRIMARY KEY, FeedbackId int NOT NULL);

            INSERT INTO #Page (FeedbackId)
            SELECT r.FeedbackId
            FROM #Rows AS r
            ORDER BY CASE WHEN @SortBy = 'donor' AND @SortDescending = 0 THEN r.DonorName END ASC,
                     CASE WHEN @SortBy = 'donor' AND @SortDescending = 1 THEN r.DonorName END DESC,
                     CASE WHEN ISNULL(@SortBy, '') <> 'donor' AND @SortDescending = 0 THEN r.PostedOn END DESC,
                     CASE WHEN ISNULL(@SortBy, '') <> 'donor' AND @SortDescending = 0 THEN r.FeedbackId END DESC,
                     CASE WHEN ISNULL(@SortBy, '') <> 'donor' AND @SortDescending = 1 THEN r.PostedOn END ASC,
                     r.FeedbackId
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

            SELECT f.FeedbackId, f.DonorId, r.DonorName AS PostedByName, e.EventName, f.FeedbackTypeId,
                   CASE f.FeedbackTypeId WHEN 1 THEN 'Appreciation' WHEN 2 THEN 'Improvement' WHEN 3 THEN 'Positive Notes' ELSE '' END AS FeedbackTypeName,
                   f.FeedBack AS Feedback, CAST(f.PostedOn AS datetime) + CAST(ISNULL(f.PostedTime, CAST('00:00' AS time)) AS datetime) AS PostedOn,
                   f.Response, NULLIF(LTRIM(RTRIM(CONCAT(a.FirstName, ' ', a.LastName))), '') AS RespondedByName, f.RespondedOn,
                   CAST(CASE WHEN f.RespondedBy IS NULL THEN 1 ELSE 0 END AS bit) AS CanReply
            FROM #Page AS p
            INNER JOIN #Rows AS r ON r.FeedbackId = p.FeedbackId
            INNER JOIN Donor.Feedback AS f ON f.FeedbackId = p.FeedbackId
            LEFT JOIN Donor.Event AS e ON e.EventId = f.EventId AND e.OrgId = f.OrgId
            LEFT JOIN dbo.UserDetails AS a ON a.UserId = f.RespondedBy
            ORDER BY p.RowNo;

            SELECT COUNT(1) AS TotalCount FROM #Rows;
        END
    END
    ELSE IF @ActionId = 7   -- donor picker: the donors who posted to the organisation
        SELECT x.DonorId, x.DonorName
        FROM (SELECT DISTINCT f.DonorId, ISNULL(LTRIM(RTRIM(CONCAT(u.FirstName, ' ', u.LastName))), '') AS DonorName
              FROM Donor.Feedback AS f
              LEFT JOIN dbo.UserDetails AS u ON u.UserId = f.DonorId
              WHERE f.OrgId = @OrgId AND @OrgId > 0) AS x
        ORDER BY x.DonorName, x.DonorId;
    ELSE IF @ActionId = 8   -- reply (one per feedback)
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            SELECT @FoundOrg = f.OrgId, @Replied = CASE WHEN f.RespondedBy IS NOT NULL OR NULLIF(LTRIM(RTRIM(f.Response)), '') IS NOT NULL THEN 'Y' END
            FROM Donor.Feedback AS f WITH (UPDLOCK, HOLDLOCK)
            WHERE f.FeedbackId = @FeedbackId AND f.OrgId = @OrgId AND @OrgId > 0;

            IF @FoundOrg IS NULL
                SET @Outcome = 2;
            ELSE IF @Replied IS NOT NULL
                SET @Outcome = 3;
            ELSE
                UPDATE Donor.Feedback SET Response = LTRIM(RTRIM(@Response)), RespondedOn = GETDATE(), RespondedBy = @UserId WHERE FeedbackId = @FeedbackId;

            COMMIT TRANSACTION;
            SELECT @Outcome AS Outcome;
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

GO

-- ============================================================
-- Script: 059_Donor_Survey_SearchAllColumns.sql
-- ============================================================
GO
-- Donor.usp_Survey_Manage (text of 029), Donor.usp_SurveyAnswer_Manage (030), Donor.usp_SurveyReport_Manage (031) and Donor.usp_SurveyShare_Manage (032) version 2: the survey cards, respondents and share pickers are
-- searched on everything they show, not only the start of the survey title, the donor's first or last name or the event name (owner request, same approach as ../2.Script/168).
-- usp_Survey_Manage ActionId 5 (event surveys) and usp_SurveyAnswer_Manage ActionId 3 (My Surveys): the Survey Title and the Event Name of the card. usp_Survey_Manage ActionId 8 (Default Survey tab): the Event Name and
-- the (default) Survey Title. usp_SurveyReport_Manage ActionId 3 (respondents): the donor name (First Last and Last, First) and the Event; ActionId 4 (export) is unchanged (never filtered).
-- usp_SurveyShare_Manage ActionId 1 (donor picker): the donor name (the picker shows the name only); ActionId 2 (group picker): Group Name and Type (Family / Group).
-- The respondents table (ActionId 3) also searches its Answer column (the text, or the chosen option texts, of the one question shown). Not searched: the question text of the summary table (not a paged search).
-- The wildcards of the typed text are escaped. The page and the TotalCount use the same predicate (every list fills one work table with the predicate, then pages and counts it). Nothing else changes: same parameters,
-- result sets, sorting, paging and every other ActionId as in 029, 030, 031 and 032.
-- Cost: contains-match is not SARGable. Each list is scoped first (the organisation of the Admin, the signed-in donor, the one survey), so the scan is bounded by one organisation's surveys, donors or groups. Check the plan on realistic volume.
-- Depends on: 029_Donor_Survey.sql, 030_Donor_SurveyAnswer.sql, 031_Donor_SurveyReport.sql, 032_Donor_SurveyShare.sql. Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_ed.

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Donor.usp_Survey_Manage
    @ActionId       int,
    @UserId         int,
    @OrgId          int           = NULL,
    @RoleId         int           = NULL,
    @SurveyId       int           = NULL,
    @EventId        int           = NULL,
    @SurveyTitle    varchar(100)  = NULL,
    @Questions      Donor.SurveyQuestionList READONLY,
    @Options        Donor.SurveyOptionList READONLY,
    @Image          varchar(100)  = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         varchar(50)   = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Pattern nvarchar(210) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL
                                          ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    DECLARE @Today date = CAST(GETDATE() AS date);
    DECLARE @Outcome int = 1, @Found int, @FoundOrg int, @IsDefault bit, @NewId int = 0, @Previous varchar(100), @DefaultId int;
    DECLARE @Role int = ISNULL(@RoleId, 0);

    SELECT TOP (1) @DefaultId = s.SurveyId
    FROM Survey.SurveyDetails AS s
    WHERE s.IsDefault = 1 AND ISNULL(s.IsDeleted, 0) = 0 AND s.EMSEventId IS NULL
    ORDER BY s.SurveyId;

    -- the caller's survey (2, 3, 4, 9): an Admin's live event survey of his organisation, or the default survey of the SuperAdmin
    IF @ActionId IN (2, 3, 4, 9)
        SELECT @Found = s.SurveyId, @FoundOrg = s.OrgId, @IsDefault = ISNULL(s.IsDefault, 0)
        FROM Survey.SurveyDetails AS s
        WHERE s.SurveyId = @SurveyId AND ISNULL(s.IsDeleted, 0) = 0 AND s.EMSEventId IS NULL
          AND ((@Role = 2 AND ISNULL(s.IsDefault, 0) = 0 AND s.OrgId = @OrgId AND @OrgId > 0)
               OR (@Role = 1 AND s.SurveyId = @DefaultId));

    IF @ActionId IN (1, 2)
    BEGIN
        CREATE TABLE #Map (RowNo int NOT NULL PRIMARY KEY, QuestionId int NOT NULL);

        BEGIN TRY
            BEGIN TRANSACTION;

            IF @ActionId = 1
            BEGIN
                IF @Role = 2
                BEGIN
                    IF NOT EXISTS (SELECT 1 FROM Donor.Event AS e
                                   WHERE e.EventId = @EventId AND e.OrgId = @OrgId AND @OrgId > 0 AND e.IsFundRaising = 1 AND e.IsDeleted = 0 AND e.StatusId IN (2, 3))
                        SET @Outcome = 2;
                    ELSE IF EXISTS (SELECT 1 FROM Survey.SurveyDetails AS s WITH (UPDLOCK, HOLDLOCK)
                                    WHERE s.EventId = @EventId AND s.OrgId = @OrgId AND ISNULL(s.IsDefault, 0) = 0 AND ISNULL(s.IsDeleted, 0) = 0 AND s.EMSEventId IS NULL)
                        SET @Outcome = 4;
                    ELSE IF EXISTS (SELECT 1 FROM Survey.SurveyDetails AS s WITH (UPDLOCK, HOLDLOCK)
                                    WHERE s.OrgId = @OrgId AND s.SurveyTitle = LTRIM(RTRIM(@SurveyTitle)) AND ISNULL(s.IsDefault, 0) = 0 AND ISNULL(s.IsDeleted, 0) = 0 AND s.EMSEventId IS NULL)
                        SET @Outcome = 3;
                END
                ELSE IF @Role = 1
                BEGIN
                    IF @DefaultId IS NOT NULL OR EXISTS (SELECT 1 FROM Survey.SurveyDetails AS s WITH (UPDLOCK, HOLDLOCK) WHERE s.IsDefault = 1 AND ISNULL(s.IsDeleted, 0) = 0 AND s.EMSEventId IS NULL)
                        SET @Outcome = 5;
                END
                ELSE
                    SET @Outcome = 2;

                IF @Outcome = 1
                BEGIN
                    INSERT INTO Survey.SurveyDetails (OrgId, SurveyTitle, ImageName, CreatedBy, CreatedOn, StatusId, IsDeleted, EventId, IsDefault, EMSEventId)
                    VALUES (CASE WHEN @Role = 2 THEN @OrgId ELSE 0 END, LTRIM(RTRIM(@SurveyTitle)), NULL, @UserId, GETDATE(), 0, 0,
                            CASE WHEN @Role = 2 THEN @EventId ELSE 0 END, CASE WHEN @Role = 1 THEN 1 ELSE 0 END, NULL);
                    SET @NewId = CAST(SCOPE_IDENTITY() AS int);

                    MERGE Survey.QuestionDetails AS target
                    USING (SELECT i.RowNo, i.QuestionText, i.QuestionType, i.SortOrder FROM @Questions AS i) AS source
                    ON 1 = 0
                    WHEN NOT MATCHED THEN
                        INSERT (SurveyId, Question, QuestionType, QuestionOptions, IsDeleted, SortOrder)
                        VALUES (@NewId, LTRIM(RTRIM(source.QuestionText)), CAST(source.QuestionType AS varchar(3)), N'', 0, source.SortOrder)
                    OUTPUT source.RowNo, inserted.QuestionId INTO #Map (RowNo, QuestionId);

                    INSERT INTO Donor.SurveyOption (QuestionId, SortOrder, OptionText)
                    SELECT m.QuestionId, o.SortOrder, LTRIM(RTRIM(o.OptionText))
                    FROM @Options AS o
                    INNER JOIN #Map AS m ON m.RowNo = o.RowNo
                    INNER JOIN @Questions AS i ON i.RowNo = o.RowNo AND i.QuestionType IN (2, 3);
                END
            END
            ELSE   -- update
            BEGIN
                DECLARE @Live TABLE (QuestionId int NOT NULL PRIMARY KEY, HasAnswers bit NOT NULL, RowNo int NULL, IsChanged bit NOT NULL DEFAULT 0);

                INSERT INTO @Live (QuestionId, HasAnswers)
                SELECT q.QuestionId, CASE WHEN EXISTS (SELECT 1 FROM Survey.DonorAnsweredDetails AS a WHERE a.QuestionId = q.QuestionId) THEN 1 ELSE 0 END
                FROM Survey.QuestionDetails AS q WITH (UPDLOCK, HOLDLOCK)
                WHERE q.SurveyId = @Found AND ISNULL(q.IsDeleted, 0) = 0;

                IF @Found IS NULL
                   OR EXISTS (SELECT 1 FROM @Questions AS i WHERE i.QuestionId > 0 AND NOT EXISTS (SELECT 1 FROM @Live AS l WHERE l.QuestionId = i.QuestionId))
                    SET @Outcome = 2;
                ELSE IF @IsDefault = 0
                        AND EXISTS (SELECT 1 FROM Survey.SurveyDetails AS s WITH (UPDLOCK, HOLDLOCK)
                                    WHERE s.OrgId = @FoundOrg AND s.SurveyId <> @Found AND s.SurveyTitle = LTRIM(RTRIM(@SurveyTitle))
                                      AND ISNULL(s.IsDefault, 0) = 0 AND ISNULL(s.IsDeleted, 0) = 0 AND s.EMSEventId IS NULL)
                    SET @Outcome = 3;
                ELSE
                BEGIN
                    UPDATE Survey.SurveyDetails SET SurveyTitle = LTRIM(RTRIM(@SurveyTitle)) WHERE SurveyId = @Found;

                    UPDATE l
                    SET l.RowNo = i.RowNo,
                        l.IsChanged = CASE WHEN ISNULL(q.Question, '') COLLATE Latin1_General_CS_AS <> LTRIM(RTRIM(i.QuestionText)) COLLATE Latin1_General_CS_AS
                                             OR ISNULL(q.QuestionType, '') <> CAST(i.QuestionType AS varchar(3))
                                             OR EXISTS (SELECT o.SortOrder, o.OptionText COLLATE Latin1_General_CS_AS FROM Donor.SurveyOption AS o WHERE o.QuestionId = l.QuestionId
                                                        EXCEPT
                                                        SELECT n.SortOrder, LTRIM(RTRIM(n.OptionText)) COLLATE Latin1_General_CS_AS FROM @Options AS n WHERE n.RowNo = i.RowNo AND i.QuestionType IN (2, 3))
                                             OR EXISTS (SELECT n.SortOrder, LTRIM(RTRIM(n.OptionText)) COLLATE Latin1_General_CS_AS FROM @Options AS n WHERE n.RowNo = i.RowNo AND i.QuestionType IN (2, 3)
                                                        EXCEPT
                                                        SELECT o.SortOrder, o.OptionText COLLATE Latin1_General_CS_AS FROM Donor.SurveyOption AS o WHERE o.QuestionId = l.QuestionId)
                                           THEN 1 ELSE 0 END
                    FROM @Live AS l
                    INNER JOIN @Questions AS i ON i.QuestionId = l.QuestionId
                    INNER JOIN Survey.QuestionDetails AS q ON q.QuestionId = l.QuestionId;

                    -- removed or changed answered questions are kept, soft-deleted, for their answers
                    UPDATE q SET q.IsDeleted = 1
                    FROM Survey.QuestionDetails AS q
                    INNER JOIN @Live AS l ON l.QuestionId = q.QuestionId
                    WHERE l.HasAnswers = 1 AND (l.RowNo IS NULL OR l.IsChanged = 1);

                    -- removed unanswered questions are deleted with their options
                    DELETE o FROM Donor.SurveyOption AS o INNER JOIN @Live AS l ON l.QuestionId = o.QuestionId WHERE l.HasAnswers = 0 AND (l.RowNo IS NULL OR l.IsChanged = 1);
                    DELETE q FROM Survey.QuestionDetails AS q INNER JOIN @Live AS l ON l.QuestionId = q.QuestionId WHERE l.HasAnswers = 0 AND l.RowNo IS NULL;

                    -- changed unanswered questions are updated in place (their options were deleted above and are inserted again below)
                    UPDATE q SET q.Question = LTRIM(RTRIM(i.QuestionText)), q.QuestionType = CAST(i.QuestionType AS varchar(3)), q.SortOrder = i.SortOrder
                    FROM Survey.QuestionDetails AS q
                    INNER JOIN @Live AS l ON l.QuestionId = q.QuestionId
                    INNER JOIN @Questions AS i ON i.RowNo = l.RowNo
                    WHERE l.HasAnswers = 0 AND l.IsChanged = 1;

                    INSERT INTO #Map (RowNo, QuestionId)
                    SELECT l.RowNo, l.QuestionId FROM @Live AS l WHERE l.HasAnswers = 0 AND l.IsChanged = 1;

                    -- unchanged questions keep their row and options; only the order follows the editor
                    UPDATE q SET q.SortOrder = i.SortOrder
                    FROM Survey.QuestionDetails AS q
                    INNER JOIN @Live AS l ON l.QuestionId = q.QuestionId
                    INNER JOIN @Questions AS i ON i.RowNo = l.RowNo
                    WHERE l.IsChanged = 0;

                    -- new questions and the new versions of changed answered questions
                    MERGE Survey.QuestionDetails AS target
                    USING (SELECT i.RowNo, i.QuestionText, i.QuestionType, i.SortOrder
                           FROM @Questions AS i
                           WHERE i.QuestionId = 0 OR EXISTS (SELECT 1 FROM @Live AS l WHERE l.RowNo = i.RowNo AND l.HasAnswers = 1 AND l.IsChanged = 1)) AS source
                    ON 1 = 0
                    WHEN NOT MATCHED THEN
                        INSERT (SurveyId, Question, QuestionType, QuestionOptions, IsDeleted, SortOrder)
                        VALUES (@Found, LTRIM(RTRIM(source.QuestionText)), CAST(source.QuestionType AS varchar(3)), N'', 0, source.SortOrder)
                    OUTPUT source.RowNo, inserted.QuestionId INTO #Map (RowNo, QuestionId);

                    INSERT INTO Donor.SurveyOption (QuestionId, SortOrder, OptionText)
                    SELECT m.QuestionId, o.SortOrder, LTRIM(RTRIM(o.OptionText))
                    FROM @Options AS o
                    INNER JOIN #Map AS m ON m.RowNo = o.RowNo
                    INNER JOIN @Questions AS i ON i.RowNo = o.RowNo AND i.QuestionType IN (2, 3);
                END
            END

            COMMIT TRANSACTION;
            IF @ActionId = 1
                SELECT @Outcome AS Outcome, CASE WHEN @Outcome = 1 THEN @NewId ELSE 0 END AS SurveyId;
            ELSE
                SELECT @Outcome AS Outcome;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- delete (soft), refused when answered
    BEGIN
        IF @Found IS NULL OR @Role <> 2
            SET @Outcome = 2;
        ELSE IF EXISTS (SELECT 1 FROM Survey.QuestionDetails AS q INNER JOIN Survey.DonorAnsweredDetails AS a ON a.QuestionId = q.QuestionId WHERE q.SurveyId = @Found)
            SET @Outcome = 6;
        ELSE
            UPDATE Survey.SurveyDetails SET IsDeleted = 1 WHERE SurveyId = @Found;

        SELECT @Outcome AS Outcome;
    END
    ELSE IF @ActionId = 4   -- get by id: header, questions, options
    BEGIN
        SELECT s.SurveyId, s.SurveyTitle, ISNULL(s.EventId, 0) AS EventId, e.EventName, CAST(ISNULL(s.IsDefault, 0) AS bit) AS IsDefault,
               CAST(CASE WHEN NULLIF(LTRIM(RTRIM(s.ImageName)), '') IS NULL THEN 0 ELSE 1 END AS bit) AS HasImage
        FROM Survey.SurveyDetails AS s
        LEFT JOIN Donor.Event AS e ON e.EventId = s.EventId AND e.OrgId = s.OrgId
        WHERE s.SurveyId = @Found;

        SELECT q.QuestionId, ISNULL(q.Question, '') AS QuestionText, ISNULL(TRY_CAST(q.QuestionType AS int), 1) AS QuestionType, q.SortOrder,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM Survey.DonorAnsweredDetails AS a WHERE a.QuestionId = q.QuestionId) THEN 1 ELSE 0 END AS bit) AS HasAnswers
        FROM Survey.QuestionDetails AS q
        WHERE q.SurveyId = @Found AND ISNULL(q.IsDeleted, 0) = 0
        ORDER BY q.SortOrder, q.QuestionId;

        SELECT o.OptionId, o.QuestionId, o.OptionText, o.SortOrder
        FROM Donor.SurveyOption AS o
        INNER JOIN Survey.QuestionDetails AS q ON q.QuestionId = o.QuestionId
        WHERE q.SurveyId = @Found AND ISNULL(q.IsDeleted, 0) = 0
        ORDER BY o.QuestionId, o.SortOrder;
    END
    ELSE IF @ActionId = 5   -- list of the organisation's event surveys (paged)
    BEGIN
        CREATE TABLE #Surveys (SurveyId int NOT NULL PRIMARY KEY, SurveyTitle varchar(100) NOT NULL, EventId int NOT NULL, EventName nvarchar(50) NULL,
                               CreatedOn datetime NULL);

        INSERT INTO #Surveys (SurveyId, SurveyTitle, EventId, EventName, CreatedOn)
        SELECT s.SurveyId, s.SurveyTitle, ISNULL(s.EventId, 0), e.EventName, s.CreatedOn
        FROM Survey.SurveyDetails AS s
        LEFT JOIN Donor.Event AS e ON e.EventId = s.EventId AND e.OrgId = s.OrgId
        WHERE s.OrgId = @OrgId AND @OrgId > 0 AND @Role = 2 AND s.IsDeleted = 0 AND s.IsDefault = 0 AND s.EMSEventId IS NULL
          AND (@Pattern IS NULL OR s.SurveyTitle LIKE @Pattern OR e.EventName LIKE @Pattern)
        OPTION (RECOMPILE);

        CREATE TABLE #Page (RowNo int IDENTITY(1, 1) NOT NULL PRIMARY KEY, SurveyId int NOT NULL);

        INSERT INTO #Page (SurveyId)
        SELECT x.SurveyId
        FROM #Surveys AS x
        ORDER BY CASE WHEN @SortBy = 'event' AND @SortDescending = 0 THEN x.EventName END ASC,
                 CASE WHEN @SortBy = 'event' AND @SortDescending = 1 THEN x.EventName END DESC,
                 CASE WHEN @SortBy = 'created' AND @SortDescending = 0 THEN x.CreatedOn END ASC,
                 CASE WHEN @SortBy = 'created' AND @SortDescending = 1 THEN x.CreatedOn END DESC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('event', 'created') AND @SortDescending = 0 THEN x.SurveyTitle END ASC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('event', 'created') AND @SortDescending = 1 THEN x.SurveyTitle END DESC,
                 x.SurveyId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT x.SurveyId, x.SurveyTitle, x.EventId, x.EventName,
               CAST(CASE WHEN NULLIF(LTRIM(RTRIM(s.ImageName)), '') IS NULL THEN 0 ELSE 1 END AS bit) AS HasImage,
               ISNULL(qc.QuestionCount, 0) AS QuestionCount, ISNULL(ac.AnsweredCount, 0) AS AnsweredCount,
               CAST(CASE WHEN ISNULL(ac.AnsweredCount, 0) = 0 THEN 1 ELSE 0 END AS bit) AS CanDelete
        FROM #Page AS p
        INNER JOIN #Surveys AS x ON x.SurveyId = p.SurveyId
        INNER JOIN Survey.SurveyDetails AS s ON s.SurveyId = x.SurveyId
        OUTER APPLY (SELECT COUNT(*) AS QuestionCount FROM Survey.QuestionDetails AS q WHERE q.SurveyId = x.SurveyId AND ISNULL(q.IsDeleted, 0) = 0) AS qc
        OUTER APPLY (SELECT COUNT(*) AS AnsweredCount
                     FROM (SELECT DISTINCT a.DonorId, a.EventId
                           FROM Survey.QuestionDetails AS q
                           INNER JOIN Survey.DonorAnsweredDetails AS a ON a.QuestionId = q.QuestionId
                           WHERE q.SurveyId = x.SurveyId AND a.EMSEventId IS NULL AND a.ParticipantId IS NULL) AS r) AS ac
        ORDER BY p.RowNo;

        SELECT COUNT(1) AS TotalCount FROM #Surveys;
    END
    ELSE IF @ActionId = 6   -- event picker of the builder
        SELECT e.EventId, e.EventName
        FROM Donor.Event AS e
        WHERE e.OrgId = @OrgId AND @OrgId > 0 AND @Role = 2 AND e.IsFundRaising = 1 AND e.IsDeleted = 0 AND e.StatusId IN (2, 3)
          AND NOT EXISTS (SELECT 1 FROM Survey.SurveyDetails AS s
                          WHERE s.EventId = e.EventId AND s.OrgId = e.OrgId AND s.IsDeleted = 0 AND s.IsDefault = 0 AND s.EMSEventId IS NULL)
        ORDER BY e.EventName, e.EventId;
    ELSE IF @ActionId = 7   -- the default survey id
        SELECT CASE WHEN @Role = 1 THEN ISNULL(@DefaultId, 0) ELSE 0 END AS SurveyId;
    ELSE IF @ActionId = 8   -- Default Survey tab: the organisation's events with answers to the default survey
    BEGIN
        CREATE TABLE #Answered (EventId int NOT NULL PRIMARY KEY, EventName nvarchar(50) NOT NULL, RespondentCount int NOT NULL);

        INSERT INTO #Answered (EventId, EventName, RespondentCount)
        SELECT e.EventId, e.EventName, COUNT(DISTINCT a.DonorId)
        FROM Survey.QuestionDetails AS q
        INNER JOIN Survey.DonorAnsweredDetails AS a ON a.QuestionId = q.QuestionId
        INNER JOIN Donor.Event AS e ON e.EventId = a.EventId
        WHERE q.SurveyId = @DefaultId AND @Role = 2 AND @OrgId > 0 AND e.OrgId = @OrgId AND a.EMSEventId IS NULL AND a.ParticipantId IS NULL
          AND (@Pattern IS NULL OR e.EventName LIKE @Pattern OR (SELECT sd.SurveyTitle FROM Survey.SurveyDetails AS sd WHERE sd.SurveyId = @DefaultId) LIKE @Pattern)
        GROUP BY e.EventId, e.EventName
        OPTION (RECOMPILE);

        SELECT @DefaultId AS SurveyId, s.SurveyTitle, x.EventId, x.EventName,
               CAST(CASE WHEN NULLIF(LTRIM(RTRIM(s.ImageName)), '') IS NULL THEN 0 ELSE 1 END AS bit) AS HasImage, x.RespondentCount
        FROM #Answered AS x
        INNER JOIN Survey.SurveyDetails AS s ON s.SurveyId = @DefaultId
        ORDER BY CASE WHEN @SortDescending = 0 THEN x.EventName END ASC,
                 CASE WHEN @SortDescending = 1 THEN x.EventName END DESC,
                 x.EventId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(1) AS TotalCount FROM #Answered;
    END
    ELSE IF @ActionId = 9   -- set the image name
    BEGIN
        IF @Found IS NULL
            SET @Outcome = 2;
        ELSE
        BEGIN
            SELECT @Previous = NULLIF(LTRIM(RTRIM(s.ImageName)), '') FROM Survey.SurveyDetails AS s WHERE s.SurveyId = @Found;
            UPDATE Survey.SurveyDetails SET ImageName = @Image WHERE SurveyId = @Found;
        END

        SELECT @Outcome AS Outcome, CASE WHEN @Outcome = 1 THEN @Previous END AS PreviousFileName;
    END
    ELSE IF @ActionId = 10  -- the image name for a read, by role
    BEGIN
        DECLARE @Orgs TABLE (OrganizationId int NOT NULL PRIMARY KEY);

        IF @Role NOT IN (1, 2)
            INSERT INTO @Orgs (OrganizationId)
            SELECT DISTINCT m.OrganizationId
            FROM Donor.fn_UserOrganization(@UserId) AS m
            INNER JOIN dbo.Organizations AS o ON o.OrganizationId = m.OrganizationId
            WHERE m.IsDeleted = 0 AND m.Isaccepted = 1 AND m.Issubscribed = 1
              AND o.IsDMSAccess = 1 AND (o.DMSStartDate IS NULL OR o.DMSStartDate <= @Today) AND o.DMSEndDate >= @Today;

        SELECT NULLIF(LTRIM(RTRIM(s.ImageName)), '') AS FileName
        FROM Survey.SurveyDetails AS s
        WHERE s.SurveyId = @SurveyId AND ISNULL(s.IsDeleted, 0) = 0 AND s.EMSEventId IS NULL AND NULLIF(LTRIM(RTRIM(s.ImageName)), '') IS NOT NULL
          AND ((@Role = 2 AND ((ISNULL(s.IsDefault, 0) = 0 AND s.OrgId = @OrgId AND @OrgId > 0) OR s.SurveyId = @DefaultId))
               OR (@Role = 1 AND s.SurveyId = @DefaultId)
               OR (@Role NOT IN (1, 2)
                   AND (s.SurveyId = @DefaultId
                        OR EXISTS (SELECT 1 FROM Donor.Event AS e INNER JOIN @Orgs AS g ON g.OrganizationId = e.OrgId
                                   WHERE e.EventId = s.EventId AND e.OrgId = s.OrgId AND e.IsFundRaising = 1 AND e.IsDeleted = 0 AND e.StatusId <> 4)
                        OR EXISTS (SELECT 1 FROM Survey.QuestionDetails AS q INNER JOIN Survey.DonorAnsweredDetails AS a ON a.QuestionId = q.QuestionId
                                   WHERE q.SurveyId = s.SurveyId AND a.DonorId = @UserId AND a.EMSEventId IS NULL AND a.ParticipantId IS NULL)
                        OR EXISTS (SELECT 1 FROM Survey.DonorSurveySharedDetails AS d WHERE d.SurveyId = s.SurveyId AND d.DonorId = @UserId AND ISNULL(d.IsDeleted, 0) = 0))));
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END

GO

CREATE OR ALTER PROCEDURE Donor.usp_SurveyAnswer_Manage
    @ActionId       int,
    @UserId         int,
    @OrgId          int           = NULL,
    @RoleId         int           = NULL,
    @SurveyId       int           = NULL,
    @EventId        int           = NULL,
    @Answers        Donor.SurveyAnswerList READONLY,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         varchar(50)   = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Pattern nvarchar(210) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL
                                          ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    DECLARE @Today date = CAST(GETDATE() AS date);
    DECLARE @Outcome int = 1, @EventOrgId int, @Kind int, @DefaultOn int, @EventOn int, @Offered int, @Allowed int;
    DECLARE @Orgs TABLE (OrganizationId int NOT NULL PRIMARY KEY);

    -- the survey offered for a visible event (1, 2): the event's switch, the organisation's setting, a live survey with a live question
    IF @ActionId IN (1, 2)
    BEGIN
        INSERT INTO @Orgs (OrganizationId)
        SELECT DISTINCT m.OrganizationId
        FROM Donor.fn_UserOrganization(@UserId) AS m
        INNER JOIN dbo.Organizations AS o ON o.OrganizationId = m.OrganizationId
        WHERE m.IsDeleted = 0 AND m.Isaccepted = 1 AND m.Issubscribed = 1
          AND o.IsDMSAccess = 1 AND (o.DMSStartDate IS NULL OR o.DMSStartDate <= @Today) AND o.DMSEndDate >= @Today;

        SELECT @EventOrgId = e.OrgId
        FROM Donor.Event AS e
        WHERE e.EventId = @EventId AND e.IsDeleted = 0 AND e.IsFundRaising = 1 AND e.StatusId <> 4
          AND e.OrgId IN (SELECT g.OrganizationId FROM @Orgs AS g);

        IF @EventOrgId IS NOT NULL
        BEGIN
            SELECT @Kind = ISNULL(fs.IsEventSurvey, 0) FROM Donor.EventFundRaisingStatus AS fs WHERE fs.OrgId = @EventOrgId AND fs.EventId = @EventId;
            SELECT @DefaultOn = ISNULL(r.Isdefault, 0), @EventOn = ISNULL(r.Isevent, 0)
            FROM Survey.SurveySetting AS r
            WHERE r.OrgId = @EventOrgId AND ISNULL(r.Isdeleted, 0) = 0;

            IF ISNULL(@Kind, 0) = 1 AND ISNULL(@EventOn, 1) = 1
                SELECT TOP (1) @Offered = s.SurveyId
                FROM Survey.SurveyDetails AS s
                WHERE s.EventId = @EventId AND s.OrgId = @EventOrgId AND s.IsDeleted = 0 AND s.IsDefault = 0 AND s.EMSEventId IS NULL
                ORDER BY s.SurveyId;
            ELSE IF ISNULL(@Kind, 0) <> 1 AND ISNULL(@DefaultOn, 1) = 1
                SELECT TOP (1) @Offered = s.SurveyId
                FROM Survey.SurveyDetails AS s
                WHERE s.IsDefault = 1 AND s.IsDeleted = 0 AND s.EMSEventId IS NULL
                ORDER BY s.SurveyId;

            IF @Offered IS NOT NULL
               AND NOT EXISTS (SELECT 1 FROM Survey.QuestionDetails AS q WHERE q.SurveyId = @Offered AND ISNULL(q.IsDeleted, 0) = 0)
                SET @Offered = NULL;
        END
    END

    IF @ActionId = 1        -- the survey offered for an event
    BEGIN
        IF @Offered IS NOT NULL
           AND EXISTS (SELECT 1 FROM Survey.QuestionDetails AS q
                       INNER JOIN Survey.DonorAnsweredDetails AS a ON a.QuestionId = q.QuestionId
                       WHERE q.SurveyId = @Offered AND a.DonorId = @UserId AND a.EventId = @EventId AND a.EMSEventId IS NULL AND a.ParticipantId IS NULL)
            SET @Offered = NULL;

        SELECT @EventId AS EventId WHERE @EventOrgId IS NOT NULL;

        SELECT s.SurveyId, s.SurveyTitle, @EventId AS EventId, e.EventName,
               CAST(CASE WHEN NULLIF(LTRIM(RTRIM(s.ImageName)), '') IS NULL THEN 0 ELSE 1 END AS bit) AS HasImage
        FROM Survey.SurveyDetails AS s
        INNER JOIN Donor.Event AS e ON e.EventId = @EventId
        WHERE s.SurveyId = @Offered;

        SELECT q.QuestionId, ISNULL(q.Question, '') AS QuestionText, ISNULL(TRY_CAST(q.QuestionType AS int), 1) AS QuestionType, CAST(0 AS bit) AS IsRemoved
        FROM Survey.QuestionDetails AS q
        WHERE q.SurveyId = @Offered AND ISNULL(q.IsDeleted, 0) = 0
        ORDER BY q.SortOrder, q.QuestionId;

        SELECT o.OptionId, o.QuestionId, o.OptionText
        FROM Donor.SurveyOption AS o
        INNER JOIN Survey.QuestionDetails AS q ON q.QuestionId = o.QuestionId
        WHERE q.SurveyId = @Offered AND ISNULL(q.IsDeleted, 0) = 0
        ORDER BY o.QuestionId, o.SortOrder;
    END
    ELSE IF @ActionId = 2   -- save the answers
    BEGIN
        DECLARE @Given TABLE (QuestionId int NOT NULL PRIMARY KEY, QuestionType int NOT NULL, TextCount int NOT NULL, OptionCount int NOT NULL,
                              AnswerText varchar(100) NULL);
        DECLARE @Saved TABLE (AnswerId int NOT NULL, QuestionId int NOT NULL PRIMARY KEY);

        BEGIN TRY
            BEGIN TRANSACTION;

            IF @SurveyId = @Offered
                SET @Allowed = @Offered;
            ELSE
                SELECT @Allowed = s.SurveyId
                FROM Survey.SurveyDetails AS s
                INNER JOIN Donor.Event AS e ON e.EventId = s.EventId AND e.OrgId = s.OrgId
                WHERE s.SurveyId = @SurveyId AND s.EventId = @EventId AND s.IsDeleted = 0 AND s.IsDefault = 0 AND s.EMSEventId IS NULL
                  AND e.IsDeleted = 0 AND e.IsFundRaising = 1
                  AND EXISTS (SELECT 1 FROM Survey.DonorSurveySharedDetails AS d WHERE d.SurveyId = s.SurveyId AND d.DonorId = @UserId AND ISNULL(d.IsDeleted, 0) = 0);

            INSERT INTO @Given (QuestionId, QuestionType, TextCount, OptionCount, AnswerText)
            SELECT a.QuestionId, ISNULL(TRY_CAST(q.QuestionType AS int), 1),
                   SUM(CASE WHEN NULLIF(LTRIM(RTRIM(a.AnswerText)), '') IS NOT NULL THEN 1 ELSE 0 END),
                   SUM(CASE WHEN a.OptionId IS NOT NULL THEN 1 ELSE 0 END),
                   MAX(NULLIF(LTRIM(RTRIM(a.AnswerText)), ''))
            FROM @Answers AS a
            INNER JOIN Survey.QuestionDetails AS q ON q.QuestionId = a.QuestionId AND q.SurveyId = @Allowed AND ISNULL(q.IsDeleted, 0) = 0
            GROUP BY a.QuestionId, q.QuestionType;

            IF @Allowed IS NULL
               OR NOT EXISTS (SELECT 1 FROM @Answers)
               OR (SELECT COUNT(DISTINCT a.QuestionId) FROM @Answers AS a) <> (SELECT COUNT(*) FROM @Given)
               OR EXISTS (SELECT 1 FROM @Answers AS a WHERE a.OptionId IS NOT NULL
                            AND NOT EXISTS (SELECT 1 FROM Donor.SurveyOption AS o WHERE o.OptionId = a.OptionId AND o.QuestionId = a.QuestionId))
                SET @Outcome = 2;
            ELSE IF EXISTS (SELECT 1 FROM Survey.QuestionDetails AS q
                            INNER JOIN Survey.DonorAnsweredDetails AS a WITH (UPDLOCK, HOLDLOCK) ON a.QuestionId = q.QuestionId
                            WHERE q.SurveyId = @Allowed AND a.DonorId = @UserId AND a.EventId = @EventId AND a.EMSEventId IS NULL AND a.ParticipantId IS NULL)
                SET @Outcome = 7;
            ELSE IF EXISTS (SELECT 1 FROM @Given AS g WHERE g.QuestionType = 2 AND g.OptionCount > 1)
                SET @Outcome = 9;
            ELSE IF EXISTS (SELECT 1 FROM @Given AS g
                            WHERE (g.QuestionType = 1 AND (g.TextCount <> 1 OR g.OptionCount > 0))
                               OR (g.QuestionType IN (2, 3) AND (g.TextCount > 0 OR g.OptionCount = 0)))
                SET @Outcome = 8;
            ELSE
            BEGIN
                INSERT INTO Survey.DonorAnsweredDetails (QuestionId, DonorId, Answer, IsDeleted, EventId, EMSEventId, ParticipantId)
                OUTPUT inserted.AnswerId, inserted.QuestionId INTO @Saved (AnswerId, QuestionId)
                SELECT g.QuestionId, @UserId, CASE WHEN g.QuestionType = 1 THEN g.AnswerText ELSE '' END, 0, @EventId, NULL, NULL
                FROM @Given AS g;

                INSERT INTO Donor.SurveyAnswerOption (AnswerId, OptionId)
                SELECT DISTINCT v.AnswerId, a.OptionId
                FROM @Answers AS a
                INNER JOIN @Saved AS v ON v.QuestionId = a.QuestionId
                WHERE a.OptionId IS NOT NULL;
            END

            COMMIT TRANSACTION;
            SELECT @Outcome AS Outcome;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- my answered surveys (paged)
    BEGIN
        CREATE TABLE #Mine (SurveyId int NOT NULL, EventId int NOT NULL, SurveyTitle varchar(100) NOT NULL, EventName nvarchar(50) NULL,
                            PRIMARY KEY (SurveyId, EventId));

        INSERT INTO #Mine (SurveyId, EventId, SurveyTitle, EventName)
        SELECT DISTINCT s.SurveyId, ISNULL(a.EventId, 0), s.SurveyTitle, e.EventName
        FROM Survey.DonorAnsweredDetails AS a
        INNER JOIN Survey.QuestionDetails AS q ON q.QuestionId = a.QuestionId
        INNER JOIN Survey.SurveyDetails AS s ON s.SurveyId = q.SurveyId
        LEFT JOIN Donor.Event AS e ON e.EventId = a.EventId
        WHERE a.DonorId = @UserId AND a.EMSEventId IS NULL AND a.ParticipantId IS NULL
          AND s.IsDeleted = 0 AND s.EMSEventId IS NULL
          AND (@Pattern IS NULL OR s.SurveyTitle LIKE @Pattern OR e.EventName LIKE @Pattern)
        OPTION (RECOMPILE);

        SELECT x.SurveyId, x.SurveyTitle, x.EventId, x.EventName,
               CAST(CASE WHEN NULLIF(LTRIM(RTRIM(s.ImageName)), '') IS NULL THEN 0 ELSE 1 END AS bit) AS HasImage
        FROM #Mine AS x
        INNER JOIN Survey.SurveyDetails AS s ON s.SurveyId = x.SurveyId
        ORDER BY CASE WHEN @SortBy = 'title' AND @SortDescending = 0 THEN x.SurveyTitle END ASC,
                 CASE WHEN @SortBy = 'title' AND @SortDescending = 1 THEN x.SurveyTitle END DESC,
                 CASE WHEN ISNULL(@SortBy, '') <> 'title' AND @SortDescending = 0 THEN x.EventName END ASC,
                 CASE WHEN ISNULL(@SortBy, '') <> 'title' AND @SortDescending = 1 THEN x.EventName END DESC,
                 x.SurveyId, x.EventId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(1) AS TotalCount FROM #Mine;
    END
    ELSE IF @ActionId = 4   -- my answers of one survey and event (read only)
    BEGIN
        DECLARE @Mine TABLE (AnswerId int NOT NULL PRIMARY KEY, QuestionId int NOT NULL, Answer varchar(100) NOT NULL);

        INSERT INTO @Mine (AnswerId, QuestionId, Answer)
        SELECT a.AnswerId, a.QuestionId, a.Answer
        FROM Survey.DonorAnsweredDetails AS a
        INNER JOIN Survey.QuestionDetails AS q ON q.QuestionId = a.QuestionId
        INNER JOIN Survey.SurveyDetails AS s ON s.SurveyId = q.SurveyId
        WHERE a.DonorId = @UserId AND a.EventId = @EventId AND q.SurveyId = @SurveyId AND a.EMSEventId IS NULL AND a.ParticipantId IS NULL
          AND s.IsDeleted = 0 AND s.EMSEventId IS NULL;

        SELECT s.SurveyId, s.SurveyTitle, @EventId AS EventId, e.EventName,
               CAST(CASE WHEN NULLIF(LTRIM(RTRIM(s.ImageName)), '') IS NULL THEN 0 ELSE 1 END AS bit) AS HasImage
        FROM Survey.SurveyDetails AS s
        LEFT JOIN Donor.Event AS e ON e.EventId = @EventId
        WHERE s.SurveyId = @SurveyId AND EXISTS (SELECT 1 FROM @Mine);

        SELECT q.QuestionId, ISNULL(q.Question, '') AS QuestionText, ISNULL(TRY_CAST(q.QuestionType AS int), 1) AS QuestionType,
               CAST(ISNULL(q.IsDeleted, 0) AS bit) AS IsRemoved
        FROM Survey.QuestionDetails AS q
        WHERE q.SurveyId = @SurveyId AND EXISTS (SELECT 1 FROM @Mine)
          AND (ISNULL(q.IsDeleted, 0) = 0 OR q.QuestionId IN (SELECT m.QuestionId FROM @Mine AS m))
        ORDER BY q.SortOrder, q.QuestionId;

        SELECT o.OptionId, o.QuestionId, o.OptionText
        FROM Donor.SurveyOption AS o
        INNER JOIN Survey.QuestionDetails AS q ON q.QuestionId = o.QuestionId
        WHERE q.SurveyId = @SurveyId AND EXISTS (SELECT 1 FROM @Mine)
          AND (ISNULL(q.IsDeleted, 0) = 0 OR q.QuestionId IN (SELECT m.QuestionId FROM @Mine AS m))
        ORDER BY o.QuestionId, o.SortOrder;

        SELECT m.QuestionId, CASE WHEN x.OptionId IS NULL THEN NULLIF(m.Answer, '') END AS AnswerText, x.OptionId
        FROM @Mine AS m
        LEFT JOIN Donor.SurveyAnswerOption AS x ON x.AnswerId = m.AnswerId
        ORDER BY m.QuestionId, x.OptionId;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END

GO

CREATE OR ALTER PROCEDURE Donor.usp_SurveyReport_Manage
    @ActionId       int,
    @UserId         int,
    @OrgId          int           = NULL,
    @RoleId         int           = NULL,
    @SurveyId       int           = NULL,
    @EventId        int           = NULL,
    @QuestionId     int           = NULL,
    @OptionId       int           = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         varchar(50)   = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Pattern nvarchar(210) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL
                                          ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    DECLARE @Role int = ISNULL(@RoleId, 0), @DefaultId int, @Found int, @IsDefault bit, @ScopeOrg int;

    SELECT TOP (1) @DefaultId = s.SurveyId
    FROM Survey.SurveyDetails AS s
    WHERE s.IsDefault = 1 AND ISNULL(s.IsDeleted, 0) = 0 AND s.EMSEventId IS NULL
    ORDER BY s.SurveyId;

    IF @ActionId = 1        -- survey picker
    BEGIN
        SELECT x.SurveyId, x.SurveyTitle, x.IsDefault
        FROM
        (
            SELECT s.SurveyId, s.SurveyTitle, CAST(0 AS bit) AS IsDefault
            FROM Survey.SurveyDetails AS s
            WHERE @Role = 2 AND @OrgId > 0 AND s.OrgId = @OrgId AND s.IsDeleted = 0 AND s.IsDefault = 0 AND s.EMSEventId IS NULL
            UNION ALL
            SELECT s.SurveyId, s.SurveyTitle, CAST(1 AS bit)
            FROM Survey.SurveyDetails AS s
            WHERE s.SurveyId = @DefaultId
              AND (@Role = 1
                   OR (@Role = 2 AND @OrgId > 0
                       AND EXISTS (SELECT 1 FROM Survey.QuestionDetails AS q
                                   INNER JOIN Survey.DonorAnsweredDetails AS a ON a.QuestionId = q.QuestionId
                                   INNER JOIN Donor.Event AS e ON e.EventId = a.EventId
                                   WHERE q.SurveyId = @DefaultId AND e.OrgId = @OrgId AND a.EMSEventId IS NULL AND a.ParticipantId IS NULL)))
        ) AS x
        ORDER BY x.IsDefault, x.SurveyTitle, x.SurveyId;
        RETURN;
    END

    IF @ActionId NOT IN (2, 3, 4)
        THROW 50001, 'Unknown ActionId.', 1;

    SELECT @Found = s.SurveyId, @IsDefault = ISNULL(s.IsDefault, 0)
    FROM Survey.SurveyDetails AS s
    WHERE s.SurveyId = @SurveyId AND ISNULL(s.IsDeleted, 0) = 0 AND s.EMSEventId IS NULL
      AND ((@Role = 2 AND ((ISNULL(s.IsDefault, 0) = 0 AND s.OrgId = @OrgId AND @OrgId > 0) OR s.SurveyId = @DefaultId))
           OR (@Role = 1 AND s.SurveyId = @DefaultId));

    SET @ScopeOrg = CASE WHEN @Role = 2 AND @IsDefault = 1 THEN @OrgId END;

    -- every answer in scope (any event), then the answers of the chosen event
    CREATE TABLE #All (AnswerId int NOT NULL PRIMARY KEY, QuestionId int NOT NULL, DonorId int NOT NULL, EventId int NOT NULL, Answer varchar(100) NOT NULL);

    INSERT INTO #All (AnswerId, QuestionId, DonorId, EventId, Answer)
    SELECT a.AnswerId, a.QuestionId, a.DonorId, ISNULL(a.EventId, 0), a.Answer
    FROM Survey.QuestionDetails AS q
    INNER JOIN Survey.DonorAnsweredDetails AS a ON a.QuestionId = q.QuestionId
    LEFT JOIN Donor.Event AS e ON e.EventId = a.EventId
    WHERE q.SurveyId = @Found AND a.EMSEventId IS NULL AND a.ParticipantId IS NULL
      AND (@ScopeOrg IS NULL OR e.OrgId = @ScopeOrg);

    CREATE TABLE #Ans (AnswerId int NOT NULL PRIMARY KEY, QuestionId int NOT NULL, DonorId int NOT NULL, EventId int NOT NULL, Answer varchar(100) NOT NULL);

    INSERT INTO #Ans (AnswerId, QuestionId, DonorId, EventId, Answer)
    SELECT x.AnswerId, x.QuestionId, x.DonorId, x.EventId, x.Answer FROM #All AS x WHERE @EventId IS NULL OR x.EventId = @EventId;

    IF @ActionId IN (2, 4)  -- the summary: header, events, questions, options
    BEGIN
        CREATE TABLE #Questions (QuestionId int NOT NULL PRIMARY KEY, AnsweredCount int NOT NULL);

        INSERT INTO #Questions (QuestionId, AnsweredCount)
        SELECT q.QuestionId, ISNULL(c.AnsweredCount, 0)
        FROM Survey.QuestionDetails AS q
        OUTER APPLY (SELECT COUNT(*) AS AnsweredCount FROM (SELECT DISTINCT n.DonorId, n.EventId FROM #Ans AS n WHERE n.QuestionId = q.QuestionId) AS r) AS c
        WHERE q.SurveyId = @Found
          AND (ISNULL(q.IsDeleted, 0) = 0 OR EXISTS (SELECT 1 FROM #All AS x WHERE x.QuestionId = q.QuestionId))
          AND (@ActionId = 4 OR @QuestionId IS NULL OR q.QuestionId = @QuestionId);

        SELECT s.SurveyId, s.SurveyTitle FROM Survey.SurveyDetails AS s WHERE s.SurveyId = @Found;

        SELECT e.EventId, e.EventName
        FROM (SELECT DISTINCT x.EventId FROM #All AS x) AS d
        INNER JOIN Donor.Event AS e ON e.EventId = d.EventId
        ORDER BY e.EventName, e.EventId;

        SELECT q.QuestionId, ISNULL(q.Question, '') AS QuestionText, ISNULL(TRY_CAST(q.QuestionType AS int), 1) AS QuestionType,
               CAST(ISNULL(q.IsDeleted, 0) AS bit) AS IsRemoved, t.AnsweredCount
        FROM #Questions AS t
        INNER JOIN Survey.QuestionDetails AS q ON q.QuestionId = t.QuestionId
        ORDER BY CASE WHEN ISNULL(q.IsDeleted, 0) = 0 THEN 0 ELSE 1 END, q.SortOrder, q.QuestionId;

        SELECT o.OptionId, o.QuestionId, o.OptionText, ISNULL(c.AnsweredCount, 0) AS AnsweredCount,
               CAST(CASE WHEN t.AnsweredCount = 0 THEN 0 ELSE ROUND(ISNULL(c.AnsweredCount, 0) * 100.0 / t.AnsweredCount, 2) END AS decimal(5, 2)) AS Percentage
        FROM #Questions AS t
        INNER JOIN Donor.SurveyOption AS o ON o.QuestionId = t.QuestionId
        OUTER APPLY (SELECT COUNT(*) AS AnsweredCount
                     FROM (SELECT DISTINCT n.DonorId, n.EventId
                           FROM #Ans AS n
                           INNER JOIN Donor.SurveyAnswerOption AS x ON x.AnswerId = n.AnswerId
                           WHERE x.OptionId = o.OptionId) AS r) AS c
        ORDER BY o.QuestionId, o.SortOrder;
    END

    IF @ActionId IN (3, 4)  -- the respondents and their answers
    BEGIN
        CREATE TABLE #Resp (RowNo int IDENTITY(1, 1) NOT NULL, DonorId int NOT NULL, EventId int NOT NULL, DonorName varchar(110) NOT NULL,
                            EventName nvarchar(50) NULL, PRIMARY KEY (DonorId, EventId));
        CREATE TABLE #Page (RowNo int IDENTITY(1, 1) NOT NULL PRIMARY KEY, DonorId int NOT NULL, EventId int NOT NULL);

        INSERT INTO #Resp (DonorId, EventId, DonorName, EventName)
        SELECT d.DonorId, d.EventId, ISNULL(LTRIM(RTRIM(CONCAT(u.FirstName, ' ', u.LastName))), ''), e.EventName
        FROM (SELECT DISTINCT n.DonorId, n.EventId
              FROM #Ans AS n
              WHERE (@ActionId = 4 OR @QuestionId IS NULL OR n.QuestionId = @QuestionId)
                AND (@ActionId = 4 OR @OptionId IS NULL
                     OR EXISTS (SELECT 1 FROM Donor.SurveyAnswerOption AS x WHERE x.AnswerId = n.AnswerId AND x.OptionId = @OptionId))) AS d
        LEFT JOIN dbo.UserDetails AS u ON u.UserId = d.DonorId
        LEFT JOIN Donor.Event AS e ON e.EventId = d.EventId
        WHERE @ActionId = 4 OR @Pattern IS NULL OR LTRIM(RTRIM(CONCAT(u.FirstName, N' ', u.LastName))) LIKE @Pattern OR LTRIM(RTRIM(CONCAT(u.LastName, N', ', u.FirstName))) LIKE @Pattern OR e.EventName LIKE @Pattern
           OR (@QuestionId IS NOT NULL AND EXISTS (SELECT 1 FROM #Ans AS a2
                                                    WHERE a2.DonorId = d.DonorId AND a2.EventId = d.EventId AND a2.QuestionId = @QuestionId
                                                      AND ((NOT EXISTS (SELECT 1 FROM Donor.SurveyAnswerOption AS ax WHERE ax.AnswerId = a2.AnswerId) AND a2.Answer LIKE @Pattern)
                                                           OR EXISTS (SELECT 1 FROM Donor.SurveyAnswerOption AS ax INNER JOIN Donor.SurveyOption AS ao ON ao.OptionId = ax.OptionId
                                                                      WHERE ax.AnswerId = a2.AnswerId AND ao.OptionText LIKE @Pattern))));

        IF @ActionId = 3
            SELECT @Found AS SurveyId WHERE @Found IS NOT NULL;

        IF @ActionId = 3
            INSERT INTO #Page (DonorId, EventId)
            SELECT r.DonorId, r.EventId
            FROM #Resp AS r
            ORDER BY CASE WHEN @SortBy = 'event' AND @SortDescending = 0 THEN r.EventName END ASC,
                     CASE WHEN @SortBy = 'event' AND @SortDescending = 1 THEN r.EventName END DESC,
                     CASE WHEN ISNULL(@SortBy, '') <> 'event' AND @SortDescending = 0 THEN r.DonorName END ASC,
                     CASE WHEN ISNULL(@SortBy, '') <> 'event' AND @SortDescending = 1 THEN r.DonorName END DESC,
                     r.DonorId, r.EventId
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
        ELSE
            INSERT INTO #Page (DonorId, EventId)
            SELECT TOP (10000) r.DonorId, r.EventId FROM #Resp AS r ORDER BY r.DonorName, r.DonorId, r.EventId;

        SELECT r.DonorId, r.DonorName, r.EventId, r.EventName
        FROM #Page AS p
        INNER JOIN #Resp AS r ON r.DonorId = p.DonorId AND r.EventId = p.EventId
        ORDER BY p.RowNo;

        IF @ActionId = 3
            SELECT COUNT(1) AS TotalCount FROM #Resp;

        SELECT n.DonorId, n.EventId, n.QuestionId, CASE WHEN x.OptionId IS NULL THEN NULLIF(n.Answer, '') END AS AnswerText, x.OptionId
        FROM #Page AS p
        INNER JOIN #Ans AS n ON n.DonorId = p.DonorId AND n.EventId = p.EventId
        LEFT JOIN Donor.SurveyAnswerOption AS x ON x.AnswerId = n.AnswerId
        ORDER BY p.RowNo, n.QuestionId, x.OptionId;
    END
END

GO

CREATE OR ALTER PROCEDURE Donor.usp_SurveyShare_Manage
    @ActionId       int,
    @UserId         int,
    @OrgId          int           = NULL,
    @RoleId         int           = NULL,
    @SurveyId       int           = NULL,
    @Donors         Donor.IdList READONLY,
    @Groups         Donor.IdList READONLY,
    @Recipients     Donor.SurveyShareRecipientList READONLY,
    @TokenHash      char(64)      = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         varchar(50)   = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Pattern nvarchar(210) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL
                                          ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    DECLARE @Outcome int = 1, @Found int, @Hash binary(32), @LinkId int, @LinkSurvey int, @LinkDonor int, @LinkOrg int, @Count int = 0;
    DECLARE @Members TABLE (DonorId int NOT NULL PRIMARY KEY);

    -- the survey of 1 to 4: a live event survey of the Admin's organisation
    IF @ActionId IN (1, 2, 3, 4)
    BEGIN
        SELECT @Found = s.SurveyId
        FROM Survey.SurveyDetails AS s
        WHERE s.SurveyId = @SurveyId AND ISNULL(@RoleId, 0) = 2 AND @OrgId > 0 AND s.OrgId = @OrgId
          AND s.IsDeleted = 0 AND s.IsDefault = 0 AND s.EMSEventId IS NULL;

        -- the eligible donors: accepted, not-deleted Donor members with an active account
        IF @Found IS NOT NULL
            INSERT INTO @Members (DonorId)
            SELECT m.UserId
            FROM Donor.fn_OrganizationMember(@OrgId) AS m
            WHERE m.IsDeleted = 0 AND m.IsAccountDeleted = 0 AND m.Isaccepted = 1 AND m.RoleId = 3;
    END

    IF @ActionId = 1        -- donor picker
    BEGIN
        CREATE TABLE #Donors (DonorId int NOT NULL PRIMARY KEY, DonorName varchar(110) NOT NULL);

        INSERT INTO #Donors (DonorId, DonorName)
        SELECT u.UserId, ISNULL(LTRIM(RTRIM(CONCAT(u.FirstName, ' ', u.LastName))), '')
        FROM @Members AS m
        INNER JOIN dbo.UserDetails AS u ON u.UserId = m.DonorId
        WHERE NOT EXISTS (SELECT 1 FROM Survey.DonorSurveySharedDetails AS d WHERE d.SurveyId = @Found AND d.DonorId = m.DonorId AND ISNULL(d.IsDeleted, 0) = 0)
          AND (@Pattern IS NULL OR LTRIM(RTRIM(CONCAT(u.FirstName, N' ', u.LastName))) LIKE @Pattern OR LTRIM(RTRIM(CONCAT(u.LastName, N', ', u.FirstName))) LIKE @Pattern);

        SELECT x.DonorId, x.DonorName
        FROM #Donors AS x
        ORDER BY CASE WHEN @SortDescending = 0 THEN x.DonorName END ASC,
                 CASE WHEN @SortDescending = 1 THEN x.DonorName END DESC,
                 x.DonorId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(1) AS TotalCount FROM #Donors;
    END
    ELSE IF @ActionId = 2   -- group picker
    BEGIN
        CREATE TABLE #Groups (GroupId int NOT NULL PRIMARY KEY, GroupName varchar(100) NOT NULL, IsFamilyGroup bit NOT NULL);

        INSERT INTO #Groups (GroupId, GroupName, IsFamilyGroup)
        SELECT g.GroupId, g.GroupName, CAST(ISNULL(g.IsFamilyGroup, 0) AS bit)
        FROM Donor.GroupsDetails AS g
        WHERE @Found IS NOT NULL AND g.OrgId = @OrgId AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL) AND (g.IsOptionCGroup = 0 OR g.IsOptionCGroup IS NULL)
          AND NOT EXISTS (SELECT 1 FROM Survey.GroupSurveySharedDetails AS s WHERE s.SurveyId = @Found AND s.GroupId = g.GroupId AND ISNULL(s.IsDeleted, 0) = 0)
          AND (@Pattern IS NULL OR g.GroupName LIKE @Pattern OR CASE WHEN ISNULL(g.IsFamilyGroup, 0) = 1 THEN N'Family' ELSE N'Group' END LIKE @Pattern);

        SELECT x.GroupId, x.GroupName, x.IsFamilyGroup
        FROM #Groups AS x
        ORDER BY CASE WHEN @SortDescending = 0 THEN x.GroupName END ASC,
                 CASE WHEN @SortDescending = 1 THEN x.GroupName END DESC,
                 x.GroupId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(1) AS TotalCount FROM #Groups;
    END
    ELSE IF @ActionId IN (3, 4)
    BEGIN
        DECLARE @Chosen TABLE (GroupId int NOT NULL PRIMARY KEY);

        INSERT INTO @Chosen (GroupId)
        SELECT DISTINCT g.GroupId
        FROM @Groups AS c
        INNER JOIN Donor.GroupsDetails AS g ON g.GroupId = c.Id
        WHERE @Found IS NOT NULL AND g.OrgId = @OrgId AND (g.IsDeleted = 0 OR g.IsDeleted IS NULL) AND (g.IsOptionCGroup = 0 OR g.IsOptionCGroup IS NULL);

        IF @Found IS NULL
           OR EXISTS (SELECT 1 FROM @Donors AS d WHERE NOT EXISTS (SELECT 1 FROM @Members AS m WHERE m.DonorId = d.Id))
           OR (SELECT COUNT(*) FROM @Chosen) <> (SELECT COUNT(DISTINCT c.Id) FROM @Groups AS c)
           OR (@ActionId = 4 AND EXISTS (SELECT 1 FROM @Recipients AS r WHERE NOT EXISTS (SELECT 1 FROM @Members AS m WHERE m.DonorId = r.DonorId)))
            SET @Outcome = 2;

        IF @ActionId = 3    -- resolve the recipients
        BEGIN
            SELECT @Outcome AS Outcome;

            SELECT x.DonorId
            FROM
            (
                SELECT d.Id AS DonorId FROM @Donors AS d
                UNION
                SELECT gm.DonorId
                FROM @Chosen AS c
                INNER JOIN Donor.DonorGroupMembers AS gm ON gm.GroupId = c.GroupId
                WHERE gm.StatusId = 2 AND ISNULL(gm.IsGroupMemberExit, 0) = 0 AND (gm.IsDeleted = 0 OR gm.IsDeleted IS NULL) AND ISNULL(gm.Issubscribed, 1) = 1
            ) AS x
            INNER JOIN @Members AS m ON m.DonorId = x.DonorId
            WHERE @Outcome = 1
              AND NOT EXISTS (SELECT 1 FROM Survey.DonorSurveySharedDetails AS s WHERE s.SurveyId = @Found AND s.DonorId = x.DonorId AND ISNULL(s.IsDeleted, 0) = 0)
            ORDER BY x.DonorId;
        END
        ELSE                -- share
        BEGIN
            DECLARE @New TABLE (DonorId int NOT NULL PRIMARY KEY, TokenHash char(64) NOT NULL);

            BEGIN TRY
                BEGIN TRANSACTION;

                IF @Outcome = 1
                BEGIN
                    INSERT INTO @New (DonorId, TokenHash)
                    SELECT r.DonorId, r.TokenHash
                    FROM @Recipients AS r
                    WHERE NOT EXISTS (SELECT 1 FROM Survey.DonorSurveySharedDetails AS s WITH (UPDLOCK, HOLDLOCK) WHERE s.SurveyId = @Found AND s.DonorId = r.DonorId);

                    INSERT INTO Survey.DonorSurveySharedDetails (SurveyId, DonorId, IsRead, IsDeleted)
                    SELECT @Found, n.DonorId, 0, 0 FROM @New AS n;

                    INSERT INTO Donor.SurveyShareLink (TokenHash, SurveyId, OrgId, DonorId, SharedBy, CreatedOn)
                    SELECT CONVERT(binary(32), n.TokenHash, 2), @Found, @OrgId, n.DonorId, @UserId, SYSDATETIME() FROM @New AS n;

                    SET @Count = (SELECT COUNT(*) FROM @New);

                    INSERT INTO Survey.GroupSurveySharedDetails (SurveyId, GroupId, IsDeleted)
                    SELECT @Found, c.GroupId, 0
                    FROM @Chosen AS c
                    WHERE NOT EXISTS (SELECT 1 FROM Survey.GroupSurveySharedDetails AS s WITH (UPDLOCK, HOLDLOCK) WHERE s.SurveyId = @Found AND s.GroupId = c.GroupId);
                END

                COMMIT TRANSACTION;
                SELECT @Outcome AS Outcome, @Count AS RecipientCount;
            END TRY
            BEGIN CATCH
                IF @@TRANCOUNT > 0
                    ROLLBACK TRANSACTION;

                THROW;
            END CATCH
        END
    END
    ELSE IF @ActionId IN (5, 6)
    BEGIN
        SET @Hash = CONVERT(binary(32), @TokenHash, 2);

        -- a valid link: the survey live, its event not deleted, the share row not deleted
        SELECT @LinkId = l.ShareLinkId, @LinkSurvey = l.SurveyId, @LinkDonor = l.DonorId, @LinkOrg = l.OrgId
        FROM Donor.SurveyShareLink AS l
        INNER JOIN Survey.SurveyDetails AS s ON s.SurveyId = l.SurveyId AND s.OrgId = l.OrgId
        INNER JOIN Donor.Event AS e ON e.EventId = s.EventId AND e.OrgId = s.OrgId
        INNER JOIN Survey.DonorSurveySharedDetails AS d ON d.SurveyId = l.SurveyId AND d.DonorId = l.DonorId
        WHERE l.TokenHash = @Hash AND s.IsDeleted = 0 AND s.EMSEventId IS NULL AND e.IsDeleted = 0 AND ISNULL(d.IsDeleted, 0) = 0;

        IF @ActionId = 5    -- resolve (anonymous): the two names only
            SELECT s.SurveyTitle, ISNULL(o.OrganizationName, '') AS OrganizationName
            FROM Survey.SurveyDetails AS s
            LEFT JOIN dbo.Organizations AS o ON o.OrganizationId = s.OrgId
            WHERE s.SurveyId = @LinkSurvey AND @LinkId IS NOT NULL;
        ELSE                -- open (the recipient only)
        BEGIN
            IF @LinkId IS NOT NULL AND @LinkDonor = @UserId
                UPDATE Survey.DonorSurveySharedDetails SET IsRead = 1 WHERE SurveyId = @LinkSurvey AND DonorId = @UserId;

            SELECT s.SurveyId, s.EventId
            FROM Survey.SurveyDetails AS s
            WHERE s.SurveyId = @LinkSurvey AND @LinkId IS NOT NULL AND @LinkDonor = @UserId;
        END
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END

GO

GO

-- ============================================================
-- Script: 060_Donor_Report_SearchAllColumns.sql
-- ============================================================
GO
-- Donor.usp_DonorReport_Manage (text of 038), Donor.usp_DonationReport_Manage (035), Donor.usp_FailedDonationReport_Manage (036) and Donor.usp_GroupReport_Manage (037) version 2: the report grids are searched on
-- every column they show, not only the start of the donor's first or last name, e-mail, group, event or category (owner request, same approach as ../2.Script/168).
-- usp_DonorReport_Manage ActionId 2 (Donor List): the donor name (Last, First and First Last), Gender, Email, Phone Number (also masked), Address, City, State, Zip Code, Invited On, Group Associated, Donated Events,
-- Associated (Below 1 Year, 1 Year, n Years) and Funds Donated ($). ActionId 3 (Top Donors): the name, Phone Number, Email, Estimated Gifts Value and Funds Raised.
-- usp_DonationReport_Manage ActionId 1 to 4: the donor name, Email, Phone Number, Event Name, Category Name (organisation donations), Group Name (where the layout shows it), Relation Name (Donation By Family), Donated On,
-- Amount, and by kind: Donated As (cash / online reports) or Gift Type, Gift Quantity and Is Inkind (gift reports).
-- usp_FailedDonationReport_Manage: the donor name, Email, Phone Number, Event or Category, Group Name, Donated On, Failed Reason, Amount and by ActionId: Payment Type and Payment Status (Online) or Check Number (Check).
-- usp_GroupReport_Manage ActionId 2 (Donor Groups): Group Name, Group Type (Family Groups / Friends Groups), Group Purpose, Active Members and Inactive Members.
-- The wildcards of the typed text are escaped. The page and the TotalCount use the same predicate (each report fills one work table with the predicate, then pages and totals it). Nothing else changes: same parameters,
-- result sets, sorting, paging and every other ActionId as in 038, 035, 036 and 037. Dates are searched as MM/DD/YYYY and amounts as $1,234.50, the way the grids show them.
-- Cost: contains-match is not SARGable. Each report is scoped first (the organisation's members and donations, the organisation's groups), the date range filters stay in front, and the filter runs once on the work set.
-- The donation reports read Donor.fn_OrganizationDonation for the organisation, the largest set of the Donor service (all donations of an organisation in the chosen dates): check the plan on realistic volume.
-- Depends on: 038_Donor_DonorReportGroupScope.sql, 035_Donor_DonationReport.sql, 036_Donor_FailedDonationReport.sql, 037_Donor_GroupReport.sql. Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_ed.

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE Donor.usp_DonorReport_Manage
    @ActionId         int,
    @OrgId            int,
    @UserId           int,
    @StateId          int            = NULL,
    @IsDeleted        bit            = NULL,
    @EventsFrom       int            = NULL,
    @EventsTo         int            = NULL,
    @AmountFrom       decimal(18, 2) = NULL,
    @AmountTo         decimal(18, 2) = NULL,
    @AssociationYears int            = NULL,
    @DateFrom         date           = NULL,
    @DateTo           date           = NULL,
    @PageNumber       int            = 1,
    @PageSize         int            = 10,
    @Search           nvarchar(100)  = NULL,
    @SortBy           varchar(50)    = NULL,
    @SortDescending   bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Pattern nvarchar(210) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL
                                          ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    DECLARE @Today date = CAST(GETDATE() AS date);
    DECLARE @DateToNext datetime = CASE WHEN @DateTo IS NULL THEN NULL ELSE DATEADD(DAY, 1, CAST(@DateTo AS datetime)) END;

    IF @ActionId NOT IN (1, 2, 3)
        THROW 50001, 'Unknown ActionId.', 1;

    -- what every donor gave to the organisation (counted donations only): money, gift estimates, distinct events
    CREATE TABLE #Given (DonorId int NOT NULL PRIMARY KEY, Funds decimal(18, 2) NOT NULL, Gifts decimal(18, 2) NOT NULL, EventCount int NOT NULL);

    INSERT INTO #Given (DonorId, Funds, Gifts, EventCount)
    SELECT x.DonorId, SUM(CASE WHEN x.DonationTypeId <> 2 THEN x.Amount ELSE 0 END), SUM(CASE WHEN x.DonationTypeId = 2 THEN x.Amount ELSE 0 END),
           COUNT(DISTINCT CASE WHEN x.IsOrgDonation = 0 THEN x.EventId END)
    FROM Donor.fn_OrganizationDonation(@OrgId) AS x
    WHERE x.DonorId > 0
    GROUP BY x.DonorId;

    IF @ActionId IN (1, 2)
    BEGIN
        -- the listed members: role 2 or 3 with Donor access; an OptionC user only when he gave (legacy)
        CREATE TABLE #Member (DonorId int NOT NULL PRIMARY KEY, IsOptionCUser bit NOT NULL, IsDeleted bit NOT NULL, MemberSince datetime NULL,
                              AssociationYears int NOT NULL);

        INSERT INTO #Member (DonorId, IsOptionCUser, IsDeleted, MemberSince, AssociationYears)
        SELECT m.UserId, CAST(CASE WHEN m.IsHome = 1 THEN ISNULL(u.IsOptionCUser, 0) ELSE ISNULL(r.IsOptionCUser, 0) END AS bit),
               CAST(CASE WHEN m.IsDeleted = 1 OR m.IsAccountDeleted = 1 THEN 1 ELSE 0 END AS bit), m.MemberSince,
               CASE WHEN m.MemberSince IS NULL THEN 0
                    ELSE DATEDIFF(YEAR, m.MemberSince, @Today) - CASE WHEN DATEADD(YEAR, DATEDIFF(YEAR, m.MemberSince, @Today), CAST(m.MemberSince AS date)) > @Today THEN 1 ELSE 0 END END
        FROM Donor.fn_OrganizationMember(@OrgId) AS m
        INNER JOIN dbo.UserDetails AS u ON u.UserId = m.UserId
        LEFT JOIN Donor.Ref_DonorDetails AS r ON r.Ref_DonorId = m.RefId AND m.IsHome = 0
        WHERE m.RoleId IN (2, 3) AND m.IsDMSAccess = 1;

        DELETE mb FROM #Member AS mb WHERE mb.IsOptionCUser = 1 AND NOT EXISTS (SELECT 1 FROM #Given AS g WHERE g.DonorId = mb.DonorId);

        UPDATE #Member SET AssociationYears = 0 WHERE AssociationYears < 0;
    END

    IF @ActionId = 1        -- filter bounds
    BEGIN
        SELECT (SELECT COUNT(1) FROM Donor.Event AS e WHERE e.OrgId = @OrgId AND e.IsDeleted = 0) AS EventsCount,
               ISNULL((SELECT MAX(g.Funds) FROM #Given AS g INNER JOIN #Member AS mb ON mb.DonorId = g.DonorId), 0) AS MaxAmountDonated,
               ISNULL((SELECT MAX(mb.AssociationYears) FROM #Member AS mb), 0) AS YearCount;
    END
    ELSE IF @ActionId = 2   -- Donor List
    BEGIN
        SELECT mb.DonorId,
               CASE WHEN ISNULL(u.LastName, '') = '' THEN ISNULL(u.FirstName, '') ELSE CONCAT(u.LastName, ', ', u.FirstName) END AS DonorName,
               mb.IsOptionCUser,
               CASE WHEN ISNULL(u.Gender, 0) IN (0, 1) THEN 'Male' WHEN u.Gender = 2 THEN 'Female' ELSE 'Others' END AS GenderName,
               ISNULL(u.Email, '') AS Email, ISNULL(u.PhoneNumber, '') AS PhoneNumber, ISNULL(u.PhysicalAddress1, '') AS Address,
               ISNULL(u.PhysicalCity, '') AS City, ISNULL(st.StateName, '') AS StateName, ISNULL(u.PhysicalZipCode, '') AS ZipCode,
               mb.MemberSince AS InvitedOn, ISNULL(gc.GroupCount, 0) AS GroupCount, ISNULL(g.EventCount, 0) AS DonatedEventCount,
               mb.AssociationYears, ISNULL(g.Funds, 0) AS FundsDonated
        INTO #List
        FROM #Member AS mb
        INNER JOIN dbo.UserDetails AS u ON u.UserId = mb.DonorId
        LEFT JOIN #Given AS g ON g.DonorId = mb.DonorId
        LEFT JOIN dbo.States_Full AS st ON st.ID = u.PhysicalState
        OUTER APPLY (SELECT COUNT(1) AS GroupCount
                     FROM Donor.DonorGroupMembers AS gm
                     INNER JOIN Donor.GroupsDetails AS gd ON gd.GroupId = gm.GroupId
                     WHERE gm.DonorId = mb.DonorId AND gm.StatusId = 2 AND ISNULL(gm.IsGroupMemberExit, 0) = 0 AND ISNULL(gm.IsDeleted, 0) = 0
                       AND gd.OrgId = @OrgId AND ISNULL(gd.IsDeleted, 0) = 0 AND ISNULL(gd.IsOptionCGroup, 0) = 0) AS gc
        WHERE (@IsDeleted IS NULL OR mb.IsDeleted = @IsDeleted)
          AND (@StateId IS NULL OR u.PhysicalState = @StateId)
          AND (@EventsFrom IS NULL OR ISNULL(g.EventCount, 0) >= @EventsFrom)
          AND (@EventsTo IS NULL OR ISNULL(g.EventCount, 0) <= @EventsTo)
          AND (@AmountFrom IS NULL OR ISNULL(g.Funds, 0) >= @AmountFrom)
          AND (@AmountTo IS NULL OR ISNULL(g.Funds, 0) <= @AmountTo)
          AND (@AssociationYears IS NULL OR mb.AssociationYears = @AssociationYears)
          AND (@DateFrom IS NULL OR mb.MemberSince >= @DateFrom)
          AND (@DateToNext IS NULL OR mb.MemberSince < @DateToNext)
          AND (@Pattern IS NULL OR CASE WHEN ISNULL(u.LastName, N'') = N'' THEN ISNULL(u.FirstName, N'') ELSE CONCAT(u.LastName, N', ', u.FirstName) END LIKE @Pattern OR CONCAT(u.FirstName, N' ', u.LastName) LIKE @Pattern OR CASE WHEN ISNULL(u.Gender, 0) IN (0, 1) THEN N'Male' WHEN u.Gender = 2 THEN N'Female' ELSE N'Others' END LIKE @Pattern OR u.Email LIKE @Pattern OR (u.PhoneNumber LIKE @Pattern OR (LEN(u.PhoneNumber) = 10 AND u.PhoneNumber NOT LIKE N'%[^0-9]%' AND (N'(' + LEFT(u.PhoneNumber, 3) + N') ' + SUBSTRING(u.PhoneNumber, 4, 3) + N'-' + RIGHT(u.PhoneNumber, 4)) LIKE @Pattern))
               OR u.PhysicalAddress1 LIKE @Pattern OR u.PhysicalCity LIKE @Pattern OR st.StateName LIKE @Pattern OR u.PhysicalZipCode LIKE @Pattern
               OR CONVERT(nvarchar(10), mb.MemberSince, 101) LIKE @Pattern OR CAST(ISNULL(gc.GroupCount, 0) AS nvarchar(20)) LIKE @Pattern OR CAST(ISNULL(g.EventCount, 0) AS nvarchar(20)) LIKE @Pattern OR CASE WHEN mb.AssociationYears < 1 THEN N'Below 1 Year' WHEN mb.AssociationYears = 1 THEN N'1 Year' ELSE CAST(mb.AssociationYears AS nvarchar(10)) + N' Years' END LIKE @Pattern OR (N'$' + CONVERT(nvarchar(40), CAST(ISNULL(g.Funds, 0) AS money), 1)) LIKE @Pattern)
        OPTION (RECOMPILE);

        SELECT l.DonorId, l.DonorName, l.IsOptionCUser, l.GenderName, l.Email, l.PhoneNumber, l.Address, l.City, l.StateName, l.ZipCode, l.InvitedOn,
               l.GroupCount, l.DonatedEventCount, l.AssociationYears, l.FundsDonated
        FROM #List AS l
        ORDER BY CASE WHEN @SortBy = 'joined' AND @SortDescending = 0 THEN l.InvitedOn END ASC,
                 CASE WHEN @SortBy = 'joined' AND @SortDescending = 1 THEN l.InvitedOn END DESC,
                 CASE WHEN @SortBy = 'events' AND @SortDescending = 0 THEN l.DonatedEventCount END ASC,
                 CASE WHEN @SortBy = 'events' AND @SortDescending = 1 THEN l.DonatedEventCount END DESC,
                 CASE WHEN @SortBy = 'amount' AND @SortDescending = 0 THEN l.FundsDonated END ASC,
                 CASE WHEN @SortBy = 'amount' AND @SortDescending = 1 THEN l.FundsDonated END DESC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('joined', 'events', 'amount') AND @SortDescending = 0 THEN l.DonorName END ASC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('joined', 'events', 'amount') AND @SortDescending = 1 THEN l.DonorName END DESC,
                 l.DonorId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(1) AS TotalCount, ISNULL(SUM(l.FundsDonated), 0) AS TotalAmount FROM #List AS l;
    END
    ELSE                    -- 3 Top Donors
    BEGIN
        SELECT g.DonorId,
               CASE WHEN ISNULL(u.LastName, '') = '' THEN ISNULL(u.FirstName, '') ELSE CONCAT(u.LastName, ', ', u.FirstName) END AS DonorName,
               ISNULL(u.PhoneNumber, '') AS PhoneNumber, u.Email, g.Gifts AS EstimatedGiftsValue, g.Funds AS FundsRaised
        INTO #Top
        FROM #Given AS g
        INNER JOIN dbo.UserDetails AS u ON u.UserId = g.DonorId
        WHERE ISNULL(u.Email, '') <> ''
          AND (@Pattern IS NULL OR CASE WHEN ISNULL(u.LastName, N'') = N'' THEN ISNULL(u.FirstName, N'') ELSE CONCAT(u.LastName, N', ', u.FirstName) END LIKE @Pattern OR CONCAT(u.FirstName, N' ', u.LastName) LIKE @Pattern OR (u.PhoneNumber LIKE @Pattern OR (LEN(u.PhoneNumber) = 10 AND u.PhoneNumber NOT LIKE N'%[^0-9]%' AND (N'(' + LEFT(u.PhoneNumber, 3) + N') ' + SUBSTRING(u.PhoneNumber, 4, 3) + N'-' + RIGHT(u.PhoneNumber, 4)) LIKE @Pattern)) OR u.Email LIKE @Pattern OR (N'$' + CONVERT(nvarchar(40), CAST(g.Gifts AS money), 1)) LIKE @Pattern OR (N'$' + CONVERT(nvarchar(40), CAST(g.Funds AS money), 1)) LIKE @Pattern)
        OPTION (RECOMPILE);

        SELECT t.DonorId, t.DonorName, t.PhoneNumber, t.Email, t.EstimatedGiftsValue, t.FundsRaised
        FROM #Top AS t
        ORDER BY CASE WHEN @SortBy = 'funds' AND @SortDescending = 0 THEN t.FundsRaised END ASC,
                 CASE WHEN @SortBy = 'funds' AND @SortDescending = 1 THEN t.FundsRaised END DESC,
                 CASE WHEN @SortBy = 'gifts' AND @SortDescending = 0 THEN t.EstimatedGiftsValue END ASC,
                 CASE WHEN @SortBy = 'gifts' AND @SortDescending = 1 THEN t.EstimatedGiftsValue END DESC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('funds', 'gifts') AND @SortDescending = 0 THEN t.DonorName END ASC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('funds', 'gifts') AND @SortDescending = 1 THEN t.DonorName END DESC,
                 t.DonorId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(1) AS TotalCount, ISNULL(SUM(t.FundsRaised), 0) AS TotalFunds, ISNULL(SUM(t.EstimatedGiftsValue), 0) AS TotalGifts FROM #Top AS t;
    END
END

GO

CREATE OR ALTER PROCEDURE Donor.usp_DonationReport_Manage
    @ActionId       int,
    @OrgId          int,
    @UserId         int,
    @Kind           int           = 1,
    @DonorTypeId    int           = 1,
    @EventId        int           = NULL,
    @EventStatusId  int           = NULL,
    @CategoryId     int           = NULL,
    @GroupId        int           = NULL,
    @DonorId        int           = NULL,
    @DateFrom       date          = NULL,
    @DateTo         date          = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         varchar(50)   = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Pattern nvarchar(210) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL
                                          ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    DECLARE @Today date = CAST(GETDATE() AS date);
    DECLARE @DateToNext datetime = CASE WHEN @DateTo IS NULL THEN NULL ELSE DATEADD(DAY, 1, CAST(@DateTo AS datetime)) END;
    DECLARE @Found bit = 1;

    IF @ActionId NOT IN (1, 2, 3, 4)
        THROW 50001, 'Unknown ActionId.', 1;

    IF @ActionId = 1 AND @EventId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Donor.Event AS e WHERE e.EventId = @EventId AND e.OrgId = @OrgId)
        SET @Found = 0;
    ELSE IF @ActionId = 2 AND @CategoryId IS NOT NULL
            AND NOT EXISTS (SELECT 1 FROM Donor.OrgDonationPurposeCategory AS c WHERE c.CategoryId = @CategoryId AND c.OrgId IN (@OrgId, -1))
        SET @Found = 0;
    ELSE IF @ActionId = 3 AND NOT EXISTS (SELECT 1 FROM Donor.GroupsDetails AS g
                                          WHERE g.GroupId = @GroupId AND g.OrgId = @OrgId AND ISNULL(g.IsDeleted, 0) = 0
                                            AND ISNULL(g.IsOptionCGroup, 0) = 0 AND g.IsFamilyGroup = 1)
        SET @Found = 0;
    ELSE IF @ActionId = 4 AND NOT EXISTS (SELECT 1 FROM Donor.fn_OrganizationMember(@OrgId) AS m WHERE m.UserId = @DonorId)
        SET @Found = 0;

    SELECT @Found AS Found;

    SELECT x.SourceId, x.RecordId, x.LineId, x.DonorId,
           CASE WHEN u.UserId IS NULL THEN '' WHEN ISNULL(u.LastName, '') = '' THEN ISNULL(u.FirstName, '') ELSE CONCAT(u.LastName, ', ', u.FirstName) END AS DonorName,
           ISNULL(u.Email, '') AS Email, ISNULL(u.PhoneNumber, '') AS PhoneNumber, x.EventId, CAST(ISNULL(ev.EventName, '') AS nvarchar(200)) AS EventName,
           x.IsOrgDonation, x.CategoryId, ISNULL(cat.CategoryName, '') AS CategoryName, x.GroupId, ISNULL(g.GroupName, '') AS GroupName,
           CASE WHEN x.DonationTypeId = 2 THEN '' ELSE CASE x.DonationTypeId WHEN 1 THEN 'By Cash' WHEN 3 THEN 'By Check' WHEN 4 THEN 'By CC' WHEN 5 THEN 'By eCheck' ELSE '-' END END AS DonatedAs,
           x.IsInKind,
           CAST(CASE WHEN x.DonationTypeId <> 2 THEN '' WHEN x.IsInKind = 1 THEN ISNULL(it.ItemName, '') ELSE ISNULL(x.GiftType, '') END AS nvarchar(100)) AS GiftType,
           x.Quantity, x.DonatedOn, x.Amount,
           CAST('' AS varchar(50)) AS RelationName
    INTO #Rows
    FROM Donor.fn_OrganizationDonation(@OrgId) AS x
    LEFT JOIN Donor.Event AS ev ON ev.EventId = x.EventId AND x.IsOrgDonation = 0
    LEFT JOIN Donor.OrgDonationPurposeCategory AS cat ON cat.CategoryId = x.CategoryId AND x.IsOrgDonation = 1
    LEFT JOIN Donor.EventItem AS it ON it.ItemId = x.ItemId
    LEFT JOIN dbo.UserDetails AS u ON u.UserId = x.DonorId
    LEFT JOIN Donor.GroupsDetails AS g ON g.GroupId = x.GroupId AND x.GroupId > 0
    WHERE @Found = 1
      AND ((@Kind = 1 AND x.DonationTypeId <> 2) OR (@Kind = 2 AND x.DonationTypeId = 2))
      AND (@DateFrom IS NULL OR x.DonatedOn >= @DateFrom)
      AND (@DateToNext IS NULL OR x.DonatedOn < @DateToNext)
      AND ((@ActionId = 1 AND x.IsOrgDonation = 0 AND x.DonorTypeId = @DonorTypeId
            AND (@EventId IS NULL OR x.EventId = @EventId)
            AND (@EventStatusId IS NULL OR CASE WHEN ev.StatusId = 2 AND ev.EndDate < @Today THEN 3 ELSE ev.StatusId END = @EventStatusId))
        OR (@ActionId = 2 AND x.IsOrgDonation = 1 AND x.DonorTypeId = @DonorTypeId AND (@CategoryId IS NULL OR x.CategoryId = @CategoryId))
        OR (@ActionId = 3 AND x.DonorTypeId = 2 AND x.GroupId = @GroupId)
        OR (@ActionId = 4 AND x.DonorId = @DonorId))
      AND (@Pattern IS NULL
        OR CASE WHEN ISNULL(u.LastName, N'') = N'' THEN ISNULL(u.FirstName, N'') ELSE CONCAT(u.LastName, N', ', u.FirstName) END LIKE @Pattern OR CONCAT(u.FirstName, N' ', u.LastName) LIKE @Pattern OR u.Email LIKE @Pattern OR (u.PhoneNumber LIKE @Pattern OR (LEN(u.PhoneNumber) = 10 AND u.PhoneNumber NOT LIKE N'%[^0-9]%' AND (N'(' + LEFT(u.PhoneNumber, 3) + N') ' + SUBSTRING(u.PhoneNumber, 4, 3) + N'-' + RIGHT(u.PhoneNumber, 4)) LIKE @Pattern))
        OR (@ActionId IN (1, 3, 4) AND ev.EventName LIKE @Pattern)
        OR (@ActionId IN (2, 3, 4) AND cat.CategoryName LIKE @Pattern)
        OR (@ActionId IN (1, 2) AND @DonorTypeId = 2 AND g.GroupName LIKE @Pattern) OR (@ActionId = 4 AND g.GroupName LIKE @Pattern)
        OR (@ActionId = 3 AND (SELECT TOP (1) rt.RelationType FROM Donor.DonorGroupMembers AS gm INNER JOIN dbo.RelationTypes AS rt ON rt.RelationId = gm.RelationType WHERE gm.GroupId = @GroupId AND gm.DonorId = x.DonorId ORDER BY ISNULL(gm.IsDeleted, 0), gm.GMemberId DESC) LIKE @Pattern)
        OR CONVERT(nvarchar(10), x.DonatedOn, 101) LIKE @Pattern OR (N'$' + CONVERT(nvarchar(40), CAST(x.Amount AS money), 1)) LIKE @Pattern
        OR (@Kind = 1 AND CASE x.DonationTypeId WHEN 1 THEN N'By Cash' WHEN 3 THEN N'By Check' WHEN 4 THEN N'By CC' WHEN 5 THEN N'By eCheck' END LIKE @Pattern)
        OR (@Kind = 2 AND (CASE WHEN x.IsInKind = 1 THEN it.ItemName ELSE x.GiftType END LIKE @Pattern OR CAST(x.Quantity AS nvarchar(20)) LIKE @Pattern OR (@ActionId = 1 AND CASE WHEN x.IsInKind = 1 THEN N'Yes' ELSE N'No' END LIKE @Pattern))))
    OPTION (RECOMPILE);

    IF @ActionId = 1        -- Event Based: grouped by event (and group), fixed order
        SELECT r.SourceId, r.RecordId, r.LineId, r.DonorId, r.DonorName, r.Email, r.PhoneNumber, r.EventId, r.EventName, r.IsOrgDonation, r.CategoryId,
               r.CategoryName, r.GroupId, r.GroupName, r.DonatedAs, r.IsInKind, r.GiftType, r.Quantity, r.DonatedOn, r.Amount,
               SUM(r.Amount) OVER (PARTITION BY r.EventId) AS EventTotal, SUM(r.Amount) OVER (PARTITION BY r.EventId, r.GroupId) AS GroupTotal
        FROM #Rows AS r
        ORDER BY r.EventName, r.EventId, r.GroupName, r.GroupId, r.DonorName, r.DonatedOn DESC, r.SourceId, r.RecordId DESC, r.LineId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
    ELSE IF @ActionId = 2   -- Organization Based: grouped by category (and group), fixed order
        SELECT r.SourceId, r.RecordId, r.LineId, r.DonorId, r.DonorName, r.Email, r.PhoneNumber, r.EventId, r.EventName, r.IsOrgDonation, r.CategoryId,
               r.CategoryName, r.GroupId, r.GroupName, r.DonatedAs, r.IsInKind, r.GiftType, r.Quantity, r.DonatedOn, r.Amount,
               SUM(r.Amount) OVER (PARTITION BY r.CategoryId) AS CategoryTotal, SUM(r.Amount) OVER (PARTITION BY r.CategoryId, r.GroupId) AS GroupTotal
        FROM #Rows AS r
        ORDER BY r.CategoryName, r.CategoryId, r.GroupName, r.GroupId, r.DonorName, r.DonatedOn DESC, r.SourceId, r.RecordId DESC, r.LineId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
    ELSE IF @ActionId = 3   -- Donation By Family: the member's relation in the group
    BEGIN
        UPDATE r
        SET RelationName = ISNULL(rel.RelationType, '-')
        FROM #Rows AS r
        OUTER APPLY (SELECT TOP (1) rt.RelationType
                     FROM Donor.DonorGroupMembers AS gm
                     INNER JOIN dbo.RelationTypes AS rt ON rt.RelationId = gm.RelationType
                     WHERE gm.GroupId = @GroupId AND gm.DonorId = r.DonorId
                     ORDER BY ISNULL(gm.IsDeleted, 0), gm.GMemberId DESC) AS rel;

        SELECT r.SourceId, r.RecordId, r.LineId, r.DonorId, r.DonorName, r.Email, r.PhoneNumber, r.EventId, r.EventName, r.IsOrgDonation, r.CategoryId,
               r.CategoryName, r.GroupId, r.GroupName, r.DonatedAs, r.IsInKind, r.GiftType, r.Quantity, r.DonatedOn, r.Amount, r.RelationName
        FROM #Rows AS r
        ORDER BY CASE WHEN @SortBy = 'date' AND @SortDescending = 0 THEN r.DonatedOn END ASC,
                 CASE WHEN @SortBy = 'date' AND @SortDescending = 1 THEN r.DonatedOn END DESC,
                 CASE WHEN @SortBy = 'amount' AND @SortDescending = 0 THEN r.Amount END ASC,
                 CASE WHEN @SortBy = 'amount' AND @SortDescending = 1 THEN r.Amount END DESC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('date', 'amount') AND @SortDescending = 0 THEN r.DonorName END ASC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('date', 'amount') AND @SortDescending = 1 THEN r.DonorName END DESC,
                 r.DonatedOn DESC, r.SourceId, r.RecordId DESC, r.LineId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
    END
    ELSE                    -- 4 Donation By Individuals
        SELECT r.SourceId, r.RecordId, r.LineId, r.DonorId, r.DonorName, r.Email, r.PhoneNumber, r.EventId, r.EventName, r.IsOrgDonation, r.CategoryId,
               r.CategoryName, r.GroupId, r.GroupName, r.DonatedAs, r.IsInKind, r.GiftType, r.Quantity, r.DonatedOn, r.Amount
        FROM #Rows AS r
        ORDER BY CASE WHEN @SortBy = 'date' AND @SortDescending = 0 THEN r.DonatedOn END ASC,
                 CASE WHEN @SortBy = 'date' AND @SortDescending = 1 THEN r.DonatedOn END DESC,
                 CASE WHEN @SortBy = 'amount' AND @SortDescending = 0 THEN r.Amount END ASC,
                 CASE WHEN @SortBy = 'amount' AND @SortDescending = 1 THEN r.Amount END DESC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('date', 'amount') AND @SortDescending = 0 THEN CASE WHEN r.IsOrgDonation = 1 THEN CAST(r.CategoryName AS nvarchar(200)) ELSE r.EventName END END ASC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('date', 'amount') AND @SortDescending = 1 THEN CASE WHEN r.IsOrgDonation = 1 THEN CAST(r.CategoryName AS nvarchar(200)) ELSE r.EventName END END DESC,
                 r.DonatedOn DESC, r.SourceId, r.RecordId DESC, r.LineId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

    SELECT COUNT(1) AS TotalCount, ISNULL(SUM(r.Amount), 0) AS TotalAmount FROM #Rows AS r;
END

GO

CREATE OR ALTER PROCEDURE Donor.usp_FailedDonationReport_Manage
    @ActionId       int,
    @OrgId          int,
    @UserId         int,
    @DateFrom       date          = NULL,
    @DateTo         date          = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         varchar(50)   = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Pattern nvarchar(210) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL
                                          ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    DECLARE @DateToNext datetime = CASE WHEN @DateTo IS NULL THEN NULL ELSE DATEADD(DAY, 1, CAST(@DateTo AS datetime)) END;

    IF @ActionId NOT IN (1, 2)
        THROW 50001, 'Unknown ActionId.', 1;

    CREATE TABLE #Failed (RecordId int NOT NULL PRIMARY KEY, DonorId int NOT NULL, GroupId int NOT NULL, EventId int NOT NULL, IsOrgDonation bit NOT NULL,
                          CategoryId int NOT NULL, DonatedOn datetime NULL, PaymentType varchar(50) NOT NULL, PaymentStatusId int NOT NULL,
                          FailedReason nvarchar(500) NOT NULL, ChequeNumber varchar(30) NOT NULL, Amount decimal(18, 2) NOT NULL);

    IF @ActionId = 1        -- Online Donations: completed, neither Funded nor Pending (legacy rule, owner Q2)
    BEGIN
        INSERT INTO #Failed
        SELECT d.DonationId, ISNULL(d.DonorId, 0), CASE WHEN d.DonorTypeId = 2 THEN ISNULL(d.DonatedBy, 0) ELSE 0 END, d.EventId, 0, 0, d.TransactionOn,
               ISNULL(NULLIF(d.PaymentMethod, ''), '-'), d.PaymentStatusId, ISNULL(d.FailedReason, ''), '', ISNULL(d.Amount, 0)
        FROM Donor.Event AS e
        INNER JOIN Donor.Donations AS d ON d.EventId = e.EventId
        WHERE e.OrgId = @OrgId AND d.PaymentStatusId NOT IN (3, 7) AND d.IsTransactionCompleted = 1
          AND (@DateFrom IS NULL OR d.TransactionOn >= @DateFrom)
          AND (@DateToNext IS NULL OR d.TransactionOn < @DateToNext);

        INSERT INTO #Failed
        SELECT d.DonationId, ISNULL(d.DonorId, 0), CASE WHEN d.DonorTypeId = 2 THEN ISNULL(d.DonatedBy, 0) ELSE 0 END, 0, 1, ISNULL(d.OrgDonationCategoryId, 0),
               d.TransactionOn, ISNULL(NULLIF(d.PaymentMethod, ''), '-'), d.PaymentStatusId, ISNULL(d.FailedReason, ''), '', ISNULL(d.Amount, 0)
        FROM Donor.Donations AS d
        WHERE d.DonateToOrgId = @OrgId AND d.EventId = 0 AND d.PaymentStatusId NOT IN (3, 7) AND d.IsTransactionCompleted = 1
          AND (@DateFrom IS NULL OR d.TransactionOn >= @DateFrom)
          AND (@DateToNext IS NULL OR d.TransactionOn < @DateToNext);
    END
    ELSE                    -- 2 Check Donations: rejected in-hand cheques
        INSERT INTO #Failed
        SELECT q.Ref_InHandChequeId, ISNULL(h.DonatedDonorId, 0), ISNULL(h.DonatedByGroup, 0), ISNULL(h.EventId, 0), CAST(ISNULL(h.IsOrgDonation, 0) AS bit),
               ISNULL(h.OrgDonationCategoryId, 0), CAST(q.SubmittedOn AS datetime), '', 0, ISNULL(q.Reason, ''), ISNULL(q.ChequeNumber, ''),
               ISNULL(q.ChequeAmount, 0)
        FROM Donor.InKindOrCashInHand AS h
        INNER JOIN Donor.Ref_InHandChequeDetails AS q ON q.Ref_InHandId = h.InHandId
        WHERE h.OrganizationId = @OrgId AND h.DonationType = 3 AND q.IsChequeStatus = 2
          AND (@DateFrom IS NULL OR q.SubmittedOn >= @DateFrom)
          AND (@DateTo IS NULL OR q.SubmittedOn <= @DateTo);

    SELECT f.RecordId, f.DonorId,
           CASE WHEN u.UserId IS NULL THEN '' WHEN ISNULL(u.LastName, '') = '' THEN ISNULL(u.FirstName, '') ELSE CONCAT(u.LastName, ', ', u.FirstName) END AS DonorName,
           ISNULL(u.Email, '') AS Email, ISNULL(u.PhoneNumber, '') AS PhoneNumber, f.EventId, CAST(ISNULL(ev.EventName, '') AS nvarchar(200)) AS EventName,
           f.IsOrgDonation, ISNULL(cat.CategoryName, '') AS CategoryName, f.GroupId, ISNULL(g.GroupName, '') AS GroupName, f.DonatedOn, f.PaymentType,
           f.PaymentStatusId, CASE WHEN @ActionId = 2 THEN '' ELSE ISNULL(ps.StatusName, '-') END AS PaymentStatusName, f.FailedReason, f.ChequeNumber,
           f.Amount
    INTO #Shown
    FROM #Failed AS f
    LEFT JOIN dbo.UserDetails AS u ON u.UserId = f.DonorId
    LEFT JOIN Donor.Event AS ev ON ev.EventId = f.EventId AND f.IsOrgDonation = 0
    LEFT JOIN Donor.OrgDonationPurposeCategory AS cat ON cat.CategoryId = f.CategoryId AND f.IsOrgDonation = 1
    LEFT JOIN Donor.GroupsDetails AS g ON g.GroupId = f.GroupId AND f.GroupId > 0
    LEFT JOIN Donor.PaymentStatus AS ps ON ps.PaymentStatusId = f.PaymentStatusId
    WHERE @Pattern IS NULL OR CASE WHEN ISNULL(u.LastName, N'') = N'' THEN ISNULL(u.FirstName, N'') ELSE CONCAT(u.LastName, N', ', u.FirstName) END LIKE @Pattern OR CONCAT(u.FirstName, N' ', u.LastName) LIKE @Pattern OR u.Email LIKE @Pattern OR (u.PhoneNumber LIKE @Pattern OR (LEN(u.PhoneNumber) = 10 AND u.PhoneNumber NOT LIKE N'%[^0-9]%' AND (N'(' + LEFT(u.PhoneNumber, 3) + N') ' + SUBSTRING(u.PhoneNumber, 4, 3) + N'-' + RIGHT(u.PhoneNumber, 4)) LIKE @Pattern))
       OR (f.IsOrgDonation = 0 AND ev.EventName LIKE @Pattern) OR (f.IsOrgDonation = 1 AND cat.CategoryName LIKE @Pattern) OR g.GroupName LIKE @Pattern OR CONVERT(nvarchar(10), f.DonatedOn, 101) LIKE @Pattern OR f.FailedReason LIKE @Pattern
       OR (@ActionId = 1 AND (CASE WHEN LOWER(f.PaymentType) IN (N'4', N'credit card', N'credit') THEN N'Credit Card' WHEN LOWER(f.PaymentType) IN (N'5', N'echeck') THEN N'eCheck' END LIKE @Pattern OR ps.StatusName LIKE @Pattern))
       OR (@ActionId = 2 AND f.ChequeNumber LIKE @Pattern)
       OR (N'$' + CONVERT(nvarchar(40), CAST(f.Amount AS money), 1)) LIKE @Pattern;

    SELECT s.RecordId, s.DonorId, s.DonorName, s.Email, s.PhoneNumber, s.EventId, s.EventName, s.IsOrgDonation, s.CategoryName, s.GroupId, s.GroupName,
           s.DonatedOn, s.PaymentType, s.PaymentStatusId, s.PaymentStatusName, s.FailedReason, s.ChequeNumber, s.Amount
    FROM #Shown AS s
    ORDER BY CASE WHEN @SortBy = 'donor' AND @SortDescending = 0 THEN s.DonorName END ASC,
             CASE WHEN @SortBy = 'donor' AND @SortDescending = 1 THEN s.DonorName END DESC,
             CASE WHEN @SortBy = 'amount' AND @SortDescending = 0 THEN s.Amount END ASC,
             CASE WHEN @SortBy = 'amount' AND @SortDescending = 1 THEN s.Amount END DESC,
             CASE WHEN @SortBy = 'date' AND @SortDescending = 0 THEN s.DonatedOn END ASC,
             CASE WHEN ISNULL(@SortBy, '') NOT IN ('donor', 'amount') AND NOT (@SortBy = 'date' AND @SortDescending = 0) THEN s.DonatedOn END DESC,
             s.RecordId DESC
    OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

    SELECT COUNT(1) AS TotalCount, ISNULL(SUM(s.Amount), 0) AS TotalAmount FROM #Shown AS s;
END

GO

CREATE OR ALTER PROCEDURE Donor.usp_GroupReport_Manage
    @ActionId       int,
    @OrgId          int,
    @UserId         int,
    @GroupId        int           = NULL,
    @PageNumber     int           = 1,
    @PageSize       int           = 10,
    @Search         nvarchar(100) = NULL,
    @SortBy         varchar(50)   = NULL,
    @SortDescending bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Pattern nvarchar(210) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL
                                          ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
    SET XACT_ABORT ON;

    IF @ActionId = 1        -- group picker
        SELECT g.GroupId, ISNULL(g.GroupName, '') AS GroupName, CAST(ISNULL(g.IsFamilyGroup, 0) AS bit) AS IsFamilyGroup
        FROM Donor.GroupsDetails AS g
        WHERE g.OrgId = @OrgId AND ISNULL(g.IsDeleted, 0) = 0 AND ISNULL(g.IsOptionCGroup, 0) = 0
        ORDER BY g.GroupName, g.GroupId;
    ELSE IF @ActionId = 2   -- Donor Groups
    BEGIN
        DECLARE @Found bit = CASE WHEN @GroupId IS NULL OR EXISTS (SELECT 1 FROM Donor.GroupsDetails AS g
                                                                    WHERE g.GroupId = @GroupId AND g.OrgId = @OrgId AND ISNULL(g.IsDeleted, 0) = 0
                                                                      AND ISNULL(g.IsOptionCGroup, 0) = 0) THEN 1 ELSE 0 END;

        SELECT @Found AS Found;

        SELECT g.GroupId, ISNULL(g.GroupName, '') AS GroupName, ISNULL(g.Purpose, '') AS Purpose, CAST(ISNULL(g.IsFamilyGroup, 0) AS bit) AS IsFamilyGroup,
               ISNULL(c.ActiveCount, 0) AS ActiveCount, ISNULL(c.InactiveCount, 0) AS InactiveCount
        INTO #Groups
        FROM Donor.GroupsDetails AS g
        OUTER APPLY (SELECT SUM(CASE WHEN gm.StatusId = 2 AND ISNULL(gm.IsGroupMemberExit, 0) = 0 THEN 1 ELSE 0 END) AS ActiveCount,
                            SUM(CASE WHEN gm.StatusId = 2 AND ISNULL(gm.IsGroupMemberExit, 0) = 0 THEN 0 ELSE 1 END) AS InactiveCount
                     FROM Donor.DonorGroupMembers AS gm
                     WHERE gm.GroupId = g.GroupId AND ISNULL(gm.IsDeleted, 0) = 0 AND gm.DonorId <> 0) AS c
        WHERE @Found = 1 AND g.OrgId = @OrgId AND ISNULL(g.IsDeleted, 0) = 0 AND ISNULL(g.IsOptionCGroup, 0) = 0
          AND (@GroupId IS NULL OR g.GroupId = @GroupId)
          AND (@Pattern IS NULL OR g.GroupName LIKE @Pattern OR CASE WHEN ISNULL(g.IsFamilyGroup, 0) = 1 THEN N'Family Groups' ELSE N'Friends Groups' END LIKE @Pattern OR g.Purpose LIKE @Pattern
               OR CAST(ISNULL(c.ActiveCount, 0) AS nvarchar(20)) LIKE @Pattern OR CAST(ISNULL(c.InactiveCount, 0) AS nvarchar(20)) LIKE @Pattern)
        OPTION (RECOMPILE);

        SELECT r.GroupId, r.GroupName, r.Purpose, r.IsFamilyGroup, r.ActiveCount, r.InactiveCount
        FROM #Groups AS r
        ORDER BY r.IsFamilyGroup DESC,
                 CASE WHEN @SortBy = 'active' AND @SortDescending = 0 THEN r.ActiveCount END ASC,
                 CASE WHEN @SortBy = 'active' AND @SortDescending = 1 THEN r.ActiveCount END DESC,
                 CASE WHEN @SortBy = 'inactive' AND @SortDescending = 0 THEN r.InactiveCount END ASC,
                 CASE WHEN @SortBy = 'inactive' AND @SortDescending = 1 THEN r.InactiveCount END DESC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('active', 'inactive') AND @SortDescending = 0 THEN r.GroupName END ASC,
                 CASE WHEN ISNULL(@SortBy, '') NOT IN ('active', 'inactive') AND @SortDescending = 1 THEN r.GroupName END DESC,
                 r.GroupId
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(1) AS TotalCount FROM #Groups AS r;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END

GO

GO

-- ============================================================
-- Script: 061_dbo_CfrSync_SearchAllColumns.sql
-- ============================================================
GO
-- dbo.usp_CfrSync_Manage version 2 (text of 042): the CFR Sync list of the organisation (ActionId 5) is searched on every column it shows, not only the start of the name, of the last name or of the e-mail (owner request,
-- same approach as ../2.Script/168). @Search now matches, anywhere in the text and in any case, the Type (User / Organization), Name, Email, Status (Success, Failed, Yet To Sync), the Last Synced date (MM/DD/YYYY, the UTC date
-- stored) and the Error text. The wildcards of the typed text are escaped. The page and the TotalCount use the same predicate, together with the Status tab filter as before.
-- Nothing else changes: same parameters, result sets, sorting, paging and every other ActionId as in 042.
-- Cost: the list is one organisation's rows (the organisation and its eligible users, a few dozen to a few hundred), read from the inline function dbo.fn_CfrSyncRow(@OrganizationId), so a contains-match is cheap.
-- Depends on: 042_dbo_CfrSync_UserPassword.sql. Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_ed.

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE dbo.usp_CfrSync_Manage
    @ActionId       int,
    @OrganizationId int              = NULL,
    @UserId         int              = NULL,
    @TargetUserId   int              = NULL,
    @PrimaryOnly    bit              = NULL,
    @BatchSize      int              = NULL,
    @IsEnabled      bit              = NULL,
    @RunId          uniqueidentifier = NULL,
    @EntityType     varchar(20)      = NULL,
    @Identifier     varchar(50)      = NULL,
    @DisplayName    nvarchar(255)    = NULL,
    @Success        bit              = NULL,
    @Outcome        varchar(20)      = NULL,
    @ErrorMessage   nvarchar(1000)   = NULL,
    @PageNumber     int              = NULL,
    @PageSize       int              = NULL,
    @Search         nvarchar(100)    = NULL,
    @SortBy         varchar(30)      = NULL,
    @SortDescending bit              = NULL,
    @StatusFilter   int              = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    -- The primary administrator: the eligible account with the lowest UserId (one row or none).
    DECLARE @AdminId int = (SELECT TOP (1) e.UserId FROM dbo.fn_CfrEligibleUser(@OrganizationId) AS e ORDER BY e.UserId);

    IF @ActionId = 1        -- status
    BEGIN
        SELECT CAST(ISNULL(c.IsEnabled, 0) AS bit) AS IsEnabled,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.CfrSyncAudit AS a WHERE a.OrgId = @OrganizationId AND a.EntityType = 'Organization' AND a.Success = 1) THEN 1 ELSE 0 END AS bit) AS HasBeenMigrated,
               CAST(CASE WHEN @AdminId IS NULL THEN 0 ELSE 1 END AS bit) AS HasPrimaryAdmin,
               (SELECT LTRIM(RTRIM(CONCAT(e.FirstName, N' ', e.LastName))) FROM dbo.fn_CfrEligibleUser(@OrganizationId) AS e WHERE e.UserId = @AdminId) AS AdminName,
               (SELECT e.Email FROM dbo.fn_CfrEligibleUser(@OrganizationId) AS e WHERE e.UserId = @AdminId) AS AdminEmail,
               (SELECT COUNT(1) FROM dbo.fn_CfrSyncRow(@OrganizationId) AS r WHERE r.Status = 'Success') AS SyncedCount,
               (SELECT COUNT(1) FROM dbo.fn_CfrSyncRow(@OrganizationId) AS r WHERE r.Status = 'Failed') AS FailedCount,
               (SELECT COUNT(1) FROM dbo.fn_CfrSyncRow(@OrganizationId) AS r WHERE r.Status = 'Yet To Sync') AS YetToSyncCount
        FROM dbo.Organizations AS o
        LEFT JOIN dbo.OrganizationCfr AS c ON c.OrgId = o.OrganizationId
        WHERE o.OrganizationId = @OrganizationId;

        SELECT l.EntityType, l.Identifier, l.DisplayName, l.Success, l.Outcome, l.ErrorMessage, l.ProcessedDate
        FROM (SELECT a.EntityType, a.Identifier, a.DisplayName, a.Success, a.Outcome, a.ErrorMessage, a.ProcessedDate,
                     ROW_NUMBER() OVER (PARTITION BY a.EntityType, a.Identifier ORDER BY a.ProcessedDate DESC, a.Id DESC) AS RowNum
              FROM dbo.CfrSyncAudit AS a
              WHERE a.OrgId = @OrganizationId
                AND ((a.EntityType = 'Organization' AND a.Identifier = CAST(@OrganizationId AS varchar(50))) OR (a.EntityType = 'User' AND a.Identifier = CAST(@AdminId AS varchar(50))))) AS l
        WHERE l.RowNum = 1
        ORDER BY CASE WHEN l.EntityType = 'Organization' THEN 0 ELSE 1 END;
    END
    ELSE IF @ActionId = 2   -- set enabled
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Organizations WHERE OrganizationId = @OrganizationId)
        BEGIN
            SELECT -1 AS Result;
            RETURN;
        END

        -- Turning it off is ignored once the organisation has been migrated.
        IF @IsEnabled = 0 AND EXISTS (SELECT 1 FROM dbo.CfrSyncAudit WHERE OrgId = @OrganizationId AND EntityType = 'Organization' AND Success = 1)
        BEGIN
            SELECT 1 AS Result;
            RETURN;
        END

        UPDATE dbo.OrganizationCfr SET IsEnabled = @IsEnabled, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE OrgId = @OrganizationId;

        IF @@ROWCOUNT = 0
            INSERT INTO dbo.OrganizationCfr (OrgId, IsEnabled, UpdatedBy) VALUES (@OrganizationId, @IsEnabled, @UserId);

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 3   -- source data of a push
    BEGIN
        SELECT o.OrganizationId AS OrganizationId, o.OrganizationName AS OrganizationName, o.OrgState AS OrgState, o.OrgCountry AS OrgCountry,
               o.OrgAddress AS OrgAddress, o.OrgCity AS OrgCity, o.OrgPostalCode AS OrgPostalCode, o.OrgMainPhone AS OrgMainPhone,
               NULLIF(LTRIM(RTRIM(o.SchoolEMail)), N'') AS OrganizationEmail, CAST(NULL AS nvarchar(255)) AS SiteUrl
        FROM dbo.Organizations AS o
        WHERE o.OrganizationId = @OrganizationId;

        SELECT TOP (ISNULL(@BatchSize, 1)) e.UserId, @OrganizationId AS OrganizationId, e.FirstName, e.LastName, e.Email AS LoginEmail,
               CAST(CASE WHEN e.UserId = @AdminId THEN 1 ELSE 0 END AS bit) AS IsPrimaryAdmin,
               dbo.fn_PasswordDecrypt(u.PasswordEncrypted) AS Password
        FROM dbo.fn_CfrEligibleUser(@OrganizationId) AS e
        INNER JOIN dbo.UserDetails AS u ON u.UserId = e.UserId
        WHERE (@TargetUserId IS NOT NULL AND e.UserId = @TargetUserId)
           OR (@TargetUserId IS NULL AND @PrimaryOnly = 1 AND e.UserId = @AdminId)
           OR (@TargetUserId IS NULL AND ISNULL(@PrimaryOnly, 0) = 0
               AND NOT EXISTS (SELECT 1 FROM dbo.fn_CfrSyncRow(@OrganizationId) AS r WHERE r.EntityType = 'User' AND r.Identifier = CAST(e.UserId AS varchar(50)) AND r.Status = 'Success'))
        ORDER BY e.UserId;
    END
    ELSE IF @ActionId = 4   -- write one audit row
    BEGIN
        INSERT INTO dbo.CfrSyncAudit (RunId, EntityType, OrgId, Identifier, DisplayName, Success, Outcome, ErrorMessage)
        VALUES (@RunId, @EntityType, @OrganizationId, @Identifier, LEFT(@DisplayName, 255), @Success, LEFT(@Outcome, 20), LEFT(@ErrorMessage, 1000));

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 5   -- list: one page of the organisation and its users with the status of each
    BEGIN
        DECLARE @Pattern nvarchar(210) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL
                                              ELSE N'%' + REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(@Search)), N'[', N'[[]'), N'%', N'[%]'), N'_', N'[_]') + N'%' END;
        DECLARE @Descending bit = ISNULL(@SortDescending, 0);
        DECLARE @StatusText varchar(20) = CASE @StatusFilter WHEN 1 THEN 'Success' WHEN 2 THEN 'Failed' WHEN 3 THEN 'Yet To Sync' END;

        SELECT r.EntityType, r.Identifier, r.DisplayName, r.Email, r.Status, r.Outcome, r.ErrorMessage, r.ProcessedDate
        FROM dbo.fn_CfrSyncRow(@OrganizationId) AS r
        WHERE (@Pattern IS NULL OR r.EntityType LIKE @Pattern OR r.DisplayName LIKE @Pattern OR r.Email LIKE @Pattern OR r.Status LIKE @Pattern OR CONVERT(nvarchar(10), r.ProcessedDate, 101) LIKE @Pattern OR r.ErrorMessage LIKE @Pattern) AND (@StatusFilter IS NULL OR r.Status = @StatusText)
        ORDER BY CASE WHEN @SortBy = 'type'          AND @Descending = 0 THEN r.SortGroup END ASC,
                 CASE WHEN @SortBy = 'type'          AND @Descending = 1 THEN r.SortGroup END DESC,
                 CASE WHEN @SortBy = 'email'         AND @Descending = 0 THEN r.Email END ASC,
                 CASE WHEN @SortBy = 'email'         AND @Descending = 1 THEN r.Email END DESC,
                 CASE WHEN @SortBy = 'status'        AND @Descending = 0 THEN r.Status END ASC,
                 CASE WHEN @SortBy = 'status'        AND @Descending = 1 THEN r.Status END DESC,
                 CASE WHEN @SortBy = 'processedDate' AND @Descending = 0 THEN r.ProcessedDate END ASC,
                 CASE WHEN @SortBy = 'processedDate' AND @Descending = 1 THEN r.ProcessedDate END DESC,
                 CASE WHEN @SortBy = 'name'          AND @Descending = 1 THEN r.DisplayName END DESC,
                 CASE WHEN ISNULL(@SortBy, 'name') <> 'name' OR @Descending = 0 THEN r.SortGroup END ASC,
                 r.DisplayName ASC, r.EntityType ASC, r.Identifier ASC
        OFFSET (ISNULL(@PageNumber, 1) - 1) * ISNULL(@PageSize, 20) ROWS FETCH NEXT ISNULL(@PageSize, 20) ROWS ONLY;

        SELECT COUNT(1) AS TotalCount
        FROM dbo.fn_CfrSyncRow(@OrganizationId) AS r
        WHERE (@Pattern IS NULL OR r.EntityType LIKE @Pattern OR r.DisplayName LIKE @Pattern OR r.Email LIKE @Pattern OR r.Status LIKE @Pattern OR CONVERT(nvarchar(10), r.ProcessedDate, 101) LIKE @Pattern OR r.ErrorMessage LIKE @Pattern) AND (@StatusFilter IS NULL OR r.Status = @StatusText);
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END

GO

GO
