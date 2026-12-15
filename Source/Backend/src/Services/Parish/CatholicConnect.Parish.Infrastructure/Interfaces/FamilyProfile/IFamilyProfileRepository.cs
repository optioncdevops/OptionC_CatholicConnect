namespace CatholicConnect.Parish.Infrastructure.Interfaces.FamilyProfile
{
    /// <summary>
    /// Data access of the Family Profile page of the Member Portal: the family of the member linked to the signed-in account and the Head of Family's update of
    /// its contact and addresses (script 885).
    /// </summary>
    public interface IFamilyProfileRepository
    {
        /// <summary>
        /// Reads the family of the signed-in member with its members.
        /// </summary>
        /// <returns>The family and its members, or null when the account is not linked to a live member of the parish.</returns>
        Task<FamilyProfileResult?> GetOwnFamilyAsync();

        /// <summary>
        /// Saves the home phone, e-mail and addresses of the signed-in member's family (the Head of Family only, while General Settings allows it).
        /// </summary>
        /// <param name="input">The home phone, e-mail and addresses.</param>
        /// <returns>The result row (a FamilyProfileSaveStatus).</returns>
        Task<FamilyProfileSaveResult> UpdateOwnFamilyAsync(FamilyProfileUpdateDTO input);
    }
}
