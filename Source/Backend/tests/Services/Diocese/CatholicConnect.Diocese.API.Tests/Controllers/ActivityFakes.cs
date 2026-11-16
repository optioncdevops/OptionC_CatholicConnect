namespace CatholicConnect.Diocese.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of IActivityService: every method answers with the same configured ResultArgs and records its name, its argument and the owner kind.
    /// </summary>
    public sealed class FakeActivityService: RecordingFake, IActivityService
    {
        /// <summary>Records GetActivityListAsync.</summary>
        /// <param name="kind">The owner kind.</param>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetActivityListAsync(ActivityOwnerKind kind, ActivityQueryDTO query)
        {
            return Record(nameof(GetActivityListAsync), query, kind);
        }

        /// <summary>Records GetActivityByIdAsync.</summary>
        /// <param name="kind">The owner kind.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetActivityByIdAsync(ActivityOwnerKind kind, int id)
        {
            return Record(nameof(GetActivityByIdAsync), id, kind);
        }

        /// <summary>Records GetActivityOptionsAsync.</summary>
        /// <param name="kind">The owner kind.</param>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetActivityOptionsAsync(ActivityOwnerKind kind, ActivityPersonQueryDTO query)
        {
            return Record(nameof(GetActivityOptionsAsync), query, kind);
        }

        /// <summary>Records AddActivityAsync.</summary>
        /// <param name="kind">The owner kind.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddActivityAsync(ActivityOwnerKind kind, ActivityDTO input)
        {
            return Record(nameof(AddActivityAsync), input, kind);
        }

        /// <summary>Records UpdateActivityAsync.</summary>
        /// <param name="kind">The owner kind.</param>
        /// <param name="input">The body.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateActivityAsync(ActivityOwnerKind kind, ActivityUpdateDTO input)
        {
            return Record(nameof(UpdateActivityAsync), input, kind);
        }

        /// <summary>Records DeleteActivityAsync.</summary>
        /// <param name="kind">The owner kind.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteActivityAsync(ActivityOwnerKind kind, int id)
        {
            return Record(nameof(DeleteActivityAsync), id, kind);
        }
    }
}
