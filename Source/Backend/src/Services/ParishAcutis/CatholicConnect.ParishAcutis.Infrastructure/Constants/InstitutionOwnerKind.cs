namespace CatholicConnect.ParishAcutis.Infrastructure.Constants
{
    /// <summary>
    /// The owner kinds of an institution (dbo.Institution.SponsorKind, Institutions decision IN3). The values are stored and never change.
    /// </summary>
    public enum InstitutionOwnerKind
    {
        /// <summary>Owned by the diocese.</summary>
        Diocese = 1,

        /// <summary>Owned by a parish (or a mission) of the diocese.</summary>
        Parish = 2,

        /// <summary>Owned by a congregation through its presence in the diocese.</summary>
        Congregation = 3,

        /// <summary>An independent Catholic institution recognised by the diocese.</summary>
        IndependentCatholic = 4
    }
}
