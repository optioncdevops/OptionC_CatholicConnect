-- dbo.UserDetails gets its final password shape (owner requests 2026-11-11): every account has a password, PasswordHash is gone and
-- PasswordEncrypted is the column right after Email. A table created by script 005 since 2026-11-11 already has this shape, so on such a
-- database steps 1 to 3 change nothing; they work on a table built before then.
--   1. Every account that has no password (PasswordEncrypted IS NULL, for example an account whose PBKDF2 hash was removed by script 049)
--      gets the default password, encrypted in SQL Server with dbo.usp_Password_Encrypt (script 042). Accounts that have a password keep it.
--      The default password is the sqlcmd variable DefaultUserPassword: give it as an environment variable, never in a file and never with
--      -v (which would leave it in the command history); 8 to 40 characters, no single quote. It is checked and used only when an account
--      without a password exists, so any value is accepted on a database where every account has one. Hand the default password to the
--      owners of the changed accounts (the script prints how many there are) and ask them to change it.
--   2. PasswordEncrypted becomes NOT NULL, so no account is saved without a password again. Every procedure that inserts an account already
--      stores an encrypted password (scripts 044, 046, 047, 048 and the go-live scripts).
--   3. The table is rebuilt when it still has PasswordHash or PasswordEncrypted is not the column right after Email (SQL Server cannot move
--      or drop a column that a check constraint and an index use without this). In one transaction: the foreign keys of other tables to
--      dbo.UserDetails are dropped, the rows are copied (identity values kept) into a new table with every column except PasswordHash and
--      PasswordEncrypted placed after Email, the old table is dropped, the new one takes its name, the identity seed is restored, and the
--      primary key, defaults, check constraints, foreign keys and indexes are created again exactly as they were, read from the catalog
--      before the rebuild. CK_UserDetails_PasswordHash_Empty is not re-created, and an index that included PasswordHash includes
--      PasswordEncrypted instead (UX_UserDetails_Email, as script 005 creates it).
--   4. The cached ad-hoc plans are cleared, so the batch text that carried the password does not stay in the plan cache (needs
--      ALTER SERVER STATE, as rule 10 of Source/Database/README.md).
-- Depends on: 042 (PasswordKey, dbo.usp_Password_Encrypt) and 049. Safe to run more than once. Run with sqlcmd -C -I -b and the environment
-- variables DbMasterKeyPassword (script 042) and DefaultUserPassword set.

SET NOCOUNT ON;
SET XACT_ABORT ON;

IF EXISTS (SELECT 1 FROM dbo.UserDetails WHERE PasswordEncrypted IS NULL)
BEGIN
    DECLARE @DefaultPassword nvarchar(50) = N'$(DefaultUserPassword)';

    IF LEN(@DefaultPassword) NOT BETWEEN 8 AND 40
        THROW 50050, 'DefaultUserPassword must have 8 to 40 characters.', 1;

    DECLARE @DefaultPasswordEncrypted varbinary(512);
    EXEC dbo.usp_Password_Encrypt @Password = @DefaultPassword, @PasswordEncrypted = @DefaultPasswordEncrypted OUTPUT;

    UPDATE dbo.UserDetails
    SET PasswordEncrypted = @DefaultPasswordEncrypted, UpdatedAt = SYSUTCDATETIME()
    WHERE PasswordEncrypted IS NULL;

    PRINT CONCAT(@@ROWCOUNT, ' account(s) without a password got the default password.');
END
GO

IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.UserDetails') AND name = N'PasswordEncrypted' AND is_nullable = 1)
    ALTER TABLE dbo.UserDetails ALTER COLUMN PasswordEncrypted varbinary(512) NOT NULL;
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @TableId int = OBJECT_ID(N'dbo.UserDetails');
DECLARE @EmailColumnId int = (SELECT column_id FROM sys.columns WHERE object_id = @TableId AND name = N'Email');
DECLARE @ColumnAfterEmail sysname = (SELECT TOP (1) name FROM sys.columns WHERE object_id = @TableId AND column_id > @EmailColumnId ORDER BY column_id);

IF COL_LENGTH(N'dbo.UserDetails', N'PasswordHash') IS NOT NULL OR @ColumnAfterEmail <> N'PasswordEncrypted'
BEGIN
    DECLARE @Step TABLE (Phase tinyint NOT NULL, Seq int IDENTITY (1, 1) NOT NULL, Statement nvarchar(max) NOT NULL);
    DECLARE @Columns nvarchar(max), @IdentityCurrent bigint = CONVERT(bigint, IDENT_CURRENT(N'dbo.UserDetails'));

    -- The column list in the final order: every column but PasswordHash, PasswordEncrypted right after Email.
    SELECT @Columns = STRING_AGG(CONVERT(nvarchar(max), QUOTENAME(c.name)), N', ')
                      WITHIN GROUP (ORDER BY CASE WHEN c.name = N'PasswordEncrypted' THEN @EmailColumnId ELSE c.column_id END,
                                             CASE WHEN c.name = N'PasswordEncrypted' THEN 1 ELSE 0 END)
    FROM sys.columns AS c
    WHERE c.object_id = @TableId AND c.name <> N'PasswordHash';

    -- Phase 1: the foreign keys of other tables to dbo.UserDetails are dropped (they are created again in phase 6).
    INSERT INTO @Step (Phase, Statement)
    SELECT 1, N'ALTER TABLE ' + QUOTENAME(OBJECT_SCHEMA_NAME(fk.parent_object_id)) + N'.' + QUOTENAME(OBJECT_NAME(fk.parent_object_id))
              + N' DROP CONSTRAINT ' + QUOTENAME(fk.name) + N';'
    FROM sys.foreign_keys AS fk
    WHERE fk.referenced_object_id = @TableId AND fk.parent_object_id <> @TableId;

    -- Phase 2: copy, swap and restore the identity seed.
    INSERT INTO @Step (Phase, Statement)
    VALUES (2, N'SELECT ' + @Columns + N' INTO dbo.UserDetails_Rebuild FROM dbo.UserDetails WITH (TABLOCKX);'),
           (2, N'DROP TABLE dbo.UserDetails;'),
           (2, N'EXEC sys.sp_rename @objname = N''dbo.UserDetails_Rebuild'', @newname = N''UserDetails'', @objtype = N''OBJECT'';'),
           (2, N'DBCC CHECKIDENT (N''dbo.UserDetails'', RESEED, ' + CONVERT(nvarchar(20), @IdentityCurrent) + N') WITH NO_INFOMSGS;');

    -- Phase 3: the primary key.
    INSERT INTO @Step (Phase, Statement)
    SELECT 3, N'ALTER TABLE dbo.UserDetails ADD CONSTRAINT ' + QUOTENAME(i.name) + N' PRIMARY KEY ' + i.type_desc COLLATE DATABASE_DEFAULT + N' ('
              + (SELECT STRING_AGG(CONVERT(nvarchar(max), QUOTENAME(COL_NAME(ic.object_id, ic.column_id)) + CASE WHEN ic.is_descending_key = 1 THEN N' DESC' ELSE N'' END), N', ')
                        WITHIN GROUP (ORDER BY ic.key_ordinal)
                 FROM sys.index_columns AS ic WHERE ic.object_id = i.object_id AND ic.index_id = i.index_id AND ic.key_ordinal > 0) + N');'
    FROM sys.indexes AS i
    WHERE i.object_id = @TableId AND i.is_primary_key = 1;

    -- Phase 4: the defaults and the check constraints (not the ones on PasswordHash).
    INSERT INTO @Step (Phase, Statement)
    SELECT 4, N'ALTER TABLE dbo.UserDetails ADD CONSTRAINT ' + QUOTENAME(dc.name) + N' DEFAULT ' + dc.definition + N' FOR ' + QUOTENAME(COL_NAME(dc.parent_object_id, dc.parent_column_id)) + N';'
    FROM sys.default_constraints AS dc
    WHERE dc.parent_object_id = @TableId AND COL_NAME(dc.parent_object_id, dc.parent_column_id) <> N'PasswordHash'
    UNION ALL
    SELECT 4, N'ALTER TABLE dbo.UserDetails WITH CHECK ADD CONSTRAINT ' + QUOTENAME(cc.name) + N' CHECK ' + cc.definition + N';'
    FROM sys.check_constraints AS cc
    WHERE cc.parent_object_id = @TableId AND cc.definition NOT LIKE N'%PasswordHash%';

    -- Phase 5: the indexes (an included PasswordHash becomes PasswordEncrypted).
    INSERT INTO @Step (Phase, Statement)
    SELECT 5, N'CREATE ' + CASE WHEN i.is_unique = 1 THEN N'UNIQUE ' ELSE N'' END + i.type_desc COLLATE DATABASE_DEFAULT + N' INDEX ' + QUOTENAME(i.name) + N' ON dbo.UserDetails ('
              + (SELECT STRING_AGG(CONVERT(nvarchar(max), QUOTENAME(COL_NAME(ic.object_id, ic.column_id)) + CASE WHEN ic.is_descending_key = 1 THEN N' DESC' ELSE N'' END), N', ')
                        WITHIN GROUP (ORDER BY ic.key_ordinal)
                 FROM sys.index_columns AS ic WHERE ic.object_id = i.object_id AND ic.index_id = i.index_id AND ic.key_ordinal > 0) + N')'
              + ISNULL(N' INCLUDE (' + (SELECT STRING_AGG(CONVERT(nvarchar(max), QUOTENAME(CASE WHEN COL_NAME(ic.object_id, ic.column_id) = N'PasswordHash' THEN N'PasswordEncrypted'
                                                                                                  ELSE COL_NAME(ic.object_id, ic.column_id) END)), N', ')
                                               WITHIN GROUP (ORDER BY ic.index_column_id)
                                        FROM sys.index_columns AS ic WHERE ic.object_id = i.object_id AND ic.index_id = i.index_id AND ic.is_included_column = 1) + N')', N'')
              + ISNULL(N' WHERE ' + i.filter_definition, N'') + N';'
    FROM sys.indexes AS i
    WHERE i.object_id = @TableId AND i.type > 0 AND i.is_primary_key = 0 AND i.is_unique_constraint = 0;

    -- Phase 6: the foreign keys of dbo.UserDetails and those of other tables to it.
    INSERT INTO @Step (Phase, Statement)
    SELECT 6, N'ALTER TABLE ' + QUOTENAME(OBJECT_SCHEMA_NAME(fk.parent_object_id)) + N'.' + QUOTENAME(OBJECT_NAME(fk.parent_object_id))
              + N' WITH CHECK ADD CONSTRAINT ' + QUOTENAME(fk.name) + N' FOREIGN KEY ('
              + (SELECT STRING_AGG(CONVERT(nvarchar(max), QUOTENAME(COL_NAME(fkc.parent_object_id, fkc.parent_column_id))), N', ') WITHIN GROUP (ORDER BY fkc.constraint_column_id)
                 FROM sys.foreign_key_columns AS fkc WHERE fkc.constraint_object_id = fk.object_id)
              + N') REFERENCES ' + QUOTENAME(OBJECT_SCHEMA_NAME(fk.referenced_object_id)) + N'.' + QUOTENAME(OBJECT_NAME(fk.referenced_object_id)) + N' ('
              + (SELECT STRING_AGG(CONVERT(nvarchar(max), QUOTENAME(COL_NAME(fkc.referenced_object_id, fkc.referenced_column_id))), N', ') WITHIN GROUP (ORDER BY fkc.constraint_column_id)
                 FROM sys.foreign_key_columns AS fkc WHERE fkc.constraint_object_id = fk.object_id) + N')'
              + CASE fk.delete_referential_action WHEN 1 THEN N' ON DELETE CASCADE' WHEN 2 THEN N' ON DELETE SET NULL' WHEN 3 THEN N' ON DELETE SET DEFAULT' ELSE N'' END
              + CASE fk.update_referential_action WHEN 1 THEN N' ON UPDATE CASCADE' WHEN 2 THEN N' ON UPDATE SET NULL' WHEN 3 THEN N' ON UPDATE SET DEFAULT' ELSE N'' END + N';'
    FROM sys.foreign_keys AS fk
    WHERE fk.parent_object_id = @TableId OR fk.referenced_object_id = @TableId;

    DECLARE @Statement nvarchar(max), @Count int = 0;

    BEGIN TRANSACTION;

    DECLARE StepCursor CURSOR LOCAL STATIC FOR SELECT Statement FROM @Step ORDER BY Phase, Seq;
    OPEN StepCursor;
    FETCH NEXT FROM StepCursor INTO @Statement;
    WHILE @@FETCH_STATUS = 0
    BEGIN
        EXEC sys.sp_executesql @Statement;
        SET @Count += 1;
        FETCH NEXT FROM StepCursor INTO @Statement;
    END
    CLOSE StepCursor;
    DEALLOCATE StepCursor;

    COMMIT TRANSACTION;

    PRINT CONCAT('dbo.UserDetails rebuilt (', @Count, ' statements): PasswordHash removed, PasswordEncrypted placed after Email.');
END
GO

DBCC FREESYSTEMCACHE (N'SQL Plans') WITH NO_INFOMSGS;
GO
