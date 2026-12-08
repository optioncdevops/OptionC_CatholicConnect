-- 757_JobPortal_TalentPool.sql
-- Job Portal, phase JP7 Talent Search (2026-12-07, .claude/phases/JobPortal/phase-7-talent-search/PHASE.md D7-1, D7-4, D7-15; design change of the speed pass):
-- the stored candidate set of Talent Search. 750 to 756 are applied and not edited.
--
-- Why: after 756 the search of a Diocese or Organization Poster on the realistic 10,000 people still took 450 to 800 ms (target 500) and 200 to 350 ms with a
-- place or skill filter (target 200): fn_TalentAccount evaluates the current-account rule (fn_AccountCurrent), Open to Work and the live parish birth date for
-- every person of an ecosystem-wide reach on every search.
--   JobPortal.TalentPool       one row per Job Portal account (AccountId, the names and home places copied from JobPortal.Account, IsSeekerOk = PortalRole 1 and
--                              IsActive and IsAdult, OpenToWork and OpenToWorkSince copied from JobPortal.Preference). A person is a candidate while IsSeekerOk = 1
--                              and OpenToWork = 1 (filtered indexes IX_TalentPool_Listed and the three home-place indexes). It holds only stored flags; the
--                              live part of the rule (the source account still qualifies, the parish birth date says adult now) is checked again by
--                              fn_TalentReach for every row a poster is shown (the page), opens or invites (usp_TalentSearch_Manage 758, usp_Invitation_Manage
--                              752), so a stale row can never show, open or invite a minor.
--   TR_Account_TalentPool      AFTER INSERT, UPDATE on JobPortal.Account: in the same transaction as the write (the sign-in sync, the password sign-in, any
--                              refresh) the pool row of each written account is inserted or updated (names, places, IsSeekerOk). An update that touches none of
--                              those columns (LastSignInAt) does nothing. It writes the pool row only and reads no other table (so it cannot deadlock with the
--                              Preference trigger: each takes its own table's row, then the pool row).
--   TR_Preference_TalentPool   AFTER INSERT, UPDATE, DELETE on JobPortal.Preference: in the same transaction as the save (usp_Preference_Manage 2) the
--                              OpenToWork and OpenToWorkSince (UpdatedAt, else CreatedAt) of the pool row; a deleted preference row clears OpenToWork. A pool row
--                              that is missing (an account written before this script and not refreshed since: the fill below covers them) is inserted from the
--                              account.
--   Turning 18 over time needs no top-up: Account.IsAdult changes only when an account is written (the sign-in sets it from the birth date), and that write fires
--   the trigger; a person who turned 18 since the last sign-in is not adult in fn_TalentAccount either (the stored flag is required there too).
--   JobPortal.fn_TalentPoolReach(@AccountId, @PlaceKind, @PlaceId)  (inline) the reach rule of fn_TalentReach (753; D7-2) read from the pool instead of
--                              fn_TalentAccount: the same unit, place filter, home and Places I Would Work, liveness and blocks; columns AccountId, FirstName,
--                              LastName, OpenToWorkSince, Reach. With no place the pool is read first (a narrow filtered index), with a place the candidates come
--                              from the pool's home-place indexes and IX_PreferencePlace_Place.
-- Deletes: TalentPool cascades from JobPortal.Account.
-- Check: db-test-757-talent-pool.sql (the triggers, the fill, and fn_TalentPoolReach against fn_TalentReach on the reach matrix). Depends on: 674, 703, 750,
-- 753. Safe to run more than once (the fill is a MERGE). Run with sqlcmd -C -I -b.

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF OBJECT_ID(N'JobPortal.TalentPool', N'U') IS NULL
BEGIN
    CREATE TABLE JobPortal.TalentPool
    (
        AccountId       int           NOT NULL,
        FirstName       nvarchar(100) NOT NULL,
        LastName        nvarchar(100) NOT NULL,
        DioceseId       int           NULL,
        VicariateId     int           NULL,
        ParishId        int           NULL,
        IsSeekerOk      bit           NOT NULL,
        OpenToWork      bit           NOT NULL,
        OpenToWorkSince datetime2     NULL,
        CONSTRAINT PK_TalentPool PRIMARY KEY CLUSTERED (AccountId),
        CONSTRAINT FK_TalentPool_Account FOREIGN KEY (AccountId) REFERENCES JobPortal.Account (Id) ON DELETE CASCADE
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.TalentPool') AND name = N'IX_TalentPool_Listed')
    CREATE INDEX IX_TalentPool_Listed ON JobPortal.TalentPool (AccountId) INCLUDE (FirstName, LastName, DioceseId, OpenToWorkSince) WHERE IsSeekerOk = 1 AND OpenToWork = 1;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.TalentPool') AND name = N'IX_TalentPool_DioceseId')
    CREATE INDEX IX_TalentPool_DioceseId ON JobPortal.TalentPool (DioceseId) WHERE IsSeekerOk = 1 AND OpenToWork = 1 AND DioceseId IS NOT NULL;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.TalentPool') AND name = N'IX_TalentPool_VicariateId')
    CREATE INDEX IX_TalentPool_VicariateId ON JobPortal.TalentPool (VicariateId) WHERE IsSeekerOk = 1 AND OpenToWork = 1 AND VicariateId IS NOT NULL;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'JobPortal.TalentPool') AND name = N'IX_TalentPool_ParishId')
    CREATE INDEX IX_TalentPool_ParishId ON JobPortal.TalentPool (ParishId) WHERE IsSeekerOk = 1 AND OpenToWork = 1 AND ParishId IS NOT NULL;
GO

-- the account side of the pool row, in the transaction of every Account write
CREATE OR ALTER TRIGGER JobPortal.TR_Account_TalentPool ON JobPortal.Account
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM inserted)
        RETURN;
    IF NOT (UPDATE(FirstName) OR UPDATE(LastName) OR UPDATE(DioceseId) OR UPDATE(VicariateId) OR UPDATE(ParishId) OR UPDATE(PortalRole) OR UPDATE(IsActive) OR UPDATE(IsAdult))
        RETURN;

    UPDATE p
    SET FirstName = i.FirstName, LastName = i.LastName, DioceseId = i.DioceseId, VicariateId = i.VicariateId, ParishId = i.ParishId,
        IsSeekerOk = CAST(CASE WHEN i.PortalRole = 1 AND i.IsActive = 1 AND i.IsAdult = 1 THEN 1 ELSE 0 END AS bit)
    FROM JobPortal.TalentPool AS p
    JOIN inserted AS i ON i.Id = p.AccountId;

    INSERT INTO JobPortal.TalentPool (AccountId, FirstName, LastName, DioceseId, VicariateId, ParishId, IsSeekerOk, OpenToWork, OpenToWorkSince)
    SELECT i.Id, i.FirstName, i.LastName, i.DioceseId, i.VicariateId, i.ParishId,
           CAST(CASE WHEN i.PortalRole = 1 AND i.IsActive = 1 AND i.IsAdult = 1 THEN 1 ELSE 0 END AS bit), 0, NULL
    FROM inserted AS i
    WHERE NOT EXISTS (SELECT 1 FROM JobPortal.TalentPool AS p WHERE p.AccountId = i.Id);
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
    INSERT INTO JobPortal.TalentPool (AccountId, FirstName, LastName, DioceseId, VicariateId, ParishId, IsSeekerOk, OpenToWork, OpenToWorkSince)
    SELECT a.Id, a.FirstName, a.LastName, a.DioceseId, a.VicariateId, a.ParishId,
           CAST(CASE WHEN a.PortalRole = 1 AND a.IsActive = 1 AND a.IsAdult = 1 THEN 1 ELSE 0 END AS bit), i.OpenToWork, ISNULL(i.UpdatedAt, i.CreatedAt)
    FROM inserted AS i
    JOIN JobPortal.Account AS a ON a.Id = i.AccountId
    WHERE NOT EXISTS (SELECT 1 FROM JobPortal.TalentPool AS p WHERE p.AccountId = i.AccountId);
END
GO

-- the fill (and the repair on a second run): every account and its Open to Work
MERGE JobPortal.TalentPool AS p
USING (SELECT a.Id AS AccountId, a.FirstName, a.LastName, a.DioceseId, a.VicariateId, a.ParishId,
              CAST(CASE WHEN a.PortalRole = 1 AND a.IsActive = 1 AND a.IsAdult = 1 THEN 1 ELSE 0 END AS bit) AS IsSeekerOk,
              CAST(ISNULL(pr.OpenToWork, 0) AS bit) AS OpenToWork, CASE WHEN pr.AccountId IS NOT NULL THEN ISNULL(pr.UpdatedAt, pr.CreatedAt) END AS OpenToWorkSince
       FROM JobPortal.Account AS a
       LEFT JOIN JobPortal.Preference AS pr ON pr.AccountId = a.Id) AS s
ON p.AccountId = s.AccountId
WHEN MATCHED AND (p.FirstName <> s.FirstName OR p.LastName <> s.LastName OR ISNULL(p.DioceseId, -1) <> ISNULL(s.DioceseId, -1) OR ISNULL(p.VicariateId, -1) <> ISNULL(s.VicariateId, -1)
                  OR ISNULL(p.ParishId, -1) <> ISNULL(s.ParishId, -1) OR p.IsSeekerOk <> s.IsSeekerOk OR p.OpenToWork <> s.OpenToWork
                  OR ISNULL(p.OpenToWorkSince, '1900-01-01') <> ISNULL(s.OpenToWorkSince, '1900-01-01')) THEN
    UPDATE SET FirstName = s.FirstName, LastName = s.LastName, DioceseId = s.DioceseId, VicariateId = s.VicariateId, ParishId = s.ParishId, IsSeekerOk = s.IsSeekerOk,
               OpenToWork = s.OpenToWork, OpenToWorkSince = s.OpenToWorkSince
WHEN NOT MATCHED BY TARGET THEN
    INSERT (AccountId, FirstName, LastName, DioceseId, VicariateId, ParishId, IsSeekerOk, OpenToWork, OpenToWorkSince)
    VALUES (s.AccountId, s.FirstName, s.LastName, s.DioceseId, s.VicariateId, s.ParishId, s.IsSeekerOk, s.OpenToWork, s.OpenToWorkSince);
GO

-- the reach rule of fn_TalentReach over the pool (the candidates of the search; every shown row is checked again live by fn_TalentReach)
CREATE OR ALTER FUNCTION JobPortal.fn_TalentPoolReach(@AccountId int, @PlaceKind tinyint, @PlaceId int)
RETURNS TABLE
AS
RETURN
(
    WITH U AS
    (
        SELECT u.UnitKind, u.UnitId,
               CAST(COALESCE(@PlaceKind, CASE WHEN u.UnitKind = 2 THEN 1 END) AS tinyint) AS OKind,
               COALESCE(@PlaceId, CASE WHEN u.UnitKind = 2 THEN own.DioceseId END) AS OId
        FROM JobPortal.fn_PosterUnit(@AccountId) AS u
        LEFT JOIN dbo.Parish AS own ON u.UnitKind = 2 AND own.Id = u.UnitId AND own.IsDeleted = 0
        WHERE (u.UnitKind IN (1, 3) OR own.Id IS NOT NULL)
          AND (@PlaceKind IS NULL
               OR (@PlaceKind IN (1, 2, 3) AND @PlaceId IS NOT NULL
                   AND EXISTS (SELECT 1 FROM JobPortal.fn_AudiencePlaceAllowed(u.UnitKind, u.UnitId, @PlaceKind, @PlaceId))))
    ),
    C AS        -- with a place: the candidates from the pool's home-place indexes and the Places I Would Work that overlap the place
    (
        SELECT p.AccountId, CAST(1 AS tinyint) AS Reach FROM U JOIN JobPortal.TalentPool AS p ON U.OKind = 1 AND p.DioceseId = U.OId AND p.IsSeekerOk = 1 AND p.OpenToWork = 1
        UNION ALL
        SELECT p.AccountId, CAST(1 AS tinyint) FROM U JOIN JobPortal.TalentPool AS p ON U.OKind = 2 AND p.VicariateId = U.OId AND p.IsSeekerOk = 1 AND p.OpenToWork = 1
        UNION ALL
        SELECT p.AccountId, CAST(1 AS tinyint) FROM U JOIN JobPortal.TalentPool AS p ON U.OKind = 3 AND p.ParishId = U.OId AND p.IsSeekerOk = 1 AND p.OpenToWork = 1
        UNION ALL
        SELECT pp.AccountId, CAST(2 AS tinyint) FROM U CROSS APPLY JobPortal.fn_PlaceOverlap(U.OKind, U.OId) AS o
        JOIN JobPortal.PreferencePlace AS pp ON pp.PlaceKind = o.PlaceKind AND pp.PlaceId = o.PlaceId
        WHERE U.OKind IS NOT NULL
    ),
    R AS (SELECT c.AccountId, MIN(c.Reach) AS Reach FROM C AS c GROUP BY c.AccountId)
    SELECT p.AccountId, p.FirstName, p.LastName, p.OpenToWorkSince, R.Reach
    FROM U
    CROSS JOIN R
    JOIN JobPortal.TalentPool AS p ON p.AccountId = R.AccountId AND p.IsSeekerOk = 1 AND p.OpenToWork = 1
    WHERE U.OKind IS NOT NULL
      AND NOT EXISTS (SELECT 1 FROM JobPortal.InvitationBlock AS b WHERE b.SeekerAccountId = p.AccountId AND b.UnitKind = U.UnitKind AND b.UnitId = U.UnitId)
    UNION ALL
    -- no place (a Diocese or Organization Poster): the pool first, then a live home diocese or a live Place I Would Work
    SELECT p.AccountId, p.FirstName, p.LastName, p.OpenToWorkSince, CAST(CASE WHEN d.Id IS NOT NULL THEN 1 ELSE 2 END AS tinyint)
    FROM U
    CROSS JOIN JobPortal.TalentPool AS p
    LEFT JOIN dbo.Diocese AS d ON d.Id = p.DioceseId AND d.IsDeleted = 0
    WHERE U.OKind IS NULL AND p.IsSeekerOk = 1 AND p.OpenToWork = 1
      AND (d.Id IS NOT NULL
           OR EXISTS (SELECT 1 FROM JobPortal.PreferencePlace AS pp JOIN dbo.Diocese AS x ON x.Id = pp.PlaceId AND x.IsDeleted = 0 WHERE pp.AccountId = p.AccountId AND pp.PlaceKind = 1)
           OR EXISTS (SELECT 1 FROM JobPortal.PreferencePlace AS pp JOIN dbo.Vicariate AS v ON v.Id = pp.PlaceId AND v.IsDeleted = 0 JOIN dbo.Diocese AS x ON x.Id = v.DioceseId AND x.IsDeleted = 0
                      WHERE pp.AccountId = p.AccountId AND pp.PlaceKind = 2)
           OR EXISTS (SELECT 1 FROM JobPortal.PreferencePlace AS pp JOIN dbo.Parish AS pa ON pa.Id = pp.PlaceId AND pa.IsDeleted = 0 AND pa.MainParishId IS NULL
                      JOIN dbo.Diocese AS x ON x.Id = pa.DioceseId AND x.IsDeleted = 0 WHERE pp.AccountId = p.AccountId AND pp.PlaceKind = 3))
      AND NOT EXISTS (SELECT 1 FROM JobPortal.InvitationBlock AS b WHERE b.SeekerAccountId = p.AccountId AND b.UnitKind = U.UnitKind AND b.UnitId = U.UnitId)
);
GO
