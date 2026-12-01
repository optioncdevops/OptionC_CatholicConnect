namespace CatholicConnect.Diocese.Infrastructure.Repositories.Priest
{
    /// <summary>
    /// Dapper (SQL Server) implementation of IPriestRepository for the Diocese microservice.
    /// Infrastructure Responsibility:
    /// - Calls Diocese.usp_Person_Manage and Diocese.usp_PersonFile_Manage through IDapperHandler, limited to UserContextData.DioceseId; only Result DTOs leave this layer.
    /// </summary>
    public class PriestRepository(IDapperHandler dapperHandler, UserContextData userContext): IPriestRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the diocese's pastors.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Pastors Details list.
        /// Request Flow: IPriestService.GetPriestListAsync() -> IPriestRepository.GetPriestListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes paging, search and sort as given and reads the page and the total count in one round trip.
        /// Repository Interaction: Runs StoredProcedure.PersonManage with ActionId DefaultNumber.Five (get list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of PriestSummaryResult.
        /// </remarks>
        /// <param name="query">Paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        public async Task<PagedResult<PriestSummaryResult>> GetPriestListAsync(PriestQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            parameters.Add(Params.Common.SortBy, query.SortBy, DbType.String, size: Constant.Paging.MaxSortByLength);
            parameters.Add(Params.Common.SortDescending, query.SortDescending, DbType.Boolean);
            var page = await dapperHandler.QueryMultipleAsync(StoredProcedure.PersonManage, parameters, async grid => new PagedResult<PriestSummaryResult>
            {
                Items = [.. await grid.ReadAsync<PriestSummaryResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
            return page;
        }

        /// <summary>
        /// Reads one pastor with the sacraments, education, formation and history.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Edit Pastor form.
        /// Request Flow: IPriestService.GetPriestByIdAsync() -> IPriestRepository.GetPriestByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes UserContextData.DioceseId, so a person of another diocese is not found; the password is never read.
        /// Repository Interaction: Runs StoredProcedure.PersonManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryMultipleAsync (five result sets).
        /// Response Details: The pastor with its lists, or null.
        /// </remarks>
        /// <param name="id">The pastor identifier.</param>
        /// <returns>The pastor or null.</returns>
        public async Task<PriestDetailResult?> GetPriestByIdAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var detail = await dapperHandler.QueryMultipleAsync(StoredProcedure.PersonManage, parameters, async grid =>
            {
                var priest = await grid.ReadFirstOrDefaultAsync<PriestResult>();
                var sacrament = await grid.ReadFirstOrDefaultAsync<PriestSacramentResult>();
                List<PriestEducationResult> education = [.. await grid.ReadAsync<PriestEducationResult>()];
                List<PriestFormationResult> formation = [.. await grid.ReadAsync<PriestFormationResult>()];
                List<PriestHistoryResult> history = [.. await grid.ReadAsync<PriestHistoryResult>()];
                return priest is null ? null : new PriestDetailResult { Priest = priest, Sacrament = sacrament, Education = education, Formation = formation, History = history };
            }, CommandType.StoredProcedure);
            return detail;
        }

        /// <summary>
        /// Reads the lists of the Add and Edit Pastor form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the selects of the form.
        /// Request Flow: IPriestService.GetPriestOptionsAsync() -> IPriestRepository.GetPriestOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Every list is bounded and returned whole.
        /// Repository Interaction: Runs StoredProcedure.PersonManage with ActionId DefaultNumber.Six (form lists) through IDapperHandler.QueryMultipleAsync (eleven result sets).
        /// Response Details: A PriestOptionsResult.
        /// </remarks>
        /// <returns>The form lists.</returns>
        public async Task<PriestOptionsResult> GetPriestOptionsAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Six, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            var options = await dapperHandler.QueryMultipleAsync(StoredProcedure.PersonManage, parameters, async grid =>
            {
                List<LookupResult> bloodGroups = [.. await grid.ReadAsync<LookupResult>()];
                List<LookupResult> prefixes = [.. await grid.ReadAsync<LookupResult>()];
                List<LookupResult> designations = [.. await grid.ReadAsync<LookupResult>()];
                List<PriestEducationLevelResult> levels = [.. await grid.ReadAsync<PriestEducationLevelResult>()];
                List<PriestEducationProgramResult> programs = [.. await grid.ReadAsync<PriestEducationProgramResult>()];
                List<LookupResult> stages = [.. await grid.ReadAsync<LookupResult>()];
                List<PriestParishOptionResult> parishes = [.. await grid.ReadAsync<PriestParishOptionResult>()];
                List<PriestMissionParishOptionResult> missionParishes = [.. await grid.ReadAsync<PriestMissionParishOptionResult>()];
                List<LookupResult> countries = [.. await grid.ReadAsync<LookupResult>()];
                List<StateLookupResult> states = [.. await grid.ReadAsync<StateLookupResult>()];
                List<LookupResult> roles = [.. await grid.ReadAsync<LookupResult>()];
                return new PriestOptionsResult
                {
                    BloodGroups = bloodGroups,
                    Prefixes = prefixes,
                    Designations = designations,
                    EducationLevels = levels,
                    EducationPrograms = programs,
                    FormationStages = stages,
                    Parishes = parishes,
                    MissionParishes = missionParishes,
                    Countries = countries,
                    States = states,
                    Roles = roles
                };
            }, CommandType.StoredProcedure);
            return options;
        }

        /// <summary>
        /// Reads the stored photo and signature file names of a pastor.
        /// </summary>
        /// <remarks>
        /// Purpose: Serve the photo or the signature.
        /// Request Flow: IPriestService.GetPhotoAsync() / GetSignatureAsync() -> IPriestRepository.GetFileNamesAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes UserContextData.DioceseId, so a person of another diocese is not found.
        /// Repository Interaction: Runs StoredProcedure.PersonFileManage with ActionId DefaultNumber.Five (get names) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The names, or null when the pastor is not found.
        /// </remarks>
        /// <param name="id">The pastor identifier.</param>
        /// <returns>The file names or null.</returns>
        public async Task<PriestFileNamesResult?> GetFileNamesAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Five, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            var names = await dapperHandler.QueryFirstOrDefaultAsync<PriestFileNamesResult>(StoredProcedure.PersonFileManage, parameters, CommandType.StoredProcedure);
            return names;
        }

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a pastor: the account, the profile, the sacraments, the education and formation rows and the posting, in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: IPriestService.AddPriestAsync() -> IPriestRepository.AddPriestAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.DioceseId and UserContextData.UserId as CreatedBy; the three lists travel as JSON; the password is passed as typed and encrypted by the procedure.
        /// Repository Interaction: Runs StoredProcedure.PersonManage with ActionId DefaultNumber.One (insert) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: The new identifier when positive, otherwise a PriestSaveStatus code.
        /// </remarks>
        /// <param name="input">The values of the new pastor.</param>
        /// <param name="password">The password to store, or null when the person has no sign-in access.</param>
        /// <returns>The new identifier or a negative code.</returns>
        public async Task<int> AddPriestAsync(PriestDTO input, string? password)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = PriestParameters.ForSave(input, (int)DefaultNumber.One, userContext.DioceseId, password);
            parameters.Add(Params.Common.RoleId, input.RoleId, DbType.Int32);
            parameters.Add(Params.Common.ParishId, input.ParishId, DbType.Int32);
            parameters.Add(Params.Priest.IsParishPriest, input.IsParishPriest, DbType.Boolean);
            parameters.Add(Params.Common.CreatedBy, userContext.UserId, DbType.Int32);
            int result = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.PersonManage, parameters, CommandType.StoredProcedure);
            return result;
        }

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a pastor's account, profile and tab lists. The role, the parish and the posting are not changed.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: IPriestService.UpdatePriestAsync() -> IPriestRepository.UpdatePriestAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.DioceseId and UserContextData.UserId as UpdatedBy; a null password keeps the stored one; a null list keeps the stored rows.
        /// Repository Interaction: Runs StoredProcedure.PersonManage with ActionId DefaultNumber.Two (update) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: A PriestSaveStatus.
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <param name="password">The new password, or null to keep the current one.</param>
        /// <returns>The outcome.</returns>
        public async Task<PriestSaveStatus> UpdatePriestAsync(PriestUpdateDTO input, string? password)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = PriestParameters.ForSave(input, (int)DefaultNumber.Two, userContext.DioceseId, password);
            parameters.Add(Params.Common.Id, input.Id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            int status = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.PersonManage, parameters, CommandType.StoredProcedure);
            return (PriestSaveStatus)status;
        }

        /// <summary>
        /// Records the stored photo file name of a pastor and returns the file it replaced.
        /// </summary>
        /// <remarks>
        /// Purpose: The photo upload of the form.
        /// Request Flow: IPriestService.SavePhotoAsync() -> IPriestRepository.SavePhotoNameAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes UserContextData.DioceseId and UserContextData.UserId as UpdatedBy.
        /// Repository Interaction: Runs StoredProcedure.PersonFileManage with ActionId DefaultNumber.One (set photo) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The result code and the replaced file name.
        /// </remarks>
        /// <param name="id">The pastor identifier.</param>
        /// <param name="storedName">The stored file name.</param>
        /// <returns>The outcome.</returns>
        public async Task<PriestFileOutcomeResult> SavePhotoNameAsync(int id, string storedName)
        {
            ArgumentNullException.ThrowIfNull(storedName);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.FileName, storedName, DbType.String, size: PriestLimits.StoredFileNameMaxLength);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QueryFirstOrDefaultAsync<PriestFileOutcomeResult>(StoredProcedure.PersonFileManage, parameters, CommandType.StoredProcedure);
            return outcome ?? new PriestFileOutcomeResult();
        }

        /// <summary>
        /// Records the stored signature file name of a pastor and returns the file it replaced.
        /// </summary>
        /// <remarks>
        /// Purpose: The signature upload of the form.
        /// Request Flow: IPriestService.SaveSignatureAsync() -> IPriestRepository.SaveSignatureNameAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes UserContextData.DioceseId and UserContextData.UserId as UpdatedBy.
        /// Repository Interaction: Runs StoredProcedure.PersonFileManage with ActionId DefaultNumber.Two (set signature) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The result code and the replaced file name.
        /// </remarks>
        /// <param name="id">The pastor identifier.</param>
        /// <param name="storedName">The stored file name.</param>
        /// <returns>The outcome.</returns>
        public async Task<PriestFileOutcomeResult> SaveSignatureNameAsync(int id, string storedName)
        {
            ArgumentNullException.ThrowIfNull(storedName);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.FileName, storedName, DbType.String, size: PriestLimits.StoredFileNameMaxLength);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QueryFirstOrDefaultAsync<PriestFileOutcomeResult>(StoredProcedure.PersonFileManage, parameters, CommandType.StoredProcedure);
            return outcome ?? new PriestFileOutcomeResult();
        }

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes a pastor (soft delete of the account and the profile).
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: IPriestService.DeletePriestAsync() -> IPriestRepository.DeletePriestAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes UserContextData.DioceseId and UserContextData.UserId as UpdatedBy; a pastor of a parish, a parish clergy member or a vicar is refused (Referred).
        /// Repository Interaction: Runs StoredProcedure.PersonManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: A PriestSaveStatus.
        /// </remarks>
        /// <param name="id">The pastor identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<PriestSaveStatus> DeletePriestAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            int status = await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.PersonManage, parameters, CommandType.StoredProcedure);
            return (PriestSaveStatus)status;
        }

        /// <summary>
        /// Clears the photo file name of a pastor and returns the file to remove.
        /// </summary>
        /// <remarks>
        /// Purpose: The photo removal of the form.
        /// Request Flow: IPriestService.DeletePhotoAsync() -> IPriestRepository.ClearPhotoNameAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes UserContextData.DioceseId and UserContextData.UserId as UpdatedBy.
        /// Repository Interaction: Runs StoredProcedure.PersonFileManage with ActionId DefaultNumber.Three (clear photo) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The result code and the removed file name.
        /// </remarks>
        /// <param name="id">The pastor identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<PriestFileOutcomeResult> ClearPhotoNameAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QueryFirstOrDefaultAsync<PriestFileOutcomeResult>(StoredProcedure.PersonFileManage, parameters, CommandType.StoredProcedure);
            return outcome ?? new PriestFileOutcomeResult();
        }

        /// <summary>
        /// Clears the signature file name of a pastor and returns the file to remove.
        /// </summary>
        /// <remarks>
        /// Purpose: The signature removal of the form.
        /// Request Flow: IPriestService.DeleteSignatureAsync() -> IPriestRepository.ClearSignatureNameAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes UserContextData.DioceseId and UserContextData.UserId as UpdatedBy.
        /// Repository Interaction: Runs StoredProcedure.PersonFileManage with ActionId DefaultNumber.Four (clear signature) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The result code and the removed file name.
        /// </remarks>
        /// <param name="id">The pastor identifier.</param>
        /// <returns>The outcome.</returns>
        public async Task<PriestFileOutcomeResult> ClearSignatureNameAsync(int id)
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Four, DbType.Int32);
            parameters.Add(Params.Common.DioceseId, userContext.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.Id, id, DbType.Int32);
            parameters.Add(Params.Common.UpdatedBy, userContext.UserId, DbType.Int32);
            var outcome = await dapperHandler.QueryFirstOrDefaultAsync<PriestFileOutcomeResult>(StoredProcedure.PersonFileManage, parameters, CommandType.StoredProcedure);
            return outcome ?? new PriestFileOutcomeResult();
        }

        #endregion DELETE Methods
    }
}
