-- =============================================================================================================
-- Script      : 918_Parish_DocumentCenter_DC3_Tables.sql
-- Database    : optionccom_parish
-- Schema      : Parish
-- Purpose     : Documents Center, phase DC3: the tables, types and functions of the household-private documents (A), the personalised pre-filled PDF
--               forms (B) and the online forms (C). New module, no legacy table. The parish and the user are always the token's.
-- Objects     :
--   Parish.Document (columns)    Audience tinyint (1 All Parishioners, the default; 2 Selected Families), IsPersonalised bit (a View Only or View And Download
--                                document whose fillable PDF files are pre-filled with the reader's data). CK_Document_AccessMode now allows 4 Online Form
--                                (no file and no link); CK_Document_Audience; CK_Document_Personalised (only modes 1 and 2).
--   Parish.DocumentAudience      the families (Parish.Family) of a Selected Families document: PK (DocumentId, FamilyId). Replaced as a whole on save.
--   Parish.DocumentFieldMap      the data key (a fixed catalog in the API, DocumentPersonalisationKeys) put into one AcroForm field of one file. Keyed by
--                                DocumentFileId (not by language): each language file has its own field names, and a replaced file gets a new Id, so a map
--                                never points at fields of a file that is no longer shown. PK (DocumentFileId, FieldName).
--   Parish.DocumentFormField     one field of an Online Form document: Label, FieldType (1 Text, 2 Long Text, 3 Number, 4 Date, 5 Email, 6 Phone,
--                                7 Single Choice, 8 Multiple Choice, 9 Yes/No), IsRequired, Options (a JSON array of strings, choice types only), HelpText,
--                                SortOrder, IsActive (a field with answers is deactivated, never deleted), audit.
--   Parish.DocumentFormSubmission one submission of an online form by a user of the parish: FamilyId (the user's family at the time, NULL when none),
--                                SubmittedAt (UTC), Status (1 New, 2 Reviewed), ReviewedBy, ReviewedAt.
--   Parish.DocumentFormAnswer    the answer of one field in one submission: Value nvarchar(4000) (a Multiple Choice answer is a JSON array of the options).
--   Parish.DocumentFieldMapType  table type (FieldName, DataKey) of the field map save.
--   Parish.DocumentFormFieldType table type (RowNo, Id NULL for a new field, Label, FieldType, IsRequired, Options, HelpText, SortOrder, IsActive) of the
--                                form save.
--   Parish.DocumentFormAnswerType table type (FieldId, Value) of a submission.
--   Parish.fn_DocumentUserFamily (@ParishId, @UserId)  the member and the family of a user in the parish: the user's live, not archived member row whose
--                                family is live (the rule of script 885, the member self-service), the lowest member Id first. No row: no family.
--   Parish.fn_DocumentAudienceRecipient (@ParishId, @DocumentId)  the notification recipients of one document: Parish.fn_DocumentRecipient, and for a
--                                Selected Families document only the users whose family (fn_DocumentUserFamily) is one of its families.
-- Indexes     : PK_DocumentAudience (DocumentId, FamilyId); IX_DocumentAudience_FamilyId (FamilyId) (the visibility check of one user's family);
--               PK_DocumentFieldMap; IX_DocumentFormField_Document (DocumentId, SortOrder) INCLUDE the field columns;
--               IX_DocumentFormSubmission_Document (DocumentId, SubmittedAt) INCLUDE (UserId, FamilyId, Status) (the submissions list and export);
--               IX_DocumentFormSubmission_User (UserId, SubmittedAt) INCLUDE (DocumentId, ParishId, Status) (My Form Submissions);
--               PK_DocumentFormAnswer (SubmissionId, FieldId); IX_DocumentFormAnswer_FieldId (FieldId) (the "field has answers" check).
-- Plan check  : no list here (the lists are in scripts 919 to 921).
-- Depends on  : 064_Parish_People.sql (Parish.Family, Parish.Member, Parish.IdType), 909 (the document tables), 914 (Parish.fn_DocumentRecipient).
-- Re-runnable : yes (IF OBJECT_ID, COL_LENGTH, TYPE_ID, CREATE OR ALTER, NOT EXISTS). Run with sqlcmd -C -I -b -d optionccom_parish.
-- Status      : WRITTEN, NOT APPLIED (DC3 waits for the owner's approval).
-- No secrets, no personal data.
-- =============================================================================================================

SET NOCOUNT ON;
GO

IF COL_LENGTH(N'Parish.Document', N'Audience') IS NULL
    ALTER TABLE Parish.Document ADD Audience tinyint NOT NULL CONSTRAINT DF_Document_Audience DEFAULT (1);
GO

IF COL_LENGTH(N'Parish.Document', N'IsPersonalised') IS NULL
    ALTER TABLE Parish.Document ADD IsPersonalised bit NOT NULL CONSTRAINT DF_Document_IsPersonalised DEFAULT (0);
GO

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE parent_object_id = OBJECT_ID(N'Parish.Document') AND name = N'CK_Document_Audience')
    ALTER TABLE Parish.Document ADD CONSTRAINT CK_Document_Audience CHECK (Audience IN (1, 2));
GO

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE parent_object_id = OBJECT_ID(N'Parish.Document') AND name = N'CK_Document_Personalised')
    ALTER TABLE Parish.Document ADD CONSTRAINT CK_Document_Personalised CHECK (IsPersonalised = 0 OR AccessMode IN (1, 2));
GO

-- Access mode 4 Online Form: the DC1 constraint allowed 1 to 3 only.
IF EXISTS (SELECT 1 FROM sys.check_constraints
           WHERE parent_object_id = OBJECT_ID(N'Parish.Document') AND name = N'CK_Document_AccessMode' AND definition NOT LIKE N'%4%')
    ALTER TABLE Parish.Document DROP CONSTRAINT CK_Document_AccessMode;
GO

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE parent_object_id = OBJECT_ID(N'Parish.Document') AND name = N'CK_Document_AccessMode')
    ALTER TABLE Parish.Document ADD CONSTRAINT CK_Document_AccessMode CHECK (AccessMode IN (1, 2, 3, 4));
GO

IF OBJECT_ID(N'Parish.DocumentAudience', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.DocumentAudience
    (
        DocumentId int          NOT NULL,
        FamilyId   int          NOT NULL,
        CreatedBy  int          NULL,
        CreatedAt  datetime2(3) NOT NULL CONSTRAINT DF_DocumentAudience_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_DocumentAudience PRIMARY KEY CLUSTERED (DocumentId, FamilyId),
        CONSTRAINT FK_DocumentAudience_Document FOREIGN KEY (DocumentId) REFERENCES Parish.Document (Id),
        CONSTRAINT FK_DocumentAudience_Family FOREIGN KEY (FamilyId) REFERENCES Parish.Family (Id)
    );

    CREATE INDEX IX_DocumentAudience_FamilyId ON Parish.DocumentAudience (FamilyId);
END
GO

IF OBJECT_ID(N'Parish.DocumentFieldMap', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.DocumentFieldMap
    (
        DocumentFileId int           NOT NULL,
        FieldName      nvarchar(200) NOT NULL,
        DataKey        varchar(40)   NOT NULL,
        CreatedBy      int           NULL,
        CreatedAt      datetime2(3)  NOT NULL CONSTRAINT DF_DocumentFieldMap_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_DocumentFieldMap PRIMARY KEY CLUSTERED (DocumentFileId, FieldName),
        CONSTRAINT FK_DocumentFieldMap_DocumentFile FOREIGN KEY (DocumentFileId) REFERENCES Parish.DocumentFile (Id)
    );
END
GO

IF OBJECT_ID(N'Parish.DocumentFormField', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.DocumentFormField
    (
        Id         int            IDENTITY (1, 1) NOT NULL,
        DocumentId int            NOT NULL,
        Label      nvarchar(150)  NOT NULL,
        FieldType  tinyint        NOT NULL,
        IsRequired bit            NOT NULL CONSTRAINT DF_DocumentFormField_IsRequired DEFAULT (0),
        Options    nvarchar(max)  NULL,
        HelpText   nvarchar(300)  NULL,
        SortOrder  int            NOT NULL CONSTRAINT DF_DocumentFormField_SortOrder DEFAULT (0),
        IsActive   bit            NOT NULL CONSTRAINT DF_DocumentFormField_IsActive DEFAULT (1),
        CreatedBy  int            NULL,
        CreatedAt  datetime2(3)   NOT NULL CONSTRAINT DF_DocumentFormField_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy  int            NULL,
        UpdatedAt  datetime2(3)   NULL,
        CONSTRAINT PK_DocumentFormField PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_DocumentFormField_Document FOREIGN KEY (DocumentId) REFERENCES Parish.Document (Id),
        CONSTRAINT CK_DocumentFormField_FieldType CHECK (FieldType BETWEEN 1 AND 9),
        CONSTRAINT CK_DocumentFormField_Options CHECK (Options IS NULL OR ISJSON(Options) = 1)
    );

    CREATE INDEX IX_DocumentFormField_Document ON Parish.DocumentFormField (DocumentId, SortOrder)
        INCLUDE (Label, FieldType, IsRequired, IsActive);
END
GO

IF OBJECT_ID(N'Parish.DocumentFormSubmission', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.DocumentFormSubmission
    (
        Id          int          IDENTITY (1, 1) NOT NULL,
        DocumentId  int          NOT NULL,
        ParishId    int          NOT NULL,
        UserId      int          NOT NULL,
        FamilyId    int          NULL,
        SubmittedAt datetime2(3) NOT NULL CONSTRAINT DF_DocumentFormSubmission_SubmittedAt DEFAULT (SYSUTCDATETIME()),
        Status      tinyint      NOT NULL CONSTRAINT DF_DocumentFormSubmission_Status DEFAULT (1),
        ReviewedBy  int          NULL,
        ReviewedAt  datetime2(3) NULL,
        CONSTRAINT PK_DocumentFormSubmission PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_DocumentFormSubmission_Document FOREIGN KEY (DocumentId) REFERENCES Parish.Document (Id),
        CONSTRAINT FK_DocumentFormSubmission_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parish (Id),
        CONSTRAINT FK_DocumentFormSubmission_UserDetails FOREIGN KEY (UserId) REFERENCES dbo.UserDetails (Id),
        CONSTRAINT FK_DocumentFormSubmission_Family FOREIGN KEY (FamilyId) REFERENCES Parish.Family (Id),
        CONSTRAINT CK_DocumentFormSubmission_Status CHECK (Status IN (1, 2))
    );

    CREATE INDEX IX_DocumentFormSubmission_Document ON Parish.DocumentFormSubmission (DocumentId, SubmittedAt) INCLUDE (UserId, FamilyId, Status);
    CREATE INDEX IX_DocumentFormSubmission_User ON Parish.DocumentFormSubmission (UserId, SubmittedAt) INCLUDE (DocumentId, ParishId, Status);
END
GO

IF OBJECT_ID(N'Parish.DocumentFormAnswer', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.DocumentFormAnswer
    (
        SubmissionId int            NOT NULL,
        FieldId      int            NOT NULL,
        Value        nvarchar(4000) NOT NULL,
        CONSTRAINT PK_DocumentFormAnswer PRIMARY KEY CLUSTERED (SubmissionId, FieldId),
        CONSTRAINT FK_DocumentFormAnswer_Submission FOREIGN KEY (SubmissionId) REFERENCES Parish.DocumentFormSubmission (Id),
        CONSTRAINT FK_DocumentFormAnswer_Field FOREIGN KEY (FieldId) REFERENCES Parish.DocumentFormField (Id)
    );

    CREATE INDEX IX_DocumentFormAnswer_FieldId ON Parish.DocumentFormAnswer (FieldId);
END
GO

IF TYPE_ID(N'Parish.DocumentFieldMapType') IS NULL
    CREATE TYPE Parish.DocumentFieldMapType AS TABLE (FieldName nvarchar(200) NOT NULL PRIMARY KEY, DataKey varchar(40) NOT NULL);
GO

IF TYPE_ID(N'Parish.DocumentFormFieldType') IS NULL
    CREATE TYPE Parish.DocumentFormFieldType AS TABLE
    (
        RowNo      int           NOT NULL PRIMARY KEY,
        Id         int           NULL,
        Label      nvarchar(150) NOT NULL,
        FieldType  tinyint       NOT NULL,
        IsRequired bit           NOT NULL,
        Options    nvarchar(max) NULL,
        HelpText   nvarchar(300) NULL,
        SortOrder  int           NOT NULL,
        IsActive   bit           NOT NULL
    );
GO

IF TYPE_ID(N'Parish.DocumentFormAnswerType') IS NULL
    CREATE TYPE Parish.DocumentFormAnswerType AS TABLE (FieldId int NOT NULL PRIMARY KEY, Value nvarchar(4000) NOT NULL);
GO

CREATE OR ALTER FUNCTION Parish.fn_DocumentUserFamily (@ParishId int, @UserId int)
RETURNS TABLE
AS
RETURN
    SELECT TOP (1) m.Id AS MemberId, m.FamilyId
    FROM Parish.Member AS m
         INNER JOIN Parish.Family AS f ON f.Id = m.FamilyId AND f.IsDeleted = 0
    WHERE m.UserId = @UserId AND m.ParishId = @ParishId AND m.IsDeleted = 0 AND m.IsArchived = 0
    ORDER BY m.Id;
GO

CREATE OR ALTER FUNCTION Parish.fn_DocumentAudienceRecipient (@ParishId int, @DocumentId int)
RETURNS TABLE
AS
RETURN
    SELECT r.UserId
    FROM Parish.fn_DocumentRecipient(@ParishId) AS r
         INNER JOIN Parish.Document AS d ON d.Id = @DocumentId
    WHERE d.Audience = 1
       OR EXISTS (SELECT 1
                  FROM Parish.fn_DocumentUserFamily(@ParishId, r.UserId) AS uf
                       INNER JOIN Parish.DocumentAudience AS da ON da.DocumentId = d.Id AND da.FamilyId = uf.FamilyId);
GO
