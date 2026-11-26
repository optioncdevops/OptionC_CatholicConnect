-- Checks of 050 (sign-up phone) and 051 (Unicode user text), field audit 2026-11-25. Everything runs in one transaction that is rolled
-- back: a feedback text with Tamil letters and an accented e is saved through Donor.usp_Feedback_Manage 1 and read back (expected UNICODE MATCH,
-- code point 2980), a sign-up through Donor.usp_Registration_Manage 3 stores the phone number (expected PHONE STORED), nothing is left
-- (LeftAfterRollback 0), the table type and the two re-created indexes are in place. Run with sqlcmd -C -I -b -d optionccom_ed.
SET NOCOUNT ON;
SET XACT_ABORT ON;
DECLARE @Text nvarchar(500) = N'Feedback ' + NCHAR(0x0BA4) + NCHAR(0x0BAE) + NCHAR(0x0BBF) + NCHAR(0x0BB4) + NCHAR(0x0BCD) + N' ' + NCHAR(0x00E9);
DECLARE @Donor int, @Org int;
DECLARE @Out TABLE (Outcome int, FeedbackId int);
DECLARE @SignUp TABLE (Outcome int);
DECLARE @OpenOrg int, @Email varchar(50) = 'verify051.' + CONVERT(varchar(8), ABS(CHECKSUM(NEWID())) % 100000000) + '@example.org';

BEGIN TRANSACTION;

SELECT TOP (1) @Donor = u.UserId, @Org = m.OrganizationId
FROM dbo.UserDetails AS u
CROSS APPLY Donor.fn_UserOrganization(u.UserId) AS m
WHERE u.IsDeleted = 0 AND m.IsDeleted = 0 AND m.Isaccepted = 1
ORDER BY u.UserId;

INSERT INTO @Out EXEC Donor.usp_Feedback_Manage @ActionId = 1, @UserId = @Donor, @RoleId = 3, @OrganizationId = @Org, @FeedbackTypeId = 1, @Feedback = @Text;

SELECT o.Outcome, CASE WHEN f.FeedBack = @Text THEN 'UNICODE MATCH' ELSE 'UNICODE LOST' END AS RoundTrip, UNICODE(SUBSTRING(f.FeedBack, 10, 1)) AS FirstTamilCodePoint
FROM @Out AS o
LEFT JOIN Donor.Feedback AS f ON f.FeedbackId = o.FeedbackId;

SELECT TOP (1) @OpenOrg = o.OrganizationId
FROM dbo.Organizations AS o
WHERE o.IsDMSAccess = 1 AND (o.DMSStartDate IS NULL OR o.DMSStartDate <= CAST(GETDATE() AS date)) AND o.DMSEndDate >= CAST(GETDATE() AS date)
ORDER BY o.OrganizationId;

INSERT INTO @SignUp EXEC Donor.usp_Registration_Manage @ActionId = 3, @OrgId = @OpenOrg, @Email = @Email, @FirstName = 'Verify', @LastName = 'Phone', @Password = N'N3w!Password', @PhoneNumber = '5551234567';

SELECT s.Outcome, u.PhoneNumber, CASE WHEN u.PhoneNumber = '5551234567' THEN 'PHONE STORED' ELSE 'PHONE MISSING' END AS SignUpPhone
FROM @SignUp AS s
LEFT JOIN dbo.UserDetails AS u ON u.Email = @Email;

ROLLBACK TRANSACTION;

SELECT COUNT(*) AS LeftAfterRollback FROM dbo.UserDetails WHERE Email = @Email;
SELECT TYPE_NAME(c.user_type_id) AS QuestionTextType FROM sys.table_types AS tt INNER JOIN sys.columns AS c ON c.object_id = tt.type_table_object_id WHERE tt.user_type_id = TYPE_ID(N'Donor.SurveyQuestionList') AND c.name = N'QuestionText';
SELECT name FROM sys.indexes WHERE name IN (N'IX_OrgDonationPurposeCategory_OrgId_IsDeleted', N'IX_SurveyDetails_OrgId_IsDeleted');
SELECT name FROM sys.procedures WHERE name IN (N'usp_Survey_Manage', N'usp_SurveyAnswer_Manage') AND SCHEMA_NAME(schema_id) = N'Donor';
