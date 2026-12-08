namespace CatholicConnect.Institution.API.Tests.Validators.SafeEnvironment
{
    /// <summary>
    /// Tests for <see cref="SafeEnvironmentDTOValidator"/>, <see cref="SafeEnvironmentUpdateDTOValidator"/> and <see cref="StaffTrackingFileValidator"/>: a valid record passes,
    /// each failing rule (staff row, result, dates, lengths, copy size and kind) answers its message, and the copy is optional.
    /// </summary>
    public class SafeEnvironmentValidatorsTests
    {
        private readonly SafeEnvironmentDTOValidator _add = new();
        private readonly SafeEnvironmentUpdateDTOValidator _update = new();

        private static SafeEnvironmentDTO Valid(IFormFile? file = null)
        {
            return new SafeEnvironmentDTO { StaffId = 12, BackgroundCheckOn = new DateTime(2025, 1, 10), BackgroundCheckResult = 1, TrainingProgram = "VIRTUS", TrainingCompletedOn = new DateTime(2025, 2, 1), RenewalDueOn = new DateTime(2027, 2, 1), File = file };
        }

        [Fact]
        public void Add_ValidWithoutCopy_IsValid()
        {
            Assert.True(_add.Validate(Valid()).IsValid);
        }

        [Fact]
        public void Add_ValidWithPdfCopy_IsValid()
        {
            Assert.True(_add.Validate(Valid(TestFiles.File("clearance.pdf", TestFiles.Pdf))).IsValid);
        }

        [Fact]
        public void Add_NoStaffRow_IsRefused()
        {
            var input = Valid();
            input.StaffId = 0;

            Assert.Contains(_add.Validate(input).Errors, error => error.ErrorMessage == StaffTrackingMessages.StaffRequired);
        }

        [Fact]
        public void Add_UnknownResult_IsRefused()
        {
            var input = Valid();
            input.BackgroundCheckResult = 9;

            Assert.Contains(_add.Validate(input).Errors, error => error.ErrorMessage == StaffTrackingMessages.BackgroundCheckResultInvalid);
        }

        [Fact]
        public void Add_FutureDates_AreRefused()
        {
            var input = Valid();
            input.BackgroundCheckOn = DateTime.UtcNow.Date.AddDays(2);
            input.TrainingCompletedOn = DateTime.UtcNow.Date.AddDays(2);
            input.RenewalDueOn = DateTime.UtcNow.Date.AddYears(2);

            var errors = _add.Validate(input).Errors;

            Assert.Contains(errors, error => error.ErrorMessage == StaffTrackingMessages.BackgroundCheckOnFuture);
            Assert.Contains(errors, error => error.ErrorMessage == StaffTrackingMessages.TrainingCompletedOnFuture);
        }

        [Fact]
        public void Add_RenewalBeforeTraining_IsRefused()
        {
            var input = Valid();
            input.RenewalDueOn = new DateTime(2025, 1, 1);

            Assert.Contains(_add.Validate(input).Errors, error => error.ErrorMessage == StaffTrackingMessages.RenewalBeforeTraining);
        }

        [Fact]
        public void Add_TooLongTexts_AreRefused()
        {
            var input = Valid();
            input.TrainingProgram = new string('a', StaffTrackingLimits.TrainingProgramMaxLength + 1);
            input.Notes = new string('a', StaffTrackingLimits.NotesMaxLength + 1);

            var errors = _add.Validate(input).Errors;

            Assert.Contains(errors, error => error.ErrorMessage == StaffTrackingMessages.TrainingProgramTooLong);
            Assert.Contains(errors, error => error.ErrorMessage == StaffTrackingMessages.NotesTooLong);
        }

        [Fact]
        public void Add_CopyOver5Mb_IsRefused()
        {
            Assert.Contains(_add.Validate(Valid(TestFiles.Sized("big.png", StaffTrackingLimits.CopyMaxBytes + 1))).Errors, error => error.ErrorMessage == InstitutionDocumentMessages.FileTooLarge);
        }

        [Theory]
        [InlineData("notes.txt")]
        [InlineData("fake.pdf")]
        public void Add_CopyOfAnotherKind_IsRefused(string name)
        {
            Assert.Contains(_add.Validate(Valid(TestFiles.File(name, "plain text"u8.ToArray()))).Errors, error => error.ErrorMessage == InstitutionDocumentMessages.FileInvalidType);
        }

        [Fact]
        public void Update_NoId_IsRefused()
        {
            Assert.Contains(_update.Validate(new SafeEnvironmentUpdateDTO { Id = 0 }).Errors, error => error.ErrorMessage == StaffTrackingMessages.RecordRequired);
        }

        [Fact]
        public void Update_ValidWithRemoveFile_IsValid()
        {
            Assert.True(_update.Validate(new SafeEnvironmentUpdateDTO { Id = 4, BackgroundCheckResult = 2, RemoveFile = true }).IsValid);
        }
    }
}
