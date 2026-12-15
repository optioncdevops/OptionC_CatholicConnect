-- Phase 11 (chat history and thumbs): behaviour test of AIAssistant.usp_Chat_Manage actions 4, 5, 9, 10, 11 (rename, archive, search, thumbs, favorites).
-- The two statistics data tools are covered by ../phase-8-data-tools (db-test-datatools.ps1).
-- RUN ONLY ON A SCRATCH DATABASE (name ends in _scratch) that has the AIAssistant scripts 001-026 and db-fixture-portal-tables.sql applied:
--   sqlcmd -S .\SQLEXPRESS -E -C -I -d <name>_scratch -b -i db-test-history-statistics.sql
-- Everything runs in one transaction that is rolled back at the end; each check prints PASS or FAIL and a final FAIL raises an error.
SET NOCOUNT ON;
IF RIGHT(DB_NAME(), 8) <> N'_scratch' THROW 50000, 'Refused: this test runs only on a database whose name ends in _scratch.', 1;
DECLARE @Fail int = 0;
BEGIN TRANSACTION;

DECLARE @DioceseId int, @ParishId int, @RoleId int = 1, @UserId int, @OtherUserId int, @AccountId int;
INSERT INTO dbo.Diocese (Name, TimeZoneId) VALUES (N'Test Diocese', N'UTC');
SET @DioceseId = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, City, StateId, Mobile) VALUES (@DioceseId, N'T1', N'Test Parish', N'City', 1, N'1');
SET @ParishId = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, FirstName, PrimaryRoleId) VALUES (@DioceseId, @ParishId, N'a@test.invalid', N'A', @RoleId);
SET @UserId = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, FirstName, PrimaryRoleId) VALUES (@DioceseId, @ParishId, N'b@test.invalid', N'B', @RoleId);
SET @OtherUserId = SCOPE_IDENTITY();
INSERT INTO AIAssistant.TenantAiAccount (TenantType, DioceseId, ParishId) VALUES (2, @DioceseId, @ParishId);
SET @AccountId = SCOPE_IDENTITY();

DECLARE @Conv TABLE (Id bigint);
INSERT INTO @Conv EXEC AIAssistant.usp_Chat_Manage @ActionId = 1, @AccountId = @AccountId, @UserId = @UserId, @Language = N'en', @Title = N'Parish picnic plan';
DECLARE @C1 bigint = (SELECT TOP (1) Id FROM @Conv);
DECLARE @Msg TABLE (Id bigint);
INSERT INTO @Msg EXEC AIAssistant.usp_Chat_Manage @ActionId = 2, @ConversationId = @C1, @AccountId = @AccountId, @UserId = @UserId, @Role = 1, @Content = N'hello';
DELETE FROM @Msg;
INSERT INTO @Msg EXEC AIAssistant.usp_Chat_Manage @ActionId = 2, @ConversationId = @C1, @AccountId = @AccountId, @UserId = @UserId, @Role = 2, @Content = N'answer';
DECLARE @A1 bigint = (SELECT TOP (1) Id FROM @Msg);

DECLARE @R TABLE (Affected int);

-- rename: owner succeeds, another user does not
DELETE FROM @R; INSERT INTO @R EXEC AIAssistant.usp_Chat_Manage @ActionId = 9, @ConversationId = @C1, @AccountId = @AccountId, @UserId = @UserId, @Title = N'Renamed chat';
IF (SELECT Affected FROM @R) = 1 AND (SELECT Title FROM AIAssistant.Conversation WHERE Id = @C1) = N'Renamed chat' PRINT 'PASS rename by the owner' ELSE BEGIN PRINT 'FAIL rename by the owner'; SET @Fail += 1; END;
DELETE FROM @R; INSERT INTO @R EXEC AIAssistant.usp_Chat_Manage @ActionId = 9, @ConversationId = @C1, @AccountId = @AccountId, @UserId = @OtherUserId, @Title = N'Stolen';
IF (SELECT Affected FROM @R) = 0 AND (SELECT Title FROM AIAssistant.Conversation WHERE Id = @C1) = N'Renamed chat' PRINT 'PASS rename by someone else changes nothing' ELSE BEGIN PRINT 'FAIL rename by someone else'; SET @Fail += 1; END;

-- thumbs: down with a reason, then up (reason dropped), then cleared; a user-role message or a stranger gets 0
DELETE FROM @R; INSERT INTO @R EXEC AIAssistant.usp_Chat_Manage @ActionId = 11, @MessageId = @A1, @AccountId = @AccountId, @UserId = @UserId, @Rating = 2, @Title = N'Wrong answer';
IF (SELECT Affected FROM @R) = 1 AND EXISTS (SELECT 1 FROM AIAssistant.MessageFeedback WHERE MessageId = @A1 AND UserId = @UserId AND Rating = 2 AND Comment = N'Wrong answer') PRINT 'PASS thumbs down with a reason' ELSE BEGIN PRINT 'FAIL thumbs down'; SET @Fail += 1; END;
DELETE FROM @R; INSERT INTO @R EXEC AIAssistant.usp_Chat_Manage @ActionId = 11, @MessageId = @A1, @AccountId = @AccountId, @UserId = @UserId, @Rating = 1, @Title = N'ignored';
IF (SELECT COUNT(1) FROM AIAssistant.MessageFeedback WHERE MessageId = @A1) = 1 AND EXISTS (SELECT 1 FROM AIAssistant.MessageFeedback WHERE MessageId = @A1 AND Rating = 1 AND Comment IS NULL) PRINT 'PASS thumbs up replaces the rating (one row, no reason)' ELSE BEGIN PRINT 'FAIL thumbs up'; SET @Fail += 1; END;
-- action 4 returns the rating of the user
DECLARE @Seen TABLE (Id bigint, Role tinyint, Content nvarchar(max), CreatedAt datetime2, ChoicesJson nvarchar(max), ExtrasJson nvarchar(max), Rating tinyint);
INSERT INTO @Seen EXEC AIAssistant.usp_Chat_Manage @ActionId = 4, @ConversationId = @C1, @AccountId = @AccountId, @UserId = @UserId, @PageSize = 10;
IF (SELECT Rating FROM @Seen WHERE Id = @A1) = 1 PRINT 'PASS messages carry the rating' ELSE BEGIN PRINT 'FAIL messages carry the rating'; SET @Fail += 1; END;
DELETE FROM @R; INSERT INTO @R EXEC AIAssistant.usp_Chat_Manage @ActionId = 11, @MessageId = @A1, @AccountId = @AccountId, @UserId = @OtherUserId, @Rating = 1;
IF (SELECT Affected FROM @R) = 0 PRINT 'PASS a stranger cannot rate' ELSE BEGIN PRINT 'FAIL a stranger can rate'; SET @Fail += 1; END;
DELETE FROM @R; INSERT INTO @R EXEC AIAssistant.usp_Chat_Manage @ActionId = 11, @MessageId = @A1, @AccountId = @AccountId, @UserId = @UserId, @Rating = 0;
IF (SELECT Affected FROM @R) = 1 AND NOT EXISTS (SELECT 1 FROM AIAssistant.MessageFeedback WHERE MessageId = @A1) PRINT 'PASS rating 0 clears' ELSE BEGIN PRINT 'FAIL rating 0'; SET @Fail += 1; END;

-- favorites: star, unstar, someone else cannot star, favorites sort first and can be listed alone
DELETE FROM @R; INSERT INTO @R EXEC AIAssistant.usp_Chat_Manage @ActionId = 12, @ConversationId = @C1, @AccountId = @AccountId, @UserId = @UserId, @IsFavorite = 1;
IF (SELECT Affected FROM @R) = 1 AND (SELECT IsFavorite FROM AIAssistant.Conversation WHERE Id = @C1) = 1 PRINT 'PASS star a chat' ELSE BEGIN PRINT 'FAIL star'; SET @Fail += 1; END;
DELETE FROM @R; INSERT INTO @R EXEC AIAssistant.usp_Chat_Manage @ActionId = 12, @ConversationId = @C1, @AccountId = @AccountId, @UserId = @OtherUserId, @IsFavorite = 0;
IF (SELECT Affected FROM @R) = 0 AND (SELECT IsFavorite FROM AIAssistant.Conversation WHERE Id = @C1) = 1 PRINT 'PASS someone else cannot change the star' ELSE BEGIN PRINT 'FAIL star by someone else'; SET @Fail += 1; END;
DECLARE @C2 bigint; DELETE FROM @Conv; INSERT INTO @Conv EXEC AIAssistant.usp_Chat_Manage @ActionId = 1, @AccountId = @AccountId, @UserId = @UserId, @Language = N'en', @Title = N'Newer chat'; SET @C2 = (SELECT TOP (1) Id FROM @Conv);
PRINT 'INFO list favorites first (Renamed chat before Newer chat, MessageCount 2 and 0):'; EXEC AIAssistant.usp_Chat_Manage @ActionId = 5, @AccountId = @AccountId, @UserId = @UserId, @PageNumber = 1, @PageSize = 10;
PRINT 'INFO list favorites only (one row, TotalCount 1 expected):'; EXEC AIAssistant.usp_Chat_Manage @ActionId = 5, @AccountId = @AccountId, @UserId = @UserId, @PageNumber = 1, @PageSize = 10, @FavoritesOnly = 1;
DELETE FROM @R; INSERT INTO @R EXEC AIAssistant.usp_Chat_Manage @ActionId = 12, @ConversationId = @C1, @AccountId = @AccountId, @UserId = @UserId, @IsFavorite = 0;
IF (SELECT IsFavorite FROM AIAssistant.Conversation WHERE Id = @C1) = 0 PRINT 'PASS unstar a chat' ELSE BEGIN PRINT 'FAIL unstar'; SET @Fail += 1; END;

-- list (action 5 returns two result sets, so it is shown, not captured): the chat is found by a part of its title, then archive hides it
PRINT 'INFO list with Search = Renamed (one row, TotalCount 1 expected):';
EXEC AIAssistant.usp_Chat_Manage @ActionId = 5, @AccountId = @AccountId, @UserId = @UserId, @PageNumber = 1, @PageSize = 10, @Search = N'Renamed';
DELETE FROM @R; INSERT INTO @R EXEC AIAssistant.usp_Chat_Manage @ActionId = 10, @ConversationId = @C1, @AccountId = @AccountId, @UserId = @UserId;
IF (SELECT Affected FROM @R) = 1 AND (SELECT IsDeleted FROM AIAssistant.Conversation WHERE Id = @C1) = 1 PRINT 'PASS archive hides the chat' ELSE BEGIN PRINT 'FAIL archive'; SET @Fail += 1; END;
DELETE FROM @R; INSERT INTO @R EXEC AIAssistant.usp_Chat_Manage @ActionId = 9, @ConversationId = @C1, @AccountId = @AccountId, @UserId = @UserId, @Title = N'After archive';
IF (SELECT Affected FROM @R) = 0 PRINT 'PASS an archived chat cannot be renamed' ELSE BEGIN PRINT 'FAIL archived rename'; SET @Fail += 1; END;

ROLLBACK TRANSACTION;
IF @Fail > 0 THROW 50001, 'At least one check failed.', 1;
PRINT 'ALL PASS';
