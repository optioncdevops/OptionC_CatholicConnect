namespace CatholicConnect.Parish.API.Tests.Validators.SacramentRequest
{
    /// <summary>
    /// Tests for the register request validators: a valid request, approval, rejection and query pass, and each failing rule gives its catalog message (the entry,
    /// certificate or correction, the reason required and within the column size, the note within the column size, the reason of a rejection required, the register
    /// and status ranges).
    /// </summary>
    public class SacramentRequestValidatorTests
    {
        private static SacramentRequestDTO Request()
        {
            return new SacramentRequestDTO { EntryId = 3, RequestFor = (byte)SacramentRequestFor.Correction, Reason = "The godmother's name is misspelled." };
        }

        private static string[] Messages(SacramentRequestDTO input)
        {
            return [.. new SacramentRequestDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Request_Valid_IsValid()
        {
            Assert.Empty(Messages(Request()));
        }

        [Fact]
        public void Request_Certificate_GivesTheRetiredMessage()
        {
            var input = Request();
            input.RequestFor = (byte)SacramentRequestFor.Certificate;

            Assert.Equal([ParishMessages.SacramentRequestCertificateRetired], Messages(input));
        }

        [Fact]
        public void Request_NoEntry_GivesTheCatalogMessage()
        {
            var input = Request();
            input.EntryId = 0;

            Assert.Equal([ParishMessages.SacramentRequestEntryInvalid], Messages(input));
        }

        [Theory]
        [InlineData((byte)0)]
        [InlineData((byte)3)]
        public void Request_RequestForOutOfRange_GivesTheCatalogMessage(byte requestFor)
        {
            var input = Request();
            input.RequestFor = requestFor;

            Assert.Equal([ParishMessages.RequestForInvalid], Messages(input));
        }

        [Fact]
        public void Request_NoReason_GivesTheCatalogMessage()
        {
            var input = Request();
            input.Reason = string.Empty;

            Assert.Equal([ParishMessages.RequestReasonRequired], Messages(input));
        }

        [Fact]
        public void Request_ReasonAtTheColumnSize_IsValid()
        {
            var input = Request();
            input.Reason = new string('a', SacramentRequestLimits.TextMaxLength);

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void Request_ReasonAboveTheColumnSize_GivesTheCatalogMessage()
        {
            var input = Request();
            input.Reason = new string('a', SacramentRequestLimits.TextMaxLength + 1);

            Assert.Equal([ParishMessages.RequestReasonTooLong], Messages(input));
        }

        [Fact]
        public void Decision_WithoutANote_IsValid()
        {
            Assert.True(new SacramentRequestDecisionDTOValidator().Validate(new SacramentRequestDecisionDTO { Id = 2 }).IsValid);
        }

        [Fact]
        public void Decision_NoRequest_GivesTheCatalogMessage()
        {
            var errors = new SacramentRequestDecisionDTOValidator().Validate(new SacramentRequestDecisionDTO { Id = 0 }).Errors;

            Assert.Equal(ParishMessages.SacramentRequestInvalid, Assert.Single(errors).ErrorMessage);
        }

        [Fact]
        public void Decision_NoteAboveTheColumnSize_GivesTheCatalogMessage()
        {
            var errors = new SacramentRequestDecisionDTOValidator().Validate(new SacramentRequestDecisionDTO { Id = 2, Note = new string('a', SacramentRequestLimits.TextMaxLength + 1) }).Errors;

            Assert.Equal(ParishMessages.DecisionNoteTooLong, Assert.Single(errors).ErrorMessage);
        }

        [Fact]
        public void Reject_WithAReason_IsValid()
        {
            Assert.True(new SacramentRequestRejectDTOValidator().Validate(new SacramentRequestRejectDTO { Id = 2, Note = "Not of this parish." }).IsValid);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public void Reject_NoReason_GivesTheCatalogMessage(string? note)
        {
            var errors = new SacramentRequestRejectDTOValidator().Validate(new SacramentRequestRejectDTO { Id = 2, Note = note }).Errors;

            Assert.Equal(ParishMessages.RejectionReasonRequired, Assert.Single(errors).ErrorMessage);
        }

        [Fact]
        public void Reject_NoRequest_GivesTheCatalogMessage()
        {
            var errors = new SacramentRequestRejectDTOValidator().Validate(new SacramentRequestRejectDTO { Id = 0, Note = "Reason." }).Errors;

            Assert.Equal(ParishMessages.SacramentRequestInvalid, Assert.Single(errors).ErrorMessage);
        }

        [Fact]
        public void Query_NoFilter_IsValid()
        {
            Assert.True(new SacramentRequestQueryDTOValidator().Validate(new SacramentRequestQueryDTO()).IsValid);
        }

        [Theory]
        [InlineData((byte)1, (byte)1)]
        [InlineData((byte)5, (byte)3)]
        public void Query_FiltersInRange_IsValid(byte kind, byte status)
        {
            Assert.True(new SacramentRequestQueryDTOValidator().Validate(new SacramentRequestQueryDTO { Kind = kind, Status = status }).IsValid);
        }

        [Theory]
        [InlineData((byte)0)]
        [InlineData((byte)6)]
        public void Query_KindOutOfRange_GivesTheCatalogMessage(byte kind)
        {
            var errors = new SacramentRequestQueryDTOValidator().Validate(new SacramentRequestQueryDTO { Kind = kind }).Errors;

            Assert.Equal(ParishMessages.RequestKindInvalid, Assert.Single(errors).ErrorMessage);
        }

        [Theory]
        [InlineData((byte)0)]
        [InlineData((byte)4)]
        public void Query_StatusOutOfRange_GivesTheCatalogMessage(byte status)
        {
            var errors = new SacramentRequestQueryDTOValidator().Validate(new SacramentRequestQueryDTO { Status = status }).Errors;

            Assert.Equal(ParishMessages.RequestStatusInvalid, Assert.Single(errors).ErrorMessage);
        }
    }
}
