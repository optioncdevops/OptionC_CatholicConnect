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
    }
}
