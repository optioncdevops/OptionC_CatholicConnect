namespace CatholicConnect.AIAssistant.Application.Tests.Services.AICustomerKey
{
    /// <summary>
    /// Tests for the staff actions the AI Keys page added to <see cref="AICustomerKeyService"/>: the key list (no key value in a row) and enabling or disabling a key: only Active and Disabled are
    /// accepted, an unknown key answers NotFound, the signed-in user is required, and a failure answers 500.
    /// </summary>
    public class AIKeyAdminServiceTests
    {
        private readonly FakeAICustomerKeyRepository _repository = new();
        private readonly CapturingLogger<AICustomerKeyService> _logger = new();

        private AICustomerKeyService Service(UserContextData? user = null)
        {
            return new AICustomerKeyService(_repository, new AIKeyEncryptionService(TestSecurity.Configured()), user ?? TestUsers.SignedIn(), _logger);
        }

        /// <summary>
        /// The key list is returned as the repository gave it, with the query passed on unchanged.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetAIKeyListAsync_Page_ReturnsSuccessWithThePage()
        {
            var query = new AIKeyQueryDTO { AccountId = 5, Status = AIKeyStatus.Active };

            var result = await Service().GetAIKeyListAsync(query);

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            Assert.Same(_repository.KeyPage, result.ResultData);
            Assert.Same(query, _repository.KeyQuery);
        }

        /// <summary>
        /// A row of the key list has no property that could carry a key value, cipher text, master key id or settings entry name.
        /// </summary>
        [Fact]
        public void AIKeyItemResult_HasNoSecretColumn()
        {
            string[] names = [.. typeof(AIKeyItemResult).GetProperties().Select(property => property.Name)];

            Assert.DoesNotContain(names, name => name.Contains("Cipher", StringComparison.OrdinalIgnoreCase) || name.Contains("MasterKey", StringComparison.OrdinalIgnoreCase) || name.Contains("KeyRef", StringComparison.OrdinalIgnoreCase) || name.Equals("ApiKey", StringComparison.OrdinalIgnoreCase) || name.Equals("Secret", StringComparison.OrdinalIgnoreCase));
            Assert.Contains("Last4", names);
        }

        /// <summary>
        /// A request without a user gets no key list and changes no status.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task KeyActions_NoUser_ReturnUnAuthorizedWithoutTouchingData()
        {
            var service = Service(TestUsers.Anonymous());

            var list = await service.GetAIKeyListAsync(new AIKeyQueryDTO());
            var status = await service.UpdateAIKeyStatusAsync(new AIKeyStatusDTO { Id = 9, Status = AIKeyStatus.Disabled });

            Assert.Equal(ErrorCodes.UnAuthorized, list.StatusCode);
            Assert.Equal(ErrorCodes.UnAuthorized, status.StatusCode);
            Assert.Equal(0, _repository.Calls);
        }

        /// <summary>
        /// Active and Disabled are the two statuses staff may set; the change answers Success with the standard text and passes the input on.
        /// </summary>
        /// <param name="status">The new status.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData(AIKeyStatus.Active)]
        [InlineData(AIKeyStatus.Disabled)]
        public async Task UpdateAIKeyStatusAsync_ActiveOrDisabled_ReturnsSuccess(int status)
        {
            var result = await Service().UpdateAIKeyStatusAsync(new AIKeyStatusDTO { Id = 9, Status = status });

            Assert.Equal(ErrorCodes.Success, result.StatusCode);
            Assert.Equal(ErrorMessages.UpdatedSuccessfully, result.StatusMessage);
            Assert.Equal(status, _repository.StatusInput!.Status);
        }

        /// <summary>
        /// Any other status (Invalid is set only by a connection test, the rest is not a status) is refused with 400 before the repository is called.
        /// </summary>
        /// <param name="status">The refused status.</param>
        /// <returns>A task that completes when the check is done.</returns>
        [Theory]
        [InlineData(0)]
        [InlineData(AIKeyStatus.Invalid)]
        [InlineData(4)]
        [InlineData(-1)]
        [InlineData(255)]
        public async Task UpdateAIKeyStatusAsync_AnyOtherStatus_ReturnsBadRequestWithoutWriting(int status)
        {
            var result = await Service().UpdateAIKeyStatusAsync(new AIKeyStatusDTO { Id = 9, Status = status });

            Assert.Equal(ErrorCodes.BadRequest, result.StatusCode);
            Assert.Equal(AICustomerKeyMessages.StatusInvalid, result.StatusMessage);
            Assert.Equal(0, _repository.Calls);
        }

        /// <summary>
        /// A key that does not exist (no row changed) answers NotFound.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task UpdateAIKeyStatusAsync_UnknownKey_ReturnsNotFound()
        {
            _repository.StatusChanged = new AIRowsAffectedResult { RowsAffected = 0 };

            var result = await Service().UpdateAIKeyStatusAsync(new AIKeyStatusDTO { Id = 999, Status = AIKeyStatus.Disabled });

            Assert.Equal(ErrorCodes.NotFound, result.StatusCode);
            Assert.Equal(AICustomerKeyMessages.KeyNotFound, result.StatusMessage);
        }

        /// <summary>
        /// A repository failure answers 500 with the standard message, logs once per call and never leaks the exception text.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task KeyActions_RepositoryThrows_ReturnInternalServerError()
        {
            _repository.Throws = true;
            var service = Service();

            var list = await service.GetAIKeyListAsync(new AIKeyQueryDTO());
            var status = await service.UpdateAIKeyStatusAsync(new AIKeyStatusDTO { Id = 9, Status = AIKeyStatus.Active });

            Assert.Equal(ErrorCodes.InternalServerError, list.StatusCode);
            Assert.Equal(ErrorMessages.InternalServerError, status.StatusMessage);
            Assert.Equal(2, _logger.Entries.Count);
        }
    }
}
