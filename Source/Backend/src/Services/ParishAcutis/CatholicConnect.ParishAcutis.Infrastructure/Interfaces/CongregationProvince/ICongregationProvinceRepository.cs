namespace CatholicConnect.ParishAcutis.Infrastructure.Interfaces.CongregationProvince
{
    /// <summary>
    /// Repository interface for the provinces of the congregation master of the ParishAcutis microservice.
    /// Repository Responsibility:
    /// - Declares the dbo.usp_CongregationProvince_Manage calls used by CongregationProvinceService; only Result DTOs leave this layer.
    /// </summary>
    public interface ICongregationProvinceRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the provinces of a congregation.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Provinces tab of the congregation form.
        /// Request Flow: ICongregationProvinceService.GetProvinceListAsync() -> ICongregationProvinceRepository.GetProvinceListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the congregation, paging, search and sort as given; page and total count in one round trip.
        /// Repository Interaction: Runs StoredProcedure.CongregationProvinceManage with ActionId DefaultNumber.Five (get list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of CongregationProvinceListResult.
        /// </remarks>
        /// <param name="query">The congregation, paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<CongregationProvinceListResult>> GetProvinceListAsync(CongregationProvinceQueryDTO query);

        /// <summary>
        /// Reads one province with the name of its congregation.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the province form.
        /// Request Flow: ICongregationProvinceService.GetProvinceByIdAsync() -> ICongregationProvinceRepository.GetProvinceByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A deleted province, or one of a deleted congregation, is not found.
        /// Repository Interaction: Runs StoredProcedure.CongregationProvinceManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The province, or null.
        /// </remarks>
        /// <param name="id">The province identifier.</param>
        /// <returns>The province or null.</returns>
        Task<CongregationProvinceResult?> GetProvinceByIdAsync(int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a province to a congregation.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form of the Provinces tab.
        /// Request Flow: ICongregationProvinceService.AddProvinceAsync() -> ICongregationProvinceRepository.AddProvinceAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.UserId as CreatedBy; the procedure checks the congregation, the name, the country and the state.
        /// Repository Interaction: Runs StoredProcedure.CongregationProvinceManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The new identifier, or a negative CongregationProvinceSaveStatus.
        /// </remarks>
        /// <param name="input">The congregation and the values of the new province.</param>
        /// <returns>The outcome of the insert.</returns>
        Task<int> AddProvinceAsync(CongregationProvinceDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a province.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form of the Provinces tab.
        /// Request Flow: ICongregationProvinceService.UpdateProvinceAsync() -> ICongregationProvinceRepository.UpdateProvinceAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.UserId as UpdatedBy; the congregation of a province never changes.
        /// Repository Interaction: Runs StoredProcedure.CongregationProvinceManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: A CongregationProvinceSaveStatus.
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>The outcome of the update.</returns>
        Task<int> UpdateProvinceAsync(CongregationProvinceUpdateDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) a province.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the Provinces tab.
        /// Request Flow: ICongregationProvinceService.DeleteProvinceAsync() -> ICongregationProvinceRepository.DeleteProvinceAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes UserContextData.UserId as UpdatedBy; the procedure refuses while a diocese uses the province.
        /// Repository Interaction: Runs StoredProcedure.CongregationProvinceManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: A CongregationProvinceSaveStatus.
        /// </remarks>
        /// <param name="id">The province identifier.</param>
        /// <returns>The outcome of the delete.</returns>
        Task<int> DeleteProvinceAsync(int id);

        #endregion DELETE Methods
    }
}
