-- =============================================================================================================
-- Script      : 868_Parish_DirectoryContact.sql
-- Database    : optionccom_parish
-- Schema      : Parish
-- Purpose     : Community Directory, "Who to contact for..." (owner request 2026-12-11, design directory.html, Parish tab): a short list the parish
--               keeps of topics and who to contact for each ("Baptism, weddings, funerals" -> "Deacon Edward Ruiz", "ext. 103"). Every role that opens
--               the directory reads it; a role with Read/Write on feature 311 keeps it. Admin and Pastor now get Read/Write on 311 by default.
-- Objects     :
--   Parish.DirectoryContact (new table)   Id, ParishId, Topic, ContactName, Phone, Email, MessageUserId (optional: the priest or staff member a
--                 Message icon writes to), SortOrder, soft delete and audit columns. At most 50 rows per parish (not deleted).
--   Parish.ModuleRight   default Read/Write (1) on feature 311 for role 1 Admin and role 6 Pastor (they were Read Only since script 860).
--   Parish.usp_DirectoryContact_Manage (new)
--     1 insert    Result: the new id; -1 the topic exists in the parish; -2 the parish has 50 rows already; -3 MessageUserId is not a priest or
--                 staff member of the parish with an active sign-in.
--     2 update    Result: 1 updated; 0 not found in the parish; -1 the topic exists on another row; -3 as insert.
--     3 delete    Result: 1 deleted (soft); 0 not found in the parish.
--     4 get       one row of the parish (Id, Topic, ContactName, Phone, Email, MessageUserId, SortOrder); no row when not found.
--     5 list      every row of the parish by SortOrder, Topic, Id (at most 50, so no paging): the fields of 4 plus MessageUserName and
--                 CanMessage (the message person still signs in and is not the viewer).
--     6 options   the people a contact may be linked to for messages: the parish priest, the clergy and the staff of the parish with an active
--                 sign-in (Id = UserId, Name, RoleName), by name.
--     any other value: THROW 50001.
-- Indexes     : PK_DirectoryContact (Id); UX_DirectoryContact_Topic (ParishId, Topic) WHERE IsDeleted = 0 (one topic once per parish, also against two
--               saves at once); IX_DirectoryContact_Parish (ParishId, IsDeleted, SortOrder) INCLUDE the shown columns.
-- Plan check  : not run at 100,000 rows (at most 50 rows per parish; every read is by ParishId on IX_DirectoryContact_Parish).
-- Depends on  : 866_Parish_FamilyDirectoryListing.sql (Parish.fn_DirectoryMessageUser).
-- Re-runnable : yes (IF NOT EXISTS, CREATE OR ALTER, guarded UPDATE). Run with sqlcmd -C -I -b -d optionccom_parish.
-- No secrets, no personal data.
-- =============================================================================================================

SET NOCOUNT ON;
GO

IF OBJECT_ID(N'Parish.DirectoryContact', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.DirectoryContact
    (
        Id             int            NOT NULL IDENTITY (1, 1),
        ParishId       int            NOT NULL,
        Topic          nvarchar(100)  NOT NULL,
        ContactName    nvarchar(150)  NOT NULL,
        Phone          nvarchar(50)   NULL,
        Email          nvarchar(255)  NULL,
        MessageUserId  int            NULL,
        SortOrder      int            NOT NULL CONSTRAINT DF_DirectoryContact_SortOrder DEFAULT (0),
        IsDeleted      bit            NOT NULL CONSTRAINT DF_DirectoryContact_IsDeleted DEFAULT (0),
        CreatedBy      int            NOT NULL,
        CreatedAt      datetime2      NOT NULL CONSTRAINT DF_DirectoryContact_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy      int            NULL,
        UpdatedAt      datetime2      NULL,
        CONSTRAINT PK_DirectoryContact PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_DirectoryContact_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_DirectoryContact_MessageUser FOREIGN KEY (MessageUserId) REFERENCES dbo.UserDetails (Id),
        CONSTRAINT FK_DirectoryContact_CreatedBy FOREIGN KEY (CreatedBy) REFERENCES dbo.UserDetails (Id),
        CONSTRAINT FK_DirectoryContact_UpdatedBy FOREIGN KEY (UpdatedBy) REFERENCES dbo.UserDetails (Id),
        CONSTRAINT CK_DirectoryContact_SortOrder CHECK (SortOrder BETWEEN 0 AND 999)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_DirectoryContact_Topic' AND object_id = OBJECT_ID(N'Parish.DirectoryContact'))
    CREATE UNIQUE NONCLUSTERED INDEX UX_DirectoryContact_Topic ON Parish.DirectoryContact (ParishId, Topic) WHERE IsDeleted = 0;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_DirectoryContact_Parish' AND object_id = OBJECT_ID(N'Parish.DirectoryContact'))
    CREATE NONCLUSTERED INDEX IX_DirectoryContact_Parish ON Parish.DirectoryContact (ParishId, IsDeleted, SortOrder)
        INCLUDE (Topic, ContactName, Phone, Email, MessageUserId);
GO

-- Admin and Pastor keep the list: Read/Write on 311 (only the default rows of script 860, never a parish's own choice).
UPDATE Parish.ModuleRight SET AccessRight = 1
WHERE ParishId IS NULL AND FeatureId = 311 AND RoleId IN (1, 6) AND AccessRight = 2;
GO

CREATE OR ALTER PROCEDURE Parish.usp_DirectoryContact_Manage
    @ActionId       int,
    @ParishId       int,
    @UserId         int,
    @Id             int            = NULL,
    @Topic          nvarchar(100)  = NULL,
    @ContactName    nvarchar(150)  = NULL,
    @Phone          nvarchar(50)   = NULL,
    @Email          nvarchar(255)  = NULL,
    @MessageUserId  int            = NULL,
    @SortOrder      int            = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @MaxRows int = 50, @PastorRoleId int = 6, @ParishPriestLabel nvarchar(50) = N'Parish Priest';

    -- The people a contact may write to: the parish priest, the clergy and the staff of the parish with an active sign-in.
    DECLARE @People TABLE (UserId int PRIMARY KEY, Name nvarchar(250) NOT NULL, RoleName nvarchar(100) NULL);
    IF @ActionId IN (1, 2, 6)
        INSERT INTO @People (UserId, Name, RoleName)
        SELECT x.UserId, MIN(x.Name), MIN(x.RoleName)
        FROM (SELECT pa.Id AS UserId, LTRIM(RTRIM(pa.FirstName + N' ' + ISNULL(pa.LastName, N''))) AS Name, @ParishPriestLabel AS RoleName
              FROM dbo.Parish AS p
                   INNER JOIN dbo.UserDetails AS pa ON pa.Id = p.PastorId AND pa.IsDeleted = 0 AND pa.IsActive = 1
              WHERE p.Id = @ParishId AND p.IsDeleted = 0
              UNION ALL
              SELECT u.Id, LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))), r.Name
              FROM dbo.ParishClergy AS pc
                   INNER JOIN dbo.UserDetails AS u ON u.Id = pc.UserId AND u.IsDeleted = 0 AND u.IsActive = 1
                   LEFT JOIN dbo.Role AS r ON r.Id = pc.RoleId
              WHERE pc.ParishId = @ParishId
              UNION ALL
              SELECT u.Id, LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))), r.Name
              FROM Parish.Staff AS s
                   INNER JOIN dbo.UserDetails AS u ON u.Id = s.UserId AND u.IsDeleted = 0 AND u.IsActive = 1
                   LEFT JOIN dbo.Role AS r ON r.Id = u.PrimaryRoleId
              WHERE s.ParishId = @ParishId AND s.IsDeleted = 0 AND s.IsArchived = 0) AS x
        GROUP BY x.UserId;

    IF @ActionId IN (1, 2) AND @MessageUserId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM @People WHERE UserId = @MessageUserId)
    BEGIN
        SELECT -3 AS Result;
        RETURN;
    END

    IF @ActionId = 1
    BEGIN
        DECLARE @Outcome int;
        BEGIN TRY
            BEGIN TRANSACTION;
            -- The parish's rows are locked while counted, so two adds at once cannot pass the limit together.
            IF (SELECT COUNT(1) FROM Parish.DirectoryContact WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId AND IsDeleted = 0) >= @MaxRows
                SET @Outcome = -2;
            ELSE IF EXISTS (SELECT 1 FROM Parish.DirectoryContact WHERE ParishId = @ParishId AND Topic = @Topic AND IsDeleted = 0)
                SET @Outcome = -1;
            ELSE
            BEGIN
                INSERT INTO Parish.DirectoryContact (ParishId, Topic, ContactName, Phone, Email, MessageUserId, SortOrder, CreatedBy)
                VALUES (@ParishId, @Topic, @ContactName, @Phone, @Email, @MessageUserId, ISNULL(@SortOrder, 0), @UserId);
                SET @Outcome = CAST(SCOPE_IDENTITY() AS int);
            END
            COMMIT TRANSACTION;
            SELECT @Outcome AS Result;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            IF ERROR_NUMBER() IN (2601, 2627) BEGIN SELECT -1 AS Result; RETURN; END;
            THROW;
        END CATCH
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM Parish.DirectoryContact WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0)
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END
        IF EXISTS (SELECT 1 FROM Parish.DirectoryContact WHERE ParishId = @ParishId AND Topic = @Topic AND IsDeleted = 0 AND Id <> @Id)
        BEGIN
            SELECT -1 AS Result;
            RETURN;
        END
        BEGIN TRY
            UPDATE Parish.DirectoryContact
            SET Topic = @Topic, ContactName = @ContactName, Phone = @Phone, Email = @Email, MessageUserId = @MessageUserId,
                SortOrder = ISNULL(@SortOrder, 0), UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;
            SELECT CASE WHEN @@ROWCOUNT = 1 THEN 1 ELSE 0 END AS Result;
        END TRY
        BEGIN CATCH
            IF ERROR_NUMBER() IN (2601, 2627) BEGIN SELECT -1 AS Result; RETURN; END;
            THROW;
        END CATCH
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        UPDATE Parish.DirectoryContact
        SET IsDeleted = 1, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;
        SELECT CASE WHEN @@ROWCOUNT = 1 THEN 1 ELSE 0 END AS Result;
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        SELECT c.Id, c.Topic, c.ContactName, c.Phone, c.Email, c.MessageUserId, c.SortOrder
        FROM Parish.DirectoryContact AS c
        WHERE c.Id = @Id AND c.ParishId = @ParishId AND c.IsDeleted = 0;
        RETURN;
    END

    IF @ActionId = 5
    BEGIN
        SELECT TOP (@MaxRows) c.Id, c.Topic, c.ContactName, c.Phone, c.Email, c.MessageUserId, c.SortOrder,
               LTRIM(RTRIM(u.FirstName + N' ' + ISNULL(u.LastName, N''))) AS MessageUserName,
               CAST(CASE WHEN u.IsActive = 1 AND u.IsDeleted = 0 AND u.Id <> ISNULL(@UserId, 0) THEN 1 ELSE 0 END AS bit) AS CanMessage
        FROM Parish.DirectoryContact AS c
             LEFT JOIN dbo.UserDetails AS u ON u.Id = c.MessageUserId
        WHERE c.ParishId = @ParishId AND c.IsDeleted = 0
        ORDER BY c.SortOrder, c.Topic, c.Id;
        RETURN;
    END

    IF @ActionId = 6
    BEGIN
        SELECT p.UserId AS Id, p.Name, p.RoleName
        FROM @People AS p
        ORDER BY p.Name, p.UserId;
        RETURN;
    END;

    THROW 50001, N'Parish.usp_DirectoryContact_Manage: unknown ActionId.', 1;
END
GO
