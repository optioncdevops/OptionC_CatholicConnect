-- 770_JobPortal_AudienceGroup_Tables.sql
-- Job Portal, phase JP8 groups, the "Who" of a job's audience (2026-12-07, .claude/phases/JobPortal/phase-8-groups/PHASE.md D8-0 to D8-5, D8-10).
-- Groups only ever narrow who sees a job (D8-1): a job without group rows is seen exactly as before; this script adds the tables and the two group functions and
-- does NOT change JobPortal.fn_VisibleJob (that is 772, applied back to back with the set-based copy of the rule in 773).
--
--   JobPortal.AudienceGroupKind   the group kinds as data (seed, fixed ids; names may change, ids never): Id, Name (Title Case, shown), Source (1 a role of
--                            dbo.UserDetails.PrimaryRoleId, 2 a Diocese.Ministry ministry body, 3 a dbo.Congregation), IsActive (an inactive kind is offered to
--                            nobody and refused on save and publish, yet still narrows a job that holds it: never wider), SortOrder.
--                            UX_AudienceGroupKind_Name; UX_AudienceGroupKind_Source (Source) WHERE Source IN (2, 3): one kind per membership source.
--   JobPortal.AudienceGroupRole   the roles (dbo.Role, 004) of each role kind: PK (GroupKindId, RoleId); UX_AudienceGroupRole_RoleId (RoleId) INCLUDE (GroupKindId):
--                            a role sits in one kind only (enforced by the index, stronger than the design's "checked by the seed"; JP8 LOG).
--   JobPortal.JobAudienceGroup    the groups of a job: JobId -> Job (no cascade, as JobAudience: a clean-up deletes the group rows before the job), GroupKind ->
--                            AudienceGroupKind, GroupId (0 for a role kind, else Diocese.Ministry.Id or dbo.Congregation.Id; no foreign key, it names one of two
--                            tables, as JobAudience.PlaceId). PK (JobId, GroupKind, GroupId), CK_JobAudienceGroup_GroupId (GroupId >= 0),
--                            IX_JobAudienceGroup_Group (GroupKind, GroupId) INCLUDE (JobId) (the member seek of fn_VisibleJob and the alert run).
--   JobPortal.JobAudienceHistory  gains OldGroups, NewGroups nvarchar(max) NULL (JSON text sorted by GroupKind, GroupId; NULL on the rows written before JP8).
--   Seed (D8-2; owner to confirm with D8-0): 1 Clergy (roles 4 Bishop, 5 Vicar General, 6 Pastor, 11 Associate Pastor, 12 Assistant Pastor), 2 Religious (8
--                            Religious Men, 9 Religious Women), 3 Staff (7 Staff), 4 Ministry Body (source 2), 5 Congregation (source 3). Not seeded: 35 Seminarian,
--                            the custom diocese roles, parish ministries, clergy assignments, institution staff (each a seed row, or a seed row and a branch, later).
--   JobPortal.fn_AccountGroup(@AccountId)   (inline, D8-3) the groups the account belongs to NOW: (GroupKind, GroupId). Only a current (fn_AccountCurrent, 675)
--                            source-kind-1 account (a sign-in user of dbo.UserDetails) belongs to any group; source 2 and 3 belong to none (narrower, never
--                            wider). Role kinds (GroupId 0): the account's SourceRoleId (fn_AccountCurrent keeps it equal to the live PrimaryRoleId) in
--                            AudienceGroupRole. Ministry bodies: the 704 badge-4 rule (Diocese.MinistryMember of the user not deleted, Status 1, DateFrom today or
--                            earlier, DateTo empty or today or later; Diocese.Ministry not deleted and active). Congregations: the 704 badge-5 rule
--                            (dbo.CongregationMember of the user or of the user's dbo.ReligiousPerson, not deleted, MemberStatus 1 to 5; CongregationPresence not
--                            deleted and Status 1; Congregation not deleted and active). It does not look at AudienceGroupKind.IsActive (an inactive kind still
--                            narrows) nor at ProfileBadge.IsShown (visibility is the server's business, never shown to a poster). "Today" is the UTC date (704).
--   JobPortal.fn_AudienceGroupAllowed(@UnitKind, @UnitId, @GroupKind, @GroupId)   (inline, NULL-safe, D8-4) one row when the poster unit may choose the group now:
--                            the kind exists and is active, and the poster may target Everyone (fn_AudiencePlaceAllowed(.., 0, 0): any poster unit, a Parish
--                            Poster only while its parish is live); a role kind with GroupId 0; a ministry body that is live and active in a diocese the poster
--                            may target (fn_AudiencePlaceAllowed(.., 1, DioceseId)); a congregation live and active with an active presence (not deleted, Status
--                            1) in such a diocese. Used by usp_JobAudience_Manage 2 and 4 and usp_Job_Manage 6, 8, 9 (771).
-- Indexes relied on: PK_Account, UX_AudienceGroupRole_RoleId, IX_MinistryMember_UserId, PK_Ministry, IX_CongregationMember_UserId,
-- IX_CongregationMember_ReligiousPersonId, UX_ReligiousPerson_UserId, PK_CongregationPresence, PK_Congregation, IX_CongregationPresence_CongregationId.
-- Depends on: 004 (dbo.Role), 072, 089, 460, 471, 675 (fn_AccountCurrent), 691 (Job), 696 (JobAudienceHistory), 697 (fn_AudiencePlaceAllowed).
-- Never re-run an older script that defines the visibility rule after the JP8 scripts (PHASES.md "Rules in force"; list in 772).
-- Check: Source/Tests/Database/JobPortal/phase-8-groups/ (db-test-770-groups.sql G-F, G-M, G-S). Safe to run more than once. Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF OBJECT_ID(N'JobPortal.AudienceGroupKind', N'U') IS NULL
    CREATE TABLE JobPortal.AudienceGroupKind
    (
        Id        tinyint      NOT NULL CONSTRAINT PK_AudienceGroupKind PRIMARY KEY,
        Name      nvarchar(50) NOT NULL,
        Source    tinyint      NOT NULL CONSTRAINT CK_AudienceGroupKind_Source CHECK (Source BETWEEN 1 AND 3),
        IsActive  bit          NOT NULL CONSTRAINT DF_AudienceGroupKind_IsActive DEFAULT (1),
        SortOrder tinyint      NOT NULL
    );
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_AudienceGroupKind_Name' AND object_id = OBJECT_ID(N'JobPortal.AudienceGroupKind'))
    CREATE UNIQUE INDEX UX_AudienceGroupKind_Name ON JobPortal.AudienceGroupKind (Name);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_AudienceGroupKind_Source' AND object_id = OBJECT_ID(N'JobPortal.AudienceGroupKind'))
    CREATE UNIQUE INDEX UX_AudienceGroupKind_Source ON JobPortal.AudienceGroupKind (Source) WHERE Source IN (2, 3);
GO

IF OBJECT_ID(N'JobPortal.AudienceGroupRole', N'U') IS NULL
    CREATE TABLE JobPortal.AudienceGroupRole
    (
        GroupKindId tinyint NOT NULL CONSTRAINT FK_AudienceGroupRole_AudienceGroupKind REFERENCES JobPortal.AudienceGroupKind (Id),
        RoleId      int     NOT NULL CONSTRAINT FK_AudienceGroupRole_Role REFERENCES dbo.Role (Id),
        CONSTRAINT PK_AudienceGroupRole PRIMARY KEY (GroupKindId, RoleId)
    );
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_AudienceGroupRole_RoleId' AND object_id = OBJECT_ID(N'JobPortal.AudienceGroupRole'))
    CREATE UNIQUE INDEX UX_AudienceGroupRole_RoleId ON JobPortal.AudienceGroupRole (RoleId) INCLUDE (GroupKindId);
GO

IF OBJECT_ID(N'JobPortal.JobAudienceGroup', N'U') IS NULL
    CREATE TABLE JobPortal.JobAudienceGroup
    (
        JobId     int     NOT NULL CONSTRAINT FK_JobAudienceGroup_Job REFERENCES JobPortal.Job (Id),
        GroupKind tinyint NOT NULL CONSTRAINT FK_JobAudienceGroup_AudienceGroupKind REFERENCES JobPortal.AudienceGroupKind (Id),
        GroupId   int     NOT NULL CONSTRAINT CK_JobAudienceGroup_GroupId CHECK (GroupId >= 0),
        CONSTRAINT PK_JobAudienceGroup PRIMARY KEY (JobId, GroupKind, GroupId)
    );
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_JobAudienceGroup_Group' AND object_id = OBJECT_ID(N'JobPortal.JobAudienceGroup'))
    CREATE INDEX IX_JobAudienceGroup_Group ON JobPortal.JobAudienceGroup (GroupKind, GroupId) INCLUDE (JobId);
GO

IF COL_LENGTH(N'JobPortal.JobAudienceHistory', N'OldGroups') IS NULL
    ALTER TABLE JobPortal.JobAudienceHistory ADD OldGroups nvarchar(max) NULL, NewGroups nvarchar(max) NULL;
GO

-- the kinds (fixed ids; a re-run keeps the ids and puts back the listed name, source and order; IsActive is set only on insert, so a kind switched off by a
-- later script stays off)
MERGE JobPortal.AudienceGroupKind AS t
USING (VALUES (CAST(1 AS tinyint), N'Clergy', CAST(1 AS tinyint), CAST(1 AS tinyint)),
              (CAST(2 AS tinyint), N'Religious', CAST(1 AS tinyint), CAST(2 AS tinyint)),
              (CAST(3 AS tinyint), N'Staff', CAST(1 AS tinyint), CAST(3 AS tinyint)),
              (CAST(4 AS tinyint), N'Ministry Body', CAST(2 AS tinyint), CAST(4 AS tinyint)),
              (CAST(5 AS tinyint), N'Congregation', CAST(3 AS tinyint), CAST(5 AS tinyint))) AS s (Id, Name, Source, SortOrder)
ON t.Id = s.Id
WHEN MATCHED AND (t.Name <> s.Name COLLATE Latin1_General_BIN2 OR t.Source <> s.Source OR t.SortOrder <> s.SortOrder)
    THEN UPDATE SET Name = s.Name, Source = s.Source, SortOrder = s.SortOrder
WHEN NOT MATCHED BY TARGET THEN INSERT (Id, Name, Source, IsActive, SortOrder) VALUES (s.Id, s.Name, s.Source, 1, s.SortOrder);
GO

-- the roles of the role kinds, matched on the role (a role moved to another kind is updated in place; a role no longer listed is removed)
MERGE JobPortal.AudienceGroupRole AS t
USING (VALUES (CAST(1 AS tinyint), 4), (CAST(1 AS tinyint), 5), (CAST(1 AS tinyint), 6), (CAST(1 AS tinyint), 11), (CAST(1 AS tinyint), 12),
              (CAST(2 AS tinyint), 8), (CAST(2 AS tinyint), 9),
              (CAST(3 AS tinyint), 7)) AS s (GroupKindId, RoleId)
ON t.RoleId = s.RoleId
WHEN MATCHED AND t.GroupKindId <> s.GroupKindId THEN UPDATE SET GroupKindId = s.GroupKindId
WHEN NOT MATCHED BY TARGET THEN INSERT (GroupKindId, RoleId) VALUES (s.GroupKindId, s.RoleId)
WHEN NOT MATCHED BY SOURCE THEN DELETE;
GO

-- the groups an account belongs to now (D8-3): every caller of the visibility rule uses this function; nothing else decides "in a group"
CREATE OR ALTER FUNCTION JobPortal.fn_AccountGroup(@AccountId int)
RETURNS TABLE
AS
RETURN
(
    WITH Me AS        -- a current sign-in user (source 1) only
    (
        SELECT a.AccountId, s.SourceId AS UserId, a.SourceRoleId, CAST(SYSUTCDATETIME() AS date) AS Today
        FROM JobPortal.fn_AccountCurrent() AS a
        JOIN JobPortal.Account AS s ON s.Id = a.AccountId        -- the source id (fn_AccountCurrent does not return it)
        WHERE a.AccountId = @AccountId AND a.SourceKind = 1
    )
    -- the role kinds: the live primary role (fn_AccountCurrent keeps SourceRoleId equal to it) in AudienceGroupRole
    SELECT r.GroupKindId AS GroupKind, 0 AS GroupId
    FROM Me
    JOIN JobPortal.AudienceGroupRole AS r ON r.RoleId = Me.SourceRoleId
    UNION ALL
    -- ministry bodies: the 704 badge-4 rule
    SELECT k.Id, mi.Id
    FROM Me
    JOIN Diocese.MinistryMember AS mm ON mm.UserId = Me.UserId AND mm.IsDeleted = 0 AND mm.Status = 1 AND mm.DateFrom <= Me.Today
                                         AND (mm.DateTo IS NULL OR mm.DateTo >= Me.Today)
    JOIN Diocese.Ministry AS mi ON mi.Id = mm.MinistryId AND mi.IsDeleted = 0 AND mi.IsActive = 1
    JOIN JobPortal.AudienceGroupKind AS k ON k.Source = 2
    GROUP BY k.Id, mi.Id
    UNION ALL
    -- congregations: the 704 badge-5 rule (the user's own membership, or its religious person's)
    SELECT k.Id, c.Id
    FROM (SELECT cm.PresenceId FROM Me JOIN dbo.CongregationMember AS cm ON cm.UserId = Me.UserId WHERE cm.IsDeleted = 0 AND cm.MemberStatus BETWEEN 1 AND 5
          UNION ALL
          SELECT cm.PresenceId FROM Me JOIN dbo.ReligiousPerson AS rp ON rp.UserId = Me.UserId AND rp.IsDeleted = 0
          JOIN dbo.CongregationMember AS cm ON cm.ReligiousPersonId = rp.Id WHERE cm.IsDeleted = 0 AND cm.MemberStatus BETWEEN 1 AND 5) AS m
    JOIN dbo.CongregationPresence AS cp ON cp.Id = m.PresenceId AND cp.IsDeleted = 0 AND cp.Status = 1
    JOIN dbo.Congregation AS c ON c.Id = cp.CongregationId AND c.IsDeleted = 0 AND c.IsActive = 1
    JOIN JobPortal.AudienceGroupKind AS k ON k.Source = 3
    GROUP BY k.Id, c.Id
);
GO

-- a group this poster unit may choose for an audience, now: one row when allowed (the single rule of save, publish, reopen and duplicate, D8-4)
CREATE OR ALTER FUNCTION JobPortal.fn_AudienceGroupAllowed(@UnitKind tinyint, @UnitId int, @GroupKind tinyint, @GroupId int)
RETURNS TABLE
AS
RETURN
(
    SELECT CAST(1 AS bit) AS IsAllowed
    FROM JobPortal.AudienceGroupKind AS k
    WHERE k.Id = @GroupKind AND k.IsActive = 1
      AND EXISTS (SELECT 1 FROM JobPortal.fn_AudiencePlaceAllowed(@UnitKind, @UnitId, 0, 0))        -- a poster unit (a Parish Poster only while its parish is live)
      AND (   (k.Source = 1 AND @GroupId = 0)
           OR (k.Source = 2 AND EXISTS (SELECT 1
                                        FROM Diocese.Ministry AS mi
                                        CROSS APPLY JobPortal.fn_AudiencePlaceAllowed(@UnitKind, @UnitId, 1, mi.DioceseId) AS pa
                                        WHERE mi.Id = @GroupId AND mi.IsDeleted = 0 AND mi.IsActive = 1))
           OR (k.Source = 3 AND EXISTS (SELECT 1
                                        FROM dbo.Congregation AS c
                                        JOIN dbo.CongregationPresence AS cp ON cp.CongregationId = c.Id AND cp.IsDeleted = 0 AND cp.Status = 1
                                        CROSS APPLY JobPortal.fn_AudiencePlaceAllowed(@UnitKind, @UnitId, 1, cp.DioceseId) AS pa
                                        WHERE c.Id = @GroupId AND c.IsDeleted = 0 AND c.IsActive = 1)))
);
GO
