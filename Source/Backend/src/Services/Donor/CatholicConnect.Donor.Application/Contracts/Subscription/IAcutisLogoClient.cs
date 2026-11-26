namespace CatholicConnect.Donor.Application.Contracts.Subscription
{
    /// <summary>
    /// Reads the logo of an organisation uploaded in the Acutis portal from the anonymous ParishAcutis action OrganizationLogo/GetOrganizationLogoImage.
    /// </summary>
    public interface IAcutisLogoClient
    {
        /// <summary>
        /// Returns the logo image of an organisation uploaded in the Acutis portal, or null.
        /// </summary>
        /// <remarks>
        /// Purpose: The Subscribe page shows the Acutis logo first.
        /// Request Flow: SubscriptionService.GetLogoAsync() -> IAcutisLogoClient.GetLogoAsync() -> ParishAcutis API.
        /// Validation Details: None.
        /// Business Logic: Null when the setting is off, the answer is not 200, not a PNG or JPEG image, or empty.
        /// Service Interaction: One HTTP GET.
        /// Response Details: The image and its media type, or null; a transport failure or a time-out is thrown.
        /// </remarks>
        /// <param name="organizationId">The organisation.</param>
        /// <returns>The image, or null.</returns>
        Task<FileDownloadResult?> GetLogoAsync(int organizationId);
    }
}
