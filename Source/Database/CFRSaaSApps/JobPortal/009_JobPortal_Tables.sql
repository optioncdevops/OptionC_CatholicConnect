-- =====================================================================================================================
-- Job Portal (CFRSaaSApps) script 009: the tables of the Job Portal (all but the account and role tables of 003 and 004).
-- Runs on: CFRSaaSApps. Depends on: 003, 004, 008.
-- Phase: JP11 step C4. The same 52 tables, columns, keys, checks, defaults and indexes as optionccom_parish.JobPortal (scripts 672
-- to 915), re-created empty (decision C-D5), with these changes:
--   * JobAudience.PlaceKind 0, 1, 3, 4 and PreferencePlace.PlaceKind 1, 3, 4 (4 school; 2, the deanery, is retired, decision C-D3).
--   * Job.HiringKind and JobAlert.HiringKind 1 to 3 (1 diocese, 2 parish, 3 school; 4, the sponsored institution, is gone).
--   * TalentPool.OrganizationId (the school) replaces VicariateId, with its filtered index.
--   * Job.CategoryId and JobAlert.CategoryId reference JobPortal.JobCategory (008) instead of dbo.InstitutionRoleCategory.
--   * Not re-created: PasswordReset and SignInThrottle (no password sign-in, decision C-D2); the foreign keys to dbo.Diocese,
--     dbo.Parish, dbo.Vicariate, dbo.Role and dbo.UserDetails (the CFR places are read through the views of 008).
-- Then the foreign keys between the Job Portal tables (86), and the two triggers that keep JobPortal.TalentPool in step
-- (TR_Account_TalentPool: the school replaces the deanery; TR_Preference_TalentPool).
-- Re-runnable: each table is created only when missing, each foreign key only when missing, triggers CREATE OR ALTER.
-- =====================================================================================================================
SET NOCOUNT ON;

IF OBJECT_ID(N'JobPortal.Account', N'U') IS NULL OR OBJECT_ID(N'JobPortal.JobCategory', N'U') IS NULL
    THROW 50001, N'Run scripts 001 to 008 first.', 1;
GO

IF OBJECT_ID(N'JobPortal.Application', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.[Application](
    	[Id] [int] IDENTITY(1,1) NOT NULL,
    	[JobId] [int] NOT NULL,
    	[AccountId] [int] NOT NULL,
    	[Status] [tinyint] NOT NULL,
    	[CoverLetter] [nvarchar](4000) NULL,
    	[IsNotQualified] [bit] NOT NULL,
    	[ProfileSnapshot] [nvarchar](max) NOT NULL,
    	[AppliedAt] [datetime2](3) NOT NULL,
    	[FirstViewedAt] [datetime2](3) NULL,
    	[StatusChangedAt] [datetime2](3) NOT NULL,
    	[ApplicantName]  AS (CONVERT([nvarchar](201),concat_ws(N' ',json_value([ProfileSnapshot],N'$.FirstName'),json_value([ProfileSnapshot],N'$.LastName')))) PERSISTED,
     CONSTRAINT [PK_Application] PRIMARY KEY CLUSTERED 
    (
    	[Id] ASC
    )
    )
    CREATE NONCLUSTERED INDEX [IX_Application_AccountId_AppliedAt] ON JobPortal.[Application]
    (
    	[AccountId] ASC,
    	[AppliedAt] ASC
    )
    INCLUDE([JobId],[Status],[FirstViewedAt])
    SET ARITHABORT ON
    SET CONCAT_NULL_YIELDS_NULL ON
    SET QUOTED_IDENTIFIER ON
    SET ANSI_NULLS ON
    SET ANSI_PADDING ON
    SET ANSI_WARNINGS ON
    SET NUMERIC_ROUNDABORT OFF
    CREATE NONCLUSTERED INDEX [IX_Application_JobId_ApplicantName] ON JobPortal.[Application]
    (
    	[JobId] ASC,
    	[ApplicantName] ASC,
    	[Id] DESC
    )
    INCLUDE([Status],[IsNotQualified],[FirstViewedAt])
    CREATE NONCLUSTERED INDEX [IX_Application_JobId_AppliedAt] ON JobPortal.[Application]
    (
    	[JobId] ASC,
    	[AppliedAt] ASC,
    	[Id] ASC
    )
    INCLUDE([Status],[IsNotQualified],[FirstViewedAt],[ApplicantName],[AccountId])
    CREATE NONCLUSTERED INDEX [IX_Application_JobId_Status] ON JobPortal.[Application]
    (
    	[JobId] ASC,
    	[Status] ASC,
    	[AppliedAt] DESC,
    	[Id] DESC
    )
    INCLUDE([IsNotQualified],[FirstViewedAt],[ApplicantName])
    CREATE UNIQUE NONCLUSTERED INDEX [UX_Application_JobId_AccountId] ON JobPortal.[Application]
    (
    	[JobId] ASC,
    	[AccountId] ASC
    )
    INCLUDE([Status])
    ALTER TABLE JobPortal.[Application] ADD  CONSTRAINT [DF_Application_Status]  DEFAULT ((1)) FOR [Status]
    ALTER TABLE JobPortal.[Application] ADD  CONSTRAINT [DF_Application_IsNotQualified]  DEFAULT ((0)) FOR [IsNotQualified]
    ALTER TABLE JobPortal.[Application] ADD  CONSTRAINT [DF_Application_AppliedAt]  DEFAULT (sysutcdatetime()) FOR [AppliedAt]
    ALTER TABLE JobPortal.[Application] ADD  CONSTRAINT [DF_Application_StatusChangedAt]  DEFAULT (sysutcdatetime()) FOR [StatusChangedAt]
    ALTER TABLE JobPortal.[Application]  WITH CHECK ADD  CONSTRAINT [CK_Application_ProfileSnapshot] CHECK  ((isjson([ProfileSnapshot])=(1)))
    ALTER TABLE JobPortal.[Application]  WITH CHECK ADD  CONSTRAINT [CK_Application_Status] CHECK  (([Status]>=(1) AND [Status]<=(5)))
END;
GO

IF OBJECT_ID(N'JobPortal.ApplicationAnswer', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.[ApplicationAnswer](
    	[ApplicationId] [int] NOT NULL,
    	[QuestionId] [int] NOT NULL,
    	[TextValue] [nvarchar](4000) NULL,
    	[NumberValue] [decimal](19, 4) NULL,
    	[DateValue] [date] NULL,
     CONSTRAINT [PK_ApplicationAnswer] PRIMARY KEY CLUSTERED 
    (
    	[ApplicationId] ASC,
    	[QuestionId] ASC
    )
    )
    CREATE NONCLUSTERED INDEX [IX_ApplicationAnswer_QuestionId] ON JobPortal.[ApplicationAnswer]
    (
    	[QuestionId] ASC
    )
END;
GO

IF OBJECT_ID(N'JobPortal.ApplicationAnswerOption', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.[ApplicationAnswerOption](
    	[ApplicationId] [int] NOT NULL,
    	[QuestionId] [int] NOT NULL,
    	[OptionId] [int] NOT NULL,
     CONSTRAINT [PK_ApplicationAnswerOption] PRIMARY KEY CLUSTERED 
    (
    	[ApplicationId] ASC,
    	[QuestionId] ASC,
    	[OptionId] ASC
    )
    )
    CREATE NONCLUSTERED INDEX [IX_ApplicationAnswerOption_OptionId] ON JobPortal.[ApplicationAnswerOption]
    (
    	[OptionId] ASC
    )
END;
GO

IF OBJECT_ID(N'JobPortal.ApplicationFile', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.[ApplicationFile](
    	[Id] [int] IDENTITY(1,1) NOT NULL,
    	[ApplicationId] [int] NOT NULL,
    	[Kind] [tinyint] NOT NULL,
    	[QuestionId] [int] NULL,
    	[FileName] [nvarchar](100) NOT NULL,
    	[DisplayName] [nvarchar](255) NOT NULL,
    	[FileType] [varchar](4) NOT NULL,
    	[SizeBytes] [int] NOT NULL,
     CONSTRAINT [PK_ApplicationFile] PRIMARY KEY CLUSTERED 
    (
    	[Id] ASC
    )
    )
    CREATE NONCLUSTERED INDEX [IX_ApplicationFile_ApplicationId] ON JobPortal.[ApplicationFile]
    (
    	[ApplicationId] ASC
    )
    INCLUDE([Kind],[QuestionId],[DisplayName])
    CREATE NONCLUSTERED INDEX [IX_ApplicationFile_QuestionId] ON JobPortal.[ApplicationFile]
    (
    	[QuestionId] ASC
    )
    WHERE ([QuestionId] IS NOT NULL)
    CREATE UNIQUE NONCLUSTERED INDEX [UX_ApplicationFile_Question] ON JobPortal.[ApplicationFile]
    (
    	[ApplicationId] ASC,
    	[QuestionId] ASC
    )
    WHERE ([QuestionId] IS NOT NULL)
    CREATE UNIQUE NONCLUSTERED INDEX [UX_ApplicationFile_Resume] ON JobPortal.[ApplicationFile]
    (
    	[ApplicationId] ASC
    )
    WHERE ([Kind]=(1))
    ALTER TABLE JobPortal.[ApplicationFile]  WITH CHECK ADD  CONSTRAINT [CK_ApplicationFile_FileType] CHECK  (([FileType]='docx' OR [FileType]='doc' OR [FileType]='pdf'))
    ALTER TABLE JobPortal.[ApplicationFile]  WITH CHECK ADD  CONSTRAINT [CK_ApplicationFile_Kind] CHECK  (([Kind]=(1) AND [QuestionId] IS NULL OR [Kind]=(2) AND [QuestionId] IS NOT NULL))
    ALTER TABLE JobPortal.[ApplicationFile]  WITH CHECK ADD  CONSTRAINT [CK_ApplicationFile_SizeBytes] CHECK  (([SizeBytes]>=(1) AND [SizeBytes]<=(5242880)))
END;
GO

IF OBJECT_ID(N'JobPortal.ApplicationHistory', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.[ApplicationHistory](
    	[Id] [int] IDENTITY(1,1) NOT NULL,
    	[ApplicationId] [int] NOT NULL,
    	[Status] [tinyint] NOT NULL,
    	[ChangedAt] [datetime2](3) NOT NULL,
    	[ChangedBy] [int] NOT NULL,
     CONSTRAINT [PK_ApplicationHistory] PRIMARY KEY CLUSTERED 
    (
    	[Id] ASC
    )
    )
    CREATE NONCLUSTERED INDEX [IX_ApplicationHistory_ApplicationId] ON JobPortal.[ApplicationHistory]
    (
    	[ApplicationId] ASC,
    	[ChangedAt] ASC
    )
    INCLUDE([Status])
    CREATE NONCLUSTERED INDEX [IX_ApplicationHistory_ChangedBy] ON JobPortal.[ApplicationHistory]
    (
    	[ChangedBy] ASC
    )
    ALTER TABLE JobPortal.[ApplicationHistory] ADD  CONSTRAINT [DF_ApplicationHistory_ChangedAt]  DEFAULT (sysutcdatetime()) FOR [ChangedAt]
    ALTER TABLE JobPortal.[ApplicationHistory]  WITH CHECK ADD  CONSTRAINT [CK_ApplicationHistory_Status] CHECK  (([Status]>=(1) AND [Status]<=(5)))
END;
GO

IF OBJECT_ID(N'JobPortal.ApplicationMessage', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.[ApplicationMessage](
    	[Id] [int] IDENTITY(1,1) NOT NULL,
    	[ApplicationId] [int] NOT NULL,
    	[SenderSide] [tinyint] NOT NULL,
    	[SenderAccountId] [int] NOT NULL,
    	[Body] [nvarchar](2000) NOT NULL,
    	[SentAt] [datetime2](3) NOT NULL,
    	[ReadAt] [datetime2](3) NULL,
     CONSTRAINT [PK_ApplicationMessage] PRIMARY KEY CLUSTERED 
    (
    	[Id] ASC
    )
    )
    CREATE NONCLUSTERED INDEX [IX_ApplicationMessage_ApplicationId_SentAt] ON JobPortal.[ApplicationMessage]
    (
    	[ApplicationId] ASC,
    	[SentAt] ASC,
    	[Id] ASC
    )
    INCLUDE([SenderSide],[SenderAccountId],[ReadAt])
    CREATE NONCLUSTERED INDEX [IX_ApplicationMessage_SenderAccountId_SentAt] ON JobPortal.[ApplicationMessage]
    (
    	[SenderAccountId] ASC,
    	[SentAt] ASC
    )
    INCLUDE([ApplicationId])
    CREATE NONCLUSTERED INDEX [IX_ApplicationMessage_Unread] ON JobPortal.[ApplicationMessage]
    (
    	[ApplicationId] ASC,
    	[SenderSide] ASC
    )
    WHERE ([ReadAt] IS NULL)
    ALTER TABLE JobPortal.[ApplicationMessage] ADD  CONSTRAINT [DF_ApplicationMessage_SentAt]  DEFAULT (sysutcdatetime()) FOR [SentAt]
    ALTER TABLE JobPortal.[ApplicationMessage]  WITH CHECK ADD  CONSTRAINT [CK_ApplicationMessage_Body] CHECK  ((len([Body])>=(1) AND len([Body])<=(2000)))
    ALTER TABLE JobPortal.[ApplicationMessage]  WITH CHECK ADD  CONSTRAINT [CK_ApplicationMessage_SenderSide] CHECK  (([SenderSide]=(2) OR [SenderSide]=(1)))
END;
GO

IF OBJECT_ID(N'JobPortal.ApplicationNote', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.[ApplicationNote](
    	[Id] [int] IDENTITY(1,1) NOT NULL,
    	[ApplicationId] [int] NOT NULL,
    	[HistoryId] [int] NULL,
    	[Note] [nvarchar](1000) NOT NULL,
    	[CreatedBy] [int] NOT NULL,
    	[CreatedAt] [datetime2](3) NOT NULL,
     CONSTRAINT [PK_ApplicationNote] PRIMARY KEY CLUSTERED 
    (
    	[Id] ASC
    )
    )
    CREATE NONCLUSTERED INDEX [IX_ApplicationNote_ApplicationId_CreatedAt] ON JobPortal.[ApplicationNote]
    (
    	[ApplicationId] ASC,
    	[CreatedAt] ASC
    )
    CREATE NONCLUSTERED INDEX [IX_ApplicationNote_CreatedBy] ON JobPortal.[ApplicationNote]
    (
    	[CreatedBy] ASC
    )
    CREATE NONCLUSTERED INDEX [IX_ApplicationNote_HistoryId] ON JobPortal.[ApplicationNote]
    (
    	[HistoryId] ASC
    )
    WHERE ([HistoryId] IS NOT NULL)
    ALTER TABLE JobPortal.[ApplicationNote] ADD  CONSTRAINT [DF_ApplicationNote_CreatedAt]  DEFAULT (sysutcdatetime()) FOR [CreatedAt]
    ALTER TABLE JobPortal.[ApplicationNote]  WITH CHECK ADD  CONSTRAINT [CK_ApplicationNote_Note] CHECK  ((len([Note])>=(1) AND len([Note])<=(1000)))
END;
GO

IF OBJECT_ID(N'JobPortal.EducationLevel', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.[EducationLevel](
    	[Id] [tinyint] NOT NULL,
    	[Name] [nvarchar](50) NOT NULL,
    	[SortOrder] [tinyint] NOT NULL,
     CONSTRAINT [PK_EducationLevel] PRIMARY KEY CLUSTERED 
    (
    	[Id] ASC
    )
    )
END;
GO

IF OBJECT_ID(N'JobPortal.Employer', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.[Employer](
    	[Id] [int] IDENTITY(1,1) NOT NULL,
    	[UnitKind] [tinyint] NOT NULL,
    	[UnitId] [int] NOT NULL,
    	[About] [nvarchar](max) NULL,
    	[Website] [nvarchar](255) NULL,
    	[LogoFileName] [nvarchar](100) NULL,
    	[CreatedBy] [int] NOT NULL,
    	[CreatedAt] [datetime2](3) NOT NULL,
    	[UpdatedBy] [int] NULL,
    	[UpdatedAt] [datetime2](3) NULL,
     CONSTRAINT [PK_Employer] PRIMARY KEY CLUSTERED 
    (
    	[Id] ASC
    )
    )
    CREATE NONCLUSTERED INDEX [IX_Employer_CreatedBy] ON JobPortal.[Employer]
    (
    	[CreatedBy] ASC
    )
    CREATE NONCLUSTERED INDEX [IX_Employer_UpdatedBy] ON JobPortal.[Employer]
    (
    	[UpdatedBy] ASC
    )
    WHERE ([UpdatedBy] IS NOT NULL)
    CREATE UNIQUE NONCLUSTERED INDEX [UX_Employer_UnitKind_UnitId] ON JobPortal.[Employer]
    (
    	[UnitKind] ASC,
    	[UnitId] ASC
    )
    ALTER TABLE JobPortal.[Employer] ADD  CONSTRAINT [DF_Employer_CreatedAt]  DEFAULT (sysutcdatetime()) FOR [CreatedAt]
    ALTER TABLE JobPortal.[Employer]  WITH CHECK ADD  CONSTRAINT [CK_Employer_UnitKind] CHECK  (([UnitKind]>=(1) AND [UnitKind]<=(3)))
END;
GO

IF OBJECT_ID(N'JobPortal.EmploymentType', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.[EmploymentType](
    	[Id] [tinyint] NOT NULL,
    	[Name] [nvarchar](50) NOT NULL,
    	[SortOrder] [tinyint] NOT NULL,
     CONSTRAINT [PK_EmploymentType] PRIMARY KEY CLUSTERED 
    (
    	[Id] ASC
    )
    )
END;
GO

IF OBJECT_ID(N'JobPortal.ExperienceLevel', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.[ExperienceLevel](
    	[Id] [tinyint] NOT NULL,
    	[Name] [nvarchar](50) NOT NULL,
    	[SortOrder] [tinyint] NOT NULL,
     CONSTRAINT [PK_ExperienceLevel] PRIMARY KEY CLUSTERED 
    (
    	[Id] ASC
    )
    )
END;
GO

IF OBJECT_ID(N'JobPortal.ExternalApply', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.[ExternalApply](
    	[AccountId] [int] NOT NULL,
    	[JobId] [int] NOT NULL,
    	[FirstClickAt] [datetime2](3) NOT NULL,
    	[LastClickAt] [datetime2](3) NOT NULL,
    	[ClickCount] [int] NOT NULL,
    	[AppliedAt] [datetime2](3) NULL,
     CONSTRAINT [PK_ExternalApply] PRIMARY KEY CLUSTERED 
    (
    	[AccountId] ASC,
    	[JobId] ASC
    )
    )
    CREATE NONCLUSTERED INDEX [IX_ExternalApply_AccountId_AppliedAt] ON JobPortal.[ExternalApply]
    (
    	[AccountId] ASC,
    	[AppliedAt] ASC
    )
    WHERE ([AppliedAt] IS NOT NULL)
    CREATE NONCLUSTERED INDEX [IX_ExternalApply_JobId] ON JobPortal.[ExternalApply]
    (
    	[JobId] ASC
    )
    ALTER TABLE JobPortal.[ExternalApply] ADD  CONSTRAINT [DF_ExternalApply_ClickCount]  DEFAULT ((1)) FOR [ClickCount]
    ALTER TABLE JobPortal.[ExternalApply]  WITH CHECK ADD  CONSTRAINT [CK_ExternalApply_ClickCount] CHECK  (([ClickCount]>=(1)))
END;
GO

IF OBJECT_ID(N'JobPortal.FormTemplate', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.[FormTemplate](
    	[Id] [int] IDENTITY(1,1) NOT NULL,
    	[UnitKind] [tinyint] NOT NULL,
    	[UnitId] [int] NOT NULL,
    	[Name] [nvarchar](100) NOT NULL,
    	[ResumeMode] [tinyint] NOT NULL,
    	[CoverLetterMode] [tinyint] NOT NULL,
    	[IsDeleted] [bit] NOT NULL,
    	[CreatedBy] [int] NOT NULL,
    	[CreatedAt] [datetime2](3) NOT NULL,
    	[UpdatedBy] [int] NULL,
    	[UpdatedAt] [datetime2](3) NULL,
     CONSTRAINT [PK_FormTemplate] PRIMARY KEY CLUSTERED 
    (
    	[Id] ASC
    )
    )
    CREATE NONCLUSTERED INDEX [IX_FormTemplate_CreatedBy] ON JobPortal.[FormTemplate]
    (
    	[CreatedBy] ASC
    )
    CREATE NONCLUSTERED INDEX [IX_FormTemplate_UpdatedBy] ON JobPortal.[FormTemplate]
    (
    	[UpdatedBy] ASC
    )
    WHERE ([UpdatedBy] IS NOT NULL)
    CREATE UNIQUE NONCLUSTERED INDEX [UX_FormTemplate_UnitKind_UnitId_Name] ON JobPortal.[FormTemplate]
    (
    	[UnitKind] ASC,
    	[UnitId] ASC,
    	[Name] ASC
    )
    INCLUDE([CreatedAt],[UpdatedAt]) 
    WHERE ([IsDeleted]=(0))
    ALTER TABLE JobPortal.[FormTemplate] ADD  CONSTRAINT [DF_FormTemplate_ResumeMode]  DEFAULT ((1)) FOR [ResumeMode]
    ALTER TABLE JobPortal.[FormTemplate] ADD  CONSTRAINT [DF_FormTemplate_CoverLetterMode]  DEFAULT ((2)) FOR [CoverLetterMode]
    ALTER TABLE JobPortal.[FormTemplate] ADD  CONSTRAINT [DF_FormTemplate_IsDeleted]  DEFAULT ((0)) FOR [IsDeleted]
    ALTER TABLE JobPortal.[FormTemplate] ADD  CONSTRAINT [DF_FormTemplate_CreatedAt]  DEFAULT (sysutcdatetime()) FOR [CreatedAt]
    ALTER TABLE JobPortal.[FormTemplate]  WITH CHECK ADD  CONSTRAINT [CK_FormTemplate_CoverLetterMode] CHECK  (([CoverLetterMode]>=(1) AND [CoverLetterMode]<=(3)))
    ALTER TABLE JobPortal.[FormTemplate]  WITH CHECK ADD  CONSTRAINT [CK_FormTemplate_Name] CHECK  ((len([Name])>(0)))
    ALTER TABLE JobPortal.[FormTemplate]  WITH CHECK ADD  CONSTRAINT [CK_FormTemplate_ResumeMode] CHECK  (([ResumeMode]>=(1) AND [ResumeMode]<=(3)))
    ALTER TABLE JobPortal.[FormTemplate]  WITH CHECK ADD  CONSTRAINT [CK_FormTemplate_UnitKind] CHECK  (([UnitKind]>=(1) AND [UnitKind]<=(3)))
END;
GO

IF OBJECT_ID(N'JobPortal.FormTemplateOption', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.[FormTemplateOption](
    	[Id] [int] IDENTITY(1,1) NOT NULL,
    	[QuestionId] [int] NOT NULL,
    	[SortOrder] [tinyint] NOT NULL,
    	[Text] [nvarchar](150) NOT NULL,
    	[IsScreenOut] [bit] NOT NULL,
     CONSTRAINT [PK_FormTemplateOption] PRIMARY KEY CLUSTERED 
    (
    	[Id] ASC
    )
    )
    CREATE NONCLUSTERED INDEX [IX_FormTemplateOption_QuestionId] ON JobPortal.[FormTemplateOption]
    (
    	[QuestionId] ASC,
    	[SortOrder] ASC
    )
    ALTER TABLE JobPortal.[FormTemplateOption] ADD  CONSTRAINT [DF_FormTemplateOption_IsScreenOut]  DEFAULT ((0)) FOR [IsScreenOut]
    ALTER TABLE JobPortal.[FormTemplateOption]  WITH CHECK ADD  CONSTRAINT [CK_FormTemplateOption_SortOrder] CHECK  (([SortOrder]>=(1) AND [SortOrder]<=(20)))
    ALTER TABLE JobPortal.[FormTemplateOption]  WITH CHECK ADD  CONSTRAINT [CK_FormTemplateOption_Text] CHECK  ((len([Text])>(0)))
END;
GO

IF OBJECT_ID(N'JobPortal.FormTemplateQuestion', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.[FormTemplateQuestion](
    	[Id] [int] IDENTITY(1,1) NOT NULL,
    	[TemplateId] [int] NOT NULL,
    	[SortOrder] [tinyint] NOT NULL,
    	[Kind] [tinyint] NOT NULL,
    	[Text] [nvarchar](300) NOT NULL,
    	[HelpText] [nvarchar](500) NULL,
    	[IsRequired] [bit] NOT NULL,
     CONSTRAINT [PK_FormTemplateQuestion] PRIMARY KEY CLUSTERED 
    (
    	[Id] ASC
    )
    )
    CREATE NONCLUSTERED INDEX [IX_FormTemplateQuestion_TemplateId] ON JobPortal.[FormTemplateQuestion]
    (
    	[TemplateId] ASC,
    	[SortOrder] ASC
    )
    ALTER TABLE JobPortal.[FormTemplateQuestion] ADD  CONSTRAINT [DF_FormTemplateQuestion_IsRequired]  DEFAULT ((0)) FOR [IsRequired]
    ALTER TABLE JobPortal.[FormTemplateQuestion]  WITH CHECK ADD  CONSTRAINT [CK_FormTemplateQuestion_Kind] CHECK  (([Kind]>=(1) AND [Kind]<=(9)))
    ALTER TABLE JobPortal.[FormTemplateQuestion]  WITH CHECK ADD  CONSTRAINT [CK_FormTemplateQuestion_SortOrder] CHECK  (([SortOrder]>=(1) AND [SortOrder]<=(20)))
    ALTER TABLE JobPortal.[FormTemplateQuestion]  WITH CHECK ADD  CONSTRAINT [CK_FormTemplateQuestion_Text] CHECK  ((len([Text])>(0)))
END;
GO

IF OBJECT_ID(N'JobPortal.Interview', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.[Interview](
    	[Id] [int] IDENTITY(1,1) NOT NULL,
    	[ApplicationId] [int] NOT NULL,
    	[Status] [tinyint] NOT NULL,
    	[StartsAt] [datetime2](0) NOT NULL,
    	[TimeZoneId] [varchar](64) NOT NULL,
    	[DurationMinutes] [smallint] NOT NULL,
    	[Mode] [tinyint] NOT NULL,
    	[Location] [nvarchar](300) NULL,
    	[MeetingLink] [nvarchar](500) NULL,
    	[Note] [nvarchar](1000) NULL,
    	[AnswerNote] [nvarchar](500) NULL,
    	[CancelNote] [nvarchar](1000) NULL,
    	[ProposedBy] [int] NOT NULL,
    	[ProposedAt] [datetime2](3) NOT NULL,
    	[AnsweredAt] [datetime2](3) NULL,
    	[CancelledBy] [int] NULL,
    	[CancelledAt] [datetime2](3) NULL,
     CONSTRAINT [PK_Interview] PRIMARY KEY CLUSTERED 
    (
    	[Id] ASC
    )
    )
    CREATE NONCLUSTERED INDEX [IX_Interview_ApplicationId_StartsAt] ON JobPortal.[Interview]
    (
    	[ApplicationId] ASC,
    	[StartsAt] ASC
    )
    INCLUDE([Status])
    CREATE NONCLUSTERED INDEX [IX_Interview_CancelledBy] ON JobPortal.[Interview]
    (
    	[CancelledBy] ASC
    )
    WHERE ([CancelledBy] IS NOT NULL)
    CREATE NONCLUSTERED INDEX [IX_Interview_ProposedBy] ON JobPortal.[Interview]
    (
    	[ProposedBy] ASC
    )
    CREATE NONCLUSTERED INDEX [IX_Interview_StartsAt] ON JobPortal.[Interview]
    (
    	[StartsAt] ASC,
    	[Id] ASC
    )
    INCLUDE([ApplicationId],[Status])
    CREATE UNIQUE NONCLUSTERED INDEX [UX_Interview_ApplicationId_Proposed] ON JobPortal.[Interview]
    (
    	[ApplicationId] ASC
    )
    WHERE ([Status]=(1))
    ALTER TABLE JobPortal.[Interview] ADD  CONSTRAINT [DF_Interview_Status]  DEFAULT ((1)) FOR [Status]
    ALTER TABLE JobPortal.[Interview] ADD  CONSTRAINT [DF_Interview_ProposedAt]  DEFAULT (sysutcdatetime()) FOR [ProposedAt]
    ALTER TABLE JobPortal.[Interview]  WITH CHECK ADD  CONSTRAINT [CK_Interview_Cancelled] CHECK  (([Status]=(4) AND [CancelledBy] IS NOT NULL AND [CancelledAt] IS NOT NULL OR [Status]<>(4) AND [CancelledBy] IS NULL AND [CancelledAt] IS NULL))
    ALTER TABLE JobPortal.[Interview]  WITH CHECK ADD  CONSTRAINT [CK_Interview_DurationMinutes] CHECK  (([DurationMinutes]>=(15) AND [DurationMinutes]<=(480)))
    ALTER TABLE JobPortal.[Interview]  WITH CHECK ADD  CONSTRAINT [CK_Interview_Mode] CHECK  (([Mode]>=(1) AND [Mode]<=(3)))
    ALTER TABLE JobPortal.[Interview]  WITH CHECK ADD  CONSTRAINT [CK_Interview_Place] CHECK  ((([Mode]=(3) OR [Mode]=(1)) AND [Location] IS NOT NULL AND [MeetingLink] IS NULL OR [Mode]=(2) AND [MeetingLink] IS NOT NULL AND [Location] IS NULL))
    ALTER TABLE JobPortal.[Interview]  WITH CHECK ADD  CONSTRAINT [CK_Interview_Status] CHECK  (([Status]>=(1) AND [Status]<=(4)))
    ALTER TABLE JobPortal.[Interview]  WITH CHECK ADD  CONSTRAINT [CK_Interview_TimeZoneId] CHECK  ((len([TimeZoneId])>=(1)))
END;
GO

IF OBJECT_ID(N'JobPortal.Invitation', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.[Invitation](
    	[Id] [int] IDENTITY(1,1) NOT NULL,
    	[JobId] [int] NOT NULL,
    	[SeekerAccountId] [int] NOT NULL,
    	[UnitKind] [tinyint] NOT NULL,
    	[UnitId] [int] NOT NULL,
    	[UnitName] [nvarchar](250) NOT NULL,
    	[InvitedBy] [int] NOT NULL,
    	[Message] [nvarchar](500) NULL,
    	[Status] [tinyint] NOT NULL,
    	[SentAt] [datetime2](7) NOT NULL,
    	[AnsweredAt] [datetime2](7) NULL,
    	[WithdrawnAt] [datetime2](7) NULL,
    	[WithdrawnBy] [int] NULL,
     CONSTRAINT [PK_Invitation] PRIMARY KEY CLUSTERED 
    (
    	[Id] ASC
    )
    )
    CREATE NONCLUSTERED INDEX [IX_Invitation_InvitedBy_SentAt] ON JobPortal.[Invitation]
    (
    	[InvitedBy] ASC,
    	[SentAt] ASC
    )
    CREATE NONCLUSTERED INDEX [IX_Invitation_SeekerAccountId_SentAt] ON JobPortal.[Invitation]
    (
    	[SeekerAccountId] ASC,
    	[SentAt] DESC,
    	[Id] DESC
    )
    INCLUDE([JobId],[Status],[UnitKind],[UnitId])
    CREATE NONCLUSTERED INDEX [IX_Invitation_Unit_SentAt] ON JobPortal.[Invitation]
    (
    	[UnitKind] ASC,
    	[UnitId] ASC,
    	[SentAt] DESC,
    	[Id] DESC
    )
    INCLUDE([JobId],[SeekerAccountId],[Status],[InvitedBy])
    CREATE NONCLUSTERED INDEX [IX_Invitation_WithdrawnBy] ON JobPortal.[Invitation]
    (
    	[WithdrawnBy] ASC
    )
    WHERE ([WithdrawnBy] IS NOT NULL)
    CREATE UNIQUE NONCLUSTERED INDEX [UX_Invitation_JobId_SeekerAccountId] ON JobPortal.[Invitation]
    (
    	[JobId] ASC,
    	[SeekerAccountId] ASC
    )
    INCLUDE([Status])
    ALTER TABLE JobPortal.[Invitation]  WITH CHECK ADD  CONSTRAINT [CK_Invitation_Message] CHECK  (([Message] IS NULL OR len([Message])>=(1) AND len([Message])<=(500)))
    ALTER TABLE JobPortal.[Invitation]  WITH CHECK ADD  CONSTRAINT [CK_Invitation_Status] CHECK  (([Status]>=(1) AND [Status]<=(3)))
    ALTER TABLE JobPortal.[Invitation]  WITH CHECK ADD  CONSTRAINT [CK_Invitation_StatusTimes] CHECK  (([Status]=(1) AND [AnsweredAt] IS NULL AND [WithdrawnAt] IS NULL AND [WithdrawnBy] IS NULL OR [Status]=(2) AND [AnsweredAt] IS NOT NULL AND [WithdrawnAt] IS NULL AND [WithdrawnBy] IS NULL OR [Status]=(3) AND [AnsweredAt] IS NULL AND [WithdrawnAt] IS NOT NULL AND [WithdrawnBy] IS NOT NULL))
    ALTER TABLE JobPortal.[Invitation]  WITH CHECK ADD  CONSTRAINT [CK_Invitation_UnitKind] CHECK  (([UnitKind]>=(1) AND [UnitKind]<=(3)))
END;
GO

IF OBJECT_ID(N'JobPortal.InvitationBlock', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.[InvitationBlock](
    	[SeekerAccountId] [int] NOT NULL,
    	[UnitKind] [tinyint] NOT NULL,
    	[UnitId] [int] NOT NULL,
    	[UnitName] [nvarchar](250) NOT NULL,
    	[BlockedAt] [datetime2](7) NOT NULL,
     CONSTRAINT [PK_InvitationBlock] PRIMARY KEY CLUSTERED 
    (
    	[SeekerAccountId] ASC,
    	[UnitKind] ASC,
    	[UnitId] ASC
    )
    )
    CREATE NONCLUSTERED INDEX [IX_InvitationBlock_SeekerAccountId_BlockedAt] ON JobPortal.[InvitationBlock]
    (
    	[SeekerAccountId] ASC,
    	[BlockedAt] DESC,
    	[UnitKind] ASC,
    	[UnitId] ASC
    )
    CREATE NONCLUSTERED INDEX [IX_InvitationBlock_Unit] ON JobPortal.[InvitationBlock]
    (
    	[UnitKind] ASC,
    	[UnitId] ASC
    )
    INCLUDE([SeekerAccountId])
    ALTER TABLE JobPortal.[InvitationBlock]  WITH CHECK ADD  CONSTRAINT [CK_InvitationBlock_UnitKind] CHECK  (([UnitKind]>=(1) AND [UnitKind]<=(3)))
END;
GO

IF OBJECT_ID(N'JobPortal.Job', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.[Job](
    	[Id] [int] IDENTITY(1,1) NOT NULL,
    	[OwnerKind] [tinyint] NOT NULL,
    	[OwnerId] [int] NOT NULL,
    	[HiringKind] [tinyint] NOT NULL,
    	[HiringId] [int] NOT NULL,
    	[HiringName] [nvarchar](250) NOT NULL,
    	[CuriaOffice] [nvarchar](150) NULL,
    	[Title] [nvarchar](150) NOT NULL,
    	[CategoryId] [int] NOT NULL,
    	[EmploymentTypeId] [tinyint] NOT NULL,
    	[Openings] [smallint] NOT NULL,
    	[AboutRole] [nvarchar](max) NOT NULL,
    	[Responsibilities] [nvarchar](max) NULL,
    	[RequiredQualifications] [nvarchar](max) NULL,
    	[PreferredQualifications] [nvarchar](max) NULL,
    	[Benefits] [nvarchar](max) NULL,
    	[ExperienceLevelId] [tinyint] NULL,
    	[EducationLevelId] [tinyint] NULL,
    	[WorkplaceTypeId] [tinyint] NOT NULL,
    	[Location] [nvarchar](200) NOT NULL,
    	[SalaryFrom] [decimal](18, 2) NULL,
    	[SalaryTo] [decimal](18, 2) NULL,
    	[CurrencyCode] [char](3) NOT NULL,
    	[SalaryPer] [tinyint] NULL,
    	[ShowSalary] [bit] NOT NULL,
    	[StartDate] [date] NULL,
    	[ClosingDate] [date] NOT NULL,
    	[PublishAt] [datetime2](3) NULL,
    	[Status] [tinyint] NOT NULL,
    	[ClosedAt] [datetime2](3) NULL,
    	[ContactName] [nvarchar](100) NULL,
    	[ContactEmail] [nvarchar](255) NULL,
    	[ContactPhone] [nvarchar](20) NULL,
    	[ApplyMethod] [tinyint] NOT NULL,
    	[ApplyUrl] [nvarchar](500) NULL,
    	[ResumeMode] [tinyint] NOT NULL,
    	[CoverLetterMode] [tinyint] NOT NULL,
    	[OpenToMovers] [bit] NOT NULL,
    	[ExternalClickCount] [int] NOT NULL,
    	[CoverFileName] [nvarchar](100) NULL,
    	[DescriptionFileName] [nvarchar](100) NULL,
    	[DescriptionFileTitle] [nvarchar](150) NULL,
    	[IsDeleted] [bit] NOT NULL,
    	[CreatedBy] [int] NOT NULL,
    	[CreatedAt] [datetime2](3) NOT NULL,
    	[UpdatedBy] [int] NULL,
    	[UpdatedAt] [datetime2](3) NULL,
    	[FormLockedAt] [datetime2](3) NULL,
     CONSTRAINT [PK_Job] PRIMARY KEY CLUSTERED 
    (
    	[Id] ASC
    )
    )
    CREATE NONCLUSTERED INDEX [IX_Job_CategoryId] ON JobPortal.[Job]
    (
    	[CategoryId] ASC
    )
    CREATE NONCLUSTERED INDEX [IX_Job_CreatedBy] ON JobPortal.[Job]
    (
    	[CreatedBy] ASC
    )
    CREATE NONCLUSTERED INDEX [IX_Job_EducationLevelId] ON JobPortal.[Job]
    (
    	[EducationLevelId] ASC
    )
    WHERE ([EducationLevelId] IS NOT NULL)
    CREATE NONCLUSTERED INDEX [IX_Job_EmploymentTypeId] ON JobPortal.[Job]
    (
    	[EmploymentTypeId] ASC
    )
    CREATE NONCLUSTERED INDEX [IX_Job_ExperienceLevelId] ON JobPortal.[Job]
    (
    	[ExperienceLevelId] ASC
    )
    WHERE ([ExperienceLevelId] IS NOT NULL)
    CREATE NONCLUSTERED INDEX [IX_Job_Owner] ON JobPortal.[Job]
    (
    	[OwnerKind] ASC,
    	[OwnerId] ASC
    )
    INCLUDE([Title],[HiringName],[EmploymentTypeId],[Location],[ApplyMethod],[Status],[ClosingDate],[PublishAt],[CoverFileName],[CreatedAt]) 
    WHERE ([IsDeleted]=(0))
    CREATE NONCLUSTERED INDEX [IX_Job_PublishAt] ON JobPortal.[Job]
    (
    	[PublishAt] ASC,
    	[Id] ASC
    )
    INCLUDE([ClosingDate],[CategoryId],[EmploymentTypeId],[WorkplaceTypeId],[HiringKind],[HiringId],[Title],[HiringName]) 
    WHERE ([Status]=(2) AND [IsDeleted]=(0))
    CREATE NONCLUSTERED INDEX [IX_Job_UpdatedBy] ON JobPortal.[Job]
    (
    	[UpdatedBy] ASC
    )
    WHERE ([UpdatedBy] IS NOT NULL)
    CREATE NONCLUSTERED INDEX [IX_Job_WorkplaceTypeId] ON JobPortal.[Job]
    (
    	[WorkplaceTypeId] ASC
    )
    ALTER TABLE JobPortal.[Job] ADD  CONSTRAINT [DF_Job_Openings]  DEFAULT ((1)) FOR [Openings]
    ALTER TABLE JobPortal.[Job] ADD  CONSTRAINT [DF_Job_CurrencyCode]  DEFAULT ('USD') FOR [CurrencyCode]
    ALTER TABLE JobPortal.[Job] ADD  CONSTRAINT [DF_Job_ShowSalary]  DEFAULT ((0)) FOR [ShowSalary]
    ALTER TABLE JobPortal.[Job] ADD  CONSTRAINT [DF_Job_Status]  DEFAULT ((1)) FOR [Status]
    ALTER TABLE JobPortal.[Job] ADD  CONSTRAINT [DF_Job_ApplyMethod]  DEFAULT ((1)) FOR [ApplyMethod]
    ALTER TABLE JobPortal.[Job] ADD  CONSTRAINT [DF_Job_ResumeMode]  DEFAULT ((1)) FOR [ResumeMode]
    ALTER TABLE JobPortal.[Job] ADD  CONSTRAINT [DF_Job_CoverLetterMode]  DEFAULT ((2)) FOR [CoverLetterMode]
    ALTER TABLE JobPortal.[Job] ADD  CONSTRAINT [DF_Job_OpenToMovers]  DEFAULT ((0)) FOR [OpenToMovers]
    ALTER TABLE JobPortal.[Job] ADD  CONSTRAINT [DF_Job_ExternalClickCount]  DEFAULT ((0)) FOR [ExternalClickCount]
    ALTER TABLE JobPortal.[Job] ADD  CONSTRAINT [DF_Job_IsDeleted]  DEFAULT ((0)) FOR [IsDeleted]
    ALTER TABLE JobPortal.[Job] ADD  CONSTRAINT [DF_Job_CreatedAt]  DEFAULT (sysutcdatetime()) FOR [CreatedAt]
    ALTER TABLE JobPortal.[Job]  WITH CHECK ADD  CONSTRAINT [CK_Job_ApplyMethod] CHECK  (([ApplyMethod]>=(1) AND [ApplyMethod]<=(2)))
    ALTER TABLE JobPortal.[Job]  WITH CHECK ADD  CONSTRAINT [CK_Job_ApplyUrl] CHECK  (([ApplyMethod]=(1) OR [ApplyUrl] IS NOT NULL))
    ALTER TABLE JobPortal.[Job]  WITH CHECK ADD  CONSTRAINT [CK_Job_CoverLetterMode] CHECK  (([CoverLetterMode]>=(1) AND [CoverLetterMode]<=(3)))
    ALTER TABLE JobPortal.[Job]  WITH CHECK ADD  CONSTRAINT [CK_Job_HiringKind] CHECK  (([HiringKind]>=(1) AND [HiringKind]<=(3)))
    ALTER TABLE JobPortal.[Job]  WITH CHECK ADD  CONSTRAINT [CK_Job_Openings] CHECK  (([Openings]>=(1) AND [Openings]<=(999)))
    ALTER TABLE JobPortal.[Job]  WITH CHECK ADD  CONSTRAINT [CK_Job_OwnerKind] CHECK  (([OwnerKind]>=(1) AND [OwnerKind]<=(3)))
    ALTER TABLE JobPortal.[Job]  WITH CHECK ADD  CONSTRAINT [CK_Job_Published] CHECK  (([Status]=(1) OR [PublishAt] IS NOT NULL))
    ALTER TABLE JobPortal.[Job]  WITH CHECK ADD  CONSTRAINT [CK_Job_ResumeMode] CHECK  (([ResumeMode]>=(1) AND [ResumeMode]<=(3)))
    ALTER TABLE JobPortal.[Job]  WITH CHECK ADD  CONSTRAINT [CK_Job_Salary] CHECK  (([SalaryFrom] IS NULL OR [SalaryTo] IS NULL OR [SalaryTo]>=[SalaryFrom]))
    ALTER TABLE JobPortal.[Job]  WITH CHECK ADD  CONSTRAINT [CK_Job_SalaryPer] CHECK  (([SalaryPer] IS NULL OR [SalaryPer]>=(1) AND [SalaryPer]<=(3)))
    ALTER TABLE JobPortal.[Job]  WITH CHECK ADD  CONSTRAINT [CK_Job_Status] CHECK  (([Status]>=(1) AND [Status]<=(3)))
END;
GO

IF OBJECT_ID(N'JobPortal.JobAlert', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.[JobAlert](
    	[Id] [int] IDENTITY(1,1) NOT NULL,
    	[AccountId] [int] NOT NULL,
    	[Name] [nvarchar](100) NOT NULL,
    	[Search] [nvarchar](100) NULL,
    	[CategoryId] [int] NULL,
    	[HiringKind] [tinyint] NULL,
    	[DioceseId] [int] NULL,
    	[Frequency] [tinyint] NOT NULL,
    	[IsPaused] [bit] NOT NULL,
    	[PausedBySystem] [bit] NOT NULL,
    	[FailCount] [tinyint] NOT NULL,
    	[WatermarkAt] [datetime2](3) NOT NULL,
    	[NextRunAt] [datetime2](3) NOT NULL,
    	[LastRunAt] [datetime2](3) NULL,
    	[CreatedAt] [datetime2](3) NOT NULL,
    	[UpdatedAt] [datetime2](3) NULL,
     CONSTRAINT [PK_JobAlert] PRIMARY KEY CLUSTERED 
    (
    	[Id] ASC
    )
    )
    CREATE NONCLUSTERED INDEX [IX_JobAlert_CategoryId] ON JobPortal.[JobAlert]
    (
    	[CategoryId] ASC
    )
    WHERE ([CategoryId] IS NOT NULL)
    CREATE NONCLUSTERED INDEX [IX_JobAlert_Due] ON JobPortal.[JobAlert]
    (
    	[NextRunAt] ASC,
    	[Id] ASC
    )
    INCLUDE([AccountId]) 
    WHERE ([IsPaused]=(0))
    CREATE UNIQUE NONCLUSTERED INDEX [UX_JobAlert_AccountId_Name] ON JobPortal.[JobAlert]
    (
    	[AccountId] ASC,
    	[Name] ASC
    )
    ALTER TABLE JobPortal.[JobAlert] ADD  CONSTRAINT [DF_JobAlert_IsPaused]  DEFAULT ((0)) FOR [IsPaused]
    ALTER TABLE JobPortal.[JobAlert] ADD  CONSTRAINT [DF_JobAlert_PausedBySystem]  DEFAULT ((0)) FOR [PausedBySystem]
    ALTER TABLE JobPortal.[JobAlert] ADD  CONSTRAINT [DF_JobAlert_FailCount]  DEFAULT ((0)) FOR [FailCount]
    ALTER TABLE JobPortal.[JobAlert] ADD  CONSTRAINT [DF_JobAlert_CreatedAt]  DEFAULT (sysutcdatetime()) FOR [CreatedAt]
    ALTER TABLE JobPortal.[JobAlert]  WITH CHECK ADD  CONSTRAINT [CK_JobAlert_Frequency] CHECK  (([Frequency]>=(1) AND [Frequency]<=(2)))
    ALTER TABLE JobPortal.[JobAlert]  WITH CHECK ADD  CONSTRAINT [CK_JobAlert_HiringKind] CHECK  (([HiringKind] IS NULL OR [HiringKind]>=(1) AND [HiringKind]<=(3)))
    ALTER TABLE JobPortal.[JobAlert]  WITH CHECK ADD  CONSTRAINT [CK_JobAlert_Name] CHECK  ((len([Name])>=(1)))
    ALTER TABLE JobPortal.[JobAlert]  WITH CHECK ADD  CONSTRAINT [CK_JobAlert_PausedBySystem] CHECK  (([PausedBySystem]=(0) OR [IsPaused]=(1)))
END;
GO

IF OBJECT_ID(N'JobPortal.JobAlertEmploymentType', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.[JobAlertEmploymentType](
    	[JobAlertId] [int] NOT NULL,
    	[EmploymentTypeId] [tinyint] NOT NULL,
     CONSTRAINT [PK_JobAlertEmploymentType] PRIMARY KEY CLUSTERED 
    (
    	[JobAlertId] ASC,
    	[EmploymentTypeId] ASC
    )
    )
    CREATE NONCLUSTERED INDEX [IX_JobAlertEmploymentType_EmploymentTypeId] ON JobPortal.[JobAlertEmploymentType]
    (
    	[EmploymentTypeId] ASC
    )
END;
GO

IF OBJECT_ID(N'JobPortal.JobAlertSent', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.[JobAlertSent](
    	[JobAlertId] [int] NOT NULL,
    	[JobId] [int] NOT NULL,
    	[SentAt] [datetime2](3) NOT NULL,
     CONSTRAINT [PK_JobAlertSent] PRIMARY KEY CLUSTERED 
    (
    	[JobAlertId] ASC,
    	[JobId] ASC
    )
    )
    CREATE NONCLUSTERED INDEX [IX_JobAlertSent_JobAlertId_SentAt] ON JobPortal.[JobAlertSent]
    (
    	[JobAlertId] ASC,
    	[SentAt] ASC,
    	[JobId] ASC
    )
    CREATE NONCLUSTERED INDEX [IX_JobAlertSent_JobId] ON JobPortal.[JobAlertSent]
    (
    	[JobId] ASC
    )
    CREATE NONCLUSTERED INDEX [IX_JobAlertSent_SentAt] ON JobPortal.[JobAlertSent]
    (
    	[SentAt] ASC
    )
    INCLUDE([JobId])
END;
GO

IF OBJECT_ID(N'JobPortal.JobAlertWorkplaceType', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.[JobAlertWorkplaceType](
    	[JobAlertId] [int] NOT NULL,
    	[WorkplaceTypeId] [tinyint] NOT NULL,
     CONSTRAINT [PK_JobAlertWorkplaceType] PRIMARY KEY CLUSTERED 
    (
    	[JobAlertId] ASC,
    	[WorkplaceTypeId] ASC
    )
    )
    CREATE NONCLUSTERED INDEX [IX_JobAlertWorkplaceType_WorkplaceTypeId] ON JobPortal.[JobAlertWorkplaceType]
    (
    	[WorkplaceTypeId] ASC
    )
END;
GO

IF OBJECT_ID(N'JobPortal.JobAudience', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.[JobAudience](
    	[JobId] [int] NOT NULL,
    	[PlaceKind] [tinyint] NOT NULL,
    	[PlaceId] [int] NOT NULL,
     CONSTRAINT [PK_JobAudience] PRIMARY KEY CLUSTERED 
    (
    	[JobId] ASC,
    	[PlaceKind] ASC,
    	[PlaceId] ASC
    )
    )
    CREATE NONCLUSTERED INDEX [IX_JobAudience_Place] ON JobPortal.[JobAudience]
    (
    	[PlaceKind] ASC,
    	[PlaceId] ASC
    )
    INCLUDE([JobId])
    ALTER TABLE JobPortal.[JobAudience]  WITH CHECK ADD  CONSTRAINT [CK_JobAudience_PlaceId] CHECK  (([PlaceKind]=(0) AND [PlaceId]=(0) OR [PlaceKind]>(0) AND [PlaceId]>(0)))
    ALTER TABLE JobPortal.[JobAudience]  WITH CHECK ADD  CONSTRAINT [CK_JobAudience_PlaceKind] CHECK  (([PlaceKind]=(0) OR [PlaceKind]=(1) OR [PlaceKind]=(3) OR [PlaceKind]=(4)))
END;
GO

IF OBJECT_ID(N'JobPortal.JobAudienceGroup', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.[JobAudienceGroup](
    	[JobId] [int] NOT NULL,
    	[GroupKind] [tinyint] NOT NULL,
    	[GroupId] [int] NOT NULL,
     CONSTRAINT [PK_JobAudienceGroup] PRIMARY KEY CLUSTERED 
    (
    	[JobId] ASC,
    	[GroupKind] ASC,
    	[GroupId] ASC
    )
    )
    CREATE NONCLUSTERED INDEX [IX_JobAudienceGroup_Group] ON JobPortal.[JobAudienceGroup]
    (
    	[GroupKind] ASC,
    	[GroupId] ASC
    )
    INCLUDE([JobId])
    ALTER TABLE JobPortal.[JobAudienceGroup]  WITH CHECK ADD  CONSTRAINT [CK_JobAudienceGroup_GroupId] CHECK  (([GroupId]>=(0)))
END;
GO

IF OBJECT_ID(N'JobPortal.JobAudienceHistory', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.[JobAudienceHistory](
    	[Id] [int] IDENTITY(1,1) NOT NULL,
    	[JobId] [int] NOT NULL,
    	[ChangedBy] [int] NOT NULL,
    	[ChangedAt] [datetime2](3) NOT NULL,
    	[OldPlaces] [nvarchar](max) NOT NULL,
    	[NewPlaces] [nvarchar](max) NOT NULL,
    	[OldOpenToMovers] [bit] NOT NULL,
    	[NewOpenToMovers] [bit] NOT NULL,
    	[OldGroups] [nvarchar](max) NULL,
    	[NewGroups] [nvarchar](max) NULL,
     CONSTRAINT [PK_JobAudienceHistory] PRIMARY KEY CLUSTERED 
    (
    	[Id] ASC
    )
    )
    CREATE NONCLUSTERED INDEX [IX_JobAudienceHistory_ChangedBy] ON JobPortal.[JobAudienceHistory]
    (
    	[ChangedBy] ASC
    )
    CREATE NONCLUSTERED INDEX [IX_JobAudienceHistory_JobId] ON JobPortal.[JobAudienceHistory]
    (
    	[JobId] ASC,
    	[ChangedAt] ASC
    )
    ALTER TABLE JobPortal.[JobAudienceHistory] ADD  CONSTRAINT [DF_JobAudienceHistory_ChangedAt]  DEFAULT (sysutcdatetime()) FOR [ChangedAt]
END;
GO

IF OBJECT_ID(N'JobPortal.JobLanguage', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.[JobLanguage](
    	[JobId] [int] NOT NULL,
    	[SortOrder] [tinyint] NOT NULL,
    	[Name] [nvarchar](50) NOT NULL,
     CONSTRAINT [PK_JobLanguage] PRIMARY KEY CLUSTERED 
    (
    	[JobId] ASC,
    	[SortOrder] ASC
    )
    )
END;
GO

IF OBJECT_ID(N'JobPortal.JobLease', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.[JobLease](
    	[Name] [varchar](50) NOT NULL,
    	[Holder] [varchar](100) NULL,
    	[LeaseUntil] [datetime2](3) NOT NULL,
    	[AcquiredAt] [datetime2](3) NULL,
     CONSTRAINT [PK_JobLease] PRIMARY KEY CLUSTERED 
    (
    	[Name] ASC
    )
    )
END;
GO

IF OBJECT_ID(N'JobPortal.JobQuestion', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.[JobQuestion](
    	[Id] [int] IDENTITY(1,1) NOT NULL,
    	[JobId] [int] NOT NULL,
    	[SortOrder] [tinyint] NOT NULL,
    	[Kind] [tinyint] NOT NULL,
    	[Text] [nvarchar](300) NOT NULL,
    	[HelpText] [nvarchar](500) NULL,
    	[IsRequired] [bit] NOT NULL,
     CONSTRAINT [PK_JobQuestion] PRIMARY KEY CLUSTERED 
    (
    	[Id] ASC
    )
    )
    CREATE NONCLUSTERED INDEX [IX_JobQuestion_JobId] ON JobPortal.[JobQuestion]
    (
    	[JobId] ASC,
    	[SortOrder] ASC
    )
    ALTER TABLE JobPortal.[JobQuestion] ADD  CONSTRAINT [DF_JobQuestion_IsRequired]  DEFAULT ((0)) FOR [IsRequired]
    ALTER TABLE JobPortal.[JobQuestion]  WITH CHECK ADD  CONSTRAINT [CK_JobQuestion_Kind] CHECK  (([Kind]>=(1) AND [Kind]<=(9)))
    ALTER TABLE JobPortal.[JobQuestion]  WITH CHECK ADD  CONSTRAINT [CK_JobQuestion_SortOrder] CHECK  (([SortOrder]>=(1) AND [SortOrder]<=(20)))
    ALTER TABLE JobPortal.[JobQuestion]  WITH CHECK ADD  CONSTRAINT [CK_JobQuestion_Text] CHECK  ((len([Text])>(0)))
END;
GO

IF OBJECT_ID(N'JobPortal.JobQuestionOption', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.[JobQuestionOption](
    	[Id] [int] IDENTITY(1,1) NOT NULL,
    	[QuestionId] [int] NOT NULL,
    	[SortOrder] [tinyint] NOT NULL,
    	[Text] [nvarchar](150) NOT NULL,
    	[IsScreenOut] [bit] NOT NULL,
     CONSTRAINT [PK_JobQuestionOption] PRIMARY KEY CLUSTERED 
    (
    	[Id] ASC
    )
    )
    CREATE NONCLUSTERED INDEX [IX_JobQuestionOption_QuestionId] ON JobPortal.[JobQuestionOption]
    (
    	[QuestionId] ASC,
    	[SortOrder] ASC
    )
    ALTER TABLE JobPortal.[JobQuestionOption] ADD  CONSTRAINT [DF_JobQuestionOption_IsScreenOut]  DEFAULT ((0)) FOR [IsScreenOut]
    ALTER TABLE JobPortal.[JobQuestionOption]  WITH CHECK ADD  CONSTRAINT [CK_JobQuestionOption_SortOrder] CHECK  (([SortOrder]>=(1) AND [SortOrder]<=(20)))
    ALTER TABLE JobPortal.[JobQuestionOption]  WITH CHECK ADD  CONSTRAINT [CK_JobQuestionOption_Text] CHECK  ((len([Text])>(0)))
END;
GO

IF OBJECT_ID(N'JobPortal.JobRequirement', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.[JobRequirement](
    	[JobId] [int] NOT NULL,
    	[SortOrder] [tinyint] NOT NULL,
    	[Text] [nvarchar](300) NOT NULL,
     CONSTRAINT [PK_JobRequirement] PRIMARY KEY CLUSTERED 
    (
    	[JobId] ASC,
    	[SortOrder] ASC
    )
    )
END;
GO

IF OBJECT_ID(N'JobPortal.JobSkill', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.[JobSkill](
    	[JobId] [int] NOT NULL,
    	[SkillId] [int] NOT NULL,
    	[SortOrder] [tinyint] NOT NULL,
     CONSTRAINT [PK_JobSkill] PRIMARY KEY CLUSTERED 
    (
    	[JobId] ASC,
    	[SkillId] ASC
    )
    )
    CREATE NONCLUSTERED INDEX [IX_JobSkill_SkillId] ON JobPortal.[JobSkill]
    (
    	[SkillId] ASC
    )
END;
GO

IF OBJECT_ID(N'JobPortal.JobView', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.[JobView](
    	[AccountId] [int] NOT NULL,
    	[JobId] [int] NOT NULL,
    	[ViewedAt] [datetime2](3) NOT NULL,
     CONSTRAINT [PK_JobView] PRIMARY KEY CLUSTERED 
    (
    	[AccountId] ASC,
    	[JobId] ASC
    )
    )
    CREATE NONCLUSTERED INDEX [IX_JobView_AccountId_ViewedAt] ON JobPortal.[JobView]
    (
    	[AccountId] ASC,
    	[ViewedAt] ASC
    )
    CREATE NONCLUSTERED INDEX [IX_JobView_JobId] ON JobPortal.[JobView]
    (
    	[JobId] ASC
    )
END;
GO

IF OBJECT_ID(N'JobPortal.LanguageLevel', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.[LanguageLevel](
    	[Id] [tinyint] NOT NULL,
    	[Name] [nvarchar](50) NOT NULL,
    	[SortOrder] [tinyint] NOT NULL,
     CONSTRAINT [PK_LanguageLevel] PRIMARY KEY CLUSTERED 
    (
    	[Id] ASC
    )
    )
END;
GO

IF OBJECT_ID(N'JobPortal.Notice', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.[Notice](
    	[Id] [bigint] IDENTITY(1,1) NOT NULL,
    	[AccountId] [int] NOT NULL,
    	[Kind] [tinyint] NOT NULL,
    	[JobId] [int] NULL,
    	[ApplicationId] [int] NULL,
    	[InterviewId] [int] NULL,
    	[Status] [tinyint] NULL,
    	[Count] [int] NOT NULL,
    	[CreatedAt] [datetime2](3) NOT NULL,
    	[ReadAt] [datetime2](3) NULL,
    	[MailedAt] [datetime2](3) NULL,
    	[JobAlertId] [int] NULL,
     CONSTRAINT [PK_Notice] PRIMARY KEY CLUSTERED 
    (
    	[Id] ASC
    )
    )
    CREATE NONCLUSTERED INDEX [IX_Notice_AccountId_CreatedAt] ON JobPortal.[Notice]
    (
    	[AccountId] ASC,
    	[CreatedAt] ASC,
    	[Id] ASC
    )
    INCLUDE([Kind],[ReadAt])
    CREATE NONCLUSTERED INDEX [IX_Notice_AccountId_Unread] ON JobPortal.[Notice]
    (
    	[AccountId] ASC,
    	[Kind] ASC,
    	[ApplicationId] ASC,
    	[JobId] ASC
    )
    WHERE ([ReadAt] IS NULL)
    CREATE NONCLUSTERED INDEX [IX_Notice_ApplicationId] ON JobPortal.[Notice]
    (
    	[ApplicationId] ASC
    )
    WHERE ([ApplicationId] IS NOT NULL)
    CREATE NONCLUSTERED INDEX [IX_Notice_InterviewId] ON JobPortal.[Notice]
    (
    	[InterviewId] ASC
    )
    WHERE ([InterviewId] IS NOT NULL)
    CREATE NONCLUSTERED INDEX [IX_Notice_JobAlertId] ON JobPortal.[Notice]
    (
    	[JobAlertId] ASC
    )
    INCLUDE([Kind],[ReadAt],[AccountId]) 
    WHERE ([JobAlertId] IS NOT NULL)
    CREATE NONCLUSTERED INDEX [IX_Notice_JobId] ON JobPortal.[Notice]
    (
    	[JobId] ASC
    )
    WHERE ([JobId] IS NOT NULL)
    CREATE NONCLUSTERED INDEX [IX_Notice_ReadAt] ON JobPortal.[Notice]
    (
    	[ReadAt] ASC
    )
    WHERE ([ReadAt] IS NOT NULL)
    CREATE NONCLUSTERED INDEX [IX_Notice_Unmailed] ON JobPortal.[Notice]
    (
    	[CreatedAt] ASC,
    	[AccountId] ASC
    )
    WHERE ([MailedAt] IS NULL AND [ReadAt] IS NULL)
    ALTER TABLE JobPortal.[Notice] ADD  CONSTRAINT [DF_Notice_Count]  DEFAULT ((1)) FOR [Count]
    ALTER TABLE JobPortal.[Notice] ADD  CONSTRAINT [DF_Notice_CreatedAt]  DEFAULT (sysutcdatetime()) FOR [CreatedAt]
    ALTER TABLE JobPortal.[Notice]  WITH CHECK ADD  CONSTRAINT [CK_Notice_Count] CHECK  (([Count]>=(1)))
    ALTER TABLE JobPortal.[Notice]  WITH CHECK ADD  CONSTRAINT [CK_Notice_Kind] CHECK  (([Kind]>=(1) AND [Kind]<=(10)))
END;
GO

IF OBJECT_ID(N'JobPortal.Preference', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.[Preference](
    	[AccountId] [int] NOT NULL,
    	[OpenToWork] [bit] NOT NULL,
    	[CreatedAt] [datetime2](3) NOT NULL,
    	[UpdatedAt] [datetime2](3) NULL,
     CONSTRAINT [PK_Preference] PRIMARY KEY CLUSTERED 
    (
    	[AccountId] ASC
    )
    )
    CREATE NONCLUSTERED INDEX [IX_Preference_OpenToWork] ON JobPortal.[Preference]
    (
    	[AccountId] ASC
    )
    INCLUDE([UpdatedAt],[CreatedAt]) 
    WHERE ([OpenToWork]=(1))
    ALTER TABLE JobPortal.[Preference] ADD  CONSTRAINT [DF_Preference_OpenToWork]  DEFAULT ((0)) FOR [OpenToWork]
    ALTER TABLE JobPortal.[Preference] ADD  CONSTRAINT [DF_Preference_CreatedAt]  DEFAULT (sysutcdatetime()) FOR [CreatedAt]
END;
GO

IF OBJECT_ID(N'JobPortal.PreferenceEmploymentType', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.[PreferenceEmploymentType](
    	[AccountId] [int] NOT NULL,
    	[EmploymentTypeId] [tinyint] NOT NULL,
     CONSTRAINT [PK_PreferenceEmploymentType] PRIMARY KEY CLUSTERED 
    (
    	[AccountId] ASC,
    	[EmploymentTypeId] ASC
    )
    )
    CREATE NONCLUSTERED INDEX [IX_PreferenceEmploymentType_EmploymentTypeId] ON JobPortal.[PreferenceEmploymentType]
    (
    	[EmploymentTypeId] ASC
    )
END;
GO

IF OBJECT_ID(N'JobPortal.PreferencePlace', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.[PreferencePlace](
    	[AccountId] [int] NOT NULL,
    	[PlaceKind] [tinyint] NOT NULL,
    	[PlaceId] [int] NOT NULL,
     CONSTRAINT [PK_PreferencePlace] PRIMARY KEY CLUSTERED 
    (
    	[AccountId] ASC,
    	[PlaceKind] ASC,
    	[PlaceId] ASC
    )
    )
    CREATE NONCLUSTERED INDEX [IX_PreferencePlace_Place] ON JobPortal.[PreferencePlace]
    (
    	[PlaceKind] ASC,
    	[PlaceId] ASC
    )
    INCLUDE([AccountId])
    ALTER TABLE JobPortal.[PreferencePlace]  WITH CHECK ADD  CONSTRAINT [CK_PreferencePlace_PlaceId] CHECK  (([PlaceId]>(0)))
    ALTER TABLE JobPortal.[PreferencePlace]  WITH CHECK ADD  CONSTRAINT [CK_PreferencePlace_PlaceKind] CHECK  (([PlaceKind]=(1) OR [PlaceKind]=(3) OR [PlaceKind]=(4)))
END;
GO

IF OBJECT_ID(N'JobPortal.PreferenceWorkplaceType', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.[PreferenceWorkplaceType](
    	[AccountId] [int] NOT NULL,
    	[WorkplaceTypeId] [tinyint] NOT NULL,
     CONSTRAINT [PK_PreferenceWorkplaceType] PRIMARY KEY CLUSTERED 
    (
    	[AccountId] ASC,
    	[WorkplaceTypeId] ASC
    )
    )
    CREATE NONCLUSTERED INDEX [IX_PreferenceWorkplaceType_WorkplaceTypeId] ON JobPortal.[PreferenceWorkplaceType]
    (
    	[WorkplaceTypeId] ASC
    )
END;
GO

IF OBJECT_ID(N'JobPortal.Profile', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.[Profile](
    	[AccountId] [int] NOT NULL,
    	[Headline] [nvarchar](150) NULL,
    	[About] [nvarchar](2000) NULL,
    	[CreatedAt] [datetime2](3) NOT NULL,
    	[UpdatedAt] [datetime2](3) NULL,
     CONSTRAINT [PK_Profile] PRIMARY KEY CLUSTERED 
    (
    	[AccountId] ASC
    )
    )
    ALTER TABLE JobPortal.[Profile] ADD  CONSTRAINT [DF_Profile_CreatedAt]  DEFAULT (sysutcdatetime()) FOR [CreatedAt]
END;
GO

IF OBJECT_ID(N'JobPortal.ProfileBadge', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.[ProfileBadge](
    	[AccountId] [int] NOT NULL,
    	[Kind] [tinyint] NOT NULL,
    	[SourceId] [int] NOT NULL,
    	[IsShown] [bit] NOT NULL,
     CONSTRAINT [PK_ProfileBadge] PRIMARY KEY CLUSTERED 
    (
    	[AccountId] ASC,
    	[Kind] ASC,
    	[SourceId] ASC
    )
    )
    ALTER TABLE JobPortal.[ProfileBadge]  WITH CHECK ADD  CONSTRAINT [CK_ProfileBadge_Kind] CHECK  (([Kind]>=(1) AND [Kind]<=(7)))
END;
GO

IF OBJECT_ID(N'JobPortal.ProfileCertification', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.[ProfileCertification](
    	[AccountId] [int] NOT NULL,
    	[SortOrder] [tinyint] NOT NULL,
    	[Name] [nvarchar](150) NOT NULL,
    	[Issuer] [nvarchar](150) NULL,
    	[IssuedMonth] [date] NULL,
    	[ExpiresMonth] [date] NULL,
    	[Link] [nvarchar](500) NULL,
    	[Description] [nvarchar](2000) NULL,
     CONSTRAINT [PK_ProfileCertification] PRIMARY KEY CLUSTERED 
    (
    	[AccountId] ASC,
    	[SortOrder] ASC
    )
    )
    ALTER TABLE JobPortal.[ProfileCertification]  WITH CHECK ADD  CONSTRAINT [CK_ProfileCertification_Link] CHECK  (([Link] IS NULL OR [Link] like N'https://_%'))
    ALTER TABLE JobPortal.[ProfileCertification]  WITH CHECK ADD  CONSTRAINT [CK_ProfileCertification_Months] CHECK  ((([IssuedMonth] IS NULL OR datepart(day,[IssuedMonth])=(1)) AND ([ExpiresMonth] IS NULL OR datepart(day,[ExpiresMonth])=(1)) AND ([IssuedMonth] IS NULL OR [ExpiresMonth] IS NULL OR [ExpiresMonth]>=[IssuedMonth])))
END;
GO

IF OBJECT_ID(N'JobPortal.ProfileEducation', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.[ProfileEducation](
    	[AccountId] [int] NOT NULL,
    	[SortOrder] [tinyint] NOT NULL,
    	[School] [nvarchar](150) NOT NULL,
    	[Qualification] [nvarchar](150) NULL,
    	[Field] [nvarchar](150) NULL,
    	[EducationLevelId] [tinyint] NULL,
    	[StartYear] [smallint] NULL,
    	[EndYear] [smallint] NULL,
     CONSTRAINT [PK_ProfileEducation] PRIMARY KEY CLUSTERED 
    (
    	[AccountId] ASC,
    	[SortOrder] ASC
    )
    )
    CREATE NONCLUSTERED INDEX [IX_ProfileEducation_EducationLevelId] ON JobPortal.[ProfileEducation]
    (
    	[EducationLevelId] ASC
    )
    WHERE ([EducationLevelId] IS NOT NULL)
    ALTER TABLE JobPortal.[ProfileEducation]  WITH CHECK ADD  CONSTRAINT [CK_ProfileEducation_Years] CHECK  ((([StartYear] IS NULL OR [StartYear]>=(1950)) AND ([EndYear] IS NULL OR [EndYear]>=(1950)) AND ([StartYear] IS NULL OR [EndYear] IS NULL OR [EndYear]>=[StartYear])))
END;
GO

IF OBJECT_ID(N'JobPortal.ProfileExperience', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.[ProfileExperience](
    	[AccountId] [int] NOT NULL,
    	[SortOrder] [tinyint] NOT NULL,
    	[Title] [nvarchar](150) NOT NULL,
    	[Organization] [nvarchar](150) NOT NULL,
    	[Location] [nvarchar](150) NULL,
    	[StartMonth] [date] NOT NULL,
    	[EndMonth] [date] NULL,
    	[Description] [nvarchar](2000) NULL,
     CONSTRAINT [PK_ProfileExperience] PRIMARY KEY CLUSTERED 
    (
    	[AccountId] ASC,
    	[SortOrder] ASC
    )
    )
    ALTER TABLE JobPortal.[ProfileExperience]  WITH CHECK ADD  CONSTRAINT [CK_ProfileExperience_Months] CHECK  ((datepart(day,[StartMonth])=(1) AND ([EndMonth] IS NULL OR datepart(day,[EndMonth])=(1) AND [EndMonth]>=[StartMonth])))
END;
GO

IF OBJECT_ID(N'JobPortal.ProfileLanguage', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.[ProfileLanguage](
    	[AccountId] [int] NOT NULL,
    	[SortOrder] [tinyint] NOT NULL,
    	[Name] [nvarchar](50) NOT NULL,
    	[LevelId] [tinyint] NOT NULL,
     CONSTRAINT [PK_ProfileLanguage] PRIMARY KEY CLUSTERED 
    (
    	[AccountId] ASC,
    	[SortOrder] ASC
    )
    )
    CREATE NONCLUSTERED INDEX [IX_ProfileLanguage_LevelId] ON JobPortal.[ProfileLanguage]
    (
    	[LevelId] ASC
    )
    CREATE UNIQUE NONCLUSTERED INDEX [UX_ProfileLanguage_AccountId_Name] ON JobPortal.[ProfileLanguage]
    (
    	[AccountId] ASC,
    	[Name] ASC
    )
END;
GO

IF OBJECT_ID(N'JobPortal.ProfileSkill', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.[ProfileSkill](
    	[AccountId] [int] NOT NULL,
    	[SkillId] [int] NOT NULL,
    	[SortOrder] [tinyint] NOT NULL,
     CONSTRAINT [PK_ProfileSkill] PRIMARY KEY CLUSTERED 
    (
    	[AccountId] ASC,
    	[SkillId] ASC
    )
    )
    CREATE NONCLUSTERED INDEX [IX_ProfileSkill_SkillId] ON JobPortal.[ProfileSkill]
    (
    	[SkillId] ASC
    )
END;
GO

IF OBJECT_ID(N'JobPortal.Resume', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.[Resume](
    	[Id] [int] IDENTITY(1,1) NOT NULL,
    	[AccountId] [int] NOT NULL,
    	[Name] [nvarchar](100) NOT NULL,
    	[FileName] [nvarchar](100) NOT NULL,
    	[FileType] [varchar](4) NOT NULL,
    	[SizeBytes] [int] NOT NULL,
    	[IsDefault] [bit] NOT NULL,
    	[UploadedAt] [datetime2](3) NOT NULL,
    	[UpdatedAt] [datetime2](3) NULL,
     CONSTRAINT [PK_Resume] PRIMARY KEY CLUSTERED 
    (
    	[Id] ASC
    )
    )
    CREATE NONCLUSTERED INDEX [IX_Resume_AccountId] ON JobPortal.[Resume]
    (
    	[AccountId] ASC
    )
    INCLUDE([Name],[FileType],[SizeBytes],[IsDefault],[UploadedAt])
    CREATE UNIQUE NONCLUSTERED INDEX [UX_Resume_Default] ON JobPortal.[Resume]
    (
    	[AccountId] ASC
    )
    WHERE ([IsDefault]=(1))
    ALTER TABLE JobPortal.[Resume] ADD  CONSTRAINT [DF_Resume_IsDefault]  DEFAULT ((0)) FOR [IsDefault]
    ALTER TABLE JobPortal.[Resume] ADD  CONSTRAINT [DF_Resume_UploadedAt]  DEFAULT (sysutcdatetime()) FOR [UploadedAt]
    ALTER TABLE JobPortal.[Resume]  WITH CHECK ADD  CONSTRAINT [CK_Resume_FileType] CHECK  (([FileType]='docx' OR [FileType]='doc' OR [FileType]='pdf'))
    ALTER TABLE JobPortal.[Resume]  WITH CHECK ADD  CONSTRAINT [CK_Resume_SizeBytes] CHECK  (([SizeBytes]>=(1) AND [SizeBytes]<=(5242880)))
END;
GO

IF OBJECT_ID(N'JobPortal.SavedJob', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.[SavedJob](
    	[AccountId] [int] NOT NULL,
    	[JobId] [int] NOT NULL,
    	[SavedAt] [datetime2](3) NOT NULL,
     CONSTRAINT [PK_SavedJob] PRIMARY KEY CLUSTERED 
    (
    	[AccountId] ASC,
    	[JobId] ASC
    )
    )
    CREATE NONCLUSTERED INDEX [IX_SavedJob_AccountId_SavedAt] ON JobPortal.[SavedJob]
    (
    	[AccountId] ASC,
    	[SavedAt] ASC
    )
    CREATE NONCLUSTERED INDEX [IX_SavedJob_JobId] ON JobPortal.[SavedJob]
    (
    	[JobId] ASC
    )
    ALTER TABLE JobPortal.[SavedJob] ADD  CONSTRAINT [DF_SavedJob_SavedAt]  DEFAULT (sysutcdatetime()) FOR [SavedAt]
END;
GO

IF OBJECT_ID(N'JobPortal.Skill', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.[Skill](
    	[Id] [int] IDENTITY(1,1) NOT NULL,
    	[Name] [nvarchar](100) NOT NULL,
    	[CreatedAt] [datetime2](3) NOT NULL,
    	[IsActive] [bit] NOT NULL,
     CONSTRAINT [PK_Skill] PRIMARY KEY CLUSTERED 
    (
    	[Id] ASC
    )
    )
    CREATE UNIQUE NONCLUSTERED INDEX [UX_Skill_Name] ON JobPortal.[Skill]
    (
    	[Name] ASC
    )
    ALTER TABLE JobPortal.[Skill] ADD  CONSTRAINT [DF_Skill_CreatedAt]  DEFAULT (sysutcdatetime()) FOR [CreatedAt]
    ALTER TABLE JobPortal.[Skill] ADD  CONSTRAINT [DF_Skill_IsActive]  DEFAULT ((1)) FOR [IsActive]
END;
GO

IF OBJECT_ID(N'JobPortal.TalentPool', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.[TalentPool](
    	[AccountId] [int] NOT NULL,
    	[FirstName] [nvarchar](100) NOT NULL,
    	[LastName] [nvarchar](100) NOT NULL,
    	[DioceseId] [int] NULL,
    	[ParishId] [int] NULL,
    	[OrganizationId] [int] NULL,
    	[IsSeekerOk] [bit] NOT NULL,
    	[OpenToWork] [bit] NOT NULL,
    	[OpenToWorkSince] [datetime2](7) NULL,
     CONSTRAINT [PK_TalentPool] PRIMARY KEY CLUSTERED 
    (
    	[AccountId] ASC
    )
    )
    CREATE NONCLUSTERED INDEX [IX_TalentPool_DioceseId] ON JobPortal.[TalentPool]
    (
    	[DioceseId] ASC
    )
    WHERE ([IsSeekerOk]=(1) AND [OpenToWork]=(1) AND [DioceseId] IS NOT NULL)
    CREATE NONCLUSTERED INDEX [IX_TalentPool_Listed] ON JobPortal.[TalentPool]
    (
    	[AccountId] ASC
    )
    INCLUDE([FirstName],[LastName],[DioceseId],[OpenToWorkSince]) 
    WHERE ([IsSeekerOk]=(1) AND [OpenToWork]=(1))
    CREATE NONCLUSTERED INDEX [IX_TalentPool_ParishId] ON JobPortal.[TalentPool]
    (
    	[ParishId] ASC
    )
    WHERE ([IsSeekerOk]=(1) AND [OpenToWork]=(1) AND [ParishId] IS NOT NULL)
    CREATE NONCLUSTERED INDEX [IX_TalentPool_OrganizationId] ON JobPortal.[TalentPool]
    (
    	[OrganizationId] ASC
    )
    WHERE ([IsSeekerOk]=(1) AND [OpenToWork]=(1) AND [OrganizationId] IS NOT NULL)
END;
GO

IF OBJECT_ID(N'JobPortal.TalentView', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.[TalentView](
    	[PosterAccountId] [int] NOT NULL,
    	[SeekerAccountId] [int] NOT NULL,
    	[FirstViewedAt] [datetime2](7) NOT NULL,
    	[LastViewedAt] [datetime2](7) NOT NULL,
    	[ViewCount] [int] NOT NULL,
    	[UnitKind] [tinyint] NULL,
    	[UnitId] [int] NULL,
     CONSTRAINT [PK_TalentView] PRIMARY KEY CLUSTERED 
    (
    	[PosterAccountId] ASC,
    	[SeekerAccountId] ASC
    )
    )
    CREATE NONCLUSTERED INDEX [IX_TalentView_PosterAccountId_LastViewedAt] ON JobPortal.[TalentView]
    (
    	[PosterAccountId] ASC,
    	[LastViewedAt] ASC
    )
    CREATE NONCLUSTERED INDEX [IX_TalentView_SeekerAccountId] ON JobPortal.[TalentView]
    (
    	[SeekerAccountId] ASC
    )
    CREATE NONCLUSTERED INDEX [IX_TalentView_Unit_LastViewedAt] ON JobPortal.[TalentView]
    (
    	[UnitKind] ASC,
    	[UnitId] ASC,
    	[LastViewedAt] ASC
    )
    INCLUDE([SeekerAccountId])
    ALTER TABLE JobPortal.[TalentView]  WITH CHECK ADD  CONSTRAINT [CK_TalentView_Unit] CHECK  (([UnitKind] IS NULL AND [UnitId] IS NULL OR [UnitKind]>=(1) AND [UnitKind]<=(3) AND [UnitId] IS NOT NULL))
    ALTER TABLE JobPortal.[TalentView]  WITH CHECK ADD  CONSTRAINT [CK_TalentView_ViewCount] CHECK  (([ViewCount]>=(1)))
END;
GO

IF OBJECT_ID(N'JobPortal.WorkplaceType', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.[WorkplaceType](
    	[Id] [tinyint] NOT NULL,
    	[Name] [nvarchar](50) NOT NULL,
    	[SortOrder] [tinyint] NOT NULL,
     CONSTRAINT [PK_WorkplaceType] PRIMARY KEY CLUSTERED 
    (
    	[Id] ASC
    )
    )
END;
GO

-- foreign keys
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Application_Account')
    ALTER TABLE JobPortal.[Application]  ADD  CONSTRAINT [FK_Application_Account] FOREIGN KEY([AccountId])
REFERENCES JobPortal.[Account] ([Id])
ON DELETE CASCADE;

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Application_Job')
    ALTER TABLE JobPortal.[Application]  ADD  CONSTRAINT [FK_Application_Job] FOREIGN KEY([JobId])
REFERENCES JobPortal.[Job] ([Id]);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ApplicationAnswer_Application')
    ALTER TABLE JobPortal.[ApplicationAnswer]  ADD  CONSTRAINT [FK_ApplicationAnswer_Application] FOREIGN KEY([ApplicationId])
REFERENCES JobPortal.[Application] ([Id])
ON DELETE CASCADE;

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ApplicationAnswer_JobQuestion')
    ALTER TABLE JobPortal.[ApplicationAnswer]  ADD  CONSTRAINT [FK_ApplicationAnswer_JobQuestion] FOREIGN KEY([QuestionId])
REFERENCES JobPortal.[JobQuestion] ([Id]);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ApplicationAnswerOption_ApplicationAnswer')
    ALTER TABLE JobPortal.[ApplicationAnswerOption]  ADD  CONSTRAINT [FK_ApplicationAnswerOption_ApplicationAnswer] FOREIGN KEY([ApplicationId], [QuestionId])
REFERENCES JobPortal.[ApplicationAnswer] ([ApplicationId], [QuestionId])
ON DELETE CASCADE;

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ApplicationAnswerOption_JobQuestionOption')
    ALTER TABLE JobPortal.[ApplicationAnswerOption]  ADD  CONSTRAINT [FK_ApplicationAnswerOption_JobQuestionOption] FOREIGN KEY([OptionId])
REFERENCES JobPortal.[JobQuestionOption] ([Id]);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ApplicationFile_Application')
    ALTER TABLE JobPortal.[ApplicationFile]  ADD  CONSTRAINT [FK_ApplicationFile_Application] FOREIGN KEY([ApplicationId])
REFERENCES JobPortal.[Application] ([Id])
ON DELETE CASCADE;

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ApplicationFile_JobQuestion')
    ALTER TABLE JobPortal.[ApplicationFile]  ADD  CONSTRAINT [FK_ApplicationFile_JobQuestion] FOREIGN KEY([QuestionId])
REFERENCES JobPortal.[JobQuestion] ([Id]);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ApplicationHistory_Application')
    ALTER TABLE JobPortal.[ApplicationHistory]  ADD  CONSTRAINT [FK_ApplicationHistory_Application] FOREIGN KEY([ApplicationId])
REFERENCES JobPortal.[Application] ([Id])
ON DELETE CASCADE;

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ApplicationHistory_ChangedBy')
    ALTER TABLE JobPortal.[ApplicationHistory]  ADD  CONSTRAINT [FK_ApplicationHistory_ChangedBy] FOREIGN KEY([ChangedBy])
REFERENCES JobPortal.[Account] ([Id]);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ApplicationMessage_Account')
    ALTER TABLE JobPortal.[ApplicationMessage]  ADD  CONSTRAINT [FK_ApplicationMessage_Account] FOREIGN KEY([SenderAccountId])
REFERENCES JobPortal.[Account] ([Id]);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ApplicationMessage_Application')
    ALTER TABLE JobPortal.[ApplicationMessage]  ADD  CONSTRAINT [FK_ApplicationMessage_Application] FOREIGN KEY([ApplicationId])
REFERENCES JobPortal.[Application] ([Id])
ON DELETE CASCADE;

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ApplicationNote_Account')
    ALTER TABLE JobPortal.[ApplicationNote]  ADD  CONSTRAINT [FK_ApplicationNote_Account] FOREIGN KEY([CreatedBy])
REFERENCES JobPortal.[Account] ([Id]);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ApplicationNote_Application')
    ALTER TABLE JobPortal.[ApplicationNote]  ADD  CONSTRAINT [FK_ApplicationNote_Application] FOREIGN KEY([ApplicationId])
REFERENCES JobPortal.[Application] ([Id])
ON DELETE CASCADE;

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ApplicationNote_ApplicationHistory')
    ALTER TABLE JobPortal.[ApplicationNote]  ADD  CONSTRAINT [FK_ApplicationNote_ApplicationHistory] FOREIGN KEY([HistoryId])
REFERENCES JobPortal.[ApplicationHistory] ([Id]);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Employer_CreatedBy')
    ALTER TABLE JobPortal.[Employer]  ADD  CONSTRAINT [FK_Employer_CreatedBy] FOREIGN KEY([CreatedBy])
REFERENCES JobPortal.[Account] ([Id]);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Employer_UpdatedBy')
    ALTER TABLE JobPortal.[Employer]  ADD  CONSTRAINT [FK_Employer_UpdatedBy] FOREIGN KEY([UpdatedBy])
REFERENCES JobPortal.[Account] ([Id]);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ExternalApply_Account')
    ALTER TABLE JobPortal.[ExternalApply]  ADD  CONSTRAINT [FK_ExternalApply_Account] FOREIGN KEY([AccountId])
REFERENCES JobPortal.[Account] ([Id])
ON DELETE CASCADE;

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ExternalApply_Job')
    ALTER TABLE JobPortal.[ExternalApply]  ADD  CONSTRAINT [FK_ExternalApply_Job] FOREIGN KEY([JobId])
REFERENCES JobPortal.[Job] ([Id])
ON DELETE CASCADE;

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_FormTemplate_CreatedBy')
    ALTER TABLE JobPortal.[FormTemplate]  ADD  CONSTRAINT [FK_FormTemplate_CreatedBy] FOREIGN KEY([CreatedBy])
REFERENCES JobPortal.[Account] ([Id]);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_FormTemplate_UpdatedBy')
    ALTER TABLE JobPortal.[FormTemplate]  ADD  CONSTRAINT [FK_FormTemplate_UpdatedBy] FOREIGN KEY([UpdatedBy])
REFERENCES JobPortal.[Account] ([Id]);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_FormTemplateOption_FormTemplateQuestion')
    ALTER TABLE JobPortal.[FormTemplateOption]  ADD  CONSTRAINT [FK_FormTemplateOption_FormTemplateQuestion] FOREIGN KEY([QuestionId])
REFERENCES JobPortal.[FormTemplateQuestion] ([Id]);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_FormTemplateQuestion_FormTemplate')
    ALTER TABLE JobPortal.[FormTemplateQuestion]  ADD  CONSTRAINT [FK_FormTemplateQuestion_FormTemplate] FOREIGN KEY([TemplateId])
REFERENCES JobPortal.[FormTemplate] ([Id]);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Interview_Application')
    ALTER TABLE JobPortal.[Interview]  ADD  CONSTRAINT [FK_Interview_Application] FOREIGN KEY([ApplicationId])
REFERENCES JobPortal.[Application] ([Id])
ON DELETE CASCADE;

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Interview_CancelledBy')
    ALTER TABLE JobPortal.[Interview]  ADD  CONSTRAINT [FK_Interview_CancelledBy] FOREIGN KEY([CancelledBy])
REFERENCES JobPortal.[Account] ([Id]);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Interview_ProposedBy')
    ALTER TABLE JobPortal.[Interview]  ADD  CONSTRAINT [FK_Interview_ProposedBy] FOREIGN KEY([ProposedBy])
REFERENCES JobPortal.[Account] ([Id]);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Invitation_InvitedBy')
    ALTER TABLE JobPortal.[Invitation]  ADD  CONSTRAINT [FK_Invitation_InvitedBy] FOREIGN KEY([InvitedBy])
REFERENCES JobPortal.[Account] ([Id]);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Invitation_Job')
    ALTER TABLE JobPortal.[Invitation]  ADD  CONSTRAINT [FK_Invitation_Job] FOREIGN KEY([JobId])
REFERENCES JobPortal.[Job] ([Id]);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Invitation_Seeker')
    ALTER TABLE JobPortal.[Invitation]  ADD  CONSTRAINT [FK_Invitation_Seeker] FOREIGN KEY([SeekerAccountId])
REFERENCES JobPortal.[Account] ([Id])
ON DELETE CASCADE;

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Invitation_WithdrawnBy')
    ALTER TABLE JobPortal.[Invitation]  ADD  CONSTRAINT [FK_Invitation_WithdrawnBy] FOREIGN KEY([WithdrawnBy])
REFERENCES JobPortal.[Account] ([Id]);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_InvitationBlock_Account')
    ALTER TABLE JobPortal.[InvitationBlock]  ADD  CONSTRAINT [FK_InvitationBlock_Account] FOREIGN KEY([SeekerAccountId])
REFERENCES JobPortal.[Account] ([Id])
ON DELETE CASCADE;

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Job_Category')
    ALTER TABLE JobPortal.[Job]  ADD  CONSTRAINT [FK_Job_Category] FOREIGN KEY([CategoryId])
REFERENCES JobPortal.[JobCategory] ([Id]);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Job_CreatedBy')
    ALTER TABLE JobPortal.[Job]  ADD  CONSTRAINT [FK_Job_CreatedBy] FOREIGN KEY([CreatedBy])
REFERENCES JobPortal.[Account] ([Id]);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Job_EducationLevel')
    ALTER TABLE JobPortal.[Job]  ADD  CONSTRAINT [FK_Job_EducationLevel] FOREIGN KEY([EducationLevelId])
REFERENCES JobPortal.[EducationLevel] ([Id]);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Job_EmploymentType')
    ALTER TABLE JobPortal.[Job]  ADD  CONSTRAINT [FK_Job_EmploymentType] FOREIGN KEY([EmploymentTypeId])
REFERENCES JobPortal.[EmploymentType] ([Id]);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Job_ExperienceLevel')
    ALTER TABLE JobPortal.[Job]  ADD  CONSTRAINT [FK_Job_ExperienceLevel] FOREIGN KEY([ExperienceLevelId])
REFERENCES JobPortal.[ExperienceLevel] ([Id]);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Job_UpdatedBy')
    ALTER TABLE JobPortal.[Job]  ADD  CONSTRAINT [FK_Job_UpdatedBy] FOREIGN KEY([UpdatedBy])
REFERENCES JobPortal.[Account] ([Id]);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Job_WorkplaceType')
    ALTER TABLE JobPortal.[Job]  ADD  CONSTRAINT [FK_Job_WorkplaceType] FOREIGN KEY([WorkplaceTypeId])
REFERENCES JobPortal.[WorkplaceType] ([Id]);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_JobAlert_Account')
    ALTER TABLE JobPortal.[JobAlert]  ADD  CONSTRAINT [FK_JobAlert_Account] FOREIGN KEY([AccountId])
REFERENCES JobPortal.[Account] ([Id])
ON DELETE CASCADE;

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_JobAlert_Category')
    ALTER TABLE JobPortal.[JobAlert]  ADD  CONSTRAINT [FK_JobAlert_Category] FOREIGN KEY([CategoryId])
REFERENCES JobPortal.[JobCategory] ([Id]);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_JobAlertEmploymentType_EmploymentType')
    ALTER TABLE JobPortal.[JobAlertEmploymentType]  ADD  CONSTRAINT [FK_JobAlertEmploymentType_EmploymentType] FOREIGN KEY([EmploymentTypeId])
REFERENCES JobPortal.[EmploymentType] ([Id]);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_JobAlertEmploymentType_JobAlert')
    ALTER TABLE JobPortal.[JobAlertEmploymentType]  ADD  CONSTRAINT [FK_JobAlertEmploymentType_JobAlert] FOREIGN KEY([JobAlertId])
REFERENCES JobPortal.[JobAlert] ([Id])
ON DELETE CASCADE;

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_JobAlertSent_Job')
    ALTER TABLE JobPortal.[JobAlertSent]  ADD  CONSTRAINT [FK_JobAlertSent_Job] FOREIGN KEY([JobId])
REFERENCES JobPortal.[Job] ([Id]);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_JobAlertSent_JobAlert')
    ALTER TABLE JobPortal.[JobAlertSent]  ADD  CONSTRAINT [FK_JobAlertSent_JobAlert] FOREIGN KEY([JobAlertId])
REFERENCES JobPortal.[JobAlert] ([Id])
ON DELETE CASCADE;

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_JobAlertWorkplaceType_JobAlert')
    ALTER TABLE JobPortal.[JobAlertWorkplaceType]  ADD  CONSTRAINT [FK_JobAlertWorkplaceType_JobAlert] FOREIGN KEY([JobAlertId])
REFERENCES JobPortal.[JobAlert] ([Id])
ON DELETE CASCADE;

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_JobAlertWorkplaceType_WorkplaceType')
    ALTER TABLE JobPortal.[JobAlertWorkplaceType]  ADD  CONSTRAINT [FK_JobAlertWorkplaceType_WorkplaceType] FOREIGN KEY([WorkplaceTypeId])
REFERENCES JobPortal.[WorkplaceType] ([Id]);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_JobAudience_Job')
    ALTER TABLE JobPortal.[JobAudience]  ADD  CONSTRAINT [FK_JobAudience_Job] FOREIGN KEY([JobId])
REFERENCES JobPortal.[Job] ([Id]);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_JobAudienceGroup_AudienceGroupKind')
    ALTER TABLE JobPortal.[JobAudienceGroup]  ADD  CONSTRAINT [FK_JobAudienceGroup_AudienceGroupKind] FOREIGN KEY([GroupKind])
REFERENCES JobPortal.[AudienceGroupKind] ([Id]);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_JobAudienceGroup_Job')
    ALTER TABLE JobPortal.[JobAudienceGroup]  ADD  CONSTRAINT [FK_JobAudienceGroup_Job] FOREIGN KEY([JobId])
REFERENCES JobPortal.[Job] ([Id]);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_JobAudienceHistory_ChangedBy')
    ALTER TABLE JobPortal.[JobAudienceHistory]  ADD  CONSTRAINT [FK_JobAudienceHistory_ChangedBy] FOREIGN KEY([ChangedBy])
REFERENCES JobPortal.[Account] ([Id]);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_JobAudienceHistory_Job')
    ALTER TABLE JobPortal.[JobAudienceHistory]  ADD  CONSTRAINT [FK_JobAudienceHistory_Job] FOREIGN KEY([JobId])
REFERENCES JobPortal.[Job] ([Id]);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_JobLanguage_Job')
    ALTER TABLE JobPortal.[JobLanguage]  ADD  CONSTRAINT [FK_JobLanguage_Job] FOREIGN KEY([JobId])
REFERENCES JobPortal.[Job] ([Id]);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_JobQuestion_Job')
    ALTER TABLE JobPortal.[JobQuestion]  ADD  CONSTRAINT [FK_JobQuestion_Job] FOREIGN KEY([JobId])
REFERENCES JobPortal.[Job] ([Id]);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_JobQuestionOption_JobQuestion')
    ALTER TABLE JobPortal.[JobQuestionOption]  ADD  CONSTRAINT [FK_JobQuestionOption_JobQuestion] FOREIGN KEY([QuestionId])
REFERENCES JobPortal.[JobQuestion] ([Id]);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_JobRequirement_Job')
    ALTER TABLE JobPortal.[JobRequirement]  ADD  CONSTRAINT [FK_JobRequirement_Job] FOREIGN KEY([JobId])
REFERENCES JobPortal.[Job] ([Id]);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_JobSkill_Job')
    ALTER TABLE JobPortal.[JobSkill]  ADD  CONSTRAINT [FK_JobSkill_Job] FOREIGN KEY([JobId])
REFERENCES JobPortal.[Job] ([Id]);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_JobSkill_Skill')
    ALTER TABLE JobPortal.[JobSkill]  ADD  CONSTRAINT [FK_JobSkill_Skill] FOREIGN KEY([SkillId])
REFERENCES JobPortal.[Skill] ([Id]);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_JobView_Account')
    ALTER TABLE JobPortal.[JobView]  ADD  CONSTRAINT [FK_JobView_Account] FOREIGN KEY([AccountId])
REFERENCES JobPortal.[Account] ([Id])
ON DELETE CASCADE;

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_JobView_Job')
    ALTER TABLE JobPortal.[JobView]  ADD  CONSTRAINT [FK_JobView_Job] FOREIGN KEY([JobId])
REFERENCES JobPortal.[Job] ([Id])
ON DELETE CASCADE;

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Notice_Account')
    ALTER TABLE JobPortal.[Notice]  ADD  CONSTRAINT [FK_Notice_Account] FOREIGN KEY([AccountId])
REFERENCES JobPortal.[Account] ([Id]);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Notice_Application')
    ALTER TABLE JobPortal.[Notice]  ADD  CONSTRAINT [FK_Notice_Application] FOREIGN KEY([ApplicationId])
REFERENCES JobPortal.[Application] ([Id])
ON DELETE CASCADE;

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Notice_Interview')
    ALTER TABLE JobPortal.[Notice]  ADD  CONSTRAINT [FK_Notice_Interview] FOREIGN KEY([InterviewId])
REFERENCES JobPortal.[Interview] ([Id]);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Notice_Job')
    ALTER TABLE JobPortal.[Notice]  ADD  CONSTRAINT [FK_Notice_Job] FOREIGN KEY([JobId])
REFERENCES JobPortal.[Job] ([Id]);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Notice_JobAlert')
    ALTER TABLE JobPortal.[Notice]  ADD  CONSTRAINT [FK_Notice_JobAlert] FOREIGN KEY([JobAlertId])
REFERENCES JobPortal.[JobAlert] ([Id]);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Preference_Account')
    ALTER TABLE JobPortal.[Preference]  ADD  CONSTRAINT [FK_Preference_Account] FOREIGN KEY([AccountId])
REFERENCES JobPortal.[Account] ([Id])
ON DELETE CASCADE;

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_PreferenceEmploymentType_EmploymentType')
    ALTER TABLE JobPortal.[PreferenceEmploymentType]  ADD  CONSTRAINT [FK_PreferenceEmploymentType_EmploymentType] FOREIGN KEY([EmploymentTypeId])
REFERENCES JobPortal.[EmploymentType] ([Id]);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_PreferenceEmploymentType_Preference')
    ALTER TABLE JobPortal.[PreferenceEmploymentType]  ADD  CONSTRAINT [FK_PreferenceEmploymentType_Preference] FOREIGN KEY([AccountId])
REFERENCES JobPortal.[Preference] ([AccountId])
ON DELETE CASCADE;

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_PreferencePlace_Preference')
    ALTER TABLE JobPortal.[PreferencePlace]  ADD  CONSTRAINT [FK_PreferencePlace_Preference] FOREIGN KEY([AccountId])
REFERENCES JobPortal.[Preference] ([AccountId])
ON DELETE CASCADE;

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_PreferenceWorkplaceType_Preference')
    ALTER TABLE JobPortal.[PreferenceWorkplaceType]  ADD  CONSTRAINT [FK_PreferenceWorkplaceType_Preference] FOREIGN KEY([AccountId])
REFERENCES JobPortal.[Preference] ([AccountId])
ON DELETE CASCADE;

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_PreferenceWorkplaceType_WorkplaceType')
    ALTER TABLE JobPortal.[PreferenceWorkplaceType]  ADD  CONSTRAINT [FK_PreferenceWorkplaceType_WorkplaceType] FOREIGN KEY([WorkplaceTypeId])
REFERENCES JobPortal.[WorkplaceType] ([Id]);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Profile_Account')
    ALTER TABLE JobPortal.[Profile]  ADD  CONSTRAINT [FK_Profile_Account] FOREIGN KEY([AccountId])
REFERENCES JobPortal.[Account] ([Id])
ON DELETE CASCADE;

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ProfileBadge_Profile')
    ALTER TABLE JobPortal.[ProfileBadge]  ADD  CONSTRAINT [FK_ProfileBadge_Profile] FOREIGN KEY([AccountId])
REFERENCES JobPortal.[Profile] ([AccountId])
ON DELETE CASCADE;

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ProfileCertification_Profile')
    ALTER TABLE JobPortal.[ProfileCertification]  ADD  CONSTRAINT [FK_ProfileCertification_Profile] FOREIGN KEY([AccountId])
REFERENCES JobPortal.[Profile] ([AccountId])
ON DELETE CASCADE;

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ProfileEducation_EducationLevel')
    ALTER TABLE JobPortal.[ProfileEducation]  ADD  CONSTRAINT [FK_ProfileEducation_EducationLevel] FOREIGN KEY([EducationLevelId])
REFERENCES JobPortal.[EducationLevel] ([Id]);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ProfileEducation_Profile')
    ALTER TABLE JobPortal.[ProfileEducation]  ADD  CONSTRAINT [FK_ProfileEducation_Profile] FOREIGN KEY([AccountId])
REFERENCES JobPortal.[Profile] ([AccountId])
ON DELETE CASCADE;

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ProfileExperience_Profile')
    ALTER TABLE JobPortal.[ProfileExperience]  ADD  CONSTRAINT [FK_ProfileExperience_Profile] FOREIGN KEY([AccountId])
REFERENCES JobPortal.[Profile] ([AccountId])
ON DELETE CASCADE;

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ProfileLanguage_LanguageLevel')
    ALTER TABLE JobPortal.[ProfileLanguage]  ADD  CONSTRAINT [FK_ProfileLanguage_LanguageLevel] FOREIGN KEY([LevelId])
REFERENCES JobPortal.[LanguageLevel] ([Id]);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ProfileLanguage_Profile')
    ALTER TABLE JobPortal.[ProfileLanguage]  ADD  CONSTRAINT [FK_ProfileLanguage_Profile] FOREIGN KEY([AccountId])
REFERENCES JobPortal.[Profile] ([AccountId])
ON DELETE CASCADE;

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ProfileSkill_Profile')
    ALTER TABLE JobPortal.[ProfileSkill]  ADD  CONSTRAINT [FK_ProfileSkill_Profile] FOREIGN KEY([AccountId])
REFERENCES JobPortal.[Profile] ([AccountId])
ON DELETE CASCADE;

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ProfileSkill_Skill')
    ALTER TABLE JobPortal.[ProfileSkill]  ADD  CONSTRAINT [FK_ProfileSkill_Skill] FOREIGN KEY([SkillId])
REFERENCES JobPortal.[Skill] ([Id]);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Resume_Account')
    ALTER TABLE JobPortal.[Resume]  ADD  CONSTRAINT [FK_Resume_Account] FOREIGN KEY([AccountId])
REFERENCES JobPortal.[Account] ([Id])
ON DELETE CASCADE;

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_SavedJob_Account')
    ALTER TABLE JobPortal.[SavedJob]  ADD  CONSTRAINT [FK_SavedJob_Account] FOREIGN KEY([AccountId])
REFERENCES JobPortal.[Account] ([Id])
ON DELETE CASCADE;

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_SavedJob_Job')
    ALTER TABLE JobPortal.[SavedJob]  ADD  CONSTRAINT [FK_SavedJob_Job] FOREIGN KEY([JobId])
REFERENCES JobPortal.[Job] ([Id])
ON DELETE CASCADE;

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_TalentPool_Account')
    ALTER TABLE JobPortal.[TalentPool]  ADD  CONSTRAINT [FK_TalentPool_Account] FOREIGN KEY([AccountId])
REFERENCES JobPortal.[Account] ([Id])
ON DELETE CASCADE;

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_TalentView_Poster')
    ALTER TABLE JobPortal.[TalentView]  ADD  CONSTRAINT [FK_TalentView_Poster] FOREIGN KEY([PosterAccountId])
REFERENCES JobPortal.[Account] ([Id]);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_TalentView_Seeker')
    ALTER TABLE JobPortal.[TalentView]  ADD  CONSTRAINT [FK_TalentView_Seeker] FOREIGN KEY([SeekerAccountId])
REFERENCES JobPortal.[Account] ([Id])
ON DELETE CASCADE;
GO

-- triggers
-- the pool row of an account (name, home places, listed or not), in the transaction of every Account write (751, rebuilt on CFR: the school
-- (OrganizationId) replaces the deanery)
CREATE OR ALTER TRIGGER JobPortal.TR_Account_TalentPool ON JobPortal.Account
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM inserted)
        RETURN;
    IF NOT (UPDATE(FirstName) OR UPDATE(LastName) OR UPDATE(DioceseId) OR UPDATE(ParishId) OR UPDATE(OrganizationId) OR UPDATE(PortalRole) OR UPDATE(IsActive) OR UPDATE(IsAdult))
        RETURN;

    UPDATE p
    SET FirstName = i.FirstName, LastName = i.LastName, DioceseId = i.DioceseId, ParishId = i.ParishId, OrganizationId = i.OrganizationId,
        IsSeekerOk = CAST(CASE WHEN i.PortalRole = 1 AND i.IsActive = 1 AND i.IsAdult = 1 THEN 1 ELSE 0 END AS bit)
    FROM JobPortal.TalentPool AS p
    JOIN inserted AS i ON i.Id = p.AccountId;

    INSERT INTO JobPortal.TalentPool (AccountId, FirstName, LastName, DioceseId, ParishId, OrganizationId, IsSeekerOk, OpenToWork, OpenToWorkSince)
    SELECT i.Id, i.FirstName, i.LastName, i.DioceseId, i.ParishId, i.OrganizationId,
           CAST(CASE WHEN i.PortalRole = 1 AND i.IsActive = 1 AND i.IsAdult = 1 THEN 1 ELSE 0 END AS bit), 0, NULL
    FROM inserted AS i
    WHERE NOT EXISTS (SELECT 1 FROM JobPortal.TalentPool AS p WHERE p.AccountId = i.Id);
    -- (761) a person who is no longer listed: the unread kind-10 notices are stamped so the mail digest skips them (they stay in-app)
    UPDATE n SET MailedAt = SYSUTCDATETIME()
    FROM inserted AS i
    JOIN JobPortal.TalentPool AS p ON p.AccountId = i.Id
    JOIN JobPortal.Notice AS n ON n.AccountId = i.Id
    WHERE NOT (p.IsSeekerOk = 1 AND p.OpenToWork = 1) AND n.Kind = 10 AND n.MailedAt IS NULL AND n.ReadAt IS NULL;
END
GO

-- the Open to Work side of the pool row, in the transaction of every Preference write
CREATE OR ALTER TRIGGER JobPortal.TR_Preference_TalentPool ON JobPortal.Preference
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM inserted) AND NOT EXISTS (SELECT 1 FROM deleted)
        RETURN;

    -- a deleted preference row (no inserted row for the account): Open to Work off
    UPDATE p SET OpenToWork = 0, OpenToWorkSince = NULL
    FROM JobPortal.TalentPool AS p
    JOIN deleted AS d ON d.AccountId = p.AccountId
    WHERE NOT EXISTS (SELECT 1 FROM inserted AS i WHERE i.AccountId = d.AccountId);

    UPDATE p SET OpenToWork = i.OpenToWork, OpenToWorkSince = ISNULL(i.UpdatedAt, i.CreatedAt)
    FROM JobPortal.TalentPool AS p
    JOIN inserted AS i ON i.AccountId = p.AccountId;

    -- a pool row missing for the account (not expected after the fill): taken from the account
    INSERT INTO JobPortal.TalentPool (AccountId, FirstName, LastName, DioceseId, ParishId, OrganizationId, IsSeekerOk, OpenToWork, OpenToWorkSince)
    SELECT a.Id, a.FirstName, a.LastName, a.DioceseId, a.ParishId, a.OrganizationId,
           CAST(CASE WHEN a.PortalRole = 1 AND a.IsActive = 1 AND a.IsAdult = 1 THEN 1 ELSE 0 END AS bit), i.OpenToWork, ISNULL(i.UpdatedAt, i.CreatedAt)
    FROM inserted AS i
    JOIN JobPortal.Account AS a ON a.Id = i.AccountId
    WHERE NOT EXISTS (SELECT 1 FROM JobPortal.TalentPool AS p WHERE p.AccountId = i.AccountId);
    -- (761) a person who is no longer listed: the unread kind-10 notices are stamped so the mail digest skips them (they stay in-app)
    UPDATE n SET MailedAt = SYSUTCDATETIME()
    FROM JobPortal.TalentPool AS p
    JOIN JobPortal.Notice AS n ON n.AccountId = p.AccountId
    WHERE p.AccountId IN (SELECT i.AccountId FROM inserted AS i UNION SELECT d.AccountId FROM deleted AS d)
      AND NOT (p.IsSeekerOk = 1 AND p.OpenToWork = 1) AND n.Kind = 10 AND n.MailedAt IS NULL AND n.ReadAt IS NULL;
END
GO
