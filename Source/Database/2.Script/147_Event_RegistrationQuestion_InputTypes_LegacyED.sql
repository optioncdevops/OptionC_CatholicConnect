-- Event: three new registration question types (test report 2026-11-19, issue 4: "No Email question type, so bad emails are saved").
-- Input types become 1 Text, 2 Radio Button, 3 Dropdown, 4 Date (unchanged) and 5 Email, 6 Phone, 7 Number. The new types hold no Options, like Text and Date.
--   * Event.fn_RegistrationAnswerInvalid(@InputType, @Answer): 1 when the answer is not acceptable for an Email, Phone or Number question, 0 otherwise (and 0 for every other type).
--       Email  a single @, letters digits . _ % + - only, a dot with two or more characters after the @, no .. and no dot at either end of the text or beside the @, at most 254 characters.
--       Phone  digits, spaces, ( ) - and a + only as the first character, 7 to 15 digits.
--       Number a plain decimal (digits, one point, a leading minus), at most 20 characters, that converts to decimal(18, 4).
--   * CK_RegistrationQuestion_InputType is re-created: InputType IN (1, 4, 5, 6, 7) needs no Options, InputType IN (2, 3) needs Options.
--   * Event.usp_Booking_Manage and Event.usp_Attendee_Manage refuse a wrong answer to the new types with the existing Result -19 (answer not valid), in the same four places where
--       they already check Radio, Dropdown and Date (two in each procedure: add and update). The text of the live definition (the latest one, scripts 111 and 112 and nothing later) is
--       patched with REPLACE instead of being copied: the one predicate "OR (q.InputType = 4 AND (...))" gets a second line for types 5 to 7, everything else stays byte for byte.
--       The patch stops with an error unless it finds exactly two places in each procedure, and it does nothing when the function is already called (re-runnable).
-- Event.usp_RegistrationForm_Manage needs no change: it stores the type it is given (the API validator and the check constraint own the range) and keeps Options only for types 2 and 3.
-- Existing questions and answers are untouched. Run ONLY against optionccom_ed, after 111 and 112. Re-runnable. Run with sqlcmd -C -I -b -d optionccom_ed.
GO
CREATE OR ALTER FUNCTION Event.fn_RegistrationAnswerInvalid (@InputType tinyint, @Answer nvarchar(2000))
RETURNS bit
WITH SCHEMABINDING
AS
BEGIN
    RETURN CASE
        WHEN @InputType = 5 THEN
            CASE WHEN LEN(@Answer) <= 254
                      AND @Answer LIKE N'_%@_%.__%'
                      AND @Answer NOT LIKE N'%[^A-Za-z0-9.@_%+-]%'
                      AND LEN(@Answer) - LEN(REPLACE(@Answer, N'@', N'')) = 1
                      AND @Answer NOT LIKE N'%..%' AND @Answer NOT LIKE N'.%' AND @Answer NOT LIKE N'%.'
                      AND @Answer NOT LIKE N'%@.%' AND @Answer NOT LIKE N'%.@%'
                 THEN CAST(0 AS bit) ELSE CAST(1 AS bit) END
        WHEN @InputType = 6 THEN
            CASE WHEN @Answer NOT LIKE N'%[^0-9 +()-]%'
                      AND CHARINDEX(N'+', @Answer) IN (0, 1)
                      AND LEN(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(@Answer, N' ', N''), N'+', N''), N'-', N''), N'(', N''), N')', N'')) BETWEEN 7 AND 15
                 THEN CAST(0 AS bit) ELSE CAST(1 AS bit) END
        WHEN @InputType = 7 THEN
            CASE WHEN LEN(@Answer) <= 20
                      AND @Answer NOT LIKE N'%[^0-9.-]%'
                      AND @Answer LIKE N'%[0-9]%'
                      AND TRY_CONVERT(decimal(18, 4), @Answer) IS NOT NULL
                 THEN CAST(0 AS bit) ELSE CAST(1 AS bit) END
        ELSE CAST(0 AS bit)
    END;
END;
GO
-- The check constraint: only re-created while it does not yet allow type 7.
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_RegistrationQuestion_InputType' AND parent_object_id = OBJECT_ID(N'Event.RegistrationQuestion')
           AND definition NOT LIKE N'%[[]InputType]=(7)%')
BEGIN
    ALTER TABLE Event.RegistrationQuestion DROP CONSTRAINT CK_RegistrationQuestion_InputType;
END;
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_RegistrationQuestion_InputType' AND parent_object_id = OBJECT_ID(N'Event.RegistrationQuestion'))
BEGIN
    ALTER TABLE Event.RegistrationQuestion WITH CHECK ADD CONSTRAINT CK_RegistrationQuestion_InputType
        CHECK ((InputType IN (1, 4, 5, 6, 7) AND Options IS NULL) OR (InputType IN (2, 3) AND Options IS NOT NULL));
END;
GO
-- The two procedures: the answer check gets the new types (Result -19 as before).
DECLARE @Old nvarchar(max) = N'OR (q.InputType = 4 AND (a.Answer NOT LIKE N''[0-9][0-9][0-9][0-9]-[0-9][0-9]-[0-9][0-9]'' OR TRY_CONVERT(date, a.Answer, 23) IS NULL)))';
DECLARE @New nvarchar(max) = N'OR (q.InputType = 4 AND (a.Answer NOT LIKE N''[0-9][0-9][0-9][0-9]-[0-9][0-9]-[0-9][0-9]'' OR TRY_CONVERT(date, a.Answer, 23) IS NULL))'
    + NCHAR(13) + NCHAR(10) + N'                      OR (q.InputType IN (5, 6, 7) AND Event.fn_RegistrationAnswerInvalid(q.InputType, a.Answer) = 1))';
DECLARE @Names TABLE (Position int IDENTITY(1, 1), Name nvarchar(200) NOT NULL);
INSERT INTO @Names (Name) VALUES (N'Event.usp_Booking_Manage'), (N'Event.usp_Attendee_Manage');

DECLARE @Position int = 1, @Name nvarchar(200), @Definition nvarchar(max), @Places int, @Sql nvarchar(max);
WHILE @Position <= (SELECT COUNT(*) FROM @Names)
BEGIN
    SELECT @Name = Name FROM @Names WHERE Position = @Position;
    SET @Definition = OBJECT_DEFINITION(OBJECT_ID(@Name));
    IF @Definition IS NULL THROW 50000, N'A procedure of script 147 does not exist: run scripts 111 and 112 first.', 1;

    IF CHARINDEX(N'fn_RegistrationAnswerInvalid', @Definition) = 0
    BEGIN
        SET @Places = (LEN(@Definition + N'x') - LEN(REPLACE(@Definition, @Old, N'') + N'x')) / LEN(@Old);
        IF @Places <> 2 THROW 50000, N'Script 147 expected exactly two answer checks in a procedure; the live definition differs from scripts 111 and 112.', 1;
        SET @Sql = REPLACE(@Definition, @Old, @New);
        SET @Sql = STUFF(@Sql, CHARINDEX(N'CREATE', @Sql), LEN(N'CREATE'), N'ALTER');
        EXEC sys.sp_executesql @Sql;
    END;
    SET @Position += 1;
END;
GO
