namespace CatholicConnect.Parish.Infrastructure.Interfaces.Parish360
{
    /// <summary>
    /// Data access of the Parish 360 View of the Parish microservice (Parish.usp_Parish360_Get); the parish, the user and the role are the token's.
    /// </summary>
    public interface IParish360Repository
    {
        /// <summary>Reads the 360 View of the signed-in user's parish, the sections with names gated by the role's rights.</summary>
        /// <returns>The 360 View, or null when the parish is gone.</returns>
        Task<Parish360Result?> GetAsync();
    }
}
