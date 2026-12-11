namespace CatholicConnect.Parish.Application.Contracts.Household
{
    /// <summary>
    /// Business logic of the households of the signed-in user's parish (request section 9, owner decisions G12, F12 and F17 to F19): the list, the details,
    /// the form lists, the family and head choices, the add, the edit, the delete, the family associations, the Head of Household and the status.
    /// </summary>
    public interface IHouseholdService
    {
        /// <summary>
        /// Returns one page of the households of the parish.
        /// </summary>
        /// <param name="query">The paging, search, sort and status filter.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetHouseholdsAsync(HouseholdQueryDTO query);

        /// <summary>
        /// Returns a household of the parish with its families, members and history.
        /// </summary>
        /// <param name="id">The household identifier.</param>
        /// <returns>ResultArgs containing the details.</returns>
        Task<ResultArgs> GetHouseholdAsync(int id);

        /// <summary>
        /// Returns the lists of the household form.
        /// </summary>
        /// <returns>ResultArgs containing the lists.</returns>
        Task<ResultArgs> GetOptionsAsync();

        /// <summary>
        /// Returns one page of the families of the parish that may join a household.
        /// </summary>
        /// <param name="query">The paging and search.</param>
        /// <returns>ResultArgs containing the page.</returns>
        Task<ResultArgs> GetFamilyChoicesAsync(HouseholdFamilyChoiceQueryDTO query);

        /// <summary>
        /// Returns the members who may become Head of Household.
        /// </summary>
        /// <param name="query">The household (optional) and the families chosen in the form.</param>
        /// <returns>ResultArgs containing the eligible members.</returns>
        Task<ResultArgs> GetHeadCandidatesAsync(HouseholdHeadCandidateQueryDTO query);

        /// <summary>
        /// Adds a household with its families and head.
        /// </summary>
        /// <param name="input">The add form.</param>
        /// <returns>ResultArgs with the outcome and the new identifier.</returns>
        Task<ResultArgs> AddHouseholdAsync(HouseholdDTO input);

        /// <summary>
        /// Changes the name and the address of a household.
        /// </summary>
        /// <param name="input">The edit form.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> UpdateHouseholdAsync(HouseholdUpdateDTO input);

        /// <summary>
        /// Deletes a household that has no families.
        /// </summary>
        /// <param name="id">The household identifier.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> DeleteHouseholdAsync(int id);

        /// <summary>
        /// Adds a family to a household.
        /// </summary>
        /// <param name="input">The household and the family.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> AssociateFamilyAsync(HouseholdFamilyDTO input);

        /// <summary>
        /// Removes a family from a household.
        /// </summary>
        /// <param name="input">The household, the family and the reason.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> RemoveFamilyAsync(HouseholdFamilyRemoveDTO input);

        /// <summary>
        /// Makes an eligible member the Head of Household.
        /// </summary>
        /// <param name="input">The household and the new head.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> ChangeHeadAsync(HouseholdHeadChangeDTO input);

        /// <summary>
        /// Activates or deactivates a household.
        /// </summary>
        /// <param name="input">The household and the new status.</param>
        /// <returns>ResultArgs with the outcome.</returns>
        Task<ResultArgs> SetStatusAsync(HouseholdStatusDTO input);
    }
}
