-- Check of script 868 (the pastor message on the Parish page for everyone, owner request 2026-12-11): Parish.usp_ParishProfile_Manage ActionId 1 ends with
-- result set 8, the pastor message of the parish (Message, ChangedAt; no row when none is saved or it is blank). A T-SQL batch cannot capture the eighth
-- result set of a procedure, so checks 1 to 4 read the procedure text and checks 5 to 7 run the same read on a message written inside a transaction that is
-- rolled back at the end, so nothing stays changed. The result sets themselves were read through SqlClient when the script was applied (2026-12-11).
-- Run on the development database after script 868 (connection values only from the user-secrets, the password through SQLCMDPASSWORD):
--   sqlcmd -C -I -b -S <server> -U <user> -d optionccom_parish -i db-test-868-parish-profile-pastor-message.sql
SET NOCOUNT ON;
SET XACT_ABORT ON;
DECLARE @Results TABLE (No int IDENTITY (1, 1), Name nvarchar(200) NOT NULL, Pass bit NOT NULL);
DECLARE @Text nvarchar(max) = OBJECT_DEFINITION(OBJECT_ID(N'Parish.usp_ParishProfile_Manage'));
DECLARE @ParishId int = (SELECT TOP (1) Id FROM dbo.Parish WHERE IsDeleted = 0 ORDER BY Id);
DECLARE @UserId int = (SELECT TOP (1) Id FROM dbo.UserDetails ORDER BY Id);
DECLARE @Read TABLE (Message nvarchar(max) NOT NULL, ChangedAt datetime2(3) NOT NULL);

IF @Text IS NULL THROW 50000, 'db-test-868: Parish.usp_ParishProfile_Manage is missing.', 1;
IF @ParishId IS NULL THROW 50000, 'db-test-868: no live parish to test with.', 1;

-- 1 to 4: the procedure text.
INSERT INTO @Results (Name, Pass)
SELECT N'1 ActionId 1 reads Parish.PastorMessage of the parish', CASE WHEN @Text LIKE N'%FROM Parish.PastorMessage AS pm%WHERE pm.ParishId = @ParishId%' THEN 1 ELSE 0 END;
INSERT INTO @Results (Name, Pass)
SELECT N'2 the pastor message is read after the staff (result set 8)', CASE WHEN CHARINDEX(N'FROM Parish.PastorMessage', @Text) > CHARINDEX(N'FROM Parish.Staff AS st', @Text) AND CHARINDEX(N'FROM Parish.Staff AS st', @Text) > 0 THEN 1 ELSE 0 END;
INSERT INTO @Results (Name, Pass)
SELECT N'3 the pastor message is read before ActionId 2 (inside ActionId 1)', CASE WHEN CHARINDEX(N'FROM Parish.PastorMessage', @Text) < CHARINDEX(N'IF @ActionId = 2', @Text) THEN 1 ELSE 0 END;
INSERT INTO @Results (Name, Pass)
SELECT N'4 the mass schedule, ministries and office timings (865) are still read', CASE WHEN @Text LIKE N'%Parish.vw_Ministry%' AND @Text LIKE N'%Parish.MassScheduleDay%' AND @Text LIKE N'%ot.OpensAt%' THEN 1 ELSE 0 END;

BEGIN TRANSACTION;

-- 5 to 7: the read of result set 8 on a saved, a blank and no message.
DELETE FROM Parish.PastorMessage WHERE ParishId = @ParishId;
INSERT INTO @Read SELECT pm.Message, COALESCE(pm.UpdatedAt, pm.CreatedAt) FROM Parish.PastorMessage AS pm WHERE pm.ParishId = @ParishId AND LEN(LTRIM(RTRIM(pm.Message))) > 0;
INSERT INTO @Results (Name, Pass) SELECT N'5 no message saved: no row', CASE WHEN NOT EXISTS (SELECT 1 FROM @Read) THEN 1 ELSE 0 END;

INSERT INTO Parish.PastorMessage (ParishId, Message, CreatedBy) VALUES (@ParishId, N'   ', @UserId);
DELETE FROM @Read;
INSERT INTO @Read SELECT pm.Message, COALESCE(pm.UpdatedAt, pm.CreatedAt) FROM Parish.PastorMessage AS pm WHERE pm.ParishId = @ParishId AND LEN(LTRIM(RTRIM(pm.Message))) > 0;
INSERT INTO @Results (Name, Pass) SELECT N'6 a blank message: no row', CASE WHEN NOT EXISTS (SELECT 1 FROM @Read) THEN 1 ELSE 0 END;

UPDATE Parish.PastorMessage SET Message = N'db-test-868 message', UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME() WHERE ParishId = @ParishId;
DELETE FROM @Read;
INSERT INTO @Read SELECT pm.Message, COALESCE(pm.UpdatedAt, pm.CreatedAt) FROM Parish.PastorMessage AS pm WHERE pm.ParishId = @ParishId AND LEN(LTRIM(RTRIM(pm.Message))) > 0;
INSERT INTO @Results (Name, Pass)
SELECT N'7 a saved message: one row with the text and the last save', CASE WHEN (SELECT COUNT(1) FROM @Read) = 1 AND EXISTS (SELECT 1 FROM @Read WHERE Message = N'db-test-868 message' AND ChangedAt IS NOT NULL) THEN 1 ELSE 0 END;

ROLLBACK TRANSACTION;

SELECT No, CASE WHEN Pass = 1 THEN 'PASS' ELSE 'FAIL' END AS Outcome, Name FROM @Results ORDER BY No;
SELECT CONCAT((SELECT COUNT(1) FROM @Results WHERE Pass = 1), '/', (SELECT COUNT(1) FROM @Results), ' passed') AS Summary;
IF EXISTS (SELECT 1 FROM @Results WHERE Pass = 0) THROW 50000, 'db-test-868: a check failed.', 1;
