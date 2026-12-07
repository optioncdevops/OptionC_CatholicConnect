-- Defect D66 (sign-up accepts an e-mail address that already belongs to an existing account): Event.usp_Participant_Manage ActionId 1 (sign up) only looked in Event.Participant, so an address of a staff account
-- (dbo.UserDetails, for example the administrator's) was accepted and a second account with the same address was created and signed in. The sign-up now also answers Result -1 (exists) when a live staff account
-- (IsDeleted 0 or NULL) holds the address; the service maps -1 to the 409 "An account with this email already exists. Sign in or reset your password." and nothing is written. A deleted staff account does not block.
-- ONLY FOR optionccom_ed (run with sqlcmd -C -I -b -d optionccom_ed). The live text is patched with REPLACE after its count is checked (a different count stops the script; a procedure that already holds the new text is
-- left alone). No table, column, index or ActionId changes. Safe to run more than once.

SET NOCOUNT ON;
GO
DECLARE @Old nvarchar(200) = N'IF EXISTS (SELECT 1 FROM Event.Participant AS p WITH (UPDLOCK, HOLDLOCK) WHERE p.Email = @Email)',
        @New nvarchar(1000) = N'IF EXISTS (SELECT 1 FROM Event.Participant AS p WITH (UPDLOCK, HOLDLOCK) WHERE p.Email = @Email)
           OR EXISTS (SELECT 1 FROM dbo.UserDetails AS u WHERE u.Email = @Email AND (u.IsDeleted = 0 OR u.IsDeleted IS NULL))   -- D66: a staff account holds the address',
        @Def nvarchar(max) = OBJECT_DEFINITION(OBJECT_ID(N'Event.usp_Participant_Manage')), @Hits int, @At int;
SET @Hits = CASE WHEN CHARINDEX(N'-- D66: a staff account holds the address', @Def) > 0 THEN 0 ELSE (LEN(@Def) - LEN(REPLACE(@Def, @Old, N''))) / LEN(@Old) END;
IF @Hits = 0
    PRINT N'Event.usp_Participant_Manage: already patched';
ELSE IF @Hits <> 1
    THROW 50071, 'A text was found a different number of times than expected: the procedure was changed since this script was written; nothing was patched.', 1;
ELSE
BEGIN
    SET @Def = REPLACE(@Def, @Old, @New);
    SET @At = CHARINDEX(N'PROCEDURE', @Def);
    SET @Def = N'CREATE OR ALTER ' + SUBSTRING(@Def, @At, LEN(@Def));
    EXEC sys.sp_executesql @Def;
    PRINT N'Event.usp_Participant_Manage: patched (1 place)';
END
GO
