namespace CatholicConnect.Donor.API.Tests.Validators.Authentication
{
    /// <summary>
    /// Tests for the validators of the Authentication feature (<see cref="SignInDTOValidator"/>, <see cref="ForgotPasswordDTOValidator"/>,
    /// <see cref="SelectOrganizationDTOValidator"/>, <see cref="SwitchRoleDTOValidator"/>, <see cref="ChangePasswordDTOValidator"/>,
    /// <see cref="ResetPasswordDTOValidator"/>): a valid input passes and each failing rule gives its catalog message.
    /// </summary>
    public class AuthenticationValidatorTests
    {
        [Fact]
        public void SignIn_ValidInputWithAShortLegacyPassword_IsValid()
        {
            Assert.True(new SignInDTOValidator().Validate(new SignInDTO { Email = "user@example.org", Password = "x" }).IsValid);
        }

        [Theory]
        [InlineData("", "x", DonorMessages.EmailRequired)]
        [InlineData("not-an-email", "x", DonorMessages.EmailInvalid)]
        [InlineData("user@example.org", "", DonorMessages.PasswordRequired)]
        public void SignIn_InvalidInput_FailsWithTheMessage(string email, string password, string message)
        {
            var result = new SignInDTOValidator().Validate(new SignInDTO { Email = email, Password = password });

            Assert.Single(result.Errors, error => error.ErrorMessage == message);
        }

        [Fact]
        public void SignIn_TooLongValues_Fail()
        {
            var result = new SignInDTOValidator().Validate(new SignInDTO { Email = new string('a', AuthenticationLimits.EmailMaxLength) + "@example.org", Password = new string('x', AuthenticationLimits.PasswordMaxLength + 1) });

            Assert.Contains(result.Errors, error => error.ErrorMessage == DonorMessages.EmailTooLong);
            Assert.Contains(result.Errors, error => error.ErrorMessage == DonorMessages.PasswordTooLong);
        }

        [Theory]
        [InlineData("", DonorMessages.EmailRequired)]
        [InlineData("nope", DonorMessages.EmailInvalid)]
        [InlineData("user@example", DonorMessages.EmailInvalid)]
        [InlineData("user@example.1a", DonorMessages.EmailInvalid)]
        [InlineData("user.@", DonorMessages.EmailInvalid)]
        public void ForgotPassword_InvalidEmail_FailsWithTheMessage(string email, string message)
        {
            var result = new ForgotPasswordDTOValidator().Validate(new ForgotPasswordDTO { Email = email });

            Assert.Equal(message, Assert.Single(result.Errors).ErrorMessage);
        }

        [Theory]
        [InlineData(0, false)]
        [InlineData(1047, true)]
        public void SelectOrganization_OrganizationId_MustBePositive(int organizationId, bool valid)
        {
            var result = new SelectOrganizationDTOValidator().Validate(new SelectOrganizationDTO { OrganizationId = organizationId });

            Assert.Equal(valid, result.IsValid);
            Assert.All(result.Errors, error => Assert.Equal(DonorMessages.OrganizationRequired, error.ErrorMessage));
        }

        [Theory]
        [InlineData(0, false)]
        [InlineData(1, false)]
        [InlineData(2, true)]
        [InlineData(3, true)]
        [InlineData(4, false)]
        public void SwitchRole_RoleId_MustBeAdminOrDonor(int roleId, bool valid)
        {
            var result = new SwitchRoleDTOValidator().Validate(new SwitchRoleDTO { RoleId = roleId });

            Assert.Equal(valid, result.IsValid);
            Assert.All(result.Errors, error => Assert.Equal(DonorMessages.RoleRequired, error.ErrorMessage));
        }

        [Fact]
        public void ChangePassword_StrongPassword_IsValid()
        {
            Assert.True(new ChangePasswordDTOValidator().Validate(new ChangePasswordDTO { CurrentPassword = "old", NewPassword = "N3w!Password" }).IsValid);
        }

        [Theory]
        [InlineData("", "N3w!Password", DonorMessages.CurrentPasswordRequired)]
        [InlineData("old", "", DonorMessages.NewPasswordRequired)]
        [InlineData("old", "Sh0rt!", DonorMessages.NewPasswordTooShort)]
        [InlineData("old", "nouppercase1!", DonorMessages.NewPasswordWeak)]
        [InlineData("old", "NOLOWERCASE1!", DonorMessages.NewPasswordWeak)]
        [InlineData("old", "NoDigits!Here", DonorMessages.NewPasswordWeak)]
        [InlineData("old", "N0Special1234", DonorMessages.NewPasswordWeak)]
        [InlineData("old", "N0tAllowed1*x", DonorMessages.NewPasswordWeak)]
        public void ChangePassword_InvalidInput_FailsWithTheMessage(string current, string newPassword, string message)
        {
            var result = new ChangePasswordDTOValidator().Validate(new ChangePasswordDTO { CurrentPassword = current, NewPassword = newPassword });

            Assert.Equal(message, Assert.Single(result.Errors).ErrorMessage);
        }

        [Fact]
        public void ChangePassword_NewPasswordTooLong_Fails()
        {
            var result = new ChangePasswordDTOValidator().Validate(new ChangePasswordDTO { CurrentPassword = "old", NewPassword = "Aa1!" + new string('x', AuthenticationLimits.PasswordMaxLength) });

            Assert.Equal(DonorMessages.PasswordTooLong, Assert.Single(result.Errors).ErrorMessage);
        }

        [Fact]
        public void ResetPassword_TokenAndStrongPassword_IsValid()
        {
            Assert.True(new ResetPasswordDTOValidator().Validate(new ResetPasswordDTO { Token = "abc", NewPassword = "N3w!Password" }).IsValid);
        }

        [Theory]
        [InlineData("", "N3w!Password", DonorMessages.TokenRequired)]
        [InlineData("abc", "weakpass", DonorMessages.NewPasswordWeak)]
        public void ResetPassword_InvalidInput_FailsWithTheMessage(string token, string newPassword, string message)
        {
            var result = new ResetPasswordDTOValidator().Validate(new ResetPasswordDTO { Token = token, NewPassword = newPassword });

            Assert.Equal(message, Assert.Single(result.Errors).ErrorMessage);
        }

        [Fact]
        public void ResetPassword_TokenTooLong_Fails()
        {
            var result = new ResetPasswordDTOValidator().Validate(new ResetPasswordDTO { Token = new string('a', PasswordResetLimits.TokenMaxLength + 1), NewPassword = "N3w!Password" });

            Assert.Equal(DonorMessages.TokenTooLong, Assert.Single(result.Errors).ErrorMessage);
        }

        [Fact]
        public void CfrLaunch_ValidCode_IsValid()
        {
            Assert.True(new CfrLaunchDTOValidator().Validate(new CfrLaunchDTO { Code = "one-time-code" }).IsValid);
        }

        [Fact]
        public void CfrLaunch_EmptyCode_FailsWithCodeRequired()
        {
            var result = new CfrLaunchDTOValidator().Validate(new CfrLaunchDTO { Code = string.Empty });

            Assert.Single(result.Errors);
            Assert.Equal(DonorMessages.LaunchCodeRequired, result.Errors[0].ErrorMessage);
        }

        [Fact]
        public void CfrLaunch_CodeLongerThanTheLimit_FailsWithCodeTooLong()
        {
            var result = new CfrLaunchDTOValidator().Validate(new CfrLaunchDTO { Code = new string('x', AuthenticationLimits.LaunchCodeMaxLength + 1) });

            Assert.Single(result.Errors);
            Assert.Equal(DonorMessages.LaunchCodeTooLong, result.Errors[0].ErrorMessage);
        }

        [Fact]
        public void CfrLaunch_ValidTransfer_IsValid()
        {
            Assert.True(new CfrLaunchDTOValidator().Validate(new CfrLaunchDTO { Transfer = "hand-over-token" }).IsValid);
        }

        [Fact]
        public void CfrLaunch_CodeAndTransferTogether_Fails()
        {
            var result = new CfrLaunchDTOValidator().Validate(new CfrLaunchDTO { Code = "code", Transfer = "hand-over" });

            Assert.Single(result.Errors);
            Assert.Equal(DonorMessages.LaunchCodeRequired, result.Errors[0].ErrorMessage);
        }

        [Fact]
        public void CfrLaunch_TransferLongerThanTheLimit_FailsWithCodeTooLong()
        {
            var result = new CfrLaunchDTOValidator().Validate(new CfrLaunchDTO { Transfer = new string('x', AuthenticationLimits.LaunchCodeMaxLength + 1) });

            Assert.Single(result.Errors);
            Assert.Equal(DonorMessages.LaunchCodeTooLong, result.Errors[0].ErrorMessage);
        }
    }
}
