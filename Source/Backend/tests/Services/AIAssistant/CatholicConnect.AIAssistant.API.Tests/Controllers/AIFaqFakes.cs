namespace CatholicConnect.AIAssistant.API.Tests.Controllers
{
    /// <summary>
    /// A fake IAIFaqService for the controller tests.
    /// </summary>
    public sealed class FakeAIFaqService: FakeServiceBase, IAIFaqService
    {
        /// <summary>Records a list read.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAIFaqListAsync(AIFaqQueryDTO query)
        {
            return Record(nameof(GetAIFaqListAsync), query);
        }

        /// <summary>Records a read of one entry.</summary>
        /// <param name="input">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAIFaqByIdAsync(AIFaqIdDTO input)
        {
            return Record(nameof(GetAIFaqByIdAsync), input);
        }

        /// <summary>Records an add.</summary>
        /// <param name="input">The entry.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddAIFaqAsync(AIFaqDTO input)
        {
            return Record(nameof(AddAIFaqAsync), input);
        }

        /// <summary>Records an update.</summary>
        /// <param name="input">The entry.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateAIFaqAsync(AIFaqUpdateDTO input)
        {
            return Record(nameof(UpdateAIFaqAsync), input);
        }

        /// <summary>Records a status change.</summary>
        /// <param name="input">The entry and the status.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateAIFaqStatusAsync(AIFaqStatusDTO input)
        {
            return Record(nameof(UpdateAIFaqStatusAsync), input);
        }
    }

    /// <summary>
    /// A fake IAIQuestionService for the controller tests.
    /// </summary>
    public sealed class FakeAIQuestionService: FakeServiceBase, IAIQuestionService
    {
        /// <summary>Records a list read.</summary>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAIQuestionListAsync(AIQuestionQueryDTO query)
        {
            return Record(nameof(GetAIQuestionListAsync), query);
        }

        /// <summary>Records a read of one question.</summary>
        /// <param name="input">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetAIQuestionByIdAsync(AIQuestionIdDTO input)
        {
            return Record(nameof(GetAIQuestionByIdAsync), input);
        }

        /// <summary>Records a promote.</summary>
        /// <param name="input">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> PromoteAIQuestionAsync(AIQuestionIdDTO input)
        {
            return Record(nameof(PromoteAIQuestionAsync), input);
        }

        /// <summary>Records a dismiss.</summary>
        /// <param name="input">The identifier and the state.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DismissAIQuestionAsync(AIQuestionDismissDTO input)
        {
            return Record(nameof(DismissAIQuestionAsync), input);
        }
    }
}
