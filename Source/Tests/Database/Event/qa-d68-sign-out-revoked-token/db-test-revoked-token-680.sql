-- D68 (Sign Out does not invalidate the token): proves script 680 on optionccom_ed. Run with sqlcmd -C -I -b. Leaves no row behind.
-- PASS: the five answers are 0, 1, 1, 1, 0 (unknown id, revoke, revoke again, id now revoked, other id not revoked) and the table holds one row for the id between the calls.
SET NOCOUNT ON;
DECLARE @Jti nvarchar(64) = N'qa-d68-test';
DELETE FROM Event.RevokedToken WHERE Jti = @Jti;
EXEC Event.usp_RevokedToken_Manage @ActionId = 2, @Jti = @Jti;                                  -- 0
EXEC Event.usp_RevokedToken_Manage @ActionId = 1, @Jti = @Jti, @ExpiresAtUtc = '2099-01-01';    -- 1
EXEC Event.usp_RevokedToken_Manage @ActionId = 1, @Jti = @Jti, @ExpiresAtUtc = '2099-01-01';    -- 1 (no second row)
SELECT COUNT(1) AS RowsForTheId FROM Event.RevokedToken WHERE Jti = @Jti;                        -- 1
EXEC Event.usp_RevokedToken_Manage @ActionId = 2, @Jti = @Jti;                                  -- 1
EXEC Event.usp_RevokedToken_Manage @ActionId = 2, @Jti = N'qa-d68-other';                       -- 0
DELETE FROM Event.RevokedToken WHERE Jti = @Jti;
