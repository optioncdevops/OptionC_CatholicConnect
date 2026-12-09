namespace CatholicConnect.Parish.API.Tests.Validators.CertificateRequest
{
    /// <summary>
    /// Tests for the certificate request validators: a valid request, query, approval, rejection and item pass, and each failing rule gives its catalog message
    /// (the purpose, the remarks, the certificates, the kind and entry, duplicates, the status, the item, the note and the reason).
    /// </summary>
    public class CertificateRequestValidatorTests
    {
        private static CertificateRequestDTO Request()
        {
            return new CertificateRequestDTO
            {
                Purpose = "School admission.",
                Items = [new CertificateRequestItemDTO { Kind = CertificateKind.Baptism, EntryId = 3 }, new CertificateRequestItemDTO { Kind = CertificateKind.Confirmation, EntryId = 4 }]
            };
        }

        private static string[] Messages(CertificateRequestDTO input)
        {
            return [.. new CertificateRequestDTOValidator().Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Request_Valid_IsValid()
        {
            Assert.Empty(Messages(Request()));
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void Request_NoPurpose_GivesTheCatalogMessage(string purpose)
        {
            var input = Request();
            input.Purpose = purpose;

            Assert.Equal([ParishMessages.CertificatePurposeRequired], Messages(input));
        }

        [Fact]
        public void Request_PurposeTooLong_GivesTheCatalogMessage()
        {
            var input = Request();
            input.Purpose = new string('p', CertificateRequestLimits.PurposeMaxLength + 1);

            Assert.Equal([ParishMessages.CertificatePurposeTooLong], Messages(input));
        }

        [Fact]
        public void Request_RemarksTooLong_GivesTheCatalogMessage()
        {
            var input = Request();
            input.Remarks = new string('r', CertificateRequestLimits.RemarksMaxLength + 1);

            Assert.Equal([ParishMessages.CertificateRemarksTooLong], Messages(input));
        }

        [Fact]
        public void Request_NoItems_GivesTheCatalogMessage()
        {
            var input = Request();
            input.Items = [];

            Assert.Equal([ParishMessages.CertificateItemsRequired], Messages(input));
        }

        [Fact]
        public void Request_TooManyItems_GivesTheCatalogMessage()
        {
            var input = Request();
            input.Items = [.. Enumerable.Range(1, CertificateRequestLimits.MaxItems + 1).Select(id => new CertificateRequestItemDTO { Kind = CertificateKind.Baptism, EntryId = id })];

            Assert.Equal([ParishMessages.CertificateTooManyItems], Messages(input));
        }

        [Fact]
        public void Request_SameEntryTwice_GivesTheCatalogMessage()
        {
            var input = Request();
            input.Items = [new CertificateRequestItemDTO { Kind = CertificateKind.Baptism, EntryId = 3 }, new CertificateRequestItemDTO { Kind = CertificateKind.Baptism, EntryId = 3 }];

            Assert.Equal([ParishMessages.CertificateItemInvalid], Messages(input));
        }

        [Fact]
        public void Request_UnknownKind_GivesTheCatalogMessage()
        {
            var input = Request();
            input.Items = [new CertificateRequestItemDTO { Kind = (CertificateKind)5, EntryId = 3 }];

            Assert.Equal([ParishMessages.CertificateItemInvalid], Messages(input));
        }

        [Fact]
        public void Request_NoEntry_GivesTheCatalogMessage()
        {
            var input = Request();
            input.Items = [new CertificateRequestItemDTO { Kind = CertificateKind.Matrimony, EntryId = 0 }];

            Assert.Equal([ParishMessages.CertificateItemInvalid], Messages(input));
        }

        [Theory]
        [InlineData(null)]
        [InlineData(CertificateItemState.Viewed)]
        public void Query_Valid_IsValid(CertificateItemState? status)
        {
            var errors = new CertificateRequestQueryDTOValidator().Validate(new CertificateRequestQueryDTO { Status = status }).Errors;

            Assert.Empty(errors);
        }

        [Fact]
        public void Query_UnknownStatus_GivesTheCatalogMessage()
        {
            var errors = new CertificateRequestQueryDTOValidator().Validate(new CertificateRequestQueryDTO { Status = (CertificateItemState)9 }).Errors;

            Assert.Equal([ParishMessages.CertificateStatusInvalid], errors.Select(error => error.ErrorMessage));
        }

        [Theory]
        [InlineData(1, true)]
        [InlineData(0, false)]
        public void Item_Id_IsChecked(int itemId, bool valid)
        {
            var errors = new CertificateItemDTOValidator().Validate(new CertificateItemDTO { ItemId = itemId }).Errors;

            Assert.Equal(valid ? [] : [ParishMessages.CertificateRequestItemInvalid], errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void Decision_NoNote_IsValid()
        {
            Assert.Empty(new CertificateItemDecisionDTOValidator().Validate(new CertificateItemDecisionDTO { ItemId = 2 }).Errors);
        }

        [Fact]
        public void Decision_NoteTooLong_GivesTheCatalogMessage()
        {
            var errors = new CertificateItemDecisionDTOValidator().Validate(new CertificateItemDecisionDTO { ItemId = 2, Note = new string('n', CertificateRequestLimits.NoteMaxLength + 1) }).Errors;

            Assert.Equal([ParishMessages.CertificateNoteTooLong], errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void Reason_Valid_IsValid()
        {
            Assert.Empty(new CertificateItemReasonDTOValidator().Validate(new CertificateItemReasonDTO { ItemId = 2, Note = "The member lost the copy." }).Errors);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("  ")]
        public void Reason_NoNote_GivesTheCatalogMessage(string? note)
        {
            var errors = new CertificateItemReasonDTOValidator().Validate(new CertificateItemReasonDTO { ItemId = 2, Note = note }).Errors;

            Assert.Equal([ParishMessages.CertificateNoteRequired], errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void Reason_NoItem_GivesTheCatalogMessage()
        {
            var errors = new CertificateItemReasonDTOValidator().Validate(new CertificateItemReasonDTO { ItemId = 0, Note = "Lost." }).Errors;

            Assert.Equal([ParishMessages.CertificateRequestItemInvalid], errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void Resubmit_Valid_IsValid()
        {
            Assert.Empty(new CertificateResubmitDTOValidator().Validate(new CertificateResubmitDTO { ItemId = 2, Purpose = "Visa for Canada.", Remarks = "Two copies." }).Errors);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void Resubmit_NoPurpose_GivesTheCatalogMessage(string purpose)
        {
            var errors = new CertificateResubmitDTOValidator().Validate(new CertificateResubmitDTO { ItemId = 2, Purpose = purpose }).Errors;

            Assert.Equal([ParishMessages.CertificatePurposeRequired], errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void Resubmit_TooLongOrNoItem_GiveTheCatalogMessages()
        {
            var validator = new CertificateResubmitDTOValidator();

            Assert.Equal([ParishMessages.CertificatePurposeTooLong], validator.Validate(new CertificateResubmitDTO { ItemId = 2, Purpose = new string('p', CertificateRequestLimits.PurposeMaxLength + 1) }).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([ParishMessages.CertificateRemarksTooLong], validator.Validate(new CertificateResubmitDTO { ItemId = 2, Purpose = "Visa.", Remarks = new string('r', CertificateRequestLimits.RemarksMaxLength + 1) }).Errors.Select(error => error.ErrorMessage));
            Assert.Equal([ParishMessages.CertificateRequestItemInvalid], validator.Validate(new CertificateResubmitDTO { Purpose = "Visa." }).Errors.Select(error => error.ErrorMessage));
        }
    }
}
