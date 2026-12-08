-- Database test of scripts 770 and 771 (Job Portal phase JP8 groups): the group seed, the allowed rule and the save, publish, reopen and duplicate of groups.
-- Cases of .claude/phases/JobPortal/phase-8-groups/TEST.md:
--   G-S   the seed: the five kinds and the eight roles as listed, a role in one kind only (UX_AudienceGroupRole_RoleId unique on RoleId), the filtered
--         UX_AudienceGroupKind_Source; an inactive kind is refused on save and publish (and still narrows: db-test-772 V8).
--   G-F   fn_AudienceGroupAllowed: Diocese, Parish and Organization Poster x role kind, a role kind with an id, live / other-diocese / inactive / deleted
--         ministry bodies, present / other-diocese / inactive / withdrawn congregations, an unknown kind; then an inactive kind; then the Parish Poster's
--         parish deleted.
--   G-A1  usp_JobAudience_Manage 2: 0 to 20 groups, a 21st, a repeated pair, bad JSON, not an array, an empty object, over 4,000 characters, a missing list
--         (-6); a group not allowed per D8-4 per poster kind (-11); the stored set unchanged by every refusal; an empty list removes the limit.
--   G-A2  JobAudienceHistory: a change of groups of an Open job writes one row with old and new groups; the same set again none; a Draft none.
--   G-A3  usp_Job_Manage 6 and 8: -11 when a stored group no longer passes (a ministry made inactive; a congregation's presence withdrawn), 1 again when live.
--   G-A4  usp_Job_Manage 9 (778): Duplicate copies EVERY group of the source unchanged; the copy's publish refuses a group that no longer passes (-11).
--   G-A6  usp_JobAudience_Manage 2 (778): a version that is not the job's current one is refused (-12) and nothing changes; a missing version -6;
--         the current version saves.
--   G-X   unknown ActionId THROW 50001 in both re-created procedures (last: a THROW dooms the transaction).
-- G-A5 (the get) and G-P (the group picker) answer several result sets of different shapes, which INSERT ... EXEC cannot read: they are checked end to end
-- (e2e-phase8.ps1 E8-01, E8-02) and timed in db-plan-770-groups.sql.
-- Fictional rows only (e-mails at example.invalid, ministries and congregations named "JP8 ..."), inside one transaction that is rolled back.
-- Run: sqlcmd -C -I -b -i db-test-771-audience-groups.sql against optionccom_parish.

SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @Pass int = 0, @Fail int = 0, @Case nvarchar(1000), @Got nvarchar(4000), @Ok bit, @Groups nvarchar(max), @Places nvarchar(max) = N'[{"PlaceKind":0,"PlaceId":0}]';
DECLARE @R TABLE (Seq int IDENTITY(1, 1) PRIMARY KEY, Result int);
DECLARE @V bigint;        -- (778) the version GetJobAudience reads, sent back with every save
DECLARE @Dup TABLE (Result int, CoverFileName nvarchar(100), DescriptionFileName nvarchar(100), DescriptionFileTitle nvarchar(150));
DECLARE @Today date = CAST(SYSUTCDATETIME() AS date), @Closing date = DATEADD(DAY, 30, CAST(SYSUTCDATETIME() AS date));
DECLARE @Category int = (SELECT TOP (1) Id FROM dbo.InstitutionRoleCategory WHERE IsActive = 1 ORDER BY Id);
DECLARE @P1 int, @D1 int, @P2 int, @D2 int;
SELECT TOP (1) @P1 = p.Id, @D1 = p.DioceseId FROM dbo.Parish AS p JOIN dbo.Diocese AS d ON d.Id = p.DioceseId AND d.IsDeleted = 0
WHERE p.IsDeleted = 0 AND p.MainParishId IS NULL ORDER BY p.Id;
SELECT TOP (1) @P2 = p.Id, @D2 = p.DioceseId FROM dbo.Parish AS p JOIN dbo.Diocese AS d ON d.Id = p.DioceseId AND d.IsDeleted = 0
WHERE p.IsDeleted = 0 AND p.MainParishId IS NULL AND p.DioceseId <> @D1 ORDER BY p.Id;

-- G-S the seed
SET @Case = N'G-S seed: kinds 1 Clergy/1, 2 Religious/1, 3 Staff/1, 4 Ministry Body/2, 5 Congregation/3 active in order; roles 1:4,5,6,11,12 2:8,9 3:7; RoleId unique; Source unique for 2, 3';
SET @Got = CONCAT((SELECT STRING_AGG(CONCAT(Id, N' ', Name, N'/', Source, N'/', CAST(IsActive AS int), N'/', SortOrder), N', ') WITHIN GROUP (ORDER BY Id) FROM JobPortal.AudienceGroupKind), N' | ',
                  (SELECT STRING_AGG(CONCAT(GroupKindId, N':', RoleId), N',') WITHIN GROUP (ORDER BY GroupKindId, RoleId) FROM JobPortal.AudienceGroupRole), N' | ',
                  (SELECT COUNT(1) FROM sys.indexes WHERE name = N'UX_AudienceGroupRole_RoleId' AND is_unique = 1), (SELECT COUNT(1) FROM sys.indexes WHERE name = N'UX_AudienceGroupKind_Source' AND is_unique = 1 AND has_filter = 1));
SET @Ok = CASE WHEN @Got = N'1 Clergy/1/1/1, 2 Religious/1/1/2, 3 Staff/1/1/3, 4 Ministry Body/2/1/4, 5 Congregation/3/1/5 | 1:4,1:5,1:6,1:11,1:12,2:8,2:9,3:7 | 11' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + @Got; END
SET XACT_ABORT OFF;        -- the duplicate-key error then ends the statement only, so the transaction goes on
BEGIN TRY        -- a role in a second kind is refused by the index
    INSERT INTO JobPortal.AudienceGroupRole (GroupKindId, RoleId) VALUES (2, 6);
    SET @Got = N'inserted';
END TRY
BEGIN CATCH
    SET @Got = CONCAT(N'refused ', ERROR_NUMBER());
END CATCH
SET XACT_ABORT ON;
SET @Case = N'G-S a role in a second kind is refused (2601)';
IF @Got = N'refused 2601' BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + @Got; END

-- posters: a Diocese Poster of D1, a Parish Poster of P1, an Organization Poster
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId)
VALUES (@D1, NULL, N'jp8-a-diocese@example.invalid', 0x00, N'JP8', N'Diocese', 1), (@D1, @P1, N'jp8-a-parish@example.invalid', 0x00, N'JP8', N'Parish', 1);
INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, DioceseId, VicariateId, ParishId, IsAdult, IsActive, LastSignInAt)
SELECT u.Email, 1, u.Id, u.FirstName, u.LastName, 1, CASE WHEN u.ParishId IS NULL THEN 2 ELSE 3 END, u.DioceseId, p.VicariateId, u.ParishId, 1, 1, SYSUTCDATETIME()
FROM dbo.UserDetails AS u LEFT JOIN dbo.Parish AS p ON p.Id = u.ParishId WHERE u.Email LIKE N'jp8-a-%@example.invalid';
INSERT INTO JobPortal.Account (Email, SourceKind, SourceId, FirstName, LastName, SourceRoleId, PortalRole, OrganizationId, OrganizationName, IsAdult, IsActive, LastSignInAt)
VALUES (N'jp8-a-org@example.invalid', 3, 998901, N'JP8', N'Org', 2, 4, 998901, N'JP8 A Organization', 1, 1, SYSUTCDATETIME());
DECLARE @PD int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp8-a-diocese@example.invalid'), @PP int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp8-a-parish@example.invalid'),
        @PO int = (SELECT Id FROM JobPortal.Account WHERE Email = N'jp8-a-org@example.invalid');

-- ministry bodies: MA live in D1, MB live in D2, MC inactive in D1, MD deleted in D1; congregations: CA present in D1, CB only in D2, CC inactive in D1,
-- CD present in D1 but withdrawn
INSERT INTO Diocese.Ministry (DioceseId, Kind, Name, EstablishedOn, IsActive, IsDeleted)
VALUES (@D1, 2, N'JP8 A Council', '2020-01-01', 1, 0), (@D2, 3, N'JP8 B Commission', '2020-01-01', 1, 0), (@D1, 1, N'JP8 C Association', '2020-01-01', 0, 0),
       (@D1, 4, N'JP8 D Community', '2020-01-01', 1, 1);
DECLARE @MA int = (SELECT Id FROM Diocese.Ministry WHERE Name = N'JP8 A Council' AND DioceseId = @D1), @MB int = (SELECT Id FROM Diocese.Ministry WHERE Name = N'JP8 B Commission' AND DioceseId = @D2),
        @MC int = (SELECT Id FROM Diocese.Ministry WHERE Name = N'JP8 C Association' AND DioceseId = @D1), @MD int = (SELECT Id FROM Diocese.Ministry WHERE Name = N'JP8 D Community' AND DioceseId = @D1);
INSERT INTO dbo.Congregation (CongregationType, Name, Abbreviation, CanonicalRight, InstituteForm, IsActive, IsDeleted)
VALUES (1, N'JP8 A Sisters', N'JPA', 1, 1, 1, 0), (1, N'JP8 B Sisters', N'JPB', 1, 1, 1, 0), (1, N'JP8 C Sisters', N'JPC', 1, 1, 0, 0), (1, N'JP8 D Sisters', N'JPD', 1, 1, 1, 0);
DECLARE @CA int = (SELECT Id FROM dbo.Congregation WHERE Name = N'JP8 A Sisters' AND IsDeleted = 0), @CB int = (SELECT Id FROM dbo.Congregation WHERE Name = N'JP8 B Sisters' AND IsDeleted = 0),
        @CC int = (SELECT Id FROM dbo.Congregation WHERE Name = N'JP8 C Sisters' AND IsDeleted = 0), @CD int = (SELECT Id FROM dbo.Congregation WHERE Name = N'JP8 D Sisters' AND IsDeleted = 0);
INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId, Status, WithdrawnOn, IsDeleted)
VALUES (@D1, @CA, 1, NULL, 0), (@D2, @CB, 1, NULL, 0), (@D1, @CC, 1, NULL, 0), (@D1, @CD, 2, DATEADD(DAY, -1, @Today), 0);

-- G-F the allowed rule (11 groups per poster, 1 allowed / 0 not)
DECLARE @G TABLE (n int PRIMARY KEY, GroupKind tinyint, GroupId int);
INSERT INTO @G VALUES (1, 1, 0), (2, 1, 5), (3, 4, @MA), (4, 4, @MB), (5, 4, @MC), (6, 4, @MD), (7, 5, @CA), (8, 5, @CB), (9, 5, @CC), (10, 5, @CD), (11, 9, 0);
DECLARE @Unit TABLE (Code nchar(2) PRIMARY KEY, UnitKind tinyint, UnitId int);
INSERT INTO @Unit VALUES (N'PD', 1, @D1), (N'PP', 2, @P1), (N'PO', 3, 998901);
SET @Got = (SELECT STRING_AGG(CONCAT(u.Code, N'=', x.Bits), N' ') WITHIN GROUP (ORDER BY u.Code)
            FROM @Unit AS u
            CROSS APPLY (SELECT STRING_AGG(CONVERT(nchar(1), a.n), N'') WITHIN GROUP (ORDER BY g.n) AS Bits
                         FROM @G AS g
                         CROSS APPLY (SELECT COUNT(1) AS n FROM JobPortal.fn_AudienceGroupAllowed(u.UnitKind, u.UnitId, g.GroupKind, g.GroupId)) AS a) AS x);
SET @Case = N'G-F allowed (role 0, role id 5, MA, MB other diocese, MC inactive, MD deleted, CA, CB other diocese, CC inactive, CD withdrawn, kind 9) per poster';
SET @Ok = CASE WHEN @Got = N'PD=10110011000 PO=10110011000 PP=10100010000' THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case + N': ' + @Got; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + @Got; END
UPDATE JobPortal.AudienceGroupKind SET IsActive = 0 WHERE Id = 1;
UPDATE dbo.Parish SET IsDeleted = 1 WHERE Id = @P1;
SET @Got = CONCAT((SELECT COUNT(1) FROM JobPortal.fn_AudienceGroupAllowed(1, @D1, 1, 0)), (SELECT COUNT(1) FROM JobPortal.fn_AudienceGroupAllowed(1, @D1, 4, @MA)),
                  (SELECT COUNT(1) FROM @G AS g CROSS APPLY JobPortal.fn_AudienceGroupAllowed(2, @P1, g.GroupKind, g.GroupId)));
UPDATE JobPortal.AudienceGroupKind SET IsActive = 1 WHERE Id = 1;
UPDATE dbo.Parish SET IsDeleted = 0 WHERE Id = @P1;
SET @Case = N'G-F an inactive kind is not allowed (other kinds are); a Parish Poster whose parish is deleted may choose nothing';
IF @Got = N'010' BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + @Got; END

-- jobs: an organization Draft, a diocese Draft, a parish Draft
DECLARE @JobO int, @JobD int, @JobP int;
INSERT INTO @R EXEC JobPortal.usp_Job_Manage @ActionId = 1, @AccountId = @PO, @HiringKind = 3, @HiringId = 998901, @Title = N'JP8 A Org', @CategoryId = @Category,
     @EmploymentTypeId = 1, @Openings = 1, @AboutRole = N'<p>x</p>', @WorkplaceTypeId = 1, @Location = N'Here', @ClosingDate = @Closing, @ApplyMethod = 1, @ResumeMode = 1, @CoverLetterMode = 2;
SELECT @JobO = Result FROM @R; DELETE FROM @R;
INSERT INTO @R EXEC JobPortal.usp_Job_Manage @ActionId = 1, @AccountId = @PD, @HiringKind = 1, @HiringId = @D1, @Title = N'JP8 A Diocese', @CategoryId = @Category,
     @EmploymentTypeId = 1, @Openings = 1, @AboutRole = N'<p>x</p>', @WorkplaceTypeId = 1, @Location = N'Here', @ClosingDate = @Closing, @ApplyMethod = 1, @ResumeMode = 1, @CoverLetterMode = 2;
SELECT @JobD = Result FROM @R; DELETE FROM @R;
INSERT INTO @R EXEC JobPortal.usp_Job_Manage @ActionId = 1, @AccountId = @PP, @HiringKind = 2, @HiringId = @P1, @Title = N'JP8 A Parish', @CategoryId = @Category,
     @EmploymentTypeId = 1, @Openings = 1, @AboutRole = N'<p>x</p>', @WorkplaceTypeId = 1, @Location = N'Here', @ClosingDate = @Closing, @ApplyMethod = 1, @ResumeMode = 1, @CoverLetterMode = 2;
SELECT @JobP = Result FROM @R; DELETE FROM @R;

-- G-A1 saves: valid 3 groups; then each refusal; the stored set stays the 3 groups
SET @Groups = CONCAT(N'[{"GroupKind":1,"GroupId":0},{"GroupKind":4,"GroupId":', @MA, N'},{"GroupKind":5,"GroupId":', @CA, N'}]');
SET @V = (SELECT DATEDIFF_BIG(MILLISECOND, CAST('19700101' AS datetime2(3)), ISNULL(UpdatedAt, CreatedAt)) FROM JobPortal.Job WHERE Id = @JobO);
INSERT INTO @R EXEC JobPortal.usp_JobAudience_Manage @ActionId = 2, @AccountId = @PO, @Id = @JobO, @OpenToMovers = 0, @Places = @Places, @Groups = @Groups, @Version = @V;
DECLARE @Stored nvarchar(400) = (SELECT STRING_AGG(CONCAT(GroupKind, N':', GroupId), N',') WITHIN GROUP (ORDER BY GroupKind, GroupId) FROM JobPortal.JobAudienceGroup WHERE JobId = @JobO);
DECLARE @Twenty nvarchar(max) = (SELECT N'[' + STRING_AGG(CONCAT(N'{"GroupKind":1,"GroupId":', n, N'}'), N',') + N']' FROM (SELECT TOP (20) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS n FROM sys.all_objects) AS t);
DECLARE @TwentyOne nvarchar(max) = (SELECT N'[' + STRING_AGG(CONCAT(N'{"GroupKind":4,"GroupId":', n, N'}'), N',') + N']' FROM (SELECT TOP (21) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS n FROM sys.all_objects) AS t);
DECLARE @Long nvarchar(max) = N'[' + REPLICATE(CAST(N' ' AS nvarchar(max)), 4000) + N']';
SET @V = (SELECT DATEDIFF_BIG(MILLISECOND, CAST('19700101' AS datetime2(3)), ISNULL(UpdatedAt, CreatedAt)) FROM JobPortal.Job WHERE Id = @JobO);
INSERT INTO @R EXEC JobPortal.usp_JobAudience_Manage @ActionId = 2, @AccountId = @PO, @Id = @JobO, @OpenToMovers = 0, @Places = @Places, @Groups = @TwentyOne, @Version = @V;
SET @Groups = N'[{"GroupKind":1,"GroupId":0},{"GroupKind":1,"GroupId":0}]';
SET @V = (SELECT DATEDIFF_BIG(MILLISECOND, CAST('19700101' AS datetime2(3)), ISNULL(UpdatedAt, CreatedAt)) FROM JobPortal.Job WHERE Id = @JobO);
INSERT INTO @R EXEC JobPortal.usp_JobAudience_Manage @ActionId = 2, @AccountId = @PO, @Id = @JobO, @OpenToMovers = 0, @Places = @Places, @Groups = @Groups, @Version = @V;
SET @V = (SELECT DATEDIFF_BIG(MILLISECOND, CAST('19700101' AS datetime2(3)), ISNULL(UpdatedAt, CreatedAt)) FROM JobPortal.Job WHERE Id = @JobO);
INSERT INTO @R EXEC JobPortal.usp_JobAudience_Manage @ActionId = 2, @AccountId = @PO, @Id = @JobO, @OpenToMovers = 0, @Places = @Places, @Groups = N'not json', @Version = @V;
SET @V = (SELECT DATEDIFF_BIG(MILLISECOND, CAST('19700101' AS datetime2(3)), ISNULL(UpdatedAt, CreatedAt)) FROM JobPortal.Job WHERE Id = @JobO);
INSERT INTO @R EXEC JobPortal.usp_JobAudience_Manage @ActionId = 2, @AccountId = @PO, @Id = @JobO, @OpenToMovers = 0, @Places = @Places, @Groups = N'{"GroupKind":1,"GroupId":0}', @Version = @V;
SET @V = (SELECT DATEDIFF_BIG(MILLISECOND, CAST('19700101' AS datetime2(3)), ISNULL(UpdatedAt, CreatedAt)) FROM JobPortal.Job WHERE Id = @JobO);
INSERT INTO @R EXEC JobPortal.usp_JobAudience_Manage @ActionId = 2, @AccountId = @PO, @Id = @JobO, @OpenToMovers = 0, @Places = @Places, @Groups = N'[{}]', @Version = @V;
SET @V = (SELECT DATEDIFF_BIG(MILLISECOND, CAST('19700101' AS datetime2(3)), ISNULL(UpdatedAt, CreatedAt)) FROM JobPortal.Job WHERE Id = @JobO);
INSERT INTO @R EXEC JobPortal.usp_JobAudience_Manage @ActionId = 2, @AccountId = @PO, @Id = @JobO, @OpenToMovers = 0, @Places = @Places, @Groups = @Long, @Version = @V;
SET @V = (SELECT DATEDIFF_BIG(MILLISECOND, CAST('19700101' AS datetime2(3)), ISNULL(UpdatedAt, CreatedAt)) FROM JobPortal.Job WHERE Id = @JobO);
INSERT INTO @R EXEC JobPortal.usp_JobAudience_Manage @ActionId = 2, @AccountId = @PO, @Id = @JobO, @OpenToMovers = 0, @Places = @Places, @Groups = NULL, @Version = @V;
SET @V = (SELECT DATEDIFF_BIG(MILLISECOND, CAST('19700101' AS datetime2(3)), ISNULL(UpdatedAt, CreatedAt)) FROM JobPortal.Job WHERE Id = @JobO);
INSERT INTO @R EXEC JobPortal.usp_JobAudience_Manage @ActionId = 2, @AccountId = @PO, @Id = @JobO, @OpenToMovers = 0, @Places = @Places, @Groups = N'[{"GroupKind":4,"GroupId":-1}]', @Version = @V;
SET @Got = CONCAT((SELECT STRING_AGG(Result, N',') WITHIN GROUP (ORDER BY Seq) FROM @R), N' | ', @Stored, N' | ',
                  (SELECT STRING_AGG(CONCAT(GroupKind, N':', GroupId), N',') WITHIN GROUP (ORDER BY GroupKind, GroupId) FROM JobPortal.JobAudienceGroup WHERE JobId = @JobO), N' | ', DATALENGTH(@Long) / 2);
SET @Case = N'G-A1 3 groups saved 1; 21, a repeat, not JSON, not an array, an empty object, over 4,000 characters, missing, a negative id: -6 x8; stored set unchanged';
SET @Ok = CASE WHEN @Got = CONCAT(N'1,-6,-6,-6,-6,-6,-6,-6,-6 | 1:0,4:', @MA, N',5:', @CA, N' | 1:0,4:', @MA, N',5:', @CA, N' | 4002') THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + @Got; END
DELETE FROM @R;

-- G-A1 not allowed (-11) per poster kind; 20 groups are accepted by the counts (role kind ids above 0 are then refused -11, not -6)
SET @Groups = CONCAT(N'[{"GroupKind":4,"GroupId":', @MC, N'}]');
SET @V = (SELECT DATEDIFF_BIG(MILLISECOND, CAST('19700101' AS datetime2(3)), ISNULL(UpdatedAt, CreatedAt)) FROM JobPortal.Job WHERE Id = @JobO);
INSERT INTO @R EXEC JobPortal.usp_JobAudience_Manage @ActionId = 2, @AccountId = @PO, @Id = @JobO, @OpenToMovers = 0, @Places = @Places, @Groups = @Groups, @Version = @V;        -- inactive ministry
SET @Groups = CONCAT(N'[{"GroupKind":4,"GroupId":', @MD, N'}]');
SET @V = (SELECT DATEDIFF_BIG(MILLISECOND, CAST('19700101' AS datetime2(3)), ISNULL(UpdatedAt, CreatedAt)) FROM JobPortal.Job WHERE Id = @JobD);
INSERT INTO @R EXEC JobPortal.usp_JobAudience_Manage @ActionId = 2, @AccountId = @PD, @Id = @JobD, @OpenToMovers = 0, @Places = N'[]', @Groups = @Groups, @Version = @V;               -- deleted ministry
SET @Groups = CONCAT(N'[{"GroupKind":5,"GroupId":', @CD, N'}]');
SET @V = (SELECT DATEDIFF_BIG(MILLISECOND, CAST('19700101' AS datetime2(3)), ISNULL(UpdatedAt, CreatedAt)) FROM JobPortal.Job WHERE Id = @JobD);
INSERT INTO @R EXEC JobPortal.usp_JobAudience_Manage @ActionId = 2, @AccountId = @PD, @Id = @JobD, @OpenToMovers = 0, @Places = N'[]', @Groups = @Groups, @Version = @V;               -- withdrawn presence
SET @Groups = CONCAT(N'[{"GroupKind":4,"GroupId":', @MB, N'}]');
SET @V = (SELECT DATEDIFF_BIG(MILLISECOND, CAST('19700101' AS datetime2(3)), ISNULL(UpdatedAt, CreatedAt)) FROM JobPortal.Job WHERE Id = @JobP);
INSERT INTO @R EXEC JobPortal.usp_JobAudience_Manage @ActionId = 2, @AccountId = @PP, @Id = @JobP, @OpenToMovers = 0, @Places = N'[]', @Groups = @Groups, @Version = @V;               -- Parish Poster: another diocese
SET @Groups = CONCAT(N'[{"GroupKind":5,"GroupId":', @CB, N'}]');
SET @V = (SELECT DATEDIFF_BIG(MILLISECOND, CAST('19700101' AS datetime2(3)), ISNULL(UpdatedAt, CreatedAt)) FROM JobPortal.Job WHERE Id = @JobP);
INSERT INTO @R EXEC JobPortal.usp_JobAudience_Manage @ActionId = 2, @AccountId = @PP, @Id = @JobP, @OpenToMovers = 0, @Places = N'[]', @Groups = @Groups, @Version = @V;               -- Parish Poster: not present in its diocese
SET @V = (SELECT DATEDIFF_BIG(MILLISECOND, CAST('19700101' AS datetime2(3)), ISNULL(UpdatedAt, CreatedAt)) FROM JobPortal.Job WHERE Id = @JobO);
INSERT INTO @R EXEC JobPortal.usp_JobAudience_Manage @ActionId = 2, @AccountId = @PO, @Id = @JobO, @OpenToMovers = 0, @Places = @Places, @Groups = N'[{"GroupKind":9,"GroupId":0}]', @Version = @V;        -- unknown kind
SET @V = (SELECT DATEDIFF_BIG(MILLISECOND, CAST('19700101' AS datetime2(3)), ISNULL(UpdatedAt, CreatedAt)) FROM JobPortal.Job WHERE Id = @JobO);
INSERT INTO @R EXEC JobPortal.usp_JobAudience_Manage @ActionId = 2, @AccountId = @PO, @Id = @JobO, @OpenToMovers = 0, @Places = @Places, @Groups = @Twenty, @Version = @V;                  -- 20 role-kind ids above 0
UPDATE JobPortal.AudienceGroupKind SET IsActive = 0 WHERE Id = 3;
SET @V = (SELECT DATEDIFF_BIG(MILLISECOND, CAST('19700101' AS datetime2(3)), ISNULL(UpdatedAt, CreatedAt)) FROM JobPortal.Job WHERE Id = @JobO);
INSERT INTO @R EXEC JobPortal.usp_JobAudience_Manage @ActionId = 2, @AccountId = @PO, @Id = @JobO, @OpenToMovers = 0, @Places = @Places, @Groups = N'[{"GroupKind":3,"GroupId":0}]', @Version = @V;        -- inactive kind
UPDATE JobPortal.AudienceGroupKind SET IsActive = 1 WHERE Id = 3;
SET @Groups = CONCAT(N'[{"GroupKind":4,"GroupId":', @MA, N'},{"GroupKind":5,"GroupId":', @CA, N'}]');
SET @V = (SELECT DATEDIFF_BIG(MILLISECOND, CAST('19700101' AS datetime2(3)), ISNULL(UpdatedAt, CreatedAt)) FROM JobPortal.Job WHERE Id = @JobP);
INSERT INTO @R EXEC JobPortal.usp_JobAudience_Manage @ActionId = 2, @AccountId = @PP, @Id = @JobP, @OpenToMovers = 0, @Places = N'[]', @Groups = @Groups, @Version = @V;               -- Parish Poster: own diocese 1
SET @Got = CONCAT((SELECT STRING_AGG(Result, N',') WITHIN GROUP (ORDER BY Seq) FROM @R), N' | ',
                  (SELECT STRING_AGG(CONCAT(GroupKind, N':', GroupId), N',') WITHIN GROUP (ORDER BY GroupKind, GroupId) FROM JobPortal.JobAudienceGroup WHERE JobId = @JobO), N' | ',
                  (SELECT COUNT(1) FROM JobPortal.JobAudienceGroup WHERE JobId = @JobD), N' | ', (SELECT COUNT(1) FROM JobPortal.JobAudienceGroup WHERE JobId = @JobP));
SET @Case = N'G-A1 -11: inactive / deleted ministry, withdrawn presence, Parish Poster other diocese x2, unknown kind, role kind ids above 0, inactive kind; Parish Poster own diocese 1';
SET @Ok = CASE WHEN @Got = CONCAT(N'-11,-11,-11,-11,-11,-11,-11,-11,1 | 1:0,4:', @MA, N',5:', @CA, N' | 0 | 2') THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + @Got; END
DELETE FROM @R;

-- G-A2 history: publish the organization job (Everyone + 3 groups), change the groups while Open (one row with both sets), the same set again (none);
-- a Draft change (JobD) none; an empty list removes the limit (one row)
INSERT INTO @R EXEC JobPortal.usp_Job_Manage @ActionId = 6, @AccountId = @PO, @Id = @JobO;
SET @Groups = CONCAT(N'[{"GroupKind":4,"GroupId":', @MA, N'},{"GroupKind":1,"GroupId":0}]');
SET @V = (SELECT DATEDIFF_BIG(MILLISECOND, CAST('19700101' AS datetime2(3)), ISNULL(UpdatedAt, CreatedAt)) FROM JobPortal.Job WHERE Id = @JobO);
INSERT INTO @R EXEC JobPortal.usp_JobAudience_Manage @ActionId = 2, @AccountId = @PO, @Id = @JobO, @OpenToMovers = 0, @Places = @Places, @Groups = @Groups, @Version = @V;
SET @V = (SELECT DATEDIFF_BIG(MILLISECOND, CAST('19700101' AS datetime2(3)), ISNULL(UpdatedAt, CreatedAt)) FROM JobPortal.Job WHERE Id = @JobO);
INSERT INTO @R EXEC JobPortal.usp_JobAudience_Manage @ActionId = 2, @AccountId = @PO, @Id = @JobO, @OpenToMovers = 0, @Places = @Places, @Groups = @Groups, @Version = @V;
SET @Groups = CONCAT(N'[{"GroupKind":4,"GroupId":', @MA, N'}]');
DECLARE @PlacesD nvarchar(max) = CONCAT(N'[{"PlaceKind":1,"PlaceId":', @D1, N'}]');
SET @V = (SELECT DATEDIFF_BIG(MILLISECOND, CAST('19700101' AS datetime2(3)), ISNULL(UpdatedAt, CreatedAt)) FROM JobPortal.Job WHERE Id = @JobD);
INSERT INTO @R EXEC JobPortal.usp_JobAudience_Manage @ActionId = 2, @AccountId = @PD, @Id = @JobD, @OpenToMovers = 0, @Places = @PlacesD, @Groups = @Groups, @Version = @V;
DECLARE @H1 nvarchar(max) = (SELECT TOP (1) CONCAT(OldGroups, N' -> ', NewGroups, N' by ', CASE WHEN ChangedBy = @PO THEN N'PO' ELSE N'?' END) FROM JobPortal.JobAudienceHistory WHERE JobId = @JobO ORDER BY Id);
DECLARE @HCount int = (SELECT COUNT(1) FROM JobPortal.JobAudienceHistory WHERE JobId = @JobO), @HDraft int = (SELECT COUNT(1) FROM JobPortal.JobAudienceHistory WHERE JobId = @JobD);
SET @V = (SELECT DATEDIFF_BIG(MILLISECOND, CAST('19700101' AS datetime2(3)), ISNULL(UpdatedAt, CreatedAt)) FROM JobPortal.Job WHERE Id = @JobO);
INSERT INTO @R EXEC JobPortal.usp_JobAudience_Manage @ActionId = 2, @AccountId = @PO, @Id = @JobO, @OpenToMovers = 0, @Places = @Places, @Groups = N'[]', @Version = @V;
SET @Got = CONCAT((SELECT STRING_AGG(Result, N',') WITHIN GROUP (ORDER BY Seq) FROM @R), N' | ', @H1, N' | ', @HCount, N' ', @HDraft, N' | ',
                  (SELECT COUNT(1) FROM JobPortal.JobAudienceHistory WHERE JobId = @JobO), N' ', (SELECT COUNT(1) FROM JobPortal.JobAudienceGroup WHERE JobId = @JobO), N' ',
                  (SELECT TOP (1) NewGroups FROM JobPortal.JobAudienceHistory WHERE JobId = @JobO ORDER BY Id DESC));
SET @Case = N'G-A2 publish 1; change while Open logged once with old and new groups (sorted), the same set again not; a Draft not logged; an empty list removes the limit and is logged';
SET @Ok = CASE WHEN @Got = CONCAT(N'1,1,1,1,1 | [{"GroupKind":1,"GroupId":0},{"GroupKind":4,"GroupId":', @MA, N'},{"GroupKind":5,"GroupId":', @CA, N'}] -> [{"GroupKind":1,"GroupId":0},{"GroupKind":4,"GroupId":', @MA, N'}] by PO | 1 0 | 2 0 []') THEN 1 ELSE 0 END;
IF @Ok = 1 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + @Got; END
DELETE FROM @R;

-- G-A3 publish and reopen: JobD (D1 + MA): MA made inactive -> publish -11; live again -> 1; close; MA inactive -> reopen -11; live -> reopen 1. The
-- refusals come in the CASE order of 771: -9 (no audience), -10 (a place), -11 (a group)
UPDATE Diocese.Ministry SET IsActive = 0 WHERE Id = @MA;
INSERT INTO @R EXEC JobPortal.usp_Job_Manage @ActionId = 6, @AccountId = @PD, @Id = @JobD;
UPDATE Diocese.Ministry SET IsActive = 1 WHERE Id = @MA;
INSERT INTO @R EXEC JobPortal.usp_Job_Manage @ActionId = 6, @AccountId = @PD, @Id = @JobD;
INSERT INTO @R EXEC JobPortal.usp_Job_Manage @ActionId = 7, @AccountId = @PD, @Id = @JobD;
UPDATE Diocese.Ministry SET IsActive = 0 WHERE Id = @MA;
INSERT INTO @R EXEC JobPortal.usp_Job_Manage @ActionId = 8, @AccountId = @PD, @Id = @JobD, @ClosingDate = @Closing;
UPDATE Diocese.Ministry SET IsActive = 1 WHERE Id = @MA;
INSERT INTO @R EXEC JobPortal.usp_Job_Manage @ActionId = 8, @AccountId = @PD, @Id = @JobD, @ClosingDate = @Closing;
-- JobP (Parish Poster, no place, MA + CA): publish -9 (no audience) before -11 even with CA's presence withdrawn
UPDATE dbo.CongregationPresence SET Status = 2, WithdrawnOn = DATEADD(DAY, -1, @Today) WHERE CongregationId = @CA;
INSERT INTO @R EXEC JobPortal.usp_Job_Manage @ActionId = 6, @AccountId = @PP, @Id = @JobP;
INSERT INTO JobPortal.JobAudience (JobId, PlaceKind, PlaceId) VALUES (@JobP, 3, @P1);
INSERT INTO @R EXEC JobPortal.usp_Job_Manage @ActionId = 6, @AccountId = @PP, @Id = @JobP;
UPDATE dbo.CongregationPresence SET Status = 1, WithdrawnOn = NULL WHERE CongregationId = @CA;
SET @Got = (SELECT STRING_AGG(Result, N',') WITHIN GROUP (ORDER BY Seq) FROM @R);
SET @Case = N'G-A3 publish -11 (ministry inactive), 1 when live, close 1, reopen -11, reopen 1; Parish job: no place -9 before -11, a withdrawn congregation -11';
IF @Got = N'-11,1,1,-11,1,-9,-11' BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + @Got; END
DELETE FROM @R;

-- G-A4 duplicate of JobP (MA + CA) with CA's presence withdrawn: the copy has both (778), and its publish answers -11 until CA is live again
UPDATE dbo.CongregationPresence SET Status = 2, WithdrawnOn = DATEADD(DAY, -1, @Today) WHERE CongregationId = @CA;
INSERT INTO @Dup EXEC JobPortal.usp_Job_Manage @ActionId = 9, @AccountId = @PP, @Id = @JobP;
DECLARE @Copy int = (SELECT TOP (1) Result FROM @Dup);
DELETE FROM @R;
INSERT INTO @R EXEC JobPortal.usp_Job_Manage @ActionId = 6, @AccountId = @PP, @Id = @Copy;
SET @Got = CONCAT(CASE WHEN @Copy > 0 THEN N'copy' ELSE CONVERT(nvarchar(20), @Copy) END, N' | ',
                  (SELECT STRING_AGG(CONCAT(GroupKind, N':', GroupId), N',') WITHIN GROUP (ORDER BY GroupKind, GroupId) FROM JobPortal.JobAudienceGroup WHERE JobId = @Copy), N' | ',
                  (SELECT COUNT(1) FROM JobPortal.JobAudienceGroup WHERE JobId = @JobP), N' | ', (SELECT TOP (1) Result FROM @R));
SET @Case = N'G-A4 duplicate copies every group unchanged (MA and CA, CA no longer passing); the source keeps both; the copy''s publish -11';
IF @Got = CONCAT(N'copy | 4:', @MA, N',5:', @CA, N' | 2 | -11') BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + @Got; END

-- G-A6 a stale save (778): JobD is Open with MA; a version one off either way -12, a missing version -6, the groups unchanged; the current version 1
DELETE FROM @R;
UPDATE dbo.CongregationPresence SET Status = 1, WithdrawnOn = NULL WHERE CongregationId = @CA;
SET @Groups = N'[]';
SET @V = (SELECT DATEDIFF_BIG(MILLISECOND, CAST('19700101' AS datetime2(3)), ISNULL(UpdatedAt, CreatedAt)) FROM JobPortal.Job WHERE Id = @JobD);
DECLARE @Stale bigint = @V - 1, @Ahead bigint = @V + 1;
INSERT INTO @R EXEC JobPortal.usp_JobAudience_Manage @ActionId = 2, @AccountId = @PD, @Id = @JobD, @OpenToMovers = 0, @Places = @PlacesD, @Groups = @Groups, @Version = @Stale;
INSERT INTO @R EXEC JobPortal.usp_JobAudience_Manage @ActionId = 2, @AccountId = @PD, @Id = @JobD, @OpenToMovers = 0, @Places = @PlacesD, @Groups = @Groups, @Version = @Ahead;
INSERT INTO @R EXEC JobPortal.usp_JobAudience_Manage @ActionId = 2, @AccountId = @PD, @Id = @JobD, @OpenToMovers = 0, @Places = @PlacesD, @Groups = @Groups;
DECLARE @Kept nvarchar(400) = (SELECT STRING_AGG(CONCAT(GroupKind, N':', GroupId), N',') FROM JobPortal.JobAudienceGroup WHERE JobId = @JobD);
SET @Groups = CONCAT(N'[{"GroupKind":4,"GroupId":', @MA, N'},{"GroupKind":1,"GroupId":0}]');
INSERT INTO @R EXEC JobPortal.usp_JobAudience_Manage @ActionId = 2, @AccountId = @PD, @Id = @JobD, @OpenToMovers = 0, @Places = @PlacesD, @Groups = @Groups, @Version = @V;
SET @Got = CONCAT((SELECT STRING_AGG(Result, N',') WITHIN GROUP (ORDER BY Seq) FROM @R), N' | ', @Kept, N' | ',
                  (SELECT STRING_AGG(CONCAT(GroupKind, N':', GroupId), N',') WITHIN GROUP (ORDER BY GroupKind, GroupId) FROM JobPortal.JobAudienceGroup WHERE JobId = @JobD));
SET @Case = N'G-A6 stale version -12 (one behind, one ahead), missing version -6, the groups unchanged; the current version saves 1';
IF @Got = CONCAT(N'-12,-12,-6,1 | 4:', @MA, N' | 1:0,4:', @MA) BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT N'FAIL ' + @Case + N' got ' + @Got; END

-- G-X unknown ActionIds (last: a THROW dooms the transaction under XACT_ABORT)
DECLARE @X1 int, @X2 int;
BEGIN TRY
    EXEC JobPortal.usp_JobAudience_Manage @ActionId = 5, @AccountId = @PO;
END TRY
BEGIN CATCH
    SET @X1 = ERROR_NUMBER();
END CATCH
IF XACT_STATE() = -1
BEGIN
    ROLLBACK TRANSACTION;
    BEGIN TRANSACTION;
END
BEGIN TRY
    EXEC JobPortal.usp_Job_Manage @ActionId = 13, @AccountId = 1;
END TRY
BEGIN CATCH
    SET @X2 = ERROR_NUMBER();
END CATCH
SET @Case = N'G-X usp_JobAudience_Manage 5 and usp_Job_Manage 13 THROW 50001';
IF @X1 = 50001 AND @X2 = 50001 BEGIN SET @Pass += 1; PRINT N'PASS ' + @Case; END ELSE BEGIN SET @Fail += 1; PRINT CONCAT(N'FAIL ', @Case, N' got ', @X1, N' ', @X2); END

PRINT CONCAT(N'Result: ', @Pass, N' passed, ', @Fail, N' failed.');
IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
