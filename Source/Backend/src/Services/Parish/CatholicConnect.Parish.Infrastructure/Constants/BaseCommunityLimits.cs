namespace CatholicConnect.Parish.Infrastructure.Constants
{
    /// <summary>
    /// The limits of the base communities (the columns of Parish.BaseCommunity, script 084).
    /// </summary>
    public static class BaseCommunityLimits
    {
        /// <summary>The longest name (nvarchar(100)).</summary>
        public const int NameMaxLength = 100;

        /// <summary>The longest area covered (nvarchar(250)).</summary>
        public const int AreaMaxLength = 250;

        /// <summary>The longest description (nvarchar(500)).</summary>
        public const int DescriptionMaxLength = 500;
    }
}
