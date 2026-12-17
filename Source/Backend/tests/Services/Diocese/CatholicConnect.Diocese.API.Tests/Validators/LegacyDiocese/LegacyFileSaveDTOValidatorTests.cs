namespace CatholicConnect.Diocese.API.Tests.Validators.LegacyDiocese
{
    /// <summary>
    /// Tests for <see cref="LegacyFileSaveDTOValidator"/>: an add needs one file of an allowed type, at most 5 MB, whose stored name fits 100
    /// characters; title, description, dates, Target Schools, Target Audience and Is Available rules for an add and an edit.
    /// </summary>
    public class LegacyFileSaveDTOValidatorTests
    {
        private static LegacyFileSaveDTO ValidAdd()
        {
            return new LegacyFileSaveDTO
            {
                Id = "0",
                Title = "Agenda",
                Description = "Meeting agenda",
                StartDate = "2027-01-04T00:00:00",
                EndDate = "2027-01-31T00:00:00",
                TargetSchools = "2",
                TargetAudience = "9",
                IsAvailable = "true",
                FileCount = 1,
                FileName = "Agenda_1a2b3c4d.pdf",
                FileLength = 1024,
            };
        }

        private static string[] Messages(LegacyFileSaveDTO input)
        {
            return [.. new LegacyFileSaveDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void ValidAdd_PassesWithoutErrors()
        {
            Assert.Empty(Messages(ValidAdd()));
        }

        [Fact]
        public void EditWithoutFile_PassesWithoutErrors()
        {
            var input = ValidAdd();
            input.Id = "16579";
            input.FileCount = 0;
            input.FileName = null;
            input.FileLength = 0;

            Assert.Empty(Messages(input));
        }

        [Theory]
        [InlineData("")]
        [InlineData("0")]
        public void AddWithoutFile_IsRequired(string id)
        {
            var input = ValidAdd();
            input.Id = id;
            input.FileCount = 0;
            input.FileName = null;
            input.FileLength = 0;

            Assert.Equal([LegacyDioceseMessages.FileRequired], Messages(input));
        }

        [Fact]
        public void TwoFiles_AreRefused()
        {
            var input = ValidAdd();
            input.FileCount = 2;

            Assert.Equal([LegacyDioceseMessages.FileTooMany], Messages(input));
        }

        [Theory]
        [InlineData("run.exe")]
        [InlineData("page.html")]
        [InlineData("noextension")]
        public void FileTypeNotAllowed_IsRefused(string name)
        {
            var input = ValidAdd();
            input.FileName = name;

            Assert.Equal([LegacyDioceseMessages.FileTypeNotAllowed], Messages(input));
        }

        [Fact]
        public void FileTooLarge_IsRefused()
        {
            var input = ValidAdd();
            input.FileLength = LegacyDioceseWriteLimits.FileMaxSizeBytes + 1;

            Assert.Equal([LegacyDioceseMessages.FileTooLarge], Messages(input));
        }

        [Fact]
        public void StoredNameTooLong_IsRefused()
        {
            var input = ValidAdd();
            input.FileName = new string('a', LegacyDioceseWriteLimits.FileNameMaxLength - 3) + ".pdf";
            Assert.Equal([LegacyDioceseMessages.FileNameTooLong], Messages(input));

            input.FileName = "a b " + new string('a', LegacyDioceseWriteLimits.FileNameMaxLength - 6) + ".pdf";
            Assert.Empty(Messages(input));
        }

        [Theory]
        [InlineData("-1")]
        [InlineData("abc")]
        public void InvalidId_IsRefused(string id)
        {
            var input = ValidAdd();
            input.Id = id;

            Assert.Contains(LegacyDioceseMessages.FileIdInvalid, Messages(input));
        }

        [Fact]
        public void TitleRules_Apply()
        {
            var input = ValidAdd();
            input.Title = " ";
            Assert.Equal([LegacyDioceseMessages.FileTitleRequired], Messages(input));

            input.Title = new string('T', LegacyDioceseWriteLimits.FileTitleMaxLength + 1);
            Assert.Equal([LegacyDioceseMessages.FileTitleTooLong], Messages(input));
        }

        [Fact]
        public void DescriptionTooLong_IsRefused()
        {
            var input = ValidAdd();
            input.Description = new string('D', LegacyDioceseWriteLimits.FileDescriptionMaxLength + 1);

            Assert.Equal([LegacyDioceseMessages.FileDescriptionTooLong], Messages(input));
        }

        [Fact]
        public void DateRules_Apply()
        {
            var input = ValidAdd();
            input.StartDate = string.Empty;
            input.EndDate = "not a date";
            Assert.Equal([LegacyDioceseMessages.FileStartDateRequired, LegacyDioceseMessages.FileEndDateInvalid], Messages(input));

            input = ValidAdd();
            input.EndDate = "2027-01-03T00:00:00";
            Assert.Equal([LegacyDioceseMessages.FileEndDateBeforeStart], Messages(input));

            input.EndDate = input.StartDate;
            Assert.Empty(Messages(input));
        }

        [Theory]
        [InlineData("", "2", LegacyDioceseMessages.FileTargetSchoolsRequired)]
        [InlineData("0", "2", LegacyDioceseMessages.FileTargetSchoolsInvalid)]
        [InlineData("4", "2", LegacyDioceseMessages.FileTargetSchoolsInvalid)]
        [InlineData("1", "", LegacyDioceseMessages.FileTargetAudienceRequired)]
        [InlineData("1", "3", LegacyDioceseMessages.FileTargetAudienceInvalid)]
        public void TargetRules_Apply(string schools, string audience, string message)
        {
            var input = ValidAdd();
            input.TargetSchools = schools;
            input.TargetAudience = audience;

            Assert.Equal([message], Messages(input));
        }

        [Theory]
        [InlineData("1")]
        [InlineData("2")]
        [InlineData("3")]
        public void EveryOfferedTargetSchools_IsAllowed(string schools)
        {
            var input = ValidAdd();
            input.TargetSchools = schools;

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void IsAvailableNotAFlag_IsRefused()
        {
            var input = ValidAdd();
            input.IsAvailable = "yes";

            Assert.Equal([LegacyDioceseMessages.FileIsAvailableInvalid], Messages(input));
        }
    }
}
