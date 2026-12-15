namespace CatholicConnect.Report.Infrastructure.Constants
{
    /// <summary>
    /// The features of the Diocese menu (Diocese.ModuleFeature) whose right the Report API checks; the same ids as DioceseFeature of the Diocese service.
    /// </summary>
    public static class DioceseFeature
    {
        /// <summary>Report Settings (menu "Report Settings" of the Diocese portal, script 925): opening a diocese certificate template in the designer and saving its layout need Read/Write on it.</summary>
        public const int ReportSettings = 76;
    }
}
