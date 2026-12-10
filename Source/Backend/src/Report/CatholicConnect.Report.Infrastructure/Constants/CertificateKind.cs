namespace CatholicConnect.Report.Infrastructure.Constants
{
    /// <summary>
    /// The kinds of certificate a member views through a ticket (Parish.CertificateRequestItem.Kind = Parish.CertificateTemplate.SacramentType, script 853).
    /// </summary>
    public static class CertificateKind
    {
        /// <summary>Baptism Certificate.</summary>
        public const byte Baptism = 1;

        /// <summary>First Holy Communion Certificate.</summary>
        public const byte HolyCommunion = 2;

        /// <summary>Confirmation Certificate.</summary>
        public const byte Confirmation = 3;

        /// <summary>Holy Matrimony Certificate.</summary>
        public const byte Matrimony = 4;
    }
}
