namespace CatholicConnect.Parish.Application.Contracts.FamilyProfile
{
    /// <summary>
    /// Business logic of the Family Profile page of the Member Portal: the signed-in member's own family, read only (owner decision F16 for what another
    /// member's row shows).
    /// </summary>
    public interface IFamilyProfileService
    {
        /// <summary>
        /// Returns the family of the signed-in member with its members.
        /// </summary>
        /// <returns>ResultArgs containing the family profile.</returns>
        Task<ResultArgs> GetOwnFamilyAsync();
    }
}
