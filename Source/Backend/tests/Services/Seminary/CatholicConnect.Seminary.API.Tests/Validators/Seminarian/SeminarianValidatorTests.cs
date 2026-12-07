namespace CatholicConnect.Seminary.API.Tests.Validators.Seminarian
{
    /// <summary>
    /// Tests for the Seminarians validators: the list filters, and each rule of Change Status (reason, expected return, transition destination or reason, summary) with a valid change passing.
    /// </summary>
    public class SeminarianValidatorTests
    {
        private static readonly DateTime _day = new(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc);

        private static IEnumerable<string> Messages<T>(AbstractValidator<T> validator, T input)
        {
            return validator.Validate(input).Errors.Select(error => error.ErrorMessage);
        }

        [Fact]
        public void Query_StatusAndStageOutOfRange_AreRefused()
        {
            var messages = Messages(new SeminarianQueryDTOValidator(), new SeminarianQueryDTO { Status = 8, StageId = 6 }).ToList();

            Assert.Contains(SeminaryMessages.StatusInvalid, messages);
            Assert.Contains(SeminaryMessages.StageInvalid, messages);
        }

        [Fact]
        public void Leave_ValidChange_Passes()
        {
            var input = new ChangeStatusDTO { Id = 4, ChangeType = 1, EffectiveDate = _day, ExpectedReturnDate = _day.AddMonths(3), ReasonId = 2, Summary = "Family need." };

            Assert.Empty(Messages(new ChangeStatusDTOValidator(), input));
        }

        [Fact]
        public void Leave_NoReasonOrReturn_IsRefused()
        {
            var messages = Messages(new ChangeStatusDTOValidator(), new ChangeStatusDTO { Id = 4, ChangeType = 1, EffectiveDate = _day, Summary = "Leave." }).ToList();

            Assert.Contains(SeminaryMessages.StatusReasonRequired, messages);
            Assert.Contains(SeminaryMessages.ExpectedReturnRequired, messages);
        }

        [Fact]
        public void Leave_ReturnBeforeStart_IsRefused()
        {
            var input = new ChangeStatusDTO { Id = 4, ChangeType = 1, EffectiveDate = _day, ExpectedReturnDate = _day.AddDays(-1), ReasonId = 2, Summary = "Leave." };

            Assert.Contains(SeminaryMessages.StatusDateInvalid, Messages(new ChangeStatusDTOValidator(), input));
        }

        [Fact]
        public void Readmission_NeedsNoReason()
        {
            Assert.Empty(Messages(new ChangeStatusDTOValidator(), new ChangeStatusDTO { Id = 4, ChangeType = 5, EffectiveDate = _day, Summary = "Readmitted." }));
        }

        [Fact]
        public void Transition_NoDestination_IsRefused()
        {
            Assert.Contains(SeminaryMessages.TransitionDestinationRequired, Messages(new ChangeStatusDTOValidator(), new ChangeStatusDTO { Id = 4, ChangeType = 6, EffectiveDate = _day, Summary = "Done." }));
        }

        [Fact]
        public void Transition_NotContinuingWithoutReason_IsRefused()
        {
            var input = new ChangeStatusDTO { Id = 4, ChangeType = 6, EffectiveDate = _day, Summary = "Done.", NotContinuing = true };

            Assert.Contains(SeminaryMessages.NotContinuedReasonRequired, Messages(new ChangeStatusDTOValidator(), input));
        }

        [Fact]
        public void Transition_ToAnotherSeminary_Passes()
        {
            var input = new ChangeStatusDTO { Id = 4, ChangeType = 6, EffectiveDate = _day, Summary = "Completed.", ToSeminaryName = "St. Joseph College Seminary", NewPath = 2, IsCompleted = true };

            Assert.Empty(Messages(new ChangeStatusDTOValidator(), input));
        }

        [Fact]
        public void Change_NoSummaryOrBadType_IsRefused()
        {
            var messages = Messages(new ChangeStatusDTOValidator(), new ChangeStatusDTO { Id = 4, ChangeType = 9, EffectiveDate = _day }).ToList();

            Assert.Contains(SeminaryMessages.SummaryRequired, messages);
            Assert.Contains(SeminaryMessages.ChangeTypeInvalid, messages);
        }
    }
}
