namespace CatholicConnect.Diocese.Infrastructure.Constants
{
    /// <summary>
    /// The owner of an activity (Diocese.usp_Activity_Manage @OwnerKind): a ministry of one of the four kinds (the same numbers as MinistryKind) or a program. The numbers are
    /// stored and never change; they are the legacy ActivityFor numbers of the Diocese portal.
    /// </summary>
    public enum ActivityOwnerKind: byte
    {
        /// <summary>An association (menu "Associations", feature 21).</summary>
        Association = 1,

        /// <summary>A council (menu "Council", feature 19).</summary>
        Council = 2,

        /// <summary>A commission (menu "Commissions", feature 20).</summary>
        Commission = 3,

        /// <summary>A community (menu "Communities", feature 22).</summary>
        Community = 4,

        /// <summary>A program (menu "Programs", feature 41).</summary>
        Program = 6
    }
}
