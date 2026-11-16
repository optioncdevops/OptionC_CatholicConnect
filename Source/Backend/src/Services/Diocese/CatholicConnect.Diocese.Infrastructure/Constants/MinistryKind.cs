namespace CatholicConnect.Diocese.Infrastructure.Constants
{
    /// <summary>
    /// The kind of a ministry body (Diocese.Ministry.Kind). The numbers are stored and never change; they are the legacy ActivityFor / categoryId numbers of the Diocese portal.
    /// </summary>
    public enum MinistryKind: byte
    {
        /// <summary>An association (menu "Associations", feature 21).</summary>
        Association = 1,

        /// <summary>A council (menu "Council", feature 19).</summary>
        Council = 2,

        /// <summary>A commission (menu "Commissions", feature 20).</summary>
        Commission = 3,

        /// <summary>A community (menu "Communities", feature 22).</summary>
        Community = 4
    }
}
