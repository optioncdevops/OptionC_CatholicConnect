namespace CatholicConnect.Unified.Tests.Models
{
    /// <summary>
    /// Tests for <see cref="UserContextData"/> and <see cref="UserDetails"/>: the signed-in user as the Auth service loads it.
    /// </summary>
    public class UserContextDataTests
    {
        [Fact]
        public void New_NoValues_HasNoUserRowsAndIdZero()
        {
            var context = new UserContextData();

            Assert.Empty(context.UserDetails);
            Assert.Equal(0, context.UserId);
        }

        [Fact]
        public void UserDetails_NoValues_HasEmptyTextsAndIsInactive()
        {
            var details = new UserDetails();

            Assert.Equal(0, details.UserId);
            Assert.Equal(string.Empty, details.UserName);
            Assert.Equal(string.Empty, details.Email);
            Assert.Equal(string.Empty, details.FirstName);
            Assert.Equal(string.Empty, details.LastName);
            Assert.Equal(0, details.RoleId);
            Assert.Equal(string.Empty, details.RoleName);
            Assert.False(details.IsActive);
        }

        [Fact]
        public void UserDetails_FirstRow_IsTheSignedInUser()
        {
            var context = new UserContextData
            {
                UserId = 7,
                UserDetails = [new UserDetails { UserId = 7, UserName = "maria", RoleId = 3, RoleName = "Provincial", IsActive = true }]
            };

            var signedIn = context.UserDetails.First();

            Assert.Equal(context.UserId, signedIn.UserId);
            Assert.Equal("maria", signedIn.UserName);
            Assert.Equal(3, signedIn.RoleId);
            Assert.True(signedIn.IsActive);
        }

        [Fact]
        public void UserContextData_ClaimNames_MatchTheSessionFieldConstants()
        {
            Assert.Equal(nameof(UserDetails.UserId), Constant.SessionField.UserId);
            Assert.Equal(nameof(UserDetails.UserName), Constant.SessionField.UserName);
            Assert.Equal(nameof(UserDetails.Email), Constant.SessionField.Email);
            Assert.Equal(nameof(UserDetails.FirstName), Constant.SessionField.FirstName);
            Assert.Equal(nameof(UserDetails.LastName), Constant.SessionField.LastName);
            Assert.Equal(nameof(UserDetails.RoleId), Constant.SessionField.RoleId);
        }

        [Fact]
        public void FromClaims_NullPrincipal_GivesAnEmptyContext()
        {
            var context = UserContextData.FromClaims(null);

            Assert.Equal(0, context.UserId);
            Assert.Equal(0, context.DioceseId);
            Assert.Equal(0, context.ParishId);
            Assert.Equal(0, context.OrganizationId);
            Assert.Empty(context.UserDetails);
        }

        [Fact]
        public void FromClaims_UnauthenticatedPrincipal_GivesAnEmptyContext()
        {
            var principal = new ClaimsPrincipal(new ClaimsIdentity([new Claim(Constant.SessionField.UserId, "7")]));

            Assert.Equal(0, UserContextData.FromClaims(principal).UserId);
        }

        [Fact]
        public void FromClaims_AuthenticatedPrincipal_ReadsEverySessionClaim()
        {
            var principal = new ClaimsPrincipal(new ClaimsIdentity(
            [
                new Claim(Constant.SessionField.UserId, "7"),
                new Claim(Constant.SessionField.DioceseId, "3"),
                new Claim(Constant.SessionField.ParishId, "12"),
                new Claim(Constant.SessionField.OrganizationId, "1047"),
                new Claim(Constant.SessionField.RoleId, "4"),
                new Claim(Constant.SessionField.UserName, "maria@example.org"),
                new Claim(Constant.SessionField.Email, "maria@example.org"),
                new Claim(Constant.SessionField.FirstName, "Maria"),
                new Claim(Constant.SessionField.LastName, "Gomez")
            ], "Bearer"));

            var context = UserContextData.FromClaims(principal);

            Assert.Equal(7, context.UserId);
            Assert.Equal(3, context.DioceseId);
            Assert.Equal(12, context.ParishId);
            Assert.Equal(1047, context.OrganizationId);
            Assert.Equal(4, context.RoleId);
            var user = Assert.Single(context.UserDetails);
            Assert.Equal(7, user.UserId);
            Assert.Equal(4, user.RoleId);
            Assert.Equal("maria@example.org", user.Email);
            Assert.Equal("Maria", user.FirstName);
            Assert.Equal("Gomez", user.LastName);
            Assert.True(user.IsActive);
        }

        [Fact]
        public void FromClaims_MissingOrMalformedNumbers_GiveZero()
        {
            var principal = new ClaimsPrincipal(new ClaimsIdentity([new Claim(Constant.SessionField.UserId, "seven")], "Bearer"));

            var context = UserContextData.FromClaims(principal);

            Assert.Equal(0, context.UserId);
            Assert.Equal(0, context.DioceseId);
            Assert.Equal(string.Empty, context.UserDetails.First().Email);
        }

        [Fact]
        public void SessionField_DioceseId_MatchesTheContextProperty()
        {
            Assert.Equal(nameof(UserContextData.DioceseId), Constant.SessionField.DioceseId);
        }

        [Fact]
        public void SessionField_OrganizationId_MatchesTheContextProperty()
        {
            Assert.Equal(nameof(UserContextData.OrganizationId), Constant.SessionField.OrganizationId);
        }

        [Fact]
        public void SessionField_CongregationClaims_MatchTheContextProperties()
        {
            Assert.Equal(nameof(UserContextData.CongregationId), Constant.SessionField.CongregationId);
            Assert.Equal(nameof(UserContextData.ProvinceId), Constant.SessionField.ProvinceId);
            Assert.Equal(nameof(UserContextData.HouseId), Constant.SessionField.HouseId);
            Assert.Equal(nameof(UserContextData.PortalRole), Constant.SessionField.PortalRole);
        }

        [Fact]
        public void FromClaims_CongregationToken_ReadsTheCongregationClaimsAndNoStaffScope()
        {
            var principal = new ClaimsPrincipal(new ClaimsIdentity(
            [
                new Claim(Constant.SessionField.UserId, "41"),
                new Claim(Constant.SessionField.CongregationId, "9"),
                new Claim(Constant.SessionField.ProvinceId, "5"),
                new Claim(Constant.SessionField.HouseId, "17"),
                new Claim(Constant.SessionField.PortalRole, "2"),
                new Claim(Constant.SessionField.Email, "superior@example.org")
            ], "Congregation"));

            var context = UserContextData.FromClaims(principal);

            Assert.Equal(41, context.UserId);
            Assert.Equal(9, context.CongregationId);
            Assert.Equal(5, context.ProvinceId);
            Assert.Equal(17, context.HouseId);
            Assert.Equal(2, context.PortalRole);
            Assert.Equal(0, context.RoleId);
            Assert.Equal(0, context.DioceseId);
            Assert.Equal(0, context.ParishId);
        }

        [Fact]
        public void FromClaims_StaffToken_HasNoCongregationScope()
        {
            var principal = new ClaimsPrincipal(new ClaimsIdentity([new Claim(Constant.SessionField.UserId, "7"), new Claim(Constant.SessionField.DioceseId, "3"), new Claim(Constant.SessionField.RoleId, "1")], "Bearer"));

            var context = UserContextData.FromClaims(principal);

            Assert.Equal(0, context.CongregationId);
            Assert.Equal(0, context.ProvinceId);
            Assert.Equal(0, context.HouseId);
            Assert.Equal(0, context.PortalRole);
        }

        [Fact]
        public void FromClaims_JobPortalToken_ReadsTheSignInMethod()
        {
            Assert.Equal(nameof(UserContextData.SignInMethod), Constant.SessionField.SignInMethod);
            var principal = new ClaimsPrincipal(new ClaimsIdentity([new Claim(Constant.SessionField.UserId, "12"), new Claim(Constant.SessionField.SignInMethod, "2")], "Bearer"));

            Assert.Equal(2, UserContextData.FromClaims(principal).SignInMethod);
            Assert.Equal(0, UserContextData.FromClaims(new ClaimsPrincipal(new ClaimsIdentity([new Claim(Constant.SessionField.UserId, "12")], "Bearer"))).SignInMethod);
        }

        [Fact]
        public void FromClaims_NullPrincipal_HasNoCongregationScope()
        {
            var context = UserContextData.FromClaims(null);

            Assert.Equal(0, context.CongregationId);
            Assert.Equal(0, context.PortalRole);
        }

        [Fact]
        public void SessionField_InstitutionId_MatchesTheContextProperty()
        {
            Assert.Equal(nameof(UserContextData.InstitutionId), Constant.SessionField.InstitutionId);
        }

        [Fact]
        public void FromClaims_InstitutionToken_ReadsTheInstitutionAndRoleAndNoOtherScope()
        {
            var principal = new ClaimsPrincipal(new ClaimsIdentity(
            [
                new Claim(Constant.SessionField.UserId, "52"),
                new Claim(Constant.SessionField.InstitutionId, "14"),
                new Claim(Constant.SessionField.PortalRole, "1"),
                new Claim(Constant.SessionField.Email, "admin@example.org")
            ], "Institution"));

            var context = UserContextData.FromClaims(principal);

            Assert.Equal(52, context.UserId);
            Assert.Equal(14, context.InstitutionId);
            Assert.Equal(1, context.PortalRole);
            Assert.Equal(0, context.CongregationId);
            Assert.Equal(0, context.DioceseId);
            Assert.Equal(0, context.RoleId);
        }

        [Fact]
        public void FromClaims_StaffToken_HasNoInstitution()
        {
            var principal = new ClaimsPrincipal(new ClaimsIdentity([new Claim(Constant.SessionField.UserId, "7"), new Claim(Constant.SessionField.DioceseId, "3")], "Bearer"));

            Assert.Equal(0, UserContextData.FromClaims(principal).InstitutionId);
        }

        [Fact]
        public void SessionField_SeminaryClaims_MatchTheContextProperties()
        {
            Assert.Equal(nameof(UserContextData.SeminaryId), Constant.SessionField.SeminaryId);
            Assert.Equal(nameof(UserContextData.StaffId), Constant.SessionField.StaffId);
            Assert.Equal(nameof(UserContextData.SeminarianId), Constant.SessionField.SeminarianId);
        }

        /// <summary>
        /// The Portal claim is read as written, and a token without it (an Event or staff token) has an empty portal.
        /// </summary>
        [Fact]
        public void FromClaims_PortalClaim_IsReadAndEmptyWhenMissing()
        {
            var withPortal = UserContextData.FromClaims(new ClaimsPrincipal(new ClaimsIdentity([new Claim(Constant.SessionField.UserId, "1"), new Claim(Constant.SessionField.Portal, Constant.PortalName.Parish)], "Test")));
            var withoutPortal = UserContextData.FromClaims(new ClaimsPrincipal(new ClaimsIdentity([new Claim(Constant.SessionField.UserId, "1")], "Test")));

            Assert.Equal(Constant.PortalName.Parish, withPortal.Portal);
            Assert.Equal(string.Empty, withoutPortal.Portal);
        }

        [Fact]
        public void FromClaims_SeminaryToken_ReadsTheSeminaryClaimsAndNoOtherScope()
        {
            var principal = new ClaimsPrincipal(new ClaimsIdentity(
            [
                new Claim(Constant.SessionField.UserId, "41"),
                new Claim(Constant.SessionField.SeminaryId, "3"),
                new Claim(Constant.SessionField.StaffId, "0"),
                new Claim(Constant.SessionField.SeminarianId, "12"),
                new Claim(Constant.SessionField.PortalRole, "2")
            ], "Seminary"));

            var context = UserContextData.FromClaims(principal);

            Assert.Equal(3, context.SeminaryId);
            Assert.Equal(0, context.StaffId);
            Assert.Equal(12, context.SeminarianId);
            Assert.Equal(2, context.PortalRole);
            Assert.Equal(0, context.DioceseId);
            Assert.Equal(0, context.CongregationId);
        }

        [Fact]
        public void FromClaims_StaffToken_HasNoSeminaryScope()
        {
            var principal = new ClaimsPrincipal(new ClaimsIdentity([new Claim(Constant.SessionField.UserId, "7"), new Claim(Constant.SessionField.DioceseId, "3"), new Claim(Constant.SessionField.RoleId, "1")], "Bearer"));

            var context = UserContextData.FromClaims(principal);

            Assert.Equal(0, context.SeminaryId);
            Assert.Equal(0, context.StaffId);
            Assert.Equal(0, context.SeminarianId);
        }
    }
}
