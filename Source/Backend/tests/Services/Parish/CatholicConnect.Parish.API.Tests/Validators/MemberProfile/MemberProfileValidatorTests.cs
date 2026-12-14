namespace CatholicConnect.Parish.API.Tests.Validators.MemberProfile
{
    /// <summary>
    /// Tests for <see cref="MemberProfileContactDTOValidator"/>: the mobile is required, a phone of at least 10 digits and at most the column length; the
    /// e-mail is optional but must be a valid address of at most the column length.
    /// </summary>
    public class MemberProfileValidatorTests
    {
        /// <summary>The messages of the validator for a form, in order.</summary>
        /// <param name="input">The form.</param>
        /// <returns>The messages.</returns>
        private static string[] Messages(MemberProfileContactDTO input)
        {
            return [.. new MemberProfileContactDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        /// <summary>A mobile with an e-mail, a mobile alone and a mobile with an empty e-mail pass.</summary>
        /// <param name="email">The e-mail.</param>
        [Theory]
        [InlineData("ann@example.org")]
        [InlineData(null)]
        [InlineData("")]
        public void Contact_ValidMobileWithOrWithoutEmail_IsValid(string? email)
        {
            Assert.Empty(Messages(new MemberProfileContactDTO { Mobile = "(555) 123-4567", Email = email }));
        }

        /// <summary>A missing mobile fails with MobileRequired.</summary>
        [Fact]
        public void Contact_MobileMissing_FailsWithMobileRequired()
        {
            Assert.Equal([ParishMessages.MobileRequired], Messages(new MemberProfileContactDTO()));
        }

        /// <summary>A mobile with too few digits or a letter fails with MobileInvalid.</summary>
        /// <param name="mobile">The mobile.</param>
        [Theory]
        [InlineData("555-1234")]
        [InlineData("555123456x")]
        public void Contact_MobileInvalid_FailsWithMobileInvalid(string mobile)
        {
            Assert.Equal([ParishMessages.MobileInvalid], Messages(new MemberProfileContactDTO { Mobile = mobile }));
        }

        /// <summary>A mobile longer than the column fails with MobileInvalid.</summary>
        [Fact]
        public void Contact_MobileTooLong_FailsWithMobileInvalid()
        {
            Assert.Equal([ParishMessages.MobileInvalid], Messages(new MemberProfileContactDTO { Mobile = new string('5', MemberLimits.PhoneMaxLength + 1) }));
        }

        /// <summary>An e-mail that is not an address fails with ParishEmailInvalid.</summary>
        [Fact]
        public void Contact_EmailInvalid_FailsWithParishEmailInvalid()
        {
            Assert.Equal([ParishMessages.ParishEmailInvalid], Messages(new MemberProfileContactDTO { Mobile = "5551234567", Email = "not-an-email" }));
        }

        /// <summary>An e-mail longer than the column fails with ParishEmailInvalid.</summary>
        [Fact]
        public void Contact_EmailTooLong_FailsWithParishEmailInvalid()
        {
            string email = $"{new string('a', MemberLimits.EmailMaxLength)}@example.org";

            Assert.Equal([ParishMessages.ParishEmailInvalid], Messages(new MemberProfileContactDTO { Mobile = "5551234567", Email = email }));
        }
    }
}
