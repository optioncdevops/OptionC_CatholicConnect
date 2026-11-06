namespace CatholicConnect.Gateway
{
    /// <summary>
    /// Scalar API reference at the gateway: one document per discovered service document, fetched through the
    /// service prefix. The documents are discovered from each service on every page request.
    /// </summary>
    internal static class GatewayScalarUi
    {
        /// <summary>
        /// Registers one Scalar document per discovered service document; the first one is the default.
        /// </summary>
        /// <param name="options">Scalar options being configured.</param>
        /// <param name="context">HTTP context of the page request.</param>
        /// <returns>A task that completes when the documents have been registered.</returns>
        internal static async Task ConfigureAsync(ScalarOptions options, HttpContext context)
        {
            ArgumentNullException.ThrowIfNull(options);
            ArgumentNullException.ThrowIfNull(context);

            options.WithTitle(GatewayDocs.Title);

            var catalog = context.RequestServices.GetRequiredService<GatewayDocsCatalog>();
            bool isFirst = true;
            foreach (var doc in await catalog.GetDocsAsync(context.RequestAborted))
            {
                options.AddDocument(
                    $"{doc.PathPrefix.TrimStart('/')}-{doc.Name}",
                    title: GatewayDocs.DisplayName(doc),
                    routePattern: GatewayDocs.SpecUrl(doc),
                    isDefault: isFirst);
                isFirst = false;
            }
        }
    }
}
