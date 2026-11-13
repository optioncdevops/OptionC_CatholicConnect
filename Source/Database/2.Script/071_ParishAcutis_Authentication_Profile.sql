-- ParishAcutis.usp_Authentication_GetProfile: the profile of the signed-in Acutis user (audit of 2026-11-12, MAPPING row 1.5; the legacy profile page showed the photo and a
-- read-only contact panel: names, gender, mobile, office phone, address, state, country, e-mail, role). A distinct job, so a procedure of its own and no ActionId
-- (rule 0.25.3): the sign-in procedure ParishAcutis.usp_Authentication_GetUser keeps its shape and the sign-in answer stays small.
-- @UserId is the signed-in user's own id (UserContextData, read from the token by the API, never a value of the request). One row, or none when the user does not
-- exist or is deleted: FirstName, MiddleName, LastName, Gender, Email, RoleName, HomePhone, CellPhone, OfficePhone, Address1, Address2, City, StateName, CountryName,
-- ZipCode, PhotoFileName (the API turns the file name into HasPhoto and never sends it). No password, hash or audit column is returned. The profile columns are NULL
-- until the user form has saved them (the go-live administrator has none).
-- Indexes relied on: PK_AcutisUserDetails (the one row by key), PK_AcutisRole, PK_State and PK_Country (one row each, LEFT JOIN by key).
-- Depends on: 051_ParishAcutis_UserDetails_Role.sql. Safe to run more than once. Run with sqlcmd -C -I -b.
CREATE OR ALTER PROCEDURE ParishAcutis.usp_Authentication_GetProfile
    @UserId int
AS
BEGIN
    SET NOCOUNT ON;

    SELECT u.FirstName, u.MiddleName, ISNULL(u.LastName, N'') AS LastName, u.Gender, u.Email, r.Name AS RoleName,
           u.HomePhone, u.CellPhone, u.OfficePhone, u.Address1, u.Address2, u.City, s.Name AS StateName, c.Name AS CountryName, u.ZipCode, u.PhotoFileName
    FROM ParishAcutis.UserDetails AS u
    INNER JOIN ParishAcutis.Role AS r ON r.Id = u.RoleId
    LEFT JOIN dbo.State AS s ON s.Id = u.StateId
    LEFT JOIN dbo.Country AS c ON c.Id = u.CountryId
    WHERE u.Id = @UserId AND u.IsDeleted = 0;
END
GO
