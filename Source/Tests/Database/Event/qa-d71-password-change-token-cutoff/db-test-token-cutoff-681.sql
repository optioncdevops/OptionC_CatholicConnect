-- D71 (Change Password does not end other sessions): proves script 681 on optionccom_ed. Run with sqlcmd -C -I -b. Leaves no row behind.
-- PASS: the answers are NULL, 1, the time set, 1, the later time (it moves forward), 1, the later time again (it never moves back).
SET NOCOUNT ON;
DECLARE @User int = 2147000001;
DELETE FROM Event.TokenCutoff WHERE UserId = @User;
EXEC Event.usp_TokenCutoff_Manage @ActionId = 2, @UserId = @User;                                       -- no row
EXEC Event.usp_TokenCutoff_Manage @ActionId = 1, @UserId = @User, @ValidFromUtc = '2030-01-01 10:00:00'; -- 1
EXEC Event.usp_TokenCutoff_Manage @ActionId = 2, @UserId = @User;                                       -- 2030-01-01 10:00:00
EXEC Event.usp_TokenCutoff_Manage @ActionId = 1, @UserId = @User, @ValidFromUtc = '2030-01-01 11:00:00'; -- 1
EXEC Event.usp_TokenCutoff_Manage @ActionId = 2, @UserId = @User;                                       -- 2030-01-01 11:00:00
EXEC Event.usp_TokenCutoff_Manage @ActionId = 1, @UserId = @User, @ValidFromUtc = '2030-01-01 09:00:00'; -- 1 (no move back)
EXEC Event.usp_TokenCutoff_Manage @ActionId = 2, @UserId = @User;                                       -- 2030-01-01 11:00:00
DELETE FROM Event.TokenCutoff WHERE UserId = @User;
