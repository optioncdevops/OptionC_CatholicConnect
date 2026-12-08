namespace CatholicConnect.JobPortal.API.Tests.Validators.Employer
{
    /// <summary>
    /// Tests for the employer validators: the About text has a length limit, the website must be an https address when given, and the logo is an image checked
    /// by its first bytes, extension and size.
    /// </summary>
    public class EmployerValidatorsTests
    {
        private readonly EmployerDTOValidator _validator = new();

        private readonly EmployerLogoDTOValidator _logoValidator = new();

        [Theory]
        [InlineData("https://example.org")]
        [InlineData(null)]
        [InlineData("  ")]
        public void Validate_HttpsWebsiteOrNone_IsValid(string? website)
        {
            Assert.True(_validator.Validate(new EmployerDTO { About = "<p>About us.</p>", Website = website }).IsValid);
        }

        [Theory]
        [InlineData("http://example.org")]
        [InlineData("example.org")]
        [InlineData("javascript:alert(1)")]
        public void Validate_WebsiteNotHttps_FailsWithTheWebsiteMessage(string website)
        {
            var result = _validator.Validate(new EmployerDTO { Website = website });

            Assert.Equal(JobPortalMessages.WebsiteInvalid, Assert.Single(result.Errors).ErrorMessage);
        }

        [Fact]
        public void Validate_WebsiteTooLong_FailsWithTheWebsiteMessage()
        {
            var result = _validator.Validate(new EmployerDTO { Website = "https://example.org/" + new string('a', EmployerLimits.WebsiteMaxLength) });

            Assert.Equal(JobPortalMessages.WebsiteInvalid, Assert.Single(result.Errors).ErrorMessage);
        }

        [Fact]
        public void Validate_AboutTooLong_FailsWithTheAboutMessage()
        {
            var result = _validator.Validate(new EmployerDTO { About = new string('a', EmployerLimits.AboutMaxLength + 1) });

            Assert.Equal(JobPortalMessages.AboutTooLong, Assert.Single(result.Errors).ErrorMessage);
        }

        [Theory]
        [InlineData("png", "logo.png")]
        [InlineData("jpeg", "logo.jpg")]
        [InlineData("webp", "logo.webp")]
        public void LogoValidator_RealImageWithMatchingExtension_IsValid(string kind, string name)
        {
            byte[] content = kind switch { "png" => JobTestData.Png, "jpeg" => JobTestData.Jpeg, _ => JobTestData.Webp };

            Assert.True(_logoValidator.Validate(new EmployerLogoDTO { File = JobTestData.File(content, name) }).IsValid);
        }

        [Theory]
        [InlineData("png", "logo.jpg")]
        [InlineData("text", "logo.png")]
        [InlineData("jpeg", "logo.webp")]
        public void LogoValidator_BytesNotMatchingTheExtension_FailsWithTheImageMessage(string kind, string name)
        {
            byte[] content = kind switch { "png" => JobTestData.Png, "jpeg" => JobTestData.Jpeg, _ => JobTestData.Text };

            var result = _logoValidator.Validate(new EmployerLogoDTO { File = JobTestData.File(content, name) });

            Assert.Equal(JobPortalMessages.ImageInvalid, Assert.Single(result.Errors).ErrorMessage);
        }

        [Fact]
        public void LogoValidator_ImageOverTwoMegabytes_FailsWithTheImageMessage()
        {
            var result = _logoValidator.Validate(new EmployerLogoDTO { File = JobTestData.Sized(JobTestData.Png, UploadLimits.ImageMaxBytes + 1, "logo.png") });

            Assert.Equal(JobPortalMessages.ImageInvalid, Assert.Single(result.Errors).ErrorMessage);
        }

        [Fact]
        public void LogoValidator_NoFile_FailsWithTheImageMessage()
        {
            var result = _logoValidator.Validate(new EmployerLogoDTO());

            Assert.Equal(JobPortalMessages.ImageInvalid, Assert.Single(result.Errors).ErrorMessage);
        }
    }
}
