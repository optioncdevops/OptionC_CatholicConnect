namespace CatholicConnect.ParishAcutis.API.Tests.Validators.CfrSync
{
    /// <summary>
    /// Tests for <see cref="CfrSyncQueryDTOValidator"/>, <see cref="CfrSyncAuditQueryDTOValidator"/>, <see cref="CfrSyncRetryDTOValidator"/> and <see cref="CfrSyncRunDTOValidator"/>:
    /// a valid request passes and each failing rule gives its catalog message.
    /// </summary>
    public class CfrSyncValidatorTests
    {
        private static string[] Messages<T>(FluentValidation.IValidator<T> validator, T input)
        {
            return [.. validator.Validate(input).Errors.Select(error => error.ErrorMessage)];
        }

        [Fact]
        public void Query_Defaults_AreValid()
        {
            Assert.True(new CfrSyncQueryDTOValidator().Validate(new CfrSyncQueryDTO()).IsValid);
        }

        [Fact]
        public void Query_EveryFilter_IsValid()
        {
            var query = new CfrSyncQueryDTO { PageNumber = 3, PageSize = 50, Search = "St", SortBy = "DisplayName", SortDescending = true, EntityType = CfrSyncEntityType.Mission, Status = CfrSyncStatus.NotSynced };

            Assert.True(new CfrSyncQueryDTOValidator().Validate(query).IsValid);
        }

        [Theory]
        [InlineData(0, 10)]
        [InlineData(1, 0)]
        [InlineData(1, 101)]
        public void Query_PagingOutOfRange_Fails(int pageNumber, int pageSize)
        {
            Assert.False(new CfrSyncQueryDTOValidator().Validate(new CfrSyncQueryDTO { PageNumber = pageNumber, PageSize = pageSize }).IsValid);
        }

        [Fact]
        public void Query_UnknownEntityType_FailsWithTheCatalogMessage()
        {
            Assert.Equal([ParishAcutisMessages.CfrSyncEntityTypeInvalid], Messages(new CfrSyncQueryDTOValidator(), new CfrSyncQueryDTO { EntityType = (CfrSyncEntityType)9 }));
        }

        [Fact]
        public void Query_UnknownStatus_FailsWithTheCatalogMessage()
        {
            Assert.Equal([ParishAcutisMessages.CfrSyncStatusInvalid], Messages(new CfrSyncQueryDTOValidator(), new CfrSyncQueryDTO { Status = 0 }));
        }

        [Fact]
        public void History_DefaultsAndEveryFilter_AreValid()
        {
            Assert.True(new CfrSyncHistoryQueryDTOValidator().Validate(new CfrSyncHistoryQueryDTO()).IsValid);
            var query = new CfrSyncHistoryQueryDTO { PageNumber = 2, PageSize = 50, Search = "St", SortBy = "ProcessedDate", SortDescending = true, EntityType = CfrSyncEntityType.ParishUser, Status = CfrSyncStatus.Skipped, RunId = Guid.NewGuid() };

            Assert.True(new CfrSyncHistoryQueryDTOValidator().Validate(query).IsValid);
        }

        [Theory]
        [InlineData(0, 10)]
        [InlineData(1, 0)]
        [InlineData(1, 101)]
        public void History_PagingOutOfRange_Fails(int pageNumber, int pageSize)
        {
            Assert.False(new CfrSyncHistoryQueryDTOValidator().Validate(new CfrSyncHistoryQueryDTO { PageNumber = pageNumber, PageSize = pageSize }).IsValid);
        }

        [Fact]
        public void History_UnknownEntityType_FailsWithTheCatalogMessage()
        {
            Assert.Equal([ParishAcutisMessages.CfrSyncEntityTypeInvalid], Messages(new CfrSyncHistoryQueryDTOValidator(), new CfrSyncHistoryQueryDTO { EntityType = (CfrSyncEntityType)9 }));
        }

        [Theory]
        [InlineData(CfrSyncStatus.NotSynced)]
        [InlineData((CfrSyncStatus)0)]
        public void History_StatusWithoutAHistoryRow_FailsWithTheCatalogMessage(CfrSyncStatus status)
        {
            Assert.Equal([ParishAcutisMessages.CfrSyncStatusInvalid], Messages(new CfrSyncHistoryQueryDTOValidator(), new CfrSyncHistoryQueryDTO { Status = status }));
        }

        [Fact]
        public void History_EmptyRunId_FailsWithTheCatalogMessage()
        {
            Assert.Equal([ParishAcutisMessages.CfrSyncRunIdInvalid], Messages(new CfrSyncHistoryQueryDTOValidator(), new CfrSyncHistoryQueryDTO { RunId = Guid.Empty }));
        }

        [Theory]
        [InlineData(CfrSyncEntityType.Diocese, 1)]
        [InlineData(CfrSyncEntityType.Parish, 150000)]
        [InlineData(CfrSyncEntityType.Mission, 7)]
        [InlineData(CfrSyncEntityType.DioceseUser, 12)]
        public void AuditAndRetry_ValidEntity_AreValid(CfrSyncEntityType type, int id)
        {
            Assert.True(new CfrSyncAuditQueryDTOValidator().Validate(new CfrSyncAuditQueryDTO { EntityType = type, EntityId = id }).IsValid);
            Assert.True(new CfrSyncRetryDTOValidator().Validate(new CfrSyncRetryDTO { EntityType = type, EntityId = id }).IsValid);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-3)]
        public void AuditAndRetry_IdNotPositive_FailWithTheCatalogMessage(int id)
        {
            Assert.Equal([ParishAcutisMessages.CfrSyncEntityIdInvalid], Messages(new CfrSyncAuditQueryDTOValidator(), new CfrSyncAuditQueryDTO { EntityType = CfrSyncEntityType.Parish, EntityId = id }));
            Assert.Equal([ParishAcutisMessages.CfrSyncEntityIdInvalid], Messages(new CfrSyncRetryDTOValidator(), new CfrSyncRetryDTO { EntityType = CfrSyncEntityType.Parish, EntityId = id }));
        }

        [Fact]
        public void AuditAndRetry_EntityTypeMissing_FailWithTheCatalogMessage()
        {
            Assert.Equal([ParishAcutisMessages.CfrSyncEntityTypeInvalid], Messages(new CfrSyncAuditQueryDTOValidator(), new CfrSyncAuditQueryDTO { EntityId = 3 }));
            Assert.Equal([ParishAcutisMessages.CfrSyncEntityTypeInvalid], Messages(new CfrSyncRetryDTOValidator(), new CfrSyncRetryDTO { EntityType = (CfrSyncEntityType)7, EntityId = 3 }));
        }

        [Theory]
        [InlineData(CfrSyncScope.All)]
        [InlineData(CfrSyncScope.FailedOnly)]
        public void Run_ScopesWithoutAnEntity_AreValid(CfrSyncScope scope)
        {
            Assert.True(new CfrSyncRunDTOValidator().Validate(new CfrSyncRunDTO { Scope = scope }).IsValid);
        }

        [Theory]
        [InlineData(CfrSyncScope.One)]
        public void Run_ScopesWithAnEntity_AreValid(CfrSyncScope scope)
        {
            Assert.True(new CfrSyncRunDTOValidator().Validate(new CfrSyncRunDTO { Scope = scope, EntityId = 5 }).IsValid);
        }

        [Fact]
        public void Run_EveryOption_IsValid()
        {
            var input = new CfrSyncRunDTO { Scope = CfrSyncScope.All, IncludeUsers = false, DryRun = true, RunId = Guid.NewGuid(), Cursor = "4:150000:1200342" };

            Assert.True(new CfrSyncRunDTOValidator().Validate(input).IsValid);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(4)]
        [InlineData(99)]
        public void Run_ScopeZeroRowOrUnknown_FailsWithTheCatalogMessage(int scope)
        {
            Assert.Equal([ParishAcutisMessages.CfrSyncScopeInvalid], Messages(new CfrSyncRunDTOValidator(), new CfrSyncRunDTO { Scope = (CfrSyncScope)scope }));
        }

        [Theory]
        [InlineData(CfrSyncScope.One)]
        public void Run_DioceseOrParishScopeWithoutAnEntity_FailsWithTheCatalogMessage(CfrSyncScope scope)
        {
            Assert.Equal([ParishAcutisMessages.CfrSyncEntityRequired], Messages(new CfrSyncRunDTOValidator(), new CfrSyncRunDTO { Scope = scope }));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void Run_EntityNotPositive_FailsWithTheCatalogMessage(int id)
        {
            Assert.Equal([ParishAcutisMessages.CfrSyncEntityIdInvalid], Messages(new CfrSyncRunDTOValidator(), new CfrSyncRunDTO { Scope = CfrSyncScope.All, EntityId = id }));
        }

        [Fact]
        public void Run_EmptyRunId_FailsWithTheCatalogMessage()
        {
            Assert.Equal([ParishAcutisMessages.CfrSyncRunIdInvalid], Messages(new CfrSyncRunDTOValidator(), new CfrSyncRunDTO { Scope = CfrSyncScope.All, RunId = Guid.Empty }));
        }

        [Theory]
        [InlineData("2:15:7")]
        [InlineData("1:1:1")]
        [InlineData("5:999999999:999999999")]
        public void Run_WellFormedCursor_IsValid(string cursor)
        {
            Assert.True(new CfrSyncRunDTOValidator().Validate(new CfrSyncRunDTO { Scope = CfrSyncScope.All, Cursor = cursor }).IsValid);
        }

        [Theory]
        [InlineData("")]
        [InlineData("2:15")]
        [InlineData("0:15:1")]
        [InlineData("6:15:1")]
        [InlineData("2:")]
        [InlineData("2:abc:1")]
        [InlineData("2:15:1;DROP")]
        [InlineData("2:-5:1")]
        [InlineData("22:15:1")]
        [InlineData("2:1234567890:1")]
        public void Run_MalformedCursor_FailsWithTheCatalogMessage(string cursor)
        {
            string[] messages = Messages(new CfrSyncRunDTOValidator(), new CfrSyncRunDTO { Scope = CfrSyncScope.All, Cursor = cursor });

            Assert.Equal([ParishAcutisMessages.CfrSyncCursorInvalid], messages);
        }

        [Fact]
        public void Run_CursorPatternAndLength_AreTheOnesOfTheLimits()
        {
            Assert.Equal(CfrSyncLimits.CursorMaxLength, "5:999999999:999999999".Length);
            Assert.Matches(CfrSyncLimits.CursorPattern, "5:999999999:999999999");
        }
    }
}
