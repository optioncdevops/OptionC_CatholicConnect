namespace CatholicConnect.AIAssistant.Application.Tests.Services.AIRule
{
    /// <summary>
    /// Tests for <see cref="AIRuleService"/>: the reads, adding a staff rule (201, and a duplicate code 409), and above all the locked baseline: an update or a status change of a locked rule answers 403 "This rule is
    /// locked and cannot be changed." and is logged, for every write path the service has; the service has no delete path at all. Also an unknown rule 404, no user 401 and a failure 500.
    /// </summary>
    public class AIRuleServiceTests
    {
        private readonly FakeAIRuleRepository _repository = new();
        private readonly CapturingLogger<AIRuleService> _logger = new();

        private AIRuleService Service(UserContextData? user = null)
        {
            return new AIRuleService(_repository, user ?? TestUsers.SignedIn(), _logger);
        }

        private static AIRuleUpdateDTO Update(int id)
        {
            return new AIRuleUpdateDTO { Id = id, Category = "Scope", Effect = "Refuse", Subject = "Topic", InstructionEn = "  Decline other topics.  ", MessageEn = " Only church work. ", MessageEs = " " };
        }

        /// <summary>
        /// The list, the history and the pack return what the repository gave with 200, and blank list filters are sent as none.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task Reads_ReturnWhatTheRepositoryGave()
        {
            var list = await Service().GetAIRuleListAsync(new AIRuleQueryDTO { Category = " ", PortalScope = "" });
            var history = await Service().GetAIRuleHistoryListAsync(new AIRuleHistoryQueryDTO { Id = 1 });
            var pack = await Service().GetAIRulesPackAsync(new AIRulesPackQueryDTO());

            ResultArgs[] reads = [list, history, pack];
            Assert.All(reads, result =>
            {
                Assert.Equal(ErrorCodes.Success, result.StatusCode);
                Assert.Equal(ErrorMessages.DataRetrievedSuccessfully, result.StatusMessage);
            });
            Assert.Same(_repository.Rules, list.ResultData);
            Assert.Same(_repository.History, history.ResultData);
            Assert.Same(_repository.Pack, pack.ResultData);
            Assert.Null(_repository.ListQuery!.Category);
            Assert.Null(_repository.ListQuery.PortalScope);
        }

        /// <summary>
        /// One rule is returned with 200, and an unknown rule answers 404 with its message.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task GetAIRuleByIdAsync_FoundAndUnknown_Answer200And404()
        {
            var found = await Service().GetAIRuleByIdAsync(new AIRuleIdDTO { Id = 1 });
            _repository.Rule = null;
            var missing = await Service().GetAIRuleByIdAsync(new AIRuleIdDTO { Id = 99 });

            Assert.Equal(ErrorCodes.Success, found.StatusCode);
            Assert.NotNull(found.ResultData);
            Assert.Equal((ErrorCodes.NotFound, AIRuleMessages.RuleNotFound), (missing.StatusCode, missing.StatusMessage));
        }

        /// <summary>
        /// Adding a rule answers 201 with the new id, trims its texts and sends a blank portal as none; the request has no locked flag to send.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SaveAIRuleAsync_Added_Answers201WithTheIdAndTrimsTheTexts()
        {
            var input = new AIRuleDTO { Code = "STAFF_X", Category = "Tone", Effect = "Advise", Subject = "Style", PortalScope = " ", AppliesToVerb = "", InstructionEn = "  Be brief.  ", MessageEn = "  ", MessageEs = null };

            var result = await Service().SaveAIRuleAsync(input);

            Assert.Equal((ErrorCodes.Created, ErrorMessages.SavedSuccessfully), (result.StatusCode, result.StatusMessage));
            Assert.Equal(12, result.ResultData);
            Assert.Equal("Be brief.", _repository.AddedInput!.InstructionEn);
            Assert.Null(_repository.AddedInput.MessageEn);
            Assert.Null(_repository.AddedInput.PortalScope);
            Assert.Null(_repository.AddedInput.AppliesToVerb);
        }

        /// <summary>
        /// A code that already exists (a locked rule's code too) answers 409 with its message and no id.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task SaveAIRuleAsync_CodeExists_Answers409()
        {
            _repository.Added = new AIIdResult { Id = AIRuleOutcome.Duplicate };

            var result = await Service().SaveAIRuleAsync(new AIRuleDTO { Code = "NO_SECRETS" });

            Assert.Equal((ErrorCodes.Conflict, AIRuleMessages.CodeExists), (result.StatusCode, result.StatusMessage));
            Assert.Null(result.ResultData);
        }

        /// <summary>
        /// An update of a staff rule answers 200 and sends the trimmed texts.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task UpdateAIRuleAsync_StaffRule_Answers200()
        {
            var result = await Service().UpdateAIRuleAsync(Update(12));

            Assert.Equal((ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully), (result.StatusCode, result.StatusMessage));
            Assert.Equal(("Decline other topics.", "Only church work.", null), (_repository.UpdatedInput!.InstructionEn, _repository.UpdatedInput.MessageEn, _repository.UpdatedInput.MessageEs));
        }

        /// <summary>
        /// Every write path to a LOCKED rule is refused with 403 and the exact locked message, and each refusal is logged with the user: the update and the status change (on and off). There is no other write path.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task EveryWritePathToALockedRule_IsRefusedWith403AndLogged()
        {
            _repository.Changed = new AIRowsAffectedResult { RowsAffected = AIRuleOutcome.Locked };

            var update = await Service().UpdateAIRuleAsync(Update(1));
            var off = await Service().UpdateAIRuleStatusAsync(new AIRuleStatusDTO { Id = 1, IsActive = false });
            var on = await Service().UpdateAIRuleStatusAsync(new AIRuleStatusDTO { Id = 1, IsActive = true });

            ResultArgs[] writes = [update, off, on];
            Assert.All(writes, result =>
            {
                Assert.Equal(ErrorCodes.Forbidden, result.StatusCode);
                Assert.Equal("This rule is locked and cannot be changed.", result.StatusMessage);
                Assert.Null(result.ResultData);
            });
            Assert.Equal(3, _logger.Entries.Count(entry => entry.Contains("locked AI rule 1 was refused for user 7", StringComparison.Ordinal)));
            Assert.Equal(["UpdateAIRuleAsync", "UpdateAIRuleStatusAsync", "UpdateAIRuleStatusAsync"], _repository.Calls);
        }

        /// <summary>
        /// The contract and the service have no delete: no public method of either is named for a delete or a removal.
        /// </summary>
        [Fact]
        public void ServiceAndContract_HaveNoDeletePath()
        {
            string[] names = [.. typeof(IAIRuleService).GetMethods().Concat(typeof(AIRuleService).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)).Select(method => method.Name)];

            Assert.DoesNotContain(names, name => name.Contains("Delete", StringComparison.OrdinalIgnoreCase) || name.Contains("Remove", StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// An update and a status change of an unknown rule answer 404.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task Writes_UnknownRule_Answer404()
        {
            _repository.Changed = new AIRowsAffectedResult { RowsAffected = AIRuleOutcome.NotFound };

            var update = await Service().UpdateAIRuleAsync(Update(99));
            var status = await Service().UpdateAIRuleStatusAsync(new AIRuleStatusDTO { Id = 99, IsActive = true });

            Assert.Equal((ErrorCodes.NotFound, AIRuleMessages.RuleNotFound), (update.StatusCode, update.StatusMessage));
            Assert.Equal((ErrorCodes.NotFound, AIRuleMessages.RuleNotFound), (status.StatusCode, status.StatusMessage));
        }

        /// <summary>
        /// Switching a staff rule answers 200; a rule already in that state answers 200 with its own text.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task UpdateAIRuleStatusAsync_ChangedAndNoChange_Answer200()
        {
            var changed = await Service().UpdateAIRuleStatusAsync(new AIRuleStatusDTO { Id = 12, IsActive = true });
            _repository.Changed = new AIRowsAffectedResult { RowsAffected = AIRuleOutcome.NoChange };
            var same = await Service().UpdateAIRuleStatusAsync(new AIRuleStatusDTO { Id = 12, IsActive = true });

            Assert.Equal((ErrorCodes.Success, ErrorMessages.UpdatedSuccessfully), (changed.StatusCode, changed.StatusMessage));
            Assert.Equal((ErrorCodes.Success, AIRuleMessages.NoChange), (same.StatusCode, same.StatusMessage));
            Assert.Empty(_logger.Entries);
        }

        /// <summary>
        /// A request without a user answers 401 from every method and reads or changes nothing.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task EveryMethod_NoUser_ReturnsUnAuthorizedWithoutTouchingData()
        {
            var service = Service(TestUsers.Anonymous());

            var results = new[]
            {
                await service.GetAIRuleListAsync(new AIRuleQueryDTO()),
                await service.GetAIRuleByIdAsync(new AIRuleIdDTO()),
                await service.GetAIRuleHistoryListAsync(new AIRuleHistoryQueryDTO()),
                await service.GetAIRulesPackAsync(new AIRulesPackQueryDTO()),
                await service.SaveAIRuleAsync(new AIRuleDTO()),
                await service.UpdateAIRuleAsync(new AIRuleUpdateDTO()),
                await service.UpdateAIRuleStatusAsync(new AIRuleStatusDTO())
            };

            Assert.All(results, result => Assert.Equal(ErrorCodes.UnAuthorized, result.StatusCode));
            Assert.Empty(_repository.Calls);
        }

        /// <summary>
        /// A repository failure answers 500 with the standard message and no exception text, from every method, and is logged each time.
        /// </summary>
        /// <returns>A task that completes when the check is done.</returns>
        [Fact]
        public async Task EveryMethod_RepositoryThrows_ReturnsInternalServerErrorAndLogs()
        {
            _repository.Throws = true;
            var service = Service();

            var results = new[]
            {
                await service.GetAIRuleListAsync(new AIRuleQueryDTO()),
                await service.GetAIRuleByIdAsync(new AIRuleIdDTO()),
                await service.GetAIRuleHistoryListAsync(new AIRuleHistoryQueryDTO()),
                await service.GetAIRulesPackAsync(new AIRulesPackQueryDTO()),
                await service.SaveAIRuleAsync(new AIRuleDTO()),
                await service.UpdateAIRuleAsync(new AIRuleUpdateDTO()),
                await service.UpdateAIRuleStatusAsync(new AIRuleStatusDTO())
            };

            Assert.All(results, result =>
            {
                Assert.Equal(ErrorCodes.InternalServerError, result.StatusCode);
                Assert.Equal(ErrorMessages.InternalServerError, result.StatusMessage);
            });
            Assert.Equal(results.Length, _logger.Entries.Count);
        }
    }
}
