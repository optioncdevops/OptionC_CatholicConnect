namespace CatholicConnect.AIAssistant.API.Tests.Validators.AICustomerKey
{
    /// <summary>
    /// Tests for the key list and key status validators: the filters and the sort whitelist of the list, and for the status change a positive key and only the statuses 1 Active and 3 Disabled (2 Invalid
    /// belongs to a connection test, and nothing else is a status).
    /// </summary>
    public class AIKeyValidatorTests
    {
        /// <summary>
        /// A list with no filter and one with every filter set are valid.
        /// </summary>
        [Fact]
        public void List_NoFilterAndFullFilter_AreValid()
        {
            var full = new AIKeyQueryDTO { AccountId = 5, ProviderId = 1, Source = AIKeyStatus.ClientSource, Status = AIKeyStatus.Invalid, Search = "main", SortBy = "LastValidatedOn", SortDescending = true };

            Assert.True(new AIKeyQueryDTOValidator().Validate(new AIKeyQueryDTO()).IsValid);
            Assert.True(new AIKeyQueryDTOValidator().Validate(full).IsValid);
        }

        /// <summary>
        /// A non-positive account or provider, a source other than 1 or 2 and a status outside 1 to 3 are refused.
        /// </summary>
        [Fact]
        public void List_BadFilters_AreRefused()
        {
            Assert.Contains(new AIKeyQueryDTOValidator().Validate(new AIKeyQueryDTO { AccountId = 0 }).Errors, error => error.ErrorMessage == AICustomerKeyMessages.FilterInvalid);
            Assert.Contains(new AIKeyQueryDTOValidator().Validate(new AIKeyQueryDTO { ProviderId = -2 }).Errors, error => error.ErrorMessage == AICustomerKeyMessages.FilterInvalid);
            Assert.Contains(new AIKeyQueryDTOValidator().Validate(new AIKeyQueryDTO { Source = 3 }).Errors, error => error.ErrorMessage == AICustomerKeyMessages.FilterInvalid);
            Assert.Contains(new AIKeyQueryDTOValidator().Validate(new AIKeyQueryDTO { Status = 4 }).Errors, error => error.ErrorMessage == AICustomerKeyMessages.FilterInvalid);
        }

        /// <summary>
        /// The list accepts only its six sort columns, whatever their case; any other column, a column that would expose a secret and an injection attempt are refused.
        /// </summary>
        /// <param name="column">The sort column.</param>
        /// <param name="valid">Whether it is accepted.</param>
        [Theory]
        [InlineData("CreatedAt", true)]
        [InlineData("label", true)]
        [InlineData("AccountName", true)]
        [InlineData("ProviderName", true)]
        [InlineData("Status", true)]
        [InlineData("LastValidatedOn", true)]
        [InlineData("CipherText", false)]
        [InlineData("Last4", false)]
        [InlineData("Label; DROP TABLE x", false)]
        public void List_SortColumn_IsWhitelisted(string column, bool valid)
        {
            Assert.Equal(valid, new AIKeyQueryDTOValidator().Validate(new AIKeyQueryDTO { SortBy = column }).IsValid);
        }

        /// <summary>
        /// The shared paging rules apply to the key list.
        /// </summary>
        [Fact]
        public void List_PagingRulesApply()
        {
            Assert.Contains(new AIKeyQueryDTOValidator().Validate(new AIKeyQueryDTO { PageSize = 0 }).Errors, error => error.ErrorMessage == ValidationMessages.PageSizeInvalid);
            Assert.Contains(new AIKeyQueryDTOValidator().Validate(new AIKeyQueryDTO { Search = new string('s', 101) }).Errors, error => error.ErrorMessage == ValidationMessages.SearchTooLong);
        }

        /// <summary>
        /// Active and Disabled are accepted for a positive key.
        /// </summary>
        /// <param name="status">The status.</param>
        [Theory]
        [InlineData(AIKeyStatus.Active)]
        [InlineData(AIKeyStatus.Disabled)]
        public void Status_ActiveOrDisabled_IsValid(int status)
        {
            Assert.True(new AIKeyStatusDTOValidator().Validate(new AIKeyStatusDTO { Id = 9, Status = status }).IsValid);
        }

        /// <summary>
        /// Every other status is refused: Invalid is set only by a connection test, and 0, 4, negative and large values are not statuses.
        /// </summary>
        /// <param name="status">The refused status.</param>
        [Theory]
        [InlineData(0)]
        [InlineData(AIKeyStatus.Invalid)]
        [InlineData(4)]
        [InlineData(-1)]
        [InlineData(255)]
        [InlineData(int.MaxValue)]
        public void Status_AnyOtherValue_IsRefused(int status)
        {
            var result = new AIKeyStatusDTOValidator().Validate(new AIKeyStatusDTO { Id = 9, Status = status });

            Assert.Contains(result.Errors, error => error.ErrorMessage == AICustomerKeyMessages.StatusInvalid);
        }

        /// <summary>
        /// A key id of zero or less is refused.
        /// </summary>
        /// <param name="id">The key id.</param>
        [Theory]
        [InlineData(0)]
        [InlineData(-4)]
        public void Status_NonPositiveKey_IsRefused(int id)
        {
            var result = new AIKeyStatusDTOValidator().Validate(new AIKeyStatusDTO { Id = id, Status = AIKeyStatus.Active });

            Assert.Contains(result.Errors, error => error.ErrorMessage == AICustomerKeyMessages.KeyIdRequired);
        }
    }
}
