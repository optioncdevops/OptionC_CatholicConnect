namespace CatholicConnect.Institution.API.Tests.Validators.StaffExit
{
    /// <summary>
    /// Tests for <see cref="StaffExitDTOValidator"/> and <see cref="StaffExitUpdateDTOValidator"/>: a valid exit passes, each failing rule (staff row, date required and not
    /// in the future, reason, note length, exit id) answers its message.
    /// </summary>
    public class StaffExitValidatorsTests
    {
        private readonly StaffExitDTOValidator _add = new();

        private static StaffExitDTO Valid()
        {
            return new StaffExitDTO { StaffId = 12, ExitOn = new DateTime(2026, 6, 30), ExitReasonId = 1, EligibleToRehire = true, Note = "Moved away." };
        }

        [Fact]
        public void Add_Valid_IsValid()
        {
            Assert.True(_add.Validate(Valid()).IsValid);
        }

        [Fact]
        public void Add_Today_IsValid()
        {
            var input = Valid();
            input.ExitOn = DateTime.UtcNow.Date;

            Assert.True(_add.Validate(input).IsValid);
        }

        [Fact]
        public void Add_Empty_AnswersEveryMessage()
        {
            var errors = _add.Validate(new StaffExitDTO()).Errors;

            Assert.Contains(errors, error => error.ErrorMessage == StaffTrackingMessages.StaffRequired);
            Assert.Contains(errors, error => error.ErrorMessage == StaffTrackingMessages.ExitOnRequired);
            Assert.Contains(errors, error => error.ErrorMessage == StaffTrackingMessages.ExitReasonRequired);
        }

        [Fact]
        public void Add_FutureDate_IsRefused()
        {
            var input = Valid();
            input.ExitOn = DateTime.UtcNow.Date.AddDays(1);

            Assert.Contains(_add.Validate(input).Errors, error => error.ErrorMessage == StaffTrackingMessages.ExitOnFuture);
        }

        [Fact]
        public void Add_TooLongNote_IsRefused()
        {
            var input = Valid();
            input.Note = new string('a', StaffTrackingLimits.NotesMaxLength + 1);

            Assert.Contains(_add.Validate(input).Errors, error => error.ErrorMessage == StaffTrackingMessages.NoteTooLong);
        }

        [Fact]
        public void Update_NoIdOrReason_IsRefused()
        {
            var errors = new StaffExitUpdateDTOValidator().Validate(new StaffExitUpdateDTO()).Errors;

            Assert.Contains(errors, error => error.ErrorMessage == StaffTrackingMessages.RecordRequired);
            Assert.Contains(errors, error => error.ErrorMessage == StaffTrackingMessages.ExitReasonRequired);
        }

        [Fact]
        public void Update_Valid_IsValid()
        {
            Assert.True(new StaffExitUpdateDTOValidator().Validate(new StaffExitUpdateDTO { Id = 4, ExitReasonId = 2 }).IsValid);
        }
    }
}
