-- Communication Center, Pastor And Bulletin tab (owner request 2026-12-11): pastor letters and parish bulletins published by the parish office, in place of the
-- sample content of the page, and the count of the tile above the tabs.
--
-- Parish.PastorPost                     one row per letter (PostType 1) or bulletin (PostType 2) of a parish; Body is plain text (paragraphs split by blank lines);
--                                       deleted rows are kept with IsDeleted = 1.
-- Parish.usp_PastorPost_Manage:
--   1 = list (One)          @PostType, @PageNumber, @PageSize: the posts of the type, newest first: Id, PostType, Title, Summary, Body, PublishedAt, AuthorName; then TotalCount
--   2 = add (Two)           @PostType, @Title, @Summary, @Body: the parish office only (a role other than member 10). Result: the new Id; 0 for a member
--   3 = delete (Three)      @Id: the parish office only, a post of the parish. Result: 1 deleted; 0 not found or a member
--   4 = summary (Four)      NewCount (posts of either type published in the last 7 days), CanPublish (1 for the parish office)
-- Depends on: dbo.Parish, dbo.UserDetails. Safe to run more than once. Run with sqlcmd -I.

IF OBJECT_ID(N'Parish.PastorPost', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.PastorPost
    (
        Id          int            IDENTITY (1, 1) NOT NULL,
        ParishId    int            NOT NULL,
        PostType    tinyint        NOT NULL,
        Title       nvarchar(150)  NOT NULL,
        Summary     nvarchar(300)  NULL,
        Body        nvarchar(4000) NOT NULL,
        PublishedAt datetime2(3)   NOT NULL CONSTRAINT DF_PastorPost_PublishedAt DEFAULT (SYSUTCDATETIME()),
        CreatedBy   int            NOT NULL,
        IsDeleted   bit            NOT NULL CONSTRAINT DF_PastorPost_IsDeleted DEFAULT (0),
        DeletedBy   int            NULL,
        DeletedAt   datetime2(3)   NULL,
        CONSTRAINT PK_PastorPost PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_PastorPost_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_PastorPost_CreatedBy FOREIGN KEY (CreatedBy) REFERENCES dbo.UserDetails (Id),
        CONSTRAINT FK_PastorPost_DeletedBy FOREIGN KEY (DeletedBy) REFERENCES dbo.UserDetails (Id),
        CONSTRAINT CK_PastorPost_PostType CHECK (PostType IN (1, 2))
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PastorPost_Parish_Type' AND object_id = OBJECT_ID(N'Parish.PastorPost'))
    CREATE INDEX IX_PastorPost_Parish_Type ON Parish.PastorPost (ParishId, PostType, PublishedAt DESC, Id DESC) WHERE IsDeleted = 0;
GO

CREATE OR ALTER PROCEDURE Parish.usp_PastorPost_Manage
    @ActionId   int,
    @ParishId   int,
    @UserId     int,
    @RoleId     int            = NULL,
    @Id         int            = NULL,
    @PostType   tinyint        = NULL,
    @Title      nvarchar(150)  = NULL,
    @Summary    nvarchar(300)  = NULL,
    @Body       nvarchar(4000) = NULL,
    @PageNumber int            = 1,
    @PageSize   int            = 10
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @MemberRoleId int = 10, @NewDays int = 7, @Now datetime2(3) = SYSUTCDATETIME();
    DECLARE @IsOffice bit = CASE WHEN @RoleId IS NOT NULL AND @RoleId <> @MemberRoleId THEN 1 ELSE 0 END;

    IF @ActionId = 1
    BEGIN
        SELECT p.Id, p.PostType, p.Title, p.Summary, p.Body, p.PublishedAt,
               LTRIM(u.FirstName + ISNULL(N' ' + u.LastName, N'')) AS AuthorName
        FROM Parish.PastorPost AS p
             JOIN dbo.UserDetails AS u ON u.Id = p.CreatedBy
        WHERE p.ParishId = @ParishId AND p.PostType = @PostType AND p.IsDeleted = 0
        ORDER BY p.PublishedAt DESC, p.Id DESC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(1) AS TotalCount
        FROM Parish.PastorPost
        WHERE ParishId = @ParishId AND PostType = @PostType AND IsDeleted = 0;
        RETURN;
    END

    IF @ActionId = 2
    BEGIN
        IF @IsOffice = 0
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        INSERT INTO Parish.PastorPost (ParishId, PostType, Title, Summary, Body, PublishedAt, CreatedBy)
        VALUES (@ParishId, @PostType, @Title, NULLIF(@Summary, N''), @Body, @Now, @UserId);
        SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
        RETURN;
    END

    IF @ActionId = 3
    BEGIN
        IF @IsOffice = 0
        BEGIN
            SELECT 0 AS Result;
            RETURN;
        END

        UPDATE Parish.PastorPost SET IsDeleted = 1, DeletedBy = @UserId, DeletedAt = @Now
        WHERE Id = @Id AND ParishId = @ParishId AND IsDeleted = 0;
        SELECT @@ROWCOUNT AS Result;
        RETURN;
    END

    IF @ActionId = 4
    BEGIN
        SELECT COUNT(1) AS NewCount, @IsOffice AS CanPublish
        FROM Parish.PastorPost
        WHERE ParishId = @ParishId AND IsDeleted = 0 AND PublishedAt >= DATEADD(DAY, -@NewDays, @Now);
        RETURN;
    END

    ;THROW 50001, N'Parish.usp_PastorPost_Manage: unknown @ActionId.', 1;
END
GO
