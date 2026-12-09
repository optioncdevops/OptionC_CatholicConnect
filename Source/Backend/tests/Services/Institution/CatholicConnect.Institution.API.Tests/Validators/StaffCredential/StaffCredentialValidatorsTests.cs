namespace CatholicConnect.Institution.API.Tests.Validators.StaffCredential
{
    /// <summary>
    /// Tests for <see cref="StaffCredentialDTOValidator"/>, <see cref="StaffCredentialUpdateDTOValidator"/> and <see cref="StaffCredentialQueryDTOValidator"/>: a valid
    /// credential passes, each failing rule (kind, type, lengths, hours, dates, copy, sort) answers its message.
    /// </summary>
    public class StaffCredentialValidatorsTests
    {
        private readonly StaffCredentialDTOValidator _add = new();

        private static StaffCredentialDTO Valid()
        {
            return new StaffCredentialDTO { StaffId = 12, CredentialKind = (byte)CredentialKind.Catechist, CredentialTypeId = 6, Level = "Basic", Hours = 24.5m, IssuedOn = new DateTime(2024, 5, 1), ExpiresOn = new DateTime(2029, 5, 1) };
        }

        [Fact]
        public void Add_Valid_IsValid()
        {
            Assert.True(_add.Validate(Valid()).IsValid);
        }

        [Fact]
        public void Add_UnknownKindOrNoType_IsRefused()
        {
            var input = Valid();
            input.CredentialKind = 7;
            input.CredentialTypeId = 0;

            var errors = _add.Validate(input).Errors;

            Assert.Contains(errors, error => error.ErrorMessage == StaffTrackingMessages.CredentialKindInvalid);
            Assert.Contains(errors, error => error.ErrorMessage == StaffTrackingMessages.CredentialTypeRequired);
        }

        [Fact]
        public void Add_HoursOutOfRange_IsRefused()
        {
            var input = Valid();
            input.Hours = -1m;

            Assert.Contains(_add.Validate(input).Errors, error => error.ErrorMessage == StaffTrackingMessages.HoursInvalid);
        }

        [Fact]
        public void Add_FutureIssueAndExpiryBeforeIssue_AreRefused()
        {
            var future = Valid();
            future.IssuedOn = DateTime.UtcNow.Date.AddDays(3);
            future.ExpiresOn = DateTime.UtcNow.Date.AddYears(1);
            var backwards = Valid();
            backwards.ExpiresOn = new DateTime(2024, 1, 1);

            Assert.Contains(_add.Validate(future).Errors, error => error.ErrorMessage == StaffTrackingMessages.IssuedOnFuture);
            Assert.Contains(_add.Validate(backwards).Errors, error => error.ErrorMessage == StaffTrackingMessages.ExpiresBeforeIssued);
        }

        [Fact]
        public void Add_TooLongTexts_AreRefused()
        {
            var input = Valid();
            input.Number = new string('1', StaffTrackingLimits.NumberMaxLength + 1);
            input.IssuedBy = new string('a', StaffTrackingLimits.IssuedByMaxLength + 1);
            input.Level = new string('a', StaffTrackingLimits.LevelMaxLength + 1);

            var errors = _add.Validate(input).Errors;

            Assert.Contains(errors, error => error.ErrorMessage == StaffTrackingMessages.NumberTooLong);
            Assert.Contains(errors, error => error.ErrorMessage == StaffTrackingMessages.IssuedByTooLong);
            Assert.Contains(errors, error => error.ErrorMessage == StaffTrackingMessages.LevelTooLong);
        }

        [Fact]
        public void Add_CopyOfAnotherKind_IsRefused()
        {
            var input = Valid();
            input.File = TestFiles.File("licence.docx", "not a pdf"u8.ToArray());

            Assert.Contains(_add.Validate(input).Errors, error => error.ErrorMessage == InstitutionDocumentMessages.FileInvalidType);
        }

        [Fact]
        public void Update_NoId_IsRefused()
        {
            Assert.Contains(new StaffCredentialUpdateDTOValidator().Validate(new StaffCredentialUpdateDTO { CredentialTypeId = 1 }).Errors, error => error.ErrorMessage == StaffTrackingMessages.RecordRequired);
        }

        [Theory]
        [InlineData(StaffTrackingLimits.SortByType, true)]
        [InlineData(StaffTrackingLimits.SortByExpiresOn, true)]
        [InlineData("Password", false)]
        public void Query_SortWhitelist(string sortBy, bool valid)
        {
            Assert.Equal(valid, new StaffCredentialQueryDTOValidator().Validate(new StaffCredentialQueryDTO { StaffId = 12, SortBy = sortBy }).IsValid);
        }

        [Fact]
        public void Query_NoStaffRow_IsRefused()
        {
            Assert.Contains(new StaffCredentialQueryDTOValidator().Validate(new StaffCredentialQueryDTO()).Errors, error => error.ErrorMessage == StaffTrackingMessages.StaffRequired);
        }
    }
}
