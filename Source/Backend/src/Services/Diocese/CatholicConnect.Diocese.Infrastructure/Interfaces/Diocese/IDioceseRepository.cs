namespace CatholicConnect.Diocese.Infrastructure.Interfaces.Diocese
{
    /// <summary>
    /// Repository interface for the diocese details of the Diocese microservice.
    /// Repository Responsibility:
    /// - Declares the stored procedure calls used by DioceseService; every call is limited to the signed-in user's diocese (UserContextData).
    /// </summary>
    public interface IDioceseRepository
    {
        #region GET Methods

        /// <summary>
        /// Reads the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the diocese details form.
        /// Request Flow: IDioceseService.GetDioceseAsync() -> IDioceseRepository.GetDioceseAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: The diocese is UserContextData.DioceseId, never a value from the request.
        /// Repository Interaction: Runs StoredProcedure.DioceseGetProfile.
        /// Response Details: The diocese, or null when it does not exist or is deleted.
        /// </remarks>
        /// <returns>The diocese or null.</returns>
        Task<DioceseResult?> GetDioceseAsync();

        /// <summary>
        /// Reads the lists of the diocese details form.
        /// </summary>
        /// <remarks>
        /// Purpose: Fill the Bishop, Bishop's Secretary, Vicar General, Administrator, Country and State lists.
        /// Request Flow: IDioceseService.GetDioceseOptionsAsync() -> IDioceseRepository.GetDioceseOptionsAsync() -> SQL Server.
        /// Validation Details: None.
        /// Business Logic: People are the active members of the signed-in user's diocese with the role of each list.
        /// Repository Interaction: Runs StoredProcedure.DioceseGetOptions (four result sets, one round trip).
        /// Response Details: The four lists.
        /// </remarks>
        /// <returns>The lists of the form.</returns>
        Task<DioceseOptionsResult> GetDioceseOptionsAsync();

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Updates the signed-in user's diocese.
        /// </summary>
        /// <remarks>
        /// Purpose: Save the diocese details form.
        /// Request Flow: IDioceseService.UpdateDioceseAsync() -> IDioceseRepository.UpdateDioceseAsync() -> SQL Server.
        /// Validation Details: Parameter mapping only; the procedure checks the people, and the state against the country.
        /// Business Logic: Stamps UpdatedBy with UserContextData.UserId; the diocese is UserContextData.DioceseId.
        /// Repository Interaction: Runs StoredProcedure.DioceseUpdateProfile.
        /// Response Details: A DioceseUpdateStatus value.
        /// </remarks>
        /// <param name="input">The editable columns.</param>
        /// <returns>The result code of the procedure.</returns>
        Task<DioceseUpdateStatus> UpdateDioceseAsync(DioceseDTO input);

        #endregion PUT Methods
    }
}
