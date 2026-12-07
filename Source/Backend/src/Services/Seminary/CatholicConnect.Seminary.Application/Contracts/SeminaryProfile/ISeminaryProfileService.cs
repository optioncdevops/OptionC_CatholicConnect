namespace CatholicConnect.Seminary.Application.Contracts.SeminaryProfile
{
    /// <summary>
    /// Administration > Seminary Profile of the Seminary Portal (URD 7.11).
    /// </summary>
    public interface ISeminaryProfileService
    {
        #region GET Methods

        /// <summary>
        /// Returns the entered seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: The Seminary Profile page.
        /// Request Flow: SeminaryProfileController.GetProfile() -> ISeminaryProfileService.GetAsync() -> ISeminaryProfileRepository.GetAsync().
        /// Validation Details: The caller has entered a seminary.
        /// Business Logic: Read only.
        /// Repository Interaction: GetAsync.
        /// Response Details: Success with the seminary; NotFound; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <returns>ResultArgs containing a SeminaryProfileResult.</returns>
        Task<ResultArgs> GetAsync();

        #endregion GET Methods

        #region PUT Methods

        /// <summary>
        /// Changes the details of the entered seminary.
        /// </summary>
        /// <remarks>
        /// Purpose: Seminary Profile > Save.
        /// Request Flow: SeminaryProfileController.UpdateProfile() -> ISeminaryProfileService.UpdateAsync() -> ISeminaryProfileRepository.UpdateAsync().
        /// Validation Details: SeminaryProfileDTOValidator ran before the action; the Administration group was checked by FeatureAccessFilter.
        /// Business Logic: Name unique among active seminaries; stages fit the type.
        /// Repository Interaction: UpdateAsync.
        /// Response Details: Success; Conflict; UnprocessableEntity; NotFound; UnAuthorized; InternalServerError.
        /// </remarks>
        /// <param name="input">The details.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateAsync(SeminaryProfileDTO input);

        #endregion PUT Methods
    }
}
