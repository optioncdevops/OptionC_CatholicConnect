namespace CatholicConnect.Donor.Application.Services.Subscription
{
    /// <summary>
    /// Reads the organisation logos uploaded in the Acutis portal (AcutisLogo:BaseUrl) through the HttpClient named AcutisLogoSetting.HttpClientName.
    /// Service Responsibility:
    /// - One anonymous GET per logo; only a PNG or JPEG answer is accepted, everything else is null so the caller falls back to Donor's own file.
    /// </summary>
    public sealed class AcutisLogoClient(IHttpClientFactory httpClientFactory, IOptions<AcutisLogoSetting> options): IAcutisLogoClient
    {
        /// <summary>
        /// Returns the logo image of an organisation uploaded in the Acutis portal, or null.
        /// </summary>
        /// <remarks>
        /// Purpose: The Subscribe page shows the Acutis logo first.
        /// Request Flow: SubscriptionService.GetLogoAsync() -> AcutisLogoClient.GetLogoAsync() -> ParishAcutis OrganizationLogo/GetOrganizationLogoImage.
        /// Validation Details: None.
        /// Business Logic: Null without a request when AcutisLogo:BaseUrl is not configured; null for an answer that is not 200, whose media type is not image/png
        /// or image/jpeg, or that is empty.
        /// Service Interaction: IHttpClientFactory.CreateClient(AcutisLogoSetting.HttpClientName).
        /// Response Details: The image and its media type, or null; HttpRequestException or TaskCanceledException (time-out) is thrown to the caller.
        /// </remarks>
        /// <param name="organizationId">The organisation.</param>
        /// <returns>The image, or null.</returns>
        public async Task<FileDownloadResult?> GetLogoAsync(int organizationId)
        {
            var settings = options.Value;
            if (!settings.IsConfigured)
            {
                return null;
            }

            var client = httpClientFactory.CreateClient(AcutisLogoSetting.HttpClientName);
            using var response = await client.GetAsync(new Uri(settings.BaseUrl + AcutisLogoSetting.ImagePath + organizationId.ToString(CultureInfo.InvariantCulture), UriKind.Absolute));
            string? mediaType = response.Content.Headers.ContentType?.MediaType;
            bool isImage = string.Equals(mediaType, DonorFilePaths.PngContentType, StringComparison.OrdinalIgnoreCase) || string.Equals(mediaType, DonorFilePaths.JpegContentType, StringComparison.OrdinalIgnoreCase);
            if (!response.IsSuccessStatusCode || !isImage)
            {
                return null;
            }

            byte[] content = await response.Content.ReadAsByteArrayAsync();
            return content.Length == 0 ? null : new FileDownloadResult { Content = content, ContentType = mediaType!.ToLowerInvariant() };
        }
    }
}
