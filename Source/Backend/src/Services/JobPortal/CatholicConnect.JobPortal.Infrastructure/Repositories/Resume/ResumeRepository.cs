namespace CatholicConnect.JobPortal.Infrastructure.Repositories.Resume
{
    /// <summary>
    /// Dapper implementation of IResumeRepository: JobPortal.usp_Resume_Manage on optionccom_parish. The account is always UserContextData.UserId.
    /// </summary>
    public class ResumeRepository(IDapperHandler dapperHandler, UserContextData userContext): IResumeRepository
    {
        #region GET Methods

        /// <summary>
        /// Lists the résumés of the signed-in account.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_Resume_Manage with ActionId 5 (DefaultNumber.Five); at most 5 rows, so no paging (rule 0.28.2).
        /// </remarks>
        /// <returns>The résumés.</returns>
        public async Task<List<ResumeResult>> GetResumesAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            return [.. await dapperHandler.QueryAsync<ResumeResult>(StoredProcedure.ResumeManage, parameters, CommandType.StoredProcedure)];
        }

        /// <summary>
        /// Reads one résumé of the signed-in account for the download.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_Resume_Manage with ActionId 4 (DefaultNumber.Four).
        /// </remarks>
        /// <param name="id">The résumé id.</param>
        /// <returns>The résumé, or null.</returns>
        public async Task<ResumeFileResult?> GetResumeFileAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.QueryFirstOrDefaultAsync<ResumeFileResult>(StoredProcedure.ResumeManage, parameters, CommandType.StoredProcedure);
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Records a stored résumé file.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_Resume_Manage with ActionId 1 (DefaultNumber.One).
        /// </remarks>
        /// <param name="input">The display name, the stored name, the type and the size.</param>
        /// <returns>The new id, or a SeekerStatus code.</returns>
        public async Task<SeekerResult> InsertResumeAsync(ResumeRecordDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: JobLimits.SqlMaxSize);
            parameters.Add(Params.Common.FileName, input.FileName, DbType.String, size: JobLimits.StoredFileNameMaxLength);
            parameters.Add(Params.Resume.FileType, input.FileType, DbType.AnsiString, size: ResumeLimits.DocxType.Length);
            parameters.Add(Params.Resume.SizeBytes, input.SizeBytes, DbType.Int64);
            return await dapperHandler.QuerySingleAsync<SeekerResult>(StoredProcedure.ResumeManage, parameters, CommandType.StoredProcedure);
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Renames a résumé of the signed-in account.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_Resume_Manage with ActionId 2 (DefaultNumber.Two).
        /// </remarks>
        /// <param name="input">The résumé id and its new name.</param>
        /// <returns>The outcome (SeekerStatus).</returns>
        public async Task<SeekerResult> RenameResumeAsync(ResumeRenameDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.Name, input.Name, DbType.String, size: JobLimits.SqlMaxSize);
            return await dapperHandler.QuerySingleAsync<SeekerResult>(StoredProcedure.ResumeManage, parameters, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Makes a résumé of the signed-in account the default.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_Resume_Manage with ActionId 6 (DefaultNumber.Six).
        /// </remarks>
        /// <param name="id">The résumé id.</param>
        /// <returns>The outcome (SeekerStatus).</returns>
        public async Task<SeekerResult> SetDefaultResumeAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<SeekerResult>(StoredProcedure.ResumeManage, parameters, CommandType.StoredProcedure);
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a résumé of the signed-in account.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_Resume_Manage with ActionId 3 (DefaultNumber.Three); the stored name comes back for the service to remove.
        /// </remarks>
        /// <param name="id">The résumé id.</param>
        /// <returns>The outcome with the stored file name, or a SeekerStatus code.</returns>
        public async Task<SeekerResult> DeleteResumeAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            return await dapperHandler.QuerySingleAsync<SeekerResult>(StoredProcedure.ResumeManage, parameters, CommandType.StoredProcedure);
        }

        #endregion DELETE Methods
    }
}
