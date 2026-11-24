-- The index on the role of dbo.NewsRole (script 158, News of the Diocese and Parish portals; review of 2026-11-23, rule 0.28.7: every foreign key column that a delete
-- or a lookup reads by itself has an index). dbo.NewsRole's primary key is (NewsId, RoleId), so a lookup by role (the foreign key check when a role is removed, a future
-- "news of this role" read) had no seekable index.
--   IX_NewsRole_RoleId  dbo.NewsRole (RoleId); the key of the clustered index (NewsId) is carried along, so it covers a lookup of the items of a role.
-- No procedure changes. Depends on: 158_dbo_News.sql. Safe to run more than once. Run with sqlcmd -C -I -b. Applied twice to the shared development database on 2026-11-23.

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.NewsRole') AND name = N'IX_NewsRole_RoleId')
    CREATE INDEX IX_NewsRole_RoleId ON dbo.NewsRole (RoleId);
GO
