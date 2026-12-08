namespace CatholicConnect.JobPortal.Infrastructure.Repositories.Preference
{
    /// <summary>
    /// Dapper implementation of IPreferenceRepository: JobPortal.usp_Preference_Manage on optionccom_parish. The account is always UserContextData.UserId.
    /// </summary>
    public class PreferenceRepository(IDapperHandler dapperHandler, UserContextData userContext): IPreferenceRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the preference set and the form options.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_Preference_Manage with ActionId 1 (DefaultNumber.One) through QueryMultipleAsync: the flags, the employment type
        /// ids, the workplace type ids, the places, the employment types, the workplace types.
        /// </remarks>
        /// <returns>The preferences, or null when the account is not a current Job Seeker (no flags row).</returns>
        public async Task<PreferencesResult?> GetPreferencesAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.PreferenceManage, parameters, async grid =>
            {
                var flags = await grid.ReadFirstOrDefaultAsync<PreferenceFlagsResult>();
                var preferences = new PreferencesResult
                {
                    OpenToWork = flags?.OpenToWork ?? false,
                    IsAdult = flags?.IsAdult ?? false,
                    EmploymentTypeIds = [.. await grid.ReadAsync<int>()],
                    WorkplaceTypeIds = [.. await grid.ReadAsync<int>()],
                    Places = [.. await grid.ReadAsync<PreferencePlaceResult>()],
                    Options = new PreferenceOptionsResult
                    {
                        EmploymentTypes = [.. await grid.ReadAsync<OptionResult>()],
                        WorkplaceTypes = [.. await grid.ReadAsync<OptionResult>()]
                    }
                };
                return flags is null ? null : preferences;
            }, CommandType.StoredProcedure);
        }

        /// <summary>
        /// Reads one page of the place picker.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_Preference_Manage with ActionId 3 (DefaultNumber.Three) through QueryMultipleAsync: the page, then the total count.
        /// </remarks>
        /// <param name="query">The kind of place, the optional diocese, the paging and the search.</param>
        /// <returns>The page.</returns>
        public async Task<PagedResult<PreferencePlaceResult>> GetPreferencePlacesAsync(PreferencePlaceQueryDTO query)
        {
            ArgumentNullException.ThrowIfNull(query);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Three, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.PlaceKind, query.PlaceKind, DbType.Byte);
            parameters.Add(Params.Common.DioceseId, query.DioceseId, DbType.Int32);
            parameters.Add(Params.Common.PageNumber, query.PageNumber, DbType.Int32);
            parameters.Add(Params.Common.PageSize, query.PageSize, DbType.Int32);
            parameters.Add(Params.Common.Search, query.Search, DbType.String, size: Constant.Paging.MaxSearchLength);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.PreferenceManage, parameters, async grid => new PagedResult<PreferencePlaceResult>
            {
                Items = [.. await grid.ReadAsync<PreferencePlaceResult>()],
                TotalCount = await grid.ReadSingleAsync<int>(),
                PageNumber = query.PageNumber,
                PageSize = query.PageSize
            }, CommandType.StoredProcedure);
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the whole preference set.
        /// </summary>
        /// <remarks>
        /// Repository Interaction: JobPortal.usp_Preference_Manage with ActionId 2 (DefaultNumber.Two); the lists travel as JSON arrays.
        /// </remarks>
        /// <param name="input">The types, the places and Open to Work.</param>
        /// <returns>The outcome (SeekerStatus).</returns>
        public async Task<SeekerResult> SavePreferencesAsync(PreferencesDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.AccountId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.EmploymentTypeIds, input.EmploymentTypesJson(), DbType.String, size: JobLimits.SqlMaxSize);
            parameters.Add(Params.Common.WorkplaceTypeIds, input.WorkplaceTypesJson(), DbType.String, size: JobLimits.SqlMaxSize);
            parameters.Add(Params.Common.Places, input.PlacesJson(), DbType.String, size: JobLimits.SqlMaxSize);
            parameters.Add(Params.Preference.OpenToWork, input.OpenToWork, DbType.Boolean);
            return await dapperHandler.QuerySingleAsync<SeekerResult>(StoredProcedure.PreferenceManage, parameters, CommandType.StoredProcedure);
        }

        #endregion PUT Methods
    }
}
