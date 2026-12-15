namespace CatholicConnect.Parish.API.Tests.Validators.SacramentApplication
{
    /// <summary>
    /// Tests for the sacrament application validators: a valid application, approval, rejection and query pass, and each failing rule gives its catalog message (the
    /// member, the sacrament range, the preferred date not in the past and within five years, the notes and the note within the column size, the reason of a rejection
    /// required, the sacrament and status filters).
    /// </summary>
    public class SacramentApplicationValidatorTests
    {
        private static SacramentApplicationDTO Application()
        {
            return new SacramentApplicationDTO { MemberId = 3, Kind = (byte)SacramentApplicationKind.FirstHolyCommunion, PreferredDate = DateTime.UtcNow.Date.AddMonths(2), Notes = "After the catechism class." };
        }

        private static string[] Messages(SacramentApplicationDTO input)
        {
            return [.. new SacramentApplicationDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Application_Valid_IsValid()
        {
            Assert.Empty(Messages(Application()));
        }

        [Fact]
        public void Application_NoDateAndNoNotes_IsValid()
        {
            var input = Application();
            input.PreferredDate = null;
            input.Notes = null;

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void Application_Today_IsValid()
        {
            var input = Application();
            input.PreferredDate = DateTime.UtcNow.Date;

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void Application_NoMember_GivesTheCatalogMessage()
        {
            var input = Application();
            input.MemberId = 0;

            Assert.Equal([ParishMessages.SacramentApplicationMemberRequired], Messages(input));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(4)]
        public void Application_UnknownSacrament_GivesTheCatalogMessage(byte kind)
        {
            var input = Application();
            input.Kind = kind;

            Assert.Equal([ParishMessages.SacramentApplicationKindInvalid], Messages(input));
        }

        [Fact]
        public void Application_PastDate_GivesTheCatalogMessage()
        {
            var input = Application();
            input.PreferredDate = DateTime.UtcNow.Date.AddDays(-3);

            Assert.Equal([ParishMessages.SacramentApplicationDatePast], Messages(input));
        }

        [Fact]
        public void Application_DateTooFar_GivesTheCatalogMessage()
        {
            var input = Application();
            input.PreferredDate = DateTime.UtcNow.Date.AddYears(SacramentApplicationLimits.PreferredDateMaxYears).AddDays(2);

            Assert.Equal([ParishMessages.SacramentApplicationDateTooFar], Messages(input));
        }

        [Fact]
        public void Application_NotesTooLong_GivesTheCatalogMessage()
        {
            var input = Application();
            input.Notes = new string('a', SacramentApplicationLimits.TextMaxLength + 1);

            Assert.Equal([ParishMessages.SacramentApplicationNotesTooLong], Messages(input));
        }

        [Fact]
        public void Approval_ValidAndInvalid_GiveTheCatalogMessages()
        {
            var validator = new SacramentApplicationDecisionDTOValidator();

            Assert.True(validator.Validate(new SacramentApplicationDecisionDTO { Id = 2 }).IsValid);
            Assert.Equal([ParishMessages.SacramentApplicationInvalid], validator.Validate(new SacramentApplicationDecisionDTO { Id = 0 }).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([ParishMessages.DecisionNoteTooLong], validator.Validate(new SacramentApplicationDecisionDTO { Id = 2, Note = new string('a', SacramentApplicationLimits.TextMaxLength + 1) }).Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void Rejection_NeedsAReason()
        {
            var validator = new SacramentApplicationRejectDTOValidator();

            Assert.True(validator.Validate(new SacramentApplicationRejectDTO { Id = 2, Note = "Already recorded." }).IsValid);
            Assert.Equal([ParishMessages.RejectionReasonRequired], validator.Validate(new SacramentApplicationRejectDTO { Id = 2, Note = " " }).Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void Query_FiltersInRange_IsValidAndOutOfRangeGivesTheMessages()
        {
            var validator = new SacramentApplicationQueryDTOValidator();

            Assert.True(validator.Validate(new SacramentApplicationQueryDTO { Kind = 3, Status = 3 }).IsValid);
            Assert.True(validator.Validate(new SacramentApplicationQueryDTO()).IsValid);
            Assert.Equal([ParishMessages.SacramentApplicationKindInvalid], validator.Validate(new SacramentApplicationQueryDTO { Kind = 4 }).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([ParishMessages.RequestStatusInvalid], validator.Validate(new SacramentApplicationQueryDTO { Status = 0 }).Errors.Select(error => error.ErrorMessage));
        }
    }
}
