-- News reach: which users of the audience opened a diocese news item.
-- dbo.NewsView: one row per user and item, written the first time a Parish portal user opens a diocese item (GetNewsById of the Parish API).
-- dbo.usp_NewsView_Manage:
--   ActionId 1 (record): @CallerId opened @NewsId; a live diocese item of @DioceseId and a live user of a parish of that diocese; a second open changes nothing.
--   ActionId 2 (reach):  for the diocese items @NewsIds of @DioceseId, one row NewsId, AudienceCount, ViewedCount.
--     Audience = the active, live users of the target parishes (every parish of the diocese when All Parishes is on) who, when the item has roles, hold one of them
--     (primary role or an extra role, the same match as the visibility rule of dbo.usp_News_Manage). Viewed = the audience users with a dbo.NewsView row.
-- Depends on: 158_dbo_News.sql (dbo.News, dbo.NewsParish, dbo.NewsRole, dbo.NewsIdListType). Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.NewsView', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.NewsView
    (
        NewsId   int          NOT NULL,
        UserId   int          NOT NULL,
        ViewedAt datetime2(0) NOT NULL CONSTRAINT DF_NewsView_ViewedAt DEFAULT (CAST(SYSUTCDATETIME() AS datetime2(0))),
        CONSTRAINT PK_NewsView PRIMARY KEY CLUSTERED (NewsId, UserId),
        CONSTRAINT FK_NewsView_News FOREIGN KEY (NewsId) REFERENCES dbo.News (Id)
    );
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_NewsView_Manage
    @ActionId  int,
    @DioceseId int,
    @CallerId  int                = NULL,
    @NewsId    int                = NULL,
    @NewsIds   dbo.NewsIdListType READONLY
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ActionId NOT BETWEEN 1 AND 2
        THROW 50001, 'Unknown ActionId.', 1;

    IF @ActionId = 1
    BEGIN
        INSERT INTO dbo.NewsView (NewsId, UserId)
        SELECT n.Id, u.Id
        FROM dbo.News AS n
        INNER JOIN dbo.UserDetails AS u ON u.Id = @CallerId AND u.IsDeleted = 0 AND u.ParishId IS NOT NULL
        INNER JOIN dbo.Parish AS p ON p.Id = u.ParishId AND p.DioceseId = @DioceseId
        WHERE n.Id = @NewsId AND n.DioceseId = @DioceseId AND n.ParishId IS NULL AND n.IsDeleted = 0
          AND NOT EXISTS (SELECT 1 FROM dbo.NewsView AS v WHERE v.NewsId = n.Id AND v.UserId = u.Id);
        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    -- Reach (2).
    SELECT n.Id AS NewsId,
           COUNT(u.Id) AS AudienceCount,
           COUNT(v.UserId) AS ViewedCount
    FROM @NewsIds AS x
    INNER JOIN dbo.News AS n ON n.Id = x.Id AND n.DioceseId = @DioceseId AND n.ParishId IS NULL AND n.IsDeleted = 0
    LEFT JOIN dbo.UserDetails AS u
           ON u.IsDeleted = 0 AND u.IsActive = 1 AND u.ParishId IS NOT NULL
          AND ((n.AllParishes = 1 AND EXISTS (SELECT 1 FROM dbo.Parish AS p WHERE p.Id = u.ParishId AND p.DioceseId = @DioceseId AND p.IsDeleted = 0))
               OR (n.AllParishes = 0 AND EXISTS (SELECT 1 FROM dbo.NewsParish AS np WHERE np.NewsId = n.Id AND np.ParishId = u.ParishId)))
          AND (NOT EXISTS (SELECT 1 FROM dbo.NewsRole AS nr WHERE nr.NewsId = n.Id)
               OR EXISTS (SELECT 1 FROM dbo.NewsRole AS nr WHERE nr.NewsId = n.Id AND nr.RoleId = u.PrimaryRoleId)
               OR EXISTS (SELECT 1 FROM dbo.NewsRole AS nr INNER JOIN dbo.UserRole AS ur ON ur.RoleId = nr.RoleId WHERE nr.NewsId = n.Id AND ur.UserId = u.Id))
    LEFT JOIN dbo.NewsView AS v ON v.NewsId = n.Id AND v.UserId = u.Id
    GROUP BY n.Id;
END
GO
