namespace CatholicConnect.Seminary.Infrastructure.Repositories.SeminaryProfile
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ISeminaryProfileRepository for the Seminary microservice.
    /// Infrastructure Responsibility:
    /// - Calls Seminary.usp_SeminaryProfile_Manage through IDapperHandler with the seminary and the caller of the token (UserContextData); only Result DTOs leave this layer.
    /// </summary>
    public class SeminaryProfileRepository(IDapperHandler dapperHandler, UserContextData userContext): ISeminaryProfileRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the entered seminary with its stages.
        /// </summary>
        /// <remarks>
        /// Purpose: Seminary Profile.
        /// Request Flow: SeminaryProfileService.GetAsync() -> SeminaryProfileRepository.GetAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The seminary of the token; result 1 the seminary, result 2 its stage ids.
        /// Repository Interaction: Runs StoredProcedure.SeminaryProfileManage with ActionId DefaultNumber.One through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The seminary, or null.
        /// </remarks>
        /// <returns>The seminary, or null.</returns>
        public async Task<SeminaryProfileResult?> GetAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            return await dapperHandler.QueryMultipleAsync(StoredProcedure.SeminaryProfileManage, parameters, async grid =>
            {
                var seminary = await grid.ReadFirstOrDefaultAsync<SeminaryProfileResult>();
                var stages = (await grid.ReadAsync<int>()).ToList();
                seminary?.StageIds = stages;
                return seminary;
            }, CommandType.StoredProcedure);
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Changes the details of the entered seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: Seminary Profile > Save.
        /// Request Flow: SeminaryProfileService.UpdateAsync() -> SeminaryProfileRepository.UpdateAsync() -> SQL Server.
        /// Validation Details: SeminaryProfileDTOValidator ran before the action.
        /// Business Logic: The seminary and UpdatedBy come from the token; the stages travel as "1,2,3".
        /// Repository Interaction: Runs StoredProcedure.SeminaryProfileManage with ActionId DefaultNumber.Two through IDapperHandler.ExecuteScalarAsync.
        /// Response Details: 1, or a negative result code.
        /// </remarks>
        /// <param name="input">The details.</param>
        /// <returns>1 or a negative result code.</returns>
        public async Task<int> UpdateAsync(SeminaryProfileDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.SeminaryId, userContext.SeminaryId, DbType.Int32);
            parameters.Add(Params.Common.Name, input.Name.Trim(), DbType.String, size: SetupLimits.SeminaryNameMaxLength);
            parameters.Add(Params.SeminaryProfile.Abbreviation, input.Abbreviation?.Trim(), DbType.String, size: SetupLimits.AbbreviationMaxLength);
            parameters.Add(Params.SeminaryProfile.SeminaryType, input.SeminaryType, DbType.Byte);
            parameters.Add(Params.Common.StageIds, string.Join(',', input.StageIds), DbType.String, size: SetupLimits.StageIdsMaxLength);
            parameters.Add(Params.SeminaryProfile.EstablishedOn, input.EstablishedOn, DbType.Date);
            parameters.Add(Params.Common.AddressLine1, input.AddressLine1?.Trim(), DbType.String, size: SetupLimits.AddressMaxLength);
            parameters.Add(Params.Common.AddressLine2, input.AddressLine2?.Trim(), DbType.String, size: SetupLimits.AddressMaxLength);
            parameters.Add(Params.Common.City, input.City.Trim(), DbType.String, size: SetupLimits.CityMaxLength);
            parameters.Add(Params.SeminaryProfile.County, input.County?.Trim(), DbType.String, size: SetupLimits.CityMaxLength);
            parameters.Add(Params.Common.StateId, input.StateId, DbType.Int32);
            parameters.Add(Params.Common.ZipCode, input.ZipCode?.Trim(), DbType.String, size: SetupLimits.ZipMaxLength);
            parameters.Add(Params.Common.CountryId, input.CountryId, DbType.Int32);
            parameters.Add(Params.SeminaryProfile.Phone, input.Phone?.Trim(), DbType.String, size: SetupLimits.PhoneMaxLength);
            parameters.Add(Params.SeminaryProfile.Fax, input.Fax?.Trim(), DbType.String, size: SetupLimits.PhoneMaxLength);
            parameters.Add(Params.Common.Email, input.Email.Trim(), DbType.String, size: SetupLimits.SeminaryEmailMaxLength);
            parameters.Add(Params.SeminaryProfile.Website, input.Website?.Trim(), DbType.String, size: SetupLimits.SeminaryEmailMaxLength);
            parameters.Add(Params.SeminaryProfile.AcademicYearStartMonth, input.AcademicYearStartMonth, DbType.Byte);
            parameters.Add(Params.SeminaryProfile.CurrentAcademicYear, input.CurrentAcademicYear.Trim(), DbType.String, size: SetupLimits.AcademicYearMaxLength);
            return await dapperHandler.ExecuteScalarAsync<int>(StoredProcedure.SeminaryProfileManage, parameters, CommandType.StoredProcedure);
        }

        #endregion PUT Methods
    }
}
