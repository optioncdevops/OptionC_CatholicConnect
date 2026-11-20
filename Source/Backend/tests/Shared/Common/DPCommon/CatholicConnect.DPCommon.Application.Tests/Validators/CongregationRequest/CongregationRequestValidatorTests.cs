namespace CatholicConnect.DPCommon.Application.Tests.Validators.CongregationRequest
{
    /// <summary>
    /// Tests for <see cref="CongregationRequestDTOValidator"/> and <see cref="CongregationRequestIdDTOValidator"/>: a valid request passes and each failing rule
    /// gives its catalog message, the lengths at their limits, the website only http or https.
    /// </summary>
    public class CongregationRequestValidatorTests
    {
        private readonly CongregationRequestDTOValidator _validator = new();

        private static CongregationRequestDTO Request()
        {
            return new CongregationRequestDTO { Name = "Sisters of Mercy", Abbreviation = "RSM", ProvinceName = "Northeast", Website = "https://www.sistersofmercy.org", Notes = "Two sisters arrived in 2024." };
        }

        [Fact]
        public void Validate_EveryField_Passes()
        {
            Assert.True(_validator.Validate(Request()).IsValid);
        }

        [Fact]
        public void Validate_NameOnly_Passes()
        {
            Assert.True(_validator.Validate(new CongregationRequestDTO { Name = "Sisters of Mercy" }).IsValid);
        }

        [Fact]
        public void Validate_EveryTextAtItsLimit_Passes()
        {
            var input = new CongregationRequestDTO
            {
                Name = new string('N', CongregationLimits.NameMaxLength),
                Abbreviation = new string('A', CongregationLimits.AbbreviationMaxLength),
                ProvinceName = new string('P', CongregationLimits.ProvinceNameMaxLength),
                Notes = new string('T', CongregationLimits.RequestNotesMaxLength)
            };

            Assert.True(_validator.Validate(input).IsValid);
        }

        [Fact]
        public void Validate_NoName_FailsWithRequired()
        {
            var input = Request();
            input.Name = string.Empty;

            Assert.Equal(DPCommonMessages.CongregationNameRequired, Assert.Single(_validator.Validate(input).Errors).ErrorMessage);
        }

        [Fact]
        public void Validate_TextsTooLong_FailWithTheirMessages()
        {
            var input = new CongregationRequestDTO
            {
                Name = new string('N', CongregationLimits.NameMaxLength + 1),
                Abbreviation = new string('A', CongregationLimits.AbbreviationMaxLength + 1),
                ProvinceName = new string('P', CongregationLimits.ProvinceNameMaxLength + 1),
                Notes = new string('T', CongregationLimits.RequestNotesMaxLength + 1)
            };

            string[] messages = [.. _validator.Validate(input).Errors.Select(error => error.ErrorMessage)];

            Assert.Equal([DPCommonMessages.CongregationNameTooLong, DPCommonMessages.AbbreviationTooLong, DPCommonMessages.ProvinceNameTooLong, DPCommonMessages.RequestNotesTooLong], messages);
        }

        [Theory]
        [InlineData("www.example.org")]
        [InlineData("ftp://example.org")]
        [InlineData("javascript:alert(1)")]
        public void Validate_WebsiteNotHttp_FailsWithWebsiteInvalid(string website)
        {
            var input = Request();
            input.Website = website;

            Assert.Equal(DPCommonMessages.WebsiteInvalid, Assert.Single(_validator.Validate(input).Errors).ErrorMessage);
        }

        [Fact]
        public void Validate_WebsiteTooLong_FailsWithWebsiteInvalid()
        {
            var input = Request();
            input.Website = "https://example.org/" + new string('a', CongregationLimits.WebsiteMaxLength);

            Assert.Equal(DPCommonMessages.WebsiteInvalid, Assert.Single(_validator.Validate(input).Errors).ErrorMessage);
        }

        [Fact]
        public void IdValidator_PositiveId_Passes()
        {
            Assert.True(new CongregationRequestIdDTOValidator().Validate(new CongregationRequestIdDTO { Id = 3 }).IsValid);
        }

        [Fact]
        public void IdValidator_NoId_FailsWithRequestIdRequired()
        {
            var errors = new CongregationRequestIdDTOValidator().Validate(new CongregationRequestIdDTO()).Errors;

            Assert.Equal(DPCommonMessages.RequestIdRequired, Assert.Single(errors).ErrorMessage);
        }
    }
}
