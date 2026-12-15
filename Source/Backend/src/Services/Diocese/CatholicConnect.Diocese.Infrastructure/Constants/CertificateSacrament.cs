namespace CatholicConnect.Diocese.Infrastructure.Constants
{
    /// <summary>
    /// The sacraments a certificate is printed for (Parish.CertificateTemplate.SacramentType, script 612; a diocese template uses the same values, script 910).
    /// The values are stored: never renumber them.
    /// </summary>
    public enum CertificateSacrament
    {
        /// <summary>The Baptism Certificate.</summary>
        Baptism = 1,

        /// <summary>The First Holy Communion Certificate.</summary>
        Eucharist = 2,

        /// <summary>The Confirmation Certificate.</summary>
        Confirmation = 3,

        /// <summary>The Holy Matrimony Certificate.</summary>
        Matrimony = 4,
    }
}
