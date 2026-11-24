namespace CatholicConnect.DPCommon.Infrastructure.Models.Output.CfrLaunch
{
    /// <summary>
    /// What CFR answers when the one-time code of an app hub launch is exchanged: the person CFR proved, the user token the CFR App Switcher widget sends back,
    /// this product, and the diocese or parish the person chose in the hub.
    /// </summary>
    public class CfrLaunchExchangeResult
    {
        /// <summary>
        /// Gets or sets the identifier of the person in CFR.
        /// </summary>
        public Guid CfrUserId { get; set; }

        /// <summary>
        /// Gets or sets the e-mail address CFR proved for the person.
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the CFR user token that the App Switcher widget sends back to CFR.
        /// </summary>
        public string Token { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the identifier of this product in CFR.
        /// </summary>
        public Guid ProductId { get; set; }

        /// <summary>
        /// Gets or sets the kind of entity the person chose in the hub: "diocese" or "parish"; null or blank when none was chosen (CFR is the authority, not the URL).
        /// </summary>
        public string? EntityType { get; set; }

        /// <summary>
        /// Gets or sets the identifier of the chosen diocese or parish in CFR.
        /// </summary>
        public int? EntityId { get; set; }

        /// <summary>
        /// Gets or sets the name of the chosen diocese or parish.
        /// </summary>
        public string? EntityName { get; set; }

        /// <summary>
        /// Gets or sets this product's own identifier of the chosen diocese or parish, that is dbo.Diocese.Id or dbo.Parish.Id (the sync uses the Catholic Connect ids as the
        /// product ids); null when CFR does not know it.
        /// </summary>
        public int? ProductEntityId { get; set; }
    }

    /// <summary>
    /// The JSON envelope CFR wraps the exchange answer in.
    /// </summary>
    public class CfrLaunchEnvelopeResult
    {
        /// <summary>
        /// Gets or sets the exchange answer, or null when CFR refused the code.
        /// </summary>
        public CfrLaunchExchangeResult? ResultData { get; set; }
    }
}
