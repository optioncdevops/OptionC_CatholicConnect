namespace CatholicConnect.ParishAcutis.Application.Constants
{
    /// <summary>
    /// The CFR sync of the Donor and Event organisations in the Acutis portal (owner decision 2026-11-26: the CFR Sync tab of Donor's organisation page moves here). It
    /// runs the EDCommon CFR sync of the Event and Donor services against the Donor and Event database (IEdDapperHandler) with the Event and Donor CFR identity.
    /// </summary>
    public static class EventDonorCfrSync
    {
        /// <summary>
        /// The configuration section of the Event and Donor CFR products (BaseUrl, then Event and Donor, each a ClientId and, from user secrets or the environment variables
        /// EventDonorCfrSync__Event__ClientSecret and EventDonorCfrSync__Donor__ClientSecret only, a ClientSecret), bound to the EDCommon EDCfrSyncSetting (owner 2026-12-03: two CFR products). It is not the "CfrSync" section, which holds this service's own diocese and parish identities.
        /// </summary>
        public const string SectionName = "EventDonorCfrSync";
    }
}
