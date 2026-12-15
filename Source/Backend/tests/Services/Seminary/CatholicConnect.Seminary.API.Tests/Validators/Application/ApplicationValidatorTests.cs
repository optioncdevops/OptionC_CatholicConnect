namespace CatholicConnect.Seminary.API.Tests.Validators.Application
{
    /// <summary>
    /// Tests for the Admissions validators: a valid form passes and each failing rule answers its message (identity and age, sponsor, path, start year, later stage reason, guardian under 18,
    /// education rows, list filter, checklist status and waiver note, upload, Accept and Return).
    /// </summary>
    public class ApplicationValidatorTests
    {
        private static DateTime YearsAgo(int years)
        {
            return DateTime.UtcNow.Date.AddYears(-years).AddDays(-1);
        }

        private static ApplicationDTO Application()
        {
            return new ApplicationDTO
            {
                FirstName = "John",
                LastName = "Paul",
                DateOfBirth = YearsAgo(22),
                Email = "john@example.org",
                CountryId = 1,
                StateId = 36,
                ZipCode = "44101",
                SponsorType = 1,
                SponsorId = 4,
                Path = 2,
                StartYear = "2027-2028",
                Education = [new EducationRowDTO { School = "St. Ignatius", Program = "BA", Years = "2020-2024" }],
            };
        }

        private static IEnumerable<string> Messages<T>(AbstractValidator<T> validator, T input)
        {
            return validator.Validate(input).Errors.Select(error => error.ErrorMessage);
        }

        [Fact]
        public void Application_ValidForm_Passes()
        {
            Assert.Empty(Messages(new ApplicationDTOValidator(), Application()));
        }

        [Fact]
        public void Application_NotACitizenWithoutCountryOfOrigin_IsRefused()
        {
            var input = Application();
            input.IsUsCitizen = false;

            Assert.Contains(SeminaryMessages.OriginCountryRequired, Messages(new ApplicationDTOValidator(), input));
        }

        [Fact]
        public void Application_FamilyAndParishDetails_Pass()
        {
            var input = Application();
            input.IsUsCitizen = false;
            input.OriginCountryId = 5;
            input.Ethnicity = "Hispanic";
            input.ParishCity = "Atlanta";
            input.ParishPastor = "Fr. Joe";
            input.ParishPhone = "4045550100";
            input.FatherName = "Mark Paul";
            input.FatherEmail = "mark@example.org";
            input.MotherName = "Anne Paul";
            input.MotherPhone = "4045550101";

            Assert.Empty(Messages(new ApplicationDTOValidator(), input));
        }

        [Fact]
        public void Application_InvalidParentEmail_IsRefused()
        {
            var input = Application();
            input.MotherEmail = "not-an-email";

            Assert.Contains(SeminaryMessages.EmailInvalid, Messages(new ApplicationDTOValidator(), input));
        }

        [Fact]
        public void ApplicationUpdate_WithoutId_IsRefused()
        {
            var input = new ApplicationUpdateDTO { FirstName = "John", LastName = "Paul", DateOfBirth = YearsAgo(22), CountryId = 1, StateId = 36, ZipCode = "44101", SponsorType = 1, SponsorId = 4, Path = 2, StartYear = "2027-2028" };

            Assert.Equal([SeminaryMessages.ApplicationRequired], Messages(new ApplicationUpdateDTOValidator(), input));
            input.Id = 8;
            Assert.Empty(Messages(new ApplicationUpdateDTOValidator(), input));
        }

        [Fact]
        public void Application_YoungerThan12_IsRefused()
        {
            var input = Application();
            input.DateOfBirth = YearsAgo(10);

            Assert.Contains(SeminaryMessages.ApplicantTooYoung, Messages(new ApplicationDTOValidator(), input));
        }

        [Fact]
        public void Application_Under18WithoutGuardian_IsRefused()
        {
            var input = Application();
            input.DateOfBirth = YearsAgo(16);
            input.Path = 1;

            Assert.Contains(SeminaryMessages.GuardianRequired, Messages(new ApplicationDTOValidator(), input));
        }

        [Fact]
        public void Application_Under18WithGuardianAndPhone_Passes()
        {
            var input = Application();
            input.DateOfBirth = YearsAgo(16);
            input.Path = 1;
            input.GuardianName = "Mary Paul";
            input.GuardianPhone = "+1 216 555 0100";

            Assert.Empty(Messages(new ApplicationDTOValidator(), input));
        }

        [Fact]
        public void Application_LaterStageWithoutReason_IsRefused()
        {
            var input = Application();
            input.StageId = 2;

            Assert.Contains(SeminaryMessages.StartStageReasonRequired, Messages(new ApplicationDTOValidator(), input));
        }

        [Theory]
        [InlineData(0, 4, 2, "2027-2028", SeminaryMessages.SponsorRequired)]
        [InlineData(1, 0, 2, "2027-2028", SeminaryMessages.SponsorRequired)]
        [InlineData(1, 4, 4, "2027-2028", SeminaryMessages.PathRequired)]
        [InlineData(1, 4, 2, "2027", SeminaryMessages.StartYearInvalid)]
        public void Application_BadChoice_IsRefused(byte sponsorType, int sponsorId, byte path, string startYear, string message)
        {
            var input = Application();
            input.SponsorType = sponsorType;
            input.SponsorId = sponsorId;
            input.Path = path;
            input.StartYear = startYear;

            Assert.Contains(message, Messages(new ApplicationDTOValidator(), input));
        }

        [Theory]
        [InlineData(0, 36, "44101", SeminaryMessages.CountryRequired)]
        [InlineData(1, 0, "44101", SeminaryMessages.StateRequired)]
        [InlineData(1, 36, " ", SeminaryMessages.ZipCodeRequired)]
        [InlineData(1, 36, "4410", SeminaryMessages.ZipInvalidUnitedStates)]
        public void Application_BadAddress_IsRefused(int countryId, int stateId, string zipCode, string message)
        {
            var input = Application();
            input.CountryId = countryId;
            input.StateId = stateId;
            input.ZipCode = zipCode;

            Assert.Contains(message, Messages(new ApplicationDTOValidator(), input));
        }

        [Theory]
        [InlineData(1, "44101-2345")]
        [InlineData(2, "M5V 2T6")]
        public void Application_ZipOfTheCountry_Passes(int countryId, string zipCode)
        {
            var input = Application();
            input.CountryId = countryId;
            input.ZipCode = zipCode;

            Assert.Empty(Messages(new ApplicationDTOValidator(), input));
        }

        [Fact]
        public void Application_EducationRowWithoutSchool_IsRefused()
        {
            var input = Application();
            input.Education = [new EducationRowDTO { Program = "BA" }];

            Assert.Contains(SeminaryMessages.EducationInvalid, Messages(new ApplicationDTOValidator(), input));
        }

        [Fact]
        public void Duplicate_NoDateOfBirth_IsRefused()
        {
            Assert.Contains(SeminaryMessages.DateOfBirthRequired, Messages(new DuplicateQueryDTOValidator(), new DuplicateQueryDTO { FirstName = "John", LastName = "Paul" }));
        }

        [Fact]
        public void Query_StatusOutOfRange_IsRefused()
        {
            Assert.Contains(SeminaryMessages.StatusInvalid, Messages(new ApplicationQueryDTOValidator(), new ApplicationQueryDTO { Status = 6 }));
        }

        [Fact]
        public void Query_PageSizeTooLarge_IsRefused()
        {
            Assert.NotEmpty(Messages(new ApplicationQueryDTOValidator(), new ApplicationQueryDTO { PageSize = 1000 }));
        }

        [Fact]
        public void ChecklistItem_WaivedWithoutNote_IsRefused()
        {
            Assert.Contains(SeminaryMessages.WaiverNoteRequired, Messages(new ChecklistItemDTOValidator(), new ChecklistItemDTO { ItemId = 4, Status = 3 }));
        }

        [Fact]
        public void ChecklistItem_StatusOutOfRange_IsRefused()
        {
            Assert.Contains(SeminaryMessages.ChecklistStatusInvalid, Messages(new ChecklistItemDTOValidator(), new ChecklistItemDTO { ItemId = 4, Status = 4 }));
        }

        [Fact]
        public void Document_NoFile_IsRefused()
        {
            Assert.Contains(SeminaryMessages.FileRequired, Messages(new ApplicationDocumentDTOValidator(), new ApplicationDocumentDTO { ItemId = 4 }));
        }

        [Fact]
        public void Document_TooLarge_IsRefused()
        {
            var file = new FormFile(new MemoryStream([0x25]), 0, AdmissionLimits.FileMaxBytes + 1, "file", "big.pdf");

            Assert.Contains(SeminaryMessages.FileTooLarge, Messages(new ApplicationDocumentDTOValidator(), new ApplicationDocumentDTO { ItemId = 4, File = file }));
        }

        [Fact]
        public void Accept_NoStartDateAndBadStage_IsRefused()
        {
            var messages = Messages(new AcceptApplicationDTOValidator(), new AcceptApplicationDTO { Id = 5, StageId = 9 }).ToList();

            Assert.Contains(SeminaryMessages.StartDateRequired, messages);
            Assert.Contains(SeminaryMessages.StageInvalid, messages);
        }

        [Fact]
        public void Return_NoReason_IsRefused()
        {
            Assert.Contains(SeminaryMessages.ReasonRequired, Messages(new ReturnApplicationDTOValidator(), new ReturnApplicationDTO { Id = 5, Reason = " " }));
        }
    }
}
