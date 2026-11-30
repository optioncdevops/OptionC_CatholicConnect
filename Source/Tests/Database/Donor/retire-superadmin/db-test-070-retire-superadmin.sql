-- Row-level check of script 070 (the SuperAdmin role retired; the default survey per organisation, owned by its Admin), inside one transaction
-- that is rolled back (nothing stays). Uses organisation 1040 (Admin 1396, demo donor 1638, the fund-raising event of the walkthrough or any
-- live one) and the development SuperAdmin accounts. Run: sqlcmd -C -I -b -d optionccom_ed -i db-test-070-retire-superadmin.sql
-- Each check returns one row: CHECK <name> PASS or FAIL.

SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @Org int = 1040, @Admin int = 1396, @Donor int = 1638, @Other int = 1086;
DECLARE @SuperAdmin int = (SELECT TOP (1) UserId FROM dbo.UserDetails WHERE DMSRoleId = 1 AND ISNULL(IsDeleted, 0) = 0 AND OrgId > 0 ORDER BY UserId);
DECLARE @Shared int = (SELECT TOP (1) SurveyId FROM Survey.SurveyDetails WHERE IsDefault = 1 AND ISNULL(OrgId, 0) = 0 AND IsDeleted = 0 AND EMSEventId IS NULL ORDER BY SurveyId);
DECLARE @Event int = (SELECT TOP (1) e.EventId FROM Donor.Event AS e WHERE e.OrgId = @Org AND e.IsFundRaising = 1 AND e.IsDeleted = 0 AND e.StatusId = 2
                       AND NOT EXISTS (SELECT 1 FROM Survey.SurveyDetails AS s WHERE s.EventId = e.EventId AND s.IsDeleted = 0 AND s.IsDefault = 0)
                     ORDER BY e.EventId DESC);
DECLARE @Q Donor.SurveyQuestionList, @O Donor.SurveyOptionList, @A Donor.SurveyAnswerList;
DECLARE @c TABLE (Outcome int, SurveyId int);
DECLARE @res TABLE (Outcome int);
DECLARE @d TABLE (SurveyId int);
DECLARE @r TABLE (SurveyId int, SurveyTitle varchar(100), IsDefault bit);
DECLARE @g TABLE (HasAccess bit);
DECLARE @OrgDefault int, @Question int;

BEGIN TRANSACTION;

-- the organisation starts without its own default survey (a re-run after a real one was created is still meaningful: hide it)
UPDATE Survey.SurveyDetails SET IsDeleted = 1 WHERE IsDefault = 1 AND OrgId = @Org AND IsDeleted = 0;

INSERT @d EXEC Donor.usp_Survey_Manage @ActionId = 7, @UserId = @Admin, @OrgId = @Org, @RoleId = 2;
SELECT 'CHECK default-id-none-yet ' + CASE WHEN (SELECT SurveyId FROM @d) = 0 THEN 'PASS' ELSE 'FAIL' END; DELETE @d;

-- 1: the Admin creates his organisation's default survey (no event); a second one is refused (5)
INSERT @Q (RowNo, QuestionId, QuestionText, QuestionType, SortOrder) VALUES (1, 0, 'Test org default question', 1, 1);
INSERT @c EXEC Donor.usp_Survey_Manage @ActionId = 1, @UserId = @Admin, @OrgId = @Org, @RoleId = 2, @EventId = NULL, @SurveyTitle = 'TEST-ORG-DEFAULT', @Questions = @Q, @Options = @O;
SELECT @OrgDefault = SurveyId FROM @c WHERE Outcome = 1;
SELECT 'CHECK admin-creates-org-default ' + CASE WHEN @OrgDefault > 0 AND EXISTS (SELECT 1 FROM Survey.SurveyDetails WHERE SurveyId = @OrgDefault AND IsDefault = 1 AND OrgId = @Org AND ISNULL(EventId, 0) = 0) THEN 'PASS' ELSE 'FAIL' END; DELETE @c;
INSERT @c EXEC Donor.usp_Survey_Manage @ActionId = 1, @UserId = @Admin, @OrgId = @Org, @RoleId = 2, @EventId = NULL, @SurveyTitle = 'TEST-ORG-DEFAULT-2', @Questions = @Q, @Options = @O;
SELECT 'CHECK one-default-per-org ' + CASE WHEN EXISTS (SELECT 1 FROM @c WHERE Outcome = 5) THEN 'PASS' ELSE 'FAIL' END; DELETE @c;
INSERT @d EXEC Donor.usp_Survey_Manage @ActionId = 7, @UserId = @Admin, @OrgId = @Org, @RoleId = 2;
SELECT 'CHECK default-id-is-own ' + CASE WHEN (SELECT SurveyId FROM @d) = @OrgDefault THEN 'PASS' ELSE 'FAIL' END; DELETE @d;
INSERT @d EXEC Donor.usp_Survey_Manage @ActionId = 7, @UserId = @Admin, @OrgId = @Other, @RoleId = 2;
SELECT 'CHECK other-org-has-none ' + CASE WHEN (SELECT SurveyId FROM @d) = 0 THEN 'PASS' ELSE 'FAIL' END; DELETE @d;

-- 2: the Admin edits it; another organisation's Admin cannot; the shared one is not editable any more
SELECT @Question = QuestionId FROM Survey.QuestionDetails WHERE SurveyId = @OrgDefault;
DELETE @Q; INSERT @Q (RowNo, QuestionId, QuestionText, QuestionType, SortOrder) VALUES (1, @Question, 'Test org default question', 1, 1);
INSERT @res EXEC Donor.usp_Survey_Manage @ActionId = 2, @UserId = @Admin, @OrgId = @Org, @RoleId = 2, @SurveyId = @OrgDefault, @SurveyTitle = 'TEST-ORG-DEFAULT-EDITED', @Questions = @Q, @Options = @O;
SELECT 'CHECK admin-edits-org-default ' + CASE WHEN (SELECT Outcome FROM @res) = 1 AND (SELECT SurveyTitle FROM Survey.SurveyDetails WHERE SurveyId = @OrgDefault) = 'TEST-ORG-DEFAULT-EDITED' THEN 'PASS' ELSE 'FAIL' END; DELETE @res;
INSERT @res EXEC Donor.usp_Survey_Manage @ActionId = 2, @UserId = @Admin, @OrgId = @Other, @RoleId = 2, @SurveyId = @OrgDefault, @SurveyTitle = 'X', @Questions = @Q, @Options = @O;
SELECT 'CHECK other-org-admin-refused ' + CASE WHEN (SELECT Outcome FROM @res) = 2 THEN 'PASS' ELSE 'FAIL' END; DELETE @res;
INSERT @res EXEC Donor.usp_Survey_Manage @ActionId = 2, @UserId = @Admin, @OrgId = @Org, @RoleId = 2, @SurveyId = @Shared, @SurveyTitle = 'X', @Questions = @Q, @Options = @O;
SELECT 'CHECK shared-default-not-editable ' + CASE WHEN @Shared IS NULL OR (SELECT Outcome FROM @res) = 2 THEN 'PASS' ELSE 'FAIL' END; DELETE @res;
INSERT @res EXEC Donor.usp_Survey_Manage @ActionId = 2, @UserId = 1, @OrgId = 0, @RoleId = 1, @SurveyId = @Shared, @SurveyTitle = 'X', @Questions = @Q, @Options = @O;
SELECT 'CHECK superadmin-role-edits-nothing ' + CASE WHEN @Shared IS NULL OR (SELECT Outcome FROM @res) = 2 THEN 'PASS' ELSE 'FAIL' END; DELETE @res;

-- 3: a donor of the organisation is offered the organisation's default (an answer to it is accepted only when it is the offered survey)
INSERT @A (QuestionId, OptionId, AnswerText) VALUES (@Question, NULL, 'Test answer');
INSERT @res EXEC Donor.usp_SurveyAnswer_Manage @ActionId = 2, @UserId = @Donor, @SurveyId = @OrgDefault, @EventId = @Event, @Answers = @A;
SELECT 'CHECK donor-offered-org-default ' + CASE WHEN @Event IS NULL THEN 'FAIL (no live fund-raising event of 1040)' WHEN (SELECT Outcome FROM @res) = 1 THEN 'PASS' ELSE 'FAIL' END; DELETE @res;

-- 4: the report lists the organisation's own default survey for its Admin
INSERT @r EXEC Donor.usp_SurveyReport_Manage @ActionId = 1, @UserId = @Admin, @OrgId = @Org, @RoleId = 2;
SELECT 'CHECK report-lists-org-default ' + CASE WHEN EXISTS (SELECT 1 FROM @r WHERE SurveyId = @OrgDefault AND IsDefault = 1) THEN 'PASS' ELSE 'FAIL' END; DELETE @r;
INSERT @r EXEC Donor.usp_SurveyReport_Manage @ActionId = 1, @UserId = 1, @OrgId = 0, @RoleId = 1;
SELECT 'CHECK report-nothing-for-role-1 ' + CASE WHEN NOT EXISTS (SELECT 1 FROM @r) THEN 'PASS' ELSE 'FAIL' END; DELETE @r;

-- 5: sign-in and access: no SuperAdmin any more; the Admin is unchanged
INSERT @g EXEC Donor.usp_Authentication_GetAccess @UserId = @SuperAdmin, @OrgId = 0, @RoleId = 1;
SELECT 'CHECK superadmin-access-refused ' + CASE WHEN @SuperAdmin IS NULL OR (SELECT HasAccess FROM @g) = 0 THEN 'PASS' ELSE 'FAIL' END; DELETE @g;
INSERT @g EXEC Donor.usp_Authentication_GetAccess @UserId = @SuperAdmin, @OrgId = 1184, @RoleId = 3;
SELECT 'CHECK superadmin-not-a-donor-either ' + CASE WHEN @SuperAdmin IS NULL OR (SELECT HasAccess FROM @g) = 0 THEN 'PASS' ELSE 'FAIL' END; DELETE @g;
INSERT @g EXEC Donor.usp_Authentication_GetAccess @UserId = @Admin, @OrgId = @Org, @RoleId = 2;
SELECT 'CHECK admin-access-kept ' + CASE WHEN (SELECT HasAccess FROM @g) = 1 THEN 'PASS' ELSE 'FAIL' END; DELETE @g;
SELECT 'CHECK superadmin-menu-gone ' + CASE WHEN NOT EXISTS (SELECT 1 FROM Donor.Menu_List WHERE RoleId = 1 AND IsDeleted = 0) THEN 'PASS' ELSE 'FAIL' END;

ROLLBACK TRANSACTION;
PRINT 'rolled back';
