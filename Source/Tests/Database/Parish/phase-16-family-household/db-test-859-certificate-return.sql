-- Check of script 859 (Return For Correction of a certificate, phase 16 step C follow-up): the widened checks and the open-item index, ActionId 13 (return by
-- the issuing parish: a Member refused, only a Pending item, the reason kept, the requester told), the returned item staying open (no second request, the
-- eligible entry shows HasOpenItem), ActionId 14 (resubmit by the requester only, only a Returned item, the purpose and remarks corrected, back to Pending,
-- the issuing parish told) and the cancel of a Returned item.
-- Every row is fictional and inserted inside ONE transaction that is rolled back at the end (the last query proves the rows are gone).
-- Run on the development database after script 859 (connection values only from the user-secrets of the Parish API, the password through SQLCMDPASSWORD):
--   sqlcmd -C -I -b -S <server> -U <user> -d optionccom_parish -i db-test-859-certificate-return.sql
SET NOCOUNT ON;
SET XACT_ABORT ON;
DECLARE @Results TABLE (No int IDENTITY (1, 1), Name nvarchar(200) NOT NULL, Pass bit NOT NULL);  -- a table variable keeps its rows through the ROLLBACK
BEGIN TRANSACTION;

INSERT INTO @Results (Name, Pass) SELECT N'T01 status 6, history actions 8 and 9, the open index over 1, 2 and 6', CASE WHEN EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_CertificateRequestItem_Status' AND definition LIKE N'%<=(6)%')
    AND EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_CertificateRequestHistory_Action' AND definition LIKE N'%<=(9)%')
    AND EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_CertificateRequestItem_Open' AND filter_definition LIKE N'%6%') THEN 1 ELSE 0 END;

DECLARE @d int, @p int, @adminP int, @staffP int, @uA int, @uB int, @f1 int, @a int, @b int, @bap int, @req int, @item int, @n int;
DECLARE @Adult date = DATEADD(YEAR, -40, CAST(SYSUTCDATETIME() AS date));
DECLARE @Out TABLE (Result int, Id int NULL);
DECLARE @Entries TABLE (Kind tinyint, KindName nvarchar(50), EntryId int, MemberId int, MemberName nvarchar(210), SacramentDate date NULL, Code nvarchar(20), IssuingParishName nvarchar(200), HasOpenItem bit);
DECLARE @None Parish.CertificateItemType, @Items Parish.CertificateItemType;

INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ Return Test Diocese'); SET @d = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, IsMemberRegistrationEnabled)
VALUES (@d, N'ZCRRP', N'ZZ Return Parish P', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'1', 0); SET @p = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.crr.admin@test.local', 0x01, N'Ada', N'AdminP', 1); SET @adminP = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.crr.staff@test.local', 0x01, N'Sam', N'StaffP', 7); SET @staffP = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.crr.a@test.local', 0x01, N'Abe', N'Ret', 10); SET @uA = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.crr.b@test.local', 0x01, N'Ben', N'Ret', 10); SET @uB = SCOPE_IDENTITY();
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId, CreatedBy) VALUES (@p, N'ZCRR1', N'Ret', N'1', N'zz.crr1@test.local', N'1', N'T', N'1', 1, @adminP); SET @f1 = SCOPE_IDENTITY();
INSERT INTO Parish.Member (ParishId, FamilyId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, CreatedBy, UserId)
VALUES (@p, @f1, N'ZCRR-A', N'Abe', N'Ret', @Adult, 1, 1, 1, N'1', 1, @adminP, @uA); SET @a = SCOPE_IDENTITY();
INSERT INTO Parish.Member (ParishId, FamilyId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, CreatedBy, UserId)
VALUES (@p, @f1, N'ZCRR-B', N'Ben', N'Ret', @Adult, 1, 1, 8, N'1', 1, @adminP, @uB); SET @b = SCOPE_IDENTITY();
UPDATE Parish.Family SET HeadMemberId = @a, UpdatedBy = @adminP WHERE Id = @f1;
INSERT INTO Parish.Baptism (ParishId, Code, MemberId, FirstName, LastName, Gender, FatherName, MotherName, BaptismName, BaptismDate, Place, MinisterName, GodfatherName)
VALUES (@p, N'ZCRRB-A', @a, N'Abe', N'Ret', 1, N'F', N'M', N'Abe', '1987-01-01', N'P', N'Fr P', N'G'); SET @bap = SCOPE_IDENTITY();

-- The request of the head.
INSERT INTO @Items (Kind, EntryId) VALUES (1, @bap);
INSERT INTO @Out EXEC Parish.usp_CertificateRequest_Manage @ActionId = 1, @ParishId = @p, @UserId = @uA, @RoleId = 10, @Purpose = N'Visa', @Remarks = N'One copy', @Items = @Items;
SELECT @req = Id FROM @Out WHERE Result = 1; DELETE FROM @Out;
SELECT @item = Id FROM Parish.CertificateRequestItem WHERE RequestId = @req;

-- ActionId 13: return.
INSERT INTO @Out EXEC Parish.usp_CertificateRequest_Manage @ActionId = 13, @ParishId = @p, @UserId = @uA, @RoleId = 10, @Id = @item, @Note = N'x', @Items = @None;
INSERT INTO @Results (Name, Pass) SELECT N'T02 a Member cannot return a certificate (-4)', CASE WHEN (SELECT Result FROM @Out) = -4 THEN 1 ELSE 0 END; DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_CertificateRequest_Manage @ActionId = 13, @ParishId = @p, @UserId = @staffP, @RoleId = 7, @Id = @item, @Note = N'Say which country the visa is for', @Items = @None;
INSERT INTO @Results (Name, Pass) SELECT N'T03 the issuing parish returns it: status 6, the reason, history 8, the requester told on /certificate-requests', CASE WHEN (SELECT Result FROM @Out) = 1
    AND EXISTS (SELECT 1 FROM Parish.CertificateRequestItem WHERE Id = @item AND Status = 6 AND DecisionNote = N'Say which country the visa is for' AND DecidedBy = @staffP)
    AND EXISTS (SELECT 1 FROM Parish.CertificateRequestHistory WHERE ItemId = @item AND Action = 8)
    AND EXISTS (SELECT 1 FROM Parish.Notification WHERE ToUserId = @uA AND Title LIKE N'% Returned For Correction' AND LinkPath = N'/certificate-requests') THEN 1 ELSE 0 END; DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_CertificateRequest_Manage @ActionId = 13, @ParishId = @p, @UserId = @staffP, @RoleId = 7, @Id = @item, @Note = N'Again', @Items = @None;
INSERT INTO @Out EXEC Parish.usp_CertificateRequest_Manage @ActionId = 7, @ParishId = @p, @UserId = @staffP, @RoleId = 7, @Id = @item, @Items = @None;
INSERT INTO @Results (Name, Pass) SELECT N'T04 a returned item cannot be returned again nor approved (-3, -3)', CASE WHEN (SELECT COUNT(1) FROM @Out WHERE Result = -3) = 2 THEN 1 ELSE 0 END; DELETE FROM @Out;

-- The returned item stays open.
INSERT INTO @Out EXEC Parish.usp_CertificateRequest_Manage @ActionId = 1, @ParishId = @p, @UserId = @uA, @RoleId = 10, @Purpose = N'Again', @Items = @Items;
INSERT INTO @Entries EXEC Parish.usp_CertificateRequest_Manage @ActionId = 3, @ParishId = @p, @UserId = @uA, @RoleId = 10, @Items = @None;
INSERT INTO @Results (Name, Pass) SELECT N'T05 a returned certificate is still open: no second request (-2), the entry shows HasOpenItem', CASE WHEN (SELECT Result FROM @Out) = -2
    AND EXISTS (SELECT 1 FROM @Entries WHERE EntryId = @bap AND HasOpenItem = 1) THEN 1 ELSE 0 END; DELETE FROM @Out;

-- ActionId 14: resubmit.
INSERT INTO @Out EXEC Parish.usp_CertificateRequest_Manage @ActionId = 14, @ParishId = @p, @UserId = @uB, @RoleId = 10, @Id = @item, @Purpose = N'Visa for Canada', @Items = @None;
INSERT INTO @Results (Name, Pass) SELECT N'T06 only the requester resubmits (0)', CASE WHEN (SELECT Result FROM @Out) = 0 THEN 1 ELSE 0 END; DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_CertificateRequest_Manage @ActionId = 14, @ParishId = @p, @UserId = @uA, @RoleId = 10, @Id = @item, @Purpose = N'Visa for Canada', @Remarks = N'Two copies', @Items = @None;
INSERT INTO @Results (Name, Pass) SELECT N'T07 resubmitted: Pending, the decision cleared, the purpose and remarks corrected, history 9, the Admin told on /certificate-approvals', CASE WHEN (SELECT Result FROM @Out) = 1
    AND EXISTS (SELECT 1 FROM Parish.CertificateRequestItem WHERE Id = @item AND Status = 1 AND DecidedBy IS NULL AND DecisionNote IS NULL)
    AND EXISTS (SELECT 1 FROM Parish.CertificateRequest WHERE Id = @req AND Purpose = N'Visa for Canada' AND Remarks = N'Two copies')
    AND EXISTS (SELECT 1 FROM Parish.CertificateRequestHistory WHERE ItemId = @item AND Action = 9 AND Note = N'Visa for Canada')
    AND EXISTS (SELECT 1 FROM Parish.Notification WHERE ToUserId = @adminP AND Title LIKE N'% Resubmitted' AND LinkPath = N'/certificate-approvals') THEN 1 ELSE 0 END; DELETE FROM @Out;
INSERT INTO @Out EXEC Parish.usp_CertificateRequest_Manage @ActionId = 14, @ParishId = @p, @UserId = @uA, @RoleId = 10, @Id = @item, @Purpose = N'Again', @Items = @None;
INSERT INTO @Results (Name, Pass) SELECT N'T08 a pending item cannot be resubmitted (-7)', CASE WHEN (SELECT Result FROM @Out) = -7 THEN 1 ELSE 0 END; DELETE FROM @Out;

-- The cancel of a returned item.
INSERT INTO @Out EXEC Parish.usp_CertificateRequest_Manage @ActionId = 13, @ParishId = @p, @UserId = @adminP, @RoleId = 1, @Id = @item, @Note = N'Still unclear', @Items = @None;
INSERT INTO @Out EXEC Parish.usp_CertificateRequest_Manage @ActionId = 2, @ParishId = @p, @UserId = @uA, @RoleId = 10, @Id = @item, @Items = @None;
INSERT INTO @Results (Name, Pass) SELECT N'T09 the requester cancels a returned item: Canceled, history 6; the entry is free again', CASE WHEN (SELECT COUNT(1) FROM @Out WHERE Result = 1) = 2
    AND EXISTS (SELECT 1 FROM Parish.CertificateRequestItem WHERE Id = @item AND Status = 5)
    AND EXISTS (SELECT 1 FROM Parish.CertificateRequestHistory WHERE ItemId = @item AND Action = 6)
    AND NOT EXISTS (SELECT 1 FROM Parish.CertificateRequestItem WHERE Kind = 1 AND EntryId = @bap AND Status IN (1, 2, 6)) THEN 1 ELSE 0 END; DELETE FROM @Out;

ROLLBACK TRANSACTION;

INSERT INTO @Results (Name, Pass) SELECT N'T10 the rollback left no test row', CASE WHEN NOT EXISTS (SELECT 1 FROM dbo.Diocese WHERE Name = N'ZZ Return Test Diocese') THEN 1 ELSE 0 END;

SELECT No, Name, CASE WHEN Pass = 1 THEN 'PASS' ELSE 'FAIL' END AS Outcome FROM @Results ORDER BY No;
SELECT SUM(CAST(Pass AS int)) AS Passed, COUNT(1) AS Total FROM @Results;
