namespace CatholicConnect.ParishAcutis.Application.Constants
{
    /// <summary>
    /// Where the organisation logos uploaded in the Acutis portal are kept, relative to this service's ApplicationFilePath:Doc_BasePath. The file name of an
    /// organisation's logo is in dbo.OrganizationLogo of optionccom_ed (script 065), which Donor reads to fetch the logo from this service.
    /// </summary>
    public static class OrganizationFilePaths
    {
        /// <summary>The folder of the organisation logos.</summary>
        public const string LogoFolder = "Organizations/Logos";
    }
}
