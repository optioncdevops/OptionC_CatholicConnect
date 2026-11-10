-- ParishAcutis.usp_SupportData_Manage: the Acutis Data Acquisition screen (Doc/Migration/ParishAcutis/MAPPING.md section 2, items 2.1 to 2.3). Replaces
-- the four legacy procedures [acutis].[GetSupportData], [GetSupportDataById], [SaveandUpdateSupportData] and [DeleteSupportData], which built their
-- statements by string concatenation and ran them with EXEC (defect S-9). This procedure is STATIC, PARAMETERISED SQL only: no dynamic SQL, no EXEC.
-- @SupportDataId selects the list (the four nodes of the screen):
--   1 = Diocese Role  (dbo.Role, role type 1, shown together with the type 0 "every portal" roles, which are read only)
--   2 = Parish Role   (dbo.Role, role type 2, shown together with the type 0 roles)
--   3 = Country       (dbo.Country)
--   4 = State         (dbo.State, needs a country)
-- @ActionId, in ascending order with no gaps:
--   1 = insert (DefaultNumber.One)      one row: Result = the new Id (a role Id is an identity value, a country or state Id is the next free id of the
--                                       legacy-numbered table, taken inside the transaction under a range lock), or -1 the name exists in the node,
--                                       -5 the country of a state does not exist or is not active.
--   2 = update (DefaultNumber.Two)      one row: Result = 1 updated, 0 not found, -1 name exists, -2 system role (read only), -3 the row is of another
--                                       role type than the node (the legacy let any role id be renamed through node 1 or 2: defect S-13), -5 country
--                                       not valid, -6 a state that is in use cannot move to another country. Changes the name (and the country of a
--                                       state) only.
--   3 = delete (DefaultNumber.Three)    one row: Result = 1 deleted, 0 not found, -2 system role, -3 other role type, -4 in use (the legacy had no
--                                       server check, defect F-30). A role is soft deleted (IsDeleted = 1); a country or a state is deleted for real.
--   4 = get by id (DefaultNumber.Four)  the row of the node, or no row: Id, Name, CountryId, CountryName, IsSystem, InUse
--   5 = get list (DefaultNumber.Five)   one page, then the total count (two result sets, one round trip). Search: prefix of the name. Sort (@SortBy):
--                                       name (default) or, for the State node, country; an unknown name sorts by name; every order ends with Id
--                                       (unique tie-breaker). The State node takes the optional filter @CountryId. Columns as ActionId 4.
--   6 = country options (DefaultNumber.Six)  the active countries by name (Id, Name), a bounded list (about 230 rows) returned whole, for the country
--                                       select of the State modal.
-- IsSystem (returned per row) is 1 for a role the business rules depend on (dbo.Role.IsSystem: ids 1, 4 to 12, 15 to 22, 35 to 40) and for a role of the
-- other type; the screen shows such a row read only. A country or a state is never IsSystem.
-- InUse (returned per row) is computed with EXISTS on indexed foreign keys, for the rows of the page only (no count per row):
--   role     a dbo.UserAccount (PrimaryRoleId), dbo.UserRole, dbo.ParishClergy, Diocese.ModuleRight or ParishAcutis.ModuleRight row holds it
--   country  a dbo.State, dbo.Diocese, dbo.Parish or ParishAcutis.UserProfile row refers to it
--   state    a dbo.Diocese, dbo.Parish or ParishAcutis.UserProfile row refers to it
-- A name is trimmed here and is unique per node (roles: among the roles the node shows, case-insensitive by the column collation; states: per country).
-- The duplicate check runs inside the transaction under a range lock and the unique indexes of script 026 are the last line of defence (error 2601 or 2627
-- answers -1). @CreatedBy is stamped on insert and @UpdatedBy on update and delete, by the repository from UserContextData, never from the request.
-- Depends on: 002, 004, 005, 008, 013, 019, 020, 022, 026. Safe to run more than once. Run against the CatholicConnect database.
-- Indexes: UX_Role_RoleType_Name, IX_Role_Name, UX_Country_Name, UX_State_CountryId_Name, IX_State_Name (lists and duplicate checks); IX_UserAccount_PrimaryRoleId,
-- IX_UserRole_RoleId, IX_ParishClergy_RoleId, IX_ModuleRight_RoleId, UX_AcutisModuleRight_RoleId_FeatureId, IX_State_CountryId, IX_Diocese_CountryId /
-- _StateId, IX_Parish_CountryId / _StateId, IX_UserProfile_CountryId / _StateId (the InUse tests).
-- Plan checked 2026-11-09 on 100,000 roles, 100,000 countries and 100,000 states (rows inserted in a transaction and rolled back, the table counts were
-- back to 24 / 232 / 69 afterwards), see the phase 2 TEST.md case DB-2: a page of 20 rows takes 15 to 80 ms on every node, the very first call after the load about 200 ms with its compile (role page: ordered scan of
-- IX_Role_Name that stops after the page; role search and country / state search: index seek on the name prefix; states of one country: seek on
-- UX_State_CountryId_Name; every InUse test is an index seek on the 20 rows of the page); the total count is one pass over the narrow index (the roles
-- by two seeks of UX_Role_RoleType_Name). The two slowest calls are sort by country over 100,000 states (about 235 ms: merge of the two narrow
-- indexes and a top-20 sort) and page 2,000 of a descending role list (about 220 ms: top 40,000 sort); real volume is 69 states and 24 roles.
CREATE OR ALTER PROCEDURE ParishAcutis.usp_SupportData_Manage
    @ActionId       int,
    @SupportDataId  int            = NULL,
    @Id             int            = NULL,
    @Name           nvarchar(60)   = NULL,
    @CountryId      int            = NULL,
    @CreatedBy      int            = NULL,
    @UpdatedBy      int            = NULL,
    @PageNumber     int            = 1,
    @PageSize       int            = 10,
    @Search         nvarchar(100)  = NULL,
    @SortBy         nvarchar(50)   = NULL,
    @SortDescending bit            = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @RoleType tinyint, @CurrentRoleType tinyint, @CurrentIsSystem bit, @CurrentCountryId int, @NewId int;
    SET @Name = LTRIM(RTRIM(@Name));
    SET @RoleType = CASE @SupportDataId WHEN 1 THEN 1 WHEN 2 THEN 2 END;

    IF @ActionId <> 6 AND (@SupportDataId IS NULL OR @SupportDataId NOT IN (1, 2, 3, 4))
        THROW 50002, 'Unknown SupportDataId.', 1;

    IF @ActionId = 1        -- insert
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF @SupportDataId IN (1, 2)
            BEGIN
                IF EXISTS (SELECT 1 FROM dbo.Role WITH (UPDLOCK, HOLDLOCK) WHERE Name = @Name AND IsDeleted = 0 AND DioceseId IS NULL AND RoleType IN (0, @RoleType))
                BEGIN
                    ROLLBACK TRANSACTION;
                    SELECT -1 AS Result;
                    RETURN;
                END

                INSERT INTO dbo.Role (Name, RoleType, IsSystem, CreatedBy) VALUES (@Name, @RoleType, 0, @CreatedBy);
                SET @NewId = CAST(SCOPE_IDENTITY() AS int);
            END
            ELSE IF @SupportDataId = 3
            BEGIN
                IF EXISTS (SELECT 1 FROM dbo.Country WITH (UPDLOCK, HOLDLOCK) WHERE Name = @Name)
                BEGIN
                    ROLLBACK TRANSACTION;
                    SELECT -1 AS Result;
                    RETURN;
                END

                SELECT @NewId = ISNULL(MAX(Id), 0) + 1 FROM dbo.Country WITH (UPDLOCK, HOLDLOCK);
                INSERT INTO dbo.Country (Id, Name, IsActive, CreatedBy, CreatedAt) VALUES (@NewId, @Name, 1, @CreatedBy, SYSUTCDATETIME());
            END
            ELSE
            BEGIN
                IF NOT EXISTS (SELECT 1 FROM dbo.Country WHERE Id = @CountryId AND IsActive = 1)
                BEGIN
                    ROLLBACK TRANSACTION;
                    SELECT -5 AS Result;
                    RETURN;
                END

                IF EXISTS (SELECT 1 FROM dbo.State WITH (UPDLOCK, HOLDLOCK) WHERE CountryId = @CountryId AND Name = @Name)
                BEGIN
                    ROLLBACK TRANSACTION;
                    SELECT -1 AS Result;
                    RETURN;
                END

                SELECT @NewId = ISNULL(MAX(Id), 0) + 1 FROM dbo.State WITH (UPDLOCK, HOLDLOCK);
                INSERT INTO dbo.State (Id, CountryId, Name, IsState, IsActive, CreatedBy, CreatedAt) VALUES (@NewId, @CountryId, @Name, 1, 1, @CreatedBy, SYSUTCDATETIME());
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
    ELSE IF @ActionId = 2   -- update
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF @SupportDataId IN (1, 2)
            BEGIN
                SELECT @CurrentRoleType = RoleType, @CurrentIsSystem = IsSystem
                FROM dbo.Role WITH (UPDLOCK)
                WHERE Id = @Id AND IsDeleted = 0 AND DioceseId IS NULL;

                IF @@ROWCOUNT = 0
                BEGIN
                    ROLLBACK TRANSACTION;
                    SELECT 0 AS Result;
                    RETURN;
                END

                -- A role of a type this screen never shows (ministry, Acutis) is "another type" before it is "system".
                IF @CurrentRoleType NOT IN (0, @RoleType)
                BEGIN
                    ROLLBACK TRANSACTION;
                    SELECT -3 AS Result;
                    RETURN;
                END

                IF @CurrentIsSystem = 1
                BEGIN
                    ROLLBACK TRANSACTION;
                    SELECT -2 AS Result;
                    RETURN;
                END

                IF @CurrentRoleType <> @RoleType
                BEGIN
                    ROLLBACK TRANSACTION;
                    SELECT -3 AS Result;
                    RETURN;
                END

                IF EXISTS (SELECT 1 FROM dbo.Role WITH (UPDLOCK, HOLDLOCK) WHERE Name = @Name AND Id <> @Id AND IsDeleted = 0 AND DioceseId IS NULL AND RoleType IN (0, @RoleType))
                BEGIN
                    ROLLBACK TRANSACTION;
                    SELECT -1 AS Result;
                    RETURN;
                END

                UPDATE dbo.Role SET Name = @Name, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;
            END
            ELSE IF @SupportDataId = 3
            BEGIN
                IF NOT EXISTS (SELECT 1 FROM dbo.Country WITH (UPDLOCK) WHERE Id = @Id)
                BEGIN
                    ROLLBACK TRANSACTION;
                    SELECT 0 AS Result;
                    RETURN;
                END

                IF EXISTS (SELECT 1 FROM dbo.Country WITH (UPDLOCK, HOLDLOCK) WHERE Name = @Name AND Id <> @Id)
                BEGIN
                    ROLLBACK TRANSACTION;
                    SELECT -1 AS Result;
                    RETURN;
                END

                UPDATE dbo.Country SET Name = @Name, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;
            END
            ELSE
            BEGIN
                SELECT @CurrentCountryId = CountryId FROM dbo.State WITH (UPDLOCK) WHERE Id = @Id;

                IF @@ROWCOUNT = 0
                BEGIN
                    ROLLBACK TRANSACTION;
                    SELECT 0 AS Result;
                    RETURN;
                END

                IF NOT EXISTS (SELECT 1 FROM dbo.Country WHERE Id = @CountryId AND IsActive = 1)
                BEGIN
                    ROLLBACK TRANSACTION;
                    SELECT -5 AS Result;
                    RETURN;
                END

                IF @CurrentCountryId <> @CountryId
                   AND (EXISTS (SELECT 1 FROM dbo.Diocese WHERE StateId = @Id) OR EXISTS (SELECT 1 FROM dbo.Parish WHERE StateId = @Id) OR EXISTS (SELECT 1 FROM ParishAcutis.UserProfile WHERE StateId = @Id))
                BEGIN
                    ROLLBACK TRANSACTION;
                    SELECT -6 AS Result;
                    RETURN;
                END

                IF EXISTS (SELECT 1 FROM dbo.State WITH (UPDLOCK, HOLDLOCK) WHERE CountryId = @CountryId AND Name = @Name AND Id <> @Id)
                BEGIN
                    ROLLBACK TRANSACTION;
                    SELECT -1 AS Result;
                    RETURN;
                END

                UPDATE dbo.State SET Name = @Name, CountryId = @CountryId, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;
            END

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

            IF @SupportDataId IN (1, 2)
            BEGIN
                SELECT @CurrentRoleType = RoleType, @CurrentIsSystem = IsSystem
                FROM dbo.Role WITH (UPDLOCK)
                WHERE Id = @Id AND IsDeleted = 0 AND DioceseId IS NULL;

                IF @@ROWCOUNT = 0
                BEGIN
                    ROLLBACK TRANSACTION;
                    SELECT 0 AS Result;
                    RETURN;
                END

                IF @CurrentRoleType NOT IN (0, @RoleType)
                BEGIN
                    ROLLBACK TRANSACTION;
                    SELECT -3 AS Result;
                    RETURN;
                END

                IF @CurrentIsSystem = 1
                BEGIN
                    ROLLBACK TRANSACTION;
                    SELECT -2 AS Result;
                    RETURN;
                END

                IF @CurrentRoleType <> @RoleType
                BEGIN
                    ROLLBACK TRANSACTION;
                    SELECT -3 AS Result;
                    RETURN;
                END

                IF EXISTS (SELECT 1 FROM dbo.UserAccount WHERE PrimaryRoleId = @Id) OR EXISTS (SELECT 1 FROM dbo.UserRole WHERE RoleId = @Id)
                   OR EXISTS (SELECT 1 FROM dbo.ParishClergy WHERE RoleId = @Id) OR EXISTS (SELECT 1 FROM Diocese.ModuleRight WHERE RoleId = @Id)
                   OR EXISTS (SELECT 1 FROM ParishAcutis.ModuleRight WHERE RoleId = @Id)
                BEGIN
                    ROLLBACK TRANSACTION;
                    SELECT -4 AS Result;
                    RETURN;
                END

                UPDATE dbo.Role SET IsDeleted = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;
            END
            ELSE IF @SupportDataId = 3
            BEGIN
                IF NOT EXISTS (SELECT 1 FROM dbo.Country WITH (UPDLOCK) WHERE Id = @Id)
                BEGIN
                    ROLLBACK TRANSACTION;
                    SELECT 0 AS Result;
                    RETURN;
                END

                IF EXISTS (SELECT 1 FROM dbo.State WHERE CountryId = @Id) OR EXISTS (SELECT 1 FROM dbo.Diocese WHERE CountryId = @Id)
                   OR EXISTS (SELECT 1 FROM dbo.Parish WHERE CountryId = @Id) OR EXISTS (SELECT 1 FROM ParishAcutis.UserProfile WHERE CountryId = @Id)
                BEGIN
                    ROLLBACK TRANSACTION;
                    SELECT -4 AS Result;
                    RETURN;
                END

                DELETE FROM dbo.Country WHERE Id = @Id;
            END
            ELSE
            BEGIN
                IF NOT EXISTS (SELECT 1 FROM dbo.State WITH (UPDLOCK) WHERE Id = @Id)
                BEGIN
                    ROLLBACK TRANSACTION;
                    SELECT 0 AS Result;
                    RETURN;
                END

                IF EXISTS (SELECT 1 FROM dbo.Diocese WHERE StateId = @Id) OR EXISTS (SELECT 1 FROM dbo.Parish WHERE StateId = @Id)
                   OR EXISTS (SELECT 1 FROM ParishAcutis.UserProfile WHERE StateId = @Id)
                BEGIN
                    ROLLBACK TRANSACTION;
                    SELECT -4 AS Result;
                    RETURN;
                END

                DELETE FROM dbo.State WHERE Id = @Id;
            END

            COMMIT TRANSACTION;
            SELECT 1 AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            -- A foreign key that was added after this script (547) means the row is in use after all.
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
        IF @SupportDataId IN (1, 2)
            SELECT r.Id, r.Name, CAST(NULL AS int) AS CountryId, CAST(NULL AS nvarchar(60)) AS CountryName,
                   CAST(CASE WHEN r.IsSystem = 1 OR r.RoleType <> @RoleType THEN 1 ELSE 0 END AS bit) AS IsSystem,
                   CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.UserAccount AS u WHERE u.PrimaryRoleId = r.Id) OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.RoleId = r.Id)
                               OR EXISTS (SELECT 1 FROM dbo.ParishClergy AS pc WHERE pc.RoleId = r.Id) OR EXISTS (SELECT 1 FROM Diocese.ModuleRight AS dm WHERE dm.RoleId = r.Id)
                               OR EXISTS (SELECT 1 FROM ParishAcutis.ModuleRight AS am WHERE am.RoleId = r.Id) THEN 1 ELSE 0 END AS bit) AS InUse
            FROM dbo.Role AS r
            WHERE r.Id = @Id AND r.IsDeleted = 0 AND r.DioceseId IS NULL AND r.RoleType IN (0, @RoleType);
        ELSE IF @SupportDataId = 3
            SELECT c.Id, c.Name, CAST(NULL AS int) AS CountryId, CAST(NULL AS nvarchar(60)) AS CountryName, CAST(0 AS bit) AS IsSystem,
                   CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.State AS s WHERE s.CountryId = c.Id) OR EXISTS (SELECT 1 FROM dbo.Diocese AS d WHERE d.CountryId = c.Id)
                               OR EXISTS (SELECT 1 FROM dbo.Parish AS p WHERE p.CountryId = c.Id) OR EXISTS (SELECT 1 FROM ParishAcutis.UserProfile AS up WHERE up.CountryId = c.Id) THEN 1 ELSE 0 END AS bit) AS InUse
            FROM dbo.Country AS c
            WHERE c.Id = @Id;
        ELSE
            SELECT s.Id, s.Name, s.CountryId, c.Name AS CountryName, CAST(0 AS bit) AS IsSystem,
                   CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.Diocese AS d WHERE d.StateId = s.Id) OR EXISTS (SELECT 1 FROM dbo.Parish AS p WHERE p.StateId = s.Id)
                               OR EXISTS (SELECT 1 FROM ParishAcutis.UserProfile AS up WHERE up.StateId = s.Id) THEN 1 ELSE 0 END AS bit) AS InUse
            FROM dbo.State AS s
            INNER JOIN dbo.Country AS c ON c.Id = s.CountryId
            WHERE s.Id = @Id;
    END
    ELSE IF @ActionId = 5   -- get list: one page, then the total count (two result sets, one round trip)
    BEGIN
        -- The page of ids is chosen first on the narrow index of the sort column; InUse is then computed for the rows of the page only.
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        IF @SupportDataId IN (1, 2)
        BEGIN
            INSERT INTO @Page (Id)
            SELECT r.Id
            FROM dbo.Role AS r
            WHERE r.IsDeleted = 0 AND r.DioceseId IS NULL AND r.RoleType IN (0, @RoleType) AND (@Search IS NULL OR r.Name LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortDescending = 0 THEN r.Name END ASC, CASE WHEN @SortDescending = 1 THEN r.Name END DESC,
                     CASE WHEN @SortDescending = 0 THEN r.Id END ASC, CASE WHEN @SortDescending = 1 THEN r.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

            SELECT r.Id, r.Name, CAST(NULL AS int) AS CountryId, CAST(NULL AS nvarchar(60)) AS CountryName,
                   CAST(CASE WHEN r.IsSystem = 1 OR r.RoleType <> @RoleType THEN 1 ELSE 0 END AS bit) AS IsSystem,
                   CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.UserAccount AS u WHERE u.PrimaryRoleId = r.Id) OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.RoleId = r.Id)
                               OR EXISTS (SELECT 1 FROM dbo.ParishClergy AS pc WHERE pc.RoleId = r.Id) OR EXISTS (SELECT 1 FROM Diocese.ModuleRight AS dm WHERE dm.RoleId = r.Id)
                               OR EXISTS (SELECT 1 FROM ParishAcutis.ModuleRight AS am WHERE am.RoleId = r.Id) THEN 1 ELSE 0 END AS bit) AS InUse
            FROM @Page AS pg
            INNER JOIN dbo.Role AS r ON r.Id = pg.Id
            ORDER BY pg.RowNo;

            -- Two seeks on UX_Role_RoleType_Name (the type 0 roles and the roles of the node), not a scan of the whole role table.
            SELECT (SELECT COUNT(1) FROM dbo.Role AS r0 WHERE r0.RoleType = 0 AND r0.IsDeleted = 0 AND r0.DioceseId IS NULL AND (@Search IS NULL OR r0.Name LIKE @Search + N'%'))
                 + (SELECT COUNT(1) FROM dbo.Role AS r1 WHERE r1.RoleType = @RoleType AND r1.IsDeleted = 0 AND r1.DioceseId IS NULL AND (@Search IS NULL OR r1.Name LIKE @Search + N'%')) AS TotalCount
            OPTION (RECOMPILE);
        END
        ELSE IF @SupportDataId = 3
        BEGIN
            INSERT INTO @Page (Id)
            SELECT c.Id
            FROM dbo.Country AS c
            WHERE @Search IS NULL OR c.Name LIKE @Search + N'%'
            ORDER BY CASE WHEN @SortDescending = 0 THEN c.Name END ASC, CASE WHEN @SortDescending = 1 THEN c.Name END DESC,
                     CASE WHEN @SortDescending = 0 THEN c.Id END ASC, CASE WHEN @SortDescending = 1 THEN c.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

            SELECT c.Id, c.Name, CAST(NULL AS int) AS CountryId, CAST(NULL AS nvarchar(60)) AS CountryName, CAST(0 AS bit) AS IsSystem,
                   CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.State AS s WHERE s.CountryId = c.Id) OR EXISTS (SELECT 1 FROM dbo.Diocese AS d WHERE d.CountryId = c.Id)
                               OR EXISTS (SELECT 1 FROM dbo.Parish AS p WHERE p.CountryId = c.Id) OR EXISTS (SELECT 1 FROM ParishAcutis.UserProfile AS up WHERE up.CountryId = c.Id) THEN 1 ELSE 0 END AS bit) AS InUse
            FROM @Page AS pg
            INNER JOIN dbo.Country AS c ON c.Id = pg.Id
            ORDER BY pg.RowNo;

            SELECT COUNT(1) AS TotalCount
            FROM dbo.Country AS c
            WHERE @Search IS NULL OR c.Name LIKE @Search + N'%'
            OPTION (RECOMPILE);
        END
        ELSE
        BEGIN
            IF @SortBy = N'country'
                INSERT INTO @Page (Id)
                SELECT s.Id
                FROM dbo.State AS s
                INNER JOIN dbo.Country AS c ON c.Id = s.CountryId
                WHERE (@CountryId IS NULL OR s.CountryId = @CountryId) AND (@Search IS NULL OR s.Name LIKE @Search + N'%')
                ORDER BY CASE WHEN @SortDescending = 0 THEN c.Name END ASC, CASE WHEN @SortDescending = 1 THEN c.Name END DESC,
                         CASE WHEN @SortDescending = 0 THEN s.Name END ASC, CASE WHEN @SortDescending = 1 THEN s.Name END DESC,
                         CASE WHEN @SortDescending = 0 THEN s.Id END ASC, CASE WHEN @SortDescending = 1 THEN s.Id END DESC
                OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
                OPTION (RECOMPILE);
            ELSE
                INSERT INTO @Page (Id)
                SELECT s.Id
                FROM dbo.State AS s
                WHERE (@CountryId IS NULL OR s.CountryId = @CountryId) AND (@Search IS NULL OR s.Name LIKE @Search + N'%')
                ORDER BY CASE WHEN @SortDescending = 0 THEN s.Name END ASC, CASE WHEN @SortDescending = 1 THEN s.Name END DESC,
                         CASE WHEN @SortDescending = 0 THEN s.Id END ASC, CASE WHEN @SortDescending = 1 THEN s.Id END DESC
                OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
                OPTION (RECOMPILE);

            SELECT s.Id, s.Name, s.CountryId, c.Name AS CountryName, CAST(0 AS bit) AS IsSystem,
                   CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.Diocese AS d WHERE d.StateId = s.Id) OR EXISTS (SELECT 1 FROM dbo.Parish AS p WHERE p.StateId = s.Id)
                               OR EXISTS (SELECT 1 FROM ParishAcutis.UserProfile AS up WHERE up.StateId = s.Id) THEN 1 ELSE 0 END AS bit) AS InUse
            FROM @Page AS pg
            INNER JOIN dbo.State AS s ON s.Id = pg.Id
            INNER JOIN dbo.Country AS c ON c.Id = s.CountryId
            ORDER BY pg.RowNo;

            SELECT COUNT(1) AS TotalCount
            FROM dbo.State AS s
            WHERE (@CountryId IS NULL OR s.CountryId = @CountryId) AND (@Search IS NULL OR s.Name LIKE @Search + N'%')
            OPTION (RECOMPILE);
        END
    END
    ELSE IF @ActionId = 6   -- country options for the State modal (bounded list, returned whole)
    BEGIN
        SELECT c.Id, c.Name
        FROM dbo.Country AS c
        WHERE c.IsActive = 1
        ORDER BY c.Name, c.Id;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
