namespace CatholicConnect.ParishAcutis.Infrastructure.Interfaces.Diocese
{
    /// <summary>
    /// Repository interface for the Acutis diocese administration of the ParishAcutis microservice.
    /// Repository Responsibility:
    /// - Declares the ParishAcutis.usp_Diocese_Manage calls used by DioceseService; only Result DTOs leave this layer and no password or hash is ever read.
    /// </summary>
    public interface IDioceseRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the dioceses.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the diocese list.
        /// Request Flow: IDioceseService.GetDioceseListAsync() -> IDioceseRepository.GetDioceseListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes paging, search, sort and the closed filter as given and reads the page and the total count in one round trip.
        /// Repository Interaction: Runs StoredProcedure.DioceseManage with ActionId DefaultNumber.Five (get list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of DioceseListResult.
        /// </remarks>
        /// <param name="query">Paging, search, sort and filter values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<DioceseListResult>> GetDioceseListAsync(DioceseQueryDTO query);

        /// <summary>
        /// Reads one diocese with its administrator's name, gender and e-mail.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the diocese edit form.
        /// Request Flow: IDioceseService.GetDioceseByIdAsync() -> IDioceseRepository.GetDioceseByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A deleted diocese is not found; no password, hash or account identifier is read.
        /// Repository Interaction: Runs StoredProcedure.DioceseManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The diocese, or null.
        /// </remarks>
        /// <param name="id">The diocese identifier.</param>
        /// <returns>The diocese or null.</returns>
        Task<DioceseResult?> GetDioceseByIdAsync(int id);

        /// <summary>
        /// Reads the country and state lists of the diocese form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the country and state selects of the diocese form.
        /// Request Flow: IDioceseService.GetDioceseOptionsAsync() -> IDioceseRepository.GetDioceseOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The active countries and every active state with its country; bounded lists returned whole.
        /// Repository Interaction: Runs StoredProcedure.DioceseManage with ActionId DefaultNumber.Six (options) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The countries and the states.
        /// </remarks>
        /// <returns>The form lists.</returns>
        Task<DioceseOptionsResult> GetDioceseOptionsAsync();

        /// <summary>
        /// Reads one page of the portal users of a diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Diocese Users list.
        /// Request Flow: IDioceseService.GetDioceseUsersAsync() -> IDioceseRepository.GetDioceseUsersAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the diocese, paging, search and sort as given; no password column is read. A diocese that does not exist or is deleted gives null.
        /// Repository Interaction: Runs StoredProcedure.DioceseManage with ActionId DefaultNumber.Seven (users of a diocese) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The page, the total count and the diocese name, or null.
        /// </remarks>
        /// <param name="query">The diocese, paging, search and sort values.</param>
        /// <returns>The page or null.</returns>
        Task<DioceseUserPageResult?> GetDioceseUsersAsync(DioceseUserQueryDTO query);

        /// <summary>
        /// Reads the stored logo file name of a diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Let the service find the logo file to hand out.
        /// Request Flow: IDioceseService.GetDioceseLogoAsync() -> IDioceseRepository.GetLogoFileNameAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A deleted diocese and a diocese without a logo give null.
        /// Repository Interaction: Runs StoredProcedure.DioceseManage with ActionId DefaultNumber.Eight (logo file name) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The file name, or null.
        /// </remarks>
        /// <param name="id">The diocese identifier.</param>
        /// <returns>The file name or null.</returns>
        Task<string?> GetLogoFileNameAsync(int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a diocese, its administrator account, its settings row and its default rights in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: IDioceseService.AddDioceseAsync() -> IDioceseRepository.AddDioceseAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.UserId as CreatedBy; the procedure makes the administrator account (role 1, Diocese portal access) with the given hash.
        /// Repository Interaction: Runs StoredProcedure.DioceseManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new identifier, or a negative DioceseSaveStatus.
        /// </remarks>
        /// <param name="input">The values of the new diocese and its administrator.</param>
        /// <param name="passwordHash">The hash of the administrator's password (HashEncryption.HashPassword output).</param>
        /// <param name="logoFileName">The server-chosen name of the stored logo, or null.</param>
        /// <returns>The outcome of the insert.</returns>
        Task<DioceseSaveResult> AddDioceseAsync(DioceseDTO input, string passwordHash, string? logoFileName);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a diocese and its administrator account in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: IDioceseService.UpdateDioceseAsync() -> IDioceseRepository.UpdateDioceseAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.UserId as UpdatedBy; the procedure changes only what the form edits and the password only when a hash is given.
        /// Repository Interaction: Runs StoredProcedure.DioceseManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a DioceseSaveStatus and the logo file to remove.
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <param name="passwordHash">The hash of a new administrator password, or null to keep the current one.</param>
        /// <param name="logoFileName">The server-chosen name of a new stored logo, or null to keep (or remove) the current one.</param>
        /// <returns>The outcome of the update.</returns>
        Task<DioceseSaveResult> UpdateDioceseAsync(DioceseUpdateDTO input, string? passwordHash, string? logoFileName);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) a diocese and its administrator account.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: IDioceseService.DeleteDioceseAsync() -> IDioceseRepository.DeleteDioceseAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes UserContextData.UserId as UpdatedBy; the procedure refuses while parishes, vicariates or other users exist.
        /// Repository Interaction: Runs StoredProcedure.DioceseManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a DioceseSaveStatus and the logo file to remove.
        /// </remarks>
        /// <param name="id">The diocese identifier.</param>
        /// <returns>The outcome of the delete.</returns>
        Task<DioceseSaveResult> DeleteDioceseAsync(int id);

        #endregion DELETE Methods
    }
}
