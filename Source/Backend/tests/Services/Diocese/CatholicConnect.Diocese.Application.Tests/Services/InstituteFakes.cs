namespace CatholicConnect.Diocese.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of IInstituteRepository: answers with the configured values, records the last input and can throw.
    /// </summary>
    public sealed class FakeInstituteRepository: IInstituteRepository
    {
        /// <summary>Gets or sets the institute answered by GetInstituteByIdAsync.</summary>
        public InstituteResult? Institute { get; set; }

        /// <summary>Gets or sets the value answered by AddInstituteAsync (new id or negative status).</summary>
        public int AddResult { get; set; } = 1;

        /// <summary>Gets or sets the status answered by UpdateInstituteAsync and DeleteInstituteAsync.</summary>
        public InstituteSaveStatus Status { get; set; } = InstituteSaveStatus.Done;

        /// <summary>Gets or sets a value indicating whether every call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls.</summary>
        public int Calls { get; private set; }

        /// <summary>Returns an empty page with the query's paging.</summary>
        /// <param name="query">The query.</param>
        /// <returns>An empty page.</returns>
        public Task<PagedResult<InstituteSummaryResult>> GetInstituteListAsync(InstituteQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(new PagedResult<InstituteSummaryResult> { PageNumber = query.PageNumber, PageSize = query.PageSize });
        }

        /// <summary>Returns the configured institute.</summary>
        /// <param name="id">Ignored.</param>
        /// <returns>The configured institute.</returns>
        public Task<InstituteResult?> GetInstituteByIdAsync(int id)
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Institute);
        }

        /// <summary>Returns the configured add result.</summary>
        /// <param name="input">Ignored.</param>
        /// <returns>The configured add result.</returns>
        public Task<int> AddInstituteAsync(InstituteDTO input)
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(AddResult);
        }

        /// <summary>Returns the configured status.</summary>
        /// <param name="input">Ignored.</param>
        /// <returns>The configured status.</returns>
        public Task<InstituteSaveStatus> UpdateInstituteAsync(InstituteUpdateDTO input)
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Status);
        }

        /// <summary>Returns the configured status.</summary>
        /// <param name="id">Ignored.</param>
        /// <returns>The configured status.</returns>
        public Task<InstituteSaveStatus> DeleteInstituteAsync(int id)
        {
            Calls++;
            return Throws ? throw new InvalidOperationException("test") : Task.FromResult(Status);
        }
    }
}
