namespace CatholicConnect.Donor.Infrastructure.Repositories.SurveySetting
{
    /// <summary>
    /// Dapper (SQL Server) implementation of ISurveySettingRepository for the Donor microservice.
    /// Infrastructure Responsibility:
    /// - Runs Donor.usp_SurveySetting_Manage through IDapperHandler with the names of Params; the organisation and the role are the token's
    ///   (legacy save-survey-setting took the organisation from the browser, defect 1).
    /// </summary>
    public class SurveySettingRepository(IDapperHandler dapperHandler, UserContextData userContext): ISurveySettingRepository
    {
        #region GET Methods

        /// <summary>
        /// Returns the organisation's settings (no row = both enabled).
        /// </summary>
        /// <remarks>
        /// Purpose: The Survey Settings page (legacy: a GET that created a row with both disabled on every first load, defect 15).
        /// Request Flow: SurveySettingService -> SurveySettingRepository.GetAsync() -> Donor.usp_SurveySetting_Manage.
        /// Validation Details: None.
        /// Business Logic: Passes the token's organisation.
        /// Repository Interaction: Donor.usp_SurveySetting_Manage ActionId 1 (DefaultNumber.One).
        /// Response Details: The settings.
        /// </remarks>
        /// <returns>The settings.</returns>
        public async Task<SurveySettingResult> GetAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.One, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.OrgId, userContext.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            var row = await dapperHandler.QuerySingleAsync<SurveySettingResult>(StoredProcedure.SurveySettingManage, parameters, CommandType.StoredProcedure);
            return row;
        }

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Saves the organisation's settings.
        /// </summary>
        /// <remarks>
        /// Purpose: Update of the Survey Settings page.
        /// Request Flow: SurveySettingService -> SurveySettingRepository.SaveAsync() -> Donor.usp_SurveySetting_Manage.
        /// Validation Details: None; SurveySettingDTOValidator ran before the action.
        /// Business Logic: Passes the token's organisation and role and the two switches.
        /// Repository Interaction: Donor.usp_SurveySetting_Manage ActionId 2 (DefaultNumber.Two).
        /// Response Details: The outcome row.
        /// </remarks>
        /// <param name="input">The two switches.</param>
        /// <returns>The outcome row.</returns>
        public async Task<OutcomeResult> SaveAsync(SurveySettingDTO input)
        {
            ArgumentNullException.ThrowIfNull(input);
            var parameters = new DynamicParameters();
            parameters.Add(Params.Common.ActionId, (int)DefaultNumber.Two, DbType.Int32);
            parameters.Add(Params.Common.UserId, userContext.UserId, DbType.Int32);
            parameters.Add(Params.Common.OrgId, userContext.OrganizationId, DbType.Int32);
            parameters.Add(Params.Common.RoleId, userContext.RoleId, DbType.Int32);
            parameters.Add(Params.SurveySetting.IsDefaultEnabled, input.IsDefaultEnabled, DbType.Boolean);
            parameters.Add(Params.SurveySetting.IsEventEnabled, input.IsEventEnabled, DbType.Boolean);
            var outcome = await dapperHandler.QuerySingleAsync<OutcomeResult>(StoredProcedure.SurveySettingManage, parameters, CommandType.StoredProcedure);
            return outcome;
        }

        #endregion PUT Methods
    }
}
