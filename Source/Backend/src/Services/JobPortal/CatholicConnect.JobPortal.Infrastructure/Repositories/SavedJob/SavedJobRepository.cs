namespace CatholicConnect.JobPortal.Infrastructure.Repositories.SavedJob
{
    /// <summary>
    /// Dapper implementation of ISavedJobRepository: JobPortal.usp_SavedJob_Manage on optionccom_parish. The account is always UserContextData.UserId.
    /// </summary>
    public class SavedJobRepository(IDapperHandler dapperHandler, UserContextData userContext): ISavedJobRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of Saved Jobs with the total count.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_SavedJob_Manage with ActionId 3 (DefaultNumber.Three) through QueryMultipleAsync: the page of cards with SavedAt,
        /// then the total count.
        /// </remarks>
        /// <param name="query">The paging.</param>
        /// <returns>The page of saved job cards.</returns>
        public async Task<PagedResult<SavedJobCardResult>> GetSavedJobsAsync(SeekerPageQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.SavedJobManage, parameters, async grid => new PagedResult<SavedJobCardResult>
            {
                Items = [.. await grid.ReadAsync<SavedJobCardResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads one page of Recently Viewed with the total count.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_SavedJob_Manage with ActionId 4 (DefaultNumber.Four) through QueryMultipleAsync: the page of cards with ViewedAt,
        /// then the total count.
        /// </remarks>
        /// <param name="query">The paging.</param>
        /// <returns>The page of viewed job cards.</returns>
        public async Task<PagedResult<ViewedJobCardResult>> GetRecentlyViewedAsync(SeekerPageQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.SavedJobManage, parameters, async grid => new PagedResult<ViewedJobCardResult>
            {
                Items = [.. await grid.ReadAsync<ViewedJobCardResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves a visible job.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_SavedJob_Manage with ActionId 1 (DefaultNumber.One); the limit of 200 is counted under a lock on the account row.
        /// </remarks>
        /// <param name="jobId">The job id.</param>
        /// <returns>The outcome (SeekerJobStatus).</returns>
        public async Task<SeekerResult> SaveJobAsync(int jobId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, jobId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<SeekerResult>(StoredProcedure.SavedJobManage, parameters, CommandType.StoredProcedure);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Unsaves a job.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_SavedJob_Manage with ActionId 2 (DefaultNumber.Two).
        /// </remarks>
        /// <param name="jobId">The job id.</param>
        /// <returns>The outcome (SeekerJobStatus).</returns>
        public async Task<SeekerResult> UnsaveJobAsync(int jobId)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, jobId, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<SeekerResult>(StoredProcedure.SavedJobManage, parameters, CommandType.StoredProcedure);
        }

        #endregion DELETE Methods
    }
}
