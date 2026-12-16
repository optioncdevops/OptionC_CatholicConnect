-- Prayer & Faith (Parish): the Upcoming Broadcasts list of the member Livestream & Videos tab answers the presider and the start time as well (defect DEF-096, PMS-709).
-- Why: the member tab did not show the future events at all, and the list answered only Id, Title, WhenText and Tag, so the presider (and the start, when the admin left the free "when" text empty) could not be shown.
-- Change: the second result set of Parish.usp_Livestream_Get (the upcoming list) gains e.Presider and e.StartsAt (UTC). The rest of the live definition is patched in place; re-runnable (a procedure that already answers Presider there is left as it is).
-- Only for the Parish database (optionccom_parish). Depends on 858. Run with sqlcmd -C -I -b -d optionccom_parish. Check: Source/Tests/Database/Parish/prayer/db-test-927-livestream-upcoming-presider.sql.
SET NOCOUNT ON;
GO

DECLARE @Definition nvarchar(max) = OBJECT_DEFINITION(OBJECT_ID(N'Parish.usp_Livestream_Get'));

IF @Definition IS NULL
    THROW 50001, 'Parish.usp_Livestream_Get does not exist: run 858 first.', 1;

IF @Definition NOT LIKE N'%e.Title, e.Presider, e.StartsAt, e.WhenText, e.Tag%'
BEGIN
    DECLARE @Old nvarchar(200) = N'SELECT TOP (10) e.Id, e.Title, e.WhenText, e.Tag FROM Parish.LivestreamEvent AS e',
            @New nvarchar(200) = N'SELECT TOP (10) e.Id, e.Title, e.Presider, e.StartsAt, e.WhenText, e.Tag FROM Parish.LivestreamEvent AS e';

    IF @Definition NOT LIKE N'%' + @Old + N'%'
        THROW 50002, 'The upcoming select of Parish.usp_Livestream_Get is not the expected text: check 858 before running this script.', 1;

    SET @Definition = REPLACE(@Definition, @Old, @New);
    -- The live text begins "CREATE   PROCEDURE" (spacing varies): keep everything from the word PROCEDURE and put ALTER in front.
    SET @Definition = N'ALTER ' + SUBSTRING(@Definition, CHARINDEX(N'PROCEDURE', @Definition), LEN(@Definition));

    EXEC sys.sp_executesql @Definition;
END
GO