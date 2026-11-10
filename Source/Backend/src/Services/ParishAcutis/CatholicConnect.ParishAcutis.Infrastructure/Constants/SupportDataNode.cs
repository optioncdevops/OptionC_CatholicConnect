namespace CatholicConnect.ParishAcutis.Infrastructure.Constants
{
    /// <summary>
    /// The four lists of the Data Acquisition screen, the value of SupportDataId (the legacy node ids of the tree). The values are passed to
    /// ParishAcutis.usp_SupportData_Manage and never change.
    /// </summary>
    public enum SupportDataNode
    {
        /// <summary>Diocese Role: the roles of role type 1, shown with the read-only roles of type 0.</summary>
        DioceseRole = 1,

        /// <summary>Parish Role: the roles of role type 2, shown with the read-only roles of type 0.</summary>
        ParishRole = 2,

        /// <summary>Country (dbo.Country).</summary>
        Country = 3,

        /// <summary>State (dbo.State); every state belongs to a country.</summary>
        State = 4
    }
}
