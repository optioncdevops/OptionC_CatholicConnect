namespace CatholicConnect.Parish.Infrastructure.Constants
{
    /// <summary>
    /// Limits of the Community Directory queries (Parish.usp_CommunityDirectory_Get, scripts 860 and 863).
    /// </summary>
    public static class CommunityDirectoryLimits
    {
        /// <summary>The letter filter of the families list: one letter A to Z (@Letter nchar(1)).</summary>
        public const string LetterPattern = @"^[A-Za-z]$";
    }
}
