namespace CatholicConnect.JobPortal.Infrastructure.Repositories.Employer
{
    /// <summary>
    /// Dapper implementation of IEmployerRepository: JobPortal.usp_Employer_Manage on optionccom_parish. The account is always UserContextData.UserId; the procedure
    /// derives the unit from it.
    /// </summary>
    public class EmployerRepository(IDapperHandler dapperHandler, UserContextData userContext): IEmployerRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the employer profile of the poster's unit.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_Employer_Manage with ActionId 1 (DefaultNumber.One).
        /// </remarks>
        /// <returns>The profile, or null when the account is not a current Poster.</returns>
        public async Task<EmployerResult?> GetEmployerAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            return await dapperHandler.QueryFirstOrDefaultAsync<EmployerResult>(StoredProcedure.EmployerManage, parameters, CommandType.StoredProcedure);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Saves the about text and website of the poster's unit (insert or update).
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_Employer_Manage with ActionId 2 (DefaultNumber.Two).
        /// </remarks>
        /// <param name="input">The about text (already sanitised) and website.</param>
        /// <returns>The outcome: 1, or JobManageStatus.NotPoster.</returns>
        public async Task<JobManageResult> SaveEmployerAsync(EmployerDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Employer.About, input.About, DbType.String, size: JobLimits.SqlMaxSize);
            parameters.Add(Params.Employer.Website, input.Website, DbType.String, size: EmployerLimits.WebsiteMaxLength);
            return await dapperHandler.QuerySingleAsync<JobManageResult>(StoredProcedure.EmployerManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Sets or removes the logo of the poster's unit.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_Employer_Manage with ActionId 3 (DefaultNumber.Three); the replaced name comes back for the service to remove.
        /// </remarks>
        /// <param name="fileName">The stored file name, or null to remove the logo.</param>
        /// <returns>The outcome: 1 with the replaced file name, or JobManageStatus.NotPoster.</returns>
        public async Task<JobManageResult> SetEmployerLogoAsync(string? fileName)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Employer.LogoFileName, fileName, DbType.String, size: JobLimits.StoredFileNameMaxLength);
            return await dapperHandler.QuerySingleAsync<JobManageResult>(StoredProcedure.EmployerManage, parameters, CommandType.StoredProcedure);
        }

        #endregion POST Methods
    }
}
