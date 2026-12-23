namespace CatholicConnect.JobPortal.API.Tests.Validators.Job
{
    /// <summary>
    /// Builds the uploads and the jobs the validator tests send.
    /// </summary>
    public static class JobTestData
    {
        /// <summary>The first bytes of a PNG file.</summary>
        public static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x0D, 0x49, 0x48];

        /// <summary>The first bytes of a JPEG file.</summary>
        public static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46, 0x49, 0x46, 0x00, 0x01];

        /// <summary>The first bytes of a WebP file.</summary>
        public static readonly byte[] Webp = [.. "RIFF"u8, 0x24, 0x00, 0x00, 0x00, .. "WEBPVP8 "u8];

        /// <summary>The first bytes of a PDF file.</summary>
        public static readonly byte[] Pdf = [.. "%PDF-1.7\n%"u8];

        /// <summary>Plain text.</summary>
        public static readonly byte[] Text = [.. "Hello, this is plain text."u8];

        /// <summary>Builds an uploaded file of the given bytes and name.</summary>
        /// <param name="content">The bytes.</param>
        /// <param name="name">The file name.</param>
        /// <returns>The uploaded file.</returns>
        public static IFormFile File(byte[] content, string name)
        {
            ArgumentNullException.ThrowIfNull(content);
            return new FormFile(new MemoryStream(content), 0, content.Length, "File", name);
        }

        /// <summary>Builds an uploaded file that starts with the given bytes and has the given total length.</summary>
        /// <param name="header">The first bytes.</param>
        /// <param name="length">The total length.</param>
        /// <param name="name">The file name.</param>
        /// <returns>The uploaded file.</returns>
        public static IFormFile Sized(byte[] header, long length, string name)
        {
            ArgumentNullException.ThrowIfNull(header);
            byte[] content = new byte[length];
            header.CopyTo(content, 0);
            return File(content, name);
        }

        /// <summary>Builds a job that passes every rule.</summary>
        /// <returns>The job.</returns>
        public static JobDTO ValidJob()
        {
            return new JobDTO
            {
                HiringKind = (int)HiringKind.Parish,
                HiringId = 12,
                Title = "Music Director",
                CategoryId = 1,
                EmploymentTypeId = 2,
                Openings = 1,
                AboutRole = "<p>Lead the parish choir.</p>",
                WorkplaceTypeId = 1,
                Location = "Springfield",
                SalaryFrom = 30000,
                SalaryTo = 40000,
                CurrencyCode = "USD",
                SalaryPer = 3,
                ClosingDate = DateTime.UtcNow.Date.AddDays(30),
                ContactEmail = "office@example.org",
                ApplyMethod = (int)ApplyMethod.JobPortal,
                ResumeMode = 1,
                CoverLetterMode = 2,
                SkillIds = [12, 7],
                Languages = ["English"],
                Requirements = ["Background check"]
            };
        }
    }

    /// <summary>
    /// Tests for the job validators: a valid job passes, each rule refuses its own bad value with its catalog message, and the uploads are checked by their
    /// first bytes, extension and size.
    /// </summary>
    public class JobValidatorsTests
    {
        private readonly JobDTOValidator _validator = new();

        /// <summary>Validates a job changed by the test and returns the error messages.</summary>
        /// <param name="change">The change to a valid job.</param>
        /// <returns>The error messages.</returns>
        private List<string> ErrorsOf(Action<JobDTO> change)
        {
            var job = JobTestData.ValidJob();
            change(job);
            return [.. _validator.Validate(job).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Validate_ValidJob_IsValid()
        {
            Assert.True(_validator.Validate(JobTestData.ValidJob()).IsValid);
        }

        [Fact]
        public void Validate_ValidJobWithExternalHttpsLink_IsValid()
        {
            Assert.Empty(ErrorsOf(job =>
            {
                job.ApplyMethod = (int)ApplyMethod.ExternalLink;
                job.ApplyUrl = "https://example.org/apply";
            }));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("   ")]
        public void Validate_TitleMissing_FailsWithTheTitleMessage(string? title)
        {
            Assert.Equal([JobPortalMessages.TitleRequired], ErrorsOf(job => job.Title = title));
        }

        [Fact]
        public void Validate_TitleTooLong_FailsWithTheTitleMessage()
        {
            Assert.Equal([JobPortalMessages.TitleRequired], ErrorsOf(job => job.Title = new string('a', JobLimits.TitleMaxLength + 1)));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(5)]
        public void Validate_HiringKindOutOfRange_FailsWithTheHiringMessage(int kind)
        {
            Assert.Equal([JobPortalMessages.HiringUnitRequired], ErrorsOf(job => job.HiringKind = kind));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1000)]
        public void Validate_OpeningsOutOfRange_FailsWithTheOpeningsMessage(int openings)
        {
            Assert.Equal([JobPortalMessages.OpeningsInvalid], ErrorsOf(job => job.Openings = openings));
        }

        [Fact]
        public void Validate_LookupIdsAboveTheTinyintRange_FailWithTheirMessages()
        {
            Assert.Equal([JobPortalMessages.EmploymentTypeRequired], ErrorsOf(job => job.EmploymentTypeId = 256));
            Assert.Equal([JobPortalMessages.WorkplaceTypeRequired], ErrorsOf(job => job.WorkplaceTypeId = 256));
            Assert.Equal([JobPortalMessages.LevelInvalid], ErrorsOf(job => job.ExperienceLevelId = 256));
            Assert.Equal([JobPortalMessages.LevelInvalid], ErrorsOf(job => job.EducationLevelId = 256));
        }

        [Theory]
        [InlineData("<p></p>")]
        [InlineData("<p><br></p>")]
        [InlineData(null)]
        public void Validate_AboutRoleWithoutText_FailsWithTheAboutRoleMessage(string? aboutRole)
        {
            Assert.Equal([JobPortalMessages.AboutRoleRequired], ErrorsOf(job => job.AboutRole = aboutRole));
        }

        [Fact]
        public void Validate_SalaryToBelowSalaryFrom_FailsWithTheRangeMessage()
        {
            Assert.Equal([JobPortalMessages.SalaryRangeInvalid], ErrorsOf(job => job.SalaryTo = 1000));
        }

        [Fact]
        public void Validate_SalaryWithoutSalaryPer_FailsWithTheSalaryPerMessage()
        {
            Assert.Equal([JobPortalMessages.SalaryPerRequired], ErrorsOf(job => job.SalaryPer = null));
        }

        [Fact]
        public void Validate_NoSalaryAndNoSalaryPer_IsValid()
        {
            Assert.Empty(ErrorsOf(job =>
            {
                job.SalaryFrom = null;
                job.SalaryTo = null;
                job.SalaryPer = null;
            }));
        }

        [Fact]
        public void Validate_LowerCaseCurrency_FailsWithTheCurrencyMessage()
        {
            Assert.Equal([JobPortalMessages.CurrencyInvalid], ErrorsOf(job => job.CurrencyCode = "usd"));
        }

        [Fact]
        public void Validate_ClosingDateLongPast_FailsWithTheClosingDateMessage()
        {
            Assert.Equal([JobPortalMessages.ClosingDateRequired], ErrorsOf(job => job.ClosingDate = DateTime.UtcNow.Date.AddDays(-3)));
        }

        [Fact]
        public void Validate_ClosingDateMissing_FailsWithTheClosingDateMessage()
        {
            Assert.Equal([JobPortalMessages.ClosingDateRequired], ErrorsOf(job => job.ClosingDate = null));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("http://example.org/apply")]
        [InlineData("not a url")]
        public void Validate_ExternalLinkWithoutAnHttpsUrl_FailsWithTheApplyUrlMessage(string? url)
        {
            Assert.Equal([JobPortalMessages.ApplyUrlInvalid], ErrorsOf(job =>
            {
                job.ApplyMethod = (int)ApplyMethod.ExternalLink;
                job.ApplyUrl = url;
            }));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(3)]
        public void Validate_ApplyMethodOutOfRange_FailsWithTheApplyMethodMessage(int method)
        {
            Assert.Equal([JobPortalMessages.ApplyMethodInvalid], ErrorsOf(job => job.ApplyMethod = method));
        }

        [Fact]
        public void Validate_ResumeModeFour_FailsWithTheFormModeMessage()
        {
            Assert.Equal([JobPortalMessages.FormModeInvalid], ErrorsOf(job => job.ResumeMode = 4));
        }

        [Fact]
        public void Validate_CoverLetterModeFour_FailsWithTheFormModeMessage()
        {
            Assert.Equal([JobPortalMessages.FormModeInvalid], ErrorsOf(job => job.CoverLetterMode = 4));
        }

        [Fact]
        public void Validate_TwentyOneSkills_FailsWithTheSkillsMessage()
        {
            Assert.Equal([JobPortalMessages.SkillsInvalid], ErrorsOf(job => job.SkillIds = [.. Enumerable.Range(1, JobLimits.SkillsMax + 1)]));
        }

        [Fact]
        public void Validate_TwentySkills_Passes()
        {
            Assert.Empty(ErrorsOf(job => job.SkillIds = [.. Enumerable.Range(1, JobLimits.SkillsMax)]));
        }

        [Fact]
        public void Validate_NoSkill_Passes()
        {
            Assert.Empty(ErrorsOf(job => job.SkillIds = []));
        }

        [Fact]
        public void Validate_RepeatedSkillId_FailsWithTheSkillsMessage()
        {
            Assert.Equal([JobPortalMessages.SkillsInvalid], ErrorsOf(job => job.SkillIds = [12, 7, 12]));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-3)]
        public void Validate_SkillIdNotAboveZero_FailsWithTheSkillsMessage(int skillId)
        {
            Assert.Equal([JobPortalMessages.SkillsInvalid], ErrorsOf(job => job.SkillIds = [12, skillId]));
        }

        [Fact]
        public void Validate_NullSkillList_FailsWithTheSkillsMessage()
        {
            Assert.Equal([JobPortalMessages.SkillsInvalid], ErrorsOf(job => job.SkillIds = null!));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("(555) 123-4567")]
        [InlineData("555-123-4567")]
        [InlineData("5551234567")]
        [InlineData("+1 555 123 4567")]
        public void Validate_ContactPhoneEmptyOrTenDigits_IsValid(string? phone)
        {
            Assert.Empty(ErrorsOf(job => job.ContactPhone = phone));
        }

        [Theory]
        [InlineData("1")]
        [InlineData("(555) 123")]
        [InlineData("----------")]
        [InlineData("555123456789")]
        [InlineData("555-CALL-NOW")]
        public void Validate_InvalidContactPhone_FailsWithTheContactPhoneMessage(string phone)
        {
            Assert.Equal([JobPortalMessages.ContactPhoneInvalid], ErrorsOf(job => job.ContactPhone = phone));
        }

        [Theory]
        [InlineData(-841)]
        [InlineData(841)]
        public void Validate_QueryUtcOffsetOutOfRange_FailsWithTheOffsetMessage(int minutes)
        {
            var result = new JobQueryDTOValidator().Validate(new JobQueryDTO { UtcOffsetMinutes = minutes });

            Assert.Equal(JobPortalMessages.UtcOffsetInvalid, Assert.Single(result.Errors).ErrorMessage);
        }

        [Fact]
        public void Validate_InvalidContactEmail_FailsWithTheContactEmailMessage()
        {
            Assert.Equal([JobPortalMessages.ContactEmailInvalid], ErrorsOf(job => job.ContactEmail = "not-an-email"));
        }

        [Fact]
        public void UpdateValidator_IdZero_FailsWithTheJobIdMessage()
        {
            var job = new JobUpdateDTO { Id = 0, HiringKind = 2, HiringId = 12, Title = "Music Director", CategoryId = 1, EmploymentTypeId = 2, AboutRole = "<p>Lead.</p>", WorkplaceTypeId = 1, Location = "Springfield", ClosingDate = DateTime.UtcNow.Date.AddDays(5) };

            var result = new JobUpdateDTOValidator().Validate(job);

            Assert.Equal(JobPortalMessages.JobIdRequired, Assert.Single(result.Errors).ErrorMessage);
        }

        [Fact]
        public void UpdateValidator_RunsTheJobRules()
        {
            var job = new JobUpdateDTO { Id = 5, HiringKind = 2, HiringId = 12, Title = "Music Director", CategoryId = 1, EmploymentTypeId = 2, AboutRole = "<p></p>", WorkplaceTypeId = 1, Location = "Springfield", ClosingDate = DateTime.UtcNow.Date.AddDays(5) };

            var result = new JobUpdateDTOValidator().Validate(job);

            Assert.Equal(JobPortalMessages.AboutRoleRequired, Assert.Single(result.Errors).ErrorMessage);
        }

        [Theory]
        [InlineData("Title")]
        [InlineData("closingdate")]
        [InlineData(null)]
        public void QueryValidator_KnownSortColumn_IsValid(string? sortBy)
        {
            Assert.True(new JobQueryDTOValidator().Validate(new JobQueryDTO { SortBy = sortBy, State = (int)JobState.Open }).IsValid);
        }

        [Fact]
        public void QueryValidator_UnknownSortColumn_FailsWithTheSortMessage()
        {
            var result = new JobQueryDTOValidator().Validate(new JobQueryDTO { SortBy = "Password" });

            Assert.Equal(ValidationMessages.SortByInvalid, Assert.Single(result.Errors).ErrorMessage);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(5)]
        public void QueryValidator_StateOutOfRange_FailsWithTheStateMessage(int state)
        {
            var result = new JobQueryDTOValidator().Validate(new JobQueryDTO { State = state });

            Assert.Equal(JobPortalMessages.StateInvalid, Assert.Single(result.Errors).ErrorMessage);
        }

        [Fact]
        public void IdValidators_IdZero_FailWithTheJobIdMessage()
        {
            Assert.Equal(JobPortalMessages.JobIdRequired, Assert.Single(new JobIdDTOValidator().Validate(new JobIdDTO()).Errors).ErrorMessage);
            Assert.Equal(JobPortalMessages.JobIdRequired, Assert.Single(new JobPublishDTOValidator().Validate(new JobPublishDTO()).Errors).ErrorMessage);
            Assert.True(new JobPublishDTOValidator().Validate(new JobPublishDTO { Id = 3 }).IsValid);
        }

        [Fact]
        public void ReopenValidator_FutureClosingDate_IsValid()
        {
            Assert.True(new JobReopenDTOValidator().Validate(new JobReopenDTO { Id = 3, ClosingDate = DateTime.UtcNow.Date.AddDays(10) }).IsValid);
        }

        [Fact]
        public void ReopenValidator_ClosingDateLongPast_FailsWithTheClosingDateMessage()
        {
            var result = new JobReopenDTOValidator().Validate(new JobReopenDTO { Id = 3, ClosingDate = DateTime.UtcNow.Date.AddDays(-3) });

            Assert.Equal(JobPortalMessages.ClosingDateRequired, Assert.Single(result.Errors).ErrorMessage);
        }

        [Theory]
        [InlineData("png", "cover.png")]
        [InlineData("png", "COVER.PNG")]
        [InlineData("jpeg", "cover.jpg")]
        [InlineData("jpeg", "cover.jpeg")]
        [InlineData("webp", "cover.webp")]
        public void CoverValidator_RealImageWithMatchingExtension_IsValid(string kind, string name)
        {
            byte[] content = kind switch { "png" => JobTestData.Png, "jpeg" => JobTestData.Jpeg, _ => JobTestData.Webp };

            Assert.True(new JobCoverDTOValidator().Validate(new JobCoverDTO { JobId = 3, File = JobTestData.File(content, name) }).IsValid);
        }

        [Fact]
        public void CoverValidator_PngBytesNamedJpg_FailsWithTheImageMessage()
        {
            var result = new JobCoverDTOValidator().Validate(new JobCoverDTO { JobId = 3, File = JobTestData.File(JobTestData.Png, "cover.jpg") });

            Assert.Equal(JobPortalMessages.ImageInvalid, Assert.Single(result.Errors).ErrorMessage);
        }

        [Fact]
        public void CoverValidator_TextNamedPng_FailsWithTheImageMessage()
        {
            var result = new JobCoverDTOValidator().Validate(new JobCoverDTO { JobId = 3, File = JobTestData.File(JobTestData.Text, "cover.png") });

            Assert.Equal(JobPortalMessages.ImageInvalid, Assert.Single(result.Errors).ErrorMessage);
        }

        [Fact]
        public void CoverValidator_ImageOverTwoMegabytes_FailsWithTheImageMessage()
        {
            var result = new JobCoverDTOValidator().Validate(new JobCoverDTO { JobId = 3, File = JobTestData.Sized(JobTestData.Png, UploadLimits.ImageMaxBytes + 1, "cover.png") });

            Assert.Equal(JobPortalMessages.ImageInvalid, Assert.Single(result.Errors).ErrorMessage);
        }

        [Fact]
        public void CoverValidator_NoFile_FailsWithTheImageMessage()
        {
            var result = new JobCoverDTOValidator().Validate(new JobCoverDTO { JobId = 3 });

            Assert.Equal(JobPortalMessages.ImageInvalid, Assert.Single(result.Errors).ErrorMessage);
        }

        [Fact]
        public void CoverValidator_EmptyFile_FailsWithTheImageMessage()
        {
            var result = new JobCoverDTOValidator().Validate(new JobCoverDTO { JobId = 3, File = JobTestData.File([], "cover.png") });

            Assert.Equal(JobPortalMessages.ImageInvalid, Assert.Single(result.Errors).ErrorMessage);
        }

        [Fact]
        public void CoverValidator_JobIdZero_FailsWithTheJobIdMessage()
        {
            var result = new JobCoverDTOValidator().Validate(new JobCoverDTO { JobId = 0, File = JobTestData.File(JobTestData.Png, "cover.png") });

            Assert.Equal(JobPortalMessages.JobIdRequired, Assert.Single(result.Errors).ErrorMessage);
        }

        [Fact]
        public void FileValidator_Pdf_IsValid()
        {
            Assert.True(new JobDescriptionFileDTOValidator().Validate(new JobDescriptionFileDTO { JobId = 3, File = JobTestData.File(JobTestData.Pdf, "Job Description.pdf") }).IsValid);
        }

        [Theory]
        [InlineData("text", "job.pdf")]
        [InlineData("pdf", "job.txt")]
        public void FileValidator_NotAPdf_FailsWithThePdfMessage(string kind, string name)
        {
            byte[] content = kind == "pdf" ? JobTestData.Pdf : JobTestData.Text;

            var result = new JobDescriptionFileDTOValidator().Validate(new JobDescriptionFileDTO { JobId = 3, File = JobTestData.File(content, name) });

            Assert.Equal(JobPortalMessages.PdfInvalid, Assert.Single(result.Errors).ErrorMessage);
        }

        [Fact]
        public void FileValidator_PdfOverFiveMegabytes_FailsWithThePdfMessage()
        {
            var result = new JobDescriptionFileDTOValidator().Validate(new JobDescriptionFileDTO { JobId = 3, File = JobTestData.Sized(JobTestData.Pdf, UploadLimits.PdfMaxBytes + 1, "job.pdf") });

            Assert.Equal(JobPortalMessages.PdfInvalid, Assert.Single(result.Errors).ErrorMessage);
        }

        [Fact]
        public void FileValidator_NoFile_FailsWithThePdfMessage()
        {
            var result = new JobDescriptionFileDTOValidator().Validate(new JobDescriptionFileDTO { JobId = 3 });

            Assert.Equal(JobPortalMessages.PdfInvalid, Assert.Single(result.Errors).ErrorMessage);
        }

        [Fact]
        public void ImageValidator_FileNameTooLong_FailsWithTheNameMessage()
        {
            var result = new UploadImageValidator().Validate(JobTestData.File(JobTestData.Png, new string('a', JobLimits.UploadNameMaxLength) + ".png"));

            Assert.Equal(JobPortalMessages.FileNameTooLong, Assert.Single(result.Errors).ErrorMessage);
        }
    }
}
