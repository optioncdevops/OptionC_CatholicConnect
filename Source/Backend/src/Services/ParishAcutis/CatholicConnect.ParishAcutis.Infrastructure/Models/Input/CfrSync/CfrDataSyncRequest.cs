namespace CatholicConnect.ParishAcutis.Infrastructure.Models.Input.CfrSync
{
    /// <summary>
    /// One request to the CFR DataSync API: the kind (which selects the CFR identity that signs in), the method, the path and the body. The body may hold a password, so the object is never logged or serialized into a result.
    /// </summary>
    public class CfrDataSyncRequest
    {
        /// <summary>
        /// Gets or sets the kind whose identity (client id and secret) signs in: the Diocese identity for a diocese or a diocese user, the Parish identity for a parish, a mission or a parish user.
        /// </summary>
        public CfrSyncKind Kind { get; set; }

        /// <summary>
        /// Gets or sets the HTTP method.
        /// </summary>
        public HttpMethod Method { get; set; } = HttpMethod.Post;

        /// <summary>
        /// Gets or sets the path below the base URL.
        /// </summary>
        public string Path { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the body, serialized as JSON.
        /// </summary>
        public object Payload { get; set; } = new();
    }
}
