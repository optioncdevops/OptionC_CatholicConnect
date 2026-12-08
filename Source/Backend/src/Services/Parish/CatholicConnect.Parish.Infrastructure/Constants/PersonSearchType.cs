namespace CatholicConnect.Parish.Infrastructure.Constants
{
    /// <summary>
    /// The kinds of person the person picker searches (dbo.Role ids; @PersonType of Parish.usp_Person_Search and the ministry members; the legacy "Member Type" list).
    /// </summary>
    public static class PersonSearchType
    {
        /// <summary>A pastor of the diocese (dbo.UserDetails holding role 6).</summary>
        public const int Pastor = 6;

        /// <summary>A religious man of the parish (dbo.ReligiousPerson role 8).</summary>
        public const int ReligiousMan = 8;

        /// <summary>A religious woman of the parish (dbo.ReligiousPerson role 9).</summary>
        public const int ReligiousWoman = 9;

        /// <summary>A member of the parish (Parish.Member).</summary>
        public const int Member = 10;

        /// <summary>Gets every valid person type.</summary>
        public static IReadOnlyList<int> All { get; } = [Pastor, ReligiousMan, ReligiousWoman, Member];
    }
}
