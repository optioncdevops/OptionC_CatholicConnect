namespace CatholicConnect.ParishAcutis.Application.Constants
{
    /// <summary>
    /// Where the organisation logos uploaded in the Acutis portal are kept, relative to this service's ApplicationFilePath:Doc_BasePath. The file name of an
    /// organisation's logo is in dbo.Organizations.Logo of optionccom_ed (the column Donor's logo shares); Donor fetches the logo from this service when the file is
    /// not in its own folder.
    /// </summary>
    public static class OrganizationFilePaths
    {
        /// <summary>The folder of the organisation logos.</summary>
        public const string LogoFolder = "Organizations/Logos";
    }
}
