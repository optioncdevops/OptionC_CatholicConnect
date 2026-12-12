-- AI Settings (owner request 2026-12-10): the tuning values of the AI chat (the AIChat and AIRetention sections of appsettings) can be kept in the database, common to every provider and key.
--   AIAssistant.SettingOverride      ONLY the settings a staff user changed: one row per setting Code (the property name of the settings class), Value as text. A setting with no row uses the
--                                    appsettings value, else the code default (precedence: database > appsettings > code default). Removing the row is "Reset To Default".
--   AIAssistant.usp_SettingOverride_Manage   the page's procedure (see the ActionIds below).
--   27 AI Settings   /ai-settings   the staff page (Acutis menu row, child of group 19, Settings icon, sort order 8; AIAssistantFeature.Settings in the API).
-- The table is NEW and is not AIAssistant.Setting: that table (script 001) holds the platform values the SQL procedures read (MinReserveTokens, ChatTextRetentionDays, ...) and is unchanged.
-- The code of a setting is validated by the API against its catalog (type, range, unknown code); this script stores what it is given. The three security pins of AIChat (AllowedProviderHosts,
-- AllowedReplyHosts, AnthropicBaseUrl) are never stored here: the API refuses them as unknown codes.
-- Id 27 is free in every script of Source/Database (the highest ParishAcutis.ModuleFeature id in use is 26, script 030). Child is Kind 2 under group 19 (script 013); right: Read/Write for role 1
-- Acutis Admin only, like scripts 013, 027 and 030 (every other role gets a right on the User Rights page). The icon Settings exists in the shared menu map of the frontend (navIcons.ts).
-- Guard: if id 27 already holds a different menu (another route), the script stops with an error and changes nothing.
-- Depends on 001 (schema, ConfigVersion, ConfigAuditLog) and 013 (the group). Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_parish.
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF OBJECT_ID(N'AIAssistant.SettingOverride', N'U') IS NULL
BEGIN
    CREATE TABLE AIAssistant.SettingOverride
    (
        Code      varchar(60)    NOT NULL,
        Value     nvarchar(1000) NOT NULL,
        UpdatedBy int            NULL,
        UpdatedAt datetime2      NOT NULL CONSTRAINT DF_SettingOverride_UpdatedAt DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_SettingOverride PRIMARY KEY (Code)
    );
END;
GO

-- AIAssistant.usp_SettingOverride_Manage: the overrides of the AI Settings page (menu feature 27).
-- @ActionId, in ascending order with no gaps:
--   1 = the overrides (DefaultNumber.One): Code, Value, UpdatedAt of every stored row by Code; bounded (one row per catalog setting at most), so it returns the whole list. Read by the page and by the
--       service's refresh every 30 seconds.
--   2 = save a set (Two): @SettingsJson is a JSON array of {"code": "...", "value": "..."} (text values); every item is added or changed (upsert) in ONE transaction, a before/after ConfigAuditLog row
--       is written for each changed code and ConfigVersion is bumped once; returns one row RowsAffected = the number of codes saved. A value that is not valid JSON, an item with no code or no
--       value, a code over 60 or a value over 1000 characters, or a duplicate code makes the whole call fail (THROW) and nothing is saved. The API validates the codes and values before it calls this.
--   3 = reset one (Three): @Code is removed (the setting uses the appsettings value again); returns RowsAffected 1 or 0 (it had no row).
--   4 = reset all (Four): every row is removed; returns RowsAffected = the rows removed.
-- Any other value THROWs. @UserId is the signed-in staff user (the repository passes UserContextData.UserId).
-- Indexes used: PK_SettingOverride (the whole table is read: at most one row per catalog setting).
CREATE OR ALTER PROCEDURE AIAssistant.usp_SettingOverride_Manage
    @ActionId     int,
    @Code         varchar(60)    = NULL,
    @SettingsJson nvarchar(max)  = NULL,
    @UserId       int            = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId = 1        -- the overrides (the whole list)
        SELECT o.Code, o.Value, o.UpdatedAt FROM AIAssistant.SettingOverride AS o ORDER BY o.Code;
    ELSE IF @ActionId = 2   -- save a set in one transaction
    BEGIN
        BEGIN TRY
            IF @SettingsJson IS NULL OR ISJSON(@SettingsJson) <> 1
                THROW 50002, 'SettingsJson must be a JSON array of code and value items.', 1;

            -- read wide first: OPENJSON would cut a longer text to the column size without an error
            DECLARE @Raw TABLE (Code nvarchar(200) NULL, Value nvarchar(max) NULL);
            INSERT INTO @Raw (Code, Value)
            SELECT j.code, j.value FROM OPENJSON(@SettingsJson) WITH (code nvarchar(200) '$.code', value nvarchar(max) '$.value') AS j;

            IF EXISTS (SELECT 1 FROM @Raw WHERE Code IS NULL OR LEN(Code) = 0 OR Value IS NULL)
                THROW 50002, 'Every item needs a code and a value.', 1;
            IF EXISTS (SELECT 1 FROM @Raw WHERE LEN(Code) > 60 OR LEN(Value) > 1000)
                THROW 50002, 'A code is at most 60 characters and a value at most 1000.', 1;

            DECLARE @Items TABLE (Code varchar(60) NOT NULL PRIMARY KEY, Value nvarchar(1000) NOT NULL);
            INSERT INTO @Items (Code, Value) SELECT CAST(r.Code AS varchar(60)), CAST(r.Value AS nvarchar(1000)) FROM @Raw AS r;

            BEGIN TRANSACTION;

            INSERT INTO AIAssistant.ConfigAuditLog (TableName, RecordId, ActionName, BeforeJson, AfterJson, ChangedBy)
            SELECT N'SettingOverride', i.Code, CASE WHEN o.Code IS NULL THEN N'Insert' ELSE N'Update' END,
                   CASE WHEN o.Code IS NULL THEN NULL ELSE (SELECT o.Code AS code, o.Value AS value FOR JSON PATH, WITHOUT_ARRAY_WRAPPER) END,
                   (SELECT i.Code AS code, i.Value AS value FOR JSON PATH, WITHOUT_ARRAY_WRAPPER), @UserId
            FROM @Items AS i
            LEFT JOIN AIAssistant.SettingOverride AS o ON o.Code = i.Code
            WHERE o.Code IS NULL OR o.Value <> i.Value;

            MERGE AIAssistant.SettingOverride WITH (HOLDLOCK) AS target
            USING @Items AS source ON target.Code = source.Code
            WHEN MATCHED AND target.Value <> source.Value THEN
                UPDATE SET Value = source.Value, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHEN NOT MATCHED BY TARGET THEN
                INSERT (Code, Value, UpdatedBy, UpdatedAt) VALUES (source.Code, source.Value, @UserId, SYSUTCDATETIME());

            UPDATE AIAssistant.ConfigVersion SET VersionNumber = VersionNumber + 1, ChangedAt = SYSUTCDATETIME() WHERE Id = 1;
            COMMIT TRANSACTION;
            SELECT (SELECT COUNT(1) FROM @Items) AS RowsAffected;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 3   -- reset one
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            DECLARE @Removed TABLE (Code varchar(60) NOT NULL, Value nvarchar(1000) NOT NULL);
            DELETE FROM AIAssistant.SettingOverride OUTPUT deleted.Code, deleted.Value INTO @Removed WHERE Code = @Code;
            INSERT INTO AIAssistant.ConfigAuditLog (TableName, RecordId, ActionName, BeforeJson, AfterJson, ChangedBy)
            SELECT N'SettingOverride', r.Code, N'Delete', (SELECT r.Code AS code, r.Value AS value FOR JSON PATH, WITHOUT_ARRAY_WRAPPER), NULL, @UserId FROM @Removed AS r;
            IF EXISTS (SELECT 1 FROM @Removed)
                UPDATE AIAssistant.ConfigVersion SET VersionNumber = VersionNumber + 1, ChangedAt = SYSUTCDATETIME() WHERE Id = 1;
            COMMIT TRANSACTION;
            SELECT (SELECT COUNT(1) FROM @Removed) AS RowsAffected;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 4   -- reset all
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;
            DECLARE @RemovedAll TABLE (Code varchar(60) NOT NULL, Value nvarchar(1000) NOT NULL);
            DELETE FROM AIAssistant.SettingOverride OUTPUT deleted.Code, deleted.Value INTO @RemovedAll;
            INSERT INTO AIAssistant.ConfigAuditLog (TableName, RecordId, ActionName, BeforeJson, AfterJson, ChangedBy)
            SELECT N'SettingOverride', r.Code, N'Delete', (SELECT r.Code AS code, r.Value AS value FOR JSON PATH, WITHOUT_ARRAY_WRAPPER), NULL, @UserId FROM @RemovedAll AS r;
            IF EXISTS (SELECT 1 FROM @RemovedAll)
                UPDATE AIAssistant.ConfigVersion SET VersionNumber = VersionNumber + 1, ChangedAt = SYSUTCDATETIME() WHERE Id = 1;
            COMMIT TRANSACTION;
            SELECT (SELECT COUNT(1) FROM @RemovedAll) AS RowsAffected;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO

-- The Acutis menu row 27 and its default right.
BEGIN TRANSACTION;

DECLARE @Feature TABLE (Id int NOT NULL PRIMARY KEY, ParentId int NULL, Title nvarchar(100) NOT NULL, Kind tinyint NOT NULL, RoutePath nvarchar(100) NULL, Icon nvarchar(50) NOT NULL, SortOrder int NOT NULL);
INSERT INTO @Feature (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder) VALUES
    (27, 19, N'AI Settings', 2, N'/ai-settings', N'Settings', 8);

IF EXISTS (SELECT 1 FROM ParishAcutis.ModuleFeature AS mf INNER JOIN @Feature AS f ON f.Id = mf.Id
           WHERE ISNULL(mf.RoutePath, N'') <> ISNULL(f.RoutePath, N'') OR mf.Title <> f.Title)
BEGIN
    ROLLBACK TRANSACTION;
    RAISERROR (N'ParishAcutis.ModuleFeature id 27 already holds another menu; nothing was changed. Choose a free id and update AIAssistantFeature.', 16, 1);
    RETURN;
END;

IF NOT EXISTS (SELECT 1 FROM ParishAcutis.ModuleFeature WHERE Id = 19)
BEGIN
    ROLLBACK TRANSACTION;
    RAISERROR (N'The AI Integration group (ParishAcutis.ModuleFeature id 19, script 013) does not exist; run script 013 first. Nothing was changed.', 16, 1);
    RETURN;
END;

MERGE ParishAcutis.ModuleFeature AS target
USING @Feature AS source
ON target.Id = source.Id
WHEN MATCHED AND (ISNULL(target.ParentId, 0) <> ISNULL(source.ParentId, 0) OR target.Kind <> source.Kind OR ISNULL(target.Icon, N'') <> source.Icon OR target.SortOrder <> source.SortOrder) THEN
    UPDATE SET ParentId = source.ParentId, Kind = source.Kind, Icon = source.Icon, SortOrder = source.SortOrder
WHEN NOT MATCHED BY TARGET THEN
    INSERT (Id, ParentId, Title, Kind, RoutePath, Icon, SortOrder) VALUES (source.Id, source.ParentId, source.Title, source.Kind, source.RoutePath, source.Icon, source.SortOrder);

INSERT INTO ParishAcutis.ModuleRight (RoleId, FeatureId, AccessRight)
SELECT 1, f.Id, 1
FROM @Feature AS f
WHERE f.RoutePath IS NOT NULL
  AND EXISTS (SELECT 1 FROM ParishAcutis.Role WHERE Id = 1)
  AND NOT EXISTS (SELECT 1 FROM ParishAcutis.ModuleRight AS mr WHERE mr.RoleId = 1 AND mr.FeatureId = f.Id);

COMMIT TRANSACTION;
GO
