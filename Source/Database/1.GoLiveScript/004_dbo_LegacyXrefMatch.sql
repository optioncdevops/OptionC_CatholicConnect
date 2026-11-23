-- One-time (owner decision O17, 2026-11-23; replaces 003_dbo_LegacyLinkMatch.sql, which wrote dbo.Parish.LegacyParishId, a column script 2.Script/156
-- removed): maps the EXISTING dioceses, parishes and diocese accounts of Catholic Connect to the legacy OptionC database, once, into the cross-reference
-- tables dbo.LegacyDioceseXref, dbo.LegacyParishXref and dbo.LegacyUserXref, and ends with ONE merged map of every diocese with its parishes and accounts.
-- New dioceses, parishes and accounts are linked by the APIs themselves (legacy CatholicConnectSync endpoints); this script is only for the rows that existed
-- before. Run by hand by the administrator, after a backup, after 2.Script/156 is applied, on the server that holds BOTH databases:
--   sqlcmd -S <server> -d <Catholic Connect database> -E -C -I -b -i 004_dbo_LegacyXrefMatch.sql -v LegacyDatabase="optionccom" Apply="0"
-- Apply="0" (always first) only reports; Apply="1" also writes the three cross-reference tables for the rows matched below, in one transaction. The legacy
-- database is read with three-part names inside this one script only (no synonym, no object is created, nothing is written to the legacy database).
-- Rules (exact match after trimming, case-insensitive, accents significant):
--   Diocese: a live Catholic Connect diocese whose Name equals the DioName or the DioShortName of exactly ONE live legacy diocese, that legacy diocese matching
--            no other Catholic Connect diocese and not linked to another one already. A diocese linked already keeps its link. The legacy DioName holds at most
--            50 characters, so a longer name never matches.
--   Parish:  in a linked or matched diocese, a live main parish (MainParishId IS NULL) without a link whose Name equals the ParishName of exactly ONE live parish
--            of that legacy diocese (Diocese.ParishList), that legacy parish matching no other parish and not linked already. Legacy parish ids are negative.
--   Account: in a linked or matched diocese, a live, active, unlocked account with Diocese portal access (dbo.UserDetails.HasDiocesePortalAccess = 1)
--            without a login in use whose e-mail equals the UserName of exactly ONE usable legacy login of that legacy diocese (Diocese.Users not deleted,
--            login not disabled, with a site-1 Access.SiteLogins row), that login matching no other account and not linked already. The work e-mail is NOT
--            used (security review 2026-11-23: an e-mail typed into a legacy profile proves nothing); review every matched row before Apply = 1, because the
--            account then acts as that person's legacy login (and keeps that person's legacy password and school groups). The account then acts as
--            that person's own legacy login with its own legacy school groups. An account that is not matched gets its own NEW legacy login the first time it
--            opens a school page (the Diocese API's forwarder); nothing has to be done for it here.
-- The trimmed, upper-cased comparisons put functions on columns on purpose (a one-time administrator script over a few thousand rows; accepted).
-- The lists of this script name dioceses, parishes, accounts and legacy logins: they are for the administrator's console only; do not paste them into a
-- document.
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @Apply bit = $(Apply);

IF OBJECT_ID(N'tempdb..#Diocese') IS NOT NULL DROP TABLE #Diocese;
IF OBJECT_ID(N'tempdb..#Parish') IS NOT NULL DROP TABLE #Parish;
IF OBJECT_ID(N'tempdb..#Account') IS NOT NULL DROP TABLE #Account;

-- ===== dioceses =====
SELECT d.Id, d.Name, x.LegacyDioceseId AS LinkedLegacyDioceseId,
       c.Candidates, c.LegacyDioceseId AS CandidateLegacyDioceseId, CAST(NULL AS int) AS MatchedLegacyDioceseId, CAST(NULL AS varchar(20)) AS Outcome
INTO #Diocese
FROM dbo.Diocese AS d
LEFT JOIN dbo.LegacyDioceseXref AS x ON x.DioceseId = d.Id
OUTER APPLY (SELECT COUNT(*) AS Candidates, MIN(l.DioceseID) AS LegacyDioceseId
             FROM [$(LegacyDatabase)].dbo.Diocese AS l
             WHERE ISNULL(l.IsDeleted, 0) = 0
               AND (UPPER(LTRIM(RTRIM(l.DioName))) COLLATE DATABASE_DEFAULT = UPPER(LTRIM(RTRIM(d.Name))) COLLATE DATABASE_DEFAULT
                    OR UPPER(LTRIM(RTRIM(l.DioShortName))) COLLATE DATABASE_DEFAULT = UPPER(LTRIM(RTRIM(d.Name))) COLLATE DATABASE_DEFAULT)) AS c
WHERE d.IsDeleted = 0;

UPDATE #Diocese SET Outcome = 'linked', MatchedLegacyDioceseId = LinkedLegacyDioceseId WHERE LinkedLegacyDioceseId IS NOT NULL;
UPDATE #Diocese SET Outcome = 'unmatched' WHERE Outcome IS NULL AND Candidates = 0;
UPDATE #Diocese SET Outcome = 'ambiguous' WHERE Outcome IS NULL AND Candidates > 1;
UPDATE x SET Outcome = 'ambiguous'
FROM #Diocese AS x
WHERE x.Outcome IS NULL
  AND (EXISTS (SELECT 1 FROM #Diocese AS y WHERE y.Id <> x.Id AND y.Candidates = 1 AND y.CandidateLegacyDioceseId = x.CandidateLegacyDioceseId AND y.LinkedLegacyDioceseId IS NULL)
       OR EXISTS (SELECT 1 FROM dbo.LegacyDioceseXref AS o WHERE o.DioceseId <> x.Id AND o.LegacyDioceseId = x.CandidateLegacyDioceseId));
UPDATE #Diocese SET Outcome = 'matched', MatchedLegacyDioceseId = CandidateLegacyDioceseId WHERE Outcome IS NULL;

PRINT N'=== Dioceses: counts by outcome (linked = already linked, matched = one legacy diocese by name, unmatched, ambiguous) ===';
SELECT Outcome, COUNT(*) AS Dioceses FROM #Diocese GROUP BY Outcome ORDER BY Outcome;

PRINT N'=== Legacy dioceses matched by no Catholic Connect diocese (live ones) ===';
SELECT l.DioceseID AS LegacyDioceseId, l.DioName, l.DioShortName
FROM [$(LegacyDatabase)].dbo.Diocese AS l
WHERE ISNULL(l.IsDeleted, 0) = 0 AND NOT EXISTS (SELECT 1 FROM #Diocese AS x WHERE x.MatchedLegacyDioceseId = l.DioceseID)
ORDER BY l.DioName, l.DioceseID;

-- ===== parishes of the linked or matched dioceses =====
SELECT p.Id, p.DioceseId, p.Name, x.MatchedLegacyDioceseId AS LegacyDioceseId, px.LegacyParishId AS LinkedLegacyParishId,
       c.Candidates, c.LegacyParishId AS CandidateLegacyParishId, CAST(NULL AS int) AS MatchedLegacyParishId, CAST(NULL AS varchar(20)) AS Outcome
INTO #Parish
FROM dbo.Parish AS p
JOIN #Diocese AS x ON x.Id = p.DioceseId AND x.MatchedLegacyDioceseId IS NOT NULL
LEFT JOIN dbo.LegacyParishXref AS px ON px.ParishId = p.Id
OUTER APPLY (SELECT COUNT(*) AS Candidates, MIN(l.ID) AS LegacyParishId
             FROM [$(LegacyDatabase)].Diocese.ParishList AS l
             WHERE l.DioID = x.MatchedLegacyDioceseId AND l.IsDeleted = 0
               AND UPPER(LTRIM(RTRIM(l.ParishName))) COLLATE DATABASE_DEFAULT = UPPER(LTRIM(RTRIM(p.Name))) COLLATE DATABASE_DEFAULT) AS c
WHERE p.IsDeleted = 0 AND p.MainParishId IS NULL;

UPDATE #Parish SET Outcome = 'linked', MatchedLegacyParishId = LinkedLegacyParishId WHERE LinkedLegacyParishId IS NOT NULL;
UPDATE #Parish SET Outcome = 'unmatched' WHERE Outcome IS NULL AND Candidates = 0;
UPDATE #Parish SET Outcome = 'ambiguous' WHERE Outcome IS NULL AND Candidates > 1;
UPDATE x SET Outcome = 'ambiguous'
FROM #Parish AS x
WHERE x.Outcome IS NULL
  AND (EXISTS (SELECT 1 FROM #Parish AS y WHERE y.Id <> x.Id AND y.Candidates = 1 AND y.CandidateLegacyParishId = x.CandidateLegacyParishId AND y.LinkedLegacyParishId IS NULL)
       OR EXISTS (SELECT 1 FROM dbo.LegacyParishXref AS o WHERE o.ParishId <> x.Id AND o.LegacyParishId = x.CandidateLegacyParishId));
UPDATE #Parish SET Outcome = 'matched', MatchedLegacyParishId = CandidateLegacyParishId WHERE Outcome IS NULL;

PRINT N'=== Parishes (of linked or matched dioceses): counts by outcome ===';
SELECT Outcome, COUNT(*) AS Parishes FROM #Parish GROUP BY Outcome ORDER BY Outcome;

-- ===== diocese accounts of the linked or matched dioceses =====
SELECT u.Id, u.DioceseId, u.Email, u.FirstName, u.LastName, x.MatchedLegacyDioceseId AS LegacyDioceseId,
       CASE WHEN ux.LegacyDioceseId = x.MatchedLegacyDioceseId AND ux.DisabledAt IS NULL THEN ux.LegacySiteLoginId END AS LinkedLegacySiteLoginId,
       c.Candidates, c.SiteLoginId AS CandidateSiteLoginId, c.LegacyUserId AS CandidateLegacyUserId,
       CAST(NULL AS int) AS MatchedSiteLoginId, CAST(NULL AS int) AS MatchedLegacyUserId, CAST(NULL AS varchar(20)) AS Outcome
INTO #Account
FROM dbo.UserDetails AS u
JOIN #Diocese AS x ON x.Id = u.DioceseId AND x.MatchedLegacyDioceseId IS NOT NULL
LEFT JOIN dbo.LegacyUserXref AS ux ON ux.UserId = u.Id
OUTER APPLY (SELECT COUNT(DISTINCT m.SiteLoginID) AS Candidates, MIN(m.SiteLoginID) AS SiteLoginId, MIN(m.UserID) AS LegacyUserId
             FROM (SELECT sl.SiteLoginID, lu.ID AS UserID
                   FROM [$(LegacyDatabase)].Diocese.Users AS lu
                   JOIN [$(LegacyDatabase)].Access.SiteLogins AS sl ON sl.UserID = lu.ID AND sl.SiteID = 1
                   WHERE lu.DioID = x.MatchedLegacyDioceseId AND ISNULL(lu.IsDeleted, 0) = 0 AND ISNULL(lu.IsLoginDisabled, 0) = 0
                     AND UPPER(LTRIM(RTRIM(lu.UserName))) COLLATE DATABASE_DEFAULT = UPPER(LTRIM(RTRIM(u.Email))) COLLATE DATABASE_DEFAULT) AS m) AS c
WHERE u.IsDeleted = 0 AND u.IsActive = 1 AND u.IsLocked = 0 AND u.HasDiocesePortalAccess = 1;

UPDATE #Account SET Outcome = 'linked', MatchedSiteLoginId = LinkedLegacySiteLoginId WHERE LinkedLegacySiteLoginId IS NOT NULL;
UPDATE #Account SET Outcome = 'unmatched' WHERE Outcome IS NULL AND Candidates = 0;
UPDATE #Account SET Outcome = 'ambiguous' WHERE Outcome IS NULL AND Candidates > 1;
UPDATE x SET Outcome = 'ambiguous'
FROM #Account AS x
WHERE x.Outcome IS NULL
  AND (EXISTS (SELECT 1 FROM #Account AS y WHERE y.Id <> x.Id AND y.Candidates = 1 AND y.CandidateSiteLoginId = x.CandidateSiteLoginId AND y.LinkedLegacySiteLoginId IS NULL)
       OR EXISTS (SELECT 1 FROM dbo.LegacyUserXref AS o WHERE o.UserId <> x.Id AND o.LegacySiteLoginId = x.CandidateSiteLoginId));
UPDATE #Account SET Outcome = 'matched', MatchedSiteLoginId = CandidateSiteLoginId, MatchedLegacyUserId = CandidateLegacyUserId WHERE Outcome IS NULL;

PRINT N'=== Diocese accounts (of linked or matched dioceses): counts by outcome (unmatched = gets a new legacy login on its first school page) ===';
SELECT Outcome, COUNT(*) AS Accounts FROM #Account GROUP BY Outcome ORDER BY Outcome;

-- ===== write =====
IF @Apply = 1
BEGIN
    BEGIN TRANSACTION;

    INSERT INTO dbo.LegacyDioceseXref (DioceseId, LegacyDioceseId)
    SELECT x.Id, x.MatchedLegacyDioceseId
    FROM #Diocese AS x
    WHERE x.Outcome = 'matched'
      AND NOT EXISTS (SELECT 1 FROM dbo.LegacyDioceseXref AS o WHERE o.DioceseId = x.Id OR o.LegacyDioceseId = x.MatchedLegacyDioceseId);
    PRINT CONCAT(N'Apply = 1: ', @@ROWCOUNT, N' diocese link(s) written to dbo.LegacyDioceseXref.');

    INSERT INTO dbo.LegacyParishXref (ParishId, LegacyParishId)
    SELECT x.Id, x.MatchedLegacyParishId
    FROM #Parish AS x
    WHERE x.Outcome = 'matched'
      AND NOT EXISTS (SELECT 1 FROM dbo.LegacyParishXref AS o WHERE o.ParishId = x.Id OR o.LegacyParishId = x.MatchedLegacyParishId);
    PRINT CONCAT(N'Apply = 1: ', @@ROWCOUNT, N' parish link(s) written to dbo.LegacyParishXref.');

    -- an account that had a login of another legacy diocese, or a disabled one, gets the matched login instead
    DELETE o
    FROM dbo.LegacyUserXref AS o
    JOIN #Account AS x ON x.Id = o.UserId AND x.Outcome = 'matched';

    INSERT INTO dbo.LegacyUserXref (UserId, LegacyDioceseId, LegacySiteLoginId, LegacyUserId)
    SELECT x.Id, x.LegacyDioceseId, x.MatchedSiteLoginId, x.MatchedLegacyUserId
    FROM #Account AS x
    WHERE x.Outcome = 'matched'
      AND NOT EXISTS (SELECT 1 FROM dbo.LegacyUserXref AS o WHERE o.LegacySiteLoginId = x.MatchedSiteLoginId);
    PRINT CONCAT(N'Apply = 1: ', @@ROWCOUNT, N' account login(s) written to dbo.LegacyUserXref.');

    COMMIT TRANSACTION;
END
ELSE
    PRINT N'Apply = 0: report only, nothing was written.';

-- ===== the merged map: every diocese with its parishes and accounts, Catholic Connect next to the legacy =====
-- One row per diocese (RowType Diocese), then its parishes (Parish) and its diocese accounts (Account). Outcome: linked (stored before this run), matched (by this
-- run: stored when Apply = 1), unmatched, ambiguous. LegacyId is the legacy diocese id, the legacy parish id (negative) or the account's SiteLoginID.
PRINT N'=== Merged map: diocese -> parishes -> accounts (Catholic Connect | legacy) ===';
SELECT m.DioceseId, m.DioceseName, m.LegacyDioceseId, m.RowType, m.Id AS CatholicConnectId, m.Name AS CatholicConnectName, m.Email,
       m.LegacyId, COALESCE(ld.DioName, lp.ParishName, lu.UserName) AS LegacyName, m.Outcome
FROM (SELECT d.Id AS DioceseId, d.Name AS DioceseName, d.MatchedLegacyDioceseId AS LegacyDioceseId, 1 AS SortOrder, 'Diocese' AS RowType,
             d.Id, d.Name, CAST(NULL AS nvarchar(255)) AS Email, d.MatchedLegacyDioceseId AS LegacyId, d.Outcome
      FROM #Diocese AS d
      UNION ALL
      SELECT d.Id, d.Name, d.MatchedLegacyDioceseId, 2, 'Parish', p.Id, p.Name, NULL, p.MatchedLegacyParishId, p.Outcome
      FROM #Parish AS p JOIN #Diocese AS d ON d.Id = p.DioceseId
      UNION ALL
      SELECT d.Id, d.Name, d.MatchedLegacyDioceseId, 3, 'Account', a.Id, CONCAT(a.FirstName, N' ', a.LastName), a.Email, a.MatchedSiteLoginId, a.Outcome
      FROM #Account AS a JOIN #Diocese AS d ON d.Id = a.DioceseId) AS m
LEFT JOIN [$(LegacyDatabase)].dbo.Diocese AS ld ON m.RowType = 'Diocese' AND ld.DioceseID = m.LegacyId
LEFT JOIN [$(LegacyDatabase)].Diocese.ParishList AS lp ON m.RowType = 'Parish' AND lp.ID = m.LegacyId
LEFT JOIN [$(LegacyDatabase)].Access.SiteLogins AS sl ON m.RowType = 'Account' AND sl.SiteLoginID = m.LegacyId
LEFT JOIN [$(LegacyDatabase)].Diocese.Users AS lu ON lu.ID = sl.UserID
ORDER BY m.DioceseName, m.DioceseId, m.SortOrder, m.Name, m.Id;

DROP TABLE #Account;
DROP TABLE #Parish;
DROP TABLE #Diocese;
