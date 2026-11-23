namespace CatholicConnect.Diocese.Application.Tests.Services
{
    /// <summary>
    /// Hand-written fake of ILegacyDioceseRepository: answers the link of the diocese of the user it was built for (the way the real repository
    /// reads UserContextData.DioceseId), counts the calls and can throw.
    /// </summary>
    /// <param name="userContext">The signed-in user whose diocese is looked up.</param>
    public sealed class FakeLegacyDioceseRepository(UserContextData userContext): ILegacyDioceseRepository
    {
        /// <summary>Gets the links by diocese id (dbo.Diocese.Id); a diocese without an entry is not linked.</summary>
        public Dictionary<int, LegacyDioceseLinkResult> Links { get; } = [];

        /// <summary>Gets or sets a value indicating whether the call throws.</summary>
        public bool Throws { get; set; }

        /// <summary>Gets the number of calls.</summary>
        public int Calls { get; private set; }

        /// <summary>Gets the diocese the last call looked up.</summary>
        public int? LastDioceseId { get; private set; }

        /// <summary>Returns the link of the user's diocese, or null when it has none.</summary>
        /// <returns>The link or null.</returns>
        public Task<LegacyDioceseLinkResult?> GetLegacyLinkAsync()
        {
            Calls++;
            LastDioceseId = userContext.DioceseId;
            return Throws ? throw new InvalidOperationException("database down") : Task.FromResult(Links.GetValueOrDefault(userContext.DioceseId));
        }
    }
}
