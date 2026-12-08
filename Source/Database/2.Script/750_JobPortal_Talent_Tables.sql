-- 750_JobPortal_Talent_Tables.sql
-- Job Portal, phase JP7 Talent Search and invitations (2026-12-07, .claude/phases/JobPortal/phase-7-talent-search/PHASE.md D7-1 to D7-3, D7-6, D7-9 to D7-11,
-- D7-14): the tables, the index on Preference, the widened notice kind and the two functions every JP7 poster read and the invite start from.
--
--   JobPortal.Invitation        one invitation to apply: one Open job of the poster's unit (JobId) and one person (SeekerAccountId), the unit (UnitKind 1 diocese,
--                               2 parish, 3 organization; UnitId; UnitName copied at the invite, as Job.HiringName is), InvitedBy (the poster account), an optional
--                               plain-text Message (1 to 500 characters), Status 1 Pending, 2 Not Interested, 3 Withdrawn (the shown statuses Applied and Closed
--                               are computed at read time, D7-6), SentAt, AnsweredAt (Not Interested), WithdrawnAt and WithdrawnBy (Withdrawn). One invitation
--                               per job and person, ever (UX_Invitation_JobId_SeekerAccountId).
--   JobPortal.InvitationBlock   "Do Not Invite Me Again From This Employer" (D7-11): one row per person and unit (UnitKind, UnitId, UnitName, BlockedAt). The unit
--                               can then no longer find, open or invite the person.
--   JobPortal.TalentView        the record of who opened whose profile (D7-9): one row per poster account and person (FirstViewedAt, LastViewedAt, ViewCount).
--                               Shown to nobody in the app; the 200-a-day cap is counted on it; the profile read deletes the poster's own rows older than 180
--                               days, at most 50 per call.
--   JobPortal.Preference        + IX_Preference_OpenToWork (AccountId) INCLUDE (UpdatedAt, CreatedAt) WHERE OpenToWork = 1: the driving set of a search with
--                               no skill and no place (D7-4).
--   JobPortal.Notice            CK_Notice_Kind widened from 1 to 9 (727) to 1 to 10: kind 10 "invitation to apply" (D7-10, the 727 pattern).
--   JobPortal.fn_TalentAccount()  (inline, D7-1, D7-3) the accounts that may be listed: current (fn_AccountCurrent), a Job Seeker, IsAdult = 1, Open to Work, and
--                               not under 18 by the live parish birth date (source 1: a live Parish.Member row of the user born after @AdultBorn; source 2: the
--                               member row with no birth date or born after @AdultBorn, the 675 rule; source 3 keeps the stored flag). @AdultBorn is the 702 rule
--                               DATEADD(YEAR, -18, CAST(SYSUTCDATETIME() AS date)). Columns: AccountId, FirstName, LastName, DioceseId, DioceseName, VicariateId,
--                               VicariateName, ParishId, ParishName, OrganizationName, OpenToWorkSince (Preference.UpdatedAt, else CreatedAt).
--   JobPortal.fn_TalentReach(@AccountId, @PlaceKind, @PlaceId)  (inline, D7-2) the listed accounts in reach of the poster's unit (fn_PosterUnit of @AccountId,
--                               never the request): a Parish Poster (only while its parish is live) reaches the home diocese of its parish and the Places I Would
--                               Work that overlap that diocese (fn_PlaceOverlap); a Diocese or Organization Poster reaches every live home diocese and every live
--                               Place I Would Work. With a place filter (kind 1 to 3, allowed by fn_AudiencePlaceAllowed for the unit, else no row): the home is
--                               in the place, or a Place I Would Work overlaps it. A person who blocked the unit is never in reach. Columns: those of
--                               fn_TalentAccount and Reach (1 Lives Here: the home matched; 2 Would Work Here: only a Place I Would Work matched).
--
-- Deletes: Invitation, InvitationBlock and TalentView cascade from the person's JobPortal.Account (SeekerAccountId). Invitation.InvitedBy, WithdrawnBy,
-- TalentView.PosterAccountId and Invitation.JobId do NOT cascade (a second cascade path from Account is refused, error 1785, the 718 lesson; a job is only
-- soft-deleted): a clean-up deletes the kind-10 notices, the TalentView rows and the invitations of its posters before their accounts and jobs.
-- Indexes (rule 0.28.7): UX_Invitation_JobId_SeekerAccountId (the one-per-job rule, the invite form's "already invited"), IX_Invitation_SeekerAccountId_SentAt
-- (My Invitations, the per-person counts), IX_Invitation_Unit_SentAt (Sent Invitations, the per-unit count), IX_Invitation_InvitedBy_SentAt (the per-poster
-- count), IX_Invitation_WithdrawnBy (filtered: the foreign key); PK_InvitationBlock (the person's block of a unit), IX_InvitationBlock_Unit (the reach exclusion),
-- IX_InvitationBlock_SeekerAccountId_BlockedAt (Blocked Employers); PK_TalentView (the pair), IX_TalentView_PosterAccountId_LastViewedAt (the cap and the
-- clean-up), IX_TalentView_SeekerAccountId (the cascade).
-- Plans: db-plan-751-talent-search.sql and db-plan-752-invitation.sql (Source/Tests/Database/JobPortal/phase-7-talent-search/).
-- Depends on: 675 (fn_AccountCurrent), 691 (fn_PosterUnit, Job), 697 (fn_AudiencePlaceAllowed), 703 (Preference, PreferencePlace), 706 (fn_PlaceOverlap), 718 and
-- 727 (Notice). Check: db-test-750-talent-reach.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF OBJECT_ID(N'JobPortal.Invitation', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.Invitation
    (
        Id              int           IDENTITY (1, 1) NOT NULL,
        JobId           int           NOT NULL,
        SeekerAccountId int           NOT NULL,
        UnitKind        tinyint       NOT NULL,
        UnitId          int           NOT NULL,
        UnitName        nvarchar(250) NOT NULL,
        InvitedBy       int           NOT NULL,
        Message         nvarchar(500) NULL,
        Status          tinyint       NOT NULL,
        SentAt          datetime2     NOT NULL,
        AnsweredAt      datetime2     NULL,
        WithdrawnAt     datetime2     NULL,
        WithdrawnBy     int           NULL,
        CONSTRAINT PK_Invitation PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Invitation_Job FOREIGN KEY (JobId) REFERENCES JobPortal.Job (Id),
        CONSTRAINT FK_Invitation_Seeker FOREIGN KEY (SeekerAccountId) REFERENCES JobPortal.Account (Id) ON DELETE CASCADE,
        CONSTRAINT FK_Invitation_InvitedBy FOREIGN KEY (InvitedBy) REFERENCES JobPortal.Account (Id),
        CONSTRAINT FK_Invitation_WithdrawnBy FOREIGN KEY (WithdrawnBy) REFERENCES JobPortal.Account (Id),
        CONSTRAINT CK_Invitation_UnitKind CHECK (UnitKind BETWEEN 1 AND 3),
        CONSTRAINT CK_Invitation_Message CHECK (Message IS NULL OR LEN(Message) BETWEEN 1 AND 500),
        CONSTRAINT CK_Invitation_Status CHECK (Status BETWEEN 1 AND 3),
        CONSTRAINT CK_Invitation_StatusTimes CHECK ((Status = 1 AND AnsweredAt IS NULL AND WithdrawnAt IS NULL AND WithdrawnBy IS NULL)
                                                 OR (Status = 2 AND AnsweredAt IS NOT NULL AND WithdrawnAt IS NULL AND WithdrawnBy IS NULL)
                                                 OR (Status = 3 AND AnsweredAt IS NULL AND WithdrawnAt IS NOT NULL AND WithdrawnBy IS NOT NULL))
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.Invitation') AND name = N'UX_Invitation_JobId_SeekerAccountId')
    CREATE UNIQUE INDEX UX_Invitation_JobId_SeekerAccountId ON JobPortal.Invitation (JobId, SeekerAccountId) INCLUDE (Status);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.Invitation') AND name = N'IX_Invitation_SeekerAccountId_SentAt')
    CREATE INDEX IX_Invitation_SeekerAccountId_SentAt ON JobPortal.Invitation (SeekerAccountId, SentAt DESC, Id DESC) INCLUDE (JobId, Status, UnitKind, UnitId);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.Invitation') AND name = N'IX_Invitation_Unit_SentAt')
    CREATE INDEX IX_Invitation_Unit_SentAt ON JobPortal.Invitation (UnitKind, UnitId, SentAt DESC, Id DESC) INCLUDE (JobId, SeekerAccountId, Status, InvitedBy);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.Invitation') AND name = N'IX_Invitation_InvitedBy_SentAt')
    CREATE INDEX IX_Invitation_InvitedBy_SentAt ON JobPortal.Invitation (InvitedBy, SentAt);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.Invitation') AND name = N'IX_Invitation_WithdrawnBy')
    CREATE INDEX IX_Invitation_WithdrawnBy ON JobPortal.Invitation (WithdrawnBy) WHERE WithdrawnBy IS NOT NULL;
GO

IF OBJECT_ID(N'JobPortal.InvitationBlock', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.InvitationBlock
    (
        SeekerAccountId int           NOT NULL,
        UnitKind        tinyint       NOT NULL,
        UnitId          int           NOT NULL,
        UnitName        nvarchar(250) NOT NULL,
        BlockedAt       datetime2     NOT NULL,
        CONSTRAINT PK_InvitationBlock PRIMARY KEY CLUSTERED (SeekerAccountId, UnitKind, UnitId),
        CONSTRAINT FK_InvitationBlock_Seeker FOREIGN KEY (SeekerAccountId) REFERENCES JobPortal.Account (Id) ON DELETE CASCADE,
        CONSTRAINT CK_InvitationBlock_UnitKind CHECK (UnitKind BETWEEN 1 AND 3)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.InvitationBlock') AND name = N'IX_InvitationBlock_Unit')
    CREATE INDEX IX_InvitationBlock_Unit ON JobPortal.InvitationBlock (UnitKind, UnitId) INCLUDE (SeekerAccountId);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.InvitationBlock') AND name = N'IX_InvitationBlock_SeekerAccountId_BlockedAt')
    CREATE INDEX IX_InvitationBlock_SeekerAccountId_BlockedAt ON JobPortal.InvitationBlock (SeekerAccountId, BlockedAt DESC, UnitKind, UnitId);
GO

IF OBJECT_ID(N'JobPortal.TalentView', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.TalentView
    (
        PosterAccountId int       NOT NULL,
        SeekerAccountId int       NOT NULL,
        FirstViewedAt   datetime2 NOT NULL,
        LastViewedAt    datetime2 NOT NULL,
        ViewCount       int       NOT NULL,
        CONSTRAINT PK_TalentView PRIMARY KEY CLUSTERED (PosterAccountId, SeekerAccountId),
        CONSTRAINT FK_TalentView_Poster FOREIGN KEY (PosterAccountId) REFERENCES JobPortal.Account (Id),
        CONSTRAINT FK_TalentView_Seeker FOREIGN KEY (SeekerAccountId) REFERENCES JobPortal.Account (Id) ON DELETE CASCADE,
        CONSTRAINT CK_TalentView_ViewCount CHECK (ViewCount >= 1)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.TalentView') AND name = N'IX_TalentView_PosterAccountId_LastViewedAt')
    CREATE INDEX IX_TalentView_PosterAccountId_LastViewedAt ON JobPortal.TalentView (PosterAccountId, LastViewedAt);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.TalentView') AND name = N'IX_TalentView_SeekerAccountId')
    CREATE INDEX IX_TalentView_SeekerAccountId ON JobPortal.TalentView (SeekerAccountId);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.Preference') AND name = N'IX_Preference_OpenToWork')
    CREATE INDEX IX_Preference_OpenToWork ON JobPortal.Preference (AccountId) INCLUDE (UpdatedAt, CreatedAt) WHERE OpenToWork = 1;
GO

-- kind 10 "invitation to apply": the check is widened from 1 to 9 (727) to 1 to 10
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Notice_Kind' AND parent_object_id = OBJECT_ID(N'JobPortal.Notice') AND definition NOT LIKE N'%(10)%')
    ALTER TABLE JobPortal.Notice DROP CONSTRAINT CK_Notice_Kind;
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Notice_Kind' AND parent_object_id = OBJECT_ID(N'JobPortal.Notice'))
    ALTER TABLE JobPortal.Notice ADD CONSTRAINT CK_Notice_Kind CHECK (Kind BETWEEN 1 AND 10);
GO

-- the accounts that may be listed in Talent Search (D7-1), with the live minor check (D7-3)
CREATE OR ALTER FUNCTION JobPortal.fn_TalentAccount()
RETURNS TABLE
AS
RETURN
(
    SELECT a.AccountId, a.FirstName, a.LastName, a.DioceseId, a.DioceseName, a.VicariateId, a.VicariateName, a.ParishId, a.ParishName, a.OrganizationName,
           ISNULL(pr.UpdatedAt, pr.CreatedAt) AS OpenToWorkSince
    FROM JobPortal.fn_AccountCurrent() AS a
    JOIN JobPortal.Preference AS pr ON pr.AccountId = a.AccountId AND pr.OpenToWork = 1
    JOIN JobPortal.Account AS s ON s.Id = a.AccountId                -- the source id (fn_AccountCurrent does not return it)
    WHERE a.PortalRole = 1
      AND a.IsAdult = 1
      -- source 1: the parish record of the user says under 18 now
      AND NOT EXISTS (SELECT 1 FROM Parish.Member AS m
                      WHERE s.SourceKind = 1 AND m.UserId = s.SourceId AND m.IsDeleted = 0
                        AND m.DateOfBirth > DATEADD(YEAR, -18, CAST(SYSUTCDATETIME() AS date)))
      -- source 2: the parishioner has no birth date or is under 18 now (unknown = not adult, the 675 rule)
      AND NOT EXISTS (SELECT 1 FROM Parish.Member AS m
                      WHERE s.SourceKind = 2 AND m.Id = s.SourceId
                        AND (m.DateOfBirth IS NULL OR m.DateOfBirth > DATEADD(YEAR, -18, CAST(SYSUTCDATETIME() AS date))))
);
GO

-- the listed accounts in reach of the poster's unit (D7-2): the reverse of the audience rule
CREATE OR ALTER FUNCTION JobPortal.fn_TalentReach(@AccountId int, @PlaceKind tinyint, @PlaceId int)
RETURNS TABLE
AS
RETURN
(
    WITH U AS
    (
        -- the unit, and the place the reach overlaps: the filter, else the diocese of a Parish Poster's parish, else none (a Diocese or Organization Poster)
        SELECT u.UnitKind, u.UnitId,
               CAST(COALESCE(@PlaceKind, CASE WHEN u.UnitKind = 2 THEN 1 END) AS tinyint) AS OKind,
               COALESCE(@PlaceId, CASE WHEN u.UnitKind = 2 THEN own.DioceseId END) AS OId
        FROM JobPortal.fn_PosterUnit(@AccountId) AS u
        LEFT JOIN dbo.Parish AS own ON u.UnitKind = 2 AND own.Id = u.UnitId AND own.IsDeleted = 0
        WHERE (u.UnitKind IN (1, 3) OR own.Id IS NOT NULL)
          AND (@PlaceKind IS NULL
               OR (@PlaceKind IN (1, 2, 3) AND @PlaceId IS NOT NULL
                   AND EXISTS (SELECT 1 FROM JobPortal.fn_AudiencePlaceAllowed(u.UnitKind, u.UnitId, @PlaceKind, @PlaceId))))
    )
    SELECT t.AccountId, t.FirstName, t.LastName, t.DioceseId, t.DioceseName, t.VicariateId, t.VicariateName, t.ParishId, t.ParishName, t.OrganizationName,
           t.OpenToWorkSince, CAST(CASE WHEN h.Home = 1 THEN 1 ELSE 2 END AS tinyint) AS Reach
    FROM U
    CROSS JOIN JobPortal.fn_TalentAccount() AS t
    CROSS APPLY (SELECT CAST(CASE WHEN (U.OKind IS NULL AND EXISTS (SELECT 1 FROM dbo.Diocese AS d WHERE d.Id = t.DioceseId AND d.IsDeleted = 0))
                                    OR (U.OKind = 1 AND t.DioceseId = U.OId)
                                    OR (U.OKind = 2 AND t.VicariateId = U.OId)
                                    OR (U.OKind = 3 AND t.ParishId = U.OId) THEN 1 ELSE 0 END AS bit) AS Home) AS h
    WHERE (h.Home = 1
           -- a Diocese or Organization Poster with no filter: any live Place I Would Work
           OR (U.OKind IS NULL AND EXISTS (SELECT 1 FROM JobPortal.PreferencePlace AS pp
                                           CROSS APPLY JobPortal.fn_AudiencePlaceAllowed(1, 0, pp.PlaceKind, pp.PlaceId) AS ok
                                           WHERE pp.AccountId = t.AccountId))
           -- otherwise a Place I Would Work that overlaps the place (the same place, or one contains the other)
           OR (U.OKind IS NOT NULL AND EXISTS (SELECT 1 FROM JobPortal.fn_PlaceOverlap(U.OKind, U.OId) AS o
                                               JOIN JobPortal.PreferencePlace AS pp ON pp.AccountId = t.AccountId AND pp.PlaceKind = o.PlaceKind AND pp.PlaceId = o.PlaceId)))
      AND NOT EXISTS (SELECT 1 FROM JobPortal.InvitationBlock AS b WHERE b.SeekerAccountId = t.AccountId AND b.UnitKind = U.UnitKind AND b.UnitId = U.UnitId)
);
GO
