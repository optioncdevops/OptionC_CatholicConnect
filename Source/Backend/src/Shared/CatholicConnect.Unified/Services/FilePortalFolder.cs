namespace CatholicConnect.Unified.Services
{
    /// <summary>
    /// The portal folders under the common document folder (ApplicationFilePath:Doc_BasePath, the same in every app of an environment). Each host passes its own
    /// to ServicesExtension.AddFileHandlerSetup, so its files live in {Doc_BasePath}\{PortalFolder}. The Diocese and Parish services share <see cref="DPCommon"/>
    /// (decision P28). Owner decision 2026-12-02: no separate shared-folder setting; a service that must use another portal's files derives that folder from the
    /// same common folder (Parish Acutis keeps the diocese and parish logos in <see cref="DPCommon"/> through ServicesExtension.AddDPCommonFileHandlerSetup).
    /// </summary>
    public static class FilePortalFolder
    {
        /// <summary>The folder of the Parish Acutis API.</summary>
        public const string ParishAcutis = "ParishAcutis";

        /// <summary>The folder of the AI Assistant API.</summary>
        public const string AIAssistant = "AIAssistant";

        /// <summary>The folder shared by the Diocese and Parish APIs (decision P28): logos, signatures, photos and the documents of both portals.</summary>
        public const string DPCommon = "DPCommon";

        /// <summary>The folder of the Event API.</summary>
        public const string Event = "Event";

        /// <summary>The folder of the Donor API.</summary>
        public const string Donor = "Donor";

        /// <summary>The folder of the Congregation API.</summary>
        public const string Congregation = "Congregation";
        /// <summary>The folder of the Institution API (the institution portal: logos and documents of the institutions, Institutions IN3).</summary>
        public const string Institution = "Institution";

        /// <summary>The folder of the Seminary API.</summary>
        public const string Seminary = "Seminary";

        /// <summary>The service key of the IFileHandlerService rooted at {Doc_BasePath}\DPCommon in a host that is not Diocese or Parish ([FromKeyedServices(FilePortalFolder.DPCommonFileHandlerKey)]).</summary>
        public const string DPCommonFileHandlerKey = "DPCommonFiles";
    }
}
