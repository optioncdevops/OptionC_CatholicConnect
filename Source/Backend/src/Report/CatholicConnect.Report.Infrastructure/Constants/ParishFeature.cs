namespace CatholicConnect.Report.Infrastructure.Constants
{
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

        /// <summary>Report Settings (menu "Report Settings" under Administration): opening a parish certificate template in the designer and saving its layout need Read/Write on it.</summary>
        public const int ReportSettings = 127;
    }
}
