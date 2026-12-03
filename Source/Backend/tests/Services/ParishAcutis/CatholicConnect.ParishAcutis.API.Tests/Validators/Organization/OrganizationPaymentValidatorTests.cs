namespace CatholicConnect.ParishAcutis.API.Tests.Validators.Organization
{
    /// <summary>
    /// Tests for <see cref="OrganizationPaymentDTOValidator"/>: a valid save passes with or without keys; the organisation and MattMoney's id must be above 0 and the keys
    /// within their lengths, each with its catalog message.
    /// </summary>
    public class OrganizationPaymentValidatorTests
    {
        private static string[] Errors(OrganizationPaymentDTO input)
        {
            return [.. new OrganizationPaymentDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void ValidSave_WithoutKeys_IsValid()
        {
            Assert.Empty(Errors(new OrganizationPaymentDTO { OrganizationId = 1040, ProviderOrganizationId = 10284 }));
        }

        [Fact]
        public void ValidSave_WithKeysAtTheirLimits_IsValid()
        {
            Assert.Empty(Errors(new OrganizationPaymentDTO { OrganizationId = 1040, ProviderOrganizationId = 10284, OrgKey = new string('k', OrganizationPaymentLimits.OrgKeyMaxLength), AppKey = new string('a', OrganizationPaymentLimits.AppKeyMaxLength), IsCardEnabled = true, IsAchEnabled = true }));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-5)]
        public void OrganizationNotPositive_FailsWithItsMessage(int organizationId)
        {
            Assert.Equal([OrganizationMessages.OrganizationRequired], Errors(new OrganizationPaymentDTO { OrganizationId = organizationId, ProviderOrganizationId = 1 }));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void ProviderOrganizationNotPositive_FailsWithItsMessage(int providerOrganizationId)
        {
            Assert.Equal([OrganizationMessages.ProviderOrganizationRequired], Errors(new OrganizationPaymentDTO { OrganizationId = 1040, ProviderOrganizationId = providerOrganizationId }));
        }

        [Fact]
        public void OrgKeyTooLong_FailsWithItsMessage()
        {
            Assert.Equal([OrganizationMessages.OrgKeyTooLong], Errors(new OrganizationPaymentDTO { OrganizationId = 1040, ProviderOrganizationId = 1, OrgKey = new string('k', OrganizationPaymentLimits.OrgKeyMaxLength + 1) }));
        }

        [Fact]
        public void AppKeyTooLong_FailsWithItsMessage()
        {
            Assert.Equal([OrganizationMessages.AppKeyTooLong], Errors(new OrganizationPaymentDTO { OrganizationId = 1040, ProviderOrganizationId = 1, AppKey = new string('a', OrganizationPaymentLimits.AppKeyMaxLength + 1) }));
        }
    }
}
