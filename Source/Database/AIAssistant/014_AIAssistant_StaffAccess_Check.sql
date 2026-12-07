-- AIAssistant.usp_StaffAccess_Check: the right of the signed-in ACUTIS staff user to one AI Integration page. Safe to run more than once. Depends on 013.
-- The AIAssistant API checks this on every management request, reading the right fresh from the database, never from the token (backend-api-standards 0.21; the
-- ParishAcutis FeatureAccessFilter does the same for its own pages). It reads the Acutis rights tables (ParishAcutis.UserDetails, ParishAcutis.ModuleRight) on purpose:
-- the rights of the Acutis portal are kept there and nowhere else, so a second copy would drift. Nothing is written.
-- Result, one row: AccessRight 0 = no right (or the user is unknown, inactive or locked), 1 = Read/Write, 2 = Read only (ParishAcutis.ModuleRight.AccessRight; a missing
-- row means 0). The route-less group row never needs a right.
-- Index used: ParishAcutis.UserDetails primary key, ParishAcutis.ModuleRight (RoleId, FeatureId) lookup.
CREATE OR ALTER PROCEDURE AIAssistant.usp_StaffAccess_Check
    @UserId    int,
    @FeatureId int
AS
BEGIN
    SET NOCOUNT ON;

    SELECT CAST(ISNULL((SELECT TOP (1) mr.AccessRight
                        FROM ParishAcutis.UserDetails AS u
                        INNER JOIN ParishAcutis.ModuleRight AS mr ON mr.RoleId = u.RoleId AND mr.FeatureId = @FeatureId
                        WHERE u.Id = @UserId AND u.IsActive = 1 AND u.IsLocked = 0), 0) AS tinyint) AS AccessRight;
END
GO
