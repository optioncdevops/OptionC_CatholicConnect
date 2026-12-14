-- =============================================================================================================
-- Script      : 909_Parish_DocumentCenter_Tables.sql
-- Database    : optionccom_parish
-- Schema      : Parish
-- Purpose     : Documents Center, phase DC1 (owner decisions D1 to D5): the tables of the parish document library (menu Document Library, feature 320) and of
--               the Documents Center the parishioners read (menu Documents Center, feature 321), and the six default categories of every parish.
--               New module, no legacy table. The parish is always the signed-in user's (UserContextData.ParishId); no diocese documents (D5).
-- Objects     :
--   Parish.DocumentCategory   a category of a parish: Name (unique per parish among the live rows), Description, SortOrder (0 to 999), IsActive (an inactive
--                             category hides its documents from the Documents Center), soft delete, audit.
--   Parish.Document           a document of a parish: the category, the title (unique per parish among the live rows), the description, the access mode
--                             (1 View Only, 2 View And Download, 3 Link), the link (a Link document only: a portal page starting with / or an https address),
--                             the keywords (searched, never shown), the tag and the day it shows until, IsFeatured (at most 4 published, checked by the
--                             procedure), the status (1 Draft, 2 Published), the publish and expiry days, the seven Show flags of the details shown to
--                             parishioners (D4), soft delete, audit.
--   Parish.DocumentFile       a file of a document in one language (dbo.Language): the client's file name (only for the download name), the server's file
--                             name (a GUID plus the extension, unique), the extension, the media type the server chose from the content signature, the size.
--                             IsCurrent 1 is the file shown; a replaced or removed file keeps its row (IsCurrent 0) so the activity keeps its file. One
--                             current file per document and language.
--   Parish.DocumentActivity   one preview (1) or download (2) of a file by a user, for the view and download counts.
--   Parish.usp_DocumentCategory_SeedDefaults  adds the six default categories (Parish Forms, Registration Forms, Sacrament Forms, Volunteer Forms,
--                             Financial Statements, Church Policies) to a parish that has no category row at all (live or deleted); called by
--                             usp_DocumentCategory_Manage (list) and usp_Document_Manage (options) so a parish created later gets them on first use.
--   Seed                      the six default categories for every live parish that has no category row.
-- Indexes     : UX_DocumentCategory_Name (ParishId, Name) live rows; UX_Document_Title (ParishId, Title) live rows; IX_Document_List (ParishId, Status,
--               CategoryId) INCLUDE the list columns, live rows; IX_Document_CategoryId (CategoryId) live rows (the in-use check and the counts);
--               UX_DocumentFile_Current (DocumentId, LanguageId) current files; UX_DocumentFile_StoredFileName; IX_DocumentActivity_Document
--               (DocumentId, ActivityType) (the counts); IX_DocumentActivity_User (UserId, CreatedAt); IX_DocumentActivity_File (DocumentFileId).
-- Plan check  : no list here (the lists are in scripts 910 to 912).
-- Depends on  : 005_dbo_UserDetails.sql, 013_dbo_Parish.sql, 089_Parish_MassSchedule.sql (dbo.Language).
-- Re-runnable : yes (IF OBJECT_ID, CREATE OR ALTER, NOT EXISTS). Run with sqlcmd -C -I -b -d optionccom_parish.
-- No secrets, no personal data.
-- =============================================================================================================

SET NOCOUNT ON;
GO

IF OBJECT_ID(N'Parish.DocumentCategory', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.DocumentCategory
    (
        Id          int           IDENTITY (1, 1) NOT NULL,
        ParishId    int           NOT NULL,
        Name        nvarchar(100) NOT NULL,
        Description nvarchar(250) NULL,
        SortOrder   int           NOT NULL CONSTRAINT DF_DocumentCategory_SortOrder DEFAULT (0),
        IsActive    bit           NOT NULL CONSTRAINT DF_DocumentCategory_IsActive DEFAULT (1),
        IsDeleted   bit           NOT NULL CONSTRAINT DF_DocumentCategory_IsDeleted DEFAULT (0),
        CreatedBy   int           NULL,
        CreatedAt   datetime2(3)  NOT NULL CONSTRAINT DF_DocumentCategory_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy   int           NULL,
        UpdatedAt   datetime2(3)  NULL,
        CONSTRAINT PK_DocumentCategory PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_DocumentCategory_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT CK_DocumentCategory_SortOrder CHECK (SortOrder BETWEEN 0 AND 999)
    );
    CREATE UNIQUE INDEX UX_DocumentCategory_Name ON Parish.DocumentCategory (ParishId, Name) INCLUDE (SortOrder, IsActive, Description) WHERE IsDeleted = 0;
END
GO

IF OBJECT_ID(N'Parish.Document', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.Document
    (
        Id              int           IDENTITY (1, 1) NOT NULL,
        ParishId        int           NOT NULL,
        CategoryId      int           NOT NULL,
        Title           nvarchar(150) NOT NULL,
        Description     nvarchar(500) NULL,
        AccessMode      tinyint       NOT NULL,
        LinkUrl         nvarchar(500) NULL,
        Keywords        nvarchar(300) NULL,
        TagText         nvarchar(50)  NULL,
        TagDate         date          NULL,
        IsFeatured      bit           NOT NULL CONSTRAINT DF_Document_IsFeatured DEFAULT (0),
        Status          tinyint       NOT NULL CONSTRAINT DF_Document_Status DEFAULT (1),
        PublishFrom     date          NULL,
        ExpireOn        date          NULL,
        ShowDescription bit           NOT NULL CONSTRAINT DF_Document_ShowDescription DEFAULT (1),
        ShowFileType    bit           NOT NULL CONSTRAINT DF_Document_ShowFileType DEFAULT (1),
        ShowFileSize    bit           NOT NULL CONSTRAINT DF_Document_ShowFileSize DEFAULT (1),
        ShowUpdatedDate bit           NOT NULL CONSTRAINT DF_Document_ShowUpdatedDate DEFAULT (1),
        ShowLanguage    bit           NOT NULL CONSTRAINT DF_Document_ShowLanguage DEFAULT (1),
        ShowUploadedBy  bit           NOT NULL CONSTRAINT DF_Document_ShowUploadedBy DEFAULT (0),
        ShowTag         bit           NOT NULL CONSTRAINT DF_Document_ShowTag DEFAULT (1),
        IsDeleted       bit           NOT NULL CONSTRAINT DF_Document_IsDeleted DEFAULT (0),
        CreatedBy       int           NULL,
        CreatedAt       datetime2(3)  NOT NULL CONSTRAINT DF_Document_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy       int           NULL,
        UpdatedAt       datetime2(3)  NULL,
        CONSTRAINT PK_Document PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Document_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_Document_DocumentCategory FOREIGN KEY (CategoryId) REFERENCES Parish.DocumentCategory (Id),
        CONSTRAINT CK_Document_AccessMode CHECK (AccessMode IN (1, 2, 3)),
        CONSTRAINT CK_Document_Status CHECK (Status IN (1, 2)),
        CONSTRAINT CK_Document_Link CHECK ((AccessMode = 3 AND LinkUrl IS NOT NULL) OR (AccessMode <> 3 AND LinkUrl IS NULL)),
        CONSTRAINT CK_Document_Dates CHECK (PublishFrom IS NULL OR ExpireOn IS NULL OR ExpireOn >= PublishFrom),
        CONSTRAINT CK_Document_TagDate CHECK (TagDate IS NULL OR TagText IS NOT NULL)
    );
    CREATE UNIQUE INDEX UX_Document_Title ON Parish.Document (ParishId, Title) WHERE IsDeleted = 0;
    CREATE INDEX IX_Document_List ON Parish.Document (ParishId, Status, CategoryId)
        INCLUDE (Title, AccessMode, IsFeatured, PublishFrom, ExpireOn, CreatedAt, UpdatedAt) WHERE IsDeleted = 0;
    CREATE INDEX IX_Document_CategoryId ON Parish.Document (CategoryId) INCLUDE (Status, PublishFrom, ExpireOn) WHERE IsDeleted = 0;
END
GO

IF OBJECT_ID(N'Parish.DocumentFile', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.DocumentFile
    (
        Id               int           IDENTITY (1, 1) NOT NULL,
        DocumentId       int           NOT NULL,
        LanguageId       int           NOT NULL,
        OriginalFileName nvarchar(260) NOT NULL,
        StoredFileName   nvarchar(100) NOT NULL,
        FileExtension    varchar(10)   NOT NULL,
        ContentType      varchar(100)  NOT NULL,
        SizeBytes        int           NOT NULL,
        IsCurrent        bit           NOT NULL CONSTRAINT DF_DocumentFile_IsCurrent DEFAULT (1),
        CreatedBy        int           NULL,
        CreatedAt        datetime2(3)  NOT NULL CONSTRAINT DF_DocumentFile_CreatedAt DEFAULT (SYSUTCDATETIME()),
        RemovedBy        int           NULL,
        RemovedAt        datetime2(3)  NULL,
        CONSTRAINT PK_DocumentFile PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_DocumentFile_Document FOREIGN KEY (DocumentId) REFERENCES Parish.Document (Id),
        CONSTRAINT FK_DocumentFile_Language FOREIGN KEY (LanguageId) REFERENCES dbo.Language (Id),
        CONSTRAINT CK_DocumentFile_SizeBytes CHECK (SizeBytes > 0 AND SizeBytes <= 10485760),
        CONSTRAINT CK_DocumentFile_FileExtension CHECK (FileExtension IN ('.pdf', '.docx', '.xlsx', '.doc', '.xls', '.jpg', '.png'))
    );
    CREATE UNIQUE INDEX UX_DocumentFile_Current ON Parish.DocumentFile (DocumentId, LanguageId) INCLUDE (FileExtension, SizeBytes) WHERE IsCurrent = 1;
    CREATE UNIQUE INDEX UX_DocumentFile_StoredFileName ON Parish.DocumentFile (StoredFileName);
END
GO

IF OBJECT_ID(N'Parish.DocumentActivity', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.DocumentActivity
    (
        Id             bigint       IDENTITY (1, 1) NOT NULL,
        DocumentId     int          NOT NULL,
        DocumentFileId int          NOT NULL,
        UserId         int          NOT NULL,
        ActivityType   tinyint      NOT NULL,
        CreatedAt      datetime2(3) NOT NULL CONSTRAINT DF_DocumentActivity_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_DocumentActivity PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_DocumentActivity_Document FOREIGN KEY (DocumentId) REFERENCES Parish.Document (Id),
        CONSTRAINT FK_DocumentActivity_DocumentFile FOREIGN KEY (DocumentFileId) REFERENCES Parish.DocumentFile (Id),
        CONSTRAINT FK_DocumentActivity_UserDetails FOREIGN KEY (UserId) REFERENCES dbo.UserDetails (Id),
        CONSTRAINT CK_DocumentActivity_ActivityType CHECK (ActivityType IN (1, 2))
    );
    CREATE INDEX IX_DocumentActivity_Document ON Parish.DocumentActivity (DocumentId, ActivityType);
    CREATE INDEX IX_DocumentActivity_User ON Parish.DocumentActivity (UserId, CreatedAt);
    CREATE INDEX IX_DocumentActivity_File ON Parish.DocumentActivity (DocumentFileId);
END
GO

CREATE OR ALTER PROCEDURE Parish.usp_DocumentCategory_SeedDefaults
    @ParishId int,
    @UserId   int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    -- Only a live parish that has never had a category gets the defaults; a parish that deleted them keeps its choice.
    IF NOT EXISTS (SELECT 1 FROM dbo.Parish WHERE Id = @ParishId AND IsDeleted = 0)
        RETURN;

    BEGIN TRANSACTION;

    IF NOT EXISTS (SELECT 1 FROM Parish.DocumentCategory WITH (UPDLOCK, HOLDLOCK) WHERE ParishId = @ParishId)
        INSERT INTO Parish.DocumentCategory (ParishId, Name, Description, SortOrder, IsActive, CreatedBy)
        SELECT @ParishId, v.Name, v.Description, v.SortOrder, 1, @UserId
        FROM (VALUES (N'Parish Forms', N'General forms of the parish.', 1),
                     (N'Registration Forms', N'Family and member registration forms.', 2),
                     (N'Sacrament Forms', N'Forms for baptism, first communion, confirmation and marriage.', 3),
                     (N'Volunteer Forms', N'Forms for volunteers and ministries.', 4),
                     (N'Financial Statements', N'Financial reports and statements of the parish.', 5),
                     (N'Church Policies', N'Policies and guidelines of the parish.', 6)) AS v (Name, Description, SortOrder);

    COMMIT TRANSACTION;
END
GO

INSERT INTO Parish.DocumentCategory (ParishId, Name, Description, SortOrder, IsActive)
SELECT p.Id, v.Name, v.Description, v.SortOrder, 1
FROM dbo.Parish AS p
     CROSS JOIN (VALUES (N'Parish Forms', N'General forms of the parish.', 1),
                        (N'Registration Forms', N'Family and member registration forms.', 2),
                        (N'Sacrament Forms', N'Forms for baptism, first communion, confirmation and marriage.', 3),
                        (N'Volunteer Forms', N'Forms for volunteers and ministries.', 4),
                        (N'Financial Statements', N'Financial reports and statements of the parish.', 5),
                        (N'Church Policies', N'Policies and guidelines of the parish.', 6)) AS v (Name, Description, SortOrder)
WHERE p.IsDeleted = 0
  AND NOT EXISTS (SELECT 1 FROM Parish.DocumentCategory AS c WHERE c.ParishId = p.Id);
GO
