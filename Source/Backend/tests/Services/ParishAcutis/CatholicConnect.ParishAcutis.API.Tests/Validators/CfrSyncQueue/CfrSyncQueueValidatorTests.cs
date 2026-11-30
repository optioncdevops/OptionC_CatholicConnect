namespace CatholicConnect.ParishAcutis.API.Tests.Validators.CfrSyncQueue
{
    /// <summary>
    /// Tests for <see cref="CfrSyncQueueQueryDTOValidator"/>, <see cref="CfrSyncQueueParishDTOValidator"/> and <see cref="CfrSyncQueueRetryDTOValidator"/>: a valid request passes and each failing rule gives its catalog message.
    /// </summary>
    public class CfrSyncQueueValidatorTests
    {
        private static string[] Messages<T>(FluentValidation.IValidator<T> validator, T input)
        {
            return [.. validator.Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Query_Defaults_AreValid()
        {
            Assert.True(new CfrSyncQueueQueryDTOValidator().Validate(new CfrSyncQueueQueryDTO()).IsValid);
        }

        [Theory]
        [InlineData(CfrSyncQueueStatus.Waiting)]
        [InlineData(CfrSyncQueueStatus.GivenUp)]
        public void Query_EveryStatusFilter_IsValid(CfrSyncQueueStatus status)
        {
            var query = new CfrSyncQueueQueryDTO { PageNumber = 3, PageSize = 50, Search = "St", SortBy = "ParishName", SortDescending = true, Status = status };

            Assert.True(new CfrSyncQueueQueryDTOValidator().Validate(query).IsValid);
        }

        [Theory]
        [InlineData(0, 10)]
        [InlineData(1, 0)]
        [InlineData(1, 101)]
        public void Query_PagingOutOfRange_Fails(int pageNumber, int pageSize)
        {
            Assert.False(new CfrSyncQueueQueryDTOValidator().Validate(new CfrSyncQueueQueryDTO { PageNumber = pageNumber, PageSize = pageSize }).IsValid);
        }

        [Fact]
        public void Query_UnknownStatus_FailsWithTheCatalogMessage()
        {
            Assert.Equal([ParishAcutisMessages.CfrSyncQueueStatusInvalid], Messages(new CfrSyncQueueQueryDTOValidator(), new CfrSyncQueueQueryDTO { Status = (CfrSyncQueueStatus)9 }));
        }

        [Theory]
        [InlineData(1)]
        [InlineData(150000)]
        public void Parish_PositiveId_IsValid(int id)
        {
            Assert.True(new CfrSyncQueueParishDTOValidator().Validate(new CfrSyncQueueParishDTO { ParishId = id }).IsValid);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-3)]
        public void Parish_IdNotPositive_FailsWithTheCatalogMessage(int id)
        {
            Assert.Equal([ParishAcutisMessages.CfrSyncQueueParishIdInvalid], Messages(new CfrSyncQueueParishDTOValidator(), new CfrSyncQueueParishDTO { ParishId = id }));
        }

        [Theory]
        [InlineData(1L)]
        [InlineData(9000000000L)]
        public void Retry_PositiveId_IsValid(long id)
        {
            Assert.True(new CfrSyncQueueRetryDTOValidator().Validate(new CfrSyncQueueRetryDTO { Id = id }).IsValid);
        }

        [Theory]
        [InlineData(0L)]
        [InlineData(-3L)]
        public void Retry_IdNotPositive_FailsWithTheCatalogMessage(long id)
        {
            Assert.Equal([ParishAcutisMessages.CfrSyncQueueIdInvalid], Messages(new CfrSyncQueueRetryDTOValidator(), new CfrSyncQueueRetryDTO { Id = id }));
        }
    }
}
