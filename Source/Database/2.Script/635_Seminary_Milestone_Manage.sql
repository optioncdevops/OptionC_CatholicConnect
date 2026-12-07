-- Seminary Portal, module 9 (Milestones): the petitions for Candidacy, Lector, Acolyte, Diaconate and Priesthood with their canonical checks, the faculty vote, the Admin's recommendation
-- and sending to the sponsor, the sponsor's decision (recorded by the Admin: sponsors are not portal users) and the ceremony. URD sections 7.9, 8.7; Fields and Pages section 7.
-- Depends on 612 to 634 and on dbo.Diocese, dbo.Congregation (read only). Safe to run more than once. Run against optionccom_parish with sqlcmd -C -I -b. Every object is in the Seminary schema.
-- The caller's seminary (@SeminaryId) and account (@UserId, a Seminary.UserAccount id) come from the token; the API checks the menu right (feature 8) and, for every step but the vote, the
-- Formation Decisions group (checked again here).
--
-- Five columns of script 621's Seminary.Petition are added here (guarded, so this works whether 621 was applied or not), the facts the canonical checks need:
--   PlannedDate             the planned day of the ceremony (the age and the six-month intervals are counted to it; today when empty).
--   CertificatesReceivedOn  the day the baptism and confirmation certificates were received (canon 1050).
--   ScrutinyOn              the day of the scrutiny (canon 1051).
--   CelibacyPromiseOn       the day of the promise of celibacy (diocesan, before the Diaconate, canon 1037).
--   PerpetualVowsOn         the day of perpetual vows (religious, before the Diaconate, canon 1037).
--
-- Who sees what: an Admin sees every petition; a Formator his assigned seminarians' petitions and every one in Voting; Faculty those in Voting. The voters are the active Formators and
-- Faculty; the seminarian's spiritual director cannot vote (refused and audited). The seminarian petitions on his own pages (module 10); here an Admin with Formation Decisions can enter a
-- paper petition. The recommendation is sent to the sponsor only when every canonical check passes; ChecksPassed keeps the last result for the list.
-- Petition.Status: 1 Petitioned, 2 Voting, 3 Sent To Sponsor, 4 Called, 5 Deferred, 6 Not Called, 7 Received. Milestone: 1 Candidacy, 2 Lector, 3 Acolyte, 4 Diaconate, 5 Priesthood.
-- CheckType (state 1 pass, 0 fail, 2 not applicable): 1 Admitted, 2 Candidacy Received, 3 Lector Received, 4 Lector And Acolyte Received, 5 Six Months After Acolyte, 6 At Least 23,
-- 7 Perpetual Vows, 8 Promise Of Celibacy, 9 At Least 25, 10 Six Months After The Diaconate, 11 Petition Letter, 12 Declaration Of Freedom, 13 Retreat, 14 Scrutiny, 15 Certificates.
-- The ceremony of a Priesthood petition makes the seminarian Ordained Priest (Status 6) and closes his stage; after the Diaconate he stays Active (Vocational Synthesis).
--
-- Seminary.usp_Milestone_Manage, @ActionId in order with no gap:
--   1 = lookups (One)          result 1 the caller (IsAdmin, CanDecide), 2 the Active seminarians (Formation Decisions only).
--   2 = list (Two)             one page of the petitions the caller sees (@Milestone, @Status filters; search on the seminarian's name and number); sort PetitionDate (default, newest
--                               first), Seminarian, Milestone, Status with Id as tie-breaker; result 2 TotalCount.
--   3 = get (Three)            result 1 Result (1, -6 not found or not visible: only this result set); 2 the petition with the caller's permissions, 3 the checks, 4 the votes, 5 the history.
--   4 = add (Four)             @SeminarianId, @Milestone, @PetitionDate, @PlannedDate, @PetitionLetter: a paper petition. Returns Result: the new id, -1 a petition for that milestone is open or
--                               received, -6, -15.
--   5 = save facts (Five)      @Id and the facts of the checks; only while Petitioned or Voting. Returns Result: 1, -6, -15, -24.
--   6 = open voting (Six)      @Id: Petitioned -> Voting; the voters are notified. Returns Result: 1, -6, -15, -24.
--   7 = vote (Seven)           @Id, @Vote (1 Recommend, 2 Do Not Recommend, 3 Abstain), @Comment; one vote per staff member. Returns Result: 1, -6, -23 his spiritual director (audited),
--                               -24 not in Voting, -30 not a voter.
--   8 = send (Eight)           @Id, @Recommendation (1 Recommend, 2 Do Not Recommend), @Note: Sent To Sponsor. Returns Result: 1, -6, -15, -24, -42 a canonical check fails.
--   9 = decision (Nine)        @Id, @Status (4 Called, 5 Deferred, 6 Not Called), @AuthorityName, @AuthorityOffice (1 Diocesan Bishop, 2 Provincial), @DecisionDate, @Note. Returns Result: 1, -6,
--                               -15, -24.
--   10 = ceremony (Ten)        @Id, @CeremonyDate, @CeremonyPlace, @BishopName, @BishopSee, @OtherBishop, @DimissorialIssuedBy, @DimissorialDate: Received. Returns Result: 1, -6, -15, -24,
--                               -43 a dimissorial letter is needed (Diaconate or Priesthood of a religious, or by another bishop), -44 the ordaining bishop is needed (Diaconate or Priesthood).
--   Any other @ActionId: THROW 50001.
-- Indexes relied on: UX_Petition_Active, IX_Petition_List, IX_Petition_Seminarian, UX_PetitionVote_Staff, UX_FormatorAssignment_Current, IX_SpiritualDirector_Staff, IX_AuditLog_Record.

IF COL_LENGTH(N'Seminary.Petition', N'PlannedDate') IS NULL
    ALTER TABLE Seminary.Petition ADD PlannedDate date NULL;
GO
IF COL_LENGTH(N'Seminary.Petition', N'CertificatesReceivedOn') IS NULL
    ALTER TABLE Seminary.Petition ADD CertificatesReceivedOn date NULL;
GO
IF COL_LENGTH(N'Seminary.Petition', N'ScrutinyOn') IS NULL
    ALTER TABLE Seminary.Petition ADD ScrutinyOn date NULL;
GO
IF COL_LENGTH(N'Seminary.Petition', N'CelibacyPromiseOn') IS NULL
    ALTER TABLE Seminary.Petition ADD CelibacyPromiseOn date NULL;
GO
IF COL_LENGTH(N'Seminary.Petition', N'PerpetualVowsOn') IS NULL
    ALTER TABLE Seminary.Petition ADD PerpetualVowsOn date NULL;
GO

CREATE OR ALTER PROCEDURE Seminary.usp_Milestone_Manage
    @ActionId               int,
    @UserId                 int            = NULL,
    @SeminaryId             int            = NULL,
    @Id                     int            = NULL,
    @SeminarianId           int            = NULL,
    @Milestone              tinyint        = NULL,
    @Status                 tinyint        = NULL,
    @PetitionDate           date           = NULL,
    @PlannedDate            date           = NULL,
    @PetitionLetter         nvarchar(max)  = NULL,
    @DeclarationOfFreedomOn date           = NULL,
    @RetreatDate            date           = NULL,
    @RetreatPlace           nvarchar(200)  = NULL,
    @CertificatesReceivedOn date           = NULL,
    @ScrutinyOn             date           = NULL,
    @CelibacyPromiseOn      date           = NULL,
    @PerpetualVowsOn        date           = NULL,
    @Vote                   tinyint        = NULL,
    @Comment                nvarchar(2000) = NULL,
    @Recommendation         tinyint        = NULL,
    @Note                   nvarchar(1000) = NULL,
    @AuthorityName          nvarchar(150)  = NULL,
    @AuthorityOffice        tinyint        = NULL,
    @DecisionDate           date           = NULL,
    @CeremonyDate           date           = NULL,
    @CeremonyPlace          nvarchar(200)  = NULL,
    @BishopName             nvarchar(150)  = NULL,
    @BishopSee              nvarchar(150)  = NULL,
    @OtherBishop            bit            = 0,
    @DimissorialIssuedBy    nvarchar(150)  = NULL,
    @DimissorialDate        date           = NULL,
    @PageNumber             int            = 1,
    @PageSize               int            = 20,
    @Search                 nvarchar(100)  = NULL,
    @SortBy                 nvarchar(50)   = NULL,
    @SortDescending         bit            = 1
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Today date = CAST(SYSUTCDATETIME() AS date);
    DECLARE @CallerStaffId int, @IsAdmin bit = 0, @IsFormator bit = 0, @IsFaculty bit = 0, @HasDecisions bit = 0;
    SELECT TOP (1) @CallerStaffId = s.Id, @IsAdmin = s.IsAdmin, @IsFormator = s.IsFormator, @IsFaculty = s.IsFaculty, @HasDecisions = CASE WHEN s.IsAdmin = 1 THEN s.HasFormationDecisions ELSE 0 END
    FROM Seminary.Staff AS s
    WHERE s.UserId = @UserId AND s.SeminaryId = @SeminaryId AND s.IsDeleted = 0 AND s.IsActive = 1 AND s.StartDate <= @Today AND (s.EndDate IS NULL OR s.EndDate >= @Today);

    IF @ActionId IN (4, 5, 6, 8, 9, 10) AND (@IsAdmin = 0 OR @HasDecisions = 0)
    BEGIN
        SELECT -15 AS Result;
        RETURN;
    END

    -- the petition of actions 3 and 5 to 10
    DECLARE @PSeminarianId int, @PMilestone tinyint, @PStatus tinyint, @PWho nvarchar(201), @PUser int, @PDirector bit = 0, @PRecord nvarchar(300);
    IF @ActionId = 3 OR @ActionId BETWEEN 5 AND 10
    BEGIN
        SELECT @PSeminarianId = m.Id, @PMilestone = p.Milestone, @PStatus = p.Status, @PWho = LTRIM(m.FirstName + N' ' + m.LastName), @PUser = m.UserId,
               @PDirector = CASE WHEN EXISTS (SELECT 1 FROM Seminary.SpiritualDirector AS sd WHERE sd.SeminarianId = m.Id AND sd.StaffId = @CallerStaffId AND sd.ToDate IS NULL) THEN 1 ELSE 0 END,
               @PRecord = CASE p.Milestone WHEN 1 THEN N'Candidacy' WHEN 2 THEN N'Lector' WHEN 3 THEN N'Acolyte' WHEN 4 THEN N'Diaconate' ELSE N'Priesthood' END + N' - '
                          + LTRIM(m.FirstName + N' ' + m.LastName)
        FROM Seminary.Petition AS p
        JOIN Seminary.Seminarian AS m ON m.Id = p.SeminarianId
        LEFT JOIN Seminary.FormatorAssignment AS fa ON fa.SeminarianId = m.Id AND fa.ToDate IS NULL
        WHERE p.Id = @Id AND p.SeminaryId = @SeminaryId AND m.IsDeleted = 0 AND @CallerStaffId IS NOT NULL
          AND (@IsAdmin = 1 OR (p.Status = 2 AND (@IsFormator = 1 OR @IsFaculty = 1)) OR (@IsFormator = 1 AND fa.StaffId = @CallerStaffId));

        IF @PSeminarianId IS NULL
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END
    END

    -- the canonical checks of the petition (actions 3, 5 and 8)
    DECLARE @Checks TABLE (CheckType tinyint PRIMARY KEY, State tinyint, [On] date, Age int);
    IF @ActionId IN (3, 8)
    BEGIN
        DECLARE @Professed bit, @Religious bit, @Born date, @SemStatus tinyint, @Planned date, @Letter bit, @Freedom date, @Retreat date, @Scrutiny date, @Certificates date, @Celibacy date,
                @Vows date, @Age int, @RCandidacy date, @RLector date, @RAcolyte date, @RDiaconate date;
        SELECT @Professed = m.IsProfessedReligious, @Religious = CASE WHEN m.SponsorType = 2 THEN 1 ELSE 0 END, @Born = m.DateOfBirth, @SemStatus = m.Status,
               @Planned = ISNULL(p.PlannedDate, @Today), @Letter = CASE WHEN NULLIF(LTRIM(RTRIM(p.PetitionLetter)), N'') IS NOT NULL OR p.LetterDocumentId IS NOT NULL THEN 1 ELSE 0 END,
               @Freedom = p.DeclarationOfFreedomOn, @Retreat = p.RetreatDate, @Scrutiny = p.ScrutinyOn, @Certificates = p.CertificatesReceivedOn, @Celibacy = p.CelibacyPromiseOn,
               @Vows = p.PerpetualVowsOn
        FROM Seminary.Petition AS p JOIN Seminary.Seminarian AS m ON m.Id = p.SeminarianId
        WHERE p.Id = @Id;

        SET @Age = DATEDIFF(YEAR, @Born, @Planned) - CASE WHEN DATEADD(YEAR, DATEDIFF(YEAR, @Born, @Planned), @Born) > @Planned THEN 1 ELSE 0 END;
        SELECT @RCandidacy = MAX(CASE WHEN x.Milestone = 1 THEN x.CeremonyDate END), @RLector = MAX(CASE WHEN x.Milestone = 2 THEN x.CeremonyDate END),
               @RAcolyte = MAX(CASE WHEN x.Milestone = 3 THEN x.CeremonyDate END), @RDiaconate = MAX(CASE WHEN x.Milestone = 4 THEN x.CeremonyDate END)
        FROM Seminary.Petition AS x WHERE x.SeminarianId = @PSeminarianId AND x.Status = 7;

        IF @PMilestone = 1
            INSERT INTO @Checks VALUES (1, CASE WHEN @Professed = 1 THEN 2 WHEN @SemStatus = 1 THEN 1 ELSE 0 END, NULL, NULL);
        IF @PMilestone IN (2, 4)
            INSERT INTO @Checks VALUES (2, CASE WHEN @Professed = 1 THEN 2 WHEN @RCandidacy IS NOT NULL THEN 1 ELSE 0 END, @RCandidacy, NULL);
        IF @PMilestone = 3
            INSERT INTO @Checks VALUES (3, CASE WHEN @RLector IS NOT NULL THEN 1 ELSE 0 END, @RLector, NULL);
        IF @PMilestone = 4
            INSERT INTO @Checks
            VALUES (4, CASE WHEN @RLector IS NOT NULL AND @RAcolyte IS NOT NULL THEN 1 ELSE 0 END, @RAcolyte, NULL),
                   (5, CASE WHEN @RAcolyte IS NOT NULL AND DATEADD(MONTH, 6, @RAcolyte) <= @Planned THEN 1 ELSE 0 END, @RAcolyte, NULL),
                   (6, CASE WHEN @Age >= 23 THEN 1 ELSE 0 END, @Planned, @Age),
                   (CASE WHEN @Religious = 1 THEN 7 ELSE 8 END, CASE WHEN (CASE WHEN @Religious = 1 THEN @Vows ELSE @Celibacy END) IS NOT NULL THEN 1 ELSE 0 END,
                    CASE WHEN @Religious = 1 THEN @Vows ELSE @Celibacy END, NULL);
        IF @PMilestone = 5
            INSERT INTO @Checks
            VALUES (9, CASE WHEN @Age >= 25 THEN 1 ELSE 0 END, @Planned, @Age),
                   (10, CASE WHEN @RDiaconate IS NOT NULL AND DATEADD(MONTH, 6, @RDiaconate) <= @Planned THEN 1 ELSE 0 END, @RDiaconate, NULL);

        INSERT INTO @Checks VALUES (11, @Letter, NULL, NULL);
        IF @PMilestone IN (4, 5)
            INSERT INTO @Checks
            VALUES (12, CASE WHEN @Freedom IS NULL THEN 0 ELSE 1 END, @Freedom, NULL),
                   (13, CASE WHEN @Retreat IS NULL THEN 0 ELSE 1 END, @Retreat, NULL),
                   (14, CASE WHEN @Scrutiny IS NULL THEN 0 ELSE 1 END, @Scrutiny, NULL),
                   (15, CASE WHEN @Certificates IS NULL THEN 0 ELSE 1 END, @Certificates, NULL);

        UPDATE Seminary.Petition
        SET ChecksPassed = CASE WHEN EXISTS (SELECT 1 FROM @Checks WHERE State = 0) THEN 0 ELSE 1 END, ChecksCheckedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND Status IN (1, 2);
    END

    IF @ActionId = 1        -- lookups
    BEGIN
        SELECT @IsAdmin AS IsAdmin, CAST(CASE WHEN @IsAdmin = 1 AND @HasDecisions = 1 THEN 1 ELSE 0 END AS bit) AS CanDecide;

        SELECT m.Id, LTRIM(m.FirstName + N' ' + m.LastName) AS Name, m.CurrentStageId AS StageId, m.CurrentYearLevelId AS YearLevelId
        FROM Seminary.Seminarian AS m
        WHERE m.SeminaryId = @SeminaryId AND m.IsDeleted = 0 AND m.Status = 1 AND @HasDecisions = 1
        ORDER BY m.LastName, m.FirstName, m.Id;
    END
    ELSE IF @ActionId = 2   -- list
    BEGIN
        DECLARE @Like nvarchar(102) = CASE WHEN NULLIF(LTRIM(RTRIM(@Search)), N'') IS NULL THEN NULL ELSE N'%' + LTRIM(RTRIM(@Search)) + N'%' END;
        DECLARE @Rows TABLE (Id int PRIMARY KEY, SeminarianId int, SeminarianName nvarchar(201), SponsorName nvarchar(200), Milestone tinyint, PetitionDate date, PlannedDate date,
                             Status tinyint, ChecksPassed bit, AdminRecommendation tinyint, DecisionDate date, CeremonyDate date);

        INSERT INTO @Rows
        SELECT p.Id, m.Id, LTRIM(m.FirstName + N' ' + m.LastName), ISNULL(d.Name, cg.Name), p.Milestone, p.PetitionDate, p.PlannedDate, p.Status, p.ChecksPassed, p.AdminRecommendation,
               p.DecisionDate, p.CeremonyDate
        FROM Seminary.Petition AS p
        JOIN Seminary.Seminarian AS m ON m.Id = p.SeminarianId
        LEFT JOIN dbo.Diocese AS d ON d.Id = m.SponsorDioceseId
        LEFT JOIN dbo.Congregation AS cg ON cg.Id = m.SponsorCongregationId
        LEFT JOIN Seminary.FormatorAssignment AS fa ON fa.SeminarianId = m.Id AND fa.ToDate IS NULL
        WHERE p.SeminaryId = @SeminaryId AND m.IsDeleted = 0 AND @CallerStaffId IS NOT NULL
          AND (@IsAdmin = 1 OR (p.Status = 2 AND (@IsFormator = 1 OR @IsFaculty = 1)) OR (@IsFormator = 1 AND fa.StaffId = @CallerStaffId))
          AND (@Milestone IS NULL OR p.Milestone = @Milestone) AND (@Status IS NULL OR p.Status = @Status)
          AND (@Like IS NULL OR m.FirstName LIKE @Like OR m.LastName LIKE @Like OR m.SeminarianNumber LIKE @Like);

        SELECT r.Id, r.SeminarianId, r.SeminarianName, r.SponsorName, r.Milestone, r.PetitionDate, r.PlannedDate, r.Status, r.ChecksPassed, r.AdminRecommendation, r.DecisionDate,
               r.CeremonyDate, (SELECT COUNT(*) FROM Seminary.PetitionVote AS v WHERE v.PetitionId = r.Id) AS VotesCount,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM Seminary.SpiritualDirector AS sd WHERE sd.SeminarianId = r.SeminarianId AND sd.StaffId = @CallerStaffId AND sd.ToDate IS NULL)
                         THEN 1 ELSE 0 END AS bit) AS Locked
        FROM @Rows AS r
        ORDER BY
            CASE WHEN @SortDescending = 0 AND @SortBy = N'Seminarian' THEN r.SeminarianName END ASC,
            CASE WHEN @SortDescending = 1 AND @SortBy = N'Seminarian' THEN r.SeminarianName END DESC,
            CASE WHEN @SortDescending = 0 AND @SortBy = N'Milestone' THEN r.Milestone END ASC,
            CASE WHEN @SortDescending = 1 AND @SortBy = N'Milestone' THEN r.Milestone END DESC,
            CASE WHEN @SortDescending = 0 AND @SortBy = N'Status' THEN r.Status END ASC,
            CASE WHEN @SortDescending = 1 AND @SortBy = N'Status' THEN r.Status END DESC,
            CASE WHEN @SortDescending = 0 AND ISNULL(@SortBy, N'PetitionDate') NOT IN (N'Seminarian', N'Milestone', N'Status') THEN r.PetitionDate END ASC,
            CASE WHEN @SortDescending = 1 AND ISNULL(@SortBy, N'PetitionDate') NOT IN (N'Seminarian', N'Milestone', N'Status') THEN r.PetitionDate END DESC,
            r.Id
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;

        SELECT COUNT(*) AS TotalCount FROM @Rows;
    END
    ELSE IF @ActionId = 3   -- get
    BEGIN
        SELECT 1 AS Result;

        DECLARE @Voter bit = CASE WHEN (@IsFormator = 1 OR @IsFaculty = 1) AND @PDirector = 0 THEN 1 ELSE 0 END;

        SELECT p.Id, p.SeminarianId, @PWho AS SeminarianName, ISNULL(d.Name, cg.Name) AS SponsorName, m.SponsorType, m.IsProfessedReligious, p.Milestone, p.PetitionDate, p.PlannedDate,
               p.PetitionLetter, p.DeclarationOfFreedomOn, p.RetreatDate, p.RetreatPlace, p.CertificatesReceivedOn, p.ScrutinyOn, p.CelibacyPromiseOn, p.PerpetualVowsOn, p.ChecksPassed,
               p.Status, p.AdminRecommendation, p.RecommendationNote, p.SentToSponsorAt, p.SponsorAuthorityName, p.SponsorAuthorityOffice, p.DecisionDate, p.DecisionNote,
               p.DimissorialIssuedBy, p.DimissorialDate, p.CeremonyDate, p.CeremonyPlace, p.OrdainingBishopName, p.OrdainingBishopSee,
               (SELECT COUNT(*) FROM Seminary.Staff AS s
                WHERE s.SeminaryId = @SeminaryId AND s.IsDeleted = 0 AND s.IsActive = 1 AND (s.IsFormator = 1 OR s.IsFaculty = 1) AND (s.EndDate IS NULL OR s.EndDate >= @Today)
                  AND NOT EXISTS (SELECT 1 FROM Seminary.SpiritualDirector AS sd WHERE sd.SeminarianId = p.SeminarianId AND sd.StaffId = s.Id AND sd.ToDate IS NULL)) AS VotersTotal,
               mv.Vote AS MyVote, mv.Comment AS MyVoteComment, @PDirector AS ExcludedAsDirector,
               CAST(CASE WHEN @HasDecisions = 1 THEN 1 ELSE 0 END AS bit) AS CanDecide,
               CAST(CASE WHEN @Voter = 1 AND p.Status = 2 THEN 1 ELSE 0 END AS bit) AS CanVote
        FROM Seminary.Petition AS p
        JOIN Seminary.Seminarian AS m ON m.Id = p.SeminarianId
        LEFT JOIN dbo.Diocese AS d ON d.Id = m.SponsorDioceseId
        LEFT JOIN dbo.Congregation AS cg ON cg.Id = m.SponsorCongregationId
        LEFT JOIN Seminary.PetitionVote AS mv ON mv.PetitionId = p.Id AND mv.StaffId = @CallerStaffId
        WHERE p.Id = @Id;

        SELECT k.CheckType, k.State, k.[On], k.Age FROM @Checks AS k ORDER BY k.CheckType;

        SELECT LTRIM(ua.FirstName + N' ' + ISNULL(ua.LastName, N'')) AS StaffName, v.Vote, v.Comment, ISNULL(v.UpdatedAt, v.CreatedAt) AS VotedAt
        FROM Seminary.PetitionVote AS v
        JOIN Seminary.Staff AS s ON s.Id = v.StaffId
        JOIN Seminary.UserAccount AS ua ON ua.Id = s.UserId
        WHERE v.PetitionId = @Id
        ORDER BY v.Id;

        SELECT l.CreatedAt AS At, LTRIM(ISNULL(ua.FirstName, N'') + N' ' + ISNULL(ua.LastName, N'')) AS [By], l.Detail AS [Text]
        FROM Seminary.AuditLog AS l
        LEFT JOIN Seminary.UserAccount AS ua ON ua.Id = l.UserId
        WHERE l.RecordType = 5 AND l.RecordId = @Id AND l.SeminaryId = @SeminaryId AND l.Action <> 6
        ORDER BY l.Id DESC;
    END
    ELSE IF @ActionId = 4   -- add a paper petition
    BEGIN
        DECLARE @NWho nvarchar(201);
        SELECT @NWho = LTRIM(m.FirstName + N' ' + m.LastName) FROM Seminary.Seminarian AS m WHERE m.Id = @SeminarianId AND m.SeminaryId = @SeminaryId AND m.IsDeleted = 0 AND m.Status IN (1, 5);

        IF @NWho IS NULL
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM Seminary.Petition AS p WHERE p.SeminarianId = @SeminarianId AND p.Milestone = @Milestone AND p.Status IN (1, 2, 3, 4, 7))
        BEGIN
            SELECT -1 AS Result;
            RETURN;
        END

        DECLARE @NewId int;
        BEGIN TRY
            BEGIN TRANSACTION;

            INSERT INTO Seminary.Petition (SeminaryId, SeminarianId, Milestone, PetitionDate, PlannedDate, PetitionLetter, CreatedBy)
            VALUES (@SeminaryId, @SeminarianId, @Milestone, @PetitionDate, @PlannedDate, NULLIF(LTRIM(RTRIM(@PetitionLetter)), N''), @UserId);
            SET @NewId = SCOPE_IDENTITY();

            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, RecordType, RecordId, Action, Detail)
            VALUES (@SeminaryId, @UserId, 2, N'Milestones', 5, @NewId, 1,
                    N'Petition for ' + CASE @Milestone WHEN 1 THEN N'Candidacy' WHEN 2 THEN N'Lector' WHEN 3 THEN N'Acolyte' WHEN 4 THEN N'Diaconate' ELSE N'Priesthood' END
                    + N' entered for ' + @NWho + N' (paper petition of ' + CONVERT(nvarchar(10), @PetitionDate, 23) + N').');

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT @NewId AS Result;
    END
    ELSE IF @ActionId = 5   -- save the facts of the checks
    BEGIN
        IF @PStatus NOT IN (1, 2)
        BEGIN
            SELECT -24 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            UPDATE Seminary.Petition
            SET PlannedDate = @PlannedDate, PetitionLetter = NULLIF(LTRIM(RTRIM(@PetitionLetter)), N''), DeclarationOfFreedomOn = @DeclarationOfFreedomOn, RetreatDate = @RetreatDate,
                RetreatPlace = NULLIF(LTRIM(RTRIM(@RetreatPlace)), N''), CertificatesReceivedOn = @CertificatesReceivedOn, ScrutinyOn = @ScrutinyOn, CelibacyPromiseOn = @CelibacyPromiseOn,
                PerpetualVowsOn = @PerpetualVowsOn, ChecksPassed = NULL, ChecksCheckedAt = NULL, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id;

            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, RecordType, RecordId, Action, Detail)
            VALUES (@SeminaryId, @UserId, 2, N'Milestones', 5, @Id, 2, N'Petition details and documents updated.');

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 6   -- open the vote
    BEGIN
        IF @PStatus <> 1
        BEGIN
            SELECT -24 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            UPDATE Seminary.Petition SET Status = 2, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @Id;

            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, RecordType, RecordId, Action, Detail)
            VALUES (@SeminaryId, @UserId, 2, N'Milestones', 5, @Id, 2, N'Voting opened.');

            INSERT INTO Seminary.Notification (SeminaryId, RecipientUserId, NotificationType, Title, Message, RecordType, RecordId)
            SELECT @SeminaryId, s.UserId, 6, N'Petition Open For Votes', LEFT(@PRecord + N': the petition is open for your vote.', 1000), 5, @Id
            FROM Seminary.Staff AS s
            WHERE s.SeminaryId = @SeminaryId AND s.IsDeleted = 0 AND s.IsActive = 1 AND (s.IsFormator = 1 OR s.IsFaculty = 1) AND s.UserId <> @UserId AND (s.EndDate IS NULL OR s.EndDate >= @Today)
              AND NOT EXISTS (SELECT 1 FROM Seminary.SpiritualDirector AS sd WHERE sd.SeminarianId = @PSeminarianId AND sd.StaffId = s.Id AND sd.ToDate IS NULL);

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 7   -- vote
    BEGIN
        IF @PDirector = 1
        BEGIN
            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, Page, RecordType, RecordId, Action, Detail)
            VALUES (@SeminaryId, @UserId, N'Milestones', 5, @Id, 6, LEFT(N'Refused: the spiritual director attempted to vote on the petition ' + @PRecord + N'.', 1000));
            SELECT -23 AS Result;
            RETURN;
        END

        IF @PStatus <> 2
        BEGIN
            SELECT -24 AS Result;
            RETURN;
        END

        IF @IsFormator = 0 AND @IsFaculty = 0
        BEGIN
            SELECT -30 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            MERGE Seminary.PetitionVote AS t
            USING (SELECT @CallerStaffId AS StaffId) AS s ON t.PetitionId = @Id AND t.StaffId = s.StaffId
            WHEN MATCHED THEN UPDATE SET Vote = @Vote, Comment = NULLIF(LTRIM(RTRIM(@Comment)), N''), UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHEN NOT MATCHED THEN INSERT (PetitionId, StaffId, Vote, Comment, CreatedBy) VALUES (@Id, s.StaffId, @Vote, NULLIF(LTRIM(RTRIM(@Comment)), N''), @UserId);

            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, Page, RecordType, RecordId, Action, Detail)
            VALUES (@SeminaryId, @UserId, N'Milestones', 5, @Id, 2, N'Vote: ' + CASE @Vote WHEN 1 THEN N'Recommend' WHEN 2 THEN N'Do Not Recommend' ELSE N'Abstain' END + N'.');

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 8   -- recommend and send to the sponsor
    BEGIN
        IF @PStatus NOT IN (1, 2)
        BEGIN
            SELECT -24 AS Result;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM @Checks WHERE State = 0)
        BEGIN
            SELECT -42 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            UPDATE Seminary.Petition
            SET Status = 3, AdminRecommendation = @Recommendation, RecommendationNote = NULLIF(LTRIM(RTRIM(@Note)), N''), RecommendedBy = @UserId, RecommendedAt = SYSUTCDATETIME(),
                SentToSponsorAt = SYSUTCDATETIME(), UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id;

            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, RecordType, RecordId, Action, Detail)
            VALUES (@SeminaryId, @UserId, 2, N'Milestones', 5, @Id, 2,
                    CASE @Recommendation WHEN 1 THEN N'Recommended' ELSE N'Not recommended' END + N' and sent to the sponsor.');

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 9   -- the sponsor's decision
    BEGIN
        IF @PStatus <> 3
        BEGIN
            SELECT -24 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            UPDATE Seminary.Petition
            SET Status = @Status, SponsorAuthorityName = LTRIM(RTRIM(@AuthorityName)), SponsorAuthorityOffice = @AuthorityOffice, DecisionDate = @DecisionDate,
                DecisionNote = NULLIF(LTRIM(RTRIM(@Note)), N''), UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id;

            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, RecordType, RecordId, Action, Detail)
            VALUES (@SeminaryId, @UserId, 2, N'Milestones', 5, @Id, 2,
                    LEFT(N'Decision: ' + CASE @Status WHEN 4 THEN N'Called' WHEN 5 THEN N'Deferred' ELSE N'Not Called' END + N' by ' + LTRIM(RTRIM(@AuthorityName)) + N' on '
                         + CONVERT(nvarchar(10), @DecisionDate, 23) + N'.', 1000));

            IF @PUser IS NOT NULL
                INSERT INTO Seminary.Notification (SeminaryId, RecipientUserId, NotificationType, Title, Message, RecordType, RecordId)
                VALUES (@SeminaryId, @PUser, 7, N'Sponsor Decision',
                        N'The decision on your ' + CASE @PMilestone WHEN 1 THEN N'Candidacy' WHEN 2 THEN N'Lector' WHEN 3 THEN N'Acolyte' WHEN 4 THEN N'Diaconate' ELSE N'Priesthood' END
                        + N' petition: ' + CASE @Status WHEN 4 THEN N'Called' WHEN 5 THEN N'Deferred' ELSE N'Not Called' END + N'.', 5, @Id);

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE IF @ActionId = 10  -- the ceremony
    BEGIN
        IF @PStatus <> 4
        BEGIN
            SELECT -24 AS Result;
            RETURN;
        END

        DECLARE @IsReligious bit = (SELECT CASE WHEN m.SponsorType = 2 THEN 1 ELSE 0 END FROM Seminary.Seminarian AS m WHERE m.Id = @PSeminarianId);

        IF @PMilestone IN (4, 5) AND NULLIF(LTRIM(RTRIM(@BishopName)), N'') IS NULL
        BEGIN
            SELECT -44 AS Result;
            RETURN;
        END

        IF @PMilestone IN (4, 5) AND (@IsReligious = 1 OR @OtherBishop = 1) AND (NULLIF(LTRIM(RTRIM(@DimissorialIssuedBy)), N'') IS NULL OR @DimissorialDate IS NULL)
        BEGIN
            SELECT -43 AS Result;
            RETURN;
        END

        BEGIN TRY
            BEGIN TRANSACTION;

            UPDATE Seminary.Petition
            SET Status = 7, CeremonyDate = @CeremonyDate, CeremonyPlace = NULLIF(LTRIM(RTRIM(@CeremonyPlace)), N''), OrdainingBishopName = NULLIF(LTRIM(RTRIM(@BishopName)), N''),
                OrdainingBishopSee = NULLIF(LTRIM(RTRIM(@BishopSee)), N''),
                DimissorialIssuedBy = CASE WHEN @PMilestone IN (4, 5) THEN NULLIF(LTRIM(RTRIM(@DimissorialIssuedBy)), N'') END,
                DimissorialDate = CASE WHEN @PMilestone IN (4, 5) THEN @DimissorialDate END, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
            WHERE Id = @Id;

            IF @PMilestone = 5
            BEGIN
                UPDATE Seminary.StageRecord SET EndDate = @CeremonyDate, Status = 3, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
                WHERE SeminarianId = @PSeminarianId AND Status = 2 AND StartDate <= @CeremonyDate;
                UPDATE Seminary.Seminarian SET Status = 6, UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE Id = @PSeminarianId;
            END

            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, RecordType, RecordId, Action, Detail)
            VALUES (@SeminaryId, @UserId, 2, N'Milestones', 5, @Id, 2,
                    LEFT(@PRecord + N' received on ' + CONVERT(nvarchar(10), @CeremonyDate, 23) + ISNULL(N' at ' + NULLIF(LTRIM(RTRIM(@CeremonyPlace)), N''), N'')
                         + ISNULL(N' (' + NULLIF(LTRIM(RTRIM(@BishopName)), N'') + N')', N'') + N'.', 1000));

            INSERT INTO Seminary.AuditLog (SeminaryId, UserId, PermissionGroup, Page, RecordType, RecordId, Action, Detail)
            VALUES (@SeminaryId, @UserId, 2, N'Milestones', 2, @PSeminarianId, 8, LEFT(@PRecord + N' received on ' + CONVERT(nvarchar(10), @CeremonyDate, 23) + N'.', 1000));

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            THROW;
        END CATCH

        SELECT 1 AS Result;
    END
    ELSE
        THROW 50001, N'Unknown ActionId.', 1;
END
GO
