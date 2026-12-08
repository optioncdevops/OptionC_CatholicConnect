namespace CatholicConnect.Core.Extension
{
    /// <summary>
    /// Serves the files of signed links (IFileLinkService) at {RequestPath}/{relativePath}?token=..., so a browser can open a stored file by URL while the
    /// ApplicationFilePath:Doc_BasePath folder stays private: the link is made by an authenticated action after the rights check and works only for its own path until it expires.    /// </summary>
    public static class FileLinkExtension
    {
        /// <summary>The content types of the extensions a linked file can have.</summary>
        private static readonly FileExtensionContentTypeProvider _contentTypes = new();

        /// <summary>
        /// Maps GET {FileLinkService.RequestPath}/{**path}: anonymous (the token is the permission), left out of the API documentation.
        /// </summary>
        /// <param name="endpoints">The host's endpoint builder.</param>
        /// <returns>The endpoint convention builder.</returns>
        public static IEndpointConventionBuilder MapFileLinks(this IEndpointRouteBuilder endpoints)
        {
            ArgumentNullException.ThrowIfNull(endpoints);
            return endpoints.MapGet($"{FileLinkService.RequestPath}/{{**path}}", ServeFileLinkAsync).AllowAnonymous().ExcludeFromDescription();
        }

        /// <summary>
        /// Answers one linked file: 403 when the token is missing, changed, expired or made for another path; 404 when the file is gone; otherwise the file inline with its
        /// content type, never cached and never sniffed.
        /// </summary>
        /// <param name="context">The request.</param>
        /// <param name="path">The relative path in the URL.</param>
        /// <param name="links">Reads the token.</param>
        /// <param name="files">Reads the file under Doc_BasePath.</param>
        /// <returns>The file, 403 or 404.</returns>
        public static async Task<IResult> ServeFileLinkAsync(HttpContext context, string path, IFileLinkService links, IFileHandlerService files)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(links);
            ArgumentNullException.ThrowIfNull(files);

            string? allowed = links.ReadLink(context.Request.Query[FileLinkService.TokenQueryName].ToString());
            if (allowed is null || !string.Equals(allowed, FileLinkService.ToLinkPath(path), StringComparison.Ordinal))
            {
                return Results.StatusCode(StatusCodes.Status403Forbidden);
            }

            int slash = allowed.LastIndexOf('/');
            byte[]? content = await files.GetFileAsync(slash < 0 ? string.Empty : allowed[..slash], allowed[(slash + 1)..], context.RequestAborted);
            if (content is null)
            {
                return Results.NotFound();
            }

            if (!_contentTypes.TryGetContentType(allowed, out string? contentType))
            {
                contentType = MediaTypeNames.Application.Octet;
            }

            context.Response.Headers.CacheControl = "no-store, private";
            context.Response.Headers.XContentTypeOptions = "nosniff";
            return Results.File(content, contentType);
        }
    }
}
