-- Database test of script 083 (Diocese.usp_Person_Manage, pastors only: roles 4, 6, 11, 12): every action and every result code, in ONE transaction that is rolled back at the end, with fictional data
-- (a temporary diocese, a second diocese to prove the scope, parishes, a mission parish, institutes, a vicariate). Nothing is left behind.
-- Run: sqlcmd -S <server> -d <database> -C -I -b -i db-test-083-person.sql      (prints one line per case: Case, Expected, Actual, Pass; then the summary)
SET NOCOUNT ON;
SET XACT_ABORT OFF;
BEGIN TRANSACTION;

CREATE TABLE #r (Seq int IDENTITY (1, 1), CaseName nvarchar(120), Expected nvarchar(60), Actual nvarchar(60), Pass AS (CASE WHEN Expected = Actual THEN 'Pass' ELSE 'FAIL' END));
CREATE TABLE #x (Result int);
GO

DECLARE @d int, @d2 int, @p1 int, @p2 int, @px int, @m1 int, @r int, @pw1 int, @pw2 int, @assoc int, @asst int, @bishop int, @id int,
        @eduHigher int, @eduBach int, @eduHigh int, @progTheo int, @progScience int, @stageMen int, @stageWomen int, @country2 int, @stateUs int, @stateCa int, @s int, @t nvarchar(60), @sacr nvarchar(max);

INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ Person Test Diocese'); SET @d = SCOPE_IDENTITY();
INSERT INTO dbo.Diocese (Name) VALUES (N'ZZ Person Other Diocese'); SET @d2 = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email, IsMemberRegistrationEnabled)
VALUES (@d, N'P1', N'ZZ Parish One', N'St One', '2000-01-01', '2000-01-01', N'1 Road', N'Town', N'11111', 1, N'(111) 111-1111', N'zz1@test.local', 0); SET @p1 = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email, IsMemberRegistrationEnabled)
VALUES (@d, N'P2', N'ZZ Parish Two', N'St Two', '2000-01-01', '2000-01-01', N'2 Road', N'Town', N'11111', 1, N'(111) 111-1112', N'zz2@test.local', 0); SET @p2 = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email, IsMemberRegistrationEnabled)
VALUES (@d2, N'PX', N'ZZ Parish Other', N'St X', '2000-01-01', '2000-01-01', N'3 Road', N'Town', N'11111', 1, N'(111) 111-1113', N'zzx@test.local', 0); SET @px = SCOPE_IDENTITY();
INSERT INTO dbo.Parish (DioceseId, MainParishId, Code, Name, Patron, StartedOn, EstablishedOn, AddressLine1, City, ZipCode, CountryId, Mobile, Email, IsMemberRegistrationEnabled)
VALUES (@d, @p1, N'M1', N'ZZ Mission One', N'St M', '2000-01-01', '2000-01-01', N'4 Road', N'Hamlet', N'11111', 1, N'(111) 111-1114', N'zzm@test.local', 0); SET @m1 = SCOPE_IDENTITY();

SELECT @eduHigh = Id FROM dbo.EducationLevel WHERE Id = 3;      -- Secondary Education: a program is not allowed up to level 3
SELECT @eduBach = Id FROM dbo.EducationLevel WHERE Id = 4;      -- Under Graduation: a program is required
SELECT @eduHigher = Id FROM dbo.EducationLevel WHERE Id = 5;    -- Post Graduation
SELECT TOP 1 @progTheo = Id FROM dbo.EducationProgram WHERE EducationLevelId = 4 ORDER BY Id;
SELECT TOP 1 @progScience = Id FROM dbo.EducationProgram WHERE EducationLevelId = 5 ORDER BY Id;
SELECT TOP 1 @stageMen = Id FROM dbo.FormationStage WHERE IsForWomen = 0 ORDER BY Id;
SELECT TOP 1 @stageWomen = Id FROM dbo.FormationStage WHERE IsForWomen = 1 ORDER BY Id;
SELECT TOP 1 @country2 = Id FROM dbo.Country WHERE Id = 2;
SELECT TOP 1 @stateUs = Id FROM dbo.State WHERE CountryId = 1 ORDER BY Id;
SELECT TOP 1 @stateCa = Id FROM dbo.State WHERE CountryId = 2 ORDER BY Id;

DECLARE @edu nvarchar(max) = CONCAT(N'[{"EducationLevelId":', @eduBach, N',"EducationProgramId":', @progTheo, N',"Institution":"ZZ Seminary","YearOfPassing":2005,"Notes":"<p>n</p>"},{"EducationLevelId":', @eduHigh, N',"Institution":"ZZ School","YearOfPassing":1995}]');
DECLARE @form nvarchar(max) = CONCAT(N'[{"FormationStageId":', @stageMen, N',"Institution":"ZZ House","DateFrom":"2001-01-01","DateTo":"2003-01-01","Place":"Rome","Head":"Fr Head"}]');
SET @sacr = N'{"BaptismDate":"1980-02-03","BaptismGodFather":"GF","BaptismParish":"BP","OrdinationDate":"2008-05-06","OrdinationBishop":"Bp X","BurialRites":"Rite"}';
DECLARE @formWomen nvarchar(max) = CONCAT(N'[{"FormationStageId":', @stageWomen, N',"Institution":"ZZ Convent","DateFrom":"2001-01-01","DateTo":"2001-01-01","Head":"Sr Head"}]');
DECLARE @eduWrongLevel nvarchar(max) = CONCAT(N'[{"EducationLevelId":', @eduBach, N',"EducationProgramId":', @progScience, N',"Institution":"I","YearOfPassing":2000}]');
DECLARE @eduNoProgram nvarchar(max) = CONCAT(N'[{"EducationLevelId":', @eduBach, N',"Institution":"I","YearOfPassing":2000}]');
DECLARE @eduProgramNotAllowed nvarchar(max) = CONCAT(N'[{"EducationLevelId":', @eduHigh, N',"EducationProgramId":', @progTheo, N',"Institution":"I","YearOfPassing":2000}]');
DECLARE @formBackwards nvarchar(max) = CONCAT(N'[{"FormationStageId":', @stageMen, N',"Institution":"I","DateFrom":"2003-01-01","DateTo":"2001-01-01","Head":"H"}]');
DECLARE @formMenForWomen nvarchar(max) = CONCAT(N'[{"FormationStageId":', @stageMen, N',"Institution":"I","DateFrom":"2001-01-01","DateTo":"2001-02-01","Head":"H"}]');

-- ===== INSERT: success paths =====
DELETE #x; INSERT #x EXEC Diocese.usp_Person_Manage @ActionId = 1, @DioceseId = @d, @RoleId = 6, @FirstName = N'Peter', @LastName = N'One', @LoginEmail = N'peter@zz.local', @Password = N'Passw0rd!x',
    @HasPortalAccess = 1, @ParishId = @p1, @ContactEmail = N'peter.contact@zz.local', @Mobile = N'(222) 222-2222', @BirthDate = '1970-01-01', @StateId = @stateUs, @CountryId = 1,
    @Sacrament = @sacr, @Education = @edu, @Formation = @form, @CreatedBy = NULL;
SELECT @pw1 = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('insert pastor returns an id', '1', CASE WHEN @pw1 > 0 THEN '1' ELSE '0' END);
INSERT #r (CaseName, Expected, Actual) VALUES ('pastor: account role/parish/access', '6|' + CAST(@p1 AS varchar) + '|1', (SELECT CAST(PrimaryRoleId AS varchar) + '|' + CAST(ParishId AS varchar) + '|' + CAST(HasDiocesePortalAccess AS varchar) FROM dbo.UserDetails WHERE Id = @pw1));
INSERT #r (CaseName, Expected, Actual) VALUES ('pastor: password stored and matches', '1', (SELECT CAST(dbo.fn_PasswordMatches(PasswordEncrypted, N'Passw0rd!x') AS varchar) FROM dbo.UserDetails WHERE Id = @pw1));
INSERT #r (CaseName, Expected, Actual) VALUES ('pastor: UserRole row', '1', (SELECT CAST(COUNT(*) AS varchar) FROM dbo.UserRole WHERE UserId = @pw1 AND RoleId = 6));
INSERT #r (CaseName, Expected, Actual) VALUES ('pastor: Parish.PastorId set', CAST(@pw1 AS varchar), (SELECT CAST(PastorId AS varchar) FROM dbo.Parish WHERE Id = @p1));
INSERT #r (CaseName, Expected, Actual) VALUES ('pastor: one open history row for the parish', '1|6', (SELECT CAST(COUNT(*) AS varchar) + '|' + CAST(MAX(RoleId) AS varchar) FROM dbo.PriestHistory WHERE UserId = @pw1 AND ParishId = @p1 AND DateTo IS NULL));
INSERT #r (CaseName, Expected, Actual) VALUES ('pastor: person row and contact e-mail', 'peter.contact@zz.local', (SELECT ContactEmail FROM Diocese.Person WHERE UserId = @pw1));
INSERT #r (CaseName, Expected, Actual) VALUES ('pastor: sacrament row (baptism, ordination, rites)', '1980-02-03|2008-05-06|Rite', (SELECT CONVERT(varchar(10), BaptismDate, 23) + '|' + CONVERT(varchar(10), OrdinationDate, 23) + '|' + BurialRites FROM Diocese.PersonSacrament WHERE UserId = @pw1));
INSERT #r (CaseName, Expected, Actual) VALUES ('pastor: 2 education rows, 1 formation row', '2|1', (SELECT CAST((SELECT COUNT(*) FROM Diocese.PersonEducation WHERE UserId = @pw1) AS varchar) + '|' + CAST((SELECT COUNT(*) FROM Diocese.PersonFormation WHERE UserId = @pw1) AS varchar)));

DELETE #x; INSERT #x EXEC Diocese.usp_Person_Manage @ActionId = 1, @DioceseId = @d, @RoleId = 6, @FirstName = N'Paul', @LastName = N'Two', @LoginEmail = N'paul@zz.local', @Password = N'Passw0rd!y',
    @HasPortalAccess = 1, @ParishId = @p1, @ContactEmail = N'paul.contact@zz.local', @CreatedBy = NULL;
SELECT @pw2 = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('second pastor of the same parish returns an id', '1', CASE WHEN @pw2 > 0 THEN '1' ELSE '0' END);
INSERT #r (CaseName, Expected, Actual) VALUES ('second pastor replaces the first: PastorId', CAST(@pw2 AS varchar), (SELECT CAST(PastorId AS varchar) FROM dbo.Parish WHERE Id = @p1));
INSERT #r (CaseName, Expected, Actual) VALUES ('previous pastor detached (ParishId NULL)', 'NULL', (SELECT ISNULL(CAST(ParishId AS varchar), 'NULL') FROM dbo.UserDetails WHERE Id = @pw1));
INSERT #r (CaseName, Expected, Actual) VALUES ('previous pastor history closed, new one open', '0|1', (SELECT CAST((SELECT COUNT(*) FROM dbo.PriestHistory WHERE UserId = @pw1 AND DateTo IS NULL) AS varchar) + '|' + CAST((SELECT COUNT(*) FROM dbo.PriestHistory WHERE UserId = @pw2 AND DateTo IS NULL) AS varchar)));

DELETE #x; INSERT #x EXEC Diocese.usp_Person_Manage @ActionId = 1, @DioceseId = @d, @RoleId = 11, @FirstName = N'Anna', @LastName = N'Assoc', @ContactEmail = N'assoc@zz.local', @ParishId = @p1, @CreatedBy = NULL;
SELECT @assoc = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('associate pastor: ParishClergy row (role 11)', '1', (SELECT CAST(COUNT(*) AS varchar) FROM dbo.ParishClergy WHERE ParishId = @p1 AND UserId = @assoc AND RoleId = 11));
INSERT #r (CaseName, Expected, Actual) VALUES ('associate pastor: open history role 11', '11', (SELECT CAST(RoleId AS varchar) FROM dbo.PriestHistory WHERE UserId = @assoc AND DateTo IS NULL));
INSERT #r (CaseName, Expected, Actual) VALUES ('associate pastor: access off, login = contact e-mail', '0|assoc@zz.local', (SELECT CAST(HasDiocesePortalAccess AS varchar) + '|' + Email FROM dbo.UserDetails WHERE Id = @assoc));
DELETE #x; INSERT #x EXEC Diocese.usp_Person_Manage @ActionId = 1, @DioceseId = @d, @RoleId = 12, @FirstName = N'Alan', @LastName = N'Asst', @ContactEmail = N'asst@zz.local', @ParishId = @p2, @CreatedBy = NULL;
SELECT @asst = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('assistant pastor: ParishClergy row (role 12)', '1', (SELECT CAST(COUNT(*) AS varchar) FROM dbo.ParishClergy WHERE ParishId = @p2 AND UserId = @asst AND RoleId = 12));

DELETE #x; INSERT #x EXEC Diocese.usp_Person_Manage @ActionId = 1, @DioceseId = @d, @RoleId = 4, @FirstName = N'Bernard', @LastName = N'Bishop', @ContactEmail = N'bishop@zz.local', @ParishId = @p1, @CreatedBy = NULL;
SELECT @bishop = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('bishop: parish ignored, no history', 'NULL|0', (SELECT ISNULL(CAST(ParishId AS varchar), 'NULL') + '|' + CAST((SELECT COUNT(*) FROM dbo.PriestHistory WHERE UserId = @bishop) AS varchar) FROM dbo.UserDetails WHERE Id = @bishop));
DELETE #x; INSERT #x EXEC Diocese.usp_Person_Manage @ActionId = 1, @DioceseId = @d, @RoleId = 4, @FirstName = N'Second', @LastName = N'Bishop', @ContactEmail = N'bishop2@zz.local', @CreatedBy = NULL;
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('second live bishop in the diocese: -95', '-95', CAST(@r AS varchar));


-- ===== INSERT: every refusal =====
DELETE #x; INSERT #x EXEC Diocese.usp_Person_Manage @ActionId = 1, @DioceseId = @d, @RoleId = 10, @FirstName = N'X', @ContactEmail = N'x1@zz.local'; SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('role not of the module (a Member, role 10): -2', '-2', CAST(@r AS varchar));
DELETE #x; INSERT #x EXEC Diocese.usp_Person_Manage @ActionId = 1, @DioceseId = @d, @FirstName = N'X', @ContactEmail = N'x1@zz.local'; SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('no role: -2', '-2', CAST(@r AS varchar));
DELETE #x; INSERT #x EXEC Diocese.usp_Person_Manage @ActionId = 1, @DioceseId = @d, @RoleId = 6, @FirstName = N'X'; SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('no login and no contact e-mail: -10', '-10', CAST(@r AS varchar));
DELETE #x; INSERT #x EXEC Diocese.usp_Person_Manage @ActionId = 1, @DioceseId = @d, @RoleId = 6, @FirstName = N'X', @ContactEmail = N'x2@zz.local', @HasPortalAccess = 1; SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('sign-in access without a password: -11', '-11', CAST(@r AS varchar));
DELETE #x; INSERT #x EXEC Diocese.usp_Person_Manage @ActionId = 1, @DioceseId = @d, @RoleId = 6, @FirstName = N'X', @LoginEmail = N'peter@zz.local'; SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('login e-mail used by a live account: -99', '-99', CAST(@r AS varchar));
DELETE #x; INSERT #x EXEC Diocese.usp_Person_Manage @ActionId = 1, @DioceseId = @d, @RoleId = 6, @FirstName = N'X', @LoginEmail = N'other@zz.local', @ContactEmail = N'peter.contact@zz.local'; SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('contact e-mail used by a live person: -97', '-97', CAST(@r AS varchar));
DELETE #x; INSERT #x EXEC Diocese.usp_Person_Manage @ActionId = 1, @DioceseId = @d, @RoleId = 6, @FirstName = N'X', @ContactEmail = N'x3@zz.local', @ParishId = @px; SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('parish of another diocese: -5', '-5', CAST(@r AS varchar));
DELETE #x; INSERT #x EXEC Diocese.usp_Person_Manage @ActionId = 1, @DioceseId = @d, @RoleId = 6, @FirstName = N'X', @ContactEmail = N'x3@zz.local', @ParishId = @m1; SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('a mission parish as the posting: -5', '-5', CAST(@r AS varchar));
DELETE #x; INSERT #x EXEC Diocese.usp_Person_Manage @ActionId = 1, @DioceseId = @d, @RoleId = 6, @FirstName = N'X', @ContactEmail = N'x3@zz.local', @MissionParishId = @p1; SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('a main parish as the mission parish: -5', '-5', CAST(@r AS varchar));
DELETE #x; INSERT #x EXEC Diocese.usp_Person_Manage @ActionId = 1, @DioceseId = @d, @RoleId = 6, @FirstName = N'X', @ContactEmail = N'x3@zz.local', @StateId = @stateCa, @CountryId = 1; SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('state of another country: -7', '-7', CAST(@r AS varchar));
DELETE #x; INSERT #x EXEC Diocese.usp_Person_Manage @ActionId = 1, @DioceseId = @d, @RoleId = 6, @FirstName = N'X', @ContactEmail = N'x3@zz.local', @MailingSameAsAddress = 0, @MailingStateId = @stateCa, @MailingCountryId = 1; SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('mailing state of another country: -7', '-7', CAST(@r AS varchar));
DELETE #x; INSERT #x EXEC Diocese.usp_Person_Manage @ActionId = 1, @DioceseId = @d, @RoleId = 6, @FirstName = N'X', @ContactEmail = N'x3@zz.local', @Education = @eduWrongLevel; SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('program of another level: -8', '-8', CAST(@r AS varchar));
DELETE #x; INSERT #x EXEC Diocese.usp_Person_Manage @ActionId = 1, @DioceseId = @d, @RoleId = 6, @FirstName = N'X', @ContactEmail = N'x3@zz.local', @Education = @eduNoProgram; SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('program missing for a level with programs: -8', '-8', CAST(@r AS varchar));
DELETE #x; INSERT #x EXEC Diocese.usp_Person_Manage @ActionId = 1, @DioceseId = @d, @RoleId = 6, @FirstName = N'X', @ContactEmail = N'x3@zz.local', @Education = @eduProgramNotAllowed; SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('program for a level without programs: -8', '-8', CAST(@r AS varchar));
DELETE #x; INSERT #x EXEC Diocese.usp_Person_Manage @ActionId = 1, @DioceseId = @d, @RoleId = 6, @FirstName = N'X', @ContactEmail = N'x3@zz.local', @Education = N'[{"EducationLevelId":99999,"Institution":"I","YearOfPassing":2000}]'; SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('unknown education level: -8', '-8', CAST(@r AS varchar));
DELETE #x; INSERT #x EXEC Diocese.usp_Person_Manage @ActionId = 1, @DioceseId = @d, @RoleId = 6, @FirstName = N'X', @ContactEmail = N'x3@zz.local', @Formation = @formBackwards; SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('formation DateTo before DateFrom: -9', '-9', CAST(@r AS varchar));
DELETE #x; INSERT #x EXEC Diocese.usp_Person_Manage @ActionId = 1, @DioceseId = @d, @RoleId = 6, @FirstName = N'X', @ContactEmail = N'x3@zz.local', @Formation = @formWomen; SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('a women formation stage for a pastor: -9', '-9', CAST(@r AS varchar));
INSERT #r (CaseName, Expected, Actual) VALUES ('a refused insert left nothing behind (x3 contact e-mail)', '0', (SELECT CAST(COUNT(*) AS varchar) FROM dbo.UserDetails WHERE Email = N'x3@zz.local'));

-- ===== UPDATE =====
UPDATE Diocese.Person SET PhotoFileName = N'photo1.png', SignatureFileName = N'sign1.png' WHERE UserId = @pw2;
DELETE #x; INSERT #x EXEC Diocese.usp_Person_Manage @ActionId = 2, @DioceseId = @d, @Id = @pw2, @FirstName = N'Paul', @LastName = N'Renamed', @LoginEmail = N'paul@zz.local', @HasPortalAccess = 1, @IsLocked = 1,
    @ContactEmail = N'paul.contact@zz.local', @Mobile = N'(333) 333-3333', @Notes = N'tags', @UpdatedBy = NULL;
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('update pastor: 1', '1', CAST(@r AS varchar));
INSERT #r (CaseName, Expected, Actual) VALUES ('update: name, locked, mobile, notes', 'Renamed|1|(333) 333-3333|tags', (SELECT u.LastName + '|' + CAST(u.IsLocked AS varchar) + '|' + pe.Mobile + '|' + pe.Notes FROM dbo.UserDetails u JOIN Diocese.Person pe ON pe.UserId = u.Id WHERE u.Id = @pw2));
INSERT #r (CaseName, Expected, Actual) VALUES ('update with a NULL password keeps the password', '1', (SELECT CAST(dbo.fn_PasswordMatches(PasswordEncrypted, N'Passw0rd!y') AS varchar) FROM dbo.UserDetails WHERE Id = @pw2));
INSERT #r (CaseName, Expected, Actual) VALUES ('update with NULL file names keeps them', 'photo1.png|sign1.png', (SELECT PhotoFileName + '|' + SignatureFileName FROM Diocese.Person WHERE UserId = @pw2));
INSERT #r (CaseName, Expected, Actual) VALUES ('update never changes role, parish or posting', '6|' + CAST(@p1 AS varchar) + '|1', (SELECT CAST(PrimaryRoleId AS varchar) + '|' + CAST(ParishId AS varchar) + '|' + CAST((SELECT COUNT(*) FROM dbo.PriestHistory WHERE UserId = @pw2 AND DateTo IS NULL) AS varchar) FROM dbo.UserDetails WHERE Id = @pw2));
DELETE #x; INSERT #x EXEC Diocese.usp_Person_Manage @ActionId = 2, @DioceseId = @d, @Id = @pw2, @FirstName = N'Paul', @LoginEmail = N'paul@zz.local', @Password = N'NewPassw0rd!', @HasPortalAccess = 1, @ContactEmail = N'paul.contact@zz.local',
    @PhotoFileName = N'photo2.png', @Education = @edu, @Formation = @form, @Sacrament = @sacr, @UpdatedBy = NULL;
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('update with a new password, photo, education, formation, sacraments: 1', '1', CAST(@r AS varchar));
INSERT #r (CaseName, Expected, Actual) VALUES ('update: new password matches, old does not', '1|0', (SELECT CAST(dbo.fn_PasswordMatches(PasswordEncrypted, N'NewPassw0rd!') AS varchar) + '|' + CAST(dbo.fn_PasswordMatches(PasswordEncrypted, N'Passw0rd!y') AS varchar) FROM dbo.UserDetails WHERE Id = @pw2));
INSERT #r (CaseName, Expected, Actual) VALUES ('update: photo replaced, signature kept', 'photo2.png|sign1.png', (SELECT PhotoFileName + '|' + SignatureFileName FROM Diocese.Person WHERE UserId = @pw2));
INSERT #r (CaseName, Expected, Actual) VALUES ('update: education 2, formation 1, sacrament 1 row', '2|1|1', (SELECT CAST((SELECT COUNT(*) FROM Diocese.PersonEducation WHERE UserId = @pw2) AS varchar) + '|' + CAST((SELECT COUNT(*) FROM Diocese.PersonFormation WHERE UserId = @pw2) AS varchar) + '|' + CAST((SELECT COUNT(*) FROM Diocese.PersonSacrament WHERE UserId = @pw2) AS varchar)));
DELETE #x; INSERT #x EXEC Diocese.usp_Person_Manage @ActionId = 2, @DioceseId = @d, @Id = @pw2, @FirstName = N'Paul', @LoginEmail = N'paul@zz.local', @HasPortalAccess = 1, @ContactEmail = N'paul.contact@zz.local', @Education = N'[]', @UpdatedBy = NULL;
INSERT #r (CaseName, Expected, Actual) VALUES ('update with [] clears education, NULL formation keeps it', '0|1', (SELECT CAST((SELECT COUNT(*) FROM Diocese.PersonEducation WHERE UserId = @pw2) AS varchar) + '|' + CAST((SELECT COUNT(*) FROM Diocese.PersonFormation WHERE UserId = @pw2) AS varchar)));
DELETE #x; INSERT #x EXEC Diocese.usp_Person_Manage @ActionId = 2, @DioceseId = @d, @Id = 0, @FirstName = N'X', @ContactEmail = N'x4@zz.local'; SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('update a missing person: 0', '0', CAST(@r AS varchar));
DELETE #x; INSERT #x EXEC Diocese.usp_Person_Manage @ActionId = 2, @DioceseId = @d2, @Id = @pw2, @FirstName = N'X', @ContactEmail = N'x4@zz.local'; SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('update from another diocese: 0', '0', CAST(@r AS varchar));
DELETE #x; INSERT #x EXEC Diocese.usp_Person_Manage @ActionId = 2, @DioceseId = @d, @Id = @pw2, @FirstName = N'Paul', @LoginEmail = N'peter@zz.local', @ContactEmail = N'paul.contact@zz.local'; SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('update to a login e-mail of another account: -99', '-99', CAST(@r AS varchar));
DELETE #x; INSERT #x EXEC Diocese.usp_Person_Manage @ActionId = 2, @DioceseId = @d, @Id = @pw2, @FirstName = N'Paul', @LoginEmail = N'paul@zz.local', @ContactEmail = N'peter.contact@zz.local'; SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('update to a contact e-mail of another person: -97', '-97', CAST(@r AS varchar));
DELETE #x; INSERT #x EXEC Diocese.usp_Person_Manage @ActionId = 2, @DioceseId = @d, @Id = @assoc, @FirstName = N'Anna', @ContactEmail = N'assoc@zz.local', @HasPortalAccess = 1; SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('turn sign-in on with no password (random one stored): -11', '-11', CAST(@r AS varchar));
DELETE #x; INSERT #x EXEC Diocese.usp_Person_Manage @ActionId = 2, @DioceseId = @d, @Id = @assoc, @FirstName = N'Anna', @ContactEmail = N'assoc@zz.local', @HasPortalAccess = 1, @Password = N'Passw0rd!z'; SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('turn sign-in on with a password: 1', '1', CAST(@r AS varchar));
INSERT #r (CaseName, Expected, Actual) VALUES ('associate pastor: access on and password matches', '1|1', (SELECT CAST(HasDiocesePortalAccess AS varchar) + '|' + CAST(dbo.fn_PasswordMatches(PasswordEncrypted, N'Passw0rd!z') AS varchar) FROM dbo.UserDetails WHERE Id = @assoc));
DELETE Diocese.PersonSacrament WHERE UserId = @asst; DELETE Diocese.Person WHERE UserId = @asst;
DELETE #x; INSERT #x EXEC Diocese.usp_Person_Manage @ActionId = 2, @DioceseId = @d, @Id = @asst, @FirstName = N'Alan', @ContactEmail = N'asst@zz.local', @Mobile = N'(444) 444-4444', @Sacrament = N'{"BaptismDate":"1990-01-01"}'; SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('update an account that has no person row creates it: 1', '1|(444) 444-4444|1990-01-01', CAST(@r AS varchar) + '|' + (SELECT Mobile FROM Diocese.Person WHERE UserId = @asst) + '|' + (SELECT CONVERT(varchar(10), BaptismDate, 23) FROM Diocese.PersonSacrament WHERE UserId = @asst));

-- ===== GET BY ID (five result sets; the first row has no password column) =====
INSERT #r (CaseName, Expected, Actual) VALUES ('get: no password column in the profile set', '0', (SELECT CAST(COUNT(*) AS varchar) FROM sys.dm_exec_describe_first_result_set(N'EXEC Diocese.usp_Person_Manage @ActionId = 4, @DioceseId = 1, @Id = 1', NULL, 0) WHERE name LIKE N'%assword%'));
SELECT 'get pastor (5 sets: profile, sacrament, education, formation, history)' AS Info;
EXEC Diocese.usp_Person_Manage @ActionId = 4, @DioceseId = @d, @Id = @pw1;
SELECT 'get a missing person (5 empty sets)' AS Info;
EXEC Diocese.usp_Person_Manage @ActionId = 4, @DioceseId = @d, @Id = 0;
SELECT 'get a pastor through another diocese (empty)' AS Info;
EXEC Diocese.usp_Person_Manage @ActionId = 4, @DioceseId = @d2, @Id = @pw1;

-- ===== LIST =====
SELECT 'list pastors module (roles 4, 6, 11, 12), default sort' AS Info;
EXEC Diocese.usp_Person_Manage @ActionId = 5, @DioceseId = @d;
SELECT 'list pastors sorted by parishName desc, search A' AS Info;
EXEC Diocese.usp_Person_Manage @ActionId = 5, @DioceseId = @d, @SortBy = N'parishName', @SortDescending = 1, @Search = N'A';
SELECT 'list pastors page 2 of size 2 sorted by lastName' AS Info;
EXEC Diocese.usp_Person_Manage @ActionId = 5, @DioceseId = @d, @SortBy = N'lastName', @PageNumber = 2, @PageSize = 2;
SELECT 'list of the other diocese (empty)' AS Info;
EXEC Diocese.usp_Person_Manage @ActionId = 5, @DioceseId = @d2;
SELECT 'list sorts roleName, designationName, email' AS Info;
EXEC Diocese.usp_Person_Manage @ActionId = 5, @DioceseId = @d, @SortBy = N'roleName';
EXEC Diocese.usp_Person_Manage @ActionId = 5, @DioceseId = @d, @SortBy = N'designationName';
EXEC Diocese.usp_Person_Manage @ActionId = 5, @DioceseId = @d, @SortBy = N'email', @SortDescending = 1;

-- ===== FORM LISTS (eleven sets) =====
SELECT 'form lists, pastors module, parish p1 (blood groups, prefixes 6 rows, designations for pastors, levels, programs, stages for men, parishes, mission parishes of p1, institutes EMPTY, countries, states, roles 4)' AS Info;
EXEC Diocese.usp_Person_Manage @ActionId = 6, @DioceseId = @d, @ParishId = @p1;

-- ===== FILE NAMES =====
SELECT 'file names of pastor 2 (photo2.png, sign1.png) and of a missing person (empty)' AS Info;
EXEC Diocese.usp_Person_Manage @ActionId = 7, @DioceseId = @d, @Id = @pw2;
EXEC Diocese.usp_Person_Manage @ActionId = 7, @DioceseId = @d, @Id = 0;

-- ===== PROMOTE =====

-- ===== DELETE =====
DELETE #x; INSERT #x EXEC Diocese.usp_Person_Manage @ActionId = 3, @DioceseId = @d, @Id = @pw2; SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('delete the pastor of a parish: -4', '-4', CAST(@r AS varchar));
DELETE #x; INSERT #x EXEC Diocese.usp_Person_Manage @ActionId = 3, @DioceseId = @d, @Id = @assoc; SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('delete a member of a parish clergy: -4', '-4', CAST(@r AS varchar));
DELETE #x; INSERT #x EXEC Diocese.usp_Person_Manage @ActionId = 1, @DioceseId = @d, @RoleId = 6, @FirstName = N'Victor', @ContactEmail = N'victor@zz.local', @CreatedBy = NULL; SELECT @id = Result FROM #x;
INSERT INTO dbo.Vicariate (DioceseId, Code, Name, VicarId, StartedOn, EstablishedOn, Mobile, Email) VALUES (@d, N'ZV', N'ZZ Vicariate', @id, '2000-01-01', '2000-01-01', N'(111) 111-1115', N'zzv@test.local');
DELETE #x; INSERT #x EXEC Diocese.usp_Person_Manage @ActionId = 3, @DioceseId = @d, @Id = @id; SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('delete the vicar of a vicariate: -4', '-4', CAST(@r AS varchar));
DELETE #x; INSERT #x EXEC Diocese.usp_Person_Manage @ActionId = 3, @DioceseId = @d, @Id = @pw1; SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('delete a detached ex-pastor (not referred): 1', '1', CAST(@r AS varchar));
INSERT #r (CaseName, Expected, Actual) VALUES ('deleted: account soft deleted and inactive, person deleted', '1|0|1', (SELECT CAST(u.IsDeleted AS varchar) + '|' + CAST(u.IsActive AS varchar) + '|' + CAST(pe.IsDeleted AS varchar) FROM dbo.UserDetails u JOIN Diocese.Person pe ON pe.UserId = u.Id WHERE u.Id = @pw1));
DELETE #x; INSERT #x EXEC Diocese.usp_Person_Manage @ActionId = 3, @DioceseId = @d, @Id = @pw1; SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('delete again: 0', '0', CAST(@r AS varchar));
DELETE #x; INSERT #x EXEC Diocese.usp_Person_Manage @ActionId = 3, @DioceseId = @d2, @Id = @asst; SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('delete through another diocese: 0', '0', CAST(@r AS varchar));
DELETE #x; INSERT #x EXEC Diocese.usp_Person_Manage @ActionId = 1, @DioceseId = @d, @RoleId = 6, @FirstName = N'Peter', @LastName = N'Again', @LoginEmail = N'peter@zz.local', @Password = N'Passw0rd!w', @HasPortalAccess = 1, @ContactEmail = N'peter.contact@zz.local', @CreatedBy = NULL;
SELECT @r = Result FROM #x; INSERT #r (CaseName, Expected, Actual) VALUES ('a deleted person frees the login and contact e-mail for a new person', '1', CASE WHEN @r > 0 THEN '1' ELSE CAST(@r AS varchar) END);


SELECT Seq, CaseName, Expected, Actual, Pass FROM #r ORDER BY Seq;
SELECT COUNT(*) AS Cases, SUM(CASE WHEN Pass = 'Pass' THEN 1 ELSE 0 END) AS Passed, SUM(CASE WHEN Pass = 'FAIL' THEN 1 ELSE 0 END) AS Failed FROM #r;
ROLLBACK TRANSACTION;
SELECT (SELECT COUNT(*) FROM dbo.Diocese WHERE Name LIKE N'ZZ Person%') AS LeftOverDioceses, (SELECT COUNT(*) FROM dbo.UserDetails WHERE Email LIKE N'%@zz.local') AS LeftOverUsers;

-- ===== UNKNOWN ACTION / ROLE TYPE / JSON (a THROW dooms the open transaction, so these run after the rollback, on rows that do not exist) =====
BEGIN TRY EXEC Diocese.usp_Person_Manage @ActionId = 9, @DioceseId = 0; END TRY BEGIN CATCH SELECT 'unknown ActionId throws 50001' AS CaseName, '50001' AS Expected, CAST(ERROR_NUMBER() AS varchar) AS Actual, CASE WHEN ERROR_NUMBER() = 50001 THEN 'Pass' ELSE 'FAIL' END AS Pass; END CATCH
BEGIN TRY EXEC Diocese.usp_Person_Manage @ActionId = 1, @DioceseId = 0, @RoleId = 6, @FirstName = N'J', @ContactEmail = N'j@zz.local', @Education = N'not json'; END TRY BEGIN CATCH SELECT 'invalid JSON throws 50003' AS CaseName, '50003' AS Expected, CAST(ERROR_NUMBER() AS varchar) AS Actual, CASE WHEN ERROR_NUMBER() = 50003 THEN 'Pass' ELSE 'FAIL' END AS Pass; END CATCH