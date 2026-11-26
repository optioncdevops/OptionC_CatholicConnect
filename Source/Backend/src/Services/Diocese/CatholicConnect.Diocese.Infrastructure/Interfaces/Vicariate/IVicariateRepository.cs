namespace CatholicConnect.Diocese.Infrastructure.Interfaces.Vicariate
{
    /// <summary>
    /// Repository interface for the vicariates of the Diocese microservice.
    /// Repository Responsibility:
    /// - Declares the calls of Diocese.usp_Vicariate_Manage used by VicariateService; every call is limited to the signed-in user's diocese.
    /// </summary>
    public interface IVicariateRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the diocese's vicariates.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the vicariate list.
        /// Request Flow: IVicariateService.GetVicariateListAsync() -> IVicariateRepository.GetVicariateListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Paging, search and sort as given; the diocese is UserContextData.DioceseId.
        /// Repository Interaction: Runs StoredProcedure.VicariateManage with ActionId DefaultNumber.Five (get list): the page, then the total count.
        /// Response Details: A PagedResult of VicariateBaseResult.
        /// </remarks>
        /// <param name="query">Paging, search and sort values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<VicariateBaseResult>> GetVicariateListAsync(VicariateQueryDTO query);

        /// <summary>
        /// Reads one vicariate of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the vicariate edit form.
        /// Request Flow: IVicariateService.GetVicariateByIdAsync() -> IVicariateRepository.GetVicariateByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A vicariate of another diocese is not found.
        /// Repository Interaction: Runs StoredProcedure.VicariateManage with ActionId DefaultNumber.Four (get by id).
        /// Response Details: The vicariate, or null.
        /// </remarks>
        /// <param name="id">The vicariate identifier.</param>
        /// <returns>The vicariate or null.</returns>
        Task<VicariateResult?> GetVicariateByIdAsync(int id);

        /// <summary>
        /// Reads the lists of the vicariate form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Vicar General list and tell the form whether the Id is typed or generated.
        /// Request Flow: IVicariateService.GetVicariateOptionsAsync() -> IVicariateRepository.GetVicariateOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The vicars are the active pastors, associate and assistant pastors of the diocese.
        /// Repository Interaction: Runs StoredProcedure.VicariateManage with ActionId DefaultNumber.Six (form lists, two result sets).
        /// Response Details: The vicars and the code setting.
        /// </remarks>
        /// <returns>The lists of the form.</returns>
        Task<VicariateOptionsResult> GetVicariateOptionsAsync();

        /// <summary>
        /// Reads the parishes that can be added to one vicariate of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the picker of "Add Parish To The Vicariate" on the vicariate edit page.
        /// Request Flow: IVicariateService.GetVicariateParishOptionsAsync() -> IVicariateRepository.GetVicariateParishOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The live main parishes of UserContextData.DioceseId that are not in the vicariate; empty when the vicariate is not one of the diocese.
        /// Repository Interaction: Runs StoredProcedure.VicariateManage with ActionId DefaultNumber.Seven.
        /// Response Details: The parishes ordered by name.
        /// </remarks>
        /// <param name="id">The vicariate identifier.</param>
        /// <returns>The parishes that can be added.</returns>
        Task<List<VicariateParishOptionResult>> GetVicariateParishOptionsAsync(int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a vicariate to the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: IVicariateService.AddVicariateAsync() -> IVicariateRepository.AddVicariateAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; the procedure checks the duplicates, the vicar and the code.
        /// Business Logic: Stamps CreatedBy with UserContextData.UserId; the diocese is UserContextData.DioceseId.
        /// Repository Interaction: Runs StoredProcedure.VicariateManage with ActionId DefaultNumber.One (insert).
        /// Response Details: The new identifier (positive) or a negative VicariateSaveStatus.
        /// </remarks>
        /// <param name="input">The values of the new vicariate.</param>
        /// <returns>The new identifier, or a negative status.</returns>
        Task<int> AddVicariateAsync(VicariateDTO input);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a vicariate of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: IVicariateService.UpdateVicariateAsync() -> IVicariateRepository.UpdateVicariateAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; the procedure checks the duplicates and the vicar.
        /// Business Logic: Stamps UpdatedBy with UserContextData.UserId; a vicariate of another diocese is not found.
        /// Repository Interaction: Runs StoredProcedure.VicariateManage with ActionId DefaultNumber.Two (update).
        /// Response Details: A VicariateSaveStatus.
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <returns>The result code of the procedure.</returns>
        Task<VicariateSaveStatus> UpdateVicariateAsync(VicariateUpdateDTO input);

        /// <summary>
        /// Adds parishes of the diocese to a vicariate.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the picker of "Add Parish To The Vicariate".
        /// Request Flow: IVicariateService.AddParishesToVicariateAsync() -> IVicariateRepository.AddParishesToVicariateAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; the procedure checks the vicariate and every parish against the diocese.
        /// Business Logic: Stamps UpdatedBy of the parishes with UserContextData.UserId; the diocese is UserContextData.DioceseId.
        /// Repository Interaction: Runs StoredProcedure.VicariateManage with ActionId DefaultNumber.Eight (the parish ids as a JSON array).
        /// Response Details: VicariateSaveStatus.Done, NotFound, InvalidParish or ParishInOtherVicariate (a parish already in another vicariate is not moved).
        /// </remarks>
        /// <param name="input">The vicariate and the parishes to add.</param>
        /// <returns>The result code of the procedure.</returns>
        Task<VicariateSaveStatus> AddParishesToVicariateAsync(VicariateParishDTO input);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) a vicariate of the diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: IVicariateService.DeleteVicariateAsync() -> IVicariateRepository.DeleteVicariateAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Stamps UpdatedBy with UserContextData.UserId; a vicariate of another diocese is not found.
        /// Repository Interaction: Runs StoredProcedure.VicariateManage with ActionId DefaultNumber.Three (delete).
        /// Response Details: VicariateSaveStatus.Done or NotFound.
        /// </remarks>
        /// <param name="id">The vicariate identifier.</param>
        /// <returns>The result code of the procedure.</returns>
        Task<VicariateSaveStatus> DeleteVicariateAsync(int id);

        #endregion DELETE Methods
    }
}
