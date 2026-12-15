-- Check of script 880 (Parish.usp_MinistryInterest_Manage ActionId 1, Parish.usp_CommunityDirectory_Get ActionId 4 IsMine / InterestSent):
-- every outcome, in one transaction that is rolled back.
-- Run: sqlcmd -C -I -b -i db-test-880-ministry-interest.sql   (the password through SQLCMDPASSWORD)
SET NOCOUNT ON;
BEGIN TRANSACTION;
DECLARE @r TABLE (Result int);
DECLARE @fail int = 0, @new int;

-- An active ministry or group with an active director who is a parish member. No director of the development data has a sign-in, so the test
-- links that member to an active user that has no member row (rolled back with the rest), which makes that user the leader.
DECLARE @ParishId int, @Kind tinyint, @MinistryId int, @DirectorMemberId int;
SELECT TOP (1) @ParishId = g.ParishId, @Kind = g.Kind, @MinistryId = g.Id, @DirectorMemberId = m.MemberId
FROM Parish.vw_Ministry AS g
     INNER JOIN Parish.vw_MinistryMember AS m ON m.MinistryId = g.Id AND m.Kind = g.Kind AND m.IsDeleted = 0 AND m.Status = 1 AND m.ManagementRoleId = 1
     INNER JOIN Parish.Member AS pm ON pm.Id = m.MemberId AND pm.IsDeleted = 0
WHERE g.Kind IN (1, 4) AND g.IsDeleted = 0 AND g.IsActive = 1
ORDER BY g.Id;
DECLARE @LeaderUserId int = (SELECT TOP (1) u.Id FROM dbo.UserDetails AS u WHERE u.IsDeleted = 0 AND u.IsActive = 1
                               AND NOT EXISTS (SELECT 1 FROM Parish.Member AS x WHERE x.UserId = u.Id) ORDER BY u.Id DESC);
UPDATE Parish.Member SET UserId = @LeaderUserId WHERE Id = @DirectorMemberId;
DECLARE @UserId int = (SELECT TOP (1) u.Id FROM dbo.UserDetails AS u WHERE u.IsDeleted = 0 AND u.IsActive = 1 AND u.Id <> @LeaderUserId
                         AND NOT EXISTS (SELECT 1 FROM Parish.vw_MinistryMember AS m LEFT JOIN Parish.Member AS pm ON pm.Id = m.MemberId
                                         LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = m.ReligiousPersonId
                                         WHERE m.MinistryId = @MinistryId AND m.Kind = @Kind AND m.IsDeleted = 0
                                           AND (m.UserId = u.Id OR pm.UserId = u.Id OR rp.UserId = u.Id))
                         AND NOT EXISTS (SELECT 1 FROM Parish.MinistryInterest AS i WHERE i.UserId = u.Id AND i.Kind = @Kind AND i.MinistryId = @MinistryId)
                       ORDER BY u.Id);
IF @MinistryId IS NULL OR @UserId IS NULL OR @LeaderUserId IS NULL BEGIN PRINT 'FAIL no test data'; SET @fail += 1; END

-- 1 send with a note -> the new id; one conversation to the leader, its message, a notification to the leader
INSERT @r EXEC Parish.usp_MinistryInterest_Manage @ActionId = 1, @ParishId = @ParishId, @UserId = @UserId, @Kind = @Kind, @MinistryId = @MinistryId, @Note = N'  Zz free on weekday mornings  ';
SELECT TOP (1) @new = Result FROM @r; DELETE @r;
IF ISNULL(@new, 0) <= 0 BEGIN PRINT 'FAIL send'; SET @fail += 1; END
DECLARE @ConversationId int = (SELECT ConversationId FROM Parish.MinistryInterest WHERE Id = @new);
IF NOT EXISTS (SELECT 1 FROM Parish.Conversation WHERE Id = @ConversationId AND MemberUserId = @UserId AND RecipientUserId = @LeaderUserId AND Subject LIKE N'Interested in %')
    BEGIN PRINT 'FAIL conversation'; SET @fail += 1; END
IF NOT EXISTS (SELECT 1 FROM Parish.ConversationMessage WHERE ConversationId = @ConversationId AND FromUserId = @UserId AND Body = N'Zz free on weekday mornings')
    BEGIN PRINT 'FAIL message (trimmed note)'; SET @fail += 1; END
IF NOT EXISTS (SELECT 1 FROM Parish.Notification WHERE ToUserId = @LeaderUserId AND FromUserId = @UserId AND Content = N'Zz free on weekday mornings')
    BEGIN PRINT 'FAIL notification'; SET @fail += 1; END
IF (SELECT Note FROM Parish.MinistryInterest WHERE Id = @new) <> N'Zz free on weekday mornings' BEGIN PRINT 'FAIL stored note'; SET @fail += 1; END

-- 1 send again -> -1 already sent, nothing more written
DECLARE @conversations int = (SELECT COUNT(1) FROM Parish.Conversation WHERE MemberUserId = @UserId);
INSERT @r EXEC Parish.usp_MinistryInterest_Manage @ActionId = 1, @ParishId = @ParishId, @UserId = @UserId, @Kind = @Kind, @MinistryId = @MinistryId;
IF (SELECT TOP (1) Result FROM @r) <> -1 BEGIN PRINT 'FAIL already sent'; SET @fail += 1; END DELETE @r;
IF (SELECT COUNT(1) FROM Parish.Conversation WHERE MemberUserId = @UserId) <> @conversations BEGIN PRINT 'FAIL second conversation'; SET @fail += 1; END

-- 1 by the leader -> -2 already serving
INSERT @r EXEC Parish.usp_MinistryInterest_Manage @ActionId = 1, @ParishId = @ParishId, @UserId = @LeaderUserId, @Kind = @Kind, @MinistryId = @MinistryId;
IF (SELECT TOP (1) Result FROM @r) <> -2 BEGIN PRINT 'FAIL already serving'; SET @fail += 1; END DELETE @r;

-- 1 unknown ministry, another parish, a council kind -> 0
INSERT @r EXEC Parish.usp_MinistryInterest_Manage @ActionId = 1, @ParishId = @ParishId, @UserId = @UserId, @Kind = @Kind, @MinistryId = 999999;
IF (SELECT TOP (1) Result FROM @r) <> 0 BEGIN PRINT 'FAIL unknown ministry'; SET @fail += 1; END DELETE @r;
INSERT @r EXEC Parish.usp_MinistryInterest_Manage @ActionId = 1, @ParishId = -1, @UserId = @UserId, @Kind = @Kind, @MinistryId = @MinistryId;
IF (SELECT TOP (1) Result FROM @r) <> 0 BEGIN PRINT 'FAIL other parish'; SET @fail += 1; END DELETE @r;
INSERT @r EXEC Parish.usp_MinistryInterest_Manage @ActionId = 1, @ParishId = @ParishId, @UserId = @UserId, @Kind = 2, @MinistryId = @MinistryId;
IF (SELECT TOP (1) Result FROM @r) <> 0 BEGIN PRINT 'FAIL council kind'; SET @fail += 1; END DELETE @r;

-- 1 without a note -> the default body
DECLARE @Other int = (SELECT TOP (1) g.Id FROM Parish.vw_Ministry AS g WHERE g.ParishId = @ParishId AND g.Kind = @Kind AND g.IsDeleted = 0 AND g.IsActive = 1 AND g.Id <> @MinistryId
                        AND NOT EXISTS (SELECT 1 FROM Parish.vw_MinistryMember AS m LEFT JOIN Parish.Member AS pm ON pm.Id = m.MemberId LEFT JOIN dbo.ReligiousPerson AS rp ON rp.Id = m.ReligiousPersonId
                                        WHERE m.MinistryId = g.Id AND m.Kind = g.Kind AND m.IsDeleted = 0 AND (m.UserId = @UserId OR pm.UserId = @UserId OR rp.UserId = @UserId))
                        AND NOT EXISTS (SELECT 1 FROM Parish.MinistryInterest AS i WHERE i.UserId = @UserId AND i.Kind = g.Kind AND i.MinistryId = g.Id)
                      ORDER BY g.Id);
IF @Other IS NOT NULL
BEGIN
    INSERT @r EXEC Parish.usp_MinistryInterest_Manage @ActionId = 1, @ParishId = @ParishId, @UserId = @UserId, @Kind = @Kind, @MinistryId = @Other, @Note = N'   ';
    SELECT TOP (1) @new = Result FROM @r; DELETE @r;
    IF NOT EXISTS (SELECT 1 FROM Parish.MinistryInterest AS i JOIN Parish.ConversationMessage AS cm ON cm.ConversationId = i.ConversationId
                   WHERE i.Id = @new AND i.Note IS NULL AND cm.Body LIKE N'I would like to learn more about %.')
        BEGIN PRINT 'FAIL default body'; SET @fail += 1; END
END
ELSE PRINT 'SKIP default body (no second ministry)';

-- Get 4 (two result sets, so shown rather than captured): the sender's row of the ministry shows InterestSent 1, the leader's IsMine 1
DECLARE @Name nvarchar(100) = (SELECT Name FROM Parish.vw_Ministry WHERE Id = @MinistryId AND Kind = @Kind);
EXEC Parish.usp_CommunityDirectory_Get @ActionId = 4, @ParishId = @ParishId, @Kind = @Kind, @Search = @Name, @PageNumber = 1, @PageSize = 5, @UserId = @UserId;
EXEC Parish.usp_CommunityDirectory_Get @ActionId = 4, @ParishId = @ParishId, @Kind = @Kind, @Search = @Name, @PageNumber = 1, @PageSize = 5, @UserId = @LeaderUserId;

ROLLBACK TRANSACTION;

-- An unknown ActionId throws 50001 (outside the transaction: XACT_ABORT ends the batch's transaction).
BEGIN TRY
    EXEC Parish.usp_MinistryInterest_Manage @ActionId = 2, @ParishId = 1, @UserId = 1;
    PRINT 'FAIL unknown ActionId did not throw'; SET @fail += 1;
END TRY
BEGIN CATCH
    IF ERROR_NUMBER() <> 50001 BEGIN PRINT 'FAIL unknown ActionId error'; SET @fail += 1; END
END CATCH

IF @fail = 0 PRINT 'PASS db-test-880 (all outcomes)'; ELSE PRINT CONCAT('FAILED: ', @fail);
