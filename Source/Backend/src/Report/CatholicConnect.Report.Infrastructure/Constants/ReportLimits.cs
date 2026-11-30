namespace CatholicConnect.Report.Infrastructure.Constants
{
    /// <summary>
    /// Limits of the reports of the Report microservice, shared by the repository (a list report reads one page of this size) and the service
    /// (a larger result is refused with a message instead of being cut silently).
    /// </summary>
    public static class ReportLimits
    {
        /// <summary>The most rows one printed list report holds; a larger result asks the user to narrow the search.</summary>
        public const int MaxRows = 5000;

        /// <summary>The longest e-mail address the Report Portal sign-in accepts (the size of @Email in ParishAcutis.usp_Authentication_GetUser).</summary>
        public const int PortalEmailMaxLength = 255;

        /// <summary>The longest password the Report Portal sign-in accepts (the size of @Password in ParishAcutis.usp_Authentication_GetUser).</summary>
        public const int PortalPasswordMaxLength = 40;
    }

    /// <summary>
    /// The features of the Parish Acutis menu (ParishAcutis.ModuleFeature) whose right a report checks; the same ids as ParishAcutisFeature of
    /// the ParishAcutis service.
    /// </summary>
    public static class AcutisFeature
    {
        /// <summary>The diocese screens (menu "Diocese"): the Diocese List report needs Read Only or Read/Write on it.</summary>
        public const int Diocese = 3;
    }

    /// <summary>
    /// The features of the Parish menu (Parish.ModuleFeature) whose right a report checks; the same ids as ParishFeature of the Parish service.
    /// </summary>
    public static class ParishFeature
    {
        /// <summary>The Baptism Report (menu "Baptism" of Sacramental Reports): the Baptism Certificate, opened from its rows, needs Read Only or Read/Write on it.</summary>
        public const int BaptismReport = 79;

        /// <summary>The Holy Eucharist Report (menu "Holy Eucharist" of Sacramental Reports): the First Holy Communion Certificate, opened from its rows, needs Read Only or Read/Write on it.</summary>
        public const int EucharistReport = 80;

        /// <summary>The Confirmation Report (menu "Confirmation" of Sacramental Reports): the Confirmation Certificate, opened from its rows, needs Read Only or Read/Write on it.</summary>
        public const int ConfirmationReport = 81;

        /// <summary>The Matrimony Report (menu "Matrimony" of Sacramental Reports): the Holy Matrimony Certificate, opened from its rows, needs Read Only or Read/Write on it.</summary>
        public const int MatrimonyReport = 82;
    }
}
