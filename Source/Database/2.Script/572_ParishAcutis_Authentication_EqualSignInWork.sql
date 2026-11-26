-- ParishAcutis.usp_Authentication_GetUser version 4: the sign-in of an unknown e-mail does the same password work as a known one (security audit: user enumeration by timing).
-- Before: an e-mail with no account returned at once, without the decryption that dbo.fn_PasswordMatches does for a known account, so the response time told an existing e-mail from an unknown one.
-- Now: when the look-up finds no account and a password was typed, the procedure runs dbo.fn_PasswordMatches against a dummy encrypted value and discards the answer. Nothing else changes: same
-- parameters, result sets and columns as script 051 (no row for an unknown account, PasswordMatches = 0 for a wrong one).
-- Depends on: 051_ParishAcutis_UserDetails_Role.sql, 042_dbo_PasswordEncryption.sql. Safe to run more than once. Run with sqlcmd -C -I -b.
GO

CREATE OR ALTER PROCEDURE ParishAcutis.usp_Authentication_GetUser
    @Email    nvarchar(255) = NULL,
    @UserId   int           = NULL,
    @Password nvarchar(40)  = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @GivenPassword nvarchar(40);
    SET @GivenPassword = @Password;

    DECLARE @Id int, @RoleId int;

    IF @UserId IS NOT NULL
        SELECT @Id = u.Id, @RoleId = u.RoleId
        FROM ParishAcutis.UserDetails AS u
        WHERE u.Id = @UserId AND u.IsDeleted = 0;
    ELSE
        SELECT @Id = u.Id, @RoleId = u.RoleId
        FROM ParishAcutis.UserDetails AS u
        WHERE u.Email = @Email AND u.IsDeleted = 0;

    -- Equal work for an unknown account: the same decrypt-and-compare as for a known one, the answer is discarded.
    IF @Id IS NULL AND @GivenPassword IS NOT NULL
    BEGIN
        DECLARE @Discarded bit = dbo.fn_PasswordMatches(dbo.fn_PasswordEncrypt(N'dummy-password-for-equal-work'), @GivenPassword);
    END;

    SELECT u.Id AS UserId, u.Email, u.FirstName, ISNULL(u.LastName, N'') AS LastName,
           dbo.fn_PasswordMatches(u.PasswordEncrypted, @GivenPassword) AS PasswordMatches,
           r.Id AS RoleId, r.Name AS RoleName, u.IsActive, u.IsLocked
    FROM ParishAcutis.UserDetails AS u
    INNER JOIN ParishAcutis.Role AS r ON r.Id = u.RoleId
    WHERE u.Id = @Id;

    SELECT f.Id AS FeatureId, f.ParentId, f.Title, f.Kind, f.RoutePath, f.Icon, f.SortOrder,
           CASE WHEN f.RoutePath IS NULL THEN CAST(1 AS tinyint) ELSE mr.AccessRight END AS AccessRight
    FROM ParishAcutis.ModuleFeature AS f
    LEFT JOIN ParishAcutis.ModuleRight AS mr ON mr.FeatureId = f.Id AND mr.RoleId = @RoleId
    WHERE @Id IS NOT NULL
      AND f.IsActive = 1
      AND (f.RoutePath IS NULL OR mr.AccessRight IN (1, 2))
    ORDER BY f.SortOrder, f.Id;
END
GO
