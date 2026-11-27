namespace CatholicConnect.ParishAcutis.API.Tests.Validators.CongregationRequest
{
    /// <summary>
    /// Tests for <see cref="CongregationRequestQueryDTOValidator"/>, <see cref="CongregationRequestApproveDTOValidator"/> and
    /// <see cref="CongregationRequestRejectDTOValidator"/>: valid values pass and each failing rule gives its catalog message (phase RC0 case T12: reject without a note).
    /// </summary>
    public class CongregationRequestValidatorTests
    {
        [Fact]
        public void Query_ValidFilters_IsValid()
        {
            Assert.True(new CongregationRequestQueryDTOValidator().Validate(new CongregationRequestQueryDTO { Status = 1, CongregationType = 2, DioceseId = 5, SortBy = "requestedAt" }).IsValid);
            Assert.True(new CongregationRequestQueryDTOValidator().Validate(new CongregationRequestQueryDTO()).IsValid);
        }

        [Fact]
        public void Query_InvalidFilters_GiveTheirMessages()
        {
            string[] messages = [.. new CongregationRequestQueryDTOValidator().Validate(new CongregationRequestQueryDTO { Status = 5, CongregationType = 0, DioceseId = 0 }).Errors.Select(error => error.ErrorMessage)];

            Assert.Contains(ParishAcutisMessages.RequestStatusInvalid, messages);
            Assert.Contains(ParishAcutisMessages.CongregationTypeInvalid, messages);
            Assert.Contains(ParishAcutisMessages.DioceseIdRequired, messages);
        }

        [Fact]
        public void Approve_AsNewOrLinked_IsValid()
        {
            Assert.True(new CongregationRequestApproveDTOValidator().Validate(new CongregationRequestApproveDTO { Id = 9 }).IsValid);
            Assert.True(new CongregationRequestApproveDTOValidator().Validate(new CongregationRequestApproveDTO { Id = 9, CongregationId = 3 }).IsValid);
        }

        [Fact]
        public void Approve_WithoutRequestOrWithABadCongregation_GivesTheirMessages()
        {
            string[] messages = [.. new CongregationRequestApproveDTOValidator().Validate(new CongregationRequestApproveDTO { Id = 0, CongregationId = -1 }).Errors.Select(error => error.ErrorMessage)];

            Assert.Contains(ParishAcutisMessages.RequestIdRequired, messages);
            Assert.Contains(ParishAcutisMessages.CongregationIdRequired, messages);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void Reject_WithoutANote_GivesReviewNoteRequired(string note)
        {
            Assert.Contains(ParishAcutisMessages.ReviewNoteRequired, new CongregationRequestRejectDTOValidator().Validate(new CongregationRequestRejectDTO { Id = 9, ReviewNote = note }).Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void Reject_NoteTooLong_GivesReviewNoteTooLong()
        {
            Assert.Contains(ParishAcutisMessages.ReviewNoteTooLong, new CongregationRequestRejectDTOValidator().Validate(new CongregationRequestRejectDTO { Id = 9, ReviewNote = new string('a', CongregationLimits.ReviewNoteMaxLength + 1) }).Errors.Select(error => error.ErrorMessage));
        }

        [Fact]
        public void Reject_WithANote_IsValid()
        {
            Assert.True(new CongregationRequestRejectDTOValidator().Validate(new CongregationRequestRejectDTO { Id = 9, ReviewNote = "Not a religious congregation." }).IsValid);
        }

        [Theory]
        [InlineData(1, Constant.Paging.MinPageSize, true)]
        [InlineData(1, 0, false)]
        [InlineData(1, Constant.Paging.MaxPageSize, true)]
        [InlineData(1, Constant.Paging.MaxPageSize + 1, false)]
        [InlineData(0, 10, false)]
        public void Query_PagingBoundaries(int pageNumber, int pageSize, bool valid)
        {
            Assert.Equal(valid, new CongregationRequestQueryDTOValidator().Validate(new CongregationRequestQueryDTO { PageNumber = pageNumber, PageSize = pageSize }).IsValid);
        }

        [Theory]
        [InlineData((byte)1, true)]
        [InlineData((byte)4, true)]
        [InlineData((byte)0, false)]
        [InlineData((byte)5, false)]
        public void Query_StatusBoundaries(byte status, bool valid)
        {
            Assert.Equal(valid, new CongregationRequestQueryDTOValidator().Validate(new CongregationRequestQueryDTO { Status = status }).IsValid);
        }

        [Fact]
        public void Reject_NoteExactlyAtTheLimit_IsValid()
        {
            Assert.True(new CongregationRequestRejectDTOValidator().Validate(new CongregationRequestRejectDTO { Id = 9, ReviewNote = new string('a', CongregationLimits.ReviewNoteMaxLength) }).IsValid);
        }
    }
}
