namespace CatholicConnect.Parish.Infrastructure.Interfaces.FamilyProfile
{
    /// <summary>
    /// Data access of the Family Profile page of the Member Portal: the family of the member linked to the signed-in account.
    /// </summary>
    public interface IFamilyProfileRepository
    {
        /// <summary>
        /// Reads the family of the signed-in member with its members.
        /// </summary>
        /// <returns>The family and its members, or null when the account is not linked to a live member of the parish.</returns>
        Task<FamilyProfileResult?> GetOwnFamilyAsync();
    }
}
