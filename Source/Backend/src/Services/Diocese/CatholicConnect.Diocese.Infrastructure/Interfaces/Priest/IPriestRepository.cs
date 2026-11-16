namespace CatholicConnect.Diocese.Infrastructure.Interfaces.Priest
{
    /// <summary>
    /// Repository interface for the Pastors screens of the Diocese microservice.
    /// Repository Responsibility:
    /// - Declares the Diocese.usp_Person_Manage and Diocese.usp_PersonFile_Manage calls used by PriestService; every call is limited to UserContextData.DioceseId and the audit
    ///   columns come from UserContextData.UserId, never from the request.
    /// </summary>
    public interface IPriestRepository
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
        Task<PagedResult<PriestSummaryResult>> GetPriestListAsync(PriestQueryDTO query);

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
        Task<PriestDetailResult?> GetPriestByIdAsync(int id);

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
        Task<PriestOptionsResult> GetPriestOptionsAsync();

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
        Task<PriestFileNamesResult?> GetFileNamesAsync(int id);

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
        Task<int> AddPriestAsync(PriestDTO input, string? password);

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
        Task<PriestSaveStatus> UpdatePriestAsync(PriestUpdateDTO input, string? password);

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
        Task<PriestFileOutcomeResult> SavePhotoNameAsync(int id, string storedName);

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
        Task<PriestFileOutcomeResult> SaveSignatureNameAsync(int id, string storedName);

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
        Task<PriestSaveStatus> DeletePriestAsync(int id);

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
        Task<PriestFileOutcomeResult> ClearPhotoNameAsync(int id);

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
        Task<PriestFileOutcomeResult> ClearSignatureNameAsync(int id);

        #endregion DELETE Methods
    }
}
