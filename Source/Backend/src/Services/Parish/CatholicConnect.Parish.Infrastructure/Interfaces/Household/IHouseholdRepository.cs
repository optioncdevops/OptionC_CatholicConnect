namespace CatholicConnect.Parish.Infrastructure.Interfaces.Household
{
    /// <summary>
    /// Data access of the households of the signed-in user's parish: the list, the details, the form lists, the family and head choices and the writes.
    /// </summary>
    public interface IHouseholdRepository
    {
        /// <summary>
        /// Reads one page of the live households of the parish, with the total count.
        /// </summary>
        /// <param name="query">The paging, search, sort and status filter.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<HouseholdListResult>> GetHouseholdsAsync(HouseholdQueryDTO query);

        /// <summary>
        /// Reads a household of the parish with its current families, their members and the association history.
        /// </summary>
        /// <param name="id">The household identifier.</param>
        /// <returns>The details, or null when the household is not a live household of the parish.</returns>
        Task<HouseholdDetailResult?> GetHouseholdAsync(int id);

        /// <summary>
        /// Reads the lists of the household form: the countries, the states and the parish's country and state.
        /// </summary>
        /// <returns>The lists and the defaults.</returns>
        Task<HouseholdOptionsResult> GetOptionsAsync();

        /// <summary>
        /// Reads one page of the live, active families of the parish that are in no household, with the total count.
        /// </summary>
        /// <param name="query">The paging and search.</param>
        /// <returns>The page and the total count.</returns>
        Task<PagedResult<HouseholdFamilyChoiceResult>> GetFamilyChoicesAsync(HouseholdFamilyChoiceQueryDTO query);

        /// <summary>
        /// Reads the members who may become Head of Household among the given families and the household's current families.
        /// </summary>
        /// <param name="query">The household (optional) and the families chosen in the form.</param>
        /// <returns>The eligible members.</returns>
        Task<List<HouseholdHeadCandidateResult>> GetHeadCandidatesAsync(HouseholdHeadCandidateQueryDTO query);

        /// <summary>
        /// Adds a household with its families and head in one transaction.
        /// </summary>
        /// <param name="input">The add form.</param>
        /// <returns>The outcome and the new identifier.</returns>
        Task<HouseholdSaveResult> AddHouseholdAsync(HouseholdDTO input);

        /// <summary>
        /// Changes the name and the address of a household.
        /// </summary>
        /// <param name="input">The edit form.</param>
        /// <returns>The outcome.</returns>
        Task<HouseholdSaveResult> UpdateHouseholdAsync(HouseholdUpdateDTO input);

        /// <summary>
        /// Soft-deletes a household that has no current families.
        /// </summary>
        /// <param name="id">The household identifier.</param>
        /// <returns>The outcome.</returns>
        Task<HouseholdSaveResult> DeleteHouseholdAsync(int id);

        /// <summary>
        /// Adds a free family of the parish to a household.
        /// </summary>
        /// <param name="input">The household and the family.</param>
        /// <returns>The outcome.</returns>
        Task<HouseholdSaveResult> AssociateFamilyAsync(HouseholdFamilyDTO input);

        /// <summary>
        /// Ends the association of a family with a household, with the reason.
        /// </summary>
        /// <param name="input">The household, the family and the reason.</param>
        /// <returns>The outcome.</returns>
        Task<HouseholdSaveResult> RemoveFamilyAsync(HouseholdFamilyRemoveDTO input);

        /// <summary>
        /// Makes an eligible member of a current family the Head of Household.
        /// </summary>
        /// <param name="input">The household and the new head.</param>
        /// <returns>The outcome.</returns>
        Task<HouseholdSaveResult> ChangeHeadAsync(HouseholdHeadChangeDTO input);

        /// <summary>
        /// Activates or deactivates a household.
        /// </summary>
        /// <param name="input">The household and the new status.</param>
        /// <returns>The outcome.</returns>
        Task<HouseholdSaveResult> SetStatusAsync(HouseholdStatusDTO input);
    }
}
