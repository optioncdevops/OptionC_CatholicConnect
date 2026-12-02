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

    /// <summary>
    /// Tests for <see cref="CertificateTemplateCreateDTOValidator"/>: a blank template or a copy with a name is valid; a missing or too long name, a too long
    /// description, an unknown sacrament or a source that is not a positive identifier is refused with its message.
    /// </summary>
    public class CertificateTemplateCreateDTOValidatorTests
    {
        private readonly CertificateTemplateCreateDTOValidator _validator = new();

        [Theory]
        [InlineData(null)]
        [InlineData(5)]
        public void Validate_BlankOrCopyWithName_IsValid(int? sourceTemplateId)
        {
            var result = _validator.Validate(new CertificateTemplateCreateDTO { SacramentType = 1, Name = "Parish Baptism", Description = "Our layout.", SourceTemplateId = sourceTemplateId });

            Assert.True(result.IsValid);
        }

        [Fact]
        public void Validate_NameAndDescriptionAtTheirLimits_IsValid()
        {
            var result = _validator.Validate(new CertificateTemplateCreateDTO { SacramentType = 4, Name = new string('N', CertificateTemplateLimits.NameMaxLength), Description = new string('D', CertificateTemplateLimits.DescriptionMaxLength) });

            Assert.True(result.IsValid);
        }

        [Theory]
        [InlineData("")]
        [InlineData(null)]
        public void Validate_NoName_IsRefusedWithTheMessage(string? name)
        {
            var result = _validator.Validate(new CertificateTemplateCreateDTO { SacramentType = 1, Name = name! });

            Assert.Contains(result.Errors, error => error.ErrorMessage == ParishMessages.CertificateTemplateNameRequired);
        }

        [Fact]
        public void Validate_NameTooLong_IsRefusedWithTheMessage()
        {
            var result = _validator.Validate(new CertificateTemplateCreateDTO { SacramentType = 1, Name = new string('N', CertificateTemplateLimits.NameMaxLength + 1) });

            Assert.Contains(result.Errors, error => error.ErrorMessage == ParishMessages.CertificateTemplateNameTooLong);
        }

        [Fact]
        public void Validate_DescriptionTooLong_IsRefusedWithTheMessage()
        {
            var result = _validator.Validate(new CertificateTemplateCreateDTO { SacramentType = 1, Name = "Parish Baptism", Description = new string('D', CertificateTemplateLimits.DescriptionMaxLength + 1) });

            Assert.Contains(result.Errors, error => error.ErrorMessage == ParishMessages.CertificateTemplateDescriptionTooLong);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(5)]
        public void Validate_UnknownSacrament_IsRefusedWithTheMessage(int sacramentType)
        {
            var result = _validator.Validate(new CertificateTemplateCreateDTO { SacramentType = sacramentType, Name = "Parish Baptism" });

            Assert.Contains(result.Errors, error => error.ErrorMessage == ParishMessages.CertificateSacramentInvalid);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-3)]
        public void Validate_SourceNotPositive_IsRefusedWithTheMessage(int sourceTemplateId)
        {
            var result = _validator.Validate(new CertificateTemplateCreateDTO { SacramentType = 1, Name = "Parish Baptism", SourceTemplateId = sourceTemplateId });

            Assert.Contains(result.Errors, error => error.ErrorMessage == ParishMessages.CertificateTemplateSourceRequired);
        }
    }

    /// <summary>
    /// Tests for <see cref="CertificateTemplateUpdateDTOValidator"/>: a template with a name is valid; no template or no name is refused with its message.
    /// </summary>
    public class CertificateTemplateUpdateDTOValidatorTests
    {
        private readonly CertificateTemplateUpdateDTOValidator _validator = new();

        [Fact]
        public void Validate_TemplateWithName_IsValid()
        {
            var result = _validator.Validate(new CertificateTemplateUpdateDTO { Id = 100001, Name = "Parish Baptism" });

            Assert.True(result.IsValid);
        }

        [Fact]
        public void Validate_NoTemplate_IsRefusedWithTheMessage()
        {
            var result = _validator.Validate(new CertificateTemplateUpdateDTO { Id = 0, Name = "Parish Baptism" });

            Assert.Contains(result.Errors, error => error.ErrorMessage == ParishMessages.CertificateTemplateRequired);
        }

        [Fact]
        public void Validate_NoName_IsRefusedWithTheMessage()
        {
            var result = _validator.Validate(new CertificateTemplateUpdateDTO { Id = 100001, Name = string.Empty });

            Assert.Contains(result.Errors, error => error.ErrorMessage == ParishMessages.CertificateTemplateNameRequired);
        }
    }
}
