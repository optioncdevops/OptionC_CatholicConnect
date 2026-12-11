-- Check of script 853 (phase 16 step C): the certificate request tables, menu rows 132 and 133 with their rights, and every ActionId of
-- Parish.usp_CertificateRequest_Manage (eligibility F4 and G9, add and its refusals, cancel, approve and reject by the issuing parish only (G10), the single-use
-- view ticket (F9: issue, claim, refill, release, expiry, a second ticket), reissue by an Admin or Pastor only (F10), the history, the notifications (F11)).
-- Every row is fictional and inserted inside ONE transaction that is rolled back at the end (the last query proves the rows are gone).
-- Run on the development database after script 853 (connection values only from the user-secrets of the Parish API, the password through SQLCMDPASSWORD):
--   sqlcmd -C -I -b -S <server> -U <user> -d optionccom_parish -i db-test-853-certificate-request.sql
SET NOCOUNT ON;
SET XACT_ABORT ON;
DECLARE @Results TABLE (No int IDENTITY (1, 1), Name nvarchar(200) NOT NULL, Pass bit NOT NULL);  -- a table variable keeps its rows through the ROLLBACK
BEGIN TRANSACTION;

-- 1. The objects and the menu rows.
INSERT INTO @Results (Name, Pass) SELECT N'T01 the four tables, the table type and the procedure exist', CASE WHEN OBJECT_ID(N'Parish.CertificateRequest', N'U') IS NOT NULL AND OBJECT_ID(N'Parish.CertificateRequestItem', N'U') IS NOT NULL
    AND OBJECT_ID(N'Parish.CertificateRequestHistory', N'U') IS NOT NULL AND OBJECT_ID(N'Parish.CertificateViewTicket', N'U') IS NOT NULL AND TYPE_ID(N'Parish.CertificateItemType') IS NOT NULL
    AND OBJECT_ID(N'Parish.usp_CertificateRequest_Manage', N'P') IS NOT NULL THEN 1 ELSE 0 END;
INSERT INTO @Results (Name, Pass) SELECT N'T02 menus 304 (My Family, role 10 Read/Write) and 305 (132 and 133 until script 854) (roles 1, 6, 7, 11, 12 Read/Write)', CASE WHEN EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 304 AND ParentId = 300 AND RoutePath = N'/certificate-requests')
    AND EXISTS (SELECT 1 FROM Parish.ModuleFeature WHERE Id = 305 AND ParentId IS NULL AND RoutePath = N'/certificate-approvals')
    AND EXISTS (SELECT 1 FROM Parish.ModuleRight WHERE ParishId IS NULL AND RoleId = 10 AND FeatureId = 304 AND AccessRight = 1)
    AND (SELECT COUNT(1) FROM Parish.ModuleRight WHERE ParishId IS NULL AND FeatureId = 305 AND AccessRight = 1 AND RoleId IN (1, 6, 7, 11, 12)) = 5 THEN 1 ELSE 0 END;

-- 2. Fictional data: parish P (the member's) and parish Q (where the father was baptised).
DECLARE @d int, @p int, @q int, @adminP int, @pastorQ int, @staffQ int, @memberQ int, @uA int, @uB int, @f1 int, @f2 int, @a int, @b int, @c int;
DECLARE @bapA int, @bapB int, @conB int, @matA int, @bapC int, @r int, @rid int, @item1 int, @item2 int, @ticket uniqueidentifier, @ticket2 uniqueidentifier, @err int, @n int;
DECLARE @Adult date = DATEADD(YEAR, -40, CAST(SYSUTCDATETIME() AS date));
DECLARE @Out TABLE (Result int, Id int NULL);
DECLARE @Entries TABLE (Kind tinyint, KindName nvarchar(50), EntryId int, MemberId int, MemberName nvarchar(210), SacramentDate date NULL, Code nvarchar(20), IssuingParishName nvarchar(200), HasOpenItem bit);
DECLARE @TicketRows TABLE (Result int, TicketId uniqueidentifier NULL, Kind tinyint NULL, TemplateCode varchar(30) NULL);
DECLARE @Claim TABLE (Result int, IsFirstClaim bit, Kind tinyint NULL, EntryId int NULL, IssuingParishId int NULL);
DECLARE @Hist TABLE (Id int, Action tinyint, Note nvarchar(500) NULL, ByName nvarchar(210) NULL, At datetime2(3));
DECLARE @None Parish.CertificateItemType, @Items Parish.CertificateItemType;

INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ Certificate Test Diocese'); SET @d = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, IsMemberRegistrationEnabled)
VALUES (@d, N'ZCRP1', N'ZZ Certificate Parish P', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'1', 0); SET @p = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, IsMemberRegistrationEnabled)
VALUES (@d, N'ZCRQ1', N'ZZ Certificate Parish Q', N'St', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'1', 1, N'1', 0); SET @q = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.cr.admin@test.local', 0x01, N'Ada', N'AdminP', 1); SET @adminP = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @q, N'zz.cr.pastor@test.local', 0x01, N'Pat', N'PastorQ', 6); SET @pastorQ = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @q, N'zz.cr.staff@test.local', 0x01, N'Sam', N'StaffQ', 7); SET @staffQ = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @q, N'zz.cr.memberq@test.local', 0x01, N'Mo', N'MemberQ', 10); SET @memberQ = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.cr.a@test.local', 0x01, N'Abe', N'One', 10); SET @uA = SCOPE_IDENTITY();
INSERT INTO dbo.UserDetails (DioceseId, ParishId, Email, PasswordEncrypted, FirstName, LastName, PrimaryRoleId) VALUES (@d, @p, N'zz.cr.b@test.local', 0x01, N'Ben', N'One', 10); SET @uB = SCOPE_IDENTITY();

INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId, CreatedBy) VALUES (@p, N'ZCR1', N'Cert One', N'1', N'zz.cr1@test.local', N'1', N'T', N'1', 1, @adminP); SET @f1 = SCOPE_IDENTITY();
INSERT INTO Parish.Family (ParishId, Code, Name, HomePhone, Email, AddressLine1, City, ZipCode, CountryId, CreatedBy) VALUES (@p, N'ZCR2', N'Cert Two', N'1', N'zz.cr2@test.local', N'1', N'T', N'1', 1, @adminP); SET @f2 = SCOPE_IDENTITY();
-- Family 1: A father (head, sign-in), B adult son (sign-in). Family 2: C.
INSERT INTO Parish.Member (ParishId, FamilyId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, CreatedBy, UserId)
VALUES (@p, @f1, N'ZCR-A', N'Abe', N'One', @Adult, 1, 1, 1, N'1', 1, @adminP, @uA); SET @a = SCOPE_IDENTITY();
INSERT INTO Parish.Member (ParishId, FamilyId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, CreatedBy, UserId)
VALUES (@p, @f1, N'ZCR-B', N'Ben', N'One', @Adult, 1, 1, 8, N'1', 1, @adminP, @uB); SET @b = SCOPE_IDENTITY();
INSERT INTO Parish.Member (ParishId, FamilyId, Code, FirstName, LastName, DateOfBirth, Gender, EthnicityId, RelationshipTypeId, Mobile, BloodGroupId, CreatedBy)
VALUES (@p, @f2, N'ZCR-C', N'Cal', N'Two', @Adult, 1, 1, 1, N'1', 1, @adminP); SET @c = SCOPE_IDENTITY();
UPDATE Parish.Family SET HeadMemberId = @a, UpdatedBy = @adminP WHERE Id = @f1;
UPDATE Parish.Family SET HeadMemberId = @c, UpdatedBy = @adminP WHERE Id = @f2;

-- The registers: A baptised in Q; B baptised and confirmed in P; A married in P; C baptised in P.
INSERT INTO Parish.Baptism (ParishId, Code, MemberId, FirstName, LastName, Gender, FatherName, MotherName, BaptismName, BaptismDate, Place, MinisterName, GodfatherName)
VALUES (@q, N'ZCRB-A', @a, N'Abe', N'One', 1, N'F', N'M', N'Abe', '1987-01-01', N'Q', N'Fr Q', N'G'); SET @bapA = SCOPE_IDENTITY();
INSERT INTO Parish.Baptism (ParishId, Code, MemberId, FirstName, LastName, Gender, FatherName, MotherName, BaptismName, BaptismDate, Place, MinisterName, GodfatherName)
VALUES (@p, N'ZCRB-B', @b, N'Ben', N'One', 1, N'Abe', N'M', N'Ben', '1990-01-01', N'P', N'Fr P', N'G'); SET @bapB = SCOPE_IDENTITY();
INSERT INTO Parish.Confirmation (ParishId, Code, MemberId, FirstName, LastName, ConfirmationDate, Place, MinisterName)
VALUES (@p, N'ZCRC-B', @b, N'Ben', N'One', '2004-01-01', N'P', N'Bp P'); SET @conB = SCOPE_IDENTITY();
INSERT INTO Parish.Matrimony (ParishId, Code, GroomMemberId, GroomFirstName, GroomLastName, BrideFirstName, BrideLastName, MarriageDate, FirstWitnessName, SecondWitnessName, Place, MinisterName)
VALUES (@p, N'ZCRM-A', @a, N'Abe', N'One', N'Eve', N'Zed', '1989-01-01', N'W1', N'W2', N'P', N'Fr P'); SET @matA = SCOPE_IDENTITY();
INSERT INTO Parish.Baptism (ParishId, Code, MemberId, FirstName, LastName, Gender, FatherName, MotherName, BaptismName, BaptismDate, Place, MinisterName, GodfatherName)
VALUES (@p, N'ZCRB-C', @c, N'Cal', N'Two', 1, N'F', N'M', N'Cal', '1985-01-01', N'P', N'Fr P', N'G'); SET @bapC = SCOPE_IDENTITY();

-- 3. ActionId 1: the eligible entries (F4, G9).
INSERT INTO @Entries EXEC Parish.usp_CertificateRequest_Manage @ActionId = 3, @ParishId = @p, @UserId = @uA, @RoleId = 10, @Items = @None;
INSERT INTO @Results (Name, Pass) SELECT N'T03 the head sees the family''s four entries in any parish, never another family''s', CASE WHEN (SELECT COUNT(1) FROM @Entries) = 4
    AND EXISTS (SELECT 1 FROM @Entries WHERE Kind = 1 AND EntryId = @bapA AND IssuingParishName = N'ZZ Certificate Parish Q') AND EXISTS (SELECT 1 FROM @Entries WHERE Kind = 4 AND EntryId = @matA)
    AND NOT EXISTS (SELECT 1 FROM @Entries WHERE EntryId = @bapC) AND NOT EXISTS (SELECT 1 FROM @Entries WHERE HasOpenItem = 1) THEN 1 ELSE 0 END;
DELETE FROM @Entries;
INSERT INTO @Entries EXEC Parish.usp_CertificateRequest_Manage @ActionId = 3, @ParishId = @p, @UserId = @uB, @RoleId = 10, @Items = @None;
INSERT INTO @Results (Name, Pass) SELECT N'T04 a member who is not the head sees only the own two entries', CASE WHEN (SELECT COUNT(1) FROM @Entries) = 2 AND NOT EXISTS (SELECT 1 FROM @Entries WHERE MemberId <> @b) THEN 1 ELSE 0 END;
DELETE FROM @Entries;
INSERT INTO @Entries EXEC Parish.usp_CertificateRequest_Manage @ActionId = 3, @ParishId = @p, @UserId = @adminP, @RoleId = 1, @Items = @None;
INSERT INTO @Results (Name, Pass) SELECT N'T05 an account without a member row sees nothing', CASE WHEN NOT EXISTS (SELECT 1 FROM @Entries) THEN 1 ELSE 0 END;
DELETE FROM @Entries;

-- 4. ActionId 2: add, and its refusals.
INSERT INTO @Out EXEC Parish.usp_CertificateRequest_Manage @ActionId = 1, @ParishId = @p, @UserId = @uA, @RoleId = 10, @Purpose = N'School', @Items = @None;
SET @r = (SELECT TOP (1) Result FROM @Out); DELETE FROM @Out;
INSERT INTO @Results (Name, Pass) SELECT N'T06 a request without certificates is refused (-1)', CASE WHEN @r = -1 THEN 1 ELSE 0 END;
INSERT INTO @Items (Kind, EntryId) VALUES (1, @bapC);
INSERT INTO @Out EXEC Parish.usp_CertificateRequest_Manage @ActionId = 1, @ParishId = @p, @UserId = @uA, @RoleId = 10, @Purpose = N'School', @Items = @Items;
SET @r = (SELECT TOP (1) Result FROM @Out); DELETE FROM @Out; DELETE FROM @Items;
INSERT INTO @Results (Name, Pass) SELECT N'T07 another family''s entry is refused (-1)', CASE WHEN @r = -1 THEN 1 ELSE 0 END;
INSERT INTO @Items (Kind, EntryId) VALUES (2, @bapB);
INSERT INTO @Out EXEC Parish.usp_CertificateRequest_Manage @ActionId = 1, @ParishId = @p, @UserId = @uA, @RoleId = 10, @Purpose = N'School', @Items = @Items;
SET @r = (SELECT TOP (1) Result FROM @Out); DELETE FROM @Out; DELETE FROM @Items;
INSERT INTO @Results (Name, Pass) SELECT N'T08 an entry under the wrong kind is refused (-1)', CASE WHEN @r = -1 THEN 1 ELSE 0 END;
INSERT INTO @Results (Name, Pass) SELECT N'T09 the refused requests wrote nothing', CASE WHEN NOT EXISTS (SELECT 1 FROM Parish.CertificateRequest WHERE ParishId = @p) AND NOT EXISTS (SELECT 1 FROM Parish.CodeCounter WHERE ParishId = @p AND CodeKind = 12) THEN 1 ELSE 0 END;

INSERT INTO @Items (Kind, EntryId) VALUES (1, @bapA), (1, @bapB);
INSERT INTO @Out EXEC Parish.usp_CertificateRequest_Manage @ActionId = 1, @ParishId = @p, @UserId = @uA, @RoleId = 10, @Purpose = N'Passport', @Remarks = N'Urgent', @Items = @Items;
SELECT TOP (1) @r = Result, @rid = Id FROM @Out; DELETE FROM @Out; DELETE FROM @Items;
SET @item1 = (SELECT Id FROM Parish.CertificateRequestItem WHERE RequestId = @rid AND EntryId = @bapA AND Kind = 1);
SET @item2 = (SELECT Id FROM Parish.CertificateRequestItem WHERE RequestId = @rid AND EntryId = @bapB AND Kind = 1);
INSERT INTO @Results (Name, Pass) SELECT N'T10 the request CR0001 is saved with one item per certificate, each issued by the entry''s parish (1)', CASE WHEN @r = 1
    AND EXISTS (SELECT 1 FROM Parish.CertificateRequest WHERE Id = @rid AND ParishId = @p AND Code = N'CR0001' AND RequestedBy = @uA AND Purpose = N'Passport' AND Remarks = N'Urgent')
    AND EXISTS (SELECT 1 FROM Parish.CertificateRequestItem WHERE Id = @item1 AND IssuingParishId = @q AND MemberId = @a AND Status = 1)
    AND EXISTS (SELECT 1 FROM Parish.CertificateRequestItem WHERE Id = @item2 AND IssuingParishId = @p AND MemberId = @b AND Status = 1)
    AND (SELECT COUNT(1) FROM Parish.CertificateRequestHistory WHERE ItemId IN (@item1, @item2) AND Action = 1 AND ByUserId = @uA) = 2 THEN 1 ELSE 0 END;
INSERT INTO @Results (Name, Pass) SELECT N'T11 the Admin of P and the Pastor of Q are notified in their own parish; the Staff of Q is not', CASE WHEN EXISTS (SELECT 1 FROM Parish.Notification WHERE ToUserId = @adminP AND ParishId = @p AND Title = N'New Certificate Request CR0001')
    AND EXISTS (SELECT 1 FROM Parish.Notification WHERE ToUserId = @pastorQ AND ParishId = @q AND LinkPath = N'/certificate-approvals')
    AND NOT EXISTS (SELECT 1 FROM Parish.Notification WHERE ToUserId = @staffQ) THEN 1 ELSE 0 END;
INSERT INTO @Items (Kind, EntryId) VALUES (1, @bapB);
INSERT INTO @Out EXEC Parish.usp_CertificateRequest_Manage @ActionId = 1, @ParishId = @p, @UserId = @uB, @RoleId = 10, @Purpose = N'Again', @Items = @Items;
SET @r = (SELECT TOP (1) Result FROM @Out); DELETE FROM @Out; DELETE FROM @Items;
INSERT INTO @Results (Name, Pass) SELECT N'T12 an entry with an open request is refused (-2)', CASE WHEN @r = -2 THEN 1 ELSE 0 END;

-- 5. ActionId 4: cancel.
INSERT INTO @Out EXEC Parish.usp_CertificateRequest_Manage @ActionId = 2, @ParishId = @p, @UserId = @uB, @RoleId = 10, @Id = @item2, @Items = @None;
SET @r = (SELECT TOP (1) Result FROM @Out); DELETE FROM @Out;
INSERT INTO @Results (Name, Pass) SELECT N'T13 only the requester cancels (another member: 0)', CASE WHEN @r = 0 THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Parish.usp_CertificateRequest_Manage @ActionId = 2, @ParishId = @p, @UserId = @uA, @RoleId = 10, @Id = @item2, @Items = @None;
SET @r = (SELECT TOP (1) Result FROM @Out); DELETE FROM @Out;
INSERT INTO @Results (Name, Pass) SELECT N'T14 the requester cancels a pending item (1); the history keeps it', CASE WHEN @r = 1 AND (SELECT Status FROM Parish.CertificateRequestItem WHERE Id = @item2) = 5
    AND EXISTS (SELECT 1 FROM Parish.CertificateRequestHistory WHERE ItemId = @item2 AND Action = 6) THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Parish.usp_CertificateRequest_Manage @ActionId = 2, @ParishId = @p, @UserId = @uA, @RoleId = 10, @Id = @item2, @Items = @None;
SET @r = (SELECT TOP (1) Result FROM @Out); DELETE FROM @Out;
INSERT INTO @Results (Name, Pass) SELECT N'T15 a cancelled item cannot be cancelled again (-3)', CASE WHEN @r = -3 THEN 1 ELSE 0 END;
INSERT INTO @Entries EXEC Parish.usp_CertificateRequest_Manage @ActionId = 3, @ParishId = @p, @UserId = @uA, @RoleId = 10, @Items = @None;
INSERT INTO @Results (Name, Pass) SELECT N'T16 the pending entry shows HasOpenItem, the cancelled one does not', CASE WHEN (SELECT HasOpenItem FROM @Entries WHERE Kind = 1 AND EntryId = @bapA) = 1 AND (SELECT HasOpenItem FROM @Entries WHERE Kind = 1 AND EntryId = @bapB) = 0 THEN 1 ELSE 0 END;
DELETE FROM @Entries;

-- 6. ActionIds 6 and 7: the decision belongs to the issuing parish only (G10).
INSERT INTO @Out EXEC Parish.usp_CertificateRequest_Manage @ActionId = 7, @ParishId = @p, @UserId = @adminP, @RoleId = 1, @Id = @item1, @Items = @None;
SET @r = (SELECT TOP (1) Result FROM @Out); DELETE FROM @Out;
INSERT INTO @Results (Name, Pass) SELECT N'T17 the requester''s parish cannot approve an item issued by Q (0)', CASE WHEN @r = 0 THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Parish.usp_CertificateRequest_Manage @ActionId = 7, @ParishId = @q, @UserId = @staffQ, @RoleId = 7, @Id = @item1, @Note = N'Collect after Mass.', @Items = @None;
SET @r = (SELECT TOP (1) Result FROM @Out); DELETE FROM @Out;
INSERT INTO @Results (Name, Pass) SELECT N'T18 the staff of Q approve (1); the requester is notified in parish P', CASE WHEN @r = 1 AND EXISTS (SELECT 1 FROM Parish.CertificateRequestItem WHERE Id = @item1 AND Status = 2 AND DecidedBy = @staffQ AND DecisionNote = N'Collect after Mass.')
    AND EXISTS (SELECT 1 FROM Parish.Notification WHERE ToUserId = @uA AND ParishId = @p AND Title = N'Certificate Request CR0001: Baptism Approved' AND LinkPath = N'/certificate-requests') THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Parish.usp_CertificateRequest_Manage @ActionId = 8, @ParishId = @q, @UserId = @staffQ, @RoleId = 7, @Id = @item1, @Note = N'No.', @Items = @None;
SET @r = (SELECT TOP (1) Result FROM @Out); DELETE FROM @Out;
INSERT INTO @Results (Name, Pass) SELECT N'T19 an approved item cannot be rejected (-3)', CASE WHEN @r = -3 THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Parish.usp_CertificateRequest_Manage @ActionId = 8, @ParishId = @q, @UserId = @memberQ, @RoleId = 10, @Id = @item1, @Note = N'No.', @Items = @None;
SET @r = (SELECT TOP (1) Result FROM @Out); DELETE FROM @Out;
INSERT INTO @Results (Name, Pass) SELECT N'T19b a member (role 10) of the issuing parish cannot decide (-4)', CASE WHEN @r = -4 THEN 1 ELSE 0 END;

-- 7. ActionIds 9 to 11: the single-use view ticket (F9).
INSERT INTO @TicketRows EXEC Parish.usp_CertificateRequest_Manage @ActionId = 10, @ParishId = @p, @UserId = @uB, @RoleId = 10, @Id = @item1, @Items = @None;
SET @r = (SELECT TOP (1) Result FROM @TicketRows); DELETE FROM @TicketRows;
INSERT INTO @Results (Name, Pass) SELECT N'T20 only the requester gets a ticket (another member: 0)', CASE WHEN @r = 0 THEN 1 ELSE 0 END;
INSERT INTO @TicketRows EXEC Parish.usp_CertificateRequest_Manage @ActionId = 10, @ParishId = @p, @UserId = @uA, @RoleId = 10, @Id = @item1, @Items = @None;
SELECT TOP (1) @r = Result, @ticket = TicketId FROM @TicketRows;
INSERT INTO @Results (Name, Pass) SELECT N'T21 the requester gets a 2-minute ticket of kind 1 with the layout code (1)', CASE WHEN @r = 1 AND @ticket IS NOT NULL AND (SELECT TOP (1) Kind FROM @TicketRows) = 1
    AND EXISTS (SELECT 1 FROM Parish.CertificateViewTicket WHERE Id = @ticket AND ItemId = @item1 AND UserId = @uA AND UsedAt IS NULL AND ExpiresAt > SYSUTCDATETIME() AND ExpiresAt <= DATEADD(MINUTE, 2, SYSUTCDATETIME())) THEN 1 ELSE 0 END;
DELETE FROM @TicketRows;
INSERT INTO @Claim EXEC Parish.usp_CertificateRequest_Manage @ActionId = 11, @ParishId = @p, @UserId = @uB, @TicketId = @ticket, @Kind = 1, @Items = @None;
SET @r = (SELECT TOP (1) Result FROM @Claim); DELETE FROM @Claim;
INSERT INTO @Results (Name, Pass) SELECT N'T22 another user cannot claim the ticket (0)', CASE WHEN @r = 0 AND (SELECT Status FROM Parish.CertificateRequestItem WHERE Id = @item1) = 2 THEN 1 ELSE 0 END;
INSERT INTO @Claim EXEC Parish.usp_CertificateRequest_Manage @ActionId = 11, @ParishId = @p, @UserId = @uA, @TicketId = @ticket, @Kind = 4, @Items = @None;
SET @r = (SELECT TOP (1) Result FROM @Claim); DELETE FROM @Claim;
INSERT INTO @Results (Name, Pass) SELECT N'T22b a ticket claimed for another kind (the report URL names Matrimony) is refused (0)', CASE WHEN @r = 0 AND (SELECT Status FROM Parish.CertificateRequestItem WHERE Id = @item1) = 2 THEN 1 ELSE 0 END;
INSERT INTO @Claim EXEC Parish.usp_CertificateRequest_Manage @ActionId = 11, @ParishId = @p, @UserId = @uA, @TicketId = @ticket, @Kind = 1, @Items = @None;
INSERT INTO @Results (Name, Pass) SELECT N'T23 the claim answers the kind, entry and issuing parish; the item is Viewed with the user and time; the ticket is used', CASE WHEN EXISTS (SELECT 1 FROM @Claim WHERE Result = 1 AND IsFirstClaim = 1 AND Kind = 1 AND EntryId = @bapA AND IssuingParishId = @q)
    AND EXISTS (SELECT 1 FROM Parish.CertificateRequestItem WHERE Id = @item1 AND Status = 4 AND ViewedBy = @uA AND ViewedAt IS NOT NULL AND ViewTicketId = @ticket)
    AND EXISTS (SELECT 1 FROM Parish.CertificateViewTicket WHERE Id = @ticket AND UsedAt IS NOT NULL)
    AND (SELECT COUNT(1) FROM Parish.CertificateRequestHistory WHERE ItemId = @item1 AND Action = 4) = 1 THEN 1 ELSE 0 END;
DELETE FROM @Claim;
INSERT INTO @Claim EXEC Parish.usp_CertificateRequest_Manage @ActionId = 11, @ParishId = @p, @UserId = @uA, @TicketId = @ticket, @Kind = 1, @Items = @None;
INSERT INTO @Results (Name, Pass) SELECT N'T24 the same ticket refills the same viewer (1, not a first claim) without a second view row', CASE WHEN (SELECT TOP (1) Result FROM @Claim) = 1 AND (SELECT TOP (1) IsFirstClaim FROM @Claim) = 0 AND (SELECT COUNT(1) FROM Parish.CertificateRequestHistory WHERE ItemId = @item1 AND Action = 4) = 1 THEN 1 ELSE 0 END;
DELETE FROM @Claim;
INSERT INTO @TicketRows EXEC Parish.usp_CertificateRequest_Manage @ActionId = 10, @ParishId = @p, @UserId = @uA, @RoleId = 10, @Id = @item1, @Items = @None;
SET @r = (SELECT TOP (1) Result FROM @TicketRows); DELETE FROM @TicketRows;
INSERT INTO @Results (Name, Pass) SELECT N'T25 a viewed certificate gets no new ticket (-6)', CASE WHEN @r = -6 THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Parish.usp_CertificateRequest_Manage @ActionId = 12, @ParishId = @p, @UserId = @uA, @TicketId = @ticket, @Items = @None;
SET @r = (SELECT TOP (1) Result FROM @Out); DELETE FROM @Out;
INSERT INTO @Results (Name, Pass) SELECT N'T26 a release (failed render) sets the item back to Approved (1)', CASE WHEN @r = 1 AND EXISTS (SELECT 1 FROM Parish.CertificateRequestItem WHERE Id = @item1 AND Status = 2 AND ViewTicketId IS NULL AND ViewedAt IS NULL)
    AND EXISTS (SELECT 1 FROM Parish.CertificateRequestHistory WHERE ItemId = @item1 AND Action = 7) THEN 1 ELSE 0 END;
INSERT INTO @Claim EXEC Parish.usp_CertificateRequest_Manage @ActionId = 11, @ParishId = @p, @UserId = @uA, @TicketId = @ticket, @Kind = 1, @Items = @None;
SET @r = (SELECT TOP (1) Result FROM @Claim); DELETE FROM @Claim;
INSERT INTO @Results (Name, Pass) SELECT N'T27 the released ticket cannot be claimed again (0)', CASE WHEN @r = 0 AND (SELECT Status FROM Parish.CertificateRequestItem WHERE Id = @item1) = 2 THEN 1 ELSE 0 END;
INSERT INTO @TicketRows EXEC Parish.usp_CertificateRequest_Manage @ActionId = 10, @ParishId = @p, @UserId = @uA, @RoleId = 10, @Id = @item1, @Items = @None;
SET @ticket2 = (SELECT TOP (1) TicketId FROM @TicketRows); DELETE FROM @TicketRows;
UPDATE Parish.CertificateViewTicket SET ExpiresAt = DATEADD(MINUTE, -1, SYSUTCDATETIME()) WHERE Id = @ticket2;
INSERT INTO @Claim EXEC Parish.usp_CertificateRequest_Manage @ActionId = 11, @ParishId = @p, @UserId = @uA, @TicketId = @ticket2, @Kind = 1, @Items = @None;
SET @r = (SELECT TOP (1) Result FROM @Claim); DELETE FROM @Claim;
INSERT INTO @Results (Name, Pass) SELECT N'T28 an expired ticket is refused (0)', CASE WHEN @r = 0 AND (SELECT Status FROM Parish.CertificateRequestItem WHERE Id = @item1) = 2 THEN 1 ELSE 0 END;
INSERT INTO @TicketRows EXEC Parish.usp_CertificateRequest_Manage @ActionId = 10, @ParishId = @p, @UserId = @uA, @RoleId = 10, @Id = @item1, @Items = @None;
SET @ticket = (SELECT TOP (1) TicketId FROM @TicketRows); DELETE FROM @TicketRows;
INSERT INTO @TicketRows EXEC Parish.usp_CertificateRequest_Manage @ActionId = 10, @ParishId = @p, @UserId = @uA, @RoleId = 10, @Id = @item1, @Items = @None;
SET @ticket2 = (SELECT TOP (1) TicketId FROM @TicketRows); DELETE FROM @TicketRows;
INSERT INTO @Claim EXEC Parish.usp_CertificateRequest_Manage @ActionId = 11, @ParishId = @p, @UserId = @uA, @TicketId = @ticket, @Kind = 1, @Items = @None;
DELETE FROM @Claim;
INSERT INTO @Claim EXEC Parish.usp_CertificateRequest_Manage @ActionId = 11, @ParishId = @p, @UserId = @uA, @TicketId = @ticket2, @Kind = 1, @Items = @None;
SET @r = (SELECT TOP (1) Result FROM @Claim); DELETE FROM @Claim;
INSERT INTO @Results (Name, Pass) SELECT N'T29 of two tickets of the same certificate only the first claim wins (0)', CASE WHEN @r = 0 AND (SELECT ViewTicketId FROM Parish.CertificateRequestItem WHERE Id = @item1) = @ticket THEN 1 ELSE 0 END;

-- 8. ActionId 8: reissue by an Admin or Pastor of the issuing parish (F10).
INSERT INTO @Out EXEC Parish.usp_CertificateRequest_Manage @ActionId = 9, @ParishId = @q, @UserId = @staffQ, @RoleId = 7, @Id = @item1, @Note = N'Lost', @Items = @None;
SET @r = (SELECT TOP (1) Result FROM @Out); DELETE FROM @Out;
INSERT INTO @Results (Name, Pass) SELECT N'T30 a Staff user cannot reissue (-4)', CASE WHEN @r = -4 THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Parish.usp_CertificateRequest_Manage @ActionId = 9, @ParishId = @p, @UserId = @adminP, @RoleId = 1, @Id = @item1, @Note = N'Lost', @Items = @None;
SET @r = (SELECT TOP (1) Result FROM @Out); DELETE FROM @Out;
INSERT INTO @Results (Name, Pass) SELECT N'T31 an Admin of another parish cannot reissue (0)', CASE WHEN @r = 0 THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Parish.usp_CertificateRequest_Manage @ActionId = 9, @ParishId = @q, @UserId = @pastorQ, @RoleId = 6, @Id = @item1, @Note = N'The printed copy was lost.', @Items = @None;
SET @r = (SELECT TOP (1) Result FROM @Out); DELETE FROM @Out;
INSERT INTO @Results (Name, Pass) SELECT N'T32 the Pastor of Q reissues a viewed certificate (1): Approved again, counted, the reason kept, the requester told', CASE WHEN @r = 1
    AND EXISTS (SELECT 1 FROM Parish.CertificateRequestItem WHERE Id = @item1 AND Status = 2 AND ReissueCount = 1 AND ViewTicketId IS NULL)
    AND EXISTS (SELECT 1 FROM Parish.CertificateRequestHistory WHERE ItemId = @item1 AND Action = 5 AND Note = N'The printed copy was lost.' AND ByUserId = @pastorQ)
    AND EXISTS (SELECT 1 FROM Parish.Notification WHERE ToUserId = @uA AND ParishId = @p AND Title = N'Certificate Request CR0001: Baptism Reissued') THEN 1 ELSE 0 END;
INSERT INTO @Out EXEC Parish.usp_CertificateRequest_Manage @ActionId = 9, @ParishId = @q, @UserId = @pastorQ, @RoleId = 6, @Id = @item1, @Note = N'Again', @Items = @None;
SET @r = (SELECT TOP (1) Result FROM @Out); DELETE FROM @Out;
INSERT INTO @Results (Name, Pass) SELECT N'T33 a certificate that is not viewed cannot be reissued (-5)', CASE WHEN @r = -5 THEN 1 ELSE 0 END;
-- The member views the reissued certificate again, then asks for the same baptism in a new request: the old item can no longer be reissued.
INSERT INTO @TicketRows EXEC Parish.usp_CertificateRequest_Manage @ActionId = 10, @ParishId = @p, @UserId = @uA, @RoleId = 10, @Id = @item1, @Items = @None;
SET @ticket = (SELECT TOP (1) TicketId FROM @TicketRows); DELETE FROM @TicketRows;
INSERT INTO @Claim EXEC Parish.usp_CertificateRequest_Manage @ActionId = 11, @ParishId = @p, @UserId = @uA, @TicketId = @ticket, @Kind = 1, @Items = @None;
DELETE FROM @Claim;
INSERT INTO @Items (Kind, EntryId) VALUES (1, @bapA);
INSERT INTO @Out EXEC Parish.usp_CertificateRequest_Manage @ActionId = 1, @ParishId = @p, @UserId = @uA, @RoleId = 10, @Purpose = N'Second copy', @Items = @Items;
SET @r = (SELECT TOP (1) Result FROM @Out); DELETE FROM @Out; DELETE FROM @Items;
INSERT INTO @Out EXEC Parish.usp_CertificateRequest_Manage @ActionId = 9, @ParishId = @q, @UserId = @pastorQ, @RoleId = 6, @Id = @item1, @Note = N'Again', @Items = @None;
SET @n = (SELECT TOP (1) Result FROM @Out); DELETE FROM @Out;
INSERT INTO @Results (Name, Pass) SELECT N'T33b a viewed certificate whose entry has a new open request cannot be reissued (-2)', CASE WHEN @r = 1 AND @n = -2 AND (SELECT Status FROM Parish.CertificateRequestItem WHERE Id = @item1) = 4 THEN 1 ELSE 0 END;

-- 9. ActionId 12: the history, to the requester or a staff user of the issuing parish only.
INSERT INTO @Hist EXEC Parish.usp_CertificateRequest_Manage @ActionId = 4, @ParishId = @p, @UserId = @uA, @RoleId = 10, @Id = @item1, @Items = @None;
SET @n = (SELECT COUNT(1) FROM @Hist); DELETE FROM @Hist;
INSERT INTO @Results (Name, Pass) SELECT N'T34 the requester reads the history (requested, approved, viewed, released, viewed, reissued, viewed)', CASE WHEN @n = 7 THEN 1 ELSE 0 END;
INSERT INTO @Hist EXEC Parish.usp_CertificateRequest_Manage @ActionId = 4, @ParishId = @q, @UserId = @staffQ, @RoleId = 7, @Id = @item1, @Items = @None;
SET @n = (SELECT COUNT(1) FROM @Hist); DELETE FROM @Hist;
INSERT INTO @Results (Name, Pass) SELECT N'T35 the staff of the issuing parish read it', CASE WHEN @n = 7 THEN 1 ELSE 0 END;
INSERT INTO @Hist EXEC Parish.usp_CertificateRequest_Manage @ActionId = 4, @ParishId = @p, @UserId = @adminP, @RoleId = 1, @Id = @item1, @Items = @None;
INSERT INTO @Hist EXEC Parish.usp_CertificateRequest_Manage @ActionId = 4, @ParishId = @q, @UserId = @memberQ, @RoleId = 10, @Id = @item1, @Items = @None;
SET @n = (SELECT COUNT(1) FROM @Hist); DELETE FROM @Hist;
INSERT INTO @Results (Name, Pass) SELECT N'T36 another parish''s Admin and a member of the issuing parish read nothing', CASE WHEN @n = 0 THEN 1 ELSE 0 END;

-- 10. The lists (two result sets each, read by eye: R1 and R2 in TEST.md).
PRINT N'R1 action 5 (my items of the requester): 3 rows CR0001 (Baptism of One, Abe in ZZ Certificate Parish Q, Viewed, ReissueCount 1; Baptism of One, Abe in Q, Pending (the second request, CR0002); Baptism of One, Ben in P, Canceled), TotalCount 3';
EXEC Parish.usp_CertificateRequest_Manage @ActionId = 5, @ParishId = @p, @UserId = @uA, @RoleId = 10, @Items = @None;
PRINT N'R2 action 6 (parish Q, status Viewed): 1 row CR0001 Baptism of One, Abe, requester "One, Abe", TotalCount 1; parish P with status Pending: none; a member (role 10) of Q: none';
EXEC Parish.usp_CertificateRequest_Manage @ActionId = 6, @ParishId = @q, @UserId = @staffQ, @RoleId = 7, @Status = 4, @Items = @None;
EXEC Parish.usp_CertificateRequest_Manage @ActionId = 6, @ParishId = @p, @UserId = @adminP, @RoleId = 1, @Status = 1, @Items = @None;
EXEC Parish.usp_CertificateRequest_Manage @ActionId = 6, @ParishId = @q, @UserId = @memberQ, @RoleId = 10, @Items = @None;

-- 11. The filtered unique index and an unknown ActionId (statement errors only, the transaction stays usable).
SET XACT_ABORT OFF;
SET @err = 0;
BEGIN TRY
    INSERT INTO Parish.CertificateRequestItem (RequestId, Kind, EntryId, MemberId, IssuingParishId) VALUES (@rid, 1, @bapA, @a, @q);
END TRY
BEGIN CATCH
    SET @err = ERROR_NUMBER();
END CATCH
INSERT INTO @Results (Name, Pass) SELECT N'T37 a second open item of the same entry breaks the unique index', CASE WHEN @err IN (2601, 2627) AND XACT_STATE() = 1 THEN 1 ELSE 0 END;
SET @err = 0;
BEGIN TRY
    EXEC Parish.usp_CertificateRequest_Manage @ActionId = 99, @ParishId = @p, @UserId = @uA, @Items = @None;  -- 13 and 14 exist since script 859
END TRY
BEGIN CATCH
    SET @err = ERROR_NUMBER();
END CATCH
SET XACT_ABORT ON;
INSERT INTO @Results (Name, Pass) SELECT N'T38 an unknown ActionId throws 50001', CASE WHEN @err = 50001 THEN 1 ELSE 0 END;

ROLLBACK TRANSACTION;

SELECT No, Name, CASE WHEN Pass = 1 THEN N'PASS' ELSE N'FAIL' END AS Outcome FROM @Results ORDER BY No;
SELECT COUNT(1) AS Total, SUM(CAST(Pass AS int)) AS Passed, COUNT(1) - SUM(CAST(Pass AS int)) AS Failed FROM @Results;
SELECT CASE WHEN NOT EXISTS (SELECT 1 FROM dbo.Diocese WHERE Name = N'ZZ Certificate Test Diocese') THEN N'PASS rolled back' ELSE N'FAIL rows left' END AS Cleanup;
