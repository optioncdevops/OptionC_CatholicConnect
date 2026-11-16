namespace CatholicConnect.ParishAcutis.Infrastructure.Interfaces.Parish
{
    /// <summary>
    /// Repository interface for the Acutis parish administration of the ParishAcutis microservice.
    /// Repository Responsibility:
    /// - Declares the ParishAcutis.usp_Parish_Manage calls used by ParishService; only Result DTOs leave this layer and no password or hash is ever read.
    /// </summary>
    public interface IParishRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads one page of the main parishes of every diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the parish list.
        /// Request Flow: IParishService.GetParishListAsync() -> IParishRepository.GetParishListAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes paging, search, sort and the diocese filter as given and reads the page and the total count in one round trip.
        /// Repository Interaction: Runs StoredProcedure.ParishManage with ActionId DefaultNumber.Five (get list) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: A PagedResult of ParishListResult.
        /// </remarks>
        /// <param name="query">Paging, search, sort and filter values.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<ParishListResult>> GetParishListAsync(ParishQueryDTO query);

        /// <summary>
        /// Reads one parish with its administrator's name, gender and e-mail.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the parish edit form.
        /// Request Flow: IParishService.GetParishByIdAsync() -> IParishRepository.GetParishByIdAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A deleted parish and a mission parish are not found; no password, hash or account identifier is read.
        /// Repository Interaction: Runs StoredProcedure.ParishManage with ActionId DefaultNumber.Four (get by id) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The parish, or null.
        /// </remarks>
        /// <param name="id">The parish identifier.</param>
        /// <returns>The parish or null.</returns>
        Task<ParishResult?> GetParishByIdAsync(int id);

        /// <summary>
        /// Reads the lists of the parish form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the diocese, country, state, pastor and clergy selects of the parish form.
        /// Request Flow: IParishService.GetParishOptionsAsync() -> IParishRepository.GetParishOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The dioceses, the active countries and every active state; the free pastors and the possible clergy of the chosen diocese only.
        /// Repository Interaction: Runs StoredProcedure.ParishManage with ActionId DefaultNumber.Six (form options) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The five lists.
        /// </remarks>
        /// <param name="dioceseId">The diocese whose pastors and clergy are listed, or null for none.</param>
        /// <returns>The form lists.</returns>
        Task<ParishOptionsResult> GetParishOptionsAsync(int? dioceseId);

        /// <summary>
        /// Reads one page of the accounts of a parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Parish Users list.
        /// Request Flow: IParishService.GetParishUsersAsync() -> IParishRepository.GetParishUsersAsync() -> SQL Server.
        /// Validation Details: None; the query DTO was validated before the action ran.
        /// Business Logic: Passes the parish, paging, search and sort as given; no password column is read. A parish that does not exist or is deleted gives null.
        /// Repository Interaction: Runs StoredProcedure.ParishManage with ActionId DefaultNumber.Seven (users of a parish) through IDapperHandler.QueryMultipleAsync.
        /// Response Details: The page, the total count and the parish and diocese names, or null.
        /// </remarks>
        /// <param name="query">The parish, paging, search and sort values.</param>
        /// <returns>The page or null.</returns>
        Task<ParishUserPageResult?> GetParishUsersAsync(ParishUserQueryDTO query);

        /// <summary>
        /// Reads the stored logo file name of a parish.
        /// </summary>
        /// <remarks>
        /// Purpose: Let the service find the logo file to hand out.
        /// Request Flow: IParishService.GetParishLogoAsync() -> IParishRepository.GetLogoFileNameAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: A deleted parish and a parish without a logo give null.
        /// Repository Interaction: Runs StoredProcedure.ParishManage with ActionId DefaultNumber.Eight (logo file name) through IDapperHandler.QueryFirstOrDefaultAsync.
        /// Response Details: The file name, or null.
        /// </remarks>
        /// <param name="id">The parish identifier.</param>
        /// <returns>The file name or null.</returns>
        Task<string?> GetLogoFileNameAsync(int id);

        #endregion GET Methods

        #region POST Methods

        /// <summary>
        /// Adds a parish, its administrator account and its clergy in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the add form.
        /// Request Flow: IParishService.AddParishAsync() -> IParishRepository.AddParishAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.UserId as CreatedBy; the procedure makes the administrator account (role 1, no Diocese portal access) with the given hash.
        /// Repository Interaction: Runs StoredProcedure.ParishManage with ActionId DefaultNumber.One (insert) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: the new identifier, or a negative ParishSaveStatus.
        /// </remarks>
        /// <param name="input">The values of the new parish and its administrator.</param>
        /// <param name="password">The administrator's password as typed; the procedure encrypts it (dbo.usp_Password_Encrypt).</param>
        /// <param name="logoFileName">The server-chosen name of the stored logo, or null.</param>
        /// <returns>The outcome of the insert.</returns>
        Task<ParishSaveResult> AddParishAsync(ParishDTO input, string password, string? logoFileName);

        #endregion POST Methods

        #region PUT Methods

        /// <summary>
        /// Updates a parish and its administrator account in one transaction.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the edit form.
        /// Request Flow: IParishService.UpdateParishAsync() -> IParishRepository.UpdateParishAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only.
        /// Business Logic: Passes UserContextData.UserId as UpdatedBy; the procedure changes only what the form edits (the state and the registration switch included)
        /// and the password only when a hash is given; the administrator account is found through the parish.
        /// Repository Interaction: Runs StoredProcedure.ParishManage with ActionId DefaultNumber.Two (update) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a ParishSaveStatus and the logo file to remove.
        /// </remarks>
        /// <param name="input">The identifier and the new values.</param>
        /// <param name="password">A new administrator password as typed, or null to keep the current one.</param>
        /// <param name="logoFileName">The server-chosen name of a new stored logo, or null to keep (or remove) the current one.</param>
        /// <returns>The outcome of the update.</returns>
        Task<ParishSaveResult> UpdateParishAsync(ParishUpdateDTO input, string? password, string? logoFileName);

        #endregion PUT Methods

        #region DELETE Methods

        /// <summary>
        /// Deletes (soft delete) a parish and its administrator account.
        /// </summary>
        /// <remarks>
        /// Purpose: The delete action of the list.
        /// Request Flow: IParishService.DeleteParishAsync() -> IParishRepository.DeleteParishAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: Passes UserContextData.UserId as UpdatedBy; the procedure refuses while mission parishes, a pastor or clergy, other accounts, or families or members exist.
        /// Repository Interaction: Runs StoredProcedure.ParishManage with ActionId DefaultNumber.Three (delete) through IDapperHandler.QuerySingleAsync.
        /// Response Details: The outcome row: a ParishSaveStatus and the logo file to remove.
        /// </remarks>
        /// <param name="id">The parish identifier.</param>
        /// <returns>The outcome of the delete.</returns>
        Task<ParishSaveResult> DeleteParishAsync(int id);

        #endregion DELETE Methods
    }
}
