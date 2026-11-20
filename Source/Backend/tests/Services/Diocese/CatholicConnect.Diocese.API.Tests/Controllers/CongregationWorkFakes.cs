namespace CatholicConnect.Diocese.API.Tests.Controllers
{
    /// <summary>
    /// Hand-written fake of ICongregationWorkService (DPCommon): every method answers with the same configured ResultArgs and records its name, the type and the argument.
    /// </summary>
    public sealed class FakeCongregationWorkService: RecordingFake, ICongregationWorkService
    {
        /// <summary>Records GetListAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="query">The query.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetListAsync(CongregationType type, CongregationWorkQueryDTO query)
        {
            return Record(nameof(GetListAsync), query, type);
        }

        /// <summary>Records GetByIdAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetByIdAsync(CongregationType type, int id)
        {
            return Record(nameof(GetByIdAsync), id, type);
        }

        /// <summary>Records GetOptionsAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="query">The search.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> GetOptionsAsync(CongregationType type, CongregationWorkOptionsQueryDTO query)
        {
            return Record(nameof(GetOptionsAsync), query, type);
        }

        /// <summary>Records AddAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> AddAsync(CongregationType type, CongregationWorkDTO input)
        {
            return Record(nameof(AddAsync), input, type);
        }

        /// <summary>Records UpdateAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="input">The form.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> UpdateAsync(CongregationType type, CongregationWorkUpdateDTO input)
        {
            return Record(nameof(UpdateAsync), input, type);
        }

        /// <summary>Records DeleteAsync.</summary>
        /// <param name="type">The type.</param>
        /// <param name="id">The identifier.</param>
        /// <returns>The configured answer.</returns>
        public Task<ResultArgs> DeleteAsync(CongregationType type, int id)
        {
            return Record(nameof(DeleteAsync), id, type);
        }
    }
}
