namespace CatholicConnect.Parish.API.Tests.Validators.FamilyTransfer
{
    /// <summary>
    /// Tests for the family transfer validators: a valid request, correction, query, decision and reason pass, and each failing rule gives its catalog message
    /// (the destination, the family, the reason, the proposed date, the remarks, the box, the status, the request, the note).
    /// </summary>
    public class FamilyTransferRequestValidatorTests
    {
        private static FamilyTransferRequestDTO Request()
        {
            return new FamilyTransferRequestDTO { FamilyId = 3, ToParishId = 9, Reason = "Moving for work.", ProposedOn = DateTime.UtcNow.Date.AddDays(10) };
        }

        private static string[] Messages(FamilyTransferRequestDTO input)
        {
            return [.. new FamilyTransferRequestDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Request_Valid_IsValid()
        {
            Assert.Empty(Messages(Request()));
        }

        [Fact]
        public void Request_NoProposedDate_IsValid()
        {
            var input = Request();
            input.ProposedOn = null;

            Assert.Empty(Messages(input));
        }

        [Fact]
        public void Request_NoDestination_GivesTheCatalogMessage()
        {
            var input = Request();
            input.ToParishId = 0;

            Assert.Equal([ParishMessages.FamilyTransferDestinationRequired], Messages(input));
        }

        [Fact]
        public void Request_NoFamily_GivesTheCatalogMessage()
        {
            var input = Request();
            input.FamilyId = 0;

            Assert.Equal([ParishMessages.FamilyTransferFamilyRequired], Messages(input));
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void Request_NoReason_GivesTheCatalogMessage(string reason)
        {
            var input = Request();
            input.Reason = reason;

            Assert.Equal([ParishMessages.FamilyTransferReasonRequired], Messages(input));
        }

        [Fact]
        public void Request_ReasonTooLong_GivesTheCatalogMessage()
        {
            var input = Request();
            input.Reason = new string('r', FamilyTransferLimits.ReasonMaxLength + 1);

            Assert.Equal([ParishMessages.FamilyTransferReasonTooLong], Messages(input));
        }

        [Fact]
        public void Request_ProposedDateLastWeek_GivesTheCatalogMessage()
        {
            var input = Request();
            input.ProposedOn = DateTime.UtcNow.Date.AddDays(-7);

            Assert.Equal([ParishMessages.FamilyTransferProposedDatePast], Messages(input));
        }

        [Fact]
        public void Request_RemarksTooLong_GivesTheCatalogMessage()
        {
            var input = Request();
            input.Remarks = new string('m', FamilyTransferLimits.RemarksMaxLength + 1);

            Assert.Equal([ParishMessages.FamilyTransferRemarksTooLong], Messages(input));
        }

        [Fact]
        public void MyRequest_SharedRules_Apply()
        {
            var errors = new MyFamilyTransferRequestDTOValidator().Validate(new MyFamilyTransferRequestDTO { ToParishId = 0, Reason = "Moving." }).Errors;

            Assert.Equal([ParishMessages.FamilyTransferDestinationRequired], errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void Update_NoRequest_GivesTheCatalogMessage()
        {
            var errors = new FamilyTransferUpdateDTOValidator().Validate(new FamilyTransferUpdateDTO { Id = 0, ToParishId = 9, Reason = "Moving." }).Errors;

            Assert.Equal([ParishMessages.FamilyTransferInvalid], errors.Select(error => error.ErrorMessage));
        }

        [Theory]
        [InlineData(FamilyTransferBox.Outgoing, null)]
        [InlineData(FamilyTransferBox.Incoming, FamilyTransferState.Completed)]
        public void Query_Valid_IsValid(FamilyTransferBox box, FamilyTransferState? status)
        {
            Assert.Empty(new FamilyTransferQueryDTOValidator().Validate(new FamilyTransferQueryDTO { Box = box, Status = status }).Errors);
        }

        [Fact]
        public void Query_UnknownBoxAndStatus_GiveTheCatalogMessages()
        {
            var errors = new FamilyTransferQueryDTOValidator().Validate(new FamilyTransferQueryDTO { Box = (FamilyTransferBox)3, Status = (FamilyTransferState)9 }).Errors;

            Assert.Equal([ParishMessages.FamilyTransferBoxInvalid, ParishMessages.FamilyTransferStatusInvalid], errors.Select(error => error.ErrorMessage));
        }

        [Theory]
        [InlineData(1, true)]
        [InlineData(0, false)]
        public void Item_Id_IsChecked(int id, bool valid)
        {
            var errors = new FamilyTransferItemDTOValidator().Validate(new FamilyTransferItemDTO { Id = id }).Errors;

            Assert.Equal(valid ? [] : [ParishMessages.FamilyTransferInvalid], errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void Decision_NoteTooLong_GivesTheCatalogMessage()
        {
            var errors = new FamilyTransferDecisionDTOValidator().Validate(new FamilyTransferDecisionDTO { Id = 1, Note = new string('n', FamilyTransferLimits.NoteMaxLength + 1) }).Errors;

            Assert.Equal([ParishMessages.FamilyTransferNoteTooLong], errors.Select(error => error.ErrorMessage));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("  ")]
        public void Reason_NoNote_GivesTheCatalogMessage(string? note)
        {
            var errors = new FamilyTransferReasonDTOValidator().Validate(new FamilyTransferReasonDTO { Id = 1, Note = note }).Errors;

            Assert.Equal([ParishMessages.FamilyTransferNoteRequired], errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void Reason_Valid_IsValid()
        {
            Assert.Empty(new FamilyTransferReasonDTOValidator().Validate(new FamilyTransferReasonDTO { Id = 1, Note = "Fix the proposed date." }).Errors);
        }
    }
}
