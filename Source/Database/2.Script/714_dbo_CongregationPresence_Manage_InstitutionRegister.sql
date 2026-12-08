-- Institutions, phase IN1 (the switch-over, item IN1-6; Doc/Migration/Institution/README.md decisions IN1, IN5): dbo.usp_CongregationPresence_Manage version 7 (version 1 is in
-- 462, versions 2 to 6 are scripts 469, 473, 306, 332 and 401 in the run order of ReligiousCongregation-RunScripts.ps1; all applied, not edited). The works of a presence are
-- now the institutions of the register it owns: dbo.Institution rows of kind 3 (Congregation) whose SponsorPresenceId is the presence (dbo.CongregationWork is retired by IN1).
-- Changed:
--   3 delete     the presence is refused while it owns a live kind 3 institution (before: a live dbo.CongregationWork row), with the same answer -4 (in use) as the other checks.
--   2 update     when the presence is saved withdrawn (Status 2), the current dbo.InstitutionStaff rows added by the assignments of its members (CongregationAssignmentId,
--                any member of the presence) are ended in the same transaction: DateTo = @WithdrawnOn (never before DateFrom), IsActive 0, UpdatedBy (the rule of script 703,
--                IN25 / IN29: the history is kept). The assignments themselves are not changed.
--   3 delete     when the presence is deleted, the same staff rows are ended (DateTo = today, never before DateFrom) in the same transaction (a presence with live members is
--                refused before, so this only closes rows a deleted member left open).
--   4 get by id  WorkCount = the presence's live kind 3 institutions (before: its live works). Same column name and type.
-- Unchanged: parameters, ActionIds 1 insert, 2 update, 3 delete, 4 get by id, 5 list, 6 options, 7 master options, 8 province options (any other value THROWs 50001), every other
-- result code and result set: the text of version 6 (401).
-- Depends on: 401_dbo_CongregationPresence_Manage_V6.sql (replaced), 620_dbo_Institution.sql, 622_dbo_InstitutionStaff.sql, 702_dbo_CongregationAssignment_Institution.sql. Safe to run more than once. Run with sqlcmd -C -I -b.
-- Indexes relied on: those of version 6, plus IX_Institution_SponsorPresenceId (filtered on the column not NULL) and UX_InstitutionStaff_CongregationAssignmentId (script 622).

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE dbo.usp_CongregationPresence_Manage
    @ActionId          int,
    @DioceseId         int,
    @CongregationType  tinyint,
    @Id                int           = NULL,
    @CongregationId    int           = NULL,
    @ProvinceId        int           = NULL,
    @ArrivedOn         date          = NULL,
    @Status            tinyint       = NULL,
    @WithdrawnOn       date          = NULL,
    @AgreementSignedOn date          = NULL,
    @AgreementValidTo  date          = NULL,
    @ContactName       nvarchar(150) = NULL,
    @ContactEmail      nvarchar(255) = NULL,
    @ContactPhone      nvarchar(20)  = NULL,
    @Notes             nvarchar(max) = NULL,
    @CreatedBy         int           = NULL,
    @UpdatedBy         int           = NULL,
    @PageNumber        int           = 1,
    @PageSize          int           = 10,
    @Search            nvarchar(100) = NULL,
    @SortBy            nvarchar(50)  = NULL,
    @SortDescending    bit           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Today date = CAST(GETDATE() AS date);

    IF @ActionId = 1 OR @ActionId = 2
    BEGIN
        IF @ActionId = 2
        BEGIN
            SELECT @CongregationId = p.CongregationId
            FROM dbo.CongregationPresence AS p
            INNER JOIN dbo.Congregation AS c ON c.Id = p.CongregationId
            WHERE p.Id = @Id AND p.DioceseId = @DioceseId AND p.IsDeleted = 0 AND c.CongregationType = @CongregationType;
            IF @@ROWCOUNT = 0
            BEGIN
                SELECT 0 AS Result;
                RETURN;
            END

            IF ISNULL(@Status, 1) = 2 AND @WithdrawnOn IS NULL
            BEGIN
                SELECT -7 AS Result;
                RETURN;
            END
        END
        ELSE
        BEGIN
            IF NOT EXISTS (SELECT 1 FROM dbo.Congregation WHERE Id = @CongregationId AND CongregationType = @CongregationType AND IsActive = 1 AND IsDeleted = 0)
            BEGIN
                SELECT -5 AS Result;
                RETURN;
            END

            IF EXISTS (SELECT 1 FROM dbo.CongregationPresence WHERE DioceseId = @DioceseId AND CongregationId = @CongregationId AND IsDeleted = 0)
            BEGIN
                SELECT -99 AS Result;
                RETURN;
            END
        END

        IF @ProvinceId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.CongregationProvince WHERE Id = @ProvinceId AND CongregationId = @CongregationId AND IsDeleted = 0)
        BEGIN
            SELECT -6 AS Result;
            RETURN;
        END
    END

    IF @ActionId = 1        -- insert
    BEGIN
        BEGIN TRY
            INSERT INTO dbo.CongregationPresence (DioceseId, CongregationId, ProvinceId, ArrivedOn, Status, WithdrawnOn, AgreementSignedOn, AgreementValidTo, ContactName, ContactEmail,
                                                  ContactPhone, Notes, CreatedBy)
            VALUES (@DioceseId, @CongregationId, @ProvinceId, @ArrivedOn, 1, NULL, @AgreementSignedOn, @AgreementValidTo, @ContactName, @ContactEmail, @ContactPhone, @Notes, @CreatedBy);

            SELECT CAST(SCOPE_IDENTITY() AS int) AS Result;
        END TRY
        BEGIN CATCH
            IF ERROR_NUMBER() IN (2601, 2627)
            BEGIN
                SELECT -99 AS Result;
                RETURN;
            END;

            THROW;
        END CATCH
    END
    ELSE IF @ActionId = 2   -- update; a withdrawn presence ends the staff rows of its members' assignments (IN1)
    BEGIN
        DECLARE @Updated int;

        BEGIN TRANSACTION;

        UPDATE dbo.CongregationPresence
        SET ProvinceId = @ProvinceId, ArrivedOn = @ArrivedOn, Status = ISNULL(@Status, 1), WithdrawnOn = CASE WHEN ISNULL(@Status, 1) = 2 THEN @WithdrawnOn END,
            AgreementSignedOn = @AgreementSignedOn, AgreementValidTo = @AgreementValidTo, ContactName = @ContactName, ContactEmail = @ContactEmail, ContactPhone = @ContactPhone,
            Notes = @Notes, UpdatedBy = @UpdatedBy, UpdatedAt = SYSUTCDATETIME()
        WHERE Id = @Id AND DioceseId = @DioceseId AND IsDeleted = 0;

        SET @Updated = @@ROWCOUNT;

        IF @Updated > 0 AND ISNULL(@Status, 1) = 2
            UPDATE st
            SET st.DateTo = CASE WHEN @WithdrawnOn < st.DateFrom THEN st.DateFrom ELSE @WithdrawnOn END,
                st.IsActive = 0, st.UpdatedBy = @UpdatedBy, st.UpdatedAt = SYSUTCDATETIME()
            FROM dbo.InstitutionStaff AS st
            INNER JOIN dbo.CongregationAssignment AS a ON a.Id = st.CongregationAssignmentId
            INNER JOIN dbo.CongregationMember AS m ON m.Id = a.MemberId
            WHERE m.PresenceId = @Id AND st.CongregationAssignmentId IS NOT NULL AND st.DateTo IS NULL AND st.IsDeleted = 0;

        COMMIT TRANSACTION;

        SELECT @Updated AS Result;
    END
    ELSE IF @ActionId = 3   -- delete: refused while the presence has live houses, members, parish links, documents or institutions (kind 3, the register, IN1)
    BEGIN
        IF EXISTS (SELECT 1 FROM dbo.CongregationHouse WHERE PresenceId = @Id AND IsDeleted = 0)
           OR EXISTS (SELECT 1 FROM dbo.CongregationMember WHERE PresenceId = @Id AND IsDeleted = 0)
           OR EXISTS (SELECT 1 FROM dbo.CongregationParish WHERE PresenceId = @Id AND IsDeleted = 0)
           OR EXISTS (SELECT 1 FROM dbo.CongregationDocument WHERE PresenceId = @Id AND IsDeleted = 0)
           OR EXISTS (SELECT 1 FROM dbo.Institution WHERE SponsorPresenceId = @Id AND SponsorKind = 3 AND IsDeleted = 0)
        BEGIN
            -- Only a presence of the caller's diocese and type is reported in use; any other answers not found, as before.
            SELECT CASE WHEN EXISTS (SELECT 1
                                     FROM dbo.CongregationPresence AS p
                                     INNER JOIN dbo.Congregation AS c ON c.Id = p.CongregationId
                                     WHERE p.Id = @Id AND p.DioceseId = @DioceseId AND p.IsDeleted = 0 AND c.CongregationType = @CongregationType)
                        THEN -4 ELSE 0 END AS Result;
            RETURN;
        END

        DECLARE @Deleted int;

        BEGIN TRANSACTION;

        UPDATE p
        SET p.IsDeleted = 1, p.UpdatedBy = @UpdatedBy, p.UpdatedAt = SYSUTCDATETIME()
        FROM dbo.CongregationPresence AS p
        INNER JOIN dbo.Congregation AS c ON c.Id = p.CongregationId
        WHERE p.Id = @Id AND p.DioceseId = @DioceseId AND p.IsDeleted = 0 AND c.CongregationType = @CongregationType;

        SET @Deleted = @@ROWCOUNT;

        IF @Deleted > 0
            UPDATE st
            SET st.DateTo = CASE WHEN @Today < st.DateFrom THEN st.DateFrom ELSE @Today END,
                st.IsActive = 0, st.UpdatedBy = @UpdatedBy, st.UpdatedAt = SYSUTCDATETIME()
            FROM dbo.InstitutionStaff AS st
            INNER JOIN dbo.CongregationAssignment AS a ON a.Id = st.CongregationAssignmentId
            INNER JOIN dbo.CongregationMember AS m ON m.Id = a.MemberId
            WHERE m.PresenceId = @Id AND st.CongregationAssignmentId IS NOT NULL AND st.DateTo IS NULL AND st.IsDeleted = 0;

        COMMIT TRANSACTION;

        SELECT @Deleted AS Result;
    END
    ELSE IF @ActionId = 4   -- get by id
    BEGIN
        SELECT p.Id, p.CongregationId, c.Name AS CongregationName, c.Abbreviation, c.CongregationType, p.ProvinceId, v.Name AS ProvinceName, p.ArrivedOn, p.Status, p.WithdrawnOn,
               p.AgreementSignedOn, p.AgreementValidTo, p.ContactName, p.ContactEmail, p.ContactPhone, p.Notes,
               c.CanonicalRight, c.InstituteForm, c.IsClerical, hd.Name AS HomeDioceseName, c.Founder, c.FoundedPlace, c.FoundedYear, c.Charism, c.FeastDay,
               c.GeneralateAddress, c.GeneralateCity, gc.Name AS GeneralateCountryName, c.Website,
               (SELECT COUNT(1) FROM dbo.CongregationHouse AS h WHERE h.PresenceId = p.Id AND h.IsDeleted = 0) AS HouseCount,
               (SELECT COUNT(1) FROM dbo.CongregationParish AS l WHERE l.PresenceId = p.Id AND l.IsDeleted = 0 AND l.EndedOn IS NULL AND ISNULL(l.ApprovalStatus, 2) = 2) AS ParishCount,
               (SELECT COUNT(1) FROM dbo.CongregationDocument AS d WHERE d.PresenceId = p.Id AND d.IsDeleted = 0) AS DocumentCount,
               (SELECT COUNT(1) FROM dbo.CongregationMember AS m WHERE m.PresenceId = p.Id AND m.IsDeleted = 0) AS MemberCount,
               (SELECT COUNT(1) FROM dbo.CongregationMember AS m
                WHERE m.PresenceId = p.Id AND m.IsDeleted = 0
                  AND EXISTS (SELECT 1 FROM dbo.CongregationAbsence AS ab WHERE ab.MemberId = m.Id AND ab.ReturnDate IS NULL AND ab.IsDeleted = 0 AND ab.StartDate <= @Today)) AS AwayNowCount,
               (SELECT COUNT(1) FROM dbo.Institution AS w WHERE w.SponsorPresenceId = p.Id AND w.SponsorKind = 3 AND w.IsDeleted = 0) AS WorkCount
        FROM dbo.CongregationPresence AS p
        INNER JOIN dbo.Congregation AS c ON c.Id = p.CongregationId
        LEFT JOIN dbo.CongregationProvince AS v ON v.Id = p.ProvinceId
        LEFT JOIN dbo.Diocese AS hd ON hd.Id = c.HomeDioceseId
        LEFT JOIN dbo.Country AS gc ON gc.Id = c.GeneralateCountryId
        WHERE p.Id = @Id AND p.DioceseId = @DioceseId AND p.IsDeleted = 0 AND c.CongregationType = @CongregationType;
    END
    ELSE IF @ActionId = 5   -- get list: one page, then the total count
    BEGIN
        DECLARE @Page TABLE (RowNo int IDENTITY (1, 1) PRIMARY KEY, Id int NOT NULL);

        INSERT INTO @Page (Id)
        SELECT p.Id
        FROM dbo.CongregationPresence AS p
        INNER JOIN dbo.Congregation AS c ON c.Id = p.CongregationId
        LEFT JOIN dbo.CongregationProvince AS v ON v.Id = p.ProvinceId
        WHERE p.DioceseId = @DioceseId AND p.IsDeleted = 0 AND c.CongregationType = @CongregationType
          AND (@Status IS NULL OR p.Status = @Status)
          AND (@Search IS NULL OR c.Name LIKE @Search + N'%' OR c.Abbreviation LIKE @Search + N'%')
        ORDER BY CASE WHEN @SortBy = N'abbreviation' AND @SortDescending = 0 THEN c.Abbreviation END ASC,
                 CASE WHEN @SortBy = N'abbreviation' AND @SortDescending = 1 THEN c.Abbreviation END DESC,
                 CASE WHEN @SortBy = N'province' AND @SortDescending = 0 THEN v.Name END ASC,
                 CASE WHEN @SortBy = N'province' AND @SortDescending = 1 THEN v.Name END DESC,
                 CASE WHEN @SortBy = N'arrivedOn' AND @SortDescending = 0 THEN p.ArrivedOn END ASC,
                 CASE WHEN @SortBy = N'arrivedOn' AND @SortDescending = 1 THEN p.ArrivedOn END DESC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 0 THEN p.Status END ASC,
                 CASE WHEN @SortBy = N'status' AND @SortDescending = 1 THEN p.Status END DESC,
                 CASE WHEN @SortDescending = 1 AND ISNULL(@SortBy, N'name') NOT IN (N'abbreviation', N'province', N'arrivedOn', N'status') THEN c.Name END DESC,
                 c.Name ASC, p.Id ASC
        OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY
        OPTION (RECOMPILE);

        SELECT p.Id, p.CongregationId, c.Name AS CongregationName, c.Abbreviation, p.ProvinceId, v.Name AS ProvinceName, p.ArrivedOn, p.Status,
               (SELECT COUNT(1) FROM dbo.CongregationHouse AS h WHERE h.PresenceId = p.Id AND h.IsDeleted = 0) AS HouseCount,
               (SELECT COUNT(1) FROM dbo.CongregationMember AS m WHERE m.PresenceId = p.Id AND m.IsDeleted = 0) AS MemberCount,
               (SELECT COUNT(1) FROM dbo.CongregationMember AS m
                WHERE m.PresenceId = p.Id AND m.IsDeleted = 0
                  AND EXISTS (SELECT 1 FROM dbo.CongregationAbsence AS ab WHERE ab.MemberId = m.Id AND ab.ReturnDate IS NULL AND ab.IsDeleted = 0 AND ab.StartDate <= @Today)) AS AwayNowCount
        FROM @Page AS pg
        INNER JOIN dbo.CongregationPresence AS p ON p.Id = pg.Id
        INNER JOIN dbo.Congregation AS c ON c.Id = p.CongregationId
        LEFT JOIN dbo.CongregationProvince AS v ON v.Id = p.ProvinceId
        ORDER BY pg.RowNo;

        SELECT COUNT(1) AS TotalCount
        FROM dbo.CongregationPresence AS p
        INNER JOIN dbo.Congregation AS c ON c.Id = p.CongregationId
        WHERE p.DioceseId = @DioceseId AND p.IsDeleted = 0 AND c.CongregationType = @CongregationType
          AND (@Status IS NULL OR p.Status = @Status)
          AND (@Search IS NULL OR c.Name LIKE @Search + N'%' OR c.Abbreviation LIKE @Search + N'%')
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 6   -- options: the active presences of the diocese and type
    BEGIN
        SELECT p.Id, c.Name AS CongregationName, c.Abbreviation
        FROM dbo.CongregationPresence AS p
        INNER JOIN dbo.Congregation AS c ON c.Id = p.CongregationId
        WHERE p.DioceseId = @DioceseId AND p.IsDeleted = 0 AND p.Status = 1 AND c.CongregationType = @CongregationType
        ORDER BY c.Name, p.Id;
    END
    ELSE IF @ActionId = 7   -- master options: active masters of the type not yet present in the diocese
    BEGIN
        SELECT TOP (@PageSize) c.Id, c.Name, c.Abbreviation
        FROM dbo.Congregation AS c
        WHERE c.CongregationType = @CongregationType AND c.IsActive = 1 AND c.IsDeleted = 0
          AND (@Search IS NULL OR c.Name LIKE @Search + N'%' OR c.Abbreviation LIKE @Search + N'%')
          AND NOT EXISTS (SELECT 1 FROM dbo.CongregationPresence AS p WHERE p.DioceseId = @DioceseId AND p.CongregationId = c.Id AND p.IsDeleted = 0)
        ORDER BY c.Name, c.Id
        OPTION (RECOMPILE);
    END
    ELSE IF @ActionId = 8   -- province options of one master of the type
    BEGIN
        SELECT v.Id, v.Name
        FROM dbo.CongregationProvince AS v
        INNER JOIN dbo.Congregation AS c ON c.Id = v.CongregationId
        WHERE v.CongregationId = @CongregationId AND v.IsDeleted = 0 AND v.IsActive = 1 AND c.CongregationType = @CongregationType AND c.IsDeleted = 0
        ORDER BY v.Name, v.Id;
    END
    ELSE
        THROW 50001, 'Unknown ActionId.', 1;
END
GO
