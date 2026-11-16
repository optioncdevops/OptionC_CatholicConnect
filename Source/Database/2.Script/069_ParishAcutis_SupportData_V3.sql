-- ParishAcutis.usp_SupportData_Manage version 3 (Data Acquisition): two corrections found by the audit of 2026-11-12.
-- 1. The Parish Role node (@SupportDataId 2) showed, renamed, deleted and counted the roles that a PARISH added in the Parish portal (dbo.Role with RoleType 2 and
--    ParishId set, scripts 056 and 058): every role query of this procedure now also requires ParishId IS NULL, so the Acutis grid lists only the global roles (type 0 and
--    the node's own type 2 roles without a parish), a parish role is "not found" here, and its name no longer blocks a global role of the same name.
-- 2. A role, a country and a state are "in use" when the Parish portal refers to them too: a role by Parish.ModuleRight or by the default rights of a new diocese
--    (ParishAcutis.DioceseDefaultRight); a country or a state by an address of Parish.Family (CountryId / MailingCountryId, StateId / MailingStateId) or of
--    Parish.UserProfile (MailingCountryId / PhysicalCountryId, MailingStateId / PhysicalStateId). Tables of the Parish service that no script creates yet are not named
--    here: a foreign key to them still stops the delete (error 547, answered -4 as before).
-- Indexes: the eight foreign key columns above get a narrow index so that the in-use test of the 10 rows of a page is a seek, not a scan of a table that can hold
-- hundreds of thousands of families (IX_Family_CountryId, IX_Family_MailingCountryId, IX_Family_StateId, IX_Family_MailingStateId, IX_UserProfile_MailingCountryId,
-- IX_UserProfile_PhysicalCountryId, IX_UserProfile_MailingStateId, IX_UserProfile_PhysicalStateId; each created only when its table exists and the name is free).
-- Everything else (@SupportDataId 1 to 4, ActionId 1 to 6, results and codes) is the text of script 052 unchanged; script 027 describes every action.
-- Depends on: 052_ParishAcutis_SupportData_V2.sql, 029_ParishAcutis_DioceseDefaultRight.sql, 054_Parish_ModuleFeature.sql, 056_dbo_Role_ParishId.sql, 060_Parish_UserProfile.sql,
-- 065_Parish_Family.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

IF OBJECT_ID(N'Parish.Family', N'U') IS NOT NULL AND COL_LENGTH(N'Parish.Family', N'CountryId') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.Family') AND name = N'IX_Family_CountryId')
    CREATE INDEX IX_Family_CountryId ON Parish.Family (CountryId);
GO

IF OBJECT_ID(N'Parish.Family', N'U') IS NOT NULL AND COL_LENGTH(N'Parish.Family', N'MailingCountryId') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.Family') AND name = N'IX_Family_MailingCountryId')
    CREATE INDEX IX_Family_MailingCountryId ON Parish.Family (MailingCountryId);
GO

IF OBJECT_ID(N'Parish.Family', N'U') IS NOT NULL AND COL_LENGTH(N'Parish.Family', N'StateId') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.Family') AND name = N'IX_Family_StateId')
    CREATE INDEX IX_Family_StateId ON Parish.Family (StateId);
GO

IF OBJECT_ID(N'Parish.Family', N'U') IS NOT NULL AND COL_LENGTH(N'Parish.Family', N'MailingStateId') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.Family') AND name = N'IX_Family_MailingStateId')
    CREATE INDEX IX_Family_MailingStateId ON Parish.Family (MailingStateId);
GO

IF OBJECT_ID(N'Parish.UserProfile', N'U') IS NOT NULL AND COL_LENGTH(N'Parish.UserProfile', N'MailingCountryId') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.UserProfile') AND name = N'IX_UserProfile_MailingCountryId')
    CREATE INDEX IX_UserProfile_MailingCountryId ON Parish.UserProfile (MailingCountryId);
GO

IF OBJECT_ID(N'Parish.UserProfile', N'U') IS NOT NULL AND COL_LENGTH(N'Parish.UserProfile', N'PhysicalCountryId') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.UserProfile') AND name = N'IX_UserProfile_PhysicalCountryId')
    CREATE INDEX IX_UserProfile_PhysicalCountryId ON Parish.UserProfile (PhysicalCountryId);
GO

IF OBJECT_ID(N'Parish.UserProfile', N'U') IS NOT NULL AND COL_LENGTH(N'Parish.UserProfile', N'MailingStateId') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.UserProfile') AND name = N'IX_UserProfile_MailingStateId')
    CREATE INDEX IX_UserProfile_MailingStateId ON Parish.UserProfile (MailingStateId);
GO

IF OBJECT_ID(N'Parish.UserProfile', N'U') IS NOT NULL AND COL_LENGTH(N'Parish.UserProfile', N'PhysicalStateId') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Parish.UserProfile') AND name = N'IX_UserProfile_PhysicalStateId')
    CREATE INDEX IX_UserProfile_PhysicalStateId ON Parish.UserProfile (PhysicalStateId);
GO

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
                IF EXISTS (SELECT 1 FROM dbo.Role WITH (UPDLOCK, HOLDLOCK) WHERE Name = @Name AND IsDeleted = 0 AND DioceseId IS NULL AND ParishId IS NULL AND RoleType IN (0, @RoleType))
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
                WHERE Id = @Id AND IsDeleted = 0 AND DioceseId IS NULL AND ParishId IS NULL;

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

                IF EXISTS (SELECT 1 FROM dbo.Role WITH (UPDLOCK, HOLDLOCK) WHERE Name = @Name AND Id <> @Id AND IsDeleted = 0 AND DioceseId IS NULL AND ParishId IS NULL AND RoleType IN (0, @RoleType))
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
                   AND (EXISTS (SELECT 1 FROM dbo.Diocese WHERE StateId = @Id) OR EXISTS (SELECT 1 FROM dbo.Parish WHERE StateId = @Id) OR EXISTS (SELECT 1 FROM ParishAcutis.UserDetails WHERE StateId = @Id)
                       OR EXISTS (SELECT 1 FROM Parish.Family WHERE StateId = @Id) OR EXISTS (SELECT 1 FROM Parish.Family WHERE MailingStateId = @Id)
                       OR EXISTS (SELECT 1 FROM Parish.UserProfile WHERE MailingStateId = @Id) OR EXISTS (SELECT 1 FROM Parish.UserProfile WHERE PhysicalStateId = @Id))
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
                WHERE Id = @Id AND IsDeleted = 0 AND DioceseId IS NULL AND ParishId IS NULL;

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

                IF EXISTS (SELECT 1 FROM dbo.UserDetails WHERE PrimaryRoleId = @Id) OR EXISTS (SELECT 1 FROM dbo.UserRole WHERE RoleId = @Id)
                   OR EXISTS (SELECT 1 FROM dbo.ParishClergy WHERE RoleId = @Id) OR EXISTS (SELECT 1 FROM Diocese.ModuleRight WHERE RoleId = @Id)
                   OR EXISTS (SELECT 1 FROM ParishAcutis.ModuleRight WHERE RoleId = @Id) OR EXISTS (SELECT 1 FROM Parish.ModuleRight WHERE RoleId = @Id)
                   OR EXISTS (SELECT 1 FROM ParishAcutis.DioceseDefaultRight WHERE RoleId = @Id)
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
                   OR EXISTS (SELECT 1 FROM dbo.Parish WHERE CountryId = @Id) OR EXISTS (SELECT 1 FROM ParishAcutis.UserDetails WHERE CountryId = @Id)
                   OR EXISTS (SELECT 1 FROM Parish.Family WHERE CountryId = @Id) OR EXISTS (SELECT 1 FROM Parish.Family WHERE MailingCountryId = @Id)
                   OR EXISTS (SELECT 1 FROM Parish.UserProfile WHERE MailingCountryId = @Id) OR EXISTS (SELECT 1 FROM Parish.UserProfile WHERE PhysicalCountryId = @Id)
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
                   OR EXISTS (SELECT 1 FROM ParishAcutis.UserDetails WHERE StateId = @Id)
                   OR EXISTS (SELECT 1 FROM Parish.Family WHERE StateId = @Id) OR EXISTS (SELECT 1 FROM Parish.Family WHERE MailingStateId = @Id)
                   OR EXISTS (SELECT 1 FROM Parish.UserProfile WHERE MailingStateId = @Id) OR EXISTS (SELECT 1 FROM Parish.UserProfile WHERE PhysicalStateId = @Id)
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
                   CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.UserDetails AS u WHERE u.PrimaryRoleId = r.Id) OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.RoleId = r.Id)
                               OR EXISTS (SELECT 1 FROM dbo.ParishClergy AS pc WHERE pc.RoleId = r.Id) OR EXISTS (SELECT 1 FROM Diocese.ModuleRight AS dm WHERE dm.RoleId = r.Id)
                               OR EXISTS (SELECT 1 FROM ParishAcutis.ModuleRight AS am WHERE am.RoleId = r.Id)
                               OR EXISTS (SELECT 1 FROM Parish.ModuleRight AS pm WHERE pm.RoleId = r.Id) OR EXISTS (SELECT 1 FROM ParishAcutis.DioceseDefaultRight AS dd WHERE dd.RoleId = r.Id) THEN 1 ELSE 0 END AS bit) AS InUse
            FROM dbo.Role AS r
            WHERE r.Id = @Id AND r.IsDeleted = 0 AND r.DioceseId IS NULL AND r.ParishId IS NULL AND r.RoleType IN (0, @RoleType);
        ELSE IF @SupportDataId = 3
            SELECT c.Id, c.Name, CAST(NULL AS int) AS CountryId, CAST(NULL AS nvarchar(60)) AS CountryName, CAST(0 AS bit) AS IsSystem,
                   CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.State AS s WHERE s.CountryId = c.Id) OR EXISTS (SELECT 1 FROM dbo.Diocese AS d WHERE d.CountryId = c.Id)
                               OR EXISTS (SELECT 1 FROM dbo.Parish AS p WHERE p.CountryId = c.Id) OR EXISTS (SELECT 1 FROM ParishAcutis.UserDetails AS up WHERE up.CountryId = c.Id)
                               OR EXISTS (SELECT 1 FROM Parish.Family AS f1 WHERE f1.CountryId = c.Id) OR EXISTS (SELECT 1 FROM Parish.Family AS f2 WHERE f2.MailingCountryId = c.Id)
                               OR EXISTS (SELECT 1 FROM Parish.UserProfile AS u1 WHERE u1.MailingCountryId = c.Id) OR EXISTS (SELECT 1 FROM Parish.UserProfile AS u2 WHERE u2.PhysicalCountryId = c.Id) THEN 1 ELSE 0 END AS bit) AS InUse
            FROM dbo.Country AS c
            WHERE c.Id = @Id;
        ELSE
            SELECT s.Id, s.Name, s.CountryId, c.Name AS CountryName, CAST(0 AS bit) AS IsSystem,
                   CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.Diocese AS d WHERE d.StateId = s.Id) OR EXISTS (SELECT 1 FROM dbo.Parish AS p WHERE p.StateId = s.Id)
                               OR EXISTS (SELECT 1 FROM ParishAcutis.UserDetails AS up WHERE up.StateId = s.Id)
                               OR EXISTS (SELECT 1 FROM Parish.Family AS f1 WHERE f1.StateId = s.Id) OR EXISTS (SELECT 1 FROM Parish.Family AS f2 WHERE f2.MailingStateId = s.Id)
                               OR EXISTS (SELECT 1 FROM Parish.UserProfile AS u1 WHERE u1.MailingStateId = s.Id) OR EXISTS (SELECT 1 FROM Parish.UserProfile AS u2 WHERE u2.PhysicalStateId = s.Id) THEN 1 ELSE 0 END AS bit) AS InUse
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
            WHERE r.IsDeleted = 0 AND r.DioceseId IS NULL AND r.ParishId IS NULL AND r.RoleType IN (0, @RoleType) AND (@Search IS NULL OR r.Name LIKE @Search + N'%')
            ORDER BY CASE WHEN @SortDescending = 0 THEN r.Name END ASC, CASE WHEN @SortDescending = 1 THEN r.Name END DESC,
                     CASE WHEN @SortDescending = 0 THEN r.Id END ASC, CASE WHEN @SortDescending = 1 THEN r.Id END DESC
            OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
            OPTION (RECOMPILE);

            SELECT r.Id, r.Name, CAST(NULL AS int) AS CountryId, CAST(NULL AS nvarchar(60)) AS CountryName,
                   CAST(CASE WHEN r.IsSystem = 1 OR r.RoleType <> @RoleType THEN 1 ELSE 0 END AS bit) AS IsSystem,
                   CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.UserDetails AS u WHERE u.PrimaryRoleId = r.Id) OR EXISTS (SELECT 1 FROM dbo.UserRole AS ur WHERE ur.RoleId = r.Id)
                               OR EXISTS (SELECT 1 FROM dbo.ParishClergy AS pc WHERE pc.RoleId = r.Id) OR EXISTS (SELECT 1 FROM Diocese.ModuleRight AS dm WHERE dm.RoleId = r.Id)
                               OR EXISTS (SELECT 1 FROM ParishAcutis.ModuleRight AS am WHERE am.RoleId = r.Id)
                               OR EXISTS (SELECT 1 FROM Parish.ModuleRight AS pm WHERE pm.RoleId = r.Id) OR EXISTS (SELECT 1 FROM ParishAcutis.DioceseDefaultRight AS dd WHERE dd.RoleId = r.Id) THEN 1 ELSE 0 END AS bit) AS InUse
            FROM @Page AS pg
            INNER JOIN dbo.Role AS r ON r.Id = pg.Id
            ORDER BY pg.RowNo;

            -- Two seeks on UX_Role_RoleType_Name (the type 0 roles and the roles of the node), not a scan of the whole role table.
            SELECT (SELECT COUNT(1) FROM dbo.Role AS r0 WHERE r0.RoleType = 0 AND r0.IsDeleted = 0 AND r0.DioceseId IS NULL AND r0.ParishId IS NULL AND (@Search IS NULL OR r0.Name LIKE @Search + N'%'))
                 + (SELECT COUNT(1) FROM dbo.Role AS r1 WHERE r1.RoleType = @RoleType AND r1.IsDeleted = 0 AND r1.DioceseId IS NULL AND r1.ParishId IS NULL AND (@Search IS NULL OR r1.Name LIKE @Search + N'%')) AS TotalCount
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
                               OR EXISTS (SELECT 1 FROM dbo.Parish AS p WHERE p.CountryId = c.Id) OR EXISTS (SELECT 1 FROM ParishAcutis.UserDetails AS up WHERE up.CountryId = c.Id)
                               OR EXISTS (SELECT 1 FROM Parish.Family AS f1 WHERE f1.CountryId = c.Id) OR EXISTS (SELECT 1 FROM Parish.Family AS f2 WHERE f2.MailingCountryId = c.Id)
                               OR EXISTS (SELECT 1 FROM Parish.UserProfile AS u1 WHERE u1.MailingCountryId = c.Id) OR EXISTS (SELECT 1 FROM Parish.UserProfile AS u2 WHERE u2.PhysicalCountryId = c.Id) THEN 1 ELSE 0 END AS bit) AS InUse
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
                               OR EXISTS (SELECT 1 FROM ParishAcutis.UserDetails AS up WHERE up.StateId = s.Id)
                               OR EXISTS (SELECT 1 FROM Parish.Family AS f1 WHERE f1.StateId = s.Id) OR EXISTS (SELECT 1 FROM Parish.Family AS f2 WHERE f2.MailingStateId = s.Id)
                               OR EXISTS (SELECT 1 FROM Parish.UserProfile AS u1 WHERE u1.MailingStateId = s.Id) OR EXISTS (SELECT 1 FROM Parish.UserProfile AS u2 WHERE u2.PhysicalStateId = s.Id) THEN 1 ELSE 0 END AS bit) AS InUse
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
