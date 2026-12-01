namespace CatholicConnect.Parish.API.Tests.Validators.CertificateTemplate
{
    /// <summary>
    /// Tests for <see cref="CertificateTemplateDTOValidator"/>: the four sacraments with a template are valid; another sacrament or no template is refused with its message.
    /// </summary>
    public class CertificateTemplateDTOValidatorTests
    {
        private readonly CertificateTemplateDTOValidator _validator = new();

        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        [InlineData(4)]
        public void Validate_KnownSacramentWithTemplate_IsValid(int sacramentType)
        {
            var result = _validator.Validate(new CertificateTemplateDTO { SacramentType = sacramentType, TemplateId = 1 });

            Assert.True(result.IsValid);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(5)]
        public void Validate_UnknownSacrament_IsRefusedWithTheMessage(int sacramentType)
        {
            var result = _validator.Validate(new CertificateTemplateDTO { SacramentType = sacramentType, TemplateId = 1 });

            Assert.Contains(result.Errors, error => error.ErrorMessage == ParishMessages.CertificateSacramentInvalid);
        }

        [Fact]
        public void Validate_NoTemplate_IsRefusedWithTheMessage()
        {
            var result = _validator.Validate(new CertificateTemplateDTO { SacramentType = 1, TemplateId = 0 });

            Assert.Contains(result.Errors, error => error.ErrorMessage == ParishMessages.CertificateTemplateRequired);
        }
    }
}
