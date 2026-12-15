-- Test support for AIAssistant phase 8 (the data tools, scripts 075 to 077): stand-ins for the Diocese and Parish portal tables the tools read, so the scripts can be proved on an EMPTY scratch database
-- (never on the shared development database). The table and column NAMES, types and nullability are those of the real CREATE TABLE statements in Source/Database/2.Script (dbo.Diocese 003, dbo.Parish 013,
-- dbo.UserDetails 005 and 012, dbo.Role 004, Diocese.ModuleRight 008, Parish.ModuleFeature and ModuleRight 054, Diocese.Person 082 and 101, Diocese.Staff 086, dbo.ReligiousPerson 072 and 101,
-- Parish.Member 064 and 106, Parish.Family 064, Parish.Staff 070, Parish.PastorMessage 092, Parish mass tables 089, dbo.Announcement and AnnouncementAudience 100, dbo.ChurchEvent 161, dbo.Diocese.TimeZoneId 159);
-- only the columns the tools read are kept (and no foreign keys), so every procedure of scripts 075 to 077 runs UNCHANGED against the real tables. Role ids are plain ints here so a test can use the real ids (1 Admin,
-- 4 Bishop, 6 Pastor, 8 Religious Men, 9 Religious Women, 11 and 12 assistants, 35 Seminarian, 10 Member).
-- Run first, then 075, 076, 077 of Source/Database/AIAssistant:  sqlcmd -S .\SQLEXPRESS -E -C -I -b -f 65001 -d aidata_scratch -i <script>      (the harness db-test-datatools.ps1 does all of it and runs every script twice)
SET NOCOUNT ON;
GO
IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'AIAssistant') EXEC (N'CREATE SCHEMA AIAssistant');
IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'Diocese') EXEC (N'CREATE SCHEMA Diocese');
IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'Parish') EXEC (N'CREATE SCHEMA Parish');
GO
IF OBJECT_ID(N'dbo.Diocese', N'U') IS NULL CREATE TABLE dbo.Diocese (Id int IDENTITY (1, 1) NOT NULL PRIMARY KEY, Name nvarchar(250) NOT NULL, TimeZoneId nvarchar(50) NULL, IsDeleted bit NOT NULL DEFAULT 0);
IF OBJECT_ID(N'dbo.State', N'U') IS NULL CREATE TABLE dbo.State (Id int NOT NULL PRIMARY KEY, Name nvarchar(100) NOT NULL);
IF OBJECT_ID(N'dbo.Role', N'U') IS NULL CREATE TABLE dbo.Role (Id int NOT NULL PRIMARY KEY, Name nvarchar(50) NOT NULL, RoleType tinyint NOT NULL DEFAULT 0, DioceseId int NULL, IsDeleted bit NOT NULL DEFAULT 0);
IF OBJECT_ID(N'dbo.UserDetails', N'U') IS NULL
    CREATE TABLE dbo.UserDetails (Id int IDENTITY (1, 1) NOT NULL PRIMARY KEY, DioceseId int NULL, ParishId int NULL, Email nvarchar(255) NOT NULL, FirstName nvarchar(100) NOT NULL, LastName nvarchar(100) NULL,
                                  PrimaryRoleId int NOT NULL, IsActive bit NOT NULL DEFAULT 1, IsLocked bit NOT NULL DEFAULT 0, IsDeleted bit NOT NULL DEFAULT 0,
                                  HasDiocesePortalAccess bit NOT NULL DEFAULT 0, HasParishPortalAccess bit NOT NULL DEFAULT 0);
IF OBJECT_ID(N'dbo.UserRole', N'U') IS NULL CREATE TABLE dbo.UserRole (UserId int NOT NULL, RoleId int NOT NULL, PRIMARY KEY (UserId, RoleId));
IF OBJECT_ID(N'dbo.Vicariate', N'U') IS NULL CREATE TABLE dbo.Vicariate (Id int IDENTITY (1, 1) NOT NULL PRIMARY KEY, DioceseId int NOT NULL, Name nvarchar(100) NOT NULL, IsDeleted bit NOT NULL DEFAULT 0);
IF OBJECT_ID(N'dbo.Parish', N'U') IS NULL
    CREATE TABLE dbo.Parish (Id int IDENTITY (1, 1) NOT NULL PRIMARY KEY, DioceseId int NOT NULL, MainParishId int NULL, Code nvarchar(20) NOT NULL, Name nvarchar(250) NOT NULL, VicariateId int NULL, PastorId int NULL,
                             AdminUserId int NULL, City nvarchar(100) NOT NULL, StateId int NOT NULL, Mobile nvarchar(20) NOT NULL, IsDeleted bit NOT NULL DEFAULT 0);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Parish_List' AND object_id = OBJECT_ID(N'dbo.Parish')) CREATE INDEX IX_Parish_List ON dbo.Parish (DioceseId, Name) INCLUDE (Code, VicariateId, PastorId, City, Mobile) WHERE MainParishId IS NULL AND IsDeleted = 0;
GO
IF OBJECT_ID(N'Diocese.ModuleRight', N'U') IS NULL CREATE TABLE Diocese.ModuleRight (Id int IDENTITY (1, 1) NOT NULL PRIMARY KEY, DioceseId int NOT NULL, RoleId int NOT NULL, FeatureId int NOT NULL, AccessRight tinyint NOT NULL);
IF OBJECT_ID(N'Parish.ModuleFeature', N'U') IS NULL CREATE TABLE Parish.ModuleFeature (Id int NOT NULL PRIMARY KEY, Title nvarchar(100) NOT NULL, IsActive bit NOT NULL DEFAULT 1);
IF OBJECT_ID(N'Parish.ModuleRight', N'U') IS NULL CREATE TABLE Parish.ModuleRight (Id int IDENTITY (1, 1) NOT NULL PRIMARY KEY, ParishId int NULL, RoleId int NOT NULL, FeatureId int NOT NULL, AccessRight tinyint NOT NULL);
GO
IF OBJECT_ID(N'Diocese.BishopMessage', N'U') IS NULL
    CREATE TABLE Diocese.BishopMessage (DioceseId int NOT NULL PRIMARY KEY, Message nvarchar(max) NOT NULL, CreatedBy int NULL, CreatedAt datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(), UpdatedBy int NULL, UpdatedAt datetime2(3) NULL);
IF OBJECT_ID(N'Diocese.Person', N'U') IS NULL
BEGIN
    CREATE TABLE Diocese.Person (UserId int NOT NULL PRIMARY KEY, DioceseId int NOT NULL, BirthDate date NULL, IsDeleted bit NOT NULL DEFAULT 0);
    ALTER TABLE Diocese.Person ADD BirthMonthDay AS CONVERT(smallint, DATEPART(month, BirthDate) * 100 + DATEPART(day, BirthDate)) PERSISTED;
    CREATE INDEX IX_Person_BirthMonthDay ON Diocese.Person (DioceseId, BirthMonthDay) INCLUDE (BirthDate) WHERE IsDeleted = 0;
END
IF OBJECT_ID(N'Diocese.Staff', N'U') IS NULL CREATE TABLE Diocese.Staff (UserId int NOT NULL PRIMARY KEY, DioceseId int NOT NULL, Code nvarchar(15) NOT NULL, ParishId int NULL, IsDeleted bit NOT NULL DEFAULT 0);
IF OBJECT_ID(N'dbo.ReligiousPerson', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ReligiousPerson (Id int IDENTITY (1, 1) NOT NULL PRIMARY KEY, RoleId int NOT NULL, DioceseId int NOT NULL, FirstName nvarchar(100) NOT NULL, LastName nvarchar(100) NOT NULL, DateOfBirth date NOT NULL,
                                      IsDeleted bit NOT NULL DEFAULT 0);
    ALTER TABLE dbo.ReligiousPerson ADD BirthMonthDay AS CONVERT(smallint, DATEPART(month, DateOfBirth) * 100 + DATEPART(day, DateOfBirth)) PERSISTED;
    CREATE INDEX IX_ReligiousPerson_BirthMonthDay ON dbo.ReligiousPerson (DioceseId, BirthMonthDay) INCLUDE (RoleId, FirstName, LastName, DateOfBirth) WHERE IsDeleted = 0;
END
IF OBJECT_ID(N'Diocese.Institute', N'U') IS NULL CREATE TABLE Diocese.Institute (Id int IDENTITY (1, 1) NOT NULL PRIMARY KEY, DioceseId int NOT NULL, IsDeleted bit NOT NULL DEFAULT 0);
IF OBJECT_ID(N'Diocese.Ministry', N'U') IS NULL CREATE TABLE Diocese.Ministry (Id int IDENTITY (1, 1) NOT NULL PRIMARY KEY, DioceseId int NOT NULL, IsDeleted bit NOT NULL DEFAULT 0, IsActive bit NOT NULL DEFAULT 1);
IF OBJECT_ID(N'Diocese.Program', N'U') IS NULL CREATE TABLE Diocese.Program (Id int IDENTITY (1, 1) NOT NULL PRIMARY KEY, DioceseId int NOT NULL, IsDeleted bit NOT NULL DEFAULT 0);
GO
IF OBJECT_ID(N'Parish.Family', N'U') IS NULL CREATE TABLE Parish.Family (Id int IDENTITY (1, 1) NOT NULL PRIMARY KEY, ParishId int NOT NULL, Name nvarchar(100) NOT NULL, IsActive bit NOT NULL DEFAULT 1, IsDeleted bit NOT NULL DEFAULT 0);
IF OBJECT_ID(N'Parish.Member', N'U') IS NULL
BEGIN
    CREATE TABLE Parish.Member (Id int IDENTITY (1, 1) NOT NULL PRIMARY KEY, ParishId int NOT NULL, FamilyId int NOT NULL, FirstName nvarchar(100) NOT NULL, LastName nvarchar(100) NOT NULL, DateOfBirth date NOT NULL,
                                IsActive bit NOT NULL DEFAULT 1, IsArchived bit NOT NULL DEFAULT 0, IsDeleted bit NOT NULL DEFAULT 0);
    ALTER TABLE Parish.Member ADD BirthMonthDay AS CAST(MONTH(DateOfBirth) * 100 + DAY(DateOfBirth) AS smallint) PERSISTED;
    CREATE INDEX IX_Member_BirthMonthDay ON Parish.Member (ParishId, BirthMonthDay) INCLUDE (FamilyId, LastName, FirstName, IsActive, IsArchived) WHERE IsDeleted = 0;
END
-- the columns the two statistics tools (Family Statistics 73, Member Statistics 74) read: types as in 064_Parish_People.sql (for a fixture that was created before they were added)
IF COL_LENGTH(N'Parish.Family', N'RegisteredOn') IS NULL ALTER TABLE Parish.Family ADD RegisteredOn date NOT NULL CONSTRAINT DF_FixFamily_RegisteredOn DEFAULT (CAST(SYSUTCDATETIME() AS date));
IF COL_LENGTH(N'Parish.Family', N'InactiveOn') IS NULL ALTER TABLE Parish.Family ADD InactiveOn date NULL;
IF COL_LENGTH(N'Parish.Family', N'DeletedAt') IS NULL ALTER TABLE Parish.Family ADD DeletedAt datetime2(3) NULL;
IF COL_LENGTH(N'Parish.Member', N'Gender') IS NULL ALTER TABLE Parish.Member ADD Gender tinyint NOT NULL CONSTRAINT DF_FixMember_Gender DEFAULT 0;
IF COL_LENGTH(N'Parish.Member', N'CreatedAt') IS NULL ALTER TABLE Parish.Member ADD CreatedAt datetime2(3) NOT NULL CONSTRAINT DF_FixMember_CreatedAt DEFAULT (SYSUTCDATETIME());
IF OBJECT_ID(N'Parish.FamilyTransfer', N'U') IS NULL CREATE TABLE Parish.FamilyTransfer (Id int IDENTITY (1, 1) NOT NULL PRIMARY KEY, FamilyId int NOT NULL, FromParishId int NOT NULL, ToParishId int NOT NULL, TransferredAt datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME());
IF OBJECT_ID(N'Parish.Council', N'U') IS NULL CREATE TABLE Parish.Council (Id int IDENTITY (1, 1) NOT NULL PRIMARY KEY, ParishId int NOT NULL, IsDeleted bit NOT NULL DEFAULT 0);
IF OBJECT_ID(N'Parish.Association', N'U') IS NULL CREATE TABLE Parish.Association (Id int IDENTITY (1, 1) NOT NULL PRIMARY KEY, ParishId int NOT NULL, IsDeleted bit NOT NULL DEFAULT 0);
IF OBJECT_ID(N'Parish.Community', N'U') IS NULL CREATE TABLE Parish.Community (Id int IDENTITY (1, 1) NOT NULL PRIMARY KEY, ParishId int NOT NULL, IsDeleted bit NOT NULL DEFAULT 0);
IF OBJECT_ID(N'Parish.Institution', N'U') IS NULL CREATE TABLE Parish.Institution (Id int IDENTITY (1, 1) NOT NULL PRIMARY KEY, ParishId int NOT NULL, IsDeleted bit NOT NULL DEFAULT 0);
IF OBJECT_ID(N'Parish.Staff', N'U') IS NULL
    CREATE TABLE Parish.Staff (UserId int NOT NULL PRIMARY KEY, ParishId int NOT NULL, Code nvarchar(20) NOT NULL, DateOfBirth date NOT NULL, IsArchived bit NOT NULL DEFAULT 0, IsDeleted bit NOT NULL DEFAULT 0);
IF OBJECT_ID(N'Parish.PastorMessage', N'U') IS NULL
    CREATE TABLE Parish.PastorMessage (ParishId int NOT NULL PRIMARY KEY, Message nvarchar(max) NOT NULL, CreatedBy int NULL, CreatedAt datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(), UpdatedBy int NULL, UpdatedAt datetime2(3) NULL);
GO
IF OBJECT_ID(N'dbo.Language', N'U') IS NULL CREATE TABLE dbo.Language (Id int NOT NULL PRIMARY KEY, Name nvarchar(50) NOT NULL, IsActive bit NOT NULL DEFAULT 1);
IF OBJECT_ID(N'Parish.MassType', N'U') IS NULL CREATE TABLE Parish.MassType (Id tinyint NOT NULL PRIMARY KEY, Name nvarchar(50) NOT NULL);
IF OBJECT_ID(N'Parish.MassDay', N'U') IS NULL CREATE TABLE Parish.MassDay (Id tinyint NOT NULL PRIMARY KEY, Name nvarchar(50) NOT NULL, IsWeekly bit NOT NULL);
IF OBJECT_ID(N'Parish.MassPlace', N'U') IS NULL CREATE TABLE Parish.MassPlace (Id int IDENTITY (1, 1) NOT NULL PRIMARY KEY, ParishId int NOT NULL, Name nvarchar(50) NOT NULL, IsDeleted bit NOT NULL DEFAULT 0);
IF OBJECT_ID(N'Parish.MassSchedule', N'U') IS NULL
    CREATE TABLE Parish.MassSchedule (Id int IDENTITY (1, 1) NOT NULL PRIMARY KEY, ParishId int NOT NULL, TypeId tinyint NOT NULL, ScheduleDate date NULL, Description nvarchar(150) NULL, IsDeleted bit NOT NULL DEFAULT 0);
IF OBJECT_ID(N'Parish.MassScheduleDay', N'U') IS NULL CREATE TABLE Parish.MassScheduleDay (ScheduleId int NOT NULL, DayId tinyint NOT NULL, PRIMARY KEY (ScheduleId, DayId));
IF OBJECT_ID(N'Parish.MassScheduleTime', N'U') IS NULL
    CREATE TABLE Parish.MassScheduleTime (Id int IDENTITY (1, 1) NOT NULL PRIMARY KEY, ScheduleId int NOT NULL, RowNo int NOT NULL, StartsAt time(0) NOT NULL, PlaceId int NOT NULL, LanguageId int NOT NULL, Note nvarchar(150) NULL);
GO
IF OBJECT_ID(N'dbo.Announcement', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Announcement (Id int IDENTITY (1, 1) NOT NULL, DioceseId int NOT NULL, ParishId int NULL, Title nvarchar(200) NOT NULL, Content nvarchar(max) NOT NULL, DateFrom date NOT NULL, DateTo date NULL,
                                   IsDeleted bit NOT NULL CONSTRAINT DF_Announcement_IsDeleted DEFAULT (0), CreatedBy int NULL, CreatedAt datetime2(3) NOT NULL CONSTRAINT DF_Announcement_CreatedAt DEFAULT (SYSUTCDATETIME()),
                                   UpdatedBy int NULL, UpdatedAt datetime2(3) NULL, CONSTRAINT PK_Announcement PRIMARY KEY CLUSTERED (Id), CONSTRAINT CK_Announcement_Dates CHECK (DateTo IS NULL OR DateTo >= DateFrom));
    CREATE INDEX IX_Announcement_Parish ON dbo.Announcement (ParishId, DateFrom, Id) INCLUDE (Title, DateTo, CreatedBy) WHERE IsDeleted = 0;
    CREATE INDEX IX_Announcement_Diocese_List ON dbo.Announcement (DioceseId, ParishId, IsDeleted, DateFrom, Id) INCLUDE (Title, DateTo, CreatedBy);
END
IF OBJECT_ID(N'dbo.AnnouncementAudience', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AnnouncementAudience (AnnouncementId int NOT NULL, AudienceId int NOT NULL, CONSTRAINT PK_AnnouncementAudience PRIMARY KEY CLUSTERED (AnnouncementId, AudienceId),
                                           CONSTRAINT CK_AnnouncementAudience_AudienceId CHECK (AudienceId > 0 OR (AudienceId >= -6 AND AudienceId <= -1)));
    CREATE INDEX IX_AnnouncementAudience_AudienceId ON dbo.AnnouncementAudience (AudienceId);
END
GO
IF OBJECT_ID(N'dbo.ChurchEvent', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ChurchEvent (Id int IDENTITY (1, 1) NOT NULL, DioceseId int NOT NULL, ParishId int NULL, CategoryId int NOT NULL, Title nvarchar(200) NOT NULL, StartDate date NOT NULL, EndDate date NOT NULL,
                                  IsAllDay bit NOT NULL DEFAULT (0), TimeFrom time(0) NULL, TimeTo time(0) NULL, VenueName nvarchar(200) NULL, Recurrence tinyint NOT NULL DEFAULT (0), RecurrenceUntil date NULL,
                                  ShortDescription nvarchar(500) NOT NULL, Status tinyint NOT NULL, PublishAt datetime2(0) NOT NULL, ExpiresAt datetime2(0) NULL, AllParishes bit NOT NULL DEFAULT (0),
                                  IsDeleted bit NOT NULL DEFAULT (0),
                                  LastDate AS (CASE WHEN Recurrence > 0 AND RecurrenceUntil > EndDate THEN RecurrenceUntil ELSE EndDate END) PERSISTED, CONSTRAINT PK_ChurchEvent PRIMARY KEY CLUSTERED (Id));
    CREATE INDEX IX_ChurchEvent_Calendar ON dbo.ChurchEvent (DioceseId, ParishId, LastDate) INCLUDE (StartDate, EndDate, Recurrence, RecurrenceUntil, CategoryId, PublishAt, ExpiresAt, AllParishes) WHERE IsDeleted = 0 AND Status = 2;
END
IF OBJECT_ID(N'dbo.ChurchEventParish', N'U') IS NULL CREATE TABLE dbo.ChurchEventParish (ChurchEventId int NOT NULL, ParishId int NOT NULL, PRIMARY KEY (ChurchEventId, ParishId));
IF OBJECT_ID(N'dbo.ChurchEventRole', N'U') IS NULL CREATE TABLE dbo.ChurchEventRole (ChurchEventId int NOT NULL, RoleId int NOT NULL, PRIMARY KEY (ChurchEventId, RoleId));
GO
